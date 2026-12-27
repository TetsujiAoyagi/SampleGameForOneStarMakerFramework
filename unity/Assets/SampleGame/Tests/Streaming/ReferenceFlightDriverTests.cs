#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using OneStarMaker.Foundation.UpdateSystem;
using SampleGame.InGame.Player;
using SampleGame.InGame.Streaming;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 駆動役の周回・入力の占有と返却・借りた口の手放し・記録の順を固定する。時間は渡す delta だけで進める。
    /// </summary>
    [TestFixture]
    public sealed class ReferenceFlightDriverTests
    {
        private const float Step = 0.1f;

        private static readonly string[] s_lapEvents =
        {
            "phase:fill", "phase:approach", "phase:cross", "phase:boost", "phase:teleport", "phase:still",
            "phase:leave", "phase:rest", "lap-end",
        };

        private Harness _harness = null!;

        [SetUp]
        public void SetUp() => _harness = new Harness(laps: 2);

        [Test]
        public void TwoLaps_AreRecordedInOrder_AndEndAtTheTitle()
        {
            _harness.OfferTitle();
            _harness.Tick(5.2f);
            for (var lap = 1; lap <= 2; lap++)
            {
                Assert.That(_harness.StartRequests, Is.EqualTo(lap));
                _harness.CloseTitle();
                var rig = _harness.EnterInGame();
                _harness.TickUntil(() => rig.LeaveRequests == 1);
                _harness.LeaveInGame();
                _harness.OfferTitle();
                _harness.Tick(5.3f);
            }

            _harness.Tick(30f);

            Assert.That(_harness.Log.Events, Is.EqualTo(
                new[] { "start" }.Concat(s_lapEvents).Concat(s_lapEvents).Append("complete")));
            Assert.That(_harness.StartRequests, Is.EqualTo(2), "決めた周回の後に開始を要求しない");
            Assert.That(_harness.Log.Errors, Is.Empty);
        }

        [Test]
        public void Start_WaitsForTheRestAtTheTitle()
        {
            _harness.Tick(20f);
            Assert.That(_harness.StartRequests, Is.Zero, "Title が口を渡す前に時間を進めない");

            _harness.OfferTitle();
            _harness.Tick(4.8f);
            Assert.That(_harness.StartRequests, Is.Zero);
            Assert.That(_harness.Log.Events, Is.Empty);

            _harness.Tick(0.4f);
            Assert.That(_harness.StartRequests, Is.EqualTo(1));
            Assert.That(_harness.Log.Lines.Single(), Does.Contain("laps=2").And.Contain("level=").And.Contain("profiler=True"));
        }

        [Test]
        public void Attach_TurnsInputOffBeforeReturning()
        {
            var rig = _harness.FlyToInGame();

            Assert.That(rig.InputEnabled, Is.False);
        }

        [Test]
        public void Cross_MovesTheRigAlongTheRoute()
        {
            var rig = _harness.FlyToInGame();
            _harness.TickUntil(() => _harness.Log.Events.Contains("phase:cross"));
            var start = rig.Position;

            _harness.Tick(10f);

            Assert.That(start.x, Is.EqualTo(125f).Within(5f));
            Assert.That(rig.Position.x - start.x, Is.EqualTo(420f).Within(5f));
        }

        [Test]
        public void PhaseLines_CarryTheActualRigPosition()
        {
            _harness.FlyToInGame();
            _harness.TickUntil(() => _harness.Log.Events.Contains("phase:still"));

            Assert.That(_harness.Log.LineOf("phase:boost"), Does.Contain("x=2125.00 y=28.00 z=750.00"));
            Assert.That(_harness.Log.LineOf("phase:teleport"), Does.Contain("x=2125.00 y=28.00 z=125.00"));
            Assert.That(_harness.Log.LineOf("phase:still"), Does.Contain("x=125.00 y=28.00 z=1125.00"));
        }

        [Test]
        public void LongFrame_DoesNotSkipAPhaseLine()
        {
            var rig = _harness.FlyToInGame();
            _harness.TickOnce(0f);

            _harness.TickOnce(500f);

            Assert.That(rig.LeaveRequests, Is.EqualTo(1));
            Assert.That(_harness.Log.Events, Is.EqualTo(new[] { "start" }.Concat(s_lapEvents.Take(7))));
        }

        [Test]
        public void Leave_ReturnsInput_ThenRequestsLeave_AndStopsMoving()
        {
            var rig = _harness.FlyToInGame();
            var inputAtRequest = false;
            rig.OnLeave = () => inputAtRequest = rig.InputEnabled;
            _harness.TickUntil(() => rig.LeaveRequests == 1);
            var touches = rig.Touches;

            _harness.Tick(3f);

            Assert.That(inputAtRequest, Is.True);
            Assert.That(rig.Touches, Is.EqualTo(touches));
            Assert.That(rig.LeaveRequests, Is.EqualTo(1));
        }

        [Test]
        public void RigWithdrawnInFlight_IsNeverTouchedAgain_AndIsRecordedAsFailure()
        {
            var rig = _harness.FlyToInGame();
            _harness.Tick(12f);
            var touches = rig.Touches;

            _harness.LeaveInGame();
            _harness.OfferTitle();
            _harness.Tick(200f);

            Assert.That(rig.Touches, Is.EqualTo(touches));
            Assert.That(rig.LeaveRequests, Is.Zero);
            Assert.That(_harness.StartRequests, Is.EqualTo(1), "失敗の後は次の周を始めない");
            Assert.That(_harness.Log.Errors.Single(), Does.Contain("event=failure"));
        }

        [Test]
        public void DestroyedRig_IsNotTouched()
        {
            var rig = _harness.FlyToInGame();
            _harness.Tick(12f);
            var touches = rig.Touches;
            rig.Alive = false;

            _harness.Tick(5f);

            Assert.That(rig.Touches, Is.EqualTo(touches));
            Assert.That(_harness.Log.Errors.Single(), Does.Contain("event=failure"));
        }

        [Test]
        public void TeleportThrows_ReturnsInput_AndStops()
        {
            var rig = _harness.FlyToInGame();
            _harness.Tick(12f);
            rig.ThrowOnTeleport = true;

            Assert.DoesNotThrow(() => _harness.TickOnce(Step));
            rig.ThrowOnTeleport = false;
            var touches = rig.Touches;
            _harness.Tick(5f);

            Assert.That(rig.InputEnabled, Is.True);
            Assert.That(rig.Touches, Is.EqualTo(touches));
            Assert.That(_harness.Log.Errors.Single(), Does.Contain("event=failure").And.Contain("phase=approach"));
        }

        [Test]
        public void ClosedTitle_IsNotAskedToStart()
        {
            _harness.OfferTitle();
            _harness.Tick(3f);
            _harness.CloseTitle();

            _harness.Tick(20f);

            Assert.That(_harness.StartRequests, Is.Zero);
        }

        [Test]
        public void OldTitleClosingLate_DoesNotDropTheNewOffer()
        {
            var old = _harness.Driver.OfferStart(() => Assert.Fail("閉じた Title に開始を要求した"));
            _harness.OfferTitle();
            old.Dispose();

            _harness.Tick(5.2f);

            Assert.That(_harness.StartRequests, Is.EqualTo(1));
        }

        [Test]
        public void EnteringWithoutARequest_KeepsInputOn()
        {
            _harness.OfferTitle();
            _harness.Tick(1f);
            _harness.CloseTitle();

            var rig = _harness.EnterInGame();
            _harness.Tick(5f);

            Assert.That(rig.InputEnabled, Is.True);
            Assert.That(rig.Touches, Is.Zero);
            Assert.That(_harness.Log.Errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void Deactivate_StopsWithoutTouchingTheRig()
        {
            var rig = _harness.FlyToInGame();
            _harness.Tick(12f);
            var touches = rig.Touches;

            _harness.Driver.Deactivate();
            _harness.Tick(5f);
            _harness.LeaveInGame();

            Assert.That(rig.Touches, Is.EqualTo(touches));
            Assert.That(_harness.Log.Errors, Is.Empty);
        }

        private sealed class Harness
        {
            private IDisposable? _title;
            private IDisposable? _rig;
            private long _clock;

            internal Harness(int laps)
            {
                Driver = new ReferenceFlightDriver(Log, laps, profilerEnabled: true, () => ++_clock);
            }

            internal ReferenceFlightDriver Driver { get; }
            internal FlightLog Log { get; } = new();
            internal int StartRequests { get; private set; }

            internal void OfferTitle() => _title = Driver.OfferStart(() => StartRequests++);

            internal void CloseTitle() => _title!.Dispose();

            internal FakeRig EnterInGame()
            {
                // PlayerWorldReadySequence の後なので、入力は ON で渡る。
                var rig = new FakeRig();
                _rig = Driver.AttachRig(rig, () => rig.Alive, rig.RequestLeave);
                return rig;
            }

            internal void LeaveInGame() => _rig!.Dispose();

            internal FakeRig FlyToInGame()
            {
                OfferTitle();
                Tick(5.2f);
                CloseTitle();
                return EnterInGame();
            }

            internal void TickOnce(float delta)
                => Driver.OnElementUpdate(new UpdateFrameContext(0, 0f, delta, 0f, false));

            internal void Tick(float seconds)
            {
                for (var i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
                {
                    TickOnce(Step);
                }
            }

            internal void TickUntil(Func<bool> reached)
            {
                for (var i = 0; i < 3000 && !reached(); i++)
                {
                    TickOnce(Step);
                }

                Assert.That(reached(), Is.True, "300 秒ぶん進めても達しない");
            }
        }

        private sealed class FakeRig : IPlayerReadyActor
        {
            private bool _inputEnabled = true;

            internal bool Alive { get; set; } = true;
            internal bool ThrowOnTeleport { get; set; }
            internal int Touches { get; private set; }
            internal int LeaveRequests { get; private set; }
            internal Action? OnLeave { get; set; }

            public Vector3 Position { get; private set; }

            public bool InputEnabled
            {
                get => _inputEnabled;
                set
                {
                    Touches++;
                    _inputEnabled = value;
                }
            }

            internal void RequestLeave()
            {
                LeaveRequests++;
                OnLeave?.Invoke();
            }

            public void Teleport(Vector3 worldPosition, Vector3 lookForward)
            {
                if (ThrowOnTeleport)
                {
                    throw new InvalidOperationException("teleport failed");
                }

                Touches++;
                Position = worldPosition;
            }
        }

        private sealed class FlightLog : ILogger<ReferenceFlightDriver>
        {
            internal List<string> Lines { get; } = new();
            internal List<string> Errors { get; } = new();
            internal IEnumerable<string> Events => Lines.Select(EventOf);

            internal string LineOf(string name) => Lines.Single(line => EventOf(line) == name);

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
                => (logLevel >= LogLevel.Error ? Errors : Lines).Add(formatter(state, exception));

            private static string EventOf(string line)
            {
                var name = Value(line, "event");
                return name == "phase" ? "phase:" + Value(line, "phase") : name;
            }

            private static string Value(string line, string key)
                => line.Split(' ').Single(part => part.StartsWith(key + "=", StringComparison.Ordinal)).Substring(key.Length + 1);
        }
    }
}
