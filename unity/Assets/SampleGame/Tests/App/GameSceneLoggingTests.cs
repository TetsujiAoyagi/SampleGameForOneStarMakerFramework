#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.CameraSystem.Abstractions;
using OneStarMaker.Runtime.Rendering.Environments;
using OneStarMaker.Tests.CameraSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using OneStarMaker.Tests.SceneSystem;
using UnityEngine.TestTools;
using SampleGame.DependOnAll;
using SampleGame.InGame.World;
using SampleGame.InGame.Streaming;
using SampleGame.OutGame.Scenes;
using RuntimeCameraSystem = OneStarMaker.Runtime.CameraSystem.Core.CameraSystem;
using Cysharp.Threading.Tasks;
using System.Threading;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.UpdateSystem.Api;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>
    /// SampleGame の scene ファクトリの構築契約を検証する。
    ///
    /// <para>
    /// 依存はすべてコンストラクタ必須引数であり、null は生成時点で弾く。
    /// 未知の scene identity は例外ではなく null を返す。
    /// </para>
    /// </summary>
    [TestFixture]
    public sealed class GameSceneFactoryTests
    {
        [Test]
        public void Constructor_NullLoggerFactory_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new GameSceneFactory(null!, null!, null!, CellCompanionSet.Full, new FakeRenderEnvironmentForFactory(), new NoopVfxSystem()));
        }

        [Test]
        public void Constructor_NullCameraSystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new GameSceneFactory(
                    NullLoggerFactory.Instance,
                    null!,
                    new NoopCameraBackgroundApplier(),
                    CellCompanionSet.Full,
                    new FakeRenderEnvironmentForFactory(),
                    new NoopVfxSystem()));
        }

        [Test]
        public void Constructor_NullCameraBackgroundApplier_Throws()
        {
            var cameraSystem = new RuntimeCameraSystem(new FakeCameraBackend());

            Assert.Throws<ArgumentNullException>(
                () => new GameSceneFactory(
                    NullLoggerFactory.Instance,
                    cameraSystem,
                    null!,
                    CellCompanionSet.Full,
                    new FakeRenderEnvironmentForFactory(),
                    new NoopVfxSystem()));
        }

        [Test]
        public void CreateSceneClass_UnknownIdentity_ReturnsNull()
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var resource = SceneTestHelper.CreateSceneResource("Unknown");

            var scene = factory.CreateSceneClass(
                resource,
                new StubSceneQuery(),
                new StubSceneController());

            Assert.IsNull(scene);
        }

        [Test]
        public void CreateSceneClass_CellIdentity_ReturnsDemoCellScene()
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var resource = SceneTestHelper.CreateSceneResource(
                "Qualifier_With_Underscore_Cell_not_an_int_east",
                streamByDistance: true);

            var scene = factory.CreateSceneClass(
                resource,
                new StubSceneQuery(),
                new StubSceneController());

            Assert.That(scene, Is.TypeOf<DemoCellScene>());
        }

        [Test]
        public void CreateSceneClass_StructuralCellChild_ReturnsCompanionScene()
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var parent = SceneTestHelper.CreateSceneResource("opaque-parent", streamByDistance: true);
            var child = SceneTestHelper.CreateSceneResource("Spring_Environment_west_east", parent: parent);

            var scene = factory.CreateSceneClass(child, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.TypeOf<CellCompanionScene>());
        }

        [Test]
        public void CreateSceneClass_SeasonLightingWithoutCellParent_IsNotCompanion()
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var resource = SceneTestHelper.CreateSceneResource("Spring_Lighting");

            var scene = factory.CreateSceneClass(resource, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.TypeOf<SeasonLightingScene>());
            Assert.That(scene, Is.Not.TypeOf<CellCompanionScene>());
        }

        // Scene の無い季節（Summer）も含める: 作成の道具はどの季節の Atmosphere も作れるので、
        // factory が Spring だけを分類すると、作れた Scene がロード時に null で落ちる。
        [TestCase("Spring_AtmosphereVFX", "Season_Spring")]
        [TestCase("Summer_AtmosphereVFX", "Season_Summer")]
        public void CreateSceneClass_SeasonAtmosphereVfx_ReturnsAtmosphereScene(string identity, string parentIdentity)
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var parent = SceneTestHelper.CreateSceneResource(parentIdentity);
            var child = SceneTestHelper.CreateSceneResource(identity, LoadType.NecessaryAlways, parent: parent);

            var scene = factory.CreateSceneClass(child, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.TypeOf<SeasonAtmosphereVfxScene>());
        }

        [TestCase("Spring_AtmosphereVFX", "Season_Summer")]
        [TestCase("Spring_AtmosphereVFX", null)]
        public void CreateSceneClass_AtmosphereNameWithoutMatchingSeasonParent_IsNotClassified(string identity, string? parentIdentity)
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var parent = parentIdentity == null ? null : SceneTestHelper.CreateSceneResource(parentIdentity);
            var child = SceneTestHelper.CreateSceneResource(identity, LoadType.NecessaryAlways, parent: parent);

            var scene = factory.CreateSceneClass(child, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.Null);
        }

        // major Event は名前（{Season}_Event_{slug}）・親（同じ Season、非 streaming）・OnDemand の全部で分類する。
        [TestCase("Spring_Event_MultiCellProof", "Season_Spring")]
        [TestCase("Summer_Event_X", "Season_Summer")]
        public void CreateSceneClass_SeasonMajorEvent_ReturnsMajorEventScene(string identity, string parentIdentity)
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var parent = SceneTestHelper.CreateSceneResource(parentIdentity);
            var child = SceneTestHelper.CreateSceneResource(identity, LoadType.OnDemand, parent: parent);

            var scene = factory.CreateSceneClass(child, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.TypeOf<SeasonMajorEventScene>());
        }

        // 既存の Season の子の分類は major Event の追加で変わらない（構造だけの判定は Lighting を飲み込む）。
        [TestCase("Spring_Lighting", LoadType.NecessaryAlways, typeof(SeasonLightingScene))]
        [TestCase("Spring_AtmosphereVFX", LoadType.NecessaryAlways, typeof(SeasonAtmosphereVfxScene))]
        public void CreateSceneClass_OtherSeasonChildren_KeepTheirClass(string identity, LoadType loadType, Type expected)
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var parent = SceneTestHelper.CreateSceneResource("Season_Spring");
            var child = SceneTestHelper.CreateSceneResource(identity, loadType, parent: parent);

            var scene = factory.CreateSceneClass(child, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.TypeOf(expected));
        }

        // 名前の規則に合わない子、親が別 Season、OnDemand でない誤った authoring は major Event にしない。
        [TestCase("Spring_Foo", "Season_Spring", LoadType.OnDemand)]
        [TestCase("Summer_Event_X", "Season_Spring", LoadType.OnDemand)]
        [TestCase("Spring_Event_", "Season_Spring", LoadType.OnDemand)]
        [TestCase("Spring_Event_MultiCellProof", "Season_Spring", LoadType.NecessaryAlways)]
        [TestCase("Spring_Event_MultiCellProof", "Season_Spring", LoadType.IncrementalAlways)]
        public void CreateSceneClass_MajorEventMismatch_IsNotClassified(string identity, string parentIdentity, LoadType loadType)
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var parent = SceneTestHelper.CreateSceneResource(parentIdentity);
            var child = SceneTestHelper.CreateSceneResource(identity, loadType, parent: parent);

            var scene = factory.CreateSceneClass(child, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.Not.TypeOf<SeasonMajorEventScene>());
            Assert.That(scene, Is.Null);
        }

        [Test]
        public void Constructor_NullRenderEnvironment_Throws()
        {
            var cameraSystem = new RuntimeCameraSystem(new FakeCameraBackend());

            Assert.Throws<ArgumentNullException>(
                () => new GameSceneFactory(
                    NullLoggerFactory.Instance,
                    cameraSystem,
                    new NoopCameraBackgroundApplier(),
                    CellCompanionSet.Full,
                    null!,
                    new NoopVfxSystem()));
        }

        [Test]
        public void Constructor_NullVfxSystem_Throws()
        {
            var cameraSystem = new RuntimeCameraSystem(new FakeCameraBackend());

            Assert.Throws<ArgumentNullException>(
                () => new GameSceneFactory(
                    NullLoggerFactory.Instance,
                    cameraSystem,
                    new NoopCameraBackgroundApplier(),
                    CellCompanionSet.Full,
                    new FakeRenderEnvironmentForFactory(),
                    null!));
        }

        [Test]
        public void CreateSceneClass_SpringLightingCellChild_ReturnsCompanionScene()
        {
            var factory = CreateFactory(NullLoggerFactory.Instance);
            var parent = SceneTestHelper.CreateSceneResource("opaque-parent", streamByDistance: true);
            var child = SceneTestHelper.CreateSceneResource("Spring_Lighting_4_2", parent: parent);

            var scene = factory.CreateSceneClass(child, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.TypeOf<CellCompanionScene>());
        }

        [TestCase(CellCompanionSet.Full)]
        [TestCase(CellCompanionSet.Planner)]
        [TestCase(CellCompanionSet.Lighting)]
        [TestCase(CellCompanionSet.Vfx)]
        public void CreateSceneClass_InGameSession_ForwardsCompanionSet(CellCompanionSet companionSet)
        {
            var factory = CreateFactory(NullLoggerFactory.Instance, companionSet);
            var resource = SceneTestHelper.CreateSceneResource("InGameSession");

            var scene = factory.CreateSceneClass(resource, new StubSceneQuery(), new StubSceneController());

            Assert.That(scene, Is.TypeOf<global::SampleGame.InGame.InGameSession>());
            var field = typeof(global::SampleGame.InGame.InGameSession)
                .GetField("_companionSet", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(field!.GetValue(scene), Is.EqualTo(companionSet));
        }

        private static GameSceneFactory CreateFactory(
            ILoggerFactory loggerFactory,
            CellCompanionSet companionSet = CellCompanionSet.Full)
        {
            var cameraSystem = new RuntimeCameraSystem(new FakeCameraBackend());
            return new GameSceneFactory(
                loggerFactory,
                cameraSystem,
                new NoopCameraBackgroundApplier(),
                companionSet,
                new FakeRenderEnvironmentForFactory(),
                new NoopVfxSystem());
        }

        /// <summary>何も登録しない VfxSystem。factory・Scene class の生成だけを見るテストで使う。</summary>
        private sealed class NoopVfxSystem : IVfxSystem
        {
            public IVfxHandle Spawn(in VfxSpawnRequest request, AssetOwner owner) => NullVfxHandle.Instance;

            public IVfxHandle Adopt(UnityEngine.Object placed, AssetOwner owner, string? timeLayerId = UpdateLayerIds.Gameplay)
                => NullVfxHandle.Instance;
        }

        private sealed class FakeRenderEnvironmentForFactory : IRenderEnvironment
        {
            public bool HasActiveOwner => false;

            public RenderEnvironmentLease Acquire(object ownerKey)
                => throw new NotImplementedException();
        }

        private sealed class NoopCameraBackgroundApplier : ICameraBackgroundApplier
        {
            public void SetClearFlag(ICameraView view, ClearFlag clearFlag, UnityEngine.Color color)
            {
            }
        }

        private sealed class StubSceneQuery : ISceneQuery
        {
            public SceneBase? GetLoadedScene(string identity) => null;

            public bool IsSceneLoaded(string identity) => false;
            public bool IsSceneStable(string identity) => false;
        }

        private sealed class StubSceneController : ISceneController
        {
            public UniTask AddScene(string sceneIdentify, Func<UniTask>? afterOnLoadedTask, CancellationToken ct, SceneContext? context = null, IProgress<SceneLoadProgress>? progress = null, LoadingDisplayType loadingDisplay = LoadingDisplayType.None, IReadOnlyDictionary<string, string>? telemetryTags = null, int priority = 100, TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
            {
                return UniTask.CompletedTask;
            }

            public void ClearHistory()
            {
            }

            public UniTask GoBack(CancellationToken ct, SceneContext? context = null, LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen, IReadOnlyDictionary<string, string>? telemetryTags = null)
            {
                return UniTask.CompletedTask;
            }

            public UniTask SwitchScene(string? fromSceneIdentify, string toSceneIdentify, CancellationToken ct, SceneContext? context = null, LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen, IReadOnlyDictionary<string, string>? telemetryTags = null)
            {
                return UniTask.CompletedTask;
            }

            public UniTask UnloadScene(string sceneIdentify, LoadingDisplayType loadingDisplay = LoadingDisplayType.None, IReadOnlyDictionary<string, string>? telemetryTags = null, TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
            {
                return UniTask.CompletedTask;
            }
        }
    }

    /// <summary>
    /// SampleGame の scene 間コマンド伝搬を検証する。
    ///
    /// <para>
    /// 子 scene の追加・自身の unload といった遷移要求が、
    /// scene 側から SceneDirector の正しい API に届くことを主張する。
    /// </para>
    /// </summary>
    [TestFixture]
    public sealed class GameSceneCommandTests : SceneDirectorTestBase
    {
        private IScenes Scenes => Director;

        /// <summary>HpGauge のダイアログ要求は、自分の個体の下に ConfirmDialog を開く（AddChild(Self)）。</summary>
        [UnityTest]
        public IEnumerator HpGaugeScene_HandleOpenDialogRequested_OpensConfirmDialogUnderSelf()
            => UniTask.ToCoroutine(async () =>
        {
            BuildDialogTree();
            var host = await Scenes.Add("HpGauge");
            Assert.That(host.TryGetService<HpGaugeScene>(out var hpGauge), Is.True);

            InvokeNonPublic(hpGauge, nameof(HpGaugeScene), "HandleOpenDialogRequested");
            await WaitUntilAsync(() => Scenes.Find("ConfirmDialog") is { IsAvailable: true });

            var dialog = Scenes.Find("ConfirmDialog")!;
            Assert.That(dialog.Parent, Is.SameAs(host), "the dialog is bound to the HpGauge instance");
        });

        /// <summary>ConfirmDialog の決定は自分の個体を外す（Remove(Self)）。開いた側は WhenEnded で Removed を読める。</summary>
        [UnityTest]
        public IEnumerator ConfirmDialogScene_HandleDecided_RemovesSelf()
            => UniTask.ToCoroutine(async () =>
        {
            BuildDialogTree();
            var host = await Scenes.Add("HpGauge");
            var dialog = await Scenes.AddChild(host, "ConfirmDialog");
            Assert.That(dialog.TryGetService<ConfirmDialogScene>(out var confirm), Is.True);

            InvokeNonPublic(confirm, nameof(ConfirmDialogScene), "HandleDecided", false);
            var end = await dialog.WhenEnded;

            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(host.IsAvailable, Is.True, "the host stays");
        });

        private void BuildDialogTree()
        {
            var hpGauge = SceneTestHelper.CreateSceneResource("HpGauge", LoadType.OnDemand);
            var dialog = SceneTestHelper.CreateSceneResource("ConfirmDialog", LoadType.OnDemand, hpGauge);
            SceneTestHelper.AddChild(hpGauge, dialog);
            CreatedSOs.Add(hpGauge);
            CreatedSOs.Add(dialog);
            Map = SceneTestHelper.CreateSceneResourceMap(hpGauge, dialog);
            CreatedSOs.Add(Map);
            Director = new TestableSceneDirector(new DialogSceneFactory(), UICommon, Map, AssetManagement);
        }

        private static async UniTask WaitUntilAsync(Func<bool> condition)
        {
            for (var frame = 0; frame < 120; frame++)
            {
                if (condition())
                {
                    return;
                }

                await UniTask.Yield();
            }

            Assert.Fail("not reached within 120 frames");
        }

        private sealed class DialogSceneFactory : ISceneFactory
        {
            public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery, ISceneController sceneController)
                => sceneResource.Identity == "HpGauge"
                    ? new HpGaugeScene(sceneResource, sceneQuery, sceneController, NullLoggerFactory.Instance)
                    : new ConfirmDialogScene(sceneResource, sceneQuery, sceneController, NullLoggerFactory.Instance);
        }

        private static void InvokeNonPublic(
            object target,
            string typeName,
            string methodName,
            params object[] arguments)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"{typeName}.{methodName} が見つかりません。");
            method!.Invoke(target, arguments);
        }

    }
}
