#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.AssetManagement;
using R3;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneDirectorSceneScopedAssetLoadTests
    {
        private void AssertUnloadedOnceAfterStableWithoutOwner_Continued(SceneRecord events)
        {
            events.Subscription?.Dispose();
            TestContext.Out.WriteLine($"[SceneScopedAssetLoad] states={string.Join(",", events.States)} removed={events.RemovedCount}");
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(1), "前提: Scene 所有のロードが 1 回走った");
            var stable = events.States.IndexOf(SceneState.Stable);
            var preUnloading = events.States.IndexOf(SceneState.PreUnloading);
            Continued.Replaced("Stable に到達していない", stable >= 0, true, false);
            Assert.That(preUnloading, Is.GreaterThan(Math.Max(stable, 0)), "unload が Stable の後に走っていない");
            Assert.That(events.States.FindAll(state => state == SceneState.PreUnloading), Has.Count.EqualTo(1), "unload が 1 回でない");
            Assert.That(events.RemovedCount, Is.EqualTo(1));
            Assert.That(events.OwnersAtRemoved, Is.Zero, "Removed の時点で Scene 所有の asset が残る");
            Assert.That(_backend.ReleasedCount, Is.EqualTo(1), "ロードした asset が backend に返されていない");
            Assert.That(Director.ContainsScene("Events"), Is.False);
        }

        /// <summary>個体の終わりの公開の時点で、片付いている事と、Scene 所有の asset の所有者の数を読む。</summary>
        private async UniTask<int> OwnersAtEndAsync(ISceneInstance instance)
        {
            await Continued.Clean(instance.WhenEnded, instance.Identity);
            return AssetManagement.GetOwners(AssetKey.FromAddress(Address)).Count;
        }

        [UnityTest]
        public IEnumerator DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner_Continued()
            => Continued.Test(async () =>
            {
                SetupSingleScene("Events");
                var events = Record("Events");
                var loadStarted = HoldSceneScopedLoadInOnLoaded("Events");

                var add = Director.AddScene("Events", null, CancellationToken.None);
                await loadStarted.Task;

                var owners = OwnersAtEndAsync(Director.GetCurrentInstance("Events")!);
                await Director.UnloadScene("Events");
                Assert.That(events.States, Has.No.Member(SceneState.PreUnloading), "ロードの完了より前に unload が始まった");

                _backend.CompletePending();
                await add;

                AssertUnloadedOnceAfterStableWithoutOwner_Continued(events);
                Assert.That(await owners, Is.Zero, "G2: 個体の終わりの時点で所有者が残る");
                Continued.Seen("G2 G4", "Events の終わりで hook の対と実体が片付き、所有者 0・返却 1 回");
            });

        [UnityTest]
        public IEnumerator ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner_Continued()
            => Continued.Test(async () =>
            {
                SetupParentChild("Cell", "Events", LoadType.OnDemand);
                await Director.AddScene("Cell", null, CancellationToken.None);
                var events = Record("Events");
                var loadStarted = HoldSceneScopedLoadInOnLoaded("Events");

                var add = Director.AddScene("Events", null, CancellationToken.None);
                await loadStarted.Task;

                var owners = OwnersAtEndAsync(Director.GetCurrentInstance("Events")!);
                var parentUnload = Continued.Clean(Director.UnloadScene("Cell"), "Cell", "Events");
                Assert.That(events.States, Has.No.Member(SceneState.PreUnloading), "ロードの完了より前に子の unload が始まった");

                _backend.CompletePending();
                await add;
                await parentUnload;

                AssertUnloadedOnceAfterStableWithoutOwner_Continued(events);
                Assert.That(Director.ContainsScene("Cell"), Is.False);
                Assert.That(await owners, Is.Zero, "G2: 個体の終わりの時点で所有者が残る");
                Continued.Seen("G2 G4", "Events の終わりで hook の対と実体が片付き、所有者 0・返却 1 回");
            });
    }
}
