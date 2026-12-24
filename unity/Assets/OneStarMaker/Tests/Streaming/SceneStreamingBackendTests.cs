#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// <see cref="SceneDirectorStreamingBackend"/> を実 Director の上で確かめる: 親を持つ backend は親の個体の下のセルだけを
    /// 出し・外し・読み、親が閉じた後の Add は拒否で終わって WorldStreamingController が観測する。セルの撤去の span は Verbose で書く。
    /// 木は World の下の OnDemand セル（Cell_x_y）。待ちはゲートとフレームの上限で行う。
    /// </summary>
    [TestFixture]
    public sealed partial class SceneStreamingBackendTests : SceneDirectorTestBase
    {
        private const string World = "World";
        private const int FrameLimit = 120;

        [UnityTest]
        public IEnumerator ObservedAndPlainAddsPreserveStopGate() => UniTask.ToCoroutine(async () =>
        {
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var director = SetupWorldWithCellGrid(2, 1, World);
            var realScenes = (IScenes)director;
            var parent = await Within(realScenes.Add(World).AsUniTask());
            AppTelemetry.AddSink(sink);
            try
            {
                foreach (var level in new[] { TelemetryLevel.Off, TelemetryLevel.Verbose })
                {
                    AppTelemetry.Level = level;
                    sink.ClearRecords();
                    var stopped = false;
                    using var accepted = realScenes.Events.Subscribe(evt =>
                    {
                        if (evt.Type == SceneEventType.StateChanged && evt.State == SceneState.PreLoading &&
                            evt.SceneIdentify == "Cell_0_0") stopped = true;
                    });
                    SceneRequest? first = null;
                    var scenes = new StreamingObservationTests.RequestScenes
                    {
                        AddRequest = identity => first = realScenes.AddChild(parent, identity),
                    };
                    var gates = new List<string>();
                    var rejection = new InvalidOperationException("stopped");
                    var backend = new SceneDirectorStreamingBackend(scenes, parent, identity =>
                    {
                        gates.Add(identity);
                        return stopped ? rejection : null;
                    });
                    var controller = new WorldStreamingController(StreamingCandidateFixtures.DenseGrid(2, 1, 100f),
                        StreamingCandidateFixtures.Settings(150, 250, 2), backend);
                    controller.Tick(StreamingCandidateFixtures.CellCenter(0, 0, 100f));
                    Assert.That(stopped, Is.True);
                    Assert.That(first!.Instance, Is.Not.Null);
                    CollectionAssert.AreEqual(new[] { "Cell_0_0", "Cell_1_0" }, gates);
                    CollectionAssert.AreEqual(new[] { "Cell_0_0" }, scenes.Adds);
                    Assert.That(scenes.FindCalls, Is.EqualTo(2));
                    if (level == TelemetryLevel.Verbose)
                        Assert.That(sink.Records.Single(r => r.Payload.Stage == "AddEnded"
                            && r.Payload.TargetIdentity == "Cell_1_0").Payload.StreamingStats.Outcome,
                            Is.EqualTo("GateRejected"));
                    else
                        Assert.That(sink.Records, Is.Empty);
                    await Within(first!.AsUniTask());
                    await Within(realScenes.Remove(first.Instance!).AsUniTask().AsUniTask());
                }
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [Test]
        public void AddTerminationFollowsTypedOutcome()
        {
            var cases = new[]
            {
                (SceneRequestStatus.Ready, (SceneEndReason?)null, SceneRejectReason.None, "Completed"),
                (SceneRequestStatus.Withdrawn, null, SceneRejectReason.None, "Canceled"),
                (SceneRequestStatus.NotReady, SceneEndReason.Withdrawn, SceneRejectReason.None, "Canceled"),
                (SceneRequestStatus.NotReady, SceneEndReason.Removed, SceneRejectReason.None, "RemovedBeforeReady"),
                (SceneRequestStatus.NotReady, SceneEndReason.ParentRemoved, SceneRejectReason.None, "ParentRemoved"),
                (SceneRequestStatus.NotReady, SceneEndReason.Failed, SceneRejectReason.None, "Failed"),
                (SceneRequestStatus.NotReady, SceneEndReason.ReleaseFailed, SceneRejectReason.None, "Failed"),
                (SceneRequestStatus.NotReady, SceneEndReason.DirectorClosed, SceneRejectReason.None, "Unknown"),
                (SceneRequestStatus.NotReady, (SceneEndReason)999, SceneRejectReason.None, "Unknown"),
                (SceneRequestStatus.NotReady, null, SceneRejectReason.None, "Unknown"),
                (SceneRequestStatus.Rejected, null, SceneRejectReason.ParentLeaving, "Rejected"),
                (SceneRequestStatus.Rejected, null, SceneRejectReason.ParentEnded, "Rejected"),
                (SceneRequestStatus.Rejected, null, SceneRejectReason.DirectorClosed, "Rejected"),
                (SceneRequestStatus.Rejected, null, SceneRejectReason.ReleaseFailed, "Rejected"),
            };
            var director = SetupSingleScene("Cell_0_0");
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(sink);
            try
            {
                foreach (var (status, end, rejection, expected) in cases)
                {
                    sink.ClearRecords();
                    var scenes = new StreamingObservationTests.RequestScenes
                    {
                        AddRequest = identity => StreamingObservationTests.MakeRequest(identity,
                            status == SceneRequestStatus.Rejected ? null : new SceneInstance(director, identity, 1),
                            status, end, rejection, end == SceneEndReason.Removed ? new Exception("cleanup") : null),
                    };
                    var controller = new WorldStreamingController(StreamingCandidateFixtures.DenseGrid(1, 1, 100f),
                        StreamingCandidateFixtures.Settings(), new SceneDirectorStreamingBackend(scenes));
                    controller.Tick(StreamingCandidateFixtures.CellCenter(0, 0, 100f));
                    var row = sink.Records.Single(r => r.Payload.Stage == "AddEnded");
                    Assert.That(row.Payload.StreamingStats.Outcome, Is.EqualTo(expected), $"{status} / {end} / {rejection}");
                }
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        }

        /// <summary>
        /// AC3: 親を持つ backend の IsLoaded は、名前の最新の世代の Parent が backend の親と同じ参照で IsAvailable の時だけ true。
        /// ロード中・Ready の前の Stable・閉じ始めた個体・同じ名前の親の次の世代の下の個体は false。親を持たない backend は IsAvailable で答える。
        /// </summary>
        [UnityTest]
        public IEnumerator IsLoaded_OnlyAvailableUnderOwnParent()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupWorldWithCellGrid(2, 1, World);
            var scenes = (IScenes)director;
            var unloadGates = UseUnloadGates(director);
            var w1 = await Within(scenes.Add(World).AsUniTask());
            var bound = new SceneDirectorStreamingBackend(scenes, w1);
            var unbound = new SceneDirectorStreamingBackend(director);
            const string cell = "Cell_0_0";

            // ロード中。
            var loadGate = new UniTaskCompletionSource();
            director.SceneLoadGates[cell] = loadGate;
            var stabledGate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == cell)
                {
                    created.StabledAction = () => stabledGate.Task;
                }
            };
            try
            {
                var add = bound.RequestAdd(cell, 0).Preserve();
                await WaitAsync(() => director.ContainsScene(cell) && director.GetSceneState(cell) == SceneState.Loading);
                Assert.That(bound.IsLoaded(cell), Is.False, "loading");
                Assert.That(unbound.IsLoaded(cell), Is.False, "loading (unbound)");

                // Stable で Ready の前（OnStabled を止める）。
                loadGate.TrySetResult();
                await WaitAsync(() => director.GetSceneState(cell) == SceneState.Stable);
                Assert.That(scenes.Find(cell)!.IsServicePublished, Is.True, "前提: service は公開されている");
                Assert.That(scenes.Find(cell)!.HasReachedReady, Is.False, "前提: Ready の前");
                Assert.That(bound.IsLoaded(cell), Is.False, "stable before ready");
                Assert.That(unbound.IsLoaded(cell), Is.False, "stable before ready (unbound)");

                stabledGate.TrySetResult();
                await Within(add);
                Assert.That(bound.IsLoaded(cell), Is.True, "ready under its own parent");
                Assert.That(unbound.IsLoaded(cell), Is.True, "ready (unbound)");

                // 閉じ始めた個体。
                var cellUnload = new UniTaskCompletionSource();
                unloadGates[cell] = cellUnload;
                var removal = scenes.Remove(scenes.Find(cell)!);
                Assert.That(bound.IsLoaded(cell), Is.False, "closing");
                Assert.That(unbound.IsLoaded(cell), Is.False, "closing (unbound)");
                cellUnload.TrySetResult();
                await Within(removal.AsUniTask().AsUniTask());
            }
            finally
            {
                loadGate.TrySetResult();
                stabledGate.TrySetResult();
                Factory.OnCreated = null;
            }

            // 同じ名前の親の次の世代の下の個体（名前の比較では区別できない配置）。
            await Within(scenes.Remove(w1).AsUniTask().AsUniTask());
            var w2 = await Within(scenes.Add(World).AsUniTask());
            Assert.That(w2, Is.Not.SameAs(w1), "前提: 親の次の世代");
            await Within(scenes.AddChild(w2, cell).AsUniTask());
            Assert.That(bound.IsLoaded(cell), Is.False, "under the next generation of the parent");
            Assert.That(new SceneDirectorStreamingBackend(scenes, w2).IsLoaded(cell), Is.True, "under its own parent (w2)");
            Assert.That(unbound.IsLoaded(cell), Is.True, "the unbound backend does not look at the parent");
        });

        /// <summary>
        /// AC4: 親を持つ backend の RequestAdd は親の下に AddChild（priority・Verbose）を、親を持たない backend は Add を出す。
        /// 親が閉じ始めた後の RequestAdd は拒否で終わり、WorldStreamingController が観測して in-flight を外す（未観測の例外は出ない）。
        /// </summary>
        [UnityTest]
        public IEnumerator RequestAdd_AfterParentClosing_IsRejectedAndObserved()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupWorldWithCellGrid(2, 1, World);
            var scenes = (IScenes)director;
            var unloadGates = UseUnloadGates(director);
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var worldUnload = new UniTaskCompletionSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var w1 = await Within(scenes.Add(World).AsUniTask());
                var bound = new SceneDirectorStreamingBackend(scenes, w1);
                var unbound = new SceneDirectorStreamingBackend(director);

                await Within(bound.RequestAdd("Cell_0_0", 7));
                Assert.That(scenes.Find("Cell_0_0")!.Parent, Is.SameAs(w1), "bound: AddChild under the parent");
                Assert.That(director.LastLoadPriorities["Cell_0_0"], Is.EqualTo(7), "bound: priority");
                await Within(unbound.RequestAdd("Cell_1_0", 3));
                Assert.That(scenes.Find("Cell_1_0")!.Parent, Is.SameAs(w1), "unbound: Add by name under the latest parent");
                Assert.That(director.LastLoadPriorities["Cell_1_0"], Is.EqualTo(3), "unbound: priority");
                var loads = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad
                                                    && (r.Payload.TargetIdentity == "Cell_0_0" || r.Payload.TargetIdentity == "Cell_1_0")).ToArray();
                Assert.That(loads, Is.Not.Empty);
                Assert.That(loads.All(r => r.Level == TelemetryLevel.Verbose), Is.True, "cell load spans are Verbose");
                await Within(bound.RequestRemove("Cell_0_0"));
                await Within(bound.RequestRemove("Cell_1_0"));

                // 親が閉じ始めた後。
                unloadGates[World] = worldUnload;
                var removal = scenes.Remove(w1);
                var rejected = await CaptureAsync(bound.RequestAdd("Cell_0_0", 0));
                Assert.That(rejected, Is.InstanceOf<SceneRequestRejectedException>(), "the Add after the parent closing");
                Assert.That(((SceneRequestRejectedException)rejected!).Reason, Is.EqualTo(SceneRejectReason.ParentLeaving).Or.EqualTo(SceneRejectReason.ParentEnded));

                var counting = new CountingBackend(bound);
                var candidates = StreamingCandidateFixtures.DenseGrid(2, 1, 100f);
                var controller = new WorldStreamingController(candidates, StreamingCandidateFixtures.Settings(1000f, 2000f, 4), counting);
                var focus = StreamingCandidateFixtures.CellCenter(0, 0, 100f);
                controller.Tick(focus);
                var issued = counting.AddCount;
                Assert.That(issued, Is.GreaterThan(0), "前提: Tick が Add を出した");
                await UniTask.Yield(PlayerLoopTiming.Update);
                controller.Tick(focus);
                Assert.That(counting.AddCount, Is.EqualTo(issued * 2), "the rejected Add was observed and left in-flight");
                Assert.That(scenes.Find("Cell_0_0"), Is.Null, "no cell under the closing parent");
                await UniTask.Yield(PlayerLoopTiming.Update);
                LogAssert.NoUnexpectedReceived();

                worldUnload.TrySetResult();
                await Within(removal.AsUniTask().AsUniTask());
            }
            finally
            {
                worldUnload.TrySetResult();
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        });

        /// <summary>
        /// AC17: backend の RequestRemove は撤去の span（SceneUnload）を全部の stage で Verbose で書く。
        /// (a) Ready → Completed、(b) 締切の前のロード中 → CancelRequested、(c) 締切の後・Ready の前 → Deferred と Ready の後の Completed、
        /// (d) Ready の公開の観測の最中 → Deferred と Completed、(e) (c) の後の options なしの Remove でも Completed は Verbose、
        /// (f) options なしの Remove は全部の stage で Summary、(g) 合流の AlreadyUnloading / AlreadyDeferred は Verbose。
        /// </summary>
        [UnityTest]
        public IEnumerator RequestRemove_WritesVerboseUnloadSpan()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupWorldWithCellGrid(3, 2, World);
            var scenes = (IScenes)director;
            var unloadGates = UseUnloadGates(director);
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var gates = new List<UniTaskCompletionSource>();
            UniTaskCompletionSource Gate()
            {
                var gate = new UniTaskCompletionSource();
                gates.Add(gate);
                return gate;
            }

            IDisposable? subscription = null;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var world = await Within(scenes.Add(World).AsUniTask());
                var backend = new SceneDirectorStreamingBackend(scenes, world);

                // (a) Ready のセル。
                await Within(backend.RequestAdd("Cell_0_0", 0));
                await Within(backend.RequestRemove("Cell_0_0"));
                await AssertStagesAsync(sink, "Cell_0_0", "(a)", ("Completed", TelemetryLevel.Verbose));

                // (b) 締切の前（PreLoad の窓）のロード中のセル。
                var preLoad = Gate();
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "Cell_1_0")
                    {
                        created.PreLoadAction = _ => preLoad.Task;
                    }
                };
                var addB = backend.RequestAdd("Cell_1_0", 0).Preserve();
                await WaitAsync(() => director.ContainsScene("Cell_1_0"));
                var removeB = backend.RequestRemove("Cell_1_0").Preserve();
                preLoad.TrySetResult();
                await Within(removeB);
                await CaptureAsync(addB);
                Factory.OnCreated = null;
                await AssertStagesAsync(sink, "Cell_1_0", "(b)", ("CancelRequested", TelemetryLevel.Verbose));

                // (c)・(e) 締切の後・Ready の前のセル。Deferred の後に options なしの Remove が来る。
                var loadC = Gate();
                director.SceneLoadGates["Cell_2_0"] = loadC;
                var addC = backend.RequestAdd("Cell_2_0", 0).Preserve();
                await WaitAsync(() => director.ContainsScene("Cell_2_0") && director.GetSceneState("Cell_2_0") == SceneState.Loading);
                var removeC = backend.RequestRemove("Cell_2_0").Preserve();
                var plainC = scenes.Remove(scenes.Find("Cell_2_0")!);
                loadC.TrySetResult();
                await Within(removeC);
                await Within(plainC.AsUniTask().AsUniTask());
                await CaptureAsync(addC);
                await AssertStagesAsync(sink, "Cell_2_0", "(c)(e)",
                    ("Deferred", TelemetryLevel.Verbose), ("Deferred", TelemetryLevel.Verbose), ("Completed", TelemetryLevel.Verbose));

                // (d)・(g) Ready の公開の観測の最中の Remove と、その後の合流（AlreadyDeferred）。
                subscription = scenes.Events.Subscribe(sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "Cell_0_1")
                    {
                        backend.RequestRemove("Cell_0_1").Forget();
                        scenes.Remove(sceneEvent.Instance!);
                    }
                });
                await CaptureAsync(backend.RequestAdd("Cell_0_1", 0));
                await WaitAsync(() => !director.ContainsScene("Cell_0_1"));
                subscription.Dispose();
                subscription = null;
                await AssertStagesAsync(sink, "Cell_0_1", "(d)(g)",
                    ("Deferred", TelemetryLevel.Verbose), ("AlreadyDeferred", TelemetryLevel.Verbose), ("Completed", TelemetryLevel.Verbose));

                // (f)・(g) options なしの Remove は Summary。撤去中への合流（AlreadyUnloading）は Verbose。
                await Within(backend.RequestAdd("Cell_1_1", 0));
                var unloadF = Gate();
                unloadGates["Cell_1_1"] = unloadF;
                var plainF = scenes.Remove(scenes.Find("Cell_1_1")!);
                var joinF = backend.RequestRemove("Cell_1_1").Preserve();
                unloadF.TrySetResult();
                await Within(plainF.AsUniTask().AsUniTask());
                await Within(joinF);
                await AssertStagesAsync(sink, "Cell_1_1", "(f)(g)",
                    ("AlreadyUnloading", TelemetryLevel.Verbose), ("Completed", TelemetryLevel.Summary));
            }
            finally
            {
                subscription?.Dispose();
                foreach (var gate in gates)
                {
                    gate.TrySetResult();
                }

                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        });

        /// <summary>
        /// そのセルの撤去の span の stage と水準を照合する。撤去の span は撤去の flow の最後（個体の終わりの公開の後）で閉じるので、
        /// 期待の件数に届くまでフレームを進めてから見る（上限を越えたら、その時点の記録で照合して失敗させる）。
        /// </summary>
        private static async UniTask AssertStagesAsync(FakeTelemetrySink sink, string cell, string scene, params (string Stage, TelemetryLevel Level)[] expected)
        {
            (string Stage, TelemetryLevel Level)[] Read() => sink.Records
                .Where(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.TargetIdentity == cell)
                .Select(r => (r.Payload.Stage, r.Level))
                .ToArray();
            for (var frame = 0; frame <= FrameLimit && Read().Length < expected.Length; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            // 余分な記録が遅れて来ないかを 1 フレーム見る。
            await UniTask.Yield(PlayerLoopTiming.Update);
            var records = Read();
            var actual = string.Join(", ", records.Select(r => r.Stage + ":" + r.Level));
            Assert.That(
                records.OrderBy(r => r.Stage, StringComparer.Ordinal).ThenBy(r => r.Level).ToArray(),
                Is.EqualTo(expected.OrderBy(r => r.Stage, StringComparer.Ordinal).ThenBy(r => r.Level).ToArray()),
                scene + ": " + actual);
        }

        private static Dictionary<string, UniTaskCompletionSource> UseUnloadGates(TestableSceneDirector director)
        {
            var gates = new Dictionary<string, UniTaskCompletionSource>(StringComparer.Ordinal);
            director.UnitySceneUnloadAction = id => gates.TryGetValue(id, out var gate) ? gate.Task : UniTask.CompletedTask;
            return gates;
        }

        private static async UniTask WaitAsync(Func<bool> condition)
        {
            for (var frame = 0; frame <= FrameLimit; frame++)
            {
                if (condition())
                {
                    return;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.Fail("not reached within " + FrameLimit + " frames");
        }

        private static async UniTask<Exception?> CaptureAsync(UniTask task)
        {
            try
            {
                await Within(task);
                return null;
            }
            catch (AssertionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        private static async UniTask Within(UniTask task)
        {
            task = task.Preserve();
            var winner = await UniTask.WhenAny(task, UniTask.DelayFrame(FrameLimit, PlayerLoopTiming.Update));
            Assert.That(winner, Is.EqualTo(0), "not completed within " + FrameLimit + " frames");
            await task;
        }

        private static async UniTask<T> Within<T>(UniTask<T> task)
        {
            var (completed, result) = await UniTask.WhenAny(task, UniTask.DelayFrame(FrameLimit, PlayerLoopTiming.Update));
            Assert.That(completed, Is.True, "not completed within " + FrameLimit + " frames");
            return result;
        }

        /// <summary>backend の呼び出しを数えて内側へ渡す。</summary>
        private sealed class CountingBackend : ISceneStreamingBackend
        {
            private readonly ISceneStreamingBackend _inner;

            internal CountingBackend(ISceneStreamingBackend inner)
            {
                _inner = inner;
            }

            internal int AddCount { get; private set; }

            public UniTask RequestAdd(string cellId, int priority)
            {
                AddCount++;
                return _inner.RequestAdd(cellId, priority);
            }

            public UniTask RequestRemove(string cellId) => _inner.RequestRemove(cellId);

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);
        }
    }
}
