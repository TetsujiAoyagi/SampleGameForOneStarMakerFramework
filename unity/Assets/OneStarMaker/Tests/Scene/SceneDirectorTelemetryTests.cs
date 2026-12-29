#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using OneStarMaker.Tests.Foundation;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    [TestFixture]
    public class SceneDirectorTelemetryTests : SceneDirectorTestBase
    {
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
        public IEnumerator MemoryAlertFailure_LoggedOnceAndOnlyLoadRecordIsMissing()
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
                // 警告の受け手の例外は、生成の手順が 1 回ログする。要求の結果は変えない。
                LogAssert.Expect(LogType.Exception, new Regex("memory alert"));
                var request = director.Add("TestScene");
                await request;
                await LoadFlowFinished(request);
                Assert.AreEqual(1, alerts);
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneLoad));

                // 撤去はメモリの警告を出さない。
                await director.Remove("TestScene");
                await UniTask.WaitUntil(() => sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Completed"));
                Assert.AreEqual(1, alerts);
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
            var clock = new FakeSpanClock();
            Exception? thrownByBody = null;
            var alerts = new List<string>();
            void ThrowAlert(string message) { alerts.Add(message); throw alertFailure; }
            SceneRequest? request = null;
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
                using (TelemetryClock.Override(clock)) request = director.Add(identity);
                Assert.AreEqual(1, clock.Reads, "the target span captured the clock synchronously");
                var first = await UniTask.WhenAny(entered.Task, LoadFlowFinished(request));
                Assert.AreEqual(0, first, "the load finished before entering the body gate");
                clock.Tick = positive ? 101 : 100;
                LogAssert.Expect(LogType.Exception, new Regex("body failure"));
                if (positive) LogAssert.Expect(LogType.Exception, new Regex("span alert"));
                release.TrySetResult();
                var failure = await NotReadyAsync(request);
                await LoadFlowFinished(request);
                Assert.AreSame(bodyFailure, thrownByBody);
                Assert.AreSame(bodyFailure, failure.End.Failure, "the alert exception does not replace the request's failure");
                var records = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.TargetIdentity == identity).ToArray();
                if (positive)
                {
                    Assert.AreEqual(1, alerts.Count);
                    StringAssert.Contains("SceneLoad took", alerts[0]);
                    Assert.AreEqual(0, records.Length);
                }
                else
                {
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
                if (request != null) await LoadFlowFinished(request);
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
                await director.Add("TestScene");
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
                await director.Remove("TestScene");
                Assert.IsFalse(director.ContainsScene("TestScene"));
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
                    new SceneTelemetry.Observation("Joined", 2.5, 10, 20), true, TelemetryLevel.Summary);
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
                var stable = sink.Records.Single(r => r.Name == TelemetryStartType.ScenePhase &&
                    r.Payload.StreamingStats.DirectorObservationId.HasValue);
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
                Assert.That(sink.Records.Count(r => r.Name == TelemetryStartType.ScenePhase &&
                    r.Payload.StreamingStats.DirectorObservationId.HasValue), Is.EqualTo(1));
                Assert.That(sink.Records.Count(r => r.Name == TelemetryStartType.SceneLoadPeriod &&
                    r.Payload.StreamingStats.DirectorObservationId.HasValue), Is.EqualTo(1));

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
        public IEnumerator LastPhaseClosesOncePerInstance() => UniTask.ToCoroutine(async () =>
        {
            var (sink, original) = BeginFinalPhaseCapture();
            try
            {
                using (var director = SetupSingleScene())
                {
                    var instance = await director.Add("TestScene");
                    await director.Remove(instance);
                    Factory.GetCreated("TestScene").Dispose();
                    Assert.That(FinalPhaseCount(sink, instance.Sequence), Is.EqualTo(1));
                }

                sink.ClearRecords();
                using (var director = SetupSingleScene())
                {
                    var entered = new UniTaskCompletionSource();
                    Factory.OnCreated = scene => scene.PreLoadAction = async token =>
                    {
                        entered.TrySetResult();
                        await UniTask.WaitUntilCanceled(token);
                        token.ThrowIfCancellationRequested();
                    };
                    var loading = director.Add("TestScene");
                    try
                    {
                        await entered.Task;
                        await director.Remove("TestScene");
                        Assert.That((await NotReadyAsync(loading)).End.Reason, Is.EqualTo(SceneEndReason.Removed));
                        var canceled = sink.Records.Single(row => row.Name == TelemetryStartType.ScenePhase &&
                            row.Payload.Stage == "LoadCanceled" && row.Payload.TargetIdentity == "TestScene");
                        Assert.That(canceled.Payload.InstanceSequence, Is.GreaterThan(0));
                        Assert.That(FinalPhaseCount(sink, canceled.Payload.InstanceSequence), Is.EqualTo(1));
                    }
                    finally { Factory.OnCreated = null; }
                }

                foreach (var closeInRelease in new[] { true, false })
                {
                    sink.ClearRecords();
                    using var director = closeInRelease ? SetupReleaseSceneDirector(owner => owner.Dispose()) : SetupSingleScene();
                    var instance = await director.Add("TestScene");
                    if (!closeInRelease) CloseFromDispose(director, null);
                    var flow = RemoveFlowFinished(director);
                    await IgnoreClosure(director.Remove("TestScene").AsUniTask());
                    await flow;
                    Assert.That((await instance.WhenEnded).Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
                    Assert.That(FinalPhaseCount(sink, instance.Sequence), Is.EqualTo(1));
                }
            }
            finally { EndFinalPhaseCapture(sink, original); }
        });

        [UnityTest]
        public IEnumerator DirectorCloseEmitsNoCutPhase() => UniTask.ToCoroutine(async () =>
        {
            var (sink, original) = BeginFinalPhaseCapture();
            try
            {
                using (var director = SetupSingleScene())
                {
                    var physical = new UniTaskCompletionSource();
                    director.SceneLoadGates["TestScene"] = physical;
                    var request = director.Add("TestScene");
                    try
                    {
                        await UniTask.WaitUntil(() => director.GetSceneState("TestScene") == SceneState.Loading);
                        director.Dispose();
                        Assert.That((await request.Outcome).End?.Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
                    }
                    finally { physical.TrySetResult(); }

                    Assert.That(sink.Records.Any(row => row.Name == TelemetryStartType.ScenePhase &&
                        row.Payload.Stage == "Loading"), Is.False);
                }

                sink.ClearRecords();
                using (var director = SetupSingleScene())
                {
                    var instance = await director.Add("TestScene");
                    var entered = new UniTaskCompletionSource();
                    var release = new UniTaskCompletionSource();
                    Factory.GetCreated("TestScene").AfterUnLoadAction = () =>
                    {
                        entered.TrySetResult();
                        return release.Task;
                    };
                    var flow = RemoveFlowFinished(director);
                    var removal = director.Remove("TestScene");
                    try
                    {
                        await entered.Task;
                        director.Dispose();
                    }
                    finally { release.TrySetResult(); }

                    await IgnoreClosure(removal.AsUniTask());
                    await flow;
                    Assert.That(FinalPhaseCount(sink, instance.Sequence), Is.Zero);
                }

                sink.ClearRecords();
                using (var director = SetupSingleScene())
                {
                    var instance = await director.Add("TestScene");
                    var fault = new InvalidOperationException("dispose after director closure");
                    CloseFromDispose(director, fault);
                    LogAssert.Expect(LogType.Exception, new Regex("dispose after director closure"));
                    var flow = RemoveFlowFinished(director);
                    await IgnoreClosure(director.Remove("TestScene").AsUniTask(), fault);
                    await flow;
                    Assert.That((await instance.WhenEnded).Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
                    Assert.That(FinalPhaseCount(sink, instance.Sequence), Is.Zero);
                }
            }
            finally { EndFinalPhaseCapture(sink, original); }
        });

        [UnityTest]
        public IEnumerator ThrowingDisposePreservesPhaseBoundary() => UniTask.ToCoroutine(async () =>
        {
            var (sink, original) = BeginFinalPhaseCapture();
            try
            {
                foreach (var throwFromObserver in new[] { false, true })
                {
                    sink.ClearRecords();
                    using var director = SetupSingleScene();
                    var order = new List<string>();
                    var instance = await director.Add("TestScene");
                    var scene = Factory.GetCreated("TestScene");
                    scene.DisposeAction = () => throw new InvalidOperationException("dispose phase fault");
                    var phase = director.TelemetryBuilders.Phase;
                    director.TelemetryBuilders.Phase = (identity, sequence, directorId, state, ticks, next) =>
                    {
                        if (state == SceneState.AfterUnloading)
                        {
                            order.Add("phase");
                            if (throwFromObserver) throw new InvalidOperationException("observer phase fault");
                        }
                        return phase(identity, sequence, directorId, state, ticks, next);
                    };
                    void RecordCleanupLog(string message, string stack, LogType type)
                    {
                        if (message.Contains("dispose phase fault", StringComparison.Ordinal)) order.Add("log");
                    }

                    Application.logMessageReceived += RecordCleanupLog;
                    try
                    {
                        LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: Dispose.*dispose phase fault"));
                        await director.Remove(instance);
                    }
                    finally
                    {
                        Application.logMessageReceived -= RecordCleanupLog;
                        scene.DisposeAction = null;
                    }

                    Assert.That(order, Is.EqualTo(new[] { "log", "phase" }));
                    Assert.That(director.ContainsScene("TestScene"), Is.False);
                    Assert.That(FinalPhaseCount(sink, instance.Sequence), Is.EqualTo(throwFromObserver ? 0 : 1));
                }
            }
            finally { EndFinalPhaseCapture(sink, original); }
        });

        [UnityTest]
        public IEnumerator ReleaseSceneFailureEmitsNoFinalPhase() => UniTask.ToCoroutine(async () =>
        {
            var (sink, original) = BeginFinalPhaseCapture();
            try
            {
                foreach (var closeFirst in new[] { false, true })
                {
                    sink.ClearRecords();
                    var fault = new InvalidOperationException("asset release phase fault");
                    using var director = SetupReleaseSceneDirector(owner =>
                    {
                        if (closeFirst) owner.Dispose();
                        throw fault;
                    });
                    var instance = await director.Add("TestScene");
                    LogAssert.Expect(LogType.Exception, new Regex("asset release phase fault"));
                    var flow = RemoveFlowFinished(director);
                    await IgnoreClosure(director.Remove("TestScene").AsUniTask(), fault);
                    await flow;
                    Assert.That((await instance.WhenEnded).Reason,
                        Is.EqualTo(closeFirst ? SceneEndReason.DirectorClosed : SceneEndReason.ReleaseFailed));
                    Assert.That(FinalPhaseCount(sink, instance.Sequence), Is.Zero);
                }
            }
            finally { EndFinalPhaseCapture(sink, original); }
        });

        private static (FakeTelemetrySink Sink, TelemetryLevel Original) BeginFinalPhaseCapture()
        {
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(sink);
            return (sink, original);
        }

        private static void EndFinalPhaseCapture(FakeTelemetrySink sink, TelemetryLevel original)
        {
            AppTelemetry.RemoveSink(sink);
            AppTelemetry.Level = original;
        }

        private static int FinalPhaseCount(FakeTelemetrySink sink, long sequence) => sink.Records.Count(row =>
            row.Name == TelemetryStartType.ScenePhase && row.Payload.Stage == "AfterUnloading" &&
            row.Payload.TargetIdentity == "TestScene" && row.Payload.InstanceSequence == sequence);

        private void CloseFromDispose(SceneDirector director, Exception? fault)
        {
            var scene = Factory.GetCreated("TestScene");
            scene.DisposeAction = () =>
            {
                // Director の閉鎖は同じ Scene を直接 Dispose する。外側の呼び出しだけで閉鎖と例外を起こす。
                scene.DisposeAction = null;
                director.Dispose();
                if (fault != null) throw fault;
            };
        }

        private TestableSceneDirector SetupReleaseSceneDirector(Action<SceneDirector> onRelease)
        {
            SetupSingleScene().Dispose();
            var assets = new ObservedReleaseAssets(AssetManagement, () => onRelease(Director));
            Director = new TestableSceneDirector(Factory, UICommon, Map, assets);
            return Director;
        }

        /// <summary>
        /// 撤去の flow の最後の処理（観測の終端）が戻った合図。閉鎖は Remove の待ち手を flow より先に決着させるので、行の数はこの後に読む。
        /// </summary>
        private static UniTask RemoveFlowFinished(SceneDirector director)
        {
            var finished = new UniTaskCompletionSource();
            var finish = director.FinishRemoveTelemetry;
            director.FinishRemoveTelemetry = (span, before, instance, success) =>
            {
                finish(span, before, instance, success);
                finished.TrySetResult();
            };
            return finished.Task;
        }

        private static async UniTask IgnoreClosure(UniTask operation, Exception? expected = null)
        {
            try { await operation; }
            catch (Exception ex) when (ex is ObjectDisposedException
                || (expected != null && ex is SceneReleaseFailedException && ReferenceEquals(ex.InnerException, expected))) { }
        }

        private sealed class ObservedReleaseAssets : IAssetManagement
        {
            private readonly IAssetManagement _inner;
            private readonly Action _onRelease;

            internal ObservedReleaseAssets(IAssetManagement inner, Action onRelease)
            {
                _inner = inner;
                _onRelease = onRelease;
            }

            public UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default)
                where T : UnityEngine.Object => _inner.LoadAssetAsync<T>(key, owner, ct);

            public UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner,
                CancellationToken ct = default) where T : UnityEngine.Object
                => _inner.LoadContentAssetAsync<T>(logicalKey, representation, owner, ct);

            public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation,
                SceneLoadOptions options = default, CancellationToken ct = default)
                => _inner.LoadContentSceneAsync(sceneIdentity, representation, options, ct);

            public UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null,
                bool worldSpace = false, CancellationToken ct = default)
                => _inner.InstantiateContentAsync(logicalKey, representation, parent, worldSpace, ct);

            public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key)
                where T : UnityEngine.Object => _inner.LoadAppAssetSync<T>(key);

            public UniTask<ISceneHandle> LoadSceneAsync(string sceneIdentity, SceneAssetDescription desc, string variant = "",
                SceneLoadOptions options = default, CancellationToken ct = default)
                => _inner.LoadSceneAsync(sceneIdentity, desc, variant, options, ct);

            public UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default)
                => _inner.UnloadSceneAsync(sceneIdentity, ct);

            public UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false,
                CancellationToken ct = default) => _inner.InstantiateAsync(key, parent, worldSpace, ct);

            public void Release(IAssetHandle handle) => _inner.Release(handle);

            public void ReleaseScene(string sceneIdentity)
            {
                _onRelease();
                _inner.ReleaseScene(sceneIdentity);
            }

            public void ReleaseAll() => _inner.ReleaseAll();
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
                var request = director.Add("TestScene");
                await request;
                await LoadFlowFinished(request);
                await director.Remove("TestScene");
                await UniTask.WaitUntil(() => sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload));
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
        public IEnumerator ConcurrentAdds_RecordOneLoadAndEachRequest()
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
                var first = director.Add("TestScene");
                var second = director.Add("TestScene");
                var third = director.Add("TestScene");
                gate.TrySetResult();
                await first;
                await second;
                await third;
                await LoadFlowFinished(first);
                Assert.AreEqual("Completed", sink.Records.Single(r => r.Name == TelemetryStartType.SceneLoad).Payload.Stage);
                Assert.AreEqual(3, sink.Records.Count(r => r.Name == TelemetryStartType.SceneRequest && r.Payload.Stage == "Ready" && r.IsSuccess));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator RequestsWithNothingToDo_WriteNoLifecycleRow()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                await director.Remove("TestScene");
                var first = director.Add("TestScene");
                await first;
                await LoadFlowFinished(first);
                await director.Add("TestScene");
                Assert.AreEqual(0, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload), "an unmanaged name");
                Assert.AreEqual("Completed", sink.Records.Single(r => r.Name == TelemetryStartType.SceneLoad).Payload.Stage, "an active scene");
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator RepeatedUnloadWhileLoading_IsOneRemovalAndOneJoin()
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
                var add = director.Add("TestScene");
                var first = director.Remove("TestScene");
                var second = director.Remove("TestScene");
                string[] UnloadStages() => sink.Records.Where(r => r.Name == TelemetryStartType.SceneUnload).Select(r => r.Payload.Stage).ToArray();
                Assert.That(UnloadStages(), Is.EqualTo(new[] { "AlreadyUnloading" }), "the second Remove joins the first");
                gate.TrySetResult();
                await NotReadyAsync(add);
                await first;
                await second;
                Assert.That(UnloadStages(), Is.EqualTo(new[] { "AlreadyUnloading", "Completed" }), "the removal itself is one row");
                Assert.IsFalse(director.ContainsScene("TestScene"));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator RepeatedParentRemoveWhileChildUnloads_RecordsAlreadyUnloading()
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
                await director.Add("Parent");
                director.UnitySceneUnloadAction = async identity =>
                {
                    if (identity == "Child") { entered.TrySetResult(); await release.Task; }
                };
                var first = director.Remove("Parent");
                await entered.Task;
                var joined = director.Remove("Parent");
                release.TrySetResult();
                await first;
                await joined;
                await UniTask.WaitUntil(() => sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Completed"));
                var records = sink.Records.Where(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.TargetIdentity == "Parent").ToArray();
                Assert.AreEqual(1, records.Count(r => r.Payload.Stage == "Completed" && r.IsSuccess));
                Assert.AreEqual(1, records.Count(r => r.Payload.Stage == "AlreadyUnloading" && r.IsSuccess));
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
                await director.Add("TestScene");
                director.UnitySceneUnloadAction = async _ => { entered.TrySetResult(); await release.Task; };
                var first = director.Remove("TestScene");
                await entered.Task;
                var repeated = director.Remove("TestScene");
                release.TrySetResult();
                await first;
                await repeated;
                await UniTask.WaitUntil(() => sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Completed"));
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
                await director.Add("TestScene");
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
                await director.Remove("TestScene");
                Assert.IsFalse(director.ContainsScene("TestScene"));
                Assert.IsEmpty(sink.Records);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator Summary_FiltersPhasesAndRequests()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                AppTelemetry.AddSink(sink);
                var request = director.Add("TestScene");
                await request;
                await LoadFlowFinished(request);
                await director.Remove("TestScene");
                await UniTask.WaitUntil(() => sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload));
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.ScenePhase));
                Assert.IsFalse(sink.Records.Any(r => r.Name == TelemetryStartType.SceneRequest));
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.Stage == "Completed"));
                Assert.AreEqual(1, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Completed"));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator LoadException_ReportsFailedAndFailsRequest()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var fault = new InvalidOperationException("load failure");
                Factory.OnCreated = scene => scene.LoadedAction = _ => throw fault;
                LogAssert.Expect(LogType.Exception, new Regex("load failure"));
                var request = director.Add("TestScene");
                Assert.AreSame(fault, (await NotReadyAsync(request)).End.Failure);
                await LoadFlowFinished(request);
                var record = sink.Records.Single(r => r.Name == TelemetryStartType.SceneLoad);
                Assert.AreEqual("Failed", record.Payload.Stage);
                Assert.IsFalse(record.IsSuccess);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        /// <summary>
        /// P の生成を進めていた C1 の要求が取り下げられると、残る需要（C2）のために P の手順を引き継ぐ。引き継ぎは要求ではないので
        /// SceneLoad の行を書かず、行は要求ごとに 1 本のままである。
        /// C2 を自分の PreLoad で止めておくので、P を Ready まで進められるのは引き継いだ手順だけである（引き継ぎが起きた事の証拠）。
        /// </summary>
        [UnityTest]
        public IEnumerator AncestorHandover_WritesOneLoadRowPerRequest() => UniTask.ToCoroutine(async () =>
        {
            var parent = SceneTestHelper.CreateSceneResource("P");
            var c1 = SceneTestHelper.CreateSceneResource("C1", LoadType.OnDemand, parent);
            var c2 = SceneTestHelper.CreateSceneResource("C2", LoadType.OnDemand, parent);
            SceneTestHelper.AddChild(parent, c1);
            SceneTestHelper.AddChild(parent, c2);
            Map = SceneTestHelper.CreateSceneResourceMap(parent, c1, c2);
            CreatedSOs.AddRange(new ScriptableObject[] { parent, c1, c2, Map });
            var director = Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            var c2Entered = new UniTaskCompletionSource();
            var c2Release = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "P")
                {
                    scene.PreLoadAction = _ =>
                    {
                        entered.TrySetResult();
                        return release.Task;
                    };
                }
                else if (scene.SceneResource.Identity == "C2")
                {
                    scene.PreLoadAction = _ =>
                    {
                        c2Entered.TrySetResult();
                        return c2Release.Task;
                    };
                }
            };
            using var cancel = new CancellationTokenSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var withdrawn = director.Add("C1", cancel.Token);
                await entered.Task;
                var kept = director.Add("C2");
                cancel.Cancel();
                Assert.AreEqual(SceneRequestStatus.Withdrawn, (await withdrawn.Outcome).Status);
                release.TrySetResult();
                await c2Entered.Task;
                for (var frame = 0; frame < 120 && !director.IsSceneStable("P"); frame++)
                {
                    await UniTask.Yield();
                }

                Assert.IsTrue(director.IsSceneStable("P"), "the handed-over build brings P to Ready");
                Assert.AreEqual(SceneState.PreLoading, director.GetSceneState("C2"), "C2 has not driven P");
                c2Release.TrySetResult();
                await kept;
                await UniTask.WaitUntil(() => director.OpenStageCount == 0 && director.OpenRequestCount == 0);

                CollectionAssert.AreEquivalent(
                    new[] { "C1:Canceled", "C2:Completed" },
                    sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad).Select(r => r.Payload.TargetIdentity + ":" + r.Payload.Stage));
            }
            finally
            {
                release.TrySetResult();
                c2Release.TrySetResult();
                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        });
    }
}
