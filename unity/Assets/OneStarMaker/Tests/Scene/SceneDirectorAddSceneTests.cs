#nullable enable

using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>正常系: ロード テスト。</summary>
    [TestFixture]
    public class SceneDirectorAddSceneTests : SceneDirectorTestBase
    {
        [UnityTest]
        public IEnumerator AddScene_SingleScene_ReachesStable() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            await director.Add("TestScene");

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
            Assert.IsTrue(Factory.GetCreated("TestScene").PreLoadCalled);
            Assert.IsTrue(Factory.GetCreated("TestScene").LoadedCalled);
        });

        [UnityTest]
        public IEnumerator AddScene_WithParent_LoadsParentFirst() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentChild();
            await director.Add("Child");

            Assert.IsTrue(director.ContainsScene("Parent"));
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Parent"));
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Child"));
        });

        [UnityTest]
        public IEnumerator AddScene_WithNecessaryChild_LoadsChildAutomatically() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentChild("Parent", "Child", LoadType.NecessaryAlways);
            await director.Add("Parent");

            Assert.IsTrue(director.ContainsScene("Child"));
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Child"));
            Assert.IsTrue(Factory.GetCreated("Child").PreLoadCalled);
        });

        [UnityTest]
        public IEnumerator AddScene_WithOnDemandChild_DoesNotLoadChild() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentChild("Parent", "Child", LoadType.OnDemand);
            await director.Add("Parent");

            Assert.IsFalse(director.ContainsScene("Child"));
        });

        [UnityTest]
        public IEnumerator AddScene_ThreeLevelOnDemandLeaf_LoadsAncestorsAndLeafToStable() =>
            UniTask.ToCoroutine(async () =>
            {
                var director = SetupThreeLevel(
                    midLoadType: LoadType.NecessaryAlways,
                    leafLoadType: LoadType.OnDemand);
                await director.Add("Leaf");

                Assert.AreEqual(SceneState.Stable, director.GetSceneState("Root"));
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("Mid"));
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("Leaf"));
            });

        [UnityTest]
        public IEnumerator AddScene_OnDemandChild_LoadsNecessaryAlwaysSiblingOnly() =>
            UniTask.ToCoroutine(async () =>
            {
                var director = SetupParentWithMixedChildren();
                await director.Add("Demand");

                Assert.AreEqual(SceneState.Stable, director.GetSceneState("Session"));
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("Always"));
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("Demand"));
                Assert.IsFalse(director.ContainsScene("OtherDemand"));
            });
    }
}
