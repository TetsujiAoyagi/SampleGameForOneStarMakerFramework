#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>Add / AddChild の解決の結果。作る物は SceneKernel が作る（ここは規則だけ）。</summary>
    internal readonly struct KernelAddPlan
    {
        internal readonly bool Rejected;
        /// <summary>合流する個体。null なら新しく作る。</summary>
        internal readonly KernelInstance? Join;
        /// <summary>作る個体の、既に在る一番深い祖先（null なら根から作る）。</summary>
        internal readonly KernelInstance? Parent;
        /// <summary>Parent の下に作る祖先の名前（上から）。</summary>
        internal readonly int[] MissingAncestors;

        internal KernelAddPlan(bool rejected, KernelInstance? join, KernelInstance? parent, int[] missingAncestors)
        {
            Rejected = rejected;
            Join = join;
            Parent = parent;
            MissingAncestors = missingAncestors;
        }

        internal static readonly KernelAddPlan Reject = new KernelAddPlan(true, null, null, System.Array.Empty<int>());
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
        /// </summary>
        internal static KernelAddPlan Resolve(KernelDefinitions definitions, List<KernelInstance> instances,
            KernelNameSlots slots, int name, KernelInstance? explicitParent, KernelContractVariant variant = default)
        {
            if (name < 0 || name >= definitions.Count)
            {
                return KernelAddPlan.Reject;
            }

            var chain = new List<int>();
            for (int k = definitions.ParentOf(name); k >= 0; k = definitions.ParentOf(k))
            {
                KernelScanProbe.Look(1);
                chain.Insert(0, k);
            }

            if (slots.IsUnavailable(name))
            {
                return KernelAddPlan.Reject;
            }

            foreach (int k in chain)
            {
                KernelScanProbe.Look(1);
                if (slots.IsUnavailable(k))
                {
                    return KernelAddPlan.Reject;
                }
            }

            KernelInstance? parent;
            int firstMissing;
            if (explicitParent != null)
            {
                if (definitions.ParentOf(name) != explicitParent.Name || explicitParent.IsEnded
                    || IsLeaving(explicitParent))
                {
                    return KernelAddPlan.Reject;
                }

                for (KernelInstance? a = explicitParent.Parent; a != null; a = a.Parent)
                {
                    KernelScanProbe.Look(1);
                    if (a.IsEnded || IsLeaving(a))
                    {
                        return KernelAddPlan.Reject;
                    }
                }

                parent = explicitParent;
                firstMissing = chain.Count;
            }
            else
            {
                parent = null;
                firstMissing = chain.Count;
                for (int i = 0; i < chain.Count; i++)
                {
                    KernelScanProbe.Look(1);
                    KernelInstance? j = LatestOpenUnder(instances, chain[i], parent);
                    if (j == null)
                    {
                        firstMissing = i;
                        break;
                    }

                    if (IsLeaving(j))
                    {
                        RecordDeferredRefusal(j, variant);
                        return KernelAddPlan.Reject;
                    }

                    if (!Joinable(j, definitions, variant))
                    {
                        firstMissing = i;
                        break;
                    }

                    parent = j;
                }
            }

            if (firstMissing < chain.Count)
            {
                KernelScanProbe.Look(chain.Count - firstMissing);
                return new KernelAddPlan(false, null, parent, chain.GetRange(firstMissing, chain.Count - firstMissing).ToArray());
            }

            KernelInstance? target = LatestOpenUnder(instances, name, parent);
            if (target != null && IsLeaving(target))
            {
                RecordDeferredRefusal(target, variant);
            }

            if (target != null && !IsLeaving(target) && Joinable(target, definitions, variant))
            {
                return new KernelAddPlan(false, target, parent, System.Array.Empty<int>());
            }

            return new KernelAddPlan(false, null, parent, System.Array.Empty<int>());
        }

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

        /// <summary>
        /// 合流してよいか（契約の変更の変種だけが偽を返しうる）。Δ1 を外した変種では、締切を越えて Ready の前で需要が 0 の個体は
        /// 閉じずに残る。その個体への合流（同じ名前の求め直しと、子孫の名前だけの Add で祖先に足される物）は、Δ4 を外していれば
        /// 普通の合流として認め、Δ4 を入れていれば認めずに次の世代を作る。
        /// </summary>
        private static bool Joinable(KernelInstance j, KernelDefinitions definitions, KernelContractVariant variant)
        {
            if (!variant.WithoutDelta1 || j.IsClosed || j.Ready || j.OwnedByDefinition || HasDemand(j)
                || !KernelGuards.PastDeadline(j, definitions))
            {
                return true;
            }

            variant.Row("Δ4");
            return variant.WithoutDelta4;
        }

        /// <summary>遅らせた Remove を持つ個体への合流と、それを親にする受理を拒んだ（Δ1 を外した変種の行の記録）。</summary>
        private static void RecordDeferredRefusal(KernelInstance j, KernelContractVariant variant)
        {
            if (variant.WithoutDelta1 && j.RemoveDeferred && !j.IsClosed)
            {
                variant.Row("Δ1.a");
            }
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

        /// <summary>
        /// 変種の需要の見直し: Δ1 を外した変種では、締切を越えた群の Ready の前の個体は、需要が 0 でも閉じない
        /// （Ready を固定する歩で需要を数える。SceneKernel.ApplyCompletion）。
        /// </summary>
        internal static bool NeedsWithdrawClose(KernelInstance m, KernelDefinitions definitions, KernelContractVariant variant)
        {
            if (!NeedsWithdrawClose(m))
            {
                return false;
            }

            if (variant.WithoutDelta1 && KernelGuards.PastDeadline(m, definitions))
            {
                variant.Row("Δ1.d");
                return false;
            }

            return true;
        }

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
