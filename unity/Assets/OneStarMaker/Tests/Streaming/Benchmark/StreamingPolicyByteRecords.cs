#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal static class StreamingPolicyByteRecords
    {
        internal enum Kind { Tick, Add, Remove }

        // Positions are half-open. They identify the nesting even when all counter readings are equal.
        internal readonly struct Window
        {
            public Window(int tick, Kind kind, ulong thread, int start, int end, long? bytes,
                int allocationEvents = 0, long? smallestEvent = null)
            {
                Tick = tick;
                Kind = kind;
                Thread = thread;
                Start = start;
                End = end;
                Bytes = bytes;
                AllocationEvents = allocationEvents;
                SmallestEvent = smallestEvent;
            }

            public readonly int Tick, Start, End;
            public readonly Kind Kind;
            public readonly ulong Thread;
            public readonly long? Bytes;
            public readonly int AllocationEvents;
            public readonly long? SmallestEvent;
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
