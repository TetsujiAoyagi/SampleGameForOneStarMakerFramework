#nullable enable

using System;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.Streaming
{
    internal enum StreamingAddEnd
    {
        Unknown,
        GateRejected,
        Completed,
        Canceled,
        RemovedBeforeReady,
        ParentRemoved,
        Failed,
        Rejected,
    }

    // Only Verbose attempts need this value state across the existing await. In particular,
    // the typed outcome callback never publishes a row before the controller frees its slot.
    internal sealed class StreamingAttempt
    {
        internal StreamingAttempt(StreamingObservations owner, string session, long trace, long tick, string identity, bool add)
        {
            Owner = owner;
            Session = session;
            Trace = trace;
            Tick = tick;
            Identity = identity;
            IsAdd = add;
            Span = AppTelemetry.GenerateId();
        }

        /// <summary>この要求の行を書く者。要求が個体に結ばれた時（やり直しを待った後の事も在る）に、backend が知らせる。</summary>
        internal StreamingObservations Owner { get; }
        internal string Session { get; }
        internal long Trace { get; }
        internal long Tick { get; }
        internal string Identity { get; }
        internal bool IsAdd { get; }
        internal long Span { get; }
        internal long DirectorObservationId { get; set; }
        internal long InstanceSequence { get; set; }
        internal StreamingAddEnd? Outcome { get; set; }
    }

    internal static class StreamingTelemetry
    {
        private static readonly object SequenceGate = new();
        private static string? s_session;
        private static long s_sequence;

        internal static long NextDetailSequence(string session)
        {
            lock (SequenceGate)
            {
                if (!string.Equals(s_session, session, StringComparison.Ordinal))
                {
                    s_session = session;
                    s_sequence = 0;
                }
                return ++s_sequence;
            }
        }

        internal static TelemetryRecord Create(string session, long trace, TelemetryLevel level,
            in TelemetryPayload payload, long? span = null, long parent = -1, bool success = true)
        {
            var utc = DateTime.UtcNow.Ticks;
            return new TelemetryRecord(trace, span ?? AppTelemetry.GenerateId(), parent,
                TelemetryStartType.StreamingStats, utc, utc, 0, success, null, level,
                new Metadata(sceneFrom: -1, sceneTo: -1), sessionId: session,
                kind: level == TelemetryLevel.Summary ? TelemetryKind.Sample : TelemetryKind.Event,
                payload: payload);
        }

        internal static void Write(in TelemetryRecord record)
        {
            // AppTelemetry enriches uncorrelated records. Drop stale rows before that entry point
            // can associate them with a different Play session.
            if (record.Level < AppTelemetry.Level ||
                !string.Equals(record.SessionId, UnitySessionCorrelationContext.SessionId, StringComparison.Ordinal))
                return;

            AppTelemetry.WriteRecord(record);
        }
    }
}
