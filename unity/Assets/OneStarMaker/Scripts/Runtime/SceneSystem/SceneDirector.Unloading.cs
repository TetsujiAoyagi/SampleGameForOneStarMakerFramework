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

            if (!_currentScenes.TryGetValue(sceneIdentify, out var pair)
                || (expected != null && !ReferenceEquals(pair, expected)))
            {
                WriteOutcome(SceneUnloadOutcome.NotManaged, true, TelemetryLevel.Verbose);
                return;
            }

            instanceSequence = pair.Lifetime.Sequence;

            // 最初の照合で対象を固定する（以後の分岐・表示の待ちに関係なく、この要求の相手はこの組）。
            target?.TrySetResult(pair.Lifetime);

            // 既にアンロード開始済み or ペンディング登録済みならスキップ
            if (pair.SceneBase.Lifecycle.IsUnloadStarted || pair.PendingUnload || pair.Lifetime.RemoveAfterReady)
            {
                WriteOutcome(pair.SceneBase.Lifecycle.IsUnloadStarted ? SceneUnloadOutcome.AlreadyUnloading : SceneUnloadOutcome.AlreadyDeferred, true, TelemetryLevel.Verbose);
                return;
            }

            // ロード中のシーン: 群の締切の前ならキャンセル、後なら Ready 到達後に保留を消費する（消費は個体の Ready で行う）。
            // 根でない NecessaryAlways の子は、締切の前でも群を取り消さず、群の Ready の後にその子だけを外す（親の OnLoaded は子が居る前提）。
            // 保留も同期に IsClosing を立てるので、後の同じ名前の Add は次の世代になる。
            // 通常例外で Add が失敗した場合は失敗の回収が辞書と保留を消す。
            // 群の根でない NecessaryAlways の子は、ロードの後（Initializing・Stable）でも群の根が Ready に達するまでは同じ保留にする。
            if (pair.SceneBase.Lifecycle.IsInLoadingPhase
                || (!pair.Lifetime.HasReachedReady && IsWaitingForGroupRoot(pair.Lifetime) && !IsLeaving(pair)))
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
                pair.PendingUnload = true;
                instance.MarkClosing();
                WriteOutcome(SceneUnloadOutcome.Deferred, true, telemetryLevel);
                return;
            }

            // Ready に達した個体も、新しい入口の Remove と同じ判定で撤去を遅らせる（Ready の公開の観測の最中、または群の根が
            // まだ Ready でない NecessaryAlways の子）。保留を立てて即時に正常に戻り、撤去は Ready の後の撤去として行う。
            if (pair.Lifetime.HasReachedReady && !IsLeaving(pair) && ShouldDeferReadyRemoval(pair.Lifetime))
            {
                var instance = pair.Lifetime;
                instance.DecideReason(SceneEndReason.Removed);
                pair.PendingUnload = true;
                instance.MarkClosing();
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
                    try
                    {
                        await RemoveScene(pair);
                    }
                    catch (Exception ex) when (!joined)
                    {
                        // この旧い Unload が撤去を所有して失敗した。合流していた新しい入口の Remove を同じ例外で決着させる。
                        FailStrandedRemovals(pair.Lifetime, ex);
                        throw;
                    }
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

                AppTelemetry.FinishSpan(span, metadata, success, telemetryLevel, tags, payload.WithInstanceSequence(instanceSequence));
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

                // この先発が所有した子孫で終われなかった物の Remove の待ち手は、ここで例外で決着させる（子孫は呼び手の再開の対象に
                // ならない）。自分の組の待ち手は、再開を試みる呼び手（Remove・Ready の後の撤去・旧い Unload）が決着させる。
                for (var i = 1; i < owned.Count; i++)
                {
                    FailStrandedRemovals(owned[i].Pair.Lifetime, ex);
                }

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
                    // 自分の撤去を始める前に、子孫の失敗で撤去が止まった組は開き直さない（§4.2 の IsClosing は一方向）。
                    // 止めた例外を解放の失敗として保存し、閉じたまま残す（T18・T23・E3・AC15: 2 回目の Remove は待たずに失敗し、
                    // 同じ名前の後続の Add は世代を作らずに拒まれ、要求は CleanupFailure 付きで決着する）。
                    var pair = claim.Pair;
                    if (IsCurrent(pair) && !pair.Lifetime.IsEnded && !pair.SceneBase.Lifecycle.IsUnloadStarted)
                    {
                        pair.Lifetime.FixReleaseFailure(error);
                    }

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
            var descendants = new List<ScenePair>();
            CollectLoadedDescendants(pair, descendants, leader, owned);

            await RunPhases(descendants);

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

            if (pairs.TrueForAll(p => p.Lifetime.FailureReclaim))
            {
                await RunReclaimPhases(pairs);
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
        /// 生成の失敗の回収の 3 相。相の境（兄弟の ViewOut・PreUnload が全部済むまで Unity の Scene を外さない）は保ち、
        /// ある相で失敗した個体だけを次の相から外して、正常な兄弟は先へ進める（片付けの hook の例外は相の中で握られるので、
        /// ここで外れるのは実体の解放の失敗など Framework 側の失敗）。最後に最初の失敗を投げる（外れた個体は終わったと報告しない）。
        /// </summary>
        private async UniTask RunReclaimPhases(List<ScenePair> pairs)
        {
            Exception? first = null;
            var current = pairs;
            var phases = new Func<ScenePair, UniTask>[] { PhasePreUnload, PhaseUnityUnload, PhaseAfterUnloadAndDispose };
            for (var phase = 0; phase < phases.Length && current.Count > 0; phase++)
            {
                var run = phases[phase];
                var tasks = new UniTask<Exception?>[current.Count];
                for (var i = 0; i < current.Count; i++)
                {
                    tasks[i] = CapturePhase(run, current[i]);
                }

                var failures = await UniTask.WhenAll(tasks);
                ThrowIfClosed();
                var survivors = new List<ScenePair>(current.Count);
                for (var i = 0; i < current.Count; i++)
                {
                    if (failures[i] == null)
                    {
                        survivors.Add(current[i]);
                    }
                    else
                    {
                        first ??= failures[i];
                    }
                }

                current = survivors;
            }

            if (first != null)
            {
                ExceptionDispatchInfo.Capture(first).Throw();
            }
        }

        private async UniTask<Exception?> CapturePhase(Func<ScenePair, UniTask> phase, ScenePair pair)
        {
            try
            {
                await phase(pair);
                return null;
            }
            catch (Exception ex) when (!(_closed && ex is ObjectDisposedException))
            {
                return ex;
            }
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
                SceneEventType.StateChanged, sceneIdentify, SceneState.PreUnloading, 0, pair.Lifetime));
            ThrowIfClosed();

            // UIView の ViewOut（SceneDirector が仲介者として UICommon を呼ぶ）
            await _uiCommon.RemoveUIView(sceneIdentify);
            ThrowIfClosed();

            // Stable → PreUnloading → PreUnloaded
            await pair.SceneBase.ExecutePreUnLoad(ReclaimHookHandler(pair));
            ThrowIfClosed();
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.StateChanged, sceneIdentify, SceneState.PreUnloaded,
                pair.SceneBase.Lifecycle.LastPhaseElapsedMs, pair.Lifetime));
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
            await PerformUnitySceneUnloadOrKeepFailure(pair);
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

            await pair.SceneBase.ExecuteAfterUnLoad(ReclaimHookHandler(pair));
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
                    pair.SceneBase.Lifecycle.LastPhaseElapsedMs, pair.Lifetime));
            }
            finally
            {
                PublishEnd(pair.Lifetime);
                claim?.Completion.TrySetResult();
            }
        }

        /// <summary>
        /// 実体の解放（Unity の Scene の unload）。投げたら個体に解放の例外を保存する。個体は終われずに残り（Ended は来ない）、
        /// 以後の新しい Remove はこの例外で即座に失敗し、同じ名前の新しい要求は世代を作らずに拒まれる。
        /// </summary>
        private async UniTask PerformUnitySceneUnloadOrKeepFailure(ScenePair pair)
        {
            try
            {
                await PerformUnitySceneUnload(pair.Identity, pair.BackendSceneLoaded);
            }
            catch (Exception ex) when (!(_closed && ex is ObjectDisposedException))
            {
                pair.Lifetime.FixReleaseFailure(ex);
                throw;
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

                // 生成の失敗の回収の撤去が外す子孫は、その回収の規則（片付けの hook の例外で止めない）に従う。
                // 印は、この撤去が子の所有・取消・予約を取る時だけ渡す（先発の所有者が持つ子の hook の扱いは変えない）。
                var failureReclaim = leader.Pair.Lifetime.FailureReclaim;
                var lifecycle = childPair.SceneBase.Lifecycle;
                if (lifecycle.IsActive)
                {
                    // 別の先発が取得済みの枝は重ねて処理しない。その先発と終了観測に任せる。
                    if (childPair.Claim != null)
                    {
                        continue;
                    }

                    if (failureReclaim)
                    {
                        childPair.Lifetime.FailureReclaim = true;
                    }

                    // 子孫の終わりの理由: 群の取り下げは群の全部が Withdrawn、それ以外は親の撤去に伴う ParentRemoved。
                    var rootReason = leader.Pair.Lifetime.DecidedReason;
                    childPair.Lifetime.DecideReason(
                        rootReason == SceneEndReason.Withdrawn && ReferenceEquals(childPair.Lifetime.Group, leader.Pair.Lifetime.Group)
                            ? SceneEndReason.Withdrawn
                            : SceneEndReason.ParentRemoved);
                    owned.Add(TakeClaim(childPair, leader));
                    CollectLoadedDescendants(childPair, result, leader, owned);
                    result.Add(childPair);
                    continue;
                }

                // まだロード中（登録直後の None を含む）の子は、親の撤去に合わせて回収する。
                // 子の群が締切の前なら取り消し（掃除は群の掃除が持つ）、後なら Ready の後の回収を予約する。
                // 予約を先に置くのは、取消を検査しない経路でも、Ready 到達時に保留と同じ出口で一度だけ撤去するため。
                if (lifecycle.IsInLoadingPhase || lifecycle.IsNone)
                {
                    var childInstance = childPair.Lifetime;
                    childInstance.DecideReason(SceneEndReason.ParentRemoved);
                    var childGroup = childPair.Group;
                    if (ReferenceEquals(childGroup.Root, childInstance) && !childGroup.DeadlinePassed)
                    {
                        CancelGroup(childGroup, SceneEndReason.ParentRemoved, failureReclaim);
                    }
                    else
                    {
                        if (failureReclaim && !childPair.ParentReclaim && !childPair.PendingUnload && !childInstance.RemoveAfterReady
                            && !childInstance.IsEnded)
                        {
                            childInstance.FailureReclaim = true;
                        }

                        childPair.ParentReclaim = true;
                        childPair.PendingUnload = true;
                        childInstance.MarkClosing();
                    }
                }
            }

            // 受理済みで未登録の子の世代（この組を親に結んだ物）は作らずに終える。
            CascadeParentRemoved(new List<SceneInstance>(1) { pair.Lifetime });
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
            catch (Exception ex) when (!_closed)
            {
                // 掃除が自分か子孫の失敗（実体の解放・回収の外の片付けの hook）で止まった組は、終われずに閉じたまま残る。
                // 止めた例外を解放の失敗として保存し、要求・Remove・後続の Add を T18・T23・E3 の経路で決着させる（D3・D4）。
                if (IsCurrent(pair) && !pair.Lifetime.IsEnded)
                {
                    pair.Lifetime.FixReleaseFailure(ex);
                }

                throw;
            }
            finally
            {
                pair.CleanupCompletion.TrySetResult();
            }
        }

        private async UniTask CleanupCanceledSceneCore(ScenePair pair)
        {
            var sceneIdentify = pair.Identity;
            var activeDescendants = new List<ScenePair>();
            var inactiveChildren = new List<ScenePair>();
            var otherGroups = new List<SceneGroup>();
            var owned = new List<UnloadClaim>();

            // 締切を越えた別の群の子（IncrementalAlways など）は、進行中のロードの決着を待ってから、待った後の状態で分類する。
            // ロードの途中で掃除すると、実体のロードが掃除の後に完了して外す持ち主が居なくなる（待つ間に Ready に達して
            // 回収の予約で撤去が始まる事もあるので、待つ前の分類は使わない）。
            var loadingOtherGroups = new List<ScenePair>();
            foreach (var child in pair.SceneBase.SceneResource.Children)
            {
                if (_currentScenes.TryGetValue(child.Identity, out var childPair)
                    && !ReferenceEquals(childPair.Group, pair.Group)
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

            // 子シーンを分類する。
            // 既に active へ到達した subtree は sibling-safe な 3-phase でまとめて落とし、
            // まだ active でない subtree だけを cancel cleanup で再帰処理する。
            // 別の群の子（OnDemand・IncrementalAlways）は、その群の掃除に任せて終わりを待つ（取消は親の取消と同時に決まっている）。
            foreach (var child in pair.SceneBase.SceneResource.Children)
            {
                if (!_currentScenes.TryGetValue(child.Identity, out var childPair))
                {
                    continue;
                }

                // 撤去を始めた子は、その撤去の所有者に任せる。取消の掃除へは入れない。
                if (childPair.SceneBase.Lifecycle.IsUnloadStarted)
                {
                    continue;
                }

                // 生成の失敗の回収の掃除が外す子は、その回収の規則（片付けの hook の例外で止めない）に従う。
                // 印は、この掃除が子の所有・取消・掃除を取る時だけ渡す（先発の所有者が持つ子の hook の扱いは変えない）。
                var failureReclaim = pair.Lifetime.FailureReclaim;
                if (childPair.SceneBase.Lifecycle.IsActive)
                {
                    if (childPair.Claim != null)
                    {
                        continue;
                    }

                    if (failureReclaim)
                    {
                        childPair.Lifetime.FailureReclaim = true;
                    }

                    childPair.Lifetime.DecideReason(SceneEndReason.ParentRemoved);
                    var childClaim = TakeClaim(childPair, null);
                    owned.Add(childClaim);
                    CollectLoadedDescendants(childPair, activeDescendants, childClaim, owned);
                    activeDescendants.Add(childPair);
                    continue;
                }

                if (!ReferenceEquals(childPair.Group, pair.Group) && ReferenceEquals(childPair.Group.Root, childPair.Lifetime))
                {
                    childPair.Lifetime.DecideReason(SceneEndReason.ParentRemoved);
                    if (!childPair.Group.Canceled && !childPair.Group.DeadlinePassed)
                    {
                        CancelGroup(childPair.Group, SceneEndReason.ParentRemoved, failureReclaim);
                    }

                    if (childPair.Group.Canceled)
                    {
                        otherGroups.Add(childPair.Group);
                        continue;
                    }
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

            for (var i = 0; i < otherGroups.Count; i++)
            {
                await CleanupCanceledGroupAsync(otherGroups[i]);
            }

            for (var i = 0; i < inactiveChildren.Count; i++)
            {
                // 先の掃除が既に持つ子には印を立てない（その掃除に合流するだけ）。
                if (pair.Lifetime.FailureReclaim && inactiveChildren[i].CleanupCompletion == null)
                {
                    inactiveChildren[i].Lifetime.FailureReclaim = true;
                }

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
            await PerformUnitySceneUnloadOrKeepFailure(pair);
            ThrowIfClosed();

            // PreLoad で確保したリソースを解放する（LoadCanceled → AfterUnloading）
            await pair.SceneBase.ExecuteAfterUnLoad(ReclaimHookHandler(pair));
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
