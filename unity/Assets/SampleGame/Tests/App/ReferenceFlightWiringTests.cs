#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.UpdateSystem.World;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.CameraSystem.Abstractions;
using OneStarMaker.Runtime.Rendering.Environments;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Runtime.UpdateSystem.Api;
using OneStarMaker.Tests.CameraSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using SampleGame.DependOnAll;
using SampleGame.InGame;
using SampleGame.InGame.Player;
using SampleGame.InGame.Streaming;
using SampleGame.OutGame.Title;
using UnityEngine;
using RuntimeCameraSystem = OneStarMaker.Runtime.CameraSystem.Core.CameraSystem;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>
    /// 参照フライトの配線を固定する: 設定が無ければ何も作らず、在れば起動の時に 1 つだけ動き始め、Scene は閉じる時に口を手放す。
    /// </summary>
    [TestFixture]
    public sealed class ReferenceFlightWiringTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private ReferenceFlightInstaller _installer = null!;
        private UpdateCoordinator _coordinator = null!;

        [SetUp]
        public void SetUp()
        {
            _installer = new ReferenceFlightInstaller();
            _coordinator = new UpdateCoordinator();
        }

        [TearDown]
        public void TearDown() => _installer.Release();

        [TestCase(null)]
        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("two")]
        public void WithoutLaps_NothingIsCreated(string? laps)
        {
            Install(laps);

            Assert.That(_installer.Driver, Is.Null);
            Assert.That(_coordinator.TryGetLayer(ReferenceFlightInstaller.LayerId, out _), Is.False);
        }

        [Test]
        public void WithLaps_DriverRunsFromStartup_BeforeCamera()
        {
            Install("2");

            var starts = 0;
            _installer.Driver!.OfferStart(() => starts++);
            _coordinator.RunUpdate(0f, 6f);
            Assert.That(starts, Is.EqualTo(1), "Install だけで active になり、飛行の途中で登録しない");
            Assert.That(ReferenceFlightInstaller.LayerOrder, Is.LessThan(UpdateLayerIds.CameraLayerOrder));
        }

        [Test]
        public void Release_StopsTheDriver_AndIsIdempotent()
        {
            Install("2");
            var starts = 0;
            _installer.Driver!.OfferStart(() => starts++);

            _installer.Release();
            _installer.Release();
            _coordinator.RunUpdate(0f, 6f);
            _coordinator.ApplyStructuralChanges();
            _coordinator.RunUpdate(0f, 6f);

            Assert.That(starts, Is.Zero);
            Assert.That(_installer.Driver, Is.Null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Factory_PassesTheDriverOnlyWhenItExists(bool configured)
        {
            Install(configured ? "2" : null);
            var factory = new GameSceneFactory(
                NullLoggerFactory.Instance,
                new RuntimeCameraSystem(new FakeCameraBackend()),
                new NoopBackground(),
                CellCompanionSet.Full,
                new NoopEnvironment(),
                new NoopVfx(),
                referenceFlight: _installer.Driver);

            var title = factory.CreateSceneClass(SceneTestHelper.CreateSceneResource("Title"), new FakeScenes());
            var player = factory.CreateSceneClass(SceneTestHelper.CreateSceneResource("PlayerScene"), new FakeScenes());

            Assert.That(Field<TitleScene>("_offerStart").GetValue(title) != null, Is.EqualTo(configured));
            Assert.That(Field<PlayerScene>("_referenceFlight").GetValue(player), Is.SameAs(_installer.Driver));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PlayerScene_WithdrawsTheRigWhenUnloadBegins(bool disposeDirectly)
        {
            var player = CreatePlayerScene(new FakeScenes());
            var lease = new CountingDisposable();
            Field<PlayerScene>("_referenceFlightRig").SetValue(player, lease);

            if (disposeDirectly) player.Dispose();
            else Call(player, "OnPreUnLoadedImpl");

            Assert.That(lease.Count, Is.EqualTo(1));
        }

        [Test]
        public void PlayerScene_Leave_StopsTheWorldBeforeSwitchingToTitle()
        {
            var steps = new List<string>();
            var scenes = new FakeScenes(steps);
            var player = CreatePlayerScene(scenes);
            Field<PlayerScene>("_sessionServices").SetValue(player, new FakeSession(steps));

            Call(player, "LeaveToTitleAsync");

            Assert.That(steps, Is.EqualTo(new[] { "stop", "InGameScene->Title" }));
        }

        private void Install(string? laps)
        {
            var values = new Dictionary<string, string>();
            if (laps != null)
            {
                values[ReferenceFlightInstaller.LapsKey] = laps;
            }

            _installer.Install(
                new AppConfig(new IConfigProvider[] { new Values(values) }), _coordinator, NullLoggerFactory.Instance);
        }

        private static PlayerScene CreatePlayerScene(FakeScenes scenes)
        {
            var player = new PlayerScene(
                SceneTestHelper.CreateSceneResource("PlayerScene"),
                scenes,
                NullLoggerFactory.Instance,
                new RuntimeCameraSystem(new FakeCameraBackend()),
                new NoopBackground());
            typeof(SceneBase).GetField("_transitions", Private)!.SetValue(player, scenes);
            typeof(SceneBase).GetField("_self", Private)!.SetValue(
                player, new FakeInstance("PlayerScene", new FakeInstance("InGameSession", new FakeInstance("InGameScene", null))));
            return player;
        }

        private static FieldInfo Field<T>(string name) => typeof(T).GetField(name, Private)
            ?? throw new MissingFieldException(typeof(T).FullName, name);

        private static void Call(PlayerScene player, string method)
            => (typeof(PlayerScene).GetMethod(method, Private)
                ?? throw new MissingMethodException(nameof(PlayerScene), method)).Invoke(player, null);

        private sealed class Values : IConfigProvider
        {
            private readonly Dictionary<string, string> _values;
            internal Values(Dictionary<string, string> values) => _values = values;

            public void Load(Dictionary<string, string> store)
            {
                foreach (var pair in _values)
                {
                    store[pair.Key] = pair.Value;
                }
            }
        }

        private sealed class CountingDisposable : IDisposable
        {
            internal int Count { get; private set; }
            public void Dispose() => Count++;
        }

        private sealed class FakeInstance : ISceneInstance
        {
            internal FakeInstance(string identity, ISceneInstance? parent)
            {
                Identity = identity;
                Parent = parent;
            }

            public string Identity { get; }
            public ISceneInstance? Parent { get; }
            public long Sequence => 0;
            public bool HasReachedReady => true;
            public bool IsClosing => false;
            public bool IsAvailable => true;
            public bool IsServicePublished => true;
            public bool IsEnded => false;
            public UniTask<bool> WhenReady => UniTask.FromResult(true);
            public UniTask<SceneEnd> WhenEnded => throw new NotSupportedException();
            public bool TryGetService<T>(out T service) where T : class { service = null!; return false; }
            public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class => throw new NotSupportedException();
        }

        private sealed class FakeScenes : ISceneQuery, ISceneTransitions
        {
            private readonly List<string>? _steps;
            internal FakeScenes(List<string>? steps = null) => _steps = steps;
            public bool CanGoBack => false;
            public bool IsBusy => false;
            public SceneTransition? Current => null;
            public IReadOnlyList<SceneHistoryEntry> History => Array.Empty<SceneHistoryEntry>();
            public SceneBase? GetLoadedScene(string identity) => null;
            public bool IsSceneLoaded(string identity) => false;
            public bool IsSceneStable(string identity) => false;
            public void ClearHistory() { }

            public SceneTransition Switch(ISceneInstance? from, string to, CancellationToken ct, SceneTransitionOptions? options)
            {
                _steps?.Add(from?.Identity + "->" + to);
                return new SceneTransition(SceneTransitionKind.Switch, from, to);
            }

            public SceneTransition GoBack(CancellationToken ct, SceneTransitionOptions? options) => throw new NotSupportedException();
        }

        private sealed class FakeSession : IInGameSessionServices
        {
            private readonly List<string> _steps;
            internal FakeSession(List<string> steps) => _steps = steps;
            public IFlightReadModel? Flight => null;
            public Vector3? FocusWorldPosition => null;
            public string? CurrentCellIdentity => null;
            public IReadOnlyList<string> ResidentCellIdentities => Array.Empty<string>();
            public IReadOnlyList<string> LoadedChildSceneIdentities => Array.Empty<string>();
            public bool IsStreamingActive => false;
            public bool IsWorldReady => true;
            public UniTask WaitUntilWorldReady(CancellationToken ct) => UniTask.CompletedTask;
            public void StopWorldOperations() => _steps.Add("stop");
            public void RegisterFlight(IFlightReadModel flight) { }
            public void UnregisterFlight(IFlightReadModel flight) { }
        }

        private sealed class NoopVfx : IVfxSystem
        {
            public IVfxHandle Spawn(in VfxSpawnRequest request, AssetOwner owner) => NullVfxHandle.Instance;

            public IVfxHandle Adopt(UnityEngine.Object placed, AssetOwner owner, string? timeLayerId = UpdateLayerIds.Gameplay)
                => NullVfxHandle.Instance;
        }

        private sealed class NoopEnvironment : IRenderEnvironment
        {
            public bool HasActiveOwner => false;
            public RenderEnvironmentLease Acquire(object ownerKey) => throw new NotSupportedException();
        }

        private sealed class NoopBackground : ICameraBackgroundApplier
        {
            public void SetClearFlag(ICameraView view, ClearFlag clearFlag, Color color) { }
        }
    }
}
