#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// Scene の寿命の中核。Unity と UniTask に依らず、1 つの thread で動く（lock・Task・await を使わない）。
    /// 製品からはまだ呼ばれない（K1a。配線は K2）。
    ///
    /// 規律（状態を変える道は「事実を書いて pump」だけ）:
    /// - API（Add・AddChild・Remove・Withdraw・Complete・Dispose）は同期に事実を書き、pump を起こして戻る。
    ///   API の中で利用者の code も I/O も呼ばない。事実（閉じた・Remove を遅らせている）は取り消さない。
    /// - pump は再入しない。port の中から API が呼ばれたら、事実を書いて印を立てて戻り、pump はもう 1 周する。
    ///   段の完了は、同期に完了した時も処理待ちの列を通す。
    /// - pump は、閉じる規則（遅らせた Remove が効く・隔離された名前の枠を取っていない個体が失敗する）を効く物が
    ///   無くなるまで当て、その後で進める規則を 1 歩だけ当てて戻る。1 件でも進んだら全部の個体を見直す。
    /// - 効果は状態を書き終えてから、出た順に port へ渡す。個体の片付けを始めるのは、進める規則の下りの枝だけ。
    /// </summary>
    internal sealed class SceneKernel
    {
        /// <summary>1 回の pump の、進める規則の歩の上限。超えたら規則の組が回り続けている（L2）。</summary>
        internal const int PumpStepLimit = 10000;

        private readonly KernelDefinitions _definitions;
        private readonly IKernelPort _port;
        /// <summary>
        /// 個体を見る順（後ろから）。製品の挙動を選ぶ設定ではなく、pump の結果が見る順に依らない事（C1）を
        /// 検査が確かめるための生成引数。既定は前から。
        /// </summary>
        private readonly bool _scanBackward;
        private readonly List<KernelInstance> _instances = new List<KernelInstance>();
        private readonly KernelNameSlots _slots;
        private readonly int[] _generationCounts;
        private readonly List<PendingCompletion> _completions = new List<PendingCompletion>();
        private readonly List<KernelEffect> _effects = new List<KernelEffect>();
        private bool _pumping;
        private bool _wake;
        private bool _disposed;

        private readonly struct PendingCompletion
        {
            internal readonly KernelInstance Instance;
            internal readonly KernelStage Stage;
            internal readonly KernelStageResult Result;

            internal PendingCompletion(KernelInstance instance, KernelStage stage, KernelStageResult result)
            {
                Instance = instance;
                Stage = stage;
                Result = result;
            }
        }

        internal SceneKernel(KernelDefinitions definitions, IKernelPort port, bool scanBackward = false)
        {
            _definitions = definitions;
            _port = port;
            _scanBackward = scanBackward;
            _slots = new KernelNameSlots(definitions.Count);
            _generationCounts = new int[definitions.Count];
        }

        internal KernelDefinitions Definitions => _definitions;
        internal IReadOnlyList<KernelInstance> Instances => _instances;
        internal KernelNameSlots Slots => _slots;
        internal int PendingCompletionCount => _completions.Count;
        internal bool IsDisposed => _disposed;
        internal bool ScanBackward => _scanBackward;

        // ── API: 事実を書いて pump を起こす ─────────────────────────────

        internal KernelAddResult Add(string name) => Add(_definitions.IndexOf(name));

        internal KernelAddResult Add(int name) => AddCore(name, null);

        internal KernelAddResult AddChild(int parentInstanceId, string name) => AddChild(parentInstanceId, _definitions.IndexOf(name));

        internal KernelAddResult AddChild(int parentInstanceId, int name)
        {
            KernelInstance? parent = Lookup(parentInstanceId);
            return parent == null ? default : AddCore(name, parent);
        }

        private KernelAddResult AddCore(int name, KernelInstance? explicitParent)
        {
            if (_disposed)
            {
                return default;
            }

            KernelAddPlan plan = KernelRequests.Resolve(_definitions, _instances, _slots, name, explicitParent);
            if (plan.Rejected)
            {
                return default;
            }

            KernelInstance target;
            if (plan.Join != null)
            {
                target = plan.Join;
            }
            else
            {
                KernelInstance? parent = plan.Parent;
                foreach (int ancestor in plan.MissingAncestors)
                {
                    parent = CreateInstance(ancestor, parent);
                }

                target = CreateInstance(name, parent);
            }

            var request = new KernelRequest(target);
            Emit(new KernelEffect(KernelEffectKind.RequestAccepted, target, request: request));
            if (target.Ready)
            {
                // Ready の後の合流は、需要が在る事だけを持ち、その場で Ready を返す。
                target.HoldsReadyRequest = true;
                Settle(request, KernelRequests.ReadyOutcome());
            }
            else
            {
                target.PendingRequests.Add(request);
            }

            Pump();
            return new KernelAddResult(request);
        }

        /// <summary>
        /// 個体を外す。必須の子への Remove は、必須だけで繋がる鎖の上に Ready の前の親が居る間は受理して覚えるだけにする。
        /// 終わった個体には、記録した終わりをその場で返す。
        /// </summary>
        internal KernelRemoval? Remove(int instanceId)
        {
            KernelInstance? m = Lookup(instanceId);
            if (m == null)
            {
                return null;
            }

            var removal = new KernelRemoval(m);
            Emit(new KernelEffect(KernelEffectKind.RemovalAccepted, m, removal: removal));
            if (m.IsEnded)
            {
                SettleRemoval(removal, KernelRequests.RemovalOutcome(m));
                Pump();
                return removal;
            }

            if (!m.IsClosed && KernelGuards.RemoveStillDeferred(m, _definitions))
            {
                m.RemoveDeferred = true;
            }
            else
            {
                Close(m, KernelCloseReason.Removed);
            }

            m.PendingRemovals.Add(removal);
            Pump();
            return removal;
        }

        /// <summary>要求を 1 件取り下げる。その要求だけがその場で決着し、需要を見直す。</summary>
        internal void Withdraw(KernelRequest request)
        {
            if (request.IsSettled || _disposed)
            {
                return;
            }

            KernelInstance m = request.Instance;
            m.PendingRequests.Remove(request);
            Settle(request, KernelRequests.WithdrawnOutcome());
            if (!m.IsClosed && !m.IsEnded)
            {
                ReviewDemand(m);
            }

            Pump();
        }

        /// <summary>port が段の完了を返す。同期に返した時も処理待ちの列を通す。閉鎖の後は入口で捨てる。</summary>
        internal void Complete(int instanceId, KernelStage stage, KernelStageResult result)
        {
            if (_disposed)
            {
                return;
            }

            KernelInstance? m = Lookup(instanceId);
            if (m == null)
            {
                return;
            }

            _completions.Add(new PendingCompletion(m, stage, result));
            Pump();
        }

        /// <summary>閉鎖。未決着の待ち手は閉鎖で決着し、この後 pump は何もしない。</summary>
        internal void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _completions.Clear();
            foreach (KernelInstance m in _instances)
            {
                if (!m.IsEnded)
                {
                    End(m, KernelEndReason.Disposed);
                }
            }

            Pump();
        }

        /// <summary>port が論理の段の入口（Initialize の後、OnLoaded の前）で問う。</summary>
        internal bool IsClosed(int instanceId)
        {
            KernelInstance? m = Lookup(instanceId);
            return m == null || m.IsClosed || m.IsEnded;
        }

        private KernelInstance? Lookup(int instanceId)
            => instanceId >= 0 && instanceId < _instances.Count ? _instances[instanceId] : null;

        // ── 事実の書き込み（同期。外の code を呼ばない） ─────────────────

        private KernelInstance CreateInstance(int name, KernelInstance? parent)
        {
            var m = new KernelInstance(_instances.Count, name, _generationCounts[name]++, parent,
                _definitions.IsOwnedByDefinition(name));
            _instances.Add(m);
            parent?.Children.Add(m);
            _slots.Enqueue(m);
            Emit(new KernelEffect(KernelEffectKind.InstanceCreated, m));
            return m;
        }

        /// <summary>閉じた（取り消されない）。子孫へ伝え、必須の子の失敗は需要の見直しより先に親へ伝える。</summary>
        private void Close(KernelInstance m, KernelCloseReason reason)
        {
            if (m.IsEnded || m.IsClosed)
            {
                return;
            }

            MarkClosed(m, reason, m);
            CloseDescendants(m, m);
            KernelInstance? p = m.Parent;
            if (reason == KernelCloseReason.Failed && p != null && _definitions.FailureFailsUnreadyParent(m.Name)
                && !p.IsEnded && !p.IsClosed && !p.Ready)
            {
                // 先に需要を見ると、子の失敗で最後の需要が消えた親が「取り下げ」で閉じてしまう。
                Close(p, KernelCloseReason.Failed);
                return;
            }

            if (p != null)
            {
                ReviewDemand(p);
            }
        }

        private void CloseDescendants(KernelInstance m, KernelInstance root)
        {
            foreach (KernelInstance x in m.Children)
            {
                if (!x.IsEnded && !x.IsClosed)
                {
                    MarkClosed(x, KernelCloseReason.ParentClosed, root);
                }

                CloseDescendants(x, root);
            }
        }

        private void MarkClosed(KernelInstance m, KernelCloseReason reason, KernelInstance root)
        {
            m.Closed = reason;
            m.ClosureRoot = root;
            m.HoldsReadyRequest = false;
            Emit(new KernelEffect(KernelEffectKind.InstanceClosed, m, closeReason: reason, closureRootId: root.Id));
            if (m.Running == KernelStage.PreLoad && KernelStageTable.Rows[KernelStageTable.PreLoad].Cancelable)
            {
                // 取消できる段へ取消を頼む（完了は待つ。始めた段は捨てない）。
                m.CancelRequested = true;
                Emit(new KernelEffect(KernelEffectKind.CancelRequested, m, KernelStage.PreLoad));
            }
        }

        /// <summary>需要は事実を書いた時（取り下げ、子が閉じた）に、その個体から上へ見直す。</summary>
        private void ReviewDemand(KernelInstance m)
        {
            for (KernelInstance? k = m; k != null; k = k.Parent)
            {
                if (KernelRequests.NeedsWithdrawClose(k))
                {
                    Close(k, KernelCloseReason.Withdrawn);
                }
            }
        }

        private void End(KernelInstance m, KernelEndReason reason)
        {
            m.Ended = reason;
            if (reason == KernelEndReason.ReleaseFailed)
            {
                m.SubtreeReleaseFailed = true;
            }

            if (m.SubtreeReleaseFailed && m.Parent != null)
            {
                m.Parent.SubtreeReleaseFailed = true;
            }

            _slots.Leave(m);
            Emit(new KernelEffect(KernelEffectKind.InstanceEnded, m, endReason: reason));
            // 理由は閉じた時に決まり、結果を渡すのは個体の終わり（片付けの中の解放の結果を載せるため）。
            KernelRequestOutcome outcome = KernelRequests.EndOutcome(m, reason);
            foreach (KernelRequest request in m.PendingRequests)
            {
                Settle(request, outcome);
            }

            KernelRemovalOutcome removal = KernelRequests.RemovalOutcome(m);
            foreach (KernelRemoval r in m.PendingRemovals)
            {
                SettleRemoval(r, removal);
            }

            m.Canonicalize();
        }

        private void MakeReady(KernelInstance m)
        {
            m.Ready = true;
            Emit(new KernelEffect(KernelEffectKind.InstanceReady, m));
            if (m.PendingRequests.Count > 0)
            {
                m.HoldsReadyRequest = true;
            }

            foreach (KernelRequest request in m.PendingRequests)
            {
                Settle(request, KernelRequests.ReadyOutcome());
            }

            m.PendingRequests.Clear();
        }

        private void Settle(KernelRequest request, KernelRequestOutcome outcome)
        {
            request.Outcome = outcome;
            Emit(new KernelEffect(KernelEffectKind.RequestSettled, request.Instance, request: request));
        }

        private void SettleRemoval(KernelRemoval removal, KernelRemovalOutcome outcome)
        {
            removal.IsSettled = true;
            removal.Outcome = outcome;
            Emit(new KernelEffect(KernelEffectKind.RemovalSettled, removal.Instance, removal: removal));
        }

        private void Emit(in KernelEffect effect) => _effects.Add(effect);

        private void EmitState(KernelInstance m, SceneState state)
        {
            if (state == SceneState.None)
            {
                return;
            }

            m.EmittedState = state;
            Emit(new KernelEffect(KernelEffectKind.StateChanged, m, state: state));
        }

        private void StartStage(KernelInstance m, KernelStage stage, SceneState state)
        {
            if (stage == KernelStage.Stabled)
            {
                m.Stabled = KernelStabled.Running;
            }
            else
            {
                m.Running = stage;
            }

            EmitState(m, state);
            Emit(new KernelEffect(KernelEffectKind.StageStarted, m, stage));
        }

        /// <summary>論理の段へ入った個体か（片付けで PreUnloading から書く側）。</summary>
        private static bool OnLogicPath(KernelInstance m)
            => m.EmittedState == SceneState.Initializing || m.EmittedState == SceneState.Stable
               || (m.EmittedState >= SceneState.PreUnloading && m.EmittedState <= SceneState.Unloaded);

        private static bool InLoadingPhase(KernelInstance m)
            => m.EmittedState >= SceneState.PreLoading && m.EmittedState <= SceneState.WaitLoadChildScene;

        // ── pump ─────────────────────────────────────────────────────

        private void Pump()
        {
            if (_pumping)
            {
                _wake = true;
                return;
            }

            _pumping = true;
            try
            {
                int steps = 0;
                while (true)
                {
                    FlushEffects();
                    if (_disposed)
                    {
                        _completions.Clear();
                        break;
                    }

                    _wake = false;
                    if (_completions.Count > 0)
                    {
                        PendingCompletion c = _completions[0];
                        _completions.RemoveAt(0);
                        ApplyCompletion(c);
                        continue;
                    }

                    // (1) 閉じる規則を、効く物が無くなるまで。
                    bool closedAny = false;
                    bool changed = true;
                    while (changed)
                    {
                        changed = false;
                        for (int i = 0; i < _instances.Count; i++)
                        {
                            if (ApplyClosingRule(_instances[Order(i)]))
                            {
                                changed = true;
                                closedAny = true;
                            }
                        }
                    }

                    if (closedAny)
                    {
                        continue;
                    }

                    // (2) 進める規則を 1 歩だけ。進んだら (1) へ戻る（進んだ結果で、閉じる規則が効く事がある）。
                    bool stepped = false;
                    for (int i = 0; i < _instances.Count; i++)
                    {
                        if (Step(_instances[Order(i)]))
                        {
                            stepped = true;
                            break;
                        }
                    }

                    if (stepped)
                    {
                        if (++steps > PumpStepLimit)
                        {
                            throw new InvalidOperationException("L2 1 回の pump の進める規則の歩が " + PumpStepLimit + " を超えた");
                        }

                        continue;
                    }

                    FlushEffects();
                    if (_completions.Count == 0 && !_wake)
                    {
                        break;
                    }
                }
            }
            finally
            {
                _pumping = false;
            }
        }

        private int Order(int i) => _scanBackward ? _instances.Count - 1 - i : i;

        /// <summary>効果を出た順に port へ渡す。port の中から API が呼ばれると、効果が後ろに足される。</summary>
        private void FlushEffects()
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                KernelEffect e = _effects[i];
                switch (e.Kind)
                {
                    case KernelEffectKind.StageStarted:
                        _port.StartStage(e.InstanceId, e.Stage);
                        break;
                    case KernelEffectKind.CancelRequested:
                        _port.RequestCancel(e.InstanceId, e.Stage);
                        break;
                    default:
                        _port.Receive(e);
                        break;
                }
            }

            _effects.Clear();
        }

        /// <summary>閉じる規則（R7 の (1)）。この 2 つだけ。「進めた」は実際に事実を書いた時だけ答える。</summary>
        private bool ApplyClosingRule(KernelInstance m)
        {
            if (m.IsEnded || m.IsClosed)
            {
                return false;
            }

            // 遅らせた Remove が効く: 鎖の上の親が Ready に達し、祖先に遅らせた Remove が無い（上の物が先に効く）。
            if (m.RemoveDeferred && !KernelGuards.RemoveStillDeferred(m, _definitions) && !KernelGuards.AncestorHasDeferredRemove(m))
            {
                Close(m, KernelCloseReason.Removed);
                return true;
            }

            // 隔離された名前の、まだ枠を取っていない個体は、枠を待たずに失敗する。
            if (m.Depth == KernelStageTable.Slot && _slots.IsQuarantined(m.Name))
            {
                Close(m, KernelCloseReason.Failed);
                return true;
            }

            return false;
        }

        /// <summary>進める規則（R7 の (2)）。個体を 1 歩だけ進める。片付けを始めるのは下りの枝だけ。</summary>
        private bool Step(KernelInstance m)
        {
            if (m.IsEnded || _disposed)
            {
                return false;
            }

            if (!m.Descending && m.IsClosed)
            {
                if (m.Running != KernelStage.None)
                {
                    return false; // 始めた段の完了を待つ
                }

                m.Descending = true;
                if (InLoadingPhase(m))
                {
                    EmitState(m, SceneState.LoadCanceled);
                }

                return true;
            }

            return m.Descending ? StepDown(m) : StepUp(m);
        }

        private bool StepUp(KernelInstance m)
        {
            if (m.Running != KernelStage.None)
            {
                return false;
            }

            KernelStageRow row;
            switch (m.Depth)
            {
                case KernelStageTable.Slot:
                    if (!KernelGuards.CanTakeSlot(m, _definitions, _slots))
                    {
                        return false;
                    }

                    _slots.Take(m);
                    m.Depth = KernelStageTable.Scope;
                    Emit(new KernelEffect(KernelEffectKind.SlotTaken, m));
                    return true;
                case KernelStageTable.Scope:
                    m.Depth = KernelStageTable.PreLoad;
                    Emit(new KernelEffect(KernelEffectKind.ScopeCreated, m));
                    return true;
                case KernelStageTable.Physical:
                    // 定義の持ち物の子を、1 歩で全部作る（1 つずつ作ると、作る順で結果が変わる）。
                    bool created = false;
                    foreach (int child in _definitions.OwnedChildren(m.Name))
                    {
                        if (!HasChildNamed(m, child))
                        {
                            CreateInstance(child, m);
                            created = true;
                        }
                    }

                    if (created)
                    {
                        return true;
                    }

                    if (!KernelGuards.CanStartPhysicalLoad(m, _definitions))
                    {
                        return false;
                    }

                    row = KernelStageTable.Rows[KernelStageTable.Physical];
                    StartStage(m, row.Enter, row.EnterStartState);
                    return true;
                case KernelStageTable.RequiredChildren:
                    if (!KernelGuards.RequiredChildrenReady(m, _definitions))
                    {
                        return false;
                    }

                    m.Depth = KernelStageTable.Logic;
                    return true;
                case KernelStageTable.Active:
                    if (m.Stabled == KernelStabled.NotPublished)
                    {
                        m.Stabled = KernelStabled.Published;
                        EmitState(m, SceneState.Stable);
                        Emit(new KernelEffect(KernelEffectKind.Added, m));
                        return true;
                    }

                    if (m.Stabled == KernelStabled.Published)
                    {
                        // 切り離して始める。Added の受け手が同期に閉じたら、ここへは来ない。
                        StartStage(m, KernelStage.Stabled, SceneState.None);
                        return true;
                    }

                    return false;
                default:
                    row = KernelStageTable.Rows[m.Depth];
                    StartStage(m, row.Enter, row.EnterStartState);
                    return true;
            }
        }

        private static bool HasChildNamed(KernelInstance m, int name)
        {
            foreach (KernelInstance x in m.Children)
            {
                if (x.Name == name)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>片付け（R5）。閉じた理由に依らず同じ 1 本で、出口の要る段を逆順に出る。</summary>
        private bool StepDown(KernelInstance m)
        {
            if (m.Running != KernelStage.None)
            {
                return false;
            }

            if (m.ReleaseFailed)
            {
                // 解放に失敗した個体は、残りの出口を走らせず、子が全部終わってから ReleaseFailed で終わる。
                if (!KernelGuards.AllChildrenEnded(m))
                {
                    return false;
                }

                End(m, KernelEndReason.ReleaseFailed);
                return true;
            }

            KernelStageRow row;
            switch (m.Depth)
            {
                case KernelStageTable.Active:
                case KernelStageTable.View:
                    if (!KernelGuards.CanRetire(m))
                    {
                        return false;
                    }

                    if (m.EmittedState == SceneState.Initializing || m.EmittedState == SceneState.Stable)
                    {
                        EmitState(m, SceneState.PreUnloading);
                    }

                    row = KernelStageTable.Rows[m.Depth - 1];
                    StartStage(m, row.Exit, SceneState.None);
                    return true;
                case KernelStageTable.Slot:
                    if (!KernelGuards.AllChildrenEnded(m))
                    {
                        return false;
                    }

                    End(m, KernelRequests.EndReasonOf(m.Closed));
                    return true;
            }

            if (!KernelGuards.MayLeaveUpperStages(m))
            {
                return false;
            }

            m.PhysicalGatePassed = true;
            switch (m.Depth)
            {
                case KernelStageTable.Logic:
                    // 必須の子の段の出口は無い。
                    m.Depth = KernelStageTable.RequiredChildren;
                    return true;
                case KernelStageTable.RequiredChildren:
                    row = KernelStageTable.Rows[KernelStageTable.Physical];
                    StartStage(m, row.Exit, OnLogicPath(m) ? row.ExitStartState : SceneState.None);
                    return true;
                case KernelStageTable.Physical:
                    if (!KernelGuards.MatesReleased(m, _instances))
                    {
                        return false;
                    }

                    row = KernelStageTable.Rows[KernelStageTable.PreLoad];
                    StartStage(m, row.Exit, row.ExitStartState);
                    return true;
                case KernelStageTable.PreLoad:
                    StartStage(m, KernelStageTable.Rows[KernelStageTable.Scope].Exit, SceneState.None);
                    return true;
                case KernelStageTable.Scope:
                    _slots.Release(m);
                    m.Depth = KernelStageTable.Slot;
                    Emit(new KernelEffect(KernelEffectKind.SlotReleased, m));
                    return true;
                default:
                    return false;
            }
        }

        // ── 段の完了（事実） ──────────────────────────────────────────

        private void ApplyCompletion(in PendingCompletion c)
        {
            KernelInstance m = c.Instance;
            if (m.IsEnded)
            {
                return;
            }

            if (c.Stage == KernelStage.Stabled)
            {
                if (m.Stabled != KernelStabled.Running)
                {
                    return;
                }

                m.Stabled = KernelStabled.Returned;
                if (c.Result == KernelStageResult.Succeeded)
                {
                    if (!m.Descending && !m.IsClosed)
                    {
                        MakeReady(m);
                    }
                }
                else
                {
                    FailForward(m);
                }

                return;
            }

            if (m.Running != c.Stage)
            {
                return; // 走っていない段の完了は捨てる
            }

            m.Running = KernelStage.None;
            m.CancelRequested = false;
            bool ok = c.Result == KernelStageResult.Succeeded;
            int depth = KernelStageTable.DepthOf(c.Stage);
            KernelStageRow row = KernelStageTable.Rows[depth];
            if (row.Enter == c.Stage)
            {
                if (ok)
                {
                    m.Depth = depth + 1;
                    EmitState(m, row.EnterSuccessState);
                    if (depth == KernelStageTable.Physical)
                    {
                        EmitState(m, KernelStageTable.Rows[KernelStageTable.RequiredChildren].EnterStartState);
                    }

                    return;
                }

                if (row.ExitRequiredFromStart)
                {
                    m.Depth = depth + 1; // 出口は始めた時から要る（途中まで確保した物を返す先）
                }

                if (c.Result == KernelStageResult.Canceled && m.IsClosed)
                {
                    return;
                }

                if (c.Result == KernelStageResult.Interrupted && m.IsClosed)
                {
                    return; // 論理の入口の中断は成功ではない（論理の出口は要らない）
                }

                FailForward(m);
                return;
            }

            // 出口の完了。解放（実体の unload・Scene 所有の asset の解放）の失敗は名前の隔離。
            bool releaseStage = c.Stage == KernelStage.PhysicalUnload || c.Stage == KernelStage.ScopeRelease;
            if (releaseStage && !ok)
            {
                _slots.Quarantine(m.Name);
                m.ReleaseFailed = true;
                Emit(new KernelEffect(KernelEffectKind.NameQuarantined, m));
                return;
            }

            if (!ok)
            {
                Emit(new KernelEffect(KernelEffectKind.CleanupFailureRecorded, m, c.Stage));
            }

            m.Depth = depth;
            // 論理の段へ入った個体だけが書く行（実体の unload）は、出口の始めに書いた時だけ終わりも書く。
            if (!row.ExitStatesOnlyAfterLogic || m.EmittedState == row.ExitStartState)
            {
                EmitState(m, row.ExitDoneState);
            }
        }

        /// <summary>前進の失敗。閉じていなければ「失敗」で閉じる。閉じた後に戻った失敗は記録だけ（Δ1）。</summary>
        private void FailForward(KernelInstance m)
        {
            if (m.IsClosed)
            {
                Emit(new KernelEffect(KernelEffectKind.LateFailureRecorded, m));
                return;
            }

            Close(m, KernelCloseReason.Failed);
        }
    }
}
