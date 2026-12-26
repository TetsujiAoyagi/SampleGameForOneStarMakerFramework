#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>分析で見つけた不具合の反例（この branch だけに置く）。どの test も「正しければ緑」の形で書く。</summary>
    [TestFixture]
    public sealed class AnalysisCounterexampleTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        /// <summary>
        /// 締切の後の Remove(P) が保留の間に P の OnStabled が投げる。withChild は P が NecessaryAlways の子 N を持つか。
        /// </summary>
        [UnityTest]
        public IEnumerator DeferredRemove_ThenStabledFault_Settles(
            [Values(false, true)] bool withChild, [Values(false, true)] bool remove, [Values(false, true)] bool legacy)
            => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            if (withChild)
            {
                BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            }
            else
            {
                BuildTree(("P", null, LoadType.OnDemand));
            }

            var fault = new InvalidOperationException("analysis: P OnStabled fault");
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "P")
                {
                    created.StabledAction = () => UniTask.FromException(fault);
                }
            };
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = gate;
            var request = Scenes.Add("P");
            await WaitAsync("P loading", () => StateIs("P", SceneState.Loading));
            var p = request.Instance!;
            // 待ちは決着の後で作る。止まった時に待ちを残すと、解体の例外が観測されないまま後の GC で別の test に当たる。
            var removal = remove && !legacy ? Scenes.Remove(p) : null;
            if (remove && legacy)
            {
                await Within(Director.UnloadScene("P"));
            }

            gate.TrySetResult();
            for (var frame = 0; frame < 600 && p.WhenEnded.Status == UniTaskStatus.Pending; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            TestContext.WriteLine(
                $"withChild={withChild} remove={remove} legacy={legacy} P.ended={p.WhenEnded.Status} P.state={(Director.ContainsScene("P") ? Director.GetSceneState("P").ToString() : "(gone)")} "
                + $"N={(Director.ContainsScene("N") ? Director.GetSceneState("N").ToString() : "(gone)")} request={request.Status} | " + Describe());
            Assert.That(p.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "P ends within 600 frames");
            if (removal != null)
            {
                await CaptureAsync(removal.AsUniTask().AsUniTask());
            }

            await CaptureAsync(request.AsUniTask());
        });

        /// <summary>1 つの Scene の解放の失敗（隔離）の後も、他の Scene の Update の活性化が進むか。</summary>
        [UnityTest]
        public IEnumerator Quarantine_DoesNotBlockUpdateActivation([Values(false, true)] bool releaseFails)
            => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildTree(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            Director.UnitySceneUnloadAction = id => releaseFails && id == "A"
                ? UniTask.FromException(new InvalidOperationException("analysis: unload fault"))
                : UniTask.CompletedTask;
            var a = await Within(Scenes.Add("A"));
            await Within(Scenes.Add("B"));
            host.RequestActivation();
            Assert.That(host.TryConsumeActivationRequest(), Is.True, "before the removal");
            await CaptureAsync(Scenes.Remove(a).AsUniTask().AsUniTask());
            Assert.That(a.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "A ended");
            for (var frame = 0; frame < 5; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            host.RequestActivation();
            var opened = host.TryConsumeActivationRequest();
            TestContext.WriteLine($"releaseFails={releaseFails} end={(await a.WhenEnded).Reason} activationOpen={opened}");
            Assert.That(opened, Is.True, "the activation gate is open after A ended");
        });
    }
}
