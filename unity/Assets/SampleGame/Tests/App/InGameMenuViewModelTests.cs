#nullable enable

using System.Collections.Generic;
using NUnit.Framework;
using SampleGame.InGame.Menu;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>InGame メニューの要求の通し方を固定する。閉じる要求は個体につき 1 回、子は同時に 1 つ、遷移の途中の要求は捨てる。</summary>
    [TestFixture]
    public sealed class InGameMenuViewModelTests
    {
        [TestCase(InGameMenuCloseRoute.Button)]
        [TestCase(InGameMenuCloseRoute.Cancel)]
        public void RequestClose_PassesTheFirstRouteOnly(InGameMenuCloseRoute first)
        {
            using var viewModel = new InGameMenuViewModel();
            var routes = new List<InGameMenuCloseRoute>();
            viewModel.CloseRequested += routes.Add;

            Assert.That(viewModel.RequestClose(first), Is.True);
            Assert.That(viewModel.RequestClose(InGameMenuCloseRoute.Button), Is.False);
            Assert.That(viewModel.RequestClose(InGameMenuCloseRoute.Cancel), Is.False);

            Assert.That(routes, Is.EqualTo(new[] { first }));
        }

        [Test]
        public void RequestClose_AfterDispose_IsIgnored()
        {
            var viewModel = new InGameMenuViewModel();
            var calls = 0;
            viewModel.CloseRequested += _ => calls++;
            viewModel.Dispose();

            Assert.That(viewModel.RequestClose(InGameMenuCloseRoute.Button), Is.False);
            Assert.That(calls, Is.Zero);
        }

        [Test]
        public void WhileAChildIsPresent_TheRootTakesNoRequest_AndTheChildLeavesOnce()
        {
            using var viewModel = new InGameMenuViewModel();
            var log = Record(viewModel);

            Assert.That(viewModel.RequestOpen(InGameMenuItem.Status), Is.True);
            Assert.That(viewModel.RequestOpen(InGameMenuItem.Status), Is.False);
            Assert.That(viewModel.RequestClose(InGameMenuCloseRoute.Button), Is.False);
            Assert.That(viewModel.RequestCancel(), Is.False, "still entering");
            Assert.That(viewModel.NotifyChildEntered(), Is.True);
            Assert.That(viewModel.RequestCancel(), Is.True);
            Assert.That(viewModel.RequestCancel(), Is.False);
            Assert.That(viewModel.RequestLeave(InGameMenuLeave.CloseMenu), Is.False);
            viewModel.NotifyChildEnded();
            viewModel.NotifyChildEnded();

            Assert.That(viewModel.Current, Is.Null);
            Assert.That(log, Is.EqualTo(new[] { "open Status", "leave Status", "return Status" }));
        }

        [Test]
        public void LeaveWhileEntering_Passes_AndTheEntryIsNotReported()
        {
            using var viewModel = new InGameMenuViewModel();
            viewModel.RequestOpen(InGameMenuItem.Status);

            Assert.That(viewModel.RequestLeave(InGameMenuLeave.Back), Is.True);
            Assert.That(viewModel.NotifyChildEntered(), Is.False);
        }

        [Test]
        public void ChildEndingByItself_ReturnsToTheRoot_AndCanBeOpenedAgain()
        {
            using var viewModel = new InGameMenuViewModel();
            var log = Record(viewModel);
            viewModel.RequestOpen(InGameMenuItem.Status);
            viewModel.NotifyChildEnded();

            Assert.That(viewModel.RequestOpen(InGameMenuItem.Status), Is.True);
            Assert.That(log, Is.EqualTo(new[] { "open Status", "return Status", "open Status" }));
        }

        [Test]
        public void CloseMenuFromTheChild_ClosesAfterTheChildEnded_WithoutReturning()
        {
            using var viewModel = new InGameMenuViewModel();
            var log = Record(viewModel);
            viewModel.RequestOpen(InGameMenuItem.Status);
            viewModel.NotifyChildEntered();
            viewModel.RequestLeave(InGameMenuLeave.CloseMenu);
            Assert.That(log, Is.EqualTo(new[] { "open Status", "leave Status" }));

            viewModel.NotifyChildEnded();
            Assert.That(viewModel.RequestOpen(InGameMenuItem.Status), Is.False);
            Assert.That(log, Is.EqualTo(new[] { "open Status", "leave Status", "close Child" }));
        }

        [Test]
        public void SwitchFromTheChild_OpensTheNextAfterTheChildEnded_AndReturnsToTheLastItem()
        {
            using var viewModel = new InGameMenuViewModel();
            var log = Record(viewModel);
            viewModel.RequestOpen(InGameMenuItem.Status);
            viewModel.RequestLeave(InGameMenuLeave.SwitchTo(InGameMenuItem.Equipment));
            Assert.That(viewModel.RequestLeave(InGameMenuLeave.CloseMenu), Is.False);
            viewModel.NotifyChildEnded();
            Assert.That(viewModel.Current, Is.EqualTo(InGameMenuItem.Equipment));
            viewModel.NotifyChildEnded();

            Assert.That(log, Is.EqualTo(new[] { "open Status", "leave Status", "open Equipment", "return Equipment" }));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void NotifyClosing_TellsWhetherTheChildMustLeaveToo_AndNothingReturns(bool leaving, bool expected)
        {
            using var viewModel = new InGameMenuViewModel();
            var log = Record(viewModel);
            viewModel.RequestOpen(InGameMenuItem.Status);
            if (leaving) viewModel.RequestLeave(InGameMenuLeave.Back);
            log.Clear();

            Assert.That(viewModel.NotifyClosing(), Is.EqualTo(expected));
            viewModel.NotifyChildEnded();
            Assert.That(log, Is.Empty);
        }

        private static List<string> Record(InGameMenuViewModel viewModel)
        {
            var log = new List<string>();
            viewModel.OpenRequested += item => log.Add($"open {item}");
            viewModel.LeaveRequested += item => log.Add($"leave {item}");
            viewModel.Returned += item => log.Add($"return {item}");
            viewModel.CloseRequested += route => log.Add($"close {route}");
            return log;
        }
    }
}
