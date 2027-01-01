#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Runtime.UISystem.Behaviors;
using OneStarMaker.Runtime.UISystem.Behaviors.Library;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using SampleGame.InGame.Menu;
using SampleGame.InGame.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>実物の SceneDirector・UICommon・メニューの Scene / View / UXML を panel に載せる、メニューの test の土台。</summary>
    public abstract class InGameMenuTestBase : SceneDirectorTestBase
    {
        protected const string EquipmentIdentity = "EquipmentMenu";
        protected const string ItemIdentity = "ItemMenu";
        protected const string DetailIdentity = "ItemDetail";

        private const string MenuDirectory = "Assets/SampleGame/InGame/InGameSession/InGameMenu/";

        /// <summary>行の選択の演出の終わりの拡大率。制作者が変える asset に test が依らないよう、test が自分の設定を差す。</summary>
        protected const float SelectedScale = 1.25f;

        protected const float DeselectedScale = 0.95f;

        protected const float EmphasizedScale = 1.5f;

        protected const float RetreatedOpacity = 0.4f;

        protected static readonly Color FlashColor = Color.green;

        private const float RowEffectSeconds = 0.3f;

        private const float StageSeconds = 0.25f;

        /// <summary>この identity の Scene のロードを失敗させる。</summary>
        protected string? _failingIdentity;

        /// <summary>View の部品を割り当てた後、Root を作る前に呼ばれる。Root の生成の失敗は、ここで部品を外して起こす。</summary>
        protected Action<UIToolkitView>? _viewCreated;

        /// <summary>この identity の View に、本来の物の代わりに割り当てる UXML。空なら割り当てない。</summary>
        protected (string Identity, string UxmlPath)? _wrongUxml;

        private protected MenuInputRig _rig = null!;
        private InGameMenuScene? _menuScene;
        private GameObject? _documentGo;
        private readonly Dictionary<string, GameObject> _views = new();
        private PanelSettings? _panelSettings;
        protected VisualElement _modal = null!;

        // 前の test が残した GC 待ちの購読を、この test の数に入れない。
        private int _trackedBefore;

        [SetUp]
        public void RememberEarlierSubscriptions()
        {
            _trackedBefore = 0;
            ObservableTracker.ForEachActiveTask(state => _trackedBefore = Math.Max(_trackedBefore, state.TrackingId));
        }

        /// <summary>この test が始まった後に足され、まだ生きている購読の数。ObservableTracker を有効にしてから使う。</summary>
        protected int Subscriptions()
        {
            var count = 0;
            ObservableTracker.ForEachActiveTask(state => count += state.TrackingId > _trackedBefore ? 1 : 0);
            return count;
        }

        [TearDown]
        public void DisposePanel()
        {
            _rig?.Dispose();
            _failingIdentity = null;
            _viewCreated = null;
            _wrongUxml = null;

            // 落ちた test では、壊す途中で Scene の片付けが進み、ここの表が変わりうる。
            foreach (var view in new List<GameObject>(_views.Values))
            {
                if (view != null) DestroyView(view);
            }

            _views.Clear();
            if (_documentGo != null) UnityEngine.Object.DestroyImmediate(_documentGo);
            if (_panelSettings != null) UnityEngine.Object.DestroyImmediate(_panelSettings);
        }

        protected ISceneInstance? Menu => ((IScenes)Director).Find(InGameMenuInput.MenuIdentity);

        protected InGameMenuView View => (InGameMenuView)UICommon.GetUIView(InGameMenuInput.MenuIdentity)!;

        protected async UniTask<ISceneInstance> OpenAsync()
        {
            _rig.Press();
            var menu = Menu!;
            Assert.That(await menu.WhenReady, Is.True);
            return menu;
        }

        /// <summary>根のメニューが子を開く時の AddChild だけを差し替える。</summary>
        protected void OverrideMenuAddChild(Func<SceneRequest> addChild)
            => typeof(SceneBase).GetField("_scenes", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(_menuScene, new MenuInputRig.MenuScenes(Director) { AddChildOverride = addChild });

        protected async UniTask AssertClosedAsync()
        {
            await InGameMenuInputTests.WaitUntilAsync(() => !_rig.Input.IsHolding);
            Assert.That(Menu, Is.Null);
            Assert.That(UICommon.GetUIView(InGameMenuInput.MenuIdentity), Is.Null);
            Assert.That(_modal.childCount, Is.Zero, "no root or blocker is left");
            Assert.That(_rig.Manager.ActiveMap, Is.EqualTo(InputControlMap.Player));
            Assert.That(_rig.Flight.InputEnabled, Is.True);
            Assert.That(_rig.Flight.CursorLocked, Is.True);
        }

        protected async UniTask StartAsync()
        {
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _documentGo = new GameObject("MenuDocument");
            var document = _documentGo.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            typeof(UICommon).GetField("_panelRenderer", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(UICommon, UICommon.gameObject.AddComponent<PanelRenderer>());
            UICommon.BuildLayerContainers(document.rootVisualElement);
            _modal = document.rootVisualElement.Q("Layer-Modal");

            var session = SceneTestHelper.CreateSceneResource("InGameSession");
            var player = SceneTestHelper.CreateSceneResource("PlayerScene", LoadType.NecessaryAlways, session);
            var menu = SceneTestHelper.CreateSceneResource(InGameMenuInput.MenuIdentity, LoadType.OnDemand, session);
            SceneTestHelper.AddChild(session, player);
            var equipment = SceneTestHelper.CreateSceneResource(EquipmentIdentity, LoadType.OnDemand, menu);
            SceneTestHelper.AddChild(session, menu);
            var item = SceneTestHelper.CreateSceneResource(ItemIdentity, LoadType.OnDemand, menu);
            SceneTestHelper.AddChild(menu, equipment);
            SceneTestHelper.AddChild(menu, item);
            var detail = SceneTestHelper.CreateSceneResource(DetailIdentity, LoadType.OnDemand, item);
            SceneTestHelper.AddChild(item, detail);
            Map = SceneTestHelper.CreateSceneResourceMap(session, player, menu, equipment, item, detail);
            CreatedSOs.AddRange(new ScriptableObject[] { session, player, menu, equipment, item, detail, Map });

            Director = new TestableSceneDirector(new MenuSceneFactory(scene => _menuScene = scene), UICommon, Map, AssetManagement)
            {
                RootObjectsFactory = identity =>
                {
                    if (identity == _failingIdentity) throw new InvalidOperationException("load failed by the test");
                    return identity switch
                    {
                        InGameMenuInput.MenuIdentity => CreateView<InGameMenuView>(identity, "InGameMenu.uxml"),
                        EquipmentIdentity => CreateView<EquipmentMenuView>(identity, "EquipmentMenu/EquipmentMenu.uxml"),
                        ItemIdentity => CreateView<ItemMenuView>(identity, "ItemMenu/ItemMenu.uxml"),
                        DetailIdentity => CreateView<ItemDetailView>(identity, "ItemMenu/ItemDetail/ItemDetail.uxml"),
                        _ => Array.Empty<GameObject>(),
                    };
                },
                UnitySceneUnloadAction = identity =>
                {
                    if (_views.Remove(identity, out var view)) DestroyView(view);
                    return UniTask.CompletedTask;
                },
            };
            _rig = await MenuInputRig.CreateAsync(Director, locked: true);
        }

        private GameObject[] CreateView<T>(string identity, string uxmlPath)
            where T : UIToolkitView
        {
            if (_wrongUxml is { } wrong && wrong.Identity == identity) uxmlPath = wrong.UxmlPath;
            var go = new GameObject(identity);
            _views[identity] = go;
            var view = go.AddComponent<T>();
            if (uxmlPath.Length > 0)
            {
                var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MenuDirectory + uxmlPath);
                Assert.That(uxml != null, Is.True, uxmlPath);
                view.AssignVisualTreeAssetForEditor(uxml!);
            }

            if (view is ItemMenuView)
            {
                AssignRowField(view, "_rowTemplate", LoadTemplate("ItemMenu/ItemRow.uxml"));
                AssignRowField(view, "_keyItemRowTemplate", LoadTemplate("ItemMenu/KeyItemRow.uxml"));
                AssignRowField(view, "_selectEffect", CreateEffect(new ScaleBehavior(DeselectedScale, SelectedScale, RowEffectSeconds, true)));
                AssignRowField(view, "_deselectEffect", CreateEffect(new ScaleBehavior(SelectedScale, DeselectedScale, RowEffectSeconds, true)));
                AssignRowField(view, "_decideEffect", CreateEffect(new FlashBehavior(FlashColor, RowEffectSeconds)));
                AssignRowField(view, "_emphasizeEffect", CreateEffect(new ScaleBehavior(SelectedScale, EmphasizedScale, StageSeconds, true)));
                AssignRowField(view, "_retreatEffect", CreateEffect(new FadeBehavior(1f, RetreatedOpacity, StageSeconds, true)));
                AssignRowField(view, "_returnEffect", CreateEffect(new FadeBehavior(RetreatedOpacity, 1f, StageSeconds, true)));
            }

            _viewCreated?.Invoke(view);
            return new[] { go };
        }

        private static VisualTreeAsset LoadTemplate(string uxmlPath)
            => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MenuDirectory + uxmlPath);

        protected static void AssignRowField(UIToolkitView view, string field, UnityEngine.Object? value)
            => typeof(ItemMenuView).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(view, value);

        private BehaviorAsset CreateEffect(IUIBehavior step)
        {
            var asset = ScriptableObject.CreateInstance<BehaviorAsset>();
            CreatedSOs.Add(asset);
            using var serialized = new SerializedObject(asset);
            var steps = serialized.FindProperty("_steps");
            steps.arraySize = 1;
            steps.GetArrayElementAtIndex(0).managedReferenceValue = step;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        // EditMode では OnDestroy が発火しない。購読と ViewModel の片付けも製品と同じに走らせる。
        private static void DestroyView(GameObject go)
        {
            typeof(UIToolkitView).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(go.GetComponent<UIToolkitView>(), null);
            UnityEngine.Object.DestroyImmediate(go);
        }

        private sealed class MenuSceneFactory : ISceneFactory
        {
            private readonly Action<InGameMenuScene> _created;

            internal MenuSceneFactory(Action<InGameMenuScene> created) => _created = created;

            public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery)
                => sceneResource.Identity switch
                {
                    InGameMenuInput.MenuIdentity => CreateMenu(sceneResource, sceneQuery),
                    EquipmentIdentity => new InGameMenuChildScene(sceneResource, sceneQuery, NullLoggerFactory.Instance),
                    ItemIdentity => new ItemMenuScene(sceneResource, sceneQuery, NullLoggerFactory.Instance),
                    DetailIdentity => new ItemDetailScene(sceneResource, sceneQuery, NullLoggerFactory.Instance),
                    _ => new TestSceneBase(sceneResource, sceneQuery),
                };

            private InGameMenuScene CreateMenu(SceneResource sceneResource, ISceneQuery sceneQuery)
            {
                var scene = new InGameMenuScene(sceneResource, sceneQuery, NullLoggerFactory.Instance);
                _created(scene);
                return scene;
            }
        }
    }
}
