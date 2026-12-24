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
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneOperationBoundaryTests
    {
        [UnityTest]
        public IEnumerator OnDemandChild_JoinsEndsAndReenters_Continued()
            => Continued.Test(async () =>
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
            var ended = Continued.Clean(director.GetCurrentInstance("Detail")!.WhenEnded, "Detail").Preserve();
            var deferred = operations.BeginUnload("Detail");
            await deferred.Request;
            Continued.Replaced("AC6: deferred", director.HasPendingUnload("Detail"), true, false);
            director.SceneLoadGates.Remove("Detail");
            gate.TrySetResult();
            await leader.Request;
            await follower.Request;
            Assert.That(director.ContainsScene("Detail"), Is.False, "旧い Add が戻った時には外れている");
            Continued.Seen("G1", "先発と後発の Add が戻る");
            await Within(ended);

            var lifetime = await leader.Target;
            Assert.That(lifetime, Is.Not.Null, "AC6: leader target");
            Assert.That(await follower.Target, Is.SameAs(lifetime), "AC6: follower shares the leader's target");
            Assert.That(await deferred.Target, Is.SameAs(lifetime), "AC6: deferred Remove targets the same instance");
            Assert.That(director.ContainsScene("Detail"), Is.False, "AC6: removed before the Add returned");
            Continued.Replaced("AC6: reason read after the fact", await lifetime!.Ended, SceneLifetimeEnd.Removed, SceneLifetimeEnd.CancelCleanedUp);
            Continued.Replaced("AC6: reason read again", await lifetime.Ended, SceneLifetimeEnd.Removed, SceneLifetimeEnd.CancelCleanedUp);

            var next = operations.BeginAdd("Detail");
            await next.Request;
            var nextLifetime = await next.Target;
            Assert.That(nextLifetime, Is.Not.Null.And.Not.SameAs(lifetime), "AC6: next visit has a new reference");
            await WaitAsync("AC6 next stable", () => director.IsSceneStable("Detail"));
            Continued.AssertNoOverlap();
            Continued.Seen("G6", "次の個体が、前の個体の返却の後に始まり、Stable になる");
            await HoldAsync("AC6 next alive", () => nextLifetime!.Ended.Status == UniTaskStatus.Pending);
            await Continued.Clean(operations.BeginUnload("Detail").Request, "Detail");
            Continued.Seen("G2", "1 つ目は個体の終わり、2 つ目は Unload の戻りの時点で片付いている");
            Assert.That(await nextLifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC6: next ends on its removal");
        });

        [UnityTest]
        public IEnumerator DisposeDuringHooks_BlocksFurtherTransitions_Continued()
            => Continued.Test(async () =>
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
            Continued.Seen("G10", "PreLoad の途中の閉鎖: 要求が決着し、遅れた戻りが何も変えない");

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
            Continued.Seen("G10", "PreUnload の途中の閉鎖: 要求が決着し、遅れた戻りが何も変えない");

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
            Continued.Replaced("AC7: no transition after disposal", notified.Lifecycle.State, SceneState.None, SceneState.PreLoading);
            Assert.That(Director.ContainsScene("Solo"), Is.False, "AC7: dictionary cleared");
            Assert.That(notified.DisposeCount, Is.EqualTo(1), "G10: 閉鎖で SceneBase を 1 回破棄する");
            Continued.Seen("G10", "通知の中の閉鎖: 要求が決着し、hook を始めず、scope を残さない");

            // Closed の購読者の失敗を隔離する。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var failure = new InvalidOperationException("closed subscriber failed");
            var otherNotified = false;
            using var failing = Director.Closed.Register(() => throw failure);
            using var other = Director.Closed.Register(() => otherNotified = true);
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("closed subscriber failed"));
            Assert.DoesNotThrow(() => Director.Dispose(), "AC7: Dispose returns normally");
            Assert.That(otherNotified, Is.True, "AC7: other subscribers notified");
            Continued.Seen("G10", "Closed の購読者が投げても閉鎖が終わる");
            var released = false;
            AssetManagement.ReleaseAll();
            released = true;
            Assert.That(released, Is.True, "AC7: release after Dispose is reached");
            Director.Dispose();
        });
    }
}
