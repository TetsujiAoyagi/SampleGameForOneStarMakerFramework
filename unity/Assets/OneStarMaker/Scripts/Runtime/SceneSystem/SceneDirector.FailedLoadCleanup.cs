#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Failed load recovery ───
    // 生成の手順が例外で失敗した群（失敗した世代と、その NecessaryAlways の子）を回収し、取消を決めた群を掃除する。
    // 回収・掃除は群ごとに 1 回で、同じ群に来た手順はそれに合流する。
    // 公開 API / SceneState 値 / SceneEventType は増やさない。
    //
    // 回収の範囲は「失敗した世代と、需要が 0 になった世代」だけ。他の需要が残る共有の祖先と、Ready に達した祖先は残す
    // （需要が 0 になった祖先は、要求の決着の後の需要の評価が取り消す）。
    // OnStabled が投げた個体も回収する（要求は失敗したのに個体が Stable のまま残る事をなくす）。
    //
    // 二次例外はログして元の例外を隠さない。回収の中では、片付けの hook（PreUnload・AfterUnload）の例外をログし、その個体も
    // 兄弟も親も止めずに最後まで外す（投げた hook は呼び直さない。revision 13。その Scene が自前で確保した物は漏れ得る）。
    // 回収の前に止まっていた撤去は、所有者の終わりを待ってから hook を呼び直さずに引き取る。実体の解放（Unity の Scene の unload）が投げた個体は再開せず、
    // 解放の例外を個体に保存して残す（Ended は来ない。以後の新しい Remove は即座に失敗し、同じ名前の要求は拒まれる）。

    public partial class SceneDirector
    {
        /// <summary>
        /// 失敗した群を回収する。根は Failed、NecessaryAlways の子は ParentRemoved。子孫の別の群は ParentRemoved で取り消すか回収を予約する。
        /// 締切の前の群は進行中の PreLoad を止める。状態で 3 相か取消の掃除を選ぶ。
        /// </summary>
        private async UniTask ReclaimFailedGroupAsync(SceneGroup group, Exception failure)
        {
            if (group.Reclaim != null)
            {
                await group.Reclaim.Task;
                return;
            }

            group.Reclaim = new UniTaskCompletionSource();
            try
            {
                group.Failure ??= failure;
                DecideReclaimReasons(group, failure);
                MarkUnownedMembersForReclaim(group);

                CascadeParentRemoved(group.Members, failureReclaim: true);
                group.CancelForReclaim();

                var memberPairs = CurrentPairsOf(group);
                await AwaitRemainingInFlightLoads(memberPairs);

                // 回収より前に撤去を始めていた member は、その所有者の終わりを待ってから、子から順に引き取って先へ進める。
                // 回収の前に投げた片付けの hook は呼び直さない。1 個体の失敗で兄弟の回収を止めない。
                // 回収より前の撤去で解放が投げた個体は 1 回だけやり直す（旧い回収と同じ）。
                await ResumeStartedMembersAsync(memberPairs);

                // 根を状態に応じて撤去か取消の掃除で回収する。片付けの hook の例外はその中でログして先へ進むので、
                // 子孫の hook の例外で根の回収は止まらない（再試行・中断の記録の引き継ぎは持たない。revision 13）。
                await ReclaimRootAsync(group);

                LogLeftoverMembers(group);
            }
            catch (Exception cleanupEx)
            {
                LogUnlessClosed(cleanupEx);
            }
            finally
            {
                // 回収が撤去の印を消費した（印を残すと、後続の Unload が保留と読んで何もしない）。
                foreach (var pair in CurrentPairsOf(group))
                {
                    pair.PendingUnload = false;
                    pair.ParentReclaim = false;
                }

                group.Reclaim.TrySetResult();
            }
        }

        /// <summary>
        /// 回収の決定: 根は Failed、NecessaryAlways の子は ParentRemoved。ただし自分の段で投げ、名前で直接求められている子は、
        /// どの手順が段を進めたかに依らず Failed（自分の例外）。ParentRemoved の子を待つ旧い入口は、今と同じく元の例外で戻る。合流を閉じる。
        /// </summary>
        private void DecideReclaimReasons(SceneGroup group, Exception failure)
        {
            for (var i = 0; i < group.Members.Count; i++)
            {
                var member = group.Members[i];
                if (ReferenceEquals(member, group.Root))
                {
                    member.DecideReason(SceneEndReason.Failed, failure);
                }
                else if (member.OwnFault is { } ownFault && HasUnsettledRequest(member))
                {
                    member.DecideReason(SceneEndReason.Failed, ownFault);
                }
                else
                {
                    member.DecideReason(SceneEndReason.ParentRemoved);
                    if (failure is not OperationCanceledException)
                    {
                        member.LegacyFailure ??= failure;
                    }
                }

                member.MarkClosing();
            }
        }

        /// <summary>
        /// 生成の失敗の回収が今すぐ引き取る member（撤去の所有者が居ない物）に印を立てる。所有者が居る member は、
        /// その所有者が終わって回収が実際に引き取る時に立てる（先発の撤去の hook の扱いを途中で変えない）。
        /// </summary>
        private void MarkUnownedMembersForReclaim(SceneGroup group)
        {
            for (var i = 0; i < group.Members.Count; i++)
            {
                var member = group.Members[i];
                if (_currentScenes.TryGetValue(member.Identity, out var memberPair)
                    && ReferenceEquals(memberPair.Lifetime, member)
                    && memberPair.Claim != null)
                {
                    continue;
                }

                member.FailureReclaim = true;
            }
        }

        /// <summary>
        /// 生成の失敗の回収で外す個体（<see cref="SceneInstance.FailureReclaim"/>）の片付けの hook の例外を受ける。
        /// 例外はその個体の identity・連番・hook の名前とともにログし、撤去は止めない。他の個体には null（今の扱いのまま）。
        /// </summary>
        private static Action<string, Exception>? ReclaimHookHandler(ScenePair pair)
        {
            if (!pair.Lifetime.FailureReclaim)
            {
                return null;
            }

            return (hook, ex) => Debug.LogError(
                $"[SceneDirector] Failed-load recovery: {hook} of {pair.Identity} (instance {pair.Lifetime.Sequence}) threw; "
                + $"the hook is not called again and the removal continues: {ex}");
        }

        /// <summary>回収より前に撤去を始めていた member を、子から順に今の状態から再開する。1 個体の失敗はログして次へ進む。</summary>
        private async UniTask ResumeStartedMembersAsync(List<ScenePair> memberPairs)
        {
            for (var i = memberPairs.Count - 1; i >= 0; i--)
            {
                var memberPair = memberPairs[i];
                try
                {
                    if (memberPair.Claim != null)
                    {
                        await ObserveCompletedTask(memberPair.Claim.Completion.Task);
                    }

                    if (!IsCurrentOrThrowIfClosed(memberPair) || !memberPair.SceneBase.Lifecycle.IsUnloadStarted)
                    {
                        continue;
                    }

                    // 先発の所有者が終わり、回収がここで引き取る。
                    memberPair.Lifetime.FailureReclaim = true;
                    memberPair.Lifetime.ClearReleaseFailureForRetry();
                    await ResumeUnloadForReclaim(memberPair);
                }
                catch (Exception ex)
                {
                    LogUnlessClosed(ex);
                }
            }
        }

        /// <summary>群の根を、状態に応じて撤去・再開・取消の掃除で回収する。</summary>
        private async UniTask ReclaimRootAsync(SceneGroup group)
        {
            if (_currentScenes.TryGetValue(group.Root.Identity, out var rootPair) && ReferenceEquals(rootPair.Lifetime, group.Root))
            {
                var lifecycle = rootPair.SceneBase.Lifecycle;
                if (rootPair.Claim != null)
                {
                    await ObserveCompletedTask(rootPair.Claim.Completion.Task);
                }

                if (!IsCurrentOrThrowIfClosed(rootPair))
                {
                    return;
                }

                // 先発の所有者が居たなら、それが終わった今、回収が根を引き取る。
                rootPair.Lifetime.FailureReclaim = true;
                if (lifecycle.IsUnloadStarted)
                {
                    // member の再開で 1 回再開した。残ったら回収の最後にログする（同じ再開を繰り返さない）。
                }
                else if (lifecycle.IsActive)
                {
                    // 終われなかった時の要求の決着は、回収の後の SettleUnendedAfterReclaim が持つ。
                    await RemoveSceneOrResume(rootPair);
                }
                else
                {
                    try
                    {
                        await CleanupCanceledScene(rootPair);
                    }
                    catch (Exception ex)
                    {
                        LogUnlessClosed(ex);
                    }
                }
            }
        }

        /// <summary>
        /// 取消を決めた群を掃除する（群ごとに 1 回）。群の進行中の PreLoad が決着するのを待ってから、根から取消の掃除を行う。
        /// 掃除の中で実体の解放が投げたら、群の世代を待つ要求を CleanupFailure 付きで決着させる。
        /// </summary>
        private async UniTask CleanupCanceledGroupAsync(SceneGroup group)
        {
            if (group.Cleanup != null)
            {
                await group.Cleanup.Task;
                return;
            }

            group.Cleanup = new UniTaskCompletionSource();
            try
            {
                await AwaitRemainingInFlightLoads(CurrentPairsOf(group));
                if (_closed)
                {
                    return;
                }

                if (_currentScenes.TryGetValue(group.Root.Identity, out var rootPair)
                    && ReferenceEquals(rootPair.Lifetime, group.Root)
                    && !rootPair.SceneBase.Lifecycle.IsActive
                    && !rootPair.SceneBase.Lifecycle.IsUnloadStarted)
                {
                    await CleanupCanceledScene(rootPair);
                }
            }
            catch (Exception ex)
            {
                LogUnlessClosed(ex);
                if (!_closed && group.Root.ReleaseFailure is { } releaseFailure)
                {
                    // 掃除が止まった群の終わっていない member は、根と同じく閉じたまま残る。止めた例外を各 member に保存し、根でない
                    // member への要求・Remove・同じ名前の Add も同じ形で決着させる。旧い入口の Add も、今と同じく例外で戻す（N6）。
                    for (var i = 0; i < group.Members.Count; i++)
                    {
                        var member = group.Members[i];
                        if (member.IsEnded)
                        {
                            continue;
                        }

                        if (_currentScenes.TryGetValue(member.Identity, out var memberPair) && ReferenceEquals(memberPair.Lifetime, member))
                        {
                            member.FixReleaseFailure(releaseFailure);
                        }

                        var stopped = member.ReleaseFailure ?? releaseFailure;
                        member.LegacyFailure ??= stopped;
                        SettleUnendedFailure(member, null, stopped);
                    }
                }
            }
            finally
            {
                group.Cleanup.TrySetResult();
            }
        }

        private List<ScenePair> CurrentPairsOf(SceneGroup group)
        {
            var pairs = new List<ScenePair>(group.Members.Count);
            for (var i = 0; i < group.Members.Count; i++)
            {
                var member = group.Members[i];
                if (_currentScenes.TryGetValue(member.Identity, out var pair) && ReferenceEquals(pair.Lifetime, member))
                {
                    pairs.Add(pair);
                }
            }

            return pairs;
        }

        private void LogLeftoverMembers(SceneGroup group)
        {
            if (_closed)
            {
                return;
            }

            for (var i = 0; i < group.Members.Count; i++)
            {
                var member = group.Members[i];
                if (member.IsEnded || member.ReleaseFailure != null)
                {
                    continue;
                }

                if (_currentScenes.TryGetValue(member.Identity, out var pair) && ReferenceEquals(pair.Lifetime, member))
                {
                    Debug.LogError(
                        $"[SceneDirector] Failed-load recovery left {pair.Identity} in {pair.SceneBase.Lifecycle.State}");
                }
            }
        }

        private async UniTask AwaitRemainingInFlightLoads(List<ScenePair> pairs)
        {
            var tasks = new List<UniTask>(pairs.Count * 2);
            for (var i = 0; i < pairs.Count; i++)
            {
                var pair = pairs[i];
                if (_inFlightSceneBaseLoads.TryGetValue(pair.Identity, out var preLoad)
                    && ReferenceEquals(preLoad.Owner, pair.SceneBase))
                {
                    tasks.Add(ObserveCompletedTask(preLoad.Completion.Task));
                }

                if (_inFlightUnitySceneLoads.TryGetValue(pair.Identity, out var unityLoad)
                    && ReferenceEquals(unityLoad.Owner, pair.SceneBase))
                {
                    tasks.Add(ObserveCompletedTask(unityLoad.Completion.Task));
                }
            }

            if (tasks.Count > 0)
            {
                await UniTask.WhenAll(tasks);
            }
        }

        /// <summary>
        /// RemoveScene が途中失敗した個体を、今いる状態から先へ進める。
        /// ExecutePreUnLoad / ExecuteAfterUnLoad は入口で TransitionTo するため、
        /// 同じ状態にいる再開では Continue* だけを使う。
        /// </summary>
        private async UniTask ResumeUnloadFromCurrentState(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            var state = pair.SceneBase.Lifecycle.State;
            switch (state)
            {
                case SceneState.PreUnloading:
                    await pair.SceneBase.ContinuePreUnLoadFromCurrent();
                    await PhaseUnityUnload(pair);
                    await PhaseAfterUnloadAndDispose(pair);
                    break;
                case SceneState.PreUnloaded:
                    await PhaseUnityUnload(pair);
                    await PhaseAfterUnloadAndDispose(pair);
                    break;
                case SceneState.Unloading:
                    await PerformUnitySceneUnloadOrKeepFailure(pair);
                    if (IsCurrentOrThrowIfClosed(pair) && pair.SceneBase.Lifecycle.State == SceneState.Unloading)
                    {
                        TransitionSceneState(pair.Identity, pair.SceneBase, SceneState.Unloaded);
                    }

                    await PhaseAfterUnloadAndDispose(pair);
                    break;
                case SceneState.Unloaded:
                    await PhaseAfterUnloadAndDispose(pair);
                    break;
                case SceneState.AfterUnloading:
                    await pair.SceneBase.ContinueAfterUnLoadFromCurrent();
                    DisposeUnloadedScene(pair);
                    break;
            }
        }

        /// <summary>
        /// 生成の失敗の回収が、止まっていた撤去を今の状態から引き取る。PreUnloading・AfterUnloading に止まっているのは、その hook が
        /// 呼ばれて投げた（または所有者が途中で止まった）個体なので、hook を呼び直さずに正規の遷移・解放・Dispose へ進める。
        /// まだ呼んでいない後の相の hook は 1 回呼ぶ（その例外もログして先へ進む）。通常の Remove の再開
        /// （<see cref="ResumeUnloadFromCurrentState"/>）は変えない。
        /// </summary>
        private async UniTask ResumeUnloadForReclaim(ScenePair pair)
        {
            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            switch (pair.SceneBase.Lifecycle.State)
            {
                case SceneState.PreUnloading:
                    pair.SceneBase.CompletePreUnLoadWithoutHook();
                    await PhaseUnityUnload(pair);
                    await PhaseAfterUnloadAndDispose(pair);
                    break;
                case SceneState.AfterUnloading:
                    DisposeUnloadedScene(pair);
                    break;
                default:
                    await ResumeUnloadFromCurrentState(pair);
                    break;
            }
        }

        /// <summary>
        /// 撤去し、途中で失敗したら今の状態から 1 回再開する。失敗はログする。
        /// </summary>
        /// <returns>個体を終えられなかった時の最後の例外（終わった・失敗しなかった時は null）。</returns>
        private async UniTask<Exception?> RemoveSceneOrResume(ScenePair pair)
        {
            Exception? failure = null;
            try
            {
                await RemoveScene(pair);
            }
            catch (Exception ex)
            {
                LogUnlessClosed(ex);
                failure = ex;
            }

            try
            {
                // 実体の解放が投げた個体は再開しない（同じ解放を繰り返さず、解放の例外を保存したまま残す）。
                if (IsCurrentOrThrowIfClosed(pair) && pair.SceneBase.Lifecycle.IsUnloadStarted && pair.Lifetime.ReleaseFailure == null)
                {
                    if (pair.Lifetime.FailureReclaim)
                    {
                        await ResumeUnloadForReclaim(pair);
                    }
                    else
                    {
                        await ResumeUnloadFromCurrentState(pair);
                    }
                }
            }
            catch (Exception resumeEx)
            {
                LogUnlessClosed(resumeEx);
                failure = resumeEx;
            }

            return pair.Lifetime.IsEnded ? null : failure;
        }

        /// <summary>
        /// 回収の二次例外を記録する。解体による中断（閉鎖の例外）は回収の失敗ではないので記録しない。
        /// 元の Add の例外は呼び手がそのまま受け取る。
        /// </summary>
        private void LogUnlessClosed(Exception ex)
        {
            if (_closed && ex is ObjectDisposedException)
            {
                return;
            }

            Debug.LogException(ex);
        }

        /// <summary>
        /// 合流観測のみ。例外は先発側が保持する。
        /// Recover がこれを await しても、元の Add 例外を二次例外で上書きしない。
        /// </summary>
        private static async UniTask ObserveCompletedTask(UniTask task)
        {
            try
            {
                await task;
            }
            catch
            {
                // 観測のみ。
            }
        }
    }
}
