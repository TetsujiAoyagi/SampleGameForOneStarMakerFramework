#nullable enable

using System;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Foundation.UpdateSystem;
using SampleGame.InGame.Streaming;
using ZLogger;

namespace SampleGame.InGame.Player
{
    /// <summary>
    /// 決めた経路の飛行を、通常の Title → InGame → Title の遷移の上で繰り返し、区間の始まりを log に残す。
    /// 時刻の判断と要求だけを持ち、開始は TitleScene、退出は PlayerScene が実行する。
    /// </summary>
    /// <remarks>
    /// App の寿命で 1 つ。Scene から借りる口（開始の要求、rig）は、返された <see cref="IDisposable"/> を Scene が
    /// 閉じる時に手放した後は二度と触れない。Update の実行は要素の例外を捕まえないので、失敗は自分の中で閉じる。
    /// </remarks>
    public sealed class ReferenceFlightDriver : IUpdateElement
    {
        private const double RestSeconds = 5d;

        private enum State
        {
            /// <summary>Title で休止している（Title が開始の口を渡すまでは時間を進めない）。</summary>
            Resting,

            /// <summary>開始を要求し、rig を待っている。</summary>
            Entering,
            Flying,

            /// <summary>退出を要求し、Title を待っている。</summary>
            Leaving,
            Ended,
        }

        private readonly ILogger<ReferenceFlightDriver> _logger;
        private readonly int _laps;
        private readonly bool _profilerEnabled;
        private readonly Func<long> _observationMicroseconds;

        private State _state = State.Resting;
        private StartOffer? _startOffer;
        private RigLease? _rig;
        private int _lap;
        private int _leg;
        private double _elapsed;
        private string _phase = "none";

        public ReferenceFlightDriver(ILogger<ReferenceFlightDriver> logger, int laps, bool profilerEnabled)
            : this(logger, laps, profilerEnabled, ReadObservationMicroseconds)
        {
        }

        internal ReferenceFlightDriver(
            ILogger<ReferenceFlightDriver> logger, int laps, bool profilerEnabled, Func<long> observationMicroseconds)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _laps = laps > 0 ? laps : throw new ArgumentOutOfRangeException(nameof(laps));
            _profilerEnabled = profilerEnabled;
            _observationMicroseconds = observationMicroseconds;
        }

        /// <summary>Title が、開始を受け付けられるようになった時に渡す。戻り値は受付を閉じる時に Dispose する。</summary>
        public IDisposable OfferStart(Action requestStart)
        {
            var offer = new StartOffer(this, requestStart);
            _startOffer = offer;
            return offer;
        }

        /// <summary>
        /// 入場の終わった rig を渡す。戻る前に入力を OFF にする。戻り値は撤去の始めに Dispose する。
        /// </summary>
        /// <param name="isAlive">rig が Unity の object として生きているか。interface の null 比較は破棄を見分けない。</param>
        internal IDisposable AttachRig(IPlayerReadyActor rig, Func<bool> isAlive, Action requestLeave)
        {
            var lease = new RigLease(this, rig, isAlive, requestLeave);
            if (_state == State.Ended)
            {
                return lease;
            }

            if (_state != State.Entering)
            {
                Fail("entered without a request", null);
                return lease;
            }

            _rig = lease;
            _state = State.Flying;
            _elapsed = 0d;
            _leg = -1;
            try
            {
                rig.InputEnabled = false;
            }
            catch (Exception exception)
            {
                Fail("attach", exception);
            }

            return lease;
        }

        /// <summary>以後の Update と受け渡しを無効にする。App の終わりでは rig の撤去が先に始まっているので触れない。</summary>
        public void Deactivate()
        {
            _state = State.Ended;
            _startOffer = null;
            _rig = null;
        }

        public void OnElementStart()
        {
        }

