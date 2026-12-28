#nullable enable

using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 生成の需要と取り下げ（AC3〜AC5・AC18）、保留の消費（AC6）、Remove の待ち（AC10）を、実 Director の合成の木で見る。
    /// 需要は外部の要求から数え、最後の要求が居なくなった個体は、どの段に在っても今の段の戻りの後で終わる。
    /// </summary>
    [TestFixture]
    public sealed class SceneDemandTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        private int _created;

        private void CountCreations(Action<TestDoubles.TestSceneBase>? configure = null)
        {
            _created = 0;
            Factory.OnCreated = created =>
            {
                _created++;
                configure?.Invoke(created);
            };
        }

        private static bool IsScene(TestDoubles.TestSceneBase created, string id) => created.SceneResource.Identity == id;

        // ─── AC3 ───

        /// <summary>AC3-a: 同じ個体に合流した A・B のうち A をUnity ロードの前に取り下げる。A は取り下げの時点で OCE、B は Ready。生成 1・掃除 0。</summary>
        [UnityTest]
        public IEnumerator WithdrawOneOfTwo_OtherGetsReady()
            => UniTask.ToCoroutine(async () => await WithdrawOneOfTwo(withdrawFirst: true));

        /// <summary>AC3-b: 先発と後発を入れ替えても同じ。</summary>
        [UnityTest]
        public IEnumerator WithdrawOneOfTwo_ReversedOrder_OtherGetsReady()
            => UniTask.ToCoroutine(async () => await WithdrawOneOfTwo(withdrawFirst: false));

        private async UniTask WithdrawOneOfTwo(bool withdrawFirst)
        {
            BuildTree(("Season", null, LoadType.OnDemand), ("Cell", "Season", LoadType.OnDemand));
            var ancestorGate = new UniTaskCompletionSource();
            CountCreations(created =>
            {
                if (IsScene(created, "Season"))
                {
                    // 共有の祖先の hook は取消を見ない（取り下げた要求の OCE が、この hook の戻りを待たない事を見る）。
                    created.PreLoadAction = _ => ancestorGate.Task;
                }
            });

            using var ctsFirst = new CancellationTokenSource();
            using var ctsSecond = new CancellationTokenSource();
            var first = Scenes.Add("Cell", ctsFirst.Token);
            var second = Scenes.Add("Cell", ctsSecond.Token);
            Assert.That(second.Instance, Is.SameAs(first.Instance));
            await WaitAsync("AC3 ancestor preloading", () => StateIs("Season", SceneState.PreLoading));

            var (withdrawn, kept, cts) = withdrawFirst ? (first, second, ctsFirst) : (second, first, ctsSecond);
            cts.Cancel();
            Assert.That(withdrawn.Status, Is.EqualTo(SceneRequestStatus.Withdrawn), "AC3: OCE at the time of withdrawal");
            Assert.That(await CaptureAsync(withdrawn.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            await HoldAsync("AC3 gate closed", () => kept.Status == SceneRequestStatus.Pending && StateIs("Season", SceneState.PreLoading));

            ancestorGate.TrySetResult();
            var instance = await Within(kept);
            Assert.That(instance, Is.SameAs(kept.Instance), "AC3: the other request gets Ready");
            Assert.That(_created, Is.EqualTo(2), "AC3: Season and Cell are created once");
            Assert.That(CountEvents("CancelCleanedUp:Cell") + CountEvents("CancelCleanedUp:Season"), Is.EqualTo(0), "AC3: no cancel cleanup");
        }

        // ─── AC4 ───

        /// <summary>AC4-a: 共有の祖先 Season を求める Cell_A と Cell_B。Cell_A を取り下げても Season と Cell_B は Ready、Season の取消 0。</summary>
        [UnityTest]
        public IEnumerator SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther()
            => UniTask.ToCoroutine(async () =>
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
            await WaitAsync("AC4 season loading", () => StateIs("Season", SceneState.Loading));
            Assert.That(b.Instance != null && b.Status == SceneRequestStatus.Pending, Is.True, "Cell_B is accepted and waits for the season");
            ctsA.Cancel();
            Assert.That(await CaptureAsync(a.AsUniTask()), Is.InstanceOf<OperationCanceledException>());

            gate.TrySetResult();
            var cellB = await Within(b);
            Assert.That(cellB.HasReachedReady, Is.True, "AC4: Cell_B is Ready");
            var season = cellB.Parent!;
            Assert.That(season.Identity, Is.EqualTo("Season"));
            Assert.That(season.HasReachedReady, Is.True, "AC4: Season reached Ready (not only Stable)");
            Assert.That(season.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Pending), "AC4: Season does not end");
            Assert.That(CountEvents("CancelCleanedUp:Season"), Is.EqualTo(0), "AC4: Season is not canceled");
            await WaitAsync("AC4 Cell_A cleaned", () => !Director.ContainsScene("Cell_A"));
            Assert.That((await Within(a.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn));
        });

        /// <summary>
        /// AC4-b: NecessaryAlways の子 N への直接の要求を取り下げても、親への要求が残れば子は Ready。
        /// 逆に親の先発を取り下げても、子への要求が残れば木は続く（SS-0 の B5）。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChildDirectAdd_Withdrawn_ParentKeepsChild()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var withdrawChild in new[] { true, false })
            {
                var label = withdrawChild ? "AC4-b child withdrawn" : "AC4-b parent withdrawn (B5)";
                BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                var gate = new UniTaskCompletionSource();
                Factory.OnCreated = created =>
                {
                    if (IsScene(created, "P"))
                    {
                        created.PreLoadAction = _ => gate.Task;
                    }
                };

                using var ctsParent = new CancellationTokenSource();
                using var ctsChild = new CancellationTokenSource();
                var parent = Scenes.Add("P", ctsParent.Token);
                var child = Scenes.Add("N", ctsChild.Token);
                await WaitAsync(label + " preloading", () => StateIs("P", SceneState.PreLoading));
                (withdrawChild ? ctsChild : ctsParent).Cancel();
                gate.TrySetResult();

                var (kept, withdrawn) = withdrawChild ? (parent, child) : (child, parent);
                Assert.That(await CaptureAsync(kept.AsUniTask()), Is.Null, label + ": the remaining request is Ready");
                Assert.That(await CaptureAsync(withdrawn.AsUniTask()), Is.InstanceOf<OperationCanceledException>(), label + ": the withdrawn request");
                // Stable ではなく個体の Ready を見る（P と N は同じ群で、取り下げた要求の個体もこの 2 つのどちらか）。
                var p = parent.Instance!;
                var n = child.Instance!;
                await WaitAsync(label + " tree ready", () => p.HasReachedReady && n.HasReachedReady);
                Assert.That(n.Parent, Is.SameAs(p), label + ": N is under the same P");
                await HoldAsync(label + " tree stays", () => p.IsAvailable && n.IsAvailable);
                Assert.That(CountEvents("CancelCleanedUp:N") + CountEvents("CancelCleanedUp:P"), Is.EqualTo(0), label + ": not canceled");
                Director.Dispose();
            }
        });

        // ─── AC5 ───

        /// <summary>AC5-a: 唯一の要求をUnity ロードの前に取り下げると、取消の掃除で終わる（Withdrawn、Ready に達していない）。</summary>
        [UnityTest]
        public IEnumerator SoleWithdraw_BeforePoNR_CancelCleanup()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            Factory.OnCreated = created => created.PreLoadAction = ct => UniTask.Never(ct);
            using var cts = new CancellationTokenSource();
            var request = Scenes.Add("Solo", cts.Token);
            await WaitAsync("AC5-a preloading", () => StateIs("Solo", SceneState.PreLoading));
            cts.Cancel();
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            var end = await Within(request.Instance!.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Assert.That(end.ReachedReady, Is.False);
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        /// <summary>
        /// AC5-b: 実体のロードの間に唯一の要求を取り下げると、今の段の戻りの後で Framework が外す（Withdrawn、Ready には達しない）。
        /// 不合格例: 載ったまま（SS-0 の B6）。
        /// </summary>
        [UnityTest]
        public IEnumerator SoleWithdraw_WhileLoading_EndsWithoutReady()
            => UniTask.ToCoroutine(async () =>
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

            gate.TrySetResult();
            await WaitAsync("AC5-b removed after the running stage", () => request.Instance!.WhenEnded.Status == UniTaskStatus.Succeeded);
            var end = await Within(request.Instance!.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Assert.That(end.ReachedReady, Is.False);
            Assert.That(stabled, Is.EqualTo(0), "AC5-b: no entry hook after the withdrawal");
            Assert.That(UnloadCount("Solo"), Is.EqualTo(1), "AC5-b: what was loaded is returned once");
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        /// <summary>
        /// AC5-c: 実体のロードの間に取り下げた後の新しい Add は、閉じた個体に合流せず次の世代になる。前の個体は Withdrawn で終わって実体を
        /// 1 回返し、次の世代は Ready になって残る。
        /// </summary>
        [UnityTest]
        public IEnumerator WithdrawWhileLoading_NewAdd_GetsNextGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            using var cts = new CancellationTokenSource();
            var withdrawn = Scenes.Add("Solo", cts.Token);
            await WaitAsync("AC5-c loading", () => StateIs("Solo", SceneState.Loading));
            cts.Cancel();
            var renewed = Scenes.Add("Solo");
            Assert.That(renewed.Instance, Is.Not.SameAs(withdrawn.Instance), "AC5-c: a closed instance is not joined");

            gate.TrySetResult();
            var instance = await Within(renewed);
            Assert.That(instance, Is.SameAs(renewed.Instance));
            Assert.That((await Within(withdrawn.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            await HoldAsync("AC5-c kept", () => instance.IsAvailable && Director.IsSceneStable("Solo") && UnloadCount("Solo") == 1);
        });

        /// <summary>
        /// AC5-d: 共有の祖先 S を A が作り、S の Unity ロードの間に A が取り下げても、B が求めているので S は取り消されない。
        /// </summary>
        [UnityTest]
        public IEnumerator SharedAncestorLoadStartedByOther_NotCanceled()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("S", null, LoadType.OnDemand),
                ("CellA", "S", LoadType.OnDemand),
                ("CellB", "S", LoadType.OnDemand));
            var ancestorGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["S"] = ancestorGate;

            using var ctsA = new CancellationTokenSource();
            var a = Scenes.Add("CellA", ctsA.Token);
            var b = Scenes.Add("CellB");
            await WaitAsync("AC5-d S loading", () => StateIs("S", SceneState.Loading));
            Assert.That(b.Instance!.Parent, Is.SameAs(a.Instance!.Parent), "AC5-d: both are under the S that A created");
            Assert.That(StateIs("CellA", SceneState.PreLoading) || StateIs("CellB", SceneState.PreLoading), Is.False,
                "the cells start after S is active");

            ctsA.Cancel();
            ancestorGate.TrySetResult();
            await Within(b);
            Assert.That(CountEvents("CancelCleanedUp:S"), Is.EqualTo(0), "AC5-d: S is not canceled");
            Assert.That(Director.IsSceneStable("S"), Is.True);
            await WaitAsync("AC5-d CellA gone", () => !Director.ContainsScene("CellA"));
            Assert.That(await CaptureAsync(a.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
        });

        /// <summary>
        /// AC5-e: NecessaryAlways の子 N を持つ P への唯一の要求を、P の Unity ロードの gate の間に取り下げる。
        /// P と N は Ready を待たずに、P の段の戻りの後で一緒に終わる（P は Withdrawn、N は ParentRemoved）。P が読んだ実体は 1 回返る。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryGroup_WithdrawDuringParentUnityLoad_EndsWithoutReady()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = gate;
            using var cts = new CancellationTokenSource();
            var request = Scenes.Add("P", cts.Token);
            await WaitAsync("AC5-e P loading", () => StateIs("P", SceneState.Loading) && StateIs("N", SceneState.PreLoaded));
            var child = Director.GetCurrentInstance("N")!;
            cts.Cancel();
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.InstanceOf<OperationCanceledException>());

            await HoldAsync("AC5-e: P waits for its running stage", () => request.Instance!.WhenEnded.Status == UniTaskStatus.Pending);
            gate.TrySetResult();
            var parentEnd = await Within(request.Instance!.WhenEnded);
            var childEnd = await Within(child.WhenEnded);
            Assert.That(parentEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Assert.That(parentEnd.ReachedReady, Is.False, "AC5-e: P does not go on to Ready");
            Assert.That(childEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(childEnd.ReachedReady, Is.False, "AC5-e: N does not go on to Ready");
            Assert.That(CountEvents("Ready:P") + CountEvents("Ready:N"), Is.EqualTo(0));
            Assert.That(UnloadCount("P"), Is.EqualTo(1), "AC5-e: what P loaded is returned once");
            Assert.That(UnloadCount("N"), Is.EqualTo(0), "AC5-e: N had loaded nothing");
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("N"), Is.False);
        });

        /// <summary>
        /// AC5-f: Unity ロードの前に取り下げた要求の OCE の継続から同期に同じ名前を Add すると、次の世代（別の参照）になり、
        /// 出し直した要求は Withdrawn を受けない（P1・T5）。
        /// </summary>
        [UnityTest]
        public IEnumerator WithdrawThenReissueFromCancelContinuation_GetsNextGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            Factory.OnCreated = created => created.PreLoadAction = ct => UniTask.Never(ct);
            using var cts = new CancellationTokenSource();
            var first = Scenes.Add("Solo", cts.Token);
            SceneRequest? reissued = null;

            async UniTask Waiter()
            {
                try
                {
                    await Within(first);
                }
                catch (OperationCanceledException)
                {
                    Factory.OnCreated = null;
                    reissued = Scenes.Add("Solo");
                }
            }

            var waiter = Waiter();
            await WaitAsync("AC5-f preloading", () => StateIs("Solo", SceneState.PreLoading));
            cts.Cancel();
            await Within(waiter);
            Assert.That(reissued, Is.Not.Null);
            Assert.That(reissued!.Instance, Is.Not.SameAs(first.Instance), "AC5-f: the next generation");
            var instance = await Within(reissued);
            Assert.That(instance.HasReachedReady, Is.True, "AC5-f: the reissued request is Ready");
            var oldEnd = await Within(first.Instance!.WhenEnded);
            Assert.That(oldEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Assert.That(oldEnd.ReachedReady, Is.False);
        });

        // ─── AC6 ───

        /// <summary>AC6-a: IncrementalAlways の子を実体のロードの間に Remove すると、今の段の後で外れる（Removed）。親は残る。</summary>
        [UnityTest]
        public IEnumerator RemoveWhileLoading_IncrementalChild_EndsAfterTheRunningStage()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["I"] = gate;
            await Within(Scenes.Add("P"));
            await WaitAsync("AC6-a I loading", () => StateIs("I", SceneState.Loading));
            var child = Director.GetCurrentInstance("I")!;
            var removal = Scenes.Remove(child);
            await HoldAsync("AC6-a waits for the running stage", () => !removal.IsSettled);
            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(end.ReachedReady, Is.False, "AC6-a: removed without reaching Ready");
            Assert.That(UnloadCount("I"), Is.EqualTo(1), "AC6-a: what I loaded is returned once");
            Assert.That(Director.ContainsScene("I"), Is.False);
            Assert.That(Director.Find("I") is { IsClosing: true }, Is.False);
            Assert.That(Director.IsSceneStable("P"), Is.True);
        });

        /// <summary>AC6-b: NecessaryAlways の子の保留の撤去は親の Ready の後（親の OnLoaded の時点で子は居る）。</summary>
        [UnityTest]
        public IEnumerator PendingUnload_NecessaryChild_RemovedAfterParentReady()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var childAtParentLoaded = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.LoadedAction = _ =>
                    {
                        childAtParentLoaded = Director.ContainsScene("N");
                        return UniTask.CompletedTask;
                    };
                }
            };
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["N"] = gate;
            var parent = Scenes.Add("P");
            await WaitAsync("AC6-b N loading", () => StateIs("N", SceneState.Loading));
            var child = Director.GetCurrentInstance("N")!;
            var removal = Scenes.Remove(child);
            gate.TrySetResult();
            await Within(parent);
            var end = await Within(removal);
            Assert.That(childAtParentLoaded, Is.True, "AC6-b: the child is there at the parent's OnLoaded");
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Director.IsSceneStable("P"), Is.True, "AC6-b: the parent stays");
            Assert.That(Director.Find("N") is { IsClosing: true }, Is.False);
        });

        /// <summary>AC6-c: 祖先として作られた親を実体のロードの間に Remove すると、今の段の後で外れる。子孫は ParentRemoved。</summary>
        [UnityTest]
        public IEnumerator RemoveWhileLoading_AutoCreatedAncestor_EndsAfterTheRunningStage()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("S", null, LoadType.OnDemand), ("C", "S", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["S"] = gate;
            var request = Scenes.Add("C");
            await WaitAsync("AC6-c S loading", () => StateIs("S", SceneState.Loading));
            var ancestor = Director.GetCurrentInstance("S")!;
            var removal = Scenes.Remove(ancestor);
            await HoldAsync("AC6-c waits for the running stage", () => !removal.IsSettled);
            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(end.ReachedReady, Is.False, "AC6-c: removed without reaching Ready");
            Assert.That(UnloadCount("S"), Is.EqualTo(1), "AC6-c: what S loaded is returned once");
            var failure = await CaptureAsync(request.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>());
            Assert.That(((SceneNotReadyException)failure!).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC6-c: the descendant is ParentRemoved");
            Assert.That(Director.ContainsScene("S") || Director.ContainsScene("C"), Is.False);
        });

        // ─── AC10 ───

        /// <summary>AC10-a: Unity ロードの前のロード中の相手への Remove は、gate の解放と取消の掃除の後に Removed で戻る。</summary>
        [UnityTest]
        public IEnumerator RemoveLoading_BeforePoNR_WaitsEnded()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.PreLoadAction = _ => gate.Task;
            var request = Scenes.Add("Solo");
            await WaitAsync("AC10-a preloading", () => StateIs("Solo", SceneState.PreLoading));
            var removal = Scenes.Remove(request.Instance!);
            var waiting = removal.AsUniTask();
            await HoldAsync("AC10-a waits the gate", () => waiting.Status == UniTaskStatus.Pending);
            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(end.ReachedReady, Is.False);
            var failure = await CaptureAsync(request.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), "AC10-a: T8");
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        /// <summary>AC10-b: 実体のロード中の相手への Remove は、今の段が戻って個体が終わるまで Pending。要求は NotReady（Removed）。</summary>
        [UnityTest]
        public IEnumerator RemoveWhileLoading_WaitsForTheEnd()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var request = Scenes.Add("Solo");
            await WaitAsync("AC10-b loading", () => StateIs("Solo", SceneState.Loading));
            var removal = Scenes.Remove(request.Instance!);
            var waiting = removal.AsUniTask();
            await HoldAsync("AC10-b waits for the running stage", () => waiting.Status == UniTaskStatus.Pending);
            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(end.ReachedReady, Is.False);
            var failure = await NotReadyAsync(request);
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Removed), "AC10-b: the request ends with the removal");
            Assert.That(failure.End.Failure, Is.Null);
            Assert.That(UnloadCount("Solo"), Is.EqualTo(1), "AC10-b: what was loaded is returned once");
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        /// <summary>AC10-c: Remove の待ちの token を取り消すと待ち手は OCE、撤去は最後まで進む（実撤去 1）。</summary>
        [UnityTest]
        public IEnumerator RemoveWaitCanceled_RemovalContinues()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var instance = await Within(Scenes.Add("Solo"));
            var gate = new UniTaskCompletionSource();
            UnloadGates["Solo"] = gate;
            using var cts = new CancellationTokenSource();
            var removal = Scenes.Remove(instance, cts.Token);
            await WaitAsync("AC10-c unloading", () => StateIs("Solo", SceneState.Unloading));
            cts.Cancel();
            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            gate.TrySetResult();
            var end = await Within(instance.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), "AC10-c: the removal continued");
            Assert.That(UnloadCount("Solo"), Is.EqualTo(1));
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        /// <summary>
        /// T4・表の 7: P の Unity ロードの間に唯一の要求を取り下げ、その後に P の子 C を名前で Add する。
        /// 取り下げで閉じた P は残らないので、C は親の離脱で拒否される。P が終わった後の Add は、新しい P の下で Ready になって残る。
        /// </summary>
        [UnityTest]
        public IEnumerator WithdrawnAncestor_NameOnlyChildAdd_IsRejectedUntilItEnds()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = gate;
            using var cts = new CancellationTokenSource();
            var parent = Scenes.Add("P", cts.Token);
            await WaitAsync("T4 P loading", () => StateIs("P", SceneState.Loading));
            cts.Cancel();
            Assert.That(await CaptureAsync(parent.AsUniTask()), Is.InstanceOf<OperationCanceledException>());

            var early = Scenes.Add("C");
            Assert.That(early.Status, Is.EqualTo(SceneRequestStatus.Rejected));
            Assert.That(early.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), "T4: the withdrawn P takes no child");
            gate.TrySetResult();
            var withdrawnEnd = await Within(parent.Instance!.WhenEnded);
            Assert.That(withdrawnEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Assert.That(withdrawnEnd.ReachedReady, Is.False);
            Assert.That(UnloadCount("P"), Is.EqualTo(1), "T4: what P loaded is returned once");

            var c = await Within(Scenes.Add("C"));
            var p = c.Parent!;
            Assert.That(p, Is.Not.SameAs(parent.Instance), "T4: C is under the next P");
            Assert.That(p.HasReachedReady, Is.True);
            await HoldAsync("T4 P and C stay", () => p.IsAvailable && c.IsAvailable && p.WhenEnded.Status == UniTaskStatus.Pending);
            Assert.That(CountEvents("Removed:P") + CountEvents("Removed:C"), Is.EqualTo(0));
        });

        // ─── AC18 ───

        /// <summary>
        /// AC18-a: 親 P への要求と、P の NA の子 N への要求を、P から順に取り下げる。P は N を求める要求で残り、N の取り下げで P が閉じ、
        /// N は P に連れられて終わる（残数 0）。
        /// </summary>
        [UnityTest]
        public IEnumerator MutualDemand_BothWithdrawnBeforePoNR_BothCleaned()
            => UniTask.ToCoroutine(async () =>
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
            ctsParent.Cancel();
            ctsChild.Cancel();
            Assert.That(await CaptureAsync(parent.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            Assert.That(await CaptureAsync(child.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
            var parentEnd = await Within(p.WhenEnded);
            var childEnd = await Within(n.WhenEnded);
            Assert.That(parentEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "AC18-a: P ends Withdrawn");
            Assert.That(childEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC18-a: N leaves with P");
            Assert.That(parentEnd.ReachedReady || childEnd.ReachedReady, Is.False, "AC18-a: neither reached Ready");
            await WaitAsync("AC18-a nothing left", () => Director.OpenStageCount == 0 && Director.OpenRequestCount == 0 && Director.LiveGenerationCount == 0);
        });

        /// <summary>AC18-b: IncrementalAlways の子は、親が Ready に達した後も、親が生きている間は回収されない。</summary>
        [UnityTest]
        public IEnumerator IncrementalChild_KeptWhileParentAlive()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["I"] = gate;
            await Within(Scenes.Add("P"));
            await WaitAsync("AC18-b I loading", () => StateIs("I", SceneState.Loading));
            gate.TrySetResult();
            await WaitAsync("AC18-b I ready", () => Director.GetCurrentInstance("I") is { HasReachedReady: true });
            await HoldAsync("AC18-b I kept", () => Director.IsSceneStable("I") && UnloadCount("I") == 0);
        });

        /// <summary>
        /// AC18-c: P の NA の子 N へ名前で直接 Add した唯一の要求 R が成功し、P も Ready まで進み、明示の Remove が無い限り P と N は残る。
        /// P を Remove すれば N は ParentRemoved、P の OnLoaded が投げれば P は Failed・N は ParentRemoved。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChildRequestSucceeds_ParentCompletes()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var mode in new[] { "keep", "remove", "fail" })
            {
                var label = "AC18-c " + mode;
                BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                var loadedGate = new UniTaskCompletionSource();
                var fault = new InvalidOperationException("ss1 parent loaded failed");
                Factory.OnCreated = created =>
                {
                    if (IsScene(created, "P"))
                    {
                        created.LoadedAction = async _ =>
                        {
                            await loadedGate.Task;
                            if (mode == "fail")
                            {
                                throw fault;
                            }
                        };
                    }
                };

                var request = Scenes.Add("N");
                var child = await Within(request);
                Assert.That(child.HasReachedReady, Is.True, label + ": R settles at N's Ready");
                var parent = child.Parent!;
                Assert.That(parent, Is.Not.Null);
                await HoldAsync(label + " P keeps loading", () => !parent.IsClosing && Director.ContainsScene("P"));
                if (mode == "fail")
                {
                    // P の失敗を待つ要求は無いので、片付けの終わりにログだけが出る。
                    LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(fault.Message)));
                    loadedGate.TrySetResult();
                    var parentEnd = await Within(parent.WhenEnded);
                    Assert.That(parentEnd.Reason, Is.EqualTo(SceneEndReason.Failed), label);
                    Assert.That((await Within(child.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), label);
                    Director.Dispose();
                    continue;
                }

                loadedGate.TrySetResult();
                await WaitAsync(label + " P ready", () => parent.HasReachedReady);
                if (mode == "keep")
                {
                    await HoldAsync(label + " kept", () => parent.IsAvailable && child.IsAvailable && UnloadCount("P") == 0);
                }
                else
                {
                    var end = await Within(Scenes.Remove(parent));
                    Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), label);
                    Assert.That((await Within(child.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), label);
                }

                Director.Dispose();
            }
        });
    }
}
