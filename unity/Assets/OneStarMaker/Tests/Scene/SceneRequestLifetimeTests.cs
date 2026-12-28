#nullable enable

using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 要求（Add・Remove）と世代の対応: 合流・重複・通知の中からの再入・閉じた後の次の世代。
    /// テストごとの合成木と実 Director（I/O だけ差し替え）で、個体の参照の同一性と終わりの回数を見る。
    /// </summary>
    [TestFixture]
    public sealed class SceneRequestLifetimeTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        private static bool IsScene(TestSceneBase created, string id) => created.SceneResource.Identity == id;

        /// <summary>同じ世代への Add と Remove は、何度出しても同じ個体を相手にし、ロードも解放も通知も 1 回。</summary>
        [UnityTest]
        public IEnumerator JoinAndRepeat_ShareOnlyOneLifetime()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var leader = Scenes.Add("Solo");
            var follower = Scenes.Add("Solo");
            await WaitAsync("loading", () => StateIs("Solo", SceneState.Loading));
            loadGate.TrySetResult();
            var first = await Within(leader);
            Assert.That(await Within(follower), Is.SameAs(first), "the follower shares the instance");
            Assert.That(await Within(Scenes.Add("Solo")), Is.SameAs(first), "Add to the Ready instance");
            Assert.That(Scenes.Find("Solo"), Is.SameAs(first));
            Assert.That(Director.UnitySceneLoadCallCounts["Solo"], Is.EqualTo(1), "loaded once");

            var unloadGate = new UniTaskCompletionSource();
            UnloadGates["Solo"] = unloadGate;
            var remove1 = Scenes.Remove("Solo");
            await WaitAsync("unloading", () => StateIs("Solo", SceneState.Unloading));
            var remove2 = Scenes.Remove(first);
            Assert.That(remove1.Scene, Is.SameAs(first));
            await HoldAsync("both removals wait", () => !remove1.IsSettled && !remove2.IsSettled);
            unloadGate.TrySetResult();
            Assert.That((await Within(remove1)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That((await Within(remove2)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(UnloadCount("Solo"), Is.EqualTo(1), "released once");
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(1), "removed once");

            var second = await Within(Scenes.Add("Solo"));
            Assert.That(second, Is.Not.SameAs(first), "the next generation is another instance");
            Assert.That(Director.UnitySceneLoadCallCounts["Solo"], Is.EqualTo(2));
        });

        /// <summary>ロードの途中の Remove を繰り返しても、今の段の戻りの後に 1 回だけ外れ、全部が同じ終わりを受ける。</summary>
        [UnityTest]
        public IEnumerator Remove_RepeatedWhileLoading_RemovesOnceAfterTheRunningStage()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var add = Scenes.Add("Solo");
            await WaitAsync("loading", () => StateIs("Solo", SceneState.Loading));
            var instance = add.Instance!;
            var removals = new[] { Scenes.Remove(instance), Scenes.Remove(instance), Scenes.Remove(instance) };
            await HoldAsync(
                "the removal waits for the running stage",
                () => removals.All(r => !r.IsSettled) && Director.ContainsScene("Solo") && instance.WhenEnded.Status == UniTaskStatus.Pending);

            gate.TrySetResult();
            Assert.That((await Within(add.Outcome)).End?.Reason, Is.EqualTo(SceneEndReason.Removed), "the Add does not go on to Ready");
            foreach (var removal in removals)
            {
                var end = await Within(removal);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(end.ReachedReady, Is.False);
            }

            Assert.That(UnloadCount("Solo"), Is.EqualTo(1), "released once");
            Assert.That(CountEvents("CancelCleanedUp:Solo") + CountEvents("Removed:Solo"), Is.EqualTo(1), "ended once");
        });

        /// <summary>
        /// 自分の PreUnloading の通知の中の Add は、古い世代へ合流せず次の世代を得て、それは残る。
        /// 古い個体の WhenEnded の続きから出した Add と Remove は、新しい個体だけに効く。
        /// </summary>
        [UnityTest]
        public IEnumerator Reentry_DoesNotAdoptOldTarget()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var old = await Within(Scenes.Add("Solo"));
            SceneRequest? reentry = null;
            OnEvent = sceneEvent =>
            {
                if (IsState(sceneEvent, SceneState.PreUnloading, "Solo") && reentry == null)
                {
                    reentry = Scenes.Add("Solo");
                }
            };

            Assert.That((await Within(Scenes.Remove(old))).Reason, Is.EqualTo(SceneEndReason.Removed));
            OnEvent = null;
            Assert.That(reentry, Is.Not.Null, "Add issued from PreUnloading");
            var second = await Within(reentry!);
            Assert.That(second, Is.Not.SameAs(old), "the reentry must not adopt the old instance");
            await HoldAsync(
                "the new instance is alive",
                () => second.IsAvailable && ReferenceEquals(Scenes.Find("Solo"), second) && CountEvents("PreUnloading:Solo") == 1);

            SceneRequest? addFromEnded = null;
            SceneRemoval? removeFromEnded = null;
            async UniTaskVoid ReenterFromEnded()
            {
                await second.WhenEnded;
                addFromEnded = Scenes.Add("Solo");
                removeFromEnded = Scenes.Remove("Solo");
            }

            ReenterFromEnded().Forget();
            Assert.That((await Within(Scenes.Remove(second))).Reason, Is.EqualTo(SceneEndReason.Removed));
            await WaitAsync("reentry from WhenEnded", () => removeFromEnded is { IsSettled: true } && addFromEnded!.Status != SceneRequestStatus.Pending);
            var third = addFromEnded!.Instance;
            Assert.That(third, Is.Not.Null.And.Not.SameAs(second), "Add from WhenEnded gets a new instance");
            Assert.That(removeFromEnded!.Scene, Is.SameAs(third), "Remove from WhenEnded targets the new instance");
            Assert.That((await Within(third!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        /// <summary>
        /// 古い世代の終わりの通知（PreLoad の取消・失敗・実体のロードの間の撤去）の中で出した次の世代の Remove が、古い世代の片付けに消されずに
        /// 効く。何も始めていない次の世代は、始まらずに終わる。
        /// </summary>
        [UnityTest]
        public IEnumerator ReentrantRemoval_EndsTheSuccessor()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var path in new[] { "cancel", "failure", "loading" })
            {
                BuildTree(("Solo", null, LoadType.OnDemand));
                var failGate = new UniTaskCompletionSource();
                var fault = new InvalidOperationException("reentrant removal: the old generation failed");
                var firstCreated = true;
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
                            throw fault;
                        };
                    }
                };

                var oldGate = new UniTaskCompletionSource();
                if (path == "loading")
                {
                    Director.SceneLoadGates["Solo"] = oldGate;
                }

                SceneRequest? successor = null;
                SceneRemoval? successorRemove = null;
                OnEvent = sceneEvent =>
                {
                    if (successor != null || EventName(sceneEvent) != "CancelCleanedUp:Solo")
                    {
                        return;
                    }

                    Director.SceneLoadGates.Remove("Solo");
                    successor = Scenes.Add("Solo");
                    successorRemove = Scenes.Remove("Solo");
                };

                var old = Scenes.Add("Solo");
                switch (path)
                {
                    case "loading":
                        await WaitAsync(path + " old loading", () => StateIs("Solo", SceneState.Loading));
                        Scenes.Remove("Solo");
                        Assert.That(Director.Find("Solo") is { IsClosing: true }, Is.True, path + ": old closed");
                        oldGate.TrySetResult();
                        break;
                    case "cancel":
                        await WaitAsync(path + " old preloading", () => StateIs("Solo", SceneState.PreLoading));
                        Scenes.Remove("Solo");
                        break;
                    default:
                        await WaitAsync(path + " old preloading", () => StateIs("Solo", SceneState.PreLoading));
                        LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(fault.Message)));
                        failGate.TrySetResult();
                        break;
                }

                var outcome = await Within(old.Outcome);
                Assert.That(outcome.End?.Reason, Is.EqualTo(path == "failure" ? SceneEndReason.Failed : SceneEndReason.Removed), path + ": old result");
                await WaitAsync(path + " successor issued", () => successor != null);
                Assert.That(successor!.Instance, Is.Not.SameAs(old.Instance), path);
                Assert.That((await Within(successor.Outcome)).End?.Reason, Is.EqualTo(SceneEndReason.Removed), path + ": successor result");
                var end = await Within(successorRemove!);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), path + ": successor removed");
                Assert.That(end.ReachedReady, Is.False, path);
                await HoldAsync(path + " the successor never starts", () => !Director.ContainsScene("Solo")
                    && (Director.UnitySceneLoadCallCounts.TryGetValue("Solo", out var loads) ? loads : 0) == (path == "loading" ? 1 : 0));
                OnEvent = null;
                Director.Dispose();
            }
        });

        /// <summary>親の撤去の途中で子に出した Remove は合流し、子の通知・hook・解放・終わりは各 1 回。</summary>
        [UnityTest]
        public IEnumerator ParentOwnsChild_DuplicateUnloadJoins()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var parent = await Within(Scenes.Add("P"));
            var child = await Within(Scenes.Add("C"));
            var hookGate = new UniTaskCompletionSource();
            var hookCalls = 0;
            Factory.GetCreated("C").PreUnLoadAction = () =>
            {
                hookCalls++;
                return hookGate.Task;
            };
            SceneRemoval? late = null;
            var lateIssued = false;
            OnEvent = sceneEvent =>
            {
                // 発行の前に印を立てる。後発が同期に通知を送り直しても、ここから再び発行しない。
                if (IsState(sceneEvent, SceneState.PreUnloading, "C") && !lateIssued)
                {
                    lateIssued = true;
                    late = Scenes.Remove("C");
                }
            };

            var parentRemoval = Scenes.Remove(parent);
            await WaitAsync("hook reached", () => hookCalls >= 1);
            // 二重処理の観測を最初の assert に置く（後発が C を再び処理すれば、ここで通知かフックが 2 回になる）。
            Assert.That(CountEvents("PreUnloading:C"), Is.EqualTo(1), "notification once at the hook");
            Assert.That(hookCalls, Is.EqualTo(1), "hook once at the hook");
            Assert.That(late?.Scene, Is.SameAs(child), "the late Remove targets C");
            await HoldAsync("the late Remove joins", () => !late!.IsSettled && !parentRemoval.IsSettled);

            hookGate.TrySetResult();
            await Within(parentRemoval);
            await Within(late!);
            OnEvent = null;
            Assert.That(CountEvents("PreUnloading:C"), Is.EqualTo(1), "notification once");
            Assert.That(hookCalls, Is.EqualTo(1), "hook once");
            Assert.That(UnloadCount("C"), Is.EqualTo(1), "Unity unload once");
            Assert.That(CountEvents("Removed:C"), Is.EqualTo(1), "Removed once");
            Assert.That(child.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(Director.OpenRemovalCount, Is.EqualTo(0), "no removal left");
        });

        /// <summary>
        /// 前半: 親の撤去の中で、子 D の取消の callback が子 C の Remove と親の Add を出してから投げる。例外は 1 回記録して進み、
        /// 親は D と、先に外れ始めた X の終わりを待ってから終わる。親の Add は次の世代で叶う。
        /// 後半: 兄弟の一方の hook が投げても、他方の hook が終わるまで親の Remove は決着しない。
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
            var parent = await Within(Scenes.Add("P"));
            await Within(Scenes.Add("C"));
            var x = await Within(Scenes.Add("X"));

            var xGate = new UniTaskCompletionSource();
            UnloadGates["X"] = xGate;
            var xRemoval = Scenes.Remove(x);
            await WaitAsync("X held by another leader", () => StateIs("X", SceneState.Unloading));

            SceneRemoval? cJoin = null;
            SceneRequest? pAdd = null;
            var dStop = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (!IsScene(created, "D"))
                {
                    return;
                }

                // 取消のコールバックだけを登録し、D の PreLoad は dStop を解放するまで止める
                // （他の取消待ちを同じトークンに登録すると、そちらが先に走ってこのコールバックを外しうる）。
                created.PreLoadAction = async ct =>
                {
                    ct.Register(() =>
                    {
                        cJoin = Scenes.Remove("C");
                        pAdd = Scenes.Add("P");
                        throw new InvalidOperationException("cancel callback failed");
                    });
                    await dStop.Task;
                    ct.ThrowIfCancellationRequested();
                };
            };
            var dAdd = Scenes.Add("D");
            await WaitAsync("D preloading", () => StateIs("D", SceneState.PreLoading));
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: cancel callback of D .*cancel callback failed"));

            var pRemoval = Scenes.Remove(parent);
            await WaitAsync("requests issued from the cancel callback", () => cJoin != null && pAdd != null);
            await HoldAsync("P waits for D and X", () => !pRemoval.IsSettled && Director.ContainsScene("P") && !parent.IsAvailable);

            dStop.TrySetResult();
            Assert.That((await Within(dAdd.Outcome)).End?.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "D ended with its parent");
            await HoldAsync("P waits for X held by another leader", () => !pRemoval.IsSettled);

            xGate.TrySetResult();
            await Within(xRemoval);
            Assert.That(UnloadCount("X"), Is.EqualTo(1), "X unloaded once");
            Assert.That((await Within(pRemoval)).Reason, Is.EqualTo(SceneEndReason.Removed));
            await Within(cJoin!);
            var next = await Within(pAdd!);
            Assert.That(next, Is.Not.SameAs(parent), "the waiting Add is served by the next generation");
            Assert.That(next.IsAvailable, Is.True);
            Assert.That(Director.ContainsScene("C"), Is.False, "C ended with P");
            LogAssert.NoUnexpectedReceived();
            Factory.OnCreated = null;
            Director.Dispose();

            // 同じ相の兄弟の一方が失敗し、他方は hook で止まっている。
            BuildTree(("Q", null, LoadType.OnDemand), ("S1", "Q", LoadType.OnDemand), ("S2", "Q", LoadType.OnDemand));
            var q = await Within(Scenes.Add("Q"));
            await Within(Scenes.Add("S1"));
            await Within(Scenes.Add("S2"));
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of S1 .*S1 pre-unload failed"));
            Factory.GetCreated("S1").PreUnLoadAction = () => UniTask.FromException(new InvalidOperationException("S1 pre-unload failed"));
            var s2Gate = new UniTaskCompletionSource();
            var s2Reached = false;
            Factory.GetCreated("S2").PreUnLoadAction = () =>
            {
                s2Reached = true;
                return s2Gate.Task;
            };
            var qRemoval = Scenes.Remove(q);
            await WaitAsync("sibling hooks", () => s2Reached && Factory.GetCreated("S1").PreUnLoadCalled);
            await HoldAsync("the parent is unresolved while the sibling runs", () => !qRemoval.IsSettled && Director.ContainsScene("Q"));
            s2Gate.TrySetResult();
            Assert.That((await Within(qRemoval)).Reason, Is.EqualTo(SceneEndReason.Removed), "the hook exception is logged and the removal succeeds");
            Assert.That(Director.ContainsScene("Q") || Director.ContainsScene("S1") || Director.ContainsScene("S2"), Is.False);
        });

        /// <summary>
        /// 名前だけの Add が祖先を自動で作る時、祖先が Active になるまで子を始めない。Active になれば、祖先の OnStabled の戻りは待たない。
        /// </summary>
        [UnityTest]
        public IEnumerator NameOnlyAdd_ChildStartsWhenAncestorIsActive()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var stabledGate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.StabledAction = () => stabledGate.Task;
                }
            };

            var ancestorLoad = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = ancestorLoad;
            var add = Scenes.Add("C");
            await WaitAsync("ancestor loading", () => StateIs("P", SceneState.Loading));
            await HoldAsync("the child has not started", () => !Factory.WasCreated("C") && !Director.UnitySceneLoadCallCounts.ContainsKey("C"));
            ancestorLoad.TrySetResult();
            var child = await Within(add);
            Assert.That(child.Parent!.HasReachedReady, Is.False, "the ancestor's OnStabled is still held");
            Assert.That(CountEvents("Added:P"), Is.EqualTo(1));
            stabledGate.TrySetResult();
            await WaitAsync("the ancestor is ready", () => child.Parent!.HasReachedReady);
            Assert.That(Director.IsSceneStable("C"), Is.True);
            Assert.That(Director.UnitySceneLoadCallCounts["C"], Is.EqualTo(1));
        });

        /// <summary>
        /// 必須の子 N の PreLoad の間に N を Remove しても、群は止めない。
        /// P と N が Ready になり、N だけが P の Ready の後に外れ、P は残る。
        /// </summary>
        [UnityTest]
        public IEnumerator UnloadNecessaryChildInWindow_GroupContinues()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N"))
                {
                    created.PreLoadAction = _ => gate.Task;
                }
            };

            var add = Scenes.Add("P");
            await WaitAsync("child preloading", () => StateIs("N", SceneState.PreLoading));
            var removal = Scenes.Remove("N");
            gate.TrySetResult();
            var parent = await Within(add);
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(end.ReachedReady, Is.True, "N reached Ready before it left");
            Assert.That(CountEvents("Ready:P"), Is.EqualTo(1));
            Assert.That(CountEvents("Ready:N"), Is.EqualTo(1));
            Assert.That(CountEvents("Removed:N"), Is.EqualTo(1));
            Assert.That(IndexOfEvent("Ready:P"), Is.LessThan(IndexOfEvent("PreUnloading:N")), "N leaves after P's Ready");
            await HoldAsync("the parent stays", () => parent.IsAvailable && Director.IsSceneStable("P"));
            Assert.That(CountEvents("CancelCleanedUp:P") + CountEvents("CancelCleanedUp:N"), Is.EqualTo(0));
        });

        /// <summary>
        /// 自動で作られた祖先のロード中に対象を Remove すると、始まっていない対象はその場で終わる（Added 0、撤去の行も無い）。
        /// 祖先は求める者が無くなるので、今の段の戻りの後に外れる（Withdrawn）。
        /// </summary>
        [UnityTest]
        public IEnumerator UnloadDuringAncestorLoad_EndsTheWaitingTarget()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("World", null, LoadType.OnDemand), ("Cell", "World", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["World"] = gate;
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var add = Scenes.Add("Cell");
                await WaitAsync("ancestor loading", () => StateIs("World", SceneState.Loading));
                Assert.That(add.Instance != null && add.Status == SceneRequestStatus.Pending, Is.True, "the target is accepted and waits");
                // 祖先は求める者が無くなると外れるので、外れる前に個体を捕まえておく。
                var world = Scenes.Find("World");
                var removal = Scenes.Remove("Cell");
                gate.TrySetResult();
                Assert.That((await Within(add.Outcome)).End?.Reason, Is.EqualTo(SceneEndReason.Removed), "ends without starting");
                Assert.That((await Within(removal)).ReachedReady, Is.False);
                Assert.That(
                    sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.TargetIdentity == "Cell"),
                    Is.False,
                    "nothing was started, so there is no removal row");
                Assert.That(Factory.WasCreated("Cell"), Is.False);
                Assert.That(CountEvents("Added:Cell"), Is.EqualTo(0), "the target does not reach Stable");
                Assert.That(CountEvents("CancelCleanedUp:Cell"), Is.Zero, "a target without a scene object has no cleanup to announce");
                Assert.That(world, Is.Not.Null);
                var worldEnd = await Within(world!.WhenEnded);
                Assert.That(worldEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "the ancestor without demand is removed");
                Assert.That(worldEnd.ReachedReady, Is.False);
                Assert.That(Director.ContainsScene("World"), Is.False);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });

        /// <summary>ロード中の Remove の後、その個体が終わる前の Add は次の世代の要求になり、その世代は残る。</summary>
        [UnityTest]
        public IEnumerator AddAfterRemoveWhileLoading_GetsNextGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var first = Scenes.Add("Solo");
            await WaitAsync("loading", () => StateIs("Solo", SceneState.Loading));
            var removal = Scenes.Remove("Solo");
            var next = Scenes.Add("Solo");
            Assert.That(next.Instance, Is.Not.SameAs(first.Instance), "the second Add is for the next generation");
            Director.SceneLoadGates.Remove("Solo");
            gate.TrySetResult();
            Assert.That((await Within(first.Outcome)).End?.Reason, Is.EqualTo(SceneEndReason.Removed), "the first request ends with its instance");
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed), "the loading instance is removed");
            var current = await Within(next);
            await HoldAsync("the next generation stays", () => current.IsAvailable && ReferenceEquals(Scenes.Find("Solo"), current));
            Assert.That(Director.UnitySceneLoadCallCounts["Solo"], Is.EqualTo(2));
        });
    }
}
