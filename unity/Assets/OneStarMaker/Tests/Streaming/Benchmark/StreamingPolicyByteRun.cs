#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyMeasurementFixture;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal sealed class StreamingPolicyByteRun
    {
        private const int Controls = ControlTicks;
        private readonly string? _condition;
        private readonly int _candidates, _repetition;
        private readonly List<StreamingBenchmarkRunner.Observation> _observations = new(Ticks);

        internal StreamingPolicyByteRun(string? condition, int candidates, int repetition)
        {
            (_condition, _candidates, _repetition) = (condition, candidates, repetition);
            Expected = new (long, long)[condition == null ? Controls : Controls + Ticks + Controls];
        }

        internal string Id => _condition == null ? "qualification" : $"{_condition}-{_repetition}";
        // One candidate can be considered for an Add and a Remove in a Tick.
        internal int RequestCapacity => _condition == null ? 1 : checked(2 * _candidates);
        internal int WindowCount => Expected.Length;
        internal (long Adds, long Removes)[] Expected { get; }

        internal void Warm(StreamingPolicyByteProbe probe, Action check)
        {
            var condition = _condition ?? throw new InvalidOperationException("Warmup requires a condition");
            var runner = CreateRunner(condition, probe);
            for (var tick = 0; tick < Ticks; tick++)
            {
                check();
                runner.Tick(Focus(condition, tick));
            }
        }

        private StreamingBenchmarkRunner CreateRunner(string condition, StreamingPolicyByteProbe probe) =>
            new(Candidates(_candidates), Settings(condition), AddDelay, RemoveDelay,
                backend => new StreamingPolicyByteBackend(backend, probe), probe);

        internal void Execute(StreamingPolicyByteProbe probe, TextWriter log, Action check)
        {
            var controls = new StreamingPolicyByteControls(probe);
            controls.Execute(probe, 0, log);
            StreamingPolicyByteControls.SetExpected(Expected, 0);
            if (_condition == null) return;

            var settings = Settings(_condition);
            var runner = CreateRunner(_condition, probe);
            probe.TickOffset = Controls;
            log.WriteLine(FormattableString.Invariant(
                $"run-start|{_condition}|{_repetition}|{Ticks}|{_candidates}|{settings.LoadRadius}|{settings.UnloadRadius}|{settings.MaxInFlight}|tracker-off"));
            log.WriteLine($"collections|before|{GC.CollectionCount(0)}|{GC.CollectionCount(1)}|{GC.CollectionCount(2)}");
            for (var tick = 0; tick < Ticks; tick++)
            {
                check();
                var observation = runner.Tick(Focus(_condition, tick));
                Require(observation.P.Tick == tick && observation.Q.Tick == tick, $"P/Q Tick mismatch at {tick}");
                Expected[Controls + tick] = (checked(observation.Q.Adds - observation.P.Adds),
                    checked(observation.Q.Removes - observation.P.Removes));
                _observations.Add(observation);
            }
            log.WriteLine($"collections|after|{GC.CollectionCount(0)}|{GC.CollectionCount(1)}|{GC.CollectionCount(2)}");
            controls.Execute(probe, Controls + Ticks, log);
            StreamingPolicyByteControls.SetExpected(Expected, Controls + Ticks);
        }

        internal int Report(Totals?[] values, TextWriter log, string route)
        {
            var condition = _condition ?? throw new InvalidOperationException("Qualification has no formal Tick data");
            var stop = Stop(condition);
            var metrics = StreamingBenchmarkMetrics.Measure(_observations, stop, 0, 0);
            Require(metrics.Valid && metrics.Convergence.HasValue, "Convergence missing: " + metrics.Error);
            var convergence = checked(stop + metrics.Convergence!.Value);
            var quiet = StreamingBenchmarkMetrics.Measure(_observations, stop, convergence + 1, convergence + QuietTicks);
            Require(quiet.Valid && quiet.WindowComplete && quiet.HasClearWindow, "Quiet interval incomplete: " + quiet.Error);

            var ticks = new Totals[Ticks];
            var phases = new string[Ticks];
            for (var tick = 0; tick < Ticks; tick++)
            {
                var windowIndex = Controls + tick;
                ticks[tick] = values[windowIndex] ?? throw new InvalidOperationException($"Missing byte value at Tick {tick}");
                phases[tick] = PhaseForTick(condition, tick, convergence);
            }
            for (var tick = 0; tick < Ticks; tick++)
            {
                var observation = _observations[tick];
                var value = ticks[tick];
                log.WriteLine($"tick|{condition}|{_repetition}|{tick}|{phases[tick]}|{route}|{tick == 0}|" +
                    $"{observation.P.Adds}|{observation.Q.Adds}|{observation.P.Removes}|{observation.Q.Removes}|" +
                    $"{value.Tick}|{value.Receipts}|{value.Policy}");
                log.WriteLine($"policy-state|{condition}|{_repetition}|{tick}|{Ids(observation.Oracle.Desired)}|" +
                    $"{Ids(observation.Oracle.Retain)}|{Ids(observation.P.Loaded)}|{Ids(observation.P.PendingAdd)}|" +
                    $"{Ids(observation.P.PendingRemove)}|{Ids(observation.Q.Loaded)}|{Ids(observation.Q.PendingAdd)}|" +
                    Ids(observation.Q.PendingRemove));
            }

            void Distribution(string phase, IEnumerable<int> group)
            {
                var indexes = group.ToArray();
                foreach (var column in new (string Name, Func<Totals, long> Get)[]
                    { ("tick", x => x.Tick), ("receipts", x => x.Receipts), ("policy", x => x.Policy) })
                {
                    var sorted = indexes.Select(i => column.Get(ticks[i])).OrderBy(value => value).ToArray();
                    var median = ((decimal)sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
                    log.WriteLine(FormattableString.Invariant(
                        $"distribution|{condition}|{_repetition}|{phase}|{column.Name}|{sorted.Length}|{median}|{sorted[sorted.Length - 1]}"));
                }
            }
            var range = Enumerable.Range(0, Ticks);
            Distribution("all", range);
            foreach (var group in range.GroupBy(tick => phases[tick]))
                Distribution(group.Key, group);
            log.WriteLine($"run-end|{condition}|{_repetition}|{Ticks}|{convergence}|{convergence + 1}|{convergence + QuietTicks}");
            return ticks.Length;
        }

        private static string Ids(IEnumerable<string> ids) => string.Join(",", ids.OrderBy(id => id, StringComparer.Ordinal));
    }
}
