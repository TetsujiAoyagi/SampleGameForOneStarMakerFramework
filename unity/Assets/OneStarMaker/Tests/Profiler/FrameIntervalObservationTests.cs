#nullable enable

using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Debug;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;

namespace OneStarMaker.Tests.Profiler
{
    public sealed class FrameIntervalObservationTests
    {
        [Test]
        public void WindowCountsSlotsAndEdges()
        {
            var observation = new FrameIntervalObservation(1_000_000, false);
            Assert.That(observation.Observe(10, 0), Is.Null);
            long ticks = 0;
            int[] values = { 0, 24999, 25000, 25001, 41666, 41667, 41668, 58332, 58333, 58334, 70000 };
            for (int i = 0; i < values.Length; i++)
                Assert.That(observation.Observe(11 + i, ticks += values[i]), Is.Null);
            Assert.That(observation.Observe(21, ticks + 200_000), Is.Null, "a duplicate must preserve the clock baseline");
            Assert.That(observation.Observe(22, ticks += 60000), Is.Null);
            Assert.That(observation.Observe(23, --ticks), Is.Null);
            Assert.That(observation.Observe(25, ticks += 40000), Is.Null);

            var first = observation.Observe(135, ticks + 1)!.Value;
            Assert.That(first.FirstFrame, Is.EqualTo(10));
            Assert.That(first.LastFrame, Is.EqualTo(129));
            Assert.That(first.ValidSlots, Is.EqualTo(12));
            Assert.That(first.MissingSlots, Is.EqualTo(108));
            Assert.That(new[] { first.FramesUnder25000, first.FramesUnder41667, first.FramesUnder58333, first.FramesAtLeast58333 },
                Is.EqualTo(new[] { 2, 3, 3, 4 }));
            Assert.That(first.FramesAtLeast16667, Is.EqualTo(11));
            Assert.That(first.FramesAtLeast33334, Is.EqualTo(8));
            Assert.That(first.ObservationMicroseconds, Is.EqualTo(ticks + 1));
            Assert.That(first.MaxIntervalMicroseconds, Is.EqualTo(70000));
            var second = observation.Observe(249, ticks + 2)!.Value;
            Assert.That(second.FirstFrame, Is.EqualTo(130));
            Assert.That(second.LastFrame, Is.EqualTo(249));
            Assert.That(second.ValidSlots, Is.Zero);
            Assert.That(second.MissingSlots, Is.EqualTo(120));
            Assert.That(second.MaxIntervalMicroseconds, Is.Null);

            Assert.That(observation.Observe(250, ticks + 3), Is.Null);
            Assert.That(observation.Observe(370, ticks + 4), Is.Null, "120-frame gap discards the open window");
            var third = observation.Observe(489, ticks + 5)!.Value;
            Assert.That(third.FirstFrame, Is.EqualTo(370));
            Assert.That(third.LastFrame, Is.EqualTo(489));
            Assert.That(third.MissingSlots, Is.EqualTo(120));
            observation.ResetWindow();
            observation.Observe(490, ticks + 6);
            observation.Observe(491, ticks + 7);
            var resumed = observation.Observe(609, ticks + 8)!.Value;
            Assert.That(resumed.FirstFrame, Is.EqualTo(490));
            Assert.That(resumed.ValidSlots, Is.EqualTo(1));
            Assert.That(resumed.MaxIntervalMicroseconds, Is.EqualTo(1));
        }

        [Test]
        public void WindowCountsBudgetOverruns()
        {
            var observation = new FrameIntervalObservation(1_000_000, false);
            observation.Observe(0, 0);
            long ticks = 0;
            int[] intervals = { 16666, 16667, 33333, 33334 };
            for (var frame = 1; frame <= 119; frame++)
            {
                var interval = intervals[(frame - 1) % intervals.Length];
                ticks += interval;
                var closed = observation.Observe(frame, ticks);
                if (frame == 119)
                {
                    Assert.That(closed, Is.Not.Null);
                    Assert.That(closed!.Value.FramesAtLeast16667, Is.EqualTo(89));
                    Assert.That(closed.Value.FramesAtLeast33334, Is.EqualTo(29));
                }
            }
        }

        [Test]
        public void WindowTimestampUsesClosingObservation()
        {
            const long frequency = 10_000_000;
            var exact = new FrameIntervalObservation(frequency, false);
            Assert.That(exact.Observe(0, 5011), Is.Null);
            Assert.That(exact.Observe(118, 5129), Is.Null);
            var atEnd = exact.Observe(119, 5130);
            Assert.That(atEnd, Is.Not.Null);
            Assert.That(atEnd!.Value.ObservationMicroseconds, Is.EqualTo(513));

            var overshoot = new FrameIntervalObservation(frequency, false);
            Assert.That(overshoot.Observe(0, 5000), Is.Null);
            Assert.That(overshoot.Observe(118, 5119), Is.Null);
            var pastEnd = overshoot.Observe(120, 5120);
            Assert.That(pastEnd, Is.Not.Null);
            Assert.That(pastEnd!.Value.ObservationMicroseconds, Is.EqualTo(512));
        }

