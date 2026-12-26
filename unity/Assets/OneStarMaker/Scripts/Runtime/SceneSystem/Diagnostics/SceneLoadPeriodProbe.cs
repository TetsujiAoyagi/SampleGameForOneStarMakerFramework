#nullable enable

using System;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    internal sealed class SceneLoadPeriodProbe
    {
        private readonly string _identity;
        private readonly long _instanceSequence;
        private readonly long _directorObservationId;
        private LoadProbeTelemetry.Point? _start;
        private long? _closing;
        private bool _failureCleanup;
        private bool _finished;

        internal SceneLoadPeriodProbe(string identity, long instanceSequence, long directorObservationId)
        {
            _identity = identity;
            _instanceSequence = instanceSequence;
            _directorObservationId = directorObservationId;
        }

        internal bool HasStarted => _start.HasValue;

        internal void Start(in LoadProbeTelemetry.Point start)
        {
            if (!_start.HasValue) _start = start;
        }

        internal void Closing(bool failureCleanup, long microseconds)
        {
            if (_closing.HasValue) return;
            _closing = microseconds;
            _failureCleanup = failureCleanup;
        }

        internal void Complete(bool stable, in LoadProbeTelemetry.Point end)
        {
            if (_finished || !_start.HasValue) return;
            _finished = true;
            var removed = _closing.HasValue && !_failureCleanup;
            var stage = _failureCleanup || (!removed && !stable) ? "Failed"
                : removed ? (stable ? "RemovedStable" : "RemovedStopped") : "Stable";
            var afterRemoval = removed ? end.Microseconds - Math.Max(_closing!.Value, _start.Value.Microseconds) : (long?)null;
            var fields = new LoadProbeFields(loadingAfterRemovalMicroseconds: afterRemoval);
            LoadProbeTelemetry.Write(TelemetryStartType.SceneLoadPeriod, _identity, stage,
                stage == "Stable" || stage == "RemovedStable",
                _start.Value, end, fields, _directorObservationId, _instanceSequence);
        }

    }
}
