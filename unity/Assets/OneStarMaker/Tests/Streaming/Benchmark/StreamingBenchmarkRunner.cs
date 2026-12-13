#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    /// <summary>1 反復に限り Controller と模型を所有し、配送・P・Tick・Q の順を固定する。</summary>
    internal sealed class StreamingBenchmarkRunner
    {
        internal sealed class Snapshot
        {
            public long Tick, Calls, Adds, Removes, DuplicateAdd, DuplicatePendingRemove, DuplicateUnloadedRemove;
            public readonly HashSet<string> Loaded = new(StringComparer.Ordinal);
            public readonly HashSet<string> PendingAdd = new(StringComparer.Ordinal);
            public readonly HashSet<string> PendingRemove = new(StringComparer.Ordinal);
        }

        internal sealed class Observation
        {
            public long ElapsedTicks;
            public Snapshot P = null!;
            public Snapshot Q = null!;
            public StreamingBenchmarkOracle.Result Oracle = null!;
            public readonly List<StreamingBenchmarkBackend.Completion> Delivered = new();
        }

        private readonly StreamingCandidateSet _candidates;
        private readonly StreamingPolicySettings _settings;
        private readonly StreamingBenchmarkBackend _backend;
        private readonly WorldStreamingController _controller;
        private bool _started;

        public StreamingBenchmarkRunner(StreamingCandidateSet candidates, StreamingPolicySettings settings, int addDelay, int removeDelay)
            : this(candidates, settings, addDelay, removeDelay, null) { }

        internal StreamingBenchmarkRunner(StreamingCandidateSet candidates, StreamingPolicySettings settings, int addDelay, int removeDelay,
            Func<ISceneStreamingBackend, ISceneStreamingBackend>? decorate)
        {
            if (addDelay <= 0 || removeDelay <= 0) throw new ArgumentOutOfRangeException(nameof(addDelay), "差分から要求を復元するには両遅延が正である必要があります。");
            _candidates = candidates;
            _settings = settings;
            var ids = new List<string>();
            foreach (var candidate in candidates.Candidates) ids.Add(candidate.Identity);
            _backend = new StreamingBenchmarkBackend(ids, addDelay, removeDelay);
            _controller = new WorldStreamingController(candidates, settings, decorate == null ? _backend : decorate(_backend));
        }

        public Observation Tick(IReadOnlyList<Vector3> focuses)
        {
            var observation = new Observation();
            if (_started)
            {
                // view は次の AdvanceTick で再利用される。後から検証できるよう今回の配送を今コピーする。
                var delivered = _backend.AdvanceTick();
                for (var i = 0; i < delivered.Count; i++) observation.Delivered.Add(delivered[i]);
            }
            _started = true;
            observation.Oracle = StreamingBenchmarkOracle.Calculate(_candidates, focuses, _settings.LoadRadius, _settings.UnloadRadius);
            observation.P = Capture();
            observation.ElapsedTicks = Measure(() => _controller.Tick(focuses));
            observation.Q = Capture();
            return observation;
        }

        internal static long Measure(Action action)
        {
            var start = Stopwatch.GetTimestamp();
            action();
            var end = Stopwatch.GetTimestamp();
            return end - start;
        }

        private Snapshot Capture()
        {
            var s = new Snapshot { Tick = _backend.CurrentTick, Calls = _backend.IsLoadedCallCount,
                Adds = _backend.AddRequestCount, Removes = _backend.RemoveRequestCount,
                DuplicateAdd = _backend.DuplicateAddCount, DuplicatePendingRemove = _backend.DuplicateRemoveOnPendingRemoveCount,
                DuplicateUnloadedRemove = _backend.DuplicateRemoveOnUnloadedCount };
            // Peek は計測対象の IsLoaded を呼ばないため、観測自体で照会回数を増やさない。
            foreach (var candidate in _candidates.Candidates)
            {
                var id = candidate.Identity;
                if (_backend.PeekLoaded(id)) s.Loaded.Add(id);
                if (_backend.HasPendingAdd(id)) s.PendingAdd.Add(id);
                if (_backend.HasPendingRemove(id)) s.PendingRemove.Add(id);
            }
            return s;
        }
    }
}
