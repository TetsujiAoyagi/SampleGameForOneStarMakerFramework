#nullable enable

using System.Linq;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>中核の adapter だけで決まる自己検査（HANDOFF §2.2 の AC-4）。Unity の test が K1B-SELF の行に出す。</summary>
    internal static class KernelSelfChecks
    {
        /// <summary>
        /// AC-4 の (8) drain の待つ相手: parent_remove_siblings_one_active の Remove(P) までを today の変種で流し、
        /// D の Stabled を返し（8 の次）、E の実体のロードを保持している間は D の LogicExit が始まらず、
        /// E を Active まで進めた（論理の段の成功）歩で D の LogicExit が始まる。根拠 SceneDirector.TreeClosure.cs:541-587。
        /// </summary>
        internal static string? DrainWaitsForSubtree()
        {
            ComparisonScript b = ComparisonCases.ById("parent_remove_siblings_one_active");
            ScriptStep[] steps = b.Steps.Take(9).Concat(new[]
            {
                ScriptStep.Complete("D#0", KernelStage.Stabled),
                ScriptStep.Complete("E#0", KernelStage.PhysicalLoad),
                ScriptStep.Complete("E#0", KernelStage.Logic),
            }).ToArray();
            var script = new ComparisonScript("self_drain_waits_for_subtree", b.Definitions, steps, steps.Length - 1, b.WithUi, "Δ5");
            ComparisonTrace t = KernelDriver.Run(script, Variants.Today());
            if (t.Truncated) return "出せない歩が在る\n" + t.Dump();
            for (int i = 8; i < steps.Length - 1; i++)
            {
                if (t.Cell(TraceKind.Stage, i).Contains("D#0:LogicExit"))
                {
                    return "E の実体のロードを保持している間に D の LogicExit が始まった（" + i + " 歩目）\n" + t.Dump();
                }
            }

            return t.Cell(TraceKind.Stage, steps.Length - 1).Contains("D#0:LogicExit")
                ? null
                : "E を Active まで進めた歩で D の LogicExit が始まらない\n" + t.Dump();
        }

        /// <summary>
        /// 行の記号 Δ1.c（必須の子への Remove を、親が Ready に達するか終わるまで遅らせる）は、必須の子が親を待った時だけ
        /// 記録する。根を締切の後に 2 回 Remove する（2 回目は自分の Ready を待つだけ）台本では記録せず、
        /// remove_required_child_before_parent_ready（必須の子 C を、親 P の Ready の前に Remove する）では記録する。
        /// </summary>
        internal static string? RowDelta1cOnlyForParentWait()
        {
            ScriptDefinition[] one = ScriptText.Defs("A");
            ScriptStep[] steps =
            {
                ScriptStep.Add("A"),
                ScriptStep.Complete("A#0", KernelStage.PreLoad, KernelStageResult.Succeeded),
                ScriptStep.Remove("A#0"),
                ScriptStep.Remove("A#0"),
            };
            var root = new ComparisonScript("self_root_double_remove", one, steps, steps.Length - 1, true, "Δ1");
            var rows = new RowRecorder();
            ComparisonTrace t = KernelDriver.Run(root, Variants.Today(null, rows));
            if (t.Truncated) return "根への 2 回の Remove の台本で出せない歩が在る\n" + t.Dump();
            if (rows.Rows.Contains("Δ1.c"))
            {
                return "必須の子の居ない、根への 2 回の Remove で Δ1.c が記録された（" + string.Join(" ", rows.Rows) + "）";
            }

            var childRows = new RowRecorder();
            ComparisonTrace c = KernelDriver.Run(ComparisonCases.ById("remove_required_child_before_parent_ready"),
                Variants.Today(null, childRows));
            if (c.Truncated) return "remove_required_child_before_parent_ready で出せない歩が在る\n" + c.Dump();
            return childRows.Rows.Contains("Δ1.c")
                ? null
                : "必須の子を親の Ready の前に Remove しても Δ1.c が記録されない（" + string.Join(" ", childRows.Rows) + "）";
        }
    }
}
