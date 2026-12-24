#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 距離の属性を持たない通常の OnDemand 子、表示の待ち、Director の解体の境界を、共通入口（ISceneOperations）で確かめる。
    /// </summary>
    [TestFixture]
    public sealed partial class SceneOperationBoundaryTests : SceneOperationTestBase
    {
        /// <summary>
        /// 通常の OnDemand 子を共通入口だけで操作する。先発と合流者は同じ対象を受け、終了が Add 復帰に先行しても後から同じ理由を読める。
        /// 同じ名前の次回は異なる参照で、次の撤去まで生き続ける。
        /// </summary>
        [UnityTest]
        public IEnumerator OnDemandChild_JoinsEndsAndReenters()
            => UniTask.ToCoroutine(async () =>
        {
            SetupParentChild("Parent", "Detail", LoadType.OnDemand);
            var director = Director;
            var operations = (ISceneOperations)director;
            await operations.BeginAdd("Parent").Request;

            var gate = new UniTaskCompletionSource();
            director.SceneLoadGates["Detail"] = gate;
            var leader = operations.BeginAdd("Detail");
            var follower = operations.BeginAdd("Detail");
            await WaitAsync("AC6 loading", () => director.ContainsScene("Detail") && director.GetSceneState("Detail") == SceneState.Loading);
            var deferred = operations.BeginUnload("Detail");
            await deferred.Request;
            Assert.That(director.HasPendingUnload("Detail"), Is.True, "AC6: deferred");
            director.SceneLoadGates.Remove("Detail");
            gate.TrySetResult();
            await leader.Request;
            await follower.Request;

            var lifetime = await leader.Target;
            Assert.That(lifetime, Is.Not.Null, "AC6: leader target");
            Assert.That(await follower.Target, Is.SameAs(lifetime), "AC6: follower shares the leader's target");
            Assert.That(await deferred.Target, Is.SameAs(lifetime), "AC6: deferred Remove targets the same instance");
            Assert.That(director.ContainsScene("Detail"), Is.False, "AC6: removed before the Add returned");
            Assert.That(await lifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC6: reason read after the fact");
            Assert.That(await lifetime.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC6: reason read again");

            var next = operations.BeginAdd("Detail");
            await next.Request;
            var nextLifetime = await next.Target;
            Assert.That(nextLifetime, Is.Not.Null.And.Not.SameAs(lifetime), "AC6: next visit has a new reference");
            await WaitAsync("AC6 next stable", () => director.IsSceneStable("Detail"));
            await HoldAsync("AC6 next alive", () => nextLifetime!.Ended.Status == UniTaskStatus.Pending);
            await operations.BeginUnload("Detail").Request;
            Assert.That(await nextLifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC6: next ends on its removal");
        });

        /// <summary>
        /// 子の実撤去を止め、後続 Add と合流者が旧個体の通過待ちに入ったところで Director を解体する。
        /// 辞書が空になっても Factory は増えず、ゲート解放後に要求は閉鎖の例外で、対象は未選択の null、合流記録は 0。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeDuringOldUnload_DoesNotCreateSuccessor()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Parent", null, LoadType.OnDemand), ("Detail", "Parent", LoadType.OnDemand));
            var created = 0;
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "Detail")
                {
                    created++;
                }
            };
            await Ops.BeginAdd("Parent").Request;
            await Ops.BeginAdd("Detail").Request;
            var oldLifetime = Director.GetCurrentLifetime("Detail")!;

            var gate = new UniTaskCompletionSource();
            UnloadGates["Detail"] = gate;
            var unload = Ops.BeginUnload("Detail");
            await WaitAsync("AC7 old unloading", () => StateIs("Detail", SceneState.Unloading));
            var successor = Ops.BeginAdd("Detail");
            var joiner = Ops.BeginAdd("Detail");
            await HoldAsync("AC7 waiting for the old instance", () => successor.Request.Status == UniTaskStatus.Pending && joiner.Request.Status == UniTaskStatus.Pending);

            Director.Dispose();
            Assert.That(Director.Closed.IsCancellationRequested, Is.True, "AC7: closed immediately");
            Assert.That(Director.ContainsScene("Detail"), Is.False, "AC7: dictionary cleared");
            await WaitAsync("AC7 successor failed", () => successor.Request.Status != UniTaskStatus.Pending && joiner.Request.Status != UniTaskStatus.Pending);
            Assert.That(await CaptureAsync(successor.Request), Is.InstanceOf<ObjectDisposedException>(), "AC7: successor");
            Assert.That(await CaptureAsync(joiner.Request), Is.InstanceOf<ObjectDisposedException>(), "AC7: joiner");
            Assert.That(await successor.Target, Is.Null, "AC7: unselected target");
            Assert.That(await joiner.Target, Is.Null, "AC7: joiner target");

            gate.TrySetResult();
            await WaitAsync("AC7 old unload settled", () => unload.Request.Status != UniTaskStatus.Pending);
            Assert.That(await CaptureAsync(unload.Request), Is.InstanceOf<ObjectDisposedException>(), "AC7: old unload ends with closure");
            Assert.That(await unload.Target, Is.SameAs(oldLifetime));
            Assert.That(await oldLifetime.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed), "AC7: old instance closed, not removed");
            await HoldAsync("AC7 nothing created", () => created == 1 && Director.InFlightOperationCount == 0);
            Assert.That(await CaptureAsync(Ops.BeginAdd("Detail").Request), Is.InstanceOf<ObjectDisposedException>(), "AC7: new Add after close");
        });

        /// <summary>
        /// 表示付き Unload の Show の間に、表示なしの別要求で A を外し同じ名前の B を Stable にする。旧要求は正常復帰し、
        /// B には触れず、Hide は 1 回。共通入口でも対象は A のまま。交代なしでは A を一度だけ撤去し、表示の例外は元どおり伝わる。
        /// </summary>
        [UnityTest]
        public IEnumerator DisplayWait_DoesNotUnloadReplacement()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var tracked in new[] { false, true })
            {
                var scene = tracked ? "AC8 tracked" : "AC8 plain";
                var display = new FakeLoadingDisplay();
                BuildTree(display, ("Solo", null, LoadType.OnDemand));
                await Ops.BeginAdd("Solo").Request;
                var lifetimeA = Director.GetCurrentLifetime("Solo")!;

                var showGate = new UniTaskCompletionSource();
                display.ShowGate = showGate;
                SceneOperation? trackedUnload = null;
                UniTask request;
                if (tracked)
                {
                    trackedUnload = Ops.BeginUnload("Solo", LoadingDisplayType.BlackScreen);
                    request = trackedUnload.Value.Request;
                }
                else
                {
                    request = Director.UnloadScene("Solo", LoadingDisplayType.BlackScreen);
                }

                await WaitAsync(scene + " showing", () => display.ShowCallCount == 1);
                display.ShowGate = null;
                await Ops.BeginUnload("Solo").Request;
                await Ops.BeginAdd("Solo").Request;
                var lifetimeB = Director.GetCurrentLifetime("Solo");
                Assert.That(lifetimeB, Is.Not.Null.And.Not.SameAs(lifetimeA), scene + ": replaced");
                var unloadsBefore = UnloadCount("Solo");

                showGate.TrySetResult();
                await request;
                Assert.That(display.HideCallCount, Is.EqualTo(1), scene + ": Hide once");
                Assert.That(display.IsShowing, Is.False, scene + ": display closed");
                Assert.That(Director.IsSceneStable("Solo"), Is.True, scene + ": B untouched");
                Assert.That(Director.GetCurrentLifetime("Solo"), Is.SameAs(lifetimeB), scene + ": B is current");
                Assert.That(UnloadCount("Solo"), Is.EqualTo(unloadsBefore), scene + ": B not unloaded");
                if (trackedUnload != null)
                {
                    Assert.That(await trackedUnload.Value.Target, Is.SameAs(lifetimeA), scene + ": target stays A");
                }

                // 交代なしでは A（今は B）を一度だけ撤去する。
                var displayNoSwap = new UniTaskCompletionSource();
                display.ShowGate = displayNoSwap;
                var noSwap = tracked
                    ? Ops.BeginUnload("Solo", LoadingDisplayType.BlackScreen).Request
                    : Director.UnloadScene("Solo", LoadingDisplayType.BlackScreen);
                await WaitAsync(scene + " showing again", () => display.ShowCallCount == 2);
                displayNoSwap.TrySetResult();
                await noSwap;
                Assert.That(UnloadCount("Solo"), Is.EqualTo(unloadsBefore + 1), scene + ": unloaded once without replacement");
                Assert.That(display.HideCallCount, Is.EqualTo(2), scene + ": Hide once per request");

                // 表示の例外は元どおり伝わる。Show を始めたので、Show が投げても Hide を 1 回試みる（I2）。
                await Ops.BeginAdd("Solo").Request;
                var showFailure = new InvalidOperationException("show failed");
                var failingShow = new UniTaskCompletionSource();
                display.ShowGate = failingShow;
                var failing = tracked
                    ? Ops.BeginUnload("Solo", LoadingDisplayType.BlackScreen).Request
                    : Director.UnloadScene("Solo", LoadingDisplayType.BlackScreen);
                failingShow.TrySetException(showFailure);
                Assert.That(await CaptureAsync(failing), Is.SameAs(showFailure), scene + ": Show failure propagates");
                Assert.That(display.HideCallCount, Is.EqualTo(3), scene + ": Hide once after a failed Show");
                Assert.That(Director.IsSceneStable("Solo"), Is.True, scene + ": not unloaded after a failed Show");
                Director.Dispose();
            }
        });

        /// <summary>
        /// 凍結した必須表の外の追加テスト。状態遷移の通知（Loading・WaitLoadChildScene・Initializing・Stable・Unloading）
        /// から同期で Director を解体すると、通知の後の I/O・フックへ進まない。要求は閉鎖の例外、選択済みの対象は DirectorClosed、保持は 0。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeFromStateEvents_StopsFurtherWork()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var trigger in new[] { SceneState.Loading, SceneState.WaitLoadChildScene, SceneState.Initializing, SceneState.Stable })
            {
                var scene = "Dispose from " + trigger;
                BuildTree(("Solo", null, LoadType.OnDemand));
                var stabled = 0;
                Factory.OnCreated = created => created.StabledAction = () =>
                {
                    stabled++;
                    return UniTask.CompletedTask;
                };
                OnEvent = sceneEvent =>
                {
                    if (IsState(sceneEvent, trigger, "Solo"))
                    {
                        Director.Dispose();
                    }
                };
                var add = Ops.BeginAdd("Solo");
                Assert.That(await CaptureAsync(add.Request), Is.InstanceOf<ObjectDisposedException>(), scene + ": request");
                var lifetime = await add.Target;
                Assert.That(lifetime, Is.Not.Null, scene + ": selected target");
                Assert.That(await lifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed), scene + ": ended by closure");
                var instance = Factory.GetCreated("Solo");
                Director.UnitySceneLoadCallCounts.TryGetValue("Solo", out var loads);
                Assert.That(loads, Is.EqualTo(trigger == SceneState.Loading ? 0 : 1), scene + ": no Unity load after closure");
                if (trigger == SceneState.WaitLoadChildScene)
                {
                    Assert.That(instance.LoadedCalled, Is.False, scene + ": no loaded hook after closure");
                }

                Assert.That(stabled, Is.EqualTo(0), scene + ": no stabled hook after closure");
                Assert.That(instance.Lifecycle.State, Is.EqualTo(trigger), scene + ": no further transition");
                Assert.That(CountEvents("Added:Solo"), Is.EqualTo(0), scene + ": no Added after closure");
                await HoldAsync(scene + " settled", () => Director.InFlightOperationCount == 0);
            }

            BuildTree(("Solo", null, LoadType.OnDemand));
            await Ops.BeginAdd("Solo").Request;
            OnEvent = sceneEvent =>
            {
                if (IsState(sceneEvent, SceneState.Unloading, "Solo"))
                {
                    Director.Dispose();
                }
            };
            var unload = Ops.BeginUnload("Solo");
            Assert.That(await CaptureAsync(unload.Request), Is.InstanceOf<ObjectDisposedException>(), "Dispose from Unloading: request");
            Assert.That(await (await unload.Target)!.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed), "Dispose from Unloading: ended by closure");
            Assert.That(UnloadCount("Solo"), Is.EqualTo(0), "Dispose from Unloading: no Unity unload after closure");
            await HoldAsync("Dispose from Unloading settled", () => Director.InFlightOperationCount == 0 && Director.UnloadClaimCount == 0);
        });

        /// <summary>
        /// 凍結した必須表の外の追加テスト。AfterUnload のフックを止めて Director を解体し、解放しても、
        /// 辞書が空になったのを「既に無い」と読んで先発の要求を正常に戻さない。要求は閉鎖の例外、個体は DirectorClosed、保持は 0。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeDuringAfterUnload_FailsLeader()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var add = Ops.BeginAdd("Solo");
            await add.Request;
            var lifetime = await add.Target;
            var instance = Factory.GetCreated("Solo");
            var afterUnloadGate = new UniTaskCompletionSource();
            instance.AfterUnLoadAction = () => afterUnloadGate.Task;
            var unload = Ops.BeginUnload("Solo");
            await WaitAsync("after-unload hook", () => instance.AfterUnLoadCalled);
            Director.Dispose();
            afterUnloadGate.TrySetResult();
            Assert.That(await CaptureAsync(unload.Request), Is.InstanceOf<ObjectDisposedException>(), "leader request fails with closure");
            Assert.That(await unload.Target, Is.SameAs(lifetime), "leader selected the added instance");
            Assert.That(await lifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.DirectorClosed), "ended by closure");
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(0), "no Removed after closure");
            await HoldAsync("settled", () => Director.InFlightOperationCount == 0 && Director.UnloadClaimCount == 0);
        });

        /// <summary>
        /// PreLoad / PreUnload のフックを止めて Director を解体し、解放してもフックの後の状態遷移・辞書への書込は起きず、要求は閉鎖の例外で終わる。
        /// PreLoading 通知内で同期的に解体しても同じ。Closed の購読者の一つが投げても、記録して他の購読者へ知らせ、Dispose は正常に戻り、
        /// 直後の解放処理へ進める。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeDuringHooks_BlocksFurtherTransitions()
            => UniTask.ToCoroutine(async () =>
        {
            // PreLoad のフックで止める。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var preLoadGate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.PreLoadAction = _ => preLoadGate.Task;
            var add = Ops.BeginAdd("Solo");
            await WaitAsync("AC7 preload hook", () => StateIs("Solo", SceneState.PreLoading));
            var instance = Factory.GetCreated("Solo");
            Director.Dispose();
            preLoadGate.TrySetResult();
            Assert.That(await CaptureAsync(add.Request), Is.InstanceOf<ObjectDisposedException>(), "AC7: Add after PreLoad hook");
            await HoldAsync("AC7 no PreLoaded", () => instance.Lifecycle.State == SceneState.PreLoading && !Director.ContainsScene("Solo"));
            Assert.That(CountEvents("PreLoaded:Solo"), Is.EqualTo(0), "AC7: no PreLoaded notification");

            // PreUnload のフックで止める。
            BuildTree(("Solo", null, LoadType.OnDemand));
            await Ops.BeginAdd("Solo").Request;
            var unloading = Factory.GetCreated("Solo");
            var preUnloadGate = new UniTaskCompletionSource();
            unloading.PreUnLoadAction = () => preUnloadGate.Task;
            var unload = Ops.BeginUnload("Solo");
            await WaitAsync("AC7 pre-unload hook", () => unloading.PreUnLoadCalled);
            Director.Dispose();
            preUnloadGate.TrySetResult();
            Assert.That(await CaptureAsync(unload.Request), Is.InstanceOf<ObjectDisposedException>(), "AC7: Unload after PreUnload hook");
            await HoldAsync("AC7 no PreUnloaded", () => unloading.Lifecycle.State == SceneState.PreUnloading && UnloadCount("Solo") == 0);

            // PreLoading 通知内で同期的に解体する。
            BuildTree(("Solo", null, LoadType.OnDemand));
            OnEvent = sceneEvent =>
            {
                if (IsState(sceneEvent, SceneState.PreLoading, "Solo"))
                {
                    Director.Dispose();
                }
            };
            var disposedInEvent = Ops.BeginAdd("Solo");
            Assert.That(await CaptureAsync(disposedInEvent.Request), Is.InstanceOf<ObjectDisposedException>(), "AC7: Add disposed from PreLoading");
            var notified = Factory.GetCreated("Solo");
            Assert.That(notified.PreLoadCalled, Is.False, "AC7: no hook after disposal");
            Assert.That(notified.Lifecycle.State, Is.EqualTo(SceneState.None), "AC7: no transition after disposal");
            Assert.That(Director.ContainsScene("Solo"), Is.False, "AC7: dictionary cleared");

            // Closed の購読者の失敗を隔離する。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var failure = new InvalidOperationException("closed subscriber failed");
            var otherNotified = false;
            using var failing = Director.Closed.Register(() => throw failure);
            using var other = Director.Closed.Register(() => otherNotified = true);
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("closed subscriber failed"));
            Assert.DoesNotThrow(() => Director.Dispose(), "AC7: Dispose returns normally");
            Assert.That(otherNotified, Is.True, "AC7: other subscribers notified");
            var released = false;
            AssetManagement.ReleaseAll();
            released = true;
            Assert.That(released, Is.True, "AC7: release after Dispose is reached");
            Director.Dispose();
        });
    }
}
