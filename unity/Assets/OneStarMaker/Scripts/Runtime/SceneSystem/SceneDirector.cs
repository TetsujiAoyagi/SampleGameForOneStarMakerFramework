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
    /// partial 構成:
    ///   SceneDirector.cs             … フィールド, ctor, Dispose, ISceneQuery, ISceneVolumeQuery, テストアクセサ, ヘルパー
    ///   SceneDirector.Loading.cs     … 世代の生成の手順、LoadSceneBase, LoadUnityScene, PerformUnitySceneLoad
    ///   SceneDirector.FailedLoadCleanup.cs … 失敗した群の回収と、取消を決めた群の掃除
    ///   SceneDirector.Unloading.cs   … RemoveScene, 3-Phase, CleanupCanceledScene, PerformUnitySceneUnload
    ///   SceneDirector.DebugSnapshot.cs … CaptureDebugSnapshot（観測用の写し。状態を変えない）
    ///   SceneDirector.Operations.cs  … 閉鎖の口、照合、合流と撤去の所有の保持型
    ///   SceneDirector.Instances.cs   … 世代の台帳（受理・需要・取り下げ・Ready と Ended の公開）、IScenes
    /// </summary>
    public partial class SceneDirector : IDisposable, ISceneQuery, ISceneVolumeQuery
    {
        internal long DirectorObservationId { get; } = AppTelemetry.GenerateId();

        /// <summary>シーンペア（SceneBase + 個体 + Addressables ロード状態）。</summary>
        private class ScenePair
        {
            public SceneBase SceneBase { get; }

            /// <summary>辞書のキーと同じ名前。名前は再利用されるので、個体の照合には参照の同一性を使う。</summary>
            public string Identity { get; }

            /// <summary>
            /// この組の個体（世代）。組と 1 対 1 で、辞書から外す時か Director の解体で一度だけ終える。
            /// 取消の窓（締切）と取消の source は個体の群（<see cref="SceneInstance.Group"/>）が持つ。
            /// </summary>
            public SceneInstance Lifetime { get; }

            /// <summary>
            /// この組の撤去の所有。撤去を進める先発が通知・ViewOut より前に取る。実状態は通知より後に変わるので、
            /// Add の合流・早期復帰・通過待ちはこの記録も見る。辞書から外す時に外して完了させる。
            /// </summary>
            public UnloadClaim? Claim { get; set; }

            /// <summary>
            /// Ready 到達後に撤去する保留（撤去の印）。個体の印と同じ値で、名前ではなく組（個体）に持たせる。
            /// 取消・失敗の後始末が同じ名前の次の個体の保留を消さない。消費するのは個体の Ready（要求の Add ではない）。
            /// </summary>
            public bool PendingUnload
            {
                get => Lifetime.RemovalMarked;
                set => Lifetime.RemovalMarked = value;
            }

            /// <summary>
            /// 親の撤去がロード中の子を見つけて回収を予約した。取消が効けばその掃除で消え、効かなければ
            /// Ready 到達時に保留と同じ出口で一度だけ撤去する（理由は ParentRemoved）。
            /// </summary>
            public bool ParentReclaim { get; set; }

            /// <summary>
            /// Scene を AssetManagement の Scene の台帳経由で unload する組なら true（Addressables・Content Directory・Editor の Play の複製から読んだ Scene）。
            /// Phase 2/3 で AssetManagement 経由の Unload/Release に使用する。複製が宣言する identity は組を作る時点で true にする。
            /// Editor 既存シーン等で SceneManager から取得した場合は false。
            /// </summary>
            public bool BackendSceneLoaded { get; set; }

            /// <summary>
            /// この組の Scene を要求時解決の loader で読んだ時の記録。loader で読んだ分岐でだけ入れ、それ以外（Addressables、
            /// SceneManager にあった Scene の再利用、payload の無い論理 node）では null のまま。
            /// 組と同じ寿命にすることで、失敗・取消・unload の後始末が組を外せば記録も消え、次に同じ名前で再利用された
            /// Scene に古い記録が付かない。消す code を別に持たない。
            /// </summary>
            public ContentLoadRecord? ContentRecord { get; set; }

            /// <summary>この組の取消の掃除の完了。掃除は組ごとに 1 回で、後から来た掃除はこれに合流する。</summary>
            public UniTaskCompletionSource? CleanupCompletion { get; set; }

            public ScenePair(string identity, SceneBase sceneBase, SceneInstance instance)
            {
                Identity = identity;
                SceneBase = sceneBase;
                Lifetime = instance;
                if (instance.Owner is SceneDirector director)
                {
                    var telemetry = new SceneTelemetry(
                        director.TelemetryBuilders, identity, instance.Sequence, director.DirectorObservationId);
                    sceneBase.Lifecycle.PhaseObserver = telemetry;
                    instance.PhaseObserver = telemetry;
                }
            }

            /// <summary>この組が属する群。登録の時に決まる。</summary>
            public SceneGroup Group => Lifetime.Group!;
        }

        private readonly Dictionary<string, ScenePair> _currentScenes = new();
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

        /// <summary>
        /// 遷移の層。Director が作って持ち、寿命は Director と同じ。遷移の状態（履歴・進行の印）と手順はその中に在り、
        /// Director は公開の口だけを呼ぶ（閉鎖の時の履歴の消去と、診断の写し）。
        /// </summary>
        private readonly SceneTransitions _transitions;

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
            if (loadingDisplay == null) throw new ArgumentNullException(nameof(loadingDisplay));
            _assetManagement = assetManagement ?? throw new ArgumentNullException(nameof(assetManagement));
            _sceneVariant = sceneVariant ?? throw new ArgumentNullException(nameof(sceneVariant));
            _useContentDirectory = useContentDirectory;
            _contentLoader = contentLoader;
            _contentFallbackRepresentation = contentFallbackRepresentation ?? throw new ArgumentNullException(nameof(contentFallbackRepresentation));
            _closedToken = _closedCts.Token;
            FinishRemoveTelemetry = FinishRemoveSpan;
            _transitions = new SceneTransitions(this, loadingDisplay, sceneResourceMap);
            // 実験の側の行。切替を読んだ直後、候補の配線を作る前に 1 つだけ書く（飛行の記録で側を確かめる）。
            // Player の log だけに要る。Editor では、余分な log を許さない既存の test を落とすので書かない。
            bool useKernel = KernelWiringSwitch.UseKernel();
            _writesLifetimeSpans = KernelWiringSwitch.WritesLifetimeSpans();
            if (!Application.isEditor)
                Debug.Log("[KernelWiring] side=" + (useKernel ? "candidate" : "current") + " lifetimeSpans=" + (_writesLifetimeSpans ? "on" : "off"));
            _kernelWiring = useKernel ? new KernelWiring(this) : null;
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

        /// <summary>テスト用: Ready の後へ遅らせた撤去が在るか（診断の写しと同じ条件）。</summary>
        internal bool HasPendingUnload(string sceneIdentify)
            => KernelInternalRead(nameof(HasPendingUnload)) && _currentScenes.TryGetValue(sceneIdentify, out var pair) && IsRemovalPending(pair);

        /// <summary>テスト用: 今その名前で辞書にある組の個体。無ければ null。</summary>
        internal ISceneInstance? GetCurrentInstance(string sceneIdentify)
            => _currentScenes.TryGetValue(sceneIdentify, out var pair) ? pair.Lifetime : null;

        /// <summary>K2b の仮配線: 中核に対応する事実の無い読み口が、候補の時に呼ばれた事を記録する（値は変えない）。</summary>
        private bool KernelInternalRead(string name)
        {
            _kernelWiring?.InternalRead(name);
            return true;
        }

        /// <summary>テスト用: シーン遷移履歴のエントリ数。</summary>
        internal int SceneHistoryCount => _transitions.History.Count;

        // ─── Private: Helpers ───

        /// <summary>
        /// 親シーンを再帰的に収集する（ルート方向から順に並ぶ）。
        /// 生成の手順は、収集した各祖先を isLoadChildren / isLoadChildScene: true でロードし、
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
        /// 閉鎖は最初の 1 回だけ。判定を通知より先に固定するので、Closed の購読者から同期で再入した Add / Remove も、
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

            if (_kernelWiring != null)
            {
                ReleaseThroughKernel(_kernelWiring);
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
            // 受理した未終端の全部の世代（名前の最新でなくなった未登録の世代を含む）を閉鎖の対象にする。
            var pending = new List<SceneInstance>();
            foreach (var instance in _live)
            {
                if (!instance.IsRegistered && !instance.IsEnded)
                {
                    pending.Add(instance);
                }
            }

            // 閉じ始めた部分木の drain を打ち切る（待つ撤去の flow は閉鎖を確かめて ObjectDisposedException で終わる）。
            var drains = new List<SubtreeDrain>();
            foreach (var instance in _live)
            {
                CollectDrains(instance, drains);
            }

            foreach (var pair in closing)
            {
                CollectDrains(pair.Lifetime, drains);
                pair.SceneBase.Dispose();
                pair.Lifetime.Fix(SceneEndReason.DirectorClosed);
                pair.Claim = null;
            }

            foreach (var instance in pending)
            {
                instance.Fix(SceneEndReason.DirectorClosed);
            }

            _currentScenes.Clear();
            _inFlightUnloads.Clear();
            // 履歴の版を進めてから消す。確定の前の遷移は履歴に触れない（遷移の層の ClearHistory）。
            _transitions.ClearHistory();
            _sceneEventSubject.Dispose();

            // 待ち手へは台帳を空にしてから知らせる。待ち手が同期で再入しても閉鎖後の台帳しか見えない。
            // Ready に固定済みの要求は Ready のまま、固定していない要求は閉鎖（await は ObjectDisposedException）で決着する。
            foreach (var pair in closing)
            {
                PublishEnd(pair.Lifetime);
            }

            foreach (var instance in pending)
            {
                PublishEnd(instance);
            }

            for (var d = 0; d < drains.Count; d++)
            {
                drains[d].Close();
            }

            // 部分木の結果の確定を待っていた Remove は、閉鎖で決着する（閉鎖が優先）。
            var unsettled = new List<SceneInstance>(_unsettledResults);
            _unsettledResults.Clear();
            foreach (var instance in unsettled)
            {
                CompleteRemovals(instance);
            }

            _quarantined.Clear();
            _phaseHeld.Clear();

            var remaining = new List<SceneRequest>(_requests);
            _requests.Clear();
            _latest.Clear();
            _live.Clear();
            foreach (var request in remaining)
            {
                if (request.Fix(SceneAddOutcome.NotReady(
                        request.InstanceCore, new SceneEnd(SceneEndReason.DirectorClosed, false, null), null)))
                {
                    request.Registration.Dispose();
                    request.Publish();
                }
            }

            foreach (var claim in claims)
            {
                if (claim.Completion.TrySetException(new ObjectDisposedException(nameof(SceneDirector))))
                {
                    ObserveInFlightException(claim.Completion.Task);
                }
            }
        }

        private static void CollectDrains(SceneInstance instance, List<SubtreeDrain> drains)
        {
            if (instance.Drain is { } own && !drains.Contains(own))
            {
                drains.Add(own);
            }

            if (instance.Drains is { } memberOf)
            {
                for (var i = 0; i < memberOf.Count; i++)
                {
                    if (!drains.Contains(memberOf[i]))
                    {
                        drains.Add(memberOf[i]);
                    }
                }
            }
        }

        /// <summary>
        /// SceneState 遷移と StateChanged 通知を一体化する。
        /// Update の活性化の gate はこの通知に依らず、Director の今の事実（HasSceneInTransition）を読む。
        /// ただし VfxSystem は StateChanged(PreUnloading)・StateChanged(LoadCanceled) を受けて Scene 所有の instance を壊すので、
        /// 個体を終える出口は、Unity の Scene の unload の前にこのどちらかの通知を出す必要がある（出さないと VFX が unload の後まで残る）。
        /// </summary>
        private void TransitionSceneState(string sceneIdentify, SceneBase sceneBase, SceneState newState)
        {
            _kernelWiring?.OldPath(nameof(TransitionSceneState));
            // 閉鎖後は状態を進めない。再開した継続はここで ObjectDisposedException になり、通知も出さない。
            ThrowIfClosed();
            sceneBase.Lifecycle.TransitionTo(newState);
            _currentScenes.TryGetValue(sceneIdentify, out var pair);
            if (newState == SceneState.Initializing && pair != null && ReferenceEquals(pair.SceneBase, sceneBase))
            {
                // Active への到達は、閉じている祖先の drain の数を通知（外部の code）より先に減らす。
                NotifyDrainsActive(pair.Lifetime);
            }

            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.StateChanged,
                sceneIdentify,
                newState,
                sceneBase.Lifecycle.LastPhaseElapsedMs,
                pair != null && ReferenceEquals(pair.SceneBase, sceneBase) ? pair.Lifetime : null));
            // 通知の購読者が同期で Dispose した場合も、呼び手が次の I/O・フックへ進まないように通知の後でも確かめる。
            ThrowIfClosed();
        }
    }
}
