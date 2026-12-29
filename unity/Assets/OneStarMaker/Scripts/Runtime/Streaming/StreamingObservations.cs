#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Runtime.Streaming
{
    internal sealed class StreamingObservations
    {
        [Flags]
        private enum CandidateFlags : byte
        {
            Desired = 1,
            Retain = 2,
            Resident = 4,
            Adding = 8,
            Removing = 16,
        }

        private readonly Func<long> _clock;
        private readonly HashSet<string> _desired = new(StringComparer.Ordinal);
        private readonly Dictionary<string, CandidateFlags> _previous = new(StringComparer.Ordinal);
        private readonly List<TelemetryRecord> _rows = new();
        private string? _session;
        private TelemetryLevel _level = TelemetryLevel.Off;
        private bool _buffering;
        private long _verboseTrace;
        private long _summaryTrace;
        private long? _lastSnapshot;
        private long _lastSummary;
        private (int candidates, int foci, int desired, int resident, int outside, int backlog) _summary;
        private long _tick;
        private long _policyTime;
        private int _candidateCount;
        private bool _snapshot;

        internal StreamingObservations(Func<long>? clock) => _clock = clock ?? SceneTelemetry.ObservationMicroseconds;

        internal bool BeginTick(long tick)
        {
            try
            {
                RefreshLevel();
                if (_level == TelemetryLevel.Off) return false;
                _tick = tick;
                _buffering = true;
                return true;
            }
            catch (Exception)
            {
                InvalidateDetail();
                return false;
            }
        }

        private void RefreshLevel()
        {
            var level = AppTelemetry.Level;
            var session = level == TelemetryLevel.Off ? _session : UnitySessionCorrelationContext.SessionId;
            if (!string.Equals(session, _session, StringComparison.Ordinal))
            {
                _session = session;
                _summaryTrace = 0;
                _verboseTrace = 0;
            }
            if (level != _level) _verboseTrace = 0;
            _level = level;
        }

        internal void ObservePolicy(StreamingCandidateSet set, int focusCount, List<(string cellId, float distance)> desired,
            HashSet<string> retain, HashSet<string> loaded, HashSet<string> adding, HashSet<string> removing)
        {
            try
            {
                CapturePolicy(set, focusCount, desired, retain, loaded, adding, removing);
            }
            catch (Exception)
            {
                InvalidateDetail();
            }
        }

        private void CapturePolicy(StreamingCandidateSet set, int focusCount, List<(string cellId, float distance)> desired,
            HashSet<string> retain, HashSet<string> loaded, HashSet<string> adding, HashSet<string> removing)
        {
            RefreshLevel();
            if (_level == TelemetryLevel.Off) return;

            _policyTime = _clock();
            _candidateCount = set.Candidates.Count;
            if (_level == TelemetryLevel.Verbose && _verboseTrace == 0)
            {
                _verboseTrace = AppTelemetry.GenerateId();
                _previous.Clear();
                _lastSnapshot = null;
            }
            _snapshot = _level == TelemetryLevel.Verbose &&
                (!_lastSnapshot.HasValue || _policyTime - _lastSnapshot.Value >= 10_000_000);
            if (_snapshot) _lastSnapshot = _policyTime;

            _desired.Clear();
            foreach (var (cellId, _) in desired) _desired.Add(cellId);
            var backlog = 0;
            var outside = 0;
            foreach (var candidate in set.Candidates)
            {
                var id = candidate.Identity;
                var wants = _desired.Contains(id);
                var keeps = retain.Contains(id);
                var resident = loaded.Contains(id);
                var addPending = adding.Contains(id);
                var removePending = removing.Contains(id);
                if (wants && !addPending && (!resident || removePending)) backlog++;
                if (resident && !keeps) outside++;
                if (_level != TelemetryLevel.Verbose) continue;

                var flags = (wants ? CandidateFlags.Desired : 0) | (keeps ? CandidateFlags.Retain : 0) |
                    (resident ? CandidateFlags.Resident : 0) | (addPending ? CandidateFlags.Adding : 0) |
                    (removePending ? CandidateFlags.Removing : 0);
                if (!_snapshot && _previous.TryGetValue(id, out var previous) && previous == flags) continue;
                _previous[id] = flags;
                Emit("Candidate", id, new StreamingStatsFields(observationMicroseconds: _policyTime,
                    detailSequence: NextSequence(), tick: _tick, desired: wants, retain: keeps,
                    reportedResident: resident, addPending: addPending, removePending: removePending));
            }

            var counts = (_candidateCount, focusCount, desired.Count, loaded.Count, outside, backlog);
            if (_summaryTrace != 0 && (_policyTime - _lastSummary < 1_000_000 || counts == _summary)) return;

            if (_summaryTrace == 0) _summaryTrace = AppTelemetry.GenerateId();
            var fields = new StreamingStatsFields(tick: _tick, candidateCount: _candidateCount,
                focusCount: focusCount, desiredCount: desired.Count, reportedResidentCount: loaded.Count,
                outsideRetainResidentCount: outside, backlog: backlog);
            _rows.Add(StreamingTelemetry.Create(_session!, _summaryTrace, TelemetryLevel.Summary,
                TelemetryPayload.ForStreamingStats(null, "Summary", fields)));
            _lastSummary = _policyTime;
            _summary = counts;
        }

        internal StreamingAttempt? Issued(string identity, bool add, int? priority = null)
        {
            try
            {
                if (!CurrentInterval()) return null;
                var attempt = new StreamingAttempt(this, _session!, _verboseTrace, _tick, identity, add);
                Emit(add ? "AddIssued" : "RemoveIssued", identity,
                    new StreamingStatsFields(observationMicroseconds: _clock(), detailSequence: NextSequence(),
                        tick: _tick, priority: priority), span: attempt.Span);
                return attempt;
            }
            catch (Exception)
            {
                InvalidateDetail();
                return null;
            }
        }

        internal void Bound(StreamingAttempt attempt)
        {
            try
            {
                if (attempt.InstanceSequence == 0 || !CurrentInterval(attempt)) return;
                Emit("AddBound", attempt.Identity, new StreamingStatsFields(observationMicroseconds: _clock(),
                    detailSequence: NextSequence(), tick: attempt.Tick, directorObservationId: attempt.DirectorObservationId),
                    parent: attempt.Span, instanceSequence: attempt.InstanceSequence);
            }
            catch (Exception)
            {
                InvalidateDetail();
            }
        }

        internal void Ended(StreamingAttempt attempt, bool success)
        {
            try
            {
                if (!CurrentInterval(attempt)) return;
                var outcome = attempt.IsAdd
                    ? (attempt.Outcome ?? (success ? StreamingAddEnd.Completed : StreamingAddEnd.Unknown)).ToString()
                    : success ? "Completed" : "Unknown";
                Emit(attempt.IsAdd ? "AddEnded" : "RemoveEnded", attempt.Identity,
                    new StreamingStatsFields(observationMicroseconds: _clock(), detailSequence: NextSequence(),
                        tick: attempt.Tick, outcome: outcome), parent: attempt.Span, success: success);
            }
            catch (Exception)
            {
                InvalidateDetail();
            }
        }

        internal void EndTick(bool success)
        {
            try
            {
                if (success && CurrentInterval())
                {
                    Emit("TickEnd", null, new StreamingStatsFields(observationMicroseconds: _policyTime,
                        detailSequence: NextSequence(), tick: _tick, candidateCount: _candidateCount,
                        fullSnapshot: _snapshot, firstPolicyEvaluation: _tick == 1));
                }

                _buffering = false;
                foreach (var record in _rows)
                {
                    RefreshLevel();
                    if (record.Level == TelemetryLevel.Verbose && record.TraceId != _verboseTrace) continue;
                    StreamingTelemetry.Write(record);
                }
            }
            catch (Exception)
            {
                InvalidateDetail();
            }
            finally
            {
                _buffering = false;
                _rows.Clear();
            }
        }

        // A broken observation cannot stop dispatch or replace a backend exception. Abandon
        // the detailed interval so the next Tick starts with a complete candidate snapshot.
        private void InvalidateDetail() => _verboseTrace = 0;

        private bool CurrentInterval(StreamingAttempt? attempt = null)
        {
            RefreshLevel();
            return _level == TelemetryLevel.Verbose && _verboseTrace != 0 &&
                (attempt == null || (attempt.Trace == _verboseTrace && attempt.Session == _session));
        }

        private long NextSequence() => StreamingTelemetry.NextDetailSequence(_session!);

        private void Emit(string stage, string? identity, in StreamingStatsFields fields,
            long? span = null, long parent = -1, long instanceSequence = 0, bool success = true)
        {
            var record = StreamingTelemetry.Create(_session!, _verboseTrace, TelemetryLevel.Verbose,
                TelemetryPayload.ForStreamingStats(identity, stage, fields, instanceSequence), span, parent, success);
            if (_buffering) _rows.Add(record);
            else StreamingTelemetry.Write(record);
        }
    }
}
