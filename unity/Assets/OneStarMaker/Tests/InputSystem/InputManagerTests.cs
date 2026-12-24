#nullable enable

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Profiling;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.UpdateSystem.World;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem.Api;
using R3;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;

namespace OneStarMaker.Tests.InputSystem
{
    /// <summary>
    /// マネージャの公開、マップ通知、Update 順を、デバイス無しのリーダーで検証する。
    /// native asset/device 経路は別 fixture が担当する。
    /// </summary>
    [TestFixture]
    public sealed class InputManagerTests
    {
        [Test]
        public void Stable_PublishesActiveMap_AndDropsInactiveValues()
        {
            var reader = new FillReader();
            using var manager = new InputManager(reader, SampleSlots());
            manager.SetInteractionState(SceneState.Stable);

            manager.Sample();

            Assert.That(reader.Calls, Is.EqualTo(1));
            Assert.That(manager.TryRead(0, out var move), Is.True);
            Assert.That(move.X, Is.EqualTo(4f));
            Assert.That(move.Map, Is.EqualTo(InputControlMap.Player));
            Assert.That(move.Kind, Is.EqualTo(InputActionValueKind.Axis2));
            Assert.That(move.Index, Is.EqualTo(0));
            Assert.That(manager.TryRead(2, out var navigate), Is.True);
            Assert.That(navigate.X, Is.EqualTo(0f));
            Assert.That(navigate.Y, Is.EqualTo(0f));
            Assert.That(navigate.Map, Is.EqualTo(InputControlMap.UI));
        }

        [Test]
        public void NotStable_RewritesNeutralWithoutReadingTheDevice()
        {
            var reader = new FillReader();
            using var manager = new InputManager(reader, SampleSlots());
            manager.SetInteractionState(SceneState.Stable);
            manager.Sample();
            manager.SetInteractionState(SceneState.Loading);

            manager.Sample();

            Assert.That(reader.Calls, Is.EqualTo(1));
            Assert.That(manager.TryRead(0, out var move), Is.True);
            Assert.That(move.X, Is.EqualTo(0f));
            Assert.That(move.Y, Is.EqualTo(0f));
            Assert.That(move.Index, Is.EqualTo(0));
            Assert.That(move.Kind, Is.EqualTo(InputActionValueKind.Axis2));
        }

        [Test]
        public void ReturnToStable_PublishesTheNewLevel_NotThePreviousOne()
        {
            var reader = new FillReader();
            using var manager = new InputManager(reader, SampleSlots());
            manager.SetInteractionState(SceneState.Stable);
            manager.Sample();
            manager.SetInteractionState(SceneState.PreUnloading);
            manager.Sample();
            reader.X = 8f;
            manager.SetInteractionState(SceneState.Stable);

            manager.Sample();

            Assert.That(manager.TryRead(0, out var move), Is.True);
            Assert.That(move.X, Is.EqualTo(8f));
        }

        [Test]
        public void UndefinedSceneState_IsNotAccepting()
        {
            var reader = new FillReader();
            using var manager = new InputManager(reader, SampleSlots());
            manager.SetInteractionState((SceneState)99);

            manager.Sample();

            Assert.That(reader.Calls, Is.EqualTo(0));
            Assert.That(manager.TryRead(0, out var move), Is.True);
            Assert.That(move.X, Is.EqualTo(0f));
        }

        [Test]
        public void MapChange_NotifiesOnce_AndPublishesTheNewlyActiveMap()
        {
            var reader = new FillReader();
            using var manager = new InputManager(reader, SampleSlots());
            var seen = new List<InputControlMap>();
            using var subscription = manager.MapChanged.Subscribe(seen.Add);
            manager.SetInteractionState(SceneState.Stable);

            Assert.That(manager.TrySetMap(InputControlMap.UI), Is.True);
            Assert.That(manager.TrySetMap(InputControlMap.UI), Is.True);
            manager.Sample();

            Assert.That(seen, Is.EqualTo(new[] { InputControlMap.UI }));
            Assert.That(manager.ActiveMap, Is.EqualTo(InputControlMap.UI));
            Assert.That(manager.TryRead(2, out var navigate), Is.True);
            Assert.That(navigate.X, Is.EqualTo(4f));
            Assert.That(manager.TryRead(0, out var move), Is.True);
            Assert.That(move.X, Is.EqualTo(0f));
        }

        [Test]
        public void UnknownMap_AndUnknownProfile_LeaveTheCurrentSelection()
        {
            using var manager = new InputManager(new FillReader(), SampleSlots());

            Assert.That(manager.TrySetMap((InputControlMap)9), Is.False);
            Assert.That(manager.ActiveMap, Is.EqualTo(InputControlMap.Player));
            Assert.That(manager.TrySelectProfile(new InputProfileId("one-handed")), Is.False);
            Assert.That(manager.TrySelectProfile(InputProfileId.Default), Is.True);
            Assert.That(manager.ActiveProfile.Value, Is.EqualTo(InputProfileId.DefaultValue));
        }

