#nullable enable

using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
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
        private const string UxmlPath = "Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenu.uxml";

        private protected MenuInputRig _rig = null!;
        private GameObject? _documentGo;
        private GameObject? _viewGo;
        private PanelSettings? _panelSettings;
        protected VisualElement _modal = null!;

        [TearDown]
        public void DisposePanel()
        {
            _rig?.Dispose();
            if (_viewGo != null) UnityEngine.Object.DestroyImmediate(_viewGo);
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
            SceneTestHelper.AddChild(session, menu);
            Map = SceneTestHelper.CreateSceneResourceMap(session, player, menu);
            CreatedSOs.AddRange(new ScriptableObject[] { session, player, menu, Map });

            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            Assert.That(uxml != null, Is.True, UxmlPath);
            Director = new TestableSceneDirector(new MenuSceneFactory(), UICommon, Map, AssetManagement)
            {
                RootObjectsFactory = identity =>
                {
                    if (identity != InGameMenuInput.MenuIdentity) return Array.Empty<GameObject>();
                    _viewGo = new GameObject("InGameMenuView");
                    _viewGo.AddComponent<InGameMenuView>().AssignVisualTreeAssetForEditor(uxml!);
                    return new[] { _viewGo };
                },
                UnitySceneUnloadAction = identity =>
                {
                    if (identity == InGameMenuInput.MenuIdentity) UnityEngine.Object.DestroyImmediate(_viewGo);
                    return UniTask.CompletedTask;
                },
            };
            _rig = await MenuInputRig.CreateAsync(Director, locked: true);
        }

        private sealed class MenuSceneFactory : ISceneFactory
        {
            public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery)
                => sceneResource.Identity == InGameMenuInput.MenuIdentity
                    ? new InGameMenuScene(sceneResource, sceneQuery, NullLoggerFactory.Instance)
                    : new TestSceneBase(sceneResource, sceneQuery);
        }
    }
}
