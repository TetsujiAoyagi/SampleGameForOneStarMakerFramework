#nullable enable

using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Debug;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;

namespace OneStarMaker.Tests.Profiler
{
    public sealed class ProfilerTelemetryEmitterOffTests
    {
        [Test]
        public void OffSkipsSources()
        {
            var savedLevel = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                int frames = 0, clocks = 0, samples = 0, gcReads = 0, gcCount = 0;
                var sampler = new FrameTimeSampler();
                var source = new UiSpy();
                using var emitter = new ProfilerTelemetryEmitter(sampler, source, null, null, () => ++frames,
                    () => ++clocks * Stopwatch.Frequency, () => samples++, () => { gcReads++; return gcCount; });
                emitter.OnElementLateUpdate(default);
                Assert.That((frames, clocks, samples, gcReads, source.Calls), Is.EqualTo((1, 1, 1, 1, 1)));
                sampler.SummaryUpdated = true;
                gcCount = 100;
                AppTelemetry.Level = TelemetryLevel.Off;
                emitter.OnElementLateUpdate(default);
                emitter.OnElementLateUpdate(default);
                Assert.That((frames, clocks, samples, gcReads, source.Calls), Is.EqualTo((1, 1, 1, 1, 1)));
                Assert.That(sink.Records, Is.Empty);
                AppTelemetry.Level = TelemetryLevel.Verbose;
                emitter.OnElementLateUpdate(default);
                Assert.That(sink.Records.Any(row => row.Name is TelemetryStartType.ProfilerSummary or TelemetryStartType.GcSpike), Is.False);
                emitter.OnElementLateUpdate(default);
                Assert.That((frames, clocks, samples, gcReads, source.Calls), Is.EqualTo((3, 3, 2, 3, 3)));

                MeasureLocalUpdates();
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = savedLevel;
            }
        }

        private static void MeasureLocalUpdates()
        {
            var elapsed = new long[3, 5];
            var ui = new UiSpy();
            int frame = 0;
            using var emitter = new ProfilerTelemetryEmitter(new FrameTimeSampler(), ui, null, null, () => frame,
                () => frame * (Stopwatch.Frequency / 60), () => { }, () => 0);

            void Run(int mode)
            {
                AppTelemetry.Level = mode == 2 ? TelemetryLevel.Verbose : TelemetryLevel.Off;
                for (int i = 0; i < 240; i++)
                {
                    frame++;
                    if (mode != 0) emitter.OnElementLateUpdate(default);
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

            string[] labels = { "control", "Off", "Verbose" };
            for (int mode = 0; mode < labels.Length; mode++)
            {
                int before = ui.Calls;
                Run(mode);
                var ticks = Enumerable.Range(0, 5).Select(repeat => elapsed[mode, repeat]).ToArray();
                TestContext.WriteLine($"Profiler adapter {labels[mode]}: ticks [{string.Join(", ", ticks)}], " +
                    $"median {ticks.OrderBy(value => value).ElementAt(2)}, UI calls {ui.Calls - before}; frequency {Stopwatch.Frequency} Hz; Mono bytes unavailable.");
            }
        }

        private sealed class UiSpy : IProfilerUiCostSource
        {
            internal int Calls { get; private set; }
            public ProfilerUiCostSnapshot Capture()
            {
                Calls++;
                return default;
            }
        }
    }
}
