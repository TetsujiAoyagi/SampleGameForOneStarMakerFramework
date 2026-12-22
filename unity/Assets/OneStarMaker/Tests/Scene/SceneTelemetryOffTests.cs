#nullable enable

using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    public sealed class SceneTelemetryOffTests : SceneDirectorTestBase
    {
        private const string Identity = "TestScene";

        [UnityTest]
        public IEnumerator OffSkipsObservationAcrossOutcomes()
            => UniTask.ToCoroutine(async () =>
        {
            var level = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                foreach (var current in new[] { TelemetryLevel.Off, TelemetryLevel.Verbose })
                {
                    await CheckNormalCancelAndFailure(current, sink);
                }

                await CompleteInFlightSpanWhileOff(sink);
                await PreserveDeferredRemoveLevel(sink);
                CheckPhaseAssembly(sink);
                MeasurePhaseAdapter(sink);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });

        private async UniTask CheckNormalCancelAndFailure(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var failure = new InvalidOperationException("fake scene body failed");
            var gate = new UniTaskCompletionSource();
            var entered = new UniTaskCompletionSource();
            int memoryCalls = 0;
            director.CaptureTelemetryMemory = () => { memoryCalls++; return default; };
            AppTelemetry.Level = level;
            sink.ClearRecords();
            try
            {
                await director.AddScene(Identity, null, CancellationToken.None);
                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                await director.UnloadScene(Identity);
                Assert.That(director.ContainsScene(Identity), Is.False);

                Factory.OnCreated = scene => scene.PreLoadAction = async ct =>
                {
                    entered.TrySetResult();
                    await gate.Task;
                    ct.ThrowIfCancellationRequested();
                };
                var canceled = director.AddScene(Identity, null, CancellationToken.None);
                await entered.Task;
                await director.UnloadScene(Identity);
                gate.TrySetResult();
                await canceled;
                Assert.That(director.ContainsScene(Identity), Is.False);

                Factory.OnCreated = scene => scene.LoadedAction = _ => UniTask.FromException(failure);
                Exception? actual = null;
                try { await director.AddScene(Identity, null, CancellationToken.None); }
                catch (Exception ex) { actual = ex; }
                Assert.That(actual, Is.SameAs(failure));
                Assert.That(director.ContainsScene(Identity), Is.False);

                if (level == TelemetryLevel.Off)
                {
                    Assert.That(memoryCalls, Is.Zero);
                    Assert.That(sink.Records, Is.Empty);
                }
                else
                {
                    Assert.That(memoryCalls, Is.GreaterThan(0));
                    CollectionAssert.IsSubsetOf(new[] { "Completed", "Canceled", "Failed" },
                        sink.Records.Where(row => row.Name == TelemetryStartType.SceneLoad).Select(row => row.Payload.Stage).ToArray());
                    Assert.That(sink.Records.Any(row => row.Name == TelemetryStartType.ScenePhase), Is.True);
                }
            }
            finally
            {
                gate.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask CompleteInFlightSpanWhileOff(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            int memoryCalls = 0;
            int closedSpans = 0;
            director.LoadSpanClosedWhileOff = span =>
            {
                closedSpans++;
                Assert.That(span.Name, Is.EqualTo(TelemetryStartType.SceneLoad));
                Assert.That(AppTelemetry.CurrentSpanId, Is.Null);
            };
            director.CaptureTelemetryMemory = () => { memoryCalls++; return default; };
            Factory.OnCreated = scene => scene.LoadedAction = _ =>
            {
                entered.TrySetResult();
                return release.Task;
            };

            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                var add = director.AddScene(Identity, null, CancellationToken.None);
                await entered.Task;
                Assert.That(memoryCalls, Is.EqualTo(1));
                sink.ClearRecords();

                AppTelemetry.Level = TelemetryLevel.Off;

                release.TrySetResult();
                await add;
                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                Assert.That(memoryCalls, Is.EqualTo(1));
                Assert.That(closedSpans, Is.EqualTo(1));
                Assert.That(sink.Records, Is.Empty);
                await director.UnloadScene(Identity);
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private static void CheckPhaseAssembly(FakeTelemetrySink sink)
        {
            int phaseCalls = 0;
            int recordCalls = 0;
            var observer = new SceneTelemetry(Identity, 1, 1, () => phaseCalls++, () => recordCalls++);
            sink.ClearRecords();
            AppTelemetry.Level = TelemetryLevel.Off;
            observer.OnPhaseEnded(SceneState.Initializing, 1, SceneState.Stable);
            SceneTelemetry.Write(TelemetryStartType.ScenePhase, Identity, "test", 0, 0, 0, true,
                TelemetryLevel.Verbose, recordAssembly: () => recordCalls++);
            Assert.That(phaseCalls, Is.Zero);
            Assert.That(recordCalls, Is.Zero);
            Assert.That(sink.Records, Is.Empty);

            AppTelemetry.Level = TelemetryLevel.Verbose;
            observer.OnPhaseEnded(SceneState.Initializing, 1, SceneState.Stable);
            Assert.That(phaseCalls, Is.EqualTo(1));
            Assert.That(recordCalls, Is.EqualTo(1));
            Assert.That(sink.Records.Count, Is.EqualTo(1));
        }

        private async UniTask PreserveDeferredRemoveLevel(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var scenes = (IScenes)director;
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.StabledAction = () =>
            {
                entered.TrySetResult();
                return release.Task;
            };
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                var add = scenes.Add(Identity);
                await entered.Task;
                var instance = add.Instance!;
                Assert.That(instance.HasReachedReady, Is.False);

                sink.ClearRecords();
                AppTelemetry.Level = TelemetryLevel.Off;
                var removal = scenes.Remove(instance, options: new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose });
                Assert.That(sink.Records, Is.Empty);
                var deferred = (SceneInstance)instance;
                Assert.That(deferred.RemoveTelemetryLevel, Is.EqualTo(TelemetryLevel.Verbose));
                AppTelemetry.Level = TelemetryLevel.Verbose;
                release.TrySetResult();
                var end = await removal;
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(end.ReachedReady, Is.True);
                Assert.That(director.ContainsScene(Identity), Is.False);
                // Ended can resume this continuation before the removal's telemetry finally runs.
                Assert.That(deferred.ReadyRemoval.HasValue, Is.True);
                await deferred.ReadyRemoval!.Value;
                var row = sink.Records.Single(record => record.Name == TelemetryStartType.SceneUnload &&
                    record.Payload.Stage == "Completed");
                Assert.That(row.Payload.InstanceSequence, Is.EqualTo(instance.Sequence));
                Assert.That(row.Level, Is.EqualTo(TelemetryLevel.Verbose));
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private static void MeasurePhaseAdapter(FakeTelemetrySink sink)
        {
            var observer = new SceneTelemetry(Identity, 1, 1);
            var elapsed = new long[3, 5];
            string[] labels = { "control", "Off", "Verbose" };
            int phaseTransitions = 0;
            void Run(int mode)
            {
                AppTelemetry.Level = mode == 2 ? TelemetryLevel.Verbose : TelemetryLevel.Off;
                for (int i = 0; i < 240; i++)
                {
                    phaseTransitions++;
                    if (mode != 0) observer.OnPhaseEnded(SceneState.Initializing, 1, SceneState.Stable);
                }
            }

            for (int mode = 0; mode < 3; mode++) Run(mode);
            for (int repeat = 0; repeat < 5; repeat++)
            for (int offset = 0; offset < 3; offset++)
            {
                int mode = (repeat + offset) % 3;
                long start = Stopwatch.GetTimestamp();
                Run(mode);
                elapsed[mode, repeat] = Stopwatch.GetTimestamp() - start;
            }

            for (int mode = 0; mode < labels.Length; mode++)
            {
                sink.ClearRecords();
                Run(mode);
                var ticks = Enumerable.Range(0, 5).Select(repeat => elapsed[mode, repeat]).ToArray();
                TestContext.WriteLine($"Scene phase adapter {labels[mode]}: ticks [{string.Join(", ", ticks)}], " +
                    $"median {ticks.OrderBy(value => value).ElementAt(2)}, records {sink.Records.Count}; frequency {Stopwatch.Frequency} Hz; Mono bytes unavailable.");
            }
            Assert.That(phaseTransitions, Is.EqualTo(240 * (3 + 15 + 3)));
        }
    }
}
