#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyMeasurementFixture;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal static class StreamingPolicyByteOutput
    {
        private const string DedicatedFilter =
            @"^OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingPolicyByteTests\.S92ByteExperiment$";

        internal static string InvocationDirectory()
        {
            var args = Environment.GetCommandLineArgs();
            var filter = Array.FindIndex(args, a => a.Equals("-testFilter", StringComparison.OrdinalIgnoreCase));
            Require(filter >= 0 && filter + 1 < args.Length && args[filter + 1] == DedicatedFilter,
                "The Profiler capture is owned by the exact dedicated EditMode test invocation");
            var index = Array.FindIndex(args, a => a.Equals("-testResults", StringComparison.OrdinalIgnoreCase));
            Require(index >= 0 && index + 1 < args.Length && Path.IsPathRooted(args[index + 1]),
                "The dedicated batch must supply an absolute -testResults path");
            var path = Path.GetFullPath(args[index + 1]);
            var dir = Path.GetDirectoryName(path)!;
            Require(Path.GetFileName(path) == "results.xml" && Guid.TryParseExact(Path.GetFileName(dir), "D", out _) &&
                Directory.Exists(dir), "Expected a fresh invocation directory from run-tests.ps1");
            return dir;
        }

        internal static StreamWriter Open(string directory) =>
            new(new FileStream(Path.Combine(directory, "byte-records.txt"), FileMode.CreateNew, FileAccess.Write));

        internal static void WriteManifest(TextWriter log, int managedThread)
        {
            var mono = Type.GetType("Mono.Runtime");
            Require(mono != null, "Expected Unity Editor Mono");
            var displayName = mono!.GetMethod("GetDisplayName", BindingFlags.NonPublic | BindingFlags.Static);
            var runtime = displayName?.Invoke(null, null) as string ?? Environment.Version.ToString();
            var lockPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Packages/packages-lock.json"));
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(lockPath);
            var hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            var revision = StreamingPolicyMeasurementTests.SourceRevision();
            log.WriteLine($"manifest|v1|{revision}|{Application.unityVersion}|Mono {runtime}|{hash}|{managedThread}");
            log.WriteLine($"fixture|deterministic|{AddDelay}|{RemoveDelay}|{Repeats}|{Ticks}|{MoveStop}|{QuietTicks}|bytes");
            log.WriteLine($"environment|{SystemInfo.operatingSystem}|{SystemInfo.processorType}|{SystemInfo.graphicsDeviceType}");
            log.WriteLine("scope|synchronous-editor-thread|raw-profiler-can-intervene|compare-only-same-route-backend-host-and-settings");
            log.WriteLine("tick-columns|condition|repetition|tick|phase|route|first|p-add|q-add|p-remove|q-remove|tick-bytes|receipt-bytes|policy-bytes");
            log.WriteLine("policy-state-columns|condition|repetition|tick|desired|retain|p-loaded|p-pending-add|p-pending-remove|q-loaded|q-pending-add|q-pending-remove");
            log.Flush();
        }

        internal static void WriteWindows(TextWriter log, IReadOnlyList<Totals?> values)
        {
            for (var i = 0; i < values.Count; i++)
            {
                var value = values[i];
                log.WriteLine(value.HasValue
                    ? $"window-total|{i}|measured|{value.Value.Tick}|{value.Value.Receipts}|{value.Value.Policy}"
                    : $"window-total|{i}|missing");
            }
        }
    }
}
