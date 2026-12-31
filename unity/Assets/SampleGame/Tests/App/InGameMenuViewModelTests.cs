#nullable enable

using System.Collections.Generic;
using NUnit.Framework;
using SampleGame.InGame.Menu;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>InGame メニューの閉じる要求が、個体につき 1 回だけ通る事を固定する。</summary>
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
    }
}
