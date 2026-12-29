#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>Add / AddChild の解決の結果。作る物は SceneKernel が作る（ここは規則だけ）。</summary>
    internal readonly struct KernelAddPlan
    {
        internal readonly KernelRejectReason Rejection;
        /// <summary>拒否の理由になった名前（無ければ -1）。</summary>
        internal readonly int RejectedBy;
        /// <summary>合流する個体。null なら新しく作る。</summary>
        internal readonly KernelInstance? Join;
        /// <summary>作る個体の、既に在る一番深い祖先（null なら根から作る）。</summary>
        internal readonly KernelInstance? Parent;
        /// <summary>Parent の下に作る祖先の名前（上から）。</summary>
        internal readonly int[] MissingAncestors;

        internal KernelAddPlan(KernelInstance? join, KernelInstance? parent, int[] missingAncestors)
        {
            Rejection = KernelRejectReason.None;
            RejectedBy = -1;
            Join = join;
            Parent = parent;
            MissingAncestors = missingAncestors;
        }

        private KernelAddPlan(KernelRejectReason rejection, int rejectedBy)
        {
            Rejection = rejection;
            RejectedBy = rejectedBy;
            Join = null;
            Parent = null;
            MissingAncestors = System.Array.Empty<int>();
        }

        internal bool Rejected => Rejection != KernelRejectReason.None;

        internal static KernelAddPlan Reject(KernelRejectReason reason, int by) => new KernelAddPlan(reason, by);
    }

    /// <summary>
    /// 要求の意味: 受理・拒否・合流の解決、需要の数え、待ち手の決着の値。状態は KernelInstance に在る。
    /// 祖先も合流の相手も、親の個体を照合して上から探す（名前だけで探すと、外れる親の子に結んでしまう）。
    /// </summary>
    internal static class KernelRequests
    {
        /// <summary>
        /// 名前だけの Add（explicitParent == null）か、親の個体を指す AddChild を解決する。
        /// 拒否: 名前か祖先の名前が隔離か、終わっていない見限られた個体を持つ、祖先が閉じている（か Remove を遅らせている）、定義が無い。
        /// 合流: 親の個体の下の、その名前の最新の個体が閉じておらず Remove を遅らせていない。
        ///
        /// 拒否の理由が重なる時の順: 指した親の解放の失敗、指した親の終わり、近い祖先から順に（解放の失敗、離脱）、対象の名前。
        /// 名前だけの Add では、対象の名前を祖先より先に見る。
        /// </summary>
        internal static KernelAddPlan Resolve(KernelDefinitions definitions, List<KernelInstance> instances,
            KernelNameSlots slots, int name, KernelInstance? explicitParent)
        {
            if (name < 0 || name >= definitions.Count)
            {
                return KernelAddPlan.Reject(KernelRejectReason.NotDefined, -1);
            }

            // 祖先の名前（近い方から）と、その名前の今の個体。個体は、解決した親の下の最新の物を、根の側から辿る。途切れた所から下は居ない。
            var chain = new List<int>();
            for (int k = definitions.ParentOf(name); k >= 0; k = definitions.ParentOf(k))
            {
                KernelScanProbe.Look(1);
                chain.Add(k);
            }

            var path = new KernelInstance?[chain.Count];
            if (explicitParent == null)
            {
                KernelInstance? above = null;
                for (int i = chain.Count - 1; i >= 0; i--)
                {
                    KernelScanProbe.Look(1);
                    above = LatestOpenUnder(instances, chain[i], above);
                    path[i] = above;
                    if (above == null)
                    {
                        break;
                    }
                }
            }

            KernelRejectReason blocked;
            int by;
            if (explicitParent != null)
            {
                blocked = ParentRejection(definitions, name, explicitParent, out by);
                if (blocked == KernelRejectReason.None)
                {
                    blocked = NameRejection(slots, name, out by);
                }
            }
            else
            {
                blocked = NameRejection(slots, name, out by);
            }

            for (int i = 0; i < chain.Count && blocked == KernelRejectReason.None; i++)
            {
                KernelScanProbe.Look(1);
                blocked = NameRejection(slots, chain[i], out by);
                KernelInstance? x = path[i];
                if (blocked == KernelRejectReason.None && x != null && IsLeaving(x))
                {
                    blocked = KernelRejectReason.ParentLeaving;
                    by = chain[i];
                }
            }

            if (blocked != KernelRejectReason.None)
            {
                return KernelAddPlan.Reject(blocked, by);
            }

            KernelInstance? parent = explicitParent;
            if (explicitParent == null && chain.Count > 0)
            {
                int existing = 0; // 既に在る一番近い祖先の位置
                while (existing < chain.Count && path[existing] == null)
                {
                    existing++;
                }

                parent = existing < chain.Count ? path[existing] : null;
                if (existing > 0)
                {
                    var missing = new int[existing];
                    for (int i = 0; i < existing; i++)
                    {
                        KernelScanProbe.Look(1);
                        missing[i] = chain[existing - 1 - i];
                    }

                    return new KernelAddPlan(null, parent, missing);
                }
            }

            KernelInstance? target = LatestOpenUnder(instances, name, parent);
            return new KernelAddPlan(target != null && !IsLeaving(target) ? target : null, parent, System.Array.Empty<int>());
        }

        /// <summary>指した親の側の拒否の理由。親を近い方から根まで見る。</summary>
        private static KernelRejectReason ParentRejection(KernelDefinitions definitions, int name, KernelInstance parent, out int by)
        {
            by = parent.Name;
            if (definitions.ParentOf(name) != parent.Name)
            {
                return KernelRejectReason.NotChildOfParent;
            }

            if (HasFailedToRelease(parent))
            {
                return KernelRejectReason.ReleaseFailed;
            }

            if (parent.IsEnded)
            {
                return KernelRejectReason.ParentEnded;
            }

            for (KernelInstance? a = parent; a != null; a = a.Parent)
            {
                KernelScanProbe.Look(1);
                by = a.Name;
                if (HasFailedToRelease(a))
                {
                    return KernelRejectReason.ReleaseFailed;
                }

                if (a.IsEnded || IsLeaving(a))
                {
                    return KernelRejectReason.ParentLeaving;
                }
            }

            by = -1;
            return KernelRejectReason.None;
        }

        /// <summary>名前の枠の側の拒否の理由（隔離か、見限られた個体が居る）。</summary>
        private static KernelRejectReason NameRejection(KernelNameSlots slots, int name, out int by)
        {
            by = name;
            if (slots.IsQuarantined(name))
            {
                return KernelRejectReason.ReleaseFailed;
            }

            if (slots.IsUnavailable(name))
            {
                return KernelRejectReason.Abandoned;
            }

            by = -1;
            return KernelRejectReason.None;
        }

        private static bool HasFailedToRelease(KernelInstance x) => x.ReleaseFailed || x.Ended == KernelEndReason.ReleaseFailed;

        /// <summary>親の個体の下の、その名前の最新の終わっていない個体。</summary>
        internal static KernelInstance? LatestOpenUnder(List<KernelInstance> instances, int name, KernelInstance? parent)
        {
            for (int i = instances.Count - 1; i >= 0; i--)
            {
                KernelScanProbe.Look(1);
                KernelInstance x = instances[i];
                if (x.Name == name && x.Parent == parent && !x.IsEnded)
                {
                    return x;
                }
            }

            return null;
        }

        /// <summary>閉じたか、Remove を遅らせている（外れる途中）。</summary>
        internal static bool IsLeaving(KernelInstance x) => x.IsClosed || x.RemoveDeferred;

        /// <summary>
        /// 需要: 未決着か保持中の直接の要求の数 + 需要の在る閉じていない子が居るか。要求は 1 件ずつ数える。
        /// </summary>
        internal static bool HasDemand(KernelInstance m)
        {
            if (m.PendingRequests.Count > 0 || m.HoldsReadyRequest)
            {
                return true;
            }

            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (!x.IsEnded && !x.IsClosed && HasDemand(x))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Ready の前の要求の持ち物で、需要が 0 になった（取り下げで閉じる）。</summary>
        internal static bool NeedsWithdrawClose(KernelInstance m)
            => !m.OwnedByDefinition && !m.Ready && !m.IsClosed && !m.IsEnded && !HasDemand(m);

        internal static KernelRequestOutcome ReadyOutcome()
            => new KernelRequestOutcome(KernelRequestOutcomeKind.Ready, KernelCloseReason.None, false);

        internal static KernelRequestOutcome WithdrawnOutcome()
            => new KernelRequestOutcome(KernelRequestOutcomeKind.Withdrawn, KernelCloseReason.None, false);

        /// <summary>個体の終わりで渡す結果。理由は閉じた時に決まり、解放の失敗はここで足す。</summary>
        internal static KernelRequestOutcome EndOutcome(KernelInstance m, KernelEndReason end)
        {
            if (end == KernelEndReason.Disposed)
            {
                return new KernelRequestOutcome(KernelRequestOutcomeKind.Disposed, m.Closed, false);
            }

            return new KernelRequestOutcome(KernelRequestOutcomeKind.NotReady, m.Closed, end == KernelEndReason.ReleaseFailed);
        }

        internal static KernelRemovalOutcome RemovalOutcome(KernelInstance m)
            => new KernelRemovalOutcome(m.Ended, m.SubtreeReleaseFailed);

        /// <summary>見限りで渡す要求の結果。解放の失敗は、自分について既に確定した物だけを載せる。</summary>
        internal static KernelRequestOutcome AbandonedRequestOutcome(KernelInstance m)
            => new KernelRequestOutcome(KernelRequestOutcomeKind.NotReady, m.Closed, m.ReleaseFailed, abandoned: true);

        /// <summary>見限りで渡す Remove の結果。終わりは未定で、解放の失敗は部分木で既に確定した物を載せる。</summary>
        internal static KernelRemovalOutcome AbandonedRemovalOutcome(KernelInstance m)
            => new KernelRemovalOutcome(KernelEndReason.None, HasKnownReleaseFailure(m), abandoned: true);

        /// <summary>
        /// 自分か子孫に、解放の失敗が確定した個体が居るか。SubtreeReleaseFailed は個体の終わりで上へ伝わるので、失敗は
        /// 確定したがまだ終わっていない個体を拾うために、部分木を辿る。
        /// </summary>
        private static bool HasKnownReleaseFailure(KernelInstance m)
        {
            if (m.ReleaseFailed || m.SubtreeReleaseFailed)
            {
                return true;
            }

            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (HasKnownReleaseFailure(x))
                {
                    return true;
                }
            }

            return false;
        }

        internal static KernelEndReason EndReasonOf(KernelCloseReason reason)
        {
            switch (reason)
            {
                case KernelCloseReason.Removed: return KernelEndReason.Removed;
                case KernelCloseReason.ParentClosed: return KernelEndReason.ParentClosed;
                case KernelCloseReason.Withdrawn: return KernelEndReason.Withdrawn;
                default: return KernelEndReason.Failed;
            }
        }
    }
}