        [Test]
        public void CaptureRespectsLimitAndDoesNotResume()
        {
            RunCapture(TelemetryLevel.Verbose, null, -1, 600);
            foreach (var startup in new[] { TelemetryLevel.Summary, TelemetryLevel.Off })
                RunCapture(startup, null, -1, 0);
            foreach (var interruption in new[] { TelemetryLevel.Summary, TelemetryLevel.Off })
            {
                RunCapture(TelemetryLevel.Verbose, interruption, 490, 0); // Waiting.
                RunCapture(TelemetryLevel.Verbose, interruption, 550, 0); // Collecting.
                RunCapture(TelemetryLevel.Verbose, interruption, 621, 8); // Sending.
            }
        }

        private static void RunCapture(TelemetryLevel startup, TelemetryLevel? interruption, int interruptedFrame, int expectedRows)
        {
            var original = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                int frame = 0;
                AppTelemetry.Level = startup;
                using var emitter = new ProfilerTelemetryEmitter(new FrameTimeSampler(), new EmptyUi(),
                    "Cell", null, () => frame, () => frame * (Stopwatch.Frequency / 100), () => { }, () => 0);
                AppTelemetry.Level = TelemetryLevel.Verbose;
                string session = UnitySessionCorrelationContext.SessionId;
                // Direct sink input keeps the test's foreign session and missing frame values intact.
                using (var probe = new FrameCaptureTrigger(session, "Cell"))
                {
                    probe.Write(Load(session, 91, "Other", "Completed", 490, 500));
                    probe.Write(Load("foreign", 92, "Cell", "Completed", 490, 500));
                    probe.Write(Load(session, 93, "Cell", "Joined", 490, 500));
                    probe.Write(Load(session, 94, "Cell", "Completed", null, 500));
                    probe.Write(Load(session, 95, "Cell", "Completed", 490, null));
                    Assert.That(probe.TryTake(out _), Is.False);
                    probe.Write(Load(session, 96, "Cell", "Completed", 490, 500));
                    probe.Write(Load(session, 97, "Cell", "Completed", 495, 501));
                    Assert.That(probe.TryTake(out var cue), Is.True);
                    Assert.That(cue, Is.EqualTo((500, 96L)));
                    probe.Dispose();
                    probe.Write(Load(session, 98, "Cell", "Completed", 500, 502));
                    Assert.That(probe.TryTake(out _), Is.False);
                }

                long firstTrigger = UnitySessionCorrelationContext.NextProducerSequence();
                int previous = 0;
                for (; frame < 720; frame++)
                {
                    if (frame == 300) continue; // Both the unobserved slot and its landing lack an interval.
                    if (frame == 500)
                        AppTelemetry.WriteRecord(Load(session, firstTrigger, "Cell", "Completed", 490, frame));
                    if (frame == 650)
                        AppTelemetry.WriteRecord(Load(session, UnitySessionCorrelationContext.NextProducerSequence(),
                            "Cell", "Completed", 640, 650));
                    AppTelemetry.Level = frame == interruptedFrame ? interruption!.Value : TelemetryLevel.Verbose;
                    emitter.OnElementLateUpdate(default);
                    int count = sink.Records.Count(row => row.Name == TelemetryStartType.FrameIntervalCapture);
                    Assert.That(count - previous, Is.InRange(0, 8));
                    if (frame < 620) Assert.That(count, Is.Zero);
                    previous = count;
                }
                var summaries = sink.Records.Where(row => row.Name == TelemetryStartType.FrameIntervalSummary).ToArray();
                Assert.That(summaries, Is.Not.Empty);
                Assert.That(summaries.All(row => row.Level == TelemetryLevel.Summary && row.Kind == TelemetryKind.Sample), Is.True);
                var capture = sink.Records.Where(row => row.Name == TelemetryStartType.FrameIntervalCapture).ToArray();
                Assert.That(capture.Length, Is.EqualTo(expectedRows));
                if (expectedRows != 600) return;
                Assert.That(capture[0].SpanId, Is.EqualTo(capture[0].TraceId));
                Assert.That(capture.All(row => row.TraceId == capture[0].TraceId && row.SessionId == session), Is.True);
                Assert.That(capture[0].Payload.Stage, Is.EqualTo("Start"));
                Assert.That(capture[0].Payload.FrameInterval.TriggerProducerSequence, Is.EqualTo(firstTrigger));
                Assert.That(capture[0].Payload.FrameInterval.FirstFrame, Is.EqualTo(21));
                Assert.That(capture[^1].Payload.Stage, Is.EqualTo("End"));
                Assert.That(capture[^1].Payload.FrameInterval.LastFrame, Is.EqualTo(620));
                Assert.That(capture[^1].Payload.FrameInterval.MissingSlots, Is.EqualTo(2));
                Assert.That(capture[^1].Payload.FrameInterval.ValidSlots, Is.EqualTo(598));
                Assert.That(capture.Skip(1).Take(598).Select(row => row.Payload.FrameInterval.UnityFrame),
                    Is.EqualTo(Enumerable.Range(21, 600).Where(slot => slot != 300 && slot != 301)));
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        }

        private static TelemetryRecord Load(string session, long sequence, string target, string stage, int? start, int? end)
            => new(100, 101, -1, TelemetryStartType.SceneLoad, 1, 2, 0, true, null, TelemetryLevel.Summary,
                default, session, sequence, start, end, payload: TelemetryPayload.ForLifecycle(target, stage));

        private sealed class EmptyUi : IProfilerUiCostSource
        {
            public ProfilerUiCostSnapshot Capture() => default;
        }
    }
}
