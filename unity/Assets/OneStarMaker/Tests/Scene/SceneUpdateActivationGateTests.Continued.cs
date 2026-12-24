#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Runtime.UpdateSystem.Api;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneUpdateActivationGateTests
    {
        [UnityTest]
        public IEnumerator Removal_ViewOutInProgress_KeepsGateClosed_Continued() => Continued.Test(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var view = CreateGatedViewOut();
            Director.RootObjectsFactory = id => id == "A" ? new[] { view.gameObject } : Array.Empty<GameObject>();
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            var a = await Within(Scenes.Add("A"));
            AssertGateOpen(host, "AC3 before the removal");

            var removal = Continued.Clean(Scenes.Remove(a), "A").Preserve();
            await WaitAsync("AC3 A in ViewOut", () => view.Entered);
            Assert.That(CountEvents("PreUnloading:A"), Is.EqualTo(1), "AC3: the PreUnloading notification is out");
            Continued.Replaced("AC3: the lifecycle state is still Stable during ViewOut", StateIs("A", SceneState.Stable), true, false);
            AssertGateClosed(host, "AC3 while ViewOut of A runs");

            view.Release.TrySetResult();
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed), "AC3: A is removed");
            Continued.Seen("G2", "A の決着の時点で片付いている");
            AssertGateOpen(host, "AC3 after the removal");
        });

        [UnityTest]
        public IEnumerator ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation_Substitute() => Continued.Test(async () =>
        {
            var fault = new InvalidOperationException("gate test: A cancel cleanup unload fault");
            var assets = new ReleaseSceneFault(AssetManagement, "A", fault);
            DirectorAssets = assets;
            BuildTree(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));
            DirectorAssets = null;
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);

            await Within(Scenes.Add("B"));
            var running = new CountingElement();
            Assert.That(UpdateSystemRuntime.RegisterElement(Layer, running), Is.True);
            Assert.That(RunDriverFrame(host), Is.True, "AC1b: the gate is open while B is stable");

            var preLoading = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "A")
                {
                    created.PreLoadAction = ct =>
                    {
                        preLoading = true;
                        return UniTask.Never(ct);
                    };
                }
            };
            var addA = Scenes.Add("A");
            await WaitAsync("AC1b A in PreLoad", () => preLoading);
            var a = addA.Instance!;

            LogAssert.Expect(LogType.Exception, new Regex("gate test: A cancel cleanup unload fault"));
            var removeFailure = await CaptureAsync(Scenes.Remove(a).AsUniTask().AsUniTask());
            Assert.That(removeFailure, Is.InstanceOf<SceneReleaseFailedException>(), "G7: Remove(A)");
            Assert.That(removeFailure!.InnerException, Is.SameAs(fault), "G7: 中の例外");
            Assert.That(await CaptureAsync(addA.AsUniTask().AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), "A の要求が決着");
            Assert.That((await Within(a.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "AC1b: A ends ReleaseFailed");
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.Add("A").AsUniTask().AsUniTask())), Is.EqualTo("Rejected:ReleaseFailed"), "G7: 次の Add(A) は拒む");
            Assert.That(Director.Closed.IsCancellationRequested, Is.False, "AC1b: the director is not closed");
            Assert.That(CountEvents("LoadCanceled:A"), Is.GreaterThan(0), "AC1b: A went through the cancel cleanup");
            Assert.That(CountEvents("PreUnloading:A"), Is.Zero, "AC1b: A did not go through the removal");
            Continued.Premise("A の ReleaseScene が 1 回投げた", assets.Thrown == 1);
            Continued.Premise("A は LoadCanceled を通り、PreUnloading を通っていない", CountEvents("LoadCanceled:A") > 0 && CountEvents("PreUnloading:A") == 0);

            AssertFreshElementStarts(host, running, "AC1b");
            Continued.Seen("G7", "解放の失敗が、Remove の例外・終わりの理由・次の Add の拒否で出て、B の Element は動き始める");
        });
    }
}
