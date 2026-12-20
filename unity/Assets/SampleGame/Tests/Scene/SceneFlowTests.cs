#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.Common;

namespace SampleGame.Tests.Scene
{
    /// <summary>
    /// 画面の流れの小さな関数（<see cref="SceneFlow.FindAncestor"/>・<see cref="SceneFlow.CanStartSwitch"/>）の test。
    /// 個体は <see cref="ISceneInstance"/> の小さな偽物で、状態を直接置く。
    /// </summary>
    [TestFixture]
    public sealed class SceneFlowTests
    {
        [Test]
        public void FindAncestor_ReturnsAncestorInstance()
        {
            var root = new FakeInstance("Root", null);
            var outGame = new FakeInstance("OutGameScene", root);
            var home = new FakeInstance("HomeScene", outGame);

            Assert.That(SceneFlow.FindAncestor(home, "OutGameScene"), Is.SameAs(outGame));
            Assert.That(SceneFlow.FindAncestor(home, "Root"), Is.SameAs(root));
        }

        [Test]
        public void FindAncestor_MissingAncestor_Throws()
        {
            var root = new FakeInstance("Root", null);
            var home = new FakeInstance("HomeScene", root);

            Assert.Throws<InvalidOperationException>(() => SceneFlow.FindAncestor(home, "OutGameScene"));
            Assert.Throws<InvalidOperationException>(() => SceneFlow.FindAncestor(home, "HomeScene"), "self is not an ancestor");
        }

        [Test]
        public void CanStartSwitch_BeforeReady_IsFalse()
        {
            var title = new FakeInstance("Title", null);

            Assert.That(SceneFlow.CanStartSwitch(title, transitionBusy: false), Is.False);
        }

        [Test]
        public void CanStartSwitch_WhileBusy_IsFalse()
        {
            var title = new FakeInstance("Title", null) { HasReachedReady = true };

            Assert.That(SceneFlow.CanStartSwitch(title, transitionBusy: true), Is.False);
        }

        [Test]
        public void CanStartSwitch_Leaving_IsFalse()
        {
            var closing = new FakeInstance("Title", null) { HasReachedReady = true, IsClosing = true };
            var ended = new FakeInstance("Title", null) { HasReachedReady = true, IsEnded = true };

            Assert.That(SceneFlow.CanStartSwitch(closing, transitionBusy: false), Is.False, "closing");
            Assert.That(SceneFlow.CanStartSwitch(ended, transitionBusy: false), Is.False, "ended");
        }

        [Test]
        public void CanStartSwitch_ReadyAndIdle_IsTrue()
        {
            var title = new FakeInstance("Title", null) { HasReachedReady = true };

            Assert.That(SceneFlow.CanStartSwitch(title, transitionBusy: false), Is.True);
        }

        /// <summary>状態を直接置く個体。IsAvailable は契約どおり「Ready に達していて、閉じ始めておらず、終わっていない」。</summary>
        private sealed class FakeInstance : ISceneInstance
        {
            public FakeInstance(string identity, ISceneInstance? parent)
            {
                Identity = identity;
                Parent = parent;
            }

            public string Identity { get; }

            public ISceneInstance? Parent { get; }

            public long Sequence => 0;

            public bool HasReachedReady { get; set; }

            public bool IsClosing { get; set; }

            public bool IsEnded { get; set; }

            public bool IsAvailable => HasReachedReady && !IsClosing && !IsEnded;

            public bool IsServicePublished => IsAvailable;

            public UniTask<bool> WhenReady => UniTask.FromResult(HasReachedReady);

            public UniTask<SceneEnd> WhenEnded => UniTask.Never<SceneEnd>(CancellationToken.None);

            public UniTask<SceneLifetimeEnd> Ended => UniTask.Never<SceneLifetimeEnd>(CancellationToken.None);

            public bool TryGetService<T>(out T service) where T : class
            {
                service = null!;
                return false;
            }

            public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class
                => UniTask.FromException<T>(new InvalidOperationException("no service"));
        }
    }
}
