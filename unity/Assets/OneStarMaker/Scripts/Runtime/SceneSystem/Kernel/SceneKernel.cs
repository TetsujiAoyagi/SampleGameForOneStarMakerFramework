#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// Scene の寿命の中核。Unity と UniTask に依らず、1 つの thread で動く（lock・Task・await を使わない）。
    ///
    /// 規律（状態を変える道は「事実を書いて pump」だけ）:
    /// - API（Add・AddChild・Remove・Abandon・Withdraw・Complete・Dispose）は同期に事実を書き、pump を起こして戻る。
    ///   API の中で利用者の code も I/O も呼ばない。事実（閉じた・Remove を遅らせている）は取り消さない。
    /// - pump は再入しない。port の中から API が呼ばれたら、事実を書いて印を立てて戻り、pump はもう 1 周する。
    ///   段の完了は、同期に完了した時も処理待ちの列を通す。
    /// - pump は、閉じる規則（遅らせた Remove が効く・待っても枠を取れない個体が失敗する）を効く物が
    ///   無くなるまで当て、その後で進める規則を 1 歩だけ当てて戻る。1 件でも進んだら見直す。見直すのは、pump の始めは全部の個体、
    ///   その後は変わった個体と、それを待っていた個体だけ（KernelRecheck）。選ばれる個体と順は、毎回全部を見直した時と同じ。
    ///   事実を書いたら、書いた個体を Changed で伝える（伝え忘れると、その個体を待つ個体が、同じ pump の中で進まない）。
    /// - 同じ時点で閉じる個体は、全部集めてから 1 度に閉じる（CloseTogether）。1 個体ずつ閉じて伝えると、先に見た
    ///   個体の伝播が兄弟の閉じた理由を書き換え、終わりの理由が見る順で変わる。
    /// - 個体は作った順（親が先）に見る。再入の無い入力列の結果はこの順に依らないが、port の中からの同期の API と
    ///   同期の完了は周回の途中で事実が入るので、その結果はこの順で決まる（順そのものが規則）。
    /// - 効果は状態を書き終えてから、出た順に port へ渡す。個体の片付けを始めるのは、進める規則の下りの枝だけ。
    /// </summary>
    internal sealed class SceneKernel
    {
        /// <summary>
        /// 1 回の pump の、規則の適用の回数（閉じる規則の周と、進める規則の歩の和）の上限。達したら、そこまでの効果を渡して戻り、
        /// 続きを port に頼む（IKernelPort.ContinueLater → Continue）。例外にしないのは、受理した要求の待ち手を呼び手から奪わないため。
        ///
        /// この上限の中で保証する規模は、1 回の撤去で閉じる個体（撤去する個体自身と、一緒に閉じる子孫）256 まで（1 個体に約 10 歩）。
        /// 1 回の呼び出しの中で全部終わるのは、次の 4 つが揃う時だけ: 対象が全部 Ready、その Remove が保留されない（必須の子への
        /// Remove は、必須の鎖の上の親が Ready になるまでと、祖先の遅らせた Remove が効くまで保留する）、出口の段が全部同期に
        /// 成功する、通知の受け手から API を呼び足さない。超えた規模は、続きの呼び出しに分かれて終わる。
        /// 次の 2 つは保証しない:
        /// - 歩は 1 回の pump 全体で数える。通知の受け手から再入した Add・Remove も同じ数に入るので、閉じる個体が 1 つずつでも、
        ///   受け手が出し入れを続ければ上限に達する。
        /// - 戻らない段が在れば、Remove は未決着の待ち手を返して戻る（Logic など。待たないのは OnStabled と、退場してよくなった
        ///   個体の ViewIn だけ）。
        /// </summary>
        internal const int PumpStepLimit = 10000;

        private readonly KernelDefinitions _definitions;
        private readonly IKernelPort _port;
        /// <summary>この中核が作った個体の印（KernelInstance.Owner）。中核そのものを渡さないのは、終わった個体を持つ呼び手が、中核を生かし続けないため。</summary>
        private readonly KernelIdentity _identity = new KernelIdentity();
        /// <summary>
        /// 個体を見る順（後ろから）。製品の挙動を選ぶ設定ではなく、再入の無い入力列で pump の結果が見る順に
        /// 依らない事（C1）を検査が確かめるための生成引数。規則の順は、既定の前から（作った順）。
        /// </summary>
        private readonly bool _scanBackward;
        /// <summary>終わっていない個体だけ（作った順）。終わった個体は、終わった歩で外す。</summary>
        private readonly List<KernelInstance> _instances = new List<KernelInstance>();
        /// <summary>作った個体の数（次の個体の通し番号）。</summary>
        private int _createdCount;
        private readonly KernelMateScan _mates;
        /// <summary>
        /// 毎周、全部の個体を見直す（検査のための生成引数。製品の呼び手は指定しない）。変わった個体だけを見直す向きとの突き合わせに
        /// 使う。この向きは、候補・待ち手・pump の間の仲間の控えを使わない（共有すると、同じ誤りが両方に出て突き合わせが通る）。
        /// </summary>
        private readonly bool _rescanAll;
        private readonly KernelRecheck _recheck;
        /// <summary>閉じる規則の 1 回の間だけ使う、見直す個体の並び（使い終えたら空にする）。</summary>
        private readonly List<KernelInstance> _closingCandidates = new List<KernelInstance>();
        private readonly KernelNameSlots _slots;
        private readonly int[] _generationCounts;
        private readonly List<PendingCompletion> _completions = new List<PendingCompletion>();
        private readonly List<KernelEffect> _effects = new List<KernelEffect>();
        /// <summary>
        /// 次に渡す効果の位置。渡す前に進めるので、port が投げても、渡している最中に入れ子で渡しても、同じ効果は 2 回渡らない。
        /// </summary>
        private int _nextEffect;
        /// <summary>閉鎖で scope を残した個体（作った順）。まだ渡していないどの効果よりも先に知らせる。</summary>
        private readonly List<KernelInstance> _leftBehind = new List<KernelInstance>();
        /// <summary>閉鎖の事実を書いてから、残った scope を知らせ終えるまで。この間の入れ子の API は、効果を渡さない。</summary>
        private bool _holdingDelivery;
        private bool _pumping;
        private bool _wake;
        private bool _disposed;

        /// <summary>同じ時点で閉じる個体の組の 1 件。</summary>
        private readonly struct Closing
        {
            internal readonly KernelInstance Instance;
            internal readonly KernelCloseReason Reason;
            /// <summary>失敗で閉じる時の、最初に失敗した個体と段（段の失敗でなければ None）。ほかの理由では null。</summary>
            internal readonly KernelInstance? FailureOrigin;
            internal readonly KernelStage FailedStage;

            internal Closing(KernelInstance instance, KernelCloseReason reason, KernelInstance? failureOrigin = null,
                KernelStage failedStage = KernelStage.None)
            {
                Instance = instance;
                Reason = reason;
                FailureOrigin = failureOrigin;
                FailedStage = failedStage;
            }
        }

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

        internal SceneKernel(KernelDefinitions definitions, IKernelPort port, bool scanBackward = false,
            bool rescanAll = false)
        {
            _definitions = definitions;
            _port = port;
            _scanBackward = scanBackward;
            _rescanAll = rescanAll;
            _mates = new KernelMateScan(scanBackward);
            _recheck = new KernelRecheck(scanBackward);
            _slots = new KernelNameSlots(definitions.Count);
            _generationCounts = new int[definitions.Count];
        }

        internal KernelDefinitions Definitions => _definitions;
        internal IReadOnlyList<KernelInstance> Instances => _instances;
        internal KernelNameSlots Slots => _slots;
        internal int PendingCompletionCount => _completions.Count;
        internal bool IsDisposed => _disposed;
        internal bool ScanBackward => _scanBackward;
        internal bool RescanAll => _rescanAll;

        // ── API: 事実を書いて pump を起こす ─────────────────────────────

        internal KernelAddResult Add(string name, in KernelAddInput input = default) => Add(_definitions.IndexOf(name), input);

        internal KernelAddResult Add(int name, in KernelAddInput input = default) => AddCore(name, null, input);

        internal KernelAddResult AddChild(KernelInstance parent, string name, in KernelAddInput input = default)
            => AddChild(parent, _definitions.IndexOf(name), input);

        internal KernelAddResult AddChild(KernelInstance parent, int name, in KernelAddInput input = default)
        {
            RequireOwn(parent);
            return AddCore(name, parent, input);
        }

        /// <summary>その名前の、終わっていない個体のうち一番後に作った物（無ければ null）。個体の全部は走査しない。</summary>
        internal KernelInstance? Find(int name) => name < 0 || name >= _definitions.Count ? null : _slots.LatestOf(name);

        /// <summary>
        /// 個体を受ける API の入口で、別の中核の個体を断る（呼び手の誤り）。通すと、相手の中核の個体を、相手の pump の外で書き換える。
        /// 終わった個体は一覧に無いので、一覧でなく個体の印で見る。
        /// </summary>
        private void RequireOwn(KernelInstance m)
        {
            if (!ReferenceEquals(m.Owner, _identity))
            {
                throw new ArgumentException("別の SceneKernel の個体: " + _definitions.Count + " 件の定義の中核に、番号 " + m.Id + " の個体を渡した");
            }
        }

        private KernelAddResult AddCore(int name, KernelInstance? explicitParent, in KernelAddInput input)
        {
            if (_disposed)
            {
                return new KernelAddResult(KernelRejectReason.Disposed, -1);
            }

            KernelAddPlan plan = KernelRequests.Resolve(_definitions, _instances, _slots, name, explicitParent);
            if (plan.Rejected)
            {
                return new KernelAddResult(plan.Rejection, plan.RejectedBy);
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
                    KernelScanProbe.Look(1);
                    parent = CreateInstance(ancestor, parent, input.Tag, false);
                }

                target = CreateInstance(name, parent, input.Tag, true);
            }

            var request = new KernelRequest(target, input.Tag);
            Emit(new KernelEffect(KernelEffectKind.RequestAccepted, target, request: request));
            if (target.Ready)
            {
                // Ready の後の合流は、需要が在る事だけを持ち、その場で Ready を返す。
                target.HoldsReadyRequest = true;
                Settle(request, KernelRequests.ReadyOutcome());
            }
            else if (input.Withdrawn)
            {
                // 需要に数えない。この Add が作った個体は、段を 1 つも始めずに取り下げで閉じる。
                Settle(request, KernelRequests.WithdrawnOutcome());
                ReviewDemand();
            }
            else
            {
                target.PendingRequests.Add(request);
            }

            Pump();
            return new KernelAddResult(request);
        }

        /// <summary>
        /// 個体を外す。必須の子への Remove は、必須だけで繋がる鎖の上に Ready の前の親が居る間と、祖先にまだ効いて
        /// いない遅らせた Remove が在る間は、受理して覚えるだけにする。終わった個体には、個体が持つ終わりの結果をその場で返す
        ///（何回呼んでも同じ。同じ名前の次の世代には触らない）。
        /// </summary>
        internal KernelRemoval Remove(KernelInstance m)
        {
            RequireOwn(m);
            var removal = new KernelRemoval(m);
            KernelRemoveHandling handling = HandlingOf(m);
            Emit(new KernelEffect(KernelEffectKind.RemovalAccepted, m, removal: removal, removeHandling: handling));
            if (m.IsEnded)
            {
                SettleRemoval(removal, KernelRequests.RemovalOutcome(m));
                Pump();
                return removal;
            }

            if (!m.IsClosed)
            {
                if (handling == KernelRemoveHandling.Deferred || handling == KernelRemoveHandling.AlreadyDeferred)
                {
                    m.RemoveDeferred = true;
                    Changed(m);
                }
                else
                {
                    CloseOne(m, KernelCloseReason.Removed);
                }
            }

            if (m.Abandoned)
            {
                // 見限られた個体の終わりは待たせない。印は上の閉じの中で伝播で付く事も在るので、閉じた後のここで見る
                //（閉じる前だけに見ると、その待ち手が個体の終わりまで残る）。
                SettleRemoval(removal, KernelRequests.AbandonedRemovalOutcome(m));
            }
            else
            {
                m.PendingRemovals.Add(removal);
            }

            Pump();
            return removal;
        }

        private KernelRemoveHandling HandlingOf(KernelInstance m)
        {
            if (m.IsEnded)
            {
                return KernelRemoveHandling.AlreadyEnded;
            }

            if (m.IsClosed)
            {
                return KernelRemoveHandling.AlreadyClosed;
            }

            if (KernelGuards.RemoveMustWait(m, _definitions))
            {
                return m.RemoveDeferred ? KernelRemoveHandling.AlreadyDeferred : KernelRemoveHandling.Deferred;
            }

            return m.Running == KernelStage.PreLoad ? KernelRemoveHandling.ClosedDuringPreLoad : KernelRemoveHandling.Closed;
        }

        /// <summary>
        /// 個体を見限る。戻らない hook が在っても、その個体と、それを待つ祖先・撤去の仲間の待ち手を、終わりを待たずに
        /// 決着させる。片付けの待ちは 1 つも飛ばさず、hook が後で戻れば普通に終わる。取り消せない。
        /// 書いたら true。終わった個体・既に印の付いた個体・閉鎖の後は、何もせず false。
        /// </summary>
        internal bool Abandon(KernelInstance m)
        {
            RequireOwn(m);
            if (_disposed || m.IsEnded || m.Abandoned)
            {
                return false;
            }

            if (!m.IsClosed)
            {
                CloseFailed(m, KernelStage.None);
            }

            if (!m.Abandoned)
            {
                MarkAbandoned(m); // 上の閉じで、見限られた子から伝播して付いている事が在る
            }

            // 既に閉じている個体は、閉じる手順（需要の見直しの終わりの伝播）を通らない。
            PropagateAbandonment();
            Pump();
            return true;
        }

        /// <summary>要求を 1 件取り下げる。その要求だけがその場で決着し、需要を見直す。</summary>
        internal void Withdraw(KernelRequest request)
        {
            RequireOwn(request.Instance);
            if (request.IsSettled || _disposed)
            {
                return;
            }

            KernelInstance m = request.Instance;
            KernelScanProbe.Look(m.PendingRequests.Count);
            m.PendingRequests.Remove(request);
            Settle(request, KernelRequests.WithdrawnOutcome());
            ReviewDemand();
            Pump();
        }

        /// <summary>
        /// 隔離した名前の実体が消えたと、外が確かめた。空きに戻して真。隔離でない、解放に失敗した個体がまだ終わっていない、閉鎖の後なら、
        /// 何もせず偽。隔離の時に、枠を待っていた個体は全部閉じているので、起こす相手は居ない（pump を回さない）。
        /// </summary>
        internal bool Reopen(int name) => !_disposed && _slots.Reopen(name);

        /// <summary>port が段の完了を返す。同期に返した時も処理待ちの列を通す。閉鎖の後は入口で捨てる。</summary>
        internal void Complete(KernelInstance m, KernelStage stage, KernelStageResult result)
        {
            RequireOwn(m);
            if (_disposed)
            {
                return;
            }

            _completions.Add(new PendingCompletion(m, stage, result));
            Pump();
        }

        /// <summary>上限で残した仕事の続き（IKernelPort.ContinueLater の後に呼ぶ）。残っていなければ何も起きない。</summary>
        internal void Continue()
        {
            if (!_disposed)
            {
                Pump();
            }
        }

        /// <summary>閉鎖（BeginDispose と FinishDispose を続けて行う）。</summary>
        internal void Dispose()
        {
            if (BeginDispose())
            {
                FinishDispose();
            }
        }

        /// <summary>
        /// 閉鎖の前半: 事実を書く。全部の個体が終わり、未決着の待ち手は閉鎖で決着し、以後の完了と入力は何も進めない。効果はまだ
        /// 渡さない（呼び手はこの後で、閉鎖の token（<c>IScenes.Closed</c>）を取り消す。その中で同期に戻った hook が中核を呼んでも、何も始まらない）。
        /// 既に閉鎖されていれば偽で、何もしない。真なら、呼び手は必ず FinishDispose を呼ぶ。
        /// </summary>
        internal bool BeginDispose()
        {
            if (_disposed)
            {
                return false;
            }

            _disposed = true;
            _holdingDelivery = true;
            _completions.Clear();
            TakeUndeliveredScopes();
            // 終わった個体は一覧から外れるので、写しを回す。
            KernelScanProbe.Look(_instances.Count);
            KernelInstance[] alive = _instances.ToArray();
            // 親は子より先に終わる（作った順）。親の結果に、終わった子孫の解放の失敗を欠かさないよう、先に子の側から集める。
            for (int i = alive.Length - 1; i >= 0; i--)
            {
                KernelScanProbe.Look(1);
                TellParentOfReleaseFailure(alive[i]);
            }

            foreach (KernelInstance m in alive)
            {
                KernelScanProbe.Look(1);
                End(m, KernelEndReason.Disposed);
            }

            return true;
        }

        /// <summary>
        /// 閉鎖の後半: 残った scope を全部知らせてから、まだ渡していない効果を元の順で渡し切る。効果を渡している最中に呼ばれても、
        /// その場で渡し切って戻る。閉鎖の前に決まっていた決着も、値を変えずにここで渡る。外の仕事か利用者に見える変化を始める物は
        /// 捨てる（FlushEffects）。
        /// </summary>
        internal void FinishDispose()
        {
            if (!_holdingDelivery)
            {
                return;
            }

            bool outermost = !_pumping;
            _pumping = true; // 決着の受け手が中核を呼んでも、効果は後ろに足すだけにする
            try
            {
                for (int i = 0; i < _leftBehind.Count; i++)
                {
                    KernelScanProbe.Look(1);
                    _port.Receive(new KernelEffect(KernelEffectKind.ScopeLeftBehind, _leftBehind[i]));
                }
            }
            finally
            {
                _leftBehind.Clear();
                _holdingDelivery = false;
                try
                {
                    FlushEffects();
                }
                finally
                {
                    if (outermost)
                    {
                        _pumping = false;
                    }
                }
            }
        }

        /// <summary>閉鎖の前に終わり、まだ知らせていない「残った scope」を、列から先頭の側へ移す。</summary>
        private void TakeUndeliveredScopes()
        {
            for (int i = _nextEffect; i < _effects.Count; i++)
            {
                KernelScanProbe.Look(1);
                if (_effects[i].Kind == KernelEffectKind.ScopeLeftBehind)
                {
                    _leftBehind.Add(_effects[i].Instance);
                    _effects.RemoveAt(i--);
                }
            }
        }

        /// <summary>port が論理の段の入口（Initialize の後、OnLoaded の前）で問う。</summary>
        internal bool IsClosed(KernelInstance m) => m.IsClosed || m.IsEnded;

        // ── 事実の書き込み（同期。外の code を呼ばない） ─────────────────

        private KernelInstance CreateInstance(int name, KernelInstance? parent, object? tag, bool tagIsForThis)
        {
            var m = new KernelInstance(_identity, _createdCount++, name, _generationCounts[name]++, parent,
                _definitions.IsOwnedByDefinition(name), _definitions.OwnedChildren(name).Length, tag, tagIsForThis);
            _instances.Add(m);
            if (parent != null)
            {
                parent.Children.Add(m);
                int owned = _definitions.OwnedIndexOf(name);
                if (owned >= 0 && parent.OwnedChildren[owned] == KernelOwnedChild.NotCreated)
                {
                    parent.OwnedChildren[owned] = KernelOwnedChild.Created;
                }
            }

            _slots.Enqueue(m);
            Emit(new KernelEffect(KernelEffectKind.InstanceCreated, m));
            Changed(m);
            if (parent != null)
            {
                Changed(parent);
            }

            return m;
        }

        private void CloseOne(KernelInstance m, KernelCloseReason reason)
            => CloseTogether(new List<Closing> { new Closing(m, reason) });

        private void CloseFailed(KernelInstance m, KernelStage stage)
            => CloseTogether(new List<Closing> { new Closing(m, KernelCloseReason.Failed, m, stage) });

        /// <summary>
        /// 同じ時点で閉じる個体の組（まだ閉じていない物だけ）を 1 度に閉じ、その結果で需要を失った個体も閉じる。
        /// 必須の子の失敗を親へ足すのは、需要の見直しより先: 逆にすると、子の失敗で最後の需要が消えた親が
        /// 「取り下げ」で閉じてしまう。
        /// </summary>
        private void CloseTogether(List<Closing> batch)
        {
            CloseBatch(batch);
            ReviewDemand();
        }

        private void CloseBatch(List<Closing> batch)
        {
            int collected = batch.Count;
            for (int i = 0; i < collected; i++)
            {
                KernelScanProbe.Look(1);
                AddFailedParents(batch, batch[i]);
            }

            // 組の全部に理由を書いてから子孫へ伝える（各個体が自分の閉鎖の根になる）。
            foreach (Closing c in batch)
            {
                KernelScanProbe.Look(1);
                MarkClosed(c.Instance, c.Reason, c.Instance, c.FailureOrigin, c.FailedStage);
            }

            foreach (Closing c in batch)
            {
                KernelScanProbe.Look(1);
                CloseDescendants(c.Instance, c.Instance);
            }
        }

        /// <summary>
        /// 必須の子の失敗が Ready の前の親を失敗にする伝播を、組へ上向きに足し切る。失敗の元も一緒に伝える。元が 2 つ以上なら、先に
        /// 作った個体を採る（組の並びは見る順で変わるので、並びで決めない）。
        /// </summary>
        private void AddFailedParents(List<Closing> batch, Closing c)
        {
            KernelInstance m = c.Instance;
            if (c.Reason != KernelCloseReason.Failed)
            {
                return;
            }

            while (_definitions.FailureFailsUnreadyParent(m.Name))
            {
                KernelScanProbe.Look(1);
                KernelInstance? p = m.Parent;
                if (p == null || p.IsEnded || p.IsClosed || p.Ready)
                {
                    return;
                }

                var failed = new Closing(p, KernelCloseReason.Failed, c.FailureOrigin, c.FailedStage);
                KernelScanProbe.Look(batch.Count);
                int at = batch.FindIndex(x => x.Instance == p);
                if (at < 0)
                {
                    batch.Add(failed);
                }
                else if (batch[at].Reason != KernelCloseReason.Failed)
                {
                    // 必須の子が失敗した Ready の前の親は、他の理由でも閉じる時でも「失敗」（不変条件 10）。
                    batch[at] = failed;
                }
                else if (c.FailureOrigin!.Id < batch[at].FailureOrigin!.Id)
                {
                    batch[at] = failed;
                }

                m = p;
            }
        }

        /// <summary>
        /// 閉じていない子孫を「親が閉じた」で閉じる。閉じた個体の所で止まる: 同じ組の個体なら自分の子孫へ自分で
        /// 伝え（子孫は一番近い組の祖先の閉鎖に入る）、前に閉じた個体なら子孫は全部閉じている。
        /// </summary>
        private void CloseDescendants(KernelInstance m, KernelInstance root)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (!x.IsEnded && !x.IsClosed)
                {
                    MarkClosed(x, KernelCloseReason.ParentClosed, root, null, KernelStage.None);
                    CloseDescendants(x, root);
                }
            }
        }

        private void MarkClosed(KernelInstance m, KernelCloseReason reason, KernelInstance root, KernelInstance? failureOrigin,
            KernelStage failedStage)
        {
            m.Closed = reason;
            m.ClosureRoot = root;
            m.HoldsReadyRequest = false;
            Emit(new KernelEffect(KernelEffectKind.InstanceClosed, m, failedStage, closeReason: reason, closureRoot: root,
                failureOrigin: failureOrigin));
            if (m.Running == KernelStage.PreLoad && KernelStageTable.Rows[KernelStageTable.PreLoad].Cancelable)
            {
                // 取消できる段へ取消を頼む（完了は待つ。始めた段は捨てない）。
                m.CancelRequested = true;
                Emit(new KernelEffect(KernelEffectKind.CancelRequested, m, KernelStage.PreLoad));
            }

            Changed(m);
        }

        /// <summary>
        /// 需要の見直し。事実を書いた時（取り下げ、個体が閉じた）に、需要を失った個体を全部集めてから「取り下げ」で
        /// 閉じ、当たる個体が無くなるまで続ける。1 個体ずつ上へ閉じると、別の枝で同時に需要を失った個体の理由が
        /// 「親が閉じた」に変わり、見る順で結果が変わる。閉じた個体が確定した所で、見限りを伝える。
        /// </summary>
        private void ReviewDemand()
        {
            while (true)
            {
                KernelScanProbe.Look(1);
                var batch = new List<Closing>();
                foreach (KernelInstance m in _instances)
                {
                    KernelScanProbe.Look(1);
                    if (KernelRequests.NeedsWithdrawClose(m))
                    {
                        batch.Add(new Closing(m, KernelCloseReason.Withdrawn));
                    }
                }

                if (batch.Count == 0)
                {
                    PropagateAbandonment();
                    return;
                }

                CloseBatch(batch);
            }
        }

        /// <summary>
        /// 見限りが及ぶ個体に印を付け、変わらなくなるまで続ける。条件は、個体が閉じた時と印が付いた時にしか真に変わらない
        /// ので、その 2 つの直後にだけ呼ぶ。効果の順が見る順の生成引数に依らないよう、常に作った順に周る。
        /// </summary>
        private void PropagateAbandonment()
        {
            // 見限られた個体が 1 つも居なければ、及ぶ先も無い（個体どうしの組を見ずに終わる）。
            if (!_rescanAll && !AnyAbandoned())
            {
                return;
            }

            bool marked;
            do
            {
                KernelScanProbe.Look(1);
                marked = false;
                foreach (KernelInstance m in _instances)
                {
                    KernelScanProbe.Look(1);
                    if (!m.Abandoned && KernelGuards.AbandonmentReaches(m, _instances))
                    {
                        MarkAbandoned(m);
                        marked = true;
                    }
                }
            }
            while (marked);
        }

        private bool AnyAbandoned()
        {
            foreach (KernelInstance m in _instances)
            {
                KernelScanProbe.Look(1);
                if (m.Abandoned)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>印を付け、未決着の待ち手をその場で決着させる。片付けの状態には触らない。</summary>
        private void MarkAbandoned(KernelInstance m)
        {
            m.Abandoned = true;
            // 同じ名前の列で後ろに居る、まだ枠を取っていない個体が、閉じる規則で失敗する。
            Changed(m);
            ChangedLine(m.Name);
            Emit(new KernelEffect(KernelEffectKind.InstanceAbandoned, m));
            KernelRequestOutcome outcome = KernelRequests.AbandonedRequestOutcome(m);
            foreach (KernelRequest request in m.PendingRequests)
            {
                KernelScanProbe.Look(1);
                Settle(request, outcome);
            }

            KernelRemovalOutcome removal = KernelRequests.AbandonedRemovalOutcome(m);
            foreach (KernelRemoval r in m.PendingRemovals)
            {
                KernelScanProbe.Look(1);
                SettleRemoval(r, removal);
            }

            m.PendingRequests.Clear();
            m.PendingRemovals.Clear();
        }

        /// <summary>
        /// 個体の終わり。結果（終わりの理由と、部分木の解放の失敗）は個体の object に残し、親が要る事実は親へ書いてから、
        /// 中核の一覧と親の子の一覧から外す（残りの並びは作った順のまま）。
        /// </summary>
        private void End(KernelInstance m, KernelEndReason reason)
        {
            m.Ended = reason;
            if (reason == KernelEndReason.ReleaseFailed)
            {
                m.SubtreeReleaseFailed = true;
            }

            TellParentOfReleaseFailure(m);
            _slots.Leave(m);
            if (m.Depth > KernelStageTable.Scope || m.Running == KernelStage.ScopeCreate)
            {
                if (reason == KernelEndReason.Disposed)
                {
                    _leftBehind.Add(m);
                }
                else
                {
                    Emit(new KernelEffect(KernelEffectKind.ScopeLeftBehind, m));
                }
            }

            Emit(new KernelEffect(KernelEffectKind.InstanceEnded, m, endReason: reason));
            // 理由は閉じた時に決まり、結果を渡すのは個体の終わり（片付けの中の解放の結果を載せるため）。
            KernelRequestOutcome outcome = KernelRequests.EndOutcome(m, reason);
            foreach (KernelRequest request in m.PendingRequests)
            {
                KernelScanProbe.Look(1);
                Settle(request, outcome);
            }

            KernelRemovalOutcome removal = KernelRequests.RemovalOutcome(m);
            foreach (KernelRemoval r in m.PendingRemovals)
            {
                KernelScanProbe.Look(1);
                SettleRemoval(r, removal);
            }

            m.Canonicalize();
            KernelScanProbe.Look(_instances.Count);
            _instances.Remove(m);
            _recheck.Ended(m);
            KernelInstance? p = m.Parent;
            if (p == null)
            {
                return;
            }

            KernelScanProbe.Look(p.Children.Count);
            p.Children.Remove(m);
            int owned = _definitions.OwnedIndexOf(m.Name);
            if (owned >= 0 && !p.IsEnded)
            {
                p.OwnedChildren[owned] = KernelOwnedChild.HasEnded;
            }

            Changed(p);
        }

        /// <summary>部分木の解放の失敗を、親へ 1 段だけ伝える。</summary>
        private static void TellParentOfReleaseFailure(KernelInstance m)
        {
            if (m.SubtreeReleaseFailed && m.Parent != null)
            {
                m.Parent.SubtreeReleaseFailed = true;
            }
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
                KernelScanProbe.Look(1);
                Settle(request, KernelRequests.ReadyOutcome());
            }

            m.PendingRequests.Clear();
            Changed(m);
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

        /// <summary>
        /// 個体の事実を書いた後に呼ぶ。pump の中でだけ働き、その個体と、それを待つ個体を見直しの候補へ戻す。pump の外で書いた事実は、
        /// 次の pump が始めに全部の個体を見るので拾われる。毎周、全部の個体を見直す向きでは何もしない。
        /// </summary>
        private void Changed(KernelInstance m)
        {
            if (!_recheck.IsActive)
            {
                return;
            }

            _recheck.Changed(m);
            _mates.Changed(m);
        }

        /// <summary>名前の枠の事実（隔離・見限り）を書いた後に呼ぶ。同じ名前の列の全部の個体を、見直しの候補へ戻す。</summary>
        private void ChangedLine(int name)
        {
            if (!_recheck.IsActive)
            {
                return;
            }

            IReadOnlyList<KernelInstance> line = _slots.Generations(name);
            for (int i = 0; i < line.Count; i++)
            {
                KernelScanProbe.Look(1);
                Changed(line[i]);
            }
        }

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
            if (_holdingDelivery)
            {
                return; // 閉鎖の途中。足した効果は FinishDispose が渡す
            }

            if (_pumping)
            {
                _wake = true;
                return;
            }

            _pumping = true;
            bool unfinished = false;
            try
            {
                if (!_rescanAll)
                {
                    _recheck.Begin(_instances);
                }

                int steps = 0;
                while (true)
                {
                    KernelScanProbe.Look(1);
                    if (_rescanAll)
                    {
                        _mates.Clear(); // 前の周で進んだので、控えの答えは古い
                    }

                    FlushEffects();
                    if (_disposed)
                    {
                        _completions.Clear();
                        break;
                    }

                    if (steps >= PumpStepLimit)
                    {
                        unfinished = true;
                        break;
                    }

                    _wake = false;
                    if (_completions.Count > 0)
                    {
                        PendingCompletion c = _completions[0];
                        KernelScanProbe.Look(_completions.Count);
                        _completions.RemoveAt(0);
                        ApplyCompletion(c);
                        Changed(c.Instance);
                        continue;
                    }

                    // (1) 閉じる規則を、効く物が無くなるまで。
                    bool closedAny = false;
                    while (_rescanAll ? ApplyClosingRules() : ApplyClosingRulesToChanged())
                    {
                        KernelScanProbe.Look(1);
                        closedAny = true;
                        steps++;
                    }

                    if (closedAny)
                    {
                        continue;
                    }

                    // (2) 進める規則を 1 歩だけ。進んだら (1) へ戻る（進んだ結果で、閉じる規則が効く事がある）。
                    bool stepped = false;
                    if (_rescanAll)
                    {
                        for (int i = 0; i < _instances.Count; i++)
                        {
                            KernelScanProbe.Look(1);
                            if (Step(_instances[Order(i)], out _, out _))
                            {
                                stepped = true;
                                break;
                            }
                        }
                    }
                    else
                    {
                        stepped = StepNextCandidate();
                    }

                    if (stepped)
                    {
                        steps++;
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
                // 例外で抜ける時も、候補・待ち手・控えを残さない（次の pump は、始めに全部の個体を見る）。
                _recheck.End();
                _mates.Clear();
                _pumping = false;
            }

            if (unfinished)
            {
                _port.ContinueLater();
            }
        }

        /// <summary>
        /// 進める規則を、候補のうち番号の順（scanBackward なら逆順）に当て、最初に進んだ 1 歩で戻る。進めなかった個体は候補から外し、
        /// 進めない理由の個体を待たせる。候補でない個体は、見ても進まず、状態も書かないので、選ばれる個体は全部を見直した時と同じ。
        /// </summary>
        private bool StepNextCandidate()
        {
            bool stepped = false;
            KernelInstance? m;
            while ((m = _recheck.NextAdvance()) != null)
            {
                KernelScanProbe.Look(1);
                if (Step(m, out KernelInstance? waitFor, out bool always))
                {
                    Changed(m);
                    stepped = true;
                    break;
                }

                if (always)
                {
                    _recheck.Hold(m);
                }
                else
                {
                    _recheck.Park(m, waitFor);
                }
            }

            _recheck.ReleaseHeld();
            return stepped;
        }

        private int Order(int i) => _scanBackward ? _instances.Count - 1 - i : i;

        /// <summary>
        /// 効果を出た順に port へ渡す。port の中から API が呼ばれると、効果が後ろに足される。閉鎖の後は、外の仕事か
        /// 利用者に見える変化を始める物を捨てる（受け手が Dispose を呼んで戻った後に段が始まらないように）。決着と
        /// 記録は渡す（全部を捨てると待ち手が決着しない）。
        /// </summary>
        private void FlushEffects()
        {
            while (_nextEffect < _effects.Count)
            {
                KernelScanProbe.Look(1);
                KernelEffect e = _effects[_nextEffect++];
                if (_disposed && StartsOutsideChange(e.Kind))
                {
                    continue;
                }

                switch (e.Kind)
                {
                    case KernelEffectKind.StageStarted:
                        _port.StartStage(e.Instance, e.Stage);
                        break;
                    case KernelEffectKind.CancelRequested:
                        _port.RequestCancel(e.Instance, e.Stage);
                        break;
                    default:
                        _port.Receive(e);
                        break;
                }
            }

            _effects.Clear();
            _nextEffect = 0;
        }

        /// <summary>外の仕事か、利用者に見える変化を始める効果か（閉鎖の後は渡さない）。</summary>
        private static bool StartsOutsideChange(KernelEffectKind kind)
            => kind == KernelEffectKind.StageStarted || kind == KernelEffectKind.CancelRequested
               || kind == KernelEffectKind.StateChanged
               || kind == KernelEffectKind.Added;

        /// <summary>
        /// 閉じる規則（R7 の (1)）の 1 周。同じ時点の状態で効く個体を全部集めてから、1 度に閉じる。
        /// 「進めた」は、実際に閉じる個体が在った時だけ答える。
        /// </summary>
        private bool ApplyClosingRules()
        {
            List<Closing>? batch = null;
            for (int i = 0; i < _instances.Count; i++)
            {
                KernelScanProbe.Look(1);
                KernelInstance m = _instances[Order(i)];
                KernelCloseReason reason = ClosingReason(m);
                if (reason != KernelCloseReason.None)
                {
                    batch ??= new List<Closing>();
                    batch.Add(ClosingOf(m, reason));
                }
            }

            if (batch == null)
            {
                return false;
            }

            CloseTogether(batch);
            return true;
        }

        /// <summary>
        /// ApplyClosingRules と同じ組を、変わった個体だけを見て作る。組は番号の順（scanBackward なら逆順）に並べる（効果の順を、全部を
        /// 見直した時と同じにするため）。遅らせた Remove を持つ閉じていない個体は、効く条件が祖先の鎖の全部に依るので、待つ相手を
        /// 絞らず、閉じる規則を当てるたびに見直す。
        /// </summary>
        private bool ApplyClosingRulesToChanged()
        {
            List<Closing>? batch = null;
            int count = _recheck.TakeClosing(_closingCandidates);
            for (int i = 0; i < count; i++)
            {
                KernelScanProbe.Look(1);
                KernelInstance m = _closingCandidates[i];
                KernelCloseReason reason = ClosingReason(m);
                if (reason != KernelCloseReason.None)
                {
                    batch ??= new List<Closing>();
                    Closing closing = ClosingOf(m, reason);
                    int at = batch.Count;
                    batch.Add(closing);
                    while (at > 0 && (_scanBackward ? batch[at - 1].Instance.Id < m.Id : batch[at - 1].Instance.Id > m.Id))
                    {
                        KernelScanProbe.Look(1);
                        batch[at] = batch[at - 1];
                        at--;
                    }

                    batch[at] = closing;
                }
                else if (m.RemoveDeferred && !m.IsClosed)
                {
                    _recheck.RecheckClosingAgain(m);
                }
            }

            _closingCandidates.Clear();
            if (batch == null)
            {
                return false;
            }

            CloseTogether(batch);
            return true;
        }

        private static Closing ClosingOf(KernelInstance m, KernelCloseReason reason)
            => new Closing(m, reason, reason == KernelCloseReason.Failed ? m : null);

        /// <summary>閉じる規則はこの 2 つだけ。当たらなければ None。</summary>
        private KernelCloseReason ClosingReason(KernelInstance m)
        {
            if (m.IsEnded || m.IsClosed)
            {
                return KernelCloseReason.None;
            }

            // 遅らせた Remove が効く: 鎖の上の親が Ready に達し、祖先に遅らせた Remove が無い（上の物が先に効く）。
            if (m.RemoveDeferred && !KernelGuards.RemoveMustWait(m, _definitions))
            {
                return KernelCloseReason.Removed;
            }

            // 隔離された名前か、見限られた個体の後ろで、まだ枠を取っていない個体は、枠を待たずに失敗する。
            if (m.Depth == KernelStageTable.Slot && _slots.IsBlockedInLine(m))
            {
                return KernelCloseReason.Failed;
            }

            return KernelCloseReason.None;
        }

        /// <summary>進める規則（R7 の (2)）。個体を 1 歩だけ進める。片付けを始めるのは下りの枝だけ。</summary>
        /// <param name="waitFor">進めなかった時の、進めない理由の個体（KernelGuards の説明）。null は自分だけ。</param>
        /// <param name="always">進めなかったが、待つ相手を 1 つに絞れない（毎回見直す）。</param>
        private bool Step(KernelInstance m, out KernelInstance? waitFor, out bool always)
        {
            waitFor = null;
            always = false;
            if (m.IsEnded || _disposed)
            {
                return false;
            }

            if (!m.Descending && m.IsClosed)
            {
                // 走っている段の完了は自分の変化。ViewIn は、退場を妨げている個体が変わった時にも見直す。
                if (m.Running == KernelStage.ViewIn && KernelGuards.CanRetire(m, out waitFor))
                {
                    // 退場してよいので、入場の演出の戻りを待たない。始めた ViewIn には ViewOut が要るので、表示の段に入った深さから下りる。
                    m.Running = KernelStage.None;
                    m.ViewInDetached = true;
                    m.Depth = KernelStageTable.Active;
                }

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

            return m.Descending ? StepDown(m, out waitFor) : StepUp(m, out waitFor, out always);
        }

        private bool StepUp(KernelInstance m, out KernelInstance? waitFor, out bool always)
        {
            waitFor = null;
            always = false;
            if (m.Running != KernelStage.None)
            {
                return false;
            }

            KernelStageRow row;
            switch (m.Depth)
            {
                case KernelStageTable.Slot:
                    if (!KernelGuards.CanTakeSlot(m, _definitions, _slots, out waitFor))
                    {
                        return false;
                    }

                    _slots.Take(m);
                    m.Depth = KernelStageTable.Scope;
                    Emit(new KernelEffect(KernelEffectKind.SlotTaken, m));
                    return true;
                case KernelStageTable.Physical:
                    // 定義の持ち物の子を、1 歩で全部作る（1 つずつ作ると、作る順で結果が変わる）。
                    bool created = false;
                    foreach (int child in _definitions.OwnedChildren(m.Name))
                    {
                        KernelScanProbe.Look(1);
                        if (m.OwnedChildren[_definitions.OwnedIndexOf(child)] == KernelOwnedChild.NotCreated)
                        {
                            CreateInstance(child, m, null, false);
                            created = true;
                        }
                    }

                    if (created)
                    {
                        return true;
                    }

                    if (!KernelGuards.CanStartPhysicalLoad(m, _definitions, out waitFor, out always))
                    {
                        return false;
                    }

                    row = KernelStageTable.Rows[KernelStageTable.Physical];
                    StartStage(m, row.Enter, row.EnterStartState);
                    return true;
                case KernelStageTable.RequiredChildren:
                    if (!KernelGuards.RequiredChildrenReady(m, _definitions, out waitFor, out always))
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


        /// <summary>片付け（R5）。閉じた理由に依らず同じ 1 本で、出口の要る段を逆順に出る。</summary>
        private bool StepDown(KernelInstance m, out KernelInstance? waitFor)
        {
            waitFor = null;
            if (m.Running != KernelStage.None)
            {
                return false;
            }

            if (m.ReleaseFailed)
            {
                // 解放に失敗した個体は、残りの出口を走らせず、子が全部終わってから ReleaseFailed で終わる。
                if (!KernelGuards.AllChildrenEnded(m, out waitFor))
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
                    if (!KernelGuards.CanRetire(m, out waitFor))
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
                    if (!KernelGuards.AllChildrenEnded(m, out waitFor))
                    {
                        return false;
                    }

                    End(m, KernelRequests.EndReasonOf(m.Closed));
                    return true;
            }

            if (_rescanAll
                    ? !KernelGuards.MayLeaveUpperStages(m, _mates.Of(m).Retired)
                    : !KernelGuards.MayLeaveUpperStages(m, _mates, out waitFor))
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
                    if (_rescanAll
                            ? !KernelGuards.MatesReleased(m, _mates.Of(m).Released)
                            : !KernelGuards.MatesReleased(m, _mates, out waitFor))
                    {
                        return false;
                    }

                    // 子の後始末（OnAfterUnLoaded と asset の返却）は、親の物をまだ触る。子は閉じて実体を返した親を待たないので、循環しない。
                    if (!KernelGuards.AllChildrenEnded(m, out waitFor))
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
            if (c.Stage == KernelStage.ViewIn && m.ViewInDetached)
            {
                // 切り離した ViewIn の戻り（個体が終わった後の事も在る）。走っている段には触らず、失敗だけを記録する。
                m.ViewInDetached = false;
                if (c.Result != KernelStageResult.Succeeded)
                {
                    Emit(new KernelEffect(KernelEffectKind.LateFailureRecorded, m, c.Stage));
                }

                return;
            }

            if (m.IsEnded)
            {
                // 撤去が待たなかった OnStabled の初めての戻り。決着した結果は変えず、失敗だけを記録する（Δ1）。
                if (c.Stage == KernelStage.Stabled && m.Stabled == KernelStabled.Running)
                {
                    m.Stabled = KernelStabled.NotPublished;
                    if (c.Result != KernelStageResult.Succeeded)
                    {
                        Emit(new KernelEffect(KernelEffectKind.LateFailureRecorded, m, c.Stage));
                    }
                }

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
                    FailForward(m, c.Stage);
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

                if (row.ExitRequiredFromStart || c.Result == KernelStageResult.FailedAfterAcquire)
                {
                    m.Depth = depth + 1; // 出口は始めた時から要る（途中まで確保した物を返す先）
                }

                if (c.Result == KernelStageResult.Canceled && m.IsClosed)
                {
                    return;
                }

                if (c.Result == KernelStageResult.Interrupted && m.IsClosed)
                {
                    // 論理の段の中断: Initialize は済んでいるので、論理の出口が要る（失敗では要らない）。
                    m.Depth = depth + 1;
                    return;
                }

                FailForward(m, c.Stage);
                return;
            }

            // 出口の完了。解放（実体の unload・Scene 所有の asset の解放）の失敗は名前の隔離。
            bool releaseStage = c.Stage == KernelStage.PhysicalUnload || c.Stage == KernelStage.ScopeRelease;
            if (releaseStage && !ok)
            {
                _slots.Quarantine(m.Name);
                m.ReleaseFailed = true;
                Emit(new KernelEffect(KernelEffectKind.NameQuarantined, m));
                // 同じ名前の、まだ枠を取っていない個体が、閉じる規則で失敗する。
                ChangedLine(m.Name);
                return;
            }

            if (!ok)
            {
                Emit(new KernelEffect(KernelEffectKind.CleanupFailureRecorded, m, c.Stage));
            }

            m.Depth = depth;
            // 出口の始めに書いた時だけ、終わりも書く（LoadCanceled を書いた個体は、AfterUnloading まで何も書かない）。
            if (m.EmittedState == row.ExitStartState)
            {
                EmitState(m, row.ExitDoneState);
            }
        }

        /// <summary>前進の失敗。閉じていなければ「失敗」で閉じる。閉じた後に戻った失敗は記録だけ（Δ1）。</summary>
        private void FailForward(KernelInstance m, KernelStage stage)
        {
            if (m.IsClosed)
            {
                Emit(new KernelEffect(KernelEffectKind.LateFailureRecorded, m, stage));
                return;
            }

            CloseFailed(m, stage);
        }
    }
}
