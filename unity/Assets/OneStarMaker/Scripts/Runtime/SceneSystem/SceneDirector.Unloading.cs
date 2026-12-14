#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Unloading ───
    // UnloadScene, RemoveScene, 3-Phase (PhasePreUnload / PhaseUnityUnload / PhaseAfterUnloadAndDispose),
    // CollectLoadedDescendants, CleanupCanceledScene, PerformUnitySceneUnload

    public partial class SceneDirector
    {
        /// <summary>
        /// シーンをアンロードする。子シーンも再帰的にアンロードされる。
        /// アンロード処理はキャンセル不可。開始したら必ず最終状態まで到達する。
        /// ロード中のシーンに対しては、キャンセル窓内ならキャンセル、窓外なら Stable 到達を待ってからアンロードする。
        /// </summary>
        /// <param name="sceneIdentify">シーンの一意識別子。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        /// <param name="telemetryLevel">UnloadScene スパンのテレメトリ出力レベル。</param>
        public UniTask UnloadScene(
            string sceneIdentify,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            IReadOnlyDictionary<string, string>? telemetryTags = null,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
            => UnloadSceneRequest(sceneIdentify, loadingDisplay, telemetryLevel, expected: null, target: null);

        /// <summary>
        /// 通常の UnloadScene と追跡付きの BeginUnload、Add 由来の遷移計画が共有する本体。
        /// 最初の照合で相手の組を固定する（expected を渡す呼び手はその組に限る）。表示の待ちから戻ったら現在の組と比べ、
        /// 同じ組だけを撤去する。別の要求で既に消えていれば撤去せず、同じ名前の次の個体やその先発には触れない。
        /// target は固定した組の寿命（無ければ null）で必ず完了させる。
        /// </summary>
        private async UniTask UnloadSceneRequest(
            string sceneIdentify,
            LoadingDisplayType loadingDisplay,
            TelemetryLevel telemetryLevel,
            ScenePair? expected,
            UniTaskCompletionSource<ISceneLifetime?>? target)
        {
            try
            {
                // SS-0 spike（P5）: 最初の照合と同じ組を固定し、その Ended まで戻らない。
                ScenePair? spikeFixed = null;
                if (SpikeTreeClose && !_closed && _currentScenes.TryGetValue(sceneIdentify, out var candidate)
                    && (expected == null || ReferenceEquals(candidate, expected)))
                {
                    spikeFixed = candidate;
                }

                await UnloadSceneCore(sceneIdentify, loadingDisplay, telemetryLevel, expected, target);
                if (spikeFixed != null)
                {
                    await SpikeAwaitEnded(spikeFixed);
                }
            }
            finally
            {
                target?.TrySetResult(null);
            }
        }

        private async UniTask UnloadSceneCore(
            string sceneIdentify,
            LoadingDisplayType loadingDisplay,
            TelemetryLevel telemetryLevel,
            ScenePair? expected,
            UniTaskCompletionSource<ISceneLifetime?>? target)
        {
            ThrowIfClosed();

            var requestStart = DateTime.UtcNow.Ticks;
            var requestTimer = System.Diagnostics.Stopwatch.StartNew();
            void WriteOutcome(SceneUnloadOutcome outcome, bool success, TelemetryLevel level) =>
                SceneTelemetry.Write(Foundation.Core.TelemetryStartType.SceneUnload, sceneIdentify, outcome.ToString(),
                    requestTimer.Elapsed.TotalMilliseconds, requestStart, DateTime.UtcNow.Ticks, success, level);

            if (!_currentScenes.TryGetValue(sceneIdentify, out var pair)
                || (expected != null && !ReferenceEquals(pair, expected)))
            {
                WriteOutcome(SceneUnloadOutcome.NotManaged, true, TelemetryLevel.Verbose);
                return;
            }

            // 最初の照合で対象を固定する（以後の分岐・表示の待ちに関係なく、この要求の相手はこの組）。
            target?.TrySetResult(pair.Lifetime);

            // 既にアンロード開始済み or ペンディング登録済みならスキップ
            if (pair.SceneBase.Lifecycle.IsUnloadStarted || pair.PendingUnload)
            {
                WriteOutcome(pair.SceneBase.Lifecycle.IsUnloadStarted ? SceneUnloadOutcome.AlreadyUnloading : SceneUnloadOutcome.AlreadyDeferred, true, TelemetryLevel.Verbose);
                return;
            }

            // ロード中のシーン: キャンセル窓内ならキャンセル、窓外なら Stable 到達後に pending を消費する。
            // 通常例外で Add が失敗した場合は RecoverFailedLoadAsync が辞書と pending を消す。
            if (pair.SceneBase.Lifecycle.IsInLoadingPhase)
            {
                if (pair.LoadCts != null)
                {
                    try { pair.LoadCts.Cancel(); }
                    catch { WriteOutcome(SceneUnloadOutcome.Failed, false, telemetryLevel); throw; }
                    WriteOutcome(SceneUnloadOutcome.CancelRequested, true, telemetryLevel);
                    return;
                }

                pair.PendingUnload = true;
                WriteOutcome(SceneUnloadOutcome.Deferred, true, telemetryLevel);
                return;
            }

            var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneUnload, null);
            var success = false;
            var joined = false;
            var removeReturned = false;
            var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();

            try
            {
                var showedLoading = loadingDisplay != LoadingDisplayType.None;
                if (showedLoading)
                {
                    await _loadingDisplay.Show(loadingDisplay, CancellationToken.None);
                    if (_closed)
                    {
                        await _loadingDisplay.Hide(CancellationToken.None);
                        ThrowIfClosed();
                    }
                }

                // 表示から戻った時点で固定した組と比べる。消えていれば別の要求が撤去を済ませたので、ここでは撤去しない。
                if (IsCurrent(pair))
                {
                    joined = pair.Claim != null;
                    await RemoveScene(pair);
                }

                removeReturned = true;

                if (showedLoading)
                {
                    await _loadingDisplay.Hide(CancellationToken.None);
                }

                success = true;
            }
            finally
            {
                var memAfter = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
                var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(memBefore, memAfter, AppTelemetry.Thresholds);
                if (tags.HasValue) AppTelemetry.NotifyBottleneck(
                        ZString.Format(
                            "[\u26a0 Scene] UnloadScene memory managed={0:F1}MB native={1:F1}MB {2}",
                            RuntimeTelemetryMetadataFactory.GetManagedDeltaMb(memBefore, memAfter),
                            RuntimeTelemetryMetadataFactory.GetNativeDeltaMb(memBefore, memAfter),
                            sceneIdentify));

                // Contract v3: Unload も SceneLoad と同じ TimingMemory payload 形に揃える。
                var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                    memBefore,
                    memAfter,
                    targetIdentity: sceneIdentify, stage: (joined && (!removeReturned || success) ? SceneUnloadOutcome.Joined : success ? SceneUnloadOutcome.Completed : SceneUnloadOutcome.Failed).ToString());

                AppTelemetry.FinishSpan(span, metadata, success, telemetryLevel, tags, payload);
            }
        }

        // ─── Private: Scene unloading (3-phase) ───
        // sibling 間参照を許容するため、アンロードを3フェーズに分離する。
        //   Phase 1: 全子孫の ViewOut + PreUnload（全 Unity Scene がまだ残っている）
        //   Phase 2: 全子孫の Unity Scene アンロード
        //   Phase 3: 全子孫の AfterUnload + Dispose
        //   最後に自分自身を同じ順序で処理する。
        //
        // 撤去の所有（UnloadClaim）:
        //   先発は自分の組を取り、子孫を列挙して現役の子を選んだ時点で、通知・ViewOut・再帰より先にその子も取る。
        //   別の先発が取った枝は処理を重ねず、その先発に任せる。同じ組への後発の Unload はその組の完了源に合流し、
        //   組を辞書から外した時に一度だけ返る（親の残りのフックを待たない）。
        //   失敗時は同じ相で始めた処理が全部決着するまで所有を保ち、その後この先発が取った記録だけを外して合流者を失敗で起こす。

        /// <summary>
        /// 通常のシーンアンロード。子シーンも再帰的にアンロードする。
        /// sibling 間参照を保証するため、3フェーズで処理する。
        /// </summary>
        private async UniTask RemoveScene(ScenePair pair)
        {
            ThrowIfClosed();
            if (pair.Claim != null)
            {
                // Add / PreLoad / UnityLoad の合流と同じ。先発の失敗は後発にも伝搬する。
                await pair.Claim.Completion.Task;
                return;
            }

            if (!IsCurrent(pair))
            {
                return;
            }

            var owned = new List<UnloadClaim>(4);
            var claim = TakeClaim(pair, null);
            owned.Add(claim);
            try
            {
                await RemoveSceneCore(pair, claim, owned);
            }
            catch (Exception ex)
            {
                ReleaseClaims(owned, ex);
                throw;
            }

            // 正常に戻った時、各組の所有は辞書から外す時に完了済み。外さずに戻った組（既に撤去中など）もここで解く。
            ReleaseClaims(owned, null);
        }

        /// <summary>
        /// 名前で撤去する入口（失敗回収の再開など、組を持たない呼び手用）。今その名前にある組を相手にする。
        /// </summary>
        private UniTask RemoveScene(string sceneIdentify)
            => _currentScenes.TryGetValue(sceneIdentify, out var pair) ? RemoveScene(pair) : UniTask.CompletedTask;

        private UnloadClaim TakeClaim(ScenePair pair, UnloadClaim? leader)
        {
            var claim = new UnloadClaim(pair, leader);
            pair.Claim = claim;
            _inFlightUnloads[pair.Identity] = claim;
            return claim;
        }

        /// <summary>記録が今もこの所有を指す時だけ外す。交代後の組や別の先発の記録は外さない。</summary>
        private void DetachClaim(UnloadClaim claim)
        {
            if (ReferenceEquals(claim.Pair.Claim, claim))
            {
                claim.Pair.Claim = null;
            }

            if (_inFlightUnloads.TryGetValue(claim.Pair.Identity, out var current) && ReferenceEquals(current, claim))
            {
                _inFlightUnloads.Remove(claim.Pair.Identity);
            }
        }

        /// <summary>
        /// この先発が取った所有のうち、まだ完了していない物を外して完了させる。
        /// 辞書キーを外してから完了させるので、合流者が再開して同じ組を見ても二重に処理しない。
        /// 状態は巻き戻さない。撤去へ進んだ組は失敗回収（再開）に従い、未進行の組は Add の通過待ちが再評価する。
        /// </summary>
        private void ReleaseClaims(List<UnloadClaim> owned, Exception? error)
        {
            for (var i = 0; i < owned.Count; i++)
            {
                var claim = owned[i];
                if (claim.Completion.Task.Status != UniTaskStatus.Pending)
                {
                    continue;
                }

                DetachClaim(claim);
                if (error != null)
                {
                    claim.Completion.TrySetException(error);
                    ObserveInFlightException(claim.Completion.Task);
                }
                else
                {
                    claim.Completion.TrySetResult();
                }
            }
        }

        /// <summary>
        /// 通常のシーンアンロード。子シーンも再帰的にアンロードする。
        /// sibling 間参照を保証するため、3フェーズで処理する。
        /// </summary>
        private async UniTask RemoveSceneCore(ScenePair pair, UnloadClaim leader, List<UnloadClaim> owned)
        {
            var sceneIdentify = pair.Identity;
            var sceneBase = pair.SceneBase;

            // 既にアンロード開始済みならスキップ
            if (sceneBase.Lifecycle.IsUnloadStarted)
            {
                return;
            }

            // RemoveScene は Stable または Initializing からのみ呼ばれることを保証
            if (!sceneBase.Lifecycle.IsActive)
            {
                throw new InvalidOperationException(
                    $"Cannot unload scene that is not active: {sceneIdentify} (state: {sceneBase.Lifecycle.State})");
            }

            // 実際にロード済みの子孫を収集（葉が先の post-order）。選んだ子はこの先発が取得する。
            if (SpikeTreeClose)
            {
                // SS-0 spike（P4）
                await SpikeDrainSubtree(pair, leader, owned);
            }
            else
            {
                var descendants = new List<ScenePair>();
                CollectLoadedDescendants(pair, descendants, leader, owned);

                await RunPhases(descendants);
            }

            // ── Self: 自分自身のフルライフサイクル ──
            await PhasePreUnload(pair);
            await PhaseUnityUnload(pair);
            await PhaseAfterUnloadAndDispose(pair);
        }

        /// <summary>
        /// 子孫の 3 フェーズ。各相は始めた処理を全部決着させてから最初の例外を投げる
        /// （一人の失敗で兄弟の処理中に所有を手放さない）。
        /// </summary>
        private async UniTask RunPhases(List<ScenePair> pairs)
        {
            if (pairs.Count == 0)
            {
                return;
            }

            var phaseTasks = new UniTask[pairs.Count];

            // ── Phase 1: 全子孫の ViewOut + PreUnload ──
            // この時点で全 Unity Scene がまだ存在するため、sibling 間参照が有効。
            for (var i = 0; i < pairs.Count; i++)
            {
                phaseTasks[i] = PhasePreUnload(pairs[i]);
            }

            await AwaitAllSettled(phaseTasks, pairs.Count);

            // ── Phase 2: 全子孫の Unity Scene アンロード ──
            for (var i = 0; i < pairs.Count; i++)
            {
                phaseTasks[i] = PhaseUnityUnload(pairs[i]);
            }

            await AwaitAllSettled(phaseTasks, pairs.Count);

            // ── Phase 3: 全子孫の AfterUnload + Dispose ──
            for (var i = 0; i < pairs.Count; i++)
            {
                phaseTasks[i] = PhaseAfterUnloadAndDispose(pairs[i]);
            }

            await AwaitAllSettled(phaseTasks, pairs.Count);
        }

        /// <summary>
        /// Phase 1: ViewOut + PreUnload を実行する。
        /// 全 Unity Scene がまだ存在するフェーズで呼ばれる。
        /// </summary>
        private async UniTask PhasePreUnload(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            if (pair.SceneBase.Lifecycle.IsUnloadStarted)
            {
                return;
            }

            ThrowIfClosed();
            var sceneIdentify = pair.Identity;
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.StateChanged, sceneIdentify, SceneState.PreUnloading));
            ThrowIfClosed();

            // UIView の ViewOut（SceneDirector が仲介者として UICommon を呼ぶ）
            await _uiCommon.RemoveUIView(sceneIdentify);
            ThrowIfClosed();

            // Stable → PreUnloading → PreUnloaded
            await pair.SceneBase.ExecutePreUnLoad();
            ThrowIfClosed();
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.StateChanged, sceneIdentify, SceneState.PreUnloaded,
                pair.SceneBase.Lifecycle.LastPhaseElapsedMs));
        }

        /// <summary>
        /// Phase 2: Unity Scene をアンロードする。
        /// PreUnloaded → Unloading → Unloaded。
        /// </summary>
        private async UniTask PhaseUnityUnload(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            TransitionSceneState(pair.Identity, pair.SceneBase, SceneState.Unloading);
            await PerformUnitySceneUnload(pair.Identity, pair.BackendSceneLoaded);
            TransitionSceneState(pair.Identity, pair.SceneBase, SceneState.Unloaded);
        }

        /// <summary>
        /// Phase 3: AfterUnload + 所有アセット Release + Dispose + 辞書除去。
        /// この時点では Phase 2 で Scene 本体は既に Unload 済みなので、
        /// <see cref="IAssetManagement.ReleaseScene"/> は所有アセット解放のみを行う（backend Unload はしない）。
        /// </summary>
        private async UniTask PhaseAfterUnloadAndDispose(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            await pair.SceneBase.ExecuteAfterUnLoad();
            DisposeUnloadedScene(pair);
        }

        /// <summary>
        /// AfterUnloading 到達後の Release / Dispose / 辞書除去。
        /// 再開経路は TransitionTo(AfterUnloading) を既に済ませているので、ここだけを共有する。
        /// 終わりの理由は通知の前に固定し、通知の finally で寿命の待ち手と撤去の合流者へ一度だけ知らせる。
        /// 通知の購読者が同期で同じ名前へ再入しても、旧個体の終わりと次の個体は混ざらない。
        /// </summary>
        private void DisposeUnloadedScene(ScenePair pair)
        {
            // AfterUnload のフックを待つ間に解体されると辞書は空になる。照合より先に閉鎖を確かめ、先発を閉鎖の例外で終える。
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            var sceneIdentify = pair.Identity;

            // Phase 3: Scene 所有の PreLoad アセット等を解放（Scene 本体は Phase 2 済み）
            _assetManagement.ReleaseScene(sceneIdentify);
            pair.SceneBase.Dispose();
            pair.SceneBase.Lifecycle.CloseCurrentPhase();
            _currentScenes.Remove(sceneIdentify);
            pair.PendingUnload = false;
            pair.ParentReclaim = false;
            pair.Lifetime.Fix(SceneLifetimeEnd.Removed);
            var claim = pair.Claim;
            if (claim != null)
            {
                DetachClaim(claim);
            }

            try
            {
                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.Removed, sceneIdentify, SceneState.AfterUnloading,
                    pair.SceneBase.Lifecycle.LastPhaseElapsedMs));
            }
            finally
            {
                pair.Lifetime.Publish();
                claim?.Completion.TrySetResult();
            }
        }

        /// <summary>
        /// 指定シーンの実際にロード済みの子孫を post-order（葉が先）で収集する。
        /// SceneResource.Children の定義上の全子ではなく、_currentScenes に存在するもののみ。
        /// 現役の子を選んだ時点で、再帰・通知より先にその子の撤去の所有を leader の名で取る。
        /// </summary>
        private void CollectLoadedDescendants(ScenePair pair, List<ScenePair> result, UnloadClaim leader, List<UnloadClaim> owned)
        {
            foreach (var child in pair.SceneBase.SceneResource.Children)
            {
                if (!_currentScenes.TryGetValue(child.Identity, out var childPair))
                {
                    continue;
                }

                var lifecycle = childPair.SceneBase.Lifecycle;
                if (lifecycle.IsActive)
                {
                    // 別の先発が取得済みの枝は重ねて処理しない。その先発と終了観測に任せる。
                    if (childPair.Claim != null)
                    {
                        continue;
                    }

                    owned.Add(TakeClaim(childPair, leader));
                    CollectLoadedDescendants(childPair, result, leader, owned);
                    result.Add(childPair);
                    continue;
                }

                // まだロード中（登録直後の None を含む）の子は、親の撤去に合わせて回収を予約してから取り消す。
                // 予約を先に置くのは、PreLoaded の通知の後のように取消を検査しない経路でも、
                // Stable 到達時に保留と同じ出口で一度だけ撤去するため。取消が効けばその掃除で組ごと消える。
                if (lifecycle.IsInLoadingPhase || lifecycle.IsNone)
                {
                    childPair.ParentReclaim = true;
                    childPair.PendingUnload = true;
                    childPair.LoadCts?.Cancel();
                }
            }
        }

        /// <summary>
        /// キャンセル時のクリーンアップ。通常の RemoveScene とは分離する。
        /// CancellationToken.None で実行し、クリーンアップ自体がキャンセルされないようにする。
        /// PreLoad で確保したリソースを AfterUnload フックで解放するため、
        /// LoadCanceled → AfterUnloading の遷移を経由する。
        /// </summary>
        private async UniTask CleanupCanceledScene(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            var sceneIdentify = pair.Identity;
            var activeDescendants = new List<ScenePair>();
            var inactiveChildren = new List<ScenePair>();
            var owned = new List<UnloadClaim>();

            // 子シーンを分類する。
            // 既に active へ到達した subtree は sibling-safe な 3-phase でまとめて落とし、
            // まだ active でない subtree だけを cancel cleanup で再帰処理する。
            foreach (var child in pair.SceneBase.SceneResource.Children)
            {
                if (!_currentScenes.TryGetValue(child.Identity, out var childPair))
                {
                    continue;
                }

                if (childPair.SceneBase.Lifecycle.IsActive)
                {
                    if (childPair.Claim != null)
                    {
                        continue;
                    }

                    var childClaim = TakeClaim(childPair, null);
                    owned.Add(childClaim);
                    CollectLoadedDescendants(childPair, activeDescendants, childClaim, owned);
                    activeDescendants.Add(childPair);
                    continue;
                }

                inactiveChildren.Add(childPair);
            }

            if (activeDescendants.Count > 0)
            {
                try
                {
                    await RunPhases(activeDescendants);
                }
                catch (Exception ex)
                {
                    ReleaseClaims(owned, ex);
                    throw;
                }
            }

            ReleaseClaims(owned, null);

            for (var i = 0; i < inactiveChildren.Count; i++)
            {
                await CleanupCanceledScene(inactiveChildren[i]);
            }

            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            // LoadCanceled に遷移（まだ遷移していなければ）
            if (!pair.SceneBase.Lifecycle.IsLoadCanceled)
            {
                TransitionSceneState(sceneIdentify, pair.SceneBase, SceneState.LoadCanceled);
            }

            // Unity Scene のアンロード（キャンセル窓内のため通常は Handle が null で no-op）
            await PerformUnitySceneUnload(sceneIdentify, pair.BackendSceneLoaded);
            ThrowIfClosed();

            // PreLoad で確保したリソースを解放する（LoadCanceled → AfterUnloading）
            await pair.SceneBase.ExecuteAfterUnLoad();
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            _assetManagement.ReleaseScene(sceneIdentify);

            pair.SceneBase.Dispose();
            pair.SceneBase.Lifecycle.CloseCurrentPhase();
            _currentScenes.Remove(sceneIdentify);
            pair.PendingUnload = false;
            pair.ParentReclaim = false;
            pair.Lifetime.Fix(SceneLifetimeEnd.CancelCleanedUp);
            try
            {
                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.CancelCleanedUp, sceneIdentify, SceneState.LoadCanceled,
                    pair.SceneBase.Lifecycle.LastPhaseElapsedMs));
            }
            finally
            {
                pair.Lifetime.Publish();
            }
        }

        // ─── Protected: Unity Scene Unload（テスト時にオーバーライド可能） ───

        /// <summary>
        /// Unity Scene をアンロードする。
        /// テスト時にオーバーライドして Addressables / SceneManager 依存を排除する。
        ///
        /// <para>AssetManagement 経由でロードしたシーン（backendSceneLoaded=true）は
        /// AssetManagement.UnloadSceneAsync を呼ぶ（Phase 2）。
        /// Editor 既存シーン等（false）は SceneManager.UnloadSceneAsync にフォールバックする。
        /// Payload 空の論理ノードは Unity Scene 実体を持たないため、UnloadSceneAsync を呼ばない。</para>
        /// </summary>
        /// <param name="sceneIdentify">対象シーンの Identity。</param>
        /// <param name="backendSceneLoaded">PerformUnitySceneLoad の戻り値。backend 経由でロード済みなら true。</param>
        protected virtual async UniTask PerformUnitySceneUnload(
            string sceneIdentify, bool backendSceneLoaded)
        {
            if (backendSceneLoaded)
            {
                // Phase 2: Unity Scene アンロードのみ。所有アセット Release は Phase 3
                await _assetManagement.UnloadSceneAsync(sceneIdentify);
                return;
            }

            // 空 Payload の論理ノード（InGameScene / InGameSession 等）は
            // PerformUnitySceneLoad が BackendSceneLoaded=false・RootObjects 空で返す。
            // 実体の無い名前で UnloadSceneAsync すると "Scene to unload is invalid" になるためスキップする。
            var unityScene = SceneManager.GetSceneByName(sceneIdentify);
            if (!unityScene.IsValid() || !unityScene.isLoaded)
            {
                return;
            }

            var asyncOp = SceneManager.UnloadSceneAsync(sceneIdentify);
            if (asyncOp != null)
            {
                await asyncOp;
            }
        }
    }
}
