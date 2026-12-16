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
    // 二次例外はログして元の例外を隠さない。ただし個体を PreUnloading のまま辞書に残すと、後続の Add の旧い世代の通過待ちが
    // 解けなくなるので、残った個体は再開する。実体の解放（Unity の Scene の unload）が投げた個体は再開せず、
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

                CascadeParentRemoved(group.Members);
                group.CancelForReclaim();

                var memberPairs = CurrentPairsOf(group);
                await AwaitRemainingInFlightLoads(memberPairs);

                // 回収より前に撤去を始めていた member は、子から順に再開する（旧い回収と同じ）。
                // 1 個体の再開の失敗で兄弟の回収を止めない。回収より前の撤去で解放が投げた個体は 1 回だけやり直す。
                await ResumeStartedMembersAsync(memberPairs);

                ScenePair? rootPairForCarry = null;
                if (_currentScenes.TryGetValue(group.Root.Identity, out var firstRoot) && ReferenceEquals(firstRoot.Lifetime, group.Root))
                {
                    rootPairForCarry = firstRoot;
                    firstRoot.StrandedDescendants = null;
                }

                await ReclaimRootAsync(group);

                // 根の撤去・取消の掃除が子孫の失敗で止まった（根は Active なら開き直し、Active でなければ掃除の前のまま残る）。
                // その試行が所有して進めた子孫を参照のまま引き継いで 1 個体ずつ再開し、根をもう 1 回回収する。根の再試行が別の階層で
                // 初めて止まれば、その記録も引き継ぐ。まだ再開を試みていない個体が新しく止まった間だけ繰り返す（同じ個体の再開は
                // 1 回まで。1 個体の失敗で兄弟と根の回収を止めない。別の処理が所有する子と解放が投げた個体は巻き込まない）。
                var attempted = new HashSet<ScenePair>();
                var seen = new HashSet<ScenePair>();
                var allStranded = new List<ScenePair>();
                while (rootPairForCarry?.StrandedDescendants is { } stranded)
                {
                    rootPairForCarry.StrandedDescendants = null;
                    for (var i = 0; i < stranded.Count; i++)
                    {
                        if (seen.Add(stranded[i]))
                        {
                            allStranded.Add(stranded[i]);
                        }
                    }

                    if (!IsCurrent(rootPairForCarry) || group.Root.IsEnded || group.Root.ReleaseFailure != null)
                    {
                        break;
                    }

                    var fresh = new List<ScenePair>(stranded.Count);
                    for (var i = 0; i < stranded.Count; i++)
                    {
                        if (attempted.Add(stranded[i]))
                        {
                            fresh.Add(stranded[i]);
                        }
                    }

                    if (fresh.Count == 0)
                    {
                        break;
                    }

                    // 中断した撤去が根の合流を開き直して決定（Failed）を消した場合に備え、回収の決定を置き直す。
                    DecideReclaimReasons(group, group.Failure ?? failure);
                    await ResumeStrandedAsync(fresh);
                    await ReclaimRootAsync(group);
                }

                LogLeftoverMembers(group);
                LogLeftoverStranded(group, allStranded);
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

        /// <summary>回収の決定: 根は Failed、NecessaryAlways の子は ParentRemoved。合流を閉じる。</summary>
        private static void DecideReclaimReasons(SceneGroup group, Exception failure)
        {
            for (var i = 0; i < group.Members.Count; i++)
            {
                var member = group.Members[i];
                if (ReferenceEquals(member, group.Root))
                {
                    member.DecideReason(SceneEndReason.Failed, failure);
                }
                else
                {
                    member.DecideReason(SceneEndReason.ParentRemoved);
                }

                member.MarkClosing();
            }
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

                    memberPair.Lifetime.ClearReleaseFailureForRetry();
                    await ResumeUnloadFromCurrentState(memberPair);
                }
                catch (Exception ex)
                {
                    LogUnlessClosed(ex);
                }
            }
        }

        /// <summary>
        /// 止まった撤去・掃除が所有して進めた子孫を、深い物から今の状態から再開する。終わった物・別の処理が所有する物・解放が投げた物・
        /// 撤去を始めていない物は飛ばす。1 個体の失敗はログし、その個体の Remove の待ち手を同じ例外で決着させて次へ進む。
        /// </summary>
        private async UniTask ResumeStrandedAsync(List<ScenePair> stranded)
        {
            for (var i = stranded.Count - 1; i >= 0; i--)
            {
                var pair = stranded[i];
                if (!IsCurrentOrThrowIfClosed(pair)
                    || pair.Lifetime.IsEnded
                    || pair.Lifetime.ReleaseFailure != null
                    || pair.Claim != null
                    || !pair.SceneBase.Lifecycle.IsUnloadStarted)
                {
                    continue;
                }

                try
                {
                    await ResumeUnloadFromCurrentState(pair);
                }
                catch (Exception ex)
                {
                    LogUnlessClosed(ex);
                    if (!_closed && !pair.Lifetime.IsEnded)
                    {
                        FailStrandedRemovals(pair.Lifetime, pair.Lifetime.ReleaseFailure ?? ex);
                    }
                }
            }
        }

        /// <summary>引き継いだ子孫のうち、群の member でないのに残った物をログする（member は <see cref="LogLeftoverMembers"/> が見る）。</summary>
        private void LogLeftoverStranded(SceneGroup group, List<ScenePair> stranded)
        {
            if (_closed)
            {
                return;
            }

            for (var i = 0; i < stranded.Count; i++)
            {
                var pair = stranded[i];
                if (ReferenceEquals(pair.Lifetime.Group, group) || pair.Lifetime.IsEnded || pair.Lifetime.ReleaseFailure != null)
                {
                    continue;
                }

                if (IsCurrent(pair))
                {
                    Debug.LogError(
                        $"[SceneDirector] Failed-load recovery left {pair.Identity} in {pair.SceneBase.Lifecycle.State}");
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
                if (!_closed && group.Root.ReleaseFailure is { } releaseFailure && !group.Root.IsEnded)
                {
                    SettleUnendedFailure(group.Root, null, releaseFailure);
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
                    await ResumeUnloadFromCurrentState(pair);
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
