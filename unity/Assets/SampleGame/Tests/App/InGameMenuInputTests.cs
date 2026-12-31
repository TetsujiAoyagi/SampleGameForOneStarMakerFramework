#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Tests.SceneSystem;
using R3;
using SampleGame.InGame.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>
    /// メニューを開く側が、入力を切る・戻すの対を、受理された子の個体の終わりに結びつけている事を固定する。
    /// 個体は実物の SceneDirector の物を使い、終わり方は load の gate と撤去で作る。
    /// </summary>
    [TestFixture]
    public sealed class InGameMenuInputTests : SceneDirectorTestBase
    {
        private MenuInputRig _rig = null!;

        [TearDown]
        public void DisposeRig() => _rig?.Dispose();

        [UnityTest]
        public IEnumerator Close_RestoresTheSavedValuesOnce_AfterTheInstanceEnded([Values(true, false)] bool locked)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync(locked);
            var unloading = new UniTaskCompletionSource();
            Director.UnitySceneUnloadAction = _ => unloading.Task;

            _rig.Press();
            var menu = Scenes.Find(InGameMenuInput.MenuIdentity)!;
            Assert.That(menu.Parent, Is.SameAs(_rig.Session));
            AssertHeld();
            Assert.That(await menu.WhenReady, Is.True);
            AssertHeld();

            _ = Scenes.Remove(menu);
            await WaitUntilAsync(() => Director.UnloadCallCount == 1);
            AssertHeld();

            unloading.TrySetResult();
            var end = await menu.WhenEnded;
            await WaitUntilAsync(() => !_rig.Input.IsHolding);

            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            AssertRestored(locked);
        });

        [UnityTest]
        public IEnumerator RemovedWhileLoading_Restores()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync(locked: true);
            var loading = new UniTaskCompletionSource();
            Director.SceneLoadGates[InGameMenuInput.MenuIdentity] = loading;

            _rig.Press();
            var menu = Scenes.Find(InGameMenuInput.MenuIdentity)!;
            _ = Scenes.Remove(menu);
            AssertHeld();
            loading.TrySetResult();
            var end = await menu.WhenEnded;
            await WaitUntilAsync(() => !_rig.Input.IsHolding);

            Assert.That(end.ReachedReady, Is.False);
            AssertRestored(true);
        });

        [UnityTest]
        public IEnumerator LoadFailure_Restores()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync(locked: false);
            Director.RootObjectsFactory = _ => throw new InvalidOperationException("menu body failure");
            LogAssert.Expect(LogType.Exception, new Regex("menu body failure"));

            _rig.Press();
            // 同期で失敗した個体は、もう Find では引けない。受理された時の控えを使う。
            var menu = _rig.Scenes.Accepted[^1];
            var end = await menu.WhenEnded;
            await WaitUntilAsync(() => !_rig.Input.IsHolding);

            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Failed));
            AssertRestored(false);
        });

        [UnityTest]
        public IEnumerator RejectedOrThrown_ReleasesTheHoldAtOnce([Values(true, false)] bool throws)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync(locked: true);
            var ended = await Scenes.AddChild(_rig.Session, "Other");
            await Scenes.Remove(ended);
            _rig.Scenes.AddChildOverride = throws
                ? () => throw new InvalidOperationException("add child failure")
                : () => Director.AddChild(ended, InGameMenuInput.MenuIdentity);

            _rig.Press();

            Assert.That(_rig.Flight.Suspends, Is.EqualTo(1), "the hold started");
            Assert.That(_rig.Input.IsHolding, Is.False);
            Assert.That(Scenes.Find(InGameMenuInput.MenuIdentity), Is.Null);
            AssertRestored(true);
        });

        [UnityTest]
        public IEnumerator SessionLeaving_DoesNotTurnTheFlightBackOn_AndReleasesTheRegistration()
            => UniTask.ToCoroutine(async () =>
        {
            using var host = new UpdateSystemHost();
            await StartAsync(locked: true);
            Factory.GetCreated("PlayerScene").PreUnLoadAction = () =>
            {
                _rig.Input.Dispose();
                return UniTask.CompletedTask;
            };
            Assert.That(_rig.Input.TryRegister(), Is.True);
            Assert.That(_rig.Input.TryRegister(), Is.False);

            _rig.Press();
            var menu = Scenes.Find(InGameMenuInput.MenuIdentity)!;
            Assert.That(await menu.WhenReady, Is.True);
            var removal = Scenes.Remove(_rig.Session);
            var end = await menu.WhenEnded;
            await removal;

            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(_rig.Flight.Resumes, Is.Empty);
            Assert.That(_rig.Flight.InputEnabled, Is.False);
            Assert.That(_rig.Maps.Applied, Is.EqualTo(new[] { InputControlMap.Player, InputControlMap.UI }));
            Assert.That(_rig.Maps.Disables, Is.EqualTo(1));
            Assert.That(host.Coordinator.UnregisterElement(_rig.Input), Is.False, "already unregistered");
        });

        /// <summary>開いた側が手放す前に親の撤去で子が終わっても、終わる飛行を有効に戻さない。</summary>
        [UnityTest]
        public IEnumerator SessionLeaving_BeforeTheOwnerDisposes_DoesNotTurnTheFlightBackOn()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync(locked: true);
            _rig.Press();
            var menu = Scenes.Find(InGameMenuInput.MenuIdentity)!;
            Assert.That(await menu.WhenReady, Is.True);

            await Scenes.Remove(_rig.Session);
            var end = await menu.WhenEnded;
            await WaitUntilAsync(() => !_rig.Input.IsHolding);

            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(_rig.Flight.Resumes, Is.Empty);
            Assert.That(_rig.Flight.InputEnabled, Is.False);
            Assert.That(_rig.Maps.Applied, Is.EqualTo(new[] { InputControlMap.Player, InputControlMap.UI }));
        });

        /// <summary>製品の actions の asset に、開く側が探す名前の action が Player map に在る。</summary>
        [Test]
        public void ProjectActions_HaveTheMenuButtonInThePlayerMap()
        {
            var json = File.ReadAllText(Path.Combine(Application.dataPath, "InputSystem_Actions.inputactions"));
            var player = JsonUtility.FromJson<ActionsJson>(json).maps.Single(x => x.name == "Player");

            Assert.That(player.actions.Single(x => x.name == InGameMenuInput.MenuActionName).type, Is.EqualTo("Button"));
            Assert.That(
                player.bindings.Where(x => x.action == InGameMenuInput.MenuActionName).Select(x => x.path),
                Does.Contain("<Keyboard>/m"));
        }

        [UnityTest]
        public IEnumerator HeldKey_OpensOnce_AndNeedsAReleaseAfterTheRestore()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync(locked: true);
            _rig.Press();
            var first = Scenes.Find(InGameMenuInput.MenuIdentity)!;
            await first.WhenReady;
            _ = Scenes.Remove(first);
            await first.WhenEnded;
            await WaitUntilAsync(() => !_rig.Input.IsHolding);

            // 閉じる途中から押し続けた key。戻した frame の中立の値を、離したと読まない。
            _rig.Input.OnElementUpdate(default);
            _rig.Step(1f);
            _rig.Step(1f);
            Assert.That(Scenes.Find(InGameMenuInput.MenuIdentity), Is.Null);

            _rig.Press();
            var second = Scenes.Find(InGameMenuInput.MenuIdentity)!;
            Assert.That(second.Sequence, Is.Not.EqualTo(first.Sequence));
            await second.WhenReady;
        });

        [UnityTest]
        public IEnumerator KeyHeldFromTheStart_AndFlightInputOff_DoNotOpen()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync(locked: true);
            _rig.Step(1f);
            _rig.Step(1f);
            Assert.That(_rig.Input.IsHolding, Is.False, "held before the first release");

            _rig.Flight.InputEnabled = false;
            _rig.Press();
            Assert.That(_rig.Input.IsHolding, Is.False, "flight input is off");
            Assert.That(_rig.Flight.Suspends, Is.Zero);
        });

        /// <summary>Escape は、メニューが開いている間と、戻した frame だけ、飛行の側の lock の切替に使わない。</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void Flight_IgnoresEscapeUntilTheFrameAfterTheRestore(bool locked)
        {
            var go = new GameObject("Flyer_Test");
            var lockState = Cursor.lockState;
            var visible = Cursor.visible;
            try
            {
                var flyer = go.AddComponent<FlyController>();
                Assert.That(flyer.ShouldToggleCursorOnEscape(Time.frameCount), Is.True);

                flyer.SuspendForMenu();
                Assert.That(flyer.InputEnabled, Is.False);
                Assert.That(flyer.ShouldToggleCursorOnEscape(Time.frameCount), Is.False);
                Assert.That(flyer.ShouldToggleCursorOnEscape(Time.frameCount + 1), Is.False);

                flyer.ResumeFromMenu(locked);
                Assert.That(flyer.InputEnabled, Is.True);
                Assert.That(flyer.CursorLocked, Is.EqualTo(locked));
                Assert.That(flyer.ShouldToggleCursorOnEscape(Time.frameCount), Is.False);
                Assert.That(flyer.ShouldToggleCursorOnEscape(Time.frameCount + 1), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                Cursor.lockState = lockState;
                Cursor.visible = visible;
            }
        }

        private IScenes Scenes => Director;

        [Serializable]
        private sealed class ActionsJson
        {
            public MapJson[] maps = Array.Empty<MapJson>();
        }

        [Serializable]
        private sealed class MapJson
        {
            public string name = "";
            public ActionJson[] actions = Array.Empty<ActionJson>();
            public BindingJson[] bindings = Array.Empty<BindingJson>();
        }

        [Serializable]
        private sealed class ActionJson
        {
            public string name = "";
            public string type = "";
        }

        [Serializable]
        private sealed class BindingJson
        {
            public string path = "";
            public string action = "";
        }

        private async UniTask StartAsync(bool locked)
        {
            SetupParentWithMixedChildren("InGameSession", "PlayerScene", InGameMenuInput.MenuIdentity, "Other");
            _rig = await MenuInputRig.CreateAsync(Director, locked);
        }

        private void AssertHeld()
        {
            Assert.That(_rig.Input.IsHolding, Is.True);
            Assert.That(_rig.Manager.ActiveMap, Is.EqualTo(InputControlMap.UI));
            Assert.That(_rig.Flight.InputEnabled, Is.False);
            Assert.That(_rig.Flight.CursorLocked, Is.False);
            Assert.That(_rig.Flight.Resumes, Is.Empty);
        }

        private void AssertRestored(bool locked)
        {
            Assert.That(_rig.Manager.ActiveMap, Is.EqualTo(InputControlMap.Player));
            Assert.That(_rig.Flight.InputEnabled, Is.True);
            Assert.That(_rig.Flight.CursorLocked, Is.EqualTo(locked));
            Assert.That(_rig.Flight.Resumes, Is.EqualTo(new[] { locked }));
        }

        internal static async UniTask WaitUntilAsync(Func<bool> condition)
        {
            for (var frame = 0; frame < 120; frame++)
            {
                if (condition())
                {
                    return;
                }

                await UniTask.Yield();
            }

            Assert.Fail("not reached within 120 frames");
        }
    }

    /// <summary>Director の実個体の上に、手で進める入力と飛行の代役を載せた、開く側の一式。</summary>
    internal sealed class MenuInputRig : IDisposable
    {
        private readonly LevelReader _reader = new();
        private int _frame;

        private MenuInputRig(SceneDirector director, ISceneInstance session, bool locked)
        {
            Session = session;
            Scenes = new MenuScenes(director);
            Flight = new FakeFlight { InputEnabled = true, CursorLocked = locked };
            Manager = new InputManager(
                _reader,
                new[]
                {
                    new InputActionSlot(0, InputControlMap.Player, InputActionValueKind.Button, InGameMenuInput.MenuActionName),
                    new InputActionSlot(1, InputControlMap.UI, InputActionValueKind.Button, "Cancel"),
                },
                Maps);
            Input = new InGameMenuInput(
                Manager, Scenes, ((IScenes)director).Find("PlayerScene")!, session, Flight, NullLogger.Instance, () => _frame);
        }

        internal ISceneInstance Session { get; }

        internal MenuScenes Scenes { get; }

        internal FakeFlight Flight { get; }

        internal RecordingMaps Maps { get; } = new();

        internal InputManager Manager { get; }

        internal InGameMenuInput Input { get; }

        internal static async UniTask<MenuInputRig> CreateAsync(SceneDirector director, bool locked)
            => new(director, await ((IScenes)director).Add("InGameSession"), locked);

        /// <summary>1 frame 進める。採取してから読む（製品の実行順と同じ）。</summary>
        internal void Step(float menu)
        {
            _frame++;
            _reader.Menu = menu;
            Manager.Sample();
            Input.OnElementUpdate(default);
        }

        /// <summary>受け付けの状態を渡し、離してから押す。</summary>
        internal void Press()
        {
            Step(0f);
            Step(0f);
            Step(1f);
        }

        public void Dispose() => Input.Dispose();

        internal sealed class LevelReader : IInputDeviceReader
        {
            internal float Menu;

            public void Read(Span<InputActionValue> destination)
            {
                destination[0] = new InputActionValue(0, InputControlMap.Player, InputActionValueKind.Button, Menu, 0f);
                destination[1] = InputActionValue.Neutral(1, InputControlMap.UI, InputActionValueKind.Button);
            }
        }

        internal sealed class RecordingMaps : IInputMapControl
        {
            internal List<InputControlMap> Applied { get; } = new();

            internal int Disables { get; private set; }

            public void Apply(InputControlMap map) => Applied.Add(map);

            public void Disable() => Disables++;
        }

        internal sealed class FakeFlight : IMenuFlight
        {
            public bool InputEnabled { get; set; }

            public bool CursorLocked { get; set; }

            internal int Suspends { get; private set; }

            internal List<bool> Resumes { get; } = new();

            public void SuspendForMenu()
            {
                Suspends++;
                InputEnabled = false;
                CursorLocked = false;
            }

            public void ResumeFromMenu(bool cursorLocked)
            {
                Resumes.Add(cursorLocked);
                InputEnabled = true;
                CursorLocked = cursorLocked;
            }
        }

        /// <summary>実物の Director へ渡す。AddChild だけを差し替えられ、受理した個体を数える。</summary>
        internal sealed class MenuScenes : IScenes
        {
            private readonly IScenes _inner;

            internal MenuScenes(IScenes inner) => _inner = inner;

            internal Func<SceneRequest>? AddChildOverride { get; set; }

            internal List<ISceneInstance> Accepted { get; } = new();

            public SceneRequest AddChild(
                ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null)
            {
                var request = AddChildOverride != null ? AddChildOverride() : _inner.AddChild(parent, identity, ct, options);
                if (request.Instance != null) Accepted.Add(request.Instance);
                return request;
            }

            public SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null)
                => _inner.Add(identity, ct, options);

            public SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null)
                => _inner.Remove(scene, ct, options);

            public SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null)
                => _inner.Remove(identity, ct, options);

            public UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default)
                => _inner.RetryRelease(scene, ct);

            public ISceneInstance? Find(string identity) => _inner.Find(identity);

            public CancellationToken Closed => _inner.Closed;

            public Observable<SceneEvent> Events => _inner.Events;
        }
    }
}