        [Test]
        public void TryRegister_SamplesBeforeTheDefaultGameplayOrder()
        {
            var reader = new FillReader();
            using var manager = new InputManager(reader, SampleSlots());
            manager.SetInteractionState(SceneState.Stable);
            Assert.That(manager.TryRegister(), Is.False);
            using var host = new UpdateSystemHost();
            var coordinator = host.Coordinator;
            var log = new List<string>();
            var probe = new ProbeElement(log, () => reader.Calls > 0 ? "after-input" : "before-input");

            Assert.That(manager.TryRegister(), Is.True);
            Assert.That(manager.TryRegister(), Is.False);
            Assert.That(
                coordinator.RegisterElement("Gameplay", probe, layerOrder: 0, executionOrder: 0),
                Is.True);
            coordinator.RunUpdate(0.016f, 0.016f);
            Assert.That(reader.Calls, Is.Zero);
            Assert.That(host.TryConsumeActivationRequest(), Is.False);
            // この fixture は gate を開くために、何も載せていない Director を接続するだけで、Scene の配線は所有しない。
            using var emptyDirector = new EmptySceneDirector();
            host.BindSceneDirector(emptyDirector.Director);
            Assert.That(host.TryConsumeActivationRequest(), Is.True);
            coordinator.ActivatePendingRegistrations();
            coordinator.RunUpdate(0.016f, 0.016f);

            Assert.That(log, Is.EqualTo(new[] { "after-input" }));
            Assert.That(host.TryConsumeActivationRequest(), Is.False);
            using var second = new InputManager(new FillReader(), SampleSlots());
            Assert.That(second.TryRegister(), Is.True);
            Assert.That(host.TryConsumeActivationRequest(), Is.True);
            manager.Dispose();
            Assert.DoesNotThrow(() => coordinator.RunUpdate(0.016f, 0.016f));
            Assert.That(UpdateLayerIds.InputLayerOrder, Is.LessThan(0));
            Assert.That(UpdateLayerIds.InputLayerOrder, Is.LessThan(UpdateLayerIds.CameraLayerOrder));
        }

        [Test]
        public void Sample_DoesNotAllocate_OnTheStableOrNeutralPath()
        {
            var reader = new FillReader();
            using var manager = new InputManager(reader, SampleSlots());
            manager.SetInteractionState(SceneState.Stable);
            manager.Sample();
            manager.SetInteractionState(SceneState.Loading);
            manager.Sample();
            manager.SetInteractionState(SceneState.Stable);

            const ProfilerRecorderOptions options =
                ProfilerRecorderOptions.SumAllSamplesInFrame |
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread;
            using var recorder = new ProfilerRecorder(ProfilerCategory.Internal, "GC.Alloc", 1, options);
            Assert.That(recorder.Valid, Is.True);
            recorder.Start();
            try
            {
                var positiveControl = new byte[4096];
                GC.KeepAlive(positiveControl);
            }
            finally
            {
                recorder.Stop();
            }
            var positiveEvents = recorder.Count == 0 ? 0L : recorder.GetSample(0).Count;
            TestContext.WriteLine($"GC.Alloc unit={recorder.UnitType} positiveEvents={positiveEvents}");
            Assert.That(positiveEvents, Is.GreaterThan(0L));
            recorder.Reset();
            Assert.That(recorder.Count, Is.Zero);
            recorder.Start();
            try
            {
                for (var i = 0; i < 1000; i++)
                {
                    manager.Sample();
                    manager.SetInteractionState(SceneState.Loading);
                    manager.Sample();
                    manager.SetInteractionState(SceneState.Stable);
                }
            }
            finally
            {
                recorder.Stop();
            }
            var targetEvents = recorder.Count == 0 ? 0L : recorder.GetSample(0).Count;
            TestContext.WriteLine($"managed Stable/Loading: unit={recorder.UnitType}, positiveEvents={positiveEvents}, targetEvents={targetEvents}, iterations=1000");
            Assert.That(targetEvents, Is.Zero);
        }

        [Test]
        public void Dispose_IsIdempotent_AndRejectsFurtherSamples()
        {
            var manager = new InputManager(new FillReader(), SampleSlots());
            manager.Dispose();
            manager.Dispose();

            Assert.Throws<ObjectDisposedException>(() => manager.Sample());
        }

        [Test]
        public void StopSwitchAndDispose_OverwritePreviouslyAcquiredSpanImmediately()
        {
            var manager = new InputManager(new FillReader(), SampleSlots());
            manager.SetInteractionState(SceneState.Stable);
            manager.Sample();
            var span = manager.Published;
            manager.SetInteractionState(SceneState.Loading);
            Assert.That(span[0].X, Is.Zero);
            manager.SetInteractionState(SceneState.Stable);
            Assert.That(span[0].X, Is.Zero);
            manager.Sample();
            Assert.That(span[0].X, Is.EqualTo(4f));
            manager.TrySetMap(InputControlMap.UI);
            Assert.That(span[0].X, Is.Zero);
            manager.Sample();
            manager.Dispose();
            Assert.That(span[2].X, Is.Zero);
            Assert.Throws<ObjectDisposedException>(() => manager.TryRegister());
            Assert.Throws<ObjectDisposedException>(() => manager.TrySetMap(InputControlMap.Player));
            Assert.Throws<ObjectDisposedException>(() => manager.SetInteractionState(SceneState.Stable));
            Assert.Throws<ObjectDisposedException>(() => manager.TrySelectProfile(InputProfileId.Default));
        }

