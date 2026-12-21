#nullable enable

using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using static OneStarMaker.Tests.SceneSystem.KernelComparison.ScriptText;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>golden の 1 行: Director の adapter が出す観測の列（1 つの種類の、全部の歩を順に並べた列）の期待。</summary>
    internal sealed class GoldenCase
    {
        internal readonly string Id;
        internal readonly string ScriptId;
        internal readonly TraceKind Kind;
        internal readonly string Source;
        /// <summary>期待に合えば null、合わなければ理由。</summary>
        internal readonly System.Func<ComparisonTrace, string?> Check;

        internal GoldenCase(string id, string scriptId, TraceKind kind, string source, System.Func<ComparisonTrace, string?> check)
        {
            Id = id;
            ScriptId = scriptId;
            Kind = kind;
            Source = source;
            Check = check;
        }
    }

    /// <summary>
    /// HANDOFF（K1b）§5 の台本の全部と golden の表。台本は宣言の表で、期待（答え）は書かない（比べるだけ）。
    /// K1a の契約の例と await の地図を写した台本の期待は KernelCopyCases（.NET で既定の中核に当てる）。
    /// </summary>
    internal static class ComparisonCases
    {
        private const KernelStage Pre = KernelStage.PreLoad;
        private const KernelStage Phys = KernelStage.PhysicalLoad;
        private const KernelStage Logic = KernelStage.Logic;
        private const KernelStage Stab = KernelStage.Stabled;

        private const KernelStage View = KernelStage.ViewIn;

        private static ScriptStep Add(string name) => ScriptStep.Add(name);

        private static ScriptStep AddChild(string parent, string name) => ScriptStep.AddChild(parent, name);

        private static ScriptStep Remove(string label) => ScriptStep.Remove(label);

        private static ScriptStep Done(string label, KernelStage stage, KernelStageResult result = KernelStageResult.Succeeded)
            => ScriptStep.Complete(label, stage, result);

        private static ComparisonScript S(string id, ScriptDefinition[] defs, ScriptStep[] steps, string delta = "", bool ui = false,
            int reach = -1, bool awaitMap = false)
            => new ComparisonScript(id, defs, steps, reach < 0 ? steps.Length - 1 : reach, ui, delta, null, awaitMap);

        /// <summary>D1（HANDOFF §2.5）の 3 本。</summary>
        internal static readonly string[] D1 = { "single_lifecycle", "child_end_restarts_parent", "required_child_failure_fails_parent" };

        internal static List<ComparisonScript> All()
        {
            var list = new List<ComparisonScript>();
            list.AddRange(K1aCopies());
            list.AddRange(K1b());
            list.AddRange(GeneratedCases.All());
            return list;
        }

        internal static ComparisonScript ById(string id) => All().First(s => s.Id == id);

        /// <summary>(a) K1a の契約の例 21 件と await の地図 15 件を、台本の語彙に写した物（UI は全部「無」）。</summary>
        internal static List<ComparisonScript> K1aCopies()
        {
            ScriptDefinition[] one = Defs("A");
            ScriptDefinition[] dem = Defs("P", "D:P:dem");
            ScriptDefinition[] req = Defs("P", "C:P:req");
            ScriptDefinition[] chain = Defs("R", "M:R:req", "L:M:dem");
            ScriptDefinition[] pnkl = Defs("P", "N:P:req", "K:N:req", "L:N:req");
            ScriptDefinition[] nest = Defs("P", "N:P:req", "M:N:req");
            ScriptDefinition[] sib = Defs("P", "X:P:dem", "Y:P:dem");
            ScriptStep flow = ScriptStep.Flow;
            const KernelStageResult Fail = KernelStageResult.Failed;
            const KernelStageResult Cancel = KernelStageResult.Canceled;
            const KernelStageResult RF = KernelStageResult.ReleaseFailed;
            const KernelStage Exit = KernelStage.LogicExit;
            const KernelStage PreExit = KernelStage.PreLoadExit;
            const KernelStage Unload = KernelStage.PhysicalUnload;
            const KernelStage Scope = KernelStage.ScopeRelease;
            return new List<ComparisonScript>
            {
                // 契約の例 21 件（K1a §5。歩は KernelContractCases の入力列。UI は全部「無」なので ViewIn・ViewOut の歩は無く、
                // ScopeRelease の完了の歩は開始の前の Arm に写した）。
                S("preload_cancel_runs_cleanup", one, Steps(Add("A"), ScriptStep.Withdraw("A#0", 0), Done("A#0", Pre, Cancel),
                    Done("A#0", PreExit))),
                S("preload_failure_runs_cleanup", one, Steps(Add("A"), Done("A#0", Pre, Fail), flow)),
                S("load_failure_then_release_failure", one, Steps(Add("A"), Done("A#0", Pre), Done("A#0", Phys), Done("A#0", Logic, Fail),
                    Done("A#0", Unload, RF), Add("A"))),
                S("required_child_failure_fails_parent", req, Steps(Add("C"), Done("P#0", Pre), Done("C#0", Pre, Fail), flow)),
                S("rejoin_binds_under_new_parent", chain, Steps(Add("L"), Remove("M#0"), Add("M"), Add("L"), flow)),
                S("tree_preload_before_physical_load", Defs("P", "M:P:req", "N:P:req", "L:N:req"), Steps(Add("P"), Done("P#0", Pre),
                    Done("M#0", Pre), Done("N#0", Pre), Done("L#0", Pre, Fail), flow)),
                S("third_request_keeps_demand", one, Steps(Add("A"), Add("A"), Add("A"), ScriptStep.Withdraw("A#0", 0),
                    ScriptStep.Withdraw("A#0", 0), Done("A#0", Pre), Done("A#0", Phys), Done("A#0", Logic), Done("A#0", Stab))),
                S("child_end_restarts_parent", dem, Steps(Add("D"), Done("P#0", Pre), Done("P#0", Phys), Done("P#0", Logic),
                    Done("P#0", Stab), Done("D#0", Pre), Done("D#0", Phys), Done("D#0", Logic), Done("D#0", Stab), Remove("P#0"), flow)),
                S("quarantined_required_child", Defs("P", "A:P:req", "B:P:req"), Steps(OnStage("B#0", Scope, ArmActionKind.CompleteSync, "", RF),
                    Add("P"), Done("P#0", Pre), Remove("P#0"), Add("P"), Done("A#0", Pre, Cancel), Done("B#0", Pre, Cancel),
                    Done("A#0", PreExit), Done("B#0", PreExit), Done("P#0", PreExit), Done("P#1", Pre), flow)),
                S("ancestor_with_own_demand_survives", dem, Steps(Add("D"), Add("P"), Done("P#0", Pre), Done("P#0", Phys), Done("P#0", Logic),
                    Done("D#0", Pre, Fail), Done("P#0", Stab), flow)),
                S("ondemand_child_starts_at_parent_active", dem, Steps(Add("D"), Done("P#0", Pre), Done("P#0", Phys), Done("P#0", Logic))),
                S("addchild_starts_at_parent_active", dem, Steps(Add("P"), Done("P#0", Pre), AddChild("P#0", "D"), Done("P#0", Phys),
                    Done("P#0", Logic))),
                S("initialize_self_remove_skips_loaded", one, Steps(Add("A"), Done("A#0", Pre), OnStage("A#0", Logic, ArmActionKind.Remove, "A#0"),
                    Done("A#0", Phys), flow)),
                S("added_effect_sync_remove", one, Steps(Add("A"), OnAdded("A#0", ArmActionKind.Remove, "A#0"), Done("A#0", Pre),
                    Done("A#0", Phys), Done("A#0", Logic), flow)),
                S("release_failed_waits_children", Defs("R", "M:R:dem", "L:M:dem"), Steps(Add("L"),
                    Done("R#0", Pre), Done("R#0", Phys), Done("R#0", Logic), Done("R#0", Stab),
                    Done("M#0", Pre), Done("M#0", Phys), Done("M#0", Logic), Done("M#0", Stab),
                    Done("L#0", Pre), Done("L#0", Phys), Done("L#0", Logic), Done("L#0", Stab), Remove("R#0"),
                    Done("L#0", Exit), Done("M#0", Exit), Done("M#0", Unload, RF), Done("L#0", Unload), Done("L#0", PreExit), flow)),
                S("dispose_in_state_notice_starts_nothing", one, Steps(OnNotice("A#0", SceneState.PreLoading, ArmActionKind.Dispose), Add("A"))),
                S("deferred_removes_close_from_top", pnkl, Steps(Add("P"), Done("P#0", Pre), Done("N#0", Pre), Done("K#0", Pre), Done("L#0", Pre),
                    Done("P#0", Phys), Done("N#0", Phys), Done("K#0", Phys), Done("K#0", Logic), Done("K#0", Stab),
                    Done("L#0", Phys), Done("L#0", Logic), Done("L#0", Stab), Remove("L#0"), Remove("N#0"),
                    Done("N#0", Logic), Done("N#0", Stab), Done("P#0", Logic), Done("P#0", Stab),
                    Done("L#0", Exit), Done("K#0", Exit), flow)),
                S("demand_lost_together_withdraws_all", Defs("P", "A:P:dem", "B:A:dem"), Steps(Add("B"), Done("P#0", Pre), Done("P#0", Phys),
                    Done("P#0", Logic), Done("A#0", Pre), ScriptStep.Withdraw("B#0", 0), flow)),
                S("demand_lost_in_two_branches", Defs("R", "N:R:req", "M:N:dem", "L:M:inc"), Steps(
                    OnStage("L#0", Scope, ArmActionKind.CompleteSync, "", RF), Add("M"), Done("R#0", Pre), Done("N#0", Pre), Done("R#0", Phys),
                    Done("N#0", Phys), Done("N#0", Logic), Done("M#0", Pre), Remove("L#0"), Add("L"), ScriptStep.Withdraw("M#0", 0),
                    Remove("N#0"), Add("N"), Add("L"), ScriptStep.Withdraw("N#1", 0), Done("L#0", Pre, Cancel), Done("L#0", PreExit), flow)),
                S("remove_in_ready_notice_waits_for_ancestor", pnkl, Steps(Add("P"), Done("P#0", Pre), Done("N#0", Pre), Done("K#0", Pre),
                    Done("L#0", Pre), Done("P#0", Phys), Done("N#0", Phys), Done("K#0", Phys), Done("K#0", Logic), Done("K#0", Stab),
                    Done("L#0", Phys), Done("L#0", Logic), Done("L#0", Stab), Done("N#0", Logic), Done("N#0", Stab), Remove("N#0"),
                    OnReady("P#0", ArmActionKind.Remove, "L#0"), Done("P#0", Logic), Done("P#0", Stab), flow)),
                // K1a の React は Logic の完了の後・ViewIn の前。UI の無い台本では ViewIn が Logic の完了の中で同期に終わり
                // OnStabled がすぐ始まるので、Arm を Logic の完了の前に置く。
                S("reentry_follows_creation_order", dem, Steps(Add("D"), Done("P#0", Pre), Done("P#0", Phys),
                    OnStage("P#0", Stab, ArmActionKind.CompleteSync, "", Fail), Done("P#0", Logic), flow)),

                // await の地図 15 件（K1a §5。K1a は探索で、入力列を持たない。hook の開始の Arm で Remove を出して決着まで
                // 保持し、Add と Flow で hook まで進める。片付けの hook は、Ready の後に撤去を始める Remove を足す）。
                Map("stabled_awaits_parent_removal", dem, Stab, "D#0", "P#0", Add("D")),
                Map("stabled_awaits_self_removal", dem, Stab, "D#0", "D#0", Add("D")),
                Map("required_stabled_awaits_root_removal", req, Stab, "C#0", "P#0", Add("P")),
                Map("nested_required_awaits_root_removal", nest, Stab, "M#0", "P#0", Add("P")),
                Map("incremental_stabled_awaits_parent_removal", Defs("P", "N:P:req", "I:P:inc"), Stab, "I#0", "P#0", Add("P")),
                Map("ondemand_under_required_awaits_parent_removal", Defs("P", "N:P:req", "D:N:dem"), Stab, "D#0", "N#0", Add("D")),
                Map("stabled_awaits_sibling_removal", sib, Stab, "X#0", "Y#0", Add("X"), Add("Y")),
                Map("required_stabled_awaits_own_removal", req, Stab, "C#0", "C#0", Add("P")),
                Map("nested_required_awaits_direct_parent_removal", nest, Stab, "M#0", "N#0", Add("P")),
                Map("loaded_awaits_self_removal", dem, Logic, "D#0", "D#0", Add("D")),
                Map("loaded_awaits_parent_removal", dem, Logic, "D#0", "P#0", Add("D")),
                Map("preloaded_awaits_self_removal", dem, Pre, "D#0", "D#0", Add("D")),
                Map("preunload_awaits_parent_removal", dem, Exit, "D#0", "P#0", Add("D"), flow, Remove("D#0")),
                Map("afterunload_awaits_self_removal", dem, PreExit, "D#0", "D#0", Add("D"), flow, Remove("D#0")),
                Map("preunload_awaits_sibling_removal", sib, Exit, "X#0", "Y#0", Add("X"), Add("Y"), flow, Remove("P#0")),
            };
        }

        /// <summary>await の地図の 1 行: hook の開始で相手の Remove を出して決着まで保持する Arm、前の歩、Flow。</summary>
        private static ComparisonScript Map(string id, ScriptDefinition[] defs, KernelStage hook, string hookLabel, string target,
            params ScriptStep[] before)
            => S(id, defs, Steps(OnStage(hookLabel, hook, ArmActionKind.RemoveAndHold, target), before, ScriptStep.Flow), awaitMap: true);

        /// <summary>(b) K1b の台本（新しい物）。</summary>
        internal static List<ComparisonScript> K1b()
        {
            ScriptDefinition[] one = Defs("A");
            ScriptDefinition[] dem = Defs("P", "D:P:dem");
            ScriptDefinition[] req = Defs("P", "C:P:req");
            ScriptStep flow = ScriptStep.Flow;
            return new List<ComparisonScript>
            {
                S("single_lifecycle", one, Steps(Add("A"), flow, Remove("A#0"), flow), ui: true),
                S("viewin_failure_then_viewout", one, Steps(Add("A"), Done("A#0", Pre), Done("A#0", Phys), Done("A#0", Logic),
                    Done("A#0", View, KernelStageResult.Failed), flow), ui: true),
                S("viewin_inflight_remove", one, Steps(Add("A"), Done("A#0", Pre), Done("A#0", Phys), Done("A#0", Logic),
                    Remove("A#0"), Done("A#0", View), flow), "Δ1", ui: true),
                S("remove_after_deadline_before_ready", one, Steps(Add("A"), Done("A#0", Pre), Remove("A#0"), flow), "Δ1"),
                S("remove_deferred_then_readd_same", one, Steps(Add("A"), Done("A#0", Pre), Remove("A#0"), Add("A"), flow), "Δ1"),
                S("remove_required_child_before_parent_ready", req, Steps(Add("P"), Done("P#0", Pre), Remove("C#0"),
                    Done("C#0", Pre), flow), "Δ1"),
                S("remove_before_deadline", one, Steps(Add("A"), Remove("A#0"), Done("A#0", Pre, KernelStageResult.Canceled), flow)),
                S("withdraw_after_deadline_then_readd", one, Steps(Add("A"), Done("A#0", Pre), ScriptStep.Withdraw("A#0", 0), Add("A"),
                    flow), "Δ4"),
                S("withdraw_after_deadline_descendant_add", dem, Steps(Add("P"), Done("P#0", Pre), ScriptStep.Withdraw("P#0", 0),
                    Add("D"), flow), "Δ4"),
                S("withdraw_after_deadline_readd_in_ready", one, Steps(OnReady("A#0", ArmActionKind.Add, "A"), Add("A"),
                    Done("A#0", Pre), ScriptStep.Withdraw("A#0", 0), flow), "Δ4"),
                S("withdraw_after_deadline_no_readd", one, Steps(Add("A"), Done("A#0", Pre), ScriptStep.Withdraw("A#0", 0), flow), "Δ1"),
                // 到達点は A#1 の Ready（最後の歩）。
                S("scopeless_generation_then_next", Defs("P", "A:P:dem"), Steps(Add("P"), AddChild("P#0", "A"), Remove("A#0"),
                    Done("P#0", Pre), Done("P#0", Phys), Done("P#0", Logic), Done("P#0", Stab), AddChild("P#0", "A"), flow)),
                S("parent_remove_while_child_loading_after_deadline", dem, Steps(Add("P"), flow, AddChild("P#0", "D"), Done("D#0", Pre),
                    Remove("P#0"), Done("D#0", Phys), flow), "Δ5"),
                S("parent_remove_while_child_preloading", dem, Steps(Add("P"), flow, AddChild("P#0", "D"), Remove("P#0"),
                    Done("D#0", Pre, KernelStageResult.Canceled), flow)),
                // 到達点は Remove(P) の後の静まり（8 歩目、0 から 7）。
                S("parent_remove_siblings_one_active", Defs("P", "D:P:dem", "E:P:dem"), Steps(Add("P"), flow, AddChild("P#0", "D"),
                    AddChild("P#0", "E"), Done("D#0", Pre), Done("D#0", Phys), Done("D#0", Logic), Done("E#0", Pre), Remove("P#0"),
                    Done("E#0", Phys), flow), "Δ5", reach: 8),
                S("remove_deferred_closes_ondemand_subtree", dem, Steps(Add("P"), Done("P#0", Pre), AddChild("P#0", "D"), Remove("P#0"),
                    Add("D"), flow), "Δ1"),
                S("remove_deferred_closes_staged_child", dem, Steps(Add("P"), Done("P#0", Pre), Add("D"), Done("D#0", Pre), Remove("P#0"),
                    flow), "Δ1"),
                S("addchild_before_parent_active", dem, Steps(Add("P"), Done("P#0", Pre), AddChild("P#0", "D"), Done("P#0", Phys),
                    Done("P#0", Logic), Done("P#0", Stab), flow), "Δ6"),
                S("addchild_waiting_parent_removed", dem, Steps(Add("P"), Done("P#0", Pre), AddChild("P#0", "D"), Remove("P#0"), flow), "Δ6"),
                // 親が Active の後・Ready の前（OnStabled の保持中）に閉じる形。受理の時は親が Active の前なので、Δ6 の (b) で D は
                // 親の Ready を待ち、待っている間の閉じで (c) を通る。Δ6 を入れた変種（K1a の枠）では D は親の Active で PreLoad を
                // 始めているので、同じ閉じで PreLoad の取消になり、(c) の違いが観測に出る（HANDOFF §7.1 の F2）。
                S("addchild_waiting_parent_removed_in_stabled", dem, Steps(Add("P"), Done("P#0", Pre), AddChild("P#0", "D"),
                    Done("P#0", Phys), Done("P#0", Logic), Remove("P#0"), flow), "Δ6"),
                S("addchild_after_parent_active", dem, Steps(Add("P"), flow, AddChild("P#0", "D"), flow), "Δ6"),
                S("auto_ancestor_child_preload_order", dem, Steps(Add("D"), Done("P#0", Pre), flow), "Δ7"),
                // 到達点は Add(D) の後の静まり（3 歩目、0 から 2）。
                S("join_loading_ancestor_child_order", dem, Steps(Add("P"), Done("P#0", Pre), Add("D"), Done("P#0", Phys), flow), "Δ7",
                    reach: 2),
                S("join_preloading_ancestor_child_order", dem, Steps(Add("P"), Add("D"), Done("P#0", Pre), flow), "Δ7"),
                // P#0 の LogicExit を保持して P を求め直し、D を名前だけで足す。P#0 の片付けを終えて P#1 を Stabled の開始まで進め、保持中と後を見る。
                S("next_generation_parent_child_order", dem, Steps(Add("P"), flow, Remove("P#0"), Add("P"), Add("D"),
                    Done("P#0", KernelStage.LogicExit), Done("P#0", KernelStage.PhysicalUnload), Done("P#0", KernelStage.PreLoadExit),
                    Done("P#1", Pre), Done("P#1", Phys), Done("P#1", Logic), Done("P#1", Stab), flow), "Δ6"),
                S("reentry_sync_failure_first_required_child", Defs("P", "A:P:req", "B:P:req"), Steps(
                    OnStage("A#0", Pre, ArmActionKind.CompleteSync, "", KernelStageResult.Failed), Add("P"), Done("P#0", Pre), flow)),
                S("reentry_added_notice_removes_parent", Defs("P", "A:P:req", "B:P:req"), Steps(
                    OnAdded("A#0", ArmActionKind.Remove, "P#0"), Add("P"), flow), "Δ5"),
                S("incremental_child_lifecycle", Defs("P", "I:P:inc"), Steps(Add("P"), flow, Remove("P#0"), flow)),
                S("two_requests_withdraw_second", one, Steps(Add("A"), Add("A"), Done("A#0", Pre), ScriptStep.Withdraw("A#0", 1), flow)),
                S("remove_twice_while_unloading", one, Steps(Add("A"), flow, Remove("A#0"), Remove("A#0"), flow)),
                S("state_notice_vs_transition", req, Steps(Add("P"), flow, Remove("P#0"), flow), ui: true),
            };
        }

        // ── golden ─────────────────────────────────────────────────

        private static readonly string[] LifecycleOrder =
        {
            "PreLoading", "PreLoaded", "Loading", "Loaded", "WaitLoadChildScene", "Initializing", "Stable",
            "PreUnloading", "PreUnloaded", "Unloading", "Unloaded", "AfterUnloading",
        };

        /// <summary>golden の表（AC-4 の (5)）。期待は既存の Director の test の言明と契約の行から起こした物。</summary>
        internal static List<GoldenCase> Golden()
        {
            return new List<GoldenCase>
            {
                new GoldenCase("golden_transition", "single_lifecycle", TraceKind.Transition,
                    "SceneLifecycleManager の許可表の順（PreLoading → … → AfterUnloading）",
                    t => SameSequence(t.Flatten(TraceKind.Transition), LifecycleOrder.Select(s => "A#0:" + s))),
                new GoldenCase("golden_notice", "single_lifecycle", TraceKind.Notice,
                    "SceneDirector.Loading.cs:1320 の PreLoading の通知は遷移の前に出る（その場の状態は None）。他の通知の値は許可表の順に並ぶ",
                    t =>
                    {
                        List<string> n = t.Flatten(TraceKind.Notice);
                        if (n.Count == 0 || n[0] != "A#0:PreLoading@None") return "最初の通知が A#0:PreLoading@None でない: " + string.Join(", ", n);
                        List<string> values = n.Select(x => x.Substring(0, x.IndexOf('@'))).ToList();
                        List<string> order = LifecycleOrder.Select(s => "A#0:" + s).ToList();
                        int at = -1;
                        foreach (string v in values)
                        {
                            int i = order.IndexOf(v);
                            if (i <= at) return "通知の値が許可表の順に並ばない: " + string.Join(", ", values);
                            at = i;
                        }

                        return null;
                    }),
                // 歩: 0 Add(D)（P を自動生成）、1 P の PreLoad を成功、2 Flow。
                new GoldenCase("golden_stage", "auto_ancestor_child_preload_order", TraceKind.Stage,
                    "SceneFailureReclaimTests.cs:270-291（子の PreLoad の間、親は PreLoaded のまま。親の実体のロードは子の PreLoad の後）",
                    t => At(t, 0, "最初の歩で始まる段は P の PreLoad だけ", v => v.StagesOf("P#0").SequenceEqual(new[] { "PreLoad" })
                             && v.NoStageStarted("D#0"))
                         ?? At(t, 1, "P の PreLoad の後に D の PreLoad が始まり、P の実体のロードはまだ始まらない",
                             v => v.StagesOf("D#0").SequenceEqual(new[] { "PreLoad" }) && !v.Started("P#0", "PhysicalLoad"))
                         ?? At(t, 2, "P の実体のロードは D の PreLoad の後（Flow の中）で始まる", v => v.Started("P#0", "PhysicalLoad"))),
                new GoldenCase("golden_pending", "auto_ancestor_child_preload_order", TraceKind.Pending,
                    "SceneFailureReclaimTests.cs:270-291（同上。子の PreLoad の保持中に、親の段は走っていない）",
                    t => At(t, 0, "P の PreLoad だけが走っている", v => v.PendingAll().SequenceEqual(new[] { "P#0.PreLoad" }))
                         ?? At(t, 1, "D の PreLoad だけが走っている（P の実体のロードは走っていない）",
                             v => v.PendingAll().SequenceEqual(new[] { "D#0.PreLoad" }))
                         ?? At(t, 2, "Flow の後は走っている段が無い", v => v.PendingAll().Count == 0)),
                // 歩: 0 Add(A)、1 PreLoad、2 実体のロード、3 論理の段を失敗、4 実体の解放を失敗、5 Add(A)。
                new GoldenCase("golden_lifecycle", "load_failure_then_release_failure", TraceKind.Lifecycle,
                    "SceneFailureReclaimTests.ReclaimReleaseFailure_RequestsSettleWithCleanupFailure（個体は ReleaseFailed で終わり、"
                    + "WhenReady は false、factory は 1 回）",
                    t => At(t, 4, "A#0 は scope を作り、Ready に達さず、ReleaseFailed で終わる",
                             v => v.Life("A#0").Contains("scope") && !v.Ready("A#0")
                                  && v.Life("A#0").Where(x => x.StartsWith("end:", System.StringComparison.Ordinal))
                                      .SequenceEqual(new[] { "end:ReleaseFailed" }))
                         ?? At(t, 5, "次の Add で個体は増えない（factory は 1 回）", v => v.Labels().SequenceEqual(new[] { "A#0" }))),
                new GoldenCase("golden_outcome", "load_failure_then_release_failure", TraceKind.Outcome,
                    "同上（要求は Failed と CleanupFailure の両方で決着し、次の Add はすぐ拒否される）",
                    t => At(t, 4, "要求は「失敗」と解放の失敗の印で決着する", v => v.Outcome("r0") == "NotReady(Failed)+RF")
                         ?? At(t, 5, "次の Add は拒否される", v => v.Outcome("r1") == "Rejected" && v.OutcomeTarget("r1") == "-")),
                new GoldenCase("golden_quarantine", "load_failure_then_release_failure", TraceKind.Quarantine,
                    "同上（SceneRejectReason.ReleaseFailed。解放の失敗の前は隔離されない）",
                    t => At(t, 3, "解放の失敗の前は隔離が無い", v => !v.Quarantined("A"))
                         ?? At(t, 5, "解放の失敗の後、名前 A が隔離される", v => v.Quarantined("A"))),
                // 歩: 0 Add(A)、1 Withdraw(A, 0)、2 PreLoad を取消、3 PreLoad の出口を成功。
                new GoldenCase("golden_cancel", "preload_cancel_runs_cleanup", TraceKind.Cancel,
                    "SceneDirectorCancellationTests.CleanupCanceledScene_CallsAfterUnLoad（PreLoad の ct の取消の後に OnAfterUnLoaded）",
                    t => SameSequence(t.Flatten(TraceKind.Cancel), new[] { "A#0:PreLoad" })
                         ?? At(t, 1, "取り下げの歩で PreLoad の ct が取り消される", v => v.CancelsOf("A#0").SequenceEqual(new[] { "PreLoad" }))
                         ?? At(t, 2, "取消の後に PreLoad の出口（OnAfterUnLoaded）が始まる", v => v.LastStarted("A#0") == "PreLoadExit")
                         ?? At(t, 3, "A#0 は終わる", v => v.Ended("A#0"))),
                // 歩: 0 Arm（C の OnStabled の開始で C の Remove を出して決着まで保持）、1 Add(P)、2 Flow。
                new GoldenCase("golden_script", "required_stabled_awaits_own_removal", TraceKind.Script,
                    "05-scene.md:815-818（hook の中から、自分の個体の Ready に依存する完了を await すると止まる。必須の子の Remove は親の "
                    + "Ready まで遅れ、親の Ready は子の OnStabled の戻りを待つ）",
                    t => SameSequence(t.Flatten(TraceKind.Script), new[] { "Stopped" })
                         ?? At(t, 2, "最後の歩の静まりで止まる", v => v.Stopped)),
            };
        }

        /// <summary>golden の 1 項: step の歩の静まりの後の写しが述語を満たす。満たせば null。</summary>
        private static string? At(ComparisonTrace trace, int step, string text, System.Func<TraceView, bool> check)
        {
            if (trace.StepCount <= step) return "歩 " + step + " の写しが無い（" + text + "）";
            return check(new TraceView(trace, step)) ? null : "期待と違う（歩 " + step + "）: " + text;
        }

        private static string? SameSequence(List<string> actual, IEnumerable<string> expected)
        {
            List<string> e = expected.ToList();
            return actual.SequenceEqual(e) ? null : "期待 [" + string.Join(", ", e) + "] 実際 [" + string.Join(", ", actual) + "]";
        }
    }
}
