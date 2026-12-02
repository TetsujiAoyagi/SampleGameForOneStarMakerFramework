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

        internal SceneTelemetry(string identity) => _identity = identity;

        public void OnPhaseEnded(SceneState state, long elapsedTicks)
        {
            var elapsedMs = elapsedTicks * 1000.0 / Stopwatch.Frequency;
            var end = DateTime.UtcNow.Ticks;
            Write(TelemetryStartType.ScenePhase, _identity, state.ToString(), elapsedMs,
                end - (long)(elapsedMs * TimeSpan.TicksPerMillisecond), end, true, TelemetryLevel.Verbose);
        }

        internal static void Write(TelemetryStartType name, string identity, string stage,
            double elapsedMs, long startTicks, long endTicks, bool success, TelemetryLevel level)
        {
            var record = new TelemetryRecord(
                AppTelemetry.GenerateId(), AppTelemetry.GenerateId(), -1, name,
                startTicks, endTicks, elapsedMs, success, null, level,
                new Metadata(sceneFrom: -1, sceneTo: -1),
                payload: TelemetryPayload.ForLifecycle(identity, stage));
            AppTelemetry.WriteRecord(record);
        }
    }
}
