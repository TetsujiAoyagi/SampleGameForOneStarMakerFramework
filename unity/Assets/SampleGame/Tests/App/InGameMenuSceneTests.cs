#nullable enable

using System;
using System.Collections;
using System.Linq;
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
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>
    /// 実物の SceneDirector・UICommon・メニューの Scene / View / UXML の上で、開閉と、遷移の途中の操作の最終状態を固定する。
    /// 演出の終わりは個体の Ready と終わりで待つ。
    /// </summary>
    [TestFixture]
    public sealed class InGameMenuSceneTests : SceneDirectorTestBase
    {
        private const string UxmlPath = "Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenu.uxml";

        private MenuInputRig _rig = null!;
        private GameObject? _documentGo;
        private GameObject? _viewGo;
        private PanelSettings? _panelSettings;
        private VisualElement _modal = null!;

        [TearDown]
        public void DisposePanel()
        {
            _rig?.Dispose();
            if (_viewGo != null) UnityEngine.Object.DestroyImmediate(_viewGo);
            if (_documentGo != null) UnityEngine.Object.DestroyImmediate(_documentGo);
            if (_panelSettings != null) UnityEngine.Object.DestroyImmediate(_panelSettings);
        }

        [UnityTest]
        public IEnumerator OpenThenClose_LeavesNothing_AndReturnsTheInput([Values] InGameMenuCloseRoute route)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();

            Assert.That(menu.Parent, Is.SameAs(_rig.Session));
            Assert.That(View.GetUILayer(), Is.EqualTo(UIView.UILayer.Modal));
            Assert.That(_modal.childCount, Is.EqualTo(2), "blocker and root");
            Assert.That(View.Root.Q(InGameMenuView.PanelName).style.opacity.value, Is.EqualTo(1f));

            View.HandleCloseInput(route);
            var end = await menu.WhenEnded;

            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(end.ReachedReady, Is.True);
            await AssertClosedAsync();
        });

        /// <summary>
        /// 取り消しの event が、ボタンからも、余白を押して focus が移る先からも View に届いて閉じる。
        /// 余白・枠・見出しの押下は menu-backdrop が受ける（focus が無くなると取り消しが届かない）。
        /// </summary>
        [UnityTest]
        public IEnumerator CancelEvent_ClosesFromTheButtonAndTheBackdrop(
            [Values(InGameMenuView.CloseName, InGameMenuView.BackdropName)] string focused)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            Assert.That(View.Root.Q(InGameMenuView.BackdropName).focusable, Is.True);
            Assert.That(View.Root.Q(InGameMenuView.PanelName).pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(View.Root.Q("title-label").pickingMode, Is.EqualTo(PickingMode.Ignore));

            var target = View.Root.Q(focused);
            using (var cancel = NavigationCancelEvent.GetPooled())
            {
                cancel.target = target;
                target.SendEvent(cancel);
            }

            Assert.That(menu.IsClosing, Is.True);
            await menu.WhenEnded;
            await AssertClosedAsync();
        });

        /// <summary>場面 1。入場の演出の途中で閉じる。</summary>
        [UnityTest]
        public IEnumerator CloseWhileEntering_LeavesNothing_AndReturnsTheInput()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            _rig.Press();
            var menu = Menu!;
            await InGameMenuInputTests.WaitUntilAsync(() => UICommon.GetUIView(InGameMenuInput.MenuIdentity) != null);
            Assert.That(menu.HasReachedReady, Is.False, "still entering");

            View.HandleCloseInput(InGameMenuCloseRoute.Cancel);
            var end = await menu.WhenEnded;

            Assert.That(end.Failure, Is.Null);
            await AssertClosedAsync();
        });

        /// <summary>場面 2。退場の途中の押下は捨て、閉じ終わった後の押下では新しく開ける。</summary>
        [UnityTest]
        public IEnumerator PressWhileLeaving_IsDropped_AndALaterPressOpensAgain()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var first = await OpenAsync();
            View.HandleCloseInput(InGameMenuCloseRoute.Button);
            Assert.That(first.IsClosing, Is.True);

            _rig.Press();
            _rig.Press();
            Assert.That(_rig.Scenes.Accepted, Has.Count.EqualTo(1));
            await first.WhenEnded;
            await AssertClosedAsync();

            var second = await OpenAsync();
            Assert.That(second.Sequence, Is.GreaterThan(first.Sequence));
            Assert.That(_rig.Scenes.Accepted, Has.Count.EqualTo(2));
        });

        /// <summary>
        /// 退場の途中の要求を落とさなかった時の Scene System の振る舞い（記録）。次の世代が、前の世代の終わりの後に開く。
        /// </summary>
        [UnityTest]
        public IEnumerator AddChildWhileLeaving_WithoutTheGuard_OpensTheNextGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var first = await OpenAsync();
            View.HandleCloseInput(InGameMenuCloseRoute.Button);

            var request = ((IScenes)Director).AddChild(_rig.Session, InGameMenuInput.MenuIdentity);
            Assert.That(request.Instance, Is.Not.Null.And.Not.SameAs(first));
            var second = await request;

            Assert.That(first.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(second.Sequence, Is.GreaterThan(first.Sequence));
            Assert.That(_modal.childCount, Is.EqualTo(2));
        });

        /// <summary>毎 frame、開く押下と閉じる操作を交互に与え続けても、個体は同時に 1 つまでで、最後は閉じた状態に収束する。</summary>
        [UnityTest]
        public IEnumerator Mashing_NeverHasTwoMenus_AndConverges()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            for (var frame = 0; _rig.Scenes.Accepted.Count < 3 && frame < 5000; frame++)
            {
                _rig.Step(frame % 2);
                if (UICommon.GetUIView(InGameMenuInput.MenuIdentity) != null)
                {
                    View.HandleCloseInput(InGameMenuCloseRoute.Cancel);
                }

                Assert.That(
                    _rig.Scenes.Accepted.Count(x => x.WhenEnded.Status == UniTaskStatus.Pending), Is.LessThanOrEqualTo(1));
                Assert.That(_modal.childCount, Is.LessThanOrEqualTo(2));
                await UniTask.Yield();
            }

            Assert.That(_rig.Scenes.Accepted, Has.Count.EqualTo(3), "the menu opened again after each close");
            var last = _rig.Scenes.Accepted[2];
            await last.WhenReady;
            if (UICommon.GetUIView(InGameMenuInput.MenuIdentity) != null) View.HandleCloseInput(InGameMenuCloseRoute.Cancel);
            await last.WhenEnded;
            await AssertClosedAsync();
        });

        private ISceneInstance? Menu => ((IScenes)Director).Find(InGameMenuInput.MenuIdentity);

        private InGameMenuView View => (InGameMenuView)UICommon.GetUIView(InGameMenuInput.MenuIdentity)!;

        private async UniTask<ISceneInstance> OpenAsync()
        {
            _rig.Press();
            var menu = Menu!;
            Assert.That(await menu.WhenReady, Is.True);
            return menu;
        }

        private async UniTask AssertClosedAsync()
        {
            await InGameMenuInputTests.WaitUntilAsync(() => !_rig.Input.IsHolding);
            Assert.That(Menu, Is.Null);
            Assert.That(UICommon.GetUIView(InGameMenuInput.MenuIdentity), Is.Null);
            Assert.That(_modal.childCount, Is.Zero, "no root or blocker is left");
            Assert.That(_rig.Manager.ActiveMap, Is.EqualTo(InputControlMap.Player));
            Assert.That(_rig.Flight.InputEnabled, Is.True);
            Assert.That(_rig.Flight.CursorLocked, Is.True);
        }

        private async UniTask StartAsync()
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
