#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneOperationTests
    {
        [UnityTest]
        public IEnumerator ParentOwnsChild_DuplicateUnloadJoins_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Director.AddScene("P", null, CancellationToken.None);
            await Director.AddScene("C", null, CancellationToken.None);
            var child = Factory.GetCreated("C");
            var childLifetime = Director.GetCurrentLifetime("C")!;
            var hookGate = new UniTaskCompletionSource();
            var hookCalls = 0;
            child.PreUnLoadAction = () =>
            {
                hookCalls++;
                return hookGate.Task;
            };
            var endedObservations = 0;
            async UniTaskVoid ObserveEnded()
            {
                await childLifetime.Ended;
                endedObservations++;
            }

            ObserveEnded().Forget();
            SceneOperation? late = null;
            var lateIssued = false;
            OnEvent = sceneEvent =>
            {
                // 発行の前に印を立てる。後発が同期に通知を送り直しても、ここから再び発行しない。
                if (IsState(sceneEvent, SceneState.PreUnloading, "C") && !lateIssued)
                {
                    lateIssued = true;
                    late = Ops.BeginUnload("C");
                }
            };

            var parentUnload = Continued.Clean(Director.UnloadScene("P"), "P", "C").Preserve();
            await WaitAsync("AC2 hook reached", () => hookCalls >= 1);
            // 二重処理の観測を最初の assert に置く（後発が C を再び処理すれば、ここで通知かフックが 2 回になる）。
            Assert.That(CountEvents("PreUnloading:C"), Is.EqualTo(1), "AC2: notification once at the hook");
            Assert.That(hookCalls, Is.EqualTo(1), "AC2: hook once at the hook");
            Assert.That(late, Is.Not.Null, "AC2: late Unload issued from the notification");
            await HoldAsync(
                "AC2 late joins the leader",
                () => parentUnload.Status == UniTaskStatus.Pending);
            Continued.Replaced("AC2 late joins the leader", late!.Value.Request.Status == UniTaskStatus.Pending, true, false);
            Assert.That(await late!.Value.Target, Is.SameAs(childLifetime), "AC2: late Unload targets C");

            hookGate.TrySetResult();
            await parentUnload;
            await late.Value.Request;
            OnEvent = null;
            Assert.That(CountEvents("PreUnloading:C"), Is.EqualTo(1), "AC2: notification once");
            Assert.That(hookCalls, Is.EqualTo(1), "AC2: hook once");
            Assert.That(UnloadCount("C"), Is.EqualTo(1), "AC2: Unity unload once");
            Assert.That(CountEvents("Removed:C"), Is.EqualTo(1), "AC2: Removed once");
            Assert.That(endedObservations, Is.EqualTo(1), "AC2: Ended once");
            Continued.Seen("G2 G4", "P の Unload の戻りの時点で、C・P の hook の対と実体が 1 回ずつ片付いている");
            Assert.That(Director.UnloadClaimCount, Is.EqualTo(0), "AC2: no claim left");
        });

        [UnityTest]
        public IEnumerator ReentrantRemoval_KeepsSuccessorPendingUnload_Continued()
            => Continued.Test(async () =>
        {
            foreach (var path in new[] { "cancel", "failure", "pending" })
            {
                var scene = "AC2 " + path;
                BuildTree(("Solo", null, LoadType.OnDemand));
                var firstCreated = true;
                var failGate = new UniTaskCompletionSource();
                Factory.OnCreated = created =>
                {
                    if (!firstCreated)
                    {
                        return;
                    }

                    firstCreated = false;
                    if (path == "cancel")
                    {
                        created.PreLoadAction = ct => UniTask.Never(ct);
                    }
                    else if (path == "failure")
                    {
                        created.PreLoadAction = async _ =>
                        {
                            await failGate.Task;
                            throw new InvalidOperationException("preload failed: " + scene);
                        };
                    }
                };

                var oldGate = new UniTaskCompletionSource();
                var successorGate = new UniTaskCompletionSource();
                if (path == "pending")
                {
                    Director.SceneLoadGates["Solo"] = oldGate;
                }

                var terminal = path == "pending" ? "Removed:Solo" : "CancelCleanedUp:Solo";
                ISceneInstance? successorInstance = null;
                SceneOperation? successor = null;
                SceneOperation? successorRemove = null;
                OnEvent = sceneEvent =>
                {
                    if (successor != null || (EventName(sceneEvent) != terminal && EventName(sceneEvent) != "CancelCleanedUp:Solo"))
                    {
                        return;
                    }

                    Director.SceneLoadGates["Solo"] = successorGate;
                    successor = Ops.BeginAdd("Solo");
                    successorInstance = ((IScenes)Director).Find("Solo");
                    successorRemove = Ops.BeginUnload("Solo");
                };

                var old = Ops.BeginAdd("Solo");
                var oldInstance = ((IScenes)Director).Find("Solo")!;
                if (path == "pending")
                {
                    await WaitAsync(scene + " old loading", () => StateIs("Solo", SceneState.Loading));
                    await Ops.BeginUnload("Solo").Request;
                    Continued.Replaced(scene + ": old deferred", Director.HasPendingUnload("Solo"), true, false);
                    oldGate.TrySetResult();
                }
                else
                {
                    await WaitAsync(scene + " old preloading", () => StateIs("Solo", SceneState.PreLoading));
                    if (path == "cancel")
                    {
                        await Ops.BeginUnload("Solo").Request;
                    }
                    else
                    {
                        failGate.TrySetResult();
                    }
                }

                await WaitAsync(scene + " old returned", () => old.Request.Status != UniTaskStatus.Pending);
                var oldFailure = await CaptureAsync(old.Request);
                Assert.That(oldFailure, path == "failure" ? Is.InstanceOf<InvalidOperationException>() : Is.Null, scene + ": old result");
                Continued.Seen("G1", scene + ": 前の Add が決着");
                Assert.That(successor, Is.Not.Null, scene + ": successor issued from the terminal notification");
                await successorRemove!.Value.Request;
                Assert.That(successorInstance, Is.Not.Null.And.Not.SameAs(oldInstance), scene + ": 次の個体は別の個体");
                Assert.That(Continued.IsEnded(oldInstance), Is.True, scene + ": 前の個体は終わっている");
                Continued.Premise(scene + ": 次の個体がロードの途中に居る", StateIs("Solo", SceneState.Loading), true, false);
                Continued.Replaced(scene + " successor keeps its pending unload", StateIs("Solo", SceneState.Loading) && Director.HasPendingUnload("Solo"), true, false);

                successorGate.TrySetResult();
                await WaitAsync(scene + " successor removed", () => !Director.ContainsScene("Solo"));
                await successor!.Value.Request;
                Continued.Replaced(scene + ": 次の世代が登録された", await successor.Value.Target != null, true, false);
                Continued.Seen("G1", scene + ": 次の Add と Unload が決着");
                Assert.That((await Within(successorInstance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), scene + ": successor removed");
                Continued.AssertClean(scene, "Solo");
                Continued.AssertNoOverlap();
                Continued.Seen("G2", scene + ": 前と次の個体が終わり、片付いている");
                OnEvent = null;
                Director.Dispose();
            }
        });

        [UnityTest]
        public IEnumerator ReentrantRemoval_KeepsSuccessorPendingUnload_Substitute()
            => Continued.Test(async () =>
        {
            // 元の件は、終わりの通知の中で次の個体の Add と Unload を続けて出す。候補では、次の個体が PreLoad も始めずに終わるので、
            // 前と次の実体が重ならない事（G6）を観測できない。ここでは次の個体のロードを始めさせてから Unload を出す。
            foreach (var path in new[] { "cancel", "failure", "pending" })
            {
                var scene = "AC2 substitute " + path;
                BuildTree(("Solo", null, LoadType.OnDemand));
                Continued.NextCase();
                var firstCreated = true;
                var failGate = new UniTaskCompletionSource();
                Factory.OnCreated = created =>
                {
                    if (!firstCreated)
                    {
                        return;
                    }

                    firstCreated = false;
                    if (path == "cancel")
                    {
                        created.PreLoadAction = ct => UniTask.Never(ct);
                    }
                    else if (path == "failure")
                    {
                        created.PreLoadAction = async _ =>
                        {
                            await failGate.Task;
                            throw new InvalidOperationException("preload failed: " + scene);
                        };
                    }
                };

                var oldGate = new UniTaskCompletionSource();
                var successorGate = new UniTaskCompletionSource();
                if (path == "pending")
                {
                    Director.SceneLoadGates["Solo"] = oldGate;
                }

                ISceneInstance? successorInstance = null;
                SceneOperation? successor = null;
                OnEvent = sceneEvent =>
                {
                    if (successor != null || (EventName(sceneEvent) != "Removed:Solo" && EventName(sceneEvent) != "CancelCleanedUp:Solo"))
                    {
                        return;
                    }

                    Director.SceneLoadGates["Solo"] = successorGate;
                    successor = Ops.BeginAdd("Solo");
                    successorInstance = ((IScenes)Director).Find("Solo");
                };

                var old = Ops.BeginAdd("Solo");
                var oldInstance = ((IScenes)Director).Find("Solo")!;
                await WaitAsync(scene + " old held", () => StateIs("Solo", path == "pending" ? SceneState.Loading : SceneState.PreLoading));
                if (path == "failure")
                {
                    failGate.TrySetResult();
                }
                else
                {
                    await Ops.BeginUnload("Solo").Request;
                    oldGate.TrySetResult();
                }

                await WaitAsync(scene + " old returned", () => old.Request.Status != UniTaskStatus.Pending);
                var oldFailure = await CaptureAsync(old.Request);
                Assert.That(oldFailure, path == "failure" ? Is.InstanceOf<InvalidOperationException>() : Is.Null, scene + ": old result");
                Continued.Seen("G1", scene + ": 前の Add が決着");
                Assert.That(successor, Is.Not.Null, scene + ": successor issued from the terminal notification");
                Assert.That(successorInstance, Is.Not.Null.And.Not.SameAs(oldInstance), scene + ": 次の個体は別の個体");
                await WaitAsync(scene + " successor loading", () => StateIs("Solo", SceneState.Loading));
                Continued.Premise(scene + ": 終わりの通知の中で出した次の個体が、ロードの途中に居る", SceneLedger.Started("Solo") && !Continued.IsEnded(successorInstance));
                Assert.That(Continued.IsEnded(oldInstance), Is.True, scene + ": 前の個体は終わっている");
                Assert.That(Continued.LeftOf(oldInstance), Is.Empty, scene + ": 次の個体のロードの途中で、前の個体は片付いている");
                Continued.AssertNoOverlap();
                Continued.Seen("G6", scene + ": 次の個体の始まりは、前の個体の返却の後。重なりなし");

                var removed = Continued.CleanOf(((IScenes)Director).Remove(successorInstance!), successorInstance!).Preserve();
                successorGate.TrySetResult();
                Assert.That((await Within(removed)).Reason, Is.EqualTo(SceneEndReason.Removed), scene + ": successor removed");
                await successor!.Value.Request;
                Continued.Seen("G1", scene + ": 次の Add と撤去が決着");
                Assert.That(Director.ContainsScene("Solo"), Is.False, scene + ": 名前が空く");
                Continued.AssertClean(scene, "Solo");
                Continued.Seen("G2", scene + ": 撤去の決着の時点で次の個体が、最後に前と次の両方が片付いている");
                OnEvent = null;
                Director.Dispose();
            }
        });

        [UnityTest]
        public IEnumerator Reentry_DoesNotAdoptOldTarget_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            await Director.AddScene("Solo", null, CancellationToken.None);
            var oldLifetime = Director.GetCurrentLifetime("Solo")!;

            SceneOperation? reentry = null;
            OnEvent = sceneEvent =>
            {
                if (IsState(sceneEvent, SceneState.PreUnloading, "Solo") && reentry == null)
                {
                    reentry = Ops.BeginAdd("Solo");
                }
            };

            await Continued.CleanOf(Ops.BeginUnload("Solo").Request, (ISceneInstance)oldLifetime);
            OnEvent = null;
            Assert.That(reentry, Is.Not.Null, "AC2: Add issued from PreUnloading");
            await WaitAsync("AC2 reentry returned", () => reentry!.Value.Request.Status != UniTaskStatus.Pending);
            await reentry!.Value.Request;
            var newLifetime = await reentry.Value.Target;
            Assert.That(newLifetime, Is.Not.Null.And.Not.SameAs(oldLifetime), "AC2: reentry must not adopt the old instance");
            Assert.That(await oldLifetime.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
            await HoldAsync(
                "AC2 new instance alive",
                () => Director.IsSceneStable("Solo")
                      && ReferenceEquals(Director.GetCurrentLifetime("Solo"), newLifetime)
                      && newLifetime!.Ended.Status == UniTaskStatus.Pending
                      && CountEvents("PreUnloading:Solo") == 1);
                Continued.AssertNoOverlap();
                Continued.Seen("G1 G2 G6", "外す途中の Add が決着し、前の個体の返却の後に、別の個体が Stable になる");

            ISceneInstance? third = null;
            SceneOperation? addFromEnded = null;
            SceneOperation? removeFromEnded = null;
            async UniTaskVoid ReenterFromEnded(ISceneLifetime lifetime)
            {
                await lifetime.Ended;
                addFromEnded = Ops.BeginAdd("Solo");
                third = ((IScenes)Director).Find("Solo");
                removeFromEnded = Ops.BeginUnload("Solo");
            }

            ReenterFromEnded(newLifetime!).Forget();
            await Ops.BeginUnload("Solo").Request;
            Assert.That(addFromEnded, Is.Not.Null, "AC2: Add issued from Ended");
            await WaitAsync(
                "AC2 ended reentry removed",
                () => addFromEnded!.Value.Request.Status != UniTaskStatus.Pending
                      && removeFromEnded!.Value.Request.Status != UniTaskStatus.Pending
                      && !Director.ContainsScene("Solo"));
            await addFromEnded!.Value.Request;
            await removeFromEnded!.Value.Request;
            Continued.Replaced("AC2: 3 つ目の世代が登録された", await addFromEnded.Value.Target != null, true, false);
            Assert.That(third, Is.Not.Null.And.Not.SameAs((ISceneInstance)newLifetime!), "AC2: Add from Ended gets a new instance");
            Assert.That(third!.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "AC2: that instance was removed");
            Continued.AssertClean("最後", "Solo");
            Continued.Seen("G1 G2", "終わりの継続の中の Add と Unload が決着し、3 つの個体が全部片付いている");
        });

        [UnityTest]
        public IEnumerator StabledFault_RetainsTargetUntilRemoval_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("stabled hook failed");
            Factory.OnCreated = created => created.StabledAction = () => UniTask.FromException(fault);

            var faulted = Ops.BeginAdd("Solo");
            Assert.That(await CaptureAsync(faulted.Request), Is.SameAs(fault), "AC3: original exception");
            Continued.Seen("G1", "要求が元の例外で決着");
            var lifetime = await faulted.Target;
            Assert.That(lifetime, Is.Not.Null, "AC3: target retained after a Stable hook fault");
            Assert.That(await lifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC7: reclaimed after a Stable hook fault");
            Assert.That(Director.ContainsScene("Solo"), Is.False, "AC7: not left Stable");

            Factory.OnCreated = null;
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var add = Ops.BeginAdd("Solo");
            await WaitAsync("AC3 loading", () => StateIs("Solo", SceneState.Loading));
            for (var i = 0; i < 3; i++)
            {
                var deferred = Ops.BeginUnload("Solo");
                await deferred.Request;
                Assert.That(await deferred.Target, Is.Not.Null, "AC3: deferred Remove targets the loading instance");
            }

            var loadingLifetime = Director.GetCurrentLifetime("Solo")!;
            var loadingEnded = Continued.Clean(((ISceneInstance)loadingLifetime).WhenEnded, "Solo").Preserve();
            await HoldAsync("AC3 deferral is not removal", () => loadingLifetime.Ended.Status == UniTaskStatus.Pending && Director.ContainsScene("Solo"));
            Director.SceneLoadGates.Remove("Solo");
            gate.TrySetResult();
            await add.Request;
            Continued.Replaced("AC3: removed once after Stable", await loadingLifetime.Ended, SceneLifetimeEnd.Removed, SceneLifetimeEnd.CancelCleanedUp);
            await Within(loadingEnded);
            Continued.Replaced("AC3: one removal per instance", CountEvents("Removed:Solo"), 2, 1);
            Assert.That(CountEvents("Removed:Solo") + CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(2), "G4: 終わりの通知は個体ごとに 1 回");
            Continued.Seen("G2 G4", "2 つの個体が終わりの時点で片付き、終わりの通知は 1 回ずつ");

            await Ops.BeginAdd("Solo").Request;
            var closing = Director.GetCurrentLifetime("Solo")!;
            Director.Dispose();
            Assert.That(await closing.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed), "AC3: disposal is not reported as Removed");
            Continued.Replaced("AC3: no Removed on disposal", CountEvents("Removed:Solo"), 2, 1);
            Assert.That(CountEvents("Removed:Solo") + CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(2), "G10: 閉鎖では終わりを通知しない");
            Continued.Seen("G10", "閉鎖で DirectorClosed に決着");
        });
    }
}
