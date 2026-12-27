#nullable enable

using Microsoft.Extensions.Logging;
using OneStarMaker.Debug;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.CameraSystem.Abstractions;
using OneStarMaker.Runtime.CameraSystem.BackgroundApplier;
using OneStarMaker.Runtime.CameraSystem.Cinemachine;
using OneStarMaker.Runtime.CameraSystem.Hosting;
using OneStarMaker.Runtime.DebugCommands;
using OneStarMaker.Runtime.DebugSocketServices;
using OneStarMaker.Runtime.Rendering.Environments;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem.Api;
using SampleGame.Common.Rendering.Vfx;
using SampleGame.DependOnAll.DebugCommands;
using SampleGame.InGame.Streaming;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RuntimeCameraSystem = OneStarMaker.Runtime.CameraSystem.Core.CameraSystem;

namespace SampleGame.DependOnAll
{
    /// <summary>
    /// アプリケーション起動エントリーポイント。
    /// AbstractApplicationInitializer の abstract メソッドを実装する。
    /// </summary>
    public sealed class AppInitializer : AbstractApplicationInitializer
    {
        private static readonly AppInitializer s_instance = new();

        /// <summary>実行中の SceneDirector（Editor の検証の probe が型で読む口。新しい状態を持たず、base の値を返すだけ）。</summary>
        internal static SceneDirector? CurrentSceneDirector => s_instance.SceneDirector;

        private CameraSystemHost? _cameraSystemHost;
        private CinemachineCameraBackend? _cameraBackend;
        private RuntimeCameraSystem? _cameraSystem;
        private CameraSystemUpdateElement? _cameraUpdateElement;
        private CameraBackgroundApplier? _cameraBackgroundApplier;
        private bool _cameraQuittingHandlerRegistered;
        private RenderEnvironment? _renderEnvironment;
        private bool _renderEnvironmentQuittingHandlerRegistered;

