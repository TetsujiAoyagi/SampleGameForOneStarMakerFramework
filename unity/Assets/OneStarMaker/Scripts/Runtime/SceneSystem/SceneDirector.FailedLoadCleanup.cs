#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Failed load recovery ───
    // 通常例外で失敗した Add が作った newlyCreated 個体だけを回収する。
    // 公開 API / SceneState 値 / SceneEventType は増やさない。
    //
    // 二次例外はログして元の Add 例外を隠さない。ただし個体を PreUnloading のまま
    // 辞書に残すと、後続 AddScene の旧個体の通過待ち（撤去・取消へ進んだ組が辞書から外れるまで待つ）
    // が解けなくなる。合流で例外を握るのは伝搬だけ。残った個体は再開する。
    // 回収は作成時の組だけを相手にし、await の後は現在の組と照合する。

    public partial class SceneDirector
    {
        /// <summary>
        /// この Add が作った個体を到達状態に応じて回収する。
        /// 二次例外はログし、呼び出し元の元例外を隠さない。
        /// 回収の対象は作成時の組に絞る。await の後は現在の組と照合し、同じ名前の次の個体や別個体のロードに触れない。
        /// </summary>
        private async UniTask RecoverFailedLoadAsync(List<ScenePair> newlyCreatedScenes)
        {
            try
            {
                await AwaitRemainingInFlightLoads(newlyCreatedScenes);

                var activeRoots = new List<ScenePair>();
                var stillLoading = new List<ScenePair>();
                var reclaimedStable = new List<ScenePair>();

                // 子から親へ。cancel cleanup と同じ。
                // 1個体の再開失敗で兄弟の回収を止めない。
                for (var i = newlyCreatedScenes.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        await ClassifyOrResumeCreatedScene(
                            newlyCreatedScenes[i], newlyCreatedScenes, activeRoots, stillLoading, reclaimedStable);
                    }
                    catch (Exception ex)
                    {
                        LogUnlessClosed(ex);
                    }
                }

                for (var i = 0; i < activeRoots.Count; i++)
                {
                    await RemoveSceneOrResume(activeRoots[i]);
                }

                for (var i = 0; i < stillLoading.Count; i++)
                {
                    var pair = stillLoading[i];
                    if (!IsCurrentOrThrowIfClosed(pair))
                    {
                        continue;
                    }

                    try
                    {
                        await CleanupCanceledScene(pair);
                    }
                    catch (Exception ex)
                    {
                        LogUnlessClosed(ex);
                    }
                }

                // Stable 後のフックが投げても、親が回収を予約した組だけは回収する（予約の無い個体は従来どおり残る）。
                for (var i = 0; i < reclaimedStable.Count; i++)
                {
                    var pair = reclaimedStable[i];
                    if (!IsCurrentOrThrowIfClosed(pair))
                    {
                        continue;
                    }

                    pair.ParentReclaim = false;
                    pair.PendingUnload = false;
                    await RemoveSceneOrResume(pair);
                }
            }
            catch (Exception cleanupEx)
            {
                LogUnlessClosed(cleanupEx);
            }
            finally
            {
                // 二次回収が再度失敗しても、pending を残すと後続 Unload / Add が詰まる。
                // 外すのはこの Add が作った組の保留だけ（同じ名前の次の個体の保留は残す）。
                for (var i = 0; i < newlyCreatedScenes.Count; i++)
                {
                    newlyCreatedScenes[i].PendingUnload = false;
                }
            }

            LogLeftoverCreatedScenes(newlyCreatedScenes);
        }

        private async UniTask ClassifyOrResumeCreatedScene(
            ScenePair pair,
            List<ScenePair> created,
            List<ScenePair> activeRoots,
            List<ScenePair> stillLoading,
            List<ScenePair> reclaimedStable)
        {
            if (!IsCurrent(pair))
            {
                return;
            }

            // in-flight の撤去は所有を外してから完了通知する。
            // 成功していれば個体はもう無い。失敗していれば IsUnloadStarted のまま残る。
            if (pair.Claim != null)
            {
                await ObserveCompletedTask(pair.Claim.Completion.Task);
            }

            if (!IsCurrentOrThrowIfClosed(pair))
            {
                return;
            }

            var lifecycle = pair.SceneBase.Lifecycle;
            if (lifecycle.State == SceneState.Stable)
            {
                if (pair.ParentReclaim)
                {
                    reclaimedStable.Add(pair);
                }

                return;
            }

            if (lifecycle.IsUnloadStarted)
            {
                await ResumeUnloadFromCurrentState(pair);
                return;
            }

            ClassifyFailedScene(pair, created, activeRoots, stillLoading);
        }

        private void ClassifyFailedScene(
            ScenePair pair,
            List<ScenePair> created,
            List<ScenePair> activeRoots,
            List<ScenePair> stillLoading)
        {
            var lifecycle = pair.SceneBase.Lifecycle;

            // Add 完了後の TransitionPlan 失敗などはロード失敗ではない。
            // Planner は Stable のまま残し、ExecuteTransitionPlan 側が throw する。
            if (lifecycle.State == SceneState.Stable)
            {
                return;
            }

            // Initializing。親もこの Add の active 個体なら RemoveScene(親) が子孫をまとめて落とす。
            if (lifecycle.IsActive)
            {
                if (IsRootAmongCreatedActive(pair, created))
                {
                    activeRoots.Add(pair);
                }

                return;
            }

            if (lifecycle.IsInLoadingPhase)
            {
                stillLoading.Add(pair);
            }
        }

        /// <summary>
        /// この Add が作った active 集合の根か。
        /// 親が同じ Add の Initializing/Stable なら子は RemoveScene(親) に任せる。
        /// Incremental 子だけが失敗したときは親が created に無いので、子自身が根になる。
        /// </summary>
        private bool IsRootAmongCreatedActive(ScenePair pair, List<ScenePair> created)
        {
            var parent = pair.SceneBase.SceneResource.Parent;
            if (parent == null)
            {
                return true;
            }

            if (!_currentScenes.TryGetValue(parent.Identity, out var parentPair))
            {
                return true;
            }

            if (!created.Contains(parentPair))
            {
                return true;
            }

            return !parentPair.SceneBase.Lifecycle.IsActive;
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
                    await PerformUnitySceneUnload(pair.Identity, pair.BackendSceneLoaded);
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

        private async UniTask RemoveSceneOrResume(ScenePair pair)
        {
            try
            {
                await RemoveScene(pair);
            }
            catch (Exception ex)
            {
                LogUnlessClosed(ex);
            }

            try
            {
                if (IsCurrentOrThrowIfClosed(pair) && pair.SceneBase.Lifecycle.IsUnloadStarted)
                {
                    await ResumeUnloadFromCurrentState(pair);
                }
            }
            catch (Exception resumeEx)
            {
                LogUnlessClosed(resumeEx);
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

        private void LogLeftoverCreatedScenes(List<ScenePair> newlyCreatedScenes)
        {
            if (_closed)
            {
                return;
            }

            for (var i = 0; i < newlyCreatedScenes.Count; i++)
            {
                var pair = newlyCreatedScenes[i];
                if (!IsCurrent(pair))
                {
                    continue;
                }

                if (pair.SceneBase.Lifecycle.State == SceneState.Stable)
                {
                    continue;
                }

                Debug.LogError(
                    $"[SceneDirector] Failed-load recovery left {pair.Identity} in {pair.SceneBase.Lifecycle.State}");
            }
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
