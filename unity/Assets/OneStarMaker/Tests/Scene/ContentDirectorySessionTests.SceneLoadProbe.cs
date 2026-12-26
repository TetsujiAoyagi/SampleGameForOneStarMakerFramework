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
            long time = 0;
            long Now() => Interlocked.Read(ref time);
            LoadProbeTelemetry.Point Capture() => Point(Now());
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                session.BeginAppendWait();
                var first = assets.LoadContentSceneWithProbeClock("first", "Full", Capture, Now);
                await UniTask.Yield();
                Interlocked.Exchange(ref time, 200);
                var second = assets.LoadContentSceneWithProbeClock("second", "Full", Capture, Now);
                await UniTask.Yield();
                Assert.That(native.FirstStarted, Is.False);
                Assert.That(native.SecondStarted, Is.False);

                Interlocked.Exchange(ref time, 300);
                session.EndAppendWait();
                await native.FirstStartedSignal.Task;
                Interlocked.Exchange(ref time, 600);
                native.FirstNative.TrySetResult(new FakeScene());
                await first;
                await native.SecondStartedSignal.Task;
                Interlocked.Exchange(ref time, 1000);
                native.SecondNative.TrySetResult(new FakeScene());
                await second;

                Assert.That(sink.Records, Has.Count.EqualTo(2));
                var firstRow = sink.Records.Single(r => r.Payload.TargetIdentity == "first");
                var secondRow = sink.Records.Single(r => r.Payload.TargetIdentity == "second");
                Assert.That(firstRow.Payload.LoadProbe.QueueMicroseconds, Is.Not.Null);
                Assert.That(firstRow.Payload.LoadProbe.NativeStartMicroseconds, Is.Not.Null);
                Assert.That(firstRow.Payload.LoadProbe.NativeMicroseconds, Is.Not.Null);
                Assert.That(firstRow.ElapsedMs, Is.EqualTo(0.6));
                Assert.That(firstRow.Payload.LoadProbe.QueueMicroseconds, Is.Zero);
                Assert.That(firstRow.Payload.LoadProbe.NativeStartMicroseconds, Is.EqualTo(300));
                Assert.That(firstRow.Payload.LoadProbe.NativeMicroseconds, Is.EqualTo(300));
                Assert.That(firstRow.ElapsedMs * 1000
                    - firstRow.Payload.LoadProbe.QueueMicroseconds!.Value
                    - firstRow.Payload.LoadProbe.NativeMicroseconds!.Value, Is.EqualTo(300));
                Assert.That(secondRow.Payload.LoadProbe.QueueMicroseconds, Is.Not.Null);
                Assert.That(secondRow.ElapsedMs, Is.EqualTo(0.8));
                Assert.That(secondRow.Payload.LoadProbe.QueueMicroseconds, Is.EqualTo(400));
                Assert.That(secondRow.Payload.LoadProbe.NativeStartMicroseconds, Is.EqualTo(600));
                Assert.That(secondRow.Payload.LoadProbe.NativeStartMicroseconds, Is.GreaterThanOrEqualTo(firstRow.Payload.StreamingStats.ObservationMicroseconds));
                Assert.That(secondRow.Payload.LoadProbe.NativeMicroseconds, Is.EqualTo(400));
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
        public Task SceneLoadProbeReportsEachEndOnce()
            => WithProbeDirectory(async (assets, native, sink) =>
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                var rejected = assets.LoadContentSceneAsync("first", "Full",
                    new SceneLoadOptions(activateOnLoad: false)).AsTask();
                var rejection = await ExpectLoadFailure<ContentDirectoryException>(rejected);
                Assert.That(rejection.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
                Assert.That(native.CallCount, Is.Zero);
                Assert.That(sink.Records, Is.Empty);

                var first = assets.LoadContentSceneAsync("first", "Full").AsTask();
                Assert.That(native.FirstStarted, Is.True);
                using var waitingCancellation = new CancellationTokenSource();
                var waiting = assets.LoadContentSceneAsync("second", "Full", ct: waitingCancellation.Token).AsTask();
                Assert.That(waiting.IsCompleted, Is.False);
                Assert.That(native.SecondStarted, Is.False);

                waitingCancellation.Cancel();
                await ExpectLoadFailure<OperationCanceledException>(waiting);
                Assert.That(native.SecondStarted, Is.False);
                AssertProbeRow(sink, 1, "second", "Canceled", success: false,
                    hasQueue: false, hasNativeStart: false, hasNativeDuration: false);

                native.FirstNative.TrySetResult(new FakeScene());
                Assert.That((await first).IsLoaded, Is.True);
                AssertProbeRow(sink, 2, "first", "Completed", success: true,
                    hasQueue: true, hasNativeStart: true, hasNativeDuration: true);

                var existing = await assets.LoadContentSceneAsync("first", "Full");
                Assert.That(existing.IsLoaded, Is.True);
                Assert.That(native.CallCount, Is.EqualTo(1));
                AssertProbeRow(sink, 3, "first", "AlreadyLoaded", success: true,
                    hasQueue: true, hasNativeStart: false, hasNativeDuration: false);

                using var nativeCancellation = new CancellationTokenSource();
                var canceledNative = assets.LoadContentSceneAsync("second", "Full", ct: nativeCancellation.Token).AsTask();
                Assert.That(native.SecondStarted, Is.True);
                Assert.That(canceledNative.IsCompleted, Is.False);
                nativeCancellation.Cancel();
                await ExpectLoadFailure<OperationCanceledException>(canceledNative);
                AssertProbeRow(sink, 4, "second", "Canceled", success: false,
                    hasQueue: true, hasNativeStart: true, hasNativeDuration: false);
                // The late native result is cleaned up by the session after the canceled call has reported.
                native.SecondNative.TrySetResult(new FakeScene());
                Assert.That(sink.Records, Has.Count.EqualTo(4));

                var failedNative = assets.LoadContentSceneAsync("second", "Full").AsTask();
                Assert.That(native.CallCount, Is.EqualTo(3));
                var failure = new InvalidOperationException("native scene load failed");
                native.ThirdNative.TrySetException(failure);
                var nativeError = await ExpectLoadFailure<ContentDirectoryException>(failedNative);
                Assert.That(nativeError.Code, Is.EqualTo(ContentDirectoryFailureCode.OperationFailed));
                Assert.That(nativeError.InnerException, Is.SameAs(failure));
                AssertProbeRow(sink, 5, "second", "Failed", success: false,
                    hasQueue: true, hasNativeStart: true, hasNativeDuration: true);

                var missing = assets.LoadContentSceneAsync("missing", "Full").AsTask();
                var missingError = await ExpectLoadFailure<ContentDirectoryException>(missing);
                Assert.That(missingError.Code, Is.EqualTo(ContentDirectoryFailureCode.EntryMissing));
                Assert.That(native.CallCount, Is.EqualTo(3));
                AssertProbeRow(sink, 6, "missing", "Failed", success: false,
                    hasQueue: true, hasNativeStart: false, hasNativeDuration: false);
            });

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
        public Task SceneLoadProbeOffIsSilentAndSummaryNeedsNoVerbose()
            => WithProbeDirectory(async (assets, native, sink) =>
            {
                // Bracket the Off load with Summary rows to check that it consumes no probe sequence.
                AppTelemetry.Level = TelemetryLevel.Summary;
                var missing = assets.LoadContentSceneAsync("missing", "Full").AsTask();
                await ExpectLoadFailure<ContentDirectoryException>(missing);
                var beforeOff = AssertProbeRow(sink, 1, "missing", "Failed", success: false,
                    hasQueue: true, hasNativeStart: false, hasNativeDuration: false);
                Assert.That(beforeOff.ProbeSequence, Is.Not.Null);

                AppTelemetry.Level = TelemetryLevel.Off;
                var off = assets.LoadContentSceneWithProbeClock("first", "Full",
                    () => throw new AssertionException("Off read the probe capture clock."),
                    () => throw new AssertionException("Off read the probe interval clock."));
                Assert.That(native.FirstStarted, Is.True);
                native.FirstNative.TrySetResult(new FakeScene());
                Assert.That((await off).IsLoaded, Is.True);
                Assert.That(sink.Records, Has.Count.EqualTo(1));

                AppTelemetry.Level = TelemetryLevel.Summary;
                var summary = assets.LoadContentSceneWithProbeClock("second", "Full", () => Point(1000), () => 1000);
                Assert.That(native.SecondStarted, Is.True);
                native.SecondNative.TrySetResult(new FakeScene());
                Assert.That((await summary).IsLoaded, Is.True);
                var afterOff = AssertProbeRow(sink, 2, "second", "Completed", success: true,
                    hasQueue: true, hasNativeStart: true, hasNativeDuration: true);
                Assert.That(afterOff.ProbeSequence, Is.EqualTo(beforeOff.ProbeSequence!.Value + 1));
            });

        private static async Task WithProbeDirectory(
            Func<OneStarMaker.Runtime.AssetManagement.AssetManagement, ProbeNativeDirectory, FakeTelemetrySink, Task> run)
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            var path = Path.Combine(Path.GetTempPath(), "osm-scene-probe-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var root = CreateRoot();
            var native = new ProbeNativeDirectory(root);
            var assets = new OneStarMaker.Runtime.AssetManagement.AssetManagement();
            AppTelemetry.AddSink(sink);
            try
            {
                var session = ContentDirectorySession.Register(path, "build", "StandaloneWindows64", native);
                assets.InstallContentDirectory(session);
                try
                {
                    await run(assets, native, sink);
                }
                finally
                {
                    native.FirstNative.TrySetResult(new FakeScene());
                    native.SecondNative.TrySetResult(new FakeScene());
                    native.ThirdNative.TrySetResult(new FakeScene());
                    await assets.CloseContentDirectoryAsync();
                }
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
                UnityEngine.Object.DestroyImmediate(root);
                Directory.Delete(path, true);
            }
        }

        private static LoadProbeFields AssertProbeRow(FakeTelemetrySink sink, int count,
            string identity, string stage, bool success, bool hasQueue, bool hasNativeStart, bool hasNativeDuration)
        {
            var records = sink.Records;
            Assert.That(records, Has.Count.EqualTo(count), stage);
            var row = records[count - 1];
            Assert.That(row.Name, Is.EqualTo(TelemetryStartType.ContentSceneLoad));
            Assert.That(row.Kind, Is.EqualTo(TelemetryKind.Span));
            Assert.That(row.Payload.TargetIdentity, Is.EqualTo(identity));
            Assert.That(row.Payload.Stage, Is.EqualTo(stage));
            Assert.That(row.IsSuccess, Is.EqualTo(success), stage);
            var fields = row.Payload.LoadProbe;
            Assert.That(fields.QueueMicroseconds.HasValue, Is.EqualTo(hasQueue), stage);
            Assert.That(fields.NativeStartMicroseconds.HasValue, Is.EqualTo(hasNativeStart), stage);
            Assert.That(fields.NativeMicroseconds.HasValue, Is.EqualTo(hasNativeDuration), stage);
            return fields;
        }

        private static async Task<TException> ExpectLoadFailure<TException>(Task load)
            where TException : Exception
        {
            for (var frame = 0; !load.IsCompleted && frame < 600; frame++)
                await UniTask.Yield();
            Assert.That(load.IsCompleted, Is.True, $"Scene load did not finish with {typeof(TException).Name}.");
            try { await load; }
            catch (TException ex) { return ex; }
            throw new AssertionException($"Expected scene load to end with {typeof(TException).Name}.");
        }

        private static LoadProbeTelemetry.Point Point(long microseconds)
            => new(UnitySessionCorrelationContext.SessionId, microseconds, DateTime.UtcNow.Ticks, null);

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
            internal int CallCount => Volatile.Read(ref _calls);
            internal bool FirstStarted { get; private set; }
            internal bool SecondStarted { get; private set; }
            internal UniTaskCompletionSource FirstStartedSignal { get; } = new();
            internal UniTaskCompletionSource SecondStartedSignal { get; } = new();
            internal UniTaskCompletionSource<IBackendScene> FirstNative { get; } = new();
            internal UniTaskCompletionSource<IBackendScene> SecondNative { get; } = new();
            internal UniTaskCompletionSource<IBackendScene> ThirdNative { get; } = new();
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
                if (call == 2)
                {
                    SecondStarted = true;
                    SecondStartedSignal.TrySetResult();
                    return SecondNative.Task;
                }
                if (call == 3) return ThirdNative.Task;
                throw new InvalidOperationException("Unexpected additional native scene load.");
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
