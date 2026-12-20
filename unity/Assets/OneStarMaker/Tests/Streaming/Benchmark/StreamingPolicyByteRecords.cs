#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal static class StreamingPolicyByteRecords
    {
        internal const int ControlTicks = 6;
        internal const int SmallPayload = 4096, LargePayload = 8192;

        internal enum Kind { Tick, Add, Remove }

        // Positions are half-open. They identify the nesting even when all counter readings are equal.
        internal readonly struct Window
        {
            public Window(int tick, Kind kind, ulong thread, int start, int end, long? bytes,
                int allocationEvents = 0, long? firstEvent = null, long? secondEvent = null, int firstSample = -1)
            {
                Tick = tick;
                Kind = kind;
                Thread = thread;
                Start = start;
                End = end;
                Bytes = bytes;
                AllocationEvents = allocationEvents;
                FirstEvent = firstEvent;
                SecondEvent = secondEvent;
                FirstSample = firstSample;
            }

            public readonly int Tick, Start, End;
            public readonly Kind Kind;
            public readonly ulong Thread;
            public readonly long? Bytes;
            public readonly int AllocationEvents;
            public readonly long? FirstEvent, SecondEvent;
            public readonly int FirstSample;
        }

        internal readonly struct Totals
        {
            public Totals(long total, long receipts)
            {
                Tick = total;
                Receipts = receipts;
                Policy = checked(total - receipts);
            }

            public readonly long Tick, Receipts, Policy;
        }

        internal static Totals?[] Measure(IReadOnlyList<Window> windows,
            IReadOnlyList<(long Adds, long Removes)> expected, ulong thread, bool enabled)
        {
            Require(enabled && thread != 0 && expected.Count > 0, "Capture or thread unavailable");
            var totals = new Totals?[expected.Count];
            var next = 0;
            var previousTickEnd = 0;
            for (var tick = 0; tick < expected.Count; tick++)
            {
                Require(next < windows.Count, $"Missing Tick window {tick}");
                var outer = windows[next++];
                Validate(outer, tick, thread);
                Require(outer.Kind == Kind.Tick && outer.Start >= previousTickEnd, $"Unexpected Tick window {tick}");
                var previousEnd = outer.Start;
                var complete = outer.Bytes.HasValue;
                long sum = 0, adds = 0, removes = 0;
                while (next < windows.Count && windows[next].Kind != Kind.Tick)
                {
                    var inner = windows[next++];
                    Validate(inner, tick, thread);
                    Require(inner.Start > outer.Start && inner.Start >= previousEnd && inner.End <= outer.End,
                        $"Overlapping or out-of-Tick request window {tick}");
                    if (inner.Kind == Kind.Add) adds++;
                    else if (inner.Kind == Kind.Remove) removes++;
                    else throw new InvalidOperationException("Unknown request kind");
                    complete &= inner.Bytes.HasValue;
                    sum = checked(sum + inner.Bytes.GetValueOrDefault());
                    previousEnd = inner.End;
                }
                Require(adds == expected[tick].Adds && removes == expected[tick].Removes,
                    $"Tick {tick} P/Q request counts ({expected[tick].Adds}, {expected[tick].Removes}) differ from windows ({adds}, {removes})");
                Require(!outer.Bytes.HasValue || sum <= outer.Bytes.Value, $"Requests exceed Tick {tick}");
                if (complete) totals[tick] = new Totals(outer.Bytes!.Value, sum);
                previousTickEnd = outer.End;
            }
            Require(next == windows.Count, "Unexpected extra Tick window");
            return totals;
        }

        internal static long? AllocationBytes(long? value, bool integer, bool bytes)
        {
            if (!integer || !bytes || !value.HasValue) return null;
            Require(value.Value > 0, "Non-positive GC.Alloc size");
            return value;
        }

        internal static void ObserveHistoryStart(ref int firstSeen, int currentFirst)
        {
            // Empty history at the start is common. Once an index is visible,
            // losing it before readback is evidence of capture truncation.
            Require(firstSeen < 0 || currentFirst == firstSeen, "Profiler frame history was overwritten");
            if (currentFirst >= 0) firstSeen = currentFirst;
        }

        internal static void CheckRawShape(IReadOnlyList<Window> windows, int offset)
        {
            var expected = new[] { 0, 1, 1, 2, 0, 2 };
            var events = 0;
            var complete = true;
            Window nested = default;
            long? overhead = null;

            // AC1 の B - A = 4096 を使い、単独対照が欠けても既知の断片同士を照合する。
            // この差は検査専用。欠測した窓の Bytes や Totals を補完しない。
            void CheckEvent(long? observed, int payload)
            {
                if (!observed.HasValue) return;
                Require(observed >= payload, "Raw control includes a GC.Alloc smaller than its known payload");
                var difference = observed.Value - payload;
                overhead ??= difference;
                Require(overhead == difference, "Raw control allocation differs from its known schema");
            }

            foreach (var window in windows)
            {
                var tick = window.Tick - offset;
                if (tick < 0 || tick >= ControlTicks) continue;
                var count = window.Kind == Kind.Tick ? expected[tick] : tick == 5 ? 1 : 0;
                events = checked(events + window.AllocationEvents);
                complete &= window.AllocationEvents == count;
                if (window.AllocationEvents == 0) continue;
                CheckEvent(window.FirstEvent, tick == 2 ? LargePayload : SmallPayload);
                CheckEvent(window.SecondEvent, tick == 5 ? LargePayload : SmallPayload);
                if (tick == 5)
                {
                    // Measure が外窓 → 受付の順を検査済み。最初の event が受付内であることも確認する。
                    if (window.Kind == Kind.Tick) nested = window;
                    else Require(window.FirstSample == nested.FirstSample && window.Bytes == nested.FirstEvent,
                        "Nested request does not contain the first Tick allocation");
                }
                if (window.Bytes.HasValue && window.AllocationEvents == 2)
                    Require(window.Bytes == checked(window.FirstEvent + window.SecondEvent),
                        "Raw control total differs from its allocations");
            }
            // An entirely silent GC.Alloc stream is decided by the independent witnesses.
            // A partial or extra event sequence must not hide behind missing metadata.
            Require(events == 0 || complete, "Raw control GC.Alloc event counts contradict known allocations");
        }

        // An absent observation only permits fallback at qualification. Contradictory values
        // still fail, even if another control has no observation.
        internal static bool Qualifies(IReadOnlyList<Totals?> totals, int offset, bool qualification)
        {
            var empty = totals[offset];
            var small = totals[offset + 1]?.Tick;
            var large = totals[offset + 2]?.Tick;
            var twice = totals[offset + 3]?.Tick;
            var wrapper = totals[offset + 4];
            var nested = totals[offset + 5];
            Require(empty.HasValue && empty.Value.Tick == 0 && wrapper.HasValue && wrapper.Value.Tick == 0,
                "Empty window or wrapper control failed");

            if (qualification && small == 0 && large == 0 && twice == 0 && nested?.Tick == 0)
                return false;

            Require(!small.HasValue || small >= SmallPayload, "Invalid small control");
            Require(!large.HasValue || large >= LargePayload, "Invalid large control");
            Require(!twice.HasValue || twice >= 2 * SmallPayload, "Invalid double control");
            if (small.HasValue && large.HasValue)
                Require(checked(large.Value - small.Value) == SmallPayload, "Allocation schema or size difference mismatch");
            if (small.HasValue && twice.HasValue)
                Require(twice.Value == checked(2 * small.Value), "Double control mismatch");
            if (nested.HasValue)
            {
                Require(nested.Value.Receipts >= SmallPayload && nested.Value.Policy >= LargePayload, "Invalid nested control");
                Require(!small.HasValue || nested.Value.Receipts == small, "Nested request differs from small control");
                Require(!large.HasValue || nested.Value.Policy == large, "Allocation after wrapper return was misattributed");
                if (small.HasValue && large.HasValue)
                    Require(nested.Value.Tick == checked(small.Value + large.Value), "Nested Tick total mismatch");
            }

            var complete = small.HasValue && large.HasValue && twice.HasValue && nested.HasValue;
            Require(qualification || complete, "Missing observations on a qualified route");
            return complete;
        }

        private static void Validate(Window window, int tick, ulong thread)
        {
            Require(window.Thread == thread && window.Tick == tick && window.Start >= 0 && window.End > window.Start,
                $"Invalid scope, Tick key or thread at Tick {tick}");
            Require(!window.Bytes.HasValue || window.Bytes.Value >= 0, $"Negative byte difference at Tick {tick}");
        }

        internal static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
