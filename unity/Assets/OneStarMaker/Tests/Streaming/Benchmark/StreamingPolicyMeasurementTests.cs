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
        private static object? _allocationProbeSink;

        private sealed class Sample
        {
            public long Nanoseconds, Bytes, Calls, Adds, Removes;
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

        private static void CompareSnapshot(StreamingBenchmarkRunner.Snapshot expected, StreamingBenchmarkBackend actual,
            StreamingCandidateSet candidates, int tick, List<string> differences)
        {
            CompareValue(differences, tick, "tick", expected.Tick, actual.CurrentTick);
            CompareValue(differences, tick, "calls", expected.Calls, actual.IsLoadedCallCount);
            CompareValue(differences, tick, "adds", expected.Adds, actual.AddRequestCount);
            CompareValue(differences, tick, "removes", expected.Removes, actual.RemoveRequestCount);
            var loaded = new HashSet<string>(StringComparer.Ordinal);
            var adds = new HashSet<string>(StringComparer.Ordinal);
            var removes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var candidate in candidates.Candidates)
            {
                var id = candidate.Identity;
                if (actual.PeekLoaded(id)) loaded.Add(id);
                if (actual.HasPendingAdd(id)) adds.Add(id);
                if (actual.HasPendingRemove(id)) removes.Add(id);
            }
            CompareSet(differences, tick, "loaded", expected.Loaded, loaded);
            CompareSet(differences, tick, "pending-add", expected.PendingAdd, adds);
            CompareSet(differences, tick, "pending-remove", expected.PendingRemove, removes);
        }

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

        private static long AllocationCounterPositiveControl()
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            _allocationProbeSink = new byte[256];
            var after = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(_allocationProbeSink);
            return after - before;
        }

        private static long BytesPerSecondAt5Hz(long bytesPerTick) => checked(bytesPerTick * 5);

        private static bool ValidMeasurementValues(long nanoseconds, long allocatedBytes)
            => nanoseconds >= 0 && allocatedBytes >= 0;

        private static string PhaseForTick(string condition, int tick, long convergence)
        {
            if (tick > convergence && tick <= convergence + 50) return "quiet-window";
            if (condition == "move") return tick <= 16 ? "moving" : tick <= convergence ? "converging" : "after-window";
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

        private static void WriteDistribution(string condition, int count, int repetition, string label, IEnumerable<Sample> source)
        {
            var samples = source.ToList();
            if (samples.Count == 0) { TestContext.Out.WriteLine($"S92META|distribution|{condition}|{repetition}|{label}|empty"); return; }
            var time = samples.Select(x => x.Nanoseconds).ToList();
            var bytes = samples.Select(x => x.Bytes).ToList();
            TestContext.Out.WriteLine($"S92META|distribution|{condition}|{repetition}|{label}|{samples.Count}|" +
                $"{Percentile(time,50)}|{Percentile(time,95)}|{Percentile(time,99)}|{time.Max()}|" +
                $"{Percentile(bytes,50)}|{Percentile(bytes,95)}|{Percentile(bytes,99)}|{bytes.Max()}");
            TestContext.Out.WriteLine(FormattableString.Invariant($"S92META|derived|{condition}|{repetition}|{label}|medianNsPerCandidate={(double)Percentile(time, 50) / count:R}|medianBytesPerSecondAt5Hz={BytesPerSecondAt5Hz(Percentile(bytes, 50))}|smallSample={(samples.Count < 100)}"));
        }

        private static void Run(string condition, int count, int repeats, bool report)
        {
            Assert.That(TaskTracker.EditorEnableState.EnableTracking, Is.False, "UniTask Tracker must be off");
            var candidates = Candidates(count);
            var settings = Settings(condition);
            var revision = report ? SourceRevision() : "";
            if (report)
            {
                long positiveControlBytes = 0;
                string? unavailableReason = null;
                try
                {
                    positiveControlBytes = AllocationCounterPositiveControl();
                }
                catch (Exception error) when (error is NotSupportedException || error is MissingMethodException || error is TypeLoadException)
                {
                    unavailableReason = error.GetType().Name;
                }
                if (positiveControlBytes <= 0)
                    unavailableReason ??= "current-thread-allocation-counter-did-not-observe-known-allocation";
                if (unavailableReason != null)
                {
                    TestContext.Out.WriteLine($"S92META|allocation|{condition}|unmeasured|reason={unavailableReason}");
                    Assert.Fail("S2 allocation measurement unavailable: " + unavailableReason + "; allocation values were not recorded as zero.");
                }
                TestContext.Out.WriteLine($"S92META|allocation|{condition}|positive-control=passed|deltaBytes={positiveControlBytes}");
            }
            // 測定される最初の反復より前に、同じ入力の別 instance で JIT と pool を warm up する。
            if (report) Run(condition, count, 1, false);
            if (report)
            {
                var lockPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Packages/packages-lock.json"));
                using var sha = SHA256.Create();
                using var stream = File.OpenRead(lockPath);
                var lockHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                TestContext.Out.WriteLine($"S92META|manifest|{condition}|{count}|{repeats}|160|" +
                    $"{Application.unityVersion}|{Environment.MachineName}|{lockHash}|revision={revision}|backend=deterministic|addDelay=2|removeDelay=3|maxInFlight=4|warmup=1|frequency={Stopwatch.Frequency}|processor={SystemInfo.processorType}|memoryMB={SystemInfo.systemMemorySize}|os={SystemInfo.operatingSystem}|snapshotBetweenTicks=true");
            }
            var repetitionMedians = new List<long>(repeats);
            var phaseMedians = new Dictionary<string, List<long>>(StringComparer.Ordinal);
            var allComparisonDifferences = new List<string>();
            for (var repetition = 0; repetition < repeats; repetition++)
            {
                StreamingRequestRecorder? recorder = null;
                var runner = new StreamingBenchmarkRunner(candidates, settings, 2, 3,
                    backend => recorder = new StreamingRequestRecorder(backend));
                var reference = new List<StreamingBenchmarkRunner.Observation>(160);
                var recordedRequests = new List<StreamingRequestRecorder.Request[]>(160);
                var comparisonDifferences = new List<string>();
                for (var tick = 0; tick < 160; tick++)
                {
                    var before = recorder!.Requests.Count;
                    var observation = runner.Tick(Focus(condition, tick));
                    var issued = recorder.Requests.Skip(before).ToArray();
                    var expectedAdds = observation.Oracle.Desired
                        .Where(id => !observation.P.Loaded.Contains(id) && !observation.P.PendingAdd.Contains(id) && !observation.P.PendingRemove.Contains(id))
                        .OrderBy(id => observation.Oracle.DistanceSquared[id]).ThenBy(id => id, StringComparer.Ordinal)
                        .Take(Math.Max(0, settings.MaxInFlight - observation.P.PendingAdd.Count)).ToArray();
                    var adds = issued.Where(request => request.Add).ToArray();
                    if (!adds.Select(request => request.Id).SequenceEqual(expectedAdds))
                        comparisonDifferences.Add($"S92META|comparison-excluded|tick={tick}|field=add-prefix|expected={string.Join(",", expectedAdds)}|actual={string.Join(",", adds.Select(request => request.Id))}|reason=recorded-run-differs-from-independent-runner");
                    var expectedPriorities = Enumerable.Range(0, expectedAdds.Length);
                    if (!adds.Select(request => request.Priority).SequenceEqual(expectedPriorities))
                        comparisonDifferences.Add($"S92META|comparison-excluded|tick={tick}|field=add-priority|expected={string.Join(",", expectedPriorities)}|actual={string.Join(",", adds.Select(request => request.Priority))}|reason=recorded-run-differs-from-independent-runner");
                    Assert.That(observation.Q.PendingAdd.Count, Is.LessThanOrEqualTo(settings.MaxInFlight));
                    Assert.That(observation.Q.DuplicateAdd + observation.Q.DuplicatePendingRemove + observation.Q.DuplicateUnloadedRemove, Is.Zero);
                    Assert.That(observation.Oracle.Retain.All(id => int.Parse(id, CultureInfo.InvariantCulture) < 54), Is.True, $"far retain {tick}");
                    if (condition == "focus2")
                    {
                        var single = StreamingBenchmarkOracle.Calculate(candidates, new[] { Vector3.zero }, settings.LoadRadius, settings.UnloadRadius);
                        Assert.That(observation.Oracle.Desired.SetEquals(single.Desired) && observation.Oracle.Retain.SetEquals(single.Retain), Is.True);
                    }
                    reference.Add(observation);
                    recordedRequests.Add(issued);
                }
                Assert.That(reference.Count, Is.EqualTo(160));
                Assert.That(reference[0].Oracle.Desired.Count, Is.EqualTo(condition == "dense" ? 21 : 7));
                Assert.That(reference[0].Oracle.Retain.Count, Is.EqualTo(condition == "dense" ? 25 : 11));
                var first = StreamingBenchmarkMetrics.Measure(reference, condition == "move" ? 16 : 0, 0, 0);
                Assert.That(first.Valid, Is.True, first.Error);
                Assert.That(first.Convergence, Is.Not.Null, "convergence missing");
                var convergence = (condition == "move" ? 16 : 0) + first.Convergence!.Value;
                var stop = condition == "move" ? 16 : 0;
                var atStop = reference[stop];
                var need = atStop.Oracle.Desired.Count(id => !atStop.P.Loaded.Contains(id) || atStop.P.PendingRemove.Contains(id));
                var bound = 3 + ((need + settings.MaxInFlight - 1) / settings.MaxInFlight) * 2;
                Assert.That(convergence - stop, Is.LessThanOrEqualTo(bound), "B4 bound");
                Assert.That(convergence + 50, Is.LessThan(160), "convergence window missing");
                var window = StreamingBenchmarkMetrics.Measure(reference, condition == "move" ? 16 : 0, convergence + 1, convergence + 50);
                Assert.That(window.Valid && window.WindowComplete, Is.True, window.Error);
                Assert.That(window.HasClearWindow, Is.True);

                var ids = candidates.Candidates.Select(x => x.Identity).ToArray();
                var backend = new StreamingBenchmarkBackend(ids, 2, 3);
                var controller = new WorldStreamingController(candidates, settings, backend);
                var samples = new List<Sample>(160);
                var gcBefore = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
                var emptyStartBytes = GC.GetAllocatedBytesForCurrentThread();
                var emptyStart = Stopwatch.GetTimestamp();
                var emptyEnd = Stopwatch.GetTimestamp();
                var emptyEndBytes = GC.GetAllocatedBytesForCurrentThread();
                for (var tick = 0; tick < 160; tick++)
                {
                    IReadOnlyList<StreamingBenchmarkBackend.Completion> delivered = tick == 0
                        ? Array.Empty<StreamingBenchmarkBackend.Completion>() : backend.AdvanceTick();
                    var expected = reference[tick];
                    var expectedDeliveries = expected.Delivered.Select(x => x.ToString()).ToArray();
                    var actualDeliveries = delivered.Select(x => x.ToString()).ToArray();
                    if (!actualDeliveries.SequenceEqual(expectedDeliveries))
                        comparisonDifferences.Add($"S92META|comparison-excluded|tick={tick}|field=deliveries|expected={string.Join(",", expectedDeliveries)}|actual={string.Join(",", actualDeliveries)}|reason=recorded-run-differs-from-independent-runner");
                    CompareSnapshot(expected.P, backend, candidates, tick, comparisonDifferences);
                    var focuses = Focus(condition, tick);
                    var callsBefore = backend.IsLoadedCallCount;
                    var addsBefore = backend.AddRequestCount;
                    var removesBefore = backend.RemoveRequestCount;
                    var allocatedStart = GC.GetAllocatedBytesForCurrentThread();
                    var start = Stopwatch.GetTimestamp();
                    controller.Tick(focuses);
                    var end = Stopwatch.GetTimestamp();
                    var allocatedEnd = GC.GetAllocatedBytesForCurrentThread();
                    samples.Add(new Sample { Nanoseconds = (long)((end - start) * (1_000_000_000.0 / Stopwatch.Frequency)),
                        Bytes = allocatedEnd - allocatedStart, Calls = backend.IsLoadedCallCount - callsBefore,
                        Adds = backend.AddRequestCount - addsBefore, Removes = backend.RemoveRequestCount - removesBefore,
                        Delivered = delivered.Count });
                    CompareSnapshot(expected.Q, backend, candidates, tick, comparisonDifferences);
                    var expectedAddIds = recordedRequests[tick].Where(request => request.Add).Select(request => request.Id).ToHashSet(StringComparer.Ordinal);
                    var expectedRemoveIds = recordedRequests[tick].Where(request => !request.Add).Select(request => request.Id).ToHashSet(StringComparer.Ordinal);
                    CompareSet(comparisonDifferences, tick, "add-identities", expected.Q.PendingAdd.Except(expected.P.PendingAdd).ToHashSet(StringComparer.Ordinal), expectedAddIds);
                    CompareSet(comparisonDifferences, tick, "remove-identities", expected.Q.PendingRemove.Except(expected.P.PendingRemove).ToHashSet(StringComparer.Ordinal), expectedRemoveIds);
                    Assert.That(ValidMeasurementValues(samples[tick].Nanoseconds, samples[tick].Bytes), Is.True);
                    Assert.That(samples[tick].Calls, Is.LessThanOrEqualTo(count));
                }
                if (comparisonDifferences.Count != 0)
                {
                    allComparisonDifferences.AddRange(comparisonDifferences);
                    foreach (var difference in comparisonDifferences) TestContext.Out.WriteLine(difference);
                }
                if (!report) continue;
                if (comparisonDifferences.Count == 0)
                    repetitionMedians.Add(Percentile(samples.Select(sample => sample.Nanoseconds).ToList(), 50));
                var phases = new Dictionary<string, List<Sample>>
                {
                    ["initial"] = samples.Where((sample, i) => condition != "move" && i <= convergence).ToList(),
                    ["moving"] = samples.Where((sample, i) => condition == "move" && i <= 16).ToList(),
                    ["converging"] = samples.Where((sample, i) => condition == "move" && i > 16 && i <= convergence).ToList(),
                    ["quiet-window"] = samples.Where((sample, i) => i > convergence && i <= convergence + 50).ToList()
                };
                foreach (var phase in phases.Where(phase => phase.Value.Count != 0 && comparisonDifferences.Count == 0))
                {
                    if (!phaseMedians.TryGetValue(phase.Key, out var medians)) phaseMedians.Add(phase.Key, medians = new List<long>());
                    medians.Add(Percentile(phase.Value.Select(sample => sample.Nanoseconds).ToList(), 50));
                }
                TestContext.Out.WriteLine($"S92META|empty|{condition}|{repetition}|{emptyEnd - emptyStart}|{emptyEndBytes - emptyStartBytes}");
                var emptyNanoseconds = (long)((emptyEnd - emptyStart) * (1_000_000_000.0 / Stopwatch.Frequency));
                TestContext.Out.WriteLine($"S92META|resolution|{condition}|{repetition}|emptyNs={emptyNanoseconds}|atOrBelowEmpty={samples.Count(sample => sample.Nanoseconds <= emptyNanoseconds)}");
                TestContext.Out.WriteLine($"S92META|collections|{condition}|{repetition}|{GC.CollectionCount(0)-gcBefore[0]}|{GC.CollectionCount(1)-gcBefore[1]}|{GC.CollectionCount(2)-gcBefore[2]}");
                if (comparisonDifferences.Count == 0)
                {
                    WriteDistribution(condition, count, repetition, "all", samples);
                    WriteDistribution(condition, count, repetition, "requests", samples.Where(x => x.Adds + x.Removes > 0));
                    WriteDistribution(condition, count, repetition, "quiet", samples.Where(x => x.Adds + x.Removes == 0 && x.Delivered == 0));
                    WriteDistribution(condition, count, repetition, "initial", samples.Where((x, i) => condition != "move" && i <= convergence));
                    WriteDistribution(condition, count, repetition, "moving", samples.Where((x, i) => condition == "move" && i <= 16));
                    WriteDistribution(condition, count, repetition, "converging", samples.Where((x, i) => condition == "move" && i > 16 && i <= convergence));
                    WriteDistribution(condition, count, repetition, "quiet-window", samples.Where((x, i) => i > convergence && i <= convergence + 50));
                }
                else TestContext.Out.WriteLine($"S92META|distribution-excluded|{condition}|{repetition}|reason=recorded-run-differs-from-independent-runner");
                TestContext.Out.WriteLine($"S92|start|{condition}|{repetition}|160");
                for (var tick = 0; tick < samples.Count; tick++)
                {
                    var s = samples[tick];
                    var phase = PhaseForTick(condition, tick, convergence);
                    TestContext.Out.WriteLine($"S92|tick|{condition}|{repetition}|{tick}|{phase}|{s.Nanoseconds}|{s.Bytes}|{s.Calls}|{s.Adds}|{s.Removes}|{s.Delivered}|{revision}");
                }
                TestContext.Out.WriteLine($"S92|end|{condition}|{repetition}|160");
            }
            if (report)
            {
                if (repetitionMedians.Count == 0)
                    TestContext.Out.WriteLine($"S92META|repetition-median-range|{condition}|unmeasured|reason=no-comparable-repetitions");
                else TestContext.Out.WriteLine($"S92META|repetition-median-range|{condition}|{repetitionMedians.Count}|{repetitionMedians.Min()}|{repetitionMedians.Max()}");
                foreach (var phase in phaseMedians.OrderBy(entry => entry.Key, StringComparer.Ordinal))
                    TestContext.Out.WriteLine($"S92META|phase-median-range|{condition}|{phase.Key}|{phase.Value.Count}|{phase.Value.Min()}|{phase.Value.Max()}");
            }
            if (allComparisonDifferences.Count != 0)
                Assert.Fail($"S2 comparison failed for {allComparisonDifferences.Count} values; affected repetitions were reported and excluded from distributions.");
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
            Assert.That(BytesPerSecondAt5Hz(2), Is.EqualTo(10));
            Assert.That(ValidMeasurementValues(0, 0), Is.True);
            Assert.That(ValidMeasurementValues(-1, 0), Is.False);
            Assert.That(ValidMeasurementValues(0, -1), Is.False);
            Assert.That(PhaseForTick("scale54", 0, 0), Is.EqualTo("initial"));
            Assert.That(PhaseForTick("scale54", 51, 0), Is.EqualTo("after-window"));
            Assert.That(PhaseForTick("scale54", 61, 60), Is.EqualTo("quiet-window"));
            Assert.That(PhaseForTick("move", 16, 30), Is.EqualTo("moving"));
            Assert.That(PhaseForTick("move", 17, 30), Is.EqualTo("converging"));
            Assert.That(PhaseForTick("move", 31, 30), Is.EqualTo("quiet-window"));
            Assert.That(PhaseForTick("move", 81, 30), Is.EqualTo("after-window"));
        }
    }
}
