#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using Unity.Loading;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Assets = OneStarMaker.Runtime.AssetManagement.AssetManagement;

namespace OneStarMaker.Tests.AssetManagement
{
    /// <summary>
    /// 測定用の幅を設定した AssetManagement で、content の Scene のロード・預かり・close が台帳と permit を壊さない事を確かめる。
    /// directory（native の側）は fake で、ロードの終わりを test が 1 本ずつ決める。
    /// </summary>
    public sealed class ContentSceneLoadWidthTests
    {
        [Test]
        public async Task WidthTwo_LoadsTwoIdentitiesTogether_AndTheThirdWaits()
        {
            var (assets, directory) = Create(2);
            var a = Load(assets, "A");
            var b = Load(assets, "B");
            var c = Load(assets, "C");
            Assert.That(directory.Started, Is.EqualTo(new[] { "A", "B" }));

            directory.Finish("A");
            await MeasuredSceneLoadGateTests.Ends(a);
            await MeasuredSceneLoadGateTests.Ends(directory.WaitForLoadCount(3));
            Assert.That(directory.Started, Is.EqualTo(new[] { "A", "B", "C" }));
            directory.Finish("B");
            directory.Finish("C");
            await MeasuredSceneLoadGateTests.Ends(Task.WhenAll(b, c));

            Assert.That(assets.MeasuredSceneLoadGate!.AvailablePermits, Is.EqualTo(2));
            await MeasuredSceneLoadGateTests.Ends(assets.CloseContentDirectoryAsync().AsTask());
        }

        [Test]
        public async Task WidthTwo_LoadsTheSameIdentityOnce_AndDoesNotBlockAnother()
        {
            var (assets, directory) = Create(2);
            var first = Load(assets, "A");
            var second = Load(assets, "A");
            var other = Load(assets, "B");
            Assert.That(directory.Started, Is.EqualTo(new[] { "A", "B" }));

            directory.Finish("A");
            await MeasuredSceneLoadGateTests.Ends(Task.WhenAll(first, second));
            directory.Finish("B");
            await MeasuredSceneLoadGateTests.Ends(other);

            Assert.That(directory.Started, Is.EqualTo(new[] { "A", "B" }));
            await MeasuredSceneLoadGateTests.Ends(assets.CloseContentDirectoryAsync().AsTask());
            Assert.That(directory.Unloaded, Is.EquivalentTo(new[] { "A", "B" }));
        }

        [TestCase(1)]
        [TestCase(null)]
        public async Task WidthOne_AndNoSetting_LoadOneAtATime(int? width)
        {
            var (assets, directory) = Create(width);
            Assert.That(assets.MeasuredSceneLoadGate?.Width, Is.EqualTo(width), "設定が無い時は今の gate のまま");
            var a = Load(assets, "A");
            var b = Load(assets, "B");
            Assert.That(directory.Started, Is.EqualTo(new[] { "A" }));

            directory.Finish("A");
            await MeasuredSceneLoadGateTests.Ends(a);
            await MeasuredSceneLoadGateTests.Ends(directory.WaitForLoadCount(2));
            Assert.That(directory.Started, Is.EqualTo(new[] { "A", "B" }));
            directory.Finish("B");
            await MeasuredSceneLoadGateTests.Ends(b);
            await MeasuredSceneLoadGateTests.Ends(assets.CloseContentDirectoryAsync().AsTask());
        }

        [Test]
        public async Task CanceledWait_LeavesTheIdentityLoadable()
        {
            var (assets, directory) = Create(2);
            using var cancellation = new CancellationTokenSource();
            var a = Load(assets, "A");
            var b = Load(assets, "B");
            var canceled = assets.LoadContentSceneAsync("C", "Full", ct: cancellation.Token).AsTask();

            cancellation.Cancel();
            await MeasuredSceneLoadGateTests.Cancels(canceled);
            directory.Finish("A");
            directory.Finish("B");
            await MeasuredSceneLoadGateTests.Ends(Task.WhenAll(a, b));
            Assert.That(assets.MeasuredSceneLoadGate!.AvailablePermits, Is.EqualTo(2));

            var c = Load(assets, "C");
            Assert.That(directory.Started, Is.EqualTo(new[] { "A", "B", "C" }));
            directory.Finish("C");
            await MeasuredSceneLoadGateTests.Ends(c);
            await MeasuredSceneLoadGateTests.Ends(assets.CloseContentDirectoryAsync().AsTask());
        }

