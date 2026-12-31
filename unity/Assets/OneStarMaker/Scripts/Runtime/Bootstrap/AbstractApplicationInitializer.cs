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
using OneStarMaker.Runtime.AssetDescriptions;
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
        // build root は Unity の BuildTarget と Player subtarget を一つの文字列で保存する。
        // Editor 側の Content Directory 出力名を変更する場合は、この照合値も同時に更新する。
        private const string ContentDirectoryTarget = "StandaloneWindows64-Player";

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
        private ContentDirectoryConfiguration? _contentDirectoryConfiguration;
        private ContentDirectorySession? _contentDirectorySession;

        /// <summary>
        /// 要求時解決の loader。検証済みの Editor の directory Play と、遊べる Player の単位起動で作る。
        /// SceneDirector の Scene の読み込みと、host の code の直接の要求が共有する。
        /// </summary>
        private ContentRequestLoader? _contentLoader;
#if UNITY_EDITOR
        /// <summary>
        /// loader の policy の先頭に置いた Editor の Play の複製（snapshot）の供給元。snapshot を宣言した Play で、loader を配線した時だけ作る。
        /// 起動の計画は、これが無い snapshot の Play を起動の失敗にする。
        /// </summary>
        private EditorSnapshotProvider? _snapshotProvider;
#endif
        private PlayerBakedContentConfiguration? _bakedPlayerContent;

        /// <summary>
        /// 失敗の通知が読む Player の種類。<see cref="BuildConfig"/> が baked の生の値から、baked の検証より前に決める。
        /// <see cref="BootstrapBeforeSceneLoad"/> の冒頭で Smoke に戻し、<see cref="ReleaseAll"/> では消さない:
        /// 失敗の通知は ReleaseAll の後（BeforeSceneLoad の失敗）にも呼ばれ、その時 baked は既に消えているため。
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
        protected ContentRequestLoader? ContentLoader => _contentLoader;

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
                _assetManagement = new AssetManagement.AssetManagement(
                    new AssetManagement.Internal.AddressableBackend(), null, new AssetTelemetry.ContentSceneLoadObserver());

                // Config を構築（ConfigFile → 環境変数 → コマンドライン引数 の優先順）
                _config = BuildConfig();
#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
                // directory の登録より前に決める。不正な値を黙って既定に戻すと、別の幅の run を計画した幅の値として数えるので、起動の失敗にする。
                if (ReadMeasuredSceneLoadWidth(_config) is { } measuredWidth)
                    ((AssetManagement.AssetManagement)_assetManagement).UseMeasuredSceneLoadGate(measuredWidth);
