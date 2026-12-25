#nullable enable

using System.Collections.Generic;
using System.Text;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// 中核の状態の決定的な写し。個体は（名前, その名前の中の世代）で指し、作った順に依らない。
    /// 反例の記録の表示と、個体を見る順を変えた 2 つの中核の比較に使う。探索の重複の判定には使わない。
    /// 中核は終わった個体を持たないので、終わった個体は呼び手（port・adapter）から受け取る。
    /// </summary>
    internal sealed class KernelSnapshot
    {
        internal readonly string Text;

        private KernelSnapshot(string text)
        {
            Text = text;
        }

        internal static KernelSnapshot Take(SceneKernel kernel, IEnumerable<KernelInstance> ended)
        {
            KernelDefinitions defs = kernel.Definitions;
            var rows = new List<string>();
            var all = new List<KernelInstance>(kernel.Instances);
            all.AddRange(ended);
            foreach (KernelInstance m in all)
            {
                var b = new StringBuilder();
                b.Append(Label(defs, m)).Append(" parent=").Append(Label(defs, m.Parent))
                    .Append(" owned=").Append(m.OwnedByDefinition ? 1 : 0)
                    .Append(" depth=").Append(m.Depth)
                    .Append(m.Descending ? " down" : " up")
                    .Append(" running=").Append(m.Running)
                    .Append(" cancel=").Append(m.CancelRequested ? 1 : 0)
                    .Append(" closed=").Append(m.Closed)
                    .Append(" root=").Append(Label(defs, m.ClosureRoot))
                    .Append(" stabled=").Append(m.Stabled)
                    .Append(" ready=").Append(m.Ready ? 1 : 0)
                    .Append(" ended=").Append(m.Ended)
                    .Append(" subtreeRF=").Append(m.SubtreeReleaseFailed ? 1 : 0)
                    .Append(" gate=").Append(m.PhysicalGatePassed ? 1 : 0)
                    .Append(" deferred=").Append(m.RemoveDeferred ? 1 : 0)
                    .Append(" RF=").Append(m.ReleaseFailed ? 1 : 0)
                    .Append(m.ViewInDetached ? " viewInDetached" : "")
                    .Append(m.Abandoned ? " abandoned" : "") // 印の無い写しは、記録済みの生成台本の hash と同じに保つ
                    .Append(" requests=").Append(m.PendingRequests.Count)
                    .Append(" holds=").Append(m.HoldsReadyRequest ? 1 : 0)
                    .Append(" removals=").Append(m.PendingRemovals.Count)
                    .Append(" state=").Append(m.EmittedState);
                rows.Add(b.ToString());
            }

            rows.Sort(System.StringComparer.Ordinal);
            var text = new StringBuilder();
            foreach (string row in rows)
            {
                text.Append(row).Append('\n');
            }

            KernelNameSlots slots = kernel.Slots;
            for (int n = 0; n < defs.Count; n++)
            {
                text.Append("slot ").Append(defs.NameOf(n)).Append('=').Append(slots.StateOf(n))
                    .Append(" holder=").Append(Label(defs, slots.HolderOf(n))).Append(" line=");
                foreach (KernelInstance x in slots.Generations(n))
                {
                    text.Append(Label(defs, x)).Append(',');
                }

                text.Append('\n');
            }

            text.Append("completions=").Append(kernel.PendingCompletionCount)
                .Append(" disposed=").Append(kernel.IsDisposed ? 1 : 0).Append('\n');
            return new KernelSnapshot(text.ToString());
        }

        internal static string Label(KernelDefinitions defs, KernelInstance? m)
            => m == null ? "-" : defs.NameOf(m.Name) + "#" + m.Generation;
    }
}
