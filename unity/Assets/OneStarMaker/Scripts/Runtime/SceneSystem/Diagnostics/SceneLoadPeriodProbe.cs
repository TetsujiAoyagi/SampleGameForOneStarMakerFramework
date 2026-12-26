#nullable enable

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
        private LoadProbeTelemetry.Point? _closing;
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

        internal void Closing(in LoadProbeTelemetry.Point closing)
        {
            if (_start.HasValue && !_closing.HasValue) _closing = closing;
        }

        internal void Complete(bool stable, bool failureCleanup, in LoadProbeTelemetry.Point end)
        {
            if (_finished || !_start.HasValue) return;
            _finished = true;
            var removed = _closing.HasValue;
            var stage = ClassifyStage(removed, stable, failureCleanup);
            var afterRemoval = removed && !failureCleanup ? ElapsedAfterRemoval(_closing!.Value.Microseconds, end.Microseconds) : (long?)null;
            var fields = new LoadProbeFields(loadingAfterRemovalMicroseconds: afterRemoval);
            LoadProbeTelemetry.Write(TelemetryStartType.SceneLoadPeriod, _identity, stage,
                stage == "Stable" || stage == "RemovedStable",
                _start.Value, end, fields, _directorObservationId, _instanceSequence);
        }

        internal static string ClassifyStage(bool removed, bool stable, bool failureCleanup)
            => failureCleanup || (!removed && !stable) ? "Failed"
                : removed ? (stable ? "RemovedStable" : "RemovedStopped") : "Stable";

        internal static long ElapsedAfterRemoval(long closingMicroseconds, long endMicroseconds)
            => endMicroseconds - closingMicroseconds;
    }
}
