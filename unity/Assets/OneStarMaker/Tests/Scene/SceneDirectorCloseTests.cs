#nullable enable

using System;
using System.Collections;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>Director の閉鎖の後に、ロード・hook・状態の遷移・通知・解放が進まず、途中の要求が閉鎖で終わる事。</summary>
    [TestFixture]
    public sealed class SceneDirectorCloseTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        /// <summary>
        /// 古い世代の撤去を待つ次の世代は、閉鎖の後に撤去の gate が開いても作られない。待っていた要求は閉鎖の例外で終わり、
        /// 閉鎖の後の Add は Rejected(DirectorClosed)。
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
            await Within(Scenes.Add("Parent"));
            var old = await Within(Scenes.Add("Detail"));

            var gate = new UniTaskCompletionSource();
            UnloadGates["Detail"] = gate;
            var removal = Scenes.Remove(old);
            await WaitAsync("old unloading", () => StateIs("Detail", SceneState.Unloading));
            var successor = Scenes.Add("Detail");
            var joiner = Scenes.Add("Detail");
            await HoldAsync("waiting for the old instance", () => successor.Status == SceneRequestStatus.Pending && joiner.Status == SceneRequestStatus.Pending);

            Director.Dispose();
            Assert.That(Scenes.Closed.IsCancellationRequested, Is.True, "closed immediately");
            Assert.That(Director.ContainsScene("Detail"), Is.False, "dictionary cleared");
            Assert.That(await CaptureAsync(successor.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "successor");
            Assert.That(await CaptureAsync(joiner.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "joiner");

            gate.TrySetResult();
            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "the old removal ends with closure");
            Assert.That((await Within(old.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "the old instance closed, not removed");
            await HoldAsync("nothing created", () => created == 1 && Director.OpenStageCount == 0 && Director.OpenRequestCount == 0);

            var afterClose = Scenes.Add("Detail");
            Assert.That(afterClose.Status, Is.EqualTo(SceneRequestStatus.Rejected));
            Assert.That(afterClose.Rejection, Is.EqualTo(SceneRejectReason.DirectorClosed));
            Assert.That(await CaptureAsync(afterClose.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "a new Add after close");
        });

        /// <summary>
        /// 状態の通知（Loading・WaitLoadChildScene・Initializing・Stable・Unloading）の中で同期に閉じると、通知の後の I/O・hook へ進まない。
        /// 要求は閉鎖の例外、個体は DirectorClosed、保持は 0。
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
                var add = Scenes.Add("Solo");
                Assert.That(await CaptureAsync(add.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), scene + ": request");
                Assert.That(add.Instance, Is.Not.Null, scene + ": selected instance");
                Assert.That((await Within(add.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), scene + ": ended by closure");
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
                await HoldAsync(scene + " settled", () => Director.OpenStageCount == 0 && Director.OpenRequestCount == 0);
            }

            BuildTree(("Solo", null, LoadType.OnDemand));
            Factory.OnCreated = null;
            var stable = await Within(Scenes.Add("Solo"));
            OnEvent = sceneEvent =>
            {
                if (IsState(sceneEvent, SceneState.Unloading, "Solo"))
                {
                    Director.Dispose();
                }
            };
            Assert.That(await CaptureAsync(Scenes.Remove(stable).AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "Dispose from Unloading: request");
            Assert.That((await Within(stable.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "Dispose from Unloading: ended by closure");
            Assert.That(UnloadCount("Solo"), Is.EqualTo(0), "Dispose from Unloading: no Unity unload after closure");
            await HoldAsync("Dispose from Unloading settled", () => Director.OpenStageCount == 0 && Director.OpenRequestCount == 0 && Director.OpenRemovalCount == 0);
        });

        /// <summary>
        /// AfterUnload の途中の閉鎖の後に gate を開けても、辞書が空になったのを「外れた」と読まない。
        /// 要求は閉鎖の例外、個体は DirectorClosed、Removed の通知は出ず、所有も残らない。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeDuringAfterUnload_FailsLeader()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var instance = await Within(Scenes.Add("Solo"));
            var scene = Factory.GetCreated("Solo");
            var afterUnloadGate = new UniTaskCompletionSource();
            scene.AfterUnLoadAction = () => afterUnloadGate.Task;
            var removal = Scenes.Remove(instance);
            await WaitAsync("after-unload hook", () => scene.AfterUnLoadCalled);
            Director.Dispose();
            afterUnloadGate.TrySetResult();
            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "the removal fails with closure");
            Assert.That((await Within(instance.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "ended by closure");
            await HoldAsync("settled", () => Director.OpenStageCount == 0 && Director.OpenRequestCount == 0 && Director.OpenRemovalCount == 0);
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(0), "no Removed after closure");
        });

        /// <summary>
        /// PreLoad・PreUnload の hook の途中と、PreLoading の通知の中の閉鎖の後、hook を解放しても状態は進まない。
        /// Closed の購読者の一つが投げても、記録して他の購読者へ知らせ、Dispose は正常に戻る。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeDuringHooks_BlocksFurtherTransitions()
            => UniTask.ToCoroutine(async () =>
        {
            // PreLoad の hook で止める。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var preLoadGate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.PreLoadAction = _ => preLoadGate.Task;
            var add = Scenes.Add("Solo");
            await WaitAsync("preload hook", () => StateIs("Solo", SceneState.PreLoading));
            var preLoading = Factory.GetCreated("Solo");
            Director.Dispose();
            preLoadGate.TrySetResult();
            Assert.That(await CaptureAsync(add.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "Add after the PreLoad hook");
            await HoldAsync("no PreLoaded", () => preLoading.Lifecycle.State == SceneState.PreLoading && !Director.ContainsScene("Solo"));
            Assert.That(CountEvents("PreLoaded:Solo"), Is.EqualTo(0), "no PreLoaded notification");

            // PreUnload の hook で止める。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var instance = await Within(Scenes.Add("Solo"));
            var unloading = Factory.GetCreated("Solo");
            var preUnloadGate = new UniTaskCompletionSource();
            unloading.PreUnLoadAction = () => preUnloadGate.Task;
            var removal = Scenes.Remove(instance);
            await WaitAsync("pre-unload hook", () => unloading.PreUnLoadCalled);
            Director.Dispose();
            preUnloadGate.TrySetResult();
            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "Remove after the PreUnload hook");
            await HoldAsync("no PreUnloaded", () => unloading.Lifecycle.State == SceneState.PreUnloading && UnloadCount("Solo") == 0);

            // PreLoading の通知の中で同期に閉じる。
            BuildTree(("Solo", null, LoadType.OnDemand));
            OnEvent = sceneEvent =>
            {
                if (IsState(sceneEvent, SceneState.PreLoading, "Solo"))
                {
                    Director.Dispose();
                }
            };
            Assert.That(await CaptureAsync(Scenes.Add("Solo").AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "Add disposed from PreLoading");
            var notified = Factory.GetCreated("Solo");
            Assert.That(notified.PreLoadCalled, Is.False, "no hook after disposal");
            Assert.That(notified.Lifecycle.State, Is.EqualTo(SceneState.PreLoading), "no transition after disposal (the notice comes after its own transition)");
            Assert.That(CountEvents("PreLoaded:Solo"), Is.Zero, "no notification after disposal");
            Assert.That(Director.ContainsScene("Solo"), Is.False, "dictionary cleared");

            // Closed の購読者の失敗を隔離する。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var otherNotified = false;
            using var failing = Scenes.Closed.Register(() => throw new InvalidOperationException("closed subscriber failed"));
            using var other = Scenes.Closed.Register(() => otherNotified = true);
            LogAssert.Expect(LogType.Exception, new Regex("closed subscriber failed"));
            Assert.DoesNotThrow(() => Director.Dispose(), "Dispose returns normally");
            Assert.That(otherNotified, Is.True, "other subscribers notified");
            Assert.DoesNotThrow(() => AssetManagement.ReleaseAll(), "the release after Dispose is reached");
            Director.Dispose();
        });
    }
}
