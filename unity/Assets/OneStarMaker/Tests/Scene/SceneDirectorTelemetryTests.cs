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
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    [TestFixture]
    public class SceneDirectorTelemetryTests : SceneDirectorTestBase
    {
        private sealed class ThrowingDisplay : ILoadingDisplay
        {
            public bool CancelShow;
            public bool FailHide;
            public async UniTask Show(LoadingDisplayType type, CancellationToken ct)
            {
                if (CancelShow) { await UniTask.WaitUntilCanceled(ct); ct.ThrowIfCancellationRequested(); }
            }
            public UniTask Hide(CancellationToken ct)
            {
                if (FailHide) throw new InvalidOperationException("hide failure");
                return UniTask.CompletedTask;
            }
        }

        private sealed class ThrowingSink : ITelemetrySink
        {
            public void Write(in TelemetryRecord record) => throw new InvalidOperationException("sink failure");
            public void Flush() { }
            public void Dispose() { }
        }

        private sealed class ZeroThresholdProvider : IConfigProvider
        {
            public void Load(Dictionary<string, string> values) => values["telemetry:thresholds:sceneLoadMs"] = "0";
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
                try { await Director.AddScene("TestScene", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen); Assert.Fail("Hide must throw"); }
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
        public IEnumerator ShowCancellation_RecordsCanceledAndPropagates()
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
                var record = sink.Records.Single(r => r.Name == TelemetryStartType.SceneLoad);
                Assert.AreEqual("Canceled", record.Payload.Stage);
                Assert.IsFalse(record.IsSuccess);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator HideFailure_RecordsFailureAndPropagates()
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
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.Stage == "Failed"));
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
                SceneTelemetry.Write(TelemetryStartType.SceneLoad, "TestScene", SceneLoadOutcome.Joined.ToString(),
                    2.5, 10, 20, true, TelemetryLevel.Summary);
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
