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
        public UniTask AddScene(
            string sceneIdentify,
            Func<UniTask>? afterOnLoadedTask,
            CancellationToken ct,
            SceneContext? context = null,
            IProgress<SceneLoadProgress>? progress = null,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            IReadOnlyDictionary<string, string>? telemetryTags = null,
            int priority = 100,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
            => AddSceneRequest(
                sceneIdentify,
                afterOnLoadedTask,
                ct,
                context,
                progress,
                loadingDisplay,
                telemetryTags,
                priority,
                telemetryLevel,
                target: null);

        /// <summary>
        /// 通常の AddScene と追跡付きの BeginAdd が共有する本体。
        /// 同じ名前の先発に合流できるのは、先発がまだ個体を選んでいないか、選んだ組が今も現役で撤去・取消へ進んでいない時だけ。
        /// それ以外は新しい先発になり、旧個体の通過を待つ（さらに後発の Add はこの新しい先発に合流する）。
        /// target は要求を返す段階で、この要求が作用した組の寿命（未成立なら null）で必ず完了させる。
        /// </summary>
        private async UniTask AddSceneRequest(
            string sceneIdentify,
            Func<UniTask>? afterOnLoadedTask,
            CancellationToken ct,
            SceneContext? context,
            IProgress<SceneLoadProgress>? progress,
            LoadingDisplayType loadingDisplay,
            IReadOnlyDictionary<string, string>? telemetryTags,
            int priority,
            TelemetryLevel telemetryLevel,
            UniTaskCompletionSource<ISceneLifetime?>? target,
            ScenePair? boundParent = null)
        {
            AddFlight? flight = null;
            try
            {
                ThrowIfClosed();

                if (_inFlightAddScenes.TryGetValue(sceneIdentify, out var inFlight) && CanJoinAdd(inFlight))
                {
                    // SS-0 spike（P6）: 親を指す Add は、同じ親に結んだ先発にだけ合流する。
                    if (boundParent != null && !inFlight.SpikeChain.Contains(boundParent) && !ReferenceEquals(inFlight.AdmittedParent, boundParent))
                    {
                        throw new InvalidOperationException($"spike: '{sceneIdentify}' is in flight under another generation.");
                    }

                    flight = inFlight;
                    var startTicks = DateTime.UtcNow.Ticks;
                    var timer = System.Diagnostics.Stopwatch.StartNew();
                    var joinedSuccess = false;
                    try
                    {
                        joinedSuccess = await inFlight.Completion.Task;
                    }
                    finally
                    {
                        SceneTelemetry.Write(Foundation.Core.TelemetryStartType.SceneLoad, sceneIdentify, SceneLoadOutcome.Joined.ToString(),
                            timer.Elapsed.TotalMilliseconds, startTicks, DateTime.UtcNow.Ticks, joinedSuccess, telemetryLevel);
                    }

                    return;
                }

                flight = new AddFlight(sceneIdentify, boundParent ?? FindAdmittingParent(sceneIdentify));
                flight.SpikeBound = boundParent != null;
                _inFlightAddScenes[sceneIdentify] = flight;
                SpikeRegisterFlight(flight);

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
                        telemetryLevel,
                        flight);
                    flight.Completion.TrySetResult(completed);
                }
                catch (Exception ex)
                {
                    flight.Completion.TrySetException(ex);
                    ObserveInFlightAddException(flight.Completion.Task).Forget();
                    throw;
                }
                finally
                {
                    // 同じ名前の後発が新しい先発として置き換えていれば、それは外さない。
                    if (_inFlightAddScenes.TryGetValue(sceneIdentify, out var current) && ReferenceEquals(current, flight))
                    {
                        _inFlightAddScenes.Remove(sceneIdentify);
                    }

                    SpikeUnregisterFlight(flight);
                }
            }
            finally
            {
                target?.TrySetResult(flight?.Selected?.Lifetime);
            }
        }

        /// <summary>
        /// 同じ名前の進行中の Add に合流してよいか。選んだ組が撤去・取消へ進んだ後に合流すると、
        /// 後発が旧個体を対象として受け取り、新しい個体を作らない。
        /// </summary>
        private bool CanJoinAdd(AddFlight inFlight)
        {
            var selected = inFlight.Selected;
            if (selected == null)
            {
                return true;
            }

            return IsCurrent(selected) && !IsLeaving(selected);
        }

        /// <summary>
        /// OnDemand 子の Add を受理した時に稼働している直接の親の組。親がいなければ null で、従来どおり祖先を自動ロードする。
        /// 受理後に親が撤去・交代したら、この Add は親を作り直さずに取り消す（親の回収から漏れた子が旧枝を復活させない）。
        /// </summary>
        private ScenePair? FindAdmittingParent(string sceneIdentify)
        {
            var resource = _sceneResourceMap.GetSceneResource(sceneIdentify);
            // SceneResource は UnityEngine.Object。破棄済みを ?. で素通しさせない。
            if (resource == null || resource.LoadType != LoadType.OnDemand)
            {
                return null;
            }

            var parent = resource.Parent;
            if (parent == null)
            {
                return null;
            }

            if (_currentScenes.TryGetValue(parent.Identity, out var parentPair)
                && parentPair.SceneBase.Lifecycle.IsActive
                && !IsLeaving(parentPair))
            {
                return parentPair;
            }

            return null;
        }

        /// <summary>受理時の親が今も同じ組で、撤去に進んでいないかを確かめる。満たさなければこの Add を取り消す。</summary>
        private void ThrowIfAdmittingParentLeft(AddFlight flight)
        {
            if (SpikeTreeClose)
            {
                if (SpikeChainLeft(flight))
                {
                    flight.ParentLeft = true;
                    throw new OperationCanceledException($"spike: an ancestor of '{flight.Identity}' started closing before the child was registered.");
                }

                return;
            }

            var parent = flight.AdmittedParent;
            if (parent == null)
            {
                return;
            }

            if (IsCurrent(parent) && !IsLeaving(parent))
            {
                return;
            }

            flight.ParentLeft = true;
            throw new OperationCanceledException($"The parent of '{flight.Identity}' started unloading before the child was registered.");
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
            TelemetryLevel telemetryLevel,
            AddFlight flight)
        {
            // 追加の文字列 tag はここでは組み立てない。
            // Contract v3 では StartType / Payload / TagBits が本命。ヒープ文字列を増やさない。
            var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneLoad, null);
            var success = false;
            var stage = SceneLoadOutcome.Failed;
            var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();

            // 既に利用可能なシーンはスキップ。撤去・取消へ進んだ旧個体は辞書から外れるまで待つ
            // （中途半端な lifecycle を跨ぐより待機した方が整合性を保ちやすい）。
            // 撤去の所有を取った組も旧個体として待つ。通知・ViewOut の間は実状態がまだ Stable のため。
            // 所有が未進行のまま解けたら、同じ組が辞書に残っていても次の周回で再評価する。
            while (true)
            {
                ThrowIfClosed();
                if (!_currentScenes.TryGetValue(sceneIdentify, out var existing))
                {
                    break;
                }

                if (IsLeaving(existing))
                {
                    await UniTask.Yield();
                    continue;
                }

                if (existing.SceneBase.Lifecycle.IsActive)
                {
                    flight.Select(existing);
                    // 既に Stable: 超短 span。memory delta は 0（before=after）でよいが
                    // targetIdentity は必ず載せ、SceneLoad の payload 形を揃える。
                    var (skipMetadata, skipPayload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                        memBefore,
                        memBefore,
                        targetIdentity: sceneIdentify, stage: SceneLoadOutcome.AlreadyActive.ToString());
                    AppTelemetry.FinishSpan(span, skipMetadata, true, TelemetryLevel.Verbose, null, skipPayload);
                    return false;
                }

                break;
            }

            CancellationTokenSource? linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var cancelableCt = linkedCts.Token;

            // キャンセル時に巻き戻す対象だけを追跡する。名前ではなく作った組を持ち、
            // 後始末が同じ名前の次の個体（取消の通知から再入した Add など）に触れないようにする。
            var newlyCreatedScenes = new List<ScenePair>(4);
            var parentList = new List<SceneResource>(4);
            var showedLoading = loadingDisplay != LoadingDisplayType.None;

            if (showedLoading)
            {
                await _loadingDisplay.Show(loadingDisplay, ct);
            }

            try
            {
                ThrowIfClosed();
                ThrowIfAdmittingParentLeft(flight);

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.PreLoadStarted, true, sceneIdentify));

                var targetSceneResource = _sceneResourceMap.GetSceneResource(sceneIdentify)
                    ?? throw new InvalidOperationException($"SceneResource not found: {sceneIdentify}");

                if (targetSceneResource.Parent != null)
                {
                    CollectNecessaryScenes(targetSceneResource.Parent, parentList);
                }

                // 祖先も isLoadChildren: true で LoadType に従い再帰する。
                // PreLoad は NecessaryAlways も IncrementalAlways も await し、OnDemand は触らない（IncrementalAlways の Forget は Unity Scene ロードだけ）。
                // 受理時の親が去った後は祖先を作り直さない。
                for (var index = 0; index < parentList.Count; index++)
                {
                    ThrowIfAdmittingParentLeft(flight);
                    // SS-0 spike（P3）: 閉じ始めた祖先は去るまで待ち、次の世代として作る。
                    await SpikeWaitWhileAncestorLeaving(parentList[index].Identity, flight);
                    await LoadSceneBase(
                        parentList[index].Identity,
                        cancelableCt,
                        isLoadChildren: true,
                        newlyCreatedScenes,
                        linkedCts,
                        flight: null);
                    SpikeBindAncestor(flight, parentList[index].Identity);
                }

                ThrowIfAdmittingParentLeft(flight);
                await LoadSceneBase(
                    sceneIdentify,
                    cancelableCt,
                    isLoadChildren: true,
                    newlyCreatedScenes,
                    linkedCts,
                    flight);

                ThrowIfClosed();
                var targetPair = flight.Selected
                    ?? throw new InvalidOperationException($"AddScene could not select an instance: {sceneIdentify}");

                // 共有 context はターゲットシーンだけに入れる。
                // 親シーンへ流すと既存状態を不用意に汚すため、明示的に対象を絞る。
                if (context != null && IsCurrent(targetPair))
                {
                    targetPair.SceneBase.SetContext(context);
                }

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.PreLoadCompleted, true, sceneIdentify));

                // ★ ポイント・オブ・ノーリターン ★
                // ここを越えたら Unity Scene ロードに入り、外部キャンセルは受けない。
                for (var index = 0; index < newlyCreatedScenes.Count; index++)
                {
                    newlyCreatedScenes[index].LoadCts = null;
                }

                linkedCts.Dispose();
                linkedCts = null;

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.UnitySceneLoading, false, sceneIdentify));

                // 祖先の Unity Scene ロードも isLoadChildScene: true で子へ同じ再帰規則を適用する。
                for (var index = 0; index < parentList.Count; index++)
                {
                    ThrowIfClosed();
                    var parentSceneId = parentList[index].Identity;
                    if (!_currentScenes.TryGetValue(parentSceneId, out var parentPair))
                    {
                        throw new InvalidOperationException($"Parent scene is no longer managed: {parentSceneId}");
                    }

                    await LoadUnityScene(parentPair, CancellationToken.None, isLoadChildScene: true, priority);
                }

                ThrowIfClosed();
                await LoadUnityScene(targetPair, CancellationToken.None, isLoadChildScene: true, priority);

                if (afterOnLoadedTask != null)
                {
                    ThrowIfClosed();
                    await afterOnLoadedTask();
                }

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.Completed, false, sceneIdentify));

                if (showedLoading)
                {
                    await _loadingDisplay.Hide(CancellationToken.None);
                    showedLoading = false;
                }

                ThrowIfClosed();

                // Stable 到達後に保留アンロード（親の回収予約を含む）があれば即実行する。
                // 名前ではなくこの Add が作用した組の保留だけを消費する。
                if (IsCurrent(targetPair) && targetPair.PendingUnload)
                {
                    targetPair.PendingUnload = false;
                    targetPair.ParentReclaim = false;
                    await RemoveScene(targetPair);
                }

                // Stable 到達後に transition plan があれば、ここで一度だけ解釈する。
                // 計画を作る前後で元の組を照合し、交代した個体の計画を実行しない。
                ThrowIfClosed();
                if (IsCurrent(targetPair) && !IsLeaving(targetPair))
                {
                    var plan = targetPair.SceneBase.CreateTransitionPlan();
                    ThrowIfClosed();
                    if (plan != null && IsCurrent(targetPair))
                    {
                        await ExecuteTransitionPlan(targetPair, plan);
                    }
                }

                success = true;
                stage = SceneLoadOutcome.Completed;
            }
            catch (OperationCanceledException) when (!_closed)
            {
                stage = SceneLoadOutcome.Canceled;
                for (var index = 0; index < newlyCreatedScenes.Count; index++)
                {
                    newlyCreatedScenes[index].LoadCts = null;
                }

                linkedCts?.Dispose();
                linkedCts = null;

                // Stable 未達のシーンだけを逆順で掃除する。
                // 子から親へ戻すため reverse order にしている。
                for (var index = newlyCreatedScenes.Count - 1; index >= 0; index--)
                {
                    var created = newlyCreatedScenes[index];
                    // 掃除の await の間に解体されると辞書は空になる。照合より先に閉鎖を確かめ、正常復帰へ落とさない。
                    if (IsCurrentOrThrowIfClosed(created) && !created.SceneBase.Lifecycle.IsActive)
                    {
                        await CleanupCanceledScene(created);
                    }
                }

                // Stable に達した後に取消（OperationCanceledException）で終わった組は上の掃除の対象外になる。
                // そのうち親が回収を予約した組だけは、ここで同じ組に限って撤去する（予約を消費する Add の継続は他に無い）。
                // 予約の無い Stable 個体は従来どおり残す。
                for (var index = newlyCreatedScenes.Count - 1; index >= 0; index--)
                {
                    var created = newlyCreatedScenes[index];
                    if (IsCurrentOrThrowIfClosed(created)
                        && created.ParentReclaim
                        && created.SceneBase.Lifecycle.State == SceneState.Stable)
                    {
                        created.ParentReclaim = false;
                        created.PendingUnload = false;
                        await RemoveSceneOrResume(created);
                    }
                }

                for (var index = 0; index < newlyCreatedScenes.Count; index++)
                {
                    newlyCreatedScenes[index].PendingUnload = false;
                }

                ThrowIfClosed();

                // 呼び手の取消と、受理時の親が去ったことによる取消は呼び手へ伝える。
                // Unload が窓内で取り消したロードは、従来どおり Add を正常復帰させる。
                if (ct.IsCancellationRequested || flight.ParentLeft)
                {
                    throw;
                }
            }
            catch (Exception) when (!_closed)
            {
                await RecoverFailedLoadAsync(newlyCreatedScenes);
                throw;
            }
            finally
            {
                if (showedLoading) await _loadingDisplay.Hide(CancellationToken.None);

                // 非 OCE 例外は RecoverFailedLoadAsync で辞書から除く。
                // ここに来る残件は OCE 経路の CTS 切り離し。
                // 破棄済み CTS を LoadCts に残すと後続の UnloadScene が
                // ObjectDisposedException を投げるため、Dispose 前に必ず切り離す。
                if (linkedCts != null)
                {
                    for (var index = 0; index < newlyCreatedScenes.Count; index++)
                    {
                        var created = newlyCreatedScenes[index];
                        if (ReferenceEquals(created.LoadCts, linkedCts))
                        {
                            created.LoadCts = null;
                        }
                    }
                }

                linkedCts?.Dispose();

                var memAfter = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
                var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(memBefore, memAfter, AppTelemetry.Thresholds);
                if (tags.HasValue) AppTelemetry.NotifyBottleneck(
                        ZString.Format(
                            "[\u26a0 Scene] AddScene memory managed={0:F1}MB native={1:F1}MB {2}",
                            RuntimeTelemetryMetadataFactory.GetManagedDeltaMb(memBefore, memAfter),
                            RuntimeTelemetryMetadataFactory.GetNativeDeltaMb(memBefore, memAfter),
                            sceneIdentify));

                // Contract v3: payload に before/after/delta と targetIdentity を載せる。
                // 旧 flat ManagedMem/NativeMem は after 絶対値を併記（段階移行）。
                var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                    memBefore,
                    memAfter,
                    targetIdentity: sceneIdentify, stage: stage.ToString());

                AppTelemetry.FinishSpan(span, metadata, success, telemetryLevel, tags, payload);
            }
            return success;
        }

        // ─── Private: Scene loading ───

        /// <summary>
        /// SceneBase のインスタンスを生成し、PreLoad を実行する。
        /// キャンセル時のクリーンアップは AddScene のトップレベル catch で一括処理する。
        /// flight はこの Add の対象の名前でだけ渡し、作用した組を記録する（祖先や他の子を対象にしない）。
        /// </summary>
        private async UniTask LoadSceneBase(
            string sceneIdentify,
            CancellationToken ct,
            bool isLoadChildren,
            List<ScenePair> newlyCreatedScenes,
            CancellationTokenSource? loadCts,
            AddFlight? flight)
        {
            // 合流は、作業中の組が今も現役で撤去に進んでいない時だけ。PreLoad 合流では先発が選んだ組を共有する。
            if (_inFlightSceneBaseLoads.TryGetValue(sceneIdentify, out var inFlight)
                && (inFlight.Owner == null || IsCurrentInstance(sceneIdentify, inFlight.Owner)))
            {
                if (flight != null && _currentScenes.TryGetValue(sceneIdentify, out var joinedPair))
                {
                    flight.Select(joinedPair);
                }

                await inFlight.Completion.Task;
                return;
            }

            if (_currentScenes.TryGetValue(sceneIdentify, out var existing)
                && !existing.SceneBase.Lifecycle.IsNone)
            {
                flight?.Select(existing);
                return;
            }

            var completion = new LoadFlight(existing?.SceneBase);
            _inFlightSceneBaseLoads[sceneIdentify] = completion;

            try
            {
                await LoadSceneBaseCore(
                    sceneIdentify,
                    ct,
                    isLoadChildren,
                    newlyCreatedScenes,
                    loadCts,
                    flight,
                    completion);
                completion.Completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.Completion.TrySetException(ex);
                ObserveInFlightException(completion.Completion.Task);
                throw;
            }
            finally
            {
                if (_inFlightSceneBaseLoads.TryGetValue(sceneIdentify, out var current) && ReferenceEquals(current, completion))
                {
                    _inFlightSceneBaseLoads.Remove(sceneIdentify);
                }
            }
        }

        private bool IsCurrentInstance(string sceneIdentify, SceneBase instance)
            => _currentScenes.TryGetValue(sceneIdentify, out var pair)
               && ReferenceEquals(pair.SceneBase, instance)
               && !IsLeaving(pair);

        private async UniTask LoadSceneBaseCore(
            string sceneIdentify,
            CancellationToken ct,
            bool isLoadChildren,
            List<ScenePair> newlyCreatedScenes,
            CancellationTokenSource? loadCts,
            AddFlight? flight,
            LoadFlight loadFlight)
        {
            if (!_currentScenes.ContainsKey(sceneIdentify))
            {
                var sceneResource = _sceneResourceMap.GetSceneResource(sceneIdentify)
                    ?? throw new InvalidOperationException($"SceneResource not found: {sceneIdentify}");

                ThrowIfClosed();
                if (flight != null)
                {
                    ThrowIfAdmittingParentLeft(flight);
                }

                var newInstance = _sceneFactory.CreateSceneClass(sceneResource, this, this)
                    ?? throw new InvalidOperationException($"SceneFactory returned null for: {sceneIdentify}");

                // Factory の中で閉鎖や親の撤去が同期で始まりうる。未登録のまま返る個体は、ここで一度だけ破棄して登録しない。
                if (_closed || (flight != null && IsAdmittingParentGone(flight)) || _currentScenes.ContainsKey(sceneIdentify))
                {
                    newInstance.Dispose();
                    ThrowIfClosed();
                    if (flight != null)
                    {
                        ThrowIfAdmittingParentLeft(flight);
                    }

                    throw new InvalidOperationException($"Scene was registered while its factory was running: {sceneIdentify}");
                }

                newInstance.Lifecycle.PhaseObserver = new SceneTelemetry(sceneIdentify);

                var pair = new ScenePair(sceneIdentify, newInstance)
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
                // 登録はユーザーコードやイベントより前。ここで組を記録すると、以後の通知から再入した要求もこの組を相手にできる。
                _currentScenes.Add(sceneIdentify, pair);
                loadFlight.Owner = newInstance;
                flight?.Select(pair);
                newlyCreatedScenes.Add(pair);
                // OnPreLoadedImpl 以降で Assets.LoadAsync(ref, sceneId) と付随 asset の読み口が使えるよう注入。
                // 読み口は起動時の mode と Variant、自分と祖先の付随 asset の宣言だけ（Map 全体は渡さない）。
                newInstance.BindAssets(_assetManagement,
                    SceneContentBinding.FromResource(sceneResource, _useContentDirectory, _sceneVariant));
                newInstance.BindDirectorClosed(_closedToken);

                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.StateChanged, sceneIdentify, SceneState.PreLoading));
                ThrowIfClosed();
                await newInstance.ExecutePreLoad(ct);
                ThrowIfClosed();
                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.StateChanged, sceneIdentify, SceneState.PreLoaded,
                    newInstance.Lifecycle.LastPhaseElapsedMs));
                ThrowIfClosed();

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
                                loadCts,
                                flight: null);
                        }
                    }
                    await AwaitAllSettled(tasks, taskCount);
                }
            }
            else
            {
                var pair = _currentScenes[sceneIdentify];
                flight?.Select(pair);
                loadFlight.Owner = pair.SceneBase;
                if (pair.SceneBase.Lifecycle.IsNone)
                {
                    await pair.SceneBase.ExecutePreLoad(ct);
                }
            }
        }

        private bool IsAdmittingParentGone(AddFlight flight)
        {
            if (SpikeTreeClose)
            {
                return SpikeChainLeft(flight);
            }

            var parent = flight.AdmittedParent;
            return parent != null && (!IsCurrent(parent) || IsLeaving(parent));
        }

        /// <summary>
        /// Unity Scene を Addressables でロードし、SceneBase を初期化する。
        /// ポイント・オブ・ノーリターン通過後に呼ばれるため、キャンセルは発生しない。
        /// </summary>
        private async UniTask LoadUnityScene(
            ScenePair pair,
            CancellationToken ct,
            bool isLoadChildScene,
            int priority = 100)
        {
            var sceneIdentify = pair.Identity;
            var sceneBase = pair.SceneBase;

            // 既に Stable に到達済みの親シーンはスキップ
            if (sceneBase.Lifecycle.IsActive)
            {
                return;
            }

            // 合流は同じ個体のロードにだけ。別の個体のロードを待つと、交代後の個体の完了を自分の完了と取り違える。
            if (_inFlightUnitySceneLoads.TryGetValue(sceneIdentify, out var inFlight)
                && ReferenceEquals(inFlight.Owner, sceneBase))
            {
                await inFlight.Completion.Task;
                return;
            }

            var completion = new LoadFlight(sceneBase);
            _inFlightUnitySceneLoads[sceneIdentify] = completion;

            try
            {
                await LoadUnitySceneCore(pair, ct, isLoadChildScene, priority);
                completion.Completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.Completion.TrySetException(ex);
                ObserveInFlightException(completion.Completion.Task);
                throw;
            }
            finally
            {
                if (_inFlightUnitySceneLoads.TryGetValue(sceneIdentify, out var current) && ReferenceEquals(current, completion))
                {
                    _inFlightUnitySceneLoads.Remove(sceneIdentify);
                }
            }
        }

        private async UniTask LoadUnitySceneCore(
            ScenePair pair,
            CancellationToken ct,
            bool isLoadChildScene,
            int priority)
        {
            var sceneIdentify = pair.Identity;
            var sceneBase = pair.SceneBase;
            if (sceneBase.Lifecycle.IsActive)
            {
                return;
            }

            // PreLoaded → Loading: Addressable ロード開始
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Loading);

            var (backendSceneLoaded, rootObjects) = await PerformUnitySceneLoad(sceneIdentify, sceneBase.SceneResource, priority);
            ThrowIfClosed();
            // Phase 2/3 で AssetManagement 経由の Unload/Release が必要かどうかを記録
            pair.BackendSceneLoaded = backendSceneLoaded;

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

                    var childPair = _currentScenes[child.Identity];

                    if (child.LoadType == LoadType.NecessaryAlways)
                    {
                        necessaryTasks[taskCount++] =
                            LoadUnityScene(childPair, ct, isLoadChildScene);
                    }
                    else // IncrementalAlways
                    {
                        IncrementalLoadAsync(childPair, ct, isLoadChildScene).Forget();
                    }
                }

                await AwaitAllSettled(necessaryTasks, taskCount);
                ThrowIfClosed();
            }

            // RootObjects を取得して SceneBase を初期化
            sceneBase.Initialize(rootObjects);
            // OnInitialize（利用者コード）の中で同期に解体された時は、次のフックを呼ばない。
            ThrowIfClosed();

            // ロード後処理（OnLoadedImpl を呼ぶ。状態遷移はここでは行わない）
            await sceneBase.ExecuteLoaded(ct);
            ThrowIfClosed();

            // WaitLoadChildScene → Initializing: UIView の ViewIn
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Initializing);
            if (sceneBase.UIView != null)
            {
                await _uiCommon.AddUIView(sceneIdentify, sceneBase.UIView, ct);
            }

            ThrowIfClosed();

            // Initializing 中に UnloadScene が PreUnloading へ進めた場合、
            // ここで Stable へ進むと不正遷移になる。個体が辞書から消えていれば Unload が勝った。
            if (!IsCurrent(pair) || sceneBase.Lifecycle.IsUnloadStarted)
            {
                return;
            }

            // Initializing → Stable
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Stable);
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.Added, sceneIdentify, SceneState.Stable,
                sceneBase.Lifecycle.LastPhaseElapsedMs));

            ThrowIfClosed();
            await sceneBase.ExecuteStabled();
        }

        /// <summary>
        /// IncrementalAlways シーンの非同期ロード。例外を握りつぶしてログに出力する。
        /// </summary>
        private async UniTaskVoid IncrementalLoadAsync(
            ScenePair childPair,
            CancellationToken ct,
            bool isLoadChildScene)
        {
            try
            {
                await LoadUnityScene(childPair, ct, isLoadChildScene);
            }
            catch (OperationCanceledException)
            {
                // キャンセルは無視（親のキャンセル処理で一括クリーンアップされる）
            }
            catch (ObjectDisposedException) when (_closed)
            {
                // Director の解体。後始末は解体が持つ。
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SceneDirector] Incremental load failed: {childPair.Identity}: {ex}");
                await RecoverFailedLoadAsync(new List<ScenePair> { childPair });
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
