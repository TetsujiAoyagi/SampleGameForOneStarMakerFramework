#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.Logging;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.UpdateSystem.World;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Runtime.UpdateSystem.Api;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using Unity.Loading;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Bootstrap
{
    /// <summary>
    /// initializer の失敗経路のうち、既存の起動テストが通らないものを派生 harness で確かめる。
    /// <list type="bullet">
    /// <item><description>BeforeSceneLoad の途中の hook が投げたとき、作り済みの常駐サービスが破棄され、それまでの hook は作り済みのサービスを accessor で読めていたこと。</description></item>
    /// <item><description>サービスが揃った後（telemetry sink の登録）で投げたとき、VFX を含む全サービスとテスト用の static が戻ること。</description></item>
    /// <item><description>起動で作った Coordinator に、起動の logger factory の logger が結ばれていること。</description></item>
    /// <item><description>UICommon の root に component が無いとき、load-ui-common で失敗し、ReleaseAll がロードした root を破棄しにいくこと。</description></item>
    /// </list>
    /// config file は使わず、環境変数で Addressables モードを指定する（Content Directory の判定を通さない）。
    /// </summary>
    [TestFixture]
    public sealed class BeforeSceneLoadServiceStagingTests
    {
        private const string Prefix = "BSSTEST_";
        private const string ContentModeKey = Prefix + "CONTENT__RUNTIMEMODE";

        private StagingInitializer? _initializer;

        [SetUp]
        public void SetUp()
        {
            Environment.SetEnvironmentVariable(ContentModeKey, "addressables");
        }

        [TearDown]
        public void TearDown()
        {
            // ReleaseAll を通して PlayerLoop の UpdateSystemHost、ActiveVfxRuntimeHost、AppTelemetry の sink を戻す。
            if (_initializer != null)
                _initializer.RunCleanup();
            _initializer = null;
            Environment.SetEnvironmentVariable(ContentModeKey, null);
        }

        [Test]
        public void HookFailureMidway_ReleasesServicesBuiltBeforeIt()
        {
            _initializer = new StagingInitializer { ThrowFromVfxBackend = true };

            LogAssert.Expect(LogType.Exception, new Regex("staging: CreateVfxBackend failed"));
            _initializer.RunBefore();

            Assert.That(_initializer.VfxHookSawUpdateCoordinator, Is.True, "UpdateSystemHost が VFX の hook より前に見えていない");
            Assert.That(_initializer.VfxHookSawLoggerFactory, Is.True, "LoggerFactory が VFX の hook より前に見えていない");
            Assert.That(_initializer.CurrentUpdateCoordinator, Is.Null);
            Assert.That(_initializer.CurrentLoggerFactory, Is.Null);
            Assert.That(UpdateSystemRuntime.Coordinator, Is.Null, "作り済みの UpdateSystemHost が PlayerLoop に残っている");
        }

        [Test]
        public void HookFailureAfterAllServices_ReleasesEveryServiceAndTheVfxStatic()
        {
            _initializer = new StagingInitializer { ThrowFromTelemetrySink = true };

            LogAssert.Expect(LogType.Exception, new Regex("staging: RegisterDefaultTelemetrySink failed"));
            _initializer.RunBefore();

            Assert.That(_initializer.SinkHookSawLoggerFactory, Is.True);
            Assert.That(_initializer.SinkHookSawVfx, Is.True);
            Assert.That(_initializer.SinkHookSawActiveVfxHost, Is.True);
            Assert.That(_initializer.CurrentVfx, Is.Null);
            Assert.That(_initializer.CurrentLoggerFactory, Is.Null);
            Assert.That(_initializer.CurrentUpdateCoordinator, Is.Null);
            Assert.That(AbstractApplicationInitializer.ActiveVfxRuntimeHost, Is.Null);
            Assert.That(UpdateSystemRuntime.Coordinator, Is.Null);
        }

        [Test]
        public void ReleaseAllInsideUpdateSystemHostHook_TheReturnedHostIsStillReleased()
        {
            // hook が ReleaseAll を呼んでから host を返す。ReleaseAll が config を null に戻すので、続く閾値の読み込みが投げ、
            // catch の ReleaseAll が走る。戻り値の host がその ReleaseAll から見えていなければ PlayerLoop に残る。
            _initializer = new StagingInitializer { ReleaseAllInsideUpdateSystemHostHook = true };

            LogAssert.Expect(LogType.Exception, new Regex("NullReferenceException"));
            _initializer.RunBefore();

            Assert.That(_initializer.UpdateSystemHostHookReturnedHost, Is.True);
            Assert.That(_initializer.CurrentUpdateCoordinator, Is.Null);
            Assert.That(UpdateSystemRuntime.Coordinator, Is.Null, "hook が ReleaseAll の後に返した UpdateSystemHost が PlayerLoop に残っている");
        }

        [Test]
        public void ReleaseAllInsideLoggerFactoryHook_TheNextHookSeesTheReturnedFactoryAndItIsReleased()
        {
            // hook が ReleaseAll を呼んでから logger factory を返す。次の VFX の hook は accessor でそれを読める。
            // UpdateSystemHost は ReleaseAll で破棄済みなので、その後の VfxRuntimeHost.Create の引数で投げる（分割前も同じ）。
            _initializer = new StagingInitializer { ReleaseAllInsideLoggerFactoryHook = true };

            LogAssert.Expect(LogType.Exception, new Regex("NullReferenceException"));
            _initializer.RunBefore();

            Assert.That(_initializer.VfxHookSawLoggerFactory, Is.True, "hook が ReleaseAll の後に返した LoggerFactory が次の hook から見えない");
            Assert.That(_initializer.VfxHookSawUpdateCoordinator, Is.False);
            Assert.That(_initializer.CurrentLoggerFactory, Is.Null, "hook が ReleaseAll の後に返した LoggerFactory が破棄されていない");
            Assert.That(UpdateSystemRuntime.Coordinator, Is.Null);
        }

        [Test]
        public void UpdateElementFailure_IsWrittenToTheBootstrapLoggerFactory()
        {
            var provider = new CapturingLoggerProvider(typeof(UpdateCoordinator).FullName!);
            _initializer = new StagingInitializer { ExtraLoggerProvider = provider };
            _initializer.RunBefore();
            var coordinator = UpdateSystemRuntime.Coordinator!;
            Assert.That(coordinator, Is.Not.Null);
            coordinator.RegisterElement("StagingFailure", new FailingUpdateElement());
            coordinator.ActivatePendingRegistrations();

            LogAssert.Expect(LogType.Error, new Regex("staging: element update failed"));
            coordinator.RunUpdate(0.1f, 0.1f);

            Assert.That(provider.Records, Has.Count.EqualTo(1));
            Assert.That(provider.Records[0].Level, Is.EqualTo(LogLevel.Error));
            Assert.That(provider.Records[0].Exception!.Message, Is.EqualTo("staging: element update failed"));
            Assert.That(provider.Records[0].Message, Does.Contain("type=" + typeof(FailingUpdateElement).FullName));
        }

        /// <summary>計測の未接続は正常な形なので、起動処理が渡し忘れても警告は出ない。起動が作った物そのもので load して見る。</summary>
        [Test]
        public async Task StartupConnectsSceneLoadTelemetry()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            var path = Path.Combine(Path.GetTempPath(), "osm-staging-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            ContentDirectorySession? session = null;
            try
            {
                root.Initialize("staging", "StandaloneWindows64", new[]
                {
                    new BuildContentEntry("Staged", "stable-staged", "Full", LoadableSceneIdEditorUtility.CreateLoadableSceneId(
                        "Assets/OneStarMaker/Scenes/UISystem/UIScene.unity")),
                });
                _initializer = new StagingInitializer();
                _initializer.RunBefore();
                var assets = (Runtime.AssetManagement.AssetManagement)_initializer.CurrentAssetManager!;
                session = ContentDirectorySession.Register(path, "staging", "StandaloneWindows64",
                    new StagingNativeDirectory(root) { Scene = new StagingScene() });
                assets.InstallContentDirectory(session);
                _initializer.SetContentSession(session);
                // 水準は起動が config から決めるので、起動の後に上げる。
                AppTelemetry.Level = TelemetryLevel.Summary;
                AppTelemetry.AddSink(sink);

                Assert.That((await assets.LoadContentSceneAsync("Staged", "Full")).IsLoaded, Is.True);

                var row = sink.Records.Single(record => record.Name == TelemetryStartType.ContentSceneLoad);
                Assert.That(row.Payload.TargetIdentity, Is.EqualTo("Staged"));
                Assert.That(row.Payload.Stage, Is.EqualTo("Completed"));
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                _initializer?.RunCleanup();
                session?.CompletePlayStop();
                AppTelemetry.Level = previous;
                UnityEngine.Object.DestroyImmediate(root);
                Directory.Delete(path);
            }
        }

        [Test]
        public async Task UiCommonRootWithoutComponent_FailsAtLoadUiCommonAndDestroysTheOwnedRoot()
        {
            _initializer = new StagingInitializer();
            _initializer.RunBefore();

            var backend = new FakeAssetBackend();
            var uiRoot = new GameObject("UICommon");
            backend.SetSceneRoots(StagingInitializer.UiCommonAddress, uiRoot);
            _initializer.ReplaceAssetManagement(new Runtime.AssetManagement.AssetManagement(backend));
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("AfterSceneLoad failed at stage 'load-ui-common'"));
                // loader が記録した root を ReleaseAll が Destroy する。EditMode では Unity がこのエラーを出す。
                LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
                _initializer.RunAfter();
                await _initializer.Failed.Task;

                Assert.That(_initializer.FailureStage, Is.EqualTo("load-ui-common"));
                Assert.That(_initializer.FailureMessage,
                    Is.EqualTo("UICommon component not found on prefab: " + StagingInitializer.UiCommonAddress));
                Assert.That(backend.LoadSceneCallCount, Is.EqualTo(1));
                Assert.That(_initializer.CurrentUpdateCoordinator, Is.Null);
            }
            finally
            {
                if (uiRoot != null) UnityEngine.Object.DestroyImmediate(uiRoot);
            }
        }

        [Test]
        public Task CancelFailure_FirstCleanupReleasesResources() => CheckCancellation(1);

        [Test]
        public Task CancelFailure_ReportsEachAndContinues() => CheckCancellation(2);

        [TestCase(false)]
        [TestCase(true)]
        public Task CancelSuccess_NoExtraNotifications(bool withCallbacks) =>
            CheckCancellation(0, withCallbacks);

        private sealed class FlushSink : ITelemetrySink
        {
            private readonly Action _observe;
            public FlushSink(Action observe) => _observe = observe;
            public int FlushCount { get; private set; }
            public void Write(in TelemetryRecord record) { }
            public void Flush()
            {
                FlushCount++;
                _observe();
            }
            public void Dispose() { }
        }

        private async Task CheckCancellation(int failures, bool withCallbacks = true)
        {
            var app = _initializer = new StagingInitializer();
            app.RunBefore();
            var backend = new FakeAssetBackend();
            var assets = new Runtime.AssetManagement.AssetManagement(backend);
            app.ReplaceAssetManagement(assets);
            var root = new GameObject("Shutdown UI");
            var map = ScriptableObject.CreateInstance<SceneResourceMap>();
            GameObject? prefab = null;
            var exceptions = new List<string>();
            void Capture(string message, string stack, LogType type)
            {
                if (type == LogType.Exception) exceptions.Add(message);
            }

            try
            {
                var scene = new SceneAssetDescription { SceneIdentity = "ShutdownScene" };
                scene.AddPayload(string.Empty, new AssetReference("Assets/Scenes/Shutdown.unity"));
                await assets.LoadSceneAsync("ShutdownScene", scene, string.Empty);
                prefab = assets.LoadAppAssetSync<GameObject>(AssetKey.FromAddress("Assets/Shutdown.prefab")).Value;
                using var director = new SceneDirector(new FakeSceneFactory(), root.AddComponent<UICommon>(),
                    map, new FakeLoadingDisplay(), assets);
                var closed = director.Closed;
                var fields = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(AbstractApplicationInitializer).GetField("_sceneDirector", fields)!.SetValue(app, director);
                var source = typeof(AbstractApplicationInitializer).GetField("_cts", fields)!;
                var token = ((CancellationTokenSource)source.GetValue(app)!).Token;
                var order = new List<string>();
                bool releasedAtFlush = false;
                var sink = new FlushSink(() =>
                {
                    order.Add("flush");
                    releasedAtFlush = token.IsCancellationRequested && source.GetValue(app) == null
                        && app.CurrentLoggerFactory == null && app.CurrentUpdateCoordinator == null
                        && app.CurrentVfx == null && AbstractApplicationInitializer.ActiveVfxRuntimeHost == null
                        && UpdateSystemRuntime.Coordinator == null && closed.IsCancellationRequested
                        && backend.ReleaseCallCount == 1 && assets.LoadedAssetCountForTests == 0;
                });
                AppTelemetry.AddSink(sink);

                bool Live() => app.CurrentLoggerFactory != null && app.CurrentUpdateCoordinator != null
                    && app.CurrentVfx != null && AbstractApplicationInitializer.ActiveVfxRuntimeHost != null
                    && UpdateSystemRuntime.Coordinator != null && !closed.IsCancellationRequested
                    && backend.ReleaseCallCount == 0 && sink.FlushCount == 0;
                Assert.IsTrue(Live());
                Assert.IsFalse(token.IsCancellationRequested);
                Assert.IsTrue(prefab != null);
                Assert.AreEqual(1, assets.LoadedAssetCountForTests);
                Assert.AreEqual(1, backend.LoadSceneCallCount);
                Assert.AreEqual(0, backend.UnloadSceneCallCount);

                var observations = new List<bool>();
                int thrown = 0;
                Application.logMessageReceived += Capture;
                if (withCallbacks)
                {
                    token.Register(() =>
                    {
                        order.Add("first");
                        observations.Add(Live());
                    });
                    for (int i = 0; i < failures; i++)
                    {
                        string message = $"staging: cancellation failure {i}";
                        token.Register(() =>
                        {
                            order.Add("throw");
                            thrown++;
                            throw new InvalidOperationException(message);
                        });
                        LogAssert.Expect(LogType.Exception,
                            new Regex(@"^InvalidOperationException: staging: cancellation failure [01]\b"));
                    }
                    token.Register(() =>
                    {
                        order.Add("last");
                        observations.Add(Live());
                    });
                }

                // 登録の逆順に通知。複数の失敗は相互の順を問わず、個別の文言を別に確認する。
                var expected = new List<string>();
                if (withCallbacks)
                {
                    expected.Add("last");
                    for (int i = 0; i < failures; i++) expected.Add("throw");
                    expected.Add("first");
                }
                expected.Add("flush");

                // TearDown で再び終了を呼ぶ前に、初回だけで全て解放されたことを確認する。
                for (int pass = 0; pass < 2; pass++)
                {
                    app.RunCleanup();
                    Assert.IsTrue(token.IsCancellationRequested);
                    Assert.IsNull(source.GetValue(app));
                    Assert.IsNull(app.CurrentLoggerFactory);
                    Assert.IsNull(app.CurrentVfx);
                    Assert.IsNull(app.CurrentUpdateCoordinator);
                    Assert.IsNull(AbstractApplicationInitializer.ActiveVfxRuntimeHost);
                    Assert.IsNull(UpdateSystemRuntime.Coordinator);
                    Assert.IsTrue(closed.IsCancellationRequested);
                    Assert.AreEqual(1, backend.ReleaseCallCount);
                    Assert.AreEqual(0, backend.UnloadSceneCallCount);
                    Assert.AreEqual(0, assets.LoadedAssetCountForTests);
                    Assert.AreEqual(1, sink.FlushCount);
                    CollectionAssert.AreEqual(expected, order);
                    Assert.IsTrue(releasedAtFlush);
                    Assert.AreEqual(withCallbacks ? 2 : 0, observations.Count);
                    Assert.IsTrue(observations.TrueForAll(live => live));
                    Assert.AreEqual(failures, thrown);
                    Assert.AreEqual(failures, exceptions.Count);
                    for (int i = 0; i < failures; i++)
                        Assert.AreEqual(1, exceptions.FindAll(x => x.StartsWith(
                            $"InvalidOperationException: staging: cancellation failure {i}", StringComparison.Ordinal)).Count);
                }
            }
            finally
            {
                Application.logMessageReceived -= Capture;
                if (prefab != null) UnityEngine.Object.DestroyImmediate(prefab);
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                if (map != null) UnityEngine.Object.DestroyImmediate(map);
            }
        }

        [Test]
        public Task StoppedUiCommonLoadKeepsNextStartupAlive()
            => CheckUiCommonFailure(new ObjectDisposedException("old scene load"), stopped: true);

        [Test]
        public Task StoppedUiCommonBackendFailureKeepsNextStartupAlive()
            => CheckUiCommonFailure(new ContentDirectoryException(ContentDirectoryFailureCode.OperationFailed,
                "old backend failed"), stopped: true);

        [Test]
        public Task CurrentUiCommonDisposalIsStartupFailure()
            => CheckUiCommonFailure(new ObjectDisposedException("current scene load"), stopped: false);

        private async Task CheckUiCommonFailure(Exception failure, bool stopped)
        {
            _initializer = new StagingInitializer();
            _initializer.RunBefore();
            var oldBackend = new LifetimeBackend();
            _initializer.ReplaceAssetManagement(new Runtime.AssetManagement.AssetManagement(oldBackend));
            var oldStartup = _initializer.RunAfterToCompletion();
            Assert.That(oldBackend.SceneLoads, Has.Count.EqualTo(1), "UICommon の直接ロードが開始");
            Assert.That(oldStartup.Status, Is.EqualTo(UniTaskStatus.Pending));
            if (!stopped)
            {
                LogAssert.Expect(LogType.Error, new Regex("AfterSceneLoad failed at stage 'load-ui-common'"));
                oldBackend.SceneLoads[0].TrySetException(failure);
                await oldStartup;
                Assert.That(_initializer.FailureStage, Is.EqualTo("load-ui-common"));
                Assert.That(_initializer.CurrentUpdateCoordinator, Is.Null);
                return;
            }

            _initializer.RunCleanup();
            _initializer.RunBefore();
            var nextService = _initializer.CurrentUpdateCoordinator;
            Assert.That(nextService, Is.Not.Null);
            var nextBackend = new LifetimeBackend();
            var nextAssets = new Runtime.AssetManagement.AssetManagement(nextBackend);
            _initializer.ReplaceAssetManagement(nextAssets);
            var asset = new TextAsset("next Play");
            var path = Path.Combine(Path.GetTempPath(), "osm-staging-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            var native = new StagingNativeDirectory(root);
            ContentDirectorySession? nextSession = null;
            try
            {
                root.Initialize("staging", "StandaloneWindows64", Array.Empty<BuildContentEntry>());
                nextSession = ContentDirectorySession.Register(path, "staging", "StandaloneWindows64", native);
                nextAssets.InstallContentDirectory(nextSession);
                _initializer.SetContentSession(nextSession);
                nextBackend.SyncLoad = () => new LifetimeAsset(asset);
                var keep = nextAssets.LoadAppAssetSync<TextAsset>(AssetKey.FromAddress("next Play"));
                oldBackend.SceneLoads[0].TrySetException(failure);
                await oldStartup;

                Assert.That(_initializer.CurrentUpdateCoordinator, Is.SameAs(nextService));
                Assert.That(_initializer.CurrentAssetManager, Is.SameAs(nextAssets));
                Assert.That(_initializer.CurrentContentSession, Is.SameAs(nextSession));
                Assert.That(nextAssets.IsInstalledContentDirectory(nextSession), Is.True);
                Assert.That(native.Unregisters, Is.Zero);
                Assert.That(_initializer.FailureStage, Is.Empty);
                Assert.That(nextBackend.Released, Is.Empty);
                Assert.That(keep.Value, Is.SameAs(asset));
            }
            finally
            {
                _initializer.RunCleanup();
                nextSession?.CompletePlayStop();
                UnityEngine.Object.DestroyImmediate(asset);
                UnityEngine.Object.DestroyImmediate(root);
                Directory.Delete(path);
            }
        }

        private sealed class StagingNativeDirectory : IContentNativeDirectory
        {
            private readonly BuildContentRoot _root;
            internal int Unregisters { get; private set; }
            internal IBackendScene? Scene { get; set; }
            internal StagingNativeDirectory(BuildContentRoot root) => _root = root;
            public bool Register(string path) => true;
            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() => Unregisters++;
            public UniTask<IBackendAsset> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object
                => throw new NotSupportedException();
            public UniTask<IBackendScene> LoadSceneAsync(BuildContentEntry entry, SceneLoadOptions options)
                => Scene != null ? UniTask.FromResult(Scene) : throw new NotSupportedException();
            public UniTask UnloadSceneAsync(IBackendScene scene) => throw new NotSupportedException();
            public UniTask<IBackendInstance> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace)
                => throw new NotSupportedException();
            public void Release(IBackendAsset asset) => throw new NotSupportedException();
        }

        private sealed class StagingScene : IBackendScene
        {
            public bool IsLoaded => true;
            public string Name => "Staged";
            public GameObject[] GetRootGameObjects() => Array.Empty<GameObject>();
        }

        private sealed class FailingUpdateElement : IUpdateElement
        {
            public void OnElementStart()
            {
            }

            public void OnElementUpdate(in UpdateFrameContext context)
                => throw new InvalidOperationException("staging: element update failed");

            public void OnElementLateUpdate(in UpdateFrameContext context)
            {
            }
        }

        /// <summary>1 つの category の記録だけを集める。</summary>
        private sealed class CapturingLoggerProvider : ILoggerProvider
        {
            private readonly string _category;

            internal CapturingLoggerProvider(string category) => _category = category;

            internal List<(LogLevel Level, Exception? Exception, string Message)> Records { get; } = new();

            public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName)
                => new CapturingLogger(categoryName == _category ? Records : null);

            public void Dispose()
            {
            }

            private sealed class CapturingLogger : Microsoft.Extensions.Logging.ILogger
            {
                private readonly List<(LogLevel, Exception?, string)>? _records;

                internal CapturingLogger(List<(LogLevel, Exception?, string)>? records) => _records = records;

                public void Log<TState>(
                    LogLevel logLevel,
                    EventId eventId,
                    TState state,
                    Exception? exception,
                    Func<TState, Exception?, string> formatter)
                    => _records?.Add((logLevel, exception, formatter(state, exception)));

                public bool IsEnabled(LogLevel logLevel) => true;

                public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            }
        }

        private sealed class StagingInitializer : AbstractApplicationInitializer
        {
            internal const string UiCommonAddress = "staging-ui";

            internal bool ThrowFromVfxBackend { get; set; }
            internal bool ThrowFromTelemetrySink { get; set; }
            internal bool ReleaseAllInsideUpdateSystemHostHook { get; set; }
            internal bool ReleaseAllInsideLoggerFactoryHook { get; set; }
            internal ILoggerProvider? ExtraLoggerProvider { get; set; }
            internal bool UpdateSystemHostHookReturnedHost { get; private set; }

            internal bool VfxHookSawUpdateCoordinator { get; private set; }
            internal bool VfxHookSawLoggerFactory { get; private set; }
            internal bool SinkHookSawLoggerFactory { get; private set; }
            internal bool SinkHookSawVfx { get; private set; }
            internal bool SinkHookSawActiveVfxHost { get; private set; }

            internal UniTaskCompletionSource Failed { get; } = new();
            internal string FailureStage { get; private set; } = string.Empty;
            internal string FailureMessage { get; private set; } = string.Empty;

            internal object? CurrentUpdateCoordinator => UpdateCoordinator;
            internal object? CurrentLoggerFactory => LoggerFactory;
            internal object? CurrentVfx => Vfx;
            internal IAssetManagement? CurrentAssetManager => AssetManagement;
            private static readonly FieldInfo ContentSessionField = typeof(AbstractApplicationInitializer)
                .GetField("_contentDirectorySession", BindingFlags.NonPublic | BindingFlags.Instance)!;
            internal ContentDirectorySession? CurrentContentSession => (ContentDirectorySession?)ContentSessionField.GetValue(this);
            internal void SetContentSession(ContentDirectorySession value) => ContentSessionField.SetValue(this, value);

            internal void RunBefore() => BootstrapBeforeSceneLoad(this);
            internal void RunAfter() => BootstrapAfterSceneLoad(this);
            internal UniTask RunAfterToCompletion() => (UniTask)typeof(AbstractApplicationInitializer)
                .GetMethod("InitializeAfterSceneLoad", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(this, null)!;
            internal void RunCleanup() => BootstrapSubsystemRegistration(this);

            internal void ReplaceAssetManagement(IAssetManagement replacement)
            {
                AssetManagement?.ReleaseAll();
                typeof(AbstractApplicationInitializer)
                    .GetField("_assetManagement", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .SetValue(this, replacement);
            }

            protected override UpdateSystemHost CreateUpdateSystemHost()
            {
                if (ReleaseAllInsideUpdateSystemHostHook)
                    RunCleanup();
                var host = base.CreateUpdateSystemHost();
                UpdateSystemHostHookReturnedHost = true;
                return host;
            }

            protected override AppLoggerFactory CreateLoggerFactory(Stream? realtimeStream)
            {
                if (ReleaseAllInsideLoggerFactoryHook)
                    RunCleanup();
                var factory = base.CreateLoggerFactory(realtimeStream);
                if (ExtraLoggerProvider != null)
                    factory.AddProvider(ExtraLoggerProvider);
                return factory;
            }

            protected override IVfxBackend? CreateVfxBackend()
            {
                VfxHookSawUpdateCoordinator = UpdateCoordinator != null;
                VfxHookSawLoggerFactory = LoggerFactory != null;
                if (ThrowFromVfxBackend)
                    throw new InvalidOperationException("staging: CreateVfxBackend failed");
                return null;
            }

            protected override void RegisterDefaultTelemetrySink()
            {
                // base は JSON の sink を登録するが、テストでは file を作らないよう呼ばない。
                SinkHookSawLoggerFactory = LoggerFactory != null;
                SinkHookSawVfx = Vfx != null;
                SinkHookSawActiveVfxHost = ActiveVfxRuntimeHost != null;
                if (ThrowFromTelemetrySink)
                    throw new InvalidOperationException("staging: RegisterDefaultTelemetrySink failed");
            }

            protected override void OnAfterSceneLoadInitializationFailed(string stage, Exception exception)
            {
                FailureStage = stage;
                FailureMessage = exception.Message;
                Failed.TrySetResult();
            }

            // AfterSceneLoad は load-ui-common で止まるので、Scene の生成まで進まない。
            protected override ISceneFactory CreateSceneFactory() =>
                throw new NotSupportedException("staging: the scene factory is not reached.");

            protected override ILoadingDisplay CreateLoadingDisplay() =>
                throw new NotSupportedException("staging: the loading display is not reached.");

            protected override string GetUICommonPrefabAddress() => UiCommonAddress;
            protected override string GetSceneResourceMapAddress() => "staging-map";
            protected override string GetConfigFilePath() => string.Empty;
            protected override string GetEnvironmentVariablePrefix() => Prefix;
            protected override Runtime.DebugSocketServices.DebugSocketService? CreateDebugSocketService(
                AppConfig config) => null;
        }
    }
}
