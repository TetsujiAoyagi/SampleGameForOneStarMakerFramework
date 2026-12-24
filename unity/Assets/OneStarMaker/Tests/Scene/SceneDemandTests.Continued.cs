#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneDemandTests
    {
        [UnityTest]
        public IEnumerator PendingUnload_ConsumedAtReady_AutoCreatedAncestor_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("S", null, LoadType.OnDemand), ("C", "S", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["S"] = gate;
            var request = Scenes.Add("C");
            await WaitAsync("AC6-c S loading", () => StateIs("S", SceneState.Loading));
            var ancestor = Director.GetCurrentInstance("S")!;
            var removal = Continued.Clean(Scenes.Remove(ancestor), "S", "C");
            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Continued.Seen("G2", "S の Remove の決着で S・C が片付いている");
            Continued.Replaced("AC6-c: removed at its Ready", end.ReachedReady, true, false);
            var failure = await CaptureAsync(request.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>());
            Assert.That(((SceneNotReadyException)failure!).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC6-c: the descendant is ParentRemoved");
            Continued.Seen("G1", "C の要求が ParentRemoved で決着");
            Assert.That(Director.ContainsScene("S") || Director.ContainsScene("C"), Is.False);
        });

        [UnityTest]
        public IEnumerator PendingUnload_ConsumedAtReady_IncrementalChild_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["I"] = gate;
            await Within(Scenes.Add("P"));
            await WaitAsync("AC6-a I loading", () => StateIs("I", SceneState.Loading));
            var child = Director.GetCurrentInstance("I")!;
            var removal = Continued.Clean(Scenes.Remove(child), "I");
            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Continued.Seen("G2", "I の Remove の決着で I が片付いている");
            Continued.Replaced("AC6-a: removed at its Ready", end.ReachedReady, true, false);
            Assert.That(Director.ContainsScene("I"), Is.False);
            Assert.That(Director.HasPendingUnload("I"), Is.False);
            Assert.That(Director.IsSceneStable("P"), Is.True);
        });

        [UnityTest]
        public IEnumerator RemoveLoading_AfterPoNR_WaitsEnded_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var request = Scenes.Add("Solo");
            await WaitAsync("AC10-b loading", () => StateIs("Solo", SceneState.Loading));
            var removal = Continued.Clean(Scenes.Remove(request.Instance!), "Solo").Preserve();
            var waiting = removal;
            await HoldAsync("AC10-b waits Ready and removal", () => waiting.Status == UniTaskStatus.Pending);
            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Continued.Seen("G2", "Solo の Remove の決着で Solo が片付いている");
            Continued.Replaced("end.ReachedReady", end.ReachedReady, true, false);
            Continued.Replaced("AC10-b: the request is Ready (T9)", Continued.Kind(await CaptureAsync(request.AsUniTask())), "none", "NotReady:Removed");
            Continued.Seen("G1", "要求が決着");
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        [UnityTest]
        public IEnumerator ReservedAncestor_NameOnlyChildAdd_LiftsReservation_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = gate;
            using var cts = new CancellationTokenSource();
            var parent = Scenes.Add("P", cts.Token);
            await WaitAsync("T4 P loading", () => StateIs("P", SceneState.Loading));
            cts.Cancel();
            Assert.That(await CaptureAsync(parent.AsUniTask()), Is.InstanceOf<OperationCanceledException>());

            string? leftAtEnd = null;
            async UniTaskVoid ReadAtEnd()
            {
                await parent.Instance!.WhenEnded;
                leftAtEnd = Continued.Left("P");
            }
            
            ReadAtEnd().Forget();
            var child = Scenes.Add("C");
            gate.TrySetResult();
            var (c, rejected) = await Continued.Catch(Within(child));
            var p = parent.Instance!;
            Continued.Replaced("T4: C の Add の決着", Continued.Kind(rejected), "none", "Rejected:ParentLeaving");
            Continued.Seen("G1", "P と C の要求が決着（取り下げ／受理して Ready か、理由つきの拒否）");
            Continued.Replaced("T4: C is under the reserved P", c != null && ReferenceEquals(c.Parent, p), true, false);
            await WaitAsync("T4 P is ready or ended", () => (p.HasReachedReady && c != null && c.IsAvailable) || Continued.IsEnded(p));
            Continued.Replaced("T4: P reached Ready", p.HasReachedReady, true, false);
            await HoldAsync("T4 stays", () => (p.IsAvailable && c != null && c.IsAvailable) != Continued.IsEnded(p));
            Continued.Replaced("T4: P の終わり", Continued.EndOf(p), "alive", "Withdrawn");
            Continued.Replaced("T4: the new child's demand lifts P's reservation", CountEvents("Removed:P") + CountEvents("Removed:C") + CountEvents("CancelCleanedUp:P"), 0, 1);
            Continued.Replaced("G2: P の終わりの時点で片付いていない個体", leftAtEnd ?? "P は終わっていない", "P は終わっていない", "");
            Continued.Seen("G2", "候補: 閉じた P が終わり、片付いている（対照は P が生きている）");
        });

        [UnityTest]
        public IEnumerator SoleWithdraw_AfterPoNR_ReadyThenRemoved_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var stabled = 0;
            Factory.OnCreated = created => created.StabledAction = () =>
            {
                stabled++;
                return UniTask.CompletedTask;
            };
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            using var cts = new CancellationTokenSource();
            var request = Scenes.Add("Solo", cts.Token);
            await WaitAsync("AC5-b loading", () => StateIs("Solo", SceneState.Loading));
            cts.Cancel();
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            Continued.Seen("G1", "取り下げた要求が決着");

            var ended = Continued.Clean(request.Instance!.WhenEnded, "Solo").Preserve();
            gate.TrySetResult();
            await WaitAsync("AC5-b removed after Ready", () => request.Instance!.WhenEnded.Status == UniTaskStatus.Succeeded);
            var end = await Within(ended);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Continued.Seen("G2 G4", "Solo の終わりで hook の対と実体が片付いている");
            Continued.Replaced("end.ReachedReady", end.ReachedReady, true, false);
            Continued.Replaced("AC5-b: OnStabled once", stabled, 1, 0);
            Continued.Replaced("AC5-b: legacy Removed", await Within(request.Instance.Ended), SceneLifetimeEnd.Removed, SceneLifetimeEnd.CancelCleanedUp);
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        [UnityTest]
        public IEnumerator WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            using var cts = new CancellationTokenSource();
            var withdrawn = Scenes.Add("Solo", cts.Token);
            await WaitAsync("AC5-c loading", () => StateIs("Solo", SceneState.Loading));
            cts.Cancel();
            var renewed = Scenes.Add("Solo");
            Continued.Replaced("AC5-c: the reservation is undone (same instance)", ReferenceEquals(renewed.Instance, withdrawn.Instance), true, false);

            gate.TrySetResult();
            var instance = await Within(renewed);
            Continued.Seen("G1", "2 つ目の要求が Ready");
            await HoldAsync("AC5-c kept", () => instance.IsAvailable && Director.IsSceneStable("Solo"));
            Continued.Replaced("AC5-c: unload の回数", UnloadCount("Solo"), 0, 1);
            Continued.Replaced("AC5-c: 1 つ目の個体の終わり", ReferenceEquals(renewed.Instance, withdrawn.Instance) ? "same" : Continued.EndOf(withdrawn.Instance), "same", "Withdrawn");
            Continued.AssertNoOverlap();
            Continued.Seen("G6", "次の個体の PreLoad の時点で、前の個体の実体と hook の対が返っている");
        });

        [UnityTest]
        public IEnumerator SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(
                ("Season", null, LoadType.OnDemand),
                ("Cell_A", "Season", LoadType.OnDemand),
                ("Cell_B", "Season", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Season"] = gate;

            using var ctsA = new CancellationTokenSource();
            var a = Scenes.Add("Cell_A", ctsA.Token);
            var b = Scenes.Add("Cell_B");
            await WaitAsync("AC4 season loading", Continued.Or(() => StateIs("Season", SceneState.Loading) && StateIs("Cell_B", SceneState.PreLoaded),
                () => StateIs("Season", SceneState.Loading) && Continued.NotStarted(a.Instance) && Continued.NotStarted(b.Instance)));
            Continued.Premise("AC4: 祖先のロード中に Cell_B が PreLoaded", StateIs("Cell_B", SceneState.PreLoaded), true, false);
            var aEnded = Continued.Clean(a.Instance!.WhenEnded, "Cell_A").Preserve();
            ctsA.Cancel();
            Assert.That(await CaptureAsync(a.AsUniTask()), Is.InstanceOf<OperationCanceledException>());

            gate.TrySetResult();
            var cellB = await Within(b);
            Assert.That(cellB.HasReachedReady, Is.True, "AC4: Cell_B is Ready");
            Continued.Seen("G1", "残りの要求 B が Ready、A は取り下げで決着");
            var season = cellB.Parent!;
            Assert.That(season.Identity, Is.EqualTo("Season"));
            Assert.That(season.HasReachedReady, Is.True, "AC4: Season reached Ready (not only Stable)");
            Assert.That(season.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Pending), "AC4: Season does not end");
            Assert.That(CountEvents("CancelCleanedUp:Season"), Is.EqualTo(0), "AC4: Season is not canceled");
            await WaitAsync("AC4 Cell_A cleaned", () => !Director.ContainsScene("Cell_A"));
            Assert.That((await Within(aEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Continued.Seen("G2", "Cell_A の終わりで Cell_A が片付いている");
        });

        [UnityTest]
        public IEnumerator SharedAncestorLoadStartedByOther_NotCanceled_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(
                ("S", null, LoadType.OnDemand),
                ("CellA", "S", LoadType.OnDemand),
                ("CellB", "S", LoadType.OnDemand));
            var cellAGate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "CellA"))
                {
                    created.PreLoadAction = _ => cellAGate.Task;
                }
            };
            var ancestorGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["S"] = ancestorGate;

            using var ctsA = new CancellationTokenSource();
            var a = Scenes.Add("CellA", ctsA.Token);
            await WaitAsync("AC5-d CellA preloading", Continued.Or(() => StateIs("CellA", SceneState.PreLoading), () => Continued.NotStarted(a.Instance)));
            var b = Scenes.Add("CellB");
            await WaitAsync("AC5-d S loading by B", () => StateIs("S", SceneState.Loading));

            Continued.Premise("AC5-d: 祖先のロード中に CellA が PreLoading", StateIs("CellA", SceneState.PreLoading), true, false);
            var aEnded = Continued.Clean(a.Instance!.WhenEnded, "CellA").Preserve();
            ctsA.Cancel();
            cellAGate.TrySetResult();
            ancestorGate.TrySetResult();
            await Within(b);
            Continued.Seen("G1", "B の要求が Ready");
            Assert.That(CountEvents("CancelCleanedUp:S"), Is.EqualTo(0), "AC5-d: S is not canceled");
            Assert.That(Director.IsSceneStable("S"), Is.True);
            await WaitAsync("AC5-d CellA gone", () => !Director.ContainsScene("CellA"));
            Assert.That(await CaptureAsync(a.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            Assert.That((await Within(aEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Continued.Seen("G1 G2", "A の要求が決着し、CellA の終わりで片付いている");
        });

        [UnityTest]
        public IEnumerator MutualDemand_BothWithdrawnBeforePoNR_BothCleaned_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            // N の PreLoad で止める（N が登録された群 {P, N} の掃除を見る。P の PreLoad で止めると N は未登録のまま）。
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N"))
                {
                    created.PreLoadAction = ct => UniTask.Never(ct);
                }
            };
            using var ctsParent = new CancellationTokenSource();
            using var ctsChild = new CancellationTokenSource();
            var parent = Scenes.Add("P", ctsParent.Token);
            var child = Scenes.Add("N", ctsChild.Token);
            await WaitAsync("AC18-a N preloading", () => StateIs("N", SceneState.PreLoading));
            var p = parent.Instance!;
            var n = child.Instance!;
            Assert.That(Director.GetCurrentInstance("N"), Is.SameAs(n), "AC18-a: the requested N is registered");
            var pEnded = Continued.Clean(p.WhenEnded, "P", "N").Preserve();
            var nEnded = Continued.Clean(n.WhenEnded, "N").Preserve();
            ctsParent.Cancel();
            ctsChild.Cancel();
            Assert.That(await CaptureAsync(parent.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            Assert.That(await CaptureAsync(child.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            Continued.Seen("G1", "2 つの要求が取り下げで決着");
            var parentEnd = await Within(pEnded);
            var childEnd = await Within(nEnded);
            Assert.That(parentEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "AC18-a: P ends Withdrawn");
            Continued.Replaced("AC18-a: N ends Withdrawn", childEnd.Reason, SceneEndReason.Withdrawn, SceneEndReason.ParentRemoved);
            Assert.That(parentEnd.ReachedReady || childEnd.ReachedReady, Is.False, "AC18-a: neither reached Ready");
            Assert.That(await Within(p.Ended), Is.EqualTo(SceneLifetimeEnd.CancelCleanedUp), "AC18-a: P was cancel-cleaned");
            Assert.That(await Within(n.Ended), Is.EqualTo(SceneLifetimeEnd.CancelCleanedUp), "AC18-a: N was cancel-cleaned");
            await WaitAsync("AC18-a nothing left", () => Director.InFlightOperationCount == 0 && Director.LatestGenerationCount == 0);
            Continued.Seen("G2 G4", "N と P の終わりの時点で、N・P の hook の対と実体が片付いている");
        });
    }
}
