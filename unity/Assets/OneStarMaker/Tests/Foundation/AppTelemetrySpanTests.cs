#nullable enable

using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;

namespace OneStarMaker.Tests.Foundation
{
    /// <summary>
    /// span 終了時の副作用契約を検証する。
    ///
    /// <para>
    /// level フィルタで record を書かない場合でも current span は必ず解除する。
    /// ここを外すと、出力されないだけの span が以降のログすべてに誤った trace を付ける。
    /// </para>
    /// </summary>
    [TestFixture]
    public sealed class AppTelemetrySpanTests
    {
        [Test]
        public void DefaultPath_AllocationAndSizeObservation()
        {
            const int iterations = 10000;
            var previousLevel = AppTelemetry.Level;
            var previousThresholds = AppTelemetry.Thresholds;
            try
            {
                AppTelemetry.Thresholds = null;
                AppTelemetry.Level = TelemetryLevel.Summary;
                for (var i = 0; i < 100; i++)
                {
                    var warmup = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                    AppTelemetry.FinishSpan(warmup, default, level: TelemetryLevel.Verbose);
                }
                const Unity.Profiling.ProfilerRecorderOptions options =
                    Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame |
                    Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread;
                using var recorder = new Unity.Profiling.ProfilerRecorder(Unity.Profiling.ProfilerCategory.Internal, "GC.Alloc", 1, options);
                Assert.IsTrue(recorder.Valid);
                recorder.Start();
                var spans = new TelemetrySpan[iterations];
                System.GC.KeepAlive(spans);
                recorder.Stop();
                var arrayEvents = recorder.Count == 0 ? 0 : recorder.GetSample(0).Count;
                var spanSize = Unity.Collections.LowLevel.Unsafe.UnsafeUtility.SizeOf<TelemetrySpan>();
                Assert.Greater(arrayEvents, 0, "array allocation is the profiler positive control");
                recorder.Reset();
                recorder.Start();
                var start = System.Diagnostics.Stopwatch.GetTimestamp();
                for (var i = 0; i < iterations; i++)
                {
                    var span = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                    AppTelemetry.FinishSpan(span, default, level: TelemetryLevel.Verbose);
                }
                var end = System.Diagnostics.Stopwatch.GetTimestamp();
                recorder.Stop();
                var filteredEvents = recorder.Count == 0 ? 0 : recorder.GetSample(0).Count;
                
                AppTelemetry.Level = TelemetryLevel.Verbose;
                for (var i = 0; i < 100; i++)
                {
                    var warmup = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                    AppTelemetry.FinishSpan(warmup, default);
                }
                recorder.Reset();
                recorder.Start();
                var fullStart = System.Diagnostics.Stopwatch.GetTimestamp();
                for (var i = 0; i < iterations; i++)
                {
                    var span = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                    AppTelemetry.FinishSpan(span, default);
                }
                var fullEnd = System.Diagnostics.Stopwatch.GetTimestamp();
                recorder.Stop();
                var fullEvents = recorder.Count == 0 ? 0 : recorder.GetSample(0).Count;
                
                TestContext.WriteLine($"CLOCK_BENCH iterations={iterations} unit={recorder.UnitType} arrayEvents={arrayEvents} spanSize={spanSize} filteredEvents={filteredEvents} filteredTicks={end-start} fullEvents={fullEvents} fullTicks={fullEnd-fullStart} frequency={System.Diagnostics.Stopwatch.Frequency}");
            }
            finally { AppTelemetry.Thresholds = previousThresholds; AppTelemetry.Level = previousLevel; }
        }

        [Test]
        public void FinishSpan_FilteredLevel_ClearsCurrentSpanWithoutWriting()
        {
            var sink = new FakeTelemetrySink();
            var originalLevel = AppTelemetry.Level;

            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                AppTelemetry.AddSink(sink);

                var span = AppTelemetry.StartSpan(TelemetryStartType.SceneTransition, tags: null);
                Assert.IsTrue(span.HasValue);
                Assert.NotNull(AppTelemetry.CurrentSpanId);
                Assert.NotNull(AppTelemetry.CurrentTraceId);

                AppTelemetry.FinishSpan(
                    span,
                    metadata: default,
                    isSuccess: true,
                    level: TelemetryLevel.Verbose);

                Assert.AreEqual(0, sink.Records.Count, "Summary 設定下では Verbose レコードを書かない");
                Assert.IsNull(AppTelemetry.CurrentSpanId, "フィルタ後も current span を残してはいけない");
                Assert.IsNull(AppTelemetry.CurrentTraceId);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = originalLevel;
            }
        }

        [Test]
        public void FinishSpan_VerboseLevel_WritesRecordAndClearsCurrentSpan()
        {
            var sink = new FakeTelemetrySink();
            var originalLevel = AppTelemetry.Level;

            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);

                var span = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, tags: null);
                Assert.IsTrue(span.HasValue);

                var expectedTraceId = span!.Value.TraceId;
                var expectedSpanId = span.Value.SpanId;

                AppTelemetry.FinishSpan(
                    span,
                    metadata: default,
                    isSuccess: true,
                    level: TelemetryLevel.Verbose);

                Assert.AreEqual(1, sink.Records.Count);
                Assert.AreEqual(expectedTraceId, sink.Records[0].TraceId);
                Assert.AreEqual(expectedSpanId, sink.Records[0].SpanId);
                Assert.IsNull(AppTelemetry.CurrentSpanId);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = originalLevel;
            }
        }
    }
}