        [Test]
        public async Task CloseDuringTwoLoads_WaitsForBoth_UnloadsBoth_AndRejectsLaterLoads()
        {
            var (assets, directory) = Create(2);
            var a = Load(assets, "A");
            var b = Load(assets, "B");
            var (close, closeWait) = HeldWait.Start(() => assets.CloseContentDirectoryAsync().AsTask());
            var late = Load(assets, "C");

            directory.Finish("A");
            await MeasuredSceneLoadGateTests.Ends(a);
            // close が A の permit を受け取り、次に待つ所まで進んだ後に見る。1 つで足りると見る実装は、ここで drain へ進む。
            await closeWait.Resume();
            Assert.That(directory.Drains, Is.Zero, "B がロード中のまま close が進んだ");
            Assert.That(close.IsCompleted, Is.False);

            directory.Finish("B");
            await MeasuredSceneLoadGateTests.Ends(b);
            await MeasuredSceneLoadGateTests.Ends(close);
            await MeasuredSceneLoadGateTests.WaitForCompletion(late);
            await Rejects(late);

            Assert.That(directory.Started, Is.EqualTo(new[] { "A", "B" }));
            Assert.That(directory.Unloaded, Is.EquivalentTo(new[] { "A", "B" }));
            Assert.That(directory.Closes, Is.EqualTo(1));
            foreach (var identity in new[] { "A", "B", "C" })
                Assert.That(assets.FindLoadedSceneForTests(identity), Is.Null, identity);
            Assert.That(assets.MeasuredSceneLoadGate!.AvailablePermits, Is.EqualTo(2));
        }

