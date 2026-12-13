#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Cysharp.Threading.Tasks;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    [TestFixture]
    public sealed class StreamingPolicyMeasurementTests
    {
        private static long _clockProbeSink;

        private sealed class Sample
        {
            public long Nanoseconds, Calls, Adds, Removes;
            public int Delivered;
        }

        private static StreamingCandidateSet Candidates(int count)
        {
            var values = new List<StreamingCandidate>(count);
            for (var i = 0; i < count; i++)
            {
                var x = i < 54 ? 4 * (i - 27) : 10000 + 4 * (i - 54);
                values.Add(new StreamingCandidate(i.ToString("D5", CultureInfo.InvariantCulture),
                    new Bounds(new Vector3(x, 0, 0), Vector3.one)));
            }
            return new StreamingCandidateSet(values);
        }

        private static Vector3[] Focus(string condition, int tick)
        {
            var x = condition == "move" ? Math.Min(tick, 16) : 0;
            var focus = new Vector3(x, 0, 0);
            return condition == "focus2" ? new[] { focus, focus } : new[] { focus };
        }

        private static StreamingPolicySettings Settings(string condition) => condition == "dense"
            ? new StreamingPolicySettings(40.5f, 48.5f, 4)
            : new StreamingPolicySettings(12.5f, 20.5f, 4);

        private static void CompareValue(List<string> differences, int tick, string field, object expected, object actual)
        {
            if (!object.Equals(expected, actual)) differences.Add($"S92META|comparison-excluded|tick={tick}|field={field}|expected={expected}|actual={actual}|reason=recorded-run-differs-from-independent-runner");
        }

        private static void CompareSet(List<string> differences, int tick, string field, HashSet<string> expected, HashSet<string> actual)
        {
            if (!actual.SetEquals(expected))
                differences.Add($"S92META|comparison-excluded|tick={tick}|field={field}|expected={string.Join(",", expected.OrderBy(id => id, StringComparer.Ordinal))}|actual={string.Join(",", actual.OrderBy(id => id, StringComparer.Ordinal))}|reason=recorded-run-differs-from-independent-runner");
        }

        private static long Percentile(List<long> values, int percent)
        {
            if (values.Count == 0) throw new ArgumentException("Empty distribution");
            values.Sort();
            return values[(int)Math.Ceiling(values.Count * percent / 100.0) - 1];
        }

        private static long ClockPositiveControl()
        {
            return StreamingBenchmarkRunner.Measure(() =>
            {
                long value = 0;
                for (var i = 0; i < 100000; i++) value += i;
                _clockProbeSink = value;
            });
        }

        // A record must carry distinct time and call values and the sole byte marker.
        private static bool ValidRecord(string record)
        {
            var fields = record.Split('|');
            if (fields.Length != 4 || fields[0] != "byteAllocation=deferred-to-S-9-2-byte") return false;
            return fields[1].StartsWith("tick=", StringComparison.Ordinal) &&
                int.TryParse(fields[1].Substring(5), out var tick) && tick >= 0 &&
                fields[2].StartsWith("nanoseconds=", StringComparison.Ordinal) &&
                long.TryParse(fields[2].Substring(12), out var ns) && ns >= 0 &&
                fields[3].StartsWith("calls=", StringComparison.Ordinal) &&
                long.TryParse(fields[3].Substring(6), out var calls) && calls >= 0;
        }

        private static string SampleRecord(int tick, long nanoseconds, long calls) =>
            $"byteAllocation=deferred-to-S-9-2-byte|tick={tick}|nanoseconds={nanoseconds}|calls={calls}";

        private static string PhaseForTick(string condition, int tick, long convergence)
        {
            if (tick > convergence && tick <= convergence + 50) return "quiet-window";
            if (condition == "move") return tick < 16 ? "moving" : tick <= convergence ? "converging" : "after-window";
            return tick <= convergence ? "initial" : "after-window";
        }

        private static string SourceRevision()
        {
            var start = new ProcessStartInfo("git", "rev-parse HEAD")
            {
                WorkingDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../..")),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start git to identify the measured source");
            var revision = process.StandardOutput.ReadToEnd().Trim();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0 || revision.Length != 40 || revision.Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidOperationException("Cannot identify the measured source: " + error);
            var status = new ProcessStartInfo("git", "status --porcelain --untracked-files=no")
            {
                WorkingDirectory = start.WorkingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var statusProcess = Process.Start(status) ?? throw new InvalidOperationException("Cannot verify measured source cleanliness");
            var changes = statusProcess.StandardOutput.ReadToEnd();
            var statusError = statusProcess.StandardError.ReadToEnd();
            statusProcess.WaitForExit();
            if (statusProcess.ExitCode != 0 || changes.Length != 0)
                throw new InvalidOperationException("Measured source is not a clean committed tree: " + statusError + changes);
            return revision;
        }

        private static void WriteDistribution(string condition, int count, int repetition, string label,
            IEnumerable<Sample> source, bool applicable = true)
        {
            var samples = source.ToList();
            if (samples.Count == 0)
            {
                TestContext.Out.WriteLine($"S92META|distribution|{condition}|{repetition}|{label}|{(applicable ? "missing" : "not-applicable")}|0");
                Assert.That(applicable, Is.False, $"missing distribution {label}");
                return;
            }
            var time = samples.Select(x => x.Nanoseconds).ToList();
            TestContext.Out.WriteLine($"S92META|distribution|{condition}|{repetition}|{label}|measured|{samples.Count}|" +
                $"{Percentile(time,50)}|{Percentile(time,95)}|{Percentile(time,99)}|{time.Max()}");
            TestContext.Out.WriteLine(FormattableString.Invariant($"S92META|derived|{condition}|{repetition}|{label}|medianNsPerCandidate={(double)Percentile(time, 50) / count:R}|smallSample={(samples.Count < 100)}"));
        }

        private static void CompareSnapshots(StreamingBenchmarkRunner.Snapshot expected, StreamingBenchmarkRunner.Snapshot actual, int tick, List<string> differences)
        {
            CompareValue(differences, tick, "tick", expected.Tick, actual.Tick);
            CompareValue(differences, tick, "calls", expected.Calls, actual.Calls);
            CompareValue(differences, tick, "adds", expected.Adds, actual.Adds);
            CompareValue(differences, tick, "removes", expected.Removes, actual.Removes);
            CompareSet(differences, tick, "loaded", expected.Loaded, actual.Loaded);
            CompareSet(differences, tick, "pending-add", expected.PendingAdd, actual.PendingAdd);
            CompareSet(differences, tick, "pending-remove", expected.PendingRemove, actual.PendingRemove);
        }

        private static void Run(string condition, int count, int repeats, bool report)
        {
            Assert.That(TaskTracker.EditorEnableState.EnableTracking, Is.False, "UniTask Tracker must be off");
            Assert.That(Stopwatch.Frequency, Is.GreaterThan(0));
            Assert.That(ClockPositiveControl(), Is.GreaterThan(0), "clock positive control");
            var candidates = Candidates(count);
            var settings = Settings(condition);
            var revision = report ? SourceRevision() : "warmup";
            if (report) Run(condition, count, 1, false);
            if (report)
            {
                var lockPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Packages/packages-lock.json"));
                using var sha = SHA256.Create();
                using var stream = File.OpenRead(lockPath);
                var lockHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                TestContext.Out.WriteLine($"S92META|manifest|{condition}|{count}|{repeats}|160|{Application.unityVersion}|{Environment.MachineName}|{lockHash}|revision={revision}|backend=deterministic|addDelay=2|removeDelay=3|maxInFlight=4|warmup=1|frequency={Stopwatch.Frequency}|processor={SystemInfo.processorType}|memoryMB={SystemInfo.systemMemorySize}|os={SystemInfo.operatingSystem}|snapshotBetweenTicks=true|byteAllocation=deferred-to-S-9-2-byte");
            }
            List<StreamingBenchmarkRunner.Observation>? firstRun = null;
            var medians = new List<long>();
            var phaseMedians = new Dictionary<string, List<long>>(StringComparer.Ordinal);
            for (var repetition = 1; repetition <= repeats; repetition++)
            {
                var runner = new StreamingBenchmarkRunner(candidates, settings, 2, 3);
                var observations = new List<StreamingBenchmarkRunner.Observation>(160);
                var samples = new List<Sample>(160);
                var emptyStart = Stopwatch.GetTimestamp();
                var emptyEnd = Stopwatch.GetTimestamp();
                Assert.That(emptyEnd, Is.GreaterThanOrEqualTo(emptyStart), "clock reversed");
                var gcBefore = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
                if (report) TestContext.Out.WriteLine($"S92|start|time|{condition}|{repetition}|160");
                for (var tick = 0; tick < 160; tick++)
                {
                    var observation = runner.Tick(Focus(condition, tick));
                    Assert.That(observation.ElapsedTicks, Is.GreaterThanOrEqualTo(0), "clock reversed");
                    var ns = (long)(observation.ElapsedTicks * (1_000_000_000.0 / Stopwatch.Frequency));
                    var calls = observation.Q.Calls - observation.P.Calls;
                    Assert.That(ValidRecord(SampleRecord(tick, ns, calls)), Is.True, $"invalid time/call record at {tick}");
                    Assert.That(calls, Is.LessThanOrEqualTo(count));
                    Assert.That(observation.Q.PendingAdd.Count, Is.LessThanOrEqualTo(settings.MaxInFlight));
                    Assert.That(observation.Q.DuplicateAdd + observation.Q.DuplicatePendingRemove + observation.Q.DuplicateUnloadedRemove, Is.Zero);
                    Assert.That(observation.Oracle.Retain.All(id => int.Parse(id, CultureInfo.InvariantCulture) < 54), Is.True);
                    if (condition == "focus2")
                    {
                        var single = StreamingBenchmarkOracle.Calculate(candidates, new[] { Vector3.zero }, settings.LoadRadius, settings.UnloadRadius);
                        Assert.That(observation.Oracle.Desired.SetEquals(single.Desired) && observation.Oracle.Retain.SetEquals(single.Retain), Is.True);
                    }
                    observations.Add(observation);
                    samples.Add(new Sample { Nanoseconds = ns, Calls = calls, Adds = observation.Q.Adds - observation.P.Adds,
                        Removes = observation.Q.Removes - observation.P.Removes, Delivered = observation.Delivered.Count });
                }
                Assert.That(observations.Count, Is.EqualTo(160));
                Assert.That(observations[0].Oracle.Desired.Count, Is.EqualTo(condition == "dense" ? 21 : 7));
                Assert.That(observations[0].Oracle.Retain.Count, Is.EqualTo(condition == "dense" ? 25 : 11));
                var stop = condition == "move" ? 16 : 0;
                var metrics = StreamingBenchmarkMetrics.Measure(observations, stop, 0, 0);
                Assert.That(metrics.Valid, Is.True, metrics.Error);
                Assert.That(metrics.Convergence, Is.Not.Null, "convergence missing");
                var convergence = stop + metrics.Convergence!.Value;
                var atStop = observations[stop];
                var need = atStop.Oracle.Desired.Count(id => !atStop.P.Loaded.Contains(id) || atStop.P.PendingRemove.Contains(id));
                var bound = 3 + ((need + settings.MaxInFlight - 1) / settings.MaxInFlight) * 2;
                Assert.That(convergence - stop, Is.LessThanOrEqualTo(bound));
                Assert.That(convergence, Is.LessThanOrEqualTo(109), "convergence window missing");
                var window = StreamingBenchmarkMetrics.Measure(observations, stop, convergence + 1, convergence + 50);
                Assert.That(window.Valid && window.WindowComplete && window.HasClearWindow, Is.True, window.Error);
                if (repetition == 1) firstRun = observations;
                if (!report) continue;
                medians.Add(Percentile(samples.Select(x => x.Nanoseconds).ToList(), 50));
                foreach (var group in samples.Select((sample, tick) => new { sample, phase = PhaseForTick(condition, tick, convergence) }).GroupBy(x => x.phase))
                {
                    if (!phaseMedians.TryGetValue(group.Key, out var values)) phaseMedians.Add(group.Key, values = new List<long>());
                    values.Add(Percentile(group.Select(x => x.sample.Nanoseconds).ToList(), 50));
                }
                TestContext.Out.WriteLine($"S92META|empty|{condition}|{repetition}|{emptyEnd-emptyStart}");
                var emptyNs = (long)((emptyEnd - emptyStart) * (1_000_000_000.0 / Stopwatch.Frequency));
                TestContext.Out.WriteLine($"S92META|resolution|{condition}|{repetition}|emptyNs={emptyNs}|atOrBelowEmpty={samples.Count(x => x.Nanoseconds <= emptyNs)}");
                TestContext.Out.WriteLine($"S92META|collections|{condition}|{repetition}|{GC.CollectionCount(0)-gcBefore[0]}|{GC.CollectionCount(1)-gcBefore[1]}|{GC.CollectionCount(2)-gcBefore[2]}");
                WriteDistribution(condition, count, repetition, "all", samples);
                WriteDistribution(condition, count, repetition, "requests", samples.Where(x => x.Adds + x.Removes > 0));
                WriteDistribution(condition, count, repetition, "quiet", samples.Where(x => x.Adds + x.Removes == 0 && x.Delivered == 0));
                WriteDistribution(condition, count, repetition, "initial", samples.Where((x, i) => condition != "move" && i <= convergence), condition != "move");
                WriteDistribution(condition, count, repetition, "moving", samples.Where((x, i) => condition == "move" && PhaseForTick(condition, i, convergence) == "moving"), condition == "move");
                WriteDistribution(condition, count, repetition, "converging", samples.Where((x, i) => condition == "move" && PhaseForTick(condition, i, convergence) == "converging"), condition == "move");
                WriteDistribution(condition, count, repetition, "quiet-window", samples.Where((x, i) => i > convergence && i <= convergence + 50));
                for (var tick = 0; tick < samples.Count; tick++)
                {
                    var sample = samples[tick];
                    TestContext.Out.WriteLine($"S92|tick|time|{condition}|{repetition}|{PhaseForTick(condition, tick, convergence)}|{SampleRecord(tick, sample.Nanoseconds, sample.Calls)}|adds={sample.Adds}|removes={sample.Removes}|delivered={sample.Delivered}|revision={revision}");
                }
                TestContext.Out.WriteLine($"S92|end|time|{condition}|{repetition}|160");
            }
            if (!report) return;
            Assert.That(firstRun, Is.Not.Null);
            StreamingRequestRecorder? recorder = null;
            var traceRunner = new StreamingBenchmarkRunner(candidates, settings, 2, 3, backend => recorder = new StreamingRequestRecorder(backend));
            var differences = new List<string>();
            TestContext.Out.WriteLine($"S92|start|trace|{condition}|1|160");
            for (var tick = 0; tick < 160; tick++)
            {
                var before = recorder!.Requests.Count;
                var actual = traceRunner.Tick(Focus(condition, tick));
                var issued = recorder.Requests.Skip(before).ToArray();
                var expected = firstRun![tick];
                CompareSnapshots(expected.P, actual.P, tick, differences);
                CompareSnapshots(expected.Q, actual.Q, tick, differences);
                if (!expected.Delivered.Select(x => x.ToString()).SequenceEqual(actual.Delivered.Select(x => x.ToString())))
                    differences.Add($"tick={tick}|field=deliveries");
                var expectedAdds = actual.Oracle.Desired.Where(id => !actual.P.Loaded.Contains(id) && !actual.P.PendingAdd.Contains(id) && !actual.P.PendingRemove.Contains(id))
                    .OrderBy(id => actual.Oracle.DistanceSquared[id]).ThenBy(id => id, StringComparer.Ordinal)
                    .Take(Math.Max(0, settings.MaxInFlight - actual.P.PendingAdd.Count)).ToArray();
                var adds = issued.Where(x => x.Add).ToArray();
                if (!adds.Select(x => x.Id).SequenceEqual(expectedAdds) || !adds.Select(x => x.Priority).SequenceEqual(Enumerable.Range(0, expectedAdds.Length)))
                    differences.Add($"tick={tick}|field=add-prefix-or-priority");
                CompareSet(differences, tick, "add-identities", actual.Q.PendingAdd.Except(actual.P.PendingAdd).ToHashSet(StringComparer.Ordinal), issued.Where(x => x.Add).Select(x => x.Id).ToHashSet(StringComparer.Ordinal));
                CompareSet(differences, tick, "remove-identities", actual.Q.PendingRemove.Except(actual.P.PendingRemove).ToHashSet(StringComparer.Ordinal), issued.Where(x => !x.Add).Select(x => x.Id).ToHashSet(StringComparer.Ordinal));
                TestContext.Out.WriteLine($"S92|tick|trace|{condition}|1|{tick}|calls={actual.Q.Calls-actual.P.Calls}|adds={actual.Q.Adds-actual.P.Adds}|removes={actual.Q.Removes-actual.P.Removes}|delivered={actual.Delivered.Count}|byteAllocation=deferred-to-S-9-2-byte");
            }
            TestContext.Out.WriteLine($"S92|end|trace|{condition}|1|160");
            foreach (var difference in differences) TestContext.Out.WriteLine("S92META|comparison-excluded|" + difference);
            Assert.That(differences, Is.Empty, "trace differs from time run");
            TestContext.Out.WriteLine($"S92META|repetition-median-range|{condition}|{medians.Count}|{medians.Min()}|{medians.Max()}");
            foreach (var phase in phaseMedians.OrderBy(x => x.Key, StringComparer.Ordinal))
                TestContext.Out.WriteLine($"S92META|phase-median-range|{condition}|{phase.Key}|{phase.Value.Count}|{phase.Value.Min()}|{phase.Value.Max()}");
        }

        [Test, Explicit]
        public void S92_AC5_6_MeasurementSmoke() => Run("scale10000", 10000, 1, true);

        [TestCase("scale54", 54, TestName = "S92_AC5_6_Measurement_scale54")]
        [TestCase("scale1000", 1000, TestName = "S92_AC5_6_Measurement_scale1000")]
        [TestCase("scale10000", 10000, TestName = "S92_AC5_6_Measurement_scale10000")]
        [TestCase("focus2", 54, TestName = "S92_AC5_6_Measurement_focus2")]
        [TestCase("dense", 54, TestName = "S92_AC5_6_Measurement_dense")]
        [TestCase("move", 54, TestName = "S92_AC5_6_Measurement_move")]
        [Explicit]
        public void S92_AC5_6_Measurement(string condition, int count) => Run(condition, count, 5, true);

        [Test]
        public void S92_Aggregation()
        {
            var values = new List<long> { 1, 2, 3, 4, 5 };
            Assert.That(Percentile(values, 50), Is.EqualTo(3));
            Assert.That(Percentile(values, 95), Is.EqualTo(5));
            Assert.That(Percentile(values, 99), Is.EqualTo(5));
            Assert.Throws<ArgumentException>(() => Percentile(new List<long>(), 50));
            Assert.That(ClockPositiveControl(), Is.GreaterThan(0));
            var valid = SampleRecord(0, 1, 2);
            Assert.That(ValidRecord(valid), Is.True);
            Assert.That(ValidRecord(valid + "|bytes=0"), Is.False);
            Assert.That(ValidRecord(SampleRecord(0, -1, 2)), Is.False);
            Assert.That(ValidRecord(SampleRecord(0, 1, -1)), Is.False);
            Assert.That(ValidRecord("byteAllocation=deferred-to-S-9-2-byte|tick=0|calls=2"), Is.False);
            Assert.That(ValidRecord("byteAllocation=deferred-to-S-9-2-byte|tick=0|nanoseconds=1"), Is.False);
            Assert.That(PhaseForTick("scale54", 0, 0), Is.EqualTo("initial"));
            Assert.That(PhaseForTick("scale54", 51, 0), Is.EqualTo("after-window"));
            Assert.That(PhaseForTick("scale54", 61, 60), Is.EqualTo("quiet-window"));
            Assert.That(PhaseForTick("move", 15, 30), Is.EqualTo("moving"));
            Assert.That(PhaseForTick("move", 16, 30), Is.EqualTo("converging"));
            Assert.That(PhaseForTick("move", 17, 30), Is.EqualTo("converging"));
            Assert.That(PhaseForTick("move", 30, 30), Is.EqualTo("converging"));
            Assert.That(PhaseForTick("move", 31, 30), Is.EqualTo("quiet-window"));
            Assert.That(PhaseForTick("move", 81, 30), Is.EqualTo("after-window"));
            foreach (var convergence in new[] { 16, 30 })
            {
                var ticks = Enumerable.Range(0, 160).ToArray();
                Assert.That(ticks.Where(tick => PhaseForTick("move", tick, convergence) == "moving"), Is.EqualTo(Enumerable.Range(0, 16)));
                Assert.That(ticks.Where(tick => PhaseForTick("move", tick, convergence) == "converging"), Is.EqualTo(Enumerable.Range(16, convergence - 15)));
                Assert.That(ticks.Where(tick => PhaseForTick("move", tick, convergence) == "quiet-window"), Is.EqualTo(Enumerable.Range(convergence + 1, 50)));
            }
        }
    }
}
