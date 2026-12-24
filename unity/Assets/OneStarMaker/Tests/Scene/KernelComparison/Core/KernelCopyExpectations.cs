#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>写した K1a の期待の 1 項。at の歩の静まりの後（at が -1 なら最後の歩の後）に、写しが述語を満たす。</summary>
    internal sealed class CopyExpectation
    {
        internal readonly int At;
        internal readonly string Text;
        internal readonly Func<TraceView, bool> Check;

        internal CopyExpectation(int at, string text, Func<TraceView, bool> check)
        {
            At = at;
            Text = text;
            Check = check;
        }
    }

    /// <summary>
    /// 写しを、ある歩までの観測として読む道具（比べる語彙の述語）。K1a の期待の文の「閉じる」（閉じた理由）は観測の語彙に無いので、
    /// 「その個体が後でその理由で終わる」（写しの最後まで）と、「その歩で要求が決着していない」に写す。
    /// </summary>
    internal sealed class TraceView
    {
        private readonly ComparisonTrace _trace;
        internal readonly int Step;

        internal TraceView(ComparisonTrace trace, int step)
        {
            _trace = trace;
            Step = step;
        }

        private IEnumerable<string> Upto(TraceKind kind)
        {
            for (int i = 0; i <= Step && i < _trace.StepCount; i++)
            {
                foreach (string x in _trace.Cell(kind, i)) yield return x;
            }
        }

        private IEnumerable<string> All(TraceKind kind) => _trace.Flatten(kind);

        private IReadOnlyList<string> Now(TraceKind kind) => Step < _trace.StepCount ? _trace.Cell(kind, Step) : Array.Empty<string>();

        internal List<string> StagesOf(string label) => Upto(TraceKind.Stage).Where(x => x.StartsWith(label + ":", StringComparison.Ordinal))
            .Select(x => x.Substring(label.Length + 1)).ToList();

        internal bool Started(string label, string stage) => StagesOf(label).Contains(stage);

        internal int StartCount(string label, string stage) => StagesOf(label).Count(x => x == stage);

        internal bool NoStageStarted(string label) => StagesOf(label).Count == 0;

        internal string? LastStarted(string label) => StagesOf(label).LastOrDefault();

        internal bool AnyStarted(string stage) => Upto(TraceKind.Stage).Any(x => x.EndsWith(":" + stage, StringComparison.Ordinal));

        internal bool Pending(string label, string stage) => Now(TraceKind.Pending).Contains(label + "." + stage);

        /// <summary>その歩の静まりの時点で走っている段の全部（"A#0.PreLoad" の形、名前の順）。</summary>
        internal List<string> PendingAll() => Now(TraceKind.Pending).ToList();

        /// <summary>この歩までに記録した、その個体の取消の依頼の列。</summary>
        internal List<string> CancelsOf(string label) => Upto(TraceKind.Cancel).Where(x => x.StartsWith(label + ":", StringComparison.Ordinal))
            .Select(x => x.Substring(label.Length + 1)).ToList();

        internal List<string> States(string label) => Upto(TraceKind.Transition).Where(x => x.StartsWith(label + ":", StringComparison.Ordinal))
            .Select(x => x.Substring(label.Length + 1)).ToList();

        internal bool StatesContain(string label, string a, string b)
        {
            List<string> s = States(label);
            for (int i = 0; i + 1 < s.Count; i++)
            {
                if (s[i] == a && s[i + 1] == b) return true;
            }

            return false;
        }

        /// <summary>この歩までに記録した、その個体の lifecycle の項（scope・added・ready・end:理由）。</summary>
        internal List<string> Life(string label) => Upto(TraceKind.Lifecycle).Where(x => x.StartsWith(label + ":", StringComparison.Ordinal))
            .Select(x => x.Substring(label.Length + 1)).ToList();

        internal bool Ready(string label) => Life(label).Contains("ready");

        internal bool Ended(string label) => Life(label).Any(x => x.StartsWith("end:", StringComparison.Ordinal));

        internal bool EndedWith(string label, string reason) => Life(label).Contains("end:" + reason);

        /// <summary>写しの最後までに、その理由で終わる（「閉じる」の写し）。</summary>
        internal bool EventuallyEndsWith(string label, string reason) => All(TraceKind.Lifecycle).Contains(label + ":end:" + reason);

        /// <summary>その歩の静まりの時点の要求・Remove の結果（"r0 A#0=Pending" の形の項の右辺）。</summary>
        internal string? Outcome(string key)
        {
            string? item = Now(TraceKind.Outcome).FirstOrDefault(x => x.StartsWith(key + " ", StringComparison.Ordinal));
            return item?.Substring(item.IndexOf('=') + 1);
        }

        internal string? OutcomeTarget(string key)
        {
            string? item = Now(TraceKind.Outcome).FirstOrDefault(x => x.StartsWith(key + " ", StringComparison.Ordinal));
            return item == null ? null : item.Substring(key.Length + 1, item.IndexOf('=') - key.Length - 1);
        }

        internal int OutcomeCount => Now(TraceKind.Outcome).Count;

        internal bool Quarantined(string name) => Now(TraceKind.Quarantine).Contains(name);

        internal bool Stopped => Now(TraceKind.Script).Contains("Stopped");

        /// <summary>この歩までに記録が在る個体の名前の全部。</summary>
        internal List<string> Labels()
        {
            var set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (TraceKind k in new[] { TraceKind.Stage, TraceKind.Transition, TraceKind.Lifecycle })
            {
                foreach (string x in Upto(k)) set.Add(x.Substring(0, x.IndexOf(':')));
            }

            return set.ToList();
        }

        internal bool AllEnded => Labels().All(Ended);

        /// <summary>その個体の最初の段の開始の歩（無ければ -1）。</summary>
        internal int FirstStageStep(string label)
        {
            for (int i = 0; i <= Step && i < _trace.StepCount; i++)
            {
                if (_trace.Cell(TraceKind.Stage, i).Any(x => x.StartsWith(label + ":", StringComparison.Ordinal))) return i;
            }

            return -1;
        }

        internal int EndStep(string label)
        {
            for (int i = 0; i <= Step && i < _trace.StepCount; i++)
            {
                if (_trace.Cell(TraceKind.Lifecycle, i).Any(x => x.StartsWith(label + ":end:", StringComparison.Ordinal))) return i;
            }

            return -1;
        }
    }

    /// <summary>
    /// 写した K1a の契約の例 21 件と await の地図 15 件の期待（HANDOFF §5 の (a)）。期待は K1a §5 の表の期待の文の全部の項を、
    /// 比べる語彙の述語に写した物で、.NET の k1a-copy:&lt;id&gt; が既定の中核の adapter の写しに当てる（AC-2 の (3)）。
    /// 歩の番号は ComparisonCases.K1aCopies の歩の列の番号（0 から）。
    /// </summary>
    internal static class KernelCopyExpectations
    {
        private static CopyExpectation E(int at, string text, Func<TraceView, bool> check) => new CopyExpectation(at, text, check);

        private const int End = -1;

        internal static Dictionary<string, CopyExpectation[]> All() => new Dictionary<string, CopyExpectation[]>
        {
            ["preload_cancel_runs_cleanup"] = new[]
            {
                E(2, "次に始まる段は PreLoad の出口（OnAfterUnLoaded）", v => v.LastStarted("A#0") == "PreLoadExit" && v.Pending("A#0", "PreLoadExit")),
                E(End, "A は取り下げで終わり、枠は空く（隔離されず、走っている段が無い）", v => v.EndedWith("A#0", "Withdrawn") && !v.Quarantined("A")
                    && !v.Pending("A#0", "PreLoadExit")),
            },
            ["preload_failure_runs_cleanup"] = new[]
            {
                E(1, "次は PreLoad の出口", v => v.LastStarted("A#0") == "PreLoadExit" && v.Pending("A#0", "PreLoadExit")),
                E(1, "要求はまだ決着していない", v => v.Outcome("r0") == "Pending"),
                E(End, "A は失敗で終わり、要求は失敗（解放の例外なし）で決着する", v => v.EndedWith("A#0", "Failed") && v.Outcome("r0") == "NotReady(Failed)"),
            },
            ["load_failure_then_release_failure"] = new[]
            {
                E(3, "A は「失敗」で閉じ、要求はまだ決着していない", v => v.EventuallyEndsWith("A#0", "ReleaseFailed")
                    && v.Outcome("r0") == "Pending"),
                E(4, "A は ReleaseFailed で終わり、要求は「失敗」と解放の例外の両方で決着する", v => v.EndedWith("A#0", "ReleaseFailed")
                    && v.Outcome("r0") == "NotReady(Failed)+RF"),
                E(4, "名前 A は隔離になる", v => v.Quarantined("A")),
                E(5, "次の Add(A) は拒否され、個体は増えない", v => v.Outcome("r1") == "Rejected" && v.Labels().SequenceEqual(new[] { "A#0" })),
            },
            ["required_child_failure_fails_parent"] = new[]
            {
                E(2, "P も C も「失敗」で閉じる（P は取り下げではない）", v => v.EventuallyEndsWith("P#0", "Failed") && v.EventuallyEndsWith("C#0", "Failed")
                    && v.Outcome("r0") == "Pending"),
                E(End, "両方とも失敗で終わり、C を求めた要求は失敗で決着する", v => v.EndedWith("P#0", "Failed") && v.EndedWith("C#0", "Failed")
                    && v.Outcome("r0") == "NotReady(Failed)"),
            },
            ["rejoin_binds_under_new_parent"] = new[]
            {
                E(3, "最後の要求は L の 2 世代目を指し（M の 2 世代目が在る）、L の 1 世代目は残る", v => v.OutcomeTarget("r2") == "L#1"
                    && v.OutcomeTarget("r0") == "L#0" && v.OutcomeTarget("r1") == "M#1"),
                E(3, "各世代の要求は 1 件ずつで、どれも未決着", v => v.Outcome("r0") == "Pending" && v.Outcome("r2") == "Pending"),
                E(End, "M の 1 世代目は外されて終わり、その下の L の 1 世代目の要求は「親が閉じた」で決着する", v => v.EndedWith("M#0", "Removed")
                    && v.EndedWith("L#0", "ParentClosed") && v.Outcome("r0") == "NotReady(ParentClosed)"),
                E(End, "M・L の 2 世代目は、古い世代が終わった後で枠を取り、Ready に達する", v => v.Ready("R#0") && v.Ready("M#1") && v.Ready("L#1")
                    && v.FirstStageStep("M#1") >= v.EndStep("M#0") && v.FirstStageStep("L#1") >= v.EndStep("L#0")),
            },
            ["tree_preload_before_physical_load"] = new[]
            {
                E(3, "P は実体のロードを始めていない（L の PreLoad は走っている）", v => !v.Started("P#0", "PhysicalLoad") && v.Pending("L#0", "PreLoad")),
                E(4, "P も失敗で閉じ、実体のロードは 1 つも始まっていない", v => v.EventuallyEndsWith("P#0", "Failed") && !v.AnyStarted("PhysicalLoad")),
                E(End, "全部が終わり、実体は 1 つもロードされない", v => v.AllEnded && !v.AnyStarted("PhysicalLoad")),
            },
            ["third_request_keeps_demand"] = new[]
            {
                E(4, "A は閉じず、未決着の要求は 1 件", v => !v.Started("A#0", "PreLoadExit") && v.Outcome("r0") == "Withdrawn"
                    && v.Outcome("r1") == "Withdrawn" && v.Outcome("r2") == "Pending"),
                E(End, "残った要求は Ready で決着する", v => v.Ready("A#0") && v.Outcome("r2") == "Ready"),
            },
            ["child_end_restarts_parent"] = new[]
            {
                E(End, "外からの入力なしで全部の個体が終わる", v => v.AllEnded),
            },
            ["quarantined_required_child"] = new[]
            {
                E(10, "P の 2 世代目は「失敗」で閉じる", v => v.EventuallyEndsWith("P#1", "Failed")),
                E(10, "A・B の 2 世代目はどの段も始めていない", v => v.NoStageStarted("A#1") && v.NoStageStarted("B#1")),
                E(End, "全部が終わる", v => v.AllEnded),
            },
            ["ancestor_with_own_demand_survives"] = new[]
            {
                E(6, "P は Ready で閉じていない", v => v.Ready("P#0") && !v.Started("P#0", "LogicExit") && !v.Ended("P#0")),
                E(End, "D は失敗で終わり、D の要求は失敗で決着する", v => v.EndedWith("D#0", "Failed") && v.Outcome("r0") == "NotReady(Failed)"),
            },
            ["ondemand_child_starts_at_parent_active"] = new[]
            {
                E(1, "Δ7: D はどの段も始めていない", v => v.NoStageStarted("D#0")),
                E(3, "Δ6: P の OnStabled は始まって戻っておらず、D の PreLoad は始まっている", v => v.Pending("P#0", "Stabled") && v.Started("D#0", "PreLoad")),
            },
            ["addchild_starts_at_parent_active"] = new[]
            {
                E(2, "受理され、D の個体が在り、どの段も始めていない", v => v.OutcomeTarget("r1") == "D#0" && v.Outcome("r1") == "Pending"
                    && v.NoStageStarted("D#0")),
                E(4, "Δ6: P の OnStabled が戻る前に D の PreLoad が始まる", v => v.Pending("P#0", "Stabled") && v.Started("D#0", "PreLoad")),
            },
            ["initialize_self_remove_skips_loaded"] = new[]
            {
                E(3, "OnLoaded は始まらず、OnPreUnLoaded は走る", v => !v.Pending("A#0", "Logic") && v.Started("A#0", "LogicExit")),
                E(3, "A の SceneState は WaitLoadChildScene から LoadCanceled を書く", v => v.StatesContain("A#0", "WaitLoadChildScene", "LoadCanceled")),
                E(End, "実体の unload と PreLoad の出口を通り、AfterUnloading を書いて、A は「外された」で終わる", v => v.Started("A#0", "PhysicalUnload")
                    && v.Started("A#0", "PreLoadExit") && v.States("A#0").Contains("AfterUnloading") && v.EndedWith("A#0", "Removed")
                    && v.Started("A#0", "LogicExit") && !v.States("A#0").Contains("PreUnloading") && !v.States("A#0").Contains("PreUnloaded")),
                E(End, "Remove の結果は外された、Add の結果は NotReady（外された）", v => v.Outcome("x0") == "End(Removed)"
                    && v.Outcome("r0") == "NotReady(Removed)"),
            },
            ["added_effect_sync_remove"] = new[]
            {
                E(4, "OnStabled は始まらない", v => !v.Started("A#0", "Stabled")),
                E(4, "A は PreUnloading から片付けへ回る", v => v.StatesContain("A#0", "Stable", "PreUnloading")),
                E(End, "A は「外された」で終わり、Add の結果は NotReady（外された）、Remove の結果は外された", v => v.EndedWith("A#0", "Removed")
                    && !v.Started("A#0", "Stabled") && v.Outcome("r0") == "NotReady(Removed)" && v.Outcome("x0") == "End(Removed)"),
            },
            ["release_failed_waits_children"] = new[]
            {
                E(15, "M と L の実体の unload が始まる", v => v.Pending("M#0", "PhysicalUnload") && v.Pending("L#0", "PhysicalUnload")),
                E(17, "M は終わっていない", v => !v.Ended("M#0")),
                E(18, "L が終わった後で、M は ReleaseFailed で終わり、名前 M は隔離になる", v => v.Ended("L#0") && v.EndedWith("M#0", "ReleaseFailed")
                    && v.Quarantined("M") && v.EndStep("M#0") >= v.EndStep("L#0")),
                E(End, "R も終わり、R の Remove は部分木の解放の失敗で決着する", v => v.Ended("R#0") && (v.Outcome("x0") ?? "").EndsWith("+SRF")),
            },
            ["dispose_in_state_notice_starts_nothing"] = new[]
            {
                E(1, "port が始めた段は 0", v => v.Labels().All(v.NoStageStarted)),
                E(1, "Add は受理されていて、その要求は「閉鎖」で決着する", v => v.OutcomeTarget("r0") == "A#0" && v.Outcome("r0") == "Disposed"),
            },
            ["deferred_removes_close_from_top"] = new[]
            {
                E(14, "どちらもまだ閉じていない", v => !v.Started("L#0", "LogicExit") && !v.Started("N#0", "LogicExit")
                    && v.Outcome("x0") == "Pending" && v.Outcome("x1") == "Pending"),
                E(18, "N は「外された」、K と L は「親が閉じた」で閉じる", v => v.EventuallyEndsWith("N#0", "Removed")
                    && v.EventuallyEndsWith("K#0", "ParentClosed") && v.EventuallyEndsWith("L#0", "ParentClosed")),
                E(19, "L の退場を完了しても、L の実体の unload は始まらない", v => !v.Started("L#0", "PhysicalUnload")),
                E(20, "K の退場を完了すると始まる", v => v.Pending("L#0", "PhysicalUnload")),
                E(End, "N・K・L は終わり、P は残る", v => v.Ended("N#0") && v.Ended("K#0") && v.Ended("L#0") && v.Ready("P#0") && !v.Ended("P#0")
                    && !v.Started("P#0", "LogicExit")),
                E(End, "L と N の Remove は 1 回ずつ決着する", v => v.OutcomeCount == 3 && v.Outcome("x0") != "Pending" && v.Outcome("x1") != "Pending"),
            },
            ["demand_lost_together_withdraws_all"] = new[]
            {
                E(5, "P・A・B の全部が「取り下げ」で閉じる", v => v.Labels().Count == 3 && v.EventuallyEndsWith("P#0", "Withdrawn")
                    && v.EventuallyEndsWith("A#0", "Withdrawn") && v.EventuallyEndsWith("B#0", "Withdrawn")),
                E(End, "全部が取り下げで終わる", v => v.EndedWith("P#0", "Withdrawn") && v.EndedWith("A#0", "Withdrawn") && v.EndedWith("B#0", "Withdrawn")),
            },
            ["demand_lost_in_two_branches"] = new[]
            {
                E(16, "R と、M の 1・2 世代目は、どれも「取り下げ」で閉じている", v => v.EventuallyEndsWith("R#0", "Withdrawn")
                    && v.EventuallyEndsWith("M#0", "Withdrawn") && v.EventuallyEndsWith("M#1", "Withdrawn")),
                E(End, "全部が終わる", v => v.AllEnded),
            },
            ["remove_in_ready_notice_waits_for_ancestor"] = new[]
            {
                E(18, "N は「外された」、K と L は「親が閉じた」で閉じる", v => v.EventuallyEndsWith("N#0", "Removed")
                    && v.EventuallyEndsWith("K#0", "ParentClosed") && v.EventuallyEndsWith("L#0", "ParentClosed")),
                E(End, "P は残る", v => v.Ready("P#0") && !v.Ended("P#0") && !v.Started("P#0", "LogicExit")),
                E(End, "L と N の Remove は 1 回ずつ決着する", v => v.OutcomeCount == 3 && v.Outcome("x0") != "Pending" && v.Outcome("x1") != "Pending"),
            },
            ["reentry_follows_creation_order"] = new[]
            {
                E(4, "D の PreLoad が始まった回数は、前から見る中核で 0 回", v => v.StartCount("D#0", "PreLoad") == 0),
                E(4, "P は「失敗」、D は「親が閉じた」で閉じる", v => v.EventuallyEndsWith("P#0", "Failed") && v.EventuallyEndsWith("D#0", "ParentClosed")),
                E(End, "全部が終わる", v => v.AllEnded),
            },

            // await の地図（K1a §5）。「止まる」= 最後の歩の静まりで止まった（script の Stopped）。「止まらない」= 止まらず、待ちを出した
            // hook が戻った（hook の段が処理待ちに残らず、出した Remove が決着した）。
            ["stabled_awaits_parent_removal"] = NotStuck("D#0", "Stabled"),
            ["stabled_awaits_self_removal"] = NotStuck("D#0", "Stabled"),
            ["required_stabled_awaits_root_removal"] = NotStuck("C#0", "Stabled"),
            ["nested_required_awaits_root_removal"] = NotStuck("M#0", "Stabled"),
            ["incremental_stabled_awaits_parent_removal"] = NotStuck("I#0", "Stabled"),
            ["ondemand_under_required_awaits_parent_removal"] = NotStuck("D#0", "Stabled"),
            ["stabled_awaits_sibling_removal"] = NotStuck("X#0", "Stabled"),
            ["required_stabled_awaits_own_removal"] = Stuck(),
            ["nested_required_awaits_direct_parent_removal"] = Stuck(),
            ["loaded_awaits_self_removal"] = Stuck(),
            ["loaded_awaits_parent_removal"] = Stuck(),
            ["preloaded_awaits_self_removal"] = Stuck(),
            ["preunload_awaits_parent_removal"] = Stuck(),
            ["afterunload_awaits_self_removal"] = Stuck(),
            ["preunload_awaits_sibling_removal"] = Stuck(),
        };

        private static CopyExpectation[] Stuck() => new[]
        {
            E(End, "止まる（hook が待ちを出し、進めない）", v => v.Stopped && v.Outcome("x0") == "Pending"),
        };

        private static CopyExpectation[] NotStuck(string hook, string stage) => new[]
        {
            E(End, "止まらない（hook が待ちを出し、その Remove が決着して hook が戻った）", v => !v.Stopped && v.Started(hook, stage)
                && !v.Pending(hook, stage) && v.Outcome("x0") != null && v.Outcome("x0") != "Pending"),
        };

        /// <summary>写しに期待を当てる。合えば null、合わなければ最初に外れた項。</summary>
        internal static string? Check(ComparisonScript script, ComparisonTrace trace, CopyExpectation[] expectations)
        {
            foreach (CopyExpectation e in expectations)
            {
                int at = e.At < 0 ? script.Steps.Length - 1 : e.At;
                if (trace.Reached <= at) return "歩 " + at + " に届かない（" + e.Text + "）";
                if (!e.Check(new TraceView(trace, at))) return "期待と違う（歩 " + at + "）: " + e.Text;
            }

            return null;
        }
    }
}
