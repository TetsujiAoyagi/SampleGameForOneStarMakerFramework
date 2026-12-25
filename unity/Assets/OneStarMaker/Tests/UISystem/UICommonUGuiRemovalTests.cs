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

        private Modal Open(string id, GameObject? host = null)
        {
            var view = (host != null ? host : Create(id)).AddComponent<Modal>();
            _ui.AddUIView(id, view, default).GetAwaiter().GetResult();
            return view;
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

        private sealed class Modal : UIView
        {
            public readonly ExitProbe Exit = new();
            public Action? OnLayer;
            public int Entries;

            public override UILayer GetUILayer()
            {
                OnLayer?.Invoke();
                return UILayer.Modal;
            }

            public override UniTask ViewIn(CancellationToken ct)
            {
                Entries++;
                return UniTask.CompletedTask;
            }

            public override UniTask ViewOut() => Exit.Invoke();
        }
    }

    // 同じ終了条件を両方式に与える。取消 token を検査するため Task 変換は挟まない。
    internal sealed class ExitProbe
    {
        public readonly InvalidOperationException Failure = new("ViewOut");
        public UniTaskCompletionSource? Gate;
        public bool ThrowOnCall;
        public int Calls;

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
