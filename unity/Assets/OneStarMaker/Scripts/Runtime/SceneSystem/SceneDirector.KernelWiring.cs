#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── KernelWiring（K2b の仮配線。実験の branch だけ） ───
    // 公開の入口を中核（SceneKernel）へ向ける。切替は構築の時に 1 回（KernelWiringSwitch）。
    // 段と I/O は KernelWiring/KernelWiringPort.cs、事実の写しは KernelWiring/KernelWiringProjection.cs。

    public partial class SceneDirector
    {
        /// <summary>候補（既定の中核）の時だけ在る。null なら今のまま。</summary>
        private readonly KernelWiring? _kernelWiring;

        /// <summary>観測の test 用: 配線した中核（切替なしなら null）。</summary>
        internal SceneKernel? WiredKernel => _kernelWiring?.Kernel;

        /// <summary>観測の test 用: 個体・要求・撤去を持つ入れ物の数（一覧は HANDOFF §6）。中核と配線の分は、候補の時だけ前に付く。</summary>
        internal string DescribeKernelReferences()
            => (_kernelWiring?.DescribeReferences() ?? "today")
               + " current_scenes=" + _currentScenes.Count + " live=" + _live.Count + " latest=" + _latest.Count
               + " tracked_requests=" + _requests.Count + " quarantined=" + _quarantined.Count
               + " unsettled=" + _unsettledResults.Count + " phase_held=" + _phaseHeld.Count
               + " flights=" + (_inFlightSceneBaseLoads.Count + _inFlightUnitySceneLoads.Count + _inFlightUnloads.Count);

        private void ReleaseThroughKernel(KernelWiring wiring)
        {
            _closed = true;
            try
            {
                _closedCts.Cancel();
            }
            catch (AggregateException notificationFailure)
            {
                foreach (var inner in notificationFailure.InnerExceptions)
                {
                    Debug.LogException(inner);
                }
            }

            var closing = new List<ScenePair>(_currentScenes.Values);
            for (var q = 0; q < _quarantined.Count; q++)
            {
                _quarantined[q].CloseLegacyLifetime();
            }

            _currentScenes.Clear();
            _transitions.ClearHistory();
            _sceneEventSubject.Dispose();

            // 未決着の要求・Remove・個体の終わりは中核が閉鎖で決着させる。残った SceneBase は中核の閉鎖の後に破棄する。
            wiring.Dispose();
            foreach (var pair in closing)
            {
                pair.SceneBase.Dispose();
            }

            _quarantined.Clear();
        }

        private sealed partial class KernelWiring
        {
            internal void Dispose()
            {
                if (HasKernel)
                {
                    Kernel.Dispose();
                }
            }

            // ── 入口 ─────────────────────────────────────────────────

            internal SceneRequest Admit(string identity, SceneInstance? boundParent, bool legacy, CancellationToken ct, BuildOptions options)
            {
                ThrowIfBroken();
                if (_director._closed)
                {
                    return _director.Rejected(identity, legacy, ct, SceneRejectReason.DirectorClosed, null);
                }

                int name = Kernel.Definitions.IndexOf(identity);
                if (name < 0)
                {
                    // 新しい入口は、定義の無い名前を発行前に拒む。旧い入口は、今と同じ例外の失敗で返す。
                    var missing = new SceneRequest(identity, null, legacy, ct);
                    missing.Fix(SceneAddOutcome.NotReady(null, new SceneEnd(SceneEndReason.Failed, false,
                        new InvalidOperationException($"SceneResource not found: {identity}")), null));
                    missing.Publish();
                    return missing;
                }

                var add = new KernelAdd(identity, legacy, ct, options);
                _currentAdd = add;
                KernelAddResult result = boundParent == null
                    ? Kernel.Add(name)
                    : Kernel.AddChild(boundParent.KernelFacts!, name);
                if (!result.Accepted)
                {
                    _currentAdd = null;
                    SceneRejectReason reason = RejectReasonOf(name, boundParent, out Exception? saved);
                    return _director.Rejected(identity, legacy, ct, reason, saved);
                }

                if (add.Request == null)
                {
                    // 再入の Add: 効果はまだ来ない。戻る前に参照を作る。
                    AcceptRequest(result.Request!);
                }

                _lastCreator = add.IsCreator ? add.Request : null;
                return add.Request!;
            }

            internal void Withdraw(SceneRequest request)
            {
                if (!_director._closed && request.KernelFacts != null && !IgnoresWithdraw(request))
                {
                    Kernel.Withdraw(request.KernelFacts);
                }
            }

            /// <summary>
            /// 旧い Add の token は、対象の群の締切（群の根の実体のロードの開始）の後は無視する（05 §5.14「旧い入口との関係」）。
            /// 既定の中核は締切を事実として持たないので、群の根の今の状態から読む。
            /// </summary>
            private bool IgnoresWithdraw(SceneRequest request)
            {
                if (!request.Legacy)
                {
                    return false;
                }

                SceneState root = KernelGuards.GroupRoot(request.KernelFacts!.Instance, Kernel.Definitions).EmittedState;
                return root >= SceneState.Loading && root != SceneState.LoadCanceled;
            }

            internal SceneRemoval Remove(SceneInstance instance, CancellationToken ct)
            {
                ThrowIfBroken();
                var removal = new SceneRemoval(instance, ct);
                if (_director._closed)
                {
                    removal.CompleteClosed();
                    return removal;
                }

                if (!_nodes.ContainsKey(instance.KernelFacts!))
                {
                    // 終わって控えを外した個体。結果は SceneInstance が持つ。
                    CompleteRemoval(instance, instance.KernelFacts!.SubtreeReleaseFailed, removal);
                    return removal;
                }

                _currentRemoval = removal;
                KernelRemoval facts = Kernel.Remove(instance.KernelFacts!);
                if (ReferenceEquals(_currentRemoval, removal))
                {
                    AcceptRemoval(facts); // 再入の Remove: 効果はまだ来ない。
                }

                return removal;
            }

            /// <summary>観測の test 用（O13）: 中核の見限りをそのまま呼ぶ。公開の面は無い。</summary>
            internal bool Abandon(SceneInstance instance) => Kernel.Abandon(instance.KernelFacts!);

            /// <summary>
            /// 旧い Unload の相手: その名前の枠を持つ、終わっていない個体。無ければ一番新しい個体。旧い世代の unload の途中に次の世代が
            /// 待っていても、今の Director と同じく旧い世代に当たる。
            /// </summary>
            internal SceneInstance? FindForUnload(string identity)
            {
                int name = _director._closed ? -1 : Kernel.Definitions.IndexOf(identity);
                KernelInstance? holder = name < 0 ? null : Kernel.Slots.HolderOf(name);
                return holder != null && !holder.IsEnded ? NodeOf(holder).Instance : FindLatest(identity);
            }

            /// <summary>その名前の、まだ終わっていない一番新しい個体。</summary>
            internal SceneInstance? FindLatest(string identity)
            {
                if (_director._closed)
                {
                    return null;
                }

                int name = Kernel.Definitions.IndexOf(identity);
                KernelInstance? latest = null;
                if (name >= 0)
                {
                    foreach (KernelInstance x in Kernel.Slots.Generations(name))
                    {
                        if (!x.IsEnded && (latest == null || x.Id > latest.Id))
                        {
                            latest = x;
                        }
                    }
                }

                return latest == null ? null : NodeOf(latest).Instance;
            }

            /// <summary>
            /// 拒否の理由（広い写し）。中核の受理の結果は理由を運ばないので、拒んだ後に、中核が見たのと同じ事実から選ぶ。
            /// </summary>
            private SceneRejectReason RejectReasonOf(int name, SceneInstance? boundParent, out Exception? saved)
            {
                saved = null;
                if (boundParent != null)
                {
                    KernelInstance parent = boundParent.KernelFacts!;
                    for (SceneInstance? a = boundParent; a != null; a = a.ParentCore)
                    {
                        if (a.KernelFacts!.ReleaseFailed || a.KernelFacts.Ended == KernelEndReason.ReleaseFailed)
                        {
                            saved = ReleaseFailureOf(a);
                            return SceneRejectReason.ReleaseFailed;
                        }
                    }

                    if (parent.IsEnded)
                    {
                        return SceneRejectReason.ParentEnded;
                    }
                }

                for (int k = name; k >= 0; k = Kernel.Definitions.ParentOf(k))
                {
                    if (Kernel.Slots.IsQuarantined(k))
                    {
                        saved = _faults.QuarantineOf(k);
                        return SceneRejectReason.ReleaseFailed;
                    }
                }

                return SceneRejectReason.ParentLeaving;
            }

            // ── 旧い入口の戻り方（広い写し） ───────────────────────────

            /// <summary>旧い Add が待たずに戻る形: Active で、未決着の要求も後処理も無い。</summary>
            internal bool IsAlreadyActive(SceneInstance instance)
            {
                KernelInstance facts = instance.KernelFacts!;
                return IsActive(facts.EmittedState) && facts.PendingRequests.Count == 0
                    && !(instance.LegacyCompletion is { } completion && completion.Task.Status == UniTaskStatus.Pending);
            }

            /// <summary>この要求が、対象の個体を作ったか（受理の直後にだけ問う）。</summary>
            internal bool IsCreator(SceneRequest request) => ReferenceEquals(_lastCreator, request);

            /// <summary>
            /// 旧い Unload のうち、撤去の終わりを待たずに戻る形。既に外れる途中なら何もしない。ロード中と、必須の鎖の上の親を待つ間は、
            /// Remove を中核へ渡して戻る（いつ閉じるかは中核が決める）。
            /// </summary>
            internal bool TryReturnFromUnload(SceneInstance instance, out SceneUnloadOutcome outcome)
            {
                KernelInstance facts = instance.KernelFacts!;
                SceneState state = facts.EmittedState;
                bool loading = state == SceneState.None || IsLoading(state); // None = 受理したが、まだ SceneBase が無い
                outcome = SceneUnloadOutcome.AlreadyDeferred;
                if (facts.IsEnded)
                {
                    return true;
                }

                if (KernelRequests.IsLeaving(facts))
                {
                    if (IsUnloading(state))
                    {
                        outcome = SceneUnloadOutcome.AlreadyUnloading;
                        return true;
                    }

                    // 閉じただけで片付けの前（Stable）か取消の片付けの途中なら、その終わりに合流して待つ。
                    return !facts.IsClosed || loading;
                }

                if (!loading && !KernelGuards.RemoveMustWait(facts, Kernel.Definitions))
                {
                    return false;
                }

                bool deferred = KernelGuards.RemoveMustWait(facts, Kernel.Definitions);
                NodeOf(facts).LegacyUnloadDeferred = deferred;
                Remove(instance, CancellationToken.None);
                outcome = deferred ? SceneUnloadOutcome.Deferred : SceneUnloadOutcome.CancelRequested;
                return true;
            }

            /// <summary>旧い Unload の本体。部分木の解放の失敗は、呼び手が元の例外で投げる。</summary>
            internal async UniTask RemoveForUnload(SceneInstance instance)
            {
                try
                {
                    await Remove(instance, CancellationToken.None);
                }
                catch (SceneReleaseFailedException)
                {
                    // 呼び手（UnloadSceneCore）が FirstSubtreeFailure で元の例外を投げる。
                }
            }

            private static bool IsActive(SceneState state) => state == SceneState.Initializing || state == SceneState.Stable;

            private static bool IsLoading(SceneState state) => state >= SceneState.PreLoading && state <= SceneState.WaitLoadChildScene;

            private static bool IsUnloading(SceneState state) => state >= SceneState.PreUnloading;

            // ── 観測の口 ─────────────────────────────────────────────

            /// <summary>
            /// 今の規則（終わっておらず、撤去の所有が在るか Stable でない組が在る）を、中核の事実で読む。scope の在る個体だけを見る。
            /// </summary>
            internal bool HasSceneInTransition
            {
                get
                {
                    foreach (ScenePair pair in _director._currentScenes.Values)
                    {
                        KernelInstance facts = pair.Lifetime.KernelFacts!;
                        if (!facts.IsEnded && (facts.IsClosed || facts.EmittedState != SceneState.Stable))
                        {
                            return true;
                        }
                    }

                    return false;
                }
            }

            internal SceneDirectorDebugSnapshot CaptureDebugSnapshot()
            {
                var scenes = new List<SceneDirectorDebugSnapshot.SceneEntry>();
                var pending = new List<string>();
                foreach (KeyValuePair<string, ScenePair> kvp in _director._currentScenes)
                {
                    KernelInstance facts = kvp.Value.Lifetime.KernelFacts!;
                    scenes.Add(new SceneDirectorDebugSnapshot.SceneEntry(
                        kvp.Key,
                        kvp.Value.SceneBase.Lifecycle.State,
                        kvp.Value.Lifetime.Sequence,
                        CountPendingRequests(facts),
                        false,
                        kvp.Value.Lifetime.IsClosing,
                        facts.IsClosed ? CountOpenDescendants(facts) : 0,
                        false,
                        facts.ReleaseFailed || facts.Ended == KernelEndReason.ReleaseFailed));
                    if (facts.RemoveDeferred && !facts.IsClosed)
                    {
                        pending.Add(kvp.Key);
                    }
                }

                var transitions = _director._transitions.History;
                var history = new SceneDirectorDebugSnapshot.HistoryEntry[transitions.Count];
                for (int i = 0; i < transitions.Count; i++)
                {
                    history[i] = new SceneDirectorDebugSnapshot.HistoryEntry(transitions[i].From, transitions[i].To);
                }

                return new SceneDirectorDebugSnapshot(scenes, pending, history, _director.CanGoBack);
            }

            private static int CountPendingRequests(KernelInstance facts)
            {
                int count = facts.PendingRequests.Count;
                foreach (KernelInstance child in facts.Children)
                {
                    count += CountPendingRequests(child);
                }

                return count;
            }

            private static int CountOpenDescendants(KernelInstance facts)
            {
                int count = 0;
                foreach (KernelInstance child in facts.Children)
                {
                    count += (child.IsEnded ? 0 : 1) + CountOpenDescendants(child);
                }

                return count;
            }
        }
    }
}
