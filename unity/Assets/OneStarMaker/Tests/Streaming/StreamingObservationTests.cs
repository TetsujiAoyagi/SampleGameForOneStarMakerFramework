#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using OneStarMaker.Tests.Streaming.Benchmark;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Streaming
{
    [TestFixture]
    public sealed class StreamingObservationTests : SceneDirectorTestBase
    {
        private const string A = "Cell_0_0";
        private const string B = "Cell_1_0";
        private static Vector3 Near => new(50, 0, 50);
        private static Vector3 Far => new(900, 0, 50);
        private readonly FakeTelemetrySink _sink = new();
        private TelemetryLevel _level;
        private long _now;
        private int _clockReads;

        [SetUp]
        public void BeginObservation()
        {
            _sink.ClearRecords();
            _level = AppTelemetry.Level;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(_sink);
            _now = 0;
            _clockReads = 0;
        }

        [TearDown]
        public void EndObservation()
        {
            AppTelemetry.RemoveSink(_sink);
            AppTelemetry.Level = _level;
        }

        [Test]
        public void ObservationPreservesBackendTraceAndFailure()
        {
            string[]? expected = null;
            string[]? overlapExpected = null;
            foreach (var level in new[] { TelemetryLevel.Off, TelemetryLevel.Summary, TelemetryLevel.Verbose })
            {
                AppTelemetry.Level = level;
                _sink.ClearRecords();
                var backend = new TraceBackend();
                var failure = new InvalidOperationException("synchronous dispatch error");
                backend.Add = (id, _) => id == A ? throw failure : UniTask.CompletedTask;
                var controller = Controller(backend, slots: 2);
                var failingSink = new ThrowingSink();
                AppTelemetry.AddSink(failingSink);
                try
                {
                    Assert.That(Assert.Throws<InvalidOperationException>(() => controller.Tick(Near)), Is.SameAs(failure));
                    backend.Add = (_, _) => UniTask.CompletedTask;
                    controller.Tick(Near);
                    if (expected == null) expected = backend.Calls.ToArray();
                    CollectionAssert.AreEqual(expected, backend.Calls);
                }
                finally { AppTelemetry.RemoveSink(failingSink); }

                var immediate = new TraceBackend();
                Controller(immediate, slots: 1).Tick(Near);
                Assert.That(immediate.Calls.Where(c => c.StartsWith("Add ", StringComparison.Ordinal)),
                    Is.EqualTo(new[] { "Add " + A + " 0", "Add " + B + " 1" }));
                var pendingAdd = new UniTaskCompletionSource();
                var pendingRemove = new UniTaskCompletionSource();
                var overlapping = new TraceBackend { Add = (_, _) => pendingAdd.Task, Remove = _ => pendingRemove.Task };
                var overlapController = Controller(overlapping, candidates: 1);
                overlapController.Tick(Near);
                overlapController.Tick(Far);
                overlapController.Tick(Near);
                pendingAdd.TrySetResult();
                overlapController.Tick(Near);
                pendingRemove.TrySetResult();
                overlapController.Tick(Near);
                overlapExpected ??= overlapping.Calls.ToArray();
                CollectionAssert.AreEqual(overlapExpected, overlapping.Calls);

                if (level != TelemetryLevel.Verbose) continue;
                CollectionAssert.AreEqual(new[] { "IsLoaded " + A, "IsLoaded " + B, "Add " + A + " 0",
                    "IsLoaded " + A, "IsLoaded " + B, "Add " + A + " 0", "Add " + B + " 1" }, backend.Calls);
                var trace = Detail().First().TraceId;
                var detail = Detail().Where(r => r.TraceId == trace).ToArray();
                Assert.That(detail.Any(r => r.Payload.StreamingStats.Tick == 1 && Stage(r) == "TickEnd"), Is.False);
                Assert.That(detail.Any(r => r.Payload.StreamingStats.Tick == 1 && Stage(r) == "AddIssued"
                    && r.Payload.TargetIdentity == B), Is.False);
                Assert.That(StreamingObservationReader.WaitingForSlot(detail, B, 1), Is.Null);
                Assert.That(detail.Single(r => Stage(r) == "AddEnded" && r.Payload.StreamingStats.Tick == 1)
                    .Payload.StreamingStats.Outcome, Is.EqualTo("Unknown"));
                Assert.That(detail.Single(r => Stage(r) == "TickEnd").Payload.StreamingStats.FirstPolicyEvaluation, Is.False);
                // Tick 1's P was recorded, but the incomplete tick supplies no demand start.
                Assert.That(StreamingObservationReader.DemandStart(detail, B), Is.Null);
                Assert.That(StreamingObservationReader.DemandStart(detail, A), Is.Null);

                // Once a real departure and re-entry are observed, the later start is measurable.
                _now = 10_000_000;
                controller.Tick(Far);
                _now += 5_000;
                controller.Tick(Near);
                Assert.That(StreamingObservationReader.DemandStart(Detail(), B, trace), Is.EqualTo(_now));
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ObservationClockFailureDoesNotChangeDispatchOrBackendException(int failOnRead)
        {
            var backend = new TraceBackend();
            var backendError = new InvalidOperationException("backend error");
            if (failOnRead == 3) backend.Add = (_, _) => throw backendError;
            var reads = 0;
            var controller = Controller(backend, candidates: 1, clock: () =>
            {
                if (++reads == failOnRead) throw new InvalidOperationException("observation clock");
                return reads;
            });

            if (failOnRead == 3)
                Assert.That(Assert.Throws<InvalidOperationException>(() => controller.Tick(Near)), Is.SameAs(backendError));
            else
                Assert.DoesNotThrow(() => controller.Tick(Near));
            CollectionAssert.AreEqual(new[] { "IsLoaded " + A, "Add " + A + " 0" }, backend.Calls);
            Assert.That(Detail().Any(row => Stage(row) == "TickEnd"), Is.False);

            backend.Add = (_, _) => UniTask.CompletedTask;
            controller.Tick(Near);
            Assert.That(backend.Calls.Count(call => call == "Add " + A + " 0"), Is.EqualTo(2));
            var recovered = Detail().Single(row => Stage(row) == "TickEnd").Payload.StreamingStats;
            Assert.That((recovered.Tick, recovered.FullSnapshot, recovered.FirstPolicyEvaluation),
                Is.EqualTo(((long?)2, (bool?)true, (bool?)false)));
        }

        [Test]
        public void LevelAndRateLimitKeepPolicyIndependent()
        {
            AppTelemetry.Level = TelemetryLevel.Off;
            var backend = new TraceBackend();
            var first = Controller(backend);
            var second = Controller(new TraceBackend());
            first.Tick(Near);
            Assert.That(first.HasObservationState, Is.False);
            Assert.That(_clockReads, Is.Zero);
            Assert.That(_sink.Records, Is.Empty);

            AppTelemetry.Level = TelemetryLevel.Summary;
            first.Tick(Near);
            second.Tick(Far);
            _now = 999_999;
            first.Tick(Far);
            _now++;
            first.Tick(Far);
            second.Tick(Far);
            second.Tick(Near);
            second.Tick(Near);

            var series = _sink.Records.GroupBy(row => (row.SessionId, row.TraceId)).ToArray();
            Assert.That(series.Length, Is.EqualTo(2));
            foreach (var samples in series)
            {
                Assert.That(samples.Count(), Is.EqualTo(2));
                Assert.That(samples.All(r => r.Kind == TelemetryKind.Sample && r.Payload.TargetIdentity == null), Is.True);
                Assert.That(samples.Select(r => r.Payload.StreamingStats.DesiredCount), Is.EquivalentTo(new[] { 0, 2 }));
            }

            AppTelemetry.Level = TelemetryLevel.Verbose;
            first.Tick(Near);
            Assert.That(Detail().Single(r => Stage(r) == "TickEnd").Payload.StreamingStats.FirstPolicyEvaluation, Is.False);
        }

        [Test]
        public void CandidateAndBacklogMatchIndependentTrace()
        {
            var addition = new UniTaskCompletionSource();
            var removal = new UniTaskCompletionSource();
            var backend = new TraceBackend { Add = (_, _) => addition.Task, Remove = _ => removal.Task };
            var controller = Controller(backend, slots: 1);
            controller.Tick(Near);
            var detail = Detail();
            var oracle = StreamingBenchmarkOracle.Calculate(controller.Candidates, new[] { Near }, 150, 250);
            var positions = detail.Where(r => Stage(r) == "Candidate").ToArray();
            Assert.That(positions.Where(r => r.Payload.StreamingStats.Desired == true).Select(r => r.Payload.TargetIdentity),
                Is.EquivalentTo(oracle.Desired));
            Assert.That(positions.Where(r => r.Payload.StreamingStats.Retain == true).Select(r => r.Payload.TargetIdentity),
                Is.EquivalentTo(oracle.Retain));
            Assert.That(StreamingObservationReader.WaitingForSlot(detail, B, 1), Is.True);
            Assert.That(_sink.Records.Single(r => r.Kind == TelemetryKind.Sample).Payload.StreamingStats.Backlog, Is.EqualTo(2));
            Assert.That(detail.First(r => Stage(r) == "Candidate" && r.Payload.TargetIdentity == A)
                .Payload.StreamingStats.AddPending, Is.False);

            _now = 10_000_000;
            backend.Loaded.Add(A);
            controller.Tick(Far);
            addition.TrySetResult();
            _now += 1_000_000;
            controller.Tick(Near);

            var pending = Detail().Single(r => Stage(r) == "Candidate" && r.Payload.TargetIdentity == A
                && r.Payload.StreamingStats.Tick == 3).Payload.StreamingStats;
            Assert.That((pending.Desired, pending.ReportedResident, pending.AddPending, pending.RemovePending),
                Is.EqualTo(((bool?)true, (bool?)true, (bool?)false, (bool?)true)));
            var summaries = _sink.Records.Where(r => r.Kind == TelemetryKind.Sample).ToArray();
            Assert.That(summaries[1].Payload.StreamingStats.OutsideRetainResidentCount, Is.EqualTo(1));
            Assert.That(summaries[2].Payload.StreamingStats.Backlog, Is.EqualTo(2));
            removal.TrySetResult();

            _now += 1_000_000;
            controller.Tick(new Vector3(-145, 0, 50));
            var retained = Detail().Single(r => Stage(r) == "Candidate" && r.Payload.TargetIdentity == A
                && r.Payload.StreamingStats.Tick == 4).Payload.StreamingStats;
            Assert.That((retained.Desired, retained.Retain, retained.ReportedResident),
                Is.EqualTo(((bool?)false, (bool?)true, (bool?)true)));
            Assert.That(_sink.Records.Last(r => r.Kind == TelemetryKind.Sample).Payload.StreamingStats.OutsideRetainResidentCount, Is.Zero);

            // With two free slots both are issued; a missing AddIssued for B must stay unknown, not become a slot wait.
            _sink.ClearRecords();
            Controller(new TraceBackend(), slots: 2).Tick(Near);
            var issued = Detail();
            Assert.That(StreamingObservationReader.WaitingForSlot(issued, B, 1), Is.False);
            var lostIssue = issued.Where(r => !(Stage(r) == "AddIssued" && r.Payload.TargetIdentity == B)).ToArray();
            Assert.That(lostIssue.Any(r => Stage(r) == "Candidate" && r.Payload.TargetIdentity == B), Is.True);
            Assert.That(lostIssue.Any(r => Stage(r) == "TickEnd"), Is.True);
            Assert.That(StreamingObservationReader.WaitingForSlot(lostIssue, B, 1), Is.Null);
        }

        [Test]
        public void BindingComesFromTheIssuedSceneRequest()
        {
            var director = SetupSingleScene(A);
            var requested = new SceneInstance(director, A, 24);
            var unrelated = new SceneInstance(director, A, 25);
            var scenes = new RequestScenes
            {
                AddRequest = id => MakeRequest(id, requested, SceneRequestStatus.Ready),
                Current = unrelated,
            };
            // Current is visible only after the existing policy read.
            var controller = Controller(new SceneDirectorStreamingBackend(scenes), candidates: 1);
            controller.Tick(Near);
            var bind = Detail().Single(r => Stage(r) == "AddBound");
            Assert.That(bind.Payload.InstanceSequence, Is.EqualTo(requested.Sequence));
            Assert.That(bind.Payload.StreamingStats.DirectorObservationId, Is.EqualTo(director.DirectorObservationId));
            Assert.That(bind.ParentSpanId, Is.EqualTo(Detail().Single(r => Stage(r) == "AddIssued").SpanId));
            Assert.That(scenes.FindCalls, Is.EqualTo(1));

            _sink.ClearRecords();
            Controller(new TraceBackend { Add = new SceneDirectorStreamingBackend(scenes).RequestAdd }, candidates: 1).Tick(Near);
            Assert.That(Detail().Any(r => Stage(r) == "AddBound"), Is.False);
        }

        [Test]
        public void DemandWaitUsesFirstIssueAndExactStable()
        {
            var director = SetupSingleScene(A);
            var first = new SceneInstance(director, A, 12);
            var second = new SceneInstance(director, A, 13);
            var request = new SceneRequest(A, first, default);
            var scenes = new RequestScenes { AddRequest = _ => request };
            var controller = Controller(new SceneDirectorStreamingBackend(scenes), candidates: 1,
                clock: ScriptedClock(100_000, 120_000, 122_000, 130_000, 170_000, 180_000, 182_000, 240_000));
            controller.Tick(Near);
            Publish(request, first, SceneRequestStatus.NotReady, SceneEndReason.Failed);
            request = new SceneRequest(A, second, default);
            controller.Tick(Near);
            Publish(request, second, SceneRequestStatus.Ready);
            var rows = _sink.Records.Concat(new[]
            {
                Stable(director.DirectorObservationId, second.Sequence + 1, 210_000),
                Stable(director.DirectorObservationId + 1, second.Sequence, 200_000),
                Stable(director.DirectorObservationId, second.Sequence, 220_000),
            }).ToArray();
            var times = StreamingObservationReader.Wait(rows, A);
            Assert.That(times, Is.EqualTo(((long?)20_000, (long?)80_000, (long?)120_000)));

            _sink.ClearRecords();
            request = new SceneRequest(A, second, default);
            controller = Controller(new SceneDirectorStreamingBackend(scenes), candidates: 1,
                clock: ScriptedClock(100_000, 120_000, 122_000, 160_000, 161_000, 162_000, 200_000, 240_000));
            controller.Tick(Near);
            controller.Tick(Far);
            controller.Tick(Near);
            Publish(request, second, SceneRequestStatus.Ready);
            rows = _sink.Records.Append(Stable(director.DirectorObservationId, second.Sequence, 220_000)).ToArray();
            Assert.That(StreamingObservationReader.Wait(rows, A), Is.EqualTo(((long?)null, (long?)null, (long?)20_000)));

            _sink.ClearRecords();
            request = new SceneRequest(A, second, default);
            controller = Controller(new SceneDirectorStreamingBackend(scenes), candidates: 1,
                clock: ScriptedClock(100_000, 120_000, 122_000, 240_000));
            controller.Tick(Near);
            Publish(request, second, SceneRequestStatus.Ready);
            rows = _sink.Records.Prepend(Stable(director.DirectorObservationId, second.Sequence, 90_000)).ToArray();
            Assert.That(StreamingObservationReader.Wait(rows, A), Is.EqualTo(((long?)20_000, (long?)20_000, (long?)null)));
        }

        [Test]
        public void StaleCancellationAndCoverageRemainDistinct()
        {
            var director = SetupSingleScene(A);
            var instance = new SceneInstance(director, A, 15);
            var request = new SceneRequest(A, instance, default);
            var scenes = new RequestScenes { AddRequest = _ => request };
            var controller = Controller(new SceneDirectorStreamingBackend(scenes), candidates: 1);
            controller.Tick(Near);
            _now = 100;
            controller.Tick(Far);
            _now = 300;
            controller.Tick(Near);
            var rows = _sink.Records.Append(Stable(director.DirectorObservationId, instance.Sequence, 200)).ToArray();
            Assert.That(StreamingObservationReader.Stale(rows, A), Is.EqualTo(1));
            Assert.That(StreamingObservationReader.Stale(rows.Where(r => r.Payload.StreamingStats.Tick != 3).ToArray(), A), Is.Zero);
            Assert.That(StreamingObservationReader.Cancellations(rows), Is.EqualTo((0, 0, 0, 1)));
            _now = 400;
            Publish(request, instance, SceneRequestStatus.Withdrawn);
            Assert.That(StreamingObservationReader.Cancellations(_sink.Records), Is.EqualTo((1, 1, 0, 0)));
            var incomplete = Detail().Where(r => Stage(r) != "RemoveIssued").ToArray();
            Assert.That(StreamingObservationReader.Cancellations(incomplete), Is.EqualTo((0, 0, 0, 0)));

            var previousTrace = Detail().First().TraceId;
            var late = new UniTaskCompletionSource();
            var backend = new TraceBackend { Add = (_, _) => late.Task };
            controller = Controller(backend, candidates: 1);
            controller.Tick(Near);
            var pendingTrace = Detail().Last().TraceId;
            AppTelemetry.Level = TelemetryLevel.Summary;
            controller.Tick(Near);
            AppTelemetry.Level = TelemetryLevel.Verbose;
            controller.Tick(Near);
            late.TrySetResult();
            Assert.That(Detail().Where(r => r.TraceId == pendingTrace).Any(r => Stage(r) == "AddEnded"), Is.False);
            Assert.That(Detail().Last().TraceId, Is.Not.EqualTo(pendingTrace).And.Not.EqualTo(previousTrace));
            var current = Detail().Where(r => r.TraceId == Detail().Last().TraceId).ToArray();
            Assert.That(StreamingObservationReader.DemandStart(current, A), Is.Null);

            var oldSession = Detail().Last().SessionId;
            UnitySessionCorrelationContext.ResetForNewPlayerSession();
            controller.Tick(Near);
            Assert.That(Detail().Last().SessionId, Is.Not.EqualTo(oldSession));
            Assert.That(Detail().Last().Payload.StreamingStats.FirstPolicyEvaluation, Is.False);

            StaleStaysAfterLaterIncompleteTick();
            MixedTypedOutcomesAreCountedSeparately();
        }

        private void StaleStaysAfterLaterIncompleteTick()
        {
            _sink.ClearRecords();
            _now = 0;
            var director = SetupSingleScene(A);
            var instance = new SceneInstance(director, A, 16);
            var request = new SceneRequest(A, instance, default);
            var scenes = new RequestScenes { AddRequest = _ => request };
            var controller = Controller(new SceneDirectorStreamingBackend(scenes), candidates: 1);
            controller.Tick(Near);
            _now = 100;
            controller.Tick(Far);
            _now = 300;
            controller.Tick(Near);
            Assert.That(StreamingObservationReader.Stale(_sink.Records.Append(Stable(director.DirectorObservationId, instance.Sequence, 200)).ToArray(), A), Is.EqualTo(1));

            // A later synchronous Remove failure leaves a Tick without TickEnd; the closed interval stays stale.
            scenes.Current = instance;
            _now = 400;
            Assert.Throws<NotSupportedException>(() => controller.Tick(Far));
            Assert.That(Detail().Any(r => r.Payload.StreamingStats.Tick == 4), Is.True);
            Assert.That(Detail().Any(r => Stage(r) == "TickEnd" && r.Payload.StreamingStats.Tick == 4), Is.False);
            var rows = _sink.Records.Append(Stable(director.DirectorObservationId, instance.Sequence, 200)).ToArray();
            Assert.That(StreamingObservationReader.Stale(rows, A), Is.EqualTo(1));
            // A missing Tick between the enclosing points is not contiguous evidence.
            Assert.That(StreamingObservationReader.Stale(rows.Where(r => r.Payload.StreamingStats.Tick != 3).ToArray(), A), Is.Zero);
        }

        private void MixedTypedOutcomesAreCountedSeparately()
        {
            _sink.ClearRecords();
            _now = 0;
            var director = SetupSingleScene("Cell_0_0");
            var ids = Enumerable.Range(0, 5).Select(i => $"Cell_{i}_0").ToArray();
            var requests = new Dictionary<string, SceneRequest>();
            var instances = ids.Select((id, i) => new SceneInstance(director, id, 31 + i)).ToArray();
            var scenes = new RequestScenes
            {
                AddRequest = id => requests[id] = new SceneRequest(id, instances[Array.IndexOf(ids, id)], default),
            };
            var controller = new WorldStreamingController(StreamingCandidateFixtures.DenseGrid(5, 1, 20f),
                StreamingCandidateFixtures.Settings(150, 250, 5), new SceneDirectorStreamingBackend(scenes), () => _now);
            var center = StreamingCandidateFixtures.CellCenter(2, 0, 20f);
            controller.Tick(center);
            Assert.That(requests.Count, Is.EqualTo(5));
            // Entering the retain band is not a Remove request, and re-entering desired does not add one either.
            _now = 100;
            controller.Tick(center + new Vector3(0, 0, 200));
            _now = 200;
            controller.Tick(center);
            Assert.That(Detail().Count(r => Stage(r) == "RemoveIssued"), Is.Zero);
            _now = 300;
            controller.Tick(center + new Vector3(0, 0, 900));
            Assert.That(Detail().Count(r => Stage(r) == "RemoveIssued"), Is.EqualTo(5));
            Assert.That(StreamingObservationReader.Cancellations(_sink.Records), Is.EqualTo((0, 0, 0, 5)));

            // Withdrawn, Removed before Ready, Ready after Remove, an unclassifiable end, and one still unresolved.
            _now = 400;
            Publish(requests[ids[0]], instances[0], SceneRequestStatus.Withdrawn);
            Publish(requests[ids[1]], instances[1], SceneRequestStatus.NotReady, SceneEndReason.Removed);
            Publish(requests[ids[2]], instances[2], SceneRequestStatus.Ready);
            Publish(requests[ids[3]], instances[3], SceneRequestStatus.NotReady);
            var outcomes = Detail().Where(r => Stage(r) == "AddEnded")
                .ToDictionary(r => r.Payload.TargetIdentity!, r => r.Payload.StreamingStats.Outcome);
            Assert.That(outcomes, Is.EqualTo(new Dictionary<string, string?>
            {
                [ids[0]] = "Canceled", [ids[1]] = "RemovedBeforeReady", [ids[2]] = "Completed", [ids[3]] = "Unknown",
            }));
            var counts = StreamingObservationReader.Cancellations(_sink.Records);
            Assert.That(counts, Is.EqualTo((1, 3, 1, 1)));
            Assert.That((double)counts.canceled / counts.classified, Is.EqualTo(1.0 / 3).Within(1e-9));

            // Missing evidence: a lost head, a lost middle row, and a Tick that never reached its end.
            var detail = Detail();
            // Losing the first AddIssued of the detail stream drops only that Add; later issues do not span the loss.
            var head = detail.Where(r => Stage(r) == "AddIssued").OrderBy(r => r.Payload.StreamingStats.DetailSequence).First();
            var lostHead = StreamingObservationReader.Cancellations(detail.Where(r => r.SpanId != head.SpanId).ToArray());
            var headOutcome = outcomes[head.Payload.TargetIdentity!];
            Assert.That(lostHead, Is.EqualTo(headOutcome switch
            {
                "Canceled" => (0, 2, 1, 1),
                "Unknown" => (1, 3, 0, 1),
                _ => (1, 2, 1, 1),
            }));
            Assert.That(StreamingObservationReader.Cancellations(detail.Where(r => !(Stage(r) == "TickEnd"
                && r.Payload.StreamingStats.Tick == 2)).ToArray()), Is.EqualTo((0, 0, 0, 1)));
            Assert.That(StreamingObservationReader.Cancellations(Array.Empty<TelemetryRecord>()), Is.EqualTo((0, 0, 0, 0)));
        }

        private WorldStreamingController Controller(ISceneStreamingBackend backend, int slots = 1,
            int candidates = 2, Func<long>? clock = null) => new(
            StreamingCandidateFixtures.DenseGrid(candidates, 1), StreamingCandidateFixtures.Settings(150, 250, slots),
            backend, clock ?? (() => { _clockReads++; return _now; }));

        private static Func<long> ScriptedClock(params long[] values)
        {
            var times = new Queue<long>(values);
            return times.Dequeue;
        }

        private TelemetryRecord[] Detail() => _sink.Records.Where(r => r.Name == TelemetryStartType.StreamingStats
            && r.Kind == TelemetryKind.Event).ToArray();

        private static string? Stage(TelemetryRecord r) => r.Payload.Stage;

        private static TelemetryRecord Stable(long director, long sequence, long time)
            => new(0, 0, -1, TelemetryStartType.ScenePhase, 0, 0, 0, true, null, TelemetryLevel.Verbose,
                new Metadata(), sessionId: UnitySessionCorrelationContext.SessionId,
                payload: TelemetryPayload.ForStableBoundary(A, sequence, director, time));

        internal static SceneRequest MakeRequest(string identity, SceneInstance? instance, SceneRequestStatus status,
            SceneEndReason? end = null, SceneRejectReason rejection = SceneRejectReason.None, Exception? cleanupFailure = null)
        {
            var request = new SceneRequest(identity, instance, default);
            Publish(request, instance, status, end, rejection, cleanupFailure);
            return request;
        }

        private static void Publish(SceneRequest request, SceneInstance? instance, SceneRequestStatus status,
            SceneEndReason? end = null, SceneRejectReason rejection = SceneRejectReason.None, Exception? cleanupFailure = null)
        {
            Assert.That(request.Fix(new SceneAddOutcome(status, instance, end.HasValue ? new SceneEnd(end.Value, false, null) : null,
                rejection, cleanupFailure)), Is.True);
            request.Publish();
        }

        internal sealed class RequestScenes : IScenes
        {
            internal Func<string, SceneRequest> AddRequest = _ => throw new NotSupportedException();
            internal SceneInstance? Current;
            internal int FindCalls;
            internal readonly List<string> Adds = new();
            public CancellationToken Closed => default;
            public Observable<SceneEvent> Events => throw new NotSupportedException();
            public SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null)
            {
                Adds.Add(identity);
                return AddRequest(identity);
            }
            public SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default,
                SceneAddOptions? options = null) => Add(identity, ct, options);
            public SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null)
                => throw new NotSupportedException();
            public SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null)
                => throw new NotSupportedException();
            public UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default)
                => throw new NotSupportedException();

            public ISceneInstance? Find(string identity)
            {
                FindCalls++;
                return Current;
            }
        }

        private sealed class TraceBackend : ISceneStreamingBackend
        {
            internal readonly List<string> Calls = new();
            internal readonly HashSet<string> Loaded = new(StringComparer.Ordinal);
            internal Func<string, int, UniTask> Add = (_, _) => UniTask.CompletedTask;
            internal Func<string, UniTask> Remove = _ => UniTask.CompletedTask;
            public bool IsLoaded(string id)
            {
                Calls.Add("IsLoaded " + id);
                return Loaded.Contains(id);
            }
            public UniTask RequestAdd(string id, int priority)
            {
                Calls.Add("Add " + id + " " + priority);
                return Add(id, priority);
            }
            public UniTask RequestRemove(string id)
            {
                Calls.Add("Remove " + id);
                return Remove(id);
            }
        }

        private sealed class ThrowingSink : ITelemetrySink
        {
            public void Write(in TelemetryRecord record) => throw new InvalidOperationException("test sink");
            public void Flush() { }
            public void Dispose() { }
        }
    }
}
