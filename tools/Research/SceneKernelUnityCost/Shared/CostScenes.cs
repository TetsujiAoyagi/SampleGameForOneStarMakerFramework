#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>
    /// 測る場面 1 つ。形・生存数・見た回数・線・標本の数は docs/handoff/SCENE_KERNEL_UNITY_COST.md の §2.3・§2.4 の値で、
    /// run の結果を見て変えない。
    /// </summary>
    internal sealed class CostScene
    {
        internal string Id = "";
        internal KernelDefinitions Definitions = null!;
        /// <summary>始めに Add する名前（作る順。親と、定義の持ち物の子は中核が作る）。</summary>
        internal string[] Population = Array.Empty<string>();
        /// <summary>最初の frame で Remove する個体の名前。</summary>
        internal string[] Removes = Array.Empty<string>();
        /// <summary>最初の frame で、Remove の後に Add する名前。</summary>
        internal string[] Adds = Array.Empty<string>();
        /// <summary>最初の frame で、Add の後に、最初に Add した個体を Remove する（往復）。</summary>
        internal bool RemoveFirstAdded;
        /// <summary>握った段が無くなった frame で、Add した個体を全部 Remove する。</summary>
        internal bool RemoveAddedLater;
        /// <summary>場面の途中で握る段（1 &lt;&lt; KernelStage の和）。</summary>
        internal int HoldMask;
        /// <summary>2 frame 目から終わらせる段。無い段は握ったままにする。</summary>
        internal int CompleteMask = CostScenes.AllStages;
        internal int AliveBefore;
        internal int AliveAfter;
        /// <summary>終わりに握ったままの段の数。</summary>
        internal int HeldAfter;
        /// <summary>終わりに、Remove の待ち手が全部決着しているか（しない場面では 1 つも決着していないか）。</summary>
        internal bool RemovalsSettle = true;
        /// <summary>終わりの、Add の要求の結果。</summary>
        internal KernelRequestOutcomeKind RequestsEnd = KernelRequestOutcomeKind.Ready;
        /// <summary>frame ごとの「個体を見た回数」の照合値。長さが frame の数。</summary>
        internal long[] Looks = Array.Empty<long>();
        internal int Samples;
        /// <summary>線（ms）。0 は記録だけの場面。</summary>
        internal double LineMs;

        internal int Frames => Looks.Length;
    }

    internal static class CostScenes
    {
        internal const int Warmup = 20;
        private const double NormalLineMs = 0.5;
        private const double BulkLineMs = 8.3;
        private const string Season = "Season_Spring";
        private const string NewCell = "Spring_Cell_5_5";
        private const string NewCell2 = "Spring_Cell_5_4";
        private const string ActiveCell = "Spring_Cell_7_3";
        internal const int AllStages = -1;
        private const int LimitCount = 256;

        private sealed class Table
        {
            internal readonly List<KernelDefinition> Rows = new List<KernelDefinition>();
            internal readonly string[] Cells;
            /// <summary>teleport の相手を取る順: 子の多いセル、残りを定義の逆順。</summary>
            internal readonly string[] Order;
            private readonly Dictionary<string, List<string>> _children = new Dictionary<string, List<string>>();

            internal Table(string[] lines)
            {
                foreach (string line in lines)
                {
                    if (line.Length == 0) continue;
                    string[] c = line.Split(',');
                    string? parent = c[1].Length == 0 ? null : c[1];
                    KernelChildKind kind = parent == null ? KernelChildKind.Root
                        : c[2] == "1" ? KernelChildKind.Required
                        : c[2] == "2" ? KernelChildKind.Incremental
                        : KernelChildKind.OnDemand;
                    Rows.Add(new KernelDefinition(c[0], parent, kind));
                    if (parent == null) continue;
                    if (!_children.TryGetValue(parent, out List<string>? list)) _children[parent] = list = new List<string>();
                    list.Add(c[0]);
                }

                Cells = ChildrenOf(Season).Where(n => n.StartsWith("Spring_Cell_", StringComparison.Ordinal)).ToArray();
                string[] rich = Cells.Where(c => ChildrenOf(c).Count > 1).ToArray();
                Order = rich.Concat(Cells.Reverse().Where(c => !rich.Contains(c))).Where(c => c != NewCell && c != NewCell2).ToArray();
                RichCount = rich.Length;
                if (Rows.Count != 457 || Cells.Length != 54 || string.Join(",", rich) != "Spring_Cell_4_2,Spring_Cell_5_2")
                {
                    throw new InvalidDataException("定義の表が、計画の形と違う");
                }
            }

            internal int RichCount { get; }

            internal List<string> ChildrenOf(string name)
                => _children.TryGetValue(name, out List<string>? list) ? list : new List<string>();
        }

        /// <summary>
        /// 始めに居る個体の Add の列。土台（InGameSession の Add で 4 個体）→ 季節と必須の子（3）→ 複数セルの Event →
        /// 対象でないセルとその子（定義の順に、total に届くまで）→ extra → 対象。
        /// </summary>
        private static string[] Populate(Table t, int total, string[] targets, bool leafTargets, string[] reserved, string? extra = null)
        {
            var list = new List<string> { "InGameSession", Season };
            int count = 4 + 3 + targets.Length + (leafTargets ? 0 : targets.Sum(x => t.ChildrenOf(x).Count));
            bool Push(string name)
            {
                if (count >= total) return false;
                list.Add(name);
                count++;
                return true;
            }

            Push("Spring_Event_MultiCellProof");
            foreach (string cell in t.Cells)
            {
                if (targets.Contains(cell) || reserved.Contains(cell)) continue;
                if (!Push(cell)) break;
                foreach (string child in t.ChildrenOf(cell)) Push(child);
            }

            if (extra != null) Push(extra);
            foreach (string target in targets)
            {
                list.Add(target);
                if (!leafTargets) list.AddRange(t.ChildrenOf(target));
            }

            return list.ToArray();
        }

        private static int Mask(params KernelStage[] stages) => stages.Aggregate(0, (m, s) => m | (1 << (int)s));

        /// <summary>全部の場面。definitionLines は defs.csv の行。</summary>
        internal static List<CostScene> All(string[] definitionLines)
        {
            var t = new Table(definitionLines);
            var rows = new List<KernelDefinition>(t.Rows)
            {
                // N4 の形（KernelCostChecks の root_with_required）。
                new KernelDefinition("P", null, KernelChildKind.Root),
                new KernelDefinition("N", "P", KernelChildKind.Required),
                new KernelDefinition("K", "N", KernelChildKind.Required),
            };
            var defs = new KernelDefinitions(rows);
            string[] none = Array.Empty<string>();
            string[] added = { NewCell, NewCell2 };
            string[] mixed = t.Order.Take(9).ToArray();
            string[] wide = t.Order.Take(13).ToArray();
            string[] leaves = t.Order.Skip(t.RichCount).Take(17).ToArray();
            int load = Mask(KernelStage.PhysicalLoad);
            string[] hundred = Populate(t, 100, none, false, added);
            string[] whole = Populate(t, int.MaxValue, none, false, none);

            var list = new List<CostScene>
            {
                new CostScene
                {
                    Id = "N1", Population = hundred, Adds = new[] { NewCell, t.ChildrenOf(NewCell).Single() }, RemoveFirstAdded = true,
                    AliveBefore = 100, AliveAfter = 100, Looks = new long[] { 9988 }, Samples = 200, LineMs = NormalLineMs,
                },
                new CostScene
                {
                    Id = "N2",
                    Population = Populate(t, 97, none, false, new[] { NewCell, NewCell2, ActiveCell }).Concat(new[] { ActiveCell }).ToArray(),
                    Adds = new[] { NewCell, NewCell2, t.ChildrenOf(ActiveCell).Single() }, RemoveAddedLater = true, HoldMask = AllStages,
                    AliveBefore = 98, AliveAfter = 98,
                    Looks = new long[] { 4199, 1239, 1848, 1245, 1857, 624, 2454, 1245, 1854, 1242, 1233, 2222 },
                    Samples = 200, LineMs = NormalLineMs,
                },
                Teleport("N3a", leaves, Populate(t, 100, leaves, true, added, "Result"), load, 85, 2, true, NormalLineMs, 39226),
                Teleport("N3b", mixed, Populate(t, 100, mixed, false, added), load, 80, 2, true, NormalLineMs, 44400),
                new CostScene
                {
                    Id = "N4", Population = hundred, Adds = new[] { "P" }, RemoveFirstAdded = true,
                    AliveBefore = 100, AliveAfter = 100, Looks = new long[] { 13633 }, Samples = 200, LineMs = NormalLineMs,
                },
                new CostScene
                {
                    Id = "B1", Population = whole, Removes = new[] { Season },
                    AliveBefore = 120, AliveAfter = 4, Looks = new long[] { 300240 }, Samples = 100, LineMs = BulkLineMs,
                },
                new CostScene
                {
                    Id = "B2", Population = whole, Removes = new[] { Season }, HoldMask = AllStages,
                    AliveBefore = 120, AliveAfter = 4,
                    Looks = new long[] { 52077, 31502, 43917, 41005, 93490, 89586, 63020, 47792, 32, 44, 31, 28, 48 },
                    Samples = 100, LineMs = BulkLineMs,
                },
                Teleport("R1", mixed, Populate(t, 100, mixed, false, added), load | Mask(KernelStage.PhysicalUnload), 89, 11, false, 0,
                    29767, 20206),
                Teleport("R2", wide, Populate(t, 100, wide, false, added), load, 72, 2, true, 0, 55882),
            };
            list.Single(s => s.Id == "R1").CompleteMask = Mask(KernelStage.PhysicalUnload);
            foreach (CostScene s in list) s.Definitions = defs;

            list.Add(Limit("L1", i => 0, false, 1421458));
            list.Add(Limit("L2", i => i % 2 == 1 ? 0 : i - 1, false, 1398471));
            list.Add(Limit("L3", i => i - 1, false, 1713685));
            list.Add(Limit("L4", i => 0, true, 1421458));
            list.Add(Limit("L5", i => i - 1, true, 1713685));
            return list;

            CostScene Teleport(string id, string[] targets, string[] population, int hold, int after, int held, bool settle, double line,
                params long[] looks)
                => new CostScene
                {
                    Id = id, Population = population, Removes = targets, Adds = added, HoldMask = hold,
                    AliveBefore = 100, AliveAfter = after, HeldAfter = held, RemovalsSettle = settle,
                    RequestsEnd = KernelRequestOutcomeKind.Pending, Looks = looks, Samples = 200, LineMs = line,
                };
        }

        /// <summary>上限の規模の撤去（KernelCostChecks の LimitShapes の fan・fan_env・chain・required_fan・required_chain）。</summary>
        private static CostScene Limit(string id, Func<int, int> parent, bool required, long looks)
        {
            var rows = new List<KernelDefinition>();
            for (int i = 0; i < LimitCount; i++)
            {
                rows.Add(i == 0
                    ? new KernelDefinition("N0", null, KernelChildKind.Root)
                    : new KernelDefinition("N" + i, "N" + parent(i), required ? KernelChildKind.Required : KernelChildKind.OnDemand));
            }

            return new CostScene
            {
                Id = id, Definitions = new KernelDefinitions(rows),
                Population = required ? new[] { "N0" } : rows.Select(r => r.Name).ToArray(), Removes = new[] { "N0" },
                AliveBefore = LimitCount, AliveAfter = 0, Looks = new[] { looks }, Samples = 20,
            };
        }
    }
}