        [Test]
        public void PartialMapFailure_StopsReadsUntilValidSameMapRetry_WithoutNotification()
        {
            var reader = new FillReader();
            var maps = new FaultMaps();
            using var manager = new InputManager(reader, SampleSlots(), maps);
            var notifications = 0;
            using var subscription = manager.MapChanged.Subscribe(_ => notifications++);
            manager.SetInteractionState(SceneState.Stable);
            manager.Sample();
            maps.Fail = true;
            Assert.That(Assert.Throws<InvalidOperationException>(() => manager.TrySetMap(InputControlMap.UI)),
                Is.SameAs(maps.Failure));
            Assert.That(maps.DisableCalls, Is.EqualTo(1));
            Assert.That(manager.ActiveMap, Is.EqualTo(InputControlMap.Player));
            Assert.That(manager.Published[0].X, Is.Zero);
            manager.Sample();
            Assert.That(reader.Calls, Is.EqualTo(1));
            Assert.That(manager.TrySetMap((InputControlMap)99), Is.False);
            manager.Sample();
            Assert.That(reader.Calls, Is.EqualTo(1));
            maps.Fail = false;
            Assert.That(manager.TrySetMap(InputControlMap.Player), Is.True);
            Assert.That(notifications, Is.Zero);
            manager.Sample();
            Assert.That(reader.Calls, Is.EqualTo(2));
        }

        [Test]
        public void Constructor_ValidatesBeforeAcquiringLease_AndPreservesNativeFailure()
        {
            var maps = new FaultMaps();
            Assert.Throws<ArgumentException>(() => new InputManager(new FillReader(), new[] {
                new InputActionSlot(1, InputControlMap.Player, InputActionValueKind.Button, "Bad") }, maps));
            Assert.That(maps.ApplyCalls, Is.Zero);
            maps.Fail = true;
            Assert.That(Assert.Throws<InvalidOperationException>(() =>
                new InputManager(new FillReader(), SampleSlots(), maps)), Is.SameAs(maps.Failure));
            Assert.That(maps.DisableCalls, Is.EqualTo(1));
        }

        private sealed class FaultMaps : IInputMapControl
        {
            public bool Fail;
            public int ApplyCalls;
            public int DisableCalls;
            public readonly InvalidOperationException Failure = new InvalidOperationException("native failure");
            public void Apply(InputControlMap map) { ApplyCalls++; if (Fail) throw Failure; }
            public void Disable() { DisableCalls++; }
        }

        private static InputActionSlot[] SampleSlots()
        {
            return new[]
            {
                new InputActionSlot(0, InputControlMap.Player, InputActionValueKind.Axis2, "Move"),
                new InputActionSlot(1, InputControlMap.Player, InputActionValueKind.Button, "Attack"),
                new InputActionSlot(2, InputControlMap.UI, InputActionValueKind.Axis2, "Navigate"),
                new InputActionSlot(3, InputControlMap.UI, InputActionValueKind.Button, "Submit"),
            };
        }

        private sealed class FillReader : IInputDeviceReader
        {
            public int Calls;
            public float X = 4f;

            public void Read(Span<InputActionValue> destination)
            {
                Calls++;
                for (var i = 0; i < destination.Length; i++)
                {
                    destination[i] = new InputActionValue(
                        99,
                        InputControlMap.UI,
                        InputActionValueKind.Button,
                        X,
                        7f);
                }
            }
        }

        /// <summary>Scene を 1 つも持たない TestableSceneDirector と、その後片付け。gate を開くためだけに接続する。</summary>
        private sealed class EmptySceneDirector : IDisposable
        {
            private readonly GameObject _uiCommonGo;
            private readonly SceneResourceMap _map;

            public EmptySceneDirector()
            {
                _uiCommonGo = new GameObject("UICommon_InputManagerTests");
                _map = SceneTestHelper.CreateSceneResourceMap();
                Director = new TestableSceneDirector(
                    new FakeSceneFactory(),
                    _uiCommonGo.AddComponent<UICommon>(),
                    _map,
                    new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend()));
            }

            public TestableSceneDirector Director { get; }

            public void Dispose()
            {
                Director.Dispose();
                UnityEngine.Object.DestroyImmediate(_map);
                UnityEngine.Object.DestroyImmediate(_uiCommonGo);
            }
        }

        private sealed class ProbeElement : IUpdateElement
        {
            private readonly List<string> _log;
            private readonly Func<string> _read;

            public ProbeElement(List<string> log, Func<string> read)
            {
                _log = log;
                _read = read;
            }

            public void OnElementStart()
            {
            }

            public void OnElementUpdate(in UpdateFrameContext context)
            {
                _log.Add(_read());
            }

            public void OnElementLateUpdate(in UpdateFrameContext context)
            {
            }
        }
    }
}
