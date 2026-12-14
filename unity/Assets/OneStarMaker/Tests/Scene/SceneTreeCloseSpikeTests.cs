#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// SS-0 spike（マージしない）。docs/handoff/SCENE_SYSTEM_SS0_SPIKE.md §3 の B1〜B7（今の機構）と K1〜K11（試作）。
    /// 実 Director（Unity の I/O だけ差し替え）と合成の木。待ちは全部 frame の上限つき。
    /// </summary>
    [TestFixture]
    public sealed class SceneTreeCloseSpikeTests : SceneOperationTestBase
    {
        private readonly List<string> _order = new();

        private void Build(bool spike, params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            Director?.Dispose();
            BuildTree(nodes);
            Director.SpikeTreeClose = spike;
            _order.Clear();
            Director.OnSceneEvent.Subscribe(e => _order.Add(EventName(e)));
        }

        private void Note(string text)
        {
            var line = "SS0 " + TestContext.CurrentContext.Test.Name + " | " + text + " | " + Director.SpikeDescribe();
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log(line);
        }

        private static bool Pending(UniTask task) => task.Status == UniTaskStatus.Pending;

        /// <summary>上限の frame の間、条件が保たれ続けることを確かめる（「止まっている」の観測）。</summary>
        private async UniTask HoldForFrames(string scene, Func<bool> condition, int frames = FrameLimit)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                Assert.That(condition(), Is.True, scene + ": frame " + frame + " | " + Director.SpikeDescribe());
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
        }

        /// <summary>task の完了の瞬間に状態を写す（完了の継続は同期で走るので、完了時点の状態になる）。</summary>
        private async UniTask<string> SnapshotOnCompletion(UniTask task, Func<string> snapshot)
        {
            try
            {
                await task;
                return "ok " + snapshot();
            }
            catch (Exception ex)
            {
                return ex.GetType().Name + " " + snapshot();
            }
        }

        private int IndexOf(string entry, int occurrence = 1)
        {
            var seen = 0;
            for (var i = 0; i < _order.Count; i++)
            {
                if (_order[i] == entry && ++seen == occurrence)
                {
                    return i;
                }
            }

            return -1;
        }

        // ─── 3.1 今の機構（試作なし） ───

        [UnityTest]
        public IEnumerator B1_ParentRemove_ReturnsBeforeLoadingChildEnds() => UniTask.ToCoroutine(async () =>
        {
            Build(false, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["C"] = gate;
            var addC = Ops.BeginAdd("C");
            await WaitAsync("B1 C loading", () => StateIs("C", SceneState.Loading));
            var cLife = Director.GetCurrentLifetime("C")!; // Target は要求の完了まで読めない

            await Director.UnloadScene("P");
            Note("after P remove returned");
            Assert.That(Director.ContainsScene("C") && cLife.Ended.Status == UniTaskStatus.Pending, Is.True,
                "B1: P's Remove returned while C is still alive");

            Director.SceneLoadGates.Remove("C");
            gate.TrySetResult();
            await WaitAsync("B1 C reclaimed", () => !Director.ContainsScene("C"));
            Assert.That(await cLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            Note("addC=" + addC.Request.Status);
        });

        [UnityTest]
        public IEnumerator B2_ParentRemove_ReturnsBeforeAdmittedRequestSettles() => UniTask.ToCoroutine(async () =>
        {
            Build(false, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "C")
                {
                    created.PreLoadAction = _ => gate.Task; // 取消を見ないフック
                }
            };
            var addC = Ops.BeginAdd("C");
            await WaitAsync("B2 C preloading", () => StateIs("C", SceneState.PreLoading));

            await Director.UnloadScene("P");
            Note("after P remove returned");
            Assert.That(Pending(addC.Request) && Director.ContainsScene("C"), Is.True,
                "B2: P's Remove returned while the admitted request for C is unsettled");

            gate.TrySetResult();
            var failure = await CaptureAsync(addC.Request);
            await WaitAsync("B2 C gone", () => !Director.ContainsScene("C"));
            Note("addC outcome=" + (failure?.GetType().Name ?? "ok") + " " + failure?.Message);
        });

        [UnityTest]
        public IEnumerator B3_NameOnlyAdd_CreatesChildUnderClosingParent() => UniTask.ToCoroutine(async () =>
        {
            Build(false, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            var hook = new UniTaskCompletionSource();
            Factory.GetCreated("P").PreUnLoadAction = () => hook.Task;
            var remove = Director.UnloadScene("P");
            await WaitAsync("B3 P closing", () => Factory.GetCreated("P").PreUnLoadCalled);

            var addC = Ops.BeginAdd("C");
            await WaitAsync("B3 C created under closing P", () => Factory.WasCreated("C"));
            Note("C created while P closing; P state=" + Director.GetSceneState("P"));
            Assert.That(Director.HasUnloadClaim("P") || Director.GetSceneState("P") >= SceneState.PreUnloading, Is.True,
                "B3: P was closing when C was created");

            hook.TrySetResult();
            await remove;
            var failure = await CaptureAsync(addC.Request);
            await WaitAsync("B3 settled", () => !Director.ContainsScene("P") || Director.IsSceneStable("P"));
            Note("addC outcome=" + (failure?.GetType().Name ?? "ok") + " " + failure?.Message + " C present=" + Director.ContainsScene("C"));
        });

        [UnityTest]
        public IEnumerator B4_RemoveOfLoadingParent_ReturnsBeforeItEnds() => UniTask.ToCoroutine(async () =>
        {
            Build(false, ("P", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = gate;
            var addP = Ops.BeginAdd("P");
            await WaitAsync("B4 P loading", () => StateIs("P", SceneState.Loading));
            var pLife = Director.GetCurrentLifetime("P")!;

            await Director.UnloadScene("P");
            Assert.That(Director.ContainsScene("P") && pLife.Ended.Status == UniTaskStatus.Pending && Director.HasPendingUnload("P"), Is.True,
                "B4: Remove deferred and returned before P ended");

            Director.SceneLoadGates.Remove("P");
            gate.TrySetResult();
            await addP.Request;
            Assert.That(await pLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
        });

        [UnityTest]
        public IEnumerator B5_LeaderCancel_StopsTreeDespiteExplicitChildRequest() => UniTask.ToCoroutine(async () =>
        {
            Build(false, ("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "P")
                {
                    created.PreLoadAction = ct => UniTask.Never(ct);
                }
            };
            using var cts = new CancellationTokenSource();
            var leader = Director.AddScene("P", null, cts.Token);
            await WaitAsync("B5 P preloading", () => StateIs("P", SceneState.PreLoading));
            var addN = Ops.BeginAdd("N");
            await HoldAsync("B5 N request pending", () => Pending(addN.Request));

            cts.Cancel();
            Assert.That(await CaptureAsync(leader), Is.InstanceOf<OperationCanceledException>(), "B5: leader canceled");
            var nFailure = await CaptureAsync(addN.Request);
            Note("addN outcome=" + (nFailure?.GetType().Name ?? "ok") + " target=" + (await addN.Target));
            Assert.That(nFailure, Is.Null, "B5: the explicit request for N returns without an exception");
            Assert.That(await addN.Target, Is.Null, "B5: ... and without an instance");
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("N"), Is.False, "B5: the tree stopped");
        });

        [UnityTest]
        public IEnumerator B6_CancelAfterPoNR_KeepsInstance() => UniTask.ToCoroutine(async () =>
        {
            Build(false, ("X", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["X"] = gate;
            using var cts = new CancellationTokenSource();
            var add = Director.AddScene("X", null, cts.Token);
            await WaitAsync("B6 X loading", () => StateIs("X", SceneState.Loading));
            cts.Cancel();
            Director.SceneLoadGates.Remove("X");
            gate.TrySetResult();
            Assert.That(await CaptureAsync(add), Is.Null, "B6: Add returns normally after a post-PoNR cancel");
            await HoldAsync("B6 X stays", () => Director.IsSceneStable("X"));
        });

        [UnityTest]
        public IEnumerator B7_UnloadFailure_LeavesChildAndBlocksSameName() => UniTask.ToCoroutine(async () =>
        {
            Build(false, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            var addC = Ops.BeginAdd("C");
            await addC.Request;
            var cLife = (await addC.Target)!;
            Director.UnitySceneUnloadAction = id => id == "C"
                ? UniTask.FromException(new InvalidOperationException("unity unload failed: C"))
                : UniTask.CompletedTask;

            var failure = await CaptureAsync(Director.UnloadScene("P"));
            Note("remove outcome=" + failure?.GetType().Name + " " + failure?.Message);
            Assert.That(failure, Is.InstanceOf<InvalidOperationException>(), "B7: Remove fails");
            Assert.That(StateIs("C", SceneState.Unloading) && cLife.Ended.Status == UniTaskStatus.Pending, Is.True, "B7: C left in Unloading, not ended");
            Assert.That(Director.IsSceneStable("P") && Director.UnloadClaimCount == 0, Is.True, "B7: P stays Stable, claims released");

            Director.UnitySceneUnloadAction = null;
            var again = Ops.BeginAdd("C");
            // 止まったまま TearDown の解体で閉鎖の例外になる。後の test に GC の finalizer の log を残さないよう観測する。
            CaptureAsync(again.Request).Forget();
            await HoldForFrames("B7 same-name Add waits for the leftover", () => Pending(again.Request) && StateIs("C", SceneState.Unloading));
            Note("same-name Add still pending after " + FrameLimit + " frames");
        });

        // ─── 3.2 試作 ───

        [UnityTest]
        public IEnumerator K1_BoundAdd_RejectedAfterCloseAndForNextGeneration() => UniTask.ToCoroutine(async () =>
        {
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var addP = Ops.BeginAdd("P");
            await addP.Request;
            var p1 = (await addP.Target)!;
            var hook = new UniTaskCompletionSource();
            Factory.GetCreated("P").AfterUnLoadAction = () => hook.Task;

            var rm = Director.RemoveTreeAsync("P").Preserve();
            var bound1 = Director.BeginAddUnder(p1, "C");
            var nameOnly = Ops.BeginAdd("C");
            Assert.That(await CaptureAsync(bound1.Request), Is.InstanceOf<InvalidOperationException>(), "K1: bound Add to a closing parent is rejected");
            Assert.That(await bound1.Target, Is.Null);
            await HoldAsync("K1 name-only waits for the next generation",
                () => Pending(nameOnly.Request) && Pending(rm) && !Factory.WasCreated("C"));

            var rmSnap = SnapshotOnCompletion(rm, () => "nameOnly=" + nameOnly.Request.Status + " C=" + Director.ContainsScene("C"));
            hook.TrySetResult();
            var atRemoveReturn = await rmSnap;
            Note("rm completion: " + atRemoveReturn);
            Assert.That(atRemoveReturn, Does.StartWith("ok "), "K1: Remove succeeds");
            Assert.That(await p1.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            await nameOnly.Request;
            var cLife = await nameOnly.Target;
            Assert.That(cLife, Is.Not.Null, "K1: name-only Add produced the next generation");
            Assert.That(IndexOf("Removed:P"), Is.LessThan(IndexOf("PreLoading:P", 2)), "K1: P1 released before P2 is created (R2-5)");

            var p2 = Director.GetCurrentLifetime("P")!;
            Assert.That(p2, Is.Not.SameAs(p1));
            await Ops.BeginUnload("C").Request;
            var bound2 = Director.BeginAddUnder(p1, "C");
            Assert.That(await CaptureAsync(bound2.Request), Is.InstanceOf<InvalidOperationException>(), "K1: bound Add to P1 is not delivered to P2");
            await HoldAsync("K1 no C under P2", () => !Director.ContainsScene("C"));
        });

        [UnityTest]
        public IEnumerator K2_AdmissionRacesClose_AtEachPoint() => UniTask.ToCoroutine(async () =>
        {
            foreach (var point in new[] { "factory", "registered", "preloaded", "afterPoNR" })
            {
                Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                var addP = Ops.BeginAdd("P");
                await addP.Request;
                var pLife = (await addP.Target)!;
                UniTask? rm = null;
                UniTask<string>? snap = null;
                SceneOperation addC = default;
                var gate = new UniTaskCompletionSource();
                void StartRemove()
                {
                    if (rm != null) return;
                    rm = Director.RemoveTreeAsync("P").Preserve();
                    snap = SnapshotOnCompletion(rm.Value, () =>
                        "addC=" + addC.Request.Status + " C=" + Director.ContainsScene("C") + " flights=" + Director.SpikeAdmittedFlightCount);
                }

                if (point == "factory")
                {
                    Factory.OnCreated = created => { if (created.SceneResource.Identity == "C") StartRemove(); };
                }
                else if (point == "registered")
                {
                    OnEvent = e => { if (IsState(e, SceneState.PreLoading, "C")) StartRemove(); };
                }
                else if (point == "preloaded")
                {
                    OnEvent = e => { if (IsState(e, SceneState.PreLoaded, "C")) StartRemove(); };
                }
                else
                {
                    Director.SceneLoadGates["C"] = gate;
                }

                addC = Director.BeginAddUnder(pLife, "C");
                if (point == "afterPoNR")
                {
                    await WaitAsync("K2 C loading", () => StateIs("C", SceneState.Loading));
                    StartRemove();
                    await HoldAsync("K2 remove waits the loading child", () => Pending(rm!.Value));
                    Director.SceneLoadGates.Remove("C");
                    gate.TrySetResult();
                }

                await WaitAsync("K2 " + point + " remove returned", () => rm != null && !Pending(rm.Value));
                var atReturn = await snap!.Value;
                var cFailure = await CaptureAsync(addC.Request);
                var cTarget = await addC.Target;
                Note(point + " rm completion: " + atReturn + " | addC=" + (cFailure?.GetType().Name ?? "ok")
                     + " cEnded=" + (cTarget == null ? "no target" : cTarget.Ended.Status == UniTaskStatus.Succeeded ? (await cTarget.Ended).ToString() : "pending"));
                Assert.That(atReturn, Is.EqualTo("ok addC=" + (cFailure == null ? "Succeeded" : cFailure is OperationCanceledException ? "Canceled" : "Faulted") + " C=False flights=0"),
                    "K2 " + point + ": request settled and C gone before Remove returned");
                Assert.That(await pLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
                Assert.That(cTarget == null || cTarget.Ended.Status == UniTaskStatus.Succeeded, Is.True, "K2 " + point + ": C ended");
                await HoldAsync("K2 " + point + " no regeneration", () => !Director.ContainsScene("P") && Director.InFlightOperationCount == 0);
                OnEvent = null;
                Factory.OnCreated = null;
            }

            // (5) P の PreUnloading の通知から同期で P を指す Add
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var addP5 = Ops.BeginAdd("P");
            await addP5.Request;
            var p5 = (await addP5.Target)!;
            SceneOperation? fromNotification = null;
            OnEvent = e => { if (IsState(e, SceneState.PreUnloading, "P") && fromNotification == null) fromNotification = Director.BeginAddUnder(p5, "C"); };
            await Director.RemoveTreeAsync("P");
            OnEvent = null;
            Assert.That(fromNotification, Is.Not.Null);
            Assert.That(await CaptureAsync(fromNotification!.Value.Request), Is.InstanceOf<InvalidOperationException>(), "K2 (5): rejected");
            Assert.That(Factory.WasCreated("C"), Is.False);
        });

        [UnityTest]
        public IEnumerator K3_ThreeLevels_WaitsForGrandchild() => UniTask.ToCoroutine(async () =>
        {
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("G", "C", LoadType.OnDemand));
            var addP = Ops.BeginAdd("P");
            await addP.Request;
            var addC = Director.BeginAddUnder((await addP.Target)!, "C");
            await addC.Request;
            var cLife = (await addC.Target)!;
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["G"] = gate;
            var addG = Director.BeginAddUnder(cLife, "G");
            await WaitAsync("K3 G loading", () => StateIs("G", SceneState.Loading));
            var gLife = Director.GetCurrentLifetime("G")!;

            var rm = Director.RemoveTreeAsync("P").Preserve();
            var snap = SnapshotOnCompletion(rm, () => "G=" + Director.ContainsScene("G") + " C=" + Director.ContainsScene("C") + " addG=" + addG.Request.Status + " flights=" + Director.SpikeAdmittedFlightCount);
            await HoldAsync("K3 remove waits for G", () => Pending(rm) && StateIs("G", SceneState.Loading));
            Director.SceneLoadGates.Remove("G");
            gate.TrySetResult();
            var atReturn = await snap;
            Note("rm completion: " + atReturn);
            Assert.That(atReturn, Is.EqualTo("ok G=False C=False addG=Succeeded flights=0"));
            Assert.That(await gLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            Assert.That(await cLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
        });

        [UnityTest]
        public IEnumerator K4_NecessaryAndIncremental_Converge() => UniTask.ToCoroutine(async () =>
        {
            // (1) NecessaryAlways の子が締切の後のロード中に、ロード中の親を Remove
            Build(true, ("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["N"] = gate;
            var addP = Ops.BeginAdd("P");
            await WaitAsync("K4 N loading", () => StateIs("N", SceneState.Loading));
            var pLife = Director.GetCurrentLifetime("P")!;
            var nLife = Director.GetCurrentLifetime("N")!;
            var rm = Director.RemoveTreeAsync("P").Preserve();
            var snap = SnapshotOnCompletion(rm, () => "P=" + Director.ContainsScene("P") + " N=" + Director.ContainsScene("N"));
            await HoldAsync("K4 (1) remove waits", () => Pending(rm));
            Director.SceneLoadGates.Remove("N");
            gate.TrySetResult();
            var atReturn = await snap;
            Note("(1) rm completion: " + atReturn + " addP=" + addP.Request.Status);
            Assert.That(atReturn, Is.EqualTo("ok P=False N=False"));
            Assert.That(await pLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            Assert.That(await nLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));

            // (2) IncrementalAlways の子が Unity ロード中に、Stable の親を Remove
            Build(true, ("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var gateI = new UniTaskCompletionSource();
            Director.SceneLoadGates["I"] = gateI;
            var addP2 = Ops.BeginAdd("P");
            await addP2.Request;
            await WaitAsync("K4 I loading", () => StateIs("I", SceneState.Loading));
            var iLife = Director.GetCurrentLifetime("I")!;
            var rm2 = Director.RemoveTreeAsync("P").Preserve();
            var snap2 = SnapshotOnCompletion(rm2, () => "P=" + Director.ContainsScene("P") + " I=" + Director.ContainsScene("I"));
            await HoldAsync("K4 (2) remove waits", () => Pending(rm2));
            Director.SceneLoadGates.Remove("I");
            gateI.TrySetResult();
            var atReturn2 = await snap2;
            Note("(2) rm completion: " + atReturn2);
            Assert.That(atReturn2, Is.EqualTo("ok P=False I=False"));
            Assert.That(await iLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
        });

        [UnityTest]
        public IEnumerator K5_HookCycles_StopAndAreDiagnosable() => UniTask.ToCoroutine(async () =>
        {
            // (1) N の OnStabled が親 P の Stable を待つ（試作に関係しない）
            Build(true, ("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var pStable = new UniTaskCompletionSource();
            OnEvent = e => { if (IsState(e, SceneState.Stable, "P")) pStable.TrySetResult(); };
            Factory.OnCreated = created => { if (created.SceneResource.Identity == "N") created.StabledAction = () => pStable.Task; };
            var addP = Ops.BeginAdd("P");
            await HoldForFrames("K5 (1) add stops", () => Pending(addP.Request) && StateIs("P", SceneState.WaitLoadChildScene) && StateIs("N", SceneState.Stable));
            var rm = Director.RemoveTreeAsync("P").Preserve();
            await HoldForFrames("K5 (1) remove stops", () => Pending(rm), 30);
            Note("(1) stopped: P=WaitLoadChildScene N=Stable(OnStabled pending)");
            pStable.TrySetResult();
            await WaitAsync("K5 (1) converged after release", () => !Pending(rm));
            await rm;
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("N"), Is.False);
            OnEvent = null;
            Factory.OnCreated = null;

            // (2) C の OnLoaded が親 P の Remove を await する。試作では止まり、今の機構では止まらない
            foreach (var spike in new[] { false, true })
            {
                Build(spike, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                var addP2 = Ops.BeginAdd("P");
                await addP2.Request;
                using var hookCts = new CancellationTokenSource();
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "C")
                    {
                        created.LoadedAction = async _ =>
                        {
                            if (spike) await Director.RemoveTreeAsync("P", hookCts.Token);
                            else await Director.UnloadScene("P");
                        };
                    }
                };
                var addC = spike ? Director.BeginAddUnder((await addP2.Target)!, "C") : Ops.BeginAdd("C");
                if (!spike)
                {
                    await WaitAsync("K5 (2) baseline converges", () => !Pending(addC.Request) && !Director.ContainsScene("P") && !Director.ContainsScene("C"));
                    Note("(2) baseline addC=" + addC.Request.Status);
                    continue;
                }

                await WaitAsync("K5 (2) hook reached", () => Director.HasUnloadClaim("P"));
                await HoldForFrames("K5 (2) cycle stops", () => Pending(addC.Request) && Director.HasUnloadClaim("P") && Director.ContainsScene("C"));
                Note("(2) stopped");
                hookCts.Cancel();
                await WaitAsync("K5 (2) converged after the hook's wait is canceled", () => !Director.ContainsScene("P") && !Director.ContainsScene("C"));
                Note("(2) after release addC=" + addC.Request.Status);
                Factory.OnCreated = null;
            }

            // (3) C の OnLoaded が自分の Remove を await する
            Build(true, ("C", null, LoadType.OnDemand));
            using var selfCts = new CancellationTokenSource();
            Factory.OnCreated = created => created.LoadedAction = async _ => await Director.RemoveTreeAsync("C", selfCts.Token);
            var addSelf = Ops.BeginAdd("C");
            await WaitAsync("K5 (3) pending set", () => Director.HasPendingUnload("C"));
            await HoldForFrames("K5 (3) self-wait stops", () => Pending(addSelf.Request) && Director.ContainsScene("C"));
            Note("(3) stopped");
            selfCts.Cancel();
            await WaitAsync("K5 (3) converged", () => !Director.ContainsScene("C"));
            Note("(3) after release addSelf=" + addSelf.Request.Status);
        });

        [UnityTest]
        public IEnumerator K6_ExplicitAddOfTreeChild_DuringDrain() => UniTask.ToCoroutine(async () =>
        {
            Build(true, ("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            await Ops.BeginAdd("P").Request;
            var n1 = Director.GetCurrentLifetime("N")!;
            var gate = new UniTaskCompletionSource();
            UnloadGates["N"] = gate;
            var rm = Director.RemoveTreeAsync("P").Preserve();
            await WaitAsync("K6 N unloading", () => StateIs("N", SceneState.Unloading));
            var addN = Ops.BeginAdd("N");
            var snap = SnapshotOnCompletion(rm, () => "N=" + Director.ContainsScene("N") + " addN=" + addN.Request.Status + " createdP=" + Factory.WasCreated("P"));
            await HoldAsync("K6 addN does not revive under closing P", () => Pending(addN.Request) && Pending(rm));
            gate.TrySetResult();
            var atReturn = await snap;
            Note("rm completion: " + atReturn);
            Assert.That(atReturn, Does.StartWith("ok N=False"), "K6: N gone when Remove returns");
            Assert.That(await n1.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            var nFailure = await CaptureAsync(addN.Request);
            Note("addN outcome=" + (nFailure?.GetType().Name ?? "ok") + " P now=" + Director.ContainsScene("P") + " N now=" + Director.ContainsScene("N"));
            if (nFailure == null)
            {
                Assert.That(Director.GetCurrentLifetime("N"), Is.Not.SameAs(n1), "K6: next generation, not the old N");
            }
        });

        [UnityTest]
        public IEnumerator K7_JoinWithdrawals_ThenRemove() => UniTask.ToCoroutine(async () =>
        {
            foreach (var which in new[] { "leader", "follower", "all" })
            {
                Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                await Ops.BeginAdd("P").Request;
                Factory.OnCreated = created => { if (created.SceneResource.Identity == "C") created.PreLoadAction = ct => UniTask.Never(ct); };
                using var leaderCts = new CancellationTokenSource();
                using var followerCts = new CancellationTokenSource();
                var leader = Director.AddScene("C", null, leaderCts.Token).Preserve();
                var follower = Director.AddScene("C", null, followerCts.Token).Preserve();
                await WaitAsync("K7 C preloading", () => StateIs("C", SceneState.PreLoading));
                if (which != "follower") leaderCts.Cancel();
                if (which != "leader") followerCts.Cancel();
                await UniTask.Yield(PlayerLoopTiming.Update);
                var mid = "leader=" + leader.Status + " follower=" + follower.Status + " C=" + Director.ContainsScene("C");

                var rm = Director.RemoveTreeAsync("P").Preserve();
                var snap = SnapshotOnCompletion(rm, () => "leader=" + leader.Status + " follower=" + follower.Status + " C=" + Director.ContainsScene("C") + " flights=" + Director.SpikeAdmittedFlightCount);
                var atReturn = await snap;
                Note(which + " after withdraw: " + mid + " | rm completion: " + atReturn);
                Assert.That(atReturn, Does.StartWith("ok ").And.EndsWith("C=False flights=0"), "K7 " + which);
                Assert.That(Pending(leader) || Pending(follower), Is.False, "K7 " + which + ": both requests settled");
                Factory.OnCreated = null;
            }
        });

        [UnityTest]
        public IEnumerator K8_DemandLostAfterPoNR_ThenRemove() => UniTask.ToCoroutine(async () =>
        {
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["C"] = gate;
            using var cts = new CancellationTokenSource();
            var addC = Director.AddScene("C", null, cts.Token).Preserve();
            await WaitAsync("K8 C loading", () => StateIs("C", SceneState.Loading));
            var cLife = Director.GetCurrentLifetime("C")!;
            cts.Cancel();
            var rm = Director.RemoveTreeAsync("P").Preserve();
            var snap = SnapshotOnCompletion(rm, () => "C=" + Director.ContainsScene("C") + " addC=" + addC.Status);
            await HoldAsync("K8 remove waits", () => Pending(rm));
            Director.SceneLoadGates.Remove("C");
            gate.TrySetResult();
            var atReturn = await snap;
            Note("rm completion: " + atReturn + " cReachedStable=" + (IndexOf("Stable:C") >= 0));
            Assert.That(atReturn, Does.StartWith("ok C=False"));
            Assert.That(await cLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            Assert.That(IndexOf("Stable:C"), Is.GreaterThanOrEqualTo(0), "K8: C reached Stable before being drained");
        });

        [UnityTest]
        public IEnumerator K9_OldAfterUnload_BeforeNextGeneration() => UniTask.ToCoroutine(async () =>
        {
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            await Ops.BeginAdd("C").Request;
            var p1 = Director.GetCurrentLifetime("P")!;
            var hook = new UniTaskCompletionSource();
            Factory.GetCreated("P").AfterUnLoadAction = () => hook.Task;
            var rm = Director.RemoveTreeAsync("P").Preserve();
            await WaitAsync("K9 P after-unloading", () => StateIs("P", SceneState.AfterUnloading));
            var next = Ops.BeginAdd("C");
            string? rmAtP2 = null;
            Factory.OnCreated = created => { if (created.SceneResource.Identity == "P") rmAtP2 = rm.Status.ToString(); };
            await HoldAsync("K9 next waits", () => Pending(next.Request) && rmAtP2 == null);
            hook.TrySetResult();
            await rm;
            await next.Request;
            Note("rm status when P2 was created=" + rmAtP2);
            Assert.That(IndexOf("Removed:P"), Is.LessThan(IndexOf("PreLoading:P", 2)), "K9: P1 Removed before P2 PreLoading");
            Assert.That(rmAtP2, Is.EqualTo("Succeeded"), "K9: P1's Remove returned without waiting for P2");
            Assert.That(Director.GetCurrentLifetime("P"), Is.Not.SameAs(p1));
        });

        [UnityTest]
        public IEnumerator K10_RemoveWaiterCanceled_DrainContinues() => UniTask.ToCoroutine(async () =>
        {
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            await Ops.BeginAdd("C").Request;
            var pLife = Director.GetCurrentLifetime("P")!;
            var cLife = Director.GetCurrentLifetime("C")!;
            var hook = new UniTaskCompletionSource();
            Factory.GetCreated("C").PreUnLoadAction = () => hook.Task;
            using var waitCts = new CancellationTokenSource();
            var rm = Director.RemoveTreeAsync("P", waitCts.Token).Preserve();
            await WaitAsync("K10 C hook", () => Factory.GetCreated("C").PreUnLoadCalled);
            waitCts.Cancel();
            var waiterFailure = await CaptureAsync(rm);
            Note("waiter outcome=" + waiterFailure?.GetType().Name + " " + waiterFailure?.Message);
            Assert.That(waiterFailure, Is.InstanceOf<OperationCanceledException>(), "K10: the waiter is canceled");
            Assert.That(Director.ContainsScene("P"), Is.True, "K10: P still closing after the waiter left");
            hook.TrySetResult();
            await WaitAsync("K10 drain finished", () => !Director.ContainsScene("P"));
            Assert.That(await cLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            Assert.That(await pLife.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            Assert.That(Director.UnloadClaimCount + Director.InFlightOperationCount + Director.SpikeAdmittedFlightCount, Is.EqualTo(0));
        });

        [UnityTest]
        public IEnumerator K11_ReleaseFailureAndClose_AreNotRemoved() => UniTask.ToCoroutine(async () =>
        {
            // (1) 子の Unity の unload が例外を投げる
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            await Ops.BeginAdd("C").Request;
            var pLife = Director.GetCurrentLifetime("P")!;
            var cLife = Director.GetCurrentLifetime("C")!;
            Director.UnitySceneUnloadAction = id => id == "C"
                ? UniTask.FromException(new InvalidOperationException("unity unload failed: C"))
                : UniTask.CompletedTask;
            var failure = await CaptureAsync(Director.RemoveTreeAsync("P"));
            Note("(1) remove outcome=" + failure?.GetType().Name + " " + failure?.Message);
            Assert.That(failure, Is.InstanceOf<InvalidOperationException>(), "K11 (1): Remove fails");
            Assert.That(StateIs("C", SceneState.Unloading) && cLife.Ended.Status == UniTaskStatus.Pending, Is.True, "K11 (1): C left, not ended");
            Assert.That(Director.IsSceneStable("P") && pLife.Ended.Status == UniTaskStatus.Pending, Is.True, "K11 (1): P not ended");
            Assert.That(CountEvents("Removed:C") + CountEvents("Removed:P"), Is.EqualTo(0), "K11 (1): nothing reported as Removed");
            Director.UnitySceneUnloadAction = null;

            // (2) drain の途中の Director の閉鎖
            Build(true, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Ops.BeginAdd("P").Request;
            await Ops.BeginAdd("C").Request;
            var pLife2 = Director.GetCurrentLifetime("P")!;
            var cLife2 = Director.GetCurrentLifetime("C")!;
            var hook = new UniTaskCompletionSource();
            Factory.GetCreated("C").PreUnLoadAction = () => hook.Task;
            var rm = Director.RemoveTreeAsync("P").Preserve();
            await WaitAsync("K11 (2) C hook", () => Factory.GetCreated("C").PreUnLoadCalled);
            Director.Dispose();
            hook.TrySetResult();
            var closeFailure = await CaptureAsync(rm);
            Note("(2) remove outcome=" + closeFailure?.GetType().Name);
            Assert.That(closeFailure, Is.InstanceOf<ObjectDisposedException>(), "K11 (2): closing fails the Remove");
            Assert.That(await pLife2.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed));
            Assert.That(await cLife2.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed));
            Assert.That(CountEvents("Removed:P"), Is.EqualTo(0), "K11 (2): not reported as Removed");
        });
    
        /// <summary>
        /// K12（1 回目の run の後に足した場合。§3.5）: 自分を対象にした Add を持たない個体（IncrementalAlways の子・NecessaryAlways の子・
        /// 子の Add が自動で作った祖先）を、締切の後のロード中に直接 Remove する。保留を消費するのは「その個体を対象にした Add」だけ。
        /// </summary>
        [UnityTest]
        public IEnumerator K12_PendingWithoutTargetAdd_DirectRemove() => UniTask.ToCoroutine(async () =>
        {
            foreach (var spike in new[] { false, true })
            {
                foreach (var kind in new[] { "incremental", "necessary", "ancestor" })
                {
                    string victim;
                    UniTask add;
                    var gate = new UniTaskCompletionSource();
                    if (kind == "incremental")
                    {
                        Build(spike, ("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
                        victim = "I";
                        Director.SceneLoadGates["I"] = gate;
                        add = Ops.BeginAdd("P").Request.Preserve();
                    }
                    else if (kind == "necessary")
                    {
                        Build(spike, ("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                        victim = "N";
                        Director.SceneLoadGates["N"] = gate;
                        add = Ops.BeginAdd("P").Request.Preserve();
                    }
                    else
                    {
                        Build(spike, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                        victim = "P";
                        Director.SceneLoadGates["P"] = gate;
                        add = Ops.BeginAdd("C").Request.Preserve(); // P は C の Add が祖先として作る
                    }

                    await WaitAsync("K12 " + kind + " loading", () => StateIs(victim, SceneState.Loading));
                    var life = Director.GetCurrentLifetime(victim)!;
                    var remove = (spike ? Director.RemoveTreeAsync(victim) : Director.UnloadScene(victim)).Preserve();
                    if (!spike)
                    {
                        await remove;
                    }

                    Director.SceneLoadGates.Remove(victim);
                    gate.TrySetResult();
                    await WaitAsync("K12 " + kind + " add settled", () => add.Status != UniTaskStatus.Pending);
                    var leftStable = false;
                    var removeStuck = false;
                    try
                    {
                        await HoldForFrames("K12 " + kind + " observe", () => true, 60);
                        leftStable = Director.IsSceneStable(victim) && life.Ended.Status == UniTaskStatus.Pending;
                        removeStuck = remove.Status == UniTaskStatus.Pending;
                    }
                    finally
                    {
                        Note((spike ? "spike " : "baseline ") + kind + ": victimStableNotEnded=" + leftStable
                             + " pending=" + Director.HasPendingUnload(victim) + " removeStatus=" + remove.Status);
                    }

                    CaptureAsync(remove).Forget();
                    CaptureAsync(add).Forget();
                }
            }
        });
    }
}
