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
    // K2b の仮配線: 中核の事実と効果を、今の公開の型（SceneInstance・SceneRequest・SceneRemoval・SceneEvent）と、
    // SceneState・_currentScenes の写しへ移す。同期に読む値は SceneInstance / SceneRequest が中核の事実を直接読む。
    // ここで効果を受けて進めるのは、参照の生成・結果の固定・通知と継続だけで、段や要求の行き先を決めない。

    public partial class SceneDirector
    {
        /// <summary>1 回の Add の付帯の値。その Add が作った個体だけに付く。</summary>
        private sealed class KernelAdd
        {
            internal readonly string Identity;
            internal readonly bool Legacy;
            internal readonly CancellationToken Token;
            internal readonly BuildOptions Options;
            internal SceneRequest? Request;
            internal bool PreLoadReported;
            /// <summary>この Add の要求が、対象の個体を作った（合流でない）。</summary>
            internal bool IsCreator;

            internal KernelAdd(string identity, bool legacy, CancellationToken token, BuildOptions options)
            {
                Identity = identity;
                Legacy = legacy;
                Token = token;
                Options = options;
            }
        }

        /// <summary>中核の 1 つの個体に付く、外の世界の物。</summary>
        private sealed class KernelNode
        {
            internal readonly KernelInstance Facts;
            internal readonly SceneInstance Instance;
            internal readonly SceneResource Resource;
            /// <summary>この個体を作った Add。中核が作った子では null。</summary>
            internal readonly KernelAdd? Add;
            internal readonly List<SceneRequest> Requests = new List<SceneRequest>(1);
            /// <summary>この個体を対象として作った要求（作った Add の対象の時だけ）。</summary>
            internal SceneRequest? Creator;
            internal ScenePair? Pair;
            /// <summary>scope の生成（factory・注入）の失敗。PreLoad の段の失敗として返す。</summary>
            internal Exception? ScopeFailure;
            internal CancellationTokenSource? PreLoadCancel;
            internal bool PreLoadHookStarted;
            internal GameObject[] Roots = Array.Empty<GameObject>();
            /// <summary>PreUnloading を通った（論理に入った個体の片付け）。終わりの通知の種類を選ぶ。</summary>
            internal bool LeftThroughLogic;
            /// <summary>旧い Unload が、必須の鎖の上の親を待つ Remove を出した。</summary>
            internal bool LegacyUnloadDeferred;
            /// <summary>子孫に、新しい入口の要求が一度でも在った（終わった子は中核の一覧から消えるので、受理の時に上へ書く）。</summary>
            internal bool HasNewRequestBelow;

            // ── 控えを外す条件（Retire）。どれも配線が自分で数える ──
            /// <summary>終わりの効果を受けた。</summary>
            internal bool EndApplied;
            /// <summary>始めて、まだ戻っていない段（撤去が待たない OnStabled・切り離した ViewIn を含む）。</summary>
            internal int OpenStages;
            /// <summary>まだ決着していない Remove。</summary>
            internal int OpenRemovals;
            /// <summary>終わった後に戻った失敗を中核へ渡し、LateFailureRecorded を待っている。</summary>
            internal bool LateFailurePending;
            /// <summary>どの要求も報告しない失敗。個体の終わりを公開した後にログする。</summary>
            internal Exception? FailureToLogAtEnd;

            internal KernelNode(KernelInstance facts, SceneInstance instance, SceneResource resource, KernelAdd? add)
            {
                Facts = facts;
                Instance = instance;
                Resource = resource;
                Add = add;
            }
        }

        private sealed partial class KernelWiring
        {
            private readonly Dictionary<KernelInstance, KernelNode> _nodes = new Dictionary<KernelInstance, KernelNode>();
            private readonly Dictionary<KernelRequest, SceneRequest> _requests = new Dictionary<KernelRequest, SceneRequest>();
            private readonly Dictionary<KernelRemoval, SceneRemoval> _removals = new Dictionary<KernelRemoval, SceneRemoval>();
            private readonly KernelWiringFaults _faults = new KernelWiringFaults();

            // 中核の API の呼び出しの間だけ立つ。再入でない呼び出しでは最初の効果が、再入の呼び出しでは API の戻りが使って消す。
            private KernelAdd? _currentAdd;
            private SceneRemoval? _currentRemoval;

            /// <summary>最後に受理した要求が対象の個体を作った時の、その要求（IsCreator が、受理の直後に 1 回だけ読む）。</summary>
            private SceneRequest? _lastCreator;

            /// <summary>作った KernelNode の数。中核の個体の番号と同じ順に作っている事の検査に使う。</summary>
            private int _createdNodes;

            /// <summary>
            /// 中核の個体に付く物。無ければ、親から順に作る（InstanceCreated の効果と、再入の Add の戻りの早い方で呼ばれる）。
            /// Add の呼び出しの間に新しく作る個体は、その Add が作った物である: 他の個体は、作られた時の効果でもう持っている。
            /// </summary>
            private KernelNode NodeOf(KernelInstance facts)
            {
                if (_nodes.TryGetValue(facts, out KernelNode? known))
                {
                    return known;
                }

                KernelNode? parent = facts.Parent == null ? null : NodeOf(facts.Parent);
                string identity = Kernel.Definitions.NameOf(facts.Name);
                if (facts.Id != _createdNodes)
                {
                    // 控えを外した個体を引いたか、効果より先に別の個体を作った。
                    AdapterError("NODE_ORDER", identity + " id=" + facts.Id + " created=" + _createdNodes);
                }

                _createdNodes++;
                var instance = new SceneInstance(_director, identity, ++_director._sequence)
                {
                    KernelFacts = facts,
                    Build = new UniTaskCompletionSource(),
                };
                instance.BindParent(parent?.Instance);
                var node = new KernelNode(facts, instance, _director._sceneResourceMap.GetSceneResource(identity)!, _currentAdd);
                _nodes.Add(facts, node);
                return node;
            }

            /// <summary>
            /// 終わった個体の控えを外す。中核は、終わり → 要求の決着 → 撤去の決着の順に知らせるので、その全部と、始めた段の戻りの後に外す。
            /// 解放の失敗の例外は、終わりの効果で SceneInstance へ移してある。
            /// </summary>
            private void RetireIfDone(KernelNode node)
            {
                if (node.EndApplied && node.Requests.Count == 0 && node.OpenRemovals == 0 && node.OpenStages == 0 && !node.LateFailurePending)
                {
                    _nodes.Remove(node.Facts);
                    _faults.Forget(node.Facts);
                }
            }

            /// <summary>観測の test 用: 個体・要求・Remove を持つ入れ物の数（入れ物の一覧は HANDOFF §6）。</summary>
            internal string DescribeReferences()
            {
                int generations = 0, children = 0, pending = 0;
                for (int n = 0; n < Kernel.Definitions.Count; n++)
                {
                    generations += Kernel.Slots.Generations(n).Count;
                }

                foreach (KernelInstance x in Kernel.Instances)
                {
                    children += x.Children.Count;
                    pending += x.PendingRequests.Count + x.PendingRemovals.Count;
                }

                return "kernel_instances=" + Kernel.Instances.Count + " kernel_generations=" + generations + " kernel_children=" + children
                   + " kernel_pending=" + pending + " kernel_completions=" + Kernel.PendingCompletionCount
                   + " nodes=" + _nodes.Count + " requests=" + _requests.Count + " removals=" + _removals.Count
                   + " current_call=" + ((_currentAdd == null ? 0 : 1) + (_currentRemoval == null ? 0 : 1))
                   + " faults=" + _faults.EntryCount + " quarantined_names=" + _faults.QuarantinedNameCount;
            }

            internal int LiveInstanceCount => HasKernel ? Kernel.Instances.Count : 0;

            // ── 効果 ─────────────────────────────────────────────────

            private void Apply(in KernelEffect e)
            {
                KernelNode node = NodeOf(e.Instance);
                switch (e.Kind)
                {
                    case KernelEffectKind.ScopeCreated:
                        CreateScope(node);
                        break;
                    case KernelEffectKind.StateChanged:
                        ApplyState(node, e.State);
                        break;
                    case KernelEffectKind.Added:
                        node.Instance.PublishService(node.Pair!.SceneBase);
                        Notify(SceneEventType.Added, node, SceneState.Stable, node.Pair.SceneBase.Lifecycle.LastPhaseElapsedMs);
                        break;
                    case KernelEffectKind.InstanceReady:
                        ApplyReady(node);
                        break;
                    case KernelEffectKind.InstanceClosed:
                        ApplyClosed(node, e.CloseReason, e.ClosureRoot);
                        break;
                    case KernelEffectKind.NameQuarantined:
                        ApplyQuarantined(node);
                        break;
                    case KernelEffectKind.SlotReleased:
                        if (node.Pair != null && _director._currentScenes.TryGetValue(node.Instance.Identity, out ScenePair? held)
                            && ReferenceEquals(held, node.Pair))
                        {
                            _director._currentScenes.Remove(node.Instance.Identity);
                        }

                        break;
                    case KernelEffectKind.InstanceEnded:
                        ApplyEnded(node, e.EndReason);
                        break;
                    case KernelEffectKind.RequestAccepted:
                        AcceptRequest(e.Request!);
                        break;
                    case KernelEffectKind.RequestSettled:
                        SettleRequest(node, e.Request!);
                        break;
                    case KernelEffectKind.RemovalAccepted:
                        AcceptRemoval(e.Removal!);
                        if (KernelRequests.IsLeaving(node.Facts))
                        {
                            // 遅らせた Remove も受理の時点で合流を閉じ、service の公開を終える（閉じた時の効果は後で来る）。
                            node.Instance.MarkClosing();
                        }

                        break;
                    case KernelEffectKind.RemovalSettled:
                        SettleRemoval(node, e.Removal!);
                        break;
                    case KernelEffectKind.LateFailureRecorded:
                        if (_faults.LastOf(node.Facts) is { } late && !(late is OperationCanceledException) && !_director._closed)
                        {
                            LogCleanupFailure(node.Instance, "a stage that returned after the close", late);
                        }

                        node.LateFailurePending = false;
                        break;
                    case KernelEffectKind.CleanupFailureRecorded:
                        if (_faults.Find(node.Facts, e.Stage) is { } cleanup && !_director._closed)
                        {
                            LogCleanupFailure(node.Instance, CleanupName(e.Stage), cleanup);
                        }

                        break;
                }

                RetireIfDone(node);
            }

            private static string CleanupName(KernelStage stage) => stage switch
            {
                KernelStage.LogicExit => "OnPreUnLoadedImpl",
                KernelStage.PreLoadExit => "OnAfterUnLoadedImpl",
                _ => stage.ToString(),
            };

            /// <summary>SceneBase を作り、注入し、_currentScenes の写しへ入れる。失敗は PreLoad の段の失敗として返す。</summary>
            private void CreateScope(KernelNode node)
            {
                string identity = node.Instance.Identity;
                try
                {
                    SceneBase scene = _director._sceneFactory.CreateSceneClass(node.Resource, _director, _director)
                        ?? throw new InvalidOperationException($"SceneFactory returned null for: {identity}");
                    if (_director._closed)
                    {
                        // factory の中で閉鎖された。未登録のまま 1 回だけ破棄する。
                        scene.Dispose();
                        return;
                    }

                    var pair = new ScenePair(identity, scene, node.Instance);
#if UNITY_EDITOR
                    if (_director._contentLoader != null && _director._contentLoader.DeclaresAlreadyLoadedScene(identity))
                    {
                        pair.BackendSceneLoaded = true;
                    }
#endif
                    if (_director._currentScenes.TryGetValue(identity, out _))
                    {
                        AdapterError("SCOPE_OVERLAP", identity);
                    }

                    _director._currentScenes[identity] = pair;
                    node.Pair = pair;
                    node.Instance.IsRegistered = true;
                    scene.BindAssets(_director._assetManagement, SceneContentBinding.FromResource(
                        node.Resource, _director._useContentDirectory, _director._sceneVariant));
                    scene.BindDirectorClosed(_director._closedToken);
                    scene.BindInstance(_director, node.Instance, _director, _director, _director._transitions);
                }
                catch (Exception ex)
                {
                    node.ScopeFailure = ex;
                }
            }

            /// <summary>候補の時に SceneState を遷移させる唯一の所。</summary>
            private void ApplyState(KernelNode node, SceneState state)
            {
                if (state == SceneState.PreUnloading)
                {
                    node.LeftThroughLogic = true;
                }

                if (node.Pair == null)
                {
                    return; // factory が失敗した個体。遷移する SceneBase が無い。
                }

                SceneLifecycleManager lifecycle = node.Pair.SceneBase.Lifecycle;
                try
                {
                    lifecycle.TransitionTo(state);
                }
                catch (InvalidOperationException ex)
                {
                    AdapterError("TRANSITION_REJECTED", node.Instance + " " + ex.Message);
                    return;
                }

                Notify(SceneEventType.StateChanged, node, state, state == SceneState.PreLoading ? 0 : lifecycle.LastPhaseElapsedMs);
            }

            private void ApplyReady(KernelNode node)
            {
                SceneInstance instance = node.Instance;
                instance.FixReady();
                var settled = new List<SceneRequest>(node.Requests.Count);
                foreach (SceneRequest request in node.Requests)
                {
                    if (!request.IsFixed && request.Status == SceneRequestStatus.Ready)
                    {
                        settled.Add(request);
                    }
                }

                ChooseLegacyDriver(instance, settled);
                Notify(SceneEventType.Ready, node, SceneState.Stable, 0);
                instance.PublishReady();
            }

            private void ApplyClosed(KernelNode node, KernelCloseReason reason, KernelInstance? closureRoot)
            {
                SceneInstance instance = node.Instance;
                KernelInstance facts = node.Facts;
                if (reason == KernelCloseReason.Failed)
                {
                    Exception? failure = _faults.FailureOf(facts);
                    instance.DecideReason(SceneEndReason.Failed, failure);
                    if (failure == null && !facts.Abandoned)
                    {
                        AdapterError("FAULT_MISSING", instance.ToString());
                    }

                    ReportFailure(node, failure);
                }
                else
                {
                    instance.DecideReason(ReasonOf(reason));
                    if (reason == KernelCloseReason.ParentClosed && closureRoot is { Closed: KernelCloseReason.Failed } root
                        && _faults.FailureOf(root) is { } cause && !(cause is OperationCanceledException))
                    {
                        // 旧い AddScene は、祖先の失敗で Ready に達しなかった時も元の例外を投げる。
                        instance.LegacyFailure ??= cause;
                    }
                }

                if (node.LegacyUnloadDeferred)
                {
                    instance.ReadyRemoval = instance.Build!.Task;
                }

                instance.MarkClosing();
            }

            /// <summary>要求が報告しない失敗のログ（逐次の子と、子孫の新しい要求だけが在る祖先）。例外ごとに 1 回。</summary>
            private void ReportFailure(KernelNode node, Exception? failure)
            {
                if (failure == null || _director._closed)
                {
                    return;
                }

                if (Kernel.Definitions.KindOf(node.Facts.Name) == KernelChildKind.Incremental)
                {
                    Debug.LogError($"[SceneDirector] Incremental load failed: {node.Instance.Identity}: {failure}");
                }
                else if (node.HasNewRequestBelow)
                {
                    // 今と同じく、回収が終わった後に 1 回ログする。
                    node.FailureToLogAtEnd = failure;
                }
            }

            private void ApplyQuarantined(KernelNode node)
            {
                Exception failure = _faults.ReleaseFailureOf(node.Facts)
                    ?? new InvalidOperationException("release failure without an exception: " + node.Instance);
                _faults.Quarantine(node.Facts.Name, failure);
                _director._quarantined.Add(node.Instance);
                if (!_director._closed)
                {
                    Debug.LogException(failure);
                }
            }

            private void ApplyEnded(KernelNode node, KernelEndReason reason)
            {
                SceneInstance instance = node.Instance;
                switch (reason)
                {
                    case KernelEndReason.Disposed:
                        instance.Fix(SceneLifetimeEnd.DirectorClosed);
                        break;
                    case KernelEndReason.ReleaseFailed:
                        instance.FixReleaseFailed(_faults.QuarantineOf(node.Facts.Name)!);
                        break;
                    default:
                        instance.Fix(node.LeftThroughLogic ? SceneLifetimeEnd.Removed : SceneLifetimeEnd.CancelCleanedUp);
                        if (node.Pair != null)
                        {
                            Notify(node.LeftThroughLogic ? SceneEventType.Removed : SceneEventType.CancelCleanedUp, node,
                                node.LeftThroughLogic ? SceneState.AfterUnloading : SceneState.LoadCanceled,
                                node.Pair.SceneBase.Lifecycle.LastPhaseElapsedMs);
                        }

                        break;
                }

                instance.Publish();
                if (node.FailureToLogAtEnd is { } unreported)
                {
                    _director.LogFailureOnce(instance, unreported);
                }

                instance.Build!.TrySetResult();
                node.EndApplied = true;
            }

            // ── 要求と Remove ─────────────────────────────────────────

            /// <summary>要求の参照を作り、付帯の値を結ぶ。取消済みの token はここで取り下げる（段が 1 つも始まらないうちに）。</summary>
            private void AcceptRequest(KernelRequest facts)
            {
                if (_requests.ContainsKey(facts))
                {
                    return; // 再入の Add が、戻った直後に作った。
                }

                KernelAdd add = _currentAdd ?? throw new InvalidOperationException("RequestAccepted without an Add");
                KernelNode node = NodeOf(facts.Instance);
                _currentAdd = null;
                var request = new SceneRequest(add.Identity, node.Instance, add.Legacy, add.Token)
                {
                    KernelFacts = facts,
                    Director = _director,
                };
                add.Request = request;
                _requests.Add(facts, request);
                node.Requests.Add(request);
                if (!add.Legacy)
                {
                    node.Instance.HasNewRequest = true;
                    for (KernelInstance? a = facts.Instance.Parent; a != null; a = a.Parent)
                    {
                        // 終わった親は控えを外している事が在る（子より先に終わるのは閉鎖の時だけ）。
                        if (_nodes.TryGetValue(a, out KernelNode? above))
                        {
                            above.HasNewRequestBelow = true;
                        }
                    }
                }

                if (ReferenceEquals(node.Add, add))
                {
                    node.Creator = request;
                    add.IsCreator = true;
                }

                if (facts.IsSettled || !add.Token.CanBeCanceled)
                {
                    return;
                }

                if (add.Token.IsCancellationRequested)
                {
                    Withdraw(request);
                }
                else
                {
                    request.Registration = add.Token.Register(static state => ((SceneRequest)state!).WithdrawCallback(), request);
                }
            }

            private void SettleRequest(KernelNode node, KernelRequest facts)
            {
                SceneRequest request = _requests[facts];
                _requests.Remove(facts);
                node.Requests.Remove(request);
                SceneAddOutcome outcome = OutcomeOf(node, facts.Outcome);
                request.Fix(outcome);
                request.Registration.Dispose();
                if (!request.Legacy && outcome.End is { Reason: SceneEndReason.Failed } end)
                {
                    _director.LogFailureOnce(node.Instance, end.Failure);
                }

                request.Publish();
            }

            private SceneAddOutcome OutcomeOf(KernelNode node, KernelRequestOutcome outcome)
            {
                switch (outcome.Kind)
                {
                    case KernelRequestOutcomeKind.Ready:
                        return SceneAddOutcome.Ready(node.Instance);
                    case KernelRequestOutcomeKind.Withdrawn:
                        return SceneAddOutcome.Withdrawn(node.Instance);
                    case KernelRequestOutcomeKind.Disposed:
                        return SceneAddOutcome.NotReady(node.Instance, new SceneEnd(SceneEndReason.DirectorClosed, false, null), null);
                    default:
                        Exception? failure = outcome.Reason == KernelCloseReason.Failed ? node.Instance.Failure : null;
                        // 自分の解放の失敗だけ。隔離された前の世代の後ろで待っていた時は、今と同じく隔離の例外が Failure に入る。
                        Exception? cleanup = outcome.ReleaseFailed ? _faults.QuarantineOf(node.Facts.Name) : null;
                        return SceneAddOutcome.NotReady(node.Instance, new SceneEnd(ReasonOf(outcome.Reason), false, failure), cleanup);
                }
            }

            private void AcceptRemoval(KernelRemoval facts)
            {
                if (_currentRemoval != null && !_removals.ContainsKey(facts))
                {
                    _removals.Add(facts, _currentRemoval);
                    NodeOf(facts.Instance).OpenRemovals++;
                    _currentRemoval = null;
                }
            }

            private void SettleRemoval(KernelNode node, KernelRemoval facts)
            {
                if (!_removals.TryGetValue(facts, out SceneRemoval? removal))
                {
                    AdapterError("REMOVAL_UNKNOWN", node.Instance.ToString());
                    return;
                }

                _removals.Remove(facts);
                node.OpenRemovals--;
                if (_director._closed || facts.Outcome.End == KernelEndReason.Disposed)
                {
                    removal.CompleteClosed();
                    return;
                }

                CompleteRemoval(node.Instance, facts.Outcome.SubtreeReleaseFailed, removal);
            }

            /// <summary>Remove の結果を SceneInstance の控えから作る（決着の効果と、控えを外した後の Remove が共に使う）。</summary>
            private void CompleteRemoval(SceneInstance instance, bool subtreeReleaseFailed, SceneRemoval removal)
            {
                // 見限りでは終わりが未定のまま決着する。閉じた理由だけを渡す。
                SceneEnd end = instance.End
                    ?? new SceneEnd(ReasonOf(instance.KernelFacts!.Closed), instance.HasReachedReady, instance.Failure);
                if (!subtreeReleaseFailed)
                {
                    removal.Complete(end);
                    return;
                }

                List<ISceneInstance> failed = _director.CollectSubtreeFailures(instance);
                removal.Fail(new SceneReleaseFailedException(end, failed, failed.Count == 0 ? null : ReleaseFailureOf((SceneInstance)failed[0])));
            }

            /// <summary>解放の失敗の例外。終わった個体は SceneInstance が、終わる前の個体は段の例外の控えが持つ。</summary>
            private Exception? ReleaseFailureOf(SceneInstance instance)
                => instance.ReleaseFailure ?? _faults.ReleaseFailureOf(instance.KernelFacts!);

            private static SceneEndReason ReasonOf(KernelCloseReason reason) => reason switch
            {
                KernelCloseReason.Removed => SceneEndReason.Removed,
                KernelCloseReason.ParentClosed => SceneEndReason.ParentRemoved,
                KernelCloseReason.Withdrawn => SceneEndReason.Withdrawn,
                KernelCloseReason.Failed => SceneEndReason.Failed,
                _ => SceneEndReason.None,
            };

            /// <summary>中核の順で通知する。受け手の例外で中核の効果の配達を止めない。</summary>
            private void Notify(SceneEventType type, KernelNode node, SceneState state, long elapsedMs)
            {
                if (_director._closed)
                {
                    return;
                }

                try
                {
                    _director._sceneEventSubject.OnNext(new SceneEvent(type, node.Instance.Identity, state, elapsedMs, node.Instance));
                }
                catch (Exception ex)
                {
                    KernelWiringRecord.Error(_director.DirectorObservationId, "NOTIFY_EXCEPTION", type + " " + node.Instance + " " + ex);
                    Debug.LogException(ex);
                }
            }
        }
    }
}
