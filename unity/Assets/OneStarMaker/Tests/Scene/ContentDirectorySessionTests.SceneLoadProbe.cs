#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using Unity.Loading;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    // Kept under the Foundation-referencing test assembly while preserving the frozen test FQN.
    public sealed class ContentDirectorySessionTests
    {
        [Test]
        public async Task SceneLoadProbeSeparatesQueueAppendAndNative()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            var path = Path.Combine(Path.GetTempPath(), "osm-scene-probe-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var root = CreateRoot();
            var native = new ProbeNativeDirectory(root);
            var session = ContentDirectorySession.Register(path, "build", "StandaloneWindows64", native);
            var assets = new OneStarMaker.Runtime.AssetManagement.AssetManagement();
            assets.InstallContentDirectory(session);
            var clock = new DeterministicProbeClock(
                new long[] { 0, 200, 1000, 2000 },
                new long[] { 100, 300, 600, 600, 700, 1000 });
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                session.BeginAppendWait();
                var first = assets.LoadContentSceneWithProbeClock("first", "Full", clock.Capture, clock.Now);
                await UniTask.Yield();
                var second = assets.LoadContentSceneWithProbeClock("second", "Full", clock.Capture, clock.Now);
                await UniTask.Yield();
                Assert.That(native.FirstStarted, Is.False);
                Assert.That(native.SecondStarted, Is.False);

                session.EndAppendWait();
                await native.FirstStartedSignal.Task;
                await UniTask.Yield();
                native.FirstNative.TrySetResult(new FakeScene());
                await first;
                await native.SecondStartedSignal.Task;
                await UniTask.Yield();
                native.SecondNative.TrySetResult(new FakeScene());
                await second;

                Assert.That(sink.Records, Has.Count.EqualTo(2));
                var firstRow = sink.Records.Single(r => r.Payload.TargetIdentity == "first");
                var secondRow = sink.Records.Single(r => r.Payload.TargetIdentity == "second");
                Assert.That(firstRow.Payload.LoadProbe.QueueMicroseconds, Is.Not.Null);
                Assert.That(firstRow.Payload.LoadProbe.NativeStartMicroseconds, Is.Not.Null);
                Assert.That(firstRow.Payload.LoadProbe.NativeMicroseconds, Is.Not.Null);
                Assert.That(firstRow.ElapsedMs, Is.EqualTo(1.0));
                Assert.That(firstRow.Payload.LoadProbe.QueueMicroseconds, Is.EqualTo(100));
                Assert.That(firstRow.Payload.LoadProbe.NativeStartMicroseconds, Is.EqualTo(300));
                Assert.That(firstRow.Payload.LoadProbe.NativeMicroseconds, Is.EqualTo(300));
                Assert.That(firstRow.ElapsedMs * 1000
                    - firstRow.Payload.LoadProbe.QueueMicroseconds!.Value
                    - firstRow.Payload.LoadProbe.NativeMicroseconds!.Value, Is.EqualTo(600));
                Assert.That(secondRow.Payload.LoadProbe.QueueMicroseconds, Is.Not.Null);
                Assert.That(secondRow.ElapsedMs, Is.EqualTo(1.8));
                Assert.That(secondRow.Payload.LoadProbe.QueueMicroseconds, Is.EqualTo(400));
                Assert.That(secondRow.Payload.LoadProbe.NativeStartMicroseconds, Is.EqualTo(700));
                Assert.That(secondRow.Payload.LoadProbe.NativeMicroseconds, Is.EqualTo(300));
            }
            finally
            {
                session.EndAppendWait();
                native.FirstNative.TrySetResult(new FakeScene());
                native.SecondNative.TrySetResult(new FakeScene());
                await UniTask.Yield();
                await assets.CloseContentDirectoryAsync();
                UnityEngine.Object.DestroyImmediate(root);
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
                Directory.Delete(path, true);
            }
        }

        [Test]
        public void SceneLoadProbeReportsEachEndOnce()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                var completed = new ContentSceneLoadProbe(Point(1000));
                completed.GateAcquired(1100);
                completed.NativeStarted(1200);
                completed.NativeEnded(1300);
                completed.Complete("completed", "Completed", true, Point(1400));
                completed.Complete("completed", "Completed", true, Point(1500));
                var alreadyLoaded = new ContentSceneLoadProbe(Point(2000));
                alreadyLoaded.GateAcquired(2100);
                alreadyLoaded.Complete("existing", "AlreadyLoaded", true, Point(2200));
                var canceledWaiting = new ContentSceneLoadProbe(Point(3000));
                canceledWaiting.Complete("queued", "Canceled", false, Point(3100));
                var canceledNative = new ContentSceneLoadProbe(Point(4000));
                canceledNative.GateAcquired(4100);
                canceledNative.NativeStarted(4200);
                canceledNative.Complete("native-cancel", "Canceled", false, Point(4300));
                var failedNative = new ContentSceneLoadProbe(Point(5000));
                failedNative.GateAcquired(5100);
                failedNative.NativeStarted(5200);
                failedNative.NativeEnded(5300);
                failedNative.Complete("native-failure", "Failed", false, Point(5400));
                var failedBeforeNative = new ContentSceneLoadProbe(Point(6000));
                failedBeforeNative.GateAcquired(6100);
                failedBeforeNative.Complete("pre-native-failure", "Failed", false, Point(6200));
                Assert.That(sink.Records, Has.Count.EqualTo(6));
                Assert.That(sink.Records.Single(r => r.Payload.TargetIdentity == "queued").Payload.LoadProbe.QueueMicroseconds, Is.Null);
                Assert.That(sink.Records.Single(r => r.Payload.TargetIdentity == "existing").Payload.LoadProbe.NativeStartMicroseconds, Is.Null);
                Assert.That(sink.Records.Single(r => r.Payload.TargetIdentity == "native-cancel").Payload.LoadProbe.NativeMicroseconds, Is.Null);
                Assert.That(sink.Records.Single(r => r.Payload.TargetIdentity == "pre-native-failure").Payload.LoadProbe.NativeStartMicroseconds, Is.Null);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        }

        [Test]
        public async Task SceneLoadProbeFailureDoesNotHoldTheGate()
        {
            var previous = AppTelemetry.Level;
            var sink = new ThrowingTelemetrySink();
            AppTelemetry.AddSink(sink);
            var backend = new ProbeBackend();
            var assets = new OneStarMaker.Runtime.AssetManagement.AssetManagement();
            assets.InstallContentDirectory(backend);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                var first = assets.LoadContentSceneAsync("first", "Full");
                await backend.FirstStarted.Task;
                var second = assets.LoadContentSceneAsync("second", "Full");
                await UniTask.Yield();
                Assert.That(backend.SecondStarted, Is.False);
                backend.FirstNative.TrySetResult(new FakeScene());
                await first;
                await backend.SecondStartedSignal.Task;
                backend.SecondNative.TrySetResult(new FakeScene());
                await second;
                Assert.That(backend.SecondStarted, Is.True);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
                assets.CompleteContentDirectoryPlayStop();
            }
        }

        [Test]
        public void SceneLoadProbeOffIsSilentAndSummaryNeedsNoVerbose()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Off;
                new ContentSceneLoadProbe(Point(1000)).Complete("off", "Canceled", false, Point(1100));
                Assert.That(sink.Records, Is.Empty);
                AppTelemetry.Level = TelemetryLevel.Summary;
                new ContentSceneLoadProbe(Point(2000)).Complete("summary", "Failed", false, Point(2100));
                Assert.That(sink.Records, Has.Count.EqualTo(1));
                Assert.That(sink.Records[0].Name, Is.EqualTo(TelemetryStartType.ContentSceneLoad));
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        }

        private static LoadProbeTelemetry.Point Point(long microseconds)
            => new(UnitySessionCorrelationContext.SessionId, microseconds, DateTime.UtcNow.Ticks, null);

        private sealed class DeterministicProbeClock
        {
            private readonly long[] _capturePoints;
            private readonly long[] _observations;
            private int _captureIndex;
            private int _observationIndex;
            internal DeterministicProbeClock(long[] capturePoints, long[] observations)
            {
                _capturePoints = capturePoints;
                _observations = observations;
            }
            internal LoadProbeTelemetry.Point Capture() => Point(_capturePoints[_captureIndex++]);
            internal long Now() => _observations[_observationIndex++];
        }

        private static BuildContentRoot CreateRoot()
        {
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            root.Initialize("build", "StandaloneWindows64", new[]
            {
                new BuildContentEntry("first", "stable-first", "Full", LoadableSceneIdEditorUtility.CreateLoadableSceneId("Assets/OneStarMaker/Scenes/UISystem/UIScene.unity")),
                new BuildContentEntry("second", "stable-second", "Full", LoadableSceneIdEditorUtility.CreateLoadableSceneId("Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.unity"))
            });
            return root;
        }

        private sealed class ThrowingTelemetrySink : ITelemetrySink
        {
            public void Dispose() { }
            public void Write(in TelemetryRecord record) => throw new InvalidOperationException("probe sink failure");
            public void Flush() { }
        }

        private sealed class ProbeBackend : IContentDirectoryBackend
        {
            public string BuildIdentity => "build";
            public string Target => "Editor";
            public string CachePrefix => "probe";
            public UniTaskCompletionSource<IBackendScene> FirstNative { get; } = new();
            public UniTaskCompletionSource<IBackendScene> SecondNative { get; } = new();
            public UniTaskCompletionSource FirstStarted { get; } = new();
            public UniTaskCompletionSource SecondStartedSignal { get; } = new();
            public bool SecondStarted { get; private set; }
            private int _calls;
            public AssetKey GetObjectKey(string logicalKey, string representation) => throw new NotSupportedException();
            public UniTask<IBackendAsset> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct) => throw new NotSupportedException();
            public async UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct, ContentSceneLoadProbe? probe)
            {
                probe?.NativeStarted(LoadProbeTelemetry.ObservationMicroseconds());
                var call = Interlocked.Increment(ref _calls);
                if (call == 1) FirstStarted.TrySetResult();
                else { SecondStarted = true; SecondStartedSignal.TrySetResult(); }
                var result = await (call == 1 ? FirstNative.Task : SecondNative.Task);
                probe?.NativeEnded(LoadProbeTelemetry.ObservationMicroseconds());
                return result;
            }
            public UniTask<IBackendInstance> InstantiateAsync(string logicalKey, string representation, Transform? parent, bool worldSpace, CancellationToken ct) => throw new NotSupportedException();
            public UniTask UnloadSceneAsync(IBackendScene scene) => UniTask.CompletedTask;
            public void ReleaseSceneAfterUnityShutdown(IBackendScene scene) { }
            public void ReleaseSceneTokenAfterPlayStop(IBackendScene scene) { }
            public void Release(IBackendAsset asset) { }
            public void ConfigureCacheEviction(Action evictRevisionEntries) { }
            public UniTask StopAndDrainAsync() => UniTask.CompletedTask;
            public void EnsureAccepting() { }
            public UniTask CloseAsync() => UniTask.CompletedTask;
            public void CompletePlayStop() { }
            public void BeginSynchronousShutdown() { }
        }

        private sealed class ProbeNativeDirectory : IContentNativeDirectory
        {
            private readonly BuildContentRoot _root;
            private int _calls;
            internal ProbeNativeDirectory(BuildContentRoot root) => _root = root;
            internal bool FirstStarted { get; private set; }
            internal bool SecondStarted { get; private set; }
            internal UniTaskCompletionSource FirstStartedSignal { get; } = new();
            internal UniTaskCompletionSource SecondStartedSignal { get; } = new();
            internal UniTaskCompletionSource<IBackendScene> FirstNative { get; } = new();
            internal UniTaskCompletionSource<IBackendScene> SecondNative { get; } = new();
            public bool Register(string path) => true;
            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() { }
            public UniTask<IBackendScene> LoadSceneAsync(BuildContentEntry entry, SceneLoadOptions options)
            {
                var call = Interlocked.Increment(ref _calls);
                if (call == 1)
                {
                    FirstStarted = true;
                    FirstStartedSignal.TrySetResult();
                    return FirstNative.Task;
                }
                SecondStarted = true;
                SecondStartedSignal.TrySetResult();
                return SecondNative.Task;
            }
            public UniTask<IBackendAsset> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IBackendInstance> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => throw new NotSupportedException();
            public void Release(IBackendAsset asset) { }
            public UniTask UnloadSceneAsync(IBackendScene scene) => UniTask.CompletedTask;
        }

        private sealed class FakeScene : IBackendScene, IContentDirectoryToken
        {
            public bool IsLoaded => true;
            public string Name => "probe";
            public GameObject[] GetRootGameObjects() => Array.Empty<GameObject>();
        }
    }
}
