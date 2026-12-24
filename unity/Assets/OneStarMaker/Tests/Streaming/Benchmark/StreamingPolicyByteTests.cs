#nullable enable

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyMeasurementFixture;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    public sealed class StreamingPolicyByteTests
    {
        private const int TimeoutMs = 600_000;
        // Leave time for the active iterator to unwind and restore the editor profiler.
        private const int WatchdogMs = TimeoutMs - 10_000;
        private const int RawUpdateLimit = 120;

        [UnityTest, Explicit, Timeout(TimeoutMs)]
        public IEnumerator S92ByteExperiment()
        {
            var watch = Stopwatch.StartNew();
            var managedThread = Environment.CurrentManagedThreadId;
            void Check()
            {
                Require(watch.ElapsedMilliseconds < WatchdogMs, "Byte experiment watchdog elapsed");
                Require(Environment.CurrentManagedThreadId == managedThread, "The experiment changed test threads");
                Require(!TaskTracker.EditorEnableState.EnableTracking, "UniTask Tracker must be off");
            }

            Check();
            Require(Application.isBatchMode && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null,
                "Byte experiment requires the dedicated graphics-enabled batch");
            var directory = StreamingPolicyByteOutput.InvocationDirectory();
            using var log = StreamingPolicyByteOutput.Open(directory);
            StreamingPolicyByteOutput.WriteManifest(log, managedThread);
            log.WriteLine("state|experiment|incomplete");
            log.WriteLine("state|formal|not-run");

            var qualification = new StreamingPolicyByteRun(null, 0, 0);
            var warmCounter = new StreamingPolicyByteProbe.Counter(1, TextWriter.Null);
            new StreamingPolicyByteControls(warmCounter).Execute(warmCounter, 0, TextWriter.Null);
            warmCounter.Read();

            var counter = RunCounter(qualification, log, Check);
            var counterQualified = Qualifies(counter, 0, true);
            log.WriteLine(counterQualified
                ? "qualification|counter|1|qualified"
                : "qualification|counter|1|unavailable|zero-delta-for-all-known-allocations");
            log.Flush();

            if (counterQualified)
            {
                log.WriteLine("qualification|raw|0|not-run");
            }
            else
            {
                Totals?[]? raw = null;
                yield return RunProfile(qualification, log, directory, Check, value => raw = value);
                var rawQualified = raw != null && Qualifies(raw, 0, true);
                log.WriteLine(rawQualified ? "qualification|raw|1|qualified"
                    : "qualification|raw|1|unavailable|" + (raw == null ? "no-target-frame" : "allocation-observation-missing"));
                log.Flush();
                if (!rawQualified)
                {
                    log.WriteLine("state|formal|unavailable");
                    log.WriteLine("state|experiment|complete");
                    yield break;
                }
            }

            var route = counterQualified ? "counter" : "raw";
            log.WriteLine($"state|formal|started|{route}");
            var runsReported = 0;
            var ticksReported = 0;
            foreach (var condition in Conditions())
            {
                var warm = new StreamingPolicyByteRun(condition.Name, condition.Count, 0);
                if (counterQualified)
                    warm.Warm(new StreamingPolicyByteProbe.Counter(warm.RequestCapacity, TextWriter.Null), Check);
                else
                {
                    using var markers = new StreamingPolicyByteProfile(Ticks);
                    warm.Warm(markers, Check);
                }
                log.WriteLine($"warmup|{condition.Name}|{condition.Count}|1|{Ticks}|{route}|unrecorded");
                for (var repetition = 1; repetition <= Repeats; repetition++)
                {
                    Check();
                    var run = new StreamingPolicyByteRun(condition.Name, condition.Count, repetition);
                    Totals?[]? values = null;
                    if (counterQualified) values = RunCounter(run, log, Check);
                    else yield return RunProfile(run, log, directory, Check, value => values = value);
                    if (values == null) throw new InvalidOperationException("Qualified route lost the raw target frame");
                    Qualifies(values, 0, false);
                    Qualifies(values, run.WindowCount - ControlTicks, false);
                    ticksReported = checked(ticksReported + run.Report(values, log, route));
                    runsReported++;
                    log.Flush();
                }
            }
            Check();
            log.WriteLine($"state|formal|measured|{route}|{runsReported}|{ticksReported}");
            log.WriteLine("state|experiment|complete");
        }

        private static Totals?[] RunCounter(StreamingPolicyByteRun run, TextWriter log, Action check)
        {
            log.WriteLine($"capture|counter|{run.Id}");
            var probe = new StreamingPolicyByteProbe.Counter(run.RequestCapacity, log);
            run.Execute(probe, log, check);
            var windows = probe.Read();
            var values = Measure(windows, run.Expected, probe.Thread, probe.HasCompletedReadings);
            StreamingPolicyByteOutput.WriteWindows(log, values);
            return values;
        }

        private static IEnumerator RunProfile(StreamingPolicyByteRun run, TextWriter log,
            string directory, Action check, Action<Totals?[]?> completed)
        {
            log.WriteLine($"capture|raw|{run.Id}");
            var path = Path.Combine(directory, $"byte-{run.Id}.data");
            using var probe = new StreamingPolicyByteProfile(run.WindowCount);
            probe.WarmMarkers();
            new StreamingPolicyByteControls(probe).Execute(probe, 0, TextWriter.Null);
            probe.Arm();
            StreamingPolicyByteRawFrame? frame = null;
            var partial = false;
            var updates = 0;
            try
            {
                yield return null;
                check();
                probe.BeginCapture(log);
                run.Execute(probe, log, check);
                probe.EndCapture(log);
                log.Flush();
                while (updates < RawUpdateLimit && frame == null)
                {
                    yield return null;
                    check();
                    updates++;
                    frame = probe.FindFrame(log, updates, out partial);
                }
                log.WriteLine($"frame-search|{updates}|{partial}|{frame != null}");
            }
            finally
            {
                probe.Save(path, log);
            }
            Require(probe.HasCompletedCapture, "Profiler capture was disabled or incomplete");
            Require(!partial, "Raw frame contained only part of the uniquely anchored capture");
            if (frame == null)
            {
                completed(null);
                yield break;
            }
            var windows = frame.Read(log);
            var values = Measure(windows, run.Expected, frame.Thread, probe.HasCompletedCapture);
            CheckRawShape(windows, 0);
            if (run.WindowCount > ControlTicks)
                CheckRawShape(windows, run.WindowCount - ControlTicks);
            StreamingPolicyByteOutput.WriteWindows(log, values);
            completed(values);
        }
    }
}
