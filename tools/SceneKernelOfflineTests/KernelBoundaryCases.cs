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
    /// 中核と外の境目の契約の例: 受理の入力と拒否の理由、失敗の元。書き方と流し方は KernelContractCases と同じ。
    /// </summary>
    internal static class KernelBoundaryCases
    {
        private const KernelStageResult ReleaseFailed = KernelStageResult.ReleaseFailed;
        private const KernelStage Unload = KernelStage.PhysicalUnload;

        /// <summary>受理の時点で取り下げ済みの Add。</summary>
        private static CaseStep AddWithdrawn(string name) => new CaseStep("Add(" + name + "、取り下げ済み)", r => r.Guard(() =>
        {
            KernelAddResult a = r.Port.DoAdd(r.Port.Defs.IndexOf(name), false, new KernelAddInput(null, withdrawn: true));
            r.LastAddAccepted = a.Accepted;
            if (a.Accepted) r.Requests.Add((name, a.Request!));
        }));

        private static CaseStep Rejects(string text, string by, KernelRejectReason reason, Func<CaseRun, KernelAddResult> call)
            => new CaseStep("期待: " + text + " は " + reason + "（" + by + "）で拒否", r =>
            {
                int before = r.Port.Instances.Count;
                KernelAddResult a = default;
                string? error = r.Guard(() => a = call(r));
                if (error != null) return error;
                string got = a.RejectedBy < 0 ? "-" : r.Port.Defs.NameOf(a.RejectedBy);
                if (a.Accepted || a.Rejection != reason || got != by) return "期待と違う: " + (a.Accepted ? "受理" : a.Rejection + "（" + got + "）");
                return r.Port.Instances.Count == before ? null : "拒否した Add が個体を作った";
            });

        private static CaseStep AddRejects(string name, KernelRejectReason reason, string by)
            => Rejects("Add(" + name + ")", by, reason, r => r.Port.DoAdd(r.Port.Defs.IndexOf(name), false));

        private static CaseStep AddChildRejects(string parent, string name, KernelRejectReason reason, string by)
            => Rejects("AddChild(" + parent + ", " + name + ")", by, reason, r => r.Port.DoAddChild(r.I(parent).Id, r.Port.Defs.IndexOf(name), false));

        private static CaseStep[] ToReady(string label) => Concat(ToActive(label), Done(label, Stab));

        /// <summary>表示と論理の退場を終える。</summary>
        private static CaseStep[] Retire(string label) => new[] { Done(label, KernelStage.ViewOut), Done(label, KernelStage.LogicExit) };

        private static CaseStep Origin(string label, string expected)
            => Expect(label + " の失敗の元は " + expected, r => r.I(label).FailureOrigin == expected);

        internal static List<ContractCase> All()
        {
            KernelDefinitions dem = KernelScenarios.Dem;
            KernelDefinitions tree = Defs.Of("R", "M:R:dem", "P:M:dem", "C:P:dem");
            CaseStep[] treeReady = Concat(Add("P"), ToReady("R#0"), ToReady("M#0"), ToReady("P#0"));
            return new List<ContractCase>
            {
                Case("add_already_withdrawn", dem, "SceneDirector.Instances.cs の Admit（取り消し済みの token）",
                    AddWithdrawn("D"),
                    Expect("受理し、その場で取り下げで決着する", r => r.LastAddAccepted && Is(r.Outcomes("D#0")[0], KernelRequestOutcomeKind.Withdrawn)),
                    Expect("作った P と D は、段を 1 つも始めずに取り下げで終わる", r => r.AllEnded && r.Port.Instances.Count == 2
                        && r.Port.Instances.All(x => x.Ended == KernelEndReason.Withdrawn && x.StartedStages.Count == 0)),
                    Add("P"), AddWithdrawn("P"),
                    Expect("ロード中の個体への合流は、その要求だけが取り下げになる", r => !r.I("P#1").IsClosed && r.Unsettled("P#1") == 1
                        && Is(r.Outcomes("P#1")[1], KernelRequestOutcomeKind.Withdrawn)),
                    ToReady("P#1"), AddWithdrawn("P"),
                    Expect("Ready の個体への合流は Ready", r => Is(r.Outcomes("P#1")[2], KernelRequestOutcomeKind.Ready) && r.Port.Instances.Count == 3)),

                // ── 拒否の理由が重なる時の順（指した親の解放の失敗 → 指した親の終わり → 近い祖先から順に、解放の失敗・離脱） ──
                Case("reject_parent_release_failed_first", tree, "SceneDirector.TreeClosure.cs の CanAttachUnder",
                    treeReady, Add("C"), ToReady("C#0"), Remove("R#0"), Retire("C#0"), Retire("P#0"), Retire("M#0"),
                    Done("P#0", Unload, ReleaseFailed),
                    Expect("P は解放に失敗したが、まだ終わっていない", r => !r.I("P#0").IsEnded && r.I("M#0").IsClosed),
                    AddChildRejects("P#0", "C", KernelRejectReason.ReleaseFailed, "P"),
                    Drain,
                    Expect("P は ReleaseFailed で終わった", r => r.I("P#0").Ended == KernelEndReason.ReleaseFailed),
                    AddChildRejects("P#0", "C", KernelRejectReason.ReleaseFailed, "P")),

                Case("reject_parent_ended_before_ancestors", tree, "SceneDirector.TreeClosure.cs の CanAttachUnder",
                    treeReady, Remove("R#0"), Retire("P#0"), Retire("M#0"), Done("M#0", Unload, ReleaseFailed), Done("P#0", Unload),
                    Done("P#0", KernelStage.PreLoadExit), Done("P#0", KernelStage.ScopeRelease),
                    Expect("P は普通に終わり、祖先の M は解放に失敗し、R は離脱の途中", r => r.I("P#0").Ended == KernelEndReason.ParentClosed
                        && r.Quarantined("M") && r.I("R#0").IsClosed && !r.I("R#0").IsEnded),
                    AddChildRejects("P#0", "C", KernelRejectReason.ParentEnded, "P")),

                Case("reject_nearest_ancestor_first", tree, "SceneDirector.TreeClosure.cs の CanAttachUnder、SceneDirector.Instances.cs の ResolveNameOnlyParent",
                    treeReady, Remove("R#0"), Retire("P#0"), Retire("M#0"), Done("M#0", Unload, ReleaseFailed),
                    Expect("P は離脱の途中、M は解放に失敗、R は離脱の途中", r => !r.I("P#0").IsEnded && !r.I("M#0").IsEnded && !r.I("R#0").IsEnded),
                    AddChildRejects("P#0", "C", KernelRejectReason.ParentLeaving, "P"),
                    AddRejects("C", KernelRejectReason.ParentLeaving, "P"),
                    AddChildRejects("M#0", "P", KernelRejectReason.ReleaseFailed, "M"),
                    AddRejects("P", KernelRejectReason.ReleaseFailed, "M"),
                    AddRejects("M", KernelRejectReason.ReleaseFailed, "M")),

                Case("reject_deferred_ancestor", Defs.Of("R", "M:R:req", "P:M:dem", "C:P:dem"), "§2.3 の遅らせた Remove",
                    Add("R"), Done("R#0", Pre), Done("M#0", Pre), Done("R#0", Phys), Done("M#0", Phys), LoadedToReady("M#0"),
                    Add("P"), ToReady("P#0"), Remove("M#0"),
                    Expect("M の Remove は遅れていて、P は閉じていない", r => !r.I("M#0").IsClosed && !r.I("P#0").IsClosed),
                    AddChildRejects("P#0", "C", KernelRejectReason.ParentLeaving, "M"),
                    AddRejects("C", KernelRejectReason.ParentLeaving, "M")),

                Case("reject_own_name_before_ancestors", tree, "SceneDirector.Instances.cs の Admit（名前だけの Add は、対象の名前の隔離を先に見る）",
                    treeReady, Remove("P#0"), Retire("P#0"), Done("P#0", Unload, ReleaseFailed), Remove("R#0"),
                    Expect("P の名前は隔離され、M は離脱の途中", r => r.I("P#0").IsEnded && r.Quarantined("P") && r.I("M#0").IsClosed),
                    AddRejects("P", KernelRejectReason.ReleaseFailed, "P"),
                    AddChildRejects("M#0", "P", KernelRejectReason.ParentLeaving, "M")),

                Case("reject_outside_the_tree", dem, "境目の語彙",
                    Rejects("定義に無い名前の Add", "-", KernelRejectReason.NotDefined, r => r.Kernel.Add("無い名前")),
                    Add("P"), AddChildRejects("P#0", "P", KernelRejectReason.NotChildOfParent, "P"),
                    Abandon("P#0"), AddRejects("P", KernelRejectReason.Abandoned, "P"), AddRejects("D", KernelRejectReason.Abandoned, "P"),
                    DisposeKernel, AddRejects("P", KernelRejectReason.Disposed, "-")),

                // ── 失敗の元 ──
                Case("failure_origin_is_the_first_failure", Defs.Of("P", "N:P:req", "K:N:req", "I:N:inc"), "05-scene.md §5.14「Ready の前の失敗」",
                    Add("P"), Done("P#0", Pre), Done("N#0", Pre), Done("K#0", Pre, KernelStageResult.Failed),
                    Origin("K#0", "K#0/PreLoad"), Origin("N#0", "K#0/PreLoad"), Origin("P#0", "K#0/PreLoad"),
                    Expect("巻き込まれた I は「親が閉じた」で、失敗の元を持たない", r => r.I("I#0").Closed == KernelCloseReason.ParentClosed
                        && r.I("I#0").FailureOrigin == null),
                    Drain, Expect("全部が終わる", r => r.AllEnded)),

                Case("failure_origin_without_stage", Defs.Of("P", "A:P:req", "B:P:req"), "隔離された名前の子は、段を始めずに失敗する",
                    Add("P"), Done("P#0", Pre), Remove("P#0"), Add("P"),
                    Done("A#0", Pre, KernelStageResult.Canceled), Done("B#0", Pre, KernelStageResult.Canceled),
                    Done("A#0", KernelStage.PreLoadExit), Done("B#0", KernelStage.PreLoadExit),
                    Done("A#0", KernelStage.ScopeRelease, ReleaseFailed), Done("B#0", KernelStage.ScopeRelease, ReleaseFailed),
                    Done("P#0", KernelStage.PreLoadExit), Done("P#0", KernelStage.ScopeRelease), Done("P#1", Pre),
                    Origin("A#1", "A#1/None"), Origin("B#1", "B#1/None"),
                    Origin("P#1", "A#1/None"), // 2 つ同時なら、先に作った方（見る順に依らない）
                    Drain, Expect("全部が終わる", r => r.AllEnded)),
            };
        }

        private static CaseStep Abandon(string label) => new CaseStep("Abandon(" + label + ")", r => r.Guard(() => r.Port.DoAbandon(r.I(label).Id, false)));

        /// <summary>
        /// Add の値は、その Add の要求と、その Add が作った個体の全部（祖先を含む）に付く。合流した既存の個体と、定義の持ち物の子には付かない。
        /// </summary>
        internal static string? TagMarksWhatTheAddCreated()
        {
            var run = new CaseRun(Spec(Defs.Of("P", "N:P:req", "M:P:dem", "L:M:dem", "K:M:dem")), false);
            var first = new object();
            var second = new object();
            KernelRequest l = run.Kernel.Add("L", new KernelAddInput(first)).Request!;
            KernelInstance m = l.Instance.Parent!;
            KernelInstance p = m.Parent!;
            KernelRequest k = run.Kernel.AddChild(m, "K", new KernelAddInput(second)).Request!;
            KernelRequest joined = run.Kernel.Add("M", new KernelAddInput(second)).Request!;
            run.Port.DoComplete(run.Port.Pending.Single(), KernelStageResult.Succeeded);
            KernelInstance n = run.I("N#0").Core;
            bool Marks(KernelInstance x, object? tag, bool isTarget) => ReferenceEquals(x.Tag, tag) && x.TagIsForThis == isTarget;
            if (!Marks(l.Instance, first, true) || !Marks(m, first, false) || !Marks(p, first, false)) return "最初の Add の値が、作った個体に付いていない";
            if (!Marks(k.Instance, second, true)) return "2 つ目の Add の値が、対象の個体に付いていない";
            if (joined.Instance != m || !Marks(m, first, false)) return "合流した Add の値が、既存の個体に付いた";
            if (!Marks(n, null, false)) return "定義の持ち物の子に、Add の値が付いた";
            if (l.Tag != first || k.Tag != second || joined.Tag != second) return "要求に、Add の値が付いていない";
            if (run.Kernel.Find(l.Instance.Name) != l.Instance || run.Kernel.Find(-1) != null) return "Find が、名前の最新の個体を返さない";
            return null;
        }
    }
}
