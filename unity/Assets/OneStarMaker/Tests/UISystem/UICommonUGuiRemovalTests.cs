#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.UISystem
{
    [TestFixture]
    public sealed class UICommonUGuiRemovalTests
    {
        private UICommon _ui = null!;
        private readonly List<GameObject> _objects = new();

        [SetUp]
        public void SetUp() => _ui = Create("UI").AddComponent<UICommon>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _objects)
                if (go != null) Object.DestroyImmediate(go);
            _objects.Clear();
        }

        private GameObject Create(string name)
        {
            var go = new GameObject(name);
            _objects.Add(go);
            return go;
        }

        private Modal Open(string id, GameObject? host = null, UIView.UILayer layer = UIView.UILayer.Modal)
        {
            var view = (host != null ? host : Create(id)).AddComponent<Modal>();
            view.Layer = layer;
            _ui.AddUIView(id, view, default).GetAwaiter().GetResult();
            return view;
        }

        // Transform は子を列挙する型なので、列の等値比較では子の無い別の表示を区別できない。名前の列で比べる。
        private void AssertOrder(params string[] names)
        {
            var actual = new List<string>();
            foreach (Transform child in _ui.transform) actual.Add(child.name);
            Assert.That(actual, Is.EqualTo(names));
        }

        private void AssertStack(params Modal[] views)
        {
            Assert.That(_ui.transform.childCount, Is.EqualTo(2 * views.Length));
            for (int i = 0; i < views.Length; i++)
            {
                var view = views[i];
                var blocker = _ui.transform.GetChild(2 * i);
                Assert.That(blocker.name, Is.EqualTo("Blocker_" + view.name));
                Assert.That(blocker.gameObject.activeInHierarchy, Is.True);
                Assert.That(_ui.transform.GetChild(2 * i + 1), Is.SameAs(view.transform));
                Assert.That(_ui.GetUIView(view.name), Is.SameAs(view));
            }
        }

        [TestCase("throw")]
        [TestCase("fault")]
        [TestCase("cancel")]
        [TestCase("success")]
        public void Remove_OutcomeDetachesOwnedObjects(string outcome)
        {
            var before = Open("before");
            var view = Open("target");
            var after = Open("after");
            AssertStack(before, view, after);
            var blocker = _ui.transform.GetChild(2).gameObject;
            ExitProbe.CheckOutcome(outcome, view.Exit, () => _ui.RemoveUIView("target"),
                () => AssertStack(before, view, after));

            Assert.That(_ui.GetUIView("target"), Is.Null);
            Assert.That(blocker == null, Is.True);
            Assert.That(view.transform.parent == null, Is.True);
            Assert.That(view.gameObject.activeSelf, Is.EqualTo(outcome == "success"));
            AssertStack(before, after);
        }

        [Test]
        public void Remove_FailureThenReopenTargetsNewView()
        {
            var old = Open("target");
            AssertStack(old);
            old.Exit.ThrowOnCall = true;
            old.Exit.AssertFailure(_ui.RemoveUIView("target"));
            var next = Open("target");
            AssertStack(next);
            _ui.RemoveUIView("missing").GetAwaiter().GetResult();
            AssertStack(next);
            _ui.RemoveUIView("target").GetAwaiter().GetResult();
            Assert.That(old.Exit.Calls, Is.EqualTo(1));
            Assert.That(next.Exit.Calls, Is.EqualTo(1));
            Assert.That(_ui.GetUIView("target"), Is.Null);
            AssertStack();
        }

        [TestCase("gameObject")]
        [TestCase("component")]
        [TestCase("before")]
        [TestCase("transfer")]
        public void Remove_DestroyedDuringExitPreservesFailure(string mode)
        {
            var view = Open("target");
            var host = view.gameObject;
            var exit = view.Exit;
            AssertStack(view);
            var blocker = _ui.transform.GetChild(0);
            if (mode == "before")
            {
                Object.DestroyImmediate(view);
                _ui.RemoveUIView("target").GetAwaiter().GetResult();
                Assert.That(exit.Calls, Is.Zero);
            }
            else
            {
                exit.Gate = new UniTaskCompletionSource();
                var pending = _ui.RemoveUIView("target");
                Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
                if (mode == "gameObject") Object.DestroyImmediate(host);
                else Object.DestroyImmediate(view);
                Assert.That(view == null, Is.True);
                var replacement = mode == "transfer" ? Open("target", host) : null;
                exit.Gate.TrySetException(exit.Failure);
                exit.AssertFailure(pending);
                if (replacement != null)
                {
                    Assert.That(blocker == null, Is.True);
                    Assert.That(host.activeSelf, Is.True);
                    AssertStack(replacement);
                    return;
                }
            }
            Assert.That(blocker == null, Is.True);
            AssertStack();
            if (mode != "gameObject")
            {
                Assert.That(host.activeSelf, Is.False);
                Assert.That(host.transform.parent == null, Is.True);
            }
            AssertStack(Open("target"));
        }

        [Test]
        public void Remove_DestroyedComponentKeepsDisplayBehindNewModalUntilExit()
        {
            var old = Open("target");
            var host = old.gameObject;
            var probe = old.Exit;
            probe.Gate = new UniTaskCompletionSource();
            var pending = _ui.RemoveUIView("target");
            AssertStack(old);
            var blocker = _ui.transform.GetChild(0);
            Object.DestroyImmediate(old);
            Assert.That(old == null, Is.True);

            var next = Open("next");
            Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(host.activeSelf, Is.True);
            Assert.That(_ui.transform.GetChild(0), Is.SameAs(blocker));
            Assert.That(_ui.transform.GetChild(1), Is.SameAs(host.transform));
            Assert.That(_ui.transform.GetChild(2).name, Is.EqualTo("Blocker_next"));
            Assert.That(_ui.transform.GetChild(3), Is.SameAs(next.transform));

            probe.Gate.TrySetException(probe.Failure);
            probe.AssertFailure(pending);
            Assert.That(blocker == null, Is.True);
            Assert.That(host.activeSelf, Is.False);
            Assert.That(host.transform.parent == null, Is.True);
            AssertStack(next);
        }

        [TestCase(UIView.UILayer.Modal, UIView.UILayer.Normal, "next,Blocker_old,old")]
        [TestCase(UIView.UILayer.Dialog, UIView.UILayer.Modal, "Blocker_next,next,Blocker_old,old")]
        [TestCase(UIView.UILayer.Modal, UIView.UILayer.Dialog, "Blocker_old,old,Blocker_next,next")]
        public void Remove_DestroyedComponentKeepsRegisteredLayer(UIView.UILayer oldLayer, UIView.UILayer nextLayer, string expected)
        {
            var old = Open("old", layer: oldLayer);
            var host = old.gameObject;
            var exit = old.Exit;
            exit.Gate = new UniTaskCompletionSource();
            var pending = _ui.RemoveUIView("old");
            Object.DestroyImmediate(old);
            Assert.That(old == null, Is.True);

            var next = Open("next", layer: nextLayer);
            Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
            AssertOrder(expected.Split(','));

            exit.Gate.TrySetException(exit.Failure);
            exit.AssertFailure(pending);
            Assert.That(host.activeSelf, Is.False);
            Assert.That(host.transform.parent == null, Is.True);
            if (nextLayer == UIView.UILayer.Normal) AssertOrder("next");
            else AssertOrder("Blocker_next", "next");
            Assert.That(_ui.GetUIView("next"), Is.SameAs(next));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Insert_ReentrantRemovalPreservesPendingBlocker(bool comparedIsRemoved)
        {
            ExitProbe exit = null!;
            UniTask pending = default;
            // 退場を保留したまま UIView 部品だけを失い、登録と Blocker が残っている Dialog / Modal。
            void OpenPendingB(UIView.UILayer layer)
            {
                var b = Open("B", layer: layer);
                exit = b.Exit;
                exit.Gate = new UniTaskCompletionSource();
                pending = _ui.RemoveUIView("B");
                Object.DestroyImmediate(b);
            }

            var a = Open("A", layer: comparedIsRemoved ? UIView.UILayer.Modal : UIView.UILayer.Debug);
            if (comparedIsRemoved) OpenPendingB(UIView.UILayer.Dialog);
            var reentered = 0;
            a.OnLayer = () =>
            {
                a.OnLayer = null;
                reentered++;
                if (comparedIsRemoved)
                {
                    a.Exit.ThrowOnCall = true;
                    a.Exit.AssertFailure(_ui.RemoveUIView("A"));
                }
                else
                {
                    OpenPendingB(UIView.UILayer.Modal);
                }
            };
            var c = Open("C", layer: comparedIsRemoved ? UIView.UILayer.Modal : UIView.UILayer.Normal);

            Assert.That(reentered, Is.EqualTo(1));
            Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
            if (comparedIsRemoved) AssertOrder("Blocker_C", "C", "Blocker_B", "B");
            else AssertOrder("C", "Blocker_B", "B", "A");

            exit.Gate!.TrySetException(exit.Failure);
            exit.AssertFailure(pending);
            if (comparedIsRemoved) AssertOrder("Blocker_C", "C");
            else AssertOrder("C", "A");
            Assert.That(_ui.GetUIView("C"), Is.SameAs(c));
        }

        [Test]
        public void Insert_DestroyedDuringComparisonUsesRegisteredLayer()
        {
            var old = Open("old");
            var exit = old.Exit;
            exit.Gate = new UniTaskCompletionSource();
            var pending = _ui.RemoveUIView("old");
            old.OnLayer = () =>
            {
                old.OnLayer = null;
                old.Layer = UIView.UILayer.Normal;
                Object.DestroyImmediate(old);
            };

            var next = Open("next", layer: UIView.UILayer.Normal);
            Assert.That(old == null, Is.True);
            Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
            AssertOrder("next", "Blocker_old", "old");

            exit.Gate.TrySetException(exit.Failure);
            exit.AssertFailure(pending);
            AssertOrder("next");
            Assert.That(_ui.GetUIView("next"), Is.SameAs(next));
        }

        [TestCase("throw")]
        [TestCase("fault")]
        [TestCase("cancel")]
        public void Add_FailedEntryReleasesOwnedObjects(string outcome)
        {
            var before = Open("before");
            var after = Open("after", layer: UIView.UILayer.Dialog);
            var view = Create("target").AddComponent<Modal>();
            ExitProbe.CheckOutcome(outcome, view.Enter, () => _ui.AddUIView("target", view, default),
                () => AssertStack(before, view, after));

            Assert.That(_ui.GetUIView("target"), Is.Null);
            Assert.That(view.transform.parent == null, Is.True);
            Assert.That(view.gameObject.activeSelf, Is.False);
            AssertStack(before, after);

            var next = Open("target");
            AssertStack(before, next, after);
            _ui.RemoveUIView("target").GetAwaiter().GetResult();
            Assert.That(view.Exit.Calls, Is.Zero);
            Assert.That(next.Exit.Calls, Is.EqualTo(1));
            AssertStack(before, after);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Add_LateEntryFailureKeepsReopenedView(bool removalFinishesFirst)
        {
            var view = Create("target").AddComponent<Modal>();
            var enter = view.Enter.Gate = new UniTaskCompletionSource();
            var exit = view.Exit.Gate = new UniTaskCompletionSource();
            var add = _ui.AddUIView("target", view, default);
            var remove = _ui.RemoveUIView("target");
            Assert.That(add.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(remove.Status, Is.EqualTo(UniTaskStatus.Pending));
            AssertStack(view);

            void FailEntry()
            {
                enter.TrySetException(view.Enter.Failure);
                view.Enter.AssertFailure(add);
            }

            if (removalFinishesFirst)
            {
                exit.TrySetResult();
                remove.GetAwaiter().GetResult();
                Assert.That(add.Status, Is.EqualTo(UniTaskStatus.Pending));
            }
            else
            {
                FailEntry();
                Assert.That(remove.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(view.gameObject.activeSelf, Is.False);
            }
            Assert.That(_ui.GetUIView("target"), Is.Null);
            Assert.That(view.transform.parent == null, Is.True);
            AssertStack();

            var next = Open("target");
            if (removalFinishesFirst)
            {
                FailEntry();
            }
            else
            {
                exit.TrySetException(view.Exit.Failure);
                view.Exit.AssertFailure(remove);
            }
            Assert.That(next.gameObject.activeSelf, Is.True);
            AssertStack(next);
        }

        [Test]
        public void Add_FailureBeforeEntryLeavesNoEntry()
        {
            var view = Create("target").AddComponent<Modal>();
            var failure = new InvalidOperationException("GetUILayer");
            // 登録の前の層の取得は通し、登録された後の取得だけを失敗させる。
            view.OnLayer = () =>
            {
                if (_ui.GetUIView("target") == view) throw failure;
            };
            var add = _ui.AddUIView("target", view, default);
            Assert.That(Assert.Throws<InvalidOperationException>(() => add.GetAwaiter().GetResult()), Is.SameAs(failure));

            Assert.That(view.Entries, Is.Zero);
            Assert.That(view.Exit.Calls, Is.Zero);
            Assert.That(_ui.GetUIView("target"), Is.Null);
            Assert.That(view.transform.parent == null, Is.True);
            Assert.That(view.gameObject.activeSelf, Is.False);
            AssertStack();
            AssertStack(Open("target"));
        }

        [Test]
        public void Remove_MovedViewKeepsExternalParentAndSiblingOrder()
        {
            var view = Open("target");
            Open("other");
            view.Exit.Gate = new UniTaskCompletionSource();
            var pending = _ui.RemoveUIView("target");
            var parent = Create("external").transform;
            Create("a").transform.SetParent(parent);
            Create("b").transform.SetParent(parent);
            view.transform.SetParent(parent);
            _ui.RemoveUIView("other").GetAwaiter().GetResult();
            Assert.That(view.transform.GetSiblingIndex(), Is.EqualTo(2));
            view.Exit.Gate.TrySetException(view.Exit.Failure);
            view.Exit.AssertFailure(pending);
            Assert.That(view.transform.parent, Is.SameAs(parent));
            Assert.That(view.transform.GetSiblingIndex(), Is.EqualTo(2));
            Assert.That(view.gameObject.activeSelf, Is.True);
            AssertStack();
        }

        [Test]
        public void Add_ReentrantRemovalLeavesNoOrphans()
        {
            var view = Create("target").AddComponent<Modal>();
            view.Exit.ThrowOnCall = true;
            Modal? next = null;
            view.OnLayer = () =>
            {
                if (_ui.GetUIView("target") != view) return;
                view.OnLayer = null;
                view.Exit.AssertFailure(_ui.RemoveUIView("target"));
                next = Open("target");
            };
            _ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            Assert.That(view.Exit.Calls, Is.EqualTo(1));
            Assert.That(view.Entries, Is.Zero);
            Assert.That(view.transform.parent == null, Is.True);
            Assert.That(view.gameObject.activeSelf, Is.False);
            AssertStack(next!);
        }

        [Test]
        public void Remove_SecondFinishesFirst()
        {
            var old = Open("target");
            var pending = old.Exit.Overlap(() => _ui.RemoveUIView("target"));
            AssertStack();
            var next = Open("target");
            old.Exit.FinishFirst(pending);
            AssertStack(next);
        }

        // 登録の後の入場の中で、plain な Transform が RectTransform に置き換わる画面。
        private Modal CreateReplacing(string id, out Transform registered)
        {
            var view = Create(id).AddComponent<Modal>();
            registered = view.transform;
            view.OnEnter = () => view.gameObject.AddComponent<RectTransform>();
            return view;
        }

        // 置き換えが起きない環境では、以下の試験は何も確かめない。前提として言明する。
        private static void AssertReplaced(GameObject host, Transform registered)
        {
            Assert.That(registered == null, Is.True, "登録時の Transform が破棄されていない");
            Assert.That(host.transform, Is.InstanceOf<RectTransform>());
        }

        [TestCase("throw")]
        [TestCase("fault")]
        [TestCase("cancel")]
        [TestCase("success")]
        public void Remove_ReplacedTransformDetachesDisplay(string outcome)
        {
            var before = Open("before");
            var view = CreateReplacing("target", out var registered);
            _ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            AssertReplaced(view.gameObject, registered);
            AssertStack(before, view);
            ExitProbe.CheckOutcome(outcome, view.Exit, () => _ui.RemoveUIView("target"),
                () => AssertStack(before, view));

            Assert.That(_ui.GetUIView("target"), Is.Null);
            Assert.That(view.transform.parent == null, Is.True, "表示が UICommon の子に残っている");
            Assert.That(view.gameObject.activeSelf, Is.EqualTo(outcome == "success"));
            AssertStack(before);
        }

        [Test]
        public void Remove_ReplacedTransformThenDestroyedComponentDetachesDisplay()
        {
            var view = CreateReplacing("target", out var registered);
            var host = view.gameObject;
            var exit = view.Exit;
            _ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            AssertReplaced(host, registered);
            AssertStack(view);
            exit.Gate = new UniTaskCompletionSource();
            var pending = _ui.RemoveUIView("target");
            Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Pending));
            Object.DestroyImmediate(view);
            Assert.That(view == null, Is.True);
            exit.Gate.TrySetException(exit.Failure);
            exit.AssertFailure(pending);

            Assert.That(host.transform.parent == null, Is.True, "表示が UICommon の子に残っている");
            Assert.That(host.activeSelf, Is.False);
            AssertStack();
            AssertStack(Open("target"));
        }

        [TestCase("throw")]
        [TestCase("fault")]
        [TestCase("cancel")]
        public void Add_FailedEntryWithReplacedTransformDetachesDisplay(string outcome)
        {
            var before = Open("before");
            var view = CreateReplacing("target", out var registered);
            ExitProbe.CheckOutcome(outcome, view.Enter, () => _ui.AddUIView("target", view, default),
                () => AssertStack(before, view));
            AssertReplaced(view.gameObject, registered);

            Assert.That(_ui.GetUIView("target"), Is.Null);
            Assert.That(view.transform.parent == null, Is.True, "表示が UICommon の子に残っている");
            Assert.That(view.gameObject.activeSelf, Is.False);
            AssertStack(before);
            AssertStack(before, Open("target"));
        }

        [Test]
        public void Add_AfterReplacedTransformKeepsOrder()
        {
            var view = CreateReplacing("target", out var registered);
            _ui.AddUIView("target", view, default).GetAwaiter().GetResult();
            AssertReplaced(view.gameObject, registered);
            var after = Open("after");
            AssertStack(view, after);
            _ui.RemoveUIView("target").GetAwaiter().GetResult();
            Assert.That(view.gameObject.activeSelf, Is.True);
            AssertStack(after);
        }

        private sealed class Modal : UIView
        {
            public readonly ExitProbe Enter = new("ViewIn");
            public readonly ExitProbe Exit = new();
            public UILayer Layer = UILayer.Modal;
            public Action? OnLayer;
            public Action? OnEnter;
            public int Entries;

            public override UILayer GetUILayer()
            {
                OnLayer?.Invoke();
                return Layer;
            }

            public override UniTask ViewIn(CancellationToken ct)
            {
                Entries++;
                OnEnter?.Invoke();
                return Enter.Invoke();
            }

            public override UniTask ViewOut() => Exit.Invoke();
        }
    }

    // 同じ終了条件を両方式と、uGUI の入場に与える。取消 token を検査するため Task 変換は挟まない。
    internal sealed class ExitProbe
    {
        public readonly InvalidOperationException Failure;
        public UniTaskCompletionSource? Gate;
        public bool ThrowOnCall;
        public int Calls;

        public ExitProbe(string stage = "ViewOut") => Failure = new InvalidOperationException(stage);

        public UniTask Invoke()
        {
            Calls++;
            if (ThrowOnCall) throw Failure;
            return Gate?.Task ?? UniTask.CompletedTask;
        }

        public void AssertFailure(UniTask result) =>
            Assert.That(Assert.Throws<InvalidOperationException>(() => result.GetAwaiter().GetResult()), Is.SameAs(Failure));

        public static void CheckOutcome(string outcome, ExitProbe probe, Func<UniTask> remove, Action whilePending)
        {
            probe.ThrowOnCall = outcome == "throw";
            var gate = probe.Gate = new UniTaskCompletionSource();
            var result = remove();
            Assert.That(probe.Calls, Is.EqualTo(1));
            if (!probe.ThrowOnCall)
            {
                Assert.That(result.Status, Is.EqualTo(UniTaskStatus.Pending));
                whilePending();
            }
            switch (outcome)
            {
                case "success":
                    gate.TrySetResult();
                    result.GetAwaiter().GetResult();
                    break;
                case "cancel":
                    using (var source = new CancellationTokenSource())
                    {
                        source.Cancel();
                        gate.TrySetCanceled(source.Token);
                        var error = Assert.Catch<OperationCanceledException>(() => result.GetAwaiter().GetResult());
                        Assert.That(error.CancellationToken, Is.EqualTo(source.Token));
                    }
                    break;
                default:
                    if (!probe.ThrowOnCall) gate.TrySetException(probe.Failure);
                    probe.AssertFailure(result);
                    break;
            }
        }

        public UniTask Overlap(Func<UniTask> remove)
        {
            var firstGate = Gate = new UniTaskCompletionSource();
            var first = remove();
            var secondGate = Gate = new UniTaskCompletionSource();
            var second = remove();
            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(Calls, Is.EqualTo(2));
            secondGate.TrySetResult();
            second.GetAwaiter().GetResult();
            Gate = firstGate;
            return first;
        }

        public void FinishFirst(UniTask pending)
        {
            Gate!.TrySetException(Failure);
            AssertFailure(pending);
        }
    }
}
