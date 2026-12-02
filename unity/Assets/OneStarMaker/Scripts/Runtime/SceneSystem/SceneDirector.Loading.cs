#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Loading ───
    // AddScene, LoadSceneBase, LoadUnityScene, IncrementalLoadAsync, PerformUnitySceneLoad

    public partial class SceneDirector
    {
        /// <summary>
        /// シーンを追加する。必要に応じて親シーンも再帰的にロードする。
        /// キャンセルは SceneBase PreLoad フェーズのみ有効（キャンセル窓）。
        /// Unity Scene ロード開始以降はキャンセル不可（ポイント・オブ・ノーリターン）。
        /// </summary>
        /// <param name="sceneIdentify">シーンの一意識別子。</param>
        /// <param name="afterOnLoadedTask">ロード後に追加実行するタスク。</param>
        /// <param name="ct">キャンセルトークン（PreLoad フェーズのみ有効）。</param>
        /// <param name="context">遷移先シーンに渡す型付きコンテキスト（Shared Context）。</param>
        /// <param name="progress">進捗通知。IsCancelable で窓の状態を確認可能。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        /// <param name="priority">Unity Scene ロードの優先度。同一 identity で in-flight に合流した後発呼び出しの priority は無視される（I-5 と同じ意味論）。</param>
        /// <param name="telemetryLevel">AddScene スパンのテレメトリ出力レベル。</param>
        public async UniTask AddScene(
            string sceneIdentify,
            Func<UniTask>? afterOnLoadedTask,
            CancellationToken ct,
            SceneContext? context = null,
            IProgress<SceneLoadProgress>? progress = null,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            IReadOnlyDictionary<string, string>? telemetryTags = null,
            int priority = 100,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
        {
            if (_inFlightAddScenes.TryGetValue(sceneIdentify, out var inFlight))
            {
                var startTicks = DateTime.UtcNow.Ticks;
                var timer = System.Diagnostics.Stopwatch.StartNew();
                var joinedSuccess = false;
                try
                {
                    joinedSuccess = await inFlight.Task;
                }
                finally
                {
                    SceneTelemetry.Write(Foundation.Core.TelemetryStartType.SceneLoad, sceneIdentify, SceneLoadOutcome.Joined.ToString(),
                        timer.Elapsed.TotalMilliseconds, startTicks, DateTime.UtcNow.Ticks, joinedSuccess, telemetryLevel);
                }
                return;
            }

            var completion = new UniTaskCompletionSource<bool>();
            _inFlightAddScenes[sceneIdentify] = completion;

            try
            {
                var completed = await AddSceneCore(
                    sceneIdentify,
                    afterOnLoadedTask,
                    ct,
                    context,
                    progress,
                    loadingDisplay,
                    telemetryTags,
                    priority,
                    telemetryLevel);
                completion.TrySetResult(completed);
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
                ObserveInFlightAddException(completion.Task).Forget();
                throw;
            }
            finally
            {
                _inFlightAddScenes.Remove(sceneIdentify);
            }
        }

        private static async UniTaskVoid ObserveInFlightAddException(UniTask<bool> task)
        {
            try { await task; }
            catch { /* 先発と合流者へ伝搬済みの例外を観測する。 */ }
        }

        /// <summary>
        /// in-flight 完了通知に設定した例外を観測済みにする。
        /// 合流者がいない場合、UniTaskCompletionSource に設定した非 OCE 例外は誰にも await されず、
        /// GC 時に ExceptionHolder のファイナライザが UnobservedTaskException として
        /// Debug.LogException を発行し、無関係なテストや実行環境を汚染する。
        /// 先発呼び出し元へは throw で別途伝搬するため、通知側の複製はここで観測して破棄してよい。
        /// </summary>
        private static void ObserveInFlightException(UniTask task)
        {
            static async UniTaskVoid Core(UniTask t)
            {
                try
                {
                    await t;
                }
                catch
                {
                    // 観測のみ。例外は先発呼び出し元と合流者へそれぞれ伝搬済み
                }
            }

            Core(task).Forget();
        }

        private async UniTask<bool> AddSceneCore(
            string sceneIdentify,
            Func<UniTask>? afterOnLoadedTask,
            CancellationToken ct,
            SceneContext? context,
            IProgress<SceneLoadProgress>? progress,
            LoadingDisplayType loadingDisplay,
            IReadOnlyDictionary<string, string>? telemetryTags,
            int priority,
            TelemetryLevel telemetryLevel)
        {
            // 追加の文字列 tag はここでは組み立てない。
            // Contract v3 では StartType / Payload / TagBits が本命。ヒープ文字列を増やさない。
            var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneLoad, null);
            var success = false;
            var stage = SceneLoadOutcome.Failed;
            var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();

            // 既に利用可能なシーンはスキップ。ロード中の同一 identity は
            // public AddScene 側の in-flight 共有で Stable 到達まで合流する。
            if (_currentScenes.TryGetValue(sceneIdentify, out var existing)
                && existing.SceneBase.Lifecycle.IsActive)
            {
                // 既に Stable: 超短 span。memory delta は 0（before=after）でよいが
                // targetIdentity は必ず載せ、SceneLoad の payload 形を揃える。
                var (skipMetadata, skipPayload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                    memBefore,
                    memBefore,
                    targetIdentity: sceneIdentify, stage: SceneLoadOutcome.AlreadyActive.ToString());
                AppTelemetry.FinishSpan(span, skipMetadata, true, TelemetryLevel.Verbose, null, skipPayload);
                return false;
            }

            // アンロード進行中のシーンは、辞書から除去されてから再ロードする。
            // 中途半端な lifecycle を跨ぐより待機した方が整合性を保ちやすい。
            while (_currentScenes.TryGetValue(sceneIdentify, out var unloading)
                && (unloading.SceneBase.Lifecycle.IsUnloadStarted
                    || unloading.SceneBase.Lifecycle.IsLoadCanceled))
            {
                await UniTask.Yield();
            }

            CancellationTokenSource? linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var cancelableCt = linkedCts.Token;

            // キャンセル時に巻き戻す対象だけを追跡する。
            // シーン数は大きくなりにくいため、小さめ capacity で十分。
            var newlyCreatedScenes = new List<string>(4);
            var parentList = new List<SceneResource>(4);
            var showedLoading = loadingDisplay != LoadingDisplayType.None;

            if (showedLoading)
            {
                try { await _loadingDisplay.Show(loadingDisplay, ct); }
                catch (Exception ex)
                {
                    var (showMetadata, showPayload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                        memBefore, RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot(), sceneIdentify,
                        (ex is OperationCanceledException ? SceneLoadOutcome.Canceled : SceneLoadOutcome.Failed).ToString());
                    try { AppTelemetry.FinishSpan(span, showMetadata, false, telemetryLevel, null, showPayload); }
                    catch { /* 既存の Show の例外を置き換えない。 */ }
                    throw;
                }
            }

            try
            {
                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.PreLoadStarted, true, sceneIdentify));

                var targetSceneResource = _sceneResourceMap.GetSceneResource(sceneIdentify)
                    ?? throw new InvalidOperationException($"SceneResource not found: {sceneIdentify}");

                if (targetSceneResource.Parent != null)
                {
                    CollectNecessaryScenes(targetSceneResource.Parent, parentList);
                }

                // 祖先も isLoadChildren: true で LoadType に従い再帰する。
                // NecessaryAlways は await、IncrementalAlways は Forget、OnDemand は触らない。
                for (var index = 0; index < parentList.Count; index++)
                {
                    await LoadSceneBase(
                        parentList[index].Identity,
                        cancelableCt,
                        isLoadChildren: true,
                        newlyCreatedScenes,
                        linkedCts);
                }

                await LoadSceneBase(
                    sceneIdentify,
                    cancelableCt,
                    isLoadChildren: true,
                    newlyCreatedScenes,
                    linkedCts);

                // 共有 context はターゲットシーンだけに入れる。
                // 親シーンへ流すと既存状態を不用意に汚すため、明示的に対象を絞る。
                if (context != null && _currentScenes.TryGetValue(sceneIdentify, out var target))
                {
                    target.SceneBase.SetContext(context);
                }

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.PreLoadCompleted, true, sceneIdentify));

                // ★ ポイント・オブ・ノーリターン ★
                // ここを越えたら Unity Scene ロードに入り、外部キャンセルは受けない。
                for (var index = 0; index < newlyCreatedScenes.Count; index++)
                {
                    var createdSceneId = newlyCreatedScenes[index];
                    if (_currentScenes.TryGetValue(createdSceneId, out var created))
                    {
                        created.LoadCts = null;
                    }
                }

                linkedCts.Dispose();
                linkedCts = null;

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.UnitySceneLoading, false, sceneIdentify));

                // 祖先の Unity Scene ロードも isLoadChildScene: true で子へ同じ再帰規則を適用する。
                for (var index = 0; index < parentList.Count; index++)
                {
                    var parentSceneId = parentList[index].Identity;
                    var parentBase = _currentScenes[parentSceneId].SceneBase;
                    await LoadUnityScene(parentSceneId, parentBase, CancellationToken.None, isLoadChildScene: true, priority);
                }

                await LoadUnityScene(sceneIdentify, _currentScenes[sceneIdentify].SceneBase, CancellationToken.None, isLoadChildScene: true, priority);

                if (afterOnLoadedTask != null)
                {
                    await afterOnLoadedTask();
                }

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.Completed, false, sceneIdentify));

                if (showedLoading)
                {
                    await _loadingDisplay.Hide(CancellationToken.None);
                    showedLoading = false;
                }

                // Stable 到達後に保留アンロードがあれば即実行する。
                if (_pendingUnloads.Remove(sceneIdentify))
                {
                    await RemoveScene(sceneIdentify);
                }

                // Stable 到達後に transition plan があれば、ここで一度だけ解釈する。
                if (_currentScenes.TryGetValue(sceneIdentify, out var stableScene))
                {
                    var plan = stableScene.SceneBase.CreateTransitionPlan();
                    if (plan != null)
                    {
                        await ExecuteTransitionPlan(sceneIdentify, plan);
                    }
                }

                success = true;
                stage = SceneLoadOutcome.Completed;
            }
            catch (OperationCanceledException)
            {
                stage = SceneLoadOutcome.Canceled;
                for (var index = 0; index < newlyCreatedScenes.Count; index++)
                {
                    var createdSceneId = newlyCreatedScenes[index];
                    if (_currentScenes.TryGetValue(createdSceneId, out var created))
                    {
                        created.LoadCts = null;
                    }
                }

                linkedCts?.Dispose();
                linkedCts = null;

                // Stable 未達のシーンだけを逆順で掃除する。
                // 子から親へ戻すため reverse order にしている。
                for (var index = newlyCreatedScenes.Count - 1; index >= 0; index--)
                {
                    var createdSceneId = newlyCreatedScenes[index];
                    if (_currentScenes.TryGetValue(createdSceneId, out var created)
                        && !created.SceneBase.Lifecycle.IsActive)
                    {
                        await CleanupCanceledScene(createdSceneId);
                    }
                }

                for (var index = 0; index < newlyCreatedScenes.Count; index++)
                {
                    _pendingUnloads.Remove(newlyCreatedScenes[index]);
                }

                if (ct.IsCancellationRequested)
                {
                    throw;
                }
            }
            catch (Exception)
            {
                await RecoverFailedLoadAsync(newlyCreatedScenes);
                throw;
            }
            finally
            {
                Exception? finalizationError = null;
                try
                {
                    if (showedLoading) await _loadingDisplay.Hide(CancellationToken.None);
                }
                catch (Exception ex) { finalizationError = ex; stage = SceneLoadOutcome.Failed; success = false; }

                // 非 OCE 例外は RecoverFailedLoadAsync で辞書から除く。
                // ここに来る残件は OCE 経路の CTS 切り離し。
                // 破棄済み CTS を LoadCts に残すと後続の UnloadScene が
                // ObjectDisposedException を投げるため、Dispose 前に必ず切り離す。
                if (linkedCts != null)
                {
                    for (var index = 0; index < newlyCreatedScenes.Count; index++)
                    {
                        if (_currentScenes.TryGetValue(newlyCreatedScenes[index], out var created)
                            && ReferenceEquals(created.LoadCts, linkedCts))
                        {
                            created.LoadCts = null;
                        }
                    }
                }

                linkedCts?.Dispose();

                var memAfter = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
                var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(memBefore, memAfter, AppTelemetry.Thresholds);
                try
                {
                    if (finalizationError == null && tags.HasValue) AppTelemetry.NotifyBottleneck(
                        ZString.Format(
                            "[\u26a0 Scene] AddScene memory managed={0:F1}MB native={1:F1}MB {2}",
                            RuntimeTelemetryMetadataFactory.GetManagedDeltaMb(memBefore, memAfter),
                            RuntimeTelemetryMetadataFactory.GetNativeDeltaMb(memBefore, memAfter),
                            sceneIdentify));
                }
                catch (Exception ex) { finalizationError = ex; stage = SceneLoadOutcome.Failed; success = false; }

                // Contract v3: payload に before/after/delta と targetIdentity を載せる。
                // 旧 flat ManagedMem/NativeMem は after 絶対値を併記（段階移行）。
                var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                    memBefore,
                    memAfter,
                    targetIdentity: sceneIdentify, stage: stage.ToString());

                if (finalizationError != null)
                {
                    try { AppTelemetry.FinishSpan(span, metadata, success, telemetryLevel, tags, payload); }
                    catch { /* 先に発生した後始末の例外を保持する。 */ }
                    ExceptionDispatchInfo.Capture(finalizationError).Throw();
                }
                AppTelemetry.FinishSpan(span, metadata, success, telemetryLevel, tags, payload);
            }
            return success;
        }

        // ─── Private: Scene loading ───

        /// <summary>
        /// SceneBase のインスタンスを生成し、PreLoad を実行する。
        /// キャンセル時のクリーンアップは AddScene のトップレベル catch で一括処理する。
        /// </summary>
        private async UniTask LoadSceneBase(
            string sceneIdentify,
            CancellationToken ct,
            bool isLoadChildren,
            List<string> newlyCreatedScenes,
            CancellationTokenSource? loadCts)
        {
            if (_inFlightSceneBaseLoads.TryGetValue(sceneIdentify, out var inFlight))
            {
                await inFlight.Task;
                return;
            }

            if (_currentScenes.TryGetValue(sceneIdentify, out var existing)
                && !existing.SceneBase.Lifecycle.IsNone)
            {
                return;
            }

            var completion = new UniTaskCompletionSource();
            _inFlightSceneBaseLoads[sceneIdentify] = completion;

            try
            {
                await LoadSceneBaseCore(
                    sceneIdentify,
                    ct,
                    isLoadChildren,
                    newlyCreatedScenes,
                    loadCts);
                completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
                ObserveInFlightException(completion.Task);
                throw;
            }
            finally
            {
                _inFlightSceneBaseLoads.Remove(sceneIdentify);
            }
        }

        private async UniTask LoadSceneBaseCore(
            string sceneIdentify,
            CancellationToken ct,
            bool isLoadChildren,
            List<string> newlyCreatedScenes,
            CancellationTokenSource? loadCts)
        {
            if (!_currentScenes.ContainsKey(sceneIdentify))
            {
                var sceneResource = _sceneResourceMap.GetSceneResource(sceneIdentify)
                    ?? throw new InvalidOperationException($"SceneResource not found: {sceneIdentify}");

                var newInstance = _sceneFactory.CreateSceneClass(sceneResource, this, this)
                    ?? throw new InvalidOperationException($"SceneFactory returned null for: {sceneIdentify}");

                newInstance.Lifecycle.PhaseObserver = new SceneTelemetry(sceneIdentify);

                var pair = new ScenePair(newInstance)
                {
                    LoadCts = loadCts
                };
#if UNITY_EDITOR
                // Editor の Play の複製（snapshot）が宣言する identity は、組を作る時点で「台帳経由で unload する」と印す。
                // PerformUnitySceneLoad に入る前の後始末（AddScene の取消の窓、PreLoad の失敗・取消）も、この印で
                // UnloadSceneAsync(identity) だけを呼び、台帳に無ければ何もしない。名前の unload に落とすと、load 済みのまま
                // lifecycle の外に居る未要求の複製を離してしまう。予約により、この identity の台帳の entry は預かった複製だけである。
                if (_contentLoader != null && _contentLoader.DeclaresAlreadyLoadedScene(sceneIdentify))
                    pair.BackendSceneLoaded = true;
#endif
                _currentScenes.Add(sceneIdentify, pair);
                newlyCreatedScenes.Add(sceneIdentify);
                // OnPreLoadedImpl 以降で Assets.LoadAsync(ref, sceneId) と付随 asset の読み口が使えるよう注入。
                // 読み口は起動時の mode と Variant、自分と祖先の付随 asset の宣言だけ（Map 全体は渡さない）。
                newInstance.BindAssets(_assetManagement,
                    SceneContentBinding.FromResource(sceneResource, _useContentDirectory, _sceneVariant));

                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.StateChanged, sceneIdentify, SceneState.PreLoading));
                await newInstance.ExecutePreLoad(ct);
                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.StateChanged, sceneIdentify, SceneState.PreLoaded,
                    newInstance.Lifecycle.LastPhaseElapsedMs));

                if (isLoadChildren)
                {
                    // Children.Count で確保。OnDemand 分の未使用スロットは default(UniTask)=即完了で無害
                    var tasks = new UniTask[sceneResource.Children.Count];
                    var taskCount = 0;
                    foreach (var child in sceneResource.Children)
                    {
                        if (child.LoadType != LoadType.OnDemand)
                        {
                            tasks[taskCount++] = LoadSceneBase(
                                child.Identity,
                                ct,
                                isLoadChildren,
                                newlyCreatedScenes,
                                loadCts);
                        }
                    }
                    await AwaitAllSettled(tasks, taskCount);
                }
            }
            else
            {
                var sceneBase = _currentScenes[sceneIdentify].SceneBase;
                if (sceneBase.Lifecycle.IsNone)
                {
                    await sceneBase.ExecutePreLoad(ct);
                }
            }
        }

        /// <summary>
        /// Unity Scene を Addressables でロードし、SceneBase を初期化する。
        /// ポイント・オブ・ノーリターン通過後に呼ばれるため、キャンセルは発生しない。
        /// </summary>
        private async UniTask LoadUnityScene(
            string sceneIdentify,
            SceneBase sceneBase,
            CancellationToken ct,
            bool isLoadChildScene,
            int priority = 100)
        {
            // 既に Stable に到達済みの親シーンはスキップ
            if (sceneBase.Lifecycle.IsActive)
            {
                return;
            }

            if (_inFlightUnitySceneLoads.TryGetValue(sceneIdentify, out var inFlight))
            {
                await inFlight.Task;
                return;
            }

            var completion = new UniTaskCompletionSource();
            _inFlightUnitySceneLoads[sceneIdentify] = completion;

            try
            {
                await LoadUnitySceneCore(sceneIdentify, sceneBase, ct, isLoadChildScene, priority);
                completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
                ObserveInFlightException(completion.Task);
                throw;
            }
            finally
            {
                _inFlightUnitySceneLoads.Remove(sceneIdentify);
            }
        }

        private async UniTask LoadUnitySceneCore(
            string sceneIdentify,
            SceneBase sceneBase,
            CancellationToken ct,
            bool isLoadChildScene,
            int priority)
        {
            if (sceneBase.Lifecycle.IsActive)
            {
                return;
            }

            // PreLoaded → Loading: Addressable ロード開始
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Loading);

            var (backendSceneLoaded, rootObjects) = await PerformUnitySceneLoad(sceneIdentify, sceneBase.SceneResource, priority);
            // Phase 2/3 で AssetManagement 経由の Unload/Release が必要かどうかを記録
            _currentScenes[sceneIdentify].BackendSceneLoaded = backendSceneLoaded;

            // Loading → Loaded → WaitLoadChildScene
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Loaded);
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.WaitLoadChildScene);

            // 子シーンのロード
            if (isLoadChildScene && sceneBase.SceneResource.Children.Count > 0)
            {
                // Children.Count で確保。OnDemand/Incremental 分の未使用スロットは default(UniTask)=即完了で無害
                var necessaryTasks = new UniTask[sceneBase.SceneResource.Children.Count];
                var taskCount = 0;

                foreach (var child in sceneBase.SceneResource.Children)
                {
                    if (child.LoadType == LoadType.OnDemand)
                    {
                        continue;
                    }

                    var childBase = _currentScenes[child.Identity].SceneBase;

                    if (child.LoadType == LoadType.NecessaryAlways)
                    {
                        necessaryTasks[taskCount++] =
                            LoadUnityScene(child.Identity, childBase, ct, isLoadChildScene);
                    }
                    else // IncrementalAlways
                    {
                        IncrementalLoadAsync(child.Identity, childBase, ct, isLoadChildScene).Forget();
                    }
                }

                await AwaitAllSettled(necessaryTasks, taskCount);
            }

            // RootObjects を取得して SceneBase を初期化
            sceneBase.Initialize(rootObjects);

            // ロード後処理（OnLoadedImpl を呼ぶ。状態遷移はここでは行わない）
            await sceneBase.ExecuteLoaded(ct);

            // WaitLoadChildScene → Initializing: UIView の ViewIn
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Initializing);
            if (sceneBase.UIView != null)
            {
                await _uiCommon.AddUIView(sceneIdentify, sceneBase.UIView, ct);
            }

            // Initializing 中に UnloadScene が PreUnloading へ進めた場合、
            // ここで Stable へ進むと不正遷移になる。個体が辞書から消えていれば Unload が勝った。
            if (!_currentScenes.TryGetValue(sceneIdentify, out var activePair)
                || !ReferenceEquals(activePair.SceneBase, sceneBase)
                || sceneBase.Lifecycle.IsUnloadStarted)
            {
                return;
            }

            // Initializing → Stable
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Stable);
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.Added, sceneIdentify, SceneState.Stable,
                sceneBase.Lifecycle.LastPhaseElapsedMs));

            await sceneBase.ExecuteStabled();
        }

        /// <summary>
        /// IncrementalAlways シーンの非同期ロード。例外を握りつぶしてログに出力する。
        /// </summary>
        private async UniTaskVoid IncrementalLoadAsync(
            string childIdentify,
            SceneBase childBase,
            CancellationToken ct,
            bool isLoadChildScene)
        {
            try
            {
                await LoadUnityScene(childIdentify, childBase, ct, isLoadChildScene);
            }
            catch (OperationCanceledException)
            {
                // キャンセルは無視（親のキャンセル処理で一括クリーンアップされる）
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SceneDirector] Incremental load failed: {childIdentify}: {ex}");
                await RecoverFailedLoadAsync(new List<string> { childIdentify });
            }
        }

        // ─── Protected: Unity Scene Load（テスト時にオーバーライド可能） ───

        /// <summary>
        /// Unity Scene をロードし、RootGameObjects を返す。
        /// テスト時にオーバーライドして Addressables / SceneManager 依存を排除する。
        ///
        /// <para>戻り値の BackendSceneLoaded:</para>
        /// <list type="bullet">
        ///   <item>true — 本メソッド内で LoadSceneAsync した。Phase 2/3 で AssetManagement 経由の Unload/Release が必要。</item>
        ///   <item>false — Editor 等で既に SceneManager にロード済み。SceneManager.UnloadSceneAsync でアンロード。</item>
        /// </list>
        /// </summary>
        protected virtual async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)>
            PerformUnitySceneLoad(string sceneIdentify, SceneResource sceneResource, int priority)
        {
#if UNITY_EDITOR
            // 複製が宣言する identity は、load 済みの同名の Scene を名前で再利用する前に loader で読む（由来を確かめずに採ると、
            // record が無く、再要求が directory から読まれる）。宣言に無い identity の順は下のまま変えない。
            if (_contentLoader != null && _contentLoader.DeclaresAlreadyLoadedScene(sceneIdentify))
            {
                var declaredDescription = sceneResource.SceneAssetDescription
                    ?? throw new InvalidOperationException($"Scene reference not found: {sceneIdentify}");
                // payload の無い論理 node の判定は今と同じ順で先に置く。組は台帳経由の unload の印のまま返す（台帳に無いので unload は何もしない）。
                if (declaredDescription.Payloads.Count == 0)
                {
                    return (true, Array.Empty<GameObject>());
                }

                return await LoadThroughContentLoaderAsync(
                    sceneIdentify, new SceneLoadOptions(LoadSceneMode.Additive, activateOnLoad: true, priority: priority));
            }

#endif
            var unityScene = SceneManager.GetSceneByName(sceneIdentify);
            if (!unityScene.IsValid() || !unityScene.isLoaded)
            {
                var sceneAssetDescription = sceneResource.SceneAssetDescription;
                if (sceneAssetDescription == null)
                {
                    throw new InvalidOperationException($"Scene reference not found: {sceneIdentify}");
                }

                // Payload を持たない SceneResource は Unity シーン実体を持たない論理ノード
                // （子シーンをまとめる親グループ等）。SceneGraphValidator が空 Payload を Info 扱いで
                // 許容している（R-8）ため、ここでは Addressables ロードを行わず、SceneBase の
                // ライフサイクルだけを進める器として扱う。RootObjects は空を返す。
                if (sceneAssetDescription.Payloads.Count == 0)
                {
                    return (false, Array.Empty<GameObject>());
                }

                // sceneIdentity は呼び出し側（メソッド引数）を正とし、variant には混ぜない。
                var options = new SceneLoadOptions(LoadSceneMode.Additive, activateOnLoad: true, priority: priority);
                if (_contentLoader != null)
                {
                    return await LoadThroughContentLoaderAsync(sceneIdentify, options);
                }

                var sceneHandle = _useContentDirectory
                    ? await _assetManagement.LoadContentSceneAsync(sceneIdentify, _sceneVariant, options, CancellationToken.None)
                    : await _assetManagement.LoadSceneAsync(sceneIdentify, sceneAssetDescription, _sceneVariant, options, CancellationToken.None);
                return (true, sceneHandle.GetRootGameObjects());
            }

            return (false, unityScene.GetRootGameObjects());
        }

        /// <summary>
        /// 要求時解決の loader で Scene を読み、記録をその Scene の組に入れる。loader が拒んだ時（照合の偽、候補なし）は
        /// 例外をそのまま出し、content 入口を直接呼んで読み直さない（別の経路へ逃げない）。後始末は既存の load の失敗と同じ。
        /// </summary>
        private async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)> LoadThroughContentLoaderAsync(
            string sceneIdentify, SceneLoadOptions options)
        {
            // 記録はこの load を始めた組に入れる。await の間に組が外されても（取消・失敗の後始末）、外された組に入るだけで
            // 今の組には付かない。
            _currentScenes.TryGetValue(sceneIdentify, out var pair);

            // 起動時の表現は全 Scene に同じ値で、その表現を持たない Scene がある。directory が代わりに返す表現（Full）を
            // fallback に明示する。起動時の表現が空（指定なし）か fallback と同じ時は付けない（要求の constructor が拒む組になる）。
            var fallback = _sceneVariant.Length != 0
                           && _contentFallbackRepresentation.Length != 0
                           && !string.Equals(_sceneVariant, _contentFallbackRepresentation, StringComparison.Ordinal)
                ? _contentFallbackRepresentation
                : null;
            var request = new ContentRequest(sceneIdentify, ContentKind.Scene, _sceneVariant, fallbackRepresentation: fallback);

            // 取消は今までと同じく Unity の Scene の load に渡さない（遷移の commit の後は取り消さない設計）。
            var outcome = await _contentLoader!.LoadSceneAsync(request, options, CancellationToken.None);
            if (pair != null)
            {
                pair.ContentRecord = outcome.Record;
            }

            return (true, outcome.Handle.GetRootGameObjects());
        }

        /// <summary>
        /// 兄弟 PreLoad / UnityLoad をすべて settle してから、最初の例外だけを投げる。
        /// WhenAll だと一人が失敗した時点で他の兄弟を待たずに抜ける。
        /// </summary>
        private static async UniTask AwaitAllSettled(UniTask[] tasks, int taskCount)
        {
            Exception? first = null;
            for (var i = 0; i < taskCount; i++)
            {
                try
                {
                    await tasks[i];
                }
                catch (Exception ex)
                {
                    first ??= ex;
                }
            }

            if (first != null)
            {
                ExceptionDispatchInfo.Capture(first).Throw();
            }
        }
    }
}
