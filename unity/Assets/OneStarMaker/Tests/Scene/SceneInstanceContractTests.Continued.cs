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
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneInstanceContractTests
    {
        [UnityTest]
        public IEnumerator StabledRemovesOwnAncestor_NotReady_Continued()
            => Continued.Test(async () =>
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
                OnEvent = sceneEvent => childReady += sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "Child" ? 1 : 0;
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "Child")
                    {
                        created.StabledAction = () =>
                        {
                            stabledRan = true;
                            return Director.UnloadScene("Root");
                        };
                    }
                };

                var request = Scenes.Add("Child");
                var root = request.Instance!.Parent!;
                var rootEnded = Continued.EndOf(root) != "alive";
                var closingStartedBeforeLegacy = stabledRan;
                var legacy = Director.AddScene("Child", null, CancellationToken.None);
                var failure = await CaptureAsync(request.AsUniTask());
                Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), label + ": new request is not ready");
                Continued.Seen("G1", label + ": 新しい要求が決着");
                var reason = ((SceneNotReadyException)failure!).End.Reason;
                Assert.That(reason, Is.EqualTo(SceneEndReason.Removed).Or.EqualTo(SceneEndReason.ParentRemoved), label);
                // 旧い Add の結果は、出した時点が閉じ始めの前か後かで 1 つに決まる（発見 C の F2）。この test の I/O は待たないので、
                // どちらの形でも新しい Add が同期に Child の OnStabled まで進み、その中の Unload が Root の部分木を閉じ始めた後に旧い Add が出る。
                // 閉じ始めた祖先の下の名前だけの Add として InvalidOperationException（§4.3、T13 の行）。閉じ始めの前に合流した旧い Add の
                // 正常な戻り（T22）は SceneDirectorSceneScopedAssetLoadTests.ParentUnloadDuringChildOnLoadedAssetLoad_* が言明する。
                Assert.That(closingStartedBeforeLegacy, Is.True, label + ": the closing started before the legacy Add");
                Continued.Premise(label + ": 旧い Add の時点で Root が閉じる途中", !rootEnded, true, false);
                var legacyFailure = await CaptureAsync(legacy);
                Continued.Replaced(label + ": legacy Add after the closing started (T13)", Continued.Kind(legacyFailure), "InvalidOperationException", "none");
                Assert.That(await Within(request.Instance!.WhenReady), Is.False, label + ": WhenReady false");
                await WaitAsync(label + " gone", () => !Director.ContainsScene("Root") && !Director.ContainsScene("Child"));
                Assert.That(childReady, Is.EqualTo(0), label + ": no Ready notification");
                Continued.AssertClean(label, "Root", "Child");
                Continued.Seen("G2", label + ": Root・Child が片付いている");
                Director.Dispose();
            }
        });

        [UnityTest]
        public IEnumerator StabledRemovesOwnAncestor_NotReady_Substitute()
            => Continued.Test(async () =>
        {
            foreach (var preloaded in new[] { true, false })
            {
                BuildTree(("Root", null, LoadType.OnDemand), ("Child", "Root", LoadType.OnDemand));
                var label = preloaded ? "AC17 preloaded root" : "AC17 auto-created root";
                if (preloaded)
                {
                    await Within(Scenes.Add("Root"));
                }

                var rootUnload = new UniTaskCompletionSource();
                UnloadGates["Root"] = rootUnload;
                var childReady = 0;
                var stabledRan = false;
                OnEvent = sceneEvent => childReady += sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "Child" ? 1 : 0;
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "Child")
                    {
                        created.StabledAction = () =>
                        {
                            stabledRan = true;
                            return Director.UnloadScene("Root");
                        };
                    }
                };

                var request = Scenes.Add("Child");
                var root = request.Instance!.Parent!;
                var closingStartedBeforeLegacy = stabledRan;
                Continued.Premise(label + ": 旧い Add の時点で Root が閉じる途中", root.IsClosing && !Continued.IsEnded(root));
                var legacy = Director.AddScene("Child", null, CancellationToken.None);
                var failure = await CaptureAsync(request.AsUniTask());
                Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), label + ": new request is not ready");
                Continued.Seen("G1", label + ": 新しい要求が決着");
                var reason = ((SceneNotReadyException)failure!).End.Reason;
                Assert.That(reason, Is.EqualTo(SceneEndReason.Removed).Or.EqualTo(SceneEndReason.ParentRemoved), label);
                // 旧い Add の結果は、出した時点が閉じ始めの前か後かで 1 つに決まる（発見 C の F2）。この test の I/O は待たないので、
                // どちらの形でも新しい Add が同期に Child の OnStabled まで進み、その中の Unload が Root の部分木を閉じ始めた後に旧い Add が出る。
                // 閉じ始めた祖先の下の名前だけの Add として InvalidOperationException（§4.3、T13 の行）。閉じ始めの前に合流した旧い Add の
                // 正常な戻り（T22）は SceneDirectorSceneScopedAssetLoadTests.ParentUnloadDuringChildOnLoadedAssetLoad_* が言明する。
                Assert.That(closingStartedBeforeLegacy, Is.True, label + ": the closing started before the legacy Add");
                var legacyFailure = await CaptureAsync(legacy);
                Assert.That(legacyFailure, Is.InstanceOf<InvalidOperationException>(), label + ": legacy Add after the closing started (T13)");
                Continued.Seen("G1 G8", label + ": 閉じる途中の親の下への旧い Add は、例外で決着し、個体を作らない");
                var ended = Continued.Clean(root.WhenEnded, "Root", "Child").Preserve();
                rootUnload.TrySetResult();
                Assert.That(await Within(request.Instance!.WhenReady), Is.False, label + ": WhenReady false");
                await WaitAsync(label + " gone", () => !Director.ContainsScene("Root") && !Director.ContainsScene("Child"));
                Assert.That(childReady, Is.EqualTo(0), label + ": no Ready notification");
                await Within(ended);
                Continued.Seen("G2", label + ": Root の終わりの時点で、Root・Child が片付いている");
                Director.Dispose();
            }
        });

        [UnityTest]
        public IEnumerator ReadyNotification_Reentry_Continued()
            => Continued.Test(async () =>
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
                Continued.Seen("G11", "(a) Ready の通知の中の取り下げが、確定した Ready を変えない");
            }

            // (b)
            using (var cts = new CancellationTokenSource())
            {
                var gate = new UniTaskCompletionSource();
                Director.SceneLoadGates["B"] = gate;
                SceneRequest? reissued = null;
                OnEvent = sceneEvent =>
                {
                    if ((sceneEvent.Type == SceneEventType.Ready || sceneEvent.Type == SceneEventType.CancelCleanedUp) && sceneEvent.SceneIdentify == "B" && reissued == null)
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
                Continued.Replaced("AC20 (b): 出し直しの節目", withdrawn.Instance!.HasReachedReady ? "Ready" : "CancelCleanedUp", "Ready", "CancelCleanedUp");
                Assert.That(reissued!.Instance, Is.Not.SameAs(withdrawn.Instance), "AC20 (b): the next generation");
                var next = await Within(reissued);
                var oldEnd = await Within(withdrawn.Instance!.WhenEnded);
                Assert.That(oldEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "AC20 (b): the old generation was withdrawn");
                Assert.That(next.HasReachedReady, Is.True);
                Assert.That(Director.UnitySceneLoadCallCounts["B"], Is.EqualTo(2), "AC20 (b): loaded again after the old one ended");
                Assert.That(Continued.LeftOf(withdrawn.Instance!), Is.Empty);
                Continued.AssertNoOverlap();
                Continued.Seen("G1 G2 G6", "(b) 取り下げと出し直しが決着し、前の個体が片付いた後に次が Ready");
            }

            // (c)
            {
                UniTask<SceneEnd>? removal = null;
                SceneRequest? requestC = null;
                var preUnloadingInNotification = -1;
                OnEvent = sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "C")
                    {
                        // Ready は Add の呼び出しの中で同期に出うるので、要求の変数ではなく名前で相手を指す。
                        removal = Continued.Clean(Scenes.Remove("C"), "C").Preserve();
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
                Continued.Seen("G11", "(c) 撤去は、通知の中でも要求の公開の中でも始まらない");
                var end = await Within(removal!.Value);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), "AC20 (c): Remove waits Ended");
                Continued.Seen("G2", "(c) Remove の決着で C が片付いている");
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
                Continued.Seen("G10 G11", "(d) Ready の通知の中の閉鎖が、確定した Ready を変えない");
            }
        });

        [UnityTest]
        public IEnumerator Dispose_ClosesSupersededUnregisteredGeneration_Continued()
            => Continued.Test(async () =>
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
            Continued.Replaced("AC9: X0, X1 and X2 are alive", Continued.EndOf(x0) + "/" + Continued.EndOf(x1) + "/" + Continued.EndOf(x2Request.Instance), "alive/alive/alive", "alive/Removed/alive");

            Director.Dispose();

            Assert.That(await Within(x1.WhenReady), Is.False, "AC9: X1 never Ready");
            Continued.Replaced("AC9: X1 ends DirectorClosed", (await Within(x1.WhenEnded)).Reason, SceneEndReason.DirectorClosed, SceneEndReason.Removed);
            Continued.Replaced("AC9: Remove(X1) settles", Continued.Kind(await CaptureAsync(x1Removal.AsUniTask())), "ObjectDisposedException", "none");
            Assert.That(await CaptureAsync(x1Request.AsUniTask()), Is.InstanceOf<SceneNotReadyException>().Or.InstanceOf<ObjectDisposedException>(),
                "AC9: the X1 request settles");
            Assert.That(await CaptureAsync(x2Request.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: the X2 request is closed");
            Assert.That(await CaptureAsync(x0Removal.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: Remove(X0) is closed");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0), "AC9: no generation left");
            Assert.That((await Within(x0.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "G10: X0 も DirectorClosed で終わる");
            Assert.That((await Within(x2Request.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "G10: X2 も DirectorClosed で終わる");
            Continued.Seen("G10", "閉鎖で、3 つの世代と、残りの要求・撤去が全部決着");
        });
    }
}
