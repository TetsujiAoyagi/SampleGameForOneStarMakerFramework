#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    public sealed class SceneLoadPeriodTests : SceneDirectorTestBase
    {
        [UnityTest]
        public IEnumerator Classifies_StableAndStopped() => Observe(ObserveStableAndStoppedRoutes);

        [UnityTest]
        public IEnumerator Classifies_RemovedWhileLoading() => Observe(ObserveRootRemovedStable);

        [UnityTest]
        public IEnumerator Classifies_ParentRemovedWhileChildPreLoads() => Observe(ObserveParentRemovalBeforeDeadline);

        [UnityTest]
        public IEnumerator Classifies_ParentRemovedWhileChildLoads() => Observe(ObserveParentRemovalAfterDeadlineWithoutView);

        [UnityTest]
        public IEnumerator Classifies_ParentRemovedWhileChildViewIsPending() => Observe(ObserveParentRemovalWithViewPending);

        [UnityTest]
        public IEnumerator Classifies_Failures() => Observe(ObserveFailures);

        [UnityTest]
        public IEnumerator Classifies_RemovedThenFailed() => Observe(ObserveRemovalThenFailure);

        [UnityTest]
        public IEnumerator Classifies_DirectorClosed() => Observe(ObserveDirectorShutdown);

        private IEnumerator Observe(Func<FakeTelemetrySink, UniTask> route) => UniTask.ToCoroutine(async () =>
        {
            var sink = new FakeTelemetrySink();
            var previous = AppTelemetry.Level;
            AppTelemetry.AddSink(sink);
            AppTelemetry.Level = TelemetryLevel.Summary;
            try
            {
                await route(sink);
            }
            finally
            {
                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        });

        [UnityTest]
        public IEnumerator RemovalTimeStartsAtFirstClosing() => UniTask.ToCoroutine(async () =>
        {
            var sink = new FakeTelemetrySink();
            var previous = AppTelemetry.Level;
            AppTelemetry.AddSink(sink);
            AppTelemetry.Level = TelemetryLevel.Summary;
            ResetDirector();
            var director = SetupSingleScene("RepeatedRemoval");
            SetClock(director, 1_000, 2_000, 4_000);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.PreLoadAction = async _ =>
            {
                entered.TrySetResult();
                await release.Task;
            };
            try
            {
                var request = director.Add("RepeatedRemoval");
                await entered.Task;
                var instance = request.Instance!;
                var firstRemoval = director.Remove(instance);
                var secondRemoval = director.Remove(instance);
                release.TrySetResult();
                await request.Outcome;
                await firstRemoval;
                await secondRemoval;
                var row = FindPeriod(sink, "RepeatedRemoval");
                Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStopped"));
                Assert.That(row.ElapsedMs, Is.EqualTo(3));
                Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.EqualTo(2_000));
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        });

        [UnityTest]
        public IEnumerator AncestorFailureIsFailedForEveryDescendant() => UniTask.ToCoroutine(async () =>
        {
            var sink = new FakeTelemetrySink();
            var previous = AppTelemetry.Level;
            AppTelemetry.AddSink(sink);
            AppTelemetry.Level = TelemetryLevel.Summary;
            try
            {
                await ObserveSiblingFailure(sink);
            }
            finally
            {
                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        });

        [Test]
        public void OffIsSilentAndSummaryNeedsNoVerbose()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Off;
                var off = new SceneTelemetry(new SceneTelemetry.Builders(), "off", 1, 2);
                off.OnLoadStarted();
                off.OnPhaseEnded(SceneState.Initializing, 0, SceneState.Stable);
                Assert.That(off.HasLoadPeriodStarted, Is.False);
                Assert.That(sink.Records, Is.Empty);

                AppTelemetry.Level = TelemetryLevel.Summary;
                var summary = new SceneTelemetry(new SceneTelemetry.Builders(), "summary", 3, 4);
                summary.OnLoadStarted();
                summary.OnPhaseEnded(SceneState.Initializing, 0, SceneState.Stable);
                Assert.That(sink.Records.Count, Is.EqualTo(1));
                Assert.That(sink.Records[0].Name, Is.EqualTo(TelemetryStartType.SceneLoadPeriod));
                Assert.That(sink.Records[0].Payload.Stage, Is.EqualTo("Stable"));
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        }

        private async UniTask ObserveStableAndStoppedRoutes(FakeTelemetrySink sink)
        {
            ResetDirector();
            var director = SetupSingleScene("StableRoute");
            SetClock(director, 10_000, 20_000);
            await director.Add("StableRoute");
            var stable = FindPeriod(sink, "StableRoute");
            Assert.That(stable.Payload.Stage, Is.EqualTo("Stable"));
            Assert.That(stable.ElapsedMs, Is.EqualTo(10));
            Assert.That(stable.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.Null);
            await director.Remove(director.GetCurrentInstance("StableRoute")!);
            Assert.That(sink.Records.Count(row => row.Name == TelemetryStartType.SceneLoadPeriod &&
                row.Payload.TargetIdentity == "StableRoute"), Is.EqualTo(1),
                "AC4 a/f: stable without removal; a later Remove does not emit a second row.");

            ResetDirector();
            sink.ClearRecords();
            director = SetupSingleScene("RemovedRoute");
            SetClock(director, 100_000, 200_000, 250_000);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.PreLoadAction = async _ =>
            {
                entered.TrySetResult();
                await release.Task;
            };
            try
            {
                var request = director.Add("RemovedRoute");
                await entered.Task;
                var removal = director.Remove(request.Instance!);
                release.TrySetResult();
                await request.Outcome;
                await removal;
                var removed = FindPeriod(sink, "RemovedRoute");
                Assert.That(removed.Payload.Stage, Is.EqualTo("RemovedStopped"));
                Assert.That(removed.ElapsedMs, Is.EqualTo(150));
                Assert.That(removed.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.EqualTo(50_000));
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
            }
        }

        private async UniTask ObserveRootRemovedStable(FakeTelemetrySink sink)
        {
            ResetDirector();
            sink.ClearRecords();
            var director = SetupSingleScene("LateRoot");
            SetClock(director);
            var physicalLoad = new UniTaskCompletionSource();
            director.SceneLoadGates["LateRoot"] = physicalLoad;
            var request = director.Add("LateRoot");
            await UniTask.WaitUntil(() => director.GetSceneState("LateRoot") == SceneState.Loading);
            var removal = director.Remove(request.Instance!);
            physicalLoad.TrySetResult();
            await removal;
            await request.Outcome;
            var row = FindPeriod(sink, "LateRoot");
            Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStopped"), "the removal takes effect after the started load; Ready is not reached");
            Assert.That(row.ElapsedMs, Is.EqualTo(2));
            Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.EqualTo(1_000));
        }

        private async UniTask ObserveParentRemovalBeforeDeadline(FakeTelemetrySink sink)
        {
            ResetDirector();
            sink.ClearRecords();
            var director = SetupParentChild("EarlyParent", "EarlyChild", LoadType.OnDemand);
            SetClock(director);
            var scenes = (IScenes)director;
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "EarlyChild")
                    scene.PreLoadAction = async _ =>
                    {
                        entered.TrySetResult();
                        await release.Task;
                    };
            };
            try
            {
                var parent = await scenes.Add("EarlyParent");
                var child = scenes.AddChild(parent, "EarlyChild");
                await entered.Task;
                var removal = scenes.Remove(parent);
                release.TrySetResult();
                await removal;
                await child.Outcome;
                var row = FindPeriod(sink, "EarlyChild");
                Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStopped"), "AC4 d1");
                Assert.That(row.ElapsedMs, Is.EqualTo(2));
                Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.EqualTo(1_000));
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
            }
        }

        private async UniTask ObserveParentRemovalAfterDeadlineWithoutView(FakeTelemetrySink sink)
        {
            ResetDirector();
            sink.ClearRecords();
            var director = SetupParentChild("DeadlineParent", "DeadlineChild", LoadType.OnDemand);
            SetClock(director);
            var scenes = (IScenes)director;
            var parent = await scenes.Add("DeadlineParent");
            var physicalLoad = new UniTaskCompletionSource();
            director.SceneLoadGates["DeadlineChild"] = physicalLoad;
            var child = scenes.AddChild(parent, "DeadlineChild");
            await UniTask.WaitUntil(() => director.GetSceneState("DeadlineChild") == SceneState.Loading);
            var removal = scenes.Remove(parent);
            physicalLoad.TrySetResult();
            await removal;
            await child.Outcome;
            var row = FindPeriod(sink, "DeadlineChild");
            Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStopped"), "the parent's removal takes effect after the child's started load");
            Assert.That(row.ElapsedMs, Is.EqualTo(2));
            Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.EqualTo(1_000));
        }

        private async UniTask ObserveParentRemovalWithViewPending(FakeTelemetrySink sink)
        {
            ResetDirector();
            sink.ClearRecords();
            var director = SetupParentChild("ViewParent", "ViewChild", LoadType.OnDemand);
            SetClock(director);
            var scenes = (IScenes)director;
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            GameObject? viewRoot = null;
            director.RootObjectsFactory = identity =>
            {
                if (identity != "ViewChild") return Array.Empty<GameObject>();
                viewRoot = new GameObject("LoadPeriodViewGate");
                var view = viewRoot.AddComponent<LoadPeriodGateView>();
                view.Entered = entered;
                view.Release = release;
                return new[] { viewRoot };
            };
            try
            {
                var parent = await scenes.Add("ViewParent");
                var child = scenes.AddChild(parent, "ViewChild");
                await entered.Task;
                Assert.That(director.GetSceneState("ViewChild"), Is.EqualTo(SceneState.Initializing));
                var removal = scenes.Remove(parent);
                await removal;
                release.TrySetResult();
                await child.Outcome;
                var row = FindPeriod(sink, "ViewChild");
                Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStopped"), "AC4 d3");
                Assert.That(row.ElapsedMs, Is.EqualTo(2));
                Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.EqualTo(1_000));
            }
            finally
            {
                release.TrySetResult();
                director.RootObjectsFactory = null;
                if (viewRoot != null) UnityEngine.Object.DestroyImmediate(viewRoot);
            }
        }

        private async UniTask ObserveFailures(FakeTelemetrySink sink)
        {
            ResetDirector();
            sink.ClearRecords();
            foreach (var failInPreLoad in new[] { true, false })
            {
                Factory.OnCreated = null;
                var identity = failInPreLoad ? "PreLoadFailure" : "UnityLoadFailure";
                var director = SetupSingleScene(identity);
                SetClock(director);
                var fault = new InvalidOperationException(failInPreLoad ? "PreLoad failure" : "Unity load failure");
                if (failInPreLoad)
                    Factory.OnCreated = scene => scene.PreLoadAction = _ => UniTask.FromException(fault);
                else
                    director.RootObjectsFactory = _ => throw fault;

                LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
                var outcome = await director.Add(identity).Outcome;
                Assert.That(outcome.End?.Reason, Is.EqualTo(SceneEndReason.Failed));
                Assert.That(outcome.End?.Failure, Is.SameAs(fault));
                var row = FindPeriod(sink, identity);
                Assert.That(row.Payload.Stage, Is.EqualTo("Failed"), "AC4 e");
                Assert.That(row.ElapsedMs, Is.GreaterThan(0));
                Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.Null);
                director.Dispose();
            }
        }

        private async UniTask ObserveSiblingFailure(FakeTelemetrySink sink)
        {
            ResetDirector();
            var parent = SceneTestHelper.CreateSceneResource("FailureRoot");
            var target = SceneTestHelper.CreateSceneResource("FailureTarget", LoadType.IncrementalAlways, parent);
            var sibling = SceneTestHelper.CreateSceneResource("FailureSibling", LoadType.IncrementalAlways, parent);
            SceneTestHelper.AddChild(parent, target);
            SceneTestHelper.AddChild(parent, sibling);
            CreatedSOs.Add(parent);
            CreatedSOs.Add(target);
            CreatedSOs.Add(sibling);
            Map = SceneTestHelper.CreateSceneResourceMap(parent, target, sibling);
            CreatedSOs.Add(Map);
            var director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            Director = director;
            sink.ClearRecords();
            long now = 1_000;
            SetClock(director, () => now);
            var nativeGate = new UniTaskCompletionSource();
            director.SceneLoadGates["FailureRoot"] = nativeGate;
            var fault = new InvalidOperationException("ancestor Unity load failed");
            director.RootObjectsFactory = id => id == "FailureRoot" ? throw fault : Array.Empty<GameObject>();
            try
            {
                var rootRequest = director.Add("FailureRoot");
                await UniTask.WaitUntil(() => director.GetSceneState("FailureRoot") == SceneState.Loading);
                Assert.That(director.GetSceneState("FailureTarget"), Is.EqualTo(SceneState.PreLoaded));
                Assert.That(director.GetSceneState("FailureSibling"), Is.EqualTo(SceneState.PreLoaded));
                var targetRequest = director.Add("FailureTarget");
                var siblingRequest = director.Add("FailureSibling");
                Assert.That(targetRequest.Status, Is.EqualTo(SceneRequestStatus.Pending));
                Assert.That(siblingRequest.Status, Is.EqualTo(SceneRequestStatus.Pending));
                Assert.That(targetRequest.Instance!.Parent, Is.SameAs(rootRequest.Instance));
                Assert.That(siblingRequest.Instance!.Parent, Is.SameAs(rootRequest.Instance));
                Assert.That(targetRequest.Instance, Is.Not.SameAs(siblingRequest.Instance));

                now = 5_000;
                LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
                nativeGate.TrySetResult();
                var root = await rootRequest.Outcome;
                Assert.That(root.End?.Reason, Is.EqualTo(SceneEndReason.Failed));
                Assert.That(root.End?.Failure, Is.SameAs(fault));
                foreach (var request in new[] { targetRequest, siblingRequest })
                {
                    var outcome = await request.Outcome;
                    Assert.That(outcome.End?.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
                    var row = FindPeriod(sink, request.Identity);
                    Assert.That(row.Payload.InstanceSequence, Is.EqualTo(request.Instance!.Sequence));
                    Assert.That(row.Payload.Stage, Is.EqualTo("Failed"), "AC4 g: " + request.Identity);
                    Assert.That(row.ElapsedMs, Is.EqualTo(4));
                    Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.Null);
                }
            }
            finally
            {
                nativeGate.TrySetResult();
            }
        }

        private async UniTask ObserveRemovalThenFailure(FakeTelemetrySink sink)
        {
            ResetDirector();
            sink.ClearRecords();
            const string identity = "RemovedBeforeFault";
            var director = SetupSingleScene(identity);
            long now = 1_000;
            SetClock(director, () => now);
            var loadedEntered = new UniTaskCompletionSource();
            var loadedRelease = new UniTaskCompletionSource();
            var cleanupEntered = new UniTaskCompletionSource();
            var cleanupRelease = new UniTaskCompletionSource();
            var fault = new InvalidOperationException("load failed after explicit removal");
            Factory.OnCreated = scene => scene.LoadedAction = async _ =>
            {
                loadedEntered.TrySetResult();
                await loadedRelease.Task;
                throw fault;
            };
            director.UnitySceneUnloadAction = _ =>
            {
                cleanupEntered.TrySetResult();
                return cleanupRelease.Task;
            };

            try
            {
                var request = director.Add(identity);
                await loadedEntered.Task;
                now = 2_000;
                var removal = director.Remove(request.Instance!);
                Assert.That(request.Instance!.IsClosing, Is.True);

                now = 4_000;
                LogAssert.Expect(LogType.Warning, new Regex("Late failure: OnLoadedImpl of " + identity + " .*" + fault.Message, RegexOptions.Singleline));
                loadedRelease.TrySetResult();
                await cleanupEntered.Task;
                // The native release is still blocked when the load period has already ended.
                Assert.That(removal.IsSettled, Is.False);
                var row = FindPeriod(sink, identity);
                Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStopped"));
                Assert.That(row.ElapsedMs, Is.EqualTo(3));
                Assert.That(row.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.EqualTo(2_000));

                now = 20_000;
                cleanupRelease.TrySetResult();
                // 外した後の失敗は結果を変えない（警告に 1 回出る）。
                Assert.That((await removal).Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That((await request.Outcome).End?.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(FindPeriod(sink, identity).ElapsedMs, Is.EqualTo(3));
            }
            finally
            {
                loadedRelease.TrySetResult();
                cleanupRelease.TrySetResult();
                Factory.OnCreated = null;
            }
        }

        private async UniTask ObserveDirectorShutdown(FakeTelemetrySink sink)
        {
            ResetDirector();
            sink.ClearRecords();
            const string identity = "ClosedDuringLoad";
            var director = SetupSingleScene(identity);
            var clockReads = 0;
            SetClock(director, () => 1_000 * ++clockReads);
            var nativeGate = new UniTaskCompletionSource();
            director.SceneLoadGates[identity] = nativeGate;
            try
            {
                var request = director.Add(identity);
                await UniTask.WaitUntil(() => director.GetSceneState(identity) == SceneState.Loading);
                Assert.That(clockReads, Is.EqualTo(1));

                director.Dispose();
                nativeGate.TrySetResult();
                Assert.That((await request.Outcome).End?.Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
                Assert.That(sink.Records.Any(row => row.Name == TelemetryStartType.SceneLoadPeriod), Is.False);
                Assert.That(clockReads, Is.EqualTo(1), "Shutdown must discard the incomplete period");
            }
            finally
            {
                nativeGate.TrySetResult();
            }
        }

        private void ResetDirector()
        {
            Director?.Dispose();
            Factory.OnCreated = null;
            Director = null!;
        }

        private static void SetClock(TestableSceneDirector director, params long[] values)
        {
            var queue = new Queue<long>(values);
            var next = values.Length == 0 ? 0 : values[values.Length - 1];
            long ReadClock() => queue.Count > 0 ? queue.Dequeue() : checked(next += 1_000);
            SetClock(director, ReadClock);
        }

        private static void SetClock(TestableSceneDirector director, Func<long> readClock)
        {
            director.TelemetryBuilders.LoadProbeClosingClock = readClock;
            director.TelemetryBuilders.LoadProbeCapture = () => new LoadProbeTelemetry.Point(
                UnitySessionCorrelationContext.SessionId, readClock(), DateTime.UtcNow.Ticks, null);
        }

        private static TelemetryRecord FindPeriod(FakeTelemetrySink sink, string identity)
            => sink.Records.Single(row => row.Name == TelemetryStartType.SceneLoadPeriod &&
                row.Payload.TargetIdentity == identity);

        private sealed class LoadPeriodGateView : UIView
        {
            internal UniTaskCompletionSource Entered = null!;
            internal UniTaskCompletionSource Release = null!;

            public override UniTask ViewIn(CancellationToken ct)
            {
                Entered.TrySetResult();
                return Release.Task;
            }
        }
    }
}
