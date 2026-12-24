#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneDirectorTransitionTests
    {
        [UnityTest]
        public IEnumerator SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns_Continued() => Continued.Test(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var display = new FakeLoadingDisplay();
            BuildHeldTree(display);
            var scenes = (IScenes)Director;
            var gate = new UniTaskCompletionSource();
            UniTask legacySwitch = default;
            var issued = false;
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
                    n = Director.GetCurrentInstance("N");
                    m = Director.GetCurrentInstance("M");
                    legacySwitch = Director.SwitchScene("P", "Y", CancellationToken.None).Preserve();
                    issued = true;
                    await gate.Task;
                    threw = true;
                    throw new InvalidOperationException("AC25: P OnStabled fault");
                };
            };

            await Within(scenes.Add("R"));
            var request = scenes.Add("P");
            var p = request.Instance!;
            await WaitAsync("AC25b: switch issued and P closing", () => issued && p.IsClosing);
            Continued.Replaced("AC25b: the Add of Y has not started", scenes.Find("Y") == null, true, false);
            var ended = UniTask.WhenAll(Continued.Clean(p.WhenEnded, "P", "N", "M"), Continued.Clean(n!.WhenEnded, "N"), Continued.Clean(m!.WhenEnded, "M")).Preserve();

            var returned = false;
            Exception? failure = null;
            async UniTaskVoid Observe()
            {
                try
                {
                    await legacySwitch;
                }
                catch (Exception ex)
                {
                    failure = ex;
                }

                returned = true;
            }

            Observe().Forget();
            gate.TrySetResult();

            static bool Ended(ISceneInstance x) => x.WhenEnded.Status == UniTaskStatus.Succeeded;
            var settled = await SettlesAsync(() =>
                Ended(p) && Ended(n) && Ended(m) && request.Status != SceneRequestStatus.Pending && returned);
            TestContext.WriteLine(DescribeHeld("AC25b", settled, p, n, m, request, display)
                + " switchReturned=" + returned + " switchFailure=" + (failure?.GetType().Name ?? "(none)")
                + " Y=" + (scenes.Find("Y") is { } y ? (y.IsAvailable ? "available" : "not-available") : "(none)"));
            Assert.That(settled, Is.True, "AC25b: did not settle | " + DescribeHeld("AC25b", settled, p, n, m, request, display));
            await ended;
            Continued.Premise("P の OnStabled が投げた", threw);
            Assert.That(leftAtY, Is.EqualTo(""), "AC25b: 切り替え先の Y は、P の部分木の片付けの後に作る（null は Y を作っていない）");
            Continued.Seen("G2", "P・N・M の終わりで片付いている。Y を作る時点でも片付いている");
            Continued.Replaced("P の要求", Continued.Kind(await CaptureAsync(request.AsUniTask())), "NotReady:Failed", "NotReady:Removed");
            Continued.Seen("G1", "P の要求と、切り替えと、旧い枝の撤去が決着");
            Assert.That(display.HideCallCount, Is.EqualTo(1), "AC25b: Hide once");

            await Within(Director.SwitchScene(null, "Z", CancellationToken.None));
            Assert.That(scenes.Find("Z")?.IsAvailable, Is.True, "AC25b: the next SwitchScene is accepted");
        });
    }
}