        // token の数は directory の session が数える。ここだけ実物の session を通す。
        [Test]
        public async Task CloseDuringTwoLoads_ReturnsEveryTokenOfTheSession()
        {
            var path = Path.Combine(Path.GetTempPath(), "osm-width-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            try
            {
                root.Initialize("build", "StandaloneWindows64", new[]
                {
                    Entry("A", "Assets/OneStarMaker/Scenes/UISystem/UIScene.unity"),
                    Entry("B", "Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.unity"),
                });
                var native = new WidthNative(root);
                var session = ContentDirectorySession.Register(path, "build", "StandaloneWindows64", native);
                var assets = new Assets(new FakeAssetBackend());
                assets.UseMeasuredSceneLoadGate(2);
                assets.InstallContentDirectory(session);
                var a = Load(assets, "A");
                var b = Load(assets, "B");
                Assert.That(native.Loads, Is.EqualTo(2));

                var close = assets.CloseContentDirectoryAsync().AsTask();
                native.First.TrySetResult(new WidthScene("A"));
                await MeasuredSceneLoadGateTests.Ends(a);
                Assert.That(close.IsCompleted, Is.False);
                native.Second.TrySetResult(new WidthScene("B"));
                await MeasuredSceneLoadGateTests.Ends(b);
                await MeasuredSceneLoadGateTests.Ends(close);

                var retention = new ContentDirectoryAssetBackend(session).CaptureRetention()!.Value;
                Assert.That(retention.LiveTokens, Is.Zero);
                Assert.That(retention.PendingOperations, Is.Zero);
                Assert.That(retention.State, Is.EqualTo(DirectoryRetentionState.Closed));
                Assert.That(native.Unloads, Is.EqualTo(2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                Directory.Delete(path, true);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task AdoptionAndCloseDuringTwoLoads_BothEnd(bool adoptionFirst)
        {
            var (assets, directory) = Create(2);
            var source = new WidthSource("SnapA");
            assets.InstallAdoptedSceneSource(source);
            var a = Load(assets, "A");
            var b = Load(assets, "B");
            Func<Task> adopt = () => assets.AdoptSceneAsync("SnapA").AsTask();
            Func<Task> stop = () => assets.CloseContentDirectoryAsync().AsTask();
            var (first, firstWait) = HeldWait.Start(adoptionFirst ? adopt : stop);
            var second = adoptionFirst ? stop() : adopt();
            var (adoption, close) = adoptionFirst ? (first, second) : (second, first);

            directory.Finish("A");
            await MeasuredSceneLoadGateTests.Ends(a);
            await firstWait.Resume();
            // close が受付を止めた後の預かりは、早く進んでも取得せずに拒まれる。取得の数では分からないので、終わっていない事を見る。
            Assert.That(first.IsCompleted, Is.False, "B がロード中のまま、先に待った側が進んだ");
            Assert.That(second.IsCompleted, Is.False);
            Assert.That(directory.Drains, Is.Zero);
            directory.Finish("B");
            await MeasuredSceneLoadGateTests.Ends(b);
            // close は順番を待つ前に受付を止めるので、どちらが先でも預かりは拒まれて終わる。
            if (!adoptionFirst) await MeasuredSceneLoadGateTests.WaitForCompletion(adoption);
            await Rejects(adoption);
            await MeasuredSceneLoadGateTests.Ends(close);

            Assert.That(source.Acquires, Is.Zero);
            Assert.That(directory.Unloaded, Is.EquivalentTo(new[] { "A", "B" }));
            Assert.That(assets.MeasuredSceneLoadGate!.AvailablePermits, Is.EqualTo(2));
        }

        [Test]
        public async Task TwoAdoptionsDuringTwoLoads_BothEnd_AndSurviveTheClose()
        {
            var (assets, directory) = Create(2);
            var source = new WidthSource("SnapA", "SnapB");
            assets.InstallAdoptedSceneSource(source);
            var a = Load(assets, "A");
            var b = Load(assets, "B");
            var (first, firstWait) = HeldWait.Start(() => assets.AdoptSceneAsync("SnapA").AsTask());
            var second = assets.AdoptSceneAsync("SnapB").AsTask();

            directory.Finish("A");
            await MeasuredSceneLoadGateTests.Ends(a);
            await firstWait.Resume();
            Assert.That(source.Acquires, Is.Zero, "B がロード中のまま預かった");
            directory.Finish("B");
            await MeasuredSceneLoadGateTests.Ends(b);
            await MeasuredSceneLoadGateTests.Ends(Task.WhenAll(first, second));

            Assert.That(assets.MeasuredSceneLoadGate!.AvailablePermits, Is.EqualTo(2));
            await MeasuredSceneLoadGateTests.Ends(assets.CloseContentDirectoryAsync().AsTask());
            Assert.That(directory.Unloaded, Is.EquivalentTo(new[] { "A", "B" }), "預かった Scene は close の対象外");
            Assert.That(assets.FindLoadedSceneForTests("SnapA"), Is.Not.Null);
            Assert.That(assets.FindLoadedSceneForTests("SnapB"), Is.Not.Null);
        }

        [Test]
        public void TheGate_CannotBeSwitchedAfterTheDirectoryIsInstalled_OrTwice()
        {
            var (installed, _) = Create(null);
            Assert.Throws<InvalidOperationException>(() => installed.UseMeasuredSceneLoadGate(2));

            var twice = new Assets(new FakeAssetBackend());
            twice.UseMeasuredSceneLoadGate(1);
            Assert.Throws<InvalidOperationException>(() => twice.UseMeasuredSceneLoadGate(2));
        }

        [TestCase(null, null)]
        [TestCase("1", 1)]
        [TestCase("2", 2)]
        public void Startup_AppliesTheConfiguredWidth(string? value, int? expected)
            => WithInitializer(value, initializer =>
            {
                initializer.RunBefore();
                Assert.That(initializer.Current, Is.Not.Null);
                Assert.That(initializer.Current!.MeasuredSceneLoadGate?.Width, Is.EqualTo(expected));
            });

        [TestCase("0")]
        [TestCase("3")]
        [TestCase("two")]
        public void Startup_FailsOnAnyOtherWidth(string value)
            => WithInitializer(value, initializer =>
            {
                LogAssert.Expect(LogType.Exception, new Regex("measurement:contentSceneLoadWidth must be 1 or 2"));
                initializer.RunBefore();
                Assert.That(initializer.Current, Is.Null);
            });

        [Test]
        public async Task TheEffectiveWidth_IsReportedOnce_AfterTheLogCanBeDelivered()
        {
            var log = new WidthLog();
            var connected = false;
            var report = AbstractApplicationInitializer.ReportMeasuredSceneLoadWidthAsync(2, log, () => connected, default).AsTask();
            Assert.That(log.Lines, Is.Empty, "未接続の間に書いた行は DebugStudio に届かない");

            connected = true;
            await MeasuredSceneLoadGateTests.Ends(report);
            Assert.That(log.Lines, Is.EqualTo(new[] { "[SceneLoadWidth] effective=2" }));
        }

        [Test]
        public async Task TheEffectiveWidth_IsNotReported_WhenTheApplicationStopsFirst()
        {
            var log = new WidthLog();
            using var stopping = new CancellationTokenSource();
            var report = AbstractApplicationInitializer.ReportMeasuredSceneLoadWidthAsync(2, log, () => false, stopping.Token).AsTask();
            stopping.Cancel();
            await MeasuredSceneLoadGateTests.Ends(report);
            Assert.That(log.Lines, Is.Empty);
        }

        private static (Assets Assets, WidthDirectory Directory) Create(int? width)
        {
            var assets = new Assets(new FakeAssetBackend());
            if (width.HasValue) assets.UseMeasuredSceneLoadGate(width.Value);
            var directory = new WidthDirectory();
            assets.InstallContentDirectory(directory);
            return (assets, directory);
        }

        private static Task<ISceneHandle> Load(Assets assets, string identity) => assets.LoadContentSceneAsync(identity, "Full").AsTask();

        private static BuildContentEntry Entry(string identity, string scenePath)
            => new(identity, "stable-" + identity, "Full", LoadableSceneIdEditorUtility.CreateLoadableSceneId(scenePath));

        private static async Task Until(Func<bool> condition)
        {
            for (var frame = 0; !condition() && frame < 600; frame++) await UniTask.Yield();
            Assert.That(condition(), Is.True, "条件が成り立たないまま終わった");
        }

        private static async Task Rejects(Task task)
        {
            try { await MeasuredSceneLoadGateTests.Ends(task); }
            catch (ContentDirectoryException) { return; }
            Assert.Fail("止めた directory が受け付けた");
        }

        private static void WithInitializer(string? width, Action<WidthInitializer> run)
        {
            const string modeKey = WidthInitializer.Prefix + "CONTENT__RUNTIMEMODE";
            const string widthKey = WidthInitializer.Prefix + "MEASUREMENT__CONTENTSCENELOADWIDTH";
            var initializer = new WidthInitializer();
            Environment.SetEnvironmentVariable(modeKey, "addressables");
            Environment.SetEnvironmentVariable(widthKey, width);
            try { run(initializer); }
            finally
            {
                initializer.RunCleanup();
                Environment.SetEnvironmentVariable(modeKey, null);
                Environment.SetEnvironmentVariable(widthKey, null);
            }
        }

        /// <summary>
        /// 操作の最初の待ちが明けた時の継続を預かり、test が走らせる。
        /// 「permit を 1 つ受け取っても進まない」事は、受け取った後まで操作を進めてから見ないと確かめられない。
        /// 継続がいつ届くかは thread の都合で変わるので、決めた回数の yield では、進む前に見終えて誤った実装を通す。
        /// </summary>
        private sealed class HeldWait : SynchronizationContext
        {
            private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _posted = new();

            private HeldWait() { }

            /// <summary>操作を始める。預かるのは、この呼び出しの中で始まった待ちの継続だけ。</summary>
            internal static (Task Operation, HeldWait Wait) Start(Func<Task> operation)
            {
                var held = new HeldWait();
                var previous = Current;
                SetSynchronizationContext(held);
                try { return (operation(), held); }
                finally { SetSynchronizationContext(previous); }
            }

            // 待ちを明けた側の thread から呼ばれうる。
            public override void Post(SendOrPostCallback callback, object? state) => _posted.Enqueue((callback, state));

            /// <summary>
            /// 継続が届くのを待ち、次の待ちか終わりまで同期に進める。届かなければ失敗する。次の待ちからは、いつもの main thread の継続に戻る。
            /// </summary>
            internal async Task Resume()
            {
                await Until(() => !_posted.IsEmpty);
                Assert.That(_posted.TryDequeue(out var posted), Is.True);
                posted.Callback(posted.State);
            }
        }

        private sealed class WidthInitializer : AbstractApplicationInitializer
        {
            internal const string Prefix = "OSMWIDTHTEST_";

            internal Assets? Current => AssetManagement as Assets;
            internal void RunBefore() => BootstrapBeforeSceneLoad(this);
            internal void RunCleanup() => BootstrapSubsystemRegistration(this);

            protected override string GetConfigFilePath() => string.Empty;
            protected override string GetEnvironmentVariablePrefix() => Prefix;
            protected override void RegisterDefaultTelemetrySink() { }
            protected override Runtime.DebugSocketServices.DebugSocketService? CreateDebugSocketService(AppConfig config) => null;
            protected override ISceneFactory CreateSceneFactory() => throw new NotSupportedException();
            protected override ILoadingDisplay CreateLoadingDisplay() => throw new NotSupportedException();
            protected override string GetUICommonPrefabAddress() => throw new NotSupportedException();
            protected override string GetSceneResourceMapAddress() => throw new NotSupportedException();
        }

        private sealed class WidthLog : Microsoft.Extensions.Logging.ILogger
        {
            internal List<string> Lines { get; } = new();
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => Lines.Add(formatter(state, exception));
        }

        private sealed class WidthScene : IBackendScene, IContentDirectoryToken, IContentSceneToken
        {
            internal WidthScene(string name) => Name = name;
            public bool IsLoaded { get; internal set; } = true;
            public string Name { get; }
            public GameObject[] GetRootGameObjects() => Array.Empty<GameObject>();
        }

        private sealed class WidthSource : IAdoptedSceneSource
        {
            internal WidthSource(params string[] identities) => ReservedIdentities = identities;
            internal int Acquires { get; private set; }
            public IReadOnlyCollection<string> ReservedIdentities { get; }

            public UniTask<IBackendScene> AcquireAsync(string sceneIdentity)
            {
                Acquires++;
                return UniTask.FromResult<IBackendScene>(new WidthScene(sceneIdentity));
            }

            public UniTask UnloadAsync(IBackendScene scene) => UniTask.CompletedTask;
        }

        /// <summary>自分ではロードの終わりを待たない directory。close が gate で待った事だけが、終端を待った理由になる。</summary>
        private sealed class WidthDirectory : IContentDirectoryBackend
        {
            private readonly Dictionary<string, UniTaskCompletionSource<IBackendScene>> _loads = new(StringComparer.Ordinal);
            private readonly Dictionary<int, TaskCompletionSource<bool>> _startSignals = new();
            private bool _accepting = true;

            internal List<string> Started { get; } = new();
            internal List<string> Unloaded { get; } = new();
            internal int Drains { get; private set; }
            internal int Closes { get; private set; }

            internal void Finish(string identity) => _loads[identity].TrySetResult(new WidthScene(identity));

            internal Task WaitForLoadCount(int count)
            {
                if (Started.Count >= count) return Task.CompletedTask;

                if (!_startSignals.TryGetValue(count, out var started))
                    _startSignals.Add(count, started = new(TaskCreationOptions.RunContinuationsAsynchronously));
                return started.Task;
            }

            public string BuildIdentity => "width";
            public string Target => "StandaloneWindows64";
            public string CachePrefix => "directory:width:";
            public AssetKey GetObjectKey(string logicalKey, string representation) => throw new NotSupportedException();
            public UniTask<IBackendAsset> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct) where T : UnityEngine.Object
                => throw new NotSupportedException();

            public UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct)
            {
                var load = new UniTaskCompletionSource<IBackendScene>();
                _loads[sceneIdentity] = load;
                Started.Add(sceneIdentity);
                if (_startSignals.Remove(Started.Count, out var started))
                    started.SetResult(true);
                return load.Task;
            }

            public UniTask<IBackendInstance> InstantiateAsync(string logicalKey, string representation, Transform? parent, bool worldSpace, CancellationToken ct)
                => throw new NotSupportedException();
            public UniTask UnloadSceneAsync(IBackendScene scene) { Unloaded.Add(scene.Name); return UniTask.CompletedTask; }
            public void ReleaseSceneAfterUnityShutdown(IBackendScene scene) { }
            public void ReleaseSceneTokenAfterPlayStop(IBackendScene scene) { }
            public void Release(IBackendAsset asset) { }
            public void ConfigureCacheEviction(Action evictRevisionEntries) { }
            public void BeginStop() => _accepting = false;
            public UniTask StopAndDrainAsync() { Drains++; return UniTask.CompletedTask; }
            public void EnsureAccepting()
            {
                if (!_accepting) throw new ContentDirectoryException(ContentDirectoryFailureCode.DirectoryNotRegistered, "Stopped.");
            }
            public UniTask CloseAsync() { Closes++; return UniTask.CompletedTask; }
            public void CompletePlayStop() { }
            public void BeginSynchronousShutdown() { }
        }

        private sealed class WidthNative : IContentNativeDirectory
        {
            private readonly BuildContentRoot _root;
            internal WidthNative(BuildContentRoot root) => _root = root;
            internal UniTaskCompletionSource<IContentSceneToken> First { get; } = new();
            internal UniTaskCompletionSource<IContentSceneToken> Second { get; } = new();
            internal int Loads { get; private set; }
            internal int Unloads { get; private set; }

            public bool Register(string path) => true;
            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() { }
            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
                => ++Loads == 1 ? First.Task : Loads == 2 ? Second.Task : throw new InvalidOperationException("Unexpected scene load.");
            public UniTask UnloadSceneAsync(IContentSceneToken scene) { Unloads++; return UniTask.CompletedTask; }
            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => throw new NotSupportedException();
            public void Release(IContentAssetToken asset) { }
        }
    }
}
