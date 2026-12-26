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
        private readonly Func<LoadProbeTelemetry.Point> _capture;
        private readonly Func<long> _now;
        private long? _queue;
        private long? _nativeStart;
        private long? _native;
        private bool _completed;

        internal ContentSceneLoadProbe(in LoadProbeTelemetry.Point start)
            : this(start, LoadProbeTelemetry.Capture, LoadProbeTelemetry.ObservationMicroseconds) { }

        internal ContentSceneLoadProbe(in LoadProbeTelemetry.Point start,
            Func<LoadProbeTelemetry.Point> capture, Func<long> now)
        {
            _start = start;
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _now = now ?? throw new ArgumentNullException(nameof(now));
        }

        internal void GateAcquired(long acquiredAt) => _queue = acquiredAt - _start.Microseconds;
        internal void GateAcquired() => GateAcquired(_now());
        internal void NativeStarted(long at) => _nativeStart = at;
        internal void NativeStarted() => NativeStarted(_now());
        internal void NativeEnded(long at) => _native = _nativeStart.HasValue ? at - _nativeStart.Value : null;
        internal void NativeEnded() => NativeEnded(_now());

        internal void Complete(string? identity, string stage, bool success)
            => Complete(identity, stage, success, _capture());

        internal void Complete(string? identity, string stage, bool success, in LoadProbeTelemetry.Point end)
        {
            if (_completed) return;
            _completed = true;
            var fields = new LoadProbeFields(queueMicroseconds: _queue,
                nativeStartMicroseconds: _nativeStart, nativeMicroseconds: _native);
            LoadProbeTelemetry.Write(TelemetryStartType.ContentSceneLoad, identity, stage, success, _start, end, fields);
        }
    }
}
