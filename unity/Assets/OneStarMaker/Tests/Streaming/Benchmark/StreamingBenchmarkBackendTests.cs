#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    /// <summary>
    /// 測定用 backend の模型が、定義どおりに完了・ロード済み・計数を返すかの test。
    /// 全て同期の [Test] で、PlayerLoop や frame を待たない。
    /// 継続は Controller の完了観測と同じ形（task を 1 回だけ await する async UniTaskVoid）で付ける。
    /// 継続の中では Assert せず値を記録し、AdvanceTick から戻った後に確かめる
    /// （継続から例外を漏らすと UniTask の未観測例外になり、別の理由で test が落ちる）。
    /// </summary>
    [TestFixture]
    public class StreamingBenchmarkBackendTests
    {
        private static StreamingBenchmarkBackend Create(int addDelay, int removeDelay, params string[] ids)
            => new(ids, addDelay, removeDelay);

        private static async UniTaskVoid ObserveCompletion(UniTask task, Action onCompleted)
        {
            await task;
            onCompleted();
        }

        private static string[] Describe(IReadOnlyList<StreamingBenchmarkBackend.Completion> delivered)
            => delivered.Select(c => c.ToString()).ToArray();

        // 計数・保留の数・ロード済みの数・現在の Tick の写し。値で比べる。
        private readonly struct Snapshot : IEquatable<Snapshot>
        {
            private readonly long[] _values;

            private Snapshot(long[] values) => _values = values;

            public static Snapshot Of(StreamingBenchmarkBackend b) => new(new[]
            {
                b.CurrentTick, b.PendingAddCount, b.PendingRemoveCount, b.LoadedCount,
                b.IsLoadedCallCount, b.AddRequestCount, b.RemoveRequestCount,
                b.DuplicateAddCount, b.DuplicateRemoveOnPendingRemoveCount, b.DuplicateRemoveOnUnloadedCount,
            });

            public bool Equals(Snapshot other)
                => _values != null && other._values != null && _values.SequenceEqual(other._values);
            public override bool Equals(object? obj) => obj is Snapshot other && Equals(other);
            public override int GetHashCode() => _values.Length;

            public override string ToString()
                => "tick,pendAdd,pendRemove,loaded,isLoadedCalls,adds,removes,dupAdd,dupRemPending,dupRemUnloaded = "
                   + (_values == null ? "(未取得)" : string.Join(",", _values));
        }

        // ═══════════════════════════════════════════
        //  AC1: Tick の番号で完了し、継続は AdvanceTick の中で走る
        // ═══════════════════════════════════════════

        [Test]
        public void AC1_Add_CompletesAtDeadlineTick_ContinuationRunsInsideAdvanceTick()
        {
            var backend = Create(addDelay: 3, removeDelay: 2, "a", "b");
            var task = backend.RequestAdd("a", priority: 0);
            var continuationRan = false;
            var loadedInContinuation = false;
            ObserveCompletion(task, () =>
            {
                continuationRan = true;
                loadedInContinuation = backend.IsLoaded("a");
            }).Forget();

            Assert.That(backend.AdvanceTick(), Is.Empty);
            Assert.That(backend.CurrentTick, Is.EqualTo(1));
            Assert.That(backend.AdvanceTick(), Is.Empty);
            Assert.That(backend.CurrentTick, Is.EqualTo(2));
            Assert.That(backend.PeekLoaded("a"), Is.False);
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(continuationRan, Is.False);

            var delivered = backend.AdvanceTick();
            Assert.That(backend.CurrentTick, Is.EqualTo(3));
            Assert.That(Describe(delivered), Is.EqualTo(new[] { "Add:a" }));
            Assert.That(continuationRan, Is.True, "継続は 3 回目の AdvanceTick から戻る前に走る");
            Assert.That(loadedInContinuation, Is.True);
            Assert.That(backend.PeekLoaded("a"), Is.True);
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded));

            Assert.That(backend.AdvanceTick(), Is.Empty, "前の Tick の配送を含まない");
            Assert.That(backend.CurrentTick, Is.EqualTo(4));
        }

        [Test]
        public void AC1_Remove_OnLoaded_StaysLoadedUntilDeadline_ContinuationSeesUnloaded()
        {
            var backend = Create(addDelay: 0, removeDelay: 2, "a");
            backend.RequestAdd("a", 0);
            var task = backend.RequestRemove("a");
            var continuationRan = false;
            var loadedInContinuation = true;
            ObserveCompletion(task, () =>
            {
                continuationRan = true;
                loadedInContinuation = backend.IsLoaded("a");
            }).Forget();

            Assert.That(backend.AdvanceTick(), Is.Empty);
            Assert.That(backend.HasPendingRemove("a"), Is.True);
            Assert.That(backend.PeekLoaded("a"), Is.True);
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Pending));

            var delivered = backend.AdvanceTick();
            Assert.That(Describe(delivered), Is.EqualTo(new[] { "Remove:a" }));
            Assert.That(continuationRan, Is.True);
            Assert.That(loadedInContinuation, Is.False);
            Assert.That(backend.PeekLoaded("a"), Is.False);
            Assert.That(backend.HasPendingRemove("a"), Is.False);
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(backend.AdvanceTick(), Is.Empty);
        }

        // ═══════════════════════════════════════════
        //  AC2: 保留中の Add への Remove
        // ═══════════════════════════════════════════

        [Test]
        public void AC2a_RemoveOnPendingAdd_RemoveDeadlineAfterAdd_LoadedBetweenDeadlines()
        {
            var backend = Create(addDelay: 2, removeDelay: 4, "a");
            backend.RequestAdd("a", 0); // 期限 2
            backend.RequestRemove("a"); // 期限 max(2, 4) = 4

            backend.AdvanceTick();
            Assert.That(Describe(backend.AdvanceTick()), Is.EqualTo(new[] { "Add:a" }));
            Assert.That(backend.PeekLoaded("a"), Is.True);

            Assert.That(backend.AdvanceTick(), Is.Empty);
            Assert.That(backend.CurrentTick, Is.EqualTo(3));
            Assert.That(backend.PeekLoaded("a"), Is.True);
            Assert.That(backend.HasPendingRemove("a"), Is.True);

            Assert.That(Describe(backend.AdvanceTick()), Is.EqualTo(new[] { "Remove:a" }));
            Assert.That(backend.PeekLoaded("a"), Is.False);
        }

        [TestCase(1)]
        [TestCase(3)]
        public void AC2b_RemoveOnPendingAdd_RemoveDeadlineAtOrBeforeAdd_DeliveredAfterAddInSameTick(int removeDelay)
        {
            AssertAddThenRemoveInSameTick(addDelay: 3, removeDelay);
        }

        [Test]
        public void AC2c_ZeroDelayRemoveOnPendingAdd_IsNotImmediate_DeliveredAfterAdd()
        {
            AssertAddThenRemoveInSameTick(addDelay: 3, removeDelay: 0);
        }

        private static void AssertAddThenRemoveInSameTick(int addDelay, int removeDelay)
        {
            var backend = Create(addDelay, removeDelay, "a");
            var addTask = backend.RequestAdd("a", 0);
            var removeTask = backend.RequestRemove("a");
            Assert.That(removeTask.Status, Is.EqualTo(UniTaskStatus.Pending), "保留中の Add への Remove は即時に完了しない");

            var order = new List<string>();
            var addSeen = (loaded: false, pendingAdd: true, pendingRemove: false);
            var removeSeen = (loaded: true, pendingAdd: true, pendingRemove: true);
            ObserveCompletion(addTask, () =>
            {
                order.Add("Add");
                addSeen = (backend.PeekLoaded("a"), backend.HasPendingAdd("a"), backend.HasPendingRemove("a"));
            }).Forget();
            ObserveCompletion(removeTask, () =>
            {
                order.Add("Remove");
                removeSeen = (backend.PeekLoaded("a"), backend.HasPendingAdd("a"), backend.HasPendingRemove("a"));
            }).Forget();

            for (var i = 1; i < addDelay; i++)
            {
                Assert.That(backend.AdvanceTick(), Is.Empty);
            }

            Assert.That(Describe(backend.AdvanceTick()), Is.EqualTo(new[] { "Add:a", "Remove:a" }));
            Assert.That(order, Is.EqualTo(new[] { "Add", "Remove" }));
            Assert.That(addSeen, Is.EqualTo((true, false, true)), "Add の継続: ロード済み、保留中の Add なし、保留中の Remove あり");
            Assert.That(removeSeen, Is.EqualTo((false, false, false)), "Remove の継続: 未ロード、保留なし");
            Assert.That(backend.PeekLoaded("a"), Is.False);
        }

        [Test]
        public void AC2d_DeadlinesOutOfRequestOrder_EachTickDeliversItsOwnDeadline()
        {
            var backend = Create(addDelay: 3, removeDelay: 1, "X", "Y");
            backend.RequestAdd("Y", 0);
            backend.AdvanceTick();
            backend.AdvanceTick();
            Assert.That(Describe(backend.AdvanceTick()), Is.EqualTo(new[] { "Add:Y" }));
            Assert.That(backend.CurrentTick, Is.EqualTo(3));

            backend.RequestAdd("X", 0); // 期限 6
            backend.AdvanceTick();
            backend.RequestRemove("X"); // 期限 max(6, 5) = 6
            backend.RequestRemove("Y"); // 期限 5

            Assert.That(Describe(backend.AdvanceTick()), Is.EqualTo(new[] { "Remove:Y" }));
            Assert.That(backend.PeekLoaded("Y"), Is.False);
            Assert.That(Describe(backend.AdvanceTick()), Is.EqualTo(new[] { "Add:X", "Remove:X" }));
        }

        // ═══════════════════════════════════════════
        //  AC3: 遅延 0 は呼び出しの中で完了する
        // ═══════════════════════════════════════════

        [Test]
        public void AC3_ZeroDelay_AddAndRemove_CompleteInsideCall_NotInNextAdvanceTick()
        {
            var backend = Create(addDelay: 0, removeDelay: 0, "a");

            var addTask = backend.RequestAdd("a", 0);
            Assert.That(addTask.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(backend.PeekLoaded("a"), Is.True);
            Assert.That(backend.PendingAddCount, Is.EqualTo(0));
            Assert.That(backend.PendingRemoveCount, Is.EqualTo(0));
            Assert.That(backend.AdvanceTick(), Is.Empty);

            var removeTask = backend.RequestRemove("a");
            Assert.That(removeTask.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(backend.PeekLoaded("a"), Is.False);
            Assert.That(backend.PendingAddCount, Is.EqualTo(0));
            Assert.That(backend.PendingRemoveCount, Is.EqualTo(0));
            Assert.That(backend.AdvanceTick(), Is.Empty);
        }

        // ═══════════════════════════════════════════
        //  AC4: duplicate の 3 種類
        // ═══════════════════════════════════════════

        private enum DuplicateKind
        {
            Add,
            RemoveOnPendingRemove,
            RemoveOnUnloaded,
        }

        private static void AssertDuplicate(StreamingBenchmarkBackend backend, Func<UniTask> call, DuplicateKind kind)
        {
            var pending = (backend.PendingAddCount, backend.PendingRemoveCount, backend.LoadedCount);
            var dup = (backend.DuplicateAddCount, backend.DuplicateRemoveOnPendingRemoveCount, backend.DuplicateRemoveOnUnloadedCount);

            var task = call();

            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded), $"{kind}: 返る task は完了済み");
            Assert.That((backend.PendingAddCount, backend.PendingRemoveCount, backend.LoadedCount), Is.EqualTo(pending),
                $"{kind}: 保留の数とロード済みの数は変わらない");
            var expected = kind switch
            {
                DuplicateKind.Add => (dup.Item1 + 1, dup.Item2, dup.Item3),
                DuplicateKind.RemoveOnPendingRemove => (dup.Item1, dup.Item2 + 1, dup.Item3),
                _ => (dup.Item1, dup.Item2, dup.Item3 + 1),
            };
            Assert.That(
                (backend.DuplicateAddCount, backend.DuplicateRemoveOnPendingRemoveCount, backend.DuplicateRemoveOnUnloadedCount),
                Is.EqualTo(expected), $"{kind}: 対応する種類の計数だけが 1 増える");
        }

        [Test]
        public void AC4_Duplicates_AreCountedByKind_StateUnchanged_EarlierRequestsKeepDeadlines()
        {
            var backend = Create(addDelay: 2, removeDelay: 2, "a", "b", "c", "d", "e", "f");
            backend.RequestAdd("c", 0);
            backend.RequestAdd("d", 0);
            backend.RequestAdd("e", 0);
            backend.AdvanceTick();
            backend.AdvanceTick();
            Assert.That(backend.LoadedCount, Is.EqualTo(3));

            // Tick 2。先に出す要求の期限は全て 4。
            var addA = backend.RequestAdd("a", 0);
            var addB = backend.RequestAdd("b", 0);
            var removeB = backend.RequestRemove("b");
            var removeD = backend.RequestRemove("d");
            var removeE = backend.RequestRemove("e");

            AssertDuplicate(backend, () => backend.RequestAdd("a", 0), DuplicateKind.Add);               // 保留中の Add
            AssertDuplicate(backend, () => backend.RequestAdd("b", 0), DuplicateKind.Add);               // 保留中の Add と Remove
            AssertDuplicate(backend, () => backend.RequestAdd("c", 0), DuplicateKind.Add);               // ロード済み
            AssertDuplicate(backend, () => backend.RequestAdd("d", 0), DuplicateKind.Add);               // ロード済みで Remove の保留中
            AssertDuplicate(backend, () => backend.RequestRemove("e"), DuplicateKind.RemoveOnPendingRemove);
            AssertDuplicate(backend, () => backend.RequestRemove("b"), DuplicateKind.RemoveOnPendingRemove); // 両方の保留
            AssertDuplicate(backend, () => backend.RequestRemove("f"), DuplicateKind.RemoveOnUnloaded);

            Assert.That(backend.AdvanceTick(), Is.Empty);
            Assert.That(Describe(backend.AdvanceTick()),
                Is.EqualTo(new[] { "Add:a", "Add:b", "Remove:b", "Remove:d", "Remove:e" }));
            foreach (var task in new[] { addA, addB, removeB, removeD, removeE })
            {
                Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            }

            Assert.That(backend.PeekLoaded("a"), Is.True);
            Assert.That(backend.PeekLoaded("b"), Is.False);
            Assert.That(backend.PeekLoaded("c"), Is.True);
            Assert.That(backend.PeekLoaded("d"), Is.False);
            Assert.That(backend.PeekLoaded("e"), Is.False);
            Assert.That(backend.PeekLoaded("f"), Is.False);
        }

        [Test]
        public void AC4_AddOnLoaded_WithZeroAddDelay_IsDuplicateNotImmediate()
        {
            var backend = Create(addDelay: 0, removeDelay: 1, "a");
            backend.RequestAdd("a", 0);
            Assert.That(backend.PeekLoaded("a"), Is.True);

            AssertDuplicate(backend, () => backend.RequestAdd("a", 0), DuplicateKind.Add);
            Assert.That(backend.DuplicateAddCount, Is.EqualTo(1));
        }

        // ═══════════════════════════════════════════
        //  AC5: 計数
        // ═══════════════════════════════════════════

        [Test]
        public void AC5_Counts_MatchCalls_IncludingDuplicates_ReadersDoNotCountAsIsLoaded()
        {
            var backend = Create(addDelay: 1, removeDelay: 1, "a", "b");
            backend.IsLoaded("a");
            backend.IsLoaded("b");
            backend.IsLoaded("a");
            Assert.That(backend.IsLoadedCallCount, Is.EqualTo(3));

            backend.RequestAdd("a", 0);
            backend.RequestAdd("a", 0);
            Assert.That(backend.AddRequestCount, Is.EqualTo(2));
            Assert.That(backend.DuplicateAddCount, Is.EqualTo(1));

            backend.RequestRemove("b");
            Assert.That(backend.RemoveRequestCount, Is.EqualTo(1), "duplicate の Remove も Remove の計数に入る");
            Assert.That(backend.DuplicateRemoveOnUnloadedCount, Is.EqualTo(1));

            for (var i = 0; i < 5; i++)
            {
                _ = backend.PeekLoaded("a");
                _ = backend.HasPendingAdd("a");
                _ = backend.HasPendingRemove("b");
                _ = backend.LoadedCount;
                _ = backend.PendingAddCount;
                _ = backend.PendingRemoveCount;
                _ = backend.CurrentTick;
            }

            backend.AdvanceTick();
            Assert.That(backend.IsLoadedCallCount, Is.EqualTo(3), "読み口と AdvanceTick は IsLoaded の計数に入らない");
        }

        // ═══════════════════════════════════════════
        //  AC6: 同じ列は同じ結果。同じ期限は要求の順
        // ═══════════════════════════════════════════

        private sealed class ScriptResult
        {
            public readonly List<string[]> Deliveries = new();
            public Snapshot Final;
            public (bool Loaded, bool PendingAdd) LaterIdSeenFromEarlierAdd;
        }

        // 構築時の列は c0..c3。要求は c3, c1, c0, c2 の順（序数順でも構築時の順でもない）で、
        // 期限 4 に Add と Remove が混ざる（種別ごとの並びにならない）。
        private static ScriptResult RunScript(StreamingBenchmarkBackend backend)
        {
            var result = new ScriptResult();
            backend.RequestAdd("c1", 0);
            result.Deliveries.Add(Describe(backend.AdvanceTick()));
            result.Deliveries.Add(Describe(backend.AdvanceTick()));

            var addC3 = backend.RequestAdd("c3", 0);
            backend.RequestRemove("c1");
            backend.RequestAdd("c0", 0);
            backend.RequestAdd("c2", 0);
            backend.RequestAdd("c0", 0); // duplicate
            backend.RequestRemove("c2"); // 保留中の Add への Remove（期限 4）
            backend.IsLoaded("c3");
            ObserveCompletion(addC3, () =>
                result.LaterIdSeenFromEarlierAdd = (backend.PeekLoaded("c0"), backend.HasPendingAdd("c0"))).Forget();

            result.Deliveries.Add(Describe(backend.AdvanceTick()));
            result.Deliveries.Add(Describe(backend.AdvanceTick()));
            result.Final = Snapshot.Of(backend);
            return result;
        }

        [Test]
        public void AC6_SameSequence_TwoInstances_SameDeliveriesAndCounts_SameDeadlineInRequestOrder()
        {
            var ids = new[] { "c0", "c1", "c2", "c3" };
            var first = RunScript(new StreamingBenchmarkBackend(ids, 2, 2));
            var second = RunScript(new StreamingBenchmarkBackend(ids, 2, 2));

            Assert.That(second.Deliveries, Is.EqualTo(first.Deliveries));
            Assert.That(second.Final, Is.EqualTo(first.Final));
            Assert.That(second.LaterIdSeenFromEarlierAdd, Is.EqualTo(first.LaterIdSeenFromEarlierAdd));

            Assert.That(first.Deliveries[3],
                Is.EqualTo(new[] { "Add:c3", "Remove:c1", "Add:c0", "Add:c2", "Remove:c2" }));
            Assert.That(first.LaterIdSeenFromEarlierAdd, Is.EqualTo((false, true)),
                "先の Add の継続から読むと、同じ期限の後の id はまだ未ロードで保留中の Add がある");
        }

        // ═══════════════════════════════════════════
        //  AC7: 10,000 件
        // ═══════════════════════════════════════════

        private static string[] ManyIds(int count)
            => Enumerable.Range(0, count).Select(i => $"cell-{i:D5}").ToArray();

        [Test]
        public void AC7_TenThousandAdds_AllLoadedAtDeadline()
        {
            var ids = ManyIds(10_000);
            var backend = new StreamingBenchmarkBackend(ids, addDelayTicks: 2, removeDelayTicks: 1);
            foreach (var id in ids)
            {
                backend.RequestAdd(id, 0);
            }

            backend.AdvanceTick();
            Assert.That(backend.AdvanceTick().Count, Is.EqualTo(10_000));
            Assert.That(backend.LoadedCount, Is.EqualTo(10_000));
            Assert.That(backend.PendingAddCount, Is.EqualTo(0));
            Assert.That(backend.PendingRemoveCount, Is.EqualTo(0));
        }

        [Test]
        public void AC7_TenThousandAddsAndRemoves_SameDeadline_OneAdvanceTickDeliversTwentyThousand()
        {
            var ids = ManyIds(10_000);
            var backend = new StreamingBenchmarkBackend(ids, addDelayTicks: 2, removeDelayTicks: 1);
            foreach (var id in ids)
            {
                backend.RequestAdd(id, 0);
            }

            foreach (var id in ids)
            {
                backend.RequestRemove(id); // 期限 max(2, 1) = 2
            }

            Assert.That(backend.AdvanceTick(), Is.Empty);
            Assert.That(backend.AdvanceTick().Count, Is.EqualTo(20_000));
            Assert.That(backend.DuplicateAddCount, Is.EqualTo(0));
            Assert.That(backend.DuplicateRemoveOnPendingRemoveCount, Is.EqualTo(0));
            Assert.That(backend.DuplicateRemoveOnUnloadedCount, Is.EqualTo(0));
            Assert.That(backend.LoadedCount, Is.EqualTo(0));
            Assert.That(backend.PendingAddCount, Is.EqualTo(0));
            Assert.That(backend.PendingRemoveCount, Is.EqualTo(0));
        }

        // ═══════════════════════════════════════════
        //  AC9: 配送の最中の再入は拒否し、状態を変えない
        // ═══════════════════════════════════════════

        private static void AssertReentryRejected(Action<StreamingBenchmarkBackend> reenter)
        {
            var backend = Create(addDelay: 1, removeDelay: 1, "a", "b", "c");
            var first = backend.RequestAdd("a", 0);
            backend.RequestAdd("b", 0);

            Exception? caught = null;
            var before = default(Snapshot);
            var after = default(Snapshot);
            ObserveCompletion(first, () =>
            {
                before = Snapshot.Of(backend);
                try
                {
                    reenter(backend);
                }
                catch (Exception e)
                {
                    caught = e;
                }

                after = Snapshot.Of(backend);
            }).Forget();

            var delivered = backend.AdvanceTick();

            Assert.That(caught, Is.InstanceOf<InvalidOperationException>());
            Assert.That(after, Is.EqualTo(before), "拒否した呼び出しは計数・保留の数・現在の Tick を変えない");
            Assert.That(Describe(delivered), Is.EqualTo(new[] { "Add:a", "Add:b" }), "同じ AdvanceTick の後続の配送は続く");
            Assert.That(backend.PeekLoaded("b"), Is.True);
            Assert.That(backend.CurrentTick, Is.EqualTo(1));

            var next = backend.RequestAdd("c", 0);
            Assert.That(backend.HasPendingAdd("c"), Is.True);
            Assert.That(Describe(backend.AdvanceTick()), Is.EqualTo(new[] { "Add:c" }));
            Assert.That(next.Status, Is.EqualTo(UniTaskStatus.Succeeded));
        }

        [Test]
        public void AC9_RequestAdd_FromContinuation_IsRejected()
            => AssertReentryRejected(b => b.RequestAdd("c", 0));

        [Test]
        public void AC9_RequestRemove_FromContinuation_IsRejected()
            => AssertReentryRejected(b => b.RequestRemove("a"));

        [Test]
        public void AC9_AdvanceTick_FromContinuation_IsRejected()
            => AssertReentryRejected(b => b.AdvanceTick());

        [Test]
        public void AC9_UnknownId_FromContinuation_IsRejectedAsReentry()
            => AssertReentryRejected(b => b.RequestAdd("unknown", 0));

        // ═══════════════════════════════════════════
        //  AC10: 列に無い id と不正な構築
        // ═══════════════════════════════════════════

        [TestCase("unknown")]
        [TestCase(null)]
        [TestCase("")]
        public void AC10_IdNotInCandidates_ThrowsArgumentException_StateAndCountsUnchanged(string? id)
        {
            var backend = Create(addDelay: 1, removeDelay: 1, "a", "b");
            backend.RequestAdd("a", 0);
            backend.IsLoaded("a");
            var before = Snapshot.Of(backend);

            Assert.Catch<ArgumentException>(() => backend.RequestAdd(id!, 0));
            Assert.Catch<ArgumentException>(() => backend.RequestRemove(id!));
            Assert.Catch<ArgumentException>(() => backend.IsLoaded(id!));
            Assert.Catch<ArgumentException>(() => backend.PeekLoaded(id!));
            Assert.Catch<ArgumentException>(() => backend.HasPendingAdd(id!));
            Assert.Catch<ArgumentException>(() => backend.HasPendingRemove(id!));

            Assert.That(Snapshot.Of(backend), Is.EqualTo(before));
            Assert.That(backend.HasPendingAdd("a"), Is.True);
            Assert.That(backend.PeekLoaded("b"), Is.False);
        }

        private static IEnumerable<TestCaseData> InvalidConstructions()
        {
            yield return new TestCaseData((object?)null, 1, 1).SetName("AC10_Construct_NullList_Throws");
            yield return new TestCaseData(Array.Empty<string>(), 1, 1).SetName("AC10_Construct_EmptyList_Throws");
            yield return new TestCaseData(new[] { "a", "a" }, 1, 1).SetName("AC10_Construct_DuplicateId_Throws");
            yield return new TestCaseData(new string?[] { "a", null }, 1, 1).SetName("AC10_Construct_NullElement_Throws");
            yield return new TestCaseData(new[] { "a", "" }, 1, 1).SetName("AC10_Construct_EmptyElement_Throws");
            yield return new TestCaseData(new[] { "a" }, -1, 1).SetName("AC10_Construct_NegativeAddDelay_Throws");
            yield return new TestCaseData(new[] { "a" }, 1, -1).SetName("AC10_Construct_NegativeRemoveDelay_Throws");
        }

        [TestCaseSource(nameof(InvalidConstructions))]
        public void AC10_InvalidConstruction_ThrowsArgumentException(string[]? ids, int addDelay, int removeDelay)
        {
            Assert.Catch<ArgumentException>(() => _ = new StreamingBenchmarkBackend(ids!, addDelay, removeDelay));
        }
    }
}
