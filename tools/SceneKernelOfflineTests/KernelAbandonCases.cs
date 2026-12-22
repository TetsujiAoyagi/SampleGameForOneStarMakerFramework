#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using static OneStarMaker.SceneKernelOfflineTests.KernelContractCases;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// 見限り（SceneKernel.Abandon）の検査の対象: 探索の id と予算、入力列を固定した契約の例、今の契約の組での例。
    /// 期待は中核の code からではなく、HANDOFF（K2a）§5 の表から書いた。
    /// </summary>
    internal static class KernelAbandonCases
    {
        // ── 探索の対象 ────────────────────────────────────────────────

        private static readonly string[] BothInCi =
        {
            "poison", "chain_fault", "mixed_inc_req", "rejoin", "addchild", "ondemand_exit_plain", "required_exit",
            "grid_line_req_req_r2", "grid_line_dem_req_r2", "grid_fan_req_dem_r2", "grid_fan_dem_dem_r2",
        };

        private static readonly string[] LateOnlyInCi = { "two_roots", "grid_line_req_inc_r2", "grid_line_inc_req_r2" };

        /// <summary>await の地図のうち、既定の中核では流れ、今の契約の組でだけ止まる形（Ready の前の Remove の保留による）。</summary>
        internal static readonly string[] StuckOnlyToday =
        {
            "stabled_awaits_self_removal", "required_stabled_awaits_root_removal", "nested_required_awaits_root_removal",
        };

        private static readonly HashSet<string> WideIds = new HashSet<string>(Wide().Select(x => x.Id));

        /// <summary>所要が長く、CI と引数なしの run に入れない検査。</summary>
        internal static bool IsWide(string id) => WideIds.Contains(id);

        internal static List<(string Id, ScenarioSpec Spec)> Explorations()
        {
            var list = new List<(string, ScenarioSpec)>();
            foreach (HazardCase h in KernelHazards.All())
            {
                list.Add(("abandon-hazard:" + h.Spec.Id, h.Spec.WithAbandon(AbandonMode.Hazard)));
            }

            foreach (string id in BothInCi.Concat(LateOnlyInCi)) list.Add(Late(Named(id)));
            foreach (string id in BothInCi) list.Add(Never(Named(id)));
            list.AddRange(Wide());
            return list;
        }

        private static List<(string Id, ScenarioSpec Spec)> Wide()
        {
            List<string> grid = KernelScenarios.All().Select(s => s.Id)
                .Where(id => id.StartsWith("grid_", StringComparison.Ordinal) && id.EndsWith("_r2", StringComparison.Ordinal)).ToList();
            var list = new List<(string, ScenarioSpec)>();
            foreach (string id in grid.Except(BothInCi).Except(LateOnlyInCi)) list.Add(Late(Named(id)));
            foreach (string id in new[] { "siblings", "mixed_req_inc" }) list.Add(Late(Named(id)));
            foreach (string id in grid.Except(BothInCi).Where(id => id != "grid_fan_inc_inc_r2")) list.Add(Never(Named(id)));
            foreach (string id in new[] { "two_roots", "mixed_req_inc" }) list.Add(Never(Named(id)));

            // 元の予算では状態の数の上限で終わらない形の、予算を下げた版。
            ScenarioSpec incremental = KernelScenarios.Make("incremental_small", Named("incremental").Definitions, (1, 2, 0, 1, 0, 0),
                "", null, null, "incremental の予算を下げた版");
            list.Add(Late(incremental));
            list.Add(Never(incremental));
            list.Add(Never(KernelScenarios.Make("siblings_small", Named("siblings").Definitions, (2, 1, 0, 1, 1, 0),
                "P=1 X=2 Y=1", "X Y", null, "siblings の予算を下げた版")));
            list.Add(Never(KernelScenarios.Make("grid_fan_inc_inc_small", Named("grid_fan_inc_inc_r2").Definitions, (1, 1, 0, 0, 2, 0),
                "", null, null, "grid_fan_inc_inc_r2 の予算を下げた版")));
            return list;
        }

        private static ScenarioSpec Named(string id) => KernelScenarios.All().Single(s => s.Id == id);

        private static (string, ScenarioSpec) Late(ScenarioSpec s) => ("abandon-late:" + s.Id, s.WithAbandon(AbandonMode.Late));

        private static (string, ScenarioSpec) Never(ScenarioSpec s) => ("abandon-never:" + s.Id, s.WithAbandon(AbandonMode.Never));

        // ── 契約の例の歩 ──────────────────────────────────────────────

        private const KernelStage ViewOut = KernelStage.ViewOut;
        private const KernelStage LogicExit = KernelStage.LogicExit;
        private const KernelStage Unload = KernelStage.PhysicalUnload;
        private const KernelStage PreLoadExit = KernelStage.PreLoadExit;
        private const KernelStage Release = KernelStage.ScopeRelease;
        private const KernelStageResult ReleaseFailed = KernelStageResult.ReleaseFailed;

        private static CaseStep Abandon(string label) => new CaseStep("Abandon(" + label + ")", r =>
        {
            if (!r.Has(label)) return "歩を出せない（個体が居ない）";
            int before = r.Port.EffectCount;
            string? violation = r.Guard(() => r.LastAbandonWritten = r.Port.DoAbandon(r.I(label).Id, false));
            r.LastAbandonEffects = r.Port.EffectCount - before;
            return violation;
        });

        private static readonly CaseStep DisposeKernel = new CaseStep("Dispose", r => r.Guard(() => r.Port.DoDispose(false)));

        /// <summary>1 つの段だけを残して、始まっている段を成功で完了させ続ける。</summary>
        private static CaseStep DrainExcept(string label, KernelStage stage) => new CaseStep("（" + label + ":" + stage + " 以外を流す）", r =>
        {
            for (int i = 0; i < 500; i++)
            {
                PendingStage? ps = r.Port.Pending.FirstOrDefault(p => !(p.InstanceId == r.I(label).Id && p.Stage == stage));
                if (ps == null) return null;
                string? v = r.Guard(() => r.Port.DoComplete(ps, KernelStageResult.Succeeded));
                if (v != null) return v;
            }

            return "始まっている段を流し切れない";
        });

        private static CaseStep[] ToReady(string label) => Concat(ToActive(label), Done(label, Stab));

        /// <summary>退場（表示と論理の出口）を成功で終える。</summary>
        private static CaseStep[] Retire(string label) => new[] { Done(label, ViewOut), Done(label, LogicExit) };

        private static CaseStep[] Clean(string label) => new[] { Done(label, PreLoadExit), Done(label, Release) };

        /// <summary>Ready の P と、その要求の子 X・Y。</summary>
        private static CaseStep[] ReadyFamily()
            => Concat(Add("X"), Add("Y"), ToReady("P#0"), ToReady("X#0"), ToReady("Y#0"),
                Expect("P・X・Y は Ready", r => r.I("P#0").Ready && r.I("X#0").Ready && r.I("Y#0").Ready));

        // ── 期待の短い形 ──────────────────────────────────────────────

        private static bool Marked(CaseRun r, string label) => r.I(label).Abandoned && !r.I(label).IsEnded;

        /// <summary>この個体への Remove の結果の列が、見限り（終わりは未定）で、解放の失敗が指定のとおり。</summary>
        private static bool AbandonedRemovals(CaseRun r, string label, params bool[] releaseFailed)
        {
            List<KernelRemovalOutcome> o = r.RemovalOutcomes(label);
            return r.I(label).PendingRemovals.Count == 0 && o.Count == releaseFailed.Length
                   && o.Zip(releaseFailed, (x, rf) => x.Abandoned && x.End == KernelEndReason.None && x.SubtreeReleaseFailed == rf).All(x => x);
        }

        private static bool NormalRemoval(KernelRemovalOutcome o, KernelEndReason end) => !o.Abandoned && o.End == end && !o.SubtreeReleaseFailed;

        private static bool AbandonedRequest(CaseRun r, string label, KernelCloseReason reason)
            => Is(r.Outcomes(label).Single(), KernelRequestOutcomeKind.NotReady, reason, abandoned: true);

        private static bool Ended(CaseRun r, string label, KernelEndReason reason) => r.I(label).Ended == reason;

        private static CaseStep AddRejected(string name) => Expect("Add(" + name + ") は拒否", r => !r.LastAddAccepted);

        private static CaseStep AddAccepted(string name) => Expect("Add(" + name + ") は受理", r => r.LastAddAccepted);

        private static readonly CaseStep NoOp = Expect("効果が 1 つも出ず、false が返る", r => !r.LastAbandonWritten && r.LastAbandonEffects == 0);

        private static readonly CaseStep Written = Expect("true が返る", r => r.LastAbandonWritten);

        // ── 契約の例 ─────────────────────────────────────────────────

        /// <summary>HANDOFF（K2a）§5 の契約の例 18 件。</summary>
        internal static List<ContractCase> Cases()
        {
            KernelDefinitions one = KernelScenarios.One;
            KernelDefinitions dem = KernelScenarios.Dem;
            KernelDefinitions family = Defs.Of("P", "X:P:dem", "Y:P:dem");
            return new List<ContractCase>
            {
                Case("hung_preload", one, "",
                    Add("A"), Remove("A#0"), Abandon("A#0"), Written,
                    Expect("Remove と要求は見限りで決着する", r => AbandonedRemovals(r, "A#0", false) && AbandonedRequest(r, "A#0", KernelCloseReason.Removed)),
                    Add("A"), AddRejected("A"),
                    Expect("片付けはまだ始まっていない", r => r.Running("A#0", Pre) && !r.Started("A#0", PreLoadExit)),
                    Done("A#0", Pre), Clean("A#0"),
                    Expect("PreLoad の出口と scope の解放が走り、「外された」で終わる", r => r.Started("A#0", PreLoadExit) && r.Started("A#0", Release)
                        && Ended(r, "A#0", KernelEndReason.Removed)),
                    Add("A"), AddAccepted("A"),
                    Remove("A#0"),
                    Expect("終わった 1 世代目への Remove は普通の結果を返す", r => r.RemovalOutcomes("A#0").Count == 2
                        && NormalRemoval(r.RemovalOutcomes("A#0")[1], KernelEndReason.Removed))),

                Case("pending_request", one, "",
                    Add("A"), Done("A#0", Pre), Done("A#0", Phys), Abandon("A#0"),
                    Expect("要求は NotReady・失敗・見限り", r => AbandonedRequest(r, "A#0", KernelCloseReason.Failed)),
                    Expect("論理の段は走ったまま", r => r.Running("A#0", Logic) && !r.I("A#0").IsEnded),
                    Drain,
                    Expect("段が戻れば失敗で終わる", r => Ended(r, "A#0", KernelEndReason.Failed))),

                Case("ancestor_waiter", dem, "",
                    Add("D"), ToReady("P#0"), ToReady("D#0"), Remove("D#0"), Done("D#0", ViewOut), Remove("P#0"), Abandon("D#0"),
                    Expect("D・P の順に印が付く", r => Marked(r, "D#0") && Marked(r, "P#0") && r.I("D#0").AbandonedAt < r.I("P#0").AbandonedAt),
                    Expect("D と P の Remove が見限りで決着する", r => AbandonedRemovals(r, "D#0", false) && AbandonedRemovals(r, "P#0", false)),
                    Done("D#0", LogicExit), Done("D#0", Unload), Done("D#0", PreLoadExit),
                    Expect("P の退場は、D が終わるまで始まらない", r => !r.I("D#0").IsEnded && !r.Started("P#0", ViewOut)),
                    Done("D#0", Release),
                    Expect("D が終わると始まる", r => Ended(r, "D#0", KernelEndReason.Removed) && r.Running("P#0", ViewOut)),
                    Drain,
                    Expect("P は「外された」で終わる", r => Ended(r, "P#0", KernelEndReason.Removed)),
                    Add("P"), AddAccepted("P")),

                Case("later_closed_ancestor", dem, "",
                    Add("D"), ToReady("P#0"), Done("D#0", Pre), Done("D#0", Phys), Abandon("D#0"),
                    Expect("P は Ready のまま", r => r.I("P#0").Ready && !r.I("P#0").IsClosed && !r.I("P#0").Abandoned && Marked(r, "D#0")),
                    Remove("P#0"),
                    Expect("Remove(P) はその場で見限りで決着する", r => Marked(r, "P#0") && AbandonedRemovals(r, "P#0", false)),
                    Drain,
                    Expect("全部が終わる", r => r.AllEnded && Ended(r, "P#0", KernelEndReason.Removed))),

                Case("root_does_not_reach_children", KernelScenarios.Req, "",
                    Add("P"), Done("P#0", Pre), Done("C#0", Pre), Done("P#0", Phys), Done("C#0", Phys), LoadedToReady("C#0"),
                    Remove("C#0"), Abandon("P#0"),
                    Expect("P の要求は見限りで決着する", r => AbandonedRequest(r, "P#0", KernelCloseReason.Failed) && r.Running("P#0", Logic)),
                    Expect("C に印は付かず、C の Remove は待つ", r => !r.I("C#0").Abandoned && r.I("C#0").PendingRemovals.Count == 1),
                    DrainExcept("P#0", Logic),
                    Expect("C の Remove は C の終わりで、「親が閉じた」で決着する", r => !r.I("P#0").IsEnded
                        && Ended(r, "C#0", KernelEndReason.ParentClosed)
                        && NormalRemoval(r.RemovalOutcomes("C#0").Single(), KernelEndReason.ParentClosed)),
                    Drain,
                    Expect("P も終わる", r => Ended(r, "P#0", KernelEndReason.Failed))),

                Case("next_generation_fails", one, "",
                    Add("A"), ToReady("A#0"), Remove("A#0"), Add("A"),
                    Expect("2 世代目は待っている", r => r.Unsettled("A#1") == 1 && !r.I("A#1").IsClosed),
                    Abandon("A#0"),
                    Expect("2 世代目は「失敗」で終わる", r => Ended(r, "A#1", KernelEndReason.Failed)
                        && Is(r.Outcomes("A#1").Single(), KernelRequestOutcomeKind.NotReady, KernelCloseReason.Failed)),
                    Expect("旧い A の片付けは続いている", r => Marked(r, "A#0") && r.Running("A#0", ViewOut)),
                    Drain,
                    Expect("旧い A は「外された」で終わる", r => Ended(r, "A#0", KernelEndReason.Removed))),

                Case("no_op", Defs.Of("A", "P", "X:P:dem", "Y:P:dem"), "",
                    Add("A"), Remove("A#0"), Done("A#0", Pre), Clean("A#0"),
                    Expect("A は終わった", r => r.I("A#0").IsEnded),
                    Abandon("A#0"), NoOp,
                    ReadyFamily(), Remove("P#0"), Abandon("X#0"), Written,
                    Expect("仲間の Y と閉鎖の根の P に、伝播で印が付いた", r => Marked(r, "X#0") && Marked(r, "Y#0") && Marked(r, "P#0")),
                    Abandon("X#0"), NoOp, Abandon("Y#0"), NoOp, Abandon("P#0"), NoOp,
                    Expect("知らない個体でも同じ", r => !r.Kernel.Abandon(-1) && !r.Kernel.Abandon(99)),
                    DisposeKernel, Abandon("X#0"), NoOp),

                Case("late_release_fails", one, "",
                    Add("A"), ToReady("A#0"), Remove("A#0"), Abandon("A#0"), Retire("A#0"), Done("A#0", Unload, ReleaseFailed),
                    Expect("Abandon の時の Remove の結果は、解放の失敗が偽", r => AbandonedRemovals(r, "A#0", false)),
                    Expect("A は ReleaseFailed で終わる", r => Ended(r, "A#0", KernelEndReason.ReleaseFailed)),
                    Add("A"), AddRejected("A"),
                    Expect("名前は隔離のまま", r => r.Quarantined("A"))),

                Case("remove_after_abandon", one, "",
                    Add("A"), Done("A#0", Pre), Done("A#0", Phys), Abandon("A#0"),
                    Remove("A#0"), Expect("1 回目は、その場で見限りで決着する", r => AbandonedRemovals(r, "A#0", false)),
                    Remove("A#0"), Expect("2 回目も同じ", r => AbandonedRemovals(r, "A#0", false, false)),
                    Drain, Expect("A は終わる", r => r.AllEnded)),

                Case("earlier_generation_keeps_going", KernelScenarios.Chain, "",
                    Add("L"), Remove("M#0"), Add("M"), Add("L"), Abandon("L#1"),
                    Expect("L の 2 世代目の要求は見限りで決着する", r => r.ParentOf("L#1") == "M#1" && AbandonedRequest(r, "L#1", KernelCloseReason.Failed)),
                    Expect("L の 1 世代目は閉じず、要求も決着しない", r => r.ParentOf("L#0") == "M#0" && !r.I("L#0").IsClosed && r.Unsettled("L#0") == 1),
                    Drain,
                    Expect("M の 2 世代目は Ready に達する", r => r.I("M#1").Ready && Ended(r, "M#0", KernelEndReason.Removed))),

                Case("separate_closures", family, "",
                    ReadyFamily(), Remove("X#0"), Remove("Y#0"), Abandon("X#0"),
                    Expect("X の Remove だけが見限りで決着する", r => AbandonedRemovals(r, "X#0", false)
                        && !r.I("Y#0").Abandoned && r.I("Y#0").PendingRemovals.Count == 1),
                    Add("Y"), AddAccepted("Y"),
                    DrainExcept("X#0", ViewOut),
                    Expect("Y の Remove は Y の終わりで「外された」", r => !r.I("X#0").IsEnded
                        && NormalRemoval(r.RemovalOutcomes("Y#0").Single(), KernelEndReason.Removed))),

                Case("intermediate_scope_returns_first", Defs.Of("P", "M:P:dem", "L:M:dem"), "",
                    ScopeReturnsFirst(true),
                    new CaseStep("（Abandon を抜いた同じ列を、同じ向きの別の中核で流す）", r =>
                    {
                        var plain = new CaseRun(r.Port.Spec, r.Backward);
                        foreach (CaseStep s in ScopeReturnsFirst(false))
                        {
                            string? error = s.Act(plain);
                            if (error != null) return "Abandon を抜いた列: " + s.Text + ": " + error;
                        }

                        return null;
                    })),

                Case("stabled_returns_after_reuse", one, "",
                    Add("A"), ToActive("A#0"), Abandon("A#0"), Retire("A#0"), Done("A#0", Unload), Clean("A#0"),
                    Expect("OnStabled が戻らないまま、1 世代目は「失敗」で終わる", r => Ended(r, "A#0", KernelEndReason.Failed) && r.Running("A#0", Stab)),
                    Add("A"), AddAccepted("A"), Done("A#0", Stab, KernelStageResult.Failed),
                    Expect("旧い失敗は 1 世代目に 1 回だけ記録される", r => FakeKernelPort.LateFailuresOf(r.I("A#0")) == 1
                        && FakeKernelPort.LateFailuresOf(r.I("A#1")) == 0 && !r.I("A#1").IsClosed),
                    ToReady("A#1"),
                    Expect("2 世代目は Ready になる", r => r.I("A#1").Ready)),

                Case("known_release_failure", family, "",
                    ReadyFamily(), Remove("P#0"), Remove("Y#0"), Retire("X#0"), Retire("Y#0"), Done("X#0", Unload, ReleaseFailed), Done("Y#0", Unload),
                    Expect("X は ReleaseFailed で終わり、Y の PreLoad の出口が走っている", r => Ended(r, "X#0", KernelEndReason.ReleaseFailed)
                        && r.Running("Y#0", PreLoadExit)),
                    Abandon("Y#0"), Remove("P#0"),
                    Expect("P の Remove は 2 回とも見限りで、解放の失敗は真", r => AbandonedRemovals(r, "P#0", true, true)),
                    Expect("Y の Remove は見限りで、解放の失敗は偽", r => AbandonedRemovals(r, "Y#0", false)),
                    Drain, Expect("全部が終わる", r => r.AllEnded)),

                Case("failed_middle_not_ended", Defs.Of("P", "X:P:dem", "L:X:dem"), "",
                    Add("L"), ToReady("P#0"), ToReady("X#0"), ToReady("L#0"), Remove("P#0"), Retire("L#0"), Retire("X#0"),
                    Done("X#0", Unload, ReleaseFailed), Done("L#0", Unload), Abandon("L#0"), Remove("X#0"), Remove("L#0"),
                    Expect("X は隔離されたが、まだ終わらない", r => r.Quarantined("X") && !r.I("X#0").IsEnded && r.Running("L#0", PreLoadExit)),
                    Expect("P と X の Remove は見限りで、解放の失敗は真", r => AbandonedRemovals(r, "P#0", true) && AbandonedRemovals(r, "X#0", true)),
                    Expect("L は見限りで偽", r => AbandonedRemovals(r, "L#0", false)),
                    Drain, Expect("全部が終わる", r => r.AllEnded && Ended(r, "X#0", KernelEndReason.ReleaseFailed))),

                Case("two_hung_siblings", family, "",
                    ReadyFamily(), Remove("X#0"), Remove("Y#0"), Done("X#0", ViewOut), Done("Y#0", ViewOut), Abandon("X#0"),
                    Expect("Y の Remove はまだ決着しない", r => AbandonedRemovals(r, "X#0", false) && r.I("Y#0").PendingRemovals.Count == 1),
                    Abandon("Y#0"), Written,
                    Expect("Y の Remove は見限りで決着する", r => AbandonedRemovals(r, "Y#0", false)),
                    DrainExcept("Y#0", LogicExit),
                    Expect("X だけが終わった", r => r.I("X#0").IsEnded && !r.I("Y#0").IsEnded),
                    Add("Y"), AddRejected("Y"), Add("X"), AddAccepted("X"),
                    Done("Y#0", LogicExit), Done("Y#0", Unload), Clean("Y#0"),
                    Add("Y"), AddAccepted("Y"),
                    Expect("P は Ready のまま", r => r.I("P#0").Ready && !r.I("P#0").IsClosed)),

                Case("mate_settles_early", family, "",
                    ReadyFamily(), Remove("P#0"), Remove("Y#0"), Retire("X#0"), Retire("Y#0"), Done("X#0", Unload), Done("Y#0", Unload),
                    Expect("X・Y の両方の PreLoad の出口が走っている", r => r.Running("X#0", PreLoadExit) && r.Running("Y#0", PreLoadExit)),
                    Abandon("X#0"),
                    Expect("Y の Remove は見限りで決着し、解放の失敗は偽", r => Marked(r, "Y#0") && AbandonedRemovals(r, "Y#0", false)),
                    Done("Y#0", PreLoadExit), Done("Y#0", Release, ReleaseFailed),
                    Expect("Y は X を待たずに ReleaseFailed で終わり、名前 Y は隔離", r => Ended(r, "Y#0", KernelEndReason.ReleaseFailed)
                        && r.Quarantined("Y") && !r.I("X#0").IsEnded),
                    Remove("P#0"),
                    Expect("P の Remove は、前の物が偽、後の物が真", r => AbandonedRemovals(r, "P#0", false, true)),
                    Drain, Expect("全部が終わる", r => r.AllEnded)),

                Case("abandon_inside_notice", dem, "",
                    Add("D"), ToReady("P#0"), ToReady("D#0"),
                    React("D#0", PointKind.State, Choice.AbandonInstance, (int)SceneState.PreUnloading, "D#0"), Remove("P#0"),
                    Expect("通知の中の Abandon は true を返す", r => r.Port.ReactionAbandonWritten == true),
                    Expect("D・P の順に印が付き、P の Remove が見限りで決着する", r => Marked(r, "D#0") && Marked(r, "P#0")
                        && r.I("D#0").AbandonedAt < r.I("P#0").AbandonedAt && AbandonedRemovals(r, "P#0", false)),
                    Expect("D の退場は普通に始まる", r => r.Running("D#0", ViewOut) && !r.Started("P#0", ViewOut)),
                    Drain, Expect("全部が終わる", r => r.AllEnded && Ended(r, "P#0", KernelEndReason.Removed))),
            };
        }

        /// <summary>
        /// 子の PreLoad の出口が走っていても、閉鎖の根でない祖先の枠は先に返る。見限りの有無で同じ（見限りがこの順を作るの
        /// でも、守るのでもない）。
        /// </summary>
        private static CaseStep[] ScopeReturnsFirst(bool abandon)
            => Concat(Add("L"), ToReady("P#0"), ToReady("M#0"), ToReady("L#0"), Remove("P#0"), Retire("L#0"), Retire("M#0"),
                Done("L#0", Unload), Done("M#0", Unload),
                abandon ? new[] { Abandon("L#0"), Written } : Array.Empty<CaseStep>(),
                Clean("M#0"),
                Expect("M の枠は返り、M は終わらず、P の退場は始まらない", r => r.SlotFree("M") && !r.I("M#0").SlotHeld && !r.I("M#0").IsEnded
                    && r.Running("L#0", PreLoadExit) && !r.Started("P#0", ViewOut)),
                Clean("L#0"),
                Expect("L が戻れば L・M が終わり、P の退場が始まる", r => Ended(r, "L#0", KernelEndReason.ParentClosed)
                    && Ended(r, "M#0", KernelEndReason.ParentClosed) && r.Running("P#0", ViewOut)),
                Drain,
                Expect("全部が終わる", r => r.AllEnded && Ended(r, "P#0", KernelEndReason.Removed)));

        /// <summary>
        /// 今の契約の組では、保留された Remove の退場が、見限りで OnStabled の戻りより先に始まる。望む振る舞いではなく、この組では
        /// 「片付けの待ちを飛ばさない」が成り立たない事の記録。Δ1 を採らないと決まれば、見限りの規則と一緒に期待を逆にし、
        /// 採れば変種と一緒に消す（K2c）。
        /// </summary>
        internal static ContractCase TodayCase()
        {
            ContractCase c = Case("stabled_exit_starts_early", KernelScenarios.One, "",
                Add("A"), ToActive("A#0"), Remove("A#0"),
                Expect("Remove は保留で、閉じない", r => !r.I("A#0").IsClosed && r.I("A#0").PendingRemovals.Count == 1),
                Abandon("A#0"),
                Expect("Remove は見限りで決着する", r => AbandonedRemovals(r, "A#0", false)),
                Expect("OnStabled が戻る前に ViewOut が始まる", r => r.Running("A#0", Stab) && r.Running("A#0", ViewOut)),
                Drain, Expect("A は終わる", r => r.AllEnded));
            return new ContractCase(c.Id, c.Spec.AsToday(), c.Source, c.Steps);
        }
    }
}
