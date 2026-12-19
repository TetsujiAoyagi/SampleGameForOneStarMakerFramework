#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>遷移の層（<see cref="SceneTransitions"/>）の test。どれも実の Director（TestableSceneDirector）の木を通す。</summary>
    [TestFixture]
    public sealed class SceneTransitionsTests : SceneOperationTestBase
    {
        /// <summary>撤去が終わるかを見る待ちの上限。終わらない順を、待ちの上限の内に失敗として拾う。</summary>
        private const int SettleFrames = 600;

        private ISceneTransitions _transitions = null!;

        private IScenes Scenes => Director;

        /// <summary>
        /// ロード中の P の OnStabled の中から P を外す遷移を出し（hook は待たない）、その後で同じ OnStabled が投げる。
        /// 木は R（Ready）の下に P、P の NecessaryAlways の子 N・M。P・N・M が終わり、P を出した元の Add が決着し、Result が終端で、
        /// Hide が 1 回、進行の印が下り、次の Switch が受理される。どれも待ちの上限（frame 数）の内に終わる。
        /// base の寿命の調停には、同じ時点の IScenes.Remove が終わらない既知の順がある。それが遷移の停止と進行の印の固着になるかを確かめる。
        /// </summary>
        [UnityTest]
        public IEnumerator Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var display = new FakeLoadingDisplay();
            BuildHeldTree(display);
            var gate = new UniTaskCompletionSource();
            SceneTransition? transition = null;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity != "P")
                {
                    return;
                }

                created.StabledAction = async () =>
                {
                    // fake の load は待ちが無いと Add の中で同期に OnStabled まで進むので、外の変数でなく hook の中で個体を引く。
                    transition = _transitions.Switch(Scenes.Find("P"), "Y");
                    await gate.Task;
                    throw new InvalidOperationException("AC25: P OnStabled fault");
                };
            };

            await Within(Scenes.Add("R"));
            var request = Scenes.Add("P");
            var p = request.Instance!;
            await WaitAsync("AC25a: transition issued and P closing", () => transition != null && p.IsClosing);
            Assert.That(Scenes.Find("Y"), Is.Null, "AC25a: the Add of Y has not started");
            var issued = transition!;
            Assert.That(issued.Status, Is.EqualTo(SceneTransitionStatus.Pending), "AC25a: accepted");
            var n = Director.GetCurrentInstance("N")!;
            var m = Director.GetCurrentInstance("M")!;

            gate.TrySetResult();

            static bool Ended(ISceneInstance x) => x.WhenEnded.Status == UniTaskStatus.Succeeded;
            var settled = await SettlesAsync(() =>
                Ended(p) && Ended(n) && Ended(m) && request.Status != SceneRequestStatus.Pending
                && issued.Status != SceneTransitionStatus.Pending);
            TestContext.WriteLine(DescribeHeld("AC25a", settled, p, n, m, request, display)
                + " transition=" + issued + " busy=" + _transitions.IsBusy
                + (issued.Status != SceneTransitionStatus.Pending ? " result=" + issued.Result.GetAwaiter().GetResult() : ""));
            Assert.That(settled, Is.True, "AC25a: did not settle | " + DescribeHeld("AC25a", settled, p, n, m, request, display) + " transition=" + issued);
            Assert.That(display.HideCallCount, Is.EqualTo(1), "AC25a: Hide once");
            Assert.That(_transitions.IsBusy, Is.False, "AC25a: busy released");

            var next = _transitions.Switch(null, "Z");
            Assert.That(next.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected), "AC25a: the next Switch is accepted");
            var nextResult = await Within(next.Result);
            Assert.That(nextResult.Status, Is.EqualTo(SceneTransitionStatus.Completed), "AC25a: the next Switch completes");
        });

        /// <summary>AC25 の木: R の下に P、P の NecessaryAlways の子 N・M。遷移先 Y と、次の遷移の確認に使う Z は root。</summary>
        private void BuildHeldTree(ILoadingDisplay display)
        {
            BuildTree(
                display,
                ("R", null, LoadType.OnDemand),
                ("P", "R", LoadType.OnDemand),
                ("N", "P", LoadType.NecessaryAlways),
                ("M", "P", LoadType.NecessaryAlways),
                ("Y", null, LoadType.OnDemand),
                ("Z", null, LoadType.OnDemand));
            _transitions = new SceneTransitions(Director, display, Map);
        }

        private static async UniTask<bool> SettlesAsync(Func<bool> condition)
        {
            for (var frame = 0; frame < SettleFrames; frame++)
            {
                if (condition())
                {
                    return true;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            return condition();
        }

        private string DescribeHeld(
            string label, bool settled, ISceneInstance p, ISceneInstance n, ISceneInstance m, SceneRequest request, FakeLoadingDisplay display)
        {
            static string End(ISceneInstance x)
                => x.WhenEnded.Status == UniTaskStatus.Succeeded ? x.WhenEnded.GetAwaiter().GetResult().ToString() : "(pending)";
            return label + ": settled=" + settled + " P=" + End(p) + " N=" + End(n) + " M=" + End(m)
                   + " request=" + request.Status + " show/hide=" + display.ShowCallCount + "/" + display.HideCallCount
                   + " | " + Describe();
        }
    }
}
