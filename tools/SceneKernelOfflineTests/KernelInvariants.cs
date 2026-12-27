#nullable enable

using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// 状態の検査（HANDOFF §5 の S1〜S23、L1 と、見限りの S24〜S27、L3）。偽の port の記録（port が受けた効果と、port が行った段の結果）
    /// だけから判定する。中核の内部は読まない（中核の自己申告で判定すると、規則と一緒に壊れた値が通る）。
    /// C1 は KernelExplorer、L2 は偽の port が続きを頼まれた事（FakeKernelPort.ContinueLater）で見る。
    /// </summary>
    internal static class KernelInvariants
    {
        /// <summary>
        /// 検査を止めている（探索が、既に検査した歩を再生している間）。検査は状態を書かないので、止めても
        /// 状態と鍵は同じになる（E7 の検査がそれを確かめる）。
        /// </summary>
        [System.ThreadStatic]
        internal static bool Suspended;

        internal readonly struct ExpectedJoin
        {
            internal readonly bool Reject;
            /// <summary>合流するはずの個体（-1 なら新しく作る）。</summary>
            internal readonly int Join;
            /// <summary>新しい個体の、既に在るはずの一番深い祖先（-1 なら根から作る）。</summary>
            internal readonly int Parent;
            /// <summary>Parent の下に作るはずの祖先の数。</summary>
            internal readonly int MissingAncestors;
            /// <summary>拒否するはずの時の、理由と相手の名前（Reject が偽なら使わない）。</summary>
            internal readonly KernelRejectReason Reason;
            internal readonly int By;

            internal ExpectedJoin(KernelRejectReason reason, int by)
            {
                Reject = true;
                Join = -1;
                Parent = -1;
                MissingAncestors = 0;
                Reason = reason;
                By = by;
            }

            internal ExpectedJoin(bool reject, int join, int parent, int missingAncestors)
            {
                Reason = KernelRejectReason.None;
                By = -1;
                Reject = reject;
                Join = join;
                Parent = parent;
                MissingAncestors = missingAncestors;
            }
        }

        private static bool FailedRelease(PortInstance x) => x.ReleaseFailed || x.Ended == KernelEndReason.ReleaseFailed;

        private static bool Leaving(PortInstance x) => x.IsClosed || x.RemoveRequested;

        private static int LatestOpen(FakeKernelPort port, int name, int parent)
        {
            for (int i = port.Instances.Count - 1; i >= 0; i--)
            {
                PortInstance x = port.Instances[i];
                if (x.Name == name && x.ParentId == parent && !x.IsEnded) return i;
            }

            return -1;
        }

        /// <summary>受理・拒否・合流の規則（§2.3）を、port の記録から独立に当てる（S20 と受理の規則）。</summary>
        internal static ExpectedJoin ExpectJoin(FakeKernelPort port, int name, int explicitParent)
        {
            KernelDefinitions defs = port.Defs;
            if (port.Disposed) return new ExpectedJoin(KernelRejectReason.Disposed, -1);
            var chain = new List<int>();
            for (int k = defs.ParentOf(name); k >= 0; k = defs.ParentOf(k)) chain.Insert(0, k);
            if (explicitParent >= 0)
            {
                // 指した親の解放の失敗 → 親の終わり → 近い祖先から順に、解放の失敗・離脱 → 名前の枠。
                PortInstance p = port.Instances[explicitParent];
                if (defs.ParentOf(name) != p.Name) return new ExpectedJoin(KernelRejectReason.NotChildOfParent, p.Name);
                if (FailedRelease(p)) return new ExpectedJoin(KernelRejectReason.ReleaseFailed, p.Name);
                if (p.IsEnded) return new ExpectedJoin(KernelRejectReason.ParentEnded, p.Name);
                for (int a = explicitParent; a >= 0; a = port.Instances[a].ParentId)
                {
                    PortInstance x = port.Instances[a];
                    if (FailedRelease(x)) return new ExpectedJoin(KernelRejectReason.ReleaseFailed, x.Name);
                    if (Leaving(x)) return new ExpectedJoin(KernelRejectReason.ParentLeaving, x.Name);
                }
            }

            KernelRejectReason own = NameReason(port, name);
            if (own != KernelRejectReason.None) return new ExpectedJoin(own, name);

            // 根から、解決した親の下の最新の個体を辿る（途切れた所から下は居ない）。
            var found = new int[chain.Count];
            int parent = -1;
            int missing = 0;
            for (int i = 0; i < chain.Count; i++)
            {
                found[i] = missing > 0 ? -1 : LatestOpen(port, chain[i], parent);
                if (found[i] < 0) missing++;
                else parent = found[i];
            }

            for (int i = chain.Count - 1; i >= 0; i--)
            {
                KernelRejectReason r = NameReason(port, chain[i]);
                if (r != KernelRejectReason.None) return new ExpectedJoin(r, chain[i]);
                if (explicitParent < 0 && found[i] >= 0 && Leaving(port.Instances[found[i]]))
                {
                    return new ExpectedJoin(KernelRejectReason.ParentLeaving, chain[i]);
                }
            }

            if (explicitParent >= 0)
            {
                parent = explicitParent;
                missing = 0;
            }

            if (missing == 0)
            {
                int t = LatestOpen(port, name, parent);
                if (t >= 0 && !Leaving(port.Instances[t])) return new ExpectedJoin(false, t, parent, 0);
            }

            return new ExpectedJoin(false, -1, parent, missing);
        }

        /// <summary>名前の枠の側の拒否の理由: 隔離された名前か、終わっていない見限られた個体を持つ名前。</summary>
        private static KernelRejectReason NameReason(FakeKernelPort port, int name)
        {
            if (port.Quarantined[name]) return KernelRejectReason.ReleaseFailed;
            foreach (PortInstance x in port.Instances)
            {
                if (x.Name == name && x.Abandoned && !x.IsEnded) return KernelRejectReason.Abandoned;
            }

            return KernelRejectReason.None;
        }

        /// <summary>受理と拒否を、両方の向きで期待と比べる（S27）。受理なら、合流の相手も見る（S20）。</summary>
        internal static void CheckAccept(FakeKernelPort port, ExpectedJoin expected, KernelAddResult result, int before, int name)
        {
            if (result.Accepted) CheckJoin(port, expected, result.Request!, before);
            else if (!expected.Reject) port.Violate("S27 受理するはずの要求を拒否した: " + port.Defs.NameOf(name));
            else if (result.Rejection != expected.Reason || result.RejectedBy != expected.By)
            {
                port.Violate("S27 拒否の理由か相手の名前が違う: " + port.Defs.NameOf(name) + "（" + result.Rejection + "/" + result.RejectedBy
                             + " 期待 " + expected.Reason + "/" + expected.By + "）");
            }
        }

        /// <summary>
        /// S32: 失敗で閉じた個体には失敗の元が在り、元の個体も失敗で閉じる（同じ組の中では、後に知らせが来る）。失敗でなければ元は無い。
        /// 元は自分か子孫で、この歩で段の失敗を返した個体の閉じなら、自分とその段を指す。
        /// </summary>
        internal static void OnClosed(FakeKernelPort port, PortInstance x, in KernelEffect e)
        {
            string lbl = port.Label(x);
            if (e.CloseReason != KernelCloseReason.Failed)
            {
                if (e.FailureOrigin != null || e.Stage != KernelStage.None) port.Violate("S32 失敗でない閉じに、失敗の元が付いた: " + lbl);
                return;
            }

            if (e.FailureOrigin == null)
            {
                port.Violate("S32 失敗で閉じた個体に、失敗の元が無い: " + lbl);
                return;
            }

            int a = e.FailureOrigin.Id;
            if (x.Id == port.FailingId && (a != x.Id || e.Stage != port.FailingStage))
            {
                port.Violate("S32 失敗の元が、失敗を返した個体と段でない: " + lbl);
            }

            while (a >= 0 && a != x.Id) a = port.Instances[a].ParentId;
            if (a < 0) port.Violate("S32 失敗の元が、自分でも子孫でもない: " + lbl);
        }

        /// <summary>S34: 閉鎖では、scope を残した個体の知らせが、ほかのどの効果よりも先に全部届く。</summary>
        internal static void CheckScopesLeftFirst(FakeKernelPort port, KernelEffectKind kind)
        {
            foreach (PortInstance x in port.Instances)
            {
                if (!x.IsEnded && !x.ScopeLeft && (x.ExitRequired & (1 << KernelStageTable.Scope)) != 0)
                {
                    port.Violate("S34 閉鎖で、残った scope の知らせより先に効果が届いた: " + kind + "（" + port.Label(x) + "）");
                }
            }
        }

        // ── 見限り（S24〜S27） ─────────────────────────────────────────

        /// <summary>
        /// 見限りが及ぶはずの個体か。port が受けた効果（閉じ・閉鎖の根・枠・印・終わり）と親子だけから求める。
        /// </summary>
        private static bool AbandonmentDue(FakeKernelPort port, PortInstance y)
        {
            if (!y.IsClosed || y.IsEnded) return false;
            foreach (int c in y.Children)
            {
                if (IsAbandoned(port.Instances[c])) return true;
            }

            if (!y.SlotHeld || y.ClosureRootId == y.Id) return false;
            foreach (PortInstance x in port.Instances)
            {
                if (x != y && IsAbandoned(x) && x.ClosureRootId == y.ClosureRootId && x.Id != y.ClosureRootId) return true;
            }

            return false;
        }

        private static bool IsAbandoned(PortInstance x) => x.Abandoned && !x.IsEnded;

        internal static void OnAbandoned(FakeKernelPort port, PortInstance x)
        {
            string lbl = port.Label(x);
            if (x.IsEnded) port.Violate("S26 終わった個体に見限りの印が付いた: " + lbl);
            if (x.Abandoned) port.Violate("S26 見限りの印が二度付いた: " + lbl);
            if (!x.IsClosed) port.Violate("S24 閉じていない個体に見限りの印が付いた: " + lbl);
            if (!x.AbandonCalled && !AbandonmentDue(port, x)) port.Violate("S26 根拠の無い見限りの印が付いた: " + lbl);
        }

        internal static void OnAbandonedRemovalSettled(FakeKernelPort port, PortInstance x, KernelRemovalOutcome o)
        {
            string lbl = port.Label(x);
            if (!IsAbandoned(x)) port.Violate("S11 見限られていないか終わった個体の Remove が、見限りで決着した: " + lbl);
            if (o.End != KernelEndReason.None) port.Violate("S15 見限りの Remove の結果に終わりの理由が載っている: " + lbl);
            bool known = x.QuarantineReceived;
            foreach (PortInstance y in Descendants(port, x)) known |= y.QuarantineReceived;
            if (o.SubtreeReleaseFailed != known) port.Violate("S15 見限りの Remove の解放の失敗が、部分木で確定した物と合わない: " + lbl);
        }

        internal static void CheckJoin(FakeKernelPort port, ExpectedJoin expected, KernelRequest request, int before)
        {
            int t = request.InstanceId;
            if (expected.Reject)
            {
                port.Violate("受理の規則: 拒否するはずの要求を受理した（" + port.Label(t) + "）");
                return;
            }

            if (expected.Join >= 0)
            {
                if (t != expected.Join)
                {
                    port.Violate("S20 要求が、解決した親の下の個体に合流しなかった: " + port.Label(t) + "（期待 " + port.Label(expected.Join) + "）");
                }

                return;
            }

            if (t < before)
            {
                port.Violate("S20 要求が、新しく作るはずの所で既存の個体に合流した: " + port.Label(t));
                return;
            }

            int a = port.Instances[t].ParentId;
            for (int k = 0; k < expected.MissingAncestors; k++)
            {
                if (a < before)
                {
                    port.Violate("S20 要求の祖先が、作るはずの所で既存の個体だった: " + port.Label(t));
                    return;
                }

                a = port.Instances[a].ParentId;
            }

            if (a != expected.Parent)
            {
                port.Violate("S20 要求の個体が、解決した親と違う親の下に在る: " + port.Label(t) + "（期待の親 " + port.Label(expected.Parent) + "）");
            }
        }

        internal static bool Quiet(PortInstance y)
            => y.IsEnded || ((y.ExitRequired & (1 << KernelStageTable.Logic)) == 0 && !KernelStageTable.IsUserLogicalHook(y.Running));

        internal static bool Released(PortInstance y)
            => y.IsEnded || y.ReleaseFailed || (y.IsClosed && !y.PhysicalHeld && !KernelStageTable.IsPhysicalTransfer(y.Running));

        private static IEnumerable<PortInstance> Descendants(FakeKernelPort port, PortInstance x)
        {
            var stack = new Stack<int>(x.Children);
            while (stack.Count > 0)
            {
                PortInstance y = port.Instances[stack.Pop()];
                yield return y;
                foreach (int c in y.Children) stack.Push(c);
            }
        }

        private static bool IsEntry(KernelStage s)
            => s == KernelStage.ScopeCreate || s == KernelStage.PreLoad || s == KernelStage.PhysicalLoad || s == KernelStage.Logic || s == KernelStage.ViewIn
               || s == KernelStage.Stabled;

        private static int ExitBit(KernelStage s)
        {
            switch (s)
            {
                case KernelStage.ViewOut: return KernelStageTable.View;
                case KernelStage.LogicExit: return KernelStageTable.Logic;
                case KernelStage.PhysicalUnload: return KernelStageTable.Physical;
                case KernelStage.PreLoadExit: return KernelStageTable.PreLoad;
                case KernelStage.ScopeRelease: return KernelStageTable.Scope;
                default: return -1;
            }
        }

        internal static void OnStageStart(FakeKernelPort port, PortInstance x, KernelStage stage)
        {
            string lbl = port.Label(x);
            if (x.IsEnded) port.Violate("終わった個体の段を始めた: " + lbl + " " + stage);
            if (stage == KernelStage.Stabled)
            {
                if (x.StabledStarted) port.Violate("OnStabled を二度始めた: " + lbl);
            }
            else if (x.Running != KernelStage.None)
            {
                port.Violate("R4 始めた段の完了の前に次の段を始めた: " + lbl + " " + x.Running + " → " + stage);
            }

            if (IsEntry(stage))
            {
                if (x.IsClosed) port.Violate("S5 閉じた個体が前進した（" + stage + "）: " + lbl);
                if (stage == KernelStage.PhysicalLoad && !OwnedSubtreePreLoaded(port, x))
                {
                    port.Violate("S19 定義の持ち物の子孫の PreLoad が済む前に実体のロードを始めた: " + lbl);
                }

                return;
            }

            int bit = ExitBit(stage);
            if (!x.IsClosed) port.Violate("閉じていない個体が片付けを始めた: " + lbl + " " + stage);
            if (bit >= 0 && (x.ExitRequired & (1 << bit)) == 0)
            {
                port.Violate("S4 入っていない段の出口を走らせた（" + stage + "）: " + lbl);
            }

            bool isRoot = x.ClosureRootId == x.Id;
            if ((stage == KernelStage.ViewOut || stage == KernelStage.LogicExit) && !x.Retired)
            {
                foreach (PortInstance y in Descendants(port, x))
                {
                    if (!Quiet(y)) port.Violate("S1 子孫が静かでないのに退場を始めた: " + lbl + "（子孫 " + port.Label(y) + "）");
                    if (isRoot && !y.IsEnded) port.Violate("S14 閉鎖の根が、子孫の終わりの前に退場を始めた: " + lbl + "（子孫 " + port.Label(y) + "）");
                }
            }

            if (stage == KernelStage.PhysicalUnload)
            {
                if (!x.WroteUnloadPrecondition)
                {
                    port.Violate("S23 PreUnloading か LoadCanceled を書く前に実体の unload を始めた: " + lbl);
                }

                if (isRoot)
                {
                    foreach (int c in x.Children)
                    {
                        if (!port.Instances[c].IsEnded) port.Violate("S2 閉鎖の根が、子の終わりの前に実体の unload を始めた: " + lbl);
                    }
                }
                else
                {
                    foreach (PortInstance y in port.Instances)
                    {
                        if (y.ClosureRootId == x.ClosureRootId && y.Id != x.ClosureRootId && !Quiet(y))
                        {
                            port.Violate("S6 同じ撤去の仲間が退場する前に実体の unload を始めた: " + lbl + "（仲間 " + port.Label(y) + "）");
                        }
                    }
                }
            }

            if (stage == KernelStage.PreLoadExit)
            {
                foreach (int child in x.Children)
                {
                    if (!port.Instances[child].IsEnded)
                    {
                        port.Violate("S35 子が全部終わる前に後始末を始めた: " + lbl + "（子 " + port.Label(child) + "）");
                    }
                }
            }

            if (stage == KernelStage.PreLoadExit && !isRoot)
            {
                foreach (PortInstance y in port.Instances)
                {
                    if (y.ClosureRootId == x.ClosureRootId && y.Id != x.ClosureRootId && !Released(y))
                    {
                        port.Violate("S16 同じ撤去の仲間の実体が外れる前に後始末を始めた: " + lbl + "（仲間 " + port.Label(y) + "）");
                    }
                }
            }
        }

        private static bool OwnedSubtreePreLoaded(FakeKernelPort port, PortInstance x)
        {
            foreach (int c in port.Defs.OwnedChildren(x.Name))
            {
                bool done = false;
                foreach (int id in x.Children)
                {
                    PortInstance y = port.Instances[id];
                    if (y.Name == c && (y.IsClosed || y.IsEnded || (y.PreLoadDone && OwnedSubtreePreLoaded(port, y))))
                    {
                        done = true;
                        break;
                    }
                }

                if (!done) return false;
            }

            return true;
        }

        internal static void OnSlotTaken(FakeKernelPort port, PortInstance x)
        {
            string lbl = port.Label(x);
            if (x.IsClosed) port.Violate("S5 閉じた個体が前進した（枠）: " + lbl);
            if (port.Quarantined[x.Name]) port.Violate("S9 隔離した名前の枠を取った: " + lbl);
            foreach (PortInstance y in port.Instances)
            {
                if (y.Name != x.Name || y == x) continue;
                if (y.SlotHeld && !y.IsEnded) port.Violate("S3 同じ名前の枠を 2 つの個体が持った: " + lbl + " と " + port.Label(y));
                if (!y.IsEnded && IsAheadInLine(port, y, x))
                {
                    port.Violate("S3 枠を列の順に渡していない: " + lbl + "（前の個体 " + port.Label(y) + "）");
                }
            }
        }

        /// <summary>
        /// 同じ名前の y が x より列の前か（§2.3）。根の側から祖先を比べ、最初に違う所の 2 つを作った順で並べる。
        /// 中核の列を読まず、port が記録した親子と作った順（個体の番号）から決める。
        /// </summary>
        private static bool IsAheadInLine(FakeKernelPort port, PortInstance y, PortInstance x)
        {
            int a = y.Id;
            int b = x.Id;
            while (port.Instances[a].ParentId != port.Instances[b].ParentId)
            {
                a = port.Instances[a].ParentId;
                b = port.Instances[b].ParentId;
            }

            return a < b;
        }

        internal static bool HasDemand(FakeKernelPort port, PortInstance x)
        {
            if (x.PendingRequests.Count > 0 || x.HoldsReadyRequest) return true;
            foreach (int c in x.Children)
            {
                PortInstance y = port.Instances[c];
                if (!y.IsEnded && !y.IsClosed && HasDemand(port, y)) return true;
            }

            return false;
        }

        internal static void OnReady(FakeKernelPort port, PortInstance x)
        {
            string lbl = port.Label(x);
            if (x.IsClosed || x.IsEnded) port.Violate("S5 閉じた個体が Ready に達した: " + lbl);
            if (!x.Added) port.Violate("S8 Active でない個体が Ready に達した: " + lbl);
            foreach (int c in port.Defs.RequiredChildren(x.Name))
            {
                bool ok = false;
                foreach (int id in x.Children)
                {
                    PortInstance y = port.Instances[id];
                    if (y.Name == c && y.Ready && !y.IsClosed) ok = true;
                }

                if (!ok) port.Violate("S8 必須の子が Ready でないのに Ready に達した: " + lbl);
            }

            if (!port.Defs.IsOwnedByDefinition(x.Name) && !HasDemand(port, x))
            {
                port.Violate("S13 需要の無い要求の持ち物が Ready に達した: " + lbl);
            }
        }

        internal static void OnEnded(FakeKernelPort port, PortInstance x, KernelEndReason reason)
        {
            string lbl = port.Label(x);
            if (x.IsEnded) port.Violate("個体が二度終わった: " + lbl);
            if ((x.ExitRequired & (1 << KernelStageTable.Scope)) != 0 != x.ScopeLeft)
            {
                port.Violate("S31 scope を残した終わりと、残した知らせが合わない: " + lbl);
            }

            foreach (PortInstance y in Descendants(port, x))
            {
                if (!y.IsEnded && reason != KernelEndReason.Disposed)
                {
                    port.Violate("S2 個体が、終わっていない子孫を残して終わった: " + lbl + "（子孫 " + port.Label(y) + "）");
                }
            }

            if (reason == KernelEndReason.Disposed) return;

            // 見限った歩の中で終わる個体は、歩の後の検査（CheckState の S25・S26）に掛からないので、終わる直前に見る。
            if (x.AbandonCalled && !x.Abandoned && !x.AbandonDeclinedInCallback) port.Violate("S26 見限った個体が、印の付かないまま終わった: " + lbl);
            if (x.Abandoned && (x.PendingRequests.Count > 0 || x.PendingRemovals.Count > 0))
            {
                port.Violate("S25 見限られた個体が、未決着の待ち手を残して終わった: " + lbl);
            }

            if (reason == KernelEndReason.ReleaseFailed)
            {
                if (!x.ReleaseFailed) port.Violate("解放の失敗を観測していない個体が ReleaseFailed で終わった: " + lbl);
                return;
            }

            if (x.ExitRequired != 0)
            {
                port.Violate("S21 出口の要る段を残して終わった（bit " + x.ExitRequired + "）: " + lbl);
            }

            if (x.Running != KernelStage.None) port.Violate("R4 始めた段の完了を待たずに終わった: " + lbl + " " + x.Running);
            if (reason == KernelEndReason.Failed && x.Closed != KernelCloseReason.Failed
                || reason == KernelEndReason.Removed && x.Closed != KernelCloseReason.Removed)
            {
                port.Violate("終わりの理由が閉じた理由と合わない: " + lbl);
            }
        }

        internal static void OnRequestSettled(FakeKernelPort port, PortInstance x, KernelRequest request)
        {
            string lbl = port.Label(x);
            if (x.AllRequests.Contains(request) && !x.PendingRequests.Contains(request))
            {
                port.Violate("S7 要求が二度決着した: " + lbl);
            }

            KernelRequestOutcome o = request.Outcome;
            if (o.Abandoned)
            {
                if (o.Kind != KernelRequestOutcomeKind.NotReady) port.Violate("S17 見限りの結果が NotReady でない: " + lbl);
                if (!IsAbandoned(x)) port.Violate("S17 見限られていないか終わった個体の要求が、見限りで決着した: " + lbl);
                if (o.Reason != x.Closed) port.Violate("S15 見限りの要求の結果が、個体が閉じた原因と合わない: " + lbl);
                if (o.ReleaseFailed != x.QuarantineReceived) port.Violate("S15 見限りの要求の解放の失敗が、確定した物と合わない: " + lbl);
                return;
            }

            switch (o.Kind)
            {
                case KernelRequestOutcomeKind.Ready:
                    if (!x.Ready) port.Violate("S7 Ready に達していない個体の要求を Ready で決着させた: " + lbl);
                    break;
                case KernelRequestOutcomeKind.NotReady:
                    if (!x.IsEnded) port.Violate("S17 Add の結果が、個体の終わりの前に決着した: " + lbl);
                    if (o.Reason != x.Closed) port.Violate("S15 要求の結果が、個体が閉じた原因と合わない: " + lbl + "（" + o.Reason + " / " + x.Closed + "）");
                    if (x.Ended == KernelEndReason.ReleaseFailed && !o.ReleaseFailed)
                    {
                        port.Violate("S15 解放の失敗で終わった個体の要求に、解放の失敗が載っていない: " + lbl);
                    }

                    if (x.Ended != KernelEndReason.ReleaseFailed && o.ReleaseFailed)
                    {
                        port.Violate("S15 解放に失敗していない個体の要求に、解放の失敗が載っている: " + lbl);
                    }

                    break;
                case KernelRequestOutcomeKind.Pending:
                    port.Violate("決着の効果が、決着していない要求を指している: " + lbl);
                    break;
            }
        }

        /// <summary>閉じた個体の子孫の条件: 閉鎖の根なら全部終わった、根でなければ全部静か（S1・S14 と同じ条件）。</summary>
        private static bool MayRetire(FakeKernelPort port, PortInstance x)
        {
            bool isRoot = x.ClosureRootId == x.Id;
            foreach (PortInstance y in Descendants(port, x))
            {
                if (isRoot ? !y.IsEnded : !Quiet(y)) return false;
            }

            return true;
        }

        /// <summary>
        /// S29: 中核の一覧は、終わっていない個体を作った順に並べた物と同じ。終わった個体が残る誤りと、外す時に並びを変える誤り
        /// （見る順は再入の時の規則）は、中核の写しでは見えない（終わった個体は検査の側が渡し、行は並べ直すため）。
        /// </summary>
        private static void CheckKernelHoldsOnlyAlive(FakeKernelPort port)
        {
            IReadOnlyList<KernelInstance> held = port.Kernel.Instances;
            int at = 0;
            foreach (PortInstance x in port.Instances)
            {
                if (x.IsEnded) continue;
                if (at >= held.Count || held[at] != x.Core)
                {
                    port.Violate("S29 中核の一覧に、終わっていない個体が作った順に並んでいない: " + port.Label(x));
                    return;
                }

                at++;
            }

            if (at != held.Count) port.Violate("S29 中核が、終わった個体を持っている: " + port.Label(held[at].Id));
        }

        /// <summary>
        /// S30: 個体が終わって決着した Remove の結果は、個体の object に残る結果と同じ（終わった後の Remove は後者を返すので、
        /// 何回呼んでも同じになる）。見限りで先に渡した結果は、終わった後の結果と違ってよい。
        /// </summary>
        private static void CheckRemovalResultsKept(FakeKernelPort port, PortInstance x)
        {
            if (!x.IsEnded) return;
            foreach (KernelRemoval r in x.AllRemovals)
            {
                if (!r.IsSettled || r.Outcome.Abandoned) continue;
                if (r.Outcome.End != x.Core.Ended || r.Outcome.SubtreeReleaseFailed != x.Core.SubtreeReleaseFailed)
                {
                    port.Violate("S30 終わった個体の Remove の結果が、決着の後に変わった: " + port.Label(x));
                }
            }
        }

        /// <summary>どの事象の後でも見る検査。</summary>
        internal static void CheckState(FakeKernelPort port)
        {
            CheckKernelHoldsOnlyAlive(port);
            int n = port.Defs.Count;
            var holders = new int[n];
            foreach (PortInstance x in port.Instances)
            {
                if (port.Disposed && !x.IsEnded) port.Violate("閉鎖の後に終わっていない個体が残った: " + port.Label(x));
                if (port.Disposed && (x.PendingRequests.Count > 0 || x.PendingRemovals.Count > 0))
                {
                    port.Violate("S7 閉鎖の後に未決着の待ち手が残った: " + port.Label(x));
                }

                CheckRemovalResultsKept(port, x);

                if (!x.IsEnded && x.Abandoned)
                {
                    if (!x.IsClosed) port.Violate("S24 見限られた個体が閉じていない: " + port.Label(x));
                    if (x.PendingRequests.Count > 0 || x.PendingRemovals.Count > 0)
                    {
                        port.Violate("S25 見限られた個体に未決着の待ち手が残っている: " + port.Label(x));
                    }
                }
                else if (!x.IsEnded && (x.AbandonCalled || AbandonmentDue(port, x)))
                {
                    port.Violate("S26 見限りの印が付くはずの個体に付いていない: " + port.Label(x));
                }

                if (!x.IsEnded && x.SlotHeld) holders[x.Name]++;
                if (!x.IsEnded && x.IsClosed)
                {
                    foreach (int c in x.Children)
                    {
                        PortInstance y = port.Instances[c];
                        if (!y.IsEnded && !y.IsClosed)
                        {
                            port.Violate("S5 閉じた個体の下に、閉じていない個体が居る: " + port.Label(y));
                        }
                    }
                }

                if (!x.IsEnded && x.IsClosed && x.Running == KernelStage.ViewIn && MayRetire(port, x))
                {
                    port.Violate("S28 退場してよい個体が、ViewIn の戻りを待っている: " + port.Label(x));
                }

                if (!x.IsEnded && x.Ready && x.PendingRequests.Count > 0)
                {
                    port.Violate("S7 Ready の個体に未決着の要求が残っている: " + port.Label(x));
                }

                if (x.IsEnded && (x.PendingRequests.Count > 0 || x.PendingRemovals.Count > 0))
                {
                    port.Violate("S7 終わった個体に未決着の要求・Remove が残っている: " + port.Label(x));
                }

                if (!port.Disposed && x.IsEnded && x.PhysicalHeld && !x.ReleaseFailed)
                {
                    port.Violate("S12 持ち主の居ない実体が残った: " + port.Label(x));
                }

                if (x.Closed == KernelCloseReason.Failed && x.ParentId >= 0 && port.Defs.FailureFailsUnreadyParent(x.Name))
                {
                    PortInstance p = port.Instances[x.ParentId];
                    if (!p.IsEnded && !p.Ready && p.Closed != KernelCloseReason.Failed)
                    {
                        port.Violate("S18 必須の子が失敗したのに、Ready の前の親が失敗で閉じていない: " + port.Label(x) + "（親 " + port.Label(p) + "）");
                    }
                }
            }

            for (int k = 0; k < n; k++)
            {
                if (holders[k] > 1) port.Violate("S3 同じ名前の枠を 2 つの個体が持っている: " + port.Defs.NameOf(k));
                if (port.PhysicalCount[k] > 1 || port.PhysicalCount[k] < 0)
                {
                    port.Violate("S12 同じ名前の実体が二重にロードされた（か二重に外された）: " + port.Defs.NameOf(k));
                }
            }
        }

        /// <summary>L1: 完了しうる段が 1 つも無い状態では、どの個体も終わったか閉じていない Ready で、待ち手が残らない。</summary>
        internal static void CheckQuiescent(FakeKernelPort port)
        {
            if (port.Disposed) return;
            AbandonMode mode = port.Spec.Abandon;
            if (mode == AbandonMode.Never || mode == AbandonMode.Hazard)
            {
                foreach (PendingStage ps in port.Pending)
                {
                    // 止まっている個体をまだ見限っていない状態は、呼び手の仕事が残っている（規則の外）。
                    PortInstance y = port.Instances[ps.InstanceId];
                    if (!y.IsEnded && !y.AbandonCalled && !port.IsCompletable(ps)) return;
                }

                foreach (PendingStage ps in port.Pending)
                {
                    if (port.AwaitsRemoval(ps))
                    {
                        port.Violate("L3 見限った後も hook の待ちが解けない: " + port.Label(ps.InstanceId) + " " + ps.Stage);
                    }
                }
            }

            foreach (PortInstance x in port.Instances)
            {
                if (x.IsEnded) continue;
                string lbl = port.Label(x);
                bool waitsForHung = mode == AbandonMode.Never && x.Abandoned; // 戻らない段を待って残ってよい
                if (!waitsForHung && !(x.Ready && !x.IsClosed && x.Running == KernelStage.None))
                {
                    port.Violate("L1 進めない状態で個体が止まった: " + lbl + "（closed=" + x.Closed + " running=" + x.Running + "）");
                }

                if (x.PendingRemovals.Count > 0) port.Violate("L1 Remove の待ちが残った: " + lbl);
                if (x.PendingRequests.Count > 0) port.Violate("L1 要求の待ちが残った: " + lbl);
            }
        }
    }
}
