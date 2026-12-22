#nullable enable

using System;
using System.Diagnostics;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    internal enum SceneLoadOutcome { Completed, AlreadyActive, Joined, Canceled, Failed }
    internal enum SceneUnloadOutcome { Completed, Joined, NotManaged, AlreadyUnloading, AlreadyDeferred, CancelRequested, Deferred, Failed }

    internal sealed class SceneTelemetry : IScenePhaseObserver
    {
        private readonly string _identity;
        private readonly long _instanceSequence;
        private readonly long _directorObservationId;
        private readonly Action? _phaseAssembly;
        private readonly Action? _recordAssembly;

        internal SceneTelemetry(string identity, long instanceSequence, long directorObservationId,
            Action? phaseAssembly = null, Action? recordAssembly = null)
        {
            _identity = identity;
            _instanceSequence = instanceSequence;
            _directorObservationId = directorObservationId;
            _phaseAssembly = phaseAssembly;
            _recordAssembly = recordAssembly;
        }

        public void OnPhaseEnded(SceneState state, long elapsedTicks, SceneState? nextState)
        {
            if (AppTelemetry.Level != TelemetryLevel.Verbose)
                return;

            _phaseAssembly?.Invoke();
            var stableAt = state == SceneState.Initializing && nextState == SceneState.Stable
                ? ObservationMicroseconds() : (long?)null;
            var elapsedMs = elapsedTicks * 1000.0 / Stopwatch.Frequency;
            var end = DateTime.UtcNow.Ticks;
            Write(TelemetryStartType.ScenePhase, _identity, state.ToString(), elapsedMs,
                end - (long)(elapsedMs * TimeSpan.TicksPerMillisecond), end, true, TelemetryLevel.Verbose, _instanceSequence,
                stableAt.HasValue
                    ? TelemetryPayload.ForStableBoundary(_identity, _instanceSequence, _directorObservationId, stableAt.Value)
                    : (TelemetryPayload?)null, _recordAssembly);
        }

        internal static bool CanBuildSpan(TelemetrySpan? span, bool success)
        {
            if (!span.HasValue)
                return false;
            if (AppTelemetry.IsEnabled)
                return true;

            // FinishSpan clears the current context before filtering the record. No observation
            // metadata is needed to close a span that was started before telemetry was switched off.
            AppTelemetry.FinishSpan(span, default, success);
            return false;
        }

        internal static long ObservationMicroseconds()
        {
            var ticks = Stopwatch.GetTimestamp();
            return ticks / Stopwatch.Frequency * 1_000_000 + ticks % Stopwatch.Frequency * 1_000_000 / Stopwatch.Frequency;
        }

        internal static void Write(TelemetryStartType name, string identity, string stage,
            double elapsedMs, long startTicks, long endTicks, bool success, TelemetryLevel level, long instanceSequence = 0,
            TelemetryPayload? payload = null, Action? recordAssembly = null)
        {
            if (!AppTelemetry.IsEnabled)
                return;

            recordAssembly?.Invoke();
            var record = new TelemetryRecord(
                AppTelemetry.GenerateId(), AppTelemetry.GenerateId(), -1, name,
                startTicks, endTicks, elapsedMs, success, null, level,
                new Metadata(sceneFrom: -1, sceneTo: -1),
                payload: payload ?? TelemetryPayload.ForLifecycle(identity, stage).WithInstanceSequence(instanceSequence));
            AppTelemetry.WriteRecord(record);
        }
    }
}
