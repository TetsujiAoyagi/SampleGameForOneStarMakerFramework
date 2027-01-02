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
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.ContentResolution;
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
using UnityEngine.SceneManagement;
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
    /// <item><description>登録した Content Directory を ReleaseAll が解除し、止まった起動の続きが次の Play の物を置き換えないこと。</description></item>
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

        /// <summary>
        /// 終わらない Scene の load を持つ起動を止める。native の load を待つ停止（参照を手放した後に持ち主へ渡す形）では、解除が呼ばれない。
        /// </summary>
        [Test]
        public async Task ReleaseAll_UnregistersWithoutWaitingForNativeLoads()
        {
            using var directory = new StagingDirectory(new BuildContentEntry("Staged", "stable-staged", "Full",
                LoadableSceneIdEditorUtility.CreateLoadableSceneId("Assets/OneStarMaker/Scenes/UISystem/UIScene.unity")));
            directory.Native.PendingScene = new UniTaskCompletionSource<IContentSceneToken>();
            _initializer = new StagingInitializer();
            _initializer.RunBefore();
            var assets = (Runtime.AssetManagement.AssetManagement)_initializer.CurrentAssetManager!;
            var startup = directory.CreateStartup();
            _initializer.ReplaceContentStartup(startup);
            await directory.RegisterAsync(startup, assets);
            var session = startup.Session!;
            Task? load = null;
            try
            {
                load = assets.LoadContentSceneAsync("Staged", "Full").AsTask();
                Assert.That(directory.Native.SceneLoads, Is.EqualTo(1));
                Assert.That(load.IsCompleted, Is.False);

                _initializer.RunCleanup();

                Assert.That(directory.Native.Unregisters, Is.EqualTo(1));
                Assert.That(startup.Session, Is.Null);
                Assert.That(_initializer.CurrentContentSession, Is.Null);
                directory.AssertNotReserved();

                _initializer.RunCleanup();
                startup.CompletePlayStop(assets);
                Assert.That(directory.Native.Unregisters, Is.EqualTo(1), "2 回目の停止は何もしない");
            }
            finally
            {
                session.CompletePlayStop();
                directory.Native.PendingScene.TrySetException(new InvalidOperationException("staging: the load ends after the stop"));
                if (load != null)
                {
                    try { await load; }
                    catch (Exception) { /* 止めた後の load の結果は見ない */ }
                }
            }
        }

        /// <summary>
        /// 止まった起動の hook が、次の Play が始まった後に正常に戻る。取消を確かめずに続けると、次の Play の ContentReadiness を
        /// 古い起動の session を見る物に置き換える。
        /// </summary>
        [Test]
        public async Task StoppedServicesHookKeepsNextStartupAlive()
        {
            var uiRoot = new GameObject("UICommon");
            uiRoot.AddComponent<UICommon>();
            var map = ScriptableObject.CreateInstance<SceneResourceMap>();
            using var directory = new StagingDirectory();
            ContentDirectorySession? nextSession = null;
            try
            {
                _initializer = new StagingInitializer { ServicesHook = new UniTaskCompletionSource() };
                _initializer.RunBefore();
                var oldBackend = new LifetimeBackend
                {
                    ImmediateScene = new LifetimeScene("UICommon", uiRoot),
                    OnAssetLoad = load => load.TrySetResult(new LifetimeAsset(map)),
                };
                _initializer.ReplaceAssetManagement(new Runtime.AssetManagement.AssetManagement(oldBackend));
                var oldStartup = _initializer.RunAfterToCompletion();
                Assert.That(_initializer.ServicesHookCalls, Is.EqualTo(1), "サービスの hook まで進んでいない");
                Assert.That(oldStartup.Status, Is.EqualTo(UniTaskStatus.Pending));

                // loader が持つ UICommon の root を ReleaseAll が Destroy する。EditMode では Unity がこのエラーを出す。
                LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
                _initializer.RunCleanup();
                _initializer.RunBefore();
                var nextAssets = new Runtime.AssetManagement.AssetManagement(new LifetimeBackend());
                _initializer.ReplaceAssetManagement(nextAssets);
                var nextStartup = directory.CreateStartup();
                _initializer.ReplaceContentStartup(nextStartup);
                await directory.RegisterAsync(nextStartup, nextAssets);
                nextSession = nextStartup.Session;
                var nextLoader = new ContentRequestLoader(nextAssets, new ResolutionPolicy(new IContentProvider[] { new UnusedProvider() }, new UnusedRule()));
                StagingInitializer.SetLoader(nextStartup, nextLoader);
                var nextReadiness = new ContentReadiness(() => nextStartup.Session);
                _initializer.ReplaceContentReadiness(nextReadiness);

                _initializer.ServicesHook.TrySetResult();
                await oldStartup;

                Assert.That(_initializer.CurrentContentReadiness, Is.SameAs(nextReadiness));
                Assert.That(_initializer.CurrentContentSession, Is.SameAs(nextSession));
                Assert.That(_initializer.CurrentContentLoader, Is.SameAs(nextLoader));
                Assert.That(nextAssets.IsInstalledContentDirectory(nextSession!), Is.True);
                Assert.That(directory.Native.Registers, Is.EqualTo(1));
                Assert.That(directory.Native.Unregisters, Is.Zero);
                Assert.That(_initializer.FailureStage, Is.Empty);
            }
            finally
            {
                _initializer?.RunCleanup();
                nextSession?.CompletePlayStop();
                if (uiRoot != null) UnityEngine.Object.DestroyImmediate(uiRoot);
                UnityEngine.Object.DestroyImmediate(map);
            }
        }

        /// <summary>
        /// 遊べる Player の構成の決定が失敗した時、解放の後の通知でも種類は playable のまま（動作確認の Player の receipt を書かせない）。
        /// SetUp の環境変数が baked の mode を上書きし、protected の照合で失敗する。
        /// </summary>
        [Test]
        public void PlayablePlayerConfigurationFailure_NotifiesAsPlayable()
        {
            var path = Path.Combine(Path.GetTempPath(), "osm-staging-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, "{\"content\":{\"schemaVersion\":\"1\",\"relativeDirectory\":\"content\",\"buildIdentity\":\"identity\"," +
                "\"target\":\"StandaloneWindows64-Player\",\"runtimeMode\":\"directory\",\"contentSet\":\"set\",\"representation\":\"Full\"," +
                "\"firstScene\":\"Title\",\"playerKind\":\"playable\"}}");
            try
            {
                _initializer = new StagingInitializer { RequiredConfigurationPath = path };
                LogAssert.Expect(LogType.Exception, new Regex("Protected Player runtime mode was overridden"));
                _initializer.RunBefore();
                LogAssert.Expect(LogType.Error, new Regex("BeforeSceneLoad が失敗したため"));
                _initializer.RunAfter();

                Assert.That(_initializer.NotifiedStage, Is.EqualTo("before-scene-load"));
                Assert.That(_initializer.NotifiedAsPlayable, Is.True);
            }
            finally { File.Delete(path); }
        }

        /// <summary>loader を作るためだけの供給元。要求は来ない。</summary>
        private sealed class UnusedProvider : IContentProvider
        {
            public string Id => "staging-unused";
            public ContentSourceKind SourceKind => ContentSourceKind.ContentDirectory;
            public ValueTask<ContentAvailability> FindAsync(ContentRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        }

        private sealed class UnusedRule : IContentCompatibilityRule
        {
            public bool Accepts(ContentRequest request, ContentCandidate candidate, out string reason) => throw new NotSupportedException();
        }

        /// <summary>偽の native で登録できる directory 1 つ。Dispose で一時 directory と root を消す。</summary>
        private sealed class StagingDirectory : IDisposable
        {
            private const string Identity = "staging";
            private const string Target = "StandaloneWindows64-Player";
            private readonly string _path = Path.Combine(Path.GetTempPath(), "osm-staging-" + Guid.NewGuid().ToString("N"));
            private readonly BuildContentRoot _root = ScriptableObject.CreateInstance<BuildContentRoot>();

            internal StagingDirectory(params BuildContentEntry[] entries)
            {
                Directory.CreateDirectory(_path);
                _root.Initialize(Identity, Target, entries);
                Native = new StagingNativeDirectory(_root);
            }

            internal StagingNativeDirectory Native { get; }

            internal ContentDirectoryStartup CreateStartup()
                => new(new ContentDirectoryStartupConfiguration(_path, Identity, "Full", string.Empty, _ => null));

            internal UniTask RegisterAsync(ContentDirectoryStartup startup, IAssetManagement assets)
                => startup.RegisterAsync(assets, _ => Native, (_, _, _, _, _) => throw new NotSupportedException(), CancellationToken.None);

            internal void AssertNotReserved()
            {
                Assert.That(ContentRevisionGate.TryAcquireDelete(Identity, Target, _path, out var lease, out var rejection), Is.True,
                    "revision の予約が残っている: " + rejection);
                lease!.Dispose();
            }

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(_root);
                Directory.Delete(_path, true);
            }
        }

        private sealed class StagingNativeDirectory : IContentNativeDirectory
        {
            private readonly BuildContentRoot _root;
            internal int Registers { get; private set; }
            internal int Unregisters { get; private set; }
            internal int SceneLoads { get; private set; }
            internal IContentSceneToken? Scene { get; set; }
            /// <summary>置くと、Scene の load はこの task が終わるまで終わらない。</summary>
            internal UniTaskCompletionSource<IContentSceneToken>? PendingScene { get; set; }
            internal StagingNativeDirectory(BuildContentRoot root) => _root = root;
            public bool Register(string path)
            {
                Registers++;
                return true;
            }

            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() => Unregisters++;
            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object
                => throw new NotSupportedException();
            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
            {
                SceneLoads++;
                if (PendingScene != null) return PendingScene.Task;
                return Scene != null ? UniTask.FromResult(Scene) : throw new NotSupportedException();
            }

            public UniTask UnloadSceneAsync(IContentSceneToken scene) => throw new NotSupportedException();
            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace)
                => throw new NotSupportedException();
            public void Release(IContentAssetToken asset) => throw new NotSupportedException();
        }

        private sealed class StagingScene : IContentSceneToken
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
            internal ContentReadiness CurrentContentReadiness => ContentReadiness;
            internal ContentRequestLoader? CurrentContentLoader => ContentLoader;

            /// <summary>置くと、OnServicesInitializing はこの task が終わるまで戻らない。</summary>
            internal UniTaskCompletionSource? ServicesHook { get; set; }
            internal int ServicesHookCalls { get; private set; }

            /// <summary>置くと Player の構成になり、この file を必須の設定として読む。</summary>
            internal string? RequiredConfigurationPath { get; set; }
            internal string NotifiedStage { get; private set; } = string.Empty;
            internal bool NotifiedAsPlayable { get; private set; }

            private static readonly FieldInfo ContentStartupField = typeof(AbstractApplicationInitializer)
                .GetField("_contentDirectoryStartup", BindingFlags.NonPublic | BindingFlags.Instance)!;
            private ContentDirectoryStartup? CurrentContentStartup => (ContentDirectoryStartup?)ContentStartupField.GetValue(this);
            internal ContentDirectorySession? CurrentContentSession => CurrentContentStartup?.Session;
            internal void ReplaceContentStartup(ContentDirectoryStartup value) => ContentStartupField.SetValue(this, value);
            internal void SetContentSession(ContentDirectorySession value) => SetPrivate(CurrentContentStartup!, "Session", value);
            internal static void SetLoader(ContentDirectoryStartup startup, ContentRequestLoader value) => SetPrivate(startup, "Loader", value);
            internal void ReplaceContentReadiness(ContentReadiness value) => typeof(AbstractApplicationInitializer)
                .GetProperty("ContentReadiness", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(this, value);

            private static void SetPrivate(ContentDirectoryStartup startup, string property, object value) => typeof(ContentDirectoryStartup)
                .GetProperty(property, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(startup, value);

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

            protected override UniTask OnServicesInitializing(CancellationToken ct)
            {
                ServicesHookCalls++;
                return ServicesHook?.Task ?? UniTask.CompletedTask;
            }

            protected override bool UseRequiredPlayerFileConfiguration => RequiredConfigurationPath != null;
            protected override string GetRequiredPlayerConfigurationPath() => RequiredConfigurationPath!;

            protected override UniTask OnPlayerContentStartupFailedAsync(
                string stage, Exception exception, IReadOnlyList<PlayerContentStage> completedStages)
            {
                NotifiedStage = stage;
                NotifiedAsPlayable = IsPlayablePlayerKind;
                return UniTask.CompletedTask;
            }

            // どの test の AfterSceneLoad も、遅くてもサービスの hook で止まるので、Scene の生成まで進まない。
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
