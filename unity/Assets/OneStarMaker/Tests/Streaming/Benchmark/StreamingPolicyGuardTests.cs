#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    [TestFixture]
    public sealed class StreamingPolicyGuardTests
    {
        private static StreamingCandidateSet Candidates(params (string id, float x)[] entries)
        {
            return new StreamingCandidateSet(entries.Select(x => new StreamingCandidate(x.id,
                new Bounds(new Vector3(x.x, 0, 0), Vector3.one))).ToArray());
        }

        private static string[] Eligible(StreamingBenchmarkRunner.Observation o, int max)
        {
            var p = o.P;
            return o.Oracle.Desired.Where(x => !p.Loaded.Contains(x) && !p.PendingAdd.Contains(x) && !p.PendingRemove.Contains(x))
                .OrderBy(x => o.Oracle.DistanceSquared[x]).ThenBy(x => x, StringComparer.Ordinal)
                .Take(Math.Max(0, max - p.PendingAdd.Count)).ToArray();
        }

        private static bool Accept(string[] expected, IReadOnlyList<StreamingRequestRecorder.Request> actual,
            int pending, int max, long calls, int candidates, bool duplicate)
        {
            var adds = actual.Where(x => x.Add).ToArray();
            if (pending > max || calls > candidates || calls < 0 || duplicate || adds.Length != expected.Length) return false;
            for (var i = 0; i < expected.Length; i++)
                if (adds[i].Id != expected[i] || adds[i].Priority != i) return false;
            return true;
        }

        private static bool WithinConvergenceBound(long elapsedTicks, long bound) => elapsedTicks >= 0 && elapsedTicks <= bound;

        [Test]
        public void S92_AC1_OrderAndPending()
        {
            var candidates = Candidates(("B", -1), ("A", 1), ("C", 2));
            var settings = new StreamingPolicySettings(4, 6, 2);
            StreamingRequestRecorder? recorder = null;
            var runner = new StreamingBenchmarkRunner(candidates, settings, 2, 3,
                backend => recorder = new StreamingRequestRecorder(backend));
            var observations = new List<StreamingBenchmarkRunner.Observation>();
            for (var tick = 0; tick < 20; tick++)
            {
                var before = recorder!.Requests.Count;
                var observation = runner.Tick(new[] { Vector3.zero });
                observations.Add(observation);
                var issued = recorder.Requests.Skip(before).ToArray();
                Assert.That(Accept(Eligible(observation, 2), issued, observation.Q.PendingAdd.Count, 2,
                    observation.Q.Calls - observation.P.Calls, 3, false), Is.True, $"Tick {tick}");
            }
            Assert.That(StreamingBenchmarkMetrics.Measure(observations, 0, 10, 19).Valid, Is.True);
        }

        [Test]
        public void S92_AC1_OrderAndPending_Negative()
        {
            var expected = new[] { "A", "B" };
            var good = new[] { new StreamingRequestRecorder.Request("A", 0, true), new StreamingRequestRecorder.Request("B", 1, true) };
            Assert.That(Accept(expected, good, 2, 2, 3, 3, false), Is.True);
            Assert.That(Accept(Array.Empty<string>(), Array.Empty<StreamingRequestRecorder.Request>(), 2, 2, 3, 3, false), Is.True);
            Assert.That(Accept(expected, Array.Empty<StreamingRequestRecorder.Request>(), 0, 2, 3, 3, false), Is.False);
            Assert.That(Accept(expected, good.Reverse().ToArray(), 2, 2, 3, 3, false), Is.False);
            Assert.That(Accept(expected, new[] { good[1], new StreamingRequestRecorder.Request("C", 1, true) }, 2, 2, 3, 3, false), Is.False);
            Assert.That(Accept(expected, new[] { good[0], new StreamingRequestRecorder.Request("B", 2, true) }, 2, 2, 3, 3, false), Is.False);
            Assert.That(Accept(expected, good, 2, 2, 4, 3, false), Is.False);
            Assert.That(Accept(expected, good, 2, 2, 3, 3, true), Is.False);
            // 空き 1 の同距離 tie で B のみ発行するのは、順序が整っていても prefix 違反。
            Assert.That(Accept(new[] { "A" }, new[] { new StreamingRequestRecorder.Request("B", 0, true) }, 1, 1, 3, 3, false), Is.False);
            Assert.That(Accept(Array.Empty<string>(), Array.Empty<StreamingRequestRecorder.Request>(), 0, 2, 3, 3, false), Is.True);
        }
        private static List<StreamingBenchmarkRunner.Observation> Sequence(StreamingCandidateSet candidates,
            StreamingPolicySettings settings, int addDelay, int removeDelay, Func<int, Vector3[]> focuses, int ticks)
        {
            StreamingRequestRecorder? recorder = null;
            var runner = new StreamingBenchmarkRunner(candidates, settings, addDelay, removeDelay,
                backend => recorder = new StreamingRequestRecorder(backend));
            var result = new List<StreamingBenchmarkRunner.Observation>(ticks);
            for (var tick = 0; tick < ticks; tick++)
            {
                var start = recorder!.Requests.Count;
                var observation = runner.Tick(focuses(tick));
                var issued = recorder.Requests.Skip(start).ToArray();
                var duplicate = observation.Q.DuplicateAdd + observation.Q.DuplicatePendingRemove + observation.Q.DuplicateUnloadedRemove != 0;
                Assert.That(Accept(Eligible(observation, settings.MaxInFlight), issued, observation.Q.PendingAdd.Count,
                    settings.MaxInFlight, observation.Q.Calls - observation.P.Calls, candidates.Candidates.Count, duplicate), Is.True, $"Tick {tick}");
                result.Add(observation);
            }
            return result;
        }

        private static void CheckWindow(List<StreamingBenchmarkRunner.Observation> observations, int stop, int end, int max = 1, int addDelay = 2, int removeDelay = 3)
        {
            var prefix = observations.Take(end).ToArray();
            var result = StreamingBenchmarkMetrics.Measure(prefix, stop, 0, 0);
            Assert.That(result.Valid, Is.True, result.Error);
            Assert.That(result.Convergence, Is.Not.Null);
            var convergence = stop + result.Convergence!.Value;
            var atStop = observations[stop];
            var need = atStop.Oracle.Desired.Count(id => !atStop.P.Loaded.Contains(id) || atStop.P.PendingRemove.Contains(id));
            var bound = Math.Max(addDelay, removeDelay) + ((need + max - 1) / max) * addDelay;
            Assert.That(WithinConvergenceBound(convergence - stop, bound), Is.True);
            var window = StreamingBenchmarkMetrics.Measure(prefix, stop, convergence + 1, convergence + 50);
            Assert.That(window.Valid && window.WindowComplete, Is.True, window.Error);
            Assert.That(window.HasClearWindow, Is.True);
        }

        [Test]
        public void S92_AC2_RetainAndConvergence()
        {
            Assert.That(WithinConvergenceBound(6, 6), Is.True);
            Assert.That(WithinConvergenceBound(7, 6), Is.False, "upper bound + 1 must fail");
            var observations = Sequence(Candidates(("A", 0)), new StreamingPolicySettings(2, 4, 1), 2, 3,
                t => new[] { new Vector3(t < 10 ? 0 : 3, 0, 0) }, 100);
            Assert.That(observations[15].Oracle.Desired, Is.Empty);
            Assert.That(observations[15].Oracle.Retain, Does.Contain("A"));
            Assert.That(observations[15].Q.Loaded, Does.Contain("A"));
            CheckWindow(observations, 10, 100);
        }

        [Test]
        public void S92_AC3_ShortRoundTrip()
        {
            // Away for one Tick, return before the three-Tick Add delivery.
            var observations = Sequence(Candidates(("A", 0)), new StreamingPolicySettings(1, 2, 1), 3, 4,
                t => new[] { new Vector3(t == 1 ? 100 : 0, 0, 0) }, 100);
            var result = StreamingBenchmarkMetrics.Measure(observations, 3, 50, 99);
            Assert.That(result.Valid, Is.True, result.Error);
            Assert.That(observations[2].Oracle.Retain, Does.Contain("A"), "return occurs before Add delivery at Tick 3");
            Assert.That(observations[3].Delivered.Select(x => x.ToString()), Is.EqualTo(new[] { "Add:A" }));
            Assert.That(result.StaleCompleted, Is.Zero);
            Assert.That(result.StaleReentered, Is.Zero);
            Assert.That(observations[99].Q.Loaded, Does.Contain("A"));
            CheckWindow(observations, 3, 100, 1, 3, 4);
        }

        [Test]
        public void S92_AC3_OverlappingFocus()
        {
            var observations = Sequence(Candidates(("A", 0), ("B", 10)), new StreamingPolicySettings(2, 3, 1), 2, 3,
                t => t < 10 ? new[] { Vector3.zero, new Vector3(10, 0, 0) } : new[] { new Vector3(10, 0, 0), new Vector3(10, 0, 0) }, 100);
            CheckWindow(observations, 10, 100);
        }

        [Test]
        public void S92_AC3_SaturatedDrain()
        {
            var candidates = Candidates(Enumerable.Range(0, 80).Select(i => (i.ToString("D3"), (float)i)).ToArray());
            var observations = Sequence(candidates, new StreamingPolicySettings(100, 101, 2), 2, 3,
                t => new[] { Vector3.zero }, 200);
            CheckWindow(observations, 0, 200, 2);
        }

        [Test]
        public void S92_AC3_FarResident()
        {
            var candidates = Candidates(new[] { ("A", 0f), ("B", 100f) }
                .Concat(Enumerable.Range(0, 80).Select(i => ($"F{i:D3}", 1000f + i * 10))).ToArray());
            var observations = Sequence(candidates, new StreamingPolicySettings(2, 3, 1), 2, 3,
                t => new[] { new Vector3(t < 10 ? 0 : 100, 0, 0) }, 100);
            Assert.That(observations[9].Q.Loaded, Does.Contain("A"));
            Assert.That(observations[99].Q.Loaded, Does.Not.Contain("A"));
            var unsettled = StreamingBenchmarkMetrics.Measure(observations, 10, 10, 10);
            Assert.That(unsettled.Valid && unsettled.WindowComplete, Is.True, unsettled.Error);
            Assert.That(unsettled.WindowPendingRemove, Is.GreaterThan(0));
            Assert.That(unsettled.WindowRemoves, Is.GreaterThan(0));
            Assert.That(unsettled.HasClearWindow, Is.False, "pending Remove and its request inside the window are failures");
            CheckWindow(observations, 10, 100);
        }

        [Test]
        public void S92_AC3_BoundaryAndTie()
        {
            var observations = Sequence(Candidates(("B", -2), ("A", 2), ("C", 2.5f)), new StreamingPolicySettings(2, 3, 2), 2, 3,
                t => new[] { Vector3.zero }, 100);
            Assert.That(observations[0].Oracle.Desired, Is.EquivalentTo(new[] { "A", "B" }));
            CheckWindow(observations, 0, 100, 2);

            // 二乗距離が 1 より僅かに大きい点は double oracle では範囲外。
            // float では平方根が 1 に丸められ、実 Controller は境界内と扱う。
            var ambiguous = new StreamingCandidateSet(new[] { new StreamingCandidate("edge",
                new Bounds(new Vector3(1, 0, 0.0003f), Vector3.one)) });
            StreamingRequestRecorder? recorder = null;
            var runner = new StreamingBenchmarkRunner(ambiguous, new StreamingPolicySettings(1, 2, 1), 2, 3,
                backend => recorder = new StreamingRequestRecorder(backend));
            var observation = runner.Tick(new[] { Vector3.zero });
            Assert.That(observation.Oracle.Desired, Does.Not.Contain("edge"));
            Assert.That(recorder!.Requests.Where(request => request.Add).Select(request => request.Id), Is.EqualTo(new[] { "edge" }));
            TestContext.Out.WriteLine($"S92TRACE|float-boundary|doubleSquared={observation.Oracle.DistanceSquared["edge"]:R}|radius=1|floatDesired=edge|doubleDesired=empty|classification=ambiguous-not-B4");
        }

        [Test]
        public void S92_AC3_LongSequence()
        {
            var observations = Sequence(Candidates(("A", 0), ("B", 100)), new StreamingPolicySettings(2, 3, 1), 2, 3,
                t => new[] { new Vector3((t / 100) % 2 == 0 ? 0 : 100, 0, 0) }, 600);
            for (var stop = 0; stop < 600; stop += 100) CheckWindow(observations, stop, stop + 100);
            // 途中だけ retain 外に resident が残る反例。最終窓だけを見れば見逃す。
            observations[20].Oracle.Desired.Remove("A");
            observations[20].Oracle.Retain.Remove("A");
            Assert.Throws<AssertionException>(() => CheckWindow(observations, 0, 100));
            CheckWindow(observations, 500, 600);
        }
        [Test]
        public void S92_AC4_NumericDomain()
        {
            // 比較域は一次元の整数座標。半径以下に入る可能性のある |dx| <= 64 では
            // 整数 dx とその平方は float で正確、平方根は整数を返す。半整数半径との差は
            // 少なくとも 0.5 で、候補間の距離差は 0 または 1 以上。遠方候補は半径の
            // 数百倍以上離れるため、float の丸めで近傍には入らない。
            foreach (var x in Enumerable.Range(-27, 10000))
            {
                var center = x < 27 ? 4 * x : 10000 + 4 * (x - 27);
                for (var focus = 0; focus <= 16; focus++)
                {
                    var distance = Math.Abs(center - focus);
                    foreach (var radius in new[] { 12.5f, 20.5f, 40.5f, 48.5f })
                    {
                        var oracle = distance * (double)distance <= (double)radius * radius;
                        var rounded = Mathf.Sqrt((float)(center - focus) * (center - focus));
                        Assert.That(rounded <= radius, Is.EqualTo(oracle), $"x={center}, focus={focus}, radius={radius}");
                        if (distance <= 64) Assert.That(rounded, Is.EqualTo((float)distance));
                    }
                }
            }
        }

        [Test]
        public void S92_AC7_Observation()
        {
            var candidates = Candidates(("A", 0), ("B", 1));
            var settings = new StreamingPolicySettings(2, 3, 1);
            StreamingRequestRecorder? recorder = null;
            var recorded = new StreamingBenchmarkRunner(candidates, settings, 2, 3,
                backend => recorder = new StreamingRequestRecorder(backend));
            var plain = new StreamingBenchmarkRunner(candidates, settings, 2, 3);
            for (var tick = 0; tick < 20; tick++)
            {
                var before = recorder!.Requests.Count;
                var focus = new[] { new Vector3(tick < 8 ? 0 : 100, 0, 0) };
                var a = recorded.Tick(focus);
                var b = plain.Tick(focus);
                Assert.That(a.Delivered.Select(x => x.ToString()), Is.EqualTo(b.Delivered.Select(x => x.ToString())));
                Assert.That(a.P.Loaded.SetEquals(b.P.Loaded) && a.Q.Loaded.SetEquals(b.Q.Loaded), Is.True);
                Assert.That(a.Q.PendingAdd.SetEquals(b.Q.PendingAdd) && a.Q.PendingRemove.SetEquals(b.Q.PendingRemove), Is.True);
                var adds = recorder.Requests.Skip(before).Where(x => x.Add).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
                var removes = recorder.Requests.Skip(before).Where(x => !x.Add).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
                Assert.That(adds.SetEquals(b.Q.PendingAdd.Except(b.P.PendingAdd)), Is.True);
                Assert.That(removes.SetEquals(b.Q.PendingRemove.Except(b.P.PendingRemove)), Is.True);
            }
        }
        private static string Ids(IEnumerable<string> values) => string.Join(",", values.OrderBy(x => x, StringComparer.Ordinal));

        private sealed class TraceResult
        {
            public readonly List<StreamingBenchmarkRunner.Observation> Observations = new();
            public readonly List<string[]> Requests = new();
            public readonly List<string> IssueWaits = new();
            public readonly List<string> LoadWaits = new();
            public StreamingBenchmarkMetrics.Result Window = null!;
        }

        private static void AssertTraceStates(IReadOnlyList<StreamingBenchmarkRunner.Observation> observations,
            string[] expectedDesired, string[] expectedRetain, string[] expectedLoaded, string[] expectedPAdd,
            string[] expectedPRemove, string[] expectedQAdd, string[] expectedQRemove, string[] expectedDelivered)
        {
            Assert.That(observations.Count, Is.EqualTo(expectedDesired.Length));
            for (var tick = 0; tick < observations.Count; tick++)
            {
                var o = observations[tick];
                Assert.That(Ids(o.Oracle.Desired), Is.EqualTo(expectedDesired[tick]), $"desired {tick}");
                Assert.That(Ids(o.Oracle.Retain), Is.EqualTo(expectedRetain[tick]), $"retain {tick}");
                Assert.That(Ids(o.P.Loaded), Is.EqualTo(expectedLoaded[tick]), $"P loaded {tick}");
                Assert.That(Ids(o.Q.Loaded), Is.EqualTo(expectedLoaded[tick]), $"Q loaded {tick}");
                Assert.That(Ids(o.P.PendingAdd), Is.EqualTo(expectedPAdd[tick]), $"P add {tick}");
                Assert.That(Ids(o.P.PendingRemove), Is.EqualTo(expectedPRemove[tick]), $"P remove {tick}");
                Assert.That(Ids(o.Q.PendingAdd), Is.EqualTo(expectedQAdd[tick]), $"Q add {tick}");
                Assert.That(Ids(o.Q.PendingRemove), Is.EqualTo(expectedQRemove[tick]), $"Q remove {tick}");
                Assert.That(string.Join(",", o.Delivered.Select(x => x.ToString())), Is.EqualTo(expectedDelivered[tick]), $"delivery {tick}");
            }
        }

        private static TraceResult Trace(string name, StreamingCandidateSet candidates, StreamingPolicySettings settings,
            int addDelay, int removeDelay, Func<int, Vector3[]> focus, int ticks)
        {
            StreamingRequestRecorder? recorder = null;
            var runner = new StreamingBenchmarkRunner(candidates, settings, addDelay, removeDelay,
                backend => recorder = new StreamingRequestRecorder(backend));
            var trace = new TraceResult();
            var observations = trace.Observations;
            var starts = new Dictionary<string, int>(StringComparer.Ordinal);
            var issuedAt = new Dictionary<string, int>(StringComparer.Ordinal);
            var loadedAt = new Dictionary<string, int>(StringComparer.Ordinal);
            var pendingLoadStarts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < ticks; i++)
            {
                var before = recorder!.Requests.Count;
                var o = runner.Tick(focus(i));
                observations.Add(o);
                var newRequests = recorder.Requests.Skip(before).ToArray();
                trace.Requests.Add(newRequests.Select(x => (x.Add ? "add:" : "remove:") + x.Id + ":" + x.Priority).ToArray());
                var requests = newRequests.Select(x => (x.Add ? "add:" : "remove:") + x.Id + ":" + x.Priority);
                TestContext.Out.WriteLine($"S92TRACE|{name}|{i}|focus={string.Join(";", focus(i).Select(x => x.x))}|desired={Ids(o.Oracle.Desired)}|retain={Ids(o.Oracle.Retain)}|" +
                    $"P.loaded={Ids(o.P.Loaded)}|P.add={Ids(o.P.PendingAdd)}|P.remove={Ids(o.P.PendingRemove)}|" +
                    $"Q.loaded={Ids(o.Q.Loaded)}|Q.add={Ids(o.Q.PendingAdd)}|Q.remove={Ids(o.Q.PendingRemove)}|" +
                    $"issued={string.Join(",", requests)}|delivered={string.Join(",", o.Delivered.Select(x => x.ToString()))}");
                foreach (var id in starts.Keys.Where(id => !o.Oracle.Desired.Contains(id)).ToArray())
                {
                    TestContext.Out.WriteLine($"S92TRACE|{name}|interval-end|{i}|id={id}|start={starts[id]}|issue={(issuedAt.TryGetValue(id, out var issue) ? issue.ToString() : "unissued")}|load={(loadedAt.TryGetValue(id, out var load) ? load.ToString() : "unloaded")}|reason=left-desired");
                    // The desired interval can end before an already-issued Add is delivered.
                    // Keep that ID's start until delivery so the trace still records its wait.
                    if (issuedAt.ContainsKey(id) && !loadedAt.ContainsKey(id))
                        pendingLoadStarts[id] = starts[id];
                    starts.Remove(id); issuedAt.Remove(id); loadedAt.Remove(id);
                }
                foreach (var delivery in o.Delivered)
                {
                    if (delivery.Kind == StreamingBenchmarkBackend.CompletionKind.Add &&
                        pendingLoadStarts.TryGetValue(delivery.CellId, out var pendingStart))
                    {
                        trace.LoadWaits.Add($"{delivery.CellId}@{pendingStart}={i - pendingStart}");
                        pendingLoadStarts.Remove(delivery.CellId);
                    }
                }
                foreach (var id in o.Oracle.Desired)
                {
                    if (!starts.ContainsKey(id)) starts.Add(id, i);
                    if (!issuedAt.ContainsKey(id) && newRequests.Any(request => request.Add && request.Id == id))
                    {
                        issuedAt.Add(id, i);
                        trace.IssueWaits.Add($"{id}@{starts[id]}={i - starts[id]}");
                    }
                    if (!loadedAt.ContainsKey(id) && o.P.Loaded.Contains(id))
                    {
                        loadedAt.Add(id, i);
                        trace.LoadWaits.Add($"{id}@{starts[id]}={i - starts[id]}");
                    }
                    TestContext.Out.WriteLine($"S92TRACE|{name}|interval|{i}|id={id}|start={starts[id]}|issue={(issuedAt.TryGetValue(id, out var issue) ? issue.ToString() : "continuing")}|load={(loadedAt.TryGetValue(id, out var load) ? load.ToString() : "continuing")}");
                }
            }
            var m = StreamingBenchmarkMetrics.Measure(observations, 0, 0, ticks - 1);
            trace.Window = m;
            Assert.That(m.Valid, Is.True, m.Error);
            TestContext.Out.WriteLine($"S92TRACE|{name}|window|start=0|end={ticks - 1}|complete={m.WindowComplete}|" +
                $"outside={m.WindowOutside}|pendingAdd={m.WindowPendingAdd}|pendingRemove={m.WindowPendingRemove}|adds={m.WindowAdds}|removes={m.WindowRemoves}");
            TestContext.Out.WriteLine($"S92TRACE|{name}|summary|maxIssueWait={m.MaxIssueWait}|maxLoadWait={m.MaxLoadWait}|" +
                $"stale={m.StaleCompleted}|reentered={m.StaleReentered}|staleTicks={m.MaxStaleTicks}|continuing={m.ContinuingIntervals}");
            foreach (var tick in m.Ticks)
                TestContext.Out.WriteLine($"S92TRACE|{name}|metrics|{tick.Tick}|backlog={tick.Backlog}|pendingAdd={tick.PendingAdd}|pendingRemove={tick.PendingRemove}|adds={tick.Adds}|removes={tick.Removes}");
            return trace;
        }

        [Test]
        public void S92_AC7_RepresentativeTraces()
        {
            var wait = Trace("slot-wait", Candidates(("A", 0), ("B", 1)), new StreamingPolicySettings(2, 3, 1), 2, 3,
                t => new[] { Vector3.zero }, 8);
            AssertTraceStates(wait.Observations,
                new[] { "A,B", "A,B", "A,B", "A,B", "A,B", "A,B", "A,B", "A,B" },
                new[] { "A,B", "A,B", "A,B", "A,B", "A,B", "A,B", "A,B", "A,B" },
                new[] { "", "", "A", "A", "A,B", "A,B", "A,B", "A,B" },
                new[] { "", "A", "", "B", "", "", "", "" }, new[] { "", "", "", "", "", "", "", "" },
                new[] { "A", "A", "B", "B", "", "", "", "" }, new[] { "", "", "", "", "", "", "", "" },
                new[] { "", "", "Add:A", "", "Add:B", "", "", "" });
            Assert.That(wait.Observations[0].Q.PendingAdd, Is.EquivalentTo(new[] { "A" }));
            Assert.That(wait.Observations[2].P.Loaded, Is.EquivalentTo(new[] { "A" }));
            Assert.That(wait.Observations[2].Q.PendingAdd, Is.EquivalentTo(new[] { "B" }));
            Assert.That(wait.Observations[4].P.Loaded, Is.EquivalentTo(new[] { "A", "B" }));
            Assert.That(wait.Requests, Is.EqualTo(new[] { new[] { "add:A:0" }, Array.Empty<string>(), new[] { "add:B:0" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>() }));
            Assert.That(wait.IssueWaits, Is.EquivalentTo(new[] { "A@0=0", "B@0=2" }));
            Assert.That(wait.LoadWaits, Is.EquivalentTo(new[] { "A@0=2", "B@0=4" }));
            var waitMetrics = StreamingBenchmarkMetrics.Measure(wait.Observations, 0, 0, 7);
            Assert.That(waitMetrics.MaxIssueWait, Is.EqualTo(2));
            Assert.That(waitMetrics.MaxLoadWait, Is.EqualTo(4));
            // A and B are pending for ticks 0–1 and 2–3 respectively; both are issued once.
            Assert.That(wait.Window.WindowComplete, Is.True);
            Assert.That((wait.Window.WindowOutside, wait.Window.WindowPendingAdd, wait.Window.WindowPendingRemove, wait.Window.WindowAdds, wait.Window.WindowRemoves), Is.EqualTo((0L, 4L, 0L, 2L, 0L)));
            var swapped = Trace("slot-wait-swapped", Candidates(("A", 1), ("B", 0)), new StreamingPolicySettings(2, 3, 1), 2, 3,
                t => new[] { Vector3.zero }, 8);
            Assert.That(swapped.Observations[0].Q.PendingAdd, Is.EquivalentTo(new[] { "B" }));
            Assert.That(swapped.Observations[2].Q.PendingAdd, Is.EquivalentTo(new[] { "A" }));
            Assert.That(swapped.Requests, Is.EqualTo(new[] { new[] { "add:B:0" }, Array.Empty<string>(), new[] { "add:A:0" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>() }));
            Assert.That(swapped.IssueWaits, Is.EquivalentTo(new[] { "B@0=0", "A@0=2" }));
            Assert.That(swapped.LoadWaits, Is.EquivalentTo(new[] { "B@0=2", "A@0=4" }));
            Assert.That(StreamingBenchmarkMetrics.Measure(swapped.Observations, 0, 0, 7).MaxIssueWait, Is.EqualTo(2));
            var retain = Trace("retain-only", Candidates(("A", 0)), new StreamingPolicySettings(2, 4, 1), 2, 3,
                t => new[] { new Vector3(t < 4 ? 0 : 3, 0, 0) }, 8);
            AssertTraceStates(retain.Observations,
                new[] { "A", "A", "A", "A", "", "", "", "" }, new[] { "A", "A", "A", "A", "A", "A", "A", "A" },
                new[] { "", "", "A", "A", "A", "A", "A", "A" }, new[] { "", "A", "", "", "", "", "", "" },
                new[] { "", "", "", "", "", "", "", "" }, new[] { "A", "A", "", "", "", "", "", "" },
                new[] { "", "", "", "", "", "", "", "" }, new[] { "", "", "Add:A", "", "", "", "", "" });
            Assert.That(retain.Observations[4].Oracle.Desired, Is.Empty);
            Assert.That(retain.Observations[4].Oracle.Retain, Is.EquivalentTo(new[] { "A" }));
            Assert.That(retain.Observations[7].Q.Loaded, Is.EquivalentTo(new[] { "A" }));
            Assert.That(retain.Requests, Is.EqualTo(new[] { new[] { "add:A:0" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>() }));
            Assert.That(retain.IssueWaits, Is.EquivalentTo(new[] { "A@0=0" }));
            Assert.That(retain.LoadWaits, Is.EquivalentTo(new[] { "A@0=2" }));
            // A is pending at 0–1, then remains within retain through tick 7.
            Assert.That(retain.Window.WindowComplete, Is.True);
            Assert.That((retain.Window.WindowOutside, retain.Window.WindowPendingAdd, retain.Window.WindowPendingRemove, retain.Window.WindowAdds, retain.Window.WindowRemoves), Is.EqualTo((0L, 2L, 0L, 1L, 0L)));
            var stale = Trace("stale-reentry", Candidates(("A", 0)), new StreamingPolicySettings(1, 2, 1), 2, 4,
                t => new[] { new Vector3(t == 1 || t == 2 ? 100 : 0, 0, 0) }, 8);
            AssertTraceStates(stale.Observations,
                new[] { "A", "", "", "A", "A", "A", "A", "A" }, new[] { "A", "", "", "A", "A", "A", "A", "A" },
                new[] { "", "", "A", "A", "A", "", "", "A" }, new[] { "", "A", "", "", "", "", "A", "" },
                new[] { "", "", "A", "A", "A", "", "", "" }, new[] { "A", "A", "", "", "", "A", "A", "" },
                new[] { "", "A", "A", "A", "A", "", "", "" }, new[] { "", "", "Add:A", "", "", "Remove:A", "", "Add:A" });
            Assert.That(stale.Observations[0].Q.PendingAdd, Is.EquivalentTo(new[] { "A" }));
            Assert.That(stale.Observations[1].Q.PendingRemove, Is.EquivalentTo(new[] { "A" }));
            Assert.That(stale.Observations[2].Delivered.Select(x => x.ToString()), Is.EqualTo(new[] { "Add:A" }));
            Assert.That(stale.Observations[3].Oracle.Retain, Does.Contain("A"));
            Assert.That(stale.Observations[5].Delivered.Select(x => x.ToString()), Is.EqualTo(new[] { "Remove:A" }));
            Assert.That(stale.Requests, Is.EqualTo(new[] { new[] { "add:A:0" }, new[] { "remove:A:0" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), new[] { "add:A:0" }, Array.Empty<string>(), Array.Empty<string>() }));
            Assert.That(stale.IssueWaits, Is.EquivalentTo(new[] { "A@0=0", "A@3=2" }));
            Assert.That(stale.LoadWaits, Is.EquivalentTo(new[] { "A@0=2", "A@3=0" }));
            var staleMetrics = StreamingBenchmarkMetrics.Measure(stale.Observations, 3, 0, 7);
            Assert.That(staleMetrics.StaleCompleted, Is.EqualTo(1));
            Assert.That(staleMetrics.StaleReentered, Is.EqualTo(1));
            Assert.That(staleMetrics.MaxStaleTicks, Is.EqualTo(3));
            // A is outside retain only at 2; Add is pending at 0–1 and 5–6,
            // Remove at 1–4, with Add requests at 0 and 5 and Remove at 1.
            Assert.That(stale.Window.WindowComplete, Is.True);
            Assert.That((stale.Window.WindowOutside, stale.Window.WindowPendingAdd, stale.Window.WindowPendingRemove, stale.Window.WindowAdds, stale.Window.WindowRemoves), Is.EqualTo((1L, 4L, 4L, 2L, 1L)));
        }
    }
}
