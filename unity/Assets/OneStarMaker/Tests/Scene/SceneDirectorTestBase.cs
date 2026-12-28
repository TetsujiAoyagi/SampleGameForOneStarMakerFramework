#nullable enable

using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// SceneDirector テストの共通基底クラス。
    /// SetUp / TearDown とセットアップヘルパーを提供する。
    /// </summary>
    public abstract class SceneDirectorTestBase
    {
        protected TestableSceneDirector Director = null!;
        protected FakeSceneFactory Factory = null!;
        protected UICommon UICommon = null!;
        protected SceneResourceMap Map = null!;

        /// <summary>
        /// FakeAssetBackend 入り AssetManagement。
        /// SceneDirector テスト全体で共有し、Addressables ビルドなしで実行する。
        /// </summary>
        protected Runtime.AssetManagement.AssetManagement AssetManagement = null!;
        protected readonly List<ScriptableObject> CreatedSOs = new();

        private GameObject _uiCommonGo = null!;

        [SetUp]
        public void SetUp()
        {
            UpdateActivationGateOracle.Reset();
            _uiCommonGo = new GameObject("UICommon_Test");
            UICommon = _uiCommonGo.AddComponent<UICommon>();
            Factory = new FakeSceneFactory();
            // Addressables 直叩きを排除した AssetManagement を全 SceneDirector テストで共有
            AssetManagement = new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend());
        }

        [TearDown]
        public void TearDown()
        {
            Director?.Dispose();

            foreach (var so in CreatedSOs)
            {
                if (so != null)
                {
                    Object.DestroyImmediate(so);
                }
            }
            CreatedSOs.Clear();

            if (_uiCommonGo != null)
            {
                Object.DestroyImmediate(_uiCommonGo);
            }

            // Update の活性化の gate の今の規則の写しと読み口の突き合わせ（UpdateActivationGateOracle）。
            // 後片付けの後に言明し、この test の中で作った全部の TestableSceneDirector の違反を落とす。
            Assert.That(
                UpdateActivationGateOracle.Violations,
                Is.Empty,
                "activation gate oracle: " + string.Join(" | ", UpdateActivationGateOracle.Violations));
        }

        // ─── Request helpers ───

        /// <summary>Ready に達しない要求を待ち、要求が受けた例外を返す。元の失敗は End.Failure、解放の失敗は CleanupFailure に在る。</summary>
        protected static async UniTask<SceneNotReadyException> NotReadyAsync(SceneRequest request)
        {
            try
            {
                await request;
            }
            catch (SceneNotReadyException ex)
            {
                return ex;
            }

            throw new AssertionException(request.Identity + " reached Ready");
        }

        /// <summary>
        /// 要求の個体の生成の観測（SceneLoad の行）が書かれるまで待つ。Ready に達したか、達せずに終わった時に書かれる。取り下げた要求は
        /// 個体の終わりより先に決着するので、行を読む前に待つ。
        /// </summary>
        protected static async UniTask LoadFlowFinished(SceneRequest request)
        {
            var instance = request.Instance!;
            if (!await instance.WhenReady)
            {
                await instance.WhenEnded;
            }
        }

        // ─── Setup helpers ───

        /// <summary>単一シーンの SceneDirector を構築する。</summary>
        protected TestableSceneDirector SetupSingleScene(
            string identity = "TestScene",
            LoadType loadType = LoadType.OnDemand)
        {
            var resource = SceneTestHelper.CreateSceneResource(identity, loadType);
            CreatedSOs.Add(resource);

            Map = SceneTestHelper.CreateSceneResourceMap(resource);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            return Director;
        }

        /// <summary>親子2階層の SceneDirector を構築する。</summary>
        protected TestableSceneDirector SetupParentChild(
            string parentId = "Parent",
            string childId = "Child",
            LoadType childLoadType = LoadType.NecessaryAlways)
        {
            var parentRes = SceneTestHelper.CreateSceneResource(parentId);
            var childRes = SceneTestHelper.CreateSceneResource(childId, childLoadType, parentRes);
            SceneTestHelper.AddChild(parentRes, childRes);

            CreatedSOs.Add(parentRes);
            CreatedSOs.Add(childRes);

            Map = SceneTestHelper.CreateSceneResourceMap(parentRes, childRes);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            return Director;
        }

        /// <summary>
        /// ストリーミング統合テスト用: World 親 + gridWidth×gridHeight 個の OnDemand セル
        /// （<c>Cell_{x}_{y}</c>）を構築する。
        /// </summary>
        protected TestableSceneDirector SetupWorldWithCellGrid(
            int gridWidth,
            int gridHeight,
            string worldId = "World")
        {
            var worldRes = SceneTestHelper.CreateSceneResource(worldId);
            CreatedSOs.Add(worldRes);

            var cellResources = new SceneResource[gridWidth * gridHeight];
            var index = 0;

            for (var x = 0; x < gridWidth; x++)
            {
                for (var y = 0; y < gridHeight; y++)
                {
                    // 格子 identity はアプリの Cell_{x}_{y} と同じ文字列にする。フレームワークテストは CellIdentity 型を参照しない。
                    var cellId = string.Concat("Cell_", x, "_", y);
                    var cellRes = SceneTestHelper.CreateSceneResource(cellId, LoadType.OnDemand, worldRes);
                    SceneTestHelper.AddChild(worldRes, cellRes);
                    cellResources[index++] = cellRes;
                    CreatedSOs.Add(cellRes);
                }
            }

            var allResources = new SceneResource[1 + cellResources.Length];
            allResources[0] = worldRes;
            cellResources.CopyTo(allResources, 1);

            Map = SceneTestHelper.CreateSceneResourceMap(allResources);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            return Director;
        }

        /// <summary>親 → 子 → 孫 の3階層を構築する。</summary>
        protected TestableSceneDirector SetupThreeLevel(
            string rootId = "Root",
            string midId = "Mid",
            string leafId = "Leaf",
            LoadType midLoadType = LoadType.NecessaryAlways,
            LoadType leafLoadType = LoadType.NecessaryAlways)
        {
            var rootRes = SceneTestHelper.CreateSceneResource(rootId);
            var midRes = SceneTestHelper.CreateSceneResource(midId, midLoadType, rootRes);
            var leafRes = SceneTestHelper.CreateSceneResource(leafId, leafLoadType, midRes);
            SceneTestHelper.AddChild(rootRes, midRes);
            SceneTestHelper.AddChild(midRes, leafRes);

            CreatedSOs.Add(rootRes);
            CreatedSOs.Add(midRes);
            CreatedSOs.Add(leafRes);

            Map = SceneTestHelper.CreateSceneResourceMap(rootRes, midRes, leafRes);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            return Director;
        }

        /// <summary>
        /// 親の下に NecessaryAlways 1 つと OnDemand 複数をぶら下げる。
        /// AddScene 祖先ロードの LoadType 再帰テスト用。
        /// </summary>
        protected TestableSceneDirector SetupParentWithMixedChildren(
            string parentId = "Session",
            string necessaryChildId = "Always",
            string onDemandChildId = "Demand",
            string extraOnDemandChildId = "OtherDemand")
        {
            var parentRes = SceneTestHelper.CreateSceneResource(parentId);
            var necessaryRes = SceneTestHelper.CreateSceneResource(
                necessaryChildId, LoadType.NecessaryAlways, parentRes);
            var demandRes = SceneTestHelper.CreateSceneResource(
                onDemandChildId, LoadType.OnDemand, parentRes);
            var extraRes = SceneTestHelper.CreateSceneResource(
                extraOnDemandChildId, LoadType.OnDemand, parentRes);
            SceneTestHelper.AddChild(parentRes, necessaryRes);
            SceneTestHelper.AddChild(parentRes, demandRes);
            SceneTestHelper.AddChild(parentRes, extraRes);

            CreatedSOs.Add(parentRes);
            CreatedSOs.Add(necessaryRes);
            CreatedSOs.Add(demandRes);
            CreatedSOs.Add(extraRes);

            Map = SceneTestHelper.CreateSceneResourceMap(
                parentRes, necessaryRes, demandRes, extraRes);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            return Director;
        }
    }
}
