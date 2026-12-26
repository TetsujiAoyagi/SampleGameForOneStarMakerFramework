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
    // 片付けの code の例外は、通常の撤去・取消の掃除と同じ規則で記録して進む（回収だけの特別な扱いは無い）。実体の解放の失敗は、
    // その個体を ReleaseFailed の終端にする。回収は、別の executor（利用者の撤去、祖先の撤去）が持つ member の終端を待ってから、
    // まだ終端していない世代だけを回収する。終端した世代の解放のやり直しはしない（再試行しない）。

    public partial class SceneDirector
    {
        /// <summary>
        /// 失敗した群を回収する。根は Failed、NecessaryAlways の子は ParentRemoved。子孫の別の群は ParentRemoved で取り消すか、
        /// 締切の後なら Active に着いた所で引き取る。締切の前の群は進行中の PreLoad を止める。状態で撤去か取消の掃除を選ぶ。
        /// </summary>
        private async UniTask ReclaimFailedGroupAsync(SceneGroup group, Exception failure)
        {
            if (group.Reclaim != null)
            {
                await group.Reclaim.Task;
                return;
            }

            if (group.DeadlinePassed && group.Cleanup != null)
            {
                // 外した後の失敗は、終わりの原因（Removed・Withdrawn）にも要求の結果にも出ない。ここで 1 回ログする。
                LogFailureOnce(group.Root, failure);
                await group.Cleanup.Task;
                return;
            }

            group.Reclaim = new UniTaskCompletionSource();
            try
            {
                group.Failure ??= failure;

                // (A) 閉じ始めの同期の区間: member の原因と印、群の取消の決定、部分木の確定。
                // 回収より前に祖先の閉鎖の印が立っていた member。この区間が立てる印と区別する。印は撤去の遂行者の所有ではないので、
                // 待つのは Active に着いて祖先の flow が引き取れる物だけ（下の HeldByOtherExecutor）。根自身の閉じ（Ready の前の
                // Remove の保留）が立てた印もここに入るが、その時は根をこの回収が外すので待たない（下の RootReclaimedHere）。
                var ownedElsewhere = new List<SceneInstance>();
                for (var i = 0; i < group.Members.Count; i++)
                {
                    if (group.Members[i].ClosedByAncestor)
                    {
                        ownedElsewhere.Add(group.Members[i]);
                    }
                }

                DecideReclaimReasons(group, failure);
                group.MarkCanceled();
                // 部分木は群の根で閉じる（NecessaryAlways の子は根の部分木の member になり、根の drain が数える）。
                var plan = PlanSubtreeClose(new List<SceneInstance>(1) { group.Root });

                // (B) 観測と外部の code。
                for (var i = 0; i < group.Members.Count; i++)
                {
                    group.Members[i].MarkClosing();
                }

                RunSubtreeClosePlan(plan);
                FireGroupCancel(group);

                var memberPairs = CurrentPairsOf(group);
                await AwaitRemainingInFlightLoads(memberPairs);

                // 回収より前に撤去を始めていた member（別の executor が持つ物）は、その終端を待つ。終端した member には触らない。
                // 根をこの回収が外す（根を別の executor が持たない。ReclaimRootAsync と同じ述語）時、祖先の閉鎖の印だけを持つ
                // Active な member を引き取る別の flow は無い（印は根自身の閉じの物か、Active でない根の終端を待つ祖先の drain の物）。
                // 根の撤去・取消の掃除が所有を取って外すので待たない。
                var rootReclaimedHere = RootReclaimedHere(group);
                for (var i = memberPairs.Count - 1; i >= 0; i--)
                {
                    var memberPair = memberPairs[i];
                    var ancestorMarked = ContainsReference(ownedElsewhere, memberPair.Lifetime) && !rootReclaimedHere;
                    if (HeldByOtherExecutor(memberPair, ancestorMarked))
                    {
                        await AwaitTerminal(memberPair.Lifetime);
                    }
                }

                // 根を状態に応じて撤去か取消の掃除で回収する（根の部分木の NecessaryAlways の子も同じ flow が外す）。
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
        /// どの手順が段を進めたかに依らず Failed（自分の例外）。ParentRemoved の子を待つ旧い入口は、今と同じく元の例外で戻る。
        /// 合流は閉じるが、service の公開の終わり（待ち手の継続）は閉じ始めの区間の後で行う。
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

                member.MarkClosingQuietly();
            }
        }

        /// <summary>群の根を、状態に応じて撤去・取消の掃除で回収する。別の executor が持つ根はその終端を待つ（上で待った）。</summary>
        private async UniTask ReclaimRootAsync(SceneGroup group)
        {
            if (!_currentScenes.TryGetValue(group.Root.Identity, out var rootPair)
                || !ReferenceEquals(rootPair.Lifetime, group.Root)
                || group.Root.IsEnded)
            {
                return;
            }

            var lifecycle = rootPair.SceneBase.Lifecycle;
            if (HeldByOtherExecutor(rootPair, group.Root.ClosedByAncestor))
            {
                await AwaitTerminal(group.Root);
            }
            else if (lifecycle.IsActive)
            {
                await RemoveScene(rootPair);
            }
            else
            {
                await CleanupCanceledScene(rootPair);
            }
        }

        /// <summary>
        /// 群の根をこの回収が外すか。ReclaimRootAsync が根の終端を待たずに自分で外す（Active なら撤去、でなければ取消の掃除）
        /// 時と同じ述語にする: 根が辞書のその世代で、終わっておらず、別の executor が持たない（HeldByOtherExecutor が false）。
        /// 根の撤去・掃除は、根の閉じで印を持つ所有の無い Active な子孫の所有を取って 1 回の 3 相で外す。
        /// 根が Active でも所有・撤去の開始・祖先の閉鎖の印が無ければ（例: Ready の前の Remove の保留で印だけを立てた根が
        /// OnStabled で投げた）この回収が外す。2 つの判定が食い違うと、根自身の閉じが子に立てた印を別の executor の物と読み、
        /// Ready に達しない根の保留の撤去という来ない executor を待ち続ける。群の外の祖先が閉じた時は根にも印が立つので待つ。
        /// </summary>
        private bool RootReclaimedHere(SceneGroup group)
        {
            if (!_currentScenes.TryGetValue(group.Root.Identity, out var rootPair)
                || !ReferenceEquals(rootPair.Lifetime, group.Root)
                || group.Root.IsEnded)
            {
                return false;
            }

            return !HeldByOtherExecutor(rootPair, group.Root.ClosedByAncestor);
        }

        /// <summary>
        /// 別の executor が終端まで外す世代か。撤去の所有があるか撤去が始まっている物、または祖先の閉鎖の印があり Active に着いている物
        /// （祖先の flow が cohort に引き取る）。印があっても Active に着いていない失敗世代は、祖先の flow が引き取れない
        /// （drain は Active か終端を待つ）ので、回収が終端まで受け持つ。待つと祖先の drain と回収が互いを待つ。
        /// </summary>
        private static bool HeldByOtherExecutor(ScenePair pair, bool closedByAncestor)
        {
            var lifecycle = pair.SceneBase.Lifecycle;
            return pair.Claim != null || lifecycle.IsUnloadStarted || (closedByAncestor && lifecycle.IsActive);
        }

        /// <summary>
        /// 取消を決めた群を掃除する（群ごとに 1 回）。群の進行中の PreLoad が決着するのを待ってから、根から取消の掃除を行う。
        /// 掃除の中の片付けの例外は記録して進み、実体の解放の失敗はその個体を ReleaseFailed の終端にする（掃除は止まらない）。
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
                    && !rootPair.SceneBase.Lifecycle.IsUnloadStarted)
                {
                    if (rootPair.SceneBase.Lifecycle.IsActive)
                    {
                        await RemoveScene(rootPair);
                    }
                    else
                    {
                        await CleanupCanceledScene(rootPair);
                    }
                }
            }
            catch (Exception ex)
            {
                LogUnlessClosed(ex);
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
                if (member.IsEnded)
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
