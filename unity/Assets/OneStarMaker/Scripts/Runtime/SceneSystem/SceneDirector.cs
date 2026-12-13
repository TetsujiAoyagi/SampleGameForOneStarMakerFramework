#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.ContentResolution;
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
    /// partial 構成:
    ///   SceneDirector.cs             … フィールド, ctor, Dispose, ISceneQuery, ISceneVolumeQuery, テストアクセサ, ヘルパー
    ///   SceneDirector.Loading.cs     … AddScene, LoadSceneBase, LoadUnityScene, PerformUnitySceneLoad
    ///   SceneDirector.FailedLoadCleanup.cs … 通常例外で失敗した Add の newlyCreated 回収
    ///   SceneDirector.Unloading.cs   … UnloadScene, RemoveScene, 3-Phase, CleanupCanceledScene, PerformUnitySceneUnload
    ///   SceneDirector.Transitions.cs … SwitchScene, GoBack, ClearHistory, ExecuteTransitionPlan
    ///   SceneDirector.DebugSnapshot.cs … CaptureDebugSnapshot（観測用の写し。状態を変えない）
    ///   SceneDirector.Operations.cs  … ISceneOperations（要求と個体の寿命）、合流と撤去の所有の保持型
    /// </summary>
    public partial class SceneDirector : IDisposable, ISceneQuery, ISceneVolumeQuery, ISceneController
    {
        /// <summary>シーンペア（SceneBase + Addressables ロード状態 + ロード用 CTS）。</summary>
        private class ScenePair
        {
            public SceneBase SceneBase { get; }

            /// <summary>辞書のキーと同じ名前。名前は再利用されるので、個体の照合には参照の同一性を使う。</summary>
            public string Identity { get; }

            /// <summary>この個体の寿命。組と 1 対 1 で、辞書から外す時か Director の解体で一度だけ終える。</summary>
            public SceneLifetime Lifetime { get; }

            /// <summary>
            /// この組の撤去の所有。撤去を進める先発が通知・ViewOut より前に取る。実状態は通知より後に変わるので、
            /// Add の合流・早期復帰・通過待ちはこの記録も見る。辞書から外す時に外して完了させる。
            /// </summary>
            public UnloadClaim? Claim { get; set; }

            /// <summary>
            /// Stable 到達後に撤去する保留。名前ではなく組に持たせ、取消・失敗の後始末が同じ名前の次の個体の保留を消さない。
            /// </summary>
            public bool PendingUnload { get; set; }

            /// <summary>
            /// 親の撤去がロード中の子を見つけて回収を予約した。取消が効けばその掃除で消え、効かなければ
            /// Stable 到達時に保留と同じ出口で一度だけ撤去する。Stable 後のフック例外の時もこの組だけは回収する。
            /// </summary>
            public bool ParentReclaim { get; set; }

            /// <summary>
            /// Scene を AssetManagement の Scene の台帳経由で unload する組なら true（Addressables・Content Directory・Editor の Play の複製から読んだ Scene）。
            /// Phase 2/3 で AssetManagement 経由の Unload/Release に使用する。複製が宣言する identity は組を作る時点で true にする。
            /// Editor 既存シーン等で SceneManager から取得した場合は false。
            /// </summary>
            public bool BackendSceneLoaded { get; set; }

            /// <summary>
            /// AddScene のキャンセル窓内でのみ有効な CTS。
            /// UnloadScene がロード中シーンをキャンセルするために使う。
            /// ポイント・オブ・ノーリターン通過後は null にクリアされる。
            /// </summary>
            public System.Threading.CancellationTokenSource? LoadCts { get; set; }

            /// <summary>
            /// この組の Scene を要求時解決の loader で読んだ時の記録。loader で読んだ分岐でだけ入れ、それ以外（Addressables、
            /// SceneManager にあった Scene の再利用、payload の無い論理 node）では null のまま。
            /// 組と同じ寿命にすることで、失敗・取消・unload の後始末が組を外せば記録も消え、次に同じ名前で再利用された
            /// Scene に古い記録が付かない。消す code を別に持たない。
            /// </summary>
            public ContentLoadRecord? ContentRecord { get; set; }

            public ScenePair(string identity, SceneBase sceneBase)
            {
                Identity = identity;
                SceneBase = sceneBase;
                Lifetime = new SceneLifetime(identity);
            }
        }

        /// <summary>シーン遷移履歴のエントリ。</summary>
        private readonly struct SceneHistoryEntry
        {
            public readonly string FromSceneId;
            public readonly string ToSceneId;

            public SceneHistoryEntry(string fromSceneId, string toSceneId)
            {
                FromSceneId = fromSceneId;
                ToSceneId = toSceneId;
            }
        }

        private readonly Dictionary<string, ScenePair> _currentScenes = new();
        private readonly Dictionary<string, AddFlight> _inFlightAddScenes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, LoadFlight> _inFlightSceneBaseLoads = new(StringComparer.Ordinal);
        private readonly Dictionary<string, LoadFlight> _inFlightUnitySceneLoads = new(StringComparer.Ordinal);
        private readonly Dictionary<string, UnloadClaim> _inFlightUnloads = new(StringComparer.Ordinal);

        // Director の閉鎖。Token は構築時に取っておき、閉鎖後も取消済みとして読めるようにする（CTS は破棄しない）。
        private readonly CancellationTokenSource _closedCts = new();
        private readonly CancellationToken _closedToken;
        private bool _closed;
        private readonly ISceneFactory _sceneFactory;
        private readonly UICommon _uiCommon;
        private readonly SceneResourceMap _sceneResourceMap;
        private readonly ILoadingDisplay _loadingDisplay;
        private readonly string _sceneVariant;
        private readonly bool _useContentDirectory;

        /// <summary>
        /// 要求時解決の loader。起動の配線が検証済みの directory の Play でだけ渡す。null なら content 入口を直接呼ぶ（今までの経路）。
        /// </summary>
        private readonly ContentRequestLoader? _contentLoader;

        /// <summary>loader の要求に明示する fallback の表現。起動時の表現が空でもこの値と同じでもない時だけ要求に付ける。</summary>
        private readonly string _contentFallbackRepresentation;

        /// <summary>
        /// Addressables Load / Release 管理。PerformUnitySceneLoad/Unload および Phase 3 Release に使用。
        /// AbstractApplicationInitializer が生成したインスタンスを共有する。
        /// </summary>
        private readonly IAssetManagement _assetManagement;
        private readonly Subject<SceneEvent> _sceneEventSubject = new();
        private readonly Stack<SceneHistoryEntry> _sceneHistory = new();

        /// <summary>シーン遷移履歴の最大保持数。</summary>
        private const int MaxSceneHistoryCount = 8;

        /// <summary>
        /// シーンライフサイクルイベントの Observable。
        /// デバッグ UI、Analytics、ログ等の観測に使用する。
        /// Dispose 時に自動的に OnCompleted が発行される。
        /// </summary>
        public Observable<SceneEvent> OnSceneEvent => _sceneEventSubject;

        /// <summary>
        /// シーン履歴が存在し、<see cref="GoBack"/> が呼び出し可能かを返す。
        /// </summary>
        public bool CanGoBack => _sceneHistory.Count > 0;

        /// <summary>
        /// SceneDirector を生成する。
        /// </summary>
        /// <param name="sceneFactory">SceneBase ファクトリ。</param>
        /// <param name="uiCommon">共通 UI 管理。</param>
        /// <param name="sceneResourceMap">シーンリソースマップ。</param>
        /// <param name="loadingDisplay">ローディング表示の実装。</param>
        /// <param name="assetManagement">
        /// Addressables Load / Release 管理。
        /// シーンロード・アンロードの 3-Phase と PreLoad アセットの Release に使用する。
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

            _sceneFactory = sceneFactory ?? throw new ArgumentNullException(nameof(sceneFactory));
            _uiCommon = uiCommon ?? throw new ArgumentNullException(nameof(uiCommon));
            _sceneResourceMap = sceneResourceMap ?? throw new ArgumentNullException(nameof(sceneResourceMap));
            _loadingDisplay = loadingDisplay ?? throw new ArgumentNullException(nameof(loadingDisplay));
            _assetManagement = assetManagement ?? throw new ArgumentNullException(nameof(assetManagement));
            _sceneVariant = sceneVariant ?? throw new ArgumentNullException(nameof(sceneVariant));
            _useContentDirectory = useContentDirectory;
            _contentLoader = contentLoader;
            _contentFallbackRepresentation = contentFallbackRepresentation ?? throw new ArgumentNullException(nameof(contentFallbackRepresentation));
            _closedToken = _closedCts.Token;
        }

        // ─── IDisposable ───

        public void Dispose()
        {
            Release();
        }

        // ─── ISceneQuery 実装 ───

        /// <inheritdoc/>
        public SceneBase? GetLoadedScene(string identity)
        {
            if (_currentScenes.TryGetValue(identity, out var pair)
                && !pair.SceneBase.Lifecycle.IsUnloadStarted
                && !pair.SceneBase.Lifecycle.IsLoadCanceled)
            {
                return pair.SceneBase;
            }
            return null;
        }

        /// <inheritdoc/>
        public bool IsSceneLoaded(string identity)
        {
            return _currentScenes.TryGetValue(identity, out var pair)
                   && !pair.SceneBase.Lifecycle.IsUnloadStarted
                   && !pair.SceneBase.Lifecycle.IsLoadCanceled;
        }

        /// <inheritdoc/>
        public bool IsSceneStable(string identity)
        {
            return _currentScenes.TryGetValue(identity, out var pair)
                   && pair.SceneBase.Lifecycle.State == SceneState.Stable
                   && !pair.SceneBase.Lifecycle.IsUnloadStarted;
        }

        /// <summary>
        /// 今 SceneDirector が持つその Scene を、要求時解決の loader で読んだ時の記録（どの directory のどの revision・表現から
        /// 読んだか）。loader を通らずに用意した Scene（Addressables、既に SceneManager にあった Scene、payload の無い論理 node）、
        /// 持っていない id、null、unload の後は null を返し、例外にしない。
        /// </summary>
        public ContentLoadRecord? GetContentLoadRecord(string sceneIdentity)
        {
            if (sceneIdentity == null)
            {
                return null;
            }

            return _currentScenes.TryGetValue(sceneIdentity, out var pair) ? pair.ContentRecord : null;
        }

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

        // ─── Internal: テストアクセサ ───

        /// <summary>テスト用: 指定シーンが管理下にあるか。</summary>
        internal bool ContainsScene(string sceneIdentify) => _currentScenes.ContainsKey(sceneIdentify);

        /// <summary>テスト用: 指定シーンの状態を取得する。</summary>
        internal SceneState GetSceneState(string sceneIdentify)
            => _currentScenes.TryGetValue(sceneIdentify, out var p)
                ? p.SceneBase.Lifecycle.State
                : throw new KeyNotFoundException($"Scene not found: {sceneIdentify}");

        /// <summary>テスト用: ペンディングアンロードが登録されているか。</summary>
        internal bool HasPendingUnload(string sceneIdentify)
            => _currentScenes.TryGetValue(sceneIdentify, out var pair) && pair.PendingUnload;

        /// <summary>テスト用: シーン遷移履歴のエントリ数。</summary>
        internal int SceneHistoryCount => _sceneHistory.Count;

        // ─── Private: Helpers ───

        /// <summary>
        /// 親シーンを再帰的に収集する（ルート方向から順に並ぶ）。
        /// AddSceneCore では収集した各祖先を isLoadChildren / isLoadChildScene: true でロードし、
        /// NecessaryAlways / IncrementalAlways / OnDemand の再帰規則をターゲットと同一に適用する。
        /// </summary>
        private static void CollectNecessaryScenes(SceneResource sceneResource, List<SceneResource> list)
        {
            if (sceneResource.Parent != null)
            {
                CollectNecessaryScenes(sceneResource.Parent, list);
            }
            list.Add(sceneResource);
        }

        /// <summary>
        /// SceneDirector 自身の台帳と SceneBase だけを破棄する（teardown / Dispose 専用）。
        /// AssetManagement の Scene Unload や所有アセット解放はここでは行わない。
        /// Play Mode 終了時に Addressables.UnloadSceneAsync を誘発すると
        /// Unity 解体済み Scene に対する「Cannot find handle」になるため、
        /// 実リソース解放は直後の <c>AssetManagement.ReleaseAll()</c>（Shutdown 契約）に一元化する。
        /// </summary>
        /// <remarks>
        /// 閉鎖は最初の 1 回だけ。判定を通知より先に固定するので、Closed の購読者から同期で再入した Add / Unload も、
        /// 再度の Dispose も閉鎖後として扱う。購読者の例外は記録して他の購読者への通知と解体を続け、
        /// 呼び手（Dispose の後に ReleaseAll を呼ぶ起動配線）へは漏らさない。
        /// 進行中の要求の復帰は待たない。各先発は再開した所で閉鎖を見て ObjectDisposedException で終わる。
        /// </remarks>
        private void Release()
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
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

            var closing = new List<ScenePair>(_currentScenes.Values);
            var claims = new List<UnloadClaim>(_inFlightUnloads.Values);
            foreach (var pair in closing)
            {
                pair.SceneBase.Dispose();
                pair.Lifetime.Fix(SceneLifetimeEnd.DirectorClosed);
                pair.Claim = null;
            }

            _currentScenes.Clear();
            _inFlightUnloads.Clear();
            _sceneHistory.Clear();
            _sceneEventSubject.Dispose();

            // 待ち手へは台帳を空にしてから知らせる。待ち手が同期で再入しても閉鎖後の台帳しか見えない。
            foreach (var pair in closing)
            {
                pair.Lifetime.Publish();
            }

            foreach (var claim in claims)
            {
                if (claim.Completion.TrySetException(new ObjectDisposedException(nameof(SceneDirector))))
                {
                    ObserveInFlightException(claim.Completion.Task);
                }
            }
        }

        /// <summary>
        /// SceneState 遷移と StateChanged 通知を一体化する。
        /// 外部購読者はこのイベントを見て activation 解禁可否を判定するため、
        /// SceneDirector 側で遷移通知漏れを作らないことが重要。
        /// </summary>
        private void TransitionSceneState(string sceneIdentify, SceneBase sceneBase, SceneState newState)
        {
            // 閉鎖後は状態を進めない。再開した継続はここで ObjectDisposedException になり、通知も出さない。
            ThrowIfClosed();
            sceneBase.Lifecycle.TransitionTo(newState);
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.StateChanged,
                sceneIdentify,
                newState,
                sceneBase.Lifecycle.LastPhaseElapsedMs));
            // 通知の購読者が同期で Dispose した場合も、呼び手が次の I/O・フックへ進まないように通知の後でも確かめる。
            ThrowIfClosed();
        }
    }
}
