#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using SampleGame.InGame.Streaming;
using UnityEngine.TestTools;
using DistanceWorld = OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.DistanceWorld;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 距離の要求と個体の終わりを別々に進めるテスト用 backend で、DistanceSceneOperations の追跡を確かめる。
    /// 要求と終了の逆転、再入、閉鎖、残件の境界を見る。最後の 1 件は controller に同じ backend を渡して切替の失敗を見る。
    /// </summary>
    [TestFixture]
    public sealed class DistanceSceneOperationsTests : DistanceSeasonTestHost
    {
        private const int FrameLimit = DistanceWorld.FrameLimit;

        /// <summary>
        /// Remove 経由で同じ対象の終了を先に観測し、Add の要求は未復帰のまま。Stop 後も要求 1・対象 0 で待ち、
        /// 要求が戻って初めて空になる。別の場面で、旧要求の結果は、その間に再入した新しい個体の残数を変えない。
        /// </summary>
        [UnityTest]
        public IEnumerator EndBeforeReturn_KeepsRequestPending()
            => UniTask.ToCoroutine(async () =>
        {
            // 再入なし: Stop 後に要求 1・対象 0 のまま待ち、要求が戻って初めて空になる。
            var soloBackend = new ManualBackend();
            using (var solo = new DistanceSceneOperations(soloBackend))
            {
                var soloLifetime = new ManualLifetime();
                var soloAdd = solo.RequestAdd("Cell", 0);
                var soloAddOp = soloBackend.Last;
                var soloRemove = solo.RequestRemove("Cell");
                soloBackend.Last.Complete(soloLifetime);
                await soloRemove;
                soloLifetime.End(SceneLifetimeEnd.Removed);
                await WaitFramesAsync("solo end observed", () => solo.LiveTargetCount == 0);

                solo.Stop();
                var soloDrained = solo.WaitDrainedAsync(CancellationToken.None);
                await HoldAsync(
                    "solo request pending without targets",
                    () => soloDrained.Status == UniTaskStatus.Pending
                          && solo.PendingRequestCount == 1
                          && solo.LiveTargetCount == 0);

                soloAddOp.Complete(soloLifetime);
                await soloAdd;
                await WaitFramesAsync("solo drained", () => soloDrained.Status != UniTaskStatus.Pending);
                await soloDrained;
                Assert.That(solo.PendingRequestCount + solo.LiveTargetCount, Is.EqualTo(0), "solo empty after the request returns");
            }

            // 再入あり: 旧要求の結果は、その間に再入した新しい個体の残数を変えない。
            var backend = new ManualBackend();
            using var operations = new DistanceSceneOperations(backend);
            var oldLifetime = new ManualLifetime();

            var add = operations.RequestAdd("Cell", 0);
            var addOp = backend.Last;
            var remove = operations.RequestRemove("Cell");
            backend.Last.Complete(oldLifetime);
            await remove;
            Assert.That(operations.LiveTargetCount, Is.EqualTo(1), "remove target tracked");

            oldLifetime.End(SceneLifetimeEnd.Removed);
            await WaitFramesAsync("end observed", () => operations.LiveTargetCount == 0);
            Assert.That(operations.PendingRequestCount, Is.EqualTo(1), "Add has not returned");

            // 旧個体の終了の後、同じ名前へ再入した新しい個体は旧要求と独立に数える。
            var newLifetime = new ManualLifetime();
            var reentry = operations.RequestAdd("Cell", 0);
            backend.Last.Complete(newLifetime);
            await reentry;
            Assert.That(operations.LiveTargetCount, Is.EqualTo(1), "new lifetime tracked");

            operations.Stop();
            var drained = operations.WaitDrainedAsync(CancellationToken.None);
            await HoldAsync(
                "request pending",
                () => drained.Status == UniTaskStatus.Pending
                      && operations.PendingRequestCount == 1
                      && operations.LiveTargetCount == 1);

            addOp.Complete(oldLifetime);
            await add;
            await HoldAsync(
                "old result does not touch new lifetime",
                () => drained.Status == UniTaskStatus.Pending
                      && operations.PendingRequestCount == 0
                      && operations.LiveTargetCount == 1
                      && operations.EndWaitCount == 1);

            newLifetime.End(SceneLifetimeEnd.Removed);
            await WaitFramesAsync("drained", () => drained.Status != UniTaskStatus.Pending);
            await drained;
        });

        /// <summary>
        /// 待機の取消は待ちだけをやめ、生存中の対象の追跡を終えない。Stop / Dispose の直後の新規 Add は同期で投げず、
        /// 失敗したタスクを返し、内側へ発行しない。
        /// </summary>
        [UnityTest]
        public IEnumerator CancelWaitAndStop_DoNotCompleteLiveTarget()
            => UniTask.ToCoroutine(async () =>
        {
            var backend = new ManualBackend();
            var operations = new DistanceSceneOperations(backend);
            var lifetime = new ManualLifetime();
            var add = operations.RequestAdd("Cell", 0);
            backend.Last.Complete(lifetime);
            await add;

            using (var cts = new CancellationTokenSource())
            {
                var waiting = operations.WaitDrainedAsync(cts.Token);
                await UniTask.Yield(PlayerLoopTiming.Update);
                cts.Cancel();
                await WaitFramesAsync("wait canceled", () => waiting.Status != UniTaskStatus.Pending);
                Assert.That(waiting.Status, Is.EqualTo(UniTaskStatus.Canceled), "only the wait is canceled");
            }

            Assert.That(operations.LiveTargetCount, Is.EqualTo(1), "cancel keeps the live target");

            operations.Stop();
            var issued = backend.AddCount;
            UniTask rejected = default;
            Assert.DoesNotThrow(() => rejected = operations.RequestAdd("Other", 0), "Stop: no synchronous throw on the Tick stack");
            Assert.That(await CaptureAsync(rejected), Is.InstanceOf<InvalidOperationException>(), "Stop: rejected task");
            Assert.That(backend.AddCount, Is.EqualTo(issued), "Stop: not issued to the inner backend");

            var drained = operations.WaitDrainedAsync(CancellationToken.None);
            await HoldAsync("live target keeps the branch", () => drained.Status == UniTaskStatus.Pending && operations.LiveTargetCount == 1);
            lifetime.End(SceneLifetimeEnd.Removed);
            await WaitFramesAsync("drained", () => drained.Status != UniTaskStatus.Pending);
            await drained;

            operations.Dispose();
            Assert.DoesNotThrow(() => rejected = operations.RequestAdd("Other", 0), "Dispose: no synchronous throw");
            Assert.That(await CaptureAsync(rejected), Is.InstanceOf<InvalidOperationException>(), "Dispose: rejected task");
            Assert.That(backend.AddCount, Is.EqualTo(issued), "Dispose: not issued");
        });

        /// <summary>
        /// 解体を要求の復帰前に観測しても、復帰後に DirectorClosed として読んでも、枝の待ちは失敗し、その後の待ちも失敗する。
        /// 閉鎖後の新規 Add は ObjectDisposedException の失敗タスク。controller では、旧台帳が待機中でも閉鎖を観測すれば切替は失敗する。
        /// </summary>
        [UnityTest]
        public IEnumerator DirectorClosed_FailsCurrentAndLaterWaiters()
            => UniTask.ToCoroutine(async () =>
        {
            // 要求の復帰前に閉鎖。
            var before = new ManualBackend();
            using (var operations = new DistanceSceneOperations(before))
            {
                var add = operations.RequestAdd("Cell", 0);
                var waiting = operations.WaitDrainedAsync(CancellationToken.None);
                before.Close();
                await WaitFramesAsync("closed before return", () => waiting.Status != UniTaskStatus.Pending);
                Assert.That(await CaptureAsync(waiting), Is.InstanceOf<ObjectDisposedException>(), "current waiter");
                var lifetime = new ManualLifetime();
                before.Last.Fail(new ObjectDisposedException(nameof(SceneDirector)), lifetime);
                lifetime.End(SceneLifetimeEnd.DirectorClosed);
                Assert.That(await CaptureAsync(add), Is.InstanceOf<ObjectDisposedException>(), "request result passes through");
                await WaitFramesAsync("settled", () => operations.PendingRequestCount == 0 && operations.LiveTargetCount == 0);
                Assert.That(await CaptureAsync(operations.WaitDrainedAsync(CancellationToken.None)), Is.InstanceOf<ObjectDisposedException>(), "later waiter with zero remnants");
                var issued = before.AddCount;
                Assert.That(await CaptureAsync(operations.RequestAdd("Other", 0)), Is.InstanceOf<ObjectDisposedException>(), "new Add after close");
                Assert.That(before.AddCount, Is.EqualTo(issued), "not issued after close");
            }

            // 要求の復帰後に、DirectorClosed を事後に読む（閉鎖の信号を見ていない）。
            var after = new ManualBackend();
            using (var operations = new DistanceSceneOperations(after))
            {
                var lifetime = new ManualLifetime();
                var add = operations.RequestAdd("Cell", 0);
                after.Last.Complete(lifetime);
                await add;
                var waiting = operations.WaitDrainedAsync(CancellationToken.None);
                lifetime.End(SceneLifetimeEnd.DirectorClosed);
                await WaitFramesAsync("closed after return", () => waiting.Status != UniTaskStatus.Pending);
                Assert.That(await CaptureAsync(waiting), Is.InstanceOf<ObjectDisposedException>(), "DirectorClosed read afterwards");
                Assert.That(await CaptureAsync(operations.WaitDrainedAsync(CancellationToken.None)), Is.InstanceOf<ObjectDisposedException>(), "later waiter");
            }

            // controller: 旧台帳（源流の実撤去）が待機中に閉鎖を観測すると、切替は失敗する。
            ClosableBackend? closable = null;
            var world = DistanceWorld.Build(this, wrapBackend: inner => closable = new ClosableBackend(inner));
            await world.EnsureSpringAsync();
            var gate = new UniTaskCompletionSource();
            world.UnloadGates[DistanceWorld.SpringOrigin] = gate;
            try
            {
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await world.WaitAsync("registry waiting", () => world.UnloadCount(DistanceWorld.SpringOrigin) == 1);
                Assert.That(switching.Status, Is.EqualTo(UniTaskStatus.Pending), world.Describe("switch waits for the old registry"));
                closable!.Close();
                await world.WaitAsync("switch failed", () => switching.Status != UniTaskStatus.Pending);
                Assert.That(await CaptureAsync(switching), Is.InstanceOf<ObjectDisposedException>(), world.Describe("switch after close"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(0), world.Describe("Summer not issued"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// 生存中の対象を返しつつ Request だけを例外で閉じる。元例外は距離側へ届き、Stop 後も要求 0・対象 1・終了待ち 1 で枝は待つ。
        /// Ended を渡すと残件 0 で進む。
        /// </summary>
        [UnityTest]
        public IEnumerator FaultedRequest_StillTracksLiveTarget()
            => UniTask.ToCoroutine(async () =>
        {
            var backend = new ManualBackend();
            using var operations = new DistanceSceneOperations(backend);
            var lifetime = new ManualLifetime();
            var fault = new InvalidOperationException("stabled hook failed");

            var add = operations.RequestAdd("Cell", 0);
            backend.Last.Fail(fault, lifetime);
            Assert.That(await CaptureAsync(add), Is.SameAs(fault), "original exception reaches the distance policy");

            operations.Stop();
            var drained = operations.WaitDrainedAsync(CancellationToken.None);
            await HoldAsync(
                "faulted request keeps live target",
                () => drained.Status == UniTaskStatus.Pending
                      && operations.PendingRequestCount == 0
                      && operations.LiveTargetCount == 1
                      && operations.EndWaitCount == 1);

            lifetime.End(SceneLifetimeEnd.Removed);
            await WaitFramesAsync("drained", () => drained.Status != UniTaskStatus.Pending);
            await drained;
            Assert.That(operations.LiveTargetCount + operations.EndWaitCount, Is.EqualTo(0), "remnants after end");
        });

        private static async UniTask WaitFramesAsync(string scene, Func<bool> condition)
        {
            for (var frame = 0; frame <= FrameLimit; frame++)
            {
                if (condition())
                {
                    return;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.Fail(scene + ": not reached within " + FrameLimit + " frames");
        }

        private static async UniTask HoldAsync(string scene, Func<bool> condition)
        {
            Assert.That(condition(), Is.True, scene + ": at arrival");
            await UniTask.Yield(PlayerLoopTiming.Update);
            for (var frame = 1; frame <= 3; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
                Assert.That(condition(), Is.True, scene + ": frame " + frame);
            }
        }

        private static async UniTask<Exception?> CaptureAsync(UniTask task)
        {
            try
            {
                await task;
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        /// <summary>要求の結果と対象を個別に完了させられる追跡付き backend。</summary>
        private sealed class ManualBackend : ITrackedSceneStreamingBackend
        {
            private readonly CancellationTokenSource _closed = new();
            private readonly List<ManualOperation> _operations = new();

            internal int AddCount { get; private set; }

            internal ManualOperation Last => _operations[_operations.Count - 1];

            public CancellationToken Closed => _closed.Token;

            internal void Close() => _closed.Cancel();

            public SceneOperation BeginAdd(string cellId, int priority)
            {
                AddCount++;
                return Begin(cellId);
            }

            public SceneOperation BeginRemove(string cellId) => Begin(cellId);

            public UniTask RequestAdd(string cellId, int priority) => BeginAdd(cellId, priority).Request;

            public UniTask RequestRemove(string cellId) => BeginRemove(cellId).Request;

            public bool IsLoaded(string cellId) => false;

            private SceneOperation Begin(string cellId)
            {
                var operation = new ManualOperation();
                _operations.Add(operation);
                return new SceneOperation(cellId, operation.Request.Task, operation.Target.Task);
            }
        }

        private sealed class ManualOperation
        {
            internal UniTaskCompletionSource Request { get; } = new();
            internal UniTaskCompletionSource<ISceneLifetime?> Target { get; } = new();

            internal void Complete(ISceneLifetime? target)
            {
                Target.TrySetResult(target);
                Request.TrySetResult();
            }

            internal void Fail(Exception error, ISceneLifetime? target)
            {
                Target.TrySetResult(target);
                Request.TrySetException(error);
            }
        }

        private sealed class ManualLifetime : ISceneLifetime
        {
            private readonly UniTaskCompletionSource<SceneLifetimeEnd> _ended = new();

            public UniTask<SceneLifetimeEnd> Ended => _ended.Task;

            internal void End(SceneLifetimeEnd reason) => _ended.TrySetResult(reason);
        }

        /// <summary>実 backend の前に置き、Director を解体せずに閉鎖の信号だけを立てられるようにする。</summary>
        private sealed class ClosableBackend : ITrackedSceneStreamingBackend
        {
            private readonly ITrackedSceneStreamingBackend _inner;
            private readonly CancellationTokenSource _closed;

            internal ClosableBackend(ITrackedSceneStreamingBackend inner)
            {
                _inner = inner;
                _closed = CancellationTokenSource.CreateLinkedTokenSource(inner.Closed);
            }

            public CancellationToken Closed => _closed.Token;

            internal void Close() => _closed.Cancel();

            public SceneOperation BeginAdd(string cellId, int priority) => _inner.BeginAdd(cellId, priority);

            public SceneOperation BeginRemove(string cellId) => _inner.BeginRemove(cellId);

            public UniTask RequestAdd(string cellId, int priority) => _inner.RequestAdd(cellId, priority);

            public UniTask RequestRemove(string cellId) => _inner.RequestRemove(cellId);

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);
        }
    }
}