        public void OnElementUpdate(in UpdateFrameContext context)
        {
            try
            {
                switch (_state)
                {
                    case State.Leaving when _startOffer != null:
                        _state = State.Resting;
                        _elapsed = 0d;
                        _phase = "rest";
                        _logger.ZLogInformation($"[ReferenceFlight] event=phase route={ReferenceFlightRoute.Version} lap={_lap} phase={_phase} observationUs={_observationMicroseconds()} frame={CurrentFrame()} nativeBytes={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} managedBytes={GC.GetTotalMemory(false)}");
                        break;
                    case State.Resting when _startOffer != null:
                        _elapsed += context.UnscaledDeltaTime;
                        if (_elapsed >= RestSeconds)
                        {
                            FinishRest(_startOffer);
                        }

                        break;
                    case State.Flying when _rig != null:
                        Fly(_rig, context.UnscaledDeltaTime);
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail("update", exception);
            }
        }

        public void OnElementLateUpdate(in UpdateFrameContext context)
        {
        }

        private void FinishRest(StartOffer offer)
        {
            if (_lap == 0)
            {
                _logger.ZLogInformation($"[ReferenceFlight] event=start route={ReferenceFlightRoute.Version} laps={_laps} level={AppTelemetry.Level} profiler={_profilerEnabled} observationUs={_observationMicroseconds()} frame={CurrentFrame()}");
            }
            else
            {
                _logger.ZLogInformation($"[ReferenceFlight] event=lap-end route={ReferenceFlightRoute.Version} lap={_lap} observationUs={_observationMicroseconds()} frame={CurrentFrame()}");
            }

            if (_lap == _laps)
            {
                _state = State.Ended;
                _logger.ZLogInformation($"[ReferenceFlight] event=complete route={ReferenceFlightRoute.Version} laps={_laps} observationUs={_observationMicroseconds()} frame={CurrentFrame()}");
                return;
            }

            _lap++;
            _state = State.Entering;
            _phase = "enter";
            offer.RequestStart();
        }

        private void Fly(RigLease rig, float unscaledDeltaTime)
        {
            if (!rig.IsAlive())
            {
                Fail("rig was destroyed", null);
                return;
            }

            // 渡された frame を時刻 0 とし、入場の処理で伸びた frame の時間を飛行に数えない。
            if (_leg >= 0)
            {
                _elapsed += unscaledDeltaTime;
            }

            var leg = ReferenceFlightRoute.FindLeg(_elapsed, out var secondsInLeg);
            while (_leg < leg)
            {
                _leg++;
                if (_leg == ReferenceFlightRoute.LegCount)
                {
                    Leave(rig);
                    return;
                }

                // 長い frame が区間を跨いでも、始点へ動かしてから区間の行を書く。
                var entered = ReferenceFlightRoute.GetLeg(_leg);
                rig.Actor.Teleport(entered.Start, entered.Forward);
                LogRigPhase(entered.Name, rig.Actor);
            }

            var current = ReferenceFlightRoute.GetLeg(leg);
            rig.Actor.Teleport(current.PositionAt(secondsInLeg), current.Forward);
        }

        private void Leave(RigLease rig)
        {
            LogRigPhase("leave", rig.Actor);
            rig.Actor.InputEnabled = true;
            _rig = null;
            _state = State.Leaving;
            rig.RequestLeave();
        }

        private void LogRigPhase(string phase, IPlayerReadyActor rig)
        {
            _phase = phase;
            // Vector3 のまま渡すと App の log の JSON formatter が例外になり、行ごと落ちる。
            var position = rig.Position;
            _logger.ZLogInformation($"[ReferenceFlight] event=phase route={ReferenceFlightRoute.Version} lap={_lap} phase={phase} observationUs={_observationMicroseconds()} frame={CurrentFrame()} x={position.x:F2} y={position.y:F2} z={position.z:F2} nativeBytes={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} managedBytes={GC.GetTotalMemory(false)}");
        }

        private void Fail(string reason, Exception? exception)
        {
            var rig = _rig;
            Deactivate();
            try
            {
                if (rig != null && rig.IsAlive())
                {
                    rig.Actor.InputEnabled = true;
                }
            }
            catch (Exception restoreException)
            {
                exception = exception == null ? restoreException : new AggregateException(exception, restoreException);
            }

            _logger.ZLogError(exception, $"[ReferenceFlight] event=failure route={ReferenceFlightRoute.Version} lap={_lap} phase={_phase} observationUs={_observationMicroseconds()} frame={CurrentFrame()} reason={reason}");
        }

        private void Withdraw(StartOffer offer)
        {
            if (_startOffer == offer)
            {
                _startOffer = null;
            }
        }

        private void Withdraw(RigLease lease)
        {
            if (_rig != lease)
            {
                return;
            }

            // 撤去が始まっている。入力を返すためにも触れない。
            _rig = null;
            Fail("rig was withdrawn", null);
        }

        private static int CurrentFrame() => UnityPlayerLoopFrameObservation.TryGetCurrentFrame() ?? -1;

        /// <summary>telemetry の <c>observationMicroseconds</c> と同じ時計・同じ換算。行を区間へ割り当てる時に突き合わせる。</summary>
        private static long ReadObservationMicroseconds()
        {
            var ticks = Stopwatch.GetTimestamp();
            return ticks / Stopwatch.Frequency * 1_000_000L + ticks % Stopwatch.Frequency * 1_000_000L / Stopwatch.Frequency;
        }

        private sealed class StartOffer : IDisposable
        {
            private readonly ReferenceFlightDriver _owner;

            internal StartOffer(ReferenceFlightDriver owner, Action requestStart)
            {
                _owner = owner;
                RequestStart = requestStart;
            }

            internal Action RequestStart { get; }

            public void Dispose() => _owner.Withdraw(this);
        }

        private sealed class RigLease : IDisposable
        {
            private readonly ReferenceFlightDriver _owner;

            internal RigLease(ReferenceFlightDriver owner, IPlayerReadyActor actor, Func<bool> isAlive, Action requestLeave)
            {
                _owner = owner;
                Actor = actor;
                IsAlive = isAlive;
                RequestLeave = requestLeave;
            }

            internal IPlayerReadyActor Actor { get; }
            internal Func<bool> IsAlive { get; }
            internal Action RequestLeave { get; }

            public void Dispose() => _owner.Withdraw(this);
        }
    }
}
