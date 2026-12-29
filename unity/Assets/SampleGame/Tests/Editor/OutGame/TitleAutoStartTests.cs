#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using SampleGame.OutGame.Title;
using UnityEngine;

namespace SampleGame.Tests.Editor.OutGame
{
    /// <summary>
    /// Title が開始の口を渡す時と外す時を固定する。
    /// 退行時の障害: 前の遷移の途中で渡すと、2 周目の開始が「遷移中」で無視されて飛行が止まる。
    /// </summary>
    public sealed class TitleAutoStartTests
    {
        [Test]
        public void ReadyAndIdle_OffersStart_ThatRunsTheSameStartAsTheButton()
        {
            using var f = new Fixture();

            f.Stabled();

            Assert.That(f.Offers, Has.Count.EqualTo(1));
            Assert.That(f.Scenes.Switches, Is.Empty, "渡すだけで、自分からは始めない");
            f.Offers[0].Invoke();
            Assert.That(f.Scenes.Switches, Is.EqualTo(new[] { "Title->HomeScene" }));
        }

        [Test]
        public void TransitionInProgress_OffersOnlyAfterItEnds()
        {
            using var f = new Fixture();
            var running = f.Scenes.Begin();

            f.Stabled();
            Assert.That(f.Offers, Is.Empty);

            f.Scenes.End(running);
            Assert.That(f.Offers, Has.Count.EqualTo(1));
            f.Offers[0].Invoke();
            Assert.That(f.Scenes.Switches, Has.Count.EqualTo(1));
        }

        [Test]
        public void ClosedWhileWaiting_DoesNotOffer()
        {
            using var f = new Fixture();
            var running = f.Scenes.Begin();
            f.Stabled();

            f.PreUnload();
            f.Scenes.End(running);

            Assert.That(f.Offers, Is.Empty);
        }

        [Test]
        public void NotReached_DoesNotOffer()
        {
            using var f = new Fixture();
            f.Instance.HasReachedReady = false;

            f.Stabled();

            Assert.That(f.Offers, Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Closing_WithdrawsTheOfferOnce(bool disposeDirectly)
        {
            using var f = new Fixture();
            f.Stabled();
            Assert.That(f.Withdrawals, Is.Zero);

            if (disposeDirectly) f.Title.Dispose();
            else f.PreUnload();

            Assert.That(f.Withdrawals, Is.EqualTo(1));
            f.Title.Dispose();
            Assert.That(f.Withdrawals, Is.EqualTo(1));
        }

        [Test]
        public void WithoutInjection_DoesNotStart()
        {
            using var f = new Fixture(inject: false);

            f.Stabled();

            Assert.That(f.Scenes.Switches, Is.Empty);
        }

        private sealed class Fixture : IDisposable
        {
            private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            private readonly SceneResource _resource = ScriptableObject.CreateInstance<SceneResource>();

            internal Fixture(bool inject = true)
            {
                Title = new TitleScene(_resource, Scenes, NullLoggerFactory.Instance, offerStart: inject ? Offer : null);
                typeof(SceneBase).GetField("_transitions", Private)!.SetValue(Title, Scenes);
                typeof(SceneBase).GetField("_self", Private)!.SetValue(Title, Instance);
            }

            internal TitleScene Title { get; }
            internal FakeScenes Scenes { get; } = new();
            internal FakeInstance Instance { get; } = new();
            internal List<Action> Offers { get; } = new();
            internal int Withdrawals { get; private set; }

            internal void Stabled() => Call("OnStabledImpl");
            internal void PreUnload() => Call("OnPreUnLoadedImpl");

            public void Dispose()
            {
                Title.Dispose();
                UnityEngine.Object.DestroyImmediate(_resource);
            }

            private void Call(string method)
                => Assert.That(((UniTask)typeof(TitleScene).GetMethod(method, Private)!.Invoke(Title, null)!).Status,
                    Is.EqualTo(UniTaskStatus.Succeeded), "hook は待たずに戻る");

            private IDisposable Offer(Action requestStart)
            {
                Offers.Add(requestStart);
                return new Withdrawal(this);
            }

            private sealed class Withdrawal : IDisposable
            {
                private readonly Fixture _owner;
                internal Withdrawal(Fixture owner) => _owner = owner;
                public void Dispose() => _owner.Withdrawals++;
            }
        }

        private sealed class FakeInstance : ISceneInstance
        {
            public string Identity => "Title";
            public ISceneInstance? Parent => null;
            public long Sequence => 0;
            public bool HasReachedReady { get; set; } = true;
            public bool IsClosing => false;
            public bool IsAvailable => HasReachedReady;
            public bool IsServicePublished => IsAvailable;
            public bool IsEnded => false;
            public UniTask<bool> WhenReady => UniTask.FromResult(HasReachedReady);
            public UniTask<SceneEnd> WhenEnded => throw new NotSupportedException();
            public bool TryGetService<T>(out T service) where T : class { service = null!; return false; }
            public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class => throw new NotSupportedException();
        }

        private sealed class FakeScenes : ISceneQuery, ISceneTransitions
        {
            internal List<string> Switches { get; } = new();
            public bool CanGoBack => false;
            public bool IsBusy => Current != null;
            public SceneTransition? Current { get; private set; }
            public IReadOnlyList<SceneHistoryEntry> History => Array.Empty<SceneHistoryEntry>();
            public SceneBase? GetLoadedScene(string identity) => null;
            public bool IsSceneLoaded(string identity) => false;
            public bool IsSceneStable(string identity) => false;
            public void ClearHistory() { }

            internal SceneTransition Begin() => Current = new SceneTransition(SceneTransitionKind.Switch, null, "Title");

            internal void End(SceneTransition transition)
            {
                // 本物と同じ順: 進行の印を下ろしてから結果を確定する。
                Current = null;
                transition.Complete(default);
            }

            public SceneTransition Switch(ISceneInstance? from, string to, CancellationToken ct, SceneTransitionOptions? options)
            {
                Switches.Add(from?.Identity + "->" + to);
                return new SceneTransition(SceneTransitionKind.Switch, from, to);
            }

            public SceneTransition GoBack(CancellationToken ct, SceneTransitionOptions? options) => throw new NotSupportedException();
        }
    }
}
