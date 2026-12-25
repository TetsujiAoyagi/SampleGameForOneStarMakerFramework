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
        /// 1 回の pump の、規則の適用の回数（閉じる規則の周と、進める規則の歩の和）の上限。
        /// 超えたら規則の組が回り続けている（L2）。
        ///
        /// この上限の中で保証する規模は、1 回の撤去で閉じる個体（撤去する個体自身と、一緒に閉じる子孫）256 まで（1 個体に約 10 歩）。
        /// 1 回の呼び出しの中で全部終わるのは、次の 4 つが揃う時だけ: 対象が全部 Ready、その Remove が保留されない（必須の子への
        /// Remove は、必須の鎖の上の親が Ready になるまでと、祖先の遅らせた Remove が効くまで保留する）、出口の段が全部同期に
        /// 成功する、通知の受け手から API を呼び足さない。超えた規模は保証せず、数えて断る検査も持たない（上限を超えれば例外になる）。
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
        /// <summary>
        /// 外す契約の変更（K1b の検査のための生成引数。製品の挙動を選ぶ設定ではない）。既定は何も外さない（K1a と同じ）。
        /// 撤去は K2（KernelContractVariant を参照）。
        /// </summary>
        private readonly KernelContractVariant _variant;
        /// <summary>終わっていない個体だけ（作った順）。終わった個体は、終わった歩で外す。</summary>
        private readonly List<KernelInstance> _instances = new List<KernelInstance>();
        /// <summary>作った個体の数（次の個体の通し番号）。</summary>
        private int _createdCount;
        private readonly KernelMateScan _mates;
        /// <summary>
        /// 毎周、全部の個体を見直す（検査のための生成引数。製品の呼び手は指定しない）。変わった個体だけを見直す向きとの突き合わせと、
        /// 契約の変更を外した変種が使う（待つ相手の表は、既定の規則の分しか持たない）。この向きは、候補・待ち手・pump の間の
        /// 仲間の控えを使わない（共有すると、同じ誤りが両方に出て突き合わせが通る）。
        /// </summary>
        private readonly bool _rescanAll;
        private readonly KernelRecheck _recheck;
        /// <summary>閉じる規則の 1 回の間だけ使う、見直す個体の並び（使い終えたら空にする）。</summary>
        private readonly List<KernelInstance> _closingCandidates = new List<KernelInstance>();
        private readonly KernelNameSlots _slots;
        private readonly int[] _generationCounts;
        private readonly List<PendingCompletion> _completions = new List<PendingCompletion>();
        private readonly List<KernelEffect> _effects = new List<KernelEffect>();
        private bool _pumping;
        private bool _wake;
        private bool _disposed;

        /// <summary>同じ時点で閉じる個体の組の 1 件。</summary>
        private readonly struct Closing
        {
            internal readonly KernelInstance Instance;
            internal readonly KernelCloseReason Reason;
            /// <summary>閉鎖の根。既定は自分。drain の後の遅らせた閉じ（Δ5 を外した変種）だけが、閉じた部分木の個体を根にする。</summary>
            internal readonly KernelInstance Root;

            internal Closing(KernelInstance instance, KernelCloseReason reason, KernelInstance? root = null)
            {
                Instance = instance;
                Reason = reason;
                Root = root ?? instance;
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
            KernelContractVariant variant = default, bool rescanAll = false)
        {
            _definitions = definitions;
            _port = port;
            _scanBackward = scanBackward;
            _variant = variant;
            _rescanAll = rescanAll || !variant.IsDefault;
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
        internal KernelContractVariant Variant => _variant;
        internal bool RescanAll => _rescanAll;

        // ── API: 事実を書いて pump を起こす ─────────────────────────────

        internal KernelAddResult Add(string name) => Add(_definitions.IndexOf(name));

        internal KernelAddResult Add(int name) => AddCore(name, null);

        internal KernelAddResult AddChild(KernelInstance parent, string name) => AddChild(parent, _definitions.IndexOf(name));

        internal KernelAddResult AddChild(KernelInstance parent, int name)
        {
            RequireOwn(parent);
            return AddCore(name, parent);
        }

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

        private KernelAddResult AddCore(int name, KernelInstance? explicitParent)
        {
            if (_disposed)
            {
                return default;
            }

            KernelAddPlan plan = KernelRequests.Resolve(_definitions, _instances, _slots, name, explicitParent, _variant);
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
                bool parentCreated = false;
                foreach (int ancestor in plan.MissingAncestors)
                {
                    KernelScanProbe.Look(1);
                    KernelInstance created = CreateInstance(ancestor, parent);
                    WriteAcceptanceFacts(created, explicitParent, parentCreated);
                    parent = created;
                    parentCreated = true;
                }

                target = CreateInstance(name, parent);
                WriteAcceptanceFacts(target, explicitParent, parentCreated);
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
        /// 受理の時の事実（契約の変更 Δ6・Δ7 を外した変種だけが書く。既定の中核では何もしない）。要求の子（親の Active で
        /// 始まる子）に、親の要る深さを書く。受理の後に変えない。
        /// </summary>
        private void WriteAcceptanceFacts(KernelInstance c, KernelInstance? explicitParent, bool parentCreated)
        {
            KernelInstance? q = c.Parent;
            if (q == null || !_definitions.StartsAtParentActive(c.Name) || (!_variant.WithoutDelta6 && !_variant.WithoutDelta7))
            {
                return;
            }

            bool parentActive = !q.IsClosed && KernelGuards.IsActiveLikeDirector(q);
            if (explicitParent != null)
            {
                // 親の個体を指した要求（Δ6 の (a)(b)）。
                if (!_variant.WithoutDelta6) return;
                if (parentActive)
                {
                    _variant.Row("Δ6.a");
                }
                else
                {
                    c.WaitsForParentReady = true;
                    _variant.Row("Δ6.b");
                }

                return;
            }

            if (parentCreated)
            {
                // 同じ Add が作った祖先の子（Δ7 の (i)）。
                if (!_variant.WithoutDelta7) return;
                c.AncestorJoin = KernelAncestorJoin.CreatedWithAncestor;
                _variant.Row("Δ7.i");
                return;
            }

            if (q.Depth == KernelStageTable.Slot && !_slots.IsFirstInLine(q))
            {
                // 親の名前の最新が、旧い世代の通過を待つ未登録の次の世代（Δ6 の (d)）。
                if (!_variant.WithoutDelta6) return;
                c.WaitsForParentReady = true;
                _variant.Row("Δ6.d");
                return;
            }

            if (!parentActive && !q.Ready)
            {
                // 既に在るロード中（Active の前）の生きた祖先に合流した（Δ7 の (iii)）。
                if (!_variant.WithoutDelta7) return;
                c.AncestorJoin = KernelAncestorJoin.JoinedLoadingAncestor;
                _variant.Row("Δ7.iii");
            }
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
            Emit(new KernelEffect(KernelEffectKind.RemovalAccepted, m, removal: removal));
            if (m.IsEnded)
            {
                SettleRemoval(removal, KernelRequests.RemovalOutcome(m));
                Pump();
                return removal;
            }

            if (!m.IsClosed)
            {
                if (KernelGuards.RemoveMustWait(m, _definitions))
                {
                    m.RemoveDeferred = true;
                    KernelDecisionProbe.Row(KernelDecisionProbe.RowRemoveDeferred);
                    Changed(m);
                    if (_variant.WithoutDelta1)
                    {
                        // 必須の子への Remove は、親が Ready に達するか終わるまで遅らせる（Δ1 の (c)。K1a のまま）。
                        // 自分の Ready を待つだけの Remove（保留した個体への 2 回目など）は (c) ではないので記録しない。
                        if (KernelGuards.RemoveWaitsForParent(m, _definitions))
                        {
                            _variant.Row("Δ1.c");
                        }

                        DeferRemoveUntilReady(m);
                    }
                }
                else if (_variant.WithoutDelta1 && !m.Ready
                         && (KernelGuards.PastDeadline(m, _definitions) || KernelGuards.GroupRoot(m, _definitions) != m))
                {
                    DeferRemoveUntilReady(m);
                }
                else
                {
                    if (_variant.WithoutDelta1 && !m.Ready)
                    {
                        _variant.Row("Δ1.i");
                    }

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
                CloseOne(m, KernelCloseReason.Failed);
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

        /// <summary>
        /// Δ1 を外した変種の保留（今の契約の (ii)）: 遅らせた Remove の事実として受理し、Ready の後に「遅らせた Remove が効く」で
        /// 閉じる。遅らせた時点で、子孫のうち必須で繋がらない物（段を持った子孫を含む）を、API の時点で「親が閉じた」で閉じる（(b)）。
        /// 合流と、この個体を親にする受理の拒否（(a)）は、K1a の IsLeaving のまま。
        /// </summary>
        private void DeferRemoveUntilReady(KernelInstance m)
        {
            _variant.Row("Δ1.ii");
            m.RemoveDeferred = true;
            m.RemoveUntilReady = true;
            var batch = new List<Closing>();
            CollectUnchainedDescendants(m, batch);
            if (batch.Count > 0)
            {
                _variant.Row("Δ1.b");
                CloseTogether(batch);
            }
        }

        private void CollectUnchainedDescendants(KernelInstance m, List<Closing> batch)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (x.IsEnded || x.IsClosed)
                {
                    continue;
                }

                if (_definitions.KindOf(x.Name) == KernelChildKind.Required)
                {
                    CollectUnchainedDescendants(x, batch);
                }
                else
                {
                    batch.Add(new Closing(x, KernelCloseReason.ParentClosed));
                }
            }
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

        /// <summary>
        /// 閉鎖。未決着の待ち手は閉鎖で決着し、この後 pump は何もしない。port の中から呼ばれた時は、出してあって
        /// まだ渡していない効果のうち、外の仕事か利用者に見える変化を始める物を捨てる（FlushEffects）。
        /// </summary>
        internal void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _completions.Clear();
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

            Pump();
        }

        /// <summary>port が論理の段の入口（Initialize の後、OnLoaded の前）で問う。</summary>
        internal bool IsClosed(KernelInstance m) => m.IsClosed || m.IsEnded;

        // ── 事実の書き込み（同期。外の code を呼ばない） ─────────────────

        private KernelInstance CreateInstance(int name, KernelInstance? parent)
        {
            var m = new KernelInstance(_identity, _createdCount++, name, _generationCounts[name]++, parent,
                _definitions.IsOwnedByDefinition(name), _definitions.OwnedChildren(name).Length);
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
            KernelDecisionProbe.Row(KernelDecisionProbe.RowCreatedSelf);
            Changed(m);
            if (parent != null)
            {
                KernelDecisionProbe.Row(KernelDecisionProbe.RowCreatedParent);
                Changed(parent);
            }

            return m;
        }

        private void CloseOne(KernelInstance m, KernelCloseReason reason)
            => CloseTogether(new List<Closing> { new Closing(m, reason) });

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

            // 組の全部に理由を書いてから子孫へ伝える（各個体が自分の閉鎖の根になる。drain の後の遅らせた閉じだけは、閉じた部分木の個体が根）。
            foreach (Closing c in batch)
            {
                KernelScanProbe.Look(1);
                MarkClosed(c.Instance, c.Reason, c.Root);
            }

            foreach (Closing c in batch)
            {
                KernelScanProbe.Look(1);
                CloseDescendants(c.Instance, c.Root);
            }
        }

        /// <summary>必須の子の失敗が Ready の前の親を失敗にする伝播を、組へ上向きに足し切る。</summary>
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

                var failed = new Closing(p, KernelCloseReason.Failed);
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

                m = p;
            }
        }

        /// <summary>
        /// 閉じていない子孫を「親が閉じた」で閉じる。閉じた個体の所で止まる: 同じ組の個体なら自分の子孫へ自分で
        /// 伝え（子孫は一番近い組の祖先の閉鎖に入る）、前に閉じた個体なら子孫は全部閉じている。
        /// </summary>
        private void CloseDescendants(KernelInstance m, KernelInstance root)
        {
            // Δ5 を外した変種の drain: 閉じた部分木に、締切を越えた群に居て Active の前の個体が在れば、締切を越えた群の個体を
            // 閉じずに前進させ（遅らせた閉じ）、締切の前の群の個体は今のまま閉じる。効くのは閉じる規則「遅らせた閉じが効く」。
            bool drain = _variant.WithoutDelta5 && SubtreeLoadingPastDeadline(root, root);
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (!x.IsEnded && !x.IsClosed)
                {
                    if (drain && DrainEligible(x, root))
                    {
                        if (!x.DrainDeferred)
                        {
                            x.DrainDeferred = true;
                            x.DrainRoot = root;
                            _variant.Row("Δ5");
                        }
                    }
                    else
                    {
                        MarkClosed(x, KernelCloseReason.ParentClosed, root);
                    }

                    CloseDescendants(x, root);
                }
            }
        }

        /// <summary>
        /// drain で閉じずに前進させてよい個体（Δ5）: 締切を越えた群に居て、その群が丸ごと閉じた部分木の中に在り（群の根が閉じた
        /// 個体 root の真の子孫）、群の根が閉じていない。閉じた個体と同じ群の個体（root 自身の群、root より上に根の在る群）と、根が
        /// 先に閉じた群は、根や親が無いと前進できないのでロード中ではなく、今のまま閉じる。
        /// </summary>
        private bool DrainEligible(KernelInstance x, KernelInstance root)
        {
            KernelInstance g = KernelGuards.GroupRoot(x, _definitions);
            if (!g.PhysicalStarted || g == root || (g != x && g.IsClosed))
            {
                return false;
            }

            for (KernelInstance? a = g.Parent; a != null; a = a.Parent)
            {
                KernelScanProbe.Look(1);
                if (a == root)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>部分木に、閉じていない・drain で前進させてよい・Active の前の個体が居るか（Δ5）。</summary>
        private bool SubtreeLoadingPastDeadline(KernelInstance m, KernelInstance root)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (x.IsEnded || x.IsClosed)
                {
                    continue;
                }

                if ((DrainEligible(x, root) && !KernelGuards.IsActiveLikeDirector(x)) || SubtreeLoadingPastDeadline(x, root))
                {
                    return true;
                }
            }

            return false;
        }

        private void MarkClosed(KernelInstance m, KernelCloseReason reason, KernelInstance root)
        {
            if (reason == KernelCloseReason.ParentClosed && m.WaitsForParentReady && m.Depth == KernelStageTable.Slot)
            {
                // 親の Ready を待っている子の要求が、親の部分木の閉じで「親が閉じた」で決着する（Δ6 の (c)）。
                _variant.Row("Δ6.c");
            }

            m.Closed = reason;
            m.ClosureRoot = root;
            m.HoldsReadyRequest = false;
            Emit(new KernelEffect(KernelEffectKind.InstanceClosed, m, closeReason: reason, closureRoot: root));
            if (m.Running == KernelStage.PreLoad && KernelStageTable.Rows[KernelStageTable.PreLoad].Cancelable)
            {
                // 取消できる段へ取消を頼む（完了は待つ。始めた段は捨てない）。
                m.CancelRequested = true;
                Emit(new KernelEffect(KernelEffectKind.CancelRequested, m, KernelStage.PreLoad));
            }

            KernelDecisionProbe.Row(KernelDecisionProbe.RowClosed);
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
                    if (KernelRequests.NeedsWithdrawClose(m, _definitions, _variant))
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
            KernelDecisionProbe.Row(KernelDecisionProbe.RowAbandonedSelf);
            Changed(m);
            KernelDecisionProbe.Row(KernelDecisionProbe.RowAbandonedLine);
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
            KernelDecisionProbe.Row(KernelDecisionProbe.RowEnded);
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

            KernelDecisionProbe.Row(KernelDecisionProbe.RowEndedParent);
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
            KernelDecisionProbe.Row(KernelDecisionProbe.RowReady);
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
            if (_pumping)
            {
                _wake = true;
                return;
            }

            _pumping = true;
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

                    _wake = false;
                    if (_completions.Count > 0)
                    {
                        PendingCompletion c = _completions[0];
                        KernelScanProbe.Look(_completions.Count);
                        _completions.RemoveAt(0);
                        KernelDecisionProbe.Write(KernelDecisionProbe.Completion, c.Instance.Id, (int)c.Stage, (int)c.Result);
                        ApplyCompletion(c);
                        KernelDecisionProbe.Row(KernelDecisionProbe.RowCompleted);
                        Changed(c.Instance);
                        continue;
                    }

                    // (1) 閉じる規則を、効く物が無くなるまで。
                    bool closedAny = false;
                    while (_rescanAll ? ApplyClosingRules() : ApplyClosingRulesToChanged())
                    {
                        KernelScanProbe.Look(1);
                        closedAny = true;
                        CountRule(ref steps);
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
                            KernelDecisionProbe.Stash(_instances[Order(i)].Id);
                            if (Step(_instances[Order(i)], out _, out _))
                            {
                                KernelDecisionProbe.WriteStashed(KernelDecisionProbe.Advanced);
                                stepped = true;
                                break;
                            }
                        }
                    }
                    else
                    {
                        stepped = StepNextCandidate();
                    }

                    if (!stepped) KernelDecisionProbe.Write(KernelDecisionProbe.Advanced, -1);
                    if (stepped)
                    {
                        CountRule(ref steps);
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
                    KernelDecisionProbe.Write(KernelDecisionProbe.Advanced, m.Id);
                    KernelDecisionProbe.Row(KernelDecisionProbe.RowStepped);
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

        private static void CountRule(ref int steps)
        {
            if (++steps > PumpStepLimit)
            {
                throw new InvalidOperationException("L2 1 回の pump の規則の適用が " + PumpStepLimit + " 回を超えた");
            }
        }

        private int Order(int i) => _scanBackward ? _instances.Count - 1 - i : i;

        /// <summary>
        /// 効果を出た順に port へ渡す。port の中から API が呼ばれると、効果が後ろに足される。閉鎖の後は、外の仕事か
        /// 利用者に見える変化を始める物を捨てる（受け手が Dispose を呼んで戻った後に段が始まらないように）。決着と
        /// 記録は渡す（全部を捨てると待ち手が決着しない）。
        /// </summary>
        private void FlushEffects()
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                KernelScanProbe.Look(1);
                KernelEffect e = _effects[i];
                if (_disposed && StartsOutsideChange(e.Kind))
                {
                    continue;
                }

                KernelDecisionProbe.Write(KernelDecisionProbe.Effect, (int)e.Kind, e.Instance.Id, (int)e.Stage, (int)e.State, (int)e.CloseReason * 16 + (int)e.EndReason);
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
        }

        /// <summary>外の仕事か、利用者に見える変化を始める効果か（閉鎖の後は渡さない）。</summary>
        private static bool StartsOutsideChange(KernelEffectKind kind)
            => kind == KernelEffectKind.StageStarted || kind == KernelEffectKind.CancelRequested
               || kind == KernelEffectKind.ScopeCreated || kind == KernelEffectKind.StateChanged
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
                    batch.Add(new Closing(m, reason, m.DrainDeferred ? m.DrainRoot : null));
                }
            }

            KernelDecisionProbe.Write(KernelDecisionProbe.ClosingRound, batch == null ? 0 : batch.Count);
            for (int i = 0; batch != null && i < batch.Count; i++) KernelDecisionProbe.Write(KernelDecisionProbe.Closing, batch[i].Instance.Id, (int)batch[i].Reason, batch[i].Root.Id);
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
                    var closing = new Closing(m, reason, m.DrainDeferred ? m.DrainRoot : null);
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
                    KernelDecisionProbe.Row(KernelDecisionProbe.RowNone);
                    _recheck.RecheckClosingAgain(m);
                }
            }

            _closingCandidates.Clear();
            KernelDecisionProbe.Write(KernelDecisionProbe.ClosingRound, batch == null ? 0 : batch.Count);
            for (int i = 0; batch != null && i < batch.Count; i++) KernelDecisionProbe.Write(KernelDecisionProbe.Closing, batch[i].Instance.Id, (int)batch[i].Reason, batch[i].Root.Id);
            if (batch == null)
            {
                return false;
            }

            CloseTogether(batch);
            return true;
        }

        /// <summary>閉じる規則はこの 2 つだけ。当たらなければ None。</summary>
        private KernelCloseReason ClosingReason(KernelInstance m)
        {
            if (m.IsEnded || m.IsClosed)
            {
                return KernelCloseReason.None;
            }

            // 遅らせた Remove が効く: 鎖の上の親が Ready に達し、祖先に遅らせた Remove が無い（上の物が先に効く）。
            // Δ1 を外した変種の保留も、自分の Ready の後に同じ規則で効く。Δ5 を外した変種の drain の遅らせた閉じも、同じ規則で
            // 「部分木のロード中の個体が全部 Active か終わりになった」時に効く（閉じる規則を増やさない）。
            KernelCloseReason deferred = KernelGuards.DeferredClosing(m, _definitions);
            if (deferred != KernelCloseReason.None)
            {
                return deferred;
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
                case KernelStageTable.Scope:
                    m.Depth = KernelStageTable.PreLoad;
                    Emit(new KernelEffect(KernelEffectKind.ScopeCreated, m));
                    return true;
                case KernelStageTable.Physical:
                    // 定義の持ち物の子を、1 歩で全部作る（1 つずつ作ると、作る順で結果が変わる）。
                    bool created = false;
                    foreach (int child in _definitions.OwnedChildren(m.Name))
                    {
                        KernelScanProbe.Look(1);
                        if (m.OwnedChildren[_definitions.OwnedIndexOf(child)] == KernelOwnedChild.NotCreated)
                        {
                            CreateInstance(child, m);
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
                    if (!_variant.IsDefault)
                    {
                        // 締切の事実（変種だけが書く。既定の中核の状態の写しを変えないため）。
                        m.PhysicalStarted = true;
                    }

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

            if (!m.PhysicalGatePassed) KernelDecisionProbe.Write(KernelDecisionProbe.Gate, m.Id);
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
                    Emit(new KernelEffect(KernelEffectKind.LateFailureRecorded, m));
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
                        Emit(new KernelEffect(KernelEffectKind.LateFailureRecorded, m));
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
                        if (_variant.WithoutDelta1 && !m.OwnedByDefinition && !m.RemoveDeferred && !KernelRequests.HasDemand(m))
                        {
                            // Δ1 を外した変種: 締切を越えて需要が 0 になった個体は、Ready を固定する歩で需要を数えて「取り下げ」で閉じる。
                            _variant.Row("Δ1.d");
                            CloseOne(m, KernelCloseReason.Withdrawn);
                        }
                        else
                        {
                            MakeReady(m);
                        }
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
                    // 論理の段の中断: Initialize は済んでいるので、論理の出口が要る（失敗では要らない）。
                    m.Depth = depth + 1;
                    return;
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
                // 同じ名前の、まだ枠を取っていない個体が、閉じる規則で失敗する。
                KernelDecisionProbe.Row(KernelDecisionProbe.RowQuarantinedLine);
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
        private void FailForward(KernelInstance m)
        {
            if (m.IsClosed)
            {
                Emit(new KernelEffect(KernelEffectKind.LateFailureRecorded, m));
                return;
            }

            CloseOne(m, KernelCloseReason.Failed);
        }
    }
}
