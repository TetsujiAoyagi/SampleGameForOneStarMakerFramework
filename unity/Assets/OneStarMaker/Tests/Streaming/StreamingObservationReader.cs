#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Tests.Streaming
{
    // The reference reader has no Controller, backend, clock, or scenario oracle input.
    internal static class StreamingObservationReader
    {
        private static bool AtStage(TelemetryRecord row, string stage) =>
            row.Name == TelemetryStartType.StreamingStats && row.Payload.Stage == stage;

        internal static bool? WaitingForSlot(IReadOnlyList<TelemetryRecord> rows, string identity, long tick)
        {
            var state = rows.SingleOrDefault(r => AtStage(r, "Candidate")
                && r.Payload.StreamingStats.Tick == tick && r.Payload.TargetIdentity == identity);
            var flags = state.Payload.StreamingStats;
            if (flags.Desired != true || flags.ReportedResident != false || flags.AddPending != false || flags.RemovePending != false)
                return null;
            if (!rows.Any(r => AtStage(r, "TickEnd") && r.TraceId == state.TraceId && r.Payload.StreamingStats.Tick == tick))
                return null;
            return !rows.Any(r => AtStage(r, "AddIssued") && r.TraceId == state.TraceId
                && r.Payload.StreamingStats.Tick == tick && r.Payload.TargetIdentity == identity);
        }

        private static IEnumerable<(long time, bool? desired, bool? retained, bool first)> ReadPolicy(
            IReadOnlyList<TelemetryRecord> rows, string identity, string session, long trace)
        {
            var sequence = rows.Where(r => r.SessionId == session && r.Payload.StreamingStats.DetailSequence.HasValue)
                .Select(r => r.Payload.StreamingStats.DetailSequence!.Value).ToHashSet();
            var ticks = rows.Where(r => r.SessionId == session && r.TraceId == trace
                    && (AtStage(r, "Candidate") || AtStage(r, "TickEnd") || AtStage(r, "AddIssued") || AtStage(r, "RemoveIssued")))
                .GroupBy(r => r.Payload.StreamingStats.Tick).OrderBy(g => g.Key);
            long? previousEnd = null;
            long? previousTick = null;
            bool? desired = null;
            bool? retained = null;
            foreach (var tick in ticks)
            {
                var end = tick.SingleOrDefault(r => AtStage(r, "TickEnd"));
                var tail = end.Payload.StreamingStats;
                var firstSequence = tick.Min(r => r.Payload.StreamingStats.DetailSequence!.Value);
                var firstInRange = previousEnd.HasValue ? previousEnd.Value + 1 : firstSequence;
                var complete = tail.DetailSequence.HasValue;
                if (previousTick.HasValue && tick.Key != previousTick + 1)
                {
                    desired = null;
                    retained = null;
                    yield return (0, null, null, false);
                }
                previousTick = tick.Key;
                for (var item = firstInRange; complete && item <= tail.DetailSequence!.Value; item++)
                    complete = sequence.Contains(item);
                if (!complete || (tail.FullSnapshot == true &&
                    tick.Count(r => AtStage(r, "Candidate")) != tail.CandidateCount))
                {
                    desired = null;
                    retained = null;
                    previousEnd = null;
                    yield return (0, null, null, false);
                    continue;
                }

                var change = tick.SingleOrDefault(r => AtStage(r, "Candidate") && r.Payload.TargetIdentity == identity);
                desired = change.Payload.StreamingStats.Desired ?? desired;
                retained = change.Payload.StreamingStats.Retain ?? retained;
                previousEnd = tail.DetailSequence;
                var first = tail.FirstPolicyEvaluation == true && tail.FullSnapshot == true;
                yield return (tail.ObservationMicroseconds!.Value, desired, retained, first);
            }
        }

        private static TelemetryRecord TargetStream(IReadOnlyList<TelemetryRecord> rows, string identity, long? traceId = null)
            => rows.Last(r => AtStage(r, "Candidate") && r.Payload.TargetIdentity == identity &&
                (!traceId.HasValue || r.TraceId == traceId.Value));

        internal static long? DemandStart(IReadOnlyList<TelemetryRecord> rows, string identity, long? traceId = null)
        {
            var stream = TargetStream(rows, identity, traceId);
            return LatestDemand(ReadPolicy(rows, identity, stream.SessionId, stream.TraceId));
        }

        private static long? LatestDemand(IEnumerable<(long time, bool? desired, bool? retained, bool first)> policy)
        {
            bool? desired = null;
            long? start = null;
            foreach (var point in policy)
            {
                if (point.desired != true) start = null;
                else if (desired == false || point.first) start = point.time;
                desired = point.desired;
            }
            return start;
        }

        internal static (long? firstWait, long? lastIssueWait, long? stableWait) Wait(
            IReadOnlyList<TelemetryRecord> rows, string identity)
        {
            var stream = TargetStream(rows, identity);
            var start = LatestDemand(ReadPolicy(rows, identity, stream.SessionId, stream.TraceId));
            if (!start.HasValue) return default;
            var attempts = rows.Where(r => r.SessionId == stream.SessionId && r.TraceId == stream.TraceId
                && r.Payload.TargetIdentity == identity && AtStage(r, "AddIssued"))
                .OrderBy(r => r.Payload.StreamingStats.DetailSequence).ToArray();
            var issues = attempts.Select(r => r.Payload.StreamingStats.ObservationMicroseconds!.Value)
                .Where(t => t >= start.Value).ToArray();
            var stableTimes = attempts.Where(attempt => !rows.Any(r => r.SessionId == stream.SessionId
                    && r.TraceId == stream.TraceId && AtStage(r, "AddEnded") && r.ParentSpanId == attempt.SpanId
                    && r.Payload.StreamingStats.ObservationMicroseconds < start))
                .SelectMany(attempt => StableRows(rows, attempt))
                .Select(r => r.Payload.StreamingStats.ObservationMicroseconds!.Value)
                .Where(t => t > start).OrderBy(t => t).ToArray();
            return (issues.Length == 0 ? null : issues[0] - start,
                issues.Length == 0 ? null : issues[issues.Length - 1] - start,
                stableTimes.Length == 0 ? null : stableTimes[0] - start);
        }

        private static IEnumerable<TelemetryRecord> StableRows(IReadOnlyList<TelemetryRecord> rows, TelemetryRecord attempt)
        {
            var bindings = rows.Where(r => r.SessionId == attempt.SessionId && r.TraceId == attempt.TraceId
                && AtStage(r, "AddBound") && r.ParentSpanId == attempt.SpanId);
            return from bind in bindings
                from stable in rows
                where stable.Name == TelemetryStartType.ScenePhase && stable.SessionId == bind.SessionId
                    && stable.Payload.StreamingStats.DirectorObservationId == bind.Payload.StreamingStats.DirectorObservationId
                    && stable.Payload.InstanceSequence == bind.Payload.InstanceSequence
                    && stable.Payload.StreamingStats.ObservationMicroseconds.HasValue
                select stable;
        }

        internal static int Stale(IReadOnlyList<TelemetryRecord> rows, string identity)
        {
            var stream = TargetStream(rows, identity);
            var policy = ReadPolicy(rows, identity, stream.SessionId, stream.TraceId).ToArray();
            var instances = rows.Where(r => r.SessionId == stream.SessionId && r.TraceId == stream.TraceId
                    && r.Payload.TargetIdentity == identity && AtStage(r, "AddIssued"))
                .SelectMany(r => StableRows(rows, r)
                    .Where(s => s.Payload.StreamingStats.ObservationMicroseconds > r.Payload.StreamingStats.ObservationMicroseconds))
                .GroupBy(r => (r.Payload.StreamingStats.DirectorObservationId, r.Payload.InstanceSequence));
            return instances.Count(instance =>
            {
                var time = instance.Min(r => r.Payload.StreamingStats.ObservationMicroseconds!.Value);
                return policy.LastOrDefault(p => p.time < time).retained == false &&
                    !policy.Any(p => p.time == time) && policy.Any(p => p.time > time && p.retained.HasValue);
            });
        }

        internal static (int canceled, int classified, int unknown, int pending) Cancellations(IReadOnlyList<TelemetryRecord> rows)
        {
            var counts = (canceled: 0, classified: 0, unknown: 0, pending: 0);
            var sequences = rows.Where(r => r.Payload.StreamingStats.DetailSequence.HasValue)
                .ToLookup(r => r.SessionId, r => r.Payload.StreamingStats.DetailSequence!.Value);
            foreach (var issue in rows.Where(r => AtStage(r, "AddIssued")))
            {
                var end = rows.SingleOrDefault(r => AtStage(r, "AddEnded") && r.SessionId == issue.SessionId
                    && r.TraceId == issue.TraceId && r.ParentSpanId == issue.SpanId);
                var first = issue.Payload.StreamingStats.DetailSequence!.Value;
                var last = end.Payload.StreamingStats.DetailSequence;
                if (last.HasValue && (last.Value < first ||
                    sequences[issue.SessionId].Where(n => n >= first && n <= last.Value).Distinct().LongCount() != last.Value - first + 1))
                    continue;
                switch (end.Payload.StreamingStats.Outcome)
                {
                    case null: counts.pending++; break;
                    case "Unknown": counts.unknown++; break;
                    case "Canceled": counts.canceled++; counts.classified++; break;
                    default: counts.classified++; break;
                }
            }
            return counts;
        }
    }
}