        private ProfilerUiCostCollector? _profilerUiCostCollector;
        private ProfilerTelemetryEmitter? _profilerTelemetryEmitter;
        private bool _profilerQuittingHandlerRegistered;
        private readonly ReferenceFlightInstaller _referenceFlight = new();
        private bool _useBs4PlayerMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Sub()
        {
            // Domain Reload 無効時も前セッションの常駐 Host を先に片付けてから Framework を初期化する。
            s_instance.ReleaseCameraSystem();
            s_instance.ReleaseRenderEnvironment();
            s_instance.ReleaseProfilerTelemetry();
            s_instance._referenceFlight.Release();
            s_instance._useBs4PlayerMode = false;
            BootstrapSubsystemRegistration(s_instance);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Before()
        {
            // BS4固有の生成bootstrap Scene名をconfigとは独立した成果物markerとして一度だけ読む。
            // config欠損時も通常Addressablesへ戻さず、required providerでfail-closedにする。
            s_instance._useBs4PlayerMode = IsBs4PlayerMode(Application.isEditor, SceneManager.GetActiveScene().name);
            BootstrapBeforeSceneLoad(s_instance);

            // CameraSystem は Addressables・SceneDirector・UICommon を必要としない。
            // UpdateSystemHost の生成直後に View_Main を確保すれば、AfterSceneLoad の非同期 bootstrap 中も
            // 有効な Camera / AudioListener が存在し、旧シーンカメラを無効化した構成でも描画と音声が途切れない。
            if (s_instance.UpdateCoordinator != null)
            {
                s_instance.InitializeCameraSystem();
                s_instance.InitializeRenderEnvironment();
                s_instance.InitializeProfilerTelemetry();
                s_instance._referenceFlight.Install(s_instance.Config, s_instance.UpdateCoordinator, s_instance.LoggerFactory);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void After() => BootstrapAfterSceneLoad(s_instance);

        protected override ISceneFactory CreateSceneFactory()
        {
            // Bootstrap が構成した唯一の ILoggerFactory を Game 層へ渡す。
            // Game 層で AppLoggerFactory を再生成すると、rolling file と DebugSocket への出力経路が分断される。
            var loggerFactory = LoggerFactory
                ?? throw new InvalidOperationException(
                    "ILoggerFactory is not initialized. Ensure BeforeSceneLoad completed successfully.");
            var config = Config
                ?? throw new InvalidOperationException(
                    "AppConfig is not initialized. Ensure BeforeSceneLoad completed successfully.");
            const string key = "world:cellCompanionSet";
            var keyExists = config.ContainsKey(key);
            var companionSet = CellCompanionSetParser.Parse(
                keyExists ? config.GetString(key) : null,
                keyExists);
            var renderEnvironment = _renderEnvironment
                ?? throw new InvalidOperationException(
                    "RenderEnvironment is not initialized. Ensure BeforeSceneLoad completed successfully.");
            var vfx = Vfx
                ?? throw new InvalidOperationException(
                    "VFX system is not initialized. Ensure BeforeSceneLoad completed successfully.");
            return new GameSceneFactory(
                loggerFactory,
                _cameraSystem,
                _cameraBackgroundApplier,
                companionSet,
                renderEnvironment,
                vfx,
                ContentReadiness,
                _referenceFlight.Driver);
        }

        // 所有と解放は Framework の VFX composition が持つ（ReleaseAll で VfxSystem の後に Dispose する）。
        protected override IVfxBackend CreateVfxBackend() => new VfxGraphBackend();

        protected override string GetUICommonPrefabAddress()
            => "Assets/OneStarMaker/Scenes/UIScene.unity";

        protected override string GetSceneResourceMapAddress()
            => "Assets/OneStarMakerCommon/SceneMap/SceneResourceMap.asset";

        protected override string GetDirectoryBootstrapSceneLogicalKey() => DirectoryBootstrapKeys.UiCommonScene;
        protected override string GetDirectoryBootstrapMapLogicalKey() => DirectoryBootstrapKeys.SceneResourceMap;

        protected override ILoadingDisplay CreateLoadingDisplay()
            => new NullLoadingDisplay();

        protected override string GetConfigFilePath()
            => LaunchDefaults.ConfigFilePath;

        protected override string GetEnvironmentVariablePrefix()
            => LaunchDefaults.EnvironmentVariablePrefix;

        protected override bool UseRequiredPlayerFileConfiguration => _useBs4PlayerMode;
        /// <summary>
        /// Player の構成の latch。開始 Scene の名前を成果物の marker として読む: 動作確認の Player は生成した <c>UICommon</c>、
        /// 遊べる Player は commit した空の <see cref="DirectoryBootstrapKeys.PlayableStartSceneName"/>。
        /// baked config の有無を marker にしないのは、config が欠けた exe を Addressables の起動へ落とさず fail-closed にするため。
        /// 開始 Scene と baked の種類の食い違いは Framework の起動の規則が両方の向きで起動の失敗にする。
        /// </summary>
        internal static bool IsBs4PlayerMode(bool isEditor, string activeSceneName) =>
            !isEditor
            && (string.Equals(activeSceneName, "UICommon", StringComparison.Ordinal)
                || string.Equals(activeSceneName, DirectoryBootstrapKeys.PlayableStartSceneName, StringComparison.Ordinal));
        protected override string GetRequiredPlayerConfigurationPath() => Path.Combine(Application.streamingAssetsPath, "bs4-runtime.json");
        protected override SceneResourceMap LoadPlayerSceneResourceMap()
        {
            var identity = Config?.GetString("content:buildIdentity", string.Empty) ?? string.Empty;
            var value = Resources.Load<SceneResourceMap>("BS4/" + identity + "/SceneResourceMap");
            return value != null ? value : throw new InvalidOperationException("BS4 SceneResourceMap is missing.");
        }
        protected override async UniTask<PlayerContentFixtureResult> OnPlayerContentReadyAsync(IAssetManagement assets, CancellationToken ct)
        {
            var result = await PlayerContentSmoke.RunAsync(assets, Config!, ct);
            return new PlayerContentFixtureResult(result.CompletedStages.Select(ToPlayerContentStage).ToArray(), result.Failure);
        }

        protected override UniTask OnPlayerContentShutdownCompletedAsync(IReadOnlyList<PlayerContentStage> completedStages)
        {
            PlayerContentSmoke.WriteReceipt(true, "completed", completedStages.Select(ToReceiptStage).ToArray(), null);
            Application.Quit(0);
            return UniTask.CompletedTask;
        }

        protected override UniTask OnPlayerContentStartupFailedAsync(
            string stage,
            Exception exception,
            IReadOnlyList<PlayerContentStage> completedStages)
        {
            try
            {
                // 遊べる Player は receipt を書かない（失敗は Player の log と exit 1 で示す）。
                // 種類が読めなかった Player（baked の欠け・壊れ・不正な値）は動作確認の扱いで receipt を書く。
                if (!IsPlayablePlayerKind)
                    PlayerContentSmoke.WriteReceipt(false, stage, completedStages.Select(ToReceiptStage).ToArray(), exception);
            }
            finally
            {
                // receipt の書き込みが投げても Quit する。届かないと、起動に失敗した Player が動き続ける。
                Application.Quit(1);
            }
            return UniTask.CompletedTask;
        }

        private static PlayerContentStage ToPlayerContentStage(PlayerContentSmoke.Stage stage) => stage switch
        {
            PlayerContentSmoke.Stage.Loaded => PlayerContentStage.FixtureLoaded,
            PlayerContentSmoke.Stage.Instantiated => PlayerContentStage.FixtureInstantiated,
            PlayerContentSmoke.Stage.BehaviorVerified => PlayerContentStage.FixtureBehaviorVerified,
            PlayerContentSmoke.Stage.Destroyed => PlayerContentStage.FixtureDestroyed,
            PlayerContentSmoke.Stage.HandleReleased => PlayerContentStage.FixtureHandleReleased,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null),
        };

        private static string ToReceiptStage(PlayerContentStage stage) => stage switch
        {
            PlayerContentStage.UiCommonReady => "ui-common-ready",
            PlayerContentStage.ContentDirectoryRegistered => "content-directory-registered",
            PlayerContentStage.FirstSceneStable => "first-scene-stable",
            PlayerContentStage.FixtureLoaded => "fixture-loaded",
            PlayerContentStage.FixtureInstantiated => "fixture-instantiated",
            PlayerContentStage.FixtureBehaviorVerified => "fixture-behavior-verified",
            PlayerContentStage.FixtureDestroyed => "fixture-destroyed",
            PlayerContentStage.FixtureHandleReleased => "fixture-handle-released",
            PlayerContentStage.FirstSceneUnloaded => "first-scene-unloaded",
            PlayerContentStage.ContentDirectoryClosed => "content-directory-closed",
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null),
        };

        /// <summary>
        /// Framework の AfterSceneLoad 処理は、サービス初期化後にも SceneDirector 構築や初回シーン追加を行う。
        /// その後段で失敗した場合も CameraSystemHost は DontDestroyOnLoad に残るため、
        /// AppInitializer が所有する CameraSystem 一式をここで回収して次回初期化へ持ち越さない。
        /// </summary>
        protected override void OnAfterSceneLoadInitializationFailed(string stage, Exception exception)
        {
            ReleaseCameraSystem();
            ReleaseRenderEnvironment();
            ReleaseProfilerTelemetry();
            _referenceFlight.Release();
        }

        /// <summary>
        /// Editor のときだけ、DebugStudio の <c>debug.set-active</c> を登録した catalog の dispatcher を返す。
        /// Player（DebugSocket を有効にした場合を含む）では既定の dispatcher のままにし、書き込みコマンドを出さない。
        /// この呼出しは DebugSocketService の構築より前（BeforeSceneLoad）なので、service は handler の実行時に読む。
        /// </summary>
        protected override IDebugCommandDispatcher CreateDebugCommandDispatcher()
        {
            var catalog = new DebugCommandCatalog();
            if (!SetActiveDebugCommand.Register(catalog, Application.isEditor, () => DebugSocket))
            {
                return base.CreateDebugCommandDispatcher();
            }

            return new CatalogDebugCommandDispatcher(catalog);
        }

        private void InitializeCameraSystem()
        {
            if (_cameraSystemHost != null)
            {
                return;
            }

            try
            {
                // UpdateSystemHost 構築後の BeforeSceneLoad で一度だけ構築する。Host は DontDestroyOnLoad で常駐し、
                // シーン遷移後も AppInitializer が所有し続ける（シーン側へ複製配置しない）。
                var host = CameraSystemHost.Initialize();
                // Host の生成が成功した時点で先に所有権を記録する。
                // 後続の Backend / Element 登録で例外になっても catch の ReleaseCameraSystem が
                // 静的 Host を確実に Dispose でき、Domain Reload 無効時に残存しない。
                _cameraSystemHost = host;

                var backend = new CinemachineCameraBackend(host);
                _cameraBackend = backend;

                var system = new RuntimeCameraSystem(backend);
                _cameraSystem = system;

                var backgroundApplier = new CameraBackgroundApplier(host);
                _cameraBackgroundApplier = backgroundApplier;
                // 旧シーン Main Camera を使わないため、AfterSceneLoad の非同期処理中も View_Main 自身が
                // 意図した背景を描画する必要がある。OutGameScene 側でも同じ設定を行うが、ここは起動空白を
                // 作らないための application-scope 既定値として先に確定する。
                backgroundApplier.SetClearFlag(system.MainView, ClearFlag.Color, Color.black);

                // CameraSystem は独自 MonoBehaviour を持たず、UpdateSystem の Camera Layer が唯一の更新入口になる。
                // Element 内で Brain の ManualUpdate → Modifier / Snapshot Tick の順を固定するため、
                // Unity の LateUpdate 実行順や別経路の Tick に依存せず I-1 の観測整合性を守れる。
                var updateElement = CameraSystemUpdateElement.Create(backend, system);
                var coordinator = UpdateCoordinator
                                  ?? throw new InvalidOperationException(
                                      "CameraSystem の初期化前に UpdateSystem が利用可能である必要があります。");
                if (!coordinator.RegisterElement(
                        UpdateLayerIds.Camera,
                        updateElement,
                        layerOrder: UpdateLayerIds.CameraLayerOrder))
                {
                    throw new InvalidOperationException(
                        "CameraSystem の UpdateElement を登録できませんでした。UpdateSystem の初期化順を確認してください。");
                }

                // CameraSystem はシーン所属ではなくアプリ常駐であり、初回 SceneDirector の ViewIn 中にも
                // View_Main を更新し続けなければならない。Scene 安定待ちの Runtime facade は使わず、
                // Bootstrap の main thread でこの Element を即時 active 化する。
                // この時点では AppInitializer が登録した Element だけを対象にし、以後の scene object 登録は
                // 従来どおり UpdateSystemHost の scene stability gate を経由する。
                coordinator.ActivatePendingRegistrations();

                _cameraUpdateElement = updateElement;

                RegisterCameraSystemQuittingHandler();
            }
            catch (Exception ex)
            {
                ReleaseCameraSystem();
                Debug.LogException(ex);
                throw;
            }
        }

        private void RegisterCameraSystemQuittingHandler()
        {
            if (_cameraQuittingHandlerRegistered)
            {
                return;
            }

            Application.quitting += ReleaseCameraSystem;
            _cameraQuittingHandlerRegistered = true;
        }

        /// <summary>
        /// 常駐 CameraSystemHost の解放。AppInitializer が生成から破棄までを担う。
        /// Dispose は冪等のため、SubsystemRegistration と Application.quitting の双方から安全に呼べる。
        /// </summary>
        private void ReleaseCameraSystem()
        {
            Application.quitting -= ReleaseCameraSystem;
            _cameraQuittingHandlerRegistered = false;

            // Unregister は構造変更フェーズまで遅延する。Host を破棄した同フレームに Element が
            // 再実行される事故を防ぐため、まず no-op 化してから登録解除を要求する。
            _cameraUpdateElement?.Deactivate();
            if (_cameraUpdateElement != null)
            {
                UpdateCoordinator?.UnregisterElement(_cameraUpdateElement);
                _cameraUpdateElement = null;
            }

            // GameSceneFactory が生成済みの場合でも、破棄済み Host を保持する applier を後段へ渡さない。
            // CameraSystem と BackgroundApplier は同じ Host の寿命に従うため、必ず同じ解放境界で null に戻す。
            _cameraBackgroundApplier = null;
            _cameraSystem = null;
            _cameraBackend = null;

            _cameraSystemHost?.Dispose();
            _cameraSystemHost = null;
        }

        private void InitializeRenderEnvironment()
        {
            if (_renderEnvironment != null)
            {
                return;
            }

            _renderEnvironment = new RenderEnvironment(new UnityRenderEnvironmentSink());
            if (_renderEnvironmentQuittingHandlerRegistered)
            {
                return;
            }

            Application.quitting += ReleaseRenderEnvironment;
            _renderEnvironmentQuittingHandlerRegistered = true;
        }

        /// <summary>
        /// App 常駐の RenderEnvironment 解放。Camera の Release には埋め込まない。
        /// Dispose は冪等のため、SubsystemRegistration と Application.quitting の双方から安全に呼べる。
        /// </summary>
        private void ReleaseRenderEnvironment()
        {
            Application.quitting -= ReleaseRenderEnvironment;
            _renderEnvironmentQuittingHandlerRegistered = false;
            _renderEnvironment?.Dispose();
            _renderEnvironment = null;
        }

        /// <summary>
        /// profiler テレメトリ送出を常駐させる。送出は元々 <c>DebugProfilerView.Update()</c> にあったが、
        /// あの View は uGUI Canvas が無いため一度も生成されず、ProfilerSummary / GcSpike / UiCost が
        /// Unity から一度も出ていなかった。CameraSystem と同じく MonoBehaviour を持たない Element として、
        /// AppInitializer が生成から破棄までを所有する。
        /// </summary>
        private void InitializeProfilerTelemetry()
        {
            if (_profilerTelemetryEmitter != null)
            {
                return;
            }

            // 既定は有効。config で明示的に false にしたときだけ常駐させない。
            var config = Config;
            var logger = LoggerFactory?.CreateLogger<ProfilerTelemetryEmitter>();
            if (config == null || !config.GetBool("telemetry:profiler:enabled", true))
            {
                logger?.LogInformation("Frame interval capture disabled: Profiler telemetry is disabled.");
                return;
            }

            var coordinator = UpdateCoordinator;
            if (coordinator == null)
            {
                return;
            }

            try
            {
                // Emitter に new を書かせず、サンプラと collector の寿命は所有者側で決める。
                var uiCostCollector = new ProfilerUiCostCollector();
                _profilerUiCostCollector = uiCostCollector;
                var emitter = new ProfilerTelemetryEmitter(new FrameTimeSampler(), uiCostCollector, config, logger);
                _profilerTelemetryEmitter = emitter;

                if (!coordinator.RegisterElement(
                        ProfilerTelemetryEmitter.LayerId,
                        emitter,
                        layerOrder: ProfilerTelemetryEmitter.LayerOrder))
                {
                    throw new InvalidOperationException(
                        "Profiler テレメトリの UpdateElement を登録できませんでした。UpdateSystem の初期化順を確認してください。");
                }

                // CameraSystem と同じ理由でここは即時 active 化する。呼ばないと UpdateSystemHost の
                // scene stability gate に掛かり、SceneDirector が bind されるまで 1 件も送出されない。
                coordinator.ActivatePendingRegistrations();

                RegisterProfilerTelemetryQuittingHandler();
            }
            catch (Exception ex)
            {
                ReleaseProfilerTelemetry();
                Debug.LogException(ex);
                throw;
            }
        }

        private void RegisterProfilerTelemetryQuittingHandler()
        {
            if (_profilerQuittingHandlerRegistered)
            {
                return;
            }

            Application.quitting += ReleaseProfilerTelemetry;
            _profilerQuittingHandlerRegistered = true;
        }

        /// <summary>
        /// 常駐 profiler Emitter の解放。冪等のため、SubsystemRegistration と
        /// Application.quitting の双方から安全に呼べる。
        /// </summary>
        private void ReleaseProfilerTelemetry()
        {
            Application.quitting -= ReleaseProfilerTelemetry;
            _profilerQuittingHandlerRegistered = false;

            // Unregister は構造変更フェーズまで遅延するため、先に no-op 化してから登録解除する。
            _profilerTelemetryEmitter?.Deactivate();
            if (_profilerTelemetryEmitter != null)
            {
                UpdateCoordinator?.UnregisterElement(_profilerTelemetryEmitter);
                // Emitter の Dispose が collector（ProfilerRecorder）も閉じるため、ここでは参照を落とすだけにする。
                _profilerTelemetryEmitter.Dispose();
                _profilerTelemetryEmitter = null;
                _profilerUiCostCollector = null;
            }
            else if (_profilerUiCostCollector != null)
            {
                // Emitter 構築前に失敗した経路。recorder だけが開いたまま残らないようにする。
                _profilerUiCostCollector.Dispose();
                _profilerUiCostCollector = null;
            }
        }
    }
}
