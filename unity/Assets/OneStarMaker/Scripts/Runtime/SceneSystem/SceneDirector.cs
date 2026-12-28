#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;
using R3;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// シーンの追加・アンロードを一元管理する。
    /// 親子ツリー構造に基づき、LoadType に応じたロード戦略を実行する。
    /// UICommon との仲介者として UIView のライフサイクルも管理する。
    /// ISceneQuery を実装し、SceneBase に読み取り専用アクセスを提供する。
    /// ISceneVolumeQuery を実装し、空間政策へ未ロード候補の体積を提供する（§34 §5）。
    ///
    /// 寿命の判断は持たない。公開の要求は <see cref="SceneKernelHost"/> を通って寿命の中核（Kernel/SceneKernel.cs）へ行き、
    /// ここに在るのは公開の入口・組み立て・照会・Unity の Scene の I/O だけである。
    ///
    /// partial 構成:
    ///   SceneDirector.cs             … フィールド, ctor, Dispose, ISceneQuery, ISceneVolumeQuery
    ///   SceneDirector.Instances.cs   … IScenes（引数の検査と、中核の側への受け渡し）
    ///   SceneDirector.Operations.cs  … 閉鎖の口、framework の内側と test が読む口
    ///   SceneDirector.UnityScenes.cs … PerformUnitySceneLoad, PerformUnitySceneUnload
    ///   SceneDirector.DebugSnapshot.cs … CaptureDebugSnapshot（観測用の写し。状態を変えない）
    /// </summary>
    public partial class SceneDirector : IDisposable, ISceneQuery, ISceneVolumeQuery
    {
        // Director の閉鎖。Token は構築時に取っておき、閉鎖後も取消済みとして読めるようにする（CTS は破棄しない）。
        private readonly CancellationTokenSource _closedCts = new();
        private readonly CancellationToken _closedToken;
        private bool _closed;
        private readonly UICommon _uiCommon;
        private readonly SceneResourceMap _sceneResourceMap;
        private readonly string _sceneVariant;
        private readonly bool _useContentDirectory;

        /// <summary>
        /// 要求時解決の loader。起動の配線が検証済みの directory の Play でだけ渡す。null なら content 入口を直接呼ぶ（今までの経路）。
        /// </summary>
        private readonly ContentRequestLoader? _contentLoader;

        /// <summary>loader の要求に明示する fallback の表現。起動時の表現が空でもこの値と同じでもない時だけ要求に付ける。</summary>
        private readonly string _contentFallbackRepresentation;

        /// <summary>
        /// Addressables Load / Release 管理。Unity の Scene の I/O と、Scene 所有のアセットの返却に使用。
        /// AbstractApplicationInitializer が生成したインスタンスを共有する。
        /// </summary>
        private readonly IAssetManagement _assetManagement;
        private readonly Subject<SceneEvent> _sceneEventSubject = new();

        /// <summary>
        /// 遷移の層。Director が作って持ち、寿命は Director と同じ。遷移の状態（履歴・進行の印）と手順はその中に在り、
        /// Director は公開の口だけを呼ぶ（閉鎖の時の履歴の消去と、診断の写し）。
        /// </summary>
        private readonly SceneTransitions _transitions;

        private readonly SceneLifetimeTelemetry _telemetry = new(AppTelemetry.GenerateId());

        /// <summary>公開の事実の写し。照会はここを読む。</summary>
        private readonly SceneProjection _projection;

        private readonly SceneKernelHost _kernelHost;

        /// <summary>
        /// シーンライフサイクルイベントの Observable。
        /// デバッグ UI、Analytics、ログ等の観測に使用する。
        /// Dispose 時に自動的に OnCompleted が発行される。
        /// </summary>
        public Observable<SceneEvent> OnSceneEvent => _sceneEventSubject;

        /// <summary>
        /// 遷移の層（Switch・GoBack・履歴・表示）。寿命の公開の契約（<see cref="IScenes"/>）の上に在る。
        /// SceneBase には Transitions として注入される。
        /// </summary>
        public ISceneTransitions Transitions => _transitions;

        /// <summary>
        /// SceneDirector を生成する。
        /// </summary>
        /// <param name="sceneFactory">SceneBase ファクトリ。</param>
        /// <param name="uiCommon">共通 UI 管理。</param>
        /// <param name="sceneResourceMap">シーンリソースマップ。</param>
        /// <param name="loadingDisplay">ローディング表示の実装。</param>
        /// <param name="assetManagement">
        /// Addressables Load / Release 管理。
        /// Unity の Scene のロードと unload、Scene 所有のアセットの返却に使用する。
        /// </param>
        /// <param name="sceneVariant">起動時に固定された Scene payload Variant。空文字は default。</param>
        public SceneDirector(
            ISceneFactory sceneFactory,
            UICommon uiCommon,
            SceneResourceMap sceneResourceMap,
            ILoadingDisplay loadingDisplay,
            IAssetManagement assetManagement,
            string sceneVariant = "")
            : this(sceneFactory, uiCommon, sceneResourceMap, loadingDisplay, assetManagement, sceneVariant, false)
        {
        }

        // 公開 constructor の署名を維持し、起動配線だけが mode を固定する。
        // この 7 引数の署名は変えない: 既存の test（VFX の Play 系）が引数の数で reflection してこの constructor を探し、
        // アプリの SceneDirector の欄を写した複製を作る。loader は下の constructor で受ける。
        internal SceneDirector(
            ISceneFactory sceneFactory,
            UICommon uiCommon,
            SceneResourceMap sceneResourceMap,
            ILoadingDisplay loadingDisplay,
            IAssetManagement assetManagement,
            string sceneVariant,
            bool useContentDirectory)
            : this(sceneFactory, uiCommon, sceneResourceMap, loadingDisplay, assetManagement, sceneVariant, useContentDirectory, null, "")
        {
        }

        // 起動配線が要求時解決の loader を固定する。
        // loader は content directory から読む時だけ意味を持つので、loader と useContentDirectory: false の組は拒む
        // （黙って Addressables の経路で読み、記録の無い Scene を作らないため）。
        internal SceneDirector(
            ISceneFactory sceneFactory,
            UICommon uiCommon,
            SceneResourceMap sceneResourceMap,
            ILoadingDisplay loadingDisplay,
            IAssetManagement assetManagement,
            string sceneVariant,
            bool useContentDirectory,
            ContentRequestLoader? contentLoader,
            string contentFallbackRepresentation)
        {
            if (contentLoader != null && !useContentDirectory)
                throw new ArgumentException("A content request loader needs the content directory mode.", nameof(contentLoader));

            if (sceneFactory == null) throw new ArgumentNullException(nameof(sceneFactory));
            _uiCommon = uiCommon ?? throw new ArgumentNullException(nameof(uiCommon));
            _sceneResourceMap = sceneResourceMap ?? throw new ArgumentNullException(nameof(sceneResourceMap));
            if (loadingDisplay == null) throw new ArgumentNullException(nameof(loadingDisplay));
            _assetManagement = assetManagement ?? throw new ArgumentNullException(nameof(assetManagement));
            _sceneVariant = sceneVariant ?? throw new ArgumentNullException(nameof(sceneVariant));
            _useContentDirectory = useContentDirectory;
            _contentLoader = contentLoader;
            _contentFallbackRepresentation = contentFallbackRepresentation ?? throw new ArgumentNullException(nameof(contentFallbackRepresentation));
            _closedToken = _closedCts.Token;
            _transitions = new SceneTransitions(this, loadingDisplay, sceneResourceMap);
            _projection = new SceneProjection(_sceneEventSubject, _telemetry);
            var stages = new SceneStageRunner(
                sceneFactory,
                new SceneStageRunner.Injection(this, this, this, _transitions, useContentDirectory, sceneVariant),
                uiCommon,
                assetManagement,
                _closedToken,
                PerformUnitySceneLoad,
                PerformUnitySceneUnload);
            _kernelHost = new SceneKernelHost(this, sceneResourceMap, stages, _projection);
        }

        // ─── IDisposable ───

        /// <summary>
        /// Director を閉じ、SceneBase を破棄する。最初の 1 回だけ効く。
        /// Unity の Scene の unload と所有 asset の解放はここでは行わない。
        /// Play Mode 終了時に Addressables.UnloadSceneAsync を誘発すると
        /// Unity 解体済み Scene に対する「Cannot find handle」になるため、
        /// 実リソース解放は直後の <c>AssetManagement.ReleaseAll()</c>（Shutdown 契約）に一元化する。
        /// </summary>
        /// <remarks>
        /// 閉鎖の事実を token の取消より先に固定するので、<see cref="Closed"/> の購読者や Dispose(bool) から同期で再入した Add / Remove も、
        /// 再度の Dispose も閉鎖後として扱う。購読者の例外は記録し、呼び手（Dispose の後に ReleaseAll を呼ぶ起動配線）へは漏らさない。
        /// 走っている hook の戻りは待たない（戻っても、もう何も始まらない）。未決着の要求と撤去は、戻る前に閉鎖で決着する。
        /// </remarks>
        public void Dispose()
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            _kernelHost.Close(CancelClosedToken, () =>
            {
                // 履歴の版を進めてから消す。確定の前の遷移は履歴に触れない（遷移の層の ClearHistory）。
                _transitions.ClearHistory();
                _sceneEventSubject.Dispose();
            });
        }

        private void CancelClosedToken()
        {
            try
            {
                _closedCts.Cancel();
            }
            catch (AggregateException notificationFailure)
            {
                foreach (var inner in notificationFailure.InnerExceptions)
                {
                    Debug.LogException(inner);
                }
            }
            catch (Exception notificationFailure)
            {
                Debug.LogException(notificationFailure);
            }
        }

        // ─── ISceneQuery 実装 ───

        /// <inheritdoc/>
        public SceneBase? GetLoadedScene(string identity)
            => _projection.FindScope(identity) is { Scene: { } scene } && !IsUnloadedOrCanceled(scene.Lifecycle) ? scene : null;

        /// <inheritdoc/>
        public bool IsSceneLoaded(string identity) => GetLoadedScene(identity) != null;

        /// <inheritdoc/>
        public bool IsSceneStable(string identity)
            => _projection.FindScope(identity) is { Lifecycle: { State: SceneState.Stable } };

        private static bool IsUnloadedOrCanceled(SceneLifecycleManager lifecycle)
            => lifecycle.IsUnloadStarted || lifecycle.IsLoadCanceled;

        /// <summary>
        /// 今 SceneDirector が持つその Scene を、要求時解決の loader で読んだ時の記録（どの directory のどの revision・表現から
        /// 読んだか）。loader を通らずに用意した Scene（Addressables、既に SceneManager にあった Scene、payload の無い論理 node）、
        /// 持っていない id、null、unload の後は null を返し、例外にしない。
        /// </summary>
        public ContentLoadRecord? GetContentLoadRecord(string sceneIdentity)
            => sceneIdentity == null ? null : _projection.FindScope(sceneIdentity)?.ContentRecord;

        // ─── ISceneVolumeQuery 実装 ───

        /// <inheritdoc/>
        public bool TryGetSceneVolume(string identity, out Bounds volume)
        {
            volume = default;

            var resource = _sceneResourceMap.GetSceneResource(identity);
            // SceneResource は UnityEngine.Object。破棄済みを ?. / ?? で素通しさせない。
            if (resource == null)
            {
                return false;
            }

            if (!resource.StreamByDistance)
            {
                return false;
            }

            var candidate = resource.Volume;
            if (candidate.size == Vector3.zero)
            {
                return false;
            }

            volume = candidate;
            return true;
        }
    }
}
