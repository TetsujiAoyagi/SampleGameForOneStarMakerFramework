#nullable enable

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using R3;
using SampleGame.InGame.Menu;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>アイテムの一覧の選択の規則を固定する。並びが空でない限り、必ず並びの中の 1 件が選択中である。</summary>
    [TestFixture]
    public sealed class ItemListViewModelTests
    {
        [Test]
        public void Decide_ReportsTheSelectedId_WithoutChangingTheState()
        {
            var viewModel = new ItemListViewModel(ItemTable.CreateDefault());
            var decided = new List<int>();
            using var subscription = viewModel.Decided.Subscribe(decided.Add);

            viewModel.Activate(3);
            Assert.That(decided, Is.Empty, "pressing another item only selects it");
            viewModel.Activate(3);
            viewModel.Decide();
            Assert.That(decided, Is.EqualTo(new[] { 3, 3 }));
            Assert.That(viewModel.SelectedId.CurrentValue, Is.EqualTo(3));

            while (viewModel.Items.Count > 0) viewModel.RemoveSelected();
            viewModel.Decide();
            viewModel.Activate(3);
            viewModel.Dispose();
            viewModel.Decide();
            viewModel.Activate(3);
            Assert.That(decided, Has.Count.EqualTo(2));
        }

        [Test]
        public void DefaultTable_Has50UniqueItems_WithKeyItems()
        {
            var items = ItemTable.CreateDefault();

            Assert.That(items, Has.Count.EqualTo(50));
            Assert.That(items.Select(item => item.Id), Is.Unique);
            Assert.That(items.Any(item => item.Kind == ItemKind.KeyItem), Is.True);
        }

        [Test]
        public void MoveSelection_StopsAtBothEnds()
        {
            using var viewModel = Create(3);
            Assert.That(Selected(viewModel), Is.EqualTo(1), "the first item is selected at the start");

            viewModel.MoveSelection(-1);
            Assert.That(Selected(viewModel), Is.EqualTo(1));
            viewModel.MoveSelection(1);
            viewModel.MoveSelection(1);
            viewModel.MoveSelection(1);
            Assert.That(Selected(viewModel), Is.EqualTo(3));
        }

        [Test]
        public void Select_UnknownId_IsRejected()
        {
            using var viewModel = Create(3);

            Assert.That(viewModel.Select(2), Is.True);
            Assert.That(viewModel.Select(99), Is.False);
            Assert.That(Selected(viewModel), Is.EqualTo(2));
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(3, 2)]
        public void RemoveSelected_SelectsTheSamePosition_OrTheLast(int removed, int expected)
        {
            using var viewModel = Create(3);
            viewModel.Select(removed);

            viewModel.RemoveSelected();

            Assert.That(Ids(viewModel), Has.No.Member(removed));
            Assert.That(Selected(viewModel), Is.EqualTo(expected));
        }

        [Test]
        public void RemoveUntilEmpty_ThenAdd_SelectsTheAddedItem()
        {
            using var viewModel = Create(1);
            viewModel.RemoveSelected();
            viewModel.RemoveSelected();
            viewModel.MoveSelection(1);
            Assert.That(viewModel.Items, Is.Empty);
            Assert.That(Selected(viewModel), Is.Null);

            viewModel.AddAfterSelected();

            Assert.That(viewModel.Items, Has.Count.EqualTo(1));
            Assert.That(Selected(viewModel), Is.EqualTo(viewModel.Items[0].Id));
        }

        [Test]
        public void AddAfterSelected_KeepsTheSelection_AndNeverReusesAnId()
        {
            using var viewModel = Create(3);
            viewModel.Select(2);

            viewModel.AddAfterSelected();
            Assert.That(Ids(viewModel), Is.EqualTo(new[] { 1, 2, 4, 3 }));
            Assert.That(Selected(viewModel), Is.EqualTo(2));

            viewModel.Select(4);
            viewModel.RemoveSelected();
            viewModel.AddAfterSelected();
            Assert.That(Ids(viewModel), Is.EqualTo(new[] { 1, 2, 3, 5 }));
        }

        [Test]
        public void Rebuild_KeepsTheSelectedId_OrFallsBackToTheSamePosition()
        {
            using var viewModel = Create(3);
            viewModel.Select(2);
            viewModel.Rebuild();
            Assert.That(Selected(viewModel), Is.EqualTo(2));

            viewModel.AddAfterSelected();
            viewModel.Select(4);
            viewModel.Rebuild();
            Assert.That(Ids(viewModel), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(Selected(viewModel), Is.EqualTo(3), "the added item was third");
        }

        [Test]
        public void Rebuild_FromEmpty_SelectsTheFirst()
        {
            using var viewModel = Create(1);
            viewModel.RemoveSelected();

            viewModel.Rebuild();

            Assert.That(Selected(viewModel), Is.EqualTo(1));
        }

        [Test]
        public void AfterDispose_RequestsAreIgnored()
        {
            var viewModel = Create(3);
            viewModel.Dispose();

            Assert.That(viewModel.Select(2), Is.False);
            viewModel.MoveSelection(1);
            viewModel.AddAfterSelected();
            viewModel.RemoveSelected();
            viewModel.Rebuild();

            Assert.That(viewModel.Items, Has.Count.EqualTo(3));
        }

        private static ItemListViewModel Create(int count)
            => new(Enumerable.Range(1, count).Select(id => new ItemData(id, $"item {id}", ItemKind.Material, "")).ToArray());

        private static IEnumerable<int> Ids(ItemListViewModel viewModel) => viewModel.Items.Select(item => item.Id);

        private static int? Selected(ItemListViewModel viewModel) => viewModel.SelectedId.CurrentValue;
    }
}
