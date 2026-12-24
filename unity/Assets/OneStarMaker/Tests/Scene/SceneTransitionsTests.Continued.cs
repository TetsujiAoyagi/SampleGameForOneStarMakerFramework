#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneTransitionsTests
    {
        [UnityTest]
        public IEnumerator Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal_Continued() => Continued.Test(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            Display = new FakeLoadingDisplay();
            var display = Display;
            BuildHeldTree(display);
            var gate = new UniTaskCompletionSource();
            SceneTransition? transition = null;
            ISceneInstance? n = null;
            ISceneInstance? m = null;
            var threw = false;
            string? leftAtY = null;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "Y")
                {
                    leftAtY ??= Continued.Left("P", "N", "M");
                }

                if (created.SceneResource.Identity != "P")
                {
                    return;
                }

                created.StabledAction = async () =>
                {
                    // fake の load は待ちが無いと Add の中で同期に OnStabled まで進むので、外の変数でなく hook の中で個体を引く。
                    n = Director.GetCurrentInstance("N");
                    m = Director.GetCurrentInstance("M");
                    transition = Transitions.Switch(Scenes.Find("P"), "Y");
                    await gate.Task;
                    threw = true;
                    throw new InvalidOperationException("AC25: P OnStabled fault");
                };
            };

            await Within(Scenes.Add("R"));
            var request = Scenes.Add("P");
            var p = request.Instance!;
            await WaitAsync("AC25a: transition issued and P closing", () => transition != null && p.IsClosing);
            Continued.Replaced("AC25a: the Add of Y has not started", Scenes.Find("Y") == null, true, false);
            var issued = transition!;
            Continued.Replaced("AC25a: accepted", issued.Status, SceneTransitionStatus.Pending, SceneTransitionStatus.Completed);
            var ended = UniTask.WhenAll(Continued.Clean(p.WhenEnded, "P", "N", "M"), Continued.Clean(n!.WhenEnded, "N"), Continued.Clean(m!.WhenEnded, "M")).Preserve();

            gate.TrySetResult();

            static bool Ended(ISceneInstance x) => x.WhenEnded.Status == UniTaskStatus.Succeeded;
            var settled = await SettlesAsync(() =>
                Ended(p) && Ended(n) && Ended(m) && request.Status != SceneRequestStatus.Pending
                && issued.Status != SceneTransitionStatus.Pending);
            TestContext.WriteLine(DescribeHeld("AC25a", settled, p, n, m, request, display)
                + " transition=" + issued + " busy=" + Transitions.IsBusy
                + (issued.Status != SceneTransitionStatus.Pending ? " result=" + issued.Result.GetAwaiter().GetResult() : ""));
            Assert.That(settled, Is.True, "AC25a: did not settle | " + DescribeHeld("AC25a", settled, p, n, m, request, display) + " transition=" + issued);
            await ended;
            Continued.Premise("P の OnStabled が投げた", threw);
            Assert.That(leftAtY, Is.EqualTo(""), "AC25a: 切り替え先の Y は、P の部分木の片付けの後に作る（null は Y を作っていない）");
            Continued.Seen("G2", "P・N・M の終わりで片付いている。Y を作る時点でも片付いている");
            Continued.Replaced("P の要求", Continued.Kind(await CaptureAsync(request.AsUniTask())), "NotReady:Failed", "NotReady:Removed");
            Continued.Seen("G1", "P の要求と、切り替えと、旧い枝の撤去が決着");
            Assert.That(display.HideCallCount, Is.EqualTo(1), "AC25a: Hide once");
            Assert.That(Transitions.IsBusy, Is.False, "AC25a: busy released");

            var next = Transitions.Switch(null, "Z");
            Assert.That(next.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected), "AC25a: the next Switch is accepted");
            var nextResult = await Within(next.Result);
            Assert.That(nextResult.Status, Is.EqualTo(SceneTransitionStatus.Completed), "AC25a: the next Switch completes");
        });

        [UnityTest]
        public IEnumerator TransitionChain_ResultShape_ExitsAfterReady_Continued() => Continued.Test(async () =>
        {
            Display = new FakeLoadingDisplay();
            BuildTree(
                Display,
                ("Root", null, LoadType.OnDemand),
                ("In", "Root", LoadType.OnDemand),
                ("Result", "In", LoadType.OnDemand),
                ("Out", "Root", LoadType.OnDemand),
                ("Title", "Out", LoadType.OnDemand));
            var order = new System.Collections.Generic.List<string>();
            SceneTransition? exit = null;
            var procedureDone = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "Result")
                {
                    created.StabledAction = () =>
                    {
                        order.Add("stop-world");
                        SwitchAfterArrival(Scenes.Find("Result")!, "In", "Title", t =>
                        {
                            order.Add("switch:" + t.Status);
                            exit = t;
                        }, () => procedureDone = true).Forget();
                        return UniTask.CompletedTask;
                    };
                }
            };

            var request = Scenes.Add("Result");
            var result = request.Instance!;
            Continued.Replaced("In が、要求の戻りの時点でまだ在る", Scenes.Find("In") != null, true, false);
            var inScene = result.Parent!;
            await WaitAsync("the exit issued", () => procedureDone);
            Assert.That(exit, Is.Not.Null);
            var exitResult = await Within(exit!.Result);
            Continued.AssertClean("G2: 切り替えの完了の時点", "Result", "In");

            Assert.That(exitResult.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(order, Is.EqualTo(new[] { "stop-world", "switch:Pending" }), "the synchronous mark comes before the switch is accepted");
            Assert.That(result.HasReachedReady, Is.True, "Result reached Ready before it ended");
            Assert.That(result.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(inScene.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Continued.Seen("G2", "切り替えの完了の時点で、Result・In が終わり、片付いている");
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.Null, "Result の要求は Ready");
            Continued.Seen("G1", "Result の要求が Ready、切り替えが Completed で決着");
            Assert.That(Scenes.Find("Title")?.IsAvailable, Is.True);
        });
    }
}
