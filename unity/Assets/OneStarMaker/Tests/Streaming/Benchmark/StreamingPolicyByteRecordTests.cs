#nullable enable

using System;
using System.IO;
using NUnit.Framework;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    public sealed class S92ByteRecordTests
    {
        private const ulong Thread = 1;
        private static Window Tick(int tick, int start, int end, long? bytes) =>
            new(tick, Kind.Tick, Thread, start, end, bytes);
        private static Window Add(int start, int end, long? bytes) =>
            new(0, Kind.Add, Thread, start, end, bytes);

        [Test]
        public void SeparatesMeasuredZeroFromMissing()
        {
            var values = Measure(new[] { Tick(0, 0, 1, 0), Tick(1, 1, 2, null) },
                new (long, long)[] { (0, 0), (0, 0) }, Thread, true);
            Assert.That(values[0]!.Value.Policy, Is.Zero);
            Assert.That(values[1], Is.Null);
        }

        [Test]
        public void KeepsAllocationAfterRequestInPolicy()
        {
            var values = Measure(new[] { Tick(0, 1, 7, 12320), Add(2, 4, 4112) },
                new (long, long)[] { (1, 0) }, Thread, true);
            Assert.That(values[0]!.Value.Tick, Is.EqualTo(12320));
            Assert.That(values[0]!.Value.Receipts, Is.EqualTo(4112));
            Assert.That(values[0]!.Value.Policy, Is.EqualTo(8208));
        }

        [Test]
        public void RejectsDisabledCapture()
        {
            var probe = new StreamingPolicyByteProbe.Counter(1, TextWriter.Null);
            probe.Read();
            Assert.That(probe.HasCompletedReadings, Is.False);
            var window = new Window(0, Kind.Tick, probe.Thread, 0, 1, 0);
            Assert.Throws<InvalidOperationException>(() => Measure(new[] { window }, new (long, long)[] { (0, 0) },
                probe.Thread, probe.HasCompletedReadings));
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        public void RejectsMissingRequestWhenTickCoverageIsIntact(int adds, int removes)
        {
            Assert.Throws<InvalidOperationException>(() => Measure(new[] { Tick(0, 0, 5, 12), Tick(1, 5, 6, 0) },
                new (long, long)[] { (adds, removes), (0, 0) }, Thread, true));
        }

        [Test]
        public void RejectsWrongRequestKindAndExtraRequest()
        {
            var windows = new[] { Tick(0, 1, 5, 2), Add(2, 4, 1) };
            Assert.Throws<InvalidOperationException>(() => Measure(windows, new (long, long)[] { (0, 1) }, Thread, true));
            Assert.Throws<InvalidOperationException>(() => Measure(windows, new (long, long)[] { (0, 0) }, Thread, true));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void RejectsDuplicateOrSkippedTickKey(int secondTick)
        {
            Assert.Throws<InvalidOperationException>(() => Measure(new[] { Tick(0, 0, 5, 0), Tick(secondTick, 5, 6, 0) },
                new (long, long)[] { (0, 0), (0, 0) }, Thread, true));
        }

        [TestCase(0, 3)]
        [TestCase(4, 6)]
        [TestCase(3, 3)]
        [TestCase(4, 2)]
        public void RejectsBrokenOrOutOfTickRequestRange(int start, int end)
        {
            Assert.Throws<InvalidOperationException>(() => Measure(new[] { Tick(0, 1, 5, 4), Add(start, end, 0) },
                new (long, long)[] { (1, 0) }, Thread, true));
        }

        [Test]
        public void RejectsOverlappingRequestsEvenWithMatchingCounts()
        {
            Assert.Throws<InvalidOperationException>(() => Measure(new[] { Tick(0, 0, 6, 4), Add(1, 4, 1), Add(3, 5, 1) },
                new (long, long)[] { (2, 0) }, Thread, true));
        }

        [Test]
        public void RejectsMissingOrForeignThread()
        {
            foreach (var wrong in new ulong[] { 0, 2 })
                Assert.Throws<InvalidOperationException>(() => Measure(new[] { Tick(0, 0, 6, 4),
                    new Window(0, Kind.Add, wrong, 1, 3, 1) }, new (long, long)[] { (1, 0) }, Thread, true));
        }

        [Test]
        public void RejectsNegativeDifferenceAndReceiptLargerThanTick()
        {
            foreach (var bytes in new long[] { -1, 3 })
                Assert.Throws<InvalidOperationException>(() => Measure(new[] { Tick(0, 0, 6, 2), Add(1, 3, bytes) },
                    new (long, long)[] { (1, 0) }, Thread, true));
        }

        [Test]
        public void RejectsOverflowEvenWithMissingOuterBytes()
        {
            Assert.Throws<OverflowException>(() => Measure(new[] { Tick(0, 0, 6, null),
                    Add(1, 3, long.MaxValue), Add(3, 6, 1) },
                new (long, long)[] { (2, 0) }, Thread, true));
        }

        [Test]
        public void MissingMetadataCannotBecomeZero()
        {
            Assert.That(AllocationBytes(null, true, true), Is.Null);
            Assert.That(AllocationBytes(4096, false, true), Is.Null);
            Assert.That(AllocationBytes(4096, true, false), Is.Null);
            Assert.That(AllocationBytes(4096, true, true), Is.EqualTo(4096));
            Assert.Throws<InvalidOperationException>(() => AllocationBytes(-1, true, true));
            var values = Measure(new[] { Tick(0, 0, 4, 4096), Add(1, 3, null) },
                new (long, long)[] { (1, 0) }, Thread, true);
            Assert.That(values[0], Is.Null);
        }

        [Test]
        public void QualificationRejectsMisattributionEvenWithAnotherMissingControl()
        {
            var values = new Totals?[] { new(0, 0), new(4112, 0), new(8208, 0), null,
                new(0, 0), new(12320, 12320) };
            Assert.Throws<InvalidOperationException>(() => Qualifies(values, 0, true));
            values[5] = new Totals(12320, 4112);
            Assert.That(Qualifies(values, 0, true), Is.False);
            Assert.Throws<InvalidOperationException>(() => Qualifies(values, 0, false));
            values[3] = new Totals(8224, 0);
            Assert.That(Qualifies(values, 0, true), Is.True);
        }

        [Test]
        public void PartialRawControlsKeepKnownAllocationsWithoutProducingTotals()
        {
            var windows = new[]
            {
                Tick(0, 0, 1, 0),
                new Window(1, Kind.Tick, Thread, 1, 3, 4112, 1, 4112),
                new Window(2, Kind.Tick, Thread, 3, 5, 8208, 1, 8208),
                new Window(3, Kind.Tick, Thread, 5, 8, 8224, 2, 4112, 4112),
                Tick(4, 8, 10, 0), new Window(4, Kind.Add, Thread, 9, 10, 0),
                new Window(5, Kind.Tick, Thread, 10, 14, 12320, 2, 4112, 8208, 12),
                new Window(5, Kind.Add, Thread, 11, 13, 4112, 1, 4112, firstSample: 12)
            };
            var expected = new (long, long)[] { (0, 0), (0, 0), (0, 0), (0, 0), (1, 0), (1, 0) };

            void CheckMissing(int tick)
            {
                var totals = Measure(windows, expected, Thread, true);
                Assert.That(totals[tick], Is.Null);
                CheckRawShape(windows, 0);
                Assert.That(Qualifies(totals, 0, true), Is.False);
                Assert.Throws<InvalidOperationException>(() => Qualifies(totals, 0, false));
            }

            void Nested(long? receipt, long? policy)
            {
                windows[6] = new Window(5, Kind.Tick, Thread, 10, 14, receipt + policy, 2, receipt, policy, 12);
                windows[7] = new Window(5, Kind.Add, Thread, 11, 13, receipt, 1, receipt, firstSample: 12);
            }

            Nested(4112, null);
            CheckMissing(5);
            Nested(8208, null);
            Assert.Throws<InvalidOperationException>(() => CheckRawShape(windows, 0));
            Nested(null, 8208);
            CheckMissing(5);
            Nested(null, 8216);
            Assert.Throws<InvalidOperationException>(() => CheckRawShape(windows, 0));

            Nested(4112, 8208);
            windows[3] = new Window(3, Kind.Tick, Thread, 5, 8, null, 2, null, 4112);
            CheckMissing(3);
            windows[3] = new Window(3, Kind.Tick, Thread, 5, 8, null, 2, 4120, null);
            Assert.Throws<InvalidOperationException>(() => CheckRawShape(windows, 0));

            windows[1] = new Window(1, Kind.Tick, Thread, 1, 3, null, 1);
            windows[2] = new Window(2, Kind.Tick, Thread, 3, 5, null, 1);
            windows[3] = new Window(3, Kind.Tick, Thread, 5, 8, 8224, 2, 4112, 4112);
            CheckMissing(1);
            Nested(4120, 8216);
            Assert.Throws<InvalidOperationException>(() => CheckRawShape(windows, 0));
            Nested(4112, 8208);
            windows[6] = new Window(5, Kind.Tick, Thread, 10, 14, 12321, 2, 4112, 8208, 12);
            Assert.Throws<InvalidOperationException>(() => CheckRawShape(windows, 0));
        }

        [Test]
        public void RawControlsRejectPartialEventsWithMissingMetadata()
        {
            var silent = new[] { Tick(0, 0, 1, 0), Tick(1, 1, 2, 0), Tick(2, 2, 3, 0),
                Tick(3, 3, 4, 0), Tick(4, 4, 5, 0), Tick(5, 5, 6, 0) };
            Assert.DoesNotThrow(() => CheckRawShape(silent, 0));
            silent[3] = new Window(3, Kind.Tick, Thread, 3, 4, null, allocationEvents: 1);
            Assert.Throws<InvalidOperationException>(() => CheckRawShape(silent, 0));
        }

        [Test]
        public void RejectsHistoryOverwriteAfterInitiallyEmptyCapture()
        {
            var first = -1;
            ObserveHistoryStart(ref first, -1);
            ObserveHistoryStart(ref first, 30);
            ObserveHistoryStart(ref first, 30);
            Assert.That(first, Is.EqualTo(30));
            Assert.Throws<InvalidOperationException>(() => ObserveHistoryStart(ref first, 31));
            Assert.Throws<InvalidOperationException>(() => ObserveHistoryStart(ref first, -1));
        }
    }
}
