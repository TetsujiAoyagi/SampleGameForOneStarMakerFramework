#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        public IEnumerator ClassifiesEveryClosingRoute() => UniTask.ToCoroutine(async () =>
        {
            var sink = new FakeTelemetrySink();
            var previous = AppTelemetry.Level;
            AppTelemetry.AddSink(sink);
            AppTelemetry.Level = TelemetryLevel.Summary;
            try
            {
                await ObserveStableAndStoppedRoutes(sink);
                await ObserveRootRemovedStable(sink);
                await ObserveParentRemovalBeforeDeadline(sink);
                await ObserveParentRemovalAfterDeadlineWithoutView(sink);
                await ObserveParentRemovalWithViewPending(sink);
                await ObserveFailures(sink);
                await ObserveSiblingFailure(sink);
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
                Assert.That(sink.Records, Has.Count.EqualTo(1));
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
            await director.AddScene("StableRoute", null, CancellationToken.None);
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
            Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStable"), "AC4 c");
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
            Assert.That(row.Payload.Stage, Is.EqualTo("RemovedStable"), "AC4 d2 / P6");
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
                if (failInPreLoad)
                    Factory.OnCreated = scene => scene.PreLoadAction = _ =>
                        throw new InvalidOperationException("PreLoad failure");
                else
                    director.RootObjectsFactory = _ => throw new InvalidOperationException("Unity load failure");

                var outcome = await director.Add(identity).Outcome;
                Assert.That(outcome.End?.Reason, Is.EqualTo(SceneEndReason.Failed));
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
            var target = SceneTestHelper.CreateSceneResource("FailureTarget", LoadType.NecessaryAlways, parent);
            var sibling = SceneTestHelper.CreateSceneResource("FailureSibling", LoadType.NecessaryAlways, parent);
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
            SetClock(director);
            var siblingEntered = new UniTaskCompletionSource();
            var siblingRelease = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "FailureTarget")
                    scene.PreLoadAction = _ => throw new InvalidOperationException("target preload failed");
                if (scene.SceneResource.Identity == "FailureSibling")
                    scene.PreLoadAction = async _ =>
                    {
                        siblingEntered.TrySetResult();
                        await siblingRelease.Task;
                    };
            };
            try
            {
                var add = director.AddScene("FailureRoot", null, CancellationToken.None);
                await siblingEntered.Task;
                siblingRelease.TrySetResult();
                try { await add; } catch (InvalidOperationException) { }
                var targetRow = FindPeriod(sink, "FailureTarget");
                var siblingRow = FindPeriod(sink, "FailureSibling");
                Assert.That(targetRow.Payload.Stage, Is.EqualTo("Failed"));
                Assert.That(siblingRow.Payload.Stage, Is.EqualTo("Failed"), "AC4 g");
                Assert.That(targetRow.ElapsedMs, Is.GreaterThanOrEqualTo(0));
                Assert.That(siblingRow.ElapsedMs, Is.GreaterThanOrEqualTo(0));
                Assert.That(targetRow.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.Null);
                Assert.That(siblingRow.Payload.LoadProbe.LoadingAfterRemovalMicroseconds, Is.Null);
            }
            finally
            {
                siblingRelease.TrySetResult();
                Factory.OnCreated = null;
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
            director.TelemetryBuilders.LoadProbeCapture = () =>
            {
                var microseconds = queue.Count > 0 ? queue.Dequeue() : checked(next += 1_000);
                return new LoadProbeTelemetry.Point(UnitySessionCorrelationContext.SessionId,
                    microseconds, DateTime.UtcNow.Ticks, null);
            };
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
