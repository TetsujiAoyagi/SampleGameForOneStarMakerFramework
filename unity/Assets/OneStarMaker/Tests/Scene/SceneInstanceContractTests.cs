#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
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
    /// 新しい入口（IScenes）の個体の契約: Ready の成立点と公開の順、合流と世代、閉鎖、待たない要求の失敗、Ready の公開の中の再入。
    /// 実 Director（I/O だけ差し替え）の合成の木で、gate を使って時点を止める。待ちは 120 frame の上限つき。
    /// </summary>
    [TestFixture]
    public sealed class SceneInstanceContractTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        /// <summary>
        /// AC1: OnStabled を gate で止めると、Added と Stable は立つが要求は未完了で、Ready に達していない（service は公開済み）。
        /// gate を開けると要求が戻り、Ready の通知が Added の後に 1 回出る。
        /// </summary>
        [UnityTest]
        public IEnumerator Ready_AfterStabled_NotAtAdded()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var stabledGate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.StabledAction = () => stabledGate.Task;
            var order = new List<string>();
            SceneRequest? request = null;
            var addedSeen = false;
            var pendingAtAdded = false;
            var readyAtAdded = true;
            var publishedAtAdded = false;
            OnEvent = sceneEvent =>
            {
                if (sceneEvent.SceneIdentify != "Solo")
                {
                    return;
                }

                if (sceneEvent.Type == SceneEventType.Added)
                {
                    order.Add("Added");
                    addedSeen = true;
                    pendingAtAdded = request!.Status == SceneRequestStatus.Pending;
                    readyAtAdded = request.Instance!.HasReachedReady;
                    publishedAtAdded = request.Instance.IsServicePublished;
                }
                else if (sceneEvent.Type == SceneEventType.Ready)
                {
                    order.Add("Ready");
                }
            };

            // テストの偽物のロードは同期に進みうるので、Unity ロードの gate で要求が返った後に Added を出す。
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            request = Scenes.Add("Solo");
            loadGate.TrySetResult();
            await WaitAsync("AC1 added", () => addedSeen);
            Assert.That(pendingAtAdded, Is.True, "AC1: the request is pending at Added");
            Assert.That(readyAtAdded, Is.False, "AC1: not Ready at Added");
            Assert.That(publishedAtAdded, Is.True, "AC1: the service is published at Added");
            await HoldAsync(
                "AC1 OnStabled gated",
                () => request.Status == SceneRequestStatus.Pending
                      && !request.Instance!.HasReachedReady
                      && Director.IsSceneStable("Solo"));

            stabledGate.TrySetResult();
            var instance = await Within(request);
            Assert.That(instance, Is.SameAs(request.Instance), "AC1: the request returns its instance");
            Assert.That(instance.HasReachedReady, Is.True);
            Assert.That(order, Is.EqualTo(new[] { "Added", "Ready" }), "AC1: one Ready after Added");
        });

        /// <summary>AC2-a: 同じ名前への 2 つの Add が、同じ個体の参照を受ける。Unity ロードは 1 回。</summary>
        [UnityTest]
        public IEnumerator Join_RequestsShareInstance()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;

            var first = Scenes.Add("Solo");
            var second = Scenes.Add("Solo");
            Assert.That(first.Instance, Is.Not.Null);
            Assert.That(second.Instance, Is.SameAs(first.Instance), "AC2: joined request shares the instance");

            await WaitAsync("AC2 loading", () => StateIs("Solo", SceneState.Loading));
            gate.TrySetResult();
            Assert.That(await Within(first), Is.SameAs(first.Instance), "AC2: the first request returns it");
            Assert.That(await Within(second), Is.SameAs(first.Instance), "AC2: the joined request returns it");
            Assert.That(Director.UnitySceneLoadCallCounts["Solo"], Is.EqualTo(1), "AC2: one Unity load");
        });

        /// <summary>
        /// AC2-b: 撤去の途中の名前への Add は次の世代（別の参照）を受け、旧い世代の Ended の完了で新しい世代の Ready は完了しない。
        /// </summary>
        [UnityTest]
        public IEnumerator AddDuringUnload_GetsNextGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var old = await Within(Scenes.Add("Solo"));
            var unloadGate = new UniTaskCompletionSource();
            UnloadGates["Solo"] = unloadGate;
            var nextLoadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = nextLoadGate;

            var removal = Scenes.Remove(old);
            await WaitAsync("AC2 unloading", () => StateIs("Solo", SceneState.Unloading));
            var next = Scenes.Add("Solo");
            Assert.That(next.Instance, Is.Not.Null);
            Assert.That(next.Instance, Is.Not.SameAs(old), "AC2: the next generation is a new reference");

            unloadGate.TrySetResult();
            var oldEnd = await Within(removal);
            Assert.That(oldEnd.Reason, Is.EqualTo(SceneEndReason.Removed));
            await HoldAsync(
                "AC2 old ended, next not ready",
                () => old.WhenEnded.Status == UniTaskStatus.Succeeded && next.Instance!.WhenReady.Status == UniTaskStatus.Pending);

            nextLoadGate.TrySetResult();
            var instance = await Within(next);
            Assert.That(instance, Is.SameAs(next.Instance));
            Assert.That(instance.HasReachedReady, Is.True);
        });

        /// <summary>AC9: Factory の中（受理の後・登録の前）で閉鎖する。Ready を報告せず、DirectorClosed、要求は ObjectDisposedException。</summary>
        [UnityTest]
        public IEnumerator Dispose_BeforeRegistration_NoReady()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var readyCount = 0;
            OnEvent = sceneEvent => readyCount += sceneEvent.Type == SceneEventType.Ready ? 1 : 0;
            Factory.OnCreated = _ => Director.Dispose();

            var request = Scenes.Add("Solo");
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: ODE");
            await AssertClosedWithoutReady(request, () => readyCount);
        });

        /// <summary>AC9: 登録の後・Ready の前（Unity ロードの gate の中）で閉鎖する。</summary>
        [UnityTest]
        public IEnumerator Dispose_BeforeReady_NoReady()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var readyCount = 0;
            OnEvent = sceneEvent => readyCount += sceneEvent.Type == SceneEventType.Ready ? 1 : 0;
            Director.SceneLoadGates["Solo"] = new UniTaskCompletionSource();

            var request = Scenes.Add("Solo");
            await WaitAsync("AC9 loading", () => StateIs("Solo", SceneState.Loading));
            Director.Dispose();
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: ODE");
            await AssertClosedWithoutReady(request, () => readyCount);
        });

        /// <summary>AC9: OnStabled の中で閉鎖する。閉鎖の後に Ready を固定しない。</summary>
        [UnityTest]
        public IEnumerator Dispose_InsideStabled_NoReady()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var readyCount = 0;
            OnEvent = sceneEvent => readyCount += sceneEvent.Type == SceneEventType.Ready ? 1 : 0;
            Factory.OnCreated = created => created.StabledAction = () =>
            {
                Director.Dispose();
                return UniTask.CompletedTask;
            };

            var request = Scenes.Add("Solo");
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: ODE");
            await AssertClosedWithoutReady(request, () => readyCount);
        });

        /// <summary>
        /// AC9: X₀ の撤去を unload の gate で止め、順番を待つ X₁ を Add → Remove(X₁)、次の X₂ を Add してから閉鎖する。何も始めていない X₁ は
        /// Remove の中で終わり、待ち手が全部決着する。閉鎖は、撤去の途中の X₀ と待っている X₂ の両方を終わらせる（最新だけを閉じる実装では X₀ が残る）。
        /// </summary>
        [UnityTest]
        public IEnumerator Dispose_ClosesSupersededUnregisteredGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var x0 = await Within(Scenes.Add("Solo"));
            var unloadGate = new UniTaskCompletionSource();
            UnloadGates["Solo"] = unloadGate;
            var x0Removal = Scenes.Remove(x0);
            await WaitAsync("AC9 X0 unloading", () => StateIs("Solo", SceneState.Unloading));

            var x1Request = Scenes.Add("Solo");
            var x1 = x1Request.Instance!;
            Assert.That(x1, Is.Not.SameAs(x0), "AC9: X1 is the next generation");
            var x1Removal = Scenes.Remove(x1);
            var x2Request = Scenes.Add("Solo");
            Assert.That(x2Request.Instance, Is.Not.SameAs(x1), "AC9: X2 supersedes the closing X1");
            Assert.That(Scenes.Find("Solo"), Is.SameAs(x2Request.Instance), "AC9: the name points at X2");
            Assert.That(await Within(x1.WhenReady), Is.False, "AC9: X1 never Ready");
            Assert.That((await Within(x1.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), "AC9: X1 started nothing and ends at once");
            Assert.That((await Within(x1Removal)).Reason, Is.EqualTo(SceneEndReason.Removed), "AC9: Remove(X1) settles");
            Assert.That(((SceneNotReadyException)(await CaptureAsync(x1Request.AsUniTask()))!).End.Reason, Is.EqualTo(SceneEndReason.Removed),
                "AC9: the X1 request settles");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(2), "AC9: X0 and X2 are alive");

            Director.Dispose();

            Assert.That(await CaptureAsync(x2Request.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: the X2 request is closed");
            Assert.That(await CaptureAsync(x0Removal.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: Remove(X0) is closed");
            Assert.That(x0.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "AC9: X0 ends too");
            Assert.That(x2Request.Instance!.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "AC9: X2 ends too");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0), "AC9: no generation left");
        });

        /// <summary>
        /// AC20 (c)・T26 の NecessaryAlways の子: N の Ready の通知の中、または P の OnLoaded の gate の中で Remove(N) しても、
        /// 撤去は群の根 P の Ready の後に始まる。P の OnLoaded の時に N は居て（PreUnloading 0）、Ready:P の後に Removed:N が来る。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChildRemovedBeforeRootReady_WaitsForRoot()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var fromNotification in new[] { true, false })
            {
                var label = fromNotification ? "T26 from N's Ready notification" : "T26 inside P's OnLoaded";
                BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                var loadedGate = new UniTaskCompletionSource();
                var loadedEntered = false;
                var nPresentAtLoaded = false;
                var preUnloadingAtLoaded = -1;
                SceneRemoval? removal = null;
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity != "P")
                    {
                        return;
                    }

                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        if (!fromNotification)
                        {
                            await loadedGate.Task;
                        }

                        nPresentAtLoaded = Director.ContainsScene("N");
                        preUnloadingAtLoaded = CountEvents("PreUnloading:N");
                    };
                };
                OnEvent = sceneEvent =>
                {
                    if (fromNotification && sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "N")
                    {
                        removal = Scenes.Remove("N");
                    }
                };

                var request = Scenes.Add("P");
                if (!fromNotification)
                {
                    await WaitAsync(label + " P OnLoaded entered", () => loadedEntered);
                    Assert.That(Scenes.Find("N")?.HasReachedReady, Is.True, label + ": N is Ready before P's OnLoaded");
                    removal = Scenes.Remove(Scenes.Find("N")!);
                    await HoldAsync(label + " N stays while P is in OnLoaded", () => CountEvents("PreUnloading:N") == 0 && Director.ContainsScene("N"));
                    loadedGate.TrySetResult();
                }

                var parent = await Within(request);
                Assert.That(removal, Is.Not.Null, label);
                var end = await Within(removal!);
                Assert.That(nPresentAtLoaded, Is.True, label + ": N exists when P's OnLoaded runs");
                Assert.That(preUnloadingAtLoaded, Is.EqualTo(0), label + ": N's removal has not started at P's OnLoaded");
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), label);
                Assert.That(end.ReachedReady, Is.True, label);
                Assert.That(IndexOfEvent("Ready:P"), Is.GreaterThanOrEqualTo(0), label);
                Assert.That(IndexOfEvent("Ready:P"), Is.LessThan(IndexOfEvent("PreUnloading:N")), label + ": N leaves after P's Ready");
                Assert.That(parent.IsAvailable, Is.True, label + ": P stays");
                Director.Dispose();
            }
        });

        private async UniTask AssertClosedWithoutReady(SceneRequest request, Func<int> readyCount)
        {
            var instance = request.Instance!;
            Assert.That(instance, Is.Not.Null, "AC9: the request was admitted");
            Assert.That(await Within(instance.WhenReady), Is.False, "AC9: no Ready");
            Assert.That(instance.HasReachedReady, Is.False, "AC9: no Ready");
            Assert.That(readyCount(), Is.EqualTo(0), "AC9: no Ready notification");
            var end = await Within(instance.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "AC9: DirectorClosed");
        }

        /// <summary>
        /// AC11: 待たない Add の生成の失敗は、同じ個体への要求 2 つでも Director のログに 1 回だけ出る。
        /// Outcome は faulted にならず、await を 2 回すると別々の例外の object が返る。
        /// </summary>
        [UnityTest]
        public IEnumerator UnawaitedFailure_LoggedOnce_OutcomeNotFaulted()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 loaded hook failed");
            Factory.OnCreated = created => created.LoadedAction = _ => UniTask.FromException(fault);
            LogAssert.Expect(LogType.Exception, new Regex("ss1 loaded hook failed"));

            // 2 つ目の要求が同じ個体に合流するよう、失敗の前で止める（偽物のロードは同期に進みうる）。
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var first = Scenes.Add("Solo");
            var second = Scenes.Add("Solo");
            Assert.That(second.Instance, Is.SameAs(first.Instance), "AC11: one instance");
            loadGate.TrySetResult();
            var outcome = await Within(first.Outcome);
            await Within(second.Outcome);
            Assert.That(first.Outcome.Status, Is.EqualTo(UniTaskStatus.Succeeded), "AC11: Outcome is not faulted");
            Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady));
            Assert.That(outcome.End!.Value.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(outcome.End!.Value.Failure, Is.SameAs(fault));
            Assert.That((await Within(first.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "AC11: WhenEnded reads the reason");

            var e1 = await CaptureAsync(first.AsUniTask());
            var e2 = await CaptureAsync(first.AsUniTask());
            Assert.That(e1, Is.InstanceOf<SceneNotReadyException>());
            Assert.That(e2, Is.InstanceOf<SceneNotReadyException>());
            Assert.That(e2, Is.Not.SameAs(e1), "AC11: each await makes its own exception");
            await UniTask.Yield();
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// AC17: Home の形。子の OnStabled の中で祖先を撤去し、その撤去が子を外した後に OnStabled が戻る。
        /// 子は Ready に達せず、要求は SceneNotReadyException。閉じ始めの後、祖先が片付く間に出した名前だけの Add は Rejected(ParentLeaving)（T13）。
        /// 祖先が先に載っている形と、自動生成の形。
        /// </summary>
        [UnityTest]
        public IEnumerator StabledRemovesOwnAncestor_NotReady()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var preloaded in new[] { true, false })
            {
                BuildTree(("Root", null, LoadType.OnDemand), ("Child", "Root", LoadType.OnDemand));
                var label = preloaded ? "AC17 preloaded root" : "AC17 auto-created root";
                if (preloaded)
                {
                    await Within(Scenes.Add("Root"));
                }

                var childReady = 0;
                var stabledRan = false;
                var rootExit = new UniTaskCompletionSource(); // 片付けを止めないと、最初の Add の呼び出しの中で Root まで終わる。
                if (preloaded)
                {
                    Factory.GetCreated("Root").PreUnLoadAction = () => rootExit.Task;
                }
                OnEvent = sceneEvent => childReady += sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "Child" ? 1 : 0;
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "Root")
                    {
                        created.PreUnLoadAction = () => rootExit.Task;
                    }
                    else if (created.SceneResource.Identity == "Child")
                    {
                        created.StabledAction = () =>
                        {
                            stabledRan = true;
                            return Director.Remove("Root").AsUniTask();
                        };
                    }
                };

                var request = Scenes.Add("Child");
                var closingStartedBeforeLate = stabledRan;
                var late = Scenes.Add("Child");
                rootExit.TrySetResult();
                var failure = await CaptureAsync(request.AsUniTask());
                Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), label + ": the request is not ready");
                var reason = ((SceneNotReadyException)failure!).End.Reason;
                Assert.That(reason, Is.EqualTo(SceneEndReason.Removed).Or.EqualTo(SceneEndReason.ParentRemoved), label);
                // この test の I/O は待たないので、どちらの形でも最初の Add が同期に Child の OnStabled まで進み、その中の Remove が Root の
                // 部分木を閉じ始めた後に 2 つ目の Add が出る。
                Assert.That(closingStartedBeforeLate, Is.True, label + ": the closing started before the late Add");
                Assert.That(late.Status, Is.EqualTo(SceneRequestStatus.Rejected), label + ": Add after the closing started (T13)");
                Assert.That(late.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), label);
                Assert.That(await Within(request.Instance!.WhenReady), Is.False, label + ": WhenReady false");
                await WaitAsync(label + " gone", () => !Director.ContainsScene("Root") && !Director.ContainsScene("Child"));
                Assert.That(childReady, Is.EqualTo(0), label + ": no Ready notification");
                Director.Dispose();
            }
        });

        /// <summary>
        /// AC20: 公開の中の同期の再入。(a) Ready の通知の中の要求の token の取消は何もしない、(b) ロード中に取り下げた個体は Ready を通知せず、
        /// その終わりの通知の中の名前の Add は次の世代、
        /// (c) Remove で要求は Ready・Remove は Ended まで、(d) 閉鎖で固定済みの要求は Ready の個体。
        /// </summary>
        [UnityTest]
        public IEnumerator ReadyNotification_Reentry()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("A", null, LoadType.OnDemand),
                ("B", null, LoadType.OnDemand),
                ("C", null, LoadType.OnDemand),
                ("D", null, LoadType.OnDemand));

            // (a)
            using (var cts = new CancellationTokenSource())
            {
                OnEvent = sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "A")
                    {
                        cts.Cancel();
                    }
                };
                var requestA = Scenes.Add("A", cts.Token);
                Assert.That(await CaptureAsync(requestA.AsUniTask()), Is.Null, "AC20 (a): the request is Ready");
                Assert.That(requestA.Status, Is.EqualTo(SceneRequestStatus.Ready));
                Assert.That(requestA.Instance!.IsAvailable, Is.True, "AC20 (a): the instance stays");
            }

            // (b)
            using (var cts = new CancellationTokenSource())
            {
                var gate = new UniTaskCompletionSource();
                Director.SceneLoadGates["B"] = gate;
                SceneRequest? reissued = null;
                OnEvent = sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.CancelCleanedUp && sceneEvent.SceneIdentify == "B" && reissued == null)
                    {
                        reissued = Scenes.Add("B");
                    }
                };
                var withdrawn = Scenes.Add("B", cts.Token);
                await WaitAsync("AC20 (b) loading", () => StateIs("B", SceneState.Loading));
                cts.Cancel();
                Assert.That(await CaptureAsync(withdrawn.AsUniTask()), Is.InstanceOf<OperationCanceledException>());
                Director.SceneLoadGates.Remove("B");
                gate.TrySetResult();
                await WaitAsync("AC20 (b) reissued", () => reissued != null);
                Assert.That(withdrawn.Instance!.HasReachedReady, Is.False, "AC20 (b): the withdrawn one does not go on to Ready");
                Assert.That(reissued!.Instance, Is.Not.SameAs(withdrawn.Instance), "AC20 (b): the next generation");
                var next = await Within(reissued);
                var oldEnd = await Within(withdrawn.Instance!.WhenEnded);
                Assert.That(oldEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "AC20 (b): the old generation was withdrawn");
                Assert.That(next.HasReachedReady, Is.True);
                Assert.That(Director.UnitySceneLoadCallCounts["B"], Is.EqualTo(2), "AC20 (b): loaded again after the old one ended");
            }

            // (c)
            {
                SceneRemoval? removal = null;
                SceneRequest? requestC = null;
                var preUnloadingInNotification = -1;
                OnEvent = sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "C")
                    {
                        // Ready は Add の呼び出しの中で同期に出うるので、要求の変数ではなく名前で相手を指す。
                        removal = Scenes.Remove("C");
                        // 通知の中では撤去を始めない（合流だけを閉じ、撤去は公開の後。T26）。
                        preUnloadingInNotification = CountEvents("PreUnloading:C");
                    }
                };

                // 要求の継続が Ready の公開の中で走るよう、Unity ロードの gate で Add の呼び出しの外へ Ready を出す。
                var loadGate = new UniTaskCompletionSource();
                Director.SceneLoadGates["C"] = loadGate;
                requestC = Scenes.Add("C");
                await WaitAsync("AC20 (c) loading", () => StateIs("C", SceneState.Loading));
                // 要求の完了の source の直接の継続（公開の順の 5 の中で同期に走る）で読む。この時点でも撤去は始まっていない（撤去は公開の順の 6）。
                var preUnloadingAtRequest = -1;
                async UniTaskVoid ObserveAtRequestAsync(SceneRequest observed)
                {
                    await observed.Outcome;
                    preUnloadingAtRequest = CountEvents("PreUnloading:C");
                }

                ObserveAtRequestAsync(requestC).Forget();
                loadGate.TrySetResult();
                var instance = await Within(requestC);
                Assert.That(requestC.Status, Is.EqualTo(SceneRequestStatus.Ready), "AC20 (c): the request is Ready");
                Assert.That(removal, Is.Not.Null);
                Assert.That(preUnloadingInNotification, Is.EqualTo(0), "AC20 (c): no PreUnloading inside the Ready notification");
                Assert.That(preUnloadingAtRequest, Is.EqualTo(0), "AC20 (c): the removal starts after the request is published");
                var end = await Within(removal!);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), "AC20 (c): Remove waits Ended");
                Assert.That(end.ReachedReady, Is.True);
                Assert.That(instance.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            }

            // (d)
            {
                OnEvent = sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "D")
                    {
                        Director.Dispose();
                    }
                };
                var requestD = Scenes.Add("D");
                var failure = await CaptureAsync(requestD.AsUniTask());
                Assert.That(failure, Is.Null, "AC20 (d): the fixed request stays Ready");
                var end = await Within(requestD.Instance!.WhenEnded);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
                Assert.That(end.ReachedReady, Is.True, "AC20 (d): Ready is not revoked");
            }
        });
    }
}
