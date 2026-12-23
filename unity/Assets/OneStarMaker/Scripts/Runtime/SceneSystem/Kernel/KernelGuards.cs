#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// 段へ入ってよいか・出てよいかを、自分・親・子・同じ閉鎖の仲間・枠だけを読んで答える（撤去の順は今の
    /// root_last: 閉鎖の根でない子孫は「全員の退場 → 全員の unload → 全員の後始末」、閉鎖の根は子孫が全部
    /// 終わってから 1 人で片付ける）。状態を書かない。
    /// </summary>
    internal static class KernelGuards
    {
        // ── 入る時 ─────────────────────────────────────────────────────

        /// <summary>
        /// 名前の枠: 待ちの列の先頭に居て、枠が空いていて、親が要る深さに居る（要求の子は親が Active、定義の持ち物の
        /// 子は、親が PreLoad を終え、かつ定義の持ち物の子が全部作られている）。最後の条件が無いと、名前だけの Add で
        /// 先に居た子の PreLoad が、残りの子の失敗で親が閉じる前に始まるかどうかが、見る順で決まる。
        /// </summary>
        internal static bool CanTakeSlot(KernelInstance m, KernelDefinitions definitions, KernelNameSlots slots)
        {
            KernelInstance? p = m.Parent;
            if (p != null)
            {
                if (p.IsEnded)
                {
                    return false;
                }

                if (definitions.StartsAtParentActive(m.Name))
                {
                    // 受理の時の事実（Δ6・Δ7 を外した変種だけが書く）で、親の要る深さが決まる。既定は親の Active。
                    if (m.WaitsForParentReady)
                    {
                        if (!p.Ready)
                        {
                            return false;
                        }
                    }
                    else if (m.AncestorJoin != KernelAncestorJoin.None)
                    {
                        if (p.Depth < KernelStageTable.Physical || !OwnedChildrenCreated(p, definitions))
                        {
                            return false;
                        }
                    }
                    else if (p.Depth != KernelStageTable.Active || p.Stabled == KernelStabled.NotPublished)
                    {
                        return false;
                    }
                }
                else if (p.Depth < KernelStageTable.Physical || !OwnedChildrenCreated(p, definitions))
                {
                    return false;
                }
            }

            return slots.IsFirstInLine(m) && slots.IsFree(m.Name);
        }

        /// <summary>定義の持ち物の子が全部作られている（終わった個体も、作られた物として数える）。</summary>
        internal static bool OwnedChildrenCreated(KernelInstance m, KernelDefinitions definitions)
        {
            foreach (int child in definitions.OwnedChildren(m.Name))
            {
                KernelScanProbe.Look(1);
                if (!HasChildNamed(m, child))
                {
                    return false;
                }
            }

            return true;
        }

        internal static bool HasChildNamed(KernelInstance m, int name)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (x.Name == name)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 実体: 定義の持ち物の子孫（孫以下を含む）の全部が PreLoad を終えたか閉じた。親の実体が在る。
        /// </summary>
        internal static bool CanStartPhysicalLoad(KernelInstance m, KernelDefinitions definitions)
        {
            if (!OwnedSubtreePreLoaded(m, definitions))
            {
                return false;
            }

            // 同じ Add が作った祖先の要求の子（Δ7 の (i) を外した変種だけが書く事実）は、定義の持ち物の子と同じに待つ。
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (x.AncestorJoin == KernelAncestorJoin.CreatedWithAncestor && !x.IsClosed && !x.IsEnded
                    && !(x.Depth >= KernelStageTable.Physical && OwnedSubtreePreLoaded(x, definitions)))
                {
                    return false;
                }
            }

            KernelInstance? p = m.Parent;
            return p == null || (!p.IsEnded && p.Depth >= KernelStageTable.RequiredChildren);
        }

        internal static bool OwnedSubtreePreLoaded(KernelInstance m, KernelDefinitions definitions)
        {
            foreach (int child in definitions.OwnedChildren(m.Name))
            {
                KernelScanProbe.Look(1);
                bool done = false;
                foreach (KernelInstance x in m.Children)
                {
                    KernelScanProbe.Look(1);
                    if (x.Name != child)
                    {
                        continue;
                    }

                    if (x.IsClosed || x.IsEnded
                        || (x.Depth >= KernelStageTable.Physical && OwnedSubtreePreLoaded(x, definitions)))
                    {
                        done = true;
                        break;
                    }
                }

                if (!done)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>必須の子: 必須の子が全部 Ready で、閉じていない。</summary>
        internal static bool RequiredChildrenReady(KernelInstance m, KernelDefinitions definitions)
        {
            foreach (int child in definitions.RequiredChildren(m.Name))
            {
                KernelScanProbe.Look(1);
                bool ready = false;
                foreach (KernelInstance x in m.Children)
                {
                    KernelScanProbe.Look(1);
                    if (x.Name == child && x.Ready && !x.IsClosed)
                    {
                        ready = true;
                        break;
                    }
                }

                if (!ready)
                {
                    return false;
                }
            }

            return true;
        }

        // ── 出る時 ─────────────────────────────────────────────────────

        internal static bool IsClosureRoot(KernelInstance m) => m.ClosureRoot == m;

        /// <summary>
        /// 退場（表示・論理の出口）: 閉鎖の根は子が全部終わった。根でない個体は子孫が全部「静か」。
        /// </summary>
        internal static bool CanRetire(KernelInstance m)
        {
            if (IsClosureRoot(m))
            {
                return AllChildrenEnded(m);
            }

            return SubtreeQuiet(m);
        }

        /// <summary>
        /// 実体の側（必須の子の出口から下）へ進んでよいか。閉鎖の根は子が全部終わってから。根でない個体は、
        /// 最初の 1 回だけ、同じ閉鎖の仲間（根を除く）が全部退場した事を見る。仲間は閉鎖の根が同じ個体だけで、
        /// 根の部分木の全部ではない。先に自分で閉じていた枝は別の閉鎖の仲間なので、その退場を待たない。
        /// </summary>
        internal static bool MayLeaveUpperStages(KernelInstance m, List<KernelInstance> instances)
        {
            if (IsClosureRoot(m))
            {
                return AllChildrenEnded(m);
            }

            if (m.PhysicalGatePassed)
            {
                return true;
            }

            KernelInstance? root = m.ClosureRoot;
            if (root == null)
            {
                return true;
            }

            foreach (KernelInstance x in instances)
            {
                KernelScanProbe.Look(1);
                if (x.ClosureRoot == root && x != root && !IsQuiet(x))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 後始末（OnAfterUnLoaded 以降）: 根でない個体は、同じ閉鎖の仲間（根を除く）の実体が全部外れた。
        /// </summary>
        internal static bool MatesReleased(KernelInstance m, List<KernelInstance> instances)
        {
            if (IsClosureRoot(m))
            {
                return true;
            }

            foreach (KernelInstance x in instances)
            {
                KernelScanProbe.Look(1);
                if (x.ClosureRoot == m.ClosureRoot && x != m.ClosureRoot && !IsReleased(x))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 見限りが y に及ぶか: 閉じていて終わっていない y が、終わっていない見限られた個体を、子に持つか、（枠を持つ根でない
        /// 個体なら）同じ閉鎖の仲間（根を除く）に持つ。待ちの必要十分ではなく広めの条件で、待ちの条件の写しをもう 1 つ持たない
        /// ためである（広めに付いても片付けは変わらず、個体が終われば名前は戻る）。閉鎖の根を除くのは、子が根を待たないため。
        /// </summary>
        internal static bool AbandonmentReaches(KernelInstance y, List<KernelInstance> instances)
        {
            if (!y.IsClosed || y.IsEnded)
            {
                return false;
            }

            foreach (KernelInstance x in y.Children)
            {
                KernelScanProbe.Look(1);
                if (x.Abandoned)
                {
                    return true;
                }
            }

            if (y.Depth == KernelStageTable.Slot || IsClosureRoot(y))
            {
                return false;
            }

            foreach (KernelInstance x in instances)
            {
                KernelScanProbe.Look(1);
                if (x.Abandoned && x != y && x.ClosureRoot == y.ClosureRoot && x != y.ClosureRoot)
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool AllChildrenEnded(KernelInstance m)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (!x.IsEnded)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>子孫が全部「静か」: 論理の段を出たか入っておらず、利用者の論理の hook が走っていない。</summary>
        internal static bool SubtreeQuiet(KernelInstance m)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (!IsQuiet(x) || !SubtreeQuiet(x))
                {
                    return false;
                }
            }

            return true;
        }

        internal static bool IsQuiet(KernelInstance x)
            => x.IsEnded || (x.Depth <= KernelStageTable.Logic && !KernelStageTable.IsUserLogicalHook(x.Running));

        /// <summary>
        /// 実体が外れた: 終わった、または解放の失敗が確定した、または閉じていて実体を持たず実体の出し入れが
        /// 進行中でない。解放の失敗を数えないと、子の終わりを待つ解放に失敗した親と、その親の解放を待つ子で循環する。
        /// </summary>
        internal static bool IsReleased(KernelInstance x)
            => x.IsEnded || x.ReleaseFailed
               || (x.IsClosed && x.Depth <= KernelStageTable.Physical && !KernelStageTable.IsPhysicalTransfer(x.Running));

        // ── 遅らせた Remove ────────────────────────────────────────────

        /// <summary>
        /// 必須の子への Remove を、受理して覚えるだけにするか: 必須の鎖の上に Ready の前の親が居るか、祖先にまだ効いて
        /// いない遅らせた Remove が在る。後の条件は、上の物だけを効かせ、下の個体を祖先の閉鎖の仲間として外すために
        /// 要る（下の個体を自分の根で閉じると、兄弟の退場を待たずに実体を unload する）。
        /// </summary>
        internal static bool RemoveMustWait(KernelInstance m, KernelDefinitions definitions)
            => (m.RemoveUntilReady && !m.Ready) || RemoveWaitsForParent(m, definitions);

        /// <summary>
        /// <see cref="RemoveMustWait"/> のうち、必須の子として親（または祖先の遅らせた Remove）を待つ側。
        /// 自分の Ready を待つ側（RemoveUntilReady）と分けるのは、K1b の行の記号 Δ1.c をこちらでだけ記録するため。
        /// </summary>
        internal static bool RemoveWaitsForParent(KernelInstance m, KernelDefinitions definitions)
            => definitions.RemoveWaitsForParentReady(m.Name)
               && (RemoveStillDeferred(m, definitions) || AncestorHasDeferredRemove(m));

        /// <summary>
        /// 閉じる規則「遅らせた Remove が効く」の判定。遅らせた Remove（K1a。Δ1 を外した変種の保留を含む）は待つ物が無くなれば
        /// 「外された」で、Δ5 を外した変種の drain の遅らせた閉じは部分木のロード中の個体が全部 Active か終わりになれば
        /// 「親が閉じた」で効く。当たらなければ None。
        /// </summary>
        internal static KernelCloseReason DeferredClosing(KernelInstance m, KernelDefinitions definitions)
        {
            if (m.RemoveDeferred && !RemoveMustWait(m, definitions))
            {
                return KernelCloseReason.Removed;
            }

            if (m.DrainDeferred && m.DrainRoot != null && !DrainStillLoading(m.DrainRoot))
            {
                return KernelCloseReason.ParentClosed;
            }

            return KernelCloseReason.None;
        }

        /// <summary>必須だけで繋がる鎖の上に、Ready の前の（閉じていない）親が居る。</summary>
        internal static bool RemoveStillDeferred(KernelInstance m, KernelDefinitions definitions)
        {
            KernelInstance? p = m.Parent;
            if (p == null || !definitions.RemoveWaitsForParentReady(m.Name) || p.IsEnded || p.IsClosed)
            {
                return false;
            }

            return !p.Ready || RemoveStillDeferred(p, definitions);
        }

        // ── 契約の変更を外した変種（K1b）が読む、群・締切・Active ───────────────

        /// <summary>群の根: 親の無い個体か、必須（NecessaryAlways）の子でない個体。群は根とその必須の子孫。</summary>
        internal static KernelInstance GroupRoot(KernelInstance m, KernelDefinitions definitions)
        {
            KernelInstance g = m;
            while (g.Parent != null && definitions.KindOf(g.Name) == KernelChildKind.Required)
            {
                KernelScanProbe.Look(1);
                g = g.Parent;
            }

            return g;
        }

        /// <summary>群が締切を越えた: 群の根が実体のロードを始めた（PhysicalStarted は変種だけが書く）。</summary>
        internal static bool PastDeadline(KernelInstance m, KernelDefinitions definitions) => GroupRoot(m, definitions).PhysicalStarted;

        /// <summary>今の Director の Active（Initializing か Stable。論理の段の成功の後）。</summary>
        internal static bool IsActiveLikeDirector(KernelInstance m)
            => m.EmittedState == SceneState.Initializing || m.EmittedState == SceneState.Stable;

        /// <summary>drain の待ち（Δ5）: 閉じた部分木に、遅らせた閉じを持ち、まだ Active でも終わりでもない個体が居る。</summary>
        internal static bool DrainStillLoading(KernelInstance root)
        {
            foreach (KernelInstance x in root.Children)
            {
                KernelScanProbe.Look(1);
                if (x.DrainDeferred && !x.IsClosed && !x.IsEnded && !IsActiveLikeDirector(x))
                {
                    return true;
                }

                if (DrainStillLoading(x))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>祖先に、まだ効いていない遅らせた Remove が在る（上の物が先に効き、下の個体は親の閉じで閉じる）。</summary>
        internal static bool AncestorHasDeferredRemove(KernelInstance m)
        {
            for (KernelInstance? a = m.Parent; a != null; a = a.Parent)
            {
                KernelScanProbe.Look(1);
                if (a.RemoveDeferred && !a.IsClosed && !a.IsEnded)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
