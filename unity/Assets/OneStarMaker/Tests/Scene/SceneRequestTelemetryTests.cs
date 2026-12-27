#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    [TestFixture]
    public sealed class SceneRequestTelemetryTests : SceneDirectorTestBase
    {
        private const string Identity = "TestScene";
        private const string Missing = "UndefinedScene";
        private FakeTelemetrySink _sink = null!;
        private TelemetryLevel _originalLevel;
        private int _requestBuilds;

        [SetUp]
        public void StartCapture()
        {
            _originalLevel = AppTelemetry.Level;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            _sink = new FakeTelemetrySink();
            _requestBuilds = 0;
            AppTelemetry.AddSink(_sink);
        }

        [TearDown]
        public void StopCapture()
        {
            AppTelemetry.RemoveSink(_sink);
            AppTelemetry.Level = _originalLevel;
        }

        [UnityTest]
        public IEnumerator EveryOutcomeWritesOneRow() => UniTask.ToCoroutine(() => ExerciseOutcomes(true));

        [UnityTest]
        public IEnumerator JoinedRequestsShareTheInstance() => UniTask.ToCoroutine(() => ExerciseJoin(true));

        [UnityTest]
        public IEnumerator RequestBracketsItsStableMarker() => UniTask.ToCoroutine(async () =>
        {
            using var director = SetupSingleScene();
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.StabledAction = () =>
            {
                entered.TrySetResult();
                return release.Task;
            };
            var request = director.Add(Identity);
            try
            {
                await entered.Task;
                var sequence = request.Instance!.Sequence;
                var stable = _sink.Records.Single(row => row.Name == TelemetryStartType.ScenePhase &&
                    row.Payload.InstanceSequence == sequence && row.Payload.StreamingStats.ObservationMicroseconds.HasValue);
                var stableAt = stable.Payload.StreamingStats.ObservationMicroseconds!.Value;
                var observed = Rows(Identity).Length;
                var waiter = request.AsUniTask(_ => observed = Rows(Identity).Length);
                release.TrySetResult();
                await waiter;
                Assert.That(observed, Is.EqualTo(1), "the request row precedes its synchronous waiter");

                var first = Rows(Identity).Single();
                Assert.That(first.Payload.InstanceSequence, Is.EqualTo(sequence));
                Assert.That(first.Payload.StreamingStats.DirectorObservationId, Is.EqualTo(director.DirectorObservationId));
                Assert.That(StartOf(first), Is.LessThanOrEqualTo(stableAt));
                Assert.That(EndOf(first), Is.GreaterThanOrEqualTo(stableAt));

                _sink.ClearRecords();
                await director.Add(Identity);
                var immediate = Rows(Identity).Single();
                Assert.That(StartOf(immediate), Is.GreaterThanOrEqualTo(stableAt));
                Assert.That(EndOf(immediate), Is.GreaterThanOrEqualTo(StartOf(immediate)));
            }
            finally { release.TrySetResult(); }
        });

        [UnityTest]
        public IEnumerator RequestKeepsObservedEndpoints() => UniTask.ToCoroutine(async () =>
        {
            using var director = SetupSingleScene();
            var entered = new UniTaskCompletionSource();
            var release = GatePreLoad(entered);
            var starts = new List<long>();
            var build = director.TelemetryBuilders.Request;
            director.TelemetryBuilders.Request = (identity, sequence, directorId, outcome, start) =>
            {
                starts.Add(start.UtcTicks);
                return build(identity, sequence, directorId, outcome, start);
            };
            int? frame = 100;
            UnityPlayerLoopFrameObservation.Register(() => frame);
            try
            {
                var first = director.Add(Identity);
                await entered.Task;
                frame = null;
                var second = director.Add(Identity);
                frame = 105;
                release.TrySetResult();
                await first;
                await second;

                var rows = Rows(Identity);
                Assert.That(rows, Has.Length.EqualTo(2));
                Assert.That(rows.Select(row => row.UnityFrameAtStart), Is.EqualTo(new int?[] { 100, null }));
                Assert.That(rows.Select(row => row.UnityFrameAtEnd), Is.All.EqualTo(105));
                Assert.That(rows.Select(row => row.StartTimestampUtcTicks), Is.EqualTo(starts));
                Assert.That(rows[0].SessionId, Is.Not.Empty);
                Assert.That(rows[0].ProducerSequence, Is.GreaterThan(0));
                Assert.That(rows[1].ProducerSequence, Is.GreaterThan(rows[0].ProducerSequence));
            }
            finally
            {
                UnityPlayerLoopFrameObservation.ResetForTests();
                release.TrySetResult();
                Factory.OnCreated = null;
            }
        });

        [UnityTest]
        public IEnumerator UndefinedIdentityUsesExistingAdmission() => UniTask.ToCoroutine(() => ExerciseUndefinedIdentity(true));

        [UnityTest]
        public IEnumerator OffAndSummaryAreSilent() => UniTask.ToCoroutine(async () =>
        {
            foreach (var level in new[] { TelemetryLevel.Off, TelemetryLevel.Summary })
            {
                AppTelemetry.Level = level;
                await ExerciseOutcomes(false);
                await ExerciseJoin(false);
                await ExerciseUndefinedIdentity(false);
            }
            Assert.That(_requestBuilds, Is.Zero);
        });

        [UnityTest]
        public IEnumerator RaisedLevelDoesNotBackfill() => UniTask.ToCoroutine(async () =>
        {
            await ChangeLevelBeforePublish(TelemetryLevel.Off, TelemetryLevel.Verbose);
            await ChangeLevelBeforePublish(TelemetryLevel.Summary, TelemetryLevel.Verbose);
        });

        [UnityTest]
        public IEnumerator LoweredLevelSuppressesPublish() => UniTask.ToCoroutine(async () =>
        {
            await ChangeLevelBeforePublish(TelemetryLevel.Verbose, TelemetryLevel.Off);
            await ChangeLevelBeforePublish(TelemetryLevel.Verbose, TelemetryLevel.Summary);
        });

        [UnityTest]
        public IEnumerator ThrowingBuilderDoesNotChangeOutcomes() => UniTask.ToCoroutine(async () =>
        {
            foreach (var removeBeforeReady in new[] { false, true })
            {
                var baseline = await CompletePair(removeBeforeReady, false);
                var observed = await CompletePair(removeBeforeReady, true);
                Assert.That(observed, Is.EqualTo(baseline));
                Assert.That(observed, Has.Length.EqualTo(2));
                Assert.That(observed.Select(row => row.Status), Is.All.EqualTo(
                    removeBeforeReady ? SceneRequestStatus.NotReady : SceneRequestStatus.Ready));
                if (removeBeforeReady) Assert.That(observed.Select(row => row.Reason), Is.All.EqualTo(SceneEndReason.Removed));
            }
        });

        private async UniTask ExerciseOutcomes(bool emitted)
        {
            _sink.ClearRecords();
            using (var director = SetupSingleScene())
            {
                CountBuilds(director);
                var ready = director.Add(Identity);
                await AssertOutcome(director, ready, "Ready", emitted);
                _sink.ClearRecords();
                await director.AddScene(Identity, null, CancellationToken.None);
                Assert.That(Rows(Identity), Is.Empty, "legacy AlreadyActive creates no request");
                await director.Remove(ready.Instance!);
            }

            using (var director = SetupSingleScene())
            using (var cancel = new CancellationTokenSource())
            {
                CountBuilds(director);
                var entered = new UniTaskCompletionSource();
                Factory.OnCreated = scene => scene.PreLoadAction = async token =>
                {
                    entered.TrySetResult();
                    await UniTask.WaitUntilCanceled(token);
                    token.ThrowIfCancellationRequested();
                };
                var withdrawn = director.Add(Identity, cancel.Token);
                await entered.Task;
                cancel.Cancel();
                await AssertOutcome(director, withdrawn, "Withdrawn", emitted);
                await withdrawn.Instance!.WhenEnded;
                Factory.OnCreated = null;
            }

            _sink.ClearRecords();
            using (var director = SetupSingleScene())
            {
                CountBuilds(director);
                var entered = new UniTaskCompletionSource();
                var release = GatePreLoad(entered);
                var requested = director.Add(Identity);
                try
                {
                    await entered.Task;
                    var removal = director.Remove(requested.Instance!);
                    release.TrySetResult();
                    await removal;
                    await AssertOutcome(director, requested, "NotReady.Removed", emitted);
                }
                finally { release.TrySetResult(); Factory.OnCreated = null; }
            }

            _sink.ClearRecords();
            using (var director = SetupSingleScene())
            {
                CountBuilds(director);
                var physical = new UniTaskCompletionSource();
                director.SceneLoadGates.Add(Identity, physical);
                var requested = director.Add(Identity);
                try
                {
                    await UniTask.WaitUntil(() => director.GetSceneState(Identity) == SceneState.Loading);
                    var removal = director.Remove(requested.Instance!);
                    physical.TrySetResult();
                    await removal;
                    await AssertOutcome(director, requested, "Ready", emitted);
                }
                finally { physical.TrySetResult(); }
            }

            _sink.ClearRecords();
            using (var director = SetupParentChild(childLoadType: LoadType.OnDemand))
            {
                CountBuilds(director);
                var entered = new UniTaskCompletionSource();
                var release = GatePreLoad(entered);
                var parent = director.Add("Parent");
                try
                {
                    await entered.Task;
                    var child = director.AddChild(parent.Instance!, "Child");
                    var removal = director.Remove(parent.Instance!);
                    await AssertOutcome(director, director.AddChild(parent.Instance!, "Child"), "Rejected.ParentLeaving",
                        emitted, onlyStage: true);
                    release.TrySetResult();
                    await removal;
                    await AssertOutcome(director, child, "NotReady.ParentRemoved", emitted, onlyStage: true);
                    Assert.That(Rows("Child"), Has.Length.EqualTo(emitted ? 2 : 0));
                }
                finally { release.TrySetResult(); Factory.OnCreated = null; }
            }

            _sink.ClearRecords();
            using (var director = SetupSingleScene())
            {
                CountBuilds(director);
                Factory.OnCreated = scene => scene.PreLoadAction =
                    _ => UniTask.FromException(new InvalidOperationException("request telemetry preload failure"));
                LogAssert.Expect(LogType.Exception, new Regex("request telemetry preload failure"));
                await AssertOutcome(director, director.Add(Identity), "NotReady.Failed", emitted);
                Factory.OnCreated = null;
                _sink.ClearRecords();

                director.Dispose();
                await AssertOutcome(director, director.Add(Identity), "Rejected.DirectorClosed", emitted);
            }

            var synthetic = new SceneRequest("UnknownReason", null, false, default);
            synthetic.Fix(SceneAddOutcome.NotReady(null, new SceneEnd((SceneEndReason)int.MaxValue, false, null), null));
            synthetic.Publish();
            synthetic.Publish();
            Assert.That(Rows(synthetic.Identity).Select(row => row.Payload.Stage),
                Is.EqualTo(emitted ? new[] { "NotReady.Unknown" } : Array.Empty<string>()));
        }

        private async UniTask ExerciseJoin(bool emitted)
        {
            _sink.ClearRecords();
            using var director = SetupSingleScene();
            CountBuilds(director);
            var entered = new UniTaskCompletionSource();
            var release = GatePreLoad(entered);
            var first = director.Add(Identity);
            try
            {
                await entered.Task;
                var second = director.Add(Identity);
                Assert.That(second.Instance, Is.SameAs(first.Instance));
                var sequence = first.Instance!.Sequence;
                int MatchingRowCount() => Rows(Identity).Count(row =>
                    row.Payload.InstanceSequence == sequence &&
                    row.Payload.StreamingStats.DirectorObservationId == director.DirectorObservationId);

                var observed = new[] { -1, -1 };
                var firstWaiter = first.AsUniTask(_ => observed[0] = MatchingRowCount());
                var secondWaiter = second.AsUniTask(_ => observed[1] = MatchingRowCount());
                release.TrySetResult();
                await firstWaiter;
                await secondWaiter;
                Assert.That(observed, Is.EqualTo(emitted ? new[] { 1, 2 } : new[] { 0, 0 }),
                    "each synchronous waiter sees its own row and all previously published rows");
                var rows = Rows(Identity);
                Assert.That(rows, Has.Length.EqualTo(emitted ? 2 : 0));
                if (emitted)
                {
                    Assert.That(rows.Select(row => row.Payload.Stage), Is.All.EqualTo("Ready"));
                    Assert.That(rows.Select(row => row.Payload.InstanceSequence), Is.All.EqualTo(first.Instance!.Sequence));
                    Assert.That(StartOf(rows[1]), Is.GreaterThanOrEqualTo(StartOf(rows[0])));
                }

                _sink.ClearRecords();
                var late = director.Add(Identity);
                Assert.That(late.Status, Is.EqualTo(SceneRequestStatus.Ready));
                await AssertOutcome(director, late, "Ready", emitted);
            }
            finally { release.TrySetResult(); Factory.OnCreated = null; }
        }

        private async UniTask ExerciseUndefinedIdentity(bool emitted)
        {
            _sink.ClearRecords();
            using var director = SetupSingleScene();
            CountBuilds(director);
            Assert.Throws<ArgumentException>(() => director.Add(Missing));
            Assert.That(Rows(Missing), Is.Empty);

            try
            {
                await director.AddScene(Missing, null, CancellationToken.None);
                Assert.Fail("legacy AddScene must report the missing resource");
            }
            catch (InvalidOperationException ex)
            {
                Assert.That(ex.Message, Does.Contain(Missing));
            }

            var rows = Rows(Missing);
            Assert.That(rows, Has.Length.EqualTo(emitted ? 1 : 0));
            if (emitted)
            {
                var row = rows.Single();
                Assert.That(row.Payload.Stage, Is.EqualTo("NotReady.Failed"));
                Assert.That(row.Payload.InstanceSequence, Is.GreaterThan(0));
                Assert.That(row.Payload.StreamingStats.DirectorObservationId, Is.EqualTo(director.DirectorObservationId));
            }
        }

        private async UniTask ChangeLevelBeforePublish(TelemetryLevel start, TelemetryLevel finish)
        {
            _sink.ClearRecords();
            AppTelemetry.Level = start;
            using var director = SetupSingleScene();
            CountBuilds(director);
            var entered = new UniTaskCompletionSource();
            var release = GatePreLoad(entered);
            var request = director.Add(Identity);
            try
            {
                await entered.Task;
                AppTelemetry.Level = finish;
            }
            finally { release.TrySetResult(); Factory.OnCreated = null; }

            await AssertOutcome(director, request, "Ready", false);
            Assert.That(_requestBuilds, Is.Zero);
        }

        private async UniTask<(int Index, SceneRequestStatus Status, SceneEndReason? Reason)[]> CompletePair(
            bool removeBeforeReady, bool throwFromBuilder)
        {
            using var director = SetupSingleScene();
            var failures = 0;
            if (throwFromBuilder)
            {
                director.TelemetryBuilders.Request = (_, _, _, _, _) =>
                {
                    failures++;
                    throw new InvalidOperationException("request builder failure");
                };
            }
            var entered = new UniTaskCompletionSource();
            var release = GatePreLoad(entered);
            var first = director.Add(Identity);
            var seen = new List<(int, SceneRequestStatus, SceneEndReason?)>();

            async UniTask Observe(SceneRequest request, int index)
            {
                var outcome = await request.Outcome;
                seen.Add((index, outcome.Status, outcome.End?.Reason));
            }

            try
            {
                await entered.Task;
                var second = director.Add(Identity);
                var firstWaiter = Observe(first, 1);
                var secondWaiter = Observe(second, 2);
                var removal = removeBeforeReady ? director.Remove(first.Instance!) : null;
                release.TrySetResult();
                var completed = await UniTask.WhenAny(UniTask.WhenAll(firstWaiter, secondWaiter),
                    UniTask.DelayFrame(120, PlayerLoopTiming.Update));
                Assert.That(completed, Is.Zero, "both request waiters complete even if telemetry throws");
                if (removal != null) await removal;
                Assert.That(failures, Is.EqualTo(throwFromBuilder ? 2 : 0));
                return seen.ToArray();
            }
            finally { release.TrySetResult(); Factory.OnCreated = null; }
        }

        private UniTaskCompletionSource GatePreLoad(UniTaskCompletionSource entered)
        {
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.PreLoadAction = _ =>
            {
                entered.TrySetResult();
                return release.Task;
            };
            return release;
        }

        private void CountBuilds(SceneDirector director)
        {
            var original = director.TelemetryBuilders.Request;
            director.TelemetryBuilders.Request = (identity, sequence, directorId, outcome, start) =>
            {
                _requestBuilds++;
                return original(identity, sequence, directorId, outcome, start);
            };
        }

        private async UniTask AssertOutcome(SceneDirector director, SceneRequest request, string stage, bool emitted,
            bool onlyStage = false)
        {
            var outcome = await request.Outcome;
            var rows = Rows(request.Identity);
            if (onlyStage) rows = rows.Where(row => row.Payload.Stage == stage).ToArray();
            Assert.That(rows, Has.Length.EqualTo(emitted ? 1 : 0), stage);
            if (!emitted) return;

            var row = rows.Single();
            Assert.That(row.Payload.Stage, Is.EqualTo(stage));
            Assert.That(row.Level, Is.EqualTo(TelemetryLevel.Verbose));
            Assert.That(row.Kind, Is.EqualTo(TelemetryKind.Span));
            Assert.That(row.Payload.Shape, Is.EqualTo(TelemetryPayloadShape.Lifecycle));
            Assert.That(row.IsSuccess, Is.EqualTo(outcome.Status == SceneRequestStatus.Ready));
            Assert.That(row.Payload.InstanceSequence, Is.EqualTo(request.Instance?.Sequence ?? 0));
            Assert.That(row.Payload.StreamingStats.DirectorObservationId,
                Is.EqualTo(request.Instance == null ? (long?)null : director.DirectorObservationId));
            Assert.That(row.Payload.StreamingStats.ObservationMicroseconds, Is.Not.Null);
            Assert.That(row.ElapsedMs, Is.GreaterThanOrEqualTo(0));
        }

        private TelemetryRecord[] Rows(string identity) => _sink.Records.Where(row =>
            row.Name == TelemetryStartType.SceneRequest && row.Payload.TargetIdentity == identity).ToArray();

        private static long EndOf(TelemetryRecord row) => row.Payload.StreamingStats.ObservationMicroseconds!.Value;

        private static long StartOf(TelemetryRecord row) => EndOf(row) - (long)Math.Round(row.ElapsedMs * 1000);
    }
}
