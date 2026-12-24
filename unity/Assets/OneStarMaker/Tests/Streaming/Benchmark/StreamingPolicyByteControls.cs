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
        private static readonly string[] Positions =
            { "small", "large", "double-first", "double-second", "outside-before", "inside-request", "after-return", "outside-after" };
        private static readonly int[] Lengths =
            { SmallPayload, LargePayload, SmallPayload, SmallPayload, SmallPayload, SmallPayload, LargePayload, LargePayload };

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
            Allocate(4, SmallPayload);
            _requestAllocates = true;
            StreamingBenchmarkRunner.ObserveTick(probe, 5, Nested, noFocus);
            Allocate(7, LargePayload);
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
        private void AllocateSmall(IReadOnlyList<Vector3> _) => Allocate(0, SmallPayload);
        private void AllocateLarge(IReadOnlyList<Vector3> _) => Allocate(1, LargePayload);

        private void AllocateTwice(IReadOnlyList<Vector3> _)
        {
            Allocate(2, SmallPayload);
            Allocate(3, SmallPayload);
        }

        private void EmptyRequest(IReadOnlyList<Vector3> _) => _backend.RequestAdd("control", 0);

        private void Nested(IReadOnlyList<Vector3> _)
        {
            _backend.RequestAdd("control", 0);
            Allocate(6, LargePayload);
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
            if (_requestAllocates) Allocate(5, SmallPayload);
            return UniTask.CompletedTask;
        }

        public UniTask RequestRemove(string cellId) => UniTask.CompletedTask;
        public bool IsLoaded(string cellId) => false;

        internal static void SetExpected((long Adds, long Removes)[] expected, int offset)
        {
            expected[offset + 4] = (1, 0);
            expected[offset + 5] = (1, 0);
        }
    }
}
