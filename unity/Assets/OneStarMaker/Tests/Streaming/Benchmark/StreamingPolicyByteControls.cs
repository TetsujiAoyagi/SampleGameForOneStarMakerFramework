#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal sealed class StreamingPolicyByteControls : ISceneStreamingBackend
    {
        internal const int Count = 6;
        private const int Small = 4096, Large = 8192;
        private static readonly string[] Positions =
            { "small", "large", "double-first", "double-second", "outside-before", "inside-request", "after-return", "outside-after" };
        private static readonly int[] Lengths = { Small, Large, Small, Small, Small, Small, Large, Large };

        private readonly byte[][] _live = new byte[8][];
        private readonly int[] _threads = new int[8];
        private readonly int[] _order = new int[8];
        private readonly StreamingPolicyByteBackend _backend;
        private int _executed;
        private bool _requestAllocates;

        internal StreamingPolicyByteControls(StreamingPolicyByteProbe probe)
        {
            _backend = new StreamingPolicyByteBackend(this, probe);
        }

        internal void Execute(StreamingPolicyByteProbe probe, int offset, TextWriter log)
        {
            Array.Clear(_live, 0, _live.Length);
            _executed = 0;
            _requestAllocates = false;
            probe.TickOffset = offset;
            var noFocus = Array.Empty<Vector3>();
            StreamingBenchmarkRunner.ObserveTick(probe, 0, Empty, noFocus);
            StreamingBenchmarkRunner.ObserveTick(probe, 1, AllocateSmall, noFocus);
            StreamingBenchmarkRunner.ObserveTick(probe, 2, AllocateLarge, noFocus);
            StreamingBenchmarkRunner.ObserveTick(probe, 3, AllocateTwice, noFocus);
            StreamingBenchmarkRunner.ObserveTick(probe, 4, EmptyRequest, noFocus);
            Allocate(4, Small);
            _requestAllocates = true;
            StreamingBenchmarkRunner.ObserveTick(probe, 5, Nested, noFocus);
            Allocate(7, Large);
            Require(_executed == Lengths.Length, "Control allocation witness count mismatch");
            for (var i = 0; i < Lengths.Length; i++)
            {
                log.WriteLine($"witness|{offset}|{Positions[i]}|{_order[i]}|{_threads[i]}|{_live[i]?.Length}");
                Require(_order[i] == i + 1 && _threads[i] == Environment.CurrentManagedThreadId &&
                    _live[i]?.Length == Lengths[i], "Control allocation witness mismatch");
            }
            GC.KeepAlive(_live);
        }

        private static void Empty(IReadOnlyList<Vector3> _) { }
        private void AllocateSmall(IReadOnlyList<Vector3> _) => Allocate(0, Small);
        private void AllocateLarge(IReadOnlyList<Vector3> _) => Allocate(1, Large);

        private void AllocateTwice(IReadOnlyList<Vector3> _)
        {
            Allocate(2, Small);
            Allocate(3, Small);
        }

        private void EmptyRequest(IReadOnlyList<Vector3> _) => _backend.RequestAdd("control", 0);

        private void Nested(IReadOnlyList<Vector3> _)
        {
            _backend.RequestAdd("control", 0);
            Allocate(6, Large);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Allocate(int slot, int size)
        {
            _live[slot] = new byte[size];
            _threads[slot] = Environment.CurrentManagedThreadId;
            _order[slot] = ++_executed;
        }

        public UniTask RequestAdd(string cellId, int priority)
        {
            if (_requestAllocates) Allocate(5, Small);
            return UniTask.CompletedTask;
        }

        public UniTask RequestRemove(string cellId) => UniTask.CompletedTask;
        public bool IsLoaded(string cellId) => false;

        internal static void SetExpected((long Adds, long Removes)[] expected, int offset)
        {
            expected[offset + 4] = (1, 0);
            expected[offset + 5] = (1, 0);
        }

        internal static void CheckRawShape(IReadOnlyList<Window> windows, int offset)
        {
            var expected = new[] { 0, 1, 1, 2, 0, 2 };
            var events = 0;
            var complete = true;
            foreach (var window in windows)
            {
                var tick = window.Tick - offset;
                if (tick < 0 || tick >= Count) continue;
                var count = window.Kind == Kind.Tick ? expected[tick] : tick == 5 ? 1 : 0;
                events = checked(events + window.AllocationEvents);
                complete &= window.AllocationEvents == count;
                var minPayload = tick == 2 ? Large : Small;
                Require(!window.SmallestEvent.HasValue || window.SmallestEvent >= minPayload,
                    "Raw control includes a GC.Alloc smaller than its known payload");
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

            Require(!small.HasValue || small >= Small, "Invalid small control");
            Require(!large.HasValue || large >= Large, "Invalid large control");
            Require(!twice.HasValue || twice >= 2 * Small, "Invalid double control");
            if (small.HasValue && large.HasValue)
                Require(checked(large.Value - small.Value) == Small, "Allocation schema or size difference mismatch");
            if (small.HasValue && twice.HasValue)
                Require(twice.Value == checked(2 * small.Value), "Double control mismatch");
            if (nested.HasValue)
            {
                Require(nested.Value.Receipts >= Small && nested.Value.Policy >= Large, "Invalid nested control");
                Require(!small.HasValue || nested.Value.Receipts == small, "Nested request differs from small control");
                Require(!large.HasValue || nested.Value.Policy == large, "Allocation after wrapper return was misattributed");
                if (small.HasValue && large.HasValue)
                    Require(nested.Value.Tick == checked(small.Value + large.Value), "Nested Tick total mismatch");
            }

            var complete = small.HasValue && large.HasValue && twice.HasValue && nested.HasValue;
            Require(qualification || complete, "Missing observations on a qualified route");
            return complete;
        }
    }
}
