#nullable enable

using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OneStarMaker.Debug;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;

namespace OneStarMaker.Tests.Profiler
{
    public sealed class ProfilerTelemetryEmitterOffTests
    {
        /// <summary>既定の閾値（1 フレームに 1 回）を確実に超える GC の回数。</summary>
        private const int SpikeDelta = 100;

        [Test]
        public void OffSkipsSources()
        {
            var savedLevel = AppTelemetry.Level;
            var savedThresholds = AppTelemetry.Thresholds;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                // 閾値が無いと送出の判定は常に「出さない」になり、復帰時のリセットの有無を見分けられない。
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(Array.Empty<IConfigProvider>()));
                AppTelemetry.Level = TelemetryLevel.Verbose;
                int frames = 0, clocks = 0, samples = 0, gcReads = 0, gcCount = 0;
                var sampler = new FrameTimeSampler();
                var source = new UiSpy();
                using var emitter = new ProfilerTelemetryEmitter(sampler, source, null, null, () => ++frames,
                    () => ++clocks * Stopwatch.Frequency, () => samples++, () => { gcReads++; return gcCount; });
                Assert.That(gcReads, Is.EqualTo(1), "an enabled start takes its GC baseline at construction");
                emitter.OnElementLateUpdate(default);
                Assert.That((frames, clocks, samples, gcReads, source.Calls), Is.EqualTo((1, 1, 1, 2, 1)));
                sampler.SummaryUpdated = true;
                var pendingFrames = typeof(FrameTimeSampler).GetField("_summaryFrameCount", BindingFlags.Instance | BindingFlags.NonPublic)!;
                pendingFrames.SetValue(sampler, 7);
                gcCount = SpikeDelta;
                AppTelemetry.Level = TelemetryLevel.Off;
                emitter.OnElementLateUpdate(default);
                emitter.OnElementLateUpdate(default);
                Assert.That((frames, clocks, samples, gcReads, source.Calls), Is.EqualTo((1, 1, 1, 2, 1)));
                Assert.That(sink.Records, Is.Empty);
                AppTelemetry.Level = TelemetryLevel.Verbose;
                emitter.OnElementLateUpdate(default);
                Assert.That(CountRows(sink, TelemetryStartType.ProfilerSummary), Is.Zero, "a summary from before the pause is not sent");
                Assert.That(CountRows(sink, TelemetryStartType.GcSpike), Is.Zero, "collections during the pause are not a spike");
                Assert.That(pendingFrames.GetValue(sampler), Is.EqualTo(0), "samples from before the pause are dropped");

                // 同じ個体・同じ閾値で両方が出る対照。上の 0 件が「何が起きても出ない」ためではない事を示す。
                sampler.SummaryUpdated = true;
                gcCount += SpikeDelta;
                emitter.OnElementLateUpdate(default);
                Assert.That((frames, clocks, samples, gcReads, source.Calls), Is.EqualTo((3, 3, 2, 4, 3)));
                Assert.That(CountRows(sink, TelemetryStartType.ProfilerSummary), Is.EqualTo(1));
                CheckSingleSpike(sink);

                CheckFirstFrameAfterEnabledStart(sink);
                CheckFirstFrameAfterOffStart(sink);

                AppTelemetry.Thresholds = savedThresholds;
                MeasureLocalUpdates();
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Thresholds = savedThresholds;
                AppTelemetry.Level = savedLevel;
            }
        }

        /// <summary>有効で始めた時は、構築から最初の LateUpdate までの GC を最初のフレームで送る。</summary>
        private static void CheckFirstFrameAfterEnabledStart(FakeTelemetrySink sink)
        {
            sink.ClearRecords();
            AppTelemetry.Level = TelemetryLevel.Verbose;
            int gcReads = 0, gcCount = 40;
            using var emitter = new ProfilerTelemetryEmitter(new FrameTimeSampler(), new UiSpy(), null, null, () => 1,
                () => 1, () => { }, () => { gcReads++; return gcCount; });
            gcCount += SpikeDelta;
            emitter.OnElementLateUpdate(default);
            Assert.That(gcReads, Is.EqualTo(2));
            CheckSingleSpike(sink);
        }

        /// <summary>Off で始めた時は GC を読まず、有効になった最初のフレームを新しい基準にする。</summary>
        private static void CheckFirstFrameAfterOffStart(FakeTelemetrySink sink)
        {
            sink.ClearRecords();
            AppTelemetry.Level = TelemetryLevel.Off;
            int gcReads = 0, gcCount = 40;
            using var emitter = new ProfilerTelemetryEmitter(new FrameTimeSampler(), new UiSpy(), null, null, () => 1,
                () => 1, () => { }, () => { gcReads++; return gcCount; });
            emitter.OnElementLateUpdate(default);
            Assert.That(gcReads, Is.Zero, "an Off start does not read the GC count");

            gcCount += SpikeDelta;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            emitter.OnElementLateUpdate(default);
            Assert.That(gcReads, Is.EqualTo(1));
            Assert.That(CountRows(sink, TelemetryStartType.GcSpike), Is.Zero, "the first enabled frame is the baseline");

            gcCount += SpikeDelta;
            emitter.OnElementLateUpdate(default);
            Assert.That(gcReads, Is.EqualTo(2));
            CheckSingleSpike(sink);
        }

        private static int CountRows(FakeTelemetrySink sink, TelemetryStartType name)
            => sink.Records.Count(row => row.Name == name);

        private static void CheckSingleSpike(FakeTelemetrySink sink)
            => Assert.That(sink.Records.Where(row => row.Name == TelemetryStartType.GcSpike).Select(row => row.Payload.GcGen0Delta),
                Is.EqualTo(new[] { SpikeDelta }));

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
