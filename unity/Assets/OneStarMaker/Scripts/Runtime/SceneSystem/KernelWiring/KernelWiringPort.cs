#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    // K2b の仮配線: 中核が始めろと言った段を、今の I/O の口と hook で実際に行い、終わりを中核へ返す。
    // port の 3 つの method は例外を外へ出さない（途中で投げると、中核が効果の列を最初から渡し直す）。

    public partial class SceneDirector
    {
        private sealed partial class KernelWiring : IKernelPort
        {
            private readonly SceneDirector _director;

            /// <summary>立てば、以後の公開の入口が例外を投げる（旧い手順へ入った、adapter の誤り、遷移の拒否）。</summary>
            private string? _broken;

            private SceneKernel? _kernel;

            internal KernelWiring(SceneDirector director)
            {
                _director = director;
                KernelWiringRecord.Write("DIRECTOR", director.DirectorObservationId);
            }

            /// <summary>
            /// 中核。定義の木は構築の後に変わらないので、最初に使う時に作る（test は Director を作った後に木を足す事がある）。
            /// </summary>
            internal SceneKernel Kernel => _kernel ??= new SceneKernel(BuildDefinitions(_director._sceneResourceMap), this);

            internal bool HasKernel => _kernel != null;

            private static KernelDefinitions BuildDefinitions(SceneResourceMap map)
            {
                var definitions = new List<KernelDefinition>();
                var visited = new HashSet<string>(StringComparer.Ordinal);
                foreach (SceneResource resource in map.RegisteredResources)
                {
                    Visit(resource);
                }

                return new KernelDefinitions(definitions);

                void Visit(SceneResource resource)
                {
                    // SceneResource は UnityEngine.Object。破棄済みを通さない。
                    if (resource == null || visited.Contains(resource.Identity))
                    {
                        return;
                    }

                    SceneResource? parent = resource.Parent;
                    if (parent != null)
                    {
                        Visit(parent);
                    }

                    visited.Add(resource.Identity);
                    definitions.Add(new KernelDefinition(resource.Identity, parent == null ? null : parent.Identity, KindOf(resource, parent)));
                }
            }

            private static KernelChildKind KindOf(SceneResource resource, SceneResource? parent)
            {
                if (parent == null)
                {
                    return KernelChildKind.Root;
                }

                // 親の一覧に無い子は、今の Director も自動では作らない。
                bool listed = false;
                foreach (SceneResource child in parent.Children)
                {
                    listed |= child == resource;
                }

                return !listed ? KernelChildKind.OnDemand : resource.LoadType switch
                {
                    LoadType.NecessaryAlways => KernelChildKind.Required,
                    LoadType.IncrementalAlways => KernelChildKind.Incremental,
                    _ => KernelChildKind.OnDemand,
                };
            }

            // ── IKernelPort ──────────────────────────────────────────

            public void StartStage(KernelInstance instance, KernelStage stage)
            {
                try
                {
                    KernelNode node = NodeOf(instance);
                    if (KernelWiringRecord.IsOn)
                    {
                        KernelWiringRecord.Stage(_director.DirectorObservationId, node.Instance.Identity + "#" + node.Facts.Generation, stage.ToString());
                    }

                    if (stage == KernelStage.PreLoad)
                    {
                        node.PreLoadCancel = new CancellationTokenSource();
                    }

                    node.OpenStages++;
                    RunStage(node, stage).Forget();
                }
                catch (Exception ex)
                {
                    AdapterError("START_STAGE", stage + " " + ex);
                }
            }

            public void RequestCancel(KernelInstance instance, KernelStage stage)
            {
                KernelNode? node = null;
                try
                {
                    node = NodeOf(instance);
                    node.PreLoadCancel?.Cancel();
                }
                catch (AggregateException callbackFailures)
                {
                    foreach (Exception inner in callbackFailures.InnerExceptions)
                    {
                        LogCleanupFailure(node!.Instance, "cancel callback", inner);
                    }
                }
                catch (Exception ex)
                {
                    AdapterError("REQUEST_CANCEL", ex.ToString());
                }
            }

            public void Receive(in KernelEffect effect)
            {
                try
                {
                    Apply(effect);
                }
                catch (Exception ex)
                {
                    AdapterError("RECEIVE_" + effect.Kind, ex.ToString());
                }
            }

            // ── 段 ───────────────────────────────────────────────────

            private async UniTaskVoid RunStage(KernelNode node, KernelStage stage)
            {
                KernelStageResult result;
                try
                {
                    result = await StageBody(node, stage);
                }
                catch (Exception ex)
                {
                    _faults.Store(node.Facts, stage, ex);
                    result = stage == KernelStage.PhysicalUnload || stage == KernelStage.ScopeRelease ? KernelStageResult.ReleaseFailed
                        : ex is OperationCanceledException ? KernelStageResult.Canceled
                        : KernelStageResult.Failed;
                }

                // 終わった個体の戻りの失敗だけは、中核が必ず LateFailureRecorded を返す。成功は何も返さない。閉鎖の後は入口で捨てられる。
                node.LateFailurePending |= result != KernelStageResult.Succeeded && node.Facts.IsEnded && !Kernel.IsDisposed;
                try
                {
                    Kernel.Complete(node.Facts, stage, result);
                }
                catch (Exception ex)
                {
                    // 中核の pump の例外（上限など）。続きを進める呼び手が居ないので記録する。
                    AdapterError("KERNEL_COMPLETE", ex.ToString());
                }

                node.OpenStages--;
                RetireIfDone(node);
            }

            private async UniTask<KernelStageResult> StageBody(KernelNode node, KernelStage stage)
            {
                if (stage == KernelStage.PreLoad)
                {
                    return await PreLoad(node);
                }

                if (node.Pair == null)
                {
                    return KernelStageResult.Succeeded; // SceneBase の無い個体（factory の失敗）の片付けは空。
                }

                string identity = node.Instance.Identity;
                SceneBase scene = node.Pair.SceneBase;
                switch (stage)
                {
                    case KernelStage.PhysicalLoad:
                        // 子の priority は今と同じく既定値、Add が作った祖先と対象は Add の値。
                        (bool backend, GameObject[] roots) = await _director.PerformUnitySceneLoad(
                            identity, node.Resource, node.Add?.Options.Priority ?? 100);
                        node.Pair.BackendSceneLoaded = backend;
                        node.Roots = roots;
                        return KernelStageResult.Succeeded;

                    case KernelStage.Logic:
                        scene.Initialize(node.Roots);
                        if (Kernel.IsClosed(node.Facts))
                        {
                            return KernelStageResult.Interrupted;
                        }

                        await scene.ExecuteLoaded(CancellationToken.None);
                        return KernelStageResult.Succeeded;

                    case KernelStage.ViewIn:
                        if (scene.UIView != null)
                        {
                            await _director._uiCommon.AddUIView(identity, scene.UIView, CancellationToken.None);
                        }

                        return KernelStageResult.Succeeded;

                    case KernelStage.Stabled:
                        await scene.ExecuteStabled();
                        return KernelStageResult.Succeeded;

                    case KernelStage.ViewOut:
                        await _director._uiCommon.RemoveUIView(identity);
                        return KernelStageResult.Succeeded;

                    case KernelStage.LogicExit:
                        return await CleanupHook(node, stage, scene.RunPreUnloadHook);

                    case KernelStage.PhysicalUnload:
                        await _director.PerformUnitySceneUnload(identity, node.Pair.BackendSceneLoaded);
                        return KernelStageResult.Succeeded;

                    case KernelStage.PreLoadExit:
                        // hook を始めずに終えた PreLoad（表示の失敗・表示の待ちの間の取消）の出口は空。
                        return node.PreLoadHookStarted
                            ? await CleanupHook(node, stage, scene.RunAfterUnloadHook)
                            : KernelStageResult.Succeeded;

                    case KernelStage.ScopeRelease:
                        _director._assetManagement.ReleaseScene(identity);
                        _director.RunCleanupSync(node.Instance, "Dispose", scene.Dispose);
                        return KernelStageResult.Succeeded;

                    default:
                        throw new InvalidOperationException("unknown stage " + stage);
                }
            }

            private async UniTask<KernelStageResult> PreLoad(KernelNode node)
            {
                CancellationToken ct = node.PreLoadCancel!.Token;
                KernelAdd? add = node.Add;
                if (add?.Options.BeforeBody is { } gate)
                {
                    // 旧い入口の先発の表示。Show は外側が呼び、ここは待つだけ。
                    Exception? showFailure = await gate;
                    if (showFailure != null)
                    {
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(showFailure).Throw();
                    }
                }

                _director.ThrowIfClosed();
                if (ct.IsCancellationRequested)
                {
                    return KernelStageResult.Canceled;
                }

                if (node.ScopeFailure != null)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(node.ScopeFailure).Throw();
                }

                IProgress<SceneLoadProgress>? progress = add?.Options.Progress;
                if (progress != null && !add!.PreLoadReported)
                {
                    add.PreLoadReported = true;
                    progress.Report(new SceneLoadProgress(SceneLoadPhase.PreLoadStarted, true, add.Identity));
                }

                node.PreLoadHookStarted = true;
                await node.Pair!.SceneBase.RunPreLoadHook(ct);
                if (node.Creator != null && !_director._closed)
                {
                    // 共有 context と進捗は対象の個体だけ。時点は今と同じく、対象の PreLoad の後・実体のロードの前。
                    if (add!.Options.Context != null)
                    {
                        node.Pair.SceneBase.SetContext(add.Options.Context);
                    }

                    progress?.Report(new SceneLoadProgress(SceneLoadPhase.PreLoadCompleted, true, add.Identity));
                    progress?.Report(new SceneLoadProgress(SceneLoadPhase.UnitySceneLoading, false, add.Identity));
                }

                return KernelStageResult.Succeeded;
            }

            /// <summary>片付けの hook。例外は控えて失敗で返す（中核が CleanupFailureRecorded を出し、撤去は続く）。</summary>
            private async UniTask<KernelStageResult> CleanupHook(KernelNode node, KernelStage stage, Func<Action<string, Exception>, UniTask> hook)
            {
                Exception? failure = null;
                await hook((_, ex) => failure = ex);
                if (failure == null)
                {
                    return KernelStageResult.Succeeded;
                }

                _faults.Store(node.Facts, stage, failure);
                return KernelStageResult.Failed;
            }

            // ── 印 ───────────────────────────────────────────────────

            internal void OldPath(string name)
            {
                KernelWiringRecord.OldPath(_director.DirectorObservationId, name);
                _broken ??= "entered the old path: " + name;
            }

            internal void InternalRead(string name) => KernelWiringRecord.InternalRead(_director.DirectorObservationId, name);

            private void AdapterError(string kind, string detail)
            {
                KernelWiringRecord.Error(_director.DirectorObservationId, kind, detail);
                _broken ??= kind + ": " + detail;
                Debug.LogError("[KernelWiring] " + kind + ": " + detail);
            }

            private void ThrowIfBroken()
            {
                if (_broken != null)
                {
                    throw new InvalidOperationException("[KernelWiring] the wiring is broken: " + _broken);
                }
            }
        }
    }
}
