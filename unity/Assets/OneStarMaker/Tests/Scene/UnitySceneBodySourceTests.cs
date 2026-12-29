#nullable enable

using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.ContentResolution;
using OneStarMaker.Tests.SceneSystem.Helpers;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>製品の供給元（<see cref="UnitySceneBodySource"/>）を Director なしで直接呼び、読み方ごとに返る実体を見る。</summary>
    [TestFixture]
    public sealed class UnitySceneBodySourceTests
    {
        /// <summary>
        /// payload の無い論理 node は Scene を読まない。返し方は、Editor の Play の複製が名前を宣言していれば台帳経由、していなければ何もしない。
        /// </summary>
        [UnityTest]
        public IEnumerator LogicalNode_ReturnsTheSameWayAsBefore([Values(true, false)] bool declared) => UniTask.ToCoroutine(async () =>
        {
            const string name = "LogicalNode";
            // OnDemand 以外では、payload の無い SceneAssetDescription が付く。
            var resource = SceneTestHelper.CreateSceneResource(name, LoadType.NecessaryAlways);
            var assets = new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend());
            try
            {
                Assert.That(resource.SceneAssetDescription!.Payloads, Is.Empty, "前提: payload が無い");
                var io = new FakeSceneIo();
                var snapshot = new EditorSnapshotSceneSource(new[]
                {
                    new EditorSnapshotDeclaredScene(declared ? name : "Other", "Assets/OsmPlaySnapshot/1_2_ab/Copy.unity",
                        "Assets/Scenes/Copy.unity", false, "abc"),
                }, io);
                assets.InstallAdoptedSceneSource(snapshot);
                var loader = new ContentRequestLoader(assets, new ResolutionPolicy(
                    new IContentProvider[] { new EditorSnapshotProvider(snapshot, "Full") }, new AcceptAllRule()));
                var source = new UnitySceneBodySource(assets, "Full", useContentDirectory: true, contentLoader: loader);

                var body = await source.Load(name, resource, 100);

                Assert.That(body, declared
                    ? Is.InstanceOf<UnitySceneBodySource.RegistryBody>()
                    : Is.InstanceOf<UnitySceneBodySource.LogicalBody>());
                Assert.That(body.Record, Is.Null);
                Assert.That(body.GetRoots(), Is.Empty);
                await body.Unload();
                Assert.That((io.Loads, io.Unloads), Is.EqualTo((0, 0)), "Scene を読まず、外しもしない");
            }
            finally
            {
                Object.DestroyImmediate(resource);
            }
        });

        private sealed class AcceptAllRule : IContentCompatibilityRule
        {
            public bool Accepts(ContentRequest request, ContentCandidate candidate, out string reason)
            {
                reason = "accepted";
                return true;
            }
        }
    }
}
