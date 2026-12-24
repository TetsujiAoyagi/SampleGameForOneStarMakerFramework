#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using OneStarMaker.Tests.Foundation;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    [TestFixture]
    public partial class SceneDirectorTelemetryTests : SceneDirectorTestBase
    {
        private sealed class ThrowingDisplay : ILoadingDisplay
        {
            public bool CancelShow;
            public bool FailShow;
            public readonly List<string> Calls = new();
            public bool FailHide;
            public async UniTask Show(LoadingDisplayType type, CancellationToken ct)
            {
                Calls.Add("Show");
                if (FailShow) throw new InvalidOperationException("show failure");
                if (CancelShow) { await UniTask.WaitUntilCanceled(ct); ct.ThrowIfCancellationRequested(); }
            }
            public UniTask Hide(CancellationToken ct)
            {
                Calls.Add("Hide");
                if (FailHide) throw new InvalidOperationException("hide failure");
                return UniTask.CompletedTask;
            }
        }

        private sealed class GatedFailingDisplay : ILoadingDisplay
        {
            public readonly UniTaskCompletionSource Entered = new();
            public readonly UniTaskCompletionSource Release = new();
            public readonly Exception Failure = new InvalidOperationException("show failure");
            public async UniTask Show(LoadingDisplayType type, CancellationToken ct)
            {
                Entered.TrySetResult();
                await Release.Task;
                throw Failure;
            }
            public UniTask Hide(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class ThrowingSink : ITelemetrySink
        {
            public void Write(in TelemetryRecord record) => throw new InvalidOperationException("sink failure");
            public void Flush() { }
            public void Dispose() { }
        }

        private sealed class ZeroThresholdProvider : IConfigProvider
        {
            public void Load(Dictionary<string, string> values) { values["telemetry:thresholds:sceneLoadMs"] = "0"; values["telemetry:thresholds:memoryDeltaMb"] = "1000000000"; }
        }

        private sealed class AdvancingClock : ITelemetryClock
        {
            private long _tick;
            public long UtcTicks => DateTime.UtcNow.Ticks;
            public long Timestamp => Interlocked.Increment(ref _tick);
            public long Frequency => 1000;
        }

        private static UniTask WithAdvancingClock(Func<UniTask> start)
        {
            using (TelemetryClock.Override(new AdvancingClock())) return start();
        }

        [Test]
        public void AdvancingClock_TriggersAlertWhenFinishIsReached()
        {
            var oldLevel = AppTelemetry.Level;
            var oldThresholds = AppTelemetry.Thresholds;
            var alerts = 0;
            void OnAlert(string message) { if (message.Contains("SceneLoad took")) alerts++; }
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(new IConfigProvider[] { new ZeroThresholdProvider() }));
                AppTelemetry.AlertStream.AlertRaised += OnAlert;
                TelemetrySpan? span;
                using (TelemetryClock.Override(new AdvancingClock())) span = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                Assert.Greater(AppTelemetry.FinishSpan(span, default), 0);
                Assert.AreEqual(1, alerts);
            }
            finally
            {
                AppTelemetry.AlertStream.AlertRaised -= OnAlert;
                AppTelemetry.Thresholds = oldThresholds;
                AppTelemetry.Level = oldLevel;
            }
        }
        private sealed class MemoryThresholdProvider : IConfigProvider
        {
            public void Load(Dictionary<string, string> values) => values["telemetry:thresholds:memoryDeltaMb"] = "-1000000";
        }

        [UnityTest]
        public IEnumerator HideFailure_IsNotReplacedByAlertException()
            => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();
            Director.Dispose();
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement, new ThrowingDisplay { FailHide = true });
            var previousLevel = AppTelemetry.Level;
            var previousThresholds = AppTelemetry.Thresholds;
            void ThrowAlert(string _) => throw new ArgumentException("alert failure");
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(new IConfigProvider[] { new ZeroThresholdProvider() }));
                AppTelemetry.AlertStream.AlertRaised += ThrowAlert;
                try { await WithAdvancingClock(() => Director.AddScene("TestScene", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen)); Assert.Fail("Hide must throw"); }
                catch (InvalidOperationException ex) { Assert.AreEqual("hide failure", ex.Message); }
            }
            finally
            {
                AppTelemetry.AlertStream.AlertRaised -= ThrowAlert;
                AppTelemetry.Thresholds = previousThresholds;
                AppTelemetry.Level = previousLevel;
            }
        });

        [UnityTest]
        public IEnumerator ShowFailure_DoesNotNotifyOrRecord()
            => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();
            Director.Dispose();
            var display = new ThrowingDisplay { FailShow = true };
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement, display);
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            var thresholds = AppTelemetry.Thresholds;
            var alerts = 0;
            void OnAlert(string _) => alerts++;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(new IConfigProvider[] { new ZeroThresholdProvider() }));
                AppTelemetry.AddSink(sink);
                AppTelemetry.AlertStream.AlertRaised += OnAlert;
                try { await WithAdvancingClock(() => Director.AddScene("TestScene", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen)); Assert.Fail("Show must throw"); }
                catch (InvalidOperationException ex) { Assert.AreEqual("show failure", ex.Message); }
                // Show を始めたら、Show が投げても Hide を 1 回試みる。
                CollectionAssert.AreEqual(new[] { "Show", "Hide" }, display.Calls);
                Assert.AreEqual(0, alerts);
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneLoad));
            }
            finally
            {
                AppTelemetry.AlertStream.AlertRaised -= OnAlert;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Thresholds = thresholds;
                AppTelemetry.Level = level;
            }
        });

        [UnityTest]
        public IEnumerator UnloadDisplayFailures_RecordFailed()
            => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();
            Director.Dispose();
            var display = new ThrowingDisplay();
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement, display);
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                await Director.AddScene("TestScene", null, CancellationToken.None);
                display.FailShow = true;
                try { await Director.UnloadScene("TestScene", loadingDisplay: LoadingDisplayType.BlackScreen); Assert.Fail("Show must throw"); }
                catch (InvalidOperationException ex) { Assert.AreEqual("show failure", ex.Message); }
                display.FailShow = false;
                display.FailHide = true;
                try { await Director.UnloadScene("TestScene", loadingDisplay: LoadingDisplayType.BlackScreen); Assert.Fail("Hide must throw"); }
                catch (InvalidOperationException ex) { Assert.AreEqual("hide failure", ex.Message); }
                Assert.AreEqual(2, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Failed" && !r.IsSuccess));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = level; }
        });

        [UnityTest]
        public IEnumerator HideInFinallyFailure_StopsBeforeLinkedTokenDisposal()
            => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();
            Director.Dispose();
            var display = new ThrowingDisplay { FailHide = true };
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement, display);
            using var outer = new CancellationTokenSource();
            var linkedToken = CancellationToken.None;
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            var thresholds = AppTelemetry.Thresholds;
            var alerts = 0;
            void OnAlert(string _) => alerts++;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(new IConfigProvider[] { new ZeroThresholdProvider() }));
                AppTelemetry.AddSink(sink);
                AppTelemetry.AlertStream.AlertRaised += OnAlert;
                Factory.OnCreated = scene => scene.PreLoadAction = ct =>
                {
                    linkedToken = ct;
                    throw new ArgumentException("body failure");
                };
                // 本体（PreLoad）と Hide が両方投げたら、本体の元の例外を投げ、Hide の例外は 1 回ログする（元の例外を隠さない）。
                var hideLogs = 0;
                void OnLog(string condition, string stackTrace, UnityEngine.LogType type)
                {
                    if (condition.Contains("hide failure"))
                    {
                        hideLogs++;
                    }
                }

                UnityEngine.Application.logMessageReceived += OnLog;
                LogAssert.ignoreFailingMessages = true;
                try
                {
                    try { await WithAdvancingClock(() => Director.AddScene("TestScene", null, outer.Token, loadingDisplay: LoadingDisplayType.BlackScreen)); Assert.Fail("the body failure must throw"); }
                    catch (ArgumentException ex) { Assert.AreEqual("body failure", ex.Message); }
                }
                finally
                {
                    UnityEngine.Application.logMessageReceived -= OnLog;
                }

                Assert.AreEqual(1, hideLogs, "the Hide failure is logged once");
                CollectionAssert.AreEqual(new[] { "Show", "Hide" }, display.Calls);
                Assert.AreEqual(0, alerts);
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneLoad));
                Assert.IsTrue(linkedToken.CanBeCanceled);
                outer.Cancel();
                Assert.IsTrue(linkedToken.IsCancellationRequested, "linked CTS was not disposed after Hide threw");
            }
            finally
            {
                AppTelemetry.AlertStream.AlertRaised -= OnAlert;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Thresholds = thresholds;
                AppTelemetry.Level = level;
            }
        });

        [UnityTest]
        public IEnumerator FailedShow_RecordsOnlyFailedJoin()
            => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();
            Director.Dispose();
            var display = new GatedFailingDisplay();
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement, display);
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var first = Director.AddScene("TestScene", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen);
                await display.Entered.Task;
                var joined = Director.AddScene("TestScene", null, CancellationToken.None);
                display.Release.TrySetResult();
                try { await first; Assert.Fail("first must throw"); }
                catch (InvalidOperationException ex) { Assert.AreSame(display.Failure, ex); }
                try { await joined; Assert.Fail("join must throw"); }
                catch (InvalidOperationException ex) { Assert.AreSame(display.Failure, ex); }
                var records = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad).ToArray();
                Assert.AreEqual(1, records.Length);
                Assert.AreEqual("Joined", records[0].Payload.Stage);
                Assert.IsFalse(records[0].IsSuccess);
            }
            finally { display.Release.TrySetResult(); AppTelemetry.RemoveSink(sink); AppTelemetry.Level = level; }
        });

        [UnityTest]
        public IEnumerator MemoryAlertFailure_PreventsLoadAndUnloadRecords()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            var thresholds = AppTelemetry.Thresholds;
            var expected = new InvalidOperationException("memory alert");
            var alerts = 0;
            void ThrowAlert(string message) { alerts++; throw expected; }
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(new IConfigProvider[] { new MemoryThresholdProvider() }));
                AppTelemetry.AlertStream.AlertRaised += ThrowAlert;
                try { await director.AddScene("TestScene", null, CancellationToken.None); Assert.Fail("alert must throw"); }
                catch (InvalidOperationException ex) { Assert.AreSame(expected, ex); }
                Assert.AreEqual(1, alerts);
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneLoad));
                try { await director.UnloadScene("TestScene"); Assert.Fail("alert must throw"); }
                catch (InvalidOperationException ex) { Assert.AreSame(expected, ex); }
                Assert.AreEqual(2, alerts);
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload));
            }
            finally
            {
                AppTelemetry.AlertStream.AlertRaised -= ThrowAlert;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Thresholds = thresholds;
                AppTelemetry.Level = level;
            }
        });

        [UnityTest]
        public IEnumerator BodyFailure_UsesCapturedClockForAlertAndZeroControl()
            => UniTask.ToCoroutine(async () =>
        {
            await RunBodyFailureClockCase(true);
            await RunBodyFailureClockCase(false);
        });

        private async UniTask RunBodyFailureClockCase(bool positive)
        {
            var identity = positive ? "ClockPositive" : "ClockZero";
            var director = SetupSingleScene(identity);
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            var thresholds = AppTelemetry.Thresholds;
            var bodyFailure = new InvalidOperationException("body failure");
            var alertFailure = new ArgumentException("span alert");
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            var completed = new UniTaskCompletionSource();
            var clock = new FakeSpanClock();
            Exception? observed = null;
            Exception? thrownByBody = null;
            var alerts = new List<string>();
            void ThrowAlert(string message) { alerts.Add(message); throw alertFailure; }
            async UniTask Observe(UniTask operation)
            {
                try { await operation; }
                catch (Exception ex) { observed = ex; }
                finally { completed.TrySetResult(); }
            }
            var started = false;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(new IConfigProvider[] { new ZeroThresholdProvider() }));
                AppTelemetry.AddSink(sink);
                AppTelemetry.AlertStream.AlertRaised += ThrowAlert;
                Factory.OnCreated = scene => scene.LoadedAction = async _ =>
                {
                    entered.TrySetResult();
                    await release.Task;
                    thrownByBody = bodyFailure;
                    throw bodyFailure;
                };
                UniTask operation;
                using (TelemetryClock.Override(clock)) operation = director.AddScene(identity, null, CancellationToken.None);
                started = true;
                Observe(operation).Forget();
                Assert.AreEqual(1, clock.Reads, "the target span captured the clock synchronously");
                var first = await UniTask.WhenAny(entered.Task, completed.Task);
                Assert.AreEqual(0, first, "operation completed before entering the body gate");
                clock.Tick = positive ? 101 : 100;
                release.TrySetResult();
                await completed.Task;
                Assert.AreSame(bodyFailure, thrownByBody);
                var records = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.TargetIdentity == identity).ToArray();
                if (positive)
                {
                    Assert.AreSame(alertFailure, observed);
                    Assert.AreEqual(1, alerts.Count);
                    StringAssert.Contains("SceneLoad took", alerts[0]);
                    Assert.AreEqual(0, records.Length);
                }
                else
                {
                    Assert.AreSame(bodyFailure, observed);
                    Assert.AreEqual(0, alerts.Count);
                    Assert.AreEqual(1, records.Length);
                    Assert.AreEqual("Failed", records[0].Payload.Stage);
                    Assert.IsFalse(records[0].IsSuccess);
                    Assert.AreEqual(0, records[0].ElapsedMs);
                }
            }
            finally
            {
                release.TrySetResult();
                if (started) await completed.Task;
                AppTelemetry.AlertStream.AlertRaised -= ThrowAlert;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Thresholds = thresholds;
                AppTelemetry.Level = level;
                director.Dispose();
            }
        }
        [UnityTest]
        public IEnumerator ThrowingSink_DoesNotInterruptSceneLifecycle()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new ThrowingSink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
                await director.UnloadScene("TestScene");
                Assert.IsFalse(director.ContainsScene("TestScene"));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator ShowCancellation_PropagatesWithoutRecord()
            => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();
            Director.Dispose();
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement, new ThrowingDisplay { CancelShow = true });
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            using var cts = new CancellationTokenSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var task = Director.AddScene("TestScene", null, cts.Token, loadingDisplay: LoadingDisplayType.BlackScreen);
                cts.Cancel();
                try { await task; Assert.Fail("Cancellation must propagate"); }
                catch (OperationCanceledException) { }
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneLoad));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator HideFailure_PropagatesWithoutRecord()
            => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();
            Director.Dispose();
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement, new ThrowingDisplay { FailHide = true });
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                try { await Director.AddScene("TestScene", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen); Assert.Fail("Hide must throw"); }
                catch (InvalidOperationException ex) { Assert.AreEqual("hide failure", ex.Message); }
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneLoad));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });
        [Test]
        public void SceneTelemetry_WritesLifecycleWithoutInventedFlatValues()
        {
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                SceneTelemetry.Write(new SceneTelemetry.Builders(), TelemetryStartType.SceneLoad, "TestScene",
                    new SceneTelemetry.Observation(SceneLoadOutcome.Joined.ToString(), 2.5, 10, 20), true, TelemetryLevel.Summary);
                var record = sink.Records.Single();
                Assert.AreEqual(TelemetryKind.Span, record.Kind);
                Assert.AreEqual(TelemetryPayloadShape.Lifecycle, record.Payload.Shape);
                Assert.AreEqual("TestScene", record.Payload.TargetIdentity);
                Assert.AreEqual("Joined", record.Payload.Stage);
                Assert.IsNull(record.Tags);
                Assert.AreEqual(-1, record.ParentSpanId);
                Assert.AreEqual(-1, record.MetadataValue.SceneFrom);
                Assert.AreEqual(-1, record.MetadataValue.CameraViewId);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        }
        [UnityTest]
        public IEnumerator StableMarkerBindsExactInstanceBeforeReady() => UniTask.ToCoroutine(async () =>
        {
            const string identity = "TestScene";
            var director = SetupParentChild("Parent", identity, LoadType.OnDemand);
            var scenes = (IScenes)director;
            var parent = await scenes.Add("Parent");
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var onLoaded = new UniTaskCompletionSource();
            var onStabled = new UniTaskCompletionSource();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            GameObject? viewRoot = null;
            Factory.OnCreated = scene =>
            {
                scene.LoadedAction = _ => onLoaded.Task;
                scene.StabledAction = () => onStabled.Task;
            };
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(sink);
            try
            {
                var request = scenes.AddChild(parent, identity);
                Assert.That(request.Instance, Is.Not.Null);
                Assert.That(sink.Records.Any(r => r.Payload.StreamingStats.DirectorObservationId.HasValue), Is.False);
                onLoaded.TrySetResult();
                for (var i = 0; i < 120 && !director.IsSceneStable(identity); i++)
                    await UniTask.Yield(PlayerLoopTiming.Update);
                Assert.That(director.IsSceneStable(identity), Is.True);
                Assert.That(request.Instance!.HasReachedReady, Is.False);
                var stable = sink.Records.Single(r => r.Payload.StreamingStats.DirectorObservationId.HasValue);
                Assert.That(stable.Name, Is.EqualTo(TelemetryStartType.ScenePhase));
                Assert.That(stable.Payload.Stage, Is.EqualTo("Initializing"));
                Assert.That(stable.Payload.InstanceSequence, Is.EqualTo(request.Instance.Sequence));
                Assert.That(stable.Payload.StreamingStats.DirectorObservationId, Is.EqualTo(director.DirectorObservationId));
                Assert.That(stable.Payload.StreamingStats.ObservationMicroseconds, Is.Not.Null);
                var joined = scenes.AddChild(parent, identity);
                Assert.That(joined.Instance, Is.SameAs(request.Instance), "Stable before Ready still admits a join");
                onStabled.TrySetResult();
                await request;
                await joined;
                Assert.That(sink.Records.Count(r => r.Payload.StreamingStats.DirectorObservationId.HasValue), Is.EqualTo(1));

                await scenes.Remove(request.Instance!);
                Factory.OnCreated = null;
                director.RootObjectsFactory = _ =>
                {
                    viewRoot = new GameObject("InitializingView");
                    var view = viewRoot.AddComponent<InitializingGateView>();
                    view.Entered = viewInEntered;
                    view.Release = viewInRelease;
                    return new[] { viewRoot };
                };
                var removed = scenes.AddChild(parent, identity);
                var entered = await UniTask.WhenAny(viewInEntered.Task, UniTask.DelayFrame(120, PlayerLoopTiming.Update));
                Assert.That(entered, Is.EqualTo(0));
                Assert.That(director.GetSceneState(identity), Is.EqualTo(SceneState.Initializing));
                var parentRemoval = scenes.Remove(parent);
                var (parentEnded, _) = await UniTask.WhenAny(parentRemoval.AsUniTask(), UniTask.DelayFrame(120, PlayerLoopTiming.Update));
                Assert.That(parentEnded, Is.True, "Parent removal must finish while the child's ViewIn is held.");
                viewInRelease.TrySetResult();
                var (settled, outcome) = await UniTask.WhenAny(removed.Outcome, UniTask.DelayFrame(120, PlayerLoopTiming.Update));
                Assert.That(settled, Is.True, "The Initializing child must settle during parent removal.");
                Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady));
                Assert.That(outcome.End?.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
                Assert.That(removed.Instance!.Sequence, Is.Not.EqualTo(request.Instance.Sequence));
                var phases = sink.Records.Where(row => row.Name == TelemetryStartType.ScenePhase &&
                    row.Payload.InstanceSequence == removed.Instance.Sequence).ToArray();
                Assert.That(phases.Select(row => row.Payload.Stage), Does.Contain("PreUnloading"));
                var initializing = phases.Single(row => row.Payload.Stage == "Initializing");
                Assert.That(initializing.Payload.StreamingStats.DirectorObservationId, Is.Null);
                Assert.That(initializing.Payload.StreamingStats.ObservationMicroseconds, Is.Null);
            }
            finally
            {
                onLoaded.TrySetResult();
                onStabled.TrySetResult();
                viewInRelease.TrySetResult();
                director.RootObjectsFactory = null;
                if (viewRoot != null) UnityEngine.Object.DestroyImmediate(viewRoot);
                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        });

        private sealed class InitializingGateView : UIView
        {
            internal UniTaskCompletionSource Entered = null!;
            internal UniTaskCompletionSource Release = null!;

            public override UniTask ViewIn(CancellationToken ct)
            {
                Entered.TrySetResult();
                return Release.Task;
            }
        }

        [UnityTest]
        public IEnumerator LifecycleTelemetry_ReportsPhasesAndOutcomes()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                await director.AddScene("TestScene", null, CancellationToken.None);
                await director.UnloadScene("TestScene");
                var phases = sink.Records.Where(r => r.Name == TelemetryStartType.ScenePhase).ToArray();
                CollectionAssert.AreEqual(new[] { "PreLoading", "PreLoaded", "Loading", "Loaded", "WaitLoadChildScene", "Initializing",
                    "PreUnloading", "PreUnloaded", "Unloading", "Unloaded", "AfterUnloading" }, phases.Select(r => r.Payload.Stage));
                Assert.IsTrue(phases.All(r => r.Payload.TargetIdentity == "TestScene" && r.ElapsedMs >= 0 && r.Payload.Shape == TelemetryPayloadShape.Lifecycle));
                Assert.AreEqual("Completed", sink.Records.Single(r => r.Name == TelemetryStartType.SceneLoad).Payload.Stage);
                Assert.AreEqual("Completed", sink.Records.Single(r => r.Name == TelemetryStartType.SceneUnload).Payload.Stage);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator ConcurrentAdds_RecordOneCompletedAndEachJoin()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var gate = new UniTaskCompletionSource();
                director.SceneLoadGates["TestScene"] = gate;
                var first = director.AddScene("TestScene", null, CancellationToken.None);
                var second = director.AddScene("TestScene", null, CancellationToken.None);
                var third = director.AddScene("TestScene", null, CancellationToken.None);
                gate.TrySetResult();
                await UniTask.WhenAll(first, second, third);
                var records = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad).ToArray();
                Assert.AreEqual(1, records.Count(r => r.Payload.Stage == "Completed"));
                Assert.AreEqual(2, records.Count(r => r.Payload.Stage == "Joined" && r.IsSuccess));
                Assert.AreEqual(3, records.Length);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator EarlyUnloadAndAlreadyActive_HaveDistinctOutcomes()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                await director.UnloadScene("TestScene");
                await director.AddScene("TestScene", null, CancellationToken.None);
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "NotManaged"));
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.Stage == "AlreadyActive"));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator DeferredUnloadAndRepeat_AreSeparateRequests()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var gate = new UniTaskCompletionSource();
                director.SceneLoadGates["TestScene"] = gate;
                var add = director.AddScene("TestScene", null, CancellationToken.None);
                await director.UnloadScene("TestScene");
                await director.UnloadScene("TestScene");
                gate.TrySetResult();
                await add;
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Deferred"));
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "AlreadyDeferred"));
                Assert.IsFalse(director.ContainsScene("TestScene"));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator ParentUnloadWhileChildUnloads_RecordsJoined()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentChild();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                await director.AddScene("Parent", null, CancellationToken.None);
                director.UnitySceneUnloadAction = async identity =>
                {
                    if (identity == "Child") { entered.TrySetResult(); await release.Task; }
                };
                var first = director.UnloadScene("Parent");
                await entered.Task;
                var joined = director.UnloadScene("Parent");
                release.TrySetResult();
                await UniTask.WhenAll(first, joined);
                var records = sink.Records.Where(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.TargetIdentity == "Parent").ToArray();
                Assert.AreEqual(1, records.Count(r => r.Payload.Stage == "Completed" && r.IsSuccess));
                Assert.AreEqual(1, records.Count(r => r.Payload.Stage == "Joined" && r.IsSuccess));
            }
            finally { release.TrySetResult(); AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator RepeatDuringUnload_RecordsAlreadyUnloading()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                await director.AddScene("TestScene", null, CancellationToken.None);
                director.UnitySceneUnloadAction = async _ => { entered.TrySetResult(); await release.Task; };
                var first = director.UnloadScene("TestScene");
                await entered.Task;
                await director.UnloadScene("TestScene");
                release.TrySetResult();
                await first;
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "AlreadyUnloading"));
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Completed"));
            }
            finally { release.TrySetResult(); AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator Off_LeavesLifecycleOperationalWithoutRecords()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Off;
                AppTelemetry.AddSink(sink);
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
                await director.UnloadScene("TestScene");
                Assert.IsFalse(director.ContainsScene("TestScene"));
                Assert.IsEmpty(sink.Records);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator Summary_FiltersPhasesAndVerboseEarlyOutcomes()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                AppTelemetry.AddSink(sink);
                await director.UnloadScene("TestScene");
                await director.AddScene("TestScene", null, CancellationToken.None);
                await director.AddScene("TestScene", null, CancellationToken.None);
                await director.UnloadScene("TestScene");
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.ScenePhase));
                Assert.IsFalse(sink.Records.Any(r => r.Payload.Stage == "NotManaged" || r.Payload.Stage == "AlreadyActive"));
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.Stage == "Completed"));
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Completed"));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator LoadException_ReportsFailedAndPropagates()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                Factory.OnCreated = scene => scene.LoadedAction = _ => throw new InvalidOperationException("load failure");
                try { await director.AddScene("TestScene", null, CancellationToken.None); Assert.Fail("Load must throw"); }
                catch (InvalidOperationException ex) { Assert.AreEqual("load failure", ex.Message); }
                var record = sink.Records.Single(r => r.Name == TelemetryStartType.SceneLoad);
                Assert.AreEqual("Failed", record.Payload.Stage);
                Assert.IsFalse(record.IsSuccess);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });
    }
}
