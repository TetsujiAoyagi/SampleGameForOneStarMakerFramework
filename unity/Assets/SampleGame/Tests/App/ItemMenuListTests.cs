#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using R3;
using SampleGame.InGame.Menu;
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
                Assert.That(open - closed, Is.GreaterThanOrEqualTo(view.RowCount), "each row subscribes");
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

            Assert.That(view.RowCount, Is.Zero);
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

            Assert.That(view.RowCount, Is.Zero);
            Assert.That(_modal.childCount, Is.Zero);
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
            Assert.That(view.RowCount, Is.EqualTo(items.Count));
            Assert.That(rows.Select(row => row.Q<Label>(ItemRow.NameLabelName).text), Is.EqualTo(items.Select(item => item.Name)));
            Assert.That(rows.Select(row => row.Q("item-key-badge") != null), Is.EqualTo(items.Select(item => item.Kind == ItemKind.KeyItem)));
            Assert.That(
                rows.Select(row => row.ClassListContains(ItemRow.SelectedClass)),
                Is.EqualTo(items.Select(item => item.Id == Selected(view))));
            Assert.That(items.Count == 0, Is.EqualTo(Selected(view) == null));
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
