#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.UpdateSystem.World;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Logging;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.DebugSocketServices;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.Config;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Runtime
{
    /// <summary>
    /// アプリケーション起動時の初期化を担う抽象クラス。
    /// 3 フェーズで初期化を実行する:
    ///   SubsystemRegistration → 前回セッションのクリーンアップ
    ///   BeforeSceneLoad       → サービス群の同期初期化
    ///   AfterSceneLoad        → ロード済みシーンの登録 + 初回シーンのロード
    ///
    /// <para>派生クラスの実装パターン:</para>
    /// <code>
    /// sealed class AppInitializer : AbstractApplicationInitializer
    /// {
    ///     static readonly AppInitializer s_instance = new();
    ///
    ///     [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    ///     static void Sub()    =&gt; BootstrapSubsystemRegistration(s_instance);
    ///
    ///     [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    ///     static void Before() =&gt; BootstrapBeforeSceneLoad(s_instance);
    ///
    ///     [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    ///     static void After()  =&gt; BootstrapAfterSceneLoad(s_instance);
    ///
    ///     protected override ISceneFactory CreateSceneFactory() =&gt; new MySceneFactory(Config!);
    ///     protected override string GetUICommonPrefabAddress()  =&gt; "Assets/Prefabs/UICommon.prefab";
    ///     protected override string GetSceneResourceMapAddress() =&gt; "Assets/SceneMap/Map.asset";
    ///     protected override ILoadingDisplay CreateLoadingDisplay() =&gt; new MyLoadingDisplay();
    ///     protected override string GetConfigFilePath()         =&gt; Path.Combine(Application.streamingAssetsPath, "app-config.json");
    ///     protected override string GetEnvironmentVariablePrefix() =&gt; "ONESM_";
    /// }
    /// </code>
    /// </summary>
    public abstract class AbstractApplicationInitializer
    {
        // ─── Fields ───

        private AppConfig? _config;
        private SceneDirector? _sceneDirector;
        private SceneResourceMap? _sceneResourceMap;
        private CancellationTokenSource? _cts;

        /// <summary>
        /// Framework の常駐サービス（logger / DebugSocket / UpdateSystemHost / VFX）。BeforeSceneLoad の最初の Create* より前に
        /// 空で作り、hook の戻り値を 1 つずつ入れる。ReleaseAll で Dispose して null に戻す。
        /// </summary>
        private FrameworkServiceSet? _services;

        /// <summary>
        /// Addressables Load / Release の一元管理。
        /// BeforeSceneLoad で生成し、AfterSceneLoad 以降の全 Addressables 操作をここ経由にする。
        /// Application.quitting 時に ReleaseAppAll で App 常駐分を解放する。
        /// </summary>
        private IAssetManagement? _assetManagement;

        /// <summary>
        /// この起動の Content Directory の持ち主。BeforeSceneLoad で設定を読んだ直後に作り（directory を使わない起動でも作る）、ReleaseAll で終わらせる。
        /// AfterSceneLoad は始めに 1 度だけ取り出し、以後はその instance を使う（待つ間に次の Play がここを置き換えうる）。
        /// </summary>
        private ContentDirectoryStartup? _contentDirectoryStartup;

        /// <summary>
        /// 失敗の通知が読む Player の種類。<see cref="BuildConfig"/> が baked の生の値から、baked の検証より前に決める。
        /// <see cref="BootstrapBeforeSceneLoad"/> の冒頭で Smoke に戻し、<see cref="ReleaseAll"/> では消さない:
        /// 失敗の通知は ReleaseAll の後（BeforeSceneLoad の失敗）にも呼ばれ、その時 <see cref="_contentDirectoryStartup"/> は既に無いため。
        /// 起動の分岐はこの latch ではなく検証済みの baked を読む。
        /// </summary>
        private PlayerContentKind _latchedPlayerKind = PlayerContentKind.Smoke;
        private Exception? _beforeSceneLoadFailure;
        private bool _beforeSceneLoadSucceeded;

        /// <summary>
        /// UICommon の取得と、取得で得た GameObject（UICommon と、loader が作った入力用の GameObject）の寿命。AfterSceneLoad で取得を await する前に入れ、
        /// 取得の途中で失敗しても ReleaseAll が同じ位置で破棄できるようにする。
        /// </summary>
        private BootstrapUiCommonLoader? _uiCommonLoader;

        // ─── Protected accessors ───

        /// <summary>アプリケーション設定。BeforeSceneLoad 完了後に有効。</summary>
        protected AppConfig? Config => _config;

        /// <summary>現在の SceneDirector。BeforeSceneLoad 完了後に有効。</summary>
        protected SceneDirector? SceneDirector => _sceneDirector;

        /// <summary>
        /// Addressables Load / Release 管理。
        /// UICommon / SceneResourceMap のロードや SceneDirector への注入に使用する。
        /// </summary>
        protected IAssetManagement? AssetManagement => _assetManagement;

        /// <summary>
        /// 登録した Content Directory を供給元にする要求時解決の loader。SceneDirector を作る前に決まり、
        /// 検証済みの Editor の directory Play と、遊べる Player の単位起動で非 null。それ以外の起動では null。
        /// 返る記録は、実際に読んだ directory の identity と表現を指す。解放は <see cref="AssetManagement"/> の既存の API で行う。
        /// </summary>
        protected ContentRequestLoader? ContentLoader => _contentDirectoryStartup?.Loader;

        /// <summary>Scene factory の組み立て時に渡す content 登録の待ち口。</summary>
        protected ContentReadiness ContentReadiness { get; private set; } = null!;

        /// <summary>
        /// Game が VFX を起動・登録する窓口。BeforeSceneLoad 完了後は非 null で、VFX backend を構成していない・非対応の
        /// 環境でも何もしない handle を返す（Game に対応可否の分岐を書かせない）。
        /// Scene class へは factory の ctor 注入で渡す（service locator にしない）。
        /// </summary>
        protected IVfxSystem? Vfx => _services?.Vfx?.System;

        /// <summary>
        /// Framework 標準のロガーファクトリ。
        /// DebugSocketService が有効な場合は、その realtime stream もここへ配線される。
        /// </summary>
        protected AppLoggerFactory? LoggerFactory => _services?.LoggerFactory;

        /// <summary>
        /// Framework 標準の DebugSocketService。debugSocket:enabled=false または BeforeSceneLoad 前・解放後は null。
        /// 寿命は Framework が持つので、派生クラスは参照を保持せず使う時に読む。
        /// </summary>
        protected DebugSocketService? DebugSocket => _services?.DebugSocket;

        /// <summary>Framework 標準の更新 coordinator。BeforeSceneLoad 完了後に有効。</summary>
        protected UpdateCoordinator? UpdateCoordinator => _services?.UpdateSystemHost?.Coordinator;

        /// <summary>
        /// テスト用: 起動中の initializer が所有する VFX の composition。Play 中のテストが、生成・Tick 要素の登録・
        /// Scene lifecycle への接続を確かめるために読む。Dispose で null に戻る。
        /// </summary>
        internal static VfxRuntimeHost? ActiveVfxRuntimeHost { get; private set; }

        // ─── Static entry points ───

        /// <summary>
        /// SubsystemRegistration フェーズ。前回セッションの残存状態をクリーンアップする。
        /// Enter Play Mode Settings で Domain Reload が無効の場合に必要。
        /// </summary>
        protected static void BootstrapSubsystemRegistration(AbstractApplicationInitializer instance)
        {
            try
            {
                // domain reload / player restart の切替点で session / sequence を切り替え、
                // 旧 session の Log / Telemetry に新 ID を混ぜない。
                UnitySessionCorrelationContext.ResetForNewPlayerSession();
                // Application / SystemInfo はメインスレッド専用。Welcome 組み立て前に焼き込む。
                UnitySessionAttributes.Capture();
                instance.ReleaseAll();
                instance._beforeSceneLoadFailure = null;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        /// <summary>
        /// BeforeSceneLoad フェーズ。サービス群を同期的に初期化する。
        /// </summary>
        protected static void BootstrapBeforeSceneLoad(AbstractApplicationInitializer instance)
        {
            instance._beforeSceneLoadSucceeded = false;
            instance._beforeSceneLoadFailure = null;
            instance._latchedPlayerKind = PlayerContentKind.Smoke;
            try
            {
                instance.InitializeBeforeSceneLoad();
                instance._beforeSceneLoadSucceeded = true;
            }
            catch (Exception ex)
            {
                instance._beforeSceneLoadFailure = ex;
                Debug.LogException(ex);
                // 起動設定の検証失敗後に残った AssetManagement/CTS を根拠として
                // AfterSceneLoad が既定 Addressables へ進むと、明示 directory 指定を黙って無視する。
                // 元の失敗を保持したまま部分初期化だけを回収し、次フェーズを閉じる。
                try { instance.ReleaseAll(); }
                catch (Exception cleanupException) { Debug.LogException(cleanupException); }
            }
        }

        /// <summary>
        /// AfterSceneLoad フェーズ。ロード済みシーンの登録と初回シーンのロードを行う。
        /// </summary>
        protected static void BootstrapAfterSceneLoad(AbstractApplicationInitializer instance)
        {
            if (!instance._beforeSceneLoadSucceeded)
            {
                Debug.LogError("[AppInit] BeforeSceneLoad が失敗したため AfterSceneLoad をスキップします。");
                if (instance._beforeSceneLoadFailure != null)
                {
                    // Player smoke は config 欠損も process failure として観測する必要がある。
                    // BeforeSceneLoad は同期 callback なので、AfterSceneLoad で非同期の失敗通知を起動する。
                    // この経路の派生 hook は receipt と exit code を同期的に確定して返す契約。
                    // fire-and-forget にすると config 欠損時の証拠が process 終了に負ける。
                    if (ShouldNotifyPlayerContentFailure(instance.UseRequiredPlayerFileConfiguration))
                        instance.OnPlayerContentStartupFailedAsync(
                            "before-scene-load",
                            instance._beforeSceneLoadFailure,
                            Array.Empty<PlayerContentStage>()).GetAwaiter().GetResult();
                    instance._beforeSceneLoadFailure = null;
                }
                return;
            }
            try
            {
                instance.InitializeAfterSceneLoad().Forget();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        // ─── Lifecycle: BeforeSceneLoad ───

        private void InitializeBeforeSceneLoad()
        {
            var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.AppStartup, null);
            var success = false;
            // Contract v3: AppStartup でも memory before/after/delta を載せる（metadata: default 廃止）。
            var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();

            try
            {
                _cts = new CancellationTokenSource();

                // Application.quitting で確実にリソースを解放する
                Application.quitting += OnApplicationQuitting;

                // Config の JSON 読み込みも Addressables 経由のため、AssetManagement を先に生成する
                var assetManagement = new AssetManagement.AssetManagement(
                    new AssetManagement.Internal.AddressableBackend(), null, new AssetTelemetry.ContentSceneLoadObserver());
                _assetManagement = assetManagement;

                // Config を構築（ConfigFile → 環境変数 → コマンドライン引数 の優先順）
                _config = BuildConfig(out var bakedPlayerContent);
#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
                // directory の登録より前に決める。不正な値を黙って既定に戻すと、別の幅の run を計画した幅の値として数えるので、起動の失敗にする。
                if (ReadMeasuredSceneLoadWidth(_config) is { } measuredWidth)
                    assetManagement.UseMeasuredSceneLoadGate(measuredWidth);
#endif
                // directory と決まれば、ここで Addressables の取得経路も封じられる（最初の Create* より前）。
                _contentDirectoryStartup = ContentDirectoryStartup.Begin(_config, new ContentDirectoryStartupContext(
                    Application.isEditor && Application.isPlaying, UseRequiredPlayerFileConfiguration, bakedPlayerContent,
                    Path.GetDirectoryName(Application.dataPath)!), assetManagement);

                // 常駐サービスの入れ物を最初の Create* より前に作る。以後の hook は作り済みのサービスを accessor で読め、
                // 途中の hook が投げても作り済みのものは ReleaseAll で破棄される。
                var services = new FrameworkServiceSet();
                _services = services;

                // Updater は scene object の Awake register を受ける必要があるため、
                // BeforeSceneLoad の時点で install しておく。
                services.UpdateSystemHost = CreateUpdateSystemHost();
                KeepServicesAttached(services);

                // テレメトリ閾値を Config から読み込み
                AppTelemetry.Thresholds = new TelemetryThresholds(_config);
                var telemetryLevelValue = _config.GetString("telemetry:level", string.Empty);
                AppTelemetry.Level = TelemetryLevelResolver.Resolve(telemetryLevelValue, Debug.isDebugBuild, out var invalidTelemetryLevel);

                // DebugSocket は Config 解決後でないと起動条件を決められない。
                // ここでは service と logger factory を組み立てるだけに留め、
                // 実際の socket 待受開始は AfterSceneLoad 側へ寄せる。
                services.DebugSocket = CreateDebugSocketService(_config);
                KeepServicesAttached(services);
                LogDebugSocketBootstrapStatus(_config);
                services.LoggerFactory = CreateLoggerFactory(services.DebugSocket?.RealtimeStream);
                KeepServicesAttached(services);
                // host は logger より先に作るので、ここで結ぶ。hook の中で ReleaseAll が走ると host は null になるが、
                // その時も次の hook までは進むので、ここでは投げない。
                services.UpdateSystemHost?.Coordinator.SetLogger(services.LoggerFactory.CreateLogger<UpdateCoordinator>());
                if (invalidTelemetryLevel)
                {
                    services.LoggerFactory.CreateLogger<AbstractApplicationInitializer>()
                        .LogWarning("Invalid telemetry:level {TelemetryLevel}; using the build default.", telemetryLevelValue);
                }
                // VfxSystem の ctor が能力判定を 1 回だけ行う。BeforeSceneLoad の後に Awake する Scene
                // （Editor の Play で開いていた Scene）からも判定結果を読めるよう、ここで作る。
                // 失敗は他の Create* hook と同じく BeforeSceneLoad の失敗にする（VFX を黙って無効にしない）。
                services.Vfx = VfxRuntimeHost.Create(CreateVfxBackend(), services.LoggerFactory, services.UpdateSystemHost!.Coordinator);
                KeepServicesAttached(services);
                ActiveVfxRuntimeHost = services.Vfx;
                // ── テレメトリ Sink 登録 ──
                RegisterDefaultTelemetrySink();

                success = true;
            }
            finally
            {
                FinishStartupSpan(span, memBefore, success, "BeforeSceneLoad");
            }
        }

        /// <summary>
        /// hook の中で ReleaseAll が走ると（派生クラスが <see cref="BootstrapSubsystemRegistration"/> を呼ぶ等）、set は破棄されて
        /// <c>_services</c> から外れるが、hook はその後も戻り値を返し、BeforeSceneLoad は続く。分割前は戻り値を initializer の field へ
        /// 直接代入していたので、その戻り値は次の hook の accessor から見え、後の ReleaseAll が破棄した。同じにするため、外れていたら
        /// 同じ set を field に戻す（破棄済みの set のメンバーは null なので、分割前に field が null に戻っていたのと同じ状態になる）。
        /// <c>_services</c> を別の set に替えるのは InitializeBeforeSceneLoad の冒頭だけなので、ここで見る値は null か同じ set に限る。
        /// </summary>
        private void KeepServicesAttached(FrameworkServiceSet services)
        {
            _services ??= services;
        }

        // ─── Lifecycle: AfterSceneLoad ───

        private async UniTask InitializeAfterSceneLoad()
        {
            var progress = new StartupProgress();
            var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.AppStartup, null);
            var success = false;
            CancellationToken ct = default;
            ContentDirectoryStartup? startup = null;
            var useRequiredPlayerFileConfiguration = false;
            // Contract v3: AfterSceneLoad 区間の memory delta + 最終 stage 名を payload に載せる。
            var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
            try
            {
                useRequiredPlayerFileConfiguration = UseRequiredPlayerFileConfiguration;
                startup = _contentDirectoryStartup;
                if (_cts == null || startup == null)
                    throw new InvalidOperationException("BeforeSceneLoad lifetime token is unavailable.");
                ct = _cts.Token;
                // Domain Reload が無効の Editor では、ここから先の待ちの間に次の Play が同じ initializer で始まりうる。SceneDirector を作るまでは、
                // 待ちから戻るたびに取消を確かめてから field・property に書く（止まった起動が次の Play の物を置き換えない）。
                // 旧リモート Addressables catalog 追加ロードは通常起動から外した（LegacyRemoteCatalogProbe に隔離）。

                // 登録の位置・UICommon の規則・map の読み口を 1 回で決める。種類は検証済みの baked（RouteFirstScene と同じ値）。
                // try の中で決めるので、directory の無い遊べる Player は、ここで起動の失敗の経路に乗る。
                progress.Stage = "plan-bootstrap";
                var bootstrapPlan = BootstrapSourcePolicy.Plan(
                    useRequiredPlayerFileConfiguration, startup.PlayerKind, startup.IsDirectory,
                    unitStartup: startup.StartsFromUnits);

                if (bootstrapPlan.RegisterContentFirst)
                {
                    progress.Stage = "register-content-directory";
                    await startup.RegisterAsync(_assetManagement, ct);
                    ct.ThrowIfCancellationRequested();
                }

                progress.Stage = "load-ui-common";
                Debug.Log("[AppInit] AfterSceneLoad: loading UICommon.");
                _uiCommonLoader = new BootstrapUiCommonLoader();
                var uiCommonLoad = await _uiCommonLoader.LoadAsync(_assetManagement!, new BootstrapUiCommonSource(
                    startup.IsDirectory,
                    bootstrapPlan.UiCommonRule,
                    GetDirectoryBootstrapSceneLogicalKey,
                    GetUICommonPrefabAddress));
                ct.ThrowIfCancellationRequested();
                var uiCommon = uiCommonLoad.UICommon;
                // 起動の順と読んだ先を外から読む印（Editor と 2 つの種類の Player のどれでも出す）。
                Debug.Log($"[AppInit] Bootstrap UICommon: source={BootstrapSourcePolicy.FormatOrigin(uiCommonLoad.Origin)}");

                progress.Stage = "wait-ui-common-ready";
                await uiCommon.WaitForPanelReadyAsync(UseRequiredPlayerFileConfiguration, ct);
                ct.ThrowIfCancellationRequested();
                if (UseRequiredPlayerFileConfiguration)
                    progress.PlayerContentStages.Add(PlayerContentStage.UiCommonReady);

                progress.Stage = "load-scene-resource-map";
                Debug.Log("[AppInit] AfterSceneLoad: loading SceneResourceMap.");
                var sceneResourceMap = bootstrapPlan.MapSource switch
                {
                    BootstrapMapSource.PlayerResources => LoadPlayerSceneResourceMap(),
                    BootstrapMapSource.Content => await LoadDirectorySceneResourceMapAsync(),
                    BootstrapMapSource.Addressables => await LoadSceneResourceMapAsync(),
                    _ => throw new InvalidOperationException("Unknown SceneResourceMap source."),
                };
                ct.ThrowIfCancellationRequested();
                _sceneResourceMap = sceneResourceMap;
                // hash= は読んだ map の GenerateHash。上書きの map が読まれたことを Player の log だけで見分ける印で、判断には使わない。
                // 行の先頭と source= の値は既存の読み手（先頭の一致）のために変えない。
                var mapHash = _sceneResourceMap != null ? _sceneResourceMap.GenerateHash : string.Empty;
                Debug.Log($"[AppInit] Bootstrap SceneResourceMap: source={BootstrapSourcePolicy.FormatMapSource(bootstrapPlan.MapSource)} hash={mapHash}");

                if (_assetManagement == null || _cts == null)
                {
                    Debug.LogError("[AppInit] BeforeSceneLoad が未完了のため AfterSceneLoad をスキップします。");
                    return;
                }

                // Framework 標準の長寿命サービスを先に起動する。
                // 派生クラスが OnServicesInitializing を override しても、
                // base 呼び出し忘れで DebugSocket が起動しない事故を避けるため。_services は上の _cts と一緒に null になる。
                progress.Stage = "start-framework-services";
                await _services!.StartAsync(ct);
                ct.ThrowIfCancellationRequested();
#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
                if ((_assetManagement as AssetManagement.AssetManagement)?.MeasuredSceneLoadGate is { } measuredGate
                    && _services?.LoggerFactory is { } measuredLoggers)
                {
                    var socket = _services.DebugSocket;
                    ReportMeasuredSceneLoadWidthAsync(measuredGate.Width, measuredLoggers.CreateLogger<AbstractApplicationInitializer>(),
                        () => socket is not { IsRunning: true } || socket.GetRuntimeDiagnosticsSnapshot().HasActiveSession, ct).Forget();
                }
#endif

                // Phase 2 拡張ポイント: HostedService 等の追加初期化
                progress.Stage = "initialize-app-services";
                await OnServicesInitializing(ct);
                ct.ThrowIfCancellationRequested();

                progress.Stage = "create-scene-factory";
                ContentReadiness = new ContentReadiness(() => startup.Session);
                var sceneFactory = CreateSceneFactory();

                progress.Stage = "resolve-scene-variant";
                var sceneVariant = ResolveSceneVariant()
                    ?? throw new InvalidOperationException("ResolveSceneVariant returned null.");

                if (startup.IsDirectory && startup.Session == null)
                {
                    progress.Stage = "register-content-directory";
                    await startup.RegisterAsync(_assetManagement, ct);
                    ct.ThrowIfCancellationRequested();
                }
                if (startup.IsDirectory)
                    sceneVariant = startup.Representation;
                if (UseRequiredPlayerFileConfiguration && startup.Session != null)
                    progress.PlayerContentStages.Add(PlayerContentStage.ContentDirectoryRegistered);

                // Player の単位起動は bootstrap 外の単位を loader から取得する。通常の Player は直接の経路を保つ。
                var contentFallbackRepresentation = string.Empty;
                if (startup.Session != null && bootstrapPlan.WireContentResolution)
                {
                    progress.Stage = "wire-content-resolution";
                    contentFallbackRepresentation = startup.WireContentResolution(_assetManagement);
                }

                progress.Stage = "create-scene-director";
                _sceneDirector = new SceneDirector(
                    sceneFactory,
                    uiCommon,
                    _sceneResourceMap,
                    CreateLoadingDisplay(),
                    _assetManagement,
                    sceneVariant,
                    startup.IsDirectory,
                    startup.Loader,
                    contentFallbackRepresentation);
                _services?.UpdateSystemHost?.BindSceneDirector(_sceneDirector);
                if (_assetManagement is AssetManagement.AssetManagement retentionAssets)
                    _services?.RegisterAssetRetention(retentionAssets);
                // 最初の Scene の登録・ロードより前に接続する（VfxSystem は途中接続の状態同期を約束しない）。
                _services?.Vfx?.BindSceneLifecycle(_sceneDirector.OnSceneEvent, _sceneDirector);

                if (_sceneDirector == null)
                {
                    Debug.LogError("[AppInit] BeforeSceneLoad が未完了のため AfterSceneLoad をスキップします。");
                    return;
                }

#if UNITY_EDITOR
                // Editor の Play 入口が snapshot を宣言した Play の計画。取り込み（複製の load）より前に決め、成り立たなければ複製を読まずに起動の失敗にする。
                progress.Stage = "plan-editor-snapshots";
                var snapshotPlan = EditorPlaySnapshotIntake.PlanStartup(
                    _config != null && _config.GetBool(EditorPlaySnapshotBridge.ExpectedConfigKey),
                    startup.IsDirectory && !UseRequiredPlayerFileConfiguration,
                    startup.Loader != null && startup.HasSnapshotProvider,
                    EditorPlaySnapshotBridge.Declaration,
                    name => _sceneResourceMap!.GetSceneResource(name) != null);
                if (snapshotPlan.Failure != null)
                    throw new InvalidOperationException(snapshotPlan.Failure);

                if (snapshotPlan.RequestsSnapshotScenes)
                {
                    // 単位の session では、複製の Scene の単位を複製の load より前に供給で揃え、完了を待ってから取り込む（並行に起こさない）。
                    // 複製の load は loader の準備を通らず、Scene の付随 asset の読みは単位の登録を前提にするため。load の前なので失敗しても片付ける複製は無い。
                    if (startup.HasUnitSession)
                    {
                        progress.Stage = "ensure-snapshot-units";
                        var snapshotIdentities = snapshotPlan.Requested.Select(x => x.Identity).ToArray();
                        var ensuredUnits = await ContentUnitStartup.EnsureSnapshotUnitsAsync(startup.Session!, snapshotIdentities, sceneVariant, ct);
                        Debug.Log(ContentUnitStartup.FormatSnapshotUnits(startup.Session!, snapshotIdentities, sceneVariant, ensuredUnits));
                    }

                    // 宣言の複製を全て物理的に load して照合する。封じは IAssetManagement の Addressables の取得経路だけが対象で、
                    // この段は IAssetManagement を通らず、Scene の台帳にも触らない（lifecycle に入れるのは次の段の明示の要求だけ）。
                    progress.Stage = "intake-editor-snapshots";
                    await IntakeEditorSnapshotsAsync(ct);

                    // load 済みの Scene の走査はしない。物理的に load されていることを lifecycle への要求にしないため、
                    // 入口が「起動時に要求する」と印した Scene だけを要求する。印の無い複製は load 済みのまま lifecycle の外に居る。
                    progress.Stage = "request-snapshot-scenes";
                    await RequestSnapshotScenesAsync(snapshotPlan.Requested, ct);
                }
                else
                {
#endif
                    // Editor のプレイモードで開いていたシーンを SceneDirector に登録する。
                    // 実体の供給元（UnitySceneBodySource）が SceneManager.GetSceneByName でロード済みシーンを検出し、
                    // 再ロードせず引き取るため二重ロードは発生しない。
                    progress.Stage = "register-loaded-scenes";
                    await RegisterAlreadyLoadedScenes(ct);
#if UNITY_EDITOR
                }
#endif

                if (startup.IsDirectory && startup.FirstScene.Length != 0)
                {
                    // 種類は検証済みの baked から読む（重ねた後の値は Resolve が baked と同じことを確かめ済み）。
                    switch (RouteFirstScene(UseRequiredPlayerFileConfiguration, startup.PlayerKind))
                    {
                        case PlayerFirstSceneRoute.Editor:
                            await LoadEditorFirstSceneAsync(startup, progress, ct);
                            // 単位の列の session だけ、初回 Scene の後に起動に要らなかった単位を cache へ先読みする（登録はしない）。
                            // 初回 Scene の load の後なので、先読みの取得の I/O は起動の段と競わない。StartPrefetch は投げない。
                            if (startup.HasUnitSession)
                                ContentUnitStartup.StartPrefetch(startup.Session);
                            break;
                        case PlayerFirstSceneRoute.Smoke:
                            await RunPlayerContentSmokeAsync(startup, progress, ct);
                            break;
                        case PlayerFirstSceneRoute.Playable:
                            await LoadPlayerFirstSceneAsync(startup, progress, ct);
                            if (Application.platform == RuntimePlatform.WindowsPlayer)
                                await startup.ContinuePlayerCacheAsync(progress.PlayerFirstScene, Application.dataPath, ct, line => Debug.Log(line));
                            else if (startup.HasUnitSession)
                                ContentUnitStartup.StartPrefetch(startup.Session);
                            break;
                        default:
                            throw new InvalidOperationException("Unknown first scene route.");
                    }
                }

                success = true;
            }
            catch (Exception ex) when (
                BootstrapSourcePolicy.IsStartupCancellation(useRequiredPlayerFileConfiguration,
                    ex is OperationCanceledException, ct.IsCancellationRequested))
            {
                // A stopped UICommon load can finish with a backend failure after another Play has started.
                // 終了と重なった本当の失敗を後から読めるように、捨てる例外の段と型を残す。
                Debug.Log($"[AppInit] AfterSceneLoad stopped by shutdown at stage '{progress.Stage}': {ex.GetType().FullName}");
                success = true;
            }
            catch (Exception ex)
            {
                var classification = progress.Stage == "register-content-directory" &&
                                     ex is ContentDirectoryException directoryException &&
                                     directoryException.Code == ContentDirectoryFailureCode.InvalidConfiguration
                    ? $" [ContentDirectoryException.Code={directoryException.Code}]"
                    : string.Empty;
                Debug.LogError($"[AppInit] AfterSceneLoad failed at stage '{progress.Stage}': {ex}{classification}");
                await CleanupAfterStartupFailureAsync(startup, progress, ex, useRequiredPlayerFileConfiguration, ct);
            }
            finally
            {
                // 成功時は最終段階名ではなく区間名を載せる（失敗時だけ到達 stage で切り分ける）。
                FinishStartupSpan(span, memBefore, success, success ? "AfterSceneLoad" : progress.Stage);
            }
        }

        /// <summary>
        /// Editor directory Play の初回 Scene（App が config content:firstScene で渡す）。ロードしたまま Play を続け、
        /// Player の smoke（検証・unload・close・receipt）は行わない。ロードの失敗は起動の失敗で、別の Scene へ逃がさない。
        /// 例外は握らず <see cref="InitializeAfterSceneLoad"/> の catch へ出す。
        /// </summary>
        private async UniTask LoadEditorFirstSceneAsync(ContentDirectoryStartup startup, StartupProgress progress, CancellationToken ct)
        {
            var firstScene = startup.FirstScene;
            // 失敗のログ（AfterSceneLoad failed at stage ...）に Scene 名を残す。
            progress.Stage = "load-editor-first-scene:" + firstScene;
            await StartupSceneRequests.Add(_sceneDirector!, firstScene, ct);
            // 検証 Play の観測点。Unity の Scene のロードではなく SceneDirector の Stable を出す。
            Debug.Log($"[AppInit] Editor content directory first scene: scene={firstScene} " +
                      $"identity={startup.BuildIdentity} stable={_sceneDirector!.IsSceneStable(firstScene)}");
        }

        /// <summary>
        /// 遊べる Player の初回 Scene。load して Stable を 1 行の log に出し、load したまま起動を終える。
        /// 動作確認の尾（fixture・unload・close・receipt・Quit）は走らせない。
        /// load の失敗は起動の失敗で、例外は握らず <see cref="InitializeAfterSceneLoad"/> の catch へ出す。
        /// </summary>
        private async UniTask LoadPlayerFirstSceneAsync(ContentDirectoryStartup startup, StartupProgress progress, CancellationToken ct)
        {
            var firstScene = startup.FirstScene;
            progress.Stage = "load-player-first-scene:" + firstScene;
            progress.PlayerFirstScene = await StartupSceneRequests.Add(_sceneDirector!, firstScene, ct);
            await UniTask.SwitchToMainThread();
            // 起動の到達を外から読む印（Player の log）。文言は判定の照合が探すので変えない。
            Debug.Log($"{ContentOverlayStartup.PlayerFirstSceneLogMarker}scene={firstScene} " +
                      $"identity={startup.BuildIdentity} kind=playable stable={_sceneDirector!.IsSceneStable(firstScene)}");
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor の Play snapshot の取り込み。宣言の Scene を並び順に 1 つずつ additive で load して完了を待ち、全部を照合し、
        /// active Scene を Play の前と同じにする。宣言が無い・load できない・照合が合わないのはどれも起動の失敗で、別の供給元へ逃がさない。
        /// <para>
        /// 失敗した時は、この段が load した複製を、例外を既存の catch へ出す前に全て unload する。この時点の複製は SceneDirector に未登録で、
        /// 起動の失敗の後始末（<see cref="CleanupAfterStartupFailureAsync"/>、<see cref="ReleaseAll"/>）は Unity の Scene を unload しないので、
        /// 段のほかに回収する者がいない。load は 1 つずつ行うので、失敗の時点で進行中の load は無い。Play の終了による cancel では
        /// unload しない（Unity が片付ける）。unload の失敗は Error の log にし、元の例外を隠さない。
        /// </para>
        /// </summary>
        private static async UniTask IntakeEditorSnapshotsAsync(CancellationToken ct)
        {
            var declaration = EditorPlaySnapshotBridge.Declaration;
            var loadScene = EditorPlaySnapshotBridge.LoadScene;
            if (declaration == null || loadScene == null)
                throw new InvalidOperationException(
                    "This Play declared Editor scene snapshots, but the snapshot declaration is not available (it may have been lost in a domain reload).");
            try
            {
                foreach (var scene in declaration)
                {
                    var operation = loadScene(scene.CopyPath)
                        ?? throw new InvalidOperationException("The play snapshot of scene '" + scene.Identity + "' could not be loaded: " + scene.CopyPath);
                    await operation.ToUniTask(cancellationToken: ct);
                    var loadedScene = SceneManager.GetSceneByPath(scene.CopyPath);
                    if (!loadedScene.IsValid() || !loadedScene.isLoaded)
                        throw new InvalidOperationException("The play snapshot of scene '" + scene.Identity + "' did not load: " + scene.CopyPath);
                }

                var failure = EditorPlaySnapshotIntake.Verify(declaration, CaptureLoadedScenes());
                if (failure != null) throw new InvalidOperationException(failure);

                foreach (var scene in declaration)
                {
                    if (scene.IsActive) SceneManager.SetActiveScene(SceneManager.GetSceneByPath(scene.CopyPath));
                    Debug.Log(EditorPlaySnapshotIntake.FormatIntakeLog(scene));
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                await UnloadEditorSnapshotCopiesAsync(declaration);
                throw;
            }
        }

        /// <summary>
        /// 起動時の要求: 入口が印した複製だけを、宣言の並び順に SceneDirector へ要求する（要求ごとに 1 行 log）。
        /// <para>
        /// 失敗したら、load 済みの複製を取り込みの失敗と同じ規則で全て unload してから例外を出す。起動の失敗の後始末は Unity の Scene を
        /// unload しないので、段のほかに回収する者がいない。Play の終了による cancel では unload しない（Unity が片付ける）。
        /// </para>
        /// </summary>
        private async UniTask RequestSnapshotScenesAsync(IReadOnlyList<EditorPlaySnapshotScene> requested, CancellationToken ct)
        {
            try
            {
                foreach (var scene in requested)
                {
                    await StartupSceneRequests.Add(_sceneDirector!, scene.Identity, ct);
                    Debug.Log(EditorPlaySnapshotIntake.FormatRequestLog(scene.Identity, _sceneDirector!.IsSceneStable(scene.Identity)));
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                var declaration = EditorPlaySnapshotBridge.Declaration;
                if (declaration != null) await UnloadEditorSnapshotCopiesAsync(declaration);
                throw;
            }
        }

        /// <summary>
        /// load 済みの宣言の複製を全て unload する（起動の段の失敗の後始末）。unload の失敗は Error の log にし、元の例外を隠さない。
        /// </summary>
        private static async UniTask UnloadEditorSnapshotCopiesAsync(IReadOnlyList<EditorPlaySnapshotScene> declaration)
        {
            foreach (var target in EditorPlaySnapshotIntake.SelectUnloadTargets(declaration, CaptureLoadedScenes()))
            {
                try
                {
                    var unload = SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(target.Path));
                    if (unload == null)
                        Debug.LogError("[AppInit] Editor play snapshot cleanup could not unload " + target.Path + ".");
                    else
                        await unload.ToUniTask();
                }
                catch (Exception unloadException)
                {
                    Debug.LogError("[AppInit] Editor play snapshot cleanup also failed for " + target.Path + ": " + unloadException);
                }
            }
        }

        private static IReadOnlyList<EditorPlaySnapshotLoadedScene> CaptureLoadedScenes()
        {
            var loaded = new List<EditorPlaySnapshotLoadedScene>(SceneManager.sceneCount);
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) loaded.Add(new EditorPlaySnapshotLoadedScene(scene.name, scene.path));
            }
            return loaded;
        }

#endif
        /// <summary>
        /// Player content smoke の 6 段（初回 Scene のロード → fixture → unload → directory の close → 完了通知）。
        /// 例外は握らず <see cref="InitializeAfterSceneLoad"/> の catch へ出す。stage は段に入るたびに progress へ書く。
        /// </summary>
        private async UniTask RunPlayerContentSmokeAsync(ContentDirectoryStartup startup, StartupProgress progress, CancellationToken ct)
        {
            progress.Stage = "load-player-first-scene";
            progress.PlayerFirstScene = await StartupSceneRequests.Add(_sceneDirector!, startup.FirstScene, ct);
            progress.PlayerContentStages.Add(PlayerContentStage.FirstSceneStable);
            progress.Stage = "run-player-content-smoke";
            var fixtureResult = await OnPlayerContentReadyAsync(_assetManagement!, ct);
            AppendFixtureStages(progress.PlayerContentStages, fixtureResult.CompletedStages);
            if (fixtureResult.Failure != null) throw fixtureResult.Failure;
            progress.Stage = "unload-player-first-scene";
            if (progress.TakePlayerFirstScene() is { } firstScene)
                await StartupSceneRequests.Remove(_sceneDirector!, firstScene, ct);
            progress.PlayerContentStages.Add(PlayerContentStage.FirstSceneUnloaded);
            progress.Stage = "close-player-content-directory";
            if (_assetManagement is not AssetManagement.AssetManagement playerAssets)
                throw new InvalidOperationException("Player content requires the framework asset manager.");
            await startup.CloseAsync(playerAssets);
            // 待つ間に閉じられた起動に、成功の receipt を書かせない。
            ct.ThrowIfCancellationRequested();
            progress.PlayerContentStages.Add(PlayerContentStage.ContentDirectoryClosed);
            progress.Stage = "complete-player-content-smoke";
            await OnPlayerContentShutdownCompletedAsync(progress.PlayerContentStages.ToArray());
        }

        /// <summary>
        /// AfterSceneLoad の失敗の後始末（Player 初回 Scene の unload → directory の close → 派生クラスへの通知 → ReleaseAll）。
        /// 各段の失敗は記録するだけで、元の起動例外を隠さない。段の順と、終了が始まった時の打ち切りは
        /// <see cref="RunStartupFailureStepsAsync"/> が持つ。
        /// </summary>
        /// <param name="startup">起動の始めに捕まえた directory の持ち主。捕まえる前に失敗した時は null。</param>
        /// <param name="ct">起動の始めに捕まえた token。<c>_cts</c> を読み直すと、次の Play の token を見てその Play の物を解放する。</param>
        private UniTask CleanupAfterStartupFailureAsync(
            ContentDirectoryStartup? startup, StartupProgress progress, Exception ex, bool useRequiredPlayerFileConfiguration, CancellationToken ct)
        {
            // 初回 Scene の unload は Player の失敗経路だけ（動作確認・遊べるの両方。receipt・Quit の前に token を返す）。
            // Editor は ReleaseAll と Play の終了に任せる。起動が出した個体を持っていなければ外さず、directory の close に任せる。
            Func<UniTask>? removeFirstScene = null;
            if (UnloadsFirstSceneOnStartupFailure(useRequiredPlayerFileConfiguration)
                && _sceneDirector is { } sceneDirector
                && progress.TakePlayerFirstScene() is { } firstScene)
            {
                removeFirstScene = async () =>
                {
                    // failure receipt より先に正式 unload を完了し、directory tokenを返す。
                    await StartupSceneRequests.Remove(sceneDirector, firstScene, ct);
                    progress.PlayerContentStages.Add(PlayerContentStage.FirstSceneUnloaded);
                };
            }

            Func<UniTask>? closeContentDirectory = null;
            if (_assetManagement is AssetManagement.AssetManagement directoryAssetManagement
                && startup?.Session != null)
            {
                closeContentDirectory = async () =>
                {
                    // 起動途中の directory は startup が所有する。失敗時も root/native token を残さず、
                    // close 側の ResourcesInUse 判定や cleanup 失敗は元の起動例外を隠さず記録する。
                    await startup.CloseAsync(directoryAssetManagement);
                    if (ct.IsCancellationRequested) return;
                    progress.PlayerContentStages.Add(PlayerContentStage.ContentDirectoryClosed);
                };
            }

            // 派生側が OnServicesInitializing で常駐リソースを確保している場合、
            // その後段（SceneDirector 構築・初回シーン追加）の失敗では通常の終了処理まで残り続ける。
            // Framework 自身の ReleaseAll をここで呼ぶと診断用状態まで一律に失うため、
            // 所有者である派生クラスへ限定的な回収機会を渡す。その後に Player の失敗を通知する。
            var stage = progress.Stage;
            return RunStartupFailureStepsAsync(
                removeFirstScene,
                closeContentDirectory,
                () => RunStartupFailureHooksAsync(
                    () => OnAfterSceneLoadInitializationFailed(stage, ex),
                    ShouldNotifyPlayerContentFailure(useRequiredPlayerFileConfiguration)
                        ? () => OnPlayerContentStartupFailedAsync(stage, ex, progress.PlayerContentStages.ToArray())
                        : null,
                    // 元の起動失敗を隠さず、後始末の失敗は追加情報としてだけ記録する。
                    (hook, hookException) => Debug.LogError(
                        $"[AppInit] Cleanup after failed AfterSceneLoad initialization also failed ({hook}): {hookException}"),
                    ct),
                // SceneDirector や SceneFactory は、途中まで初期化したアプリ固有サービスを参照している可能性がある。
                // 失敗した bootstrap を継続して stale な依存を使わせないため、派生側の回収後に
                // Framework の Director / Updater / AssetManagement も同じ失敗境界で破棄する。
                ReleaseAll,
                ct,
                (step, stepException) => Debug.LogError($"[AppInit] {step}: {stepException}"));
        }

        /// <summary>
        /// 起動の失敗の後始末の段の順と打ち切り。段が 1 つ終わるたびに（正常でも例外でも）token を見て、取消済みなら残りをせずに抜ける。
        /// token を取消すのは <see cref="ReleaseAll"/> だけで、この時は外側の ReleaseAll が Director を閉じている途中に居る。
        /// ここで解放を重ねると、Director が閉じ終わる前に AssetManagement を解放する。残りは外側が全部解放する。
        /// </summary>
        /// <param name="removeFirstScene">初回 Scene の撤去。外す物が無ければ null。</param>
        /// <param name="closeContentDirectory">directory の close。閉じる物が無ければ null。</param>
        /// <param name="notifyDerived">派生への通知（<see cref="RunStartupFailureHooksAsync"/>）。例外を投げない。</param>
        /// <param name="logFailure">撤去と close の失敗を残す。取消済みなら閉鎖が作った例外なので呼ばない。</param>
        internal static async UniTask RunStartupFailureStepsAsync(
            Func<UniTask>? removeFirstScene,
            Func<UniTask>? closeContentDirectory,
            Func<UniTask> notifyDerived,
            Action releaseAll,
            CancellationToken ct,
            Action<string, Exception> logFailure)
        {
            await RunStep(removeFirstScene, "Player first scene cleanup also failed");
            if (ct.IsCancellationRequested) return;
            await RunStep(closeContentDirectory, "Content directory cleanup after startup failure also failed");
            if (ct.IsCancellationRequested) return;
            await notifyDerived();
            if (ct.IsCancellationRequested) return;
            releaseAll();

            async UniTask RunStep(Func<UniTask>? step, string failureMessage)
            {
                if (step == null) return;
                try
                {
                    await step();
                }
                catch (Exception stepException)
                {
                    if (!ct.IsCancellationRequested) logFailure(failureMessage, stepException);
                }
            }
        }

        /// <summary>
        /// 起動の失敗の後の派生への通知の順と失敗境界。派生の後始末 → Player の失敗の通知の順に、<b>別々の</b> try で呼ぶ。
        /// 派生の後始末が投げても失敗の通知（派生はその中で exit code を確定して Quit する）を必ず呼ぶ。
        /// 1 つの try にすると、後始末の例外で Quit に届かず、起動に失敗した Player が動き続ける。
        /// 失敗の通知が null（Editor）なら呼ばない。どちらの例外も log に出すだけで、呼び出し元へ投げない。
        /// 派生の後始末は <see cref="ReleaseAll"/> を同期に走らせうる。token が取消済みになっていれば、終了なので失敗を通知しない。
        /// </summary>
        internal static async UniTask RunStartupFailureHooksAsync(
            Action derivedCleanup, Func<UniTask>? notifyPlayerFailure, Action<string, Exception> logFailure,
            CancellationToken startupToken = default)
        {
            try
            {
                derivedCleanup();
            }
            catch (Exception cleanupException)
            {
                logFailure("derived cleanup", cleanupException);
            }
            if (notifyPlayerFailure == null || startupToken.IsCancellationRequested) return;
            try
            {
                await notifyPlayerFailure();
            }
            catch (Exception notifyException)
            {
                logFailure("player content failure notification", notifyException);
            }
        }

        /// <summary>
        /// AppStartup span を閉じる（BeforeSceneLoad と AfterSceneLoad で共通）。payload の stage は呼び出し側が決める。
        /// </summary>
        private static void FinishStartupSpan(
            TelemetrySpan? span, RuntimeTelemetryMemorySnapshot memBefore, bool success, string stage)
        {
            var memAfter = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
            var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                memBefore,
                memAfter,
                stage: stage);

            AppTelemetry.FinishSpan(
                span: span,
                metadata: metadata,
                isSuccess: success,
                level: TelemetryLevel.Summary,
                tags: null,
                payload: payload);
        }

        /// <summary>
        /// 1 回の AfterSceneLoad の進み具合。stage は失敗時に hook・receipt・telemetry へ渡す名前で、初期値は load-ui-common。
        /// 起動ごとに作り、static にしない。helper にも同じインスタンスを渡し、stage は helper の中でもここへ書く。
        /// helper の中の失敗でも catch・後始末・finally の telemetry が失敗した処理の stage を読むため
        /// （戻り値で返すと、helper の途中で投げたときに呼び出し前の古い stage が残る）。
        /// </summary>
        private sealed class StartupProgress
        {
            internal string Stage { get; set; } = "load-ui-common";
            internal List<PlayerContentStage> PlayerContentStages { get; } = new();

            /// <summary>Player の初回 Scene の段が出した個体。撤去の相手は名前ではなくこれで決める（同名の次の世代に触れない）。</summary>
            internal ISceneInstance? PlayerFirstScene { get; set; }

            /// <summary>
            /// 撤去する個体を取り出す（1 回だけ）。待つ前に空にするので、撤去の後の段が失敗しても、後始末がもう一度外したと記録しない。
            /// </summary>
            internal ISceneInstance? TakePlayerFirstScene()
            {
                var scene = PlayerFirstScene;
                PlayerFirstScene = null;
                return scene;
            }
        }

        private async UniTask<SceneResourceMap> LoadDirectorySceneResourceMapAsync()
        {
            var logicalKey = GetDirectoryBootstrapMapLogicalKey();
            if (string.IsNullOrEmpty(logicalKey))
                throw new InvalidOperationException("Content directory startup requires a bootstrap SceneResourceMap logical key.");
            var handle = await _assetManagement!.LoadContentAssetAsync<SceneResourceMap>(
                logicalKey,
                "Full",
                AssetOwner.App);
            var value = handle.Value;
            if (value == null)
                throw new InvalidOperationException($"SceneResourceMap not found: {logicalKey}");
            return value;
        }

        private async UniTask<SceneResourceMap> LoadSceneResourceMapAsync()
        {
            var address = GetSceneResourceMapAddress();
            // ScriptableObject は App スコープで保持。ReleaseAll まで解放しない
            var handle = await _assetManagement!.LoadAssetAsync<SceneResourceMap>(
                AssetKey.FromAddress(address),
                AssetOwner.App);
            return handle.Value
                ?? throw new InvalidOperationException($"SceneResourceMap not found: {address}");
        }

        /// <summary>
        /// Editor でプレイモードに入った際、既にロード済みのシーンを SceneDirector に登録する。
        /// SceneResourceMap に未登録のシーン（テストシーン等）はスキップする。
        /// </summary>
        private async UniTask RegisterAlreadyLoadedScenes(CancellationToken ct)
        {
            var sceneCount = SceneManager.sceneCount;
            for (var i = 0; i < sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                // SceneResourceMap に未登録のシーンはスキップ
                if (_sceneResourceMap!.GetSceneResource(scene.name) == null)
                {
                    Debug.Log($"[AppInit] SceneResourceMap に未登録のシーンをスキップ: {scene.name}");
                    continue;
                }

                // 既に出ている Scene への要求は、同じ個体へ合流する。
                await StartupSceneRequests.Add(_sceneDirector!, scene.name, ct);
            }
        }

        /// <param name="bakedPlayerContent">Player の構成なら、上に重ねる前の検証済みの baked。それ以外は null。</param>
        private AppConfig BuildConfig(out PlayerBakedContentConfiguration? bakedPlayerContent)
        {
            bakedPlayerContent = null;
            var providers = new List<IConfigProvider>(3);

            if (UseRequiredPlayerFileConfiguration)
            {
                var captured = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                new RequiredJsonFileConfigProvider(GetRequiredPlayerConfigurationPath()).Load(captured);
                var required = new AppConfig(new IConfigProvider[] { new CapturedConfigProvider(captured) });
                // latch は検証より前に生の値で決める。検証（必須・値の範囲）が投げても、失敗の通知は種類に合う形で出せる。
                _latchedPlayerKind = PlayerBakedContentConfiguration.LatchPlayerKind(
                    required.GetString(PlayerBakedContentConfiguration.PlayerKindKey, string.Empty));
                bakedPlayerContent = new PlayerBakedContentConfiguration(required);
                providers.Add(new CapturedConfigProvider(captured));
            }
            else
            {
                var configPath = GetConfigFilePath();
                if (!string.IsNullOrEmpty(configPath))
                    providers.Add(new JsonFileConfigProvider(configPath, _assetManagement!));
            }

            var envPrefix = GetEnvironmentVariablePrefix();
            providers.Add(new EnvironmentVariableConfigProvider(envPrefix));

            providers.Add(new CommandLineConfigProvider());

            return new AppConfig(providers);
        }

        private sealed class CapturedConfigProvider : IConfigProvider
        {
            private readonly IReadOnlyDictionary<string,string> _values;
            internal CapturedConfigProvider(IReadOnlyDictionary<string,string> values)=>_values=values;
            public void Load(Dictionary<string,string> store){foreach(var value in _values)store[value.Key]=value.Value;}
        }

        private void OnApplicationQuitting()
        {
            // quit の始まりの境。Player の log をこの行で「閉じる前」と「閉じた後」に分けて読む（Editor の Play の停止でも出る）。
            Debug.Log("[AppInit] Application quitting.");
            ReleaseAll();
        }

        /// <summary>
        /// 全リソースを解放する。SubsystemRegistration と Application.quitting の双方から呼ばれる。
        /// 複数回呼び出しても安全。
        ///
        /// Shutdown 契約（通常の撤去の 3 相とは別）:
        /// 1. SceneDirector.Dispose … 論理 Scene 台帳と SceneBase のみ破棄（AM Unload は呼ばない）
        /// 2. AssetManagement.ReleaseAll … Addressables Scene Unload なしで台帳 MarkUnloaded + 全アセット同期解放
        /// Play Mode 終了では Unity が先に Scene を解体するため、ここで Addressables Unload すると
        /// 「Cannot find handle for scene」になる。正式 Unload はゲーム中の Scene の撤去（IScenes.Remove）だけが担う。
        /// </summary>
        private void ReleaseAll()
        {
            _beforeSceneLoadSucceeded = false;
            Application.quitting -= OnApplicationQuitting;

            // まず framework service 側へ停止を通知する。
            try
            {
                _cts?.Cancel();
            }
            catch (AggregateException failures)
            {
                // Cancel は全通知後に失敗をまとめて返す。個別の原因を残し、初回で解放まで進める。
                foreach (var failure in failures.InnerExceptions)
                {
                    Debug.LogException(failure);
                }
            }
            catch (Exception failure)
            {
                Debug.LogException(failure);
            }

            // VFX は logger・UpdateSystemHost・SceneDirector・AssetManagement より前に回収する。
            // 回収時の診断ログを出せ、生きている coordinator から登録解除でき、
            // source asset は instance の破棄要求より後に解放される。
            // テスト用の static は、自分の host を指しているときだけ、host の Dispose より前に外す。
            var services = _services;
            if (services?.Vfx != null && ReferenceEquals(ActiveVfxRuntimeHost, services.Vfx))
            {
                ActiveVfxRuntimeHost = null;
            }

            // 保持観測を止めてから VFX、DebugSocket、UpdateSystemHost、LoggerFactory の順に破棄する。
            services?.Dispose();
            _services = null;

            _cts?.Dispose();
            _cts = null;

            _config = null;

            // 論理台帳のみ。AssetManagement の Scene Unload は誘発しない。
            _sceneDirector?.Dispose();
            _sceneDirector = null;

            // Shutdown: 旧 Addressables Scene は再 unload せず、同期で全 owner 資産を解放。
            // directory の完全 drain は AM が同じスタックで終える。UniTask.GetResult は使わない。
            // 参照を手放す前に渡す: 渡せないと、load の終わりを待つ停止になり、load 中の directory が解除されずに残る。
            _assetManagement?.ReleaseAll();
            _contentDirectoryStartup?.CompletePlayStop(_assetManagement);
            _assetManagement = null;
            _contentDirectoryStartup = null;

            _sceneResourceMap = null;

            // UICommon の GameObject → scene handle の参照 → loader が作った入力用の GameObject の順に手放す（loader の Dispose の中の順）。
            // AssetManagement.ReleaseAll の後に置く。scene の unload は AM が担い、loader は unload しない。
            _uiCommonLoader?.Dispose();
            _uiCommonLoader = null;

            // テレメトリをシャットダウン（Sink の Flush + Dispose）
            AppTelemetry.Shutdown();
        }

        // ─── Template methods ───

        /// <summary>SceneBase のファクトリを生成する。</summary>
        protected abstract ISceneFactory CreateSceneFactory();

        /// <summary>
        /// VFX の実装（backend）を作る。BeforeSceneLoad で 1 回呼ばれ、所有権は Framework に移る
        /// （<see cref="System.IDisposable"/> なら ReleaseAll で Dispose する）。
        /// null なら未構成として扱い、VFX 要求は全て何もしない handle になり、診断ログが 1 回出る。
        /// 環境に依存する例外を ctor で投げない（環境の判定は <see cref="IVfxBackend.QueryCapability"/> だけが行う）。
        /// </summary>
        protected virtual IVfxBackend? CreateVfxBackend() => null;

        /// <summary>
        /// 起動中に一度だけ Scene Variant を解決する。Editor では active profile が設定値より優先する。
        /// </summary>
        protected virtual string ResolveSceneVariant()
        {
            var configuredValue = _config?.GetString("assets:sceneVariant", string.Empty) ?? string.Empty;
#if UNITY_EDITOR
            return SceneVariantResolver.Resolve(
                configuredValue,
                SceneVariantRuntimeBridge.EditorSceneVariantResolver,
                useEditorResolver: true);
#else
            return SceneVariantResolver.Resolve(configuredValue, null, useEditorResolver: false);
#endif
        }

        /// <summary>UICommon Prefab の Addressable アドレスを返す。</summary>
        protected abstract string GetUICommonPrefabAddress();

        /// <summary>SceneResourceMap の Addressable アドレスを返す。</summary>
        protected abstract string GetSceneResourceMapAddress();

        /// <summary>
        /// 登録した Content Directory から読む UICommon Scene の logical key。Editor の directory Play と、content が先の順の Player
        /// （遊べる Player）が、UICommon を content から読むと決まった後にだけ呼ぶ。
        /// </summary>
        protected virtual string GetDirectoryBootstrapSceneLogicalKey() => string.Empty;

        /// <summary>
        /// 登録した Content Directory から読む SceneResourceMap の logical key。Editor の directory Play と、content が先の順の Player
        /// （遊べる Player）が呼ぶ。写しの順の Player（動作確認の Player）は <see cref="LoadPlayerSceneResourceMap"/> を使う。
        /// </summary>
        protected virtual string GetDirectoryBootstrapMapLogicalKey() => string.Empty;

        /// <summary>ローディング表示の実装を返す。</summary>
        protected abstract ILoadingDisplay CreateLoadingDisplay();

        /// <summary>
        /// 設定ファイルのパスを返す。空文字を返すとファイル読み込みをスキップする。
        /// デフォルトは StreamingAssets/app-config.json。
        /// </summary>
        protected virtual string GetConfigFilePath()
            => string.Empty;

        /// <summary>
        /// Player の構成（動作確認・遊べるの両方）だけが Addressables 前に必須 plain JSON を読む。
        /// <para>
        /// 契約: <c>BeforeSceneLoad</c> が始まってから同じ起動の間は、副作用なしに同じ値を返す。Framework は起動の間に何度でも、
        /// どの時点でも読む（<c>BeforeSceneLoad</c> で baked を読むかを決め、<c>AfterSceneLoad</c> の最初に起動の順を決め、その後も読み直す）。
        /// 値が途中で変わると、baked の有無と起動の順と失敗の通知が食い違う。
        /// </para>
        /// </summary>
        protected virtual bool UseRequiredPlayerFileConfiguration => false;

        protected virtual string GetRequiredPlayerConfigurationPath()
            => throw new InvalidOperationException("A Player configuration path is required.");

        /// <summary>
        /// Player package に複写した graph metadata を返す。source/AssetDatabase は使わない。
        /// 写しの順の Player（動作確認の Player）だけが呼ぶ。遊べる Player は content から読む（<see cref="GetDirectoryBootstrapMapLogicalKey"/>）。
        /// </summary>
        protected virtual SceneResourceMap LoadPlayerSceneResourceMap()
            => throw new InvalidOperationException("A Player scene resource map is required.");

        /// <summary>
        /// 環境変数のプレフィックスを返す（例: "ONESM_"）。
        /// プレフィックスに一致する環境変数のみが読み込まれる。
        /// 空文字の場合は全環境変数を対象とする。
        /// </summary>
        protected virtual string GetEnvironmentVariablePrefix() => "";

        /// <summary>
        /// 追加サービスの初期化。Phase 2 以降で HostedService 登録や DI コンテナ構築を行う。
        /// </summary>
        protected virtual UniTask OnServicesInitializing(CancellationToken ct)
            => UniTask.CompletedTask;

        /// <summary>
        /// AfterSceneLoad 初期化の途中失敗を派生クラスへ通知する。
        /// OnServicesInitializing で確保したアプリ固有の常駐リソースだけを、所有者がここで回収する。
        /// Framework 共通リソースの破棄や再試行方針はこのフックでは決めない。
        /// </summary>
        protected virtual void OnAfterSceneLoadInitializationFailed(string stage, Exception exception)
        {
        }

        protected enum PlayerContentStage
        {
            UiCommonReady,
            ContentDirectoryRegistered,
            FirstSceneStable,
            FixtureLoaded,
            FixtureInstantiated,
            FixtureBehaviorVerified,
            FixtureDestroyed,
            FixtureHandleReleased,
            FirstSceneUnloaded,
            ContentDirectoryClosed,
        }

        protected sealed class PlayerContentFixtureResult
        {
            public PlayerContentFixtureResult(IReadOnlyList<PlayerContentStage> completedStages, Exception? failure)
            {
                CompletedStages = completedStages?.ToArray() ?? throw new ArgumentNullException(nameof(completedStages));
                Failure = failure;
            }

            public IReadOnlyList<PlayerContentStage> CompletedStages { get; }
            public Exception? Failure { get; }
        }

        protected static void AppendFixtureStages(List<PlayerContentStage> destination, IReadOnlyList<PlayerContentStage> stages)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            var allowed = new[] { PlayerContentStage.FixtureLoaded, PlayerContentStage.FixtureInstantiated,
                PlayerContentStage.FixtureBehaviorVerified, PlayerContentStage.FixtureDestroyed,
                PlayerContentStage.FixtureHandleReleased };
            var previous = -1;
            foreach (var stage in stages)
            {
                var index = Array.IndexOf(allowed, stage);
                if (index <= previous)
                    throw new InvalidOperationException("Fixture completion stages must be a unique ordered subsequence.");
                destination.Add(stage);
                previous = index;
            }
        }

        internal static bool ShouldNotifyPlayerContentFailure(bool useRequiredPlayerFileConfiguration) =>
            useRequiredPlayerFileConfiguration;

        /// <summary>初回 Scene の後の行き先。Editor は load したまま Play を続け、Player は baked の種類で動作確認の尾か、load したまま起動を終えるかを選ぶ。</summary>
        internal enum PlayerFirstSceneRoute { Editor, Smoke, Playable }

        /// <summary>
        /// 初回 Scene の後の分岐。Player の構成でなければ種類を見ずに Editor。Player では Playable の時だけ遊べる経路で、他は動作確認の尾。
        /// 2 段の bool 判定にすると、Player の Playable が Editor の経路に落ちうるので 3 値で返す。
        /// </summary>
        internal static PlayerFirstSceneRoute RouteFirstScene(bool isPlayerConfiguration, PlayerContentKind kind) =>
            !isPlayerConfiguration ? PlayerFirstSceneRoute.Editor
            : kind == PlayerContentKind.Playable ? PlayerFirstSceneRoute.Playable
            : PlayerFirstSceneRoute.Smoke;

        /// <summary>失敗時の初回 Scene の unload は Player の構成だけ（種類によらない）。Editor は ReleaseAll と Play の終了に任せる。</summary>
        internal static bool UnloadsFirstSceneOnStartupFailure(bool isPlayerConfiguration) => isPlayerConfiguration;

        /// <summary>
        /// 派生に見せる Player の種類の latch。失敗の通知（ReleaseAll の後にも呼ばれる）で、遊べる Player は receipt を書かないために読む。
        /// baked が読めなかった・種類が欠け・不正な値の時は偽（動作確認の扱い）。
        /// </summary>
        protected bool IsPlayablePlayerKind => _latchedPlayerKind == PlayerContentKind.Playable;

#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
        /// <summary>Scene の同時ロードの幅を測る run だけが置く設定。無ければ今の経路のまま動く。</summary>
        internal const string MeasuredSceneLoadWidthKey = "measurement:contentSceneLoadWidth";

        internal static int? ReadMeasuredSceneLoadWidth(AppConfig config)
            => !config.ContainsKey(MeasuredSceneLoadWidthKey) ? null : config.GetString(MeasuredSceneLoadWidthKey) switch
            {
                "1" => 1,
                "2" => 2,
                var value => throw new InvalidOperationException($"{MeasuredSceneLoadWidthKey} must be 1 or 2, but was '{value}'."),
            };

        /// <summary>
        /// 適用した幅を 1 回だけ log に書く。未接続の間の行は DebugStudio に届かず捨てられるので、届くようになるまで待つ。
        /// </summary>
        internal static async UniTask ReportMeasuredSceneLoadWidthAsync(int effectiveWidth, Microsoft.Extensions.Logging.ILogger logger,
            Func<bool> canDeliver, CancellationToken ct)
        {
            // 接続の無いまま終わる起動では、書かずに終わる（取消は失敗ではない）。
            if (!canDeliver() && await UniTask.WaitUntil(canDeliver, cancellationToken: ct).SuppressCancellationThrow())
                return;
            logger.LogInformation("[SceneLoadWidth] effective={EffectiveWidth}", effectiveWidth);
        }

#endif
        protected virtual UniTask<PlayerContentFixtureResult> OnPlayerContentReadyAsync(IAssetManagement assetManagement, CancellationToken ct)
            => UniTask.FromResult(new PlayerContentFixtureResult(Array.Empty<PlayerContentStage>(), null));

        protected virtual UniTask OnPlayerContentShutdownCompletedAsync(IReadOnlyList<PlayerContentStage> completedStages)
            => UniTask.CompletedTask;

        protected virtual UniTask OnPlayerContentStartupFailedAsync(
            string stage,
            Exception exception,
            IReadOnlyList<PlayerContentStage> completedStages)
            => UniTask.CompletedTask;

        /// <summary>
        /// Framework 標準の logger factory を作る。
        /// 派生クラスが rolling size や realtime format を変えたい場合はここを差し替える。
        /// </summary>
        protected virtual AppLoggerFactory CreateLoggerFactory(Stream? realtimeStream)
            => new(realtimeStream);

        /// <summary>
        /// DebugSocketService を構築する。
        /// enabled=false のときは null を返し、不要な service を作らない。
        /// </summary>
        protected virtual DebugSocketService? CreateDebugSocketService(AppConfig config)
        {
            var options = DebugSocketOptions.FromConfig(config);
            if (!options.Enabled)
            {
                return null;
            }

            return new DebugSocketService(options, FrameworkDebugCommands.Compose(Application.isEditor, CreateDebugCommandDispatcher(), () => SceneDirector));
        }

        /// <summary>
        /// DebugSocket で受けたコマンドをアプリ側へ渡す dispatcher。
        /// 実コマンドを使うアプリは override して allowlist と実処理を定義する。
        /// </summary>
        protected virtual IDebugCommandDispatcher CreateDebugCommandDispatcher()
            => NullDebugCommandDispatcher.Instance;

        /// <summary>
        /// Framework 標準の update system host を構築する。
        /// 派生クラスが custom driver や profiler 計測を差し込みたい場合はここを override する。
        /// </summary>
        protected virtual UpdateSystemHost CreateUpdateSystemHost()
            => new();

        /// <summary>
        /// デフォルトのテレメトリ Sink を登録する。
        /// 派生クラスでオーバーライドして Elastic Sink 等を追加できる。
        /// </summary>
        protected virtual void RegisterDefaultTelemetrySink()
        {
            var loggerFactory = _services?.LoggerFactory;
            if(loggerFactory == null)
            {
                Debug.LogWarning("[AppInit] LoggerFactory が未構築のため、デフォルトのテレメトリ Sink を登録できません。");
                return;
            }
            AppTelemetry.AddSink(new JsonFileTelemetrySink(loggerFactory));
        }

        private static void LogDebugSocketBootstrapStatus(AppConfig config)
        {
            var options = DebugSocketOptions.FromConfig(config);
            if (!options.Enabled)
            {
                Debug.LogWarning("[AppInit] DebugSocket disabled. DebugStudio から接続するには debugSocket:enabled=true を設定してください。");
                return;
            }

            Debug.Log(
                $"[AppInit] DebugSocket configured. mode={options.TransportMode}, endpoint={options.EndpointDisplayName}, autoStart={options.AutoStart}, sendLogs={options.SendLogs}, sendTelemetry={options.SendTelemetry}.");

            if (!options.AutoStart)
            {
                Debug.LogWarning("[AppInit] DebugSocket autoStart is false. Transport は起動時に自動開始しません。");
            }
        }
    }
}
