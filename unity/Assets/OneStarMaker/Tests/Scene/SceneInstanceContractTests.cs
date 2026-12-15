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
            var instance = await request;
            Assert.That(instance, Is.SameAs(request.Instance), "AC1: the request returns its instance");
            Assert.That(instance.HasReachedReady, Is.True);
            Assert.That(order, Is.EqualTo(new[] { "Added", "Ready" }), "AC1: one Ready after Added");
        });

        /// <summary>AC2-a: 同じ名前への新しい入口 2 つと旧い入口 1 つが、同じ個体の参照を受ける。Unity ロードは 1 回。</summary>
        [UnityTest]
        public IEnumerator Join_NewAndLegacyRequestsShareInstance()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;

            var first = Scenes.Add("Solo");
            var second = Scenes.Add("Solo");
            var legacy = Ops.BeginAdd("Solo");
            Assert.That(first.Instance, Is.Not.Null);
            Assert.That(second.Instance, Is.SameAs(first.Instance), "AC2: joined request shares the instance");

            await WaitAsync("AC2 loading", () => StateIs("Solo", SceneState.Loading));
            gate.TrySetResult();
            await first;
            await second;
            await legacy.Request;
            Assert.That(await legacy.Target, Is.SameAs(first.Instance), "AC2: the legacy Target is the same instance");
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
            var old = await Scenes.Add("Solo");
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
            var oldEnd = await removal;
            Assert.That(oldEnd.Reason, Is.EqualTo(SceneEndReason.Removed));
            await HoldAsync(
                "AC2 old ended, next not ready",
                () => old.WhenEnded.Status == UniTaskStatus.Succeeded && next.Instance!.WhenReady.Status == UniTaskStatus.Pending);

            nextLoadGate.TrySetResult();
            var instance = await next;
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

        private static async UniTask AssertClosedWithoutReady(SceneRequest request, Func<int> readyCount)
        {
            var instance = request.Instance!;
            Assert.That(instance, Is.Not.Null, "AC9: the request was admitted");
            Assert.That(await instance.WhenReady, Is.False, "AC9: no Ready");
            Assert.That(instance.HasReachedReady, Is.False, "AC9: no Ready");
            Assert.That(readyCount(), Is.EqualTo(0), "AC9: no Ready notification");
            var end = await instance.WhenEnded;
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "AC9: DirectorClosed");
            Assert.That(await instance.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed), "AC9: legacy DirectorClosed");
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
            var outcome = await first.Outcome;
            await second.Outcome;
            Assert.That(first.Outcome.Status, Is.EqualTo(UniTaskStatus.Succeeded), "AC11: Outcome is not faulted");
            Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady));
            Assert.That(outcome.End!.Value.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(outcome.End!.Value.Failure, Is.SameAs(fault));
            Assert.That((await first.Instance!.WhenEnded).Reason, Is.EqualTo(SceneEndReason.Failed), "AC11: WhenEnded reads the reason");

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
        /// 子は Ready に達せず、新しい要求は SceneNotReadyException、旧い要求は正常に戻る。祖先が先に載っている形と、自動生成の形。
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
                    await Scenes.Add("Root");
                }

                var childReady = 0;
                OnEvent = sceneEvent => childReady += sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "Child" ? 1 : 0;
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "Child")
                    {
                        created.StabledAction = () => Director.UnloadScene("Root");
                    }
                };

                var request = Scenes.Add("Child");
                var legacy = Director.AddScene("Child", null, CancellationToken.None);
                var failure = await CaptureAsync(request.AsUniTask());
                Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), label + ": new request is not ready");
                var reason = ((SceneNotReadyException)failure!).End.Reason;
                Assert.That(reason, Is.EqualTo(SceneEndReason.Removed).Or.EqualTo(SceneEndReason.ParentRemoved), label);
                Assert.That(await CaptureAsync(legacy), Is.Null, label + ": legacy request returns normally");
                Assert.That(await request.Instance!.WhenReady, Is.False, label + ": WhenReady false");
                await WaitAsync(label + " gone", () => !Director.ContainsScene("Root") && !Director.ContainsScene("Child"));
                Assert.That(childReady, Is.EqualTo(0), label + ": no Ready notification");
                Director.Dispose();
            }
        });

        /// <summary>
        /// AC20: Ready の公開の中の同期の再入。(a) 要求の token の取消は何もしない、(b) 需要 0 で撤去を決めた個体の名前の Add は次の世代、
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
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "B" && reissued == null)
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
                Assert.That(reissued!.Instance, Is.Not.SameAs(withdrawn.Instance), "AC20 (b): the next generation");
                var next = await reissued;
                var oldEnd = await withdrawn.Instance!.WhenEnded;
                Assert.That(oldEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "AC20 (b): the old generation was withdrawn");
                Assert.That(next.HasReachedReady, Is.True);
                Assert.That(Director.UnitySceneLoadCallCounts["B"], Is.EqualTo(2), "AC20 (b): loaded again after the old one ended");
            }

            // (c)
            {
                SceneRemoval? removal = null;
                SceneRequest? requestC = null;
                OnEvent = sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "C")
                    {
                        // Ready は Add の呼び出しの中で同期に出うるので、要求の変数ではなく名前で相手を指す。
                        removal = Scenes.Remove("C");
                    }
                };
                requestC = Scenes.Add("C");
                var instance = await requestC;
                Assert.That(requestC.Status, Is.EqualTo(SceneRequestStatus.Ready), "AC20 (c): the request is Ready");
                Assert.That(removal, Is.Not.Null);
                var end = await removal!;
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
                var end = await requestD.Instance!.WhenEnded;
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
                Assert.That(end.ReachedReady, Is.True, "AC20 (d): Ready is not revoked");
            }
        });
    }
}
