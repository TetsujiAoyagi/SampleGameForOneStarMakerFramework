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

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 要求と対象個体の対応を、テストごとの合成木と実 SceneDirector（I/O だけ差し替え）で対照する。
    /// 合流・既存・撤去中は参照の同一性と終了の回数を見る。待ちはシグナルと有限のフレーム上限。
    /// </summary>
    [TestFixture]
    public sealed partial class SceneOperationTests : SceneOperationTestBase
    {
        /// <summary>
        /// 同じ in-flight Add の先発と後発、既存個体への Add、重複 Remove は同じ個体の寿命を受け、終わりを一度ずつ受ける。
        /// 先発は通常 API と追跡付きの両方で試す。
        /// </summary>
        [UnityTest]
        public IEnumerator JoinAndRepeat_ShareOnlyOneLifetime()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));

            // 通常 API の先発に、追跡付きの後発が 2 件合流する。
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var leader = Director.AddScene("Solo", null, CancellationToken.None);
            var follower1 = Ops.BeginAdd("Solo");
            var follower2 = Ops.BeginAdd("Solo");
            await WaitAsync("AC2 loading", () => StateIs("Solo", SceneState.Loading));
            Director.SceneLoadGates.Remove("Solo");
            gate.TrySetResult();
            await leader;
            await follower1.Request;
            await follower2.Request;
            var first = await follower1.Target;
            Assert.That(first, Is.Not.Null, "AC2: joined Add has a target");
            Assert.That(await follower2.Target, Is.SameAs(first), "AC2: followers share the leader's lifetime");
            Assert.That(Director.GetCurrentLifetime("Solo"), Is.SameAs(first), "AC2: target is the current instance");
            Assert.That(Director.UnitySceneLoadCallCounts["Solo"], Is.EqualTo(1), "AC2: loaded once");

            var existing = Ops.BeginAdd("Solo");
            await existing.Request;
            Assert.That(await existing.Target, Is.SameAs(first), "AC2: Add to the existing instance");

            // 重複 Remove は同じ個体を相手にし、終わりは一度だけ。
            var unloadGate = new UniTaskCompletionSource();
            Director.UnitySceneUnloadAction = _ => unloadGate.Task;
            var endedObservations = 0;
            async UniTaskVoid ObserveEnded(ISceneLifetime lifetime)
            {
                await lifetime.Ended;
                endedObservations++;
            }

            ObserveEnded(first!).Forget();
            ObserveEnded(first!).Forget();
            var remove1 = Ops.BeginUnload("Solo");
            await WaitAsync("AC2 unloading", () => StateIs("Solo", SceneState.Unloading));
            var remove2 = Ops.BeginUnload("Solo");
            Assert.That(await remove2.Target, Is.SameAs(first), "AC2: repeated Remove targets the same instance");
            unloadGate.TrySetResult();
            await remove1.Request;
            await remove2.Request;
            Assert.That(await remove1.Target, Is.SameAs(first), "AC2: Remove target");
            Assert.That(await first!.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC2: ended by removal");
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(1), "AC2: removed once");
            Assert.That(endedObservations, Is.EqualTo(2), "AC2: each waiter observes the end once");
            Director.UnitySceneUnloadAction = null;

            // 追跡付きの先発に、通常 API の後発が合流する。次の個体は別の参照。
            var gate2 = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate2;
            var trackedLeader = Ops.BeginAdd("Solo");
            var plainFollower = Director.AddScene("Solo", null, CancellationToken.None);
            await WaitAsync("AC2 second loading", () => StateIs("Solo", SceneState.Loading));
            Director.SceneLoadGates.Remove("Solo");
            gate2.TrySetResult();
            await trackedLeader.Request;
            await plainFollower;
            var second = await trackedLeader.Target;
            Assert.That(second, Is.Not.Null.And.Not.SameAs(first), "AC2: next instance has a new lifetime");
            Assert.That(Director.GetCurrentLifetime("Solo"), Is.SameAs(second));
            Assert.That(Director.UnitySceneLoadCallCounts["Solo"], Is.EqualTo(2), "AC2: second instance loaded once");
        });

        /// <summary>
        /// PreUnloading の通知から同期で発行した Add は、その場で待たず、旧個体の終了の後に別の参照を受ける。
        /// 旧個体の Ended から同期で同じ名前の Add と Remove を発行すると、その新しい個体だけが撤去される。
        /// </summary>
        [UnityTest]
        public IEnumerator Reentry_DoesNotAdoptOldTarget()
            => UniTask.ToCoroutine(async () =>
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

            await Ops.BeginUnload("Solo").Request;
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

            SceneOperation? addFromEnded = null;
            SceneOperation? removeFromEnded = null;
            async UniTaskVoid ReenterFromEnded(ISceneLifetime lifetime)
            {
                await lifetime.Ended;
                addFromEnded = Ops.BeginAdd("Solo");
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
            var third = await addFromEnded.Value.Target;
            Assert.That(third, Is.Not.Null.And.Not.SameAs(newLifetime), "AC2: Add from Ended gets a new instance");
            Assert.That(third!.Ended.Status, Is.EqualTo(UniTaskStatus.Succeeded), "AC2: that instance was removed");
        });

        /// <summary>
        /// 旧 A の取消の掃除・失敗回収・保留の消費の通知から同じ名前へ再入し、B を Loading に止めて Remove する。
        /// A の復帰後も B の保留は残り、解放後に B が消える。
        /// </summary>
        [UnityTest]
        public IEnumerator ReentrantRemoval_KeepsSuccessorPendingUnload()
            => UniTask.ToCoroutine(async () =>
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
                SceneOperation? successor = null;
                SceneOperation? successorRemove = null;
                OnEvent = sceneEvent =>
                {
                    if (successor != null || EventName(sceneEvent) != terminal)
                    {
                        return;
                    }

                    Director.SceneLoadGates["Solo"] = successorGate;
                    successor = Ops.BeginAdd("Solo");
                    successorRemove = Ops.BeginUnload("Solo");
                };

                var old = Ops.BeginAdd("Solo");
                if (path == "pending")
                {
                    await WaitAsync(scene + " old loading", () => StateIs("Solo", SceneState.Loading));
                    await Ops.BeginUnload("Solo").Request;
                    Assert.That(Director.HasPendingUnload("Solo"), Is.True, scene + ": old deferred");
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
                Assert.That(successor, Is.Not.Null, scene + ": successor issued from the terminal notification");
                await successorRemove!.Value.Request;
                await HoldAsync(
                    scene + " successor keeps its pending unload",
                    () => StateIs("Solo", SceneState.Loading) && Director.HasPendingUnload("Solo"));

                successorGate.TrySetResult();
                await WaitAsync(scene + " successor removed", () => !Director.ContainsScene("Solo"));
                await successor!.Value.Request;
                var successorLifetime = await successor.Value.Target;
                Assert.That(await successorLifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), scene + ": successor removed");
                OnEvent = null;
                Director.Dispose();
            }
        });

        /// <summary>
        /// PreLoad の取消（Unload による）は Add を正常復帰させ、対象は CancelCleanedUp で終わる。生成前の失敗は対象なしで元例外。
        /// 対象の無い Remove は後発の個体に結び付かない。外部トークンで取り消した先発は OperationCanceledException、
        /// 合流者は自分の需要で個体を続け、正常に戻る（SS-1 の §4.10「先発の取消で合流者にも OCE」を変える行）。
        /// </summary>
        [UnityTest]
        public IEnumerator CancelAndMissing_DistinguishTarget()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            Factory.OnCreated = created => created.PreLoadAction = ct => UniTask.Never(ct);

            var canceled = Ops.BeginAdd("Solo");
            await WaitAsync("AC3 preloading", () => StateIs("Solo", SceneState.PreLoading));
            await Ops.BeginUnload("Solo").Request;
            await canceled.Request;
            var canceledLifetime = await canceled.Target;
            Assert.That(canceledLifetime, Is.Not.Null, "AC3: canceled Add keeps its target");
            Assert.That(await canceledLifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.CancelCleanedUp), "AC3: CancelCleanedUp");

            var missing = Ops.BeginAdd("Missing");
            var missingFailure = await CaptureAsync(missing.Request);
            Assert.That(missingFailure, Is.InstanceOf<InvalidOperationException>(), "AC3: original exception");
            Assert.That(await missing.Target, Is.Null, "AC3: no target before creation");

            var noTargetRemove = Ops.BeginUnload("Solo");
            await noTargetRemove.Request;
            Assert.That(await noTargetRemove.Target, Is.Null, "AC3: Remove without a target");
            Factory.OnCreated = null;
            var later = Ops.BeginAdd("Solo");
            await later.Request;
            Assert.That(await later.Target, Is.Not.Null, "AC3: later Add has its own target");
            await Ops.BeginUnload("Solo").Request;

            var preLoadGate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.PreLoadAction = ct => preLoadGate.Task.AttachExternalCancellation(ct);
            using var cts = new CancellationTokenSource();
            var externalLeader = Director.AddScene("Solo", null, cts.Token);
            var follower = Ops.BeginAdd("Solo");
            await WaitAsync("AC3 external preloading", () => StateIs("Solo", SceneState.PreLoading));
            cts.Cancel();
            Assert.That(await CaptureAsync(externalLeader), Is.InstanceOf<OperationCanceledException>(), "AC3: leader canceled");
            preLoadGate.TrySetResult();
            Assert.That(await CaptureAsync(follower.Request), Is.Null, "AC3: follower returns normally on its own demand");
            var followerLifetime = await follower.Target;
            Assert.That(followerLifetime, Is.Not.Null, "AC3: follower keeps the selected target");
            Assert.That(Director.IsSceneStable("Solo"), Is.True, "AC3: the instance continues");
            Assert.That(followerLifetime!.Ended.Status, Is.EqualTo(UniTaskStatus.Pending), "AC3: not canceled by the leader");
            await Ops.BeginUnload("Solo").Request;
            Assert.That(await followerLifetime.Ended, Is.EqualTo(SceneLifetimeEnd.Removed));
        });

        /// <summary>
        /// Stable 後のフック例外は同じ例外を要求へ返し、対象は null にしない。個体は失敗として回収される（SS-1 の N5・AC7。以前は後の実撤去まで残った）。
        /// 保留を繰り返しても取消・保留を実撤去と扱わない。Director の解体は Removed と報告しない。
        /// </summary>
        [UnityTest]
        public IEnumerator StabledFault_RetainsTargetUntilRemoval()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("stabled hook failed");
            Factory.OnCreated = created => created.StabledAction = () => UniTask.FromException(fault);

            var faulted = Ops.BeginAdd("Solo");
            Assert.That(await CaptureAsync(faulted.Request), Is.SameAs(fault), "AC3: original exception");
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
            await HoldAsync("AC3 deferral is not removal", () => loadingLifetime.Ended.Status == UniTaskStatus.Pending && Director.ContainsScene("Solo"));
            Director.SceneLoadGates.Remove("Solo");
            gate.TrySetResult();
            await add.Request;
            Assert.That(await loadingLifetime.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC3: removed once after Stable");
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(2), "AC3: one removal per instance");

            await Ops.BeginAdd("Solo").Request;
            var closing = Director.GetCurrentLifetime("Solo")!;
            Director.Dispose();
            Assert.That(await closing.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed), "AC3: disposal is not reported as Removed");
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(2), "AC3: no Removed on disposal");
        });

        /// <summary>
        /// 親 P の通常の OnDemand 子 C の PreUnloading 通知から一度だけ C に Unload を発行する。後発は先発（P の撤去）に合流し、
        /// C の通知・フック・実撤去・Removed・Ended は各 1 回。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentOwnsChild_DuplicateUnloadJoins()
            => UniTask.ToCoroutine(async () =>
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

            var parentUnload = Director.UnloadScene("P");
            await WaitAsync("AC2 hook reached", () => hookCalls >= 1);
            // 二重処理の観測を最初の assert に置く（後発が C を再び処理すれば、ここで通知かフックが 2 回になる）。
            Assert.That(CountEvents("PreUnloading:C"), Is.EqualTo(1), "AC2: notification once at the hook");
            Assert.That(hookCalls, Is.EqualTo(1), "AC2: hook once at the hook");
            Assert.That(late, Is.Not.Null, "AC2: late Unload issued from the notification");
            await HoldAsync(
                "AC2 late joins the leader",
                () => late!.Value.Request.Status == UniTaskStatus.Pending && parentUnload.Status == UniTaskStatus.Pending);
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
            Assert.That(Director.UnloadClaimCount, Is.EqualTo(0), "AC2: no claim left");
        });

        /// <summary>
        /// SS-2 AC5: 親 P の撤去の中で子 D の取消の callback が投げても、例外は 1 回記録して進む。P は D の終端と、別の先発が持つ
        /// X の終端を待ってから終わり、旧い Unload は正常に戻る。callback から出した C への合流は C の終わりで起き、通過待ちの Add は
        /// P の終わりの後に次の世代で Ready になる。
        /// 別の木では同じ相の兄弟の一方の hook が投げても、他方のフックが決着するまで親は未決着で、その後に正常に戻る。
        /// </summary>
        [UnityTest]
        public IEnumerator FailedParent_ReleasesOnlyUnstartedClaims()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("C", "P", LoadType.OnDemand),
                ("X", "P", LoadType.OnDemand),
                ("D", "P", LoadType.OnDemand));
            await Director.AddScene("P", null, CancellationToken.None);
            await Director.AddScene("C", null, CancellationToken.None);
            await Director.AddScene("X", null, CancellationToken.None);

            var xGate = new UniTaskCompletionSource();
            UnloadGates["X"] = xGate;
            var xUnload = Director.UnloadScene("X");
            await WaitAsync("AC2 X held by another leader", () => StateIs("X", SceneState.Unloading));

            SceneOperation? cJoin = null;
            SceneOperation? pAdd = null;
            var cancelFailure = new InvalidOperationException("cancel callback failed");
            var dStop = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity != "D")
                {
                    return;
                }

                // 取消のコールバックだけを登録し、D の PreLoad は dStop を解放するまで止める
                // （他の取消待ちを同じトークンに登録すると、そちらが先に走ってこのコールバックを外しうる）。
                created.PreLoadAction = async ct =>
                {
                    ct.Register(() =>
                    {
                        cJoin = Ops.BeginUnload("C");
                        pAdd = Ops.BeginAdd("P");
                        throw cancelFailure;
                    });
                    await dStop.Task;
                    ct.ThrowIfCancellationRequested();
                };
            };
            var dAdd = Ops.BeginAdd("D");
            await WaitAsync("AC2 D preloading", () => StateIs("D", SceneState.PreLoading));
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: cancel callback of D .*cancel callback failed"));

            var pUnload = Director.UnloadScene("P").Preserve();
            await WaitAsync("AC2 join issued from the cancel callback", () => cJoin != null && pAdd != null);
            await HoldAsync(
                "SS-2: P waits for D and X",
                () => pUnload.Status == UniTaskStatus.Pending && Director.ContainsScene("P") && !Director.GetCurrentInstance("P")!.IsAvailable);

            dStop.TrySetResult();
            await WaitAsync("AC2 D canceled", () => dAdd.Request.Status != UniTaskStatus.Pending);
            await dAdd.Request;
            Assert.That(await (await dAdd.Target)!.Ended, Is.EqualTo(SceneLifetimeEnd.CancelCleanedUp), "AC2: D cleaned up");
            await HoldAsync("SS-2: P waits for X held by another leader", () => pUnload.Status == UniTaskStatus.Pending);

            xGate.TrySetResult();
            await Within(xUnload);
            Assert.That(UnloadCount("X"), Is.EqualTo(1), "AC2: X unloaded once");
            Assert.That(await CaptureAsync(pUnload), Is.Null, "SS-2 AC5: the legacy Unload of P returns normally");
            Assert.That(await CaptureAsync(cJoin!.Value.Request), Is.Null, "SS-2: the join to C settles with C's end");
            Assert.That(await CaptureAsync(pAdd!.Value.Request), Is.Null, "SS-2: the waiting Add is served by the next generation");
            Assert.That(Director.GetCurrentInstance("P")!.IsClosing, Is.False, "SS-2: the current P is the next generation");
            Assert.That(Director.ContainsScene("C"), Is.False, "SS-2: C ended with P");
            LogAssert.NoUnexpectedReceived();
            Factory.OnCreated = null;
            Director.Dispose();

            // 同じ相の兄弟の一方が失敗し、他方はフックで止まっている。
            BuildTree(("Q", null, LoadType.OnDemand), ("S1", "Q", LoadType.OnDemand), ("S2", "Q", LoadType.OnDemand));
            await Director.AddScene("Q", null, CancellationToken.None);
            await Director.AddScene("S1", null, CancellationToken.None);
            await Director.AddScene("S2", null, CancellationToken.None);
            var siblingFailure = new InvalidOperationException("S1 pre-unload failed");
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of S1 .*S1 pre-unload failed"));
            Factory.GetCreated("S1").PreUnLoadAction = () => UniTask.FromException(siblingFailure);
            var s2Gate = new UniTaskCompletionSource();
            var s2Reached = false;
            Factory.GetCreated("S2").PreUnLoadAction = () =>
            {
                s2Reached = true;
                return s2Gate.Task;
            };
            var qUnload = Director.UnloadScene("Q");
            await WaitAsync("AC2 sibling hooks", () => s2Reached && Factory.GetCreated("S1").PreUnLoadCalled);
            await HoldAsync(
                "AC2 parent unresolved while sibling runs",
                () => qUnload.Status == UniTaskStatus.Pending && Director.ContainsScene("Q"));
            s2Gate.TrySetResult();
            Assert.That(await CaptureAsync(qUnload), Is.Null, "SS-2 AC5: the hook exception is logged and the unload returns normally");
            Assert.That(Director.ContainsScene("Q") || Director.ContainsScene("S1") || Director.ContainsScene("S2"), Is.False);
        });
    }

    /// <summary>
    /// SceneOperationTests と SceneOperationBoundaryTests の共通基底。テストごとの合成木、通知の記録、名前ごとの実撤去のゲートと回数、
    /// フレーム上限つきの待ちを持つ。SceneDirectorTestBase の Factory・AssetManagement・後片付けをそのまま使う。
    /// </summary>
    public abstract class SceneOperationTestBase : SceneDirectorTestBase
    {
        protected const int FrameLimit = 120;

        private readonly List<string> _events = new();
        private readonly Dictionary<string, int> _unloads = new(StringComparer.Ordinal);

        protected ISceneOperations Ops => Director;

        /// <summary>名前ごとの実撤去のゲート。</summary>
        protected Dictionary<string, UniTaskCompletionSource> UnloadGates { get; } = new(StringComparer.Ordinal);

        /// <summary>null でなければ BuildTree の Director へ AssetManagement の代わりに渡す（解放の失敗を差し込む包み）。</summary>
        protected Runtime.AssetManagement.IAssetManagement? DirectorAssets { get; set; }

        /// <summary>通知を記録した直後に呼ぶフック（通知からの同期再入の場面）。</summary>
        protected Action<SceneEvent>? OnEvent { get; set; }

        /// <summary>(名前, 親の名前, LoadType) の並びで木を作り、新しい Director を組む。前の Director は呼び手が破棄する。</summary>
        protected TestableSceneDirector BuildTree(params (string Id, string? Parent, LoadType LoadType)[] nodes)
            => BuildTree(null, nodes);

        protected TestableSceneDirector BuildTree(ILoadingDisplay? loadingDisplay, params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            _events.Clear();
            _unloads.Clear();
            UnloadGates.Clear();
            OnEvent = null;
            Factory = new FakeSceneFactory();
            var resources = new Dictionary<string, SceneResource>(StringComparer.Ordinal);
            foreach (var node in nodes)
            {
                SceneResource? parent = node.Parent != null ? resources[node.Parent] : null;
                var resource = SceneTestHelper.CreateSceneResource(node.Id, node.LoadType, parent);
                if (parent != null)
                {
                    SceneTestHelper.AddChild(parent, resource);
                }

                CreatedSOs.Add(resource);
                resources[node.Id] = resource;
            }

            Map = SceneTestHelper.CreateSceneResourceMap(new List<SceneResource>(resources.Values).ToArray());
            CreatedSOs.Add(Map);
            Director = new TestableSceneDirector(Factory, UICommon, Map, DirectorAssets ?? AssetManagement, loadingDisplay);
            Director.OnSceneEvent.Subscribe(Record);
            Director.UnitySceneUnloadAction = id =>
            {
                _unloads.TryGetValue(id, out var count);
                _unloads[id] = count + 1;
                return UnloadGates.TryGetValue(id, out var gate) ? gate.Task : UniTask.CompletedTask;
            };
            return Director;
        }

        protected int UnloadCount(string id) => _unloads.TryGetValue(id, out var count) ? count : 0;

        protected int CountEvents(string entry)
        {
            var count = 0;
            foreach (var recorded in _events)
            {
                if (recorded == entry)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>記録した通知の中の位置（無ければ -1）。通知の順を比べる。</summary>
        protected int IndexOfEvent(string entry) => _events.IndexOf(entry);

        /// <summary>記録した通知の中の最後の位置（無ければ -1）。</summary>
        protected int LastIndexOfEvent(string entry) => _events.LastIndexOf(entry);

        protected bool StateIs(string id, SceneState state)
            => Director.ContainsScene(id) && Director.GetSceneState(id) == state;

        protected static bool IsState(SceneEvent sceneEvent, SceneState state, string id)
            => sceneEvent.Type == SceneEventType.StateChanged && sceneEvent.State == state && sceneEvent.SceneIdentify == id;

        protected static string EventName(SceneEvent sceneEvent)
            => sceneEvent.Type switch
            {
                SceneEventType.StateChanged => sceneEvent.State + ":" + sceneEvent.SceneIdentify,
                _ => sceneEvent.Type + ":" + sceneEvent.SceneIdentify,
            };

        protected async UniTask WaitAsync(string scene, Func<bool> condition)
        {
            for (var frame = 0; frame <= FrameLimit; frame++)
            {
                if (condition())
                {
                    return;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.Fail(scene + ": not reached within " + FrameLimit + " frames | " + Describe());
        }

        /// <summary>到達点から Update を 3 フレーム進め、各回で条件が保たれることを確かめる。</summary>
        protected async UniTask HoldAsync(string scene, Func<bool> condition)
        {
            Assert.That(condition(), Is.True, scene + ": at arrival | " + Describe());
            await UniTask.Yield(PlayerLoopTiming.Update);
            for (var frame = 1; frame <= 3; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
                Assert.That(condition(), Is.True, scene + ": frame " + frame + " | " + Describe());
            }
        }

        /// <summary>完了を待って例外を返す（成功なら null）。FrameLimit の上限つき（届かなければ失敗）。</summary>
        protected async UniTask<Exception?> CaptureAsync(
            UniTask task,
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0)
        {
            try
            {
                await Within(task, member, line);
                return null;
            }
            catch (AssertionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        /// <summary>
        /// FrameLimit の上限つきで完了を待つ。上限までに完了しなければ失敗にする（誤った実装で次の検査へ進まず止まる事をなくす）。
        /// 完了の後の継続は完了の source の中で同期に走るとは限らない。完了の時点の状態を読む言明は、完了の source の直接の継続で読む。
        /// </summary>
        protected async UniTask Within(UniTask task, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
        {
            using var limit = new CancellationTokenSource();
            task = task.Preserve();
            var winner = await UniTask.WhenAny(task, FrameLimitTask(limit.Token));
            limit.Cancel();
            if (winner != 0)
            {
                Assert.Fail(member + ":" + line + ": not completed within " + FrameLimit + " frames | " + Describe());
            }

            // 完了済み。例外はここで伝わる。
            await task;
        }

        /// <inheritdoc cref="Within(UniTask, string, int)"/>
        protected async UniTask<T> Within<T>(UniTask<T> task, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
        {
            using var limit = new CancellationTokenSource();
            var (completed, result) = await UniTask.WhenAny(task, FrameLimitTask(limit.Token));
            limit.Cancel();
            if (!completed)
            {
                Assert.Fail(member + ":" + line + ": not completed within " + FrameLimit + " frames | " + Describe());
            }

            return result;
        }

        /// <inheritdoc cref="Within(UniTask, string, int)"/>
        protected UniTask<ISceneInstance> Within(SceneRequest request, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
            => Within(request.AsUniTask(), member, line);

        /// <inheritdoc cref="Within(UniTask, string, int)"/>
        protected UniTask<SceneEnd> Within(SceneRemoval removal, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
            => Within(removal.AsUniTask(), member, line);

        private static UniTask FrameLimitTask(CancellationToken ct)
            => UniTask.DelayFrame(FrameLimit, PlayerLoopTiming.Update, ct).SuppressCancellationThrow().AsUniTask();

        protected string Describe()
            => "lastEvent: " + (_events.Count > 0 ? _events[_events.Count - 1] : "(none)")
               + " ops/claims: " + Director.InFlightOperationCount + "/" + Director.UnloadClaimCount;

        private void Record(SceneEvent sceneEvent)
        {
            _events.Add(EventName(sceneEvent));
            OnEvent?.Invoke(sceneEvent);
        }
    }
}
