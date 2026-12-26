#nullable enable

using System;
using System.Diagnostics;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.Telemetry
{
    internal static class LoadProbeTelemetry
    {
        internal readonly struct Point
        {
            internal readonly string SessionId;
            internal readonly long Microseconds;
            internal readonly long UtcTicks;
            internal readonly int? Frame;

            internal Point(string sessionId, long microseconds, long utcTicks, int? frame)
            {
                SessionId = sessionId;
                Microseconds = microseconds;
                UtcTicks = utcTicks;
                Frame = frame;
            }
        }

        private static readonly object s_gate = new();
        private static string s_session = string.Empty;
        private static long s_sequence;

        internal static long ObservationMicroseconds()
        {
            var ticks = Stopwatch.GetTimestamp();
            return ticks / Stopwatch.Frequency * 1_000_000 + ticks % Stopwatch.Frequency * 1_000_000 / Stopwatch.Frequency;
        }

        internal static Point Capture()
        {
            var session = UnitySessionCorrelationContext.SessionId;
            var microseconds = ObservationMicroseconds();
            var utcTicks = DateTime.UtcNow.Ticks;
            return new Point(session, microseconds, utcTicks, CaptureFrame());
        }

        internal static int? CaptureFrame()
        {
            try { return UnityPlayerLoopFrameObservation.TryGetCurrentFrame(); }
            catch
            {
                // A frame provider can fail during a lifetime transition. Keep the frame missing.
                return null;
            }
        }

        internal static void Write(TelemetryStartType name, string? identity, string stage, bool success,
            in Point start, in Point end, in LoadProbeFields fields, long? directorObservationId = null,
            long instanceSequence = 0)
        {
            try
            {
                if (!AppTelemetry.IsEnabled || start.SessionId != end.SessionId)
                    return;
                string session;
                long sequence;
                lock (s_gate)
                {
                    session = UnitySessionCorrelationContext.SessionId;
                    if (session != start.SessionId)
                        return;
                    if (session != s_session)
                    {
                        s_session = session;
                        s_sequence = 0;
                    }
                    sequence = ++s_sequence;
                }

                var values = new LoadProbeFields(sequence, fields.QueueMicroseconds,
                    fields.NativeStartMicroseconds, fields.NativeMicroseconds, fields.GateClosedUpdates,
                    fields.ActivatedCount, fields.LoadingAfterRemovalMicroseconds);
                var payload = TelemetryPayload.ForLoadProbe(identity, stage, values, end.Microseconds,
                    directorObservationId, instanceSequence);
                var record = new TelemetryRecord(AppTelemetry.GenerateId(), AppTelemetry.GenerateId(), -1, name,
                    start.UtcTicks, end.UtcTicks, (end.Microseconds - start.Microseconds) / 1000.0, success,
                    null, TelemetryLevel.Summary, new Metadata(sceneFrom: -1, sceneTo: -1),
                    sessionId: session, producerSequence: UnitySessionCorrelationContext.NextProducerSequence(),
                    unityFrameAtStart: start.Frame, unityFrameAtEnd: end.Frame, payload: payload);
                AppTelemetry.WriteRecord(record);
            }
            catch
            {
                // Observation must not change the lifetime or result of the measured operation.
            }
        }
    }
}
