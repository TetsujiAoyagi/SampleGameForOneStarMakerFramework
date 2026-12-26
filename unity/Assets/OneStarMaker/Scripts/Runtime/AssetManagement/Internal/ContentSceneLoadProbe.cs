#nullable enable

using System;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.Telemetry;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    internal sealed class ContentSceneLoadProbe
    {
        private readonly LoadProbeTelemetry.Point _start;
        private readonly Func<long> _now;
        private long? _queue;
        private long? _nativeStart;
        private long? _native;
        private bool _completed;
        private bool _missedBoundary;

        internal ContentSceneLoadProbe(in LoadProbeTelemetry.Point start)
            : this(start, LoadProbeTelemetry.ObservationMicroseconds) { }

        internal ContentSceneLoadProbe(in LoadProbeTelemetry.Point start, Func<long> now)
        {
            _start = start;
            _now = now ?? throw new ArgumentNullException(nameof(now));
        }

        internal void GateAcquired(long acquiredAt) => _queue = acquiredAt - _start.Microseconds;
        internal void GateAcquired()
        {
            if (TryObserveTime(out var time)) GateAcquired(time);
        }
        internal void NativeStarted(long at) => _nativeStart = at;
        internal void NativeStarted()
        {
            if (TryObserveTime(out var time)) NativeStarted(time);
        }
        internal void NativeEnded(long at) => _native = _nativeStart.HasValue ? at - _nativeStart.Value : null;
        internal void NativeEnded()
        {
            if (TryObserveTime(out var time)) NativeEnded(time);
        }

        private bool TryObserveTime(out long time)
        {
            if (AppTelemetry.IsEnabled)
            {
                time = _now();
                return true;
            }
            _missedBoundary = true;
            time = default;
            return false;
        }

        // Timestamp the end before releasing the semaphore. The registered frame provider runs after release.
        internal LoadProbeTelemetry.Point? CaptureEndTime() => !_missedBoundary && AppTelemetry.IsEnabled
            ? new LoadProbeTelemetry.Point(UnitySessionCorrelationContext.SessionId, _now(), DateTime.UtcNow.Ticks, null)
            : null;

        internal void Complete(string? identity, string stage, bool success, in LoadProbeTelemetry.Point end)
        {
            if (_completed || !AppTelemetry.IsEnabled) return;
            _completed = true;
            var fields = new LoadProbeFields(queueMicroseconds: _queue,
                nativeStartMicroseconds: _nativeStart, nativeMicroseconds: _native);
            var observedEnd = new LoadProbeTelemetry.Point(end.SessionId, end.Microseconds, end.UtcTicks,
                LoadProbeTelemetry.CaptureFrame());
            LoadProbeTelemetry.Write(TelemetryStartType.ContentSceneLoad, identity, stage, success, _start, observedEnd, fields);
        }
    }
}
