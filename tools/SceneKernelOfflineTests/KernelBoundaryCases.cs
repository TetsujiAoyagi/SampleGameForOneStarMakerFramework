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
        private const KernelStage Create = KernelStage.ScopeCreate;
        private const KernelStageResult Acquired = KernelStageResult.FailedAfterAcquire;

        /// <summary>次からの ScopeCreate を、この名前だけ保留する（null なら全部を開始の中で終える）。</summary>
        private static CaseStep HoldCreate(string? name) => new CaseStep("ScopeCreate を保留: " + (name ?? "無し"), r =>
        {
            r.Port.HeldScopeCreate = name == null ? -1 : r.Port.Defs.IndexOf(name);
            return null;
        });

        private static int Count(CaseRun r, string label, KernelStage stage) => r.I(label).StartedStages.Count(x => x == stage);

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

        private static bool OwnCancelFailed(CaseRun r, string label, int request)
            => r.I(label).Ended == KernelEndReason.Failed
                && Is(r.Outcomes(label)[request], KernelRequestOutcomeKind.NotReady, KernelCloseReason.Failed, false);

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

                // ── 取消を頼まれていない個体の hook が、自分で取消の例外を投げる（祖先を作った要求は、もう居ない） ──
                Case("own_cancel_after_creator_withdrawn", dem, "SCENE_SYSTEM_PROGRAM.md §9 の取り残される祖先",
                    Add("D"), Add("P"), Withdraw("D#0"), Done("P#0", Pre, KernelStageResult.Canceled),
                    Expect("P は失敗で閉じ、片付けに入る", r => r.I("P#0").Closed == KernelCloseReason.Failed
                        && r.Running("P#0", KernelStage.PreLoadExit)),
                    Drain,
                    Expect("P への要求は失敗で決着し、何も残らない", r => OwnCancelFailed(r, "P#0", 0) && r.AllEnded && r.SlotFree("P")),
                    Add("P"), ToReady("P#1"),
                    Expect("次の Add は Ready", r => Is(r.Outcomes("P#1")[0], KernelRequestOutcomeKind.Ready))),

                Case("own_cancel_after_creator_removed", dem, "同上（作った要求の個体を Remove で外す）",
                    Add("D"), Add("P"), Remove("D#0"), Done("P#0", Pre, KernelStageResult.Canceled), Drain,
                    Expect("P への要求は失敗で決着し、何も残らない", r => OwnCancelFailed(r, "P#0", 0) && r.AllEnded && r.SlotFree("P")),
                    Add("P"), ToReady("P#1"),
                    Expect("次の Add は Ready", r => Is(r.Outcomes("P#1")[0], KernelRequestOutcomeKind.Ready))),

                Case("own_cancel_reaches_joined_child", Defs.Of("P", "C:P:dem", "D:P:dem"), "StartupSceneRequestsTests の、作った要求が取り下げられた祖先",
                    Add("D"), Add("P"), Add("C"), Withdraw("D#0"), Done("P#0", Pre, KernelStageResult.Canceled), Drain,
                    Expect("P への要求も、P の下で待つ C への要求も決着し、何も残らない", r => OwnCancelFailed(r, "P#0", 0)
                        && Is(r.Outcomes("C#0")[0], KernelRequestOutcomeKind.NotReady, KernelCloseReason.ParentClosed) && r.AllEnded && r.SlotFree("P"))),

                // 対照: P を求める者が居なければ、P は取り下げで閉じていて、同じ例外は頼まれた取消である。
                Case("requested_cancel_is_not_a_failure", dem, "同上（P への要求が無い）",
                    Add("D"), Withdraw("D#0"), Done("P#0", Pre, KernelStageResult.Canceled), Drain,
                    Expect("P は取り下げで終わる", r => r.I("P#0").Ended == KernelEndReason.Withdrawn && r.AllEnded && r.SlotFree("P"))),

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

                // ── scope の生成と、確保した後の失敗 ──
                Case("scope_create_fails", dem, "SceneDirector.Loading.cs の scope の生成の catch",
                    HoldCreate("D"), Add("D"), ToReady("P#0"), Done("D#0", Create, KernelStageResult.Failed),
                    Origin("D#0", "D#0/ScopeCreate"),
                    Done("D#0", KernelStage.ScopeRelease),
                    Expect("D は失敗で終わり、ScopeRelease が 1 回、PreLoad は出入りとも 0 回、名前は空く", r => r.I("D#0").Ended == KernelEndReason.Failed
                        && Count(r, "D#0", KernelStage.ScopeRelease) == 1 && !r.Started("D#0", Pre) && !r.Started("D#0", KernelStage.PreLoadExit)
                        && r.SlotFree("D") && !r.Quarantined("D")),
                    HoldCreate(null), Add("D"), ToReady("D#1")),

                Case("scope_create_fails_and_release_fails", Defs.Of("A"), "確保した物を返せない時の隔離",
                    HoldCreate("A"), Add("A"), Done("A#0", Create, KernelStageResult.Failed), Done("A#0", KernelStage.ScopeRelease, ReleaseFailed),
                    Expect("隔離で終わる", r => r.I("A#0").Ended == KernelEndReason.ReleaseFailed && r.Quarantined("A")),
                    AddRejects("A", KernelRejectReason.ReleaseFailed, "A")),

                Case("dispose_during_scope_create", dem, "factory の中の Dispose",
                    HoldCreate("D"), Add("D"), ToReady("P#0"), DisposeKernel,
                    Expect("生成の途中の個体にも、残った scope の知らせが届く", r => r.AllEnded && r.Port.Instances.Count == 2),
                    Done("D#0", Create), Expect("戻った生成は、何も始めない", r => !r.Started("D#0", Pre))),

                Case("physical_failed_after_acquire", Defs.Of("P", "A:P:req"), "実体は読めたが、有効にする所で失敗した",
                    Add("P"), Done("P#0", Pre), Done("A#0", Pre), Done("P#0", Phys), Done("A#0", Phys, Acquired),
                    Origin("P#0", "A#0/PhysicalLoad"),
                    Drain,
                    Expect("A の実体は 1 回だけ返され、全部が終わる", r => r.AllEnded && Count(r, "A#0", Unload) == 1 && !r.Quarantined("A")
                        && r.I("A#0").Ended == KernelEndReason.Failed)),

                Case("physical_failed_after_acquire_closed", dem, "閉じた後に戻った、確保した後の失敗",
                    Add("D"), ToReady("P#0"), Done("D#0", Pre), Remove("P#0"), Done("D#0", Phys, Acquired),
                    Expect("D の実体の返却が始まる", r => r.Running("D#0", Unload)),
                    Drain, Expect("全部が終わる", r => r.AllEnded && Count(r, "D#0", Unload) == 1)),

                Case("physical_failed_after_acquire_unload_fails", dem, "確保した後の失敗と、返却の失敗",
                    Add("D"), ToReady("P#0"), Done("D#0", Pre), Remove("P#0"), Done("D#0", Phys, Acquired), Done("D#0", Unload, ReleaseFailed),
                    Expect("D は隔離で終わり、残った scope の知らせが 1 回届く", r => r.I("D#0").Ended == KernelEndReason.ReleaseFailed && r.Quarantined("D")),
                    Drain,
                    Expect("上の撤去の結果に、解放の失敗が載る", r => r.RemovalOutcomes("P#0").Single().SubtreeReleaseFailed),
                    AddRejects("D", KernelRejectReason.ReleaseFailed, "D")),

                // 途中の個体（根でない）の後始末が、子の終わりを待つ。
                Case("cleanup_waits_for_children", Defs.Of("R", "M:R:dem", "L:M:dem"), "I5",
                    Add("L"), ToReady("R#0"), ToReady("M#0"), ToReady("L#0"), Remove("R#0"), Retire("L#0"), Retire("M#0"),
                    Done("L#0", Unload), Done("M#0", Unload),
                    Expect("M の後始末は、L の終わりを待つ", r => r.Running("L#0", KernelStage.PreLoadExit) && !r.Started("M#0", KernelStage.PreLoadExit)),
                    Done("L#0", KernelStage.PreLoadExit),
                    Expect("L の asset の返却の間も待つ", r => r.Running("L#0", KernelStage.ScopeRelease) && !r.Started("M#0", KernelStage.PreLoadExit)),
                    Done("L#0", KernelStage.ScopeRelease),
                    Expect("L が終われば始まる", r => r.I("L#0").IsEnded && r.Running("M#0", KernelStage.PreLoadExit)),
                    Drain, Expect("全部が終わる", r => r.AllEnded)),

                // ── 閉鎖 ──
                Case("dispose_in_ready_notice_keeps_ready", Defs.Of("A", "B"), "SceneDirector.cs の Dispose（Ready に固定済みの要求は Ready のまま）",
                    Add("B"), ToActive("B#0"), Add("A"), Add("A"), ToActive("A#0"),
                    React("A#0", PointKind.Ready, Choice.Dispose), Done("A#0", Stab),
                    Expect("2 本とも Ready で決着している", r => r.Outcomes("A#0").Count == 2
                        && r.Outcomes("A#0").All(o => Is(o, KernelRequestOutcomeKind.Ready))),
                    Expect("B の要求は閉鎖で決着し、全部が終わる", r => Is(r.Outcomes("B#0")[0], KernelRequestOutcomeKind.Disposed) && r.AllEnded)),

                Case("dispose_with_undelivered_removal", Defs.Of("A", "C"), "閉鎖の前に列に在った撤去の決着",
                    Add("C"), Remove("C#0"), Drain, Expect("C は終わった", r => r.I("C#0").IsEnded),
                    Add("A"), Done("A#0", Pre), Done("A#0", Phys), Done("A#0", Logic),
                    React("A#0", PointKind.State, Choice.RemoveInstance, (int)SceneState.Stable, "C#0"),
                    React("A#0", PointKind.Added, Choice.Dispose), Done("A#0", View),
                    Expect("C への 2 回目の Remove は、閉鎖の前の値（外された）で決着する", r => r.RemovalOutcomes("C#0").Count == 2
                        && r.RemovalOutcomes("C#0").All(o => o.End == KernelEndReason.Removed)),
                    Expect("A の要求は閉鎖で決着する", r => Is(r.Outcomes("A#0")[0], KernelRequestOutcomeKind.Disposed))),
            };
        }

        /// <summary>
        /// 閉鎖の事実を書いてから知らせ終えるまでの入れ子の API は、段も始めず、効果も渡さない。その後、残った scope が先に全部届く。
        /// </summary>
        internal static string? ClosedFactsStopEverything()
        {
            var run = new CaseRun(Spec(Defs.Of("A", "B", "C")), false);
            foreach (CaseStep s in Concat(Add("C"), Remove("C#0"), Drain, Add("A"), Add("B"), Done("B#0", Pre), Remove("A#0")))
            {
                string? e = s.Act(run);
                if (e != null) return s.Text + ": " + e;
            }

            FakeKernelPort port = run.Port;
            KernelInstance a = run.I("A#0").Core;
            port.Disposed = true;
            port.DisposedInThisStep = true;
            if (!run.Kernel.BeginDispose()) return "最初の閉鎖が偽を返した";
            int effects = port.EffectCount;
            run.Kernel.Complete(a, Pre, KernelStageResult.Canceled);
            run.Kernel.Complete(run.I("B#0").Core, Phys, KernelStageResult.Succeeded);
            if (run.Kernel.Add("A").Rejection != KernelRejectReason.Disposed) return "閉鎖の事実の後の Add を受理した";
            KernelRemoval again = run.Kernel.Remove(run.I("C#0").Core);
            if (!again.IsSettled) return "終わった個体への Remove が、その場で決着しない";
            run.Kernel.Continue();
            if (run.Kernel.BeginDispose()) return "2 回目の閉鎖が真を返した";
            if (port.EffectCount != effects) return "知らせ終える前の入れ子の API が、効果を渡した";
            run.Kernel.FinishDispose();
            if (port.EffectCount == effects) return "閉鎖の後半が、何も渡さない";
            string? violation = run.Violation();
            if (violation != null) return violation;
            return run.AllEnded && port.Instances.All(x => x.PendingRemovals.Count == 0 && x.PendingRequests.Count == 0) ? null : "決着していない待ち手が残った";
        }

        // ── 上限と、port の例外 ──

        /// <summary>段を開始の中で終える port。続きを頼まれた回数を数え、名指しの段の開始で 1 回だけ投げる。</summary>
        private sealed class CountingPort : IKernelPort
        {
            internal SceneKernel Kernel = null!;
            internal int Continues;
            internal KernelStage ThrowAt;
            /// <summary>この段の開始の中で中核を閉鎖する。</summary>
            internal KernelStage DisposeAt;
            internal int ScopesLeft;
            internal readonly List<KernelStage> Started = new List<KernelStage>();

            public void StartStage(KernelInstance instance, KernelStage stage)
            {
                Started.Add(stage);
                if (stage == ThrowAt)
                {
                    ThrowAt = KernelStage.None;
                    throw new InvalidOperationException("port の例外");
                }

                if (stage == DisposeAt) Kernel.Dispose();
                Kernel.Complete(instance, stage, KernelStageResult.Succeeded);
            }

            public void RequestCancel(KernelInstance instance, KernelStage stage)
            {
            }

            public void Receive(in KernelEffect effect)
            {
                if (effect.Kind == KernelEffectKind.ScopeLeftBehind) ScopesLeft++;
            }

            public void ContinueLater() => Continues++;
        }

        private static (SceneKernel, CountingPort) NewCounting(KernelDefinitions defs)
        {
            var port = new CountingPort();
            port.Kernel = new SceneKernel(defs, port);
            return (port.Kernel, port);
        }

        /// <summary>1 回の上限を越える撤去と Add は、待ち手を返して戻り、Continue で終わる。偽の port は、頼まれただけで違反にする。</summary>
        internal static string? OverLimitContinues()
        {
            // 1,333 個体（根・36 の枝・枝ごとに 36 の葉）。1 つの親に並べると、兄弟どうしの見直しで検査だけが遅くなる。
            const int width = 36;
            var names = new List<string> { "P" };
            for (int b = 0; b < width; b++)
            {
                names.Add("B" + b + ":P:req");
                for (int i = 0; i < width; i++) names.Add("L" + b + "_" + i + ":B" + b + ":req");
            }

            (SceneKernel kernel, CountingPort port) = NewCounting(Defs.Of(names.ToArray()));
            KernelRequest? request = kernel.Add(0).Request;
            if (request == null || request.IsSettled || port.Continues != 1) return "1,333 個体の Add が、待ち手を返して続きを 1 回頼まない: " + port.Continues;
            for (int i = 0; i < 100 && !request.IsSettled; i++) kernel.Continue();
            if (!request.IsSettled || request.Outcome.Kind != KernelRequestOutcomeKind.Ready) return "続きで Add が Ready にならない";

            int asked = port.Continues;
            KernelRemoval removal = kernel.Remove(kernel.Find(0)!);
            if (removal.IsSettled || port.Continues != asked + 1) return "1,333 個体の撤去が、待ち手を返して続きを 1 回頼まない";
            for (int i = 0; i < 100 && !removal.IsSettled; i++) kernel.Continue();
            if (!removal.IsSettled || removal.Outcome.End != KernelEndReason.Removed || kernel.Instances.Count != 0) return "続きで撤去が終わらない";
            asked = port.Continues;
            kernel.Continue();
            if (port.Continues != asked) return "仕事の無い続きが、また続きを頼んだ";

            var fake = new CaseRun(Spec(Defs.Of("A")), false);
            fake.Port.ContinueLater();
            return fake.Port.Violations.Count == 1 ? null : "偽の port が、続きを頼まれた事を違反にしない";
        }

        /// <summary>port が段の開始で投げても、同じ段は 2 回始まらず、後から返した完了で先へ進む。</summary>
        internal static string? PortExceptionDoesNotRestart()
        {
            (SceneKernel kernel, CountingPort port) = NewCounting(Defs.Of("A"));
            port.ThrowAt = KernelStage.PreLoad;
            try
            {
                kernel.Add("A");
                return "port の例外が、呼び手に届かない";
            }
            catch (InvalidOperationException)
            {
            }

            kernel.Continue();
            if (port.Started.Count(x => x == KernelStage.PreLoad) != 1) return "同じ段が 2 回始まった";
            KernelInstance a = kernel.Find(0)!;
            kernel.Complete(a, KernelStage.PreLoad, KernelStageResult.Succeeded);
            return a.Ready && port.Started.Count(x => x == KernelStage.PreLoad) == 1 ? null : "投げた段の完了の後に進まない";
        }

        /// <summary>生成の中から閉鎖しても、残った scope の知らせが 1 回届き、要求は閉鎖で決着し、次の段は始まらない。</summary>
        internal static string? DisposeInsideScopeCreate()
        {
            (SceneKernel kernel, CountingPort port) = NewCounting(Defs.Of("A"));
            port.DisposeAt = Create;
            KernelRequest? request = kernel.Add("A").Request;
            if (request == null || !request.IsSettled || request.Outcome.Kind != KernelRequestOutcomeKind.Disposed) return "要求が閉鎖で決着しない";
            return port.ScopesLeft == 1 && port.Started.Count == 1 ? null : "知らせ " + port.ScopesLeft + " 回、始めた段 " + port.Started.Count;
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
