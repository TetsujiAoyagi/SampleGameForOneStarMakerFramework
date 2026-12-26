#nullable enable

using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.UISystem.TestDoubles;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStarMaker.Tests.UISystem
{
    /// <summary>
    /// UICommon の UI Toolkit 経路（レイヤーコンテナ / Blocker / Insert）を検証する。
    /// </summary>
    [TestFixture]
    public class UICommonUIToolkitTests
    {
        private GameObject _uiCommonGo = null!;
        private GameObject? _documentGo;
        private GameObject? _viewGo;
        private PanelSettings? _panelSettings;

        [SetUp]
        public void SetUp()
        {
            _uiCommonGo = new GameObject("UICommon_Test");
            _uiCommonGo.AddComponent<UICommon>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_viewGo != null)
            {
                Object.DestroyImmediate(_viewGo);
            }
            if (_documentGo != null)
            {
                Object.DestroyImmediate(_documentGo);
            }
            if (_panelSettings != null)
            {
                Object.DestroyImmediate(_panelSettings);
            }
            if (_uiCommonGo != null)
            {
                Object.DestroyImmediate(_uiCommonGo);
            }
        }

        [Test]
        public void BuildLayerContainers_CreatesSixLayersInOrderWithIgnorePicking()
        {
            var uiCommon = _uiCommonGo.GetComponent<UICommon>();
            var root = new VisualElement();

            uiCommon.BuildLayerContainers(root);

            Assert.That(root.childCount, Is.EqualTo(6));
            Assert.That(root[0].name, Is.EqualTo("Layer-Background"));
            Assert.That(root[1].name, Is.EqualTo("Layer-Normal"));
            Assert.That(root[2].name, Is.EqualTo("Layer-Modal"));
            Assert.That(root[3].name, Is.EqualTo("Layer-Dialog"));
            Assert.That(root[4].name, Is.EqualTo("Layer-Loading"));
            Assert.That(root[5].name, Is.EqualTo("Layer-Debug"));

            for (var i = 0; i < root.childCount; i++)
            {
                var container = root[i];
                Assert.That(container.pickingMode, Is.EqualTo(PickingMode.Ignore));
                Assert.That(container.style.position.value, Is.EqualTo(Position.Absolute));
            }
        }

        [Test]
        public void CreateToolkitBlocker_SetsNamePickingModeAndFullscreenStyle()
        {
            var uiCommon = _uiCommonGo.GetComponent<UICommon>();

            var blocker = uiCommon.CreateToolkitBlocker("owner-1");

            Assert.That(blocker.name, Is.EqualTo("Blocker_owner-1"));
            Assert.That(blocker.pickingMode, Is.EqualTo(PickingMode.Position));
            Assert.That(blocker.focusable, Is.False);
            Assert.That(blocker.tabIndex, Is.EqualTo(-1));
            Assert.That(blocker.style.position.value, Is.EqualTo(Position.Absolute));
            Assert.That(blocker.style.backgroundColor.value, Is.EqualTo(Color.clear));

            var parent = new VisualElement();
            var button = new Button { name = "ok", focusable = true, tabIndex = 1 };
            parent.Add(blocker);
            parent.Add(button);
            Assert.That(UIToolkitInitialFocus.ListTabStops(parent), Is.EqualTo(new VisualElement[] { button }));
        }

        [Test]
        public void InsertUIToolkitViewCore_AddsBlockerBeforeRootForDialogLayer()
        {
            var uiCommon = _uiCommonGo.GetComponent<UICommon>();
            var documentRoot = new VisualElement();
            uiCommon.BuildLayerContainers(documentRoot);

            var viewGo = new GameObject("ToolkitView_Test");
            var view = viewGo.AddComponent<TestToolkitView>();
            var viewRoot = new VisualElement { name = "ViewRoot" };
            view.SetTestRoot(viewRoot);
            view.SetLayer(UIView.UILayer.Dialog);

            var entry = new UICommon.UIViewEntry("dialog-owner", view);
            uiCommon.InsertUIToolkitViewCore(view, "dialog-owner", entry);

            var dialogContainer = documentRoot[3];
            Assert.That(entry.VisualBlocker, Is.Not.Null);
            Assert.That(dialogContainer.Contains(entry.VisualBlocker), Is.True);
            Assert.That(dialogContainer.Contains(viewRoot), Is.True);
            Assert.That(
                dialogContainer.IndexOf(entry.VisualBlocker),
                Is.LessThan(dialogContainer.IndexOf(viewRoot)));

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void InsertUIToolkitViewCore_DoesNotCreateBlockerForDebugLayer()
        {
            var uiCommon = _uiCommonGo.GetComponent<UICommon>();
            var documentRoot = new VisualElement();
            uiCommon.BuildLayerContainers(documentRoot);

            var viewGo = new GameObject("ToolkitView_Debug");
            var view = viewGo.AddComponent<TestToolkitView>();
            view.SetTestRoot(new VisualElement { name = "DebugRoot" });
            view.SetLayer(UIView.UILayer.Debug);

            var entry = new UICommon.UIViewEntry("debug-owner", view);
            uiCommon.InsertUIToolkitViewCore(view, "debug-owner", entry);

            Assert.That(entry.VisualBlocker, Is.Null);

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void BuildLayerContainers_LaterLayerIsRenderedAboveEarlierLayer()
        {
            var uiCommon = _uiCommonGo.GetComponent<UICommon>();
            var root = new VisualElement();
            uiCommon.BuildLayerContainers(root);

            var normalContainer = root[1];
            var modalContainer = root[2];

            normalContainer.Add(new VisualElement { name = "NormalView" });
            modalContainer.Add(new VisualElement { name = "ModalView" });

            Assert.That(root.IndexOf(normalContainer), Is.LessThan(root.IndexOf(modalContainer)));
        }

        [Test]
        public async Task AddUIView_FocusesOnlyAfterViewInCompletes()
        {
            var (uiCommon, view, button, documentRoot) = CreatePanelFocusView();
            var completion = new UniTaskCompletionSource();
            view.ViewInCompletionForTest = completion;

            var add = uiCommon.AddUIView("dialog-owner", view, CancellationToken.None).AsTask();

            Assert.That(add.IsCompleted, Is.False);
            Assert.That(documentRoot.panel!.focusController.focusedElement, Is.Not.SameAs(button));

            completion.TrySetResult();
            await add;

            Assert.That(documentRoot.panel!.focusController.focusedElement, Is.SameAs(button));
        }

        [Test]
        public void AddUIView_DoesNotFocusWhenViewInFails()
        {
            var (uiCommon, view, button, documentRoot) = CreatePanelFocusView();
            var completion = new UniTaskCompletionSource();
            view.ViewInCompletionForTest = completion;
            var add = uiCommon.AddUIView("dialog-owner", view, CancellationToken.None).AsTask();

            completion.TrySetException(new System.InvalidOperationException("ViewIn failed"));

            Assert.ThrowsAsync<System.InvalidOperationException>(async () => await add);
            Assert.That(documentRoot.panel!.focusController.focusedElement, Is.Not.SameAs(button));
            Assert.That(uiCommon.GetUIView("dialog-owner"), Is.Null);
        }

        [Test]
        public void AddUIView_DoesNotFocusWhenViewInIsCancelled()
        {
            var (uiCommon, view, button, documentRoot) = CreatePanelFocusView();
            var completion = new UniTaskCompletionSource();
            view.ViewInCompletionForTest = completion;
            using var cancellation = new CancellationTokenSource();
            var add = uiCommon.AddUIView("dialog-owner", view, cancellation.Token).AsTask();

            cancellation.Cancel();

            Assert.CatchAsync<System.OperationCanceledException>(async () => await add);
            Assert.That(documentRoot.panel!.focusController.focusedElement, Is.Not.SameAs(button));
            Assert.That(uiCommon.GetUIView("dialog-owner"), Is.Null);
        }

        private (UICommon uiCommon, GatedFocusToolkitView view, Button button, VisualElement documentRoot) CreatePanelFocusView()
        {
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _documentGo = new GameObject("FocusDocument");
            var document = _documentGo.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            var documentRoot = document.rootVisualElement;
            Assert.That(documentRoot.panel, Is.Not.Null);

            var uiCommon = _uiCommonGo.GetComponent<UICommon>();
            var renderer = _uiCommonGo.AddComponent<PanelRenderer>();
            typeof(UICommon)
                .GetField("_panelRenderer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(uiCommon, renderer);
            uiCommon.BuildLayerContainers(documentRoot);

            _viewGo = new GameObject("FocusView");
            var view = _viewGo.AddComponent<GatedFocusToolkitView>();
            var viewRoot = new VisualElement();
            var button = new Button { name = "ok-button", focusable = true, tabIndex = 1 };
            viewRoot.Add(button);
            view.SetTestRoot(viewRoot);
            view.SetLayer(UIView.UILayer.Dialog);
            view.InitialFocusNameForTest = "ok-button";
            return (uiCommon, view, button, documentRoot);
        }

        private GatedFocusToolkitView Open(UICommon ui, string id = "target")
        {
            var view = _viewGo!.AddComponent<GatedFocusToolkitView>();
            view.SetTestRoot(new VisualElement());
            view.SetLayer(UIView.UILayer.Dialog);
            ui.AddUIView(id, view, default).GetAwaiter().GetResult();
            return view;
        }

        private static void AssertDialog(UICommon ui, VisualElement layer, GatedFocusToolkitView view, int index = 0, string id = "target")
        {
            Assert.That(ui.GetUIView(id), Is.SameAs(view));
            Assert.That(layer[index].name, Is.EqualTo("Blocker_" + id));
            Assert.That(layer[index].pickingMode, Is.EqualTo(PickingMode.Position));
            Assert.That(layer[index + 1], Is.SameAs(view.Root));
        }

        [TestCase("throw")]
        [TestCase("fault")]
        [TestCase("cancel")]
        [TestCase("success")]
        public void Remove_OutcomeDetachesOwnedObjects(string outcome)
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            var before = Open(ui, "before");
            ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            var after = Open(ui, "after");
            var blocker = layer[2];
            void AssertStack()
            {
                Assert.That(layer.childCount, Is.EqualTo(6));
                AssertDialog(ui, layer, before, 0, "before");
                AssertDialog(ui, layer, view, 2);
                AssertDialog(ui, layer, after, 4, "after");
            }
            AssertStack();
            ExitProbe.CheckOutcome(outcome, view.Exit, () => ui.RemoveUIView("target"), AssertStack);
            Assert.That(ui.GetUIView("target"), Is.Null);
            Assert.That(blocker.parent, Is.Null);
            Assert.That(view.Root.parent, Is.Null);
            Assert.That(layer.childCount, Is.EqualTo(4));
            AssertDialog(ui, layer, before, 0, "before");
            AssertDialog(ui, layer, after, 2, "after");
        }

        [Test]
        public void Remove_FailureThenReopenTargetsNewView()
        {
            var (ui, old, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            ui.AddUIView("target", old, default).GetAwaiter().GetResult();
            AssertDialog(ui, layer, old);
            old.Exit.ThrowOnCall = true;
            old.Exit.AssertFailure(ui.RemoveUIView("target"));
            var next = Open(ui);
            AssertDialog(ui, layer, next);
            Assert.That(layer.childCount, Is.EqualTo(2));
            ui.RemoveUIView("missing").GetAwaiter().GetResult();
            AssertDialog(ui, layer, next);
            ui.RemoveUIView("target").GetAwaiter().GetResult();
            Assert.That(old.Exit.Calls, Is.EqualTo(1));
            Assert.That(next.Exit.Calls, Is.EqualTo(1));
            Assert.That(ui.GetUIView("target"), Is.Null);
            Assert.That(layer.childCount, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Remove_OverlapsFailedAdd(bool addFailsFirst)
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            var addError = new System.InvalidOperationException("ViewIn");
            var enter = view.ViewInCompletionForTest = new UniTaskCompletionSource();
            var exit = view.Exit.Gate = new UniTaskCompletionSource();
            var add = ui.AddUIView("target", view, default);
            var remove = ui.RemoveUIView("target");
            Assert.That(add.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(remove.Status, Is.EqualTo(UniTaskStatus.Pending));
            AssertDialog(ui, layer, view);
            var blocker = layer[0];

            void FailAdd()
            {
                enter.TrySetException(addError);
                Assert.That(Assert.Throws<System.InvalidOperationException>(() => add.GetAwaiter().GetResult()), Is.SameAs(addError));
            }
            void FailExit()
            {
                exit.TrySetException(view.Exit.Failure);
                view.Exit.AssertFailure(remove);
            }

            if (addFailsFirst) FailAdd();
            else FailExit();
            Assert.That((addFailsFirst ? remove : add).Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(ui.GetUIView("target"), Is.Null);
            Assert.That(layer.childCount, Is.Zero);
            Assert.That(view.Root.parent, Is.Null);
            Assert.That(blocker.parent, Is.Null);
            var next = Open(ui);
            if (addFailsFirst) FailExit();
            else FailAdd();
            AssertDialog(ui, layer, next);
            Assert.That(layer.childCount, Is.EqualTo(2));
        }

        [Test]
        public void Remove_DestroyedDuringExitPreservesFailure()
            => CheckDestroyedDuringExit(reload: false);

        [Test]
        public void Reattach_DestroyedDialogKeepsBlockerUntilExit()
            => CheckDestroyedDuringExit(reload: true);

        private void CheckDestroyedDuringExit(bool reload)
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            var root = view.Root;
            var probe = view.Exit;
            probe.Gate = new UniTaskCompletionSource();
            var pending = ui.RemoveUIView("target");
            Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
            AssertDialog(ui, layer, view);

            bool destroyed = false;
            view.ViewDestroyed = () => destroyed = true;
            DestroyView(view);
            Assert.That(destroyed && view == null, Is.True);
            Assert.That(root.parent, Is.Null);
            var blocker = layer[0];
            if (reload)
            {
                var newLayer = ReloadDialogLayer(ui);
                Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(blocker.parent, Is.SameAs(newLayer));
                Assert.That(blocker.pickingMode, Is.EqualTo(PickingMode.Position));
                Assert.That(newLayer.childCount, Is.EqualTo(1));
                Assert.That(root.parent, Is.Null);
                Assert.That(layer.childCount, Is.Zero);
                layer = newLayer;
            }
            probe.Gate.TrySetException(probe.Failure);
            probe.AssertFailure(pending);
            Assert.That(blocker.parent, Is.Null);
            Assert.That(layer.childCount, Is.Zero);
            AssertDialog(ui, layer, Open(ui));
        }

        private static void DestroyView(UIToolkitView view)
        {
            // EditMode ではライフサイクル試験と同じ方法で基底の OnDestroy を通す。
            typeof(UIToolkitView).GetMethod("OnDestroy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(view, null);
            Object.DestroyImmediate(view);
        }

        [Test]
        public void Reattach_DestroyedDuringLayerQueryKeepsBlockerLayer()
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            var root = view.Root;
            var blocker = panel.Q("Layer-Dialog")[0];
            var probe = view.Exit;
            probe.Gate = new UniTaskCompletionSource();
            var pending = ui.RemoveUIView("target");
            view.OnLayer = () =>
            {
                view.OnLayer = null;
                view.SetLayer(UIView.UILayer.Background);
                DestroyView(view);
            };

            var layer = ReloadDialogLayer(ui);
            Assert.That(view == null, Is.True);
            Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(blocker.parent, Is.SameAs(layer));
            Assert.That(layer.childCount, Is.EqualTo(1));
            Assert.That(root.parent, Is.Null);

            probe.Gate.TrySetException(probe.Failure);
            probe.AssertFailure(pending);
            Assert.That(ui.GetUIView("target"), Is.Null);
            Assert.That(blocker.parent, Is.Null);
            Assert.That(layer.childCount, Is.Zero);
        }

        [Test]
        public void Add_ReentrantRemovalLeavesNoOrphans()
        {
            var (ui, _, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            var view = _viewGo!.AddComponent<GatedFocusToolkitView>();
            var tree = ScriptableObject.CreateInstance<VisualTreeAsset>();
            try
            {
                view.AssignVisualTreeAssetForEditor(tree);
                view.SetLayer(UIView.UILayer.Dialog);
                view.Exit.ThrowOnCall = true;
                GatedFocusToolkitView? next = null;
                view.OnCreated = () =>
                {
                    Assert.That(ui.GetUIView("target"), Is.SameAs(view));
                    view.Exit.AssertFailure(ui.RemoveUIView("target"));
                    next = Open(ui);
                };
                ui.AddUIView("target", view, default).GetAwaiter().GetResult();
                Assert.That(view.Exit.Calls, Is.EqualTo(1));
                Assert.That(view.Root.parent, Is.Null);
                Assert.That(layer.childCount, Is.EqualTo(2));
                Assert.That(view.Entries, Is.Zero);
                Assert.That(view.FocusRequests, Is.Zero);
                AssertDialog(ui, layer, next!);
            }
            finally
            {
                Object.DestroyImmediate(tree);
            }
        }

        [Test]
        public void Add_FailureBeforeEntryLeavesNoEntry()
        {
            var (ui, _, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            var view = _viewGo!.AddComponent<GatedFocusToolkitView>();
            var tree = ScriptableObject.CreateInstance<VisualTreeAsset>();
            try
            {
                view.AssignVisualTreeAssetForEditor(tree);
                view.SetLayer(UIView.UILayer.Dialog);
                var failure = new System.InvalidOperationException("OnRootCreated");
                view.OnCreated = () =>
                {
                    Assert.That(ui.GetUIView("target"), Is.SameAs(view));
                    throw failure;
                };
                var add = ui.AddUIView("target", view, default);
                Assert.That(Assert.Throws<System.InvalidOperationException>(() => add.GetAwaiter().GetResult()), Is.SameAs(failure));

                Assert.That(view.Entries, Is.Zero);
                Assert.That(view.Exit.Calls, Is.Zero);
                Assert.That(ui.GetUIView("target"), Is.Null);
                Assert.That(view.Root.parent, Is.Null);
                Assert.That(layer.childCount, Is.Zero);
                var next = Open(ui);
                AssertDialog(ui, layer, next);
                Assert.That(layer.childCount, Is.EqualTo(2));
            }
            finally
            {
                Object.DestroyImmediate(tree);
            }
        }

        [Test]
        public void Remove_ReopenedDuringDetachKeepsRoot()
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            AssertDialog(ui, layer, view);
            var blocker = layer[0];
            var reopened = 0;
            blocker.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                reopened++;
                ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            });
            ui.RemoveUIView("target").GetAwaiter().GetResult();

            Assert.That(reopened, Is.EqualTo(1));
            Assert.That(blocker.parent, Is.Null);
            AssertReopened(ui, layer, view);
        }

        [Test]
        public void Add_ReopenedDuringAttachKeepsRoot()
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            var reopened = false;
            view.Root.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                // 開き直しでも同じ Root が付くので、最初の通知だけで再入する。
                if (reopened) return;
                reopened = true;
                ui.RemoveUIView("target").GetAwaiter().GetResult();
                ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            });
            ui.AddUIView("target", view, default).GetAwaiter().GetResult();

            Assert.That(reopened, Is.True);
            // 通知が接続の途中に届けば、入場まで進むのは開き直した登録だけになる。
            Assert.That(view.Entries, Is.EqualTo(1));
            AssertReopened(ui, layer, view);
        }

        private static void AssertReopened(UICommon ui, VisualElement layer, GatedFocusToolkitView view)
        {
            Assert.That(layer.childCount, Is.EqualTo(2));
            AssertDialog(ui, layer, view);
            // 親が正しくても、通知の後の処理が panel の接続だけを失わせることがある。
            Assert.That(layer.panel, Is.Not.Null);
            Assert.That(view.Root.panel, Is.SameAs(layer.panel));
            Assert.That(layer[0].panel, Is.SameAs(layer.panel));

            ui.RemoveUIView("target").GetAwaiter().GetResult();
            Assert.That(ui.GetUIView("target"), Is.Null);
            Assert.That(view.Root.parent, Is.Null);
            Assert.That(layer.childCount, Is.Zero);
        }

        [Test]
        public void Reattach_RemovalKeepsFollowingEntries()
            => CheckReattach(reopen: false);

        [Test]
        public void Reattach_ReopenedDialogStaysAboveFollowingEntries()
            => CheckReattach(reopen: true);

        private void CheckReattach(bool reopen)
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            var oldLayer = panel.Q("Layer-Dialog");
            var blocker = oldLayer[0];
            var first = Open(ui, "first");
            var second = Open(ui, "second");
            GatedFocusToolkitView? next = null;
            view.Exit.ThrowOnCall = true;
            view.OnLayer = () =>
            {
                view.OnLayer = null;
                view.Exit.AssertFailure(ui.RemoveUIView("target"));
                Assert.That(ui.GetUIView("target"), Is.Null);
                if (reopen) next = Open(ui);
            };
            var layer = ReloadDialogLayer(ui);

            Assert.That(view.Exit.Calls, Is.EqualTo(1));
            Assert.That(blocker.parent, Is.Null);
            Assert.That(view.Root.parent, Is.Null);
            Assert.That(oldLayer.childCount, Is.Zero);
            Assert.That(layer.childCount, Is.EqualTo(reopen ? 6 : 4));
            AssertDialog(ui, layer, first, 0, "first");
            AssertDialog(ui, layer, second, 2, "second");
            if (reopen) AssertDialog(ui, layer, next!, 4);
            else Assert.That(ui.GetUIView("target"), Is.Null);
        }

        private VisualElement ReloadDialogLayer(UICommon ui)
        {
            var replacement = new VisualElement();
            typeof(UICommon).GetMethod("OnPanelReload", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(ui, new object[] { _uiCommonGo.GetComponent<PanelRenderer>(), replacement, 1 });
            return replacement.Q("Layer-Dialog");
        }

        [Test]
        public void Remove_SecondFinishesFirst()
        {
            var (ui, view, _, panel) = CreatePanelFocusView();
            var layer = panel.Q("Layer-Dialog");
            ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            var first = view.Exit.Overlap(() => ui.RemoveUIView("target"));
            Assert.That(layer.childCount, Is.Zero);
            var next = Open(ui);
            view.Exit.FinishFirst(first);
            AssertDialog(ui, layer, next);
            Assert.That(layer.childCount, Is.EqualTo(2));
        }

        // UniTask remains in the Editor test assembly; shared TestSupport stays dependency-free.
        private sealed class GatedFocusToolkitView : TestToolkitView
        {
            public UniTaskCompletionSource? ViewInCompletionForTest { get; set; }
            public readonly ExitProbe Exit = new();
            public System.Action? OnCreated;
            public System.Action? OnLayer;
            public int Entries;
            public int FocusRequests;

            protected override void OnRootCreated(VisualElement root) => OnCreated?.Invoke();

            public override UILayer GetUILayer()
            {
                OnLayer?.Invoke();
                return base.GetUILayer();
            }

            protected override string? InitialFocusElementName
            {
                get
                {
                    FocusRequests++;
                    return base.InitialFocusElementName;
                }
            }

            public override UniTask ViewOut() => Exit.Invoke();

            public override async UniTask ViewIn(CancellationToken ct)
            {
                Entries++;
                if (ViewInCompletionForTest != null)
                {
                    await ViewInCompletionForTest.Task.AttachExternalCancellation(ct);
                }
            }
        }
    }
}
