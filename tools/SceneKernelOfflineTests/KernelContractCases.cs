#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// 契約の例の 1 歩。入力と期待は観測の語彙（API の呼び出し、段の完了とその結果、port が受けた効果、
    /// SceneState の遷移、要求と Remove の結果）で書く。K1b で、同じ例を現行の SceneDirector に当てるため。
    /// </summary>
    internal sealed class CaseStep
    {
        internal readonly string Text;
        internal readonly Func<CaseRun, string?> Act;

        internal CaseStep(string text, Func<CaseRun, string?> act)
        {
            Text = text;
            Act = act;
        }
    }

    internal sealed class ContractCase
    {
        internal readonly string Id;
        internal readonly ScenarioSpec Spec;
        internal readonly string Source;
        internal readonly CaseStep[] Steps;

        internal ContractCase(string id, ScenarioSpec spec, string source, CaseStep[] steps)
        {
            Id = id;
            Spec = spec;
            Source = source;
            Steps = steps;
        }
    }

    /// <summary>契約の例を流す間の、中核と偽の port と、出した要求・Remove の記録。</summary>
    internal sealed class CaseRun
    {
        internal readonly SceneKernel Kernel;
        internal readonly FakeKernelPort Port;
        internal readonly List<(string Label, KernelRequest Request)> Requests = new List<(string, KernelRequest)>();
        internal readonly List<(string Label, KernelRemoval Removal)> Removals = new List<(string, KernelRemoval)>();
        internal bool LastAddAccepted;
        internal bool LastAbandonWritten;
        /// <summary>最後の Abandon の歩で、中核から受けた呼び出しの数。</summary>
        internal int LastAbandonEffects;
        /// <summary>個体を後ろから見る中核か。方向ごとに違う期待を持つのは reentry_follows_creation_order だけ。</summary>
        internal readonly bool Backward;

        internal CaseRun(ScenarioSpec spec, bool backward)
        {
            Backward = backward;
            // 前から見る中核は、見る順の生成引数を渡さずに既定で作る（既定の取り違えを見るため）。
            (Kernel, Port) = KernelExplorer.NewPair(spec, backward ? true : (bool?)null);
        }

        internal PortInstance I(string label)
            => Port.Find(label) ?? throw new KeyNotFoundException("期待が指す個体が居ない: " + label);

        internal bool Has(string label) => Port.Find(label) != null;
        internal string? ParentOf(string label) => I(label).ParentId < 0 ? null : Port.Label(I(label).ParentId);
        internal bool Started(string label, KernelStage s) => I(label).StartedStages.Contains(s);
        internal bool NoStageStarted(string label) => I(label).StartedStages.Count == 0 && !I(label).SlotHeld && I(label).ExitRequired == 0;
        internal KernelStage LastStarted(string label) => I(label).StartedStages.LastOrDefault();
        internal bool Running(string label, KernelStage s) => Port.Pending.Any(p => p.InstanceId == I(label).Id && p.Stage == s);
        internal int Unsettled(string label) => I(label).PendingRequests.Count;

        internal List<KernelRequestOutcome> Outcomes(string label)
            => Requests.Where(r => r.Request.InstanceId == I(label).Id).Select(r => r.Request.Outcome).ToList();

        /// <summary>この個体への Remove の、決着した結果（外から出した物と、port の受け手が出した物の両方）。</summary>
        internal List<KernelRemovalOutcome> RemovalOutcomes(string label)
            => I(label).AllRemovals.Where(r => r.IsSettled).Select(r => r.Outcome).ToList();

        internal bool AllEnded => Port.Instances.All(x => x.IsEnded);
        internal bool SlotFree(string name) => !Port.Quarantined[Port.Defs.IndexOf(name)]
                                               && !Port.Instances.Any(x => x.Name == Port.Defs.IndexOf(name) && x.SlotHeld && !x.IsEnded);
        internal bool Quarantined(string name) => Port.Quarantined[Port.Defs.IndexOf(name)];
        internal int PhysicalTotal => Port.PhysicalCount.Sum();

        internal string? Violation()
        {
            Port.AfterEvent();
            return Port.Violations.Count > 0 ? "違反: " + Port.Violations[0] : null;
        }

        internal string? Guard(Action a)
        {
            try
            {
                a();
            }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("L2", StringComparison.Ordinal))
            {
                return "違反: " + ex.Message;
            }

            return Violation();
        }
    }

    internal static class KernelContractCases
    {
        // ── 歩 ───────────────────────────────────────────────────────

        internal static CaseStep Add(string name) => new CaseStep("Add(" + name + ")", r => r.Guard(() =>
        {
            KernelAddResult a = r.Port.DoAdd(r.Port.Defs.IndexOf(name), false);
            r.LastAddAccepted = a.Accepted;
            if (a.Accepted) r.Requests.Add((name, a.Request!));
        }));

        internal static CaseStep AddChild(string parent, string name) => new CaseStep("AddChild(" + parent + ", " + name + ")", r =>
        {
            if (!r.Has(parent)) return "歩を出せない（個体が居ない）";
            return r.Guard(() =>
            {
                KernelAddResult a = r.Port.DoAddChild(r.I(parent).Id, r.Port.Defs.IndexOf(name), false);
                r.LastAddAccepted = a.Accepted;
                if (a.Accepted) r.Requests.Add((name, a.Request!));
            });
        });

        internal static CaseStep Remove(string label) => new CaseStep("Remove(" + label + ")", r =>
        {
            if (!r.Has(label)) return "歩を出せない（個体が居ない）";
            return r.Guard(() =>
            {
                KernelRemoval? x = r.Port.DoRemove(r.I(label).Id, false);
                if (x != null) r.Removals.Add((label, x));
            });
        });

        internal static readonly CaseStep DisposeKernel = new CaseStep("Dispose", r => r.Guard(() => r.Port.DoDispose()));

        internal static CaseStep Withdraw(string label) => new CaseStep("Withdraw(" + label + " の未決着の要求の 1 件目)", r =>
        {
            if (!r.Has(label) || r.I(label).PendingRequests.Count == 0) return "歩を出せない（未決着の要求が無い）";
            return r.Guard(() =>
            {
                r.Port.DoWithdraw(r.I(label).Id);
            });
        });

        internal static CaseStep Done(string label, KernelStage stage, KernelStageResult result = KernelStageResult.Succeeded)
            => new CaseStep(label + ":" + stage + "." + result, r =>
            {
                if (!r.Has(label)) return "歩を出せない（個体が居ない）";
                PendingStage? ps = r.Port.Pending.FirstOrDefault(p => p.InstanceId == r.I(label).Id && p.Stage == stage);
                if (ps == null) return "歩を出せない（その段が始まっていない）";
                return r.Guard(() => r.Port.DoComplete(ps, result));
            });

        /// <summary>始まっている段を成功で全部完了させ、効く物が無くなるまで続ける。</summary>
        internal static readonly CaseStep Drain = new CaseStep("（流す）", r =>
        {
            for (int i = 0; i < 500; i++)
            {
                PendingStage? ps = r.Port.Pending.FirstOrDefault(r.Port.IsCompletable);
                if (ps == null) return null;
                string? v = r.Guard(() => r.Port.DoComplete(ps, KernelStageResult.Succeeded));
                if (v != null) return v;
            }

            return "始まっている段を流し切れない";
        });

        /// <summary>
        /// port の受け手（効果か Initialize か段の開始）の選択を置く。個体はまだ居なくてよい。sub は SceneState か段、
        /// target は RemoveInstance が外す個体。
        /// </summary>
        internal static CaseStep React(string label, PointKind point, Choice choice, int sub = 0, string? target = null) => new CaseStep(
            "（" + label + " の " + point + "/" + sub + " の受け手が、同期に " + choice + (target == null ? "" : "(" + target + ")") + "）", r =>
            {
                r.Port.Decisions.Add(new Decision(CanonOf(r.Port.Defs, label), point, sub, choice,
                    target == null ? 0 : CanonOf(r.Port.Defs, target)));
                return null;
            });

        internal static int CanonOf(KernelDefinitions defs, string label)
        {
            string[] p = label.Split('#');
            return defs.IndexOf(p[0]) * 1000 + int.Parse(p[1]);
        }

        internal static CaseStep Expect(string text, Func<CaseRun, bool> check) => new CaseStep("期待: " + text, r =>
        {
            try
            {
                return check(r) ? null : "期待と違う: " + text;
            }
            catch (KeyNotFoundException ex)
            {
                return ex.Message;
            }
            catch (ArgumentOutOfRangeException)
            {
                return "期待と違う（記録が無い）: " + text;
            }
        });

        internal static KernelRequestOutcome NotReady(KernelCloseReason reason, bool rf = false)
            => new KernelRequestOutcome(KernelRequestOutcomeKind.NotReady, reason, rf);

        internal static bool Is(KernelRequestOutcome o, KernelRequestOutcomeKind kind, KernelCloseReason reason = KernelCloseReason.None,
            bool rf = false, bool abandoned = false)
            => o.Kind == kind && o.Reason == reason && o.ReleaseFailed == rf && o.Abandoned == abandoned;

        internal static ScenarioSpec Spec(KernelDefinitions defs)
        {
            var gens = new List<string>();
            for (int i = 0; i < defs.Count; i++) gens.Add(defs.NameOf(i) + "=9");
            return KernelScenarios.Make("case", defs, (99, 99, 99, 99, 99, 99), string.Join(" ", gens), null, null, "");
        }

        internal static ContractCase Case(string id, KernelDefinitions defs, string source, params object[] steps)
            => new ContractCase(id, Spec(defs), source, Concat(steps));

        internal const KernelStage Pre = KernelStage.PreLoad;
        internal const KernelStage Phys = KernelStage.PhysicalLoad;
        internal const KernelStage Logic = KernelStage.Logic;
        internal const KernelStage View = KernelStage.ViewIn;
        internal const KernelStage Stab = KernelStage.Stabled;

        /// <summary>PreLoad・実体・論理・表示の入口を成功で完了させる（Active まで）。</summary>
        internal static CaseStep[] ToActive(string label)
            => new[] { Done(label, Pre), Done(label, Phys), Done(label, Logic), Done(label, View) };

        /// <summary>実体のロードを終えた個体を、論理・表示・OnStabled の成功で Ready まで進める。</summary>
        internal static CaseStep[] LoadedToReady(string label)
            => new[] { Done(label, Logic), Done(label, View), Done(label, Stab) };

        internal static CaseStep[] Concat(params object[] parts)
        {
            var list = new List<CaseStep>();
            foreach (object p in parts)
            {
                if (p is CaseStep s) list.Add(s);
                else list.AddRange((CaseStep[])p);
            }

            return list.ToArray();
        }

        /// <summary>HANDOFF §5 の契約の例。期待は run の前に HANDOFF に固定した物。</summary>
        internal static List<ContractCase> All()
        {
            KernelDefinitions one = KernelScenarios.One;
            KernelDefinitions dem = KernelScenarios.Dem;
            KernelDefinitions req = KernelScenarios.Req;
            KernelDefinitions chain = KernelScenarios.Chain;
            KernelDefinitions pnkl = Defs.Of("P", "N:P:req", "K:N:req", "L:N:req");
            return new List<ContractCase>
            {
                Case("preload_cancel_runs_cleanup", one, "SceneDirectorCancellationTests.CleanupCanceledScene_CallsAfterUnLoad",
                    Add("A"), Withdraw("A#0"), Done("A#0", Pre, KernelStageResult.Canceled),
                    Expect("次に始まる段は PreLoad の出口（OnAfterUnLoaded）", r => r.LastStarted("A#0") == KernelStage.PreLoadExit
                        && r.Running("A#0", KernelStage.PreLoadExit)),
                    Done("A#0", KernelStage.PreLoadExit), Done("A#0", KernelStage.ScopeRelease),
                    Expect("A は取り下げで終わり、枠は空く", r => r.I("A#0").Ended == KernelEndReason.Withdrawn && r.SlotFree("A"))),

                Case("preload_failure_runs_cleanup", one, "SceneDirector.Unloading.cs の取消の掃除（AfterUnload → ReleaseScene → Dispose）",
                    Add("A"), Done("A#0", Pre, KernelStageResult.Failed),
                    Expect("次は PreLoad の出口", r => r.LastStarted("A#0") == KernelStage.PreLoadExit && r.Running("A#0", KernelStage.PreLoadExit)),
                    Expect("要求はまだ決着していない", r => r.Unsettled("A#0") == 1 && Is(r.Outcomes("A#0")[0], KernelRequestOutcomeKind.Pending)),
                    Drain,
                    Expect("A は失敗で終わり、要求は失敗（解放の例外なし）で決着する", r => r.I("A#0").Ended == KernelEndReason.Failed
                        && Is(r.Outcomes("A#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.Failed, false))),

                Case("load_failure_then_release_failure", one, "SceneFailureReclaimTests.ReclaimReleaseFailure_RequestsSettleWithCleanupFailure",
                    Add("A"), Done("A#0", Pre), Done("A#0", Phys), Done("A#0", Logic, KernelStageResult.Failed),
                    Expect("A は「失敗」で閉じ、要求はまだ決着していない", r => r.I("A#0").Closed == KernelCloseReason.Failed
                        && r.Unsettled("A#0") == 1),
                    Done("A#0", KernelStage.PhysicalUnload, KernelStageResult.ReleaseFailed),
                    Expect("A は ReleaseFailed で終わり、要求は「失敗」と解放の例外の両方で決着する", r => r.I("A#0").Ended == KernelEndReason.ReleaseFailed
                        && Is(r.Outcomes("A#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.Failed, true)),
                    Expect("名前 A は隔離になる", r => r.Quarantined("A")),
                    Add("A"),
                    Expect("次の Add(A) は拒否され、個体は増えない", r => !r.LastAddAccepted && r.Port.Instances.Count == 1)),

                Case("required_child_failure_fails_parent", req, "05-scene.md §5.14「Ready の前の失敗」",
                    Add("C"), Done("P#0", Pre), Done("C#0", Pre, KernelStageResult.Failed),
                    Expect("P も C も「失敗」で閉じる（P は取り下げではない）", r => r.I("P#0").Closed == KernelCloseReason.Failed
                        && r.I("C#0").Closed == KernelCloseReason.Failed),
                    Drain,
                    Expect("両方とも失敗で終わり、C を求めた要求は失敗で決着する", r => r.I("P#0").Ended == KernelEndReason.Failed
                        && r.I("C#0").Ended == KernelEndReason.Failed
                        && Is(r.Outcomes("C#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.Failed))),

                Case("rejoin_binds_under_new_parent", chain, "05-scene.md §5.14「同じ名前の次の世代」",
                    Add("L"), Remove("M#0"), Add("M"), Add("L"),
                    Expect("最後の要求は M の 2 世代目の下の L の 2 世代目を指し、L の 1 世代目は M の 1 世代目の下のまま",
                        r => r.Requests[r.Requests.Count - 1].Request.InstanceId == r.I("L#1").Id && r.ParentOf("L#1") == "M#1"
                             && r.ParentOf("L#0") == "M#0"),
                    Expect("各世代の要求は 1 件ずつ", r => r.Outcomes("L#0").Count == 1 && r.Outcomes("L#1").Count == 1
                        && r.Unsettled("L#0") == 1 && r.Unsettled("L#1") == 1),
                    Drain,
                    Expect("M の 1 世代目は外されて終わり、その下の L の 1 世代目の要求は「親が閉じた」で決着する",
                        r => r.I("M#0").Ended == KernelEndReason.Removed && r.I("L#0").Ended == KernelEndReason.ParentClosed
                             && Is(r.Outcomes("L#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.ParentClosed)),
                    Expect("M・L の 2 世代目は、古い世代が終わった後で枠を取り、Ready に達する", r => r.I("R#0").Ready && r.I("M#1").Ready && r.I("L#1").Ready
                        && r.I("M#1").SlotTakenAt > r.I("M#0").EndedAt && r.I("L#1").SlotTakenAt > r.I("L#0").EndedAt)),

                Case("tree_preload_before_physical_load", Defs.Of("P", "M:P:req", "N:P:req", "L:N:req"),
                    "SceneDirector.Loading.cs の LoadSceneBase の再帰",
                    Add("P"), Done("P#0", Pre), Done("M#0", Pre), Done("N#0", Pre),
                    Expect("P は実体のロードを始めていない（L の PreLoad は走っている）", r => !r.Started("P#0", Phys) && r.Running("L#0", Pre)),
                    Done("L#0", Pre, KernelStageResult.Failed),
                    Expect("P も失敗で閉じ、実体のロードは 1 つも始まっていない", r => r.I("P#0").Closed == KernelCloseReason.Failed
                        && r.Port.Instances.All(x => !x.StartedStages.Contains(Phys))),
                    Drain,
                    Expect("全部が終わり、実体は 1 つもロードされない", r => r.AllEnded && r.PhysicalTotal == 0
                        && r.Port.Instances.All(x => !x.StartedStages.Contains(Phys)))),

                Case("third_request_keeps_demand", one, "研究 §14 の 8",
                    Add("A"), Add("A"), Add("A"), Withdraw("A#0"), Withdraw("A#0"),
                    Expect("A は閉じず、未決着の要求は 1 件", r => !r.I("A#0").IsClosed && r.Unsettled("A#0") == 1),
                    Concat(ToActive("A#0")), Done("A#0", Stab),
                    Expect("残った要求は Ready で決着する", r => r.I("A#0").Ready
                        && Is(r.Outcomes("A#0")[2], KernelRequestOutcomeKind.Ready))),

                Case("child_end_restarts_parent", dem, "研究 §14 の 4",
                    Concat(Add("D"), ToActive("P#0"), Done("P#0", Stab), ToActive("D#0"), Done("D#0", Stab), Remove("P#0"), Drain,
                        Expect("外からの入力なしで全部の個体が終わる", r => r.AllEnded))),

                Case("quarantined_required_child", Defs.Of("P", "A:P:req", "B:P:req"), "研究 §14 の 1",
                    Add("P"), Done("P#0", Pre), Remove("P#0"), Add("P"),
                    Done("A#0", Pre, KernelStageResult.Canceled), Done("B#0", Pre, KernelStageResult.Canceled),
                    Done("A#0", KernelStage.PreLoadExit), Done("B#0", KernelStage.PreLoadExit),
                    Done("A#0", KernelStage.ScopeRelease), Done("B#0", KernelStage.ScopeRelease, KernelStageResult.ReleaseFailed),
                    Done("P#0", KernelStage.PreLoadExit), Done("P#0", KernelStage.ScopeRelease),
                    Done("P#1", Pre),
                    Expect("P の 2 世代目は「失敗」で閉じる", r => r.I("P#1").Closed == KernelCloseReason.Failed),
                    Expect("A・B の 2 世代目はどの段も始めていない", r => r.NoStageStarted("A#1") && r.NoStageStarted("B#1")),
                    Drain,
                    Expect("全部が終わる", r => r.AllEnded)),

                Case("ancestor_with_own_demand_survives", dem,
                    "SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady",
                    Concat(Add("D"), Add("P"), ToActive("P#0"), Done("D#0", Pre, KernelStageResult.Failed), Done("P#0", Stab),
                        Expect("P は Ready で閉じていない", r => r.I("P#0").Ready && !r.I("P#0").IsClosed),
                        Drain,
                        Expect("D は失敗で終わり、D の要求は失敗で決着する", r => r.I("D#0").Ended == KernelEndReason.Failed
                            && Is(r.Outcomes("D#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.Failed)))),

                Case("ondemand_child_starts_at_parent_active", dem, "研究 §8.3 の Δ6・Δ7（今の製品と違う事を意図した例）",
                    Add("D"), Done("P#0", Pre),
                    Expect("Δ7: D はどの段も始めていない", r => r.NoStageStarted("D#0")),
                    Done("P#0", Phys), Done("P#0", Logic), Done("P#0", View),
                    Expect("Δ6: P の OnStabled は始まって戻っておらず、D の PreLoad は始まっている",
                        r => r.Running("P#0", Stab) && r.Started("D#0", Pre))),

                Case("addchild_starts_at_parent_active", dem, "研究 §8.3 の Δ6、SceneDirector.Loading.cs:665-671（今の製品と違う事を意図した例）",
                    Add("P"), Done("P#0", Pre), AddChild("P#0", "D"),
                    Expect("受理され、D の個体は P の個体の下に在り、どの段も始めていない", r => r.LastAddAccepted && r.ParentOf("D#0") == "P#0"
                        && r.NoStageStarted("D#0")),
                    Done("P#0", Phys), Done("P#0", Logic), Done("P#0", View),
                    Expect("Δ6: P の OnStabled が戻る前に D の PreLoad が始まる", r => r.Running("P#0", Stab) && r.Started("D#0", Pre))),

                Case("initialize_self_remove_skips_loaded", one, "SceneDirector.Loading.cs:1554-1557、研究 §10.3（PR #309 の反例）",
                    Add("A"), Done("A#0", Pre), React("A#0", PointKind.Initialize, Choice.RemoveSelf), Done("A#0", Phys),
                    Expect("OnLoaded は始まらず、OnPreUnLoaded は走る", r => !r.I("A#0").OnLoadedStarted
                        && r.Running("A#0", KernelStage.LogicExit)),
                    Expect("A の SceneState は WaitLoadChildScene から LoadCanceled を書く", r => SeqContains(r.I("A#0").States,
                        SceneState.WaitLoadChildScene, SceneState.LoadCanceled)),
                    Drain,
                    Expect("実体の unload と PreLoad の出口を通り、LoadCanceled の次に AfterUnloading を書いて、A は「外された」で終わる",
                        r => r.Started("A#0", KernelStage.PhysicalUnload) && r.Started("A#0", KernelStage.PreLoadExit)
                             && CanceledPath(r, "A#0") && r.I("A#0").Ended == KernelEndReason.Removed
                             && Count(r, "A#0", KernelStage.LogicExit) == 1),
                    Expect("Remove の結果は外された、Add の結果は NotReady（外された）", r =>
                        r.RemovalOutcomes("A#0").Count == 1 && r.RemovalOutcomes("A#0")[0].End == KernelEndReason.Removed
                        && Is(r.Outcomes("A#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.Removed))),

                Case("added_effect_sync_remove", one, "研究 §6.3 の R3（効果の受け手からの再入）",
                    Add("A"), React("A#0", PointKind.Added, Choice.RemoveSelf), Concat(ToActive("A#0")),
                    Expect("OnStabled は始まらない", r => !r.Started("A#0", Stab)),
                    Expect("A は PreUnloading から片付けへ回る", r => SeqContains(r.I("A#0").States, SceneState.Stable, SceneState.PreUnloading)),
                    Drain,
                    Expect("A は「外された」で終わり、Add の結果は NotReady（外された）、Remove の結果は外された", r =>
                        r.I("A#0").Ended == KernelEndReason.Removed && !r.Started("A#0", Stab)
                        && Is(r.Outcomes("A#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.Removed)
                        && r.RemovalOutcomes("A#0").Count == 1 && r.RemovalOutcomes("A#0")[0].End == KernelEndReason.Removed)),

                Case("release_failed_waits_children", Defs.Of("R", "M:R:dem", "L:M:dem"),
                    "研究 §9.4 の反例 6（根でない親の解放が子の終わりより前に始まる、今の 3 相の順の形）",
                    Concat(Add("L"), ToActive("R#0"), Done("R#0", Stab), ToActive("M#0"), Done("M#0", Stab), ToActive("L#0"), Done("L#0", Stab),
                        Remove("R#0"),
                        Done("L#0", KernelStage.ViewOut), Done("L#0", KernelStage.LogicExit),
                        Done("M#0", KernelStage.ViewOut), Done("M#0", KernelStage.LogicExit),
                        Expect("M と L の実体の unload が始まる", r => r.Running("M#0", KernelStage.PhysicalUnload)
                            && r.Running("L#0", KernelStage.PhysicalUnload)),
                        Done("M#0", KernelStage.PhysicalUnload, KernelStageResult.ReleaseFailed), Done("L#0", KernelStage.PhysicalUnload),
                        Expect("M は終わっていない", r => !r.I("M#0").IsEnded),
                        Done("L#0", KernelStage.PreLoadExit), Done("L#0", KernelStage.ScopeRelease),
                        Expect("L が終わった後で、M は ReleaseFailed で終わり、名前 M は隔離になる", r => r.I("L#0").IsEnded
                            && r.I("M#0").Ended == KernelEndReason.ReleaseFailed && r.Quarantined("M")
                            && r.I("M#0").EndedAt > r.I("L#0").EndedAt),
                        Drain,
                        Expect("R も終わり、R の Remove は部分木の解放の失敗で決着する", r => r.I("R#0").IsEnded
                            && r.RemovalOutcomes("R#0").Count == 1 && r.RemovalOutcomes("R#0")[0].SubtreeReleaseFailed))),

                Case("dispose_in_state_notice_starts_nothing", one, "外部実装レビュー（ce7ac7f8）",
                    React("A#0", PointKind.State, Choice.Dispose, (int)SceneState.PreLoading), Add("A"),
                    Expect("port が始めた段は 0", r => r.Port.Instances.All(x => x.StartedStages.Count == 0)),
                    Expect("Add は受理されていて、その要求は「閉鎖」で決着する", r => r.LastAddAccepted && r.Port.Disposed
                        && Is(r.Outcomes("A#0")[0], KernelRequestOutcomeKind.Disposed))),

                Case("deferred_removes_close_from_top", pnkl, "§2.3 の「上の物だけが効く」",
                    Add("P"), Done("P#0", Pre), Done("N#0", Pre), Done("K#0", Pre), Done("L#0", Pre), Done("P#0", Phys), Done("N#0", Phys),
                    Done("K#0", Phys), LoadedToReady("K#0"), Done("L#0", Phys), LoadedToReady("L#0"),
                    Remove("L#0"), Remove("N#0"),
                    Expect("どちらもまだ閉じていない", r => !r.I("L#0").IsClosed && !r.I("N#0").IsClosed),
                    LoadedToReady("N#0"), LoadedToReady("P#0"),
                    Expect("N は「外された」、K と L は「親が閉じた」で閉じる", ClosedFromN),
                    Done("L#0", KernelStage.ViewOut), Done("L#0", KernelStage.LogicExit),
                    Expect("L の退場を完了しても、L の実体の unload は始まらない", r => !r.Started("L#0", KernelStage.PhysicalUnload)),
                    Done("K#0", KernelStage.ViewOut), Done("K#0", KernelStage.LogicExit),
                    Expect("K の退場を完了すると始まる", r => r.Running("L#0", KernelStage.PhysicalUnload)),
                    Drain,
                    Expect("N・K・L は終わり、P は残る", r => r.I("N#0").IsEnded && r.I("K#0").IsEnded && r.I("L#0").IsEnded
                        && r.I("P#0").Ready && !r.I("P#0").IsClosed),
                    Expect("L と N の Remove は 1 回ずつ決着する", RemovesOfLAndNSettledOnce)),

                Case("demand_lost_together_withdraws_all", Defs.Of("P", "A:P:dem", "B:A:dem"), "A2 の再レビュー（閉じる向きの読み違い）",
                    Add("B"), ToActive("P#0"), Done("A#0", Pre), Withdraw("B#0"),
                    Expect("P・A・B の全部が「取り下げ」で閉じる", r => r.Port.Instances.Count == 3
                        && r.Port.Instances.All(x => x.Closed == KernelCloseReason.Withdrawn)),
                    Drain,
                    Expect("全部が取り下げで終わる", r => r.Port.Instances.All(x => x.Ended == KernelEndReason.Withdrawn))),

                Case("demand_lost_in_two_branches", Defs.Of("R", "N:R:req", "M:N:dem", "L:M:inc"), "A2 の再レビュー（見る順に依る反例）",
                    Add("M"), Done("R#0", Pre), Done("N#0", Pre), Done("R#0", Phys), Done("N#0", Phys), Done("N#0", Logic), Done("N#0", View),
                    Done("M#0", Pre), Remove("L#0"), Add("L"), Withdraw("M#0"), Remove("N#0"), Add("N"), Add("L"), Withdraw("N#1"),
                    Done("L#0", Pre, KernelStageResult.Canceled), Done("L#0", KernelStage.PreLoadExit),
                    Done("L#0", KernelStage.ScopeRelease, KernelStageResult.ReleaseFailed),
                    Expect("R と、M の 1・2 世代目は、どれも「取り下げ」で閉じている", r => r.I("R#0").Closed == KernelCloseReason.Withdrawn
                        && r.I("M#0").Closed == KernelCloseReason.Withdrawn && r.I("M#1").Closed == KernelCloseReason.Withdrawn),
                    Drain,
                    Expect("全部が終わる", r => r.AllEnded)),

                Case("remove_in_ready_notice_waits_for_ancestor", pnkl, "A2 の再レビュー",
                    Add("P"), Done("P#0", Pre), Done("N#0", Pre), Done("K#0", Pre), Done("L#0", Pre), Done("P#0", Phys), Done("N#0", Phys),
                    Done("K#0", Phys), LoadedToReady("K#0"), Done("L#0", Phys), LoadedToReady("L#0"), LoadedToReady("N#0"),
                    Remove("N#0"), React("P#0", PointKind.Ready, Choice.RemoveInstance, 0, "L#0"), LoadedToReady("P#0"),
                    Expect("N は「外された」、K と L は「親が閉じた」で閉じる", ClosedFromN),
                    Drain,
                    Expect("P は残る", r => r.I("P#0").Ready && !r.I("P#0").IsClosed),
                    Expect("L と N の Remove は 1 回ずつ決着する", RemovesOfLAndNSettledOnce)),

                Case("reentry_follows_creation_order", dem, "外部計画レビュー（f2ef618c）。R7 の見る順",
                    Add("D"), Done("P#0", Pre), Done("P#0", Phys), Done("P#0", Logic),
                    React("P#0", PointKind.StageStart, Choice.SyncFail, (int)Stab), Done("P#0", View),
                    Expect("D の PreLoad が始まった回数は、前から見る中核で 0 回、後ろから見る中核で 1 回",
                        r => r.I("D#0").StartedStages.Count(s => s == Pre) == (r.Backward ? 1 : 0)),
                    Expect("P は「失敗」、D は「親が閉じた」で閉じる", r => r.I("P#0").Closed == KernelCloseReason.Failed
                        && r.I("D#0").Closed == KernelCloseReason.ParentClosed),
                    Drain,
                    Expect("全部が終わる", r => r.AllEnded)),

                Case("removed_again_after_release_failure", Defs.Of("P", "C:P:dem"), "外部計画レビュー（PR #326）。終わった世代への Remove",
                    Add("C"), ToActive("P#0"), Done("P#0", Stab), ToActive("C#0"), Done("C#0", Stab), Remove("P#0"),
                    Done("C#0", KernelStage.ViewOut), Done("C#0", KernelStage.LogicExit),
                    Done("C#0", KernelStage.PhysicalUnload, KernelStageResult.ReleaseFailed), Drain,
                    Expect("1 回目の Remove は、外された・部分木の解放の失敗で決着する", r => RemovedWithReleaseFailure(r, "P#0", 1)),
                    Add("P"), ToActive("P#1"), Done("P#1", Stab), Remove("P#0"),
                    Expect("終わった P への 2 回目の Remove も、呼んだ中で同じ結果で決着する", r => RemovedWithReleaseFailure(r, "P#0", 2)),
                    Expect("次の世代の P は Ready のままで閉じない", r => r.I("P#1").Ready && !r.I("P#1").IsClosed)),

                Case("removed_again_after_dispose", Defs.Of("P", "C:P:dem", "G:C:dem"), "外部実装レビュー（PR #326）の ①。閉鎖は親から先に終える",
                    Add("G"), ToActive("P#0"), Done("P#0", Stab), ToActive("C#0"), Done("C#0", Stab), ToActive("G#0"), Done("G#0", Stab),
                    Remove("G#0"), Done("G#0", KernelStage.ViewOut), Done("G#0", KernelStage.LogicExit),
                    Done("G#0", KernelStage.PhysicalUnload, KernelStageResult.ReleaseFailed),
                    Expect("G は解放の失敗で終わり、P はまだ外していない", r => r.I("G#0").Ended == KernelEndReason.ReleaseFailed && !r.I("P#0").IsClosed),
                    Remove("P#0"), Expect("C の ViewOut が走っている", r => r.Running("C#0", KernelStage.ViewOut)),
                    DisposeKernel,
                    Expect("P の Remove は、閉鎖・部分木の解放の失敗で決着する", r => DisposedWithReleaseFailure(r, "P#0", 1)),
                    Remove("P#0"), Remove("C#0"),
                    Expect("終わった P への 2 回目の Remove も、同じ結果で決着する", r => DisposedWithReleaseFailure(r, "P#0", 2)),
                    Expect("C への Remove も、部分木の解放の失敗を返す", r => DisposedWithReleaseFailure(r, "C#0", 1))),

                Case("parent_removed_in_child_initialize", Defs.Of("P", "D:P:dem"), "SceneDirector.Unloading.cs:101-105（ロード中の撤去は Ready まで保留し、OnPreUnLoaded は来る）",
                    Add("D"), ToActive("P#0"), Done("P#0", Stab), Done("D#0", Pre),
                    React("D#0", PointKind.Initialize, Choice.RemoveParent), Done("D#0", Phys),
                    Expect("OnLoaded は始まらず、OnPreUnLoaded が走る", r => !r.I("D#0").OnLoadedStarted && r.Running("D#0", KernelStage.LogicExit)),
                    Done("D#0", KernelStage.LogicExit), Done("D#0", KernelStage.PhysicalUnload), Done("D#0", KernelStage.PreLoadExit),
                    Expect("D が終わるまで、P の退場は始まらない", r => !r.I("D#0").IsEnded && !r.Started("P#0", KernelStage.ViewOut)),
                    Done("D#0", KernelStage.ScopeRelease),
                    Expect("D が終わって、P の退場が始まる", r => r.I("D#0").Ended == KernelEndReason.ParentClosed && r.Running("P#0", KernelStage.ViewOut)),
                    Drain,
                    Expect("D の OnPreUnLoaded は 1 回、ViewOut は 0 回", r => Count(r, "D#0", KernelStage.LogicExit) == 1
                        && Count(r, "D#0", KernelStage.ViewOut) == 0),
                    Expect("D の SceneState は LoadCanceled の次が AfterUnloading", r => CanceledPath(r, "D#0")),
                    Expect("全部が終わる", r => r.AllEnded)),

                Case("loaded_fails_after_close_no_exit", Defs.Of("P", "D:P:dem"), "SceneDirector.FailedLoadCleanup.cs:141-163（自分で例外を投げた Scene に OnPreUnLoaded は来ない）",
                    Add("D"), ToActive("P#0"), Done("P#0", Stab), Done("D#0", Pre), Done("D#0", Phys),
                    Expect("D の OnLoaded が走っている", r => r.I("D#0").OnLoadedStarted && r.Running("D#0", Logic)),
                    Remove("P#0"), Done("D#0", Logic, KernelStageResult.Failed),
                    Expect("OnPreUnLoaded を通らず、実体の unload へ進む", r => !r.Started("D#0", KernelStage.LogicExit)
                        && r.Running("D#0", KernelStage.PhysicalUnload)),
                    Done("D#0", KernelStage.PhysicalUnload), Done("D#0", KernelStage.PreLoadExit),
                    Expect("D が終わるまで、P の退場は始まらない", r => !r.I("D#0").IsEnded && !r.Started("P#0", KernelStage.ViewOut)),
                    Drain,
                    Expect("D の失敗は 1 回だけ記録し、OnPreUnLoaded は最後まで走らない", r => LateFailures(r, "D#0") == 1
                        && !r.Started("D#0", KernelStage.LogicExit)),
                    Expect("全部が終わる", r => r.AllEnded)),

                Case("viewin_detached_on_remove", one, "N13。入場の演出の途中の撤去",
                    Add("A"), Done("A#0", Pre), Done("A#0", Phys), Done("A#0", Logic), Remove("A#0"),
                    Expect("Remove の中で ViewOut が始まり、ViewIn はまだ戻っていない", r => r.Running("A#0", KernelStage.ViewOut) && r.Running("A#0", View)),
                    Done("A#0", KernelStage.ViewOut), Done("A#0", KernelStage.LogicExit), Done("A#0", KernelStage.PhysicalUnload),
                    Done("A#0", KernelStage.PreLoadExit), Done("A#0", KernelStage.ScopeRelease),
                    Expect("1 世代目は「外された」で終わる", r => r.I("A#0").Ended == KernelEndReason.Removed && r.Running("A#0", View)),
                    Add("A"), Expect("2 回目の Add は受理", r => r.LastAddAccepted && r.Has("A#1")),
                    Done("A#0", View, KernelStageResult.Failed),
                    Expect("旧い ViewIn の失敗は 1 世代目に 1 回だけ記録し、2 世代目は閉じない", r => LateFailures(r, "A#0") == 1
                        && LateFailures(r, "A#1") == 0 && !r.I("A#1").IsClosed),
                    ToActive("A#1"), Done("A#1", Stab), Expect("2 世代目は Ready", r => r.I("A#1").Ready)),

                Case("viewin_waits_for_children", req, "N13。退場の順（子が先）は変えない",
                    RemovedInParentViewIn(req),
                    Done(ChildOf(req), KernelStage.ViewOut), Done(ChildOf(req), KernelStage.LogicExit), Done(ChildOf(req), KernelStage.PhysicalUnload),
                    Done(ChildOf(req), KernelStage.PreLoadExit),
                    Expect("子が終わるまで、親の ViewOut は始まらない", r => !r.I(ChildOf(req)).IsEnded && !r.Started(ParentOf(req), KernelStage.ViewOut)),
                    Done(ChildOf(req), KernelStage.ScopeRelease),
                    Expect("子が終われば、ViewIn の戻りを待たずに始まる", r => r.I(ChildOf(req)).IsEnded && r.Running(ParentOf(req), KernelStage.ViewOut)
                        && r.Running(ParentOf(req), View)),
                    Done(ParentOf(req), View),
                    Expect("切り離した ViewIn が成功で戻っても、失敗は記録せず、ViewOut は走り続ける", r => LateFailures(r, ParentOf(req)) == 0
                        && r.Running(ParentOf(req), KernelStage.ViewOut) && r.I(ParentOf(req)).Running == KernelStage.ViewOut),
                    Drain,
                    Expect("親は「外された」で終わり、失敗の記録は無い", r => r.I(ParentOf(req)).Ended == KernelEndReason.Removed
                        && LateFailures(r, ParentOf(req)) == 0 && r.AllEnded)),

                Case("viewin_fails_before_retire", req, "O9 の決定（表示が成立しなかった View に ViewOut を出さない）",
                    RemovedInParentViewIn(req),
                    Done(ParentOf(req), View, KernelStageResult.Failed), Drain,
                    Expect("親は ViewOut を通らず、OnPreUnLoaded へ進む", r => !r.Started(ParentOf(req), KernelStage.ViewOut)
                        && Count(r, ParentOf(req), KernelStage.LogicExit) == 1),
                    Expect("失敗は 1 回だけ記録し、「外された」で終わる", r => LateFailures(r, ParentOf(req)) == 1
                        && r.I(ParentOf(req)).Ended == KernelEndReason.Removed && r.AllEnded)),

                Case("owned_child_ended_not_recreated", Defs.Of("P", "I:P:inc", "R:P:req"), "D5。終わった持ち物の子を作り直さず、待たない",
                    Add("P"), Done("P#0", Pre), Done("I#0", Pre, KernelStageResult.Failed),
                    Done("I#0", KernelStage.PreLoadExit), Done("I#0", KernelStage.ScopeRelease),
                    Expect("I は終わり、P は R の PreLoad を待っている", r => r.I("I#0").IsEnded && !r.Started("P#0", Phys) && !r.Has("I#1")),
                    Done("R#0", Pre), Expect("P の実体のロードが始まる", r => r.Running("P#0", Phys)),
                    Done("P#0", Phys), Done("R#0", Phys), LoadedToReady("R#0"), LoadedToReady("P#0"),
                    Expect("P は Ready になり、I は作り直されない", r => r.I("P#0").Ready && !r.Has("I#1"))),

                Case("separate_closure_not_awaited", Defs.Of("P", "X:P:dem", "Y:P:dem"), "D6。先に自分で閉じた枝は、別の閉鎖の仲間",
                    Add("X"), ToActive("P#0"), Done("P#0", Stab), ToActive("X#0"), Done("X#0", Stab),
                    Add("Y"), ToActive("Y#0"), Done("Y#0", Stab), Remove("Y#0"), Remove("P#0"),
                    Done("X#0", KernelStage.ViewOut), Done("X#0", KernelStage.LogicExit),
                    Expect("X は、Y の退場を待たずに実体の unload を始める", r => r.Running("X#0", KernelStage.PhysicalUnload)
                        && r.Running("Y#0", KernelStage.ViewOut)),
                    Done("X#0", KernelStage.PhysicalUnload),
                    Expect("X は、Y の実体を待たずに後始末を始める", r => r.Running("X#0", KernelStage.PreLoadExit)
                        && r.Running("Y#0", KernelStage.ViewOut)),
                    Drain, Expect("全部が終わる", r => r.AllEnded)),
            };
        }

        private static string ParentOf(KernelDefinitions pair) => pair.NameOf(0) + "#0";

        private static string ChildOf(KernelDefinitions pair) => pair.NameOf(1) + "#0";

        /// <summary>必須の子が Ready で、親が Ready の前の ViewIn の途中に、親を外した所まで。</summary>
        private static CaseStep[] RemovedInParentViewIn(KernelDefinitions pair)
        {
            string p = ParentOf(pair);
            string c = ChildOf(pair);
            return Concat(Add(pair.NameOf(0)), Done(p, Pre), Done(c, Pre), Done(p, Phys), Done(c, Phys), LoadedToReady(c), Done(p, Logic),
                Remove(p),
                Expect("子の退場が始まり、親は ViewIn の途中のまま", r => r.Running(c, KernelStage.ViewOut) && r.Running(p, View)
                    && !r.Started(p, KernelStage.ViewOut)));
        }

        private static int Count(CaseRun r, string label, KernelStage stage) => r.I(label).StartedStages.Count(s => s == stage);

        private static int LateFailures(CaseRun r, string label) => FakeKernelPort.LateFailuresOf(r.I(label));

        /// <summary>LoadCanceled の次に AfterUnloading を書き、PreUnloading・PreUnloaded を書いていない。</summary>
        private static bool CanceledPath(CaseRun r, string label)
        {
            List<SceneState> states = r.I(label).States;
            int at = states.IndexOf(SceneState.LoadCanceled);
            return at >= 0 && at + 1 < states.Count && states[at + 1] == SceneState.AfterUnloading
                   && !states.Contains(SceneState.PreUnloading) && !states.Contains(SceneState.PreUnloaded);
        }

        private static bool RemovedWithReleaseFailure(CaseRun r, string label, int count)
            => r.RemovalOutcomes(label).Count == count
               && r.RemovalOutcomes(label).All(o => o.End == KernelEndReason.Removed && o.SubtreeReleaseFailed && !o.Abandoned);

        private static bool DisposedWithReleaseFailure(CaseRun r, string label, int count)
            => r.RemovalOutcomes(label).Count == count
               && r.RemovalOutcomes(label).All(o => o.End == KernelEndReason.Disposed && o.SubtreeReleaseFailed && !o.Abandoned);

        /// <summary>
        /// 別の中核の個体・要求を渡した呼び出しは、どちらの中核の状態も変えず、効果も出さずに、例外で断る。
        /// 同じ定義を持つ 2 つの中核で、生きている個体と終わった個体の両方を渡す。
        /// </summary>
        internal static string? ForeignInstancesRejected()
        {
            var spec = Spec(Defs.Of("P", "D:P:dem"));
            var a = new CaseRun(spec, false);
            var b = new CaseRun(spec, false);
            foreach (CaseStep s in Concat(Add("P"), ToActive("P#0"), Done("P#0", Stab), Remove("P#0"), Drain, Add("P"), Done("P#1", Pre)))
            {
                string? e = s.Act(a);
                if (e != null) return s.Text + ": " + e;
            }

            KernelInstance ended = a.I("P#0").Core;
            KernelInstance live = a.I("P#1").Core;
            KernelRequest request = a.I("P#1").PendingRequests[0];
            var calls = new (string Name, Action Call)[]
            {
                ("Remove（生きている個体）", () => b.Kernel.Remove(live)),
                ("Remove（終わった個体）", () => b.Kernel.Remove(ended)),
                ("Complete", () => b.Kernel.Complete(live, Phys, KernelStageResult.Succeeded)),
                ("AddChild", () => b.Kernel.AddChild(live, "D")),
                ("Abandon", () => b.Kernel.Abandon(live)),
                ("Withdraw", () => b.Kernel.Withdraw(request)),
            };
            foreach ((string name, Action call) in calls)
            {
                string before = TextOf(a) + TextOf(b);
                try
                {
                    call();
                    return name + ": 別の中核の個体を受け付けた";
                }
                catch (ArgumentException)
                {
                }

                if (TextOf(a) + TextOf(b) != before) return name + ": 断った呼び出しが状態を変えた";
            }

            return null;
        }

        private static string TextOf(CaseRun r)
            => KernelSnapshot.Take(r.Kernel, r.Port.EndedCores()).Text + "effects=" + r.Port.EffectCount + " pending=" + r.Port.Pending.Count + "\n";

        private static bool ClosedFromN(CaseRun r)
            => r.I("N#0").Closed == KernelCloseReason.Removed && r.I("K#0").Closed == KernelCloseReason.ParentClosed
               && r.I("L#0").Closed == KernelCloseReason.ParentClosed;

        private static bool RemovesOfLAndNSettledOnce(CaseRun r)
            => r.I("L#0").AllRemovals.Count == 1 && r.RemovalOutcomes("L#0").Count == 1
               && r.I("N#0").AllRemovals.Count == 1 && r.RemovalOutcomes("N#0").Count == 1;

        private static bool SeqContains(List<SceneState> states, SceneState a, SceneState b)
        {
            for (int i = 0; i + 1 < states.Count; i++)
            {
                if (states[i] == a && states[i + 1] == b) return true;
            }

            return false;
        }

        /// <summary>前から見る中核（既定）と後ろから見る中核の両方で流す。両方が期待と合う時だけ成功。</summary>
        internal static (string? Error, List<string> Done) Run(ContractCase c)
        {
            (string? error, List<string> done) = Run(c, false);
            if (error != null) return ("前から見る中核: " + error, done);
            (error, done) = Run(c, true);
            return (error == null ? null : "後ろから見る中核: " + error, done);
        }

        private static (string? Error, List<string> Done) Run(ContractCase c, bool backward)
        {
            var run = new CaseRun(c.Spec, backward);
            var done = new List<string>();
            foreach (CaseStep s in c.Steps)
            {
                string? err;
                try
                {
                    err = s.Act(run);
                }
                catch (Exception ex) when (!(ex is OutOfMemoryException))
                {
                    err = "例外: " + ex.GetType().Name + ": " + ex.Message;
                }

                if (err != null) return (err, done);
                done.Add(s.Text);
            }

            return (null, done);
        }
    }
}