#endif
                _contentDirectoryConfiguration = ReadContentDirectoryConfiguration(_config);
                if (_contentDirectoryConfiguration != null && _assetManagement is AssetManagement.AssetManagement sealable)
                {
                    // directory と決まった直後に Addressables の取得経路を封じる。config の読み込みだけが封じる前の
                    // Addressables 利用で、以後の bootstrap（UICommon・SceneResourceMap）は directory の読み口を使う。
                    // Player の required JSON の経路は Addressables を使わないので、封じても失うものは無い。
                    // この 1 行は検証 Play の起動ログで「封じた」ことを確かめる目印でもある。
                    sealable.SealAddressables();
                    Debug.Log("[AppInit] Content directory mode: " + SealedLogMarker + " after reading the configuration. " +
                              "Only Content Directory loads are accepted from here on.");
                }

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
            var useRequiredPlayerFileConfiguration = false;
            // Contract v3: AfterSceneLoad 区間の memory delta + 最終 stage 名を payload に載せる。
            var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
            try
            {
                useRequiredPlayerFileConfiguration = UseRequiredPlayerFileConfiguration;
                if (_cts == null)
                    throw new InvalidOperationException("BeforeSceneLoad lifetime token is unavailable.");
                ct = _cts.Token;
                // 旧リモート Addressables catalog 追加ロードは通常起動から外した（LegacyRemoteCatalogProbe に隔離）。

                // 登録の位置・UICommon の規則・map の読み口を 1 回で決める。種類は検証済みの baked（RouteFirstScene と同じ値）。
                // try の中で決めるので、baked が無い・directory の無い遊べる Player は、ここで起動の失敗の経路に乗る。
                progress.Stage = "plan-bootstrap";
                var bootstrapPlan = BootstrapSourcePolicy.Plan(
                    useRequiredPlayerFileConfiguration, ReadBakedPlayerKind(), _contentDirectoryConfiguration != null,
                    unitStartup: _contentDirectoryConfiguration?.Units != null);

                if (bootstrapPlan.RegisterContentFirst)
                {
                    progress.Stage = "register-content-directory";
                    await InstallConfiguredContentDirectoryAsync();
                }

                progress.Stage = "load-ui-common";
                Debug.Log("[AppInit] AfterSceneLoad: loading UICommon.");
                _uiCommonLoader = new BootstrapUiCommonLoader();
                var uiCommonLoad = await _uiCommonLoader.LoadAsync(_assetManagement!, new BootstrapUiCommonSource(
                    _contentDirectoryConfiguration != null,
                    bootstrapPlan.UiCommonRule,
                    GetDirectoryBootstrapSceneLogicalKey,
                    GetUICommonPrefabAddress));
                var uiCommon = uiCommonLoad.UICommon;
                // 起動の順と読んだ先を外から読む印（Editor と 2 つの種類の Player のどれでも出す）。
                Debug.Log($"[AppInit] Bootstrap UICommon: source={BootstrapSourcePolicy.FormatOrigin(uiCommonLoad.Origin)}");

                progress.Stage = "wait-ui-common-ready";
                await uiCommon.WaitForPanelReadyAsync(UseRequiredPlayerFileConfiguration, ct);
                if (UseRequiredPlayerFileConfiguration)
                    progress.PlayerContentStages.Add(PlayerContentStage.UiCommonReady);

                progress.Stage = "load-scene-resource-map";
                Debug.Log("[AppInit] AfterSceneLoad: loading SceneResourceMap.");
                _sceneResourceMap = bootstrapPlan.MapSource switch
                {
                    BootstrapMapSource.PlayerResources => LoadPlayerSceneResourceMap(),
                    BootstrapMapSource.Content => await LoadDirectorySceneResourceMapAsync(),
                    BootstrapMapSource.Addressables => await LoadSceneResourceMapAsync(),
                    _ => throw new InvalidOperationException("Unknown SceneResourceMap source."),
                };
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

                progress.Stage = "create-scene-factory";
                ContentReadiness = new ContentReadiness(() => _contentDirectorySession);
                var sceneFactory = CreateSceneFactory();

                progress.Stage = "resolve-scene-variant";
                var sceneVariant = ResolveSceneVariant()
                    ?? throw new InvalidOperationException("ResolveSceneVariant returned null.");

                var useContentDirectory = _contentDirectoryConfiguration != null;
                if (_contentDirectoryConfiguration != null && _contentDirectorySession == null)
                {
                    progress.Stage = "register-content-directory";
                    await InstallConfiguredContentDirectoryAsync();
                }
                if (_contentDirectoryConfiguration != null)
                    sceneVariant = _contentDirectoryConfiguration.Representation;
                if (UseRequiredPlayerFileConfiguration && _contentDirectorySession != null)
                    progress.PlayerContentStages.Add(PlayerContentStage.ContentDirectoryRegistered);

                // Player の単位起動は bootstrap 外の単位を loader から取得する。通常の Player は直接の経路を保つ。
                var contentFallbackRepresentation = string.Empty;
                if (_contentDirectorySession != null && bootstrapPlan.WireContentResolution)
                {
                    progress.Stage = "wire-content-resolution";
                    contentFallbackRepresentation = WireContentResolution(_contentDirectorySession);
                }

                progress.Stage = "create-scene-director";
                _sceneDirector = new SceneDirector(
                    sceneFactory,
                    uiCommon,
                    _sceneResourceMap,
                    CreateLoadingDisplay(),
                    _assetManagement,
                    sceneVariant,
                    useContentDirectory,
                    _contentLoader,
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
                    _contentDirectoryConfiguration != null && !UseRequiredPlayerFileConfiguration,
                    _contentLoader != null && _snapshotProvider != null,
                    EditorPlaySnapshotBridge.Declaration,
                    name => _sceneResourceMap!.GetSceneResource(name) != null);
                if (snapshotPlan.Failure != null)
                    throw new InvalidOperationException(snapshotPlan.Failure);

                if (snapshotPlan.RequestsSnapshotScenes)
                {
                    // 単位の session では、複製の Scene の単位を複製の load より前に供給で揃え、完了を待ってから取り込む（並行に起こさない）。
                    // 複製の load は loader の準備を通らず、Scene の付随 asset の読みは単位の登録を前提にするため。load の前なので失敗しても片付ける複製は無い。
                    if (_contentDirectorySession?.VerifiedUnits != null)
                    {
                        progress.Stage = "ensure-snapshot-units";
                        var snapshotIdentities = snapshotPlan.Requested.Select(x => x.Identity).ToArray();
                        var ensuredUnits = await ContentUnitStartup.EnsureSnapshotUnitsAsync(_contentDirectorySession, snapshotIdentities, sceneVariant, ct);
                        Debug.Log(ContentUnitStartup.FormatSnapshotUnits(_contentDirectorySession, snapshotIdentities, sceneVariant, ensuredUnits));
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

                if (_contentDirectoryConfiguration != null && _contentDirectoryConfiguration.FirstScene.Length != 0)
                {
                    // 種類は検証済みの baked から読む（重ねた後の値は Resolve が baked と同じことを確かめ済み）。
                    switch (RouteFirstScene(UseRequiredPlayerFileConfiguration, ReadBakedPlayerKind()))
                    {
                        case PlayerFirstSceneRoute.Editor:
                            await LoadEditorFirstSceneAsync(progress, ct);
                            // 単位の列の session だけ、初回 Scene の後に起動に要らなかった単位を cache へ先読みする（登録はしない）。
                            // 初回 Scene の load の後なので、先読みの取得の I/O は起動の段と競わない。StartPrefetch は投げない。
                            if (_contentDirectorySession?.VerifiedUnits != null)
                                ContentUnitStartup.StartPrefetch(_contentDirectorySession);
                            break;
                        case PlayerFirstSceneRoute.Smoke:
                            await RunPlayerContentSmokeAsync(progress, ct);
                            break;
                        case PlayerFirstSceneRoute.Playable:
                            await LoadPlayerFirstSceneAsync(progress, ct);
                            if (Application.platform == RuntimePlatform.WindowsPlayer)
                            {
                                await PlayerUnitCacheStartup.ContinueAsync(progress.PlayerFirstScene, _contentDirectorySession,
                                    _contentDirectoryConfiguration.Units, Application.dataPath, ct, line => Debug.Log(line),
                                    session =>
                                    {
                                        if (ReferenceEquals(session, _contentDirectorySession))
                                            ContentUnitStartup.StartPrefetch(session);
                                    });
                            }
                            else if (_contentDirectorySession?.VerifiedUnits != null)
                                ContentUnitStartup.StartPrefetch(_contentDirectorySession);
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
                await CleanupAfterStartupFailureAsync(progress, ex, useRequiredPlayerFileConfiguration, ct);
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
        private async UniTask LoadEditorFirstSceneAsync(StartupProgress progress, CancellationToken ct)
        {
            var firstScene = _contentDirectoryConfiguration!.FirstScene;
            // 失敗のログ（AfterSceneLoad failed at stage ...）に Scene 名を残す。
            progress.Stage = "load-editor-first-scene:" + firstScene;
            await StartupSceneRequests.Add(_sceneDirector!, firstScene, ct);
            // 検証 Play の観測点。Unity の Scene のロードではなく SceneDirector の Stable を出す。
            Debug.Log($"[AppInit] Editor content directory first scene: scene={firstScene} " +
                      $"identity={_contentDirectoryConfiguration!.BuildIdentity} stable={_sceneDirector!.IsSceneStable(firstScene)}");
        }

        /// <summary>
        /// 遊べる Player の初回 Scene。load して Stable を 1 行の log に出し、load したまま起動を終える。
        /// 動作確認の尾（fixture・unload・close・receipt・Quit）は走らせない。
        /// load の失敗は起動の失敗で、例外は握らず <see cref="InitializeAfterSceneLoad"/> の catch へ出す。
        /// </summary>
        private async UniTask LoadPlayerFirstSceneAsync(StartupProgress progress, CancellationToken ct)
        {
            var firstScene = _contentDirectoryConfiguration!.FirstScene;
            progress.Stage = "load-player-first-scene:" + firstScene;
            progress.PlayerFirstScene = await StartupSceneRequests.Add(_sceneDirector!, firstScene, ct);
            await UniTask.SwitchToMainThread();
            // 起動の到達を外から読む印（Player の log）。文言は判定の照合が探すので変えない。
            Debug.Log($"{ContentOverlayStartup.PlayerFirstSceneLogMarker}scene={firstScene} " +
                      $"identity={_contentDirectoryConfiguration!.BuildIdentity} kind=playable stable={_sceneDirector!.IsSceneStable(firstScene)}");
        }

        /// <summary>Player の構成なら検証済みの baked の種類。Editor は baked が無く、分岐は種類を見ない。</summary>
        private PlayerContentKind ReadBakedPlayerKind()
        {
            if (!UseRequiredPlayerFileConfiguration) return PlayerContentKind.Smoke;
            var baked = _bakedPlayerContent ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                "Baked Player content configuration is unavailable.");
            return baked.PlayerKind;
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
        private async UniTask RunPlayerContentSmokeAsync(StartupProgress progress, CancellationToken ct)
        {
            progress.Stage = "load-player-first-scene";
            progress.PlayerFirstScene = await StartupSceneRequests.Add(_sceneDirector!, _contentDirectoryConfiguration!.FirstScene, ct);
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
            await playerAssets.CloseContentDirectoryAsync();
            // 待つ間に閉じられたら、field は次の Play の値かもしれないので触らない。
            ct.ThrowIfCancellationRequested();
            _contentDirectorySession = null;
            progress.PlayerContentStages.Add(PlayerContentStage.ContentDirectoryClosed);
            progress.Stage = "complete-player-content-smoke";
            await OnPlayerContentShutdownCompletedAsync(progress.PlayerContentStages.ToArray());
        }

        /// <summary>
        /// AfterSceneLoad の失敗の後始末（Player 初回 Scene の unload → directory の close → 派生クラスへの通知 → ReleaseAll）。
        /// 各段の失敗は記録するだけで、元の起動例外を隠さない。段の順と、終了が始まった時の打ち切りは
        /// <see cref="RunStartupFailureStepsAsync"/> が持つ。
        /// </summary>
        /// <param name="ct">起動の始めに捕まえた token。<c>_cts</c> を読み直すと、次の Play の token を見てその Play の物を解放する。</param>
        private UniTask CleanupAfterStartupFailureAsync(
            StartupProgress progress, Exception ex, bool useRequiredPlayerFileConfiguration, CancellationToken ct)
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
                && _contentDirectorySession != null)
            {
                closeContentDirectory = async () =>
                {
                    // 起動途中の directory は initializer が所有する。失敗時も root/native token を残さず、
                    // close 側の ResourcesInUse 判定や cleanup 失敗は元の起動例外を隠さず記録する。
                    await directoryAssetManagement.CloseContentDirectoryAsync();
                    // 待つ間に閉じられたら、field は次の Play の値かもしれないので触らない。
                    if (ct.IsCancellationRequested) return;
                    _contentDirectorySession = null;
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

        private async UniTask InstallConfiguredContentDirectoryAsync()
        {
            var configuration = _contentDirectoryConfiguration
                ?? throw new InvalidOperationException("Content directory configuration is unavailable.");
            if (configuration.Units != null)
            {
                // 単位に分けた revision: bootstrap の組を登録して install し、供給を付ける。失敗の時の後片付けは Install が持つ。
                if (_assetManagement is not AssetManagement.AssetManagement unitAssets)
                    throw new InvalidOperationException("The configured asset manager cannot install a content directory session.");
                // 上書きを重ねる時は、bootstrap の組を install した直後に session を持つ（上書きの前に起動の組の残りを供給で待つ間の
                // Play 停止・起動の失敗を、今の後始末の経路がこの session で止めて解除する）。順は Install が持つ。
                var unitSession = await ContentUnitStartup.Install(configuration.Units, ContentDirectoryTarget, unitAssets,
                    installed => _contentDirectorySession = installed, _cts?.Token ?? CancellationToken.None);
                _contentDirectorySession = unitSession;
                WarnOnDeclarationMismatch(unitSession.Declaration, configuration.Representation);
                Debug.Log(ContentUnitStartup.FormatRegistered(unitSession));
                var unitOverlay = configuration.Units.Overlay;
                if (unitOverlay != null)
                    Debug.Log(ContentOverlayStartup.FormatRegistered(unitOverlay.Identity, configuration.Units.Revision, unitOverlay.Path));
                return;
            }
            // 上書きの決定がある時だけ 2 層で登録する。その例外は握らず起動の失敗にし、base だけの登録へやり直さない。
            var overlay = configuration.Overlay;
            if (overlay != null && configuration.VerifiedRevision == null)
                throw new InvalidOperationException("A content overlay requires a verified base revision.");
            if (overlay?.Digest != null)
                VerifyOverlayDigest(overlay, configuration.VerifiedRevision!);
            var session = overlay != null
                ? ContentDirectorySession.RegisterVerifiedWithOverlay(configuration.VerifiedRevision!, overlay.Path, overlay.Identity)
                : configuration.VerifiedRevision != null
                ? ContentDirectorySession.RegisterVerified(configuration.VerifiedRevision, new UnityContentDirectoryBackend())
                : ContentDirectorySession.Register(configuration.Path, configuration.BuildIdentity, ContentDirectoryTarget);
            if (overlay != null)
                Debug.Log(ContentOverlayStartup.FormatRegistered(overlay.Identity, configuration.VerifiedRevision!.Identity, overlay.Path));
            try
            {
                if (_assetManagement is not AssetManagement.AssetManagement assetManagement)
                    throw new InvalidOperationException("The configured asset manager cannot install a content directory session.");
                assetManagement.InstallContentDirectory(session);
            }
            catch
            {
                // field に保存する前の失敗でも登録済み directory を閉じる。
                // cleanup が失敗した場合も元の起動失敗を診断できるよう両方を記録する。
                try { await session.CloseAsync(); }
                catch (Exception cleanupException)
                { Debug.LogError($"[AppInit] Content directory cleanup after install failure failed: {cleanupException}"); }
                throw;
            }
            _contentDirectorySession = session;
            WarnOnDeclarationMismatch(session.Declaration, configuration.Representation);
            // 登録の位置を外から読む印（Editor と 2 つの種類の Player のどれでも、登録に成功した時に 1 回）。
            // installed は検証済みの pair、directory は path の指定（Player の同梱の directory を含む）。
            Debug.Log($"[AppInit] Content directory registered: identity={session.BuildIdentity} " +
                      $"from={(configuration.VerifiedRevision != null ? "installed" : "directory")}");
        }

        /// <summary>
        /// 上書きの directory の digest を取り直し、起動の config の値と比べる。native の登録より前に呼ぶので、違えば上書きの中身を
        /// 1 つも load しないまま起動の失敗になる。path は登録と同じ正規化を通し、不正な path は登録と同じ失敗にする
        /// （digest を別の path で取ると、照合した directory と登録した directory が食い違いうる）。
        /// 取り直しから native の登録までの間の書き換えは見分けない（開発用の Player では受け入れる窓）。
        /// </summary>
        private static void VerifyOverlayDigest(ContentOverlayStartupDecision overlay, OneStarMaker.Runtime.BuildContent.Distribution.VerifiedInstalledRevision baseRevision)
        {
            if (!ContentRevisionGate.TryNormalize(overlay.Identity, baseRevision.Target, overlay.Path, out var normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Overlay content directory path or identity is invalid.", baseRevision.Identity, baseRevision.Target);
            if (!Directory.Exists(normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Overlay content directory path must exist.", baseRevision.Identity, baseRevision.Target);
            if (!string.Equals(ContentOverlayDigest.Compute(normalized), overlay.Digest, StringComparison.Ordinal))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    ContentOverlayStartup.DigestMismatchReason, baseRevision.Identity, baseRevision.Target);
        }

        /// <summary>
        /// 登録した directory を要求時解決の供給元にする loader を作り、<see cref="_contentLoader"/> に入れて 1 行出す。
        /// 組み立ての判断は route が持ち、ここは呼び出しと log だけを置く。戻り値は SceneDirector が要求に明示する fallback の表現
        /// （配線しない時は空）。検証済みでない登録は配線せず、理由を 1 行出して今までどおり直接の経路で動く。
        /// 検証済みの登録で route が投げた例外は握らない（起動の失敗にする。黙って直接の経路で Play を続けない）。
        /// </summary>
        private string WireContentResolution(ContentDirectorySession session)
        {
            if (_assetManagement is not AssetManagement.AssetManagement assetManagement)
                throw new InvalidOperationException("The configured asset manager cannot serve content resolution.");
#if UNITY_EDITOR
            var snapshot = CreateEditorSnapshotProvider();
            RegisteredDirectoryRoute? route;
            string notCreatedReason;
            var created = snapshot == null
                ? RegisteredDirectoryRoute.TryCreate(session, assetManagement, out route, out notCreatedReason)
                : RegisteredDirectoryRoute.TryCreate(session, assetManagement, snapshot.Value.Provider, out route, out notCreatedReason);
            if (!created)
#else
            if (!RegisteredDirectoryRoute.TryCreate(session, assetManagement, out var route, out var notCreatedReason))
#endif
            {
                Debug.Log($"{ContentResolutionLogPrefix}wired=false reason={notCreatedReason}");
                return string.Empty;
            }

            _contentLoader = route!.Loader;
            Debug.Log(FormatWired(route));
#if UNITY_EDITOR
            if (snapshot != null)
            {
                // 預け元を据えて宣言の identity を予約する（以後、その identity は directory の content 入口から読めない）。
                // 予約の時点で同じ identity の Scene が台帳にあれば例外で、起動の失敗にする。
                assetManagement.InstallAdoptedSceneSource(snapshot.Value.Source);
                _snapshotProvider = snapshot.Value.Provider;
                Debug.Log($"{ContentResolutionLogPrefix}snapshot provider={snapshot.Value.Provider.Id} " +
                          $"scenes={snapshot.Value.Provider.DeclaredCount} requested={snapshot.Value.RequestedCount}");
            }
#endif
            return route.FallbackRepresentation;
        }

        /// <summary>content の解決の log の接頭辞（Editor の Play 入口の record がこの接頭辞で起動の結果を拾う）。</summary>
        internal const string ContentResolutionLogPrefix = "[AppInit] Content resolution: ";
        internal const string SealedLogMarker = "Addressables backend sealed";

        /// <summary>
        /// 配線に成功した時の 1 行。単位の session の route は base の層の供給元を持たない（<see cref="RegisteredDirectoryRoute.Provider"/> は投げる）ので、
        /// 単位の供給元の id と identity を出す。
        /// </summary>
        internal static string FormatWired(RegisteredDirectoryRoute route)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            var provider = (IContentProvider?)route.UnitsProvider ?? route.Provider;
            var identity = route.UnitsProvider != null ? route.UnitsProvider.Identity : route.Provider.Identity;
            // 単位の route に上書きの層があれば、上書きの供給元の id も書く（Provider は単位の route で投げるので読まない）。
            var overlay = route.UnitsProvider != null && route.OverlayProvider != null ? " overlayProvider=" + route.OverlayProvider.Id : string.Empty;
            return $"{ContentResolutionLogPrefix}wired=true provider={provider.Id} contentSet={identity.ContentSet} " +
                   $"revision={identity.Revision} target={identity.Target} manifestSha256={identity.Digest}{overlay}";
        }

#if UNITY_EDITOR
        /// <summary>
        /// この Play が snapshot を宣言していれば（config の key が真で、bridge に宣言がある）、預け元と供給元を同じ宣言の instance から作る。
        /// 宣言していなければ null。key があって宣言が無い Play は、ここでは作らず、起動の計画が起動の失敗にする。
        /// </summary>
        private (EditorSnapshotSceneSource Source, EditorSnapshotProvider Provider, int RequestedCount)? CreateEditorSnapshotProvider()
        {
            if (_config == null || !_config.GetBool(EditorPlaySnapshotBridge.ExpectedConfigKey))
                return null;
            var declaration = EditorPlaySnapshotBridge.Declaration;
            var loadScene = EditorPlaySnapshotBridge.LoadScene;
            if (declaration == null || loadScene == null)
                return null;

            var source = new EditorSnapshotSceneSource(EditorPlaySnapshotIntake.ToDeclaredScenes(declaration), new UnityEditorSnapshotSceneIo(loadScene));
            // 表現の指定が無い要求に申告する表現は、directory が代わりに返す Full と同じ値にする。
            var provider = new EditorSnapshotProvider(source, ContentEntryMatch.Full);
            return (source, provider, declaration.Count(x => x.RequestAtStartup));
        }
#endif

        /// <summary>
        /// root の宣言（runtime 既定値と表現の主値）と起動設定・実効表現を比べ、違いを Warning 1 行で出す。
        /// Framework は key を解釈しない。宣言の無い root は何も出さない。目的違いの directory を Play したことを
        /// Scene の欠落ではなく起動時の 1 行で分かるようにする。
        /// </summary>
        private void WarnOnDeclarationMismatch(BuildContentDeclaration? declaration, string effectiveRepresentation)
        {
            var config = _config;
            if (declaration == null || config == null)
                return;
            var differences = ContentDeclarationMismatch.Find(declaration,
                key => config.ContainsKey(key) ? config.GetString(key) : null, effectiveRepresentation);
            if (differences.Count == 0)
                return;
            Debug.LogWarning($"[AppInit] Content directory declaration '{declaration.Name}' differs from the startup configuration: " +
                             ContentDeclarationMismatch.Format(differences));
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

        private AppConfig BuildConfig()
        {
            var providers = new List<IConfigProvider>(3);

            if (UseRequiredPlayerFileConfiguration)
            {
                var captured = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                new RequiredJsonFileConfigProvider(GetRequiredPlayerConfigurationPath()).Load(captured);
                var required = new AppConfig(new IConfigProvider[] { new CapturedConfigProvider(captured) });
                // latch は検証より前に生の値で決める。検証（必須・値の範囲）が投げても、失敗の通知は種類に合う形で出せる。
                _latchedPlayerKind = PlayerBakedContentConfiguration.LatchPlayerKind(
                    required.GetString(PlayerBakedContentConfiguration.PlayerKindKey, string.Empty));
                _bakedPlayerContent = new PlayerBakedContentConfiguration(required);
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
            _bakedPlayerContent = null;

            _config = null;
            _contentDirectoryConfiguration = null;

            // 論理台帳のみ。AssetManagement の Scene Unload は誘発しない。
            _sceneDirector?.Dispose();
            _sceneDirector = null;

            // Shutdown: 旧 Addressables Scene は再 unload せず、同期で全 owner 資産を解放。
            // directory の完全 drain は AM が同じスタックで終える。UniTask.GetResult は使わない。
            if (_assetManagement is AssetManagement.AssetManagement directoryAssets)
            {
                directoryAssets.ReleaseAll();
                if (_contentDirectorySession != null)
                    directoryAssets.CompleteContentDirectoryPlayStop();
            }
            else
            {
                _assetManagement?.ReleaseAll();
                _contentDirectorySession?.BeginSynchronousShutdown();
            }
            _assetManagement = null;
            _contentDirectorySession = null;
            _contentLoader = null;
#if UNITY_EDITOR
            _snapshotProvider = null;
#endif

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

        private ContentDirectoryConfiguration? ReadContentDirectoryConfiguration(AppConfig config)
        {
            var specified = config.ContainsKey("content:runtimeMode");
            var mode = specified ? config.GetString("content:runtimeMode") : string.Empty;
            var installedRoot=config.GetString("content:installedRevisionPath",string.Empty);
            var installedDigest=config.GetString("content:manifestSha256",string.Empty);
            // 上書きの key は、addressables と決めて config を返さない分岐と Player の分岐より前に見る（key を残したまま base だけ・
            // addressables で始めない）。重ねられる設定は検証済みの base の分岐（Editor）と遊べる Player の分岐にだけ渡る。
            // Player の種類は検証済みの baked から読む（重ねた後の config の値で smoke を playable に見せかけさせない）。
            // 単位の key は addressables の早い return より前に見る。遊べる Player だけが単位の revision を指定できる。
            // key の名前と排他の規則（単位の base に重ねる上書きの key の組を含む）は
            // ContentUnitStartup が持つ。単位の判定が None でない時は上書きの判定を呼ばない（目的 build の上書きの規則は installed の pair を要する）。
            var units = ContentUnitStartup.Decide(config, Application.isEditor && Application.isPlaying,
                UseRequiredPlayerFileConfiguration, ReadBakedPlayerKind());
            if (units.Kind == ContentUnitStartupKind.Rejected)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, units.Reason);
            var overlay = units.Kind != ContentUnitStartupKind.None ? ContentOverlayStartupDecision.None : ContentOverlayStartup.Decide(
                config.ContainsKey(ContentOverlayStartup.OverlayPathKey), config.GetString(ContentOverlayStartup.OverlayPathKey, string.Empty),
                config.ContainsKey(ContentOverlayStartup.OverlayIdentityKey), config.GetString(ContentOverlayStartup.OverlayIdentityKey, string.Empty),
                config.ContainsKey(ContentOverlayStartup.OverlayDigestKey), config.GetString(ContentOverlayStartup.OverlayDigestKey, string.Empty),
                Application.isEditor && Application.isPlaying, UseRequiredPlayerFileConfiguration, ReadBakedPlayerKind(), specified, mode,
                installedRoot.Length > 0 && installedDigest.Length > 0);
            if (overlay.Kind == ContentOverlayStartupKind.Rejected)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, overlay.Reason);
            if (units.Kind == ContentUnitStartupKind.Units)
            {
                var settings = units.Settings!;
                if (UseRequiredPlayerFileConfiguration)
                {
                    var startup = PlayerContentConfiguration.ResolveUnits(_bakedPlayerContent!, config, settings, ContentDirectoryTarget);
                    return new ContentDirectoryConfiguration(settings.CacheRoot, settings.Revision,
                        startup.Representation, startup.FirstScene, null, units: settings);
                }
                return new ContentDirectoryConfiguration(settings.CacheRoot, settings.Revision, settings.Representation, ReadEditorFirstScene(config), null,
                    units: settings);
            }
            if (UseRequiredPlayerFileConfiguration)
            {
                var baked=_bakedPlayerContent ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,"Baked Player content configuration is unavailable.");
                // protected 値は mode 分岐より先に照合する。addressables override で検査を迂回させない。
                if(!string.Equals(mode,baked.RuntimeMode,StringComparison.Ordinal))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,"Protected Player runtime mode was overridden.",baked.BuildIdentity,ContentDirectoryTarget);
                var hasRoot=installedRoot.Length>0;
                var hasDigest=installedDigest.Length>0;
                if(hasRoot!=hasDigest)throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,"Installed revision path and manifest digest must be provided together.",baked.BuildIdentity,ContentDirectoryTarget);
            }
            if (string.Equals(mode, "addressables", StringComparison.Ordinal)) return null;
            if ((installedRoot.Length==0)!=(installedDigest.Length==0))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,"Installed revision path and manifest digest must be provided together.");
            if (!specified)
            {
                // 未指定は Delivery の verified pair があるときだけ directory。known-good は見ない。
                if (installedRoot.Length==0)
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                        "content:runtimeMode is required unless a verified installed revision pair is provided.");
                mode = "directory";
            }
            if (!string.Equals(mode, "directory", StringComparison.Ordinal))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, "content:runtimeMode must be addressables or directory.");
            if (!Application.isEditor || !Application.isPlaying)
            {
                if (!UseRequiredPlayerFileConfiguration)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, "Content Directory runtime mode is only available in Editor Play Mode.");
                var baked=_bakedPlayerContent ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,"Baked Player content configuration is unavailable.");
                var player = PlayerContentConfiguration.Resolve(baked,config, Path.GetDirectoryName(Application.dataPath)!, ContentDirectoryTarget);
                if (!Directory.Exists(player.Path))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, "Configured Player content directory does not exist.", player.Identity, ContentDirectoryTarget);
                // 上書きの決定は Decide が遊べる Player と pair の時だけ Overlay にする。Resolve が pair を検証済みにした後なので、
                // 登録は Editor と同じ RegisterVerifiedWithOverlay（base の記録の照合と巻き戻し）を通る。
                return new ContentDirectoryConfiguration(player.Path, player.Identity, player.Representation, player.FirstScene,player.VerifiedRevision,
                    overlay.Kind == ContentOverlayStartupKind.Overlay ? overlay : null);
            }
            var path = config.GetString("content:directoryPath", string.Empty);
            var identity = config.GetString("content:buildIdentity", string.Empty);
            var representation = config.GetString("content:representation", string.Empty);
            // Editor directory Play の初回 Scene。Framework は名前を App の config から受けるだけで、目的や値の意味を知らない。
            var firstScene = ReadEditorFirstScene(config);
            if ((string.IsNullOrWhiteSpace(path)&&installedRoot.Length==0) || string.IsNullOrWhiteSpace(identity) || string.IsNullOrWhiteSpace(representation))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, "Directory mode requires absolute directoryPath, buildIdentity, and representation.");
            // 起動、登録、削除 gate が同じ canonical path を使う。文字列 alias が
            // 別 revision と見なされると、使用中 directory の削除許可が誤る。
            if(installedRoot.Length>0)
            {
                var set=OneStarMaker.Runtime.BuildContent.Distribution.ContentDeliveryFiles.ReadJson<OneStarMaker.Runtime.BuildContent.Distribution.ContentInstallReceipt>(Path.Combine(installedRoot,"receipt.json")).contentSet;
                var verified=OneStarMaker.Runtime.BuildContent.Distribution.InstalledRevisionVerifier.Verify(installedRoot,installedDigest,set,identity,ContentDirectoryTarget);
                return new ContentDirectoryConfiguration(verified.ContentPath,identity,representation,firstScene,verified,
                    overlay.Kind == ContentOverlayStartupKind.Overlay ? overlay : null);
            }
            if (!ContentRevisionGate.TryNormalize(identity, ContentDirectoryTarget, path, out var fullPath))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Content directory path is invalid.", identity, ContentDirectoryTarget,
                    representation: representation);
            if (!Directory.Exists(fullPath))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, "Configured content directory does not exist.", identity, ContentDirectoryTarget, representation: representation);
            return new ContentDirectoryConfiguration(fullPath, identity, representation, firstScene,null);
        }

        private sealed class ContentDirectoryConfiguration
        {
            internal ContentDirectoryConfiguration(string path, string buildIdentity, string representation, string firstScene,OneStarMaker.Runtime.BuildContent.Distribution.VerifiedInstalledRevision? verifiedRevision,
                ContentOverlayStartupDecision? overlay = null, ContentUnitStartupSettings? units = null)
            { Path = path; BuildIdentity = buildIdentity; Representation = representation; FirstScene = firstScene;VerifiedRevision=verifiedRevision; Overlay = overlay; Units = units; }
            internal string Path { get; }
            internal string BuildIdentity { get; }
            internal string Representation { get; }
            internal string FirstScene { get; }
            internal OneStarMaker.Runtime.BuildContent.Distribution.VerifiedInstalledRevision? VerifiedRevision { get; }
            /// <summary>重ねる上書き（<see cref="ContentOverlayStartupKind.Overlay"/> の決定）。無ければ null。検証済みの base の分岐だけが持つ。</summary>
            internal ContentOverlayStartupDecision? Overlay { get; }
            /// <summary>単位に分けた revision の起動の設定（<see cref="ContentUnitStartupKind.Units"/> の決定）。無ければ null。</summary>
            internal ContentUnitStartupSettings? Units { get; }
        }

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

        /// <summary>Editor directory Play の初回 Scene。config に無ければ空で、従来どおり初回 content Scene をロードしない。</summary>
        internal static string ReadEditorFirstScene(AppConfig config) =>
            config.GetString("content:firstScene", string.Empty).Trim();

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
