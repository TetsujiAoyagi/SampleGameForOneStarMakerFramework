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
    // UnloadScene, RemoveScene（閉じ始め → drain → 3-Phase → 自分）, PhasePreUnload / PhaseUnityUnload / PhaseAfterUnloadAndDispose,
    // CleanupCanceledScene, PerformUnitySceneUnload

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
        /// 通常の UnloadScene と追跡付きの BeginUnload が共有する本体。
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
                await UnloadSceneCore(sceneIdentify, loadingDisplay, telemetryLevel, expected, target);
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
            // 相手の個体の連番（相手が無ければ 0）。照合で相手を固定した後に入る。
            long instanceSequence = 0;
            void WriteOutcome(SceneUnloadOutcome outcome, bool success, TelemetryLevel level) =>
                SceneTelemetry.Write(Foundation.Core.TelemetryStartType.SceneUnload, sceneIdentify, outcome.ToString(),
                    requestTimer.Elapsed.TotalMilliseconds, requestStart, DateTime.UtcNow.Ticks, success, level, instanceSequence);

            ScenePair? pair;
            if (!(_kernelWiring != null ? _kernelWiring.TryGetHolder(sceneIdentify, out pair) : _currentScenes.TryGetValue(sceneIdentify, out pair))
                || (expected != null && !ReferenceEquals(pair, expected)))
            {
                WriteOutcome(SceneUnloadOutcome.NotManaged, true, TelemetryLevel.Verbose);
                return;
            }

            instanceSequence = pair.Lifetime.Sequence;

            // 最初の照合で対象を固定する（以後の分岐・表示の待ちに関係なく、この要求の相手はこの組）。
            target?.TrySetResult(pair.Lifetime);

            if (_kernelWiring != null && _kernelWiring.TryReturnFromUnload(pair, out var kernelOutcome))
            {
                WriteOutcome(kernelOutcome, true, telemetryLevel);
                return;
            }

            // 既にアンロード開始済み or ペンディング登録済み、閉じている祖先の撤去が外す世代、隔離した世代ならスキップ
            // （旧い Unload の「既に撤去中ならスキップ」の戻り方。正常な終わりの報告ではない）。
            // 祖先の撤去が所有を取った世代（cohort）は、下の RemoveScene がその撤去に合流する（SS-1 の AC2 と同じ合流）。
            if (_kernelWiring == null && (pair.SceneBase.Lifecycle.IsUnloadStarted || pair.PendingUnload || pair.Lifetime.RemoveAfterReady
                || (pair.Lifetime.ClosedByAncestor && pair.Claim == null) || pair.Lifetime.IsEnded))
            {
                WriteOutcome(pair.SceneBase.Lifecycle.IsUnloadStarted ? SceneUnloadOutcome.AlreadyUnloading : SceneUnloadOutcome.AlreadyDeferred, true, TelemetryLevel.Verbose);
                return;
            }

            // ロード中のシーン: 群の締切の前ならキャンセル、後なら Ready 到達後に保留を消費する（消費は個体の Ready で行う）。
            // 根でない NecessaryAlways の子は、締切の前でも群を取り消さず、群の Ready の後にその子だけを外す（親の OnLoaded は子が居る前提）。
            // 保留も同期に IsClosing を立てるので、後の同じ名前の Add は次の世代になる。
            // 通常例外で Add が失敗した場合は失敗の回収が辞書と保留を消す。
            // 群の根でない NecessaryAlways の子は、ロードの後（Initializing・Stable）でも群の根が Ready に達するまでは同じ保留にする。
            if (_kernelWiring == null && (pair.SceneBase.Lifecycle.IsInLoadingPhase
                || (!pair.Lifetime.HasReachedReady && IsWaitingForGroupRoot(pair.Lifetime) && !IsLeaving(pair))))
            {
                var instance = pair.Lifetime;
                var group = pair.Group;
                if (!group.DeadlinePassed && ReferenceEquals(group.Root, instance))
                {
                    try
                    {
                        instance.RemovalMarked = true;
                        instance.DecideReason(SceneEndReason.Removed);
                        CancelGroup(group, SceneEndReason.Removed);
                    }
                    catch
                    {
                        WriteOutcome(SceneUnloadOutcome.Failed, false, telemetryLevel);
                        throw;
                    }

                    WriteOutcome(SceneUnloadOutcome.CancelRequested, true, telemetryLevel);
                    return;
                }

                // 原因はまだ決めない（Ready の前に失敗すれば Failed が勝つ。Ready の後の撤去で Removed に決まる）。
                // 閉じ始めはこの呼び出しで、部分木はここで閉じる。
                pair.PendingUnload = true;
                CloseSubtreeOf(instance);
                WriteOutcome(SceneUnloadOutcome.Deferred, true, telemetryLevel);
                return;
            }

            // Ready に達した個体も、新しい入口の Remove と同じ判定で撤去を遅らせる（Ready の公開の観測の最中、または群の根が
            // まだ Ready でない NecessaryAlways の子）。保留を立てて即時に正常に戻り、撤去は Ready の後の撤去として行う。
            if (_kernelWiring == null && pair.Lifetime.HasReachedReady && !IsLeaving(pair) && ShouldDeferReadyRemoval(pair.Lifetime))
            {
                var instance = pair.Lifetime;
                instance.DecideReason(SceneEndReason.Removed);
                pair.PendingUnload = true;
                CloseSubtreeOf(instance);
                if (!instance.PublishingReady)
                {
                    AddDeferredMemberRemoval(instance.Group!, instance);
                }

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
                // Show を始めたら、Show・撤去の成否に依らず Hide を 1 回試みる（Hide は Show が呼ばれていなければ何もしない契約）。
                // 本体（Show・撤去）が投げた時は本体の元の例外を投げ、Hide の例外は 1 回ログする。本体が成功して Hide だけが投げたら
                // 今と同じく Hide の例外を投げる。
                var showCalled = false;
                try
                {
                    if (loadingDisplay != LoadingDisplayType.None)
                    {
                        showCalled = true;
                        await _loadingDisplay.Show(loadingDisplay, CancellationToken.None);
                        ThrowIfClosed();
                    }

                    // 表示から戻った時点で固定した組と比べる。消えていれば別の要求が撤去を済ませたので、ここでは撤去しない。
                    if (_kernelWiring != null ? !pair.Lifetime.IsEnded : IsCurrent(pair))
                    {
                        joined = _kernelWiring != null ? pair.Lifetime.IsClosing : pair.Claim != null || pair.Lifetime.ClosedByAncestor;
                        await (_kernelWiring != null ? _kernelWiring.RemoveForUnload(pair) : RemoveScene(pair));

                        // 部分木の中の実体の解放の失敗は、今と同じく元の例外で投げる（ラップしない）。片付けの例外では投げない。
                        if (FirstSubtreeFailure(pair.Lifetime) is { } releaseFailure)
                        {
                            ExceptionDispatchInfo.Capture(releaseFailure).Throw();
                        }
                    }

                    removeReturned = true;
                }
                catch when (showCalled)
                {
                    showCalled = false;
                    await TryHideAfterBodyFailure();
                    throw;
                }

                if (showCalled)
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

                AppTelemetry.FinishSpan(span, metadata, success, telemetryLevel, tags, payload.WithInstanceSequence(instanceSequence));
            }
        }

        // ─── Private: Scene unloading（木を閉じる撤去） ───
        // 撤去の flow の順（§4.2）:
        //   閉じ始め（同期）: 部分木の membership・印・決着の値・drain を確定し、その後で観測（取消の callback、要求の完了）を行う。
        //   (i)   drain: 部分木の全部の世代が Active か終端になるまで待つ（ロード中は Active へ進むか取消の掃除で終わる）。
        //   (ii)  部分木の Active な世代のうち、別の executor が持たない物の所有を取り、1 回の 3 相で外す。
        //           Phase 1: 全部の ViewOut + PreUnload（全 Unity Scene がまだ残っている。兄弟の参照が有効）
        //           Phase 2: 全部の Unity Scene の unload
        //           Phase 3: 全部の AfterUnload + 解放 + Dispose
        //   (iii) 別の executor（その世代自身の撤去、取消の掃除、回収）が持つ世代の終端を待つ。
        //   (iv)  自分自身を同じ順で外す。
        //
        // 片付けの code（hook・ViewOut・取消の callback・Dispose）の例外は記録して進む。実体の解放の失敗は、その個体を ReleaseFailed の
        // 終端にして次の相から外し、残りを進める。どちらでも個体は終端に着くので、待つ側は止まらない。終端した個体には誰も触らない。
        //
        // 撤去の所有（UnloadClaim）は executor の印。待つ側は所有の完了ではなく、世代の終端を待つ。

        /// <summary>
        /// 通常のシーンアンロード。部分木を閉じ、子孫が Active か終端になってから 1 回の 3 相で外し、最後に自分を外す。
        /// 撤去が既に別の executor にある時（所有、閉じている祖先の撤去）は、その世代の終端を待つ。
        /// </summary>
        private async UniTask RemoveScene(ScenePair pair)
        {
            _kernelWiring?.OldPath(nameof(RemoveScene));
            ThrowIfClosed();
            var instance = pair.Lifetime;
            if (pair.Claim != null || instance.ClosedByAncestor || pair.SceneBase.Lifecycle.IsUnloadStarted)
            {
                await AwaitTerminal(instance);
                return;
            }

            if (!IsCurrent(pair) || instance.IsEnded)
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

            // 正常に戻った時、各組の所有は終端の時に完了済み。終端せずに戻った組（既に撤去中など）もここで解く。
            ReleaseClaims(owned, null);
        }

        private UnloadClaim TakeClaim(ScenePair pair, UnloadClaim? leader)
        {
            _kernelWiring?.OldPath(nameof(TakeClaim));
            // 撤去の所有を取った個体は合流を閉じ、service の公開を終える（撤去の開始）。
            pair.Lifetime.MarkClosing();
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
        /// この先発が取った所有のうち、まだ完了していない物を外して完了させる。状態は巻き戻さず、合流も開き直さない（IsClosing は一方向）。
        /// error が来るのは閉鎖と Framework の想定外の失敗だけである（片付けの例外と解放の失敗は flow を止めない）。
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

        /// <summary>撤去の flow の本体（閉じ始め → (i)〜(iii) → (iv) 自分）。</summary>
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

            // 閉じ始め（まだなら）。Remove・保留・回収の予約で既に閉じ始めていれば、その時の部分木と drain を使う。
            CloseSubtreeOf(pair.Lifetime);

            try
            {
                await DrainAndRemoveAsync(new List<SceneInstance>(1) { pair.Lifetime }, new List<ScenePair>(), leader, owned);

                // (iv) 自分自身のフルライフサイクル。
                var self = new List<ScenePair>(1) { pair };
                HoldPhases(self);
                try
                {
                    await PhasePreUnload(pair);
                    if (await PhaseUnityUnload(pair))
                    {
                        await PhaseAfterUnloadAndDispose(pair);
                    }
                }
                finally
                {
                    ReleasePhases(self);
                }
            }
            finally
            {
                DetachDrain(pair.Lifetime);
            }
        }

        /// <summary>撤去の flow の終わりで、この世代の drain を member から外す（診断の残りも消える）。</summary>
        private static void DetachDrain(SceneInstance root)
        {
            var drain = root.Drain;
            root.Drain = null;
            if (drain == null)
            {
                return;
            }

            var members = drain.Members;
            for (var i = 0; i < members.Count; i++)
            {
                ((SceneInstance)members[i]).Drains?.Remove(drain);
            }
        }

        /// <summary>
        /// Phase 1: ViewOut + PreUnload を実行する。全 Unity Scene がまだ存在するフェーズで呼ばれる。
        /// ViewOut と PreUnload の hook の例外は記録して PreUnloaded へ進む（片付けの code の失敗は撤去を止めない）。
        /// </summary>
        private async UniTask PhasePreUnload(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair) || pair.Lifetime.IsEnded)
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
                SceneEventType.StateChanged, sceneIdentify, SceneState.PreUnloading, 0, pair.Lifetime));
            ThrowIfClosed();

            // UIView の ViewOut（SceneDirector が仲介者として UICommon を呼ぶ）
            await RunCleanup(pair.Lifetime, "ViewOut", () => _uiCommon.RemoveUIView(sceneIdentify));
            ThrowIfClosed();

            // Stable → PreUnloading → PreUnloaded
            await pair.SceneBase.ExecutePreUnLoad(CleanupHandler(pair));
            ThrowIfClosed();
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.StateChanged, sceneIdentify, SceneState.PreUnloaded,
                pair.SceneBase.Lifecycle.LastPhaseElapsedMs, pair.Lifetime));
        }

        /// <summary>
        /// Phase 2: Unity Scene をアンロードする。PreUnloaded → Unloading → Unloaded。
        /// 実体の解放が投げたら、その個体を ReleaseFailed の終端にして false を返す（次の相から外す）。
        /// </summary>
        private async UniTask<bool> PhaseUnityUnload(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair) || pair.Lifetime.IsEnded)
            {
                return false;
            }

            TransitionSceneState(pair.Identity, pair.SceneBase, SceneState.Unloading);
            try
            {
                await PerformUnitySceneUnload(pair.Identity, pair.BackendSceneLoaded);
            }
            catch (Exception ex) when (!_closed)
            {
                Quarantine(pair, ex);
                return false;
            }

            TransitionSceneState(pair.Identity, pair.SceneBase, SceneState.Unloaded);
            return true;
        }

        /// <summary>
        /// Phase 3: AfterUnload + 所有アセット Release + Dispose + 辞書除去。
        /// この時点では Phase 2 で Scene 本体は既に Unload 済みなので、
        /// <see cref="IAssetManagement.ReleaseScene"/> は所有アセット解放のみを行う（backend Unload はしない）。
        /// </summary>
        private async UniTask PhaseAfterUnloadAndDispose(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair) || pair.Lifetime.IsEnded)
            {
                return;
            }

            await pair.SceneBase.ExecuteAfterUnLoad(CleanupHandler(pair));
            DisposeUnloadedScene(pair);
        }

        /// <summary>
        /// AfterUnloading 到達後の Release / Dispose / 辞書除去。
        /// 終わりの理由は通知の前に固定し、通知の finally で寿命の待ち手と撤去の合流者へ一度だけ知らせる。
        /// 通知の購読者が同期で同じ名前へ再入しても、旧個体の終わりと次の個体は混ざらない。
        /// 所有アセットの解放が投げたら、その個体を ReleaseFailed の終端にする（Dispose は閉鎖が行う）。
        /// </summary>
        private void DisposeUnloadedScene(ScenePair pair)
        {
            // AfterUnload のフックを待つ間に解体されると辞書は空になる。照合より先に閉鎖を確かめ、先発を閉鎖の例外で終える。
            if (!IsCurrentOrThrowIfClosed(pair) || pair.Lifetime.IsEnded)
            {
                return;
            }

            var sceneIdentify = pair.Identity;

            // Phase 3: Scene 所有の PreLoad アセット等を解放（Scene 本体は Phase 2 済み）
            try
            {
                _assetManagement.ReleaseScene(sceneIdentify);
            }
            catch (Exception ex) when (!_closed)
            {
                Quarantine(pair, ex);
                return;
            }

            // Game が上書きする Dispose(bool) は片付けの code（Framework の資源の解放は上で済んでいる）。
            RunCleanupSync(pair.Lifetime, "Dispose", pair.SceneBase.Dispose);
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
                    pair.SceneBase.Lifecycle.LastPhaseElapsedMs, pair.Lifetime));
            }
            finally
            {
                PublishEnd(pair.Lifetime);
                claim?.Completion.TrySetResult();
            }
        }

        /// <summary>今の組のうち、parent の世代を直接の親（世代の参照）に持つ物。名前で引かない（隔離した個体を数えない）。</summary>
        private List<ScenePair> ChildPairsOf(SceneInstance parent)
        {
            var children = new List<ScenePair>();
            foreach (var childPair in _currentScenes.Values)
            {
                if (ReferenceEquals(childPair.Lifetime.ParentCore, parent) && !childPair.Lifetime.IsEnded)
                {
                    children.Add(childPair);
                }
            }

            return children;
        }

        /// <summary>
        /// キャンセル時のクリーンアップ。通常の RemoveScene とは分離する。
        /// CancellationToken.None で実行し、クリーンアップ自体がキャンセルされないようにする。
        /// PreLoad で確保したリソースを AfterUnload フックで解放するため、
        /// LoadCanceled → AfterUnloading の遷移を経由する。
        /// </summary>
        private async UniTask CleanupCanceledScene(ScenePair pair)
        {
            _kernelWiring?.OldPath(nameof(CleanupCanceledScene));
            if (!IsCurrentOrThrowIfClosed(pair) || pair.Lifetime.IsEnded)
            {
                return;
            }

            // 掃除は組ごとに 1 回。群の掃除・失敗の回収・親の掃除の再帰が同じ組に来たら、先の掃除に合流する。
            if (pair.CleanupCompletion != null)
            {
                await pair.CleanupCompletion.Task;
                return;
            }

            pair.CleanupCompletion = new UniTaskCompletionSource();
            try
            {
                await CleanupCanceledSceneCore(pair);
            }
            finally
            {
                pair.CleanupCompletion.TrySetResult();
            }
        }

        private async UniTask CleanupCanceledSceneCore(ScenePair pair)
        {
            var sceneIdentify = pair.Identity;
            var activeChildren = new List<ScenePair>();
            var activeRoots = new List<SceneInstance>();
            var inactiveChildren = new List<ScenePair>();
            var otherGroups = new List<SceneGroup>();
            var owned = new List<UnloadClaim>();

            // 締切を越えた別の群の子（IncrementalAlways など）は、進行中のロードの決着を待ってから、待った後の状態で分類する。
            // ロードの途中で掃除すると、実体のロードが掃除の後に完了して外す持ち主が居なくなる（待つ前の分類は使わない）。
            var loadingOtherGroups = new List<ScenePair>();
            foreach (var childPair in ChildPairsOf(pair.Lifetime))
            {
                if (!ReferenceEquals(childPair.Group, pair.Group)
                    && childPair.Group.DeadlinePassed
                    && !childPair.SceneBase.Lifecycle.IsActive
                    && !childPair.SceneBase.Lifecycle.IsUnloadStarted)
                {
                    loadingOtherGroups.Add(childPair);
                }
            }

            if (loadingOtherGroups.Count > 0)
            {
                await AwaitRemainingInFlightLoads(loadingOtherGroups);
                if (!IsCurrentOrThrowIfClosed(pair))
                {
                    return;
                }
            }

            // 子シーンを分類する（世代の参照で。名前で引かない）。
            // 既に active へ到達した subtree は drain の後に sibling-safe な 3-phase でまとめて落とし、
            // まだ active でない subtree だけを cancel cleanup で再帰処理する。
            // 別の群の子（OnDemand・IncrementalAlways）は、その群の掃除に任せて終わりを待つ（取消は親の取消と同時に決まっている）。
            foreach (var childPair in ChildPairsOf(pair.Lifetime))
            {
                // 撤去を始めた子は、その撤去の所有者に任せる。取消の掃除へは入れない。
                if (childPair.SceneBase.Lifecycle.IsUnloadStarted)
                {
                    continue;
                }

                if (childPair.SceneBase.Lifecycle.IsActive)
                {
                    if (childPair.Claim != null)
                    {
                        continue;
                    }

                    childPair.Lifetime.DecideReason(SceneEndReason.ParentRemoved);
                    owned.Add(TakeClaim(childPair, null));
                    activeChildren.Add(childPair);
                    activeRoots.Add(childPair.Lifetime);
                    continue;
                }

                if (!ReferenceEquals(childPair.Group, pair.Group) && ReferenceEquals(childPair.Group.Root, childPair.Lifetime))
                {
                    childPair.Lifetime.DecideReason(SceneEndReason.ParentRemoved);
                    if (!childPair.Group.Canceled && !childPair.Group.DeadlinePassed)
                    {
                        CancelGroup(childPair.Group, SceneEndReason.ParentRemoved);
                    }

                    if (childPair.Group.Canceled)
                    {
                        otherGroups.Add(childPair.Group);
                        continue;
                    }
                }

                inactiveChildren.Add(childPair);
            }

            if (activeChildren.Count > 0)
            {
                try
                {
                    await DrainAndRemoveAsync(activeRoots, activeChildren, null, owned);
                }
                catch (Exception ex)
                {
                    ReleaseClaims(owned, ex);
                    throw;
                }
                finally
                {
                    for (var i = 0; i < activeRoots.Count; i++)
                    {
                        DetachDrain(activeRoots[i]);
                    }
                }
            }

            ReleaseClaims(owned, null);

            for (var i = 0; i < otherGroups.Count; i++)
            {
                await CleanupCanceledGroupAsync(otherGroups[i]);
            }

            for (var i = 0; i < inactiveChildren.Count; i++)
            {
                await CleanupCanceledScene(inactiveChildren[i]);
            }

            if (!IsCurrentOrThrowIfClosed(pair) || pair.Lifetime.IsEnded)
            {
                return;
            }

            // LoadCanceled に遷移（まだ遷移していなければ）
            if (!pair.SceneBase.Lifecycle.IsLoadCanceled)
            {
                TransitionSceneState(sceneIdentify, pair.SceneBase, SceneState.LoadCanceled);
            }

            // Unity Scene のアンロード（キャンセル窓内のため通常は Handle が null で no-op）。解放の失敗は ReleaseFailed の終端。
            try
            {
                await PerformUnitySceneUnload(sceneIdentify, pair.BackendSceneLoaded);
            }
            catch (Exception ex) when (!_closed)
            {
                Quarantine(pair, ex);
                return;
            }

            ThrowIfClosed();

            // PreLoad で確保したリソースを解放する（LoadCanceled → AfterUnloading）。hook の例外は記録して進む。
            await pair.SceneBase.ExecuteAfterUnLoad(CleanupHandler(pair));
            if (!IsCurrentOrThrowIfClosed(pair) || pair.Lifetime.IsEnded)
            {
                return;
            }

            try
            {
                _assetManagement.ReleaseScene(sceneIdentify);
            }
            catch (Exception ex) when (!_closed)
            {
                Quarantine(pair, ex);
                return;
            }

            RunCleanupSync(pair.Lifetime, "Dispose", pair.SceneBase.Dispose);
            pair.SceneBase.Lifecycle.CloseCurrentPhase();
            _currentScenes.Remove(sceneIdentify);
            pair.PendingUnload = false;
            pair.ParentReclaim = false;
            pair.Lifetime.Fix(SceneLifetimeEnd.CancelCleanedUp);
            try
            {
                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.CancelCleanedUp, sceneIdentify, SceneState.LoadCanceled,
                    pair.SceneBase.Lifecycle.LastPhaseElapsedMs, pair.Lifetime));
            }
            finally
            {
                PublishEnd(pair.Lifetime);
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
