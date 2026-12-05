#nullable enable

using System;
using System.Threading;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;

namespace OneStarMaker.Tests.Foundation
{
    internal sealed class FakeSpanClock : ITelemetryClock
    {
        private long _timestamp = 100;
        private long _utc = 10000000;
        private int _reads;
        internal long Tick { set => Interlocked.Exchange(ref _timestamp, value); }
        internal long Utc { set => Interlocked.Exchange(ref _utc, value); }
        internal int Reads => Volatile.Read(ref _reads);
        public long Timestamp { get { Interlocked.Increment(ref _reads); return Interlocked.Read(ref _timestamp); } }
        public long UtcTicks => Interlocked.Read(ref _utc);
        public long Frequency => 4000;
    }

    [TestFixture]
    public sealed class TelemetryClockTests
    {
        [Test]
        public void CapturedClock_UsesTickDifferenceAndIndependentUtc_AfterScope()
        {
            var clock = new FakeSpanClock();
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            var thresholds = AppTelemetry.Thresholds;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.Thresholds = null;
                AppTelemetry.AddSink(sink);
                TelemetrySpan? span;
                using (TelemetryClock.Override(clock)) span = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                var copy = span;
                clock.Tick = 225;
                clock.Utc = 5000000;
                Assert.AreEqual(31.25, AppTelemetry.FinishSpan(copy, default));
                Assert.AreEqual(10000000, sink.Records[0].StartTimestampUtcTicks);
                Assert.AreEqual(5000000, sink.Records[0].EndTimestampUtcTicks);
                Assert.AreEqual(31.25, sink.Records[0].ElapsedMs);
                Assert.IsNull(AppTelemetry.CurrentSpanId);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Thresholds = thresholds; AppTelemetry.Level = level; }
        }

        [Test]
        public void Scope_RestoresNestedAndException_AndIsThreadLocal()
        {
            var original = TelemetryClock.Current;
            var a = new FakeSpanClock();
            var b = new FakeSpanClock();
            ITelemetryClock? otherThread = null;
            try
            {
                using (TelemetryClock.Override(a))
                {
                    Assert.AreSame(a, TelemetryClock.Current);
                    var thread = new Thread(() => otherThread = TelemetryClock.Current);
                    thread.Start(); thread.Join();
                    Assert.AreSame(original, otherThread);
                    try { using (TelemetryClock.Override(b)) { Assert.AreSame(b, TelemetryClock.Current); throw new ArgumentException(); } }
                    catch (ArgumentException) { }
                    Assert.AreSame(a, TelemetryClock.Current);
                }
            }
            finally { Assert.AreSame(original, TelemetryClock.Current); }
        }

        [Test]
        public void ParentChildAndOtherRoot_RetainOwnClocks()
        {
            var a = new FakeSpanClock(); var b = new FakeSpanClock();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                TelemetrySpan? parent, child, other;
                using (TelemetryClock.Override(a))
                {
                    parent = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                    child = AppTelemetry.StartChildSpan(TelemetryStartType.SceneLoad, null, parent!.Value);
                }
                using (TelemetryClock.Override(b)) other = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                a.Tick = 120; b.Tick = 130;
                Assert.AreEqual(5, AppTelemetry.FinishSpan(child, default, level: TelemetryLevel.Verbose));
                Assert.AreEqual(5, AppTelemetry.FinishSpan(parent, default, level: TelemetryLevel.Verbose));
                Assert.AreEqual(7.5, AppTelemetry.FinishSpan(other, default, level: TelemetryLevel.Verbose));
                Assert.IsNull(AppTelemetry.CurrentSpanId);
            }
            finally { AppTelemetry.Level = level; }
        }

        [Test]
        public void Scope_RejectsOutOfOrderDisposeAndRestoresInLifoOrder()
        {
            var original = TelemetryClock.Current;
            var first = TelemetryClock.Override(new FakeSpanClock());
            var second = TelemetryClock.Override(new FakeSpanClock());
            try { Assert.Throws<InvalidOperationException>(() => first.Dispose()); }
            finally { second.Dispose(); first.Dispose(); }
            Assert.AreSame(original, TelemetryClock.Current);
        }

        [Test]
        public void Shutdown_ExistingSpanRetainsCapturedClockAndClearsCurrent()
        {
            var level = AppTelemetry.Level;
            var thresholds = AppTelemetry.Thresholds;
            var clock = new FakeSpanClock();
            var sink = new FakeTelemetrySink();
            var alerts = 0;
            void OnAlert(string _) => alerts++;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(Array.Empty<IConfigProvider>()));
                AppTelemetry.AddSink(sink);
                AppTelemetry.AlertStream.AlertRaised += OnAlert;
                TelemetrySpan? span;
                using (TelemetryClock.Override(clock)) span = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                AppTelemetry.Shutdown();
                Assert.IsNull(AppTelemetry.Thresholds);
                clock.Tick = 8100;
                Assert.AreEqual(2000, AppTelemetry.FinishSpan(span, default));
                Assert.IsNull(AppTelemetry.CurrentSpanId);
                Assert.AreEqual(0, alerts);
                Assert.AreEqual(0, sink.Records.Count);
            }
            finally
            {
                AppTelemetry.AlertStream.AlertRaised -= OnAlert;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Thresholds = thresholds;
                AppTelemetry.Level = level;
            }
        }
        [Test]
        public void NullOffDefaultAndFilteredSpan_PreserveExistingBehavior()
        {
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Off;
                Assert.IsNull(AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null));
                Assert.AreEqual(0, AppTelemetry.FinishSpan(null, default));
                TelemetrySpan? defaultSpan = default(TelemetrySpan);
                Assert.DoesNotThrow(() => AppTelemetry.FinishSpan(defaultSpan, default, level: TelemetryLevel.Verbose));
                var clock = new FakeSpanClock();
                AppTelemetry.Level = TelemetryLevel.Summary;
                TelemetrySpan? span;
                using (TelemetryClock.Override(clock)) span = AppTelemetry.StartSpan(TelemetryStartType.SceneLoad, null);
                clock.Tick = 143;
                Assert.AreEqual(10.75, AppTelemetry.FinishSpan(span, default, level: TelemetryLevel.Verbose));
                Assert.IsNull(AppTelemetry.CurrentSpanId);
            }
            finally { AppTelemetry.Level = level; }
        }
    }
}
