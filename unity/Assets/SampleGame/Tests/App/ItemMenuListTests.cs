#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem.Behaviors;
using R3;
using SampleGame.InGame.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>アイテムの画面の一覧を、実物の UXML で固定する。選択と行の対応、増減の後の後始末、出入りの途中の操作。</summary>
    [TestFixture]
    public sealed class ItemMenuListTests : InGameMenuTestBase
    {
        private const int Rounds = 20;

        [UnityTest]
        public IEnumerator Open_FocusesBack_AndUpDownMovesTheSelectionWithoutLeavingTheList()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            AssertListMatches(view);
            Assert.That(Focused, Is.SameAs(Element(InGameMenuChildView.BackName)), "the initial focus stays on back");
            Assert.That(
                Element(ItemMenuView.ListName).Query<VisualElement>().Where(element => element.canGrabFocus && element.tabIndex >= 0).ToList(),
                Is.EqualTo(new[] { Element(ItemMenuView.ListName) }),
                "only the list itself takes focus");

            var list = Element(ItemMenuView.ListName);
            list.Focus();
            var ids = view.Items.Items.Select(item => item.Id).ToArray();
            Move(NavigationMoveEvent.Direction.Up);
            Assert.That(Selected(view), Is.EqualTo(ids[0]));
            foreach (var id in ids.Skip(1).Append(ids[^1]))
            {
                Move(NavigationMoveEvent.Direction.Down);
                Assert.That(Selected(view), Is.EqualTo(id));
                Assert.That(Focused, Is.SameAs(list));
            }

            AssertListMatches(view);
        });

        [UnityTest]
        public IEnumerator AddRemoveRebuild_KeepRowsSelectionAndFocusTogether()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            var list = Element(ItemMenuView.ListName);
            list.Focus();
            foreach (var edit in new Action[]
                     {
                         view.Items.AddAfterSelected, view.Items.RemoveSelected, view.Items.Rebuild,
                         () => view.Items.Select(50), view.Items.AddAfterSelected, view.Items.RemoveSelected,
                         view.Items.RemoveSelected, view.Items.Rebuild,
                     })
            {
                edit();
                AssertListMatches(view);
                Assert.That(Focused, Is.SameAs(list));
            }

            while (view.Items.Items.Count > 0) view.Items.RemoveSelected();
            AssertListMatches(view);
            view.Items.AddAfterSelected();
            AssertListMatches(view);
        });

        /// <summary>行の購読は行と一緒に消える。増減と作り直しと開閉を繰り返しても、生きている購読の数が元へ戻る。</summary>
        [UnityTest]
        public IEnumerator RepeatedEditsAndReopening_LeaveNoSubscription()
            => UniTask.ToCoroutine(async () =>
        {
            var tracking = ObservableTracker.EnableTracking;
            ObservableTracker.EnableTracking = true;
            try
            {
                await StartAsync();
                await OpenAsync();
                await OpenItemFromRootAsync();
                await BackAsync();
                var closed = Subscriptions();

                var view = await OpenItemFromRootAsync();
                var open = Subscriptions();
                Assert.That(open - closed, Is.GreaterThanOrEqualTo(view.Rows.Count), "each row subscribes");
                for (var i = 0; i < Rounds; i++)
                {
                    view.Items.AddAfterSelected();
                    Assert.That(Subscriptions(), Is.EqualTo(open + 1));
                    view.Items.RemoveSelected();
                    Assert.That(Subscriptions(), Is.EqualTo(open));
                    view.Items.Rebuild();
                    Assert.That(Subscriptions(), Is.EqualTo(open));
                    AssertListMatches(view);
                }

                await BackAsync();
                Assert.That(Subscriptions(), Is.EqualTo(closed));
                for (var i = 0; i < 3; i++)
                {
                    await OpenItemFromRootAsync();
                    await BackAsync();
                    Assert.That(Subscriptions(), Is.EqualTo(closed));
                }
            }
            finally
            {
                ObservableTracker.EnableTracking = tracking;
            }
        });

        /// <summary>画面の出入りの途中に一覧を変え、画面を閉じる。</summary>
        [UnityTest]
        public IEnumerator EditingWhileEnteringOrLeaving_EndsCleanly([Values] bool leaving)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            await OpenAsync();
            Submit(InGameMenuView.ItemName);
            await InGameMenuInputTests.WaitUntilAsync(() => UICommon.GetUIView(ItemIdentity) != null);
            var item = ((IScenes)Director).Find(ItemIdentity)!;
            var view = (ItemMenuView)UICommon.GetUIView(ItemIdentity)!;
            if (leaving)
            {
                await WaitForFocusAsync(InGameMenuChildView.BackName);
                Submit(InGameMenuChildView.BackName);
            }

            Assert.That(item.HasReachedReady, Is.EqualTo(leaving));
            view.Items.RemoveSelected();
            view.Items.AddAfterSelected();
            view.Items.Rebuild();
            AssertListMatches(view);
            if (!leaving) Submit(InGameMenuChildView.BackName);
            await item.WhenEnded;
            await WaitForFocusAsync(InGameMenuView.ItemName);

            Assert.That(view.Rows.Count, Is.Zero);
            Assert.That(_modal.childCount, Is.EqualTo(2));
        });

        [UnityTest]
        public IEnumerator SessionLeavingWhileTheListIsOpen_EndsEverything()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            view.Items.Rebuild();

            await ((IScenes)Director).Remove(_rig.Session);

            Assert.That(view.Rows.Count, Is.Zero);
            Assert.That(_modal.childCount, Is.Zero);
        });

        /// <summary>左右は選択を変えず、画面の中の移動になる。行を押すと、押した行が選ばれ、focus は一覧が持つ。</summary>
        [UnityTest]
        public IEnumerator SidewaysLeavesTheList_AndPressingARowSelectsItAndFocusesTheList()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            var list = Element(ItemMenuView.ListName);
            list.Focus();
            Move(NavigationMoveEvent.Direction.Right);
            await WaitForFocusAsync(InGameMenuChildView.BackName);
            Assert.That(Selected(view), Is.EqualTo(1));

            var button = view.Rows[3].Element.Q<Button>(ItemRow.ButtonName);
            using (var press = PointerDownEvent.GetPooled(PointerAt(EventType.MouseDown, button)))
            {
                press.target = button;
                button.SendEvent(press);
            }

            Assert.That(Focused, Is.SameAs(list));
            using (var release = PointerUpEvent.GetPooled(PointerAt(EventType.MouseUp, button)))
            {
                release.target = button;
                button.SendEvent(release);
            }

            Assert.That(Selected(view), Is.EqualTo(3));
            Assert.That(Focused, Is.SameAs(list));
            AssertListMatches(view);
        });

        /// <summary>終了が始まってから View が消えるまで、毎回の更新で一覧を変え続ける。</summary>
        [UnityTest]
        public IEnumerator EditingWhileTheSessionLeaves_EndsEverything()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            var runners = Runners(view);
            var removal = RemoveSessionAsync().Preserve();
            var edits = 0;
            while (!removal.Status.IsCompleted())
            {
                view.Items.RemoveSelected();
                view.Items.AddAfterSelected();
                view.Items.Rebuild();
                view.Items.Decide();
                runners.UnionWith(Runners(view));
                edits++;
                await UniTask.Yield();
            }

            await removal;
            Assert.That(edits, Is.GreaterThan(0));
            Assert.That(view.Rows, Is.Empty);
            Assert.That(_modal.childCount, Is.Zero);
            AssertDisposed(runners);
        });

        /// <summary>開いた時と、番号が残る作り直しでは、行は演出なしで終わりの見た目になる。選択が動けば演出で同じ見た目に着く。</summary>
        [UnityTest]
        public IEnumerator SelectionEffect_SettlesOnTheSelectedRow_AndSkipsTheFirstState()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            AssertSettled(view);
            view.Items.Select(20);
            Assert.That(Animating(view), Is.EquivalentTo(new[] { 1, 20 }), "only the two changed rows move");
            await WaitUntilAsync(() => Animating(view).Length == 0);
            AssertSettled(view);

            view.Items.Rebuild();
            Assert.That(Animating(view), Is.Empty);
            AssertSettled(view);

            for (var i = 0; i < 10; i++)
            {
                view.Items.MoveSelection(i % 2 == 0 ? 1 : -1);
                await UniTask.Yield();
            }

            await WaitUntilAsync(() => Animating(view).Length == 0);
            AssertSettled(view);
        });

        /// <summary>決定は選択中の行だけが光り、選択の演出と並んで動く。連打しても文字の色は元へ戻る。</summary>
        [UnityTest]
        public IEnumerator Decide_FlashesTheSelectedRowAlongsideTheSelection_AndRestoresTheColor()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            Element(ItemMenuView.ListName).Focus();
            view.Items.Select(2);
            var label = view.Rows[2].Element.Q<Label>(ItemRow.NameLabelName);
            var original = label.resolvedStyle.color;
            Submit(ItemMenuView.ListName);
            Assert.That(view.Rows.Where(pair => pair.Value.DecisionRunner.IsTransitioning.CurrentValue).Select(pair => pair.Key), Is.EqualTo(new[] { 2 }));
            await WaitUntilAsync(() => label.style.color.value != original && Scale(view.Rows[2]) > DeselectedScale);
            Assert.That(view.Rows[2].SelectionRunner.IsTransitioning.CurrentValue, Is.True, "both run at once");
            for (var i = 0; i < 3; i++)
            {
                Submit(ItemMenuView.ListName);
                await UniTask.Yield();
            }

            await WaitUntilAsync(() => Animating(view).Length == 0);
            Assert.That(label.style.color.value, Is.EqualTo(original));
            AssertSettled(view);
        });

        /// <summary>作ったばかりの行を同じ更新の中で決定しても、文字の色は元のままで、次の決定からは光る。</summary>
        [UnityTest]
        public IEnumerator DecidingARowInTheUpdateItWasCreated_KeepsItsColor()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            var original = view.Rows[1].DecisionRunner.Target.resolvedStyle.color;
            view.Items.Rebuild();
            view.Items.Decide();
            var label = view.Rows[1].DecisionRunner.Target;
            await WaitUntilAsync(() => !float.IsNaN(label.layout.width) && Animating(view).Length == 0);
            Assert.That(label.resolvedStyle.color, Is.EqualTo(original));

            view.Items.Decide();
            Assert.That(Animating(view), Is.EqualTo(new[] { 1 }));
            await WaitUntilAsync(() => Animating(view).Length == 0);
            Assert.That(label.style.color.value, Is.EqualTo(original));
        });

        /// <summary>演出の途中で行を消し、足し、作り直す。外した行の Runner と購読は残らず、見た目も後から動かない。</summary>
        [UnityTest]
        public IEnumerator EditingDuringRowEffects_LeavesNoRunnerOrSubscription()
            => UniTask.ToCoroutine(async () =>
        {
            var tracking = ObservableTracker.EnableTracking;
            ObservableTracker.EnableTracking = true;
            try
            {
                await StartAsync();
                var view = await OpenItemAsync();
                var open = Subscriptions();
                for (var i = 0; i < Rounds; i++)
                {
                    var before = new Dictionary<int, ItemRow>(view.Rows);
                    view.Items.MoveSelection(1);
                    view.Items.Decide();
                    await UniTask.Yield();
                    var removed = view.Rows[Selected(view)!.Value];
                    Assert.That(removed.SelectionRunner.IsTransitioning.CurrentValue, Is.True);
                    view.Items.RemoveSelected();
                    var scale = Scale(removed);
                    var color = removed.DecisionRunner.Target.style.color.value;
                    view.Items.AddAfterSelected();
                    view.Items.Decide();
                    if (i % 5 == 0)
                    {
                        // 後から始まった演出が終わるまで待っても、外した行は動かない。
                        await WaitUntilAsync(() => Animating(view).Length == 0);
                        AssertSettled(view);
                    }

                    view.Items.Rebuild();
                    Assert.That(Scale(removed), Is.EqualTo(scale));
                    Assert.That(removed.DecisionRunner.Target.style.color.value, Is.EqualTo(color));
                    AssertDisposed(before.Values.SelectMany(Runners));
                    Assert.That(Subscriptions(), Is.EqualTo(open));
                }

                await WaitUntilAsync(() => Animating(view).Length == 0);
                AssertSettled(view);
                AssertListMatches(view);
            }
            finally
            {
                ObservableTracker.EnableTracking = tracking;
            }
        });

        /// <summary>行の演出の途中で、戻る・全体を閉じる。</summary>
        [UnityTest]
        public IEnumerator ClosingDuringRowEffects_EndsCleanly([Values] bool wholeMenu)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            var runners = Runners(view);
            view.Items.MoveSelection(1);
            view.Items.Decide();
            await UniTask.Yield();
            Assert.That(Animating(view), Is.Not.Empty);
            if (wholeMenu)
            {
                Submit(InGameMenuChildView.CloseMenuName);
                await WaitUntilAsync(() => !_rig.Input.IsHolding);
                await AssertClosedAsync();
            }
            else
            {
                await BackAsync();
            }

            Assert.That(view.Rows, Is.Empty);
            AssertDisposed(runners);
        });

        private static int Subscriptions()
        {
            var count = 0;
            ObservableTracker.ForEachActiveTask(_ => count++);
            return count;
        }

        private static int? Selected(ItemMenuView view) => view.Items.SelectedId.CurrentValue;

        /// <summary>行の数と順、選択中の行が 1 つでそれが選択中の番号である事、種別ごとの template。</summary>
        private void AssertListMatches(ItemMenuView view)
        {
            var items = view.Items.Items;
            var rows = Element(ItemMenuView.ScrollName).Query<Button>(ItemRow.ButtonName).ToList();
            Assert.That(view.Rows.Count, Is.EqualTo(items.Count));
            Assert.That(rows.Select(row => row.Q<Label>(ItemRow.NameLabelName).text), Is.EqualTo(items.Select(item => item.Name)));
            Assert.That(rows.Select(row => row.Q("item-key-badge") != null), Is.EqualTo(items.Select(item => item.Kind == ItemKind.KeyItem)));
            Assert.That(
                rows.Select(row => row.ClassListContains(ItemRow.SelectedClass)),
                Is.EqualTo(items.Select(item => item.Id == Selected(view))));
            Assert.That(items.Count == 0, Is.EqualTo(Selected(view) == null));
        }

        private static IEnumerable<BehaviorRunner> Runners(ItemRow row) => new[] { row.SelectionRunner, row.DecisionRunner };

        private static HashSet<BehaviorRunner> Runners(ItemMenuView view) => new(view.Rows.Values.SelectMany(Runners));

        private static int[] Animating(ItemMenuView view)
            => view.Rows.Where(pair => Runners(pair.Value).Any(runner => runner.IsTransitioning.CurrentValue)).Select(pair => pair.Key).ToArray();

        private static float Scale(ItemRow row) => row.SelectionRunner.Target.style.scale.value.value.x;

        private static void AssertSettled(ItemMenuView view)
        {
            foreach (var (id, row) in view.Rows)
            {
                Assert.That(Scale(row), Is.EqualTo(id == Selected(view) ? SelectedScale : DeselectedScale).Within(0.001f), $"row {id}");
            }
        }

        private static void AssertDisposed(IEnumerable<BehaviorRunner> runners)
        {
            var probe = new ParallelBehavior();
            foreach (var runner in runners)
            {
                Assert.Throws<ObjectDisposedException>(() => runner.Run(probe, new TransitionPayload(null, null), default));
            }
        }

        private static Event PointerAt(EventType type, VisualElement element)
            => new() { type = type, button = 0, clickCount = 1, mousePosition = element.worldBound.center };

        private async UniTask RemoveSessionAsync() => await ((IScenes)Director).Remove(_rig.Session);

        // 演出は実時間で進むので、回数で打ち切らない。届かなければ test の timeout で落ちる。
        private static async UniTask WaitUntilAsync(Func<bool> condition)
        {
            while (!condition()) await UniTask.Yield();
        }

        private VisualElement? Focused => _modal.panel.focusController.focusedElement as VisualElement;

        private VisualElement Element(string name) => _modal.Q(name);

        private async UniTask<ItemMenuView> OpenItemAsync()
        {
            await OpenAsync();
            return await OpenItemFromRootAsync();
        }

        private async UniTask<ItemMenuView> OpenItemFromRootAsync()
        {
            Submit(InGameMenuView.ItemName);
            await WaitForFocusAsync(InGameMenuChildView.BackName);
            return (ItemMenuView)UICommon.GetUIView(ItemIdentity)!;
        }

        private async UniTask BackAsync()
        {
            Submit(InGameMenuChildView.BackName);
            await WaitForFocusAsync(InGameMenuView.ItemName);
        }

        private void Submit(string name)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = Element(name);
            Element(name).SendEvent(evt);
        }

        private void Move(NavigationMoveEvent.Direction direction)
        {
            using var evt = NavigationMoveEvent.GetPooled(direction);
            evt.target = Focused;
            Focused!.SendEvent(evt);
        }

        // 演出は実時間で進むので、届くべき focus を待つ。届かなければ test の timeout で落ちる。
        private async UniTask WaitForFocusAsync(string name)
        {
            while (Element(name) == null || Focused != Element(name)) await UniTask.Yield();
        }
    }
}
