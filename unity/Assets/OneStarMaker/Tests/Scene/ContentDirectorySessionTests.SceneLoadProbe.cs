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
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.AssetTelemetry;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using Unity.Loading;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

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
            long time = 0;
            long Now() => Interlocked.Read(ref time);
            LoadProbeTelemetry.Point Capture() => Point(Now());
            var assets = Observed(new ContentSceneLoadObserver(Capture, Now));
            assets.InstallContentDirectory(session);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                session.BeginAppendWait();
                var first = assets.LoadContentSceneAsync("first", "Full");
                await UniTask.Yield();
                Interlocked.Exchange(ref time, 200);
                var second = assets.LoadContentSceneAsync("second", "Full");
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

                Assert.That(sink.Records.Count, Is.EqualTo(2));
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
                Assert.That(sink.Records.Count, Is.EqualTo(4));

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
            var assets = Observed(new ContentSceneLoadObserver());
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
                Assert.That(sink.Writes, Is.EqualTo(2), "sink に届いていなければ、失敗の確認になっていない");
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
        {
            var clockReads = 0;
            long Now() { clockReads++; return 1000; }
            LoadProbeTelemetry.Point Capture() => Point(Now());
            return WithProbeDirectory(async (assets, native, sink) =>
            {
                // Bracket the Off load with Summary rows to check that it consumes no probe sequence.
                AppTelemetry.Level = TelemetryLevel.Summary;
                var missing = assets.LoadContentSceneAsync("missing", "Full").AsTask();
                await ExpectLoadFailure<ContentDirectoryException>(missing);
                var beforeOff = AssertProbeRow(sink, 1, "missing", "Failed", success: false,
                    hasQueue: true, hasNativeStart: false, hasNativeDuration: false);
                Assert.That(beforeOff.ProbeSequence, Is.Not.Null);

                AppTelemetry.Level = TelemetryLevel.Off;
                Assert.That(clockReads, Is.Positive, "数えている時計を計測が読んでいない");
                clockReads = 0;
                var off = assets.LoadContentSceneAsync("first", "Full");
                Assert.That(native.FirstStarted, Is.True);
                native.FirstNative.TrySetResult(new FakeScene());
                Assert.That((await off).IsLoaded, Is.True);
                // 時計が投げる形では、観測の例外を止める包みが飲み込むので、読んだ回数で見る。
                Assert.That(clockReads, Is.Zero, "Off read the probe clock.");
                Assert.That(sink.Records.Count, Is.EqualTo(1));

                AppTelemetry.Level = TelemetryLevel.Summary;
                var summary = assets.LoadContentSceneAsync("second", "Full");
                Assert.That(native.SecondStarted, Is.True);
                native.SecondNative.TrySetResult(new FakeScene());
                Assert.That((await summary).IsLoaded, Is.True);
                var afterOff = AssertProbeRow(sink, 2, "second", "Completed", success: true,
                    hasQueue: true, hasNativeStart: true, hasNativeDuration: true);
                Assert.That(afterOff.ProbeSequence, Is.EqualTo(beforeOff.ProbeSequence!.Value + 1));
            }, new ContentSceneLoadObserver(Capture, Now));
        }

        /// <summary>
        /// 開始から終わりまでの観測点で 1 度でも Off なら、終わる前に Summary へ戻しても行を出さない。
        /// Off のまま終える形は、途中の Off を覚えない実装でも 0 行になるので使わない。
        /// </summary>
        [Test]
        public async Task SceneLoadProbeInterruptedByOffWritesNothing()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            int Rows(string identity) => sink.Records.Count(row => row.Payload.TargetIdentity == identity);
            try
            {
                // gate の取得だけが Off。native の開始からは Summary。
                await WithProbeBackend(async (assets, backend) =>
                {
                    var (first, waiting) = StartTwo(assets, backend);
                    AppTelemetry.Level = TelemetryLevel.Off;
                    backend.Starting = () => AppTelemetry.Level = TelemetryLevel.Summary;
                    await FinishTwo(backend, first, waiting);
                    Assert.That(AppTelemetry.Level, Is.EqualTo(TelemetryLevel.Summary));
                    Assert.That(Rows("second"), Is.Zero, "待ちの終わりが Off だった");
                });

                // native の終わりだけが Off。
                sink.ClearRecords();
                await WithProbeBackend(async (assets, backend) =>
                {
                    AppTelemetry.Level = TelemetryLevel.Summary;
                    var load = assets.LoadContentSceneAsync("first", "Full").AsTask();
                    AppTelemetry.Level = TelemetryLevel.Off;
                    backend.NativeEndNotified = () => AppTelemetry.Level = TelemetryLevel.Summary;
                    backend.FirstNative.TrySetResult(new FakeScene());
                    await Ends(load);
                    Assert.That(AppTelemetry.Level, Is.EqualTo(TelemetryLevel.Summary));
                    Assert.That(Rows("first"), Is.Zero, "native の終わりが Off だった");
                });

                // 始まりだけが Off。
                sink.ClearRecords();
                await WithProbeBackend(async (assets, backend) =>
                {
                    AppTelemetry.Level = TelemetryLevel.Off;
                    backend.Starting = () => AppTelemetry.Level = TelemetryLevel.Summary;
                    var load = assets.LoadContentSceneAsync("first", "Full").AsTask();
                    Assert.That(AppTelemetry.Level, Is.EqualTo(TelemetryLevel.Summary));
                    backend.FirstNative.TrySetResult(new FakeScene());
                    await Ends(load);
                    Assert.That(Rows("first"), Is.Zero, "始まりが Off だった");
                });

                // 対照: どの観測点も Off を見なければ、間に Off があっても 1 行出る。
                sink.ClearRecords();
                await WithProbeBackend(async (assets, backend) =>
                {
                    var (first, waiting) = StartTwo(assets, backend);
                    AppTelemetry.Level = TelemetryLevel.Off;
                    AppTelemetry.Level = TelemetryLevel.Summary;
                    await FinishTwo(backend, first, waiting);
                    Assert.That(Rows("second"), Is.EqualTo(1));
                });
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }

            static (Task First, Task Waiting) StartTwo(OneStarMaker.Runtime.AssetManagement.AssetManagement assets, ProbeBackend backend)
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                var first = assets.LoadContentSceneAsync("first", "Full").AsTask();
                var waiting = assets.LoadContentSceneAsync("second", "Full").AsTask();
                Assert.That(backend.SecondStarted, Is.False);
                return (first, waiting);
            }

            static async Task FinishTwo(ProbeBackend backend, Task first, Task waiting)
            {
                backend.FirstNative.TrySetResult(new FakeScene());
                await Ends(first);
                await Ends(backend.SecondStartedSignal.Task.AsTask());
                backend.SecondNative.TrySetResult(new FakeScene());
                await Ends(waiting);
            }

            static async Task WithProbeBackend(Func<OneStarMaker.Runtime.AssetManagement.AssetManagement, ProbeBackend, Task> run)
            {
                var backend = new ProbeBackend();
                var assets = Observed(new ContentSceneLoadObserver());
                assets.InstallContentDirectory(backend);
                try { await run(assets, backend); }
                finally
                {
                    backend.FirstNative.TrySetResult(new FakeScene());
                    backend.SecondNative.TrySetResult(new FakeScene());
                    assets.CompleteContentDirectoryPlayStop();
                }
            }
        }

        // 計測は観測を渡した時だけ動く。引数なしの constructor で作ると、計測なしのまま緑になる。
        private static OneStarMaker.Runtime.AssetManagement.AssetManagement Observed(ContentSceneLoadObserver observer)
            => new(new AddressableBackend(), null, observer);

        private static async Task WithProbeDirectory(
            Func<OneStarMaker.Runtime.AssetManagement.AssetManagement, ProbeNativeDirectory, FakeTelemetrySink, Task> run,
            ContentSceneLoadObserver? observer = null)
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            var path = Path.Combine(Path.GetTempPath(), "osm-scene-probe-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var root = CreateRoot();
            var native = new ProbeNativeDirectory(root);
            var assets = Observed(observer ?? new ContentSceneLoadObserver());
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
            Assert.That(records.Count, Is.EqualTo(count), stage);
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

        private static async Task Ends(Task task)
        {
            for (var frame = 0; !task.IsCompleted && frame < 600; frame++)
                await UniTask.Yield();
            Assert.That(task.IsCompleted, Is.True, "待ちが終わらない");
            await task;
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
            internal int Writes { get; private set; }
            public void Dispose() { }
            public void Write(in TelemetryRecord record)
            {
                Writes++;
                throw new InvalidOperationException("probe sink failure");
            }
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
            /// <summary>native の開始を知らせる前と、終わりを知らせた後に呼ぶ。</summary>
            public Action? Starting { get; set; }
            public Action? NativeEndNotified { get; set; }
            private int _calls;
            public AssetKey GetObjectKey(string logicalKey, string representation) => throw new NotSupportedException();
            public UniTask<IBackendAsset> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct) => throw new NotSupportedException();
            public async UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct, IContentSceneLoadObservation? observation)
            {
                Starting?.Invoke();
                observation?.NativeStarted();
                var call = Interlocked.Increment(ref _calls);
                if (call == 1) FirstStarted.TrySetResult();
                else { SecondStarted = true; SecondStartedSignal.TrySetResult(); }
                var result = await (call == 1 ? FirstNative.Task : SecondNative.Task);
                observation?.NativeEnded();
                NativeEndNotified?.Invoke();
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
            internal UniTaskCompletionSource<IContentSceneToken> FirstNative { get; } = new();
            internal UniTaskCompletionSource<IContentSceneToken> SecondNative { get; } = new();
            internal UniTaskCompletionSource<IContentSceneToken> ThirdNative { get; } = new();
            public bool Register(string path) => true;
            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() { }
            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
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
            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => throw new NotSupportedException();
            public void Release(IContentAssetToken asset) { }
            public UniTask UnloadSceneAsync(IContentSceneToken scene) => UniTask.CompletedTask;
        }

        private sealed class FakeScene : IBackendScene, IContentDirectoryToken, IContentSceneToken
        {
            public bool IsLoaded => true;
            public string Name => "probe";
            public GameObject[] GetRootGameObjects() => Array.Empty<GameObject>();
        }
    }
}
