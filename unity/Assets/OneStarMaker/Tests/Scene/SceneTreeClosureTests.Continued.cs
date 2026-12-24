#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneTreeClosureTests
    {
        [UnityTest]
        public IEnumerator ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild_Continued() => Continued.Test(async () =>
        {
            foreach (var withNecessary in new[] { false, true })
            {
                var label = withNecessary ? "P1-1 with NA grandchild" : "P1-1";
                if (withNecessary)
                {
                    Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("N", "C", LoadType.NecessaryAlways));
                }
                else
                {
                    Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                }

                var p = await StableRoot("P");
                var loadedGate = new UniTaskCompletionSource();
                var fault = new InvalidOperationException("ss2 p1-1 loaded fault");
                OnCreate("C", scene => scene.LoadedAction = async _ =>
                {
                    await loadedGate.Task;
                    throw fault;
                });
                var addC = Scenes.AddChild(p, "C");
                var c = addC.Instance!;
                await WaitAsync(label + " C in OnLoaded", () => Factory.WasCreated("C") && Factory.GetCreated("C").LoadedCalled);
                ISceneInstance? n = null;
                if (withNecessary)
                {
                    n = Director.GetCurrentInstance("N")!;
                    Assert.That(n.HasReachedReady, Is.True, label + ": N is Ready before C's OnLoaded ends (premise)");
                }

                var order = new List<string>();
                TrackEnd(c, order, "C");
                TrackEnd(p, order, "P");
                var removal = Scenes.Remove(p);
                var clean = Continued.Clean(removal, "P", "C", "N").Preserve();
                Continued.ExpectLog(false, true, LogType.Error, new Regex("a stage that returned after the close of C .*ss2 p1-1 loaded fault"));
                var atCompletion = AtCompletion(removal);
                await HoldAsync(label + " held", () => !removal.IsSettled && !Ended(c) && Director.ContainsScene("P"));

                loadedGate.TrySetResult();
                var result = await Within(atCompletion);
                Assert.That(result.Failure, Is.Null, label + ": Remove(P) completes normally");
                Assert.That(order, Is.EqualTo(new[] { "C", "P" }), label + ": C ends before P");
                Assert.That(result.Requests, Is.EqualTo(0), label + ": the child's request is settled");
                Assert.That(result.Live, Is.EqualTo(0), label + ": no live generation under P");
                Assert.That(await CaptureAsync(addC.AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), label + ": the child request fails");
                await Within(clean);
                Continued.Premise(label + ": C の OnLoaded が、P の撤去の後に投げた", loadedGate.Task.Status == UniTaskStatus.Succeeded);
                Continued.Seen("G1 G2 G4 G5", label + ": 要求が決着し、C が P より先に終わり、P の決着の時点で全部片付いている");
                Assert.That(UnloadCount("C"), Is.EqualTo(1), label + ": the child's scene is released once");
                Assert.That(UnloadCount("P"), Is.EqualTo(1), label + ": the parent's scene is released once");
                Assert.That(Director.ContainsScene("C") || Director.ContainsScene("P"), Is.False, label + ": nothing left registered");
                if (n != null)
                {
                    Assert.That(Ended(n), Is.True, label + ": N ends");
                    Assert.That(UnloadCount("N"), Is.EqualTo(1), label + ": N's scene is released once");
                    Assert.That(Director.ContainsScene("N"), Is.False, label + ": N is not registered");
                    AssertNoDrainReferences(label + " (P2)", c, p, n);
                }
                else
                {
                    AssertNoDrainReferences(label + " (P2)", c, p);
                }
            }
        });

        [UnityTest]
        public IEnumerator ParentRemove_ConsumesChildPendingUnloadOnce_Continued() => Continued.Test(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var gate = Gate("C");
            var c = Scenes.AddChild(p, "C").Instance!;
            await WaitAsync("AC9(b) C loading", () => StateIs("C", SceneState.Loading));
            await Within(Director.UnloadScene("C"));
            Continued.Replaced("AC9(b): the legacy pending unload is set", Director.HasPendingUnload("C"), true, false);

            var order = new List<string>();
            TrackEnd(c, order, "C");
            TrackEnd(p, order, "P");
            var removal = Scenes.Remove(p);
            await HoldAsync("AC9(b) held", () => !removal.IsSettled);

            gate.TrySetResult();
            await Within(Continued.Clean(removal, "P", "C"));
            Assert.That(order, Is.EqualTo(new[] { "C", "P" }));
            Assert.That(UnloadCount("C"), Is.EqualTo(1), "AC9(b): C is unloaded once");
            Continued.Replaced("CountEvents('Removed:C')", CountEvents("Removed:C"), 1, 0);
            Assert.That(CountEvents("Removed:C") + CountEvents("CancelCleanedUp:C"), Is.EqualTo(1), "G4: C の終わりは 1 回");
            Continued.Seen("G2 G4 G5", "C が P より先に終わり、P の決着の時点で片付いている");
        });

        [UnityTest]
        public IEnumerator ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent_Substitute() => Continued.Test(async () =>
        {
            Build(
                ("C", null, LoadType.OnDemand),
                ("N", "C", LoadType.NecessaryAlways),
                ("Y", "N", LoadType.OnDemand));
            var gate = Gate("C");
            var cUnload = new UniTaskCompletionSource();
            UnloadGates["C"] = cUnload;
            var nExit = new UniTaskCompletionSource();
            var nExitEntered = false;
            OnCreate("N", scene => scene.AfterUnLoadAction = () =>
            {
                nExitEntered = true;
                return nExit.Task;
            });
            using var cts = new CancellationTokenSource();
            var addC = Scenes.Add("C", cts.Token);
            await WaitAsync("F1 C loading", () => StateIs("C", SceneState.Loading));
            var c = addC.Instance!;
            var n = Director.GetCurrentInstance("N")!;
            cts.Cancel();
            Continued.Replaced("取り下げの直後の N.IsClosing（合否に入れない記録）", n.IsClosing, false, true);
            Assert.That(await CaptureAsync(addC.AsUniTask()), Is.InstanceOf<OperationCanceledException>(), "G1: C の要求が取り下げで決着");
            var ended = Continued.Clean(c.WhenEnded, "C", "N").Preserve();

            // (A) N の OnAfterUnLoaded の途中。C も N も閉じていて、まだ終わっていない。
            gate.TrySetResult();
            await WaitAsync("(A) N の OnAfterUnLoaded", () => nExitEntered);
            Continued.Premise("(A) C も N も閉じていて、終わっていない",
                c.IsClosing && n.IsClosing && !Continued.IsEnded(c) && !Continued.IsEnded(n));
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.AddChild(n, "Y").AsUniTask())), Is.EqualTo("Rejected:ParentLeaving"), "G8 (A): AddChild(N, Y)");
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.Add("Y").AsUniTask())), Is.EqualTo("Rejected:ParentLeaving"), "G8 (A): Add(Y)");
            Continued.Seen("G1 G8", "(A) 2 つの入口がどちらも ParentLeaving で拒む");

            // (B) N が終わり、C の実体の unload の途中。
            nExit.TrySetResult();
            await WaitAsync("(B) C の unload", () => UnloadCount("C") == 1);
            Continued.Premise("(B) C は閉じていて終わっていない。N は終わっている", c.IsClosing && !Continued.IsEnded(c) && Continued.IsEnded(n));
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.AddChild(n, "Y").AsUniTask())), Is.EqualTo("Rejected:ParentEnded"), "G8 (B): AddChild(N, Y)");
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.Add("Y").AsUniTask())), Is.EqualTo("Rejected:ParentLeaving"), "G8 (B): Add(Y)");
            Continued.Seen("G8", "(B) 2 つの入口がどちらも拒む");

            cUnload.TrySetResult();
            Assert.That((await Within(ended)).Reason, Is.EqualTo(SceneEndReason.Withdrawn), "C は取り下げで終わる");
            await HoldAsync("最後", () => !Director.ContainsScene("C") && !Director.ContainsScene("N") && !Director.ContainsScene("Y"));
            Assert.That(Created("Y"), Is.EqualTo(0), "G8: Y は 1 度も作られない");
            Continued.Seen("G2 G8", "C の終わりの時点で C・N が片付き、Y は作られない");
        });

        [UnityTest]
        public IEnumerator LateActiveChild_StabledAwaitsParentRemoval_Converges_Continued() => Continued.Test(async () =>
        {
            foreach (var legacy in new[] { false, true })
            {
                var label = legacy ? "AC8(c) legacy" : "AC8(c) new";
                Build(("P", null, LoadType.OnDemand), ("L", "P", LoadType.OnDemand));
                var p = await StableRoot("P");
                var pPreUnload = new UniTaskCompletionSource();
                Factory.GetCreated("P").PreUnLoadAction = () => pPreUnload.Task;
                var lGate = Gate("L");
                var hookEntered = false;
                var hookReturned = false;
                OnCreate("L", scene => scene.StabledAction = async () =>
                {
                    hookEntered = true;
                    if (legacy)
                    {
                        await Director.UnloadScene("P");
                    }
                    else
                    {
                        await Scenes.Remove(p);
                    }

                    hookReturned = true;
                });
                var addL = Scenes.AddChild(p, "L");
                var l = addL.Instance!;
                await WaitAsync(label + " L loading", () => StateIs("L", SceneState.Loading));
                var removal = Scenes.Remove(p);
                var clean = Continued.Clean(removal, "P", "L").Preserve();

                lGate.TrySetResult();
                await WaitAsync(label + " hook entered", Continued.Or(() => hookEntered, () => Continued.IsEnded(l)));
                Continued.Premise(label + ": L の OnStabled に入った", hookEntered, true, false);
                await HoldAsync(label + " hook awaiting", () => !hookReturned && !removal.IsSettled);

                pPreUnload.TrySetResult();
                await Within(removal);
                await WaitAsync(label + " hook returned", Continued.Or(() => hookReturned, () => Continued.IsEnded(l)));
                Continued.Replaced(label + ": hook の待ちが戻った", hookReturned, true, false);
                await Within(clean);
                var lEnd = await Within(l.WhenEnded);
                Assert.That(lEnd.ReachedReady, Is.False, label + ": L does not reach Ready");
                Assert.That(lEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), label);
                Assert.That(await CaptureAsync(addL.AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), label + ": L の要求が決着");
                Continued.Seen("G1 G2", label + ": 要求と撤去が決着し、L・P が片付いている");
                Assert.That(Director.LiveGenerationCount, Is.EqualTo(0), label);
            }
        });

        [UnityTest]
        public IEnumerator StuckDrain_SnapshotShowsSubtreeAndReservations_Continued() => Continued.Test(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var loadedGate = new UniTaskCompletionSource();
            OnCreate("C", scene => scene.LoadedAction = _ => loadedGate.Task);
            var addC = Scenes.AddChild(p, "C");
            await WaitAsync("AC13 C in OnLoaded", () => Factory.WasCreated("C") && Factory.GetCreated("C").LoadedCalled);
            var removal = Scenes.Remove(p);

            var snapshot = Director.CaptureDebugSnapshot();
            var pRow = Row(snapshot, "P");
            var cRow = Row(snapshot, "C");
            Assert.That(pRow.Closing, Is.True, "AC13: P is closing");
            Assert.That(pRow.SubtreeRemaining, Is.GreaterThanOrEqualTo(1), "AC13: P's subtree remaining");
            Continued.Replaced("AC13: C is reserved by the parent removal", cRow.ParentReclaim, true, false);
            Assert.That(cRow.Reserved, Is.False, "AC13: C still has demand (not the zero-demand reservation)");
            Assert.That(cRow.State, Is.EqualTo(SceneState.WaitLoadChildScene), "AC13: C's stage");

            loadedGate.TrySetResult();
            await Within(Continued.Clean(removal, "P", "C"));
            Assert.That(await CaptureAsync(addC.AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), "C の要求が決着");
            Continued.Seen("G2", "P の決着の時点で C・P が片付いている");
            var after = Director.CaptureDebugSnapshot();
            Assert.That(HasRow(after, "P") || HasRow(after, "C"), Is.False, "AC13: no rows after the drain");

            // 隔離した名前。
            var p2 = await StableRoot("P");
            var c2 = await Within(Scenes.AddChild(p2, "C"));
            Director.UnitySceneUnloadAction = id => id == "C" ? UniTask.FromException(new InvalidOperationException("ss2 ac13 release fault")) : UniTask.CompletedTask;
            LogAssert.Expect(LogType.Exception, new Regex("ss2 ac13 release fault"));
            Assert.That(await CaptureAsync(Scenes.Remove(p2).AsUniTask()), Is.InstanceOf<SceneReleaseFailedException>(), "G7: 子の解放の失敗が、親の Remove で出る");
            Assert.That((await Within(c2.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed));
            var quarantined = Row(Director.CaptureDebugSnapshot(), "C");
            Assert.That(quarantined.ReleaseFailed, Is.True, "AC13: releaseFailed on the quarantined row");
            Continued.Seen("G7", "解放の失敗が、Remove の例外・ReleaseFailed の終わり・隔離の行で出る");
        });

        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_LineageOnlyAdmission_Continued() => Continued.Test(async () =>
        {
            var display = new FakeLoadingDisplay();
            Build(display, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var pGate = Gate("P");
            var addP = Scenes.Add("P");
            var p = addP.Instance!;
            await WaitAsync("AC1(7) P loading", () => StateIs("P", SceneState.Loading));

            display.ShowGate = new UniTaskCompletionSource();
            var legacyC = Director.AddScene("C", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen).Preserve();
            await WaitAsync("AC1(7) show held", () => display.ShowCallCount == 1);
            var c = Scenes.Find("C");
            Assert.That(c, Is.Not.Null, "AC1(7): the legacy request is admitted");
            Continued.Replaced("AC1(7): admitted with Lineage only (no parent bound)", c!.Parent == null ? "null" : c.Parent.Identity, "null", "P");

            pGate.TrySetResult();
            await Within(addP);
            var createdBeforeClosing = Created("C");
            var removal = Scenes.Remove(p);
            var clean = Continued.Clean(removal, "P", "C").Preserve();
            Continued.Replaced("AC1(7): the admitted generation ends in the synchronous closing section", Ended(c), true, false);
            var showCalls = display.ShowCallCount;
            display.ShowGate.TrySetResult();
            var end = await Within(clean);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Ended(c), Is.True, "G2: P の決着の時点で C が終わっている");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
            var legacyFailure = await CaptureAsync(legacyC);
            await HoldAsync("AC1(7) nothing recreated", () => !Director.ContainsScene("P") && !Director.ContainsScene("C"));
            Continued.Replaced("AC1(7): the legacy OnDemand request ends with the legacy type for a parent that left after admission", Continued.Kind(legacyFailure), "Canceled", "none");
            Continued.Replaced("AC1(7): no factory for C", Created("C"), 0, 1);
            Assert.That(Created("C"), Is.EqualTo(createdBeforeClosing), "G8: P を閉じ始めた後に C を作らない");
            Assert.That(Created("P"), Is.EqualTo(1), "AC1(7): P is not recreated");
            Assert.That(display.ShowCallCount, Is.EqualTo(showCalls), "AC1(7): Show count unchanged");
            Assert.That(display.HideCallCount, Is.EqualTo(1), "AC1(7): the legacy request hides once");
            Continued.Seen("G1 G2 G8", "旧い Add が決着し、P の決着の時点で片付き、閉じた後に何も作り直さない");
        });
    }
}
