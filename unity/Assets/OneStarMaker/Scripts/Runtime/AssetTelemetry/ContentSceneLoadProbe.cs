#nullable enable

using System;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.Telemetry;

namespace OneStarMaker.Runtime.AssetTelemetry
{
    internal sealed class ContentSceneLoadProbe : IContentSceneLoadObservation
    {
        private readonly LoadProbeTelemetry.Point _start;
        private readonly Func<long> _now;
        private long? _queue;
        private long? _nativeStart;
        private long? _native;
        private bool _completed;
        private bool _missedBoundary;
        private LoadProbeTelemetry.Point? _end;

        internal ContentSceneLoadProbe(in LoadProbeTelemetry.Point start, Func<long> now)
        {
            _start = start;
            _now = now ?? throw new ArgumentNullException(nameof(now));
        }

        public void GateAcquired()
        {
            if (TryObserveTime(out var time)) _queue = time - _start.Microseconds;
        }

        public void NativeStarted()
        {
            if (TryObserveTime(out var time)) _nativeStart = time;
        }

        public void NativeEnded()
        {
            if (TryObserveTime(out var time)) _native = _nativeStart.HasValue ? time - _nativeStart.Value : null;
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
        public void Ended() => _end = !_missedBoundary && AppTelemetry.IsEnabled
            ? new LoadProbeTelemetry.Point(UnitySessionCorrelationContext.SessionId, _now(), DateTime.UtcNow.Ticks, null)
            : null;

        public void Completed(string sceneIdentity, ContentSceneLoadOutcome outcome)
        {
            if (_completed || !_end.HasValue || !AppTelemetry.IsEnabled) return;
            _completed = true;
            var end = _end.Value;
            // stage の文字列は保存済みの記録と読み手の契約なので、enum の名前から作らない。
            var (stage, success) = outcome switch
            {
                ContentSceneLoadOutcome.Completed => ("Completed", true),
                ContentSceneLoadOutcome.AlreadyLoaded => ("AlreadyLoaded", true),
                ContentSceneLoadOutcome.Canceled => ("Canceled", false),
                _ => ("Failed", false),
            };
            var fields = new LoadProbeFields(queueMicroseconds: _queue,
                nativeStartMicroseconds: _nativeStart, nativeMicroseconds: _native);
            var observedEnd = new LoadProbeTelemetry.Point(end.SessionId, end.Microseconds, end.UtcTicks,
                LoadProbeTelemetry.CaptureFrame());
            LoadProbeTelemetry.Write(TelemetryStartType.ContentSceneLoad, sceneIdentity, stage, success, _start, observedEnd, fields);
        }
    }
}
