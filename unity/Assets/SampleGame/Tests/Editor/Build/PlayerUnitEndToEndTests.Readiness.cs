#nullable enable

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using KindCases = OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayerUnitEndToEndTests
    {
        private const string Blocked = "Start blocked: content is not ready";
        private const int PrefetchSeconds = 300, PrefetchFailureSeconds = 120, StallSeconds = 60,
            BlockedSeconds = 90, FailureEvidenceSeconds = 120;
        private static readonly Regex SupplyEnd = new(
            @"\[ContentUnits\] supply batch=(?<batch>\d+) kind=(?<kind>\w+) units=(?<units>\S+) state=(?<state>\w+)");

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnitsPrefetchHuman() => Launch(nameof(LaunchPlayableUnitsPrefetchHuman));

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnitsStallRecoverHuman() => Launch(nameof(LaunchPlayableUnitsStallRecoverHuman));

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnitsCloseDuringPrefetch() => Launch(nameof(LaunchPlayableUnitsCloseDuringPrefetch));

        private static bool StallsDuringReadiness(string name)
            => name == nameof(LaunchPlayableUnitsStallRecoverHuman) || name == nameof(LaunchPlayableUnitsCloseDuringPrefetch);

        private static bool IsReadinessCase(string name)
            => StallsDuringReadiness(name) || name == nameof(LaunchPlayableUnitsPrefetchHuman);

        private static void DriveReadiness(Preparation input, ContentRevisionIndex index, Observation observation,
            PlayerProcessRun run, string player)
        {
            if (!run.WaitForLine(KindCases.FirstSceneLine, TimeSpan.FromSeconds(observation.firstSceneSeconds), "first-scene")) return;
            var firstSceneAt = ParseUtc(run.FirstSceneLineUtc);
            var requestsPath = Required("REQUESTS");

            if (input.caseName == nameof(LaunchPlayableUnitsCloseDuringPrefetch))
            {
                DriveCloseDuringPrefetch(input, run, requestsPath, firstSceneAt, observation);
                return;
            }

            var gameLog = Path.Combine(player, KindCases.LocalDirectoryName, "Log");
            DateTime click;
            if (input.caseName == nameof(LaunchPlayableUnitsStallRecoverHuman))
            {
                if (!ObserveStallAndRecover(input, run, requestsPath, gameLog, firstSceneAt, observation, out click)) return;
            }
            else
            {
                if (!ObservePrefetch(input, index, run, requestsPath, firstSceneAt)) return;
                if (!WaitClick(run, "click", observation.clickSeconds, out click)) return;
                observation.clickUtc = PlayerProcessRun.Utc(click);
            }

            if (!run.WaitUntil(() => GameProbe(gameLog, Ready, click) != null,
                    Remaining(click, observation.observationSeconds), "player-ready")) return;
            observation.observedUtc = Now();
            WriteReadinessRecord(run, "observed", observation);
            if (!WaitClick(run, "close", observation.closeSignalSeconds, out var close)) return;
            observation.closeSignalUtc = PlayerProcessRun.Utc(close);
            run.RequestClose();
            run.WaitForExit(TimeSpan.FromSeconds(observation.closeSeconds), "close");
        }

        private static bool ObservePrefetch(Preparation input, ContentRevisionIndex index, PlayerProcessRun run,
            string requestsPath, DateTime firstSceneAt)
        {
            var remaining = index.Units.Where(unit => !input.bootstrap.Contains(unit.Name)).ToArray();
            bool Observed()
            {
                var lines = ReadRequests(requestsPath);
                return remaining.All(unit => FindSupplyEnd(run, "Prefetch", "Succeeded", unit.Name) != null
                    && lines.Any(line => line.path.StartsWith(unit.Identity + "/content/", StringComparison.Ordinal)
                        && line.status == 200 && line.@event == "completed" && line.rule == -1));
            }

            if (!run.WaitUntil(Observed, Remaining(firstSceneAt, PrefetchSeconds), "prefetch")) return false;
            WriteReadinessRecord(run, "prefetch-observation", new PrefetchObservation
            { firstSceneUtc = run.FirstSceneLineUtc, observedUtc = Now(), seconds = PrefetchSeconds });
            Snapshot(input.cache, run.CaseDirectory, "prefetched");
            return true;
        }

        private static bool ObserveStallAndRecover(Preparation input, PlayerProcessRun run, string requestsPath,
            string gameLog, DateTime firstSceneAt, Observation observation, out DateTime click2)
        {
            click2 = default;
            // Player の初回 Scene を観測する刻みの中で、server は既に応答を止めていることがある。
            var startedAt = ParseUtc(observation.startedUtc);
            if (!run.WaitUntil(() => ObservedFailure(run, "Prefetch", "prefetch", input.unit)
                    && FindStall(requestsPath, input.path, 0, 0, startedAt, true) != null,
                    Remaining(firstSceneAt, PrefetchFailureSeconds), "prefetch-failed")) return false;

            var prefetch = FindStall(requestsPath, input.path, 0, 0, startedAt, true)!;
            var bodyProgram = JsonUtility.ToJson(new ServerProgram
            { rules = new[] { new ServerRule { path = input.path, stallAfterBytes = 1 } } });
            WriteReadinessRecord(run, "prefetch-failed", new StallObservation
            {
                observedUtc = Now(), server = prefetch.raw, seconds = PrefetchFailureSeconds,
                programChangedUtc = ReplaceProgram(run, "body", bodyProgram),
            });

            if (!WaitClick(run, "click", observation.clickSeconds, out var click)) return false;
            observation.clickUtc = PlayerProcessRun.Utc(click);
            PlayerGameLogLine? blocked = null;
            if (!run.WaitUntil(() => (blocked = GameProbe(gameLog, Blocked, click)) != null,
                    Remaining(click, BlockedSeconds), "title-blocked")) return false;
            var blockedAt = Now();
            if (!run.WaitUntil(() => ObservedFailure(run, "Request", "request", input.unit)
                    && FindStall(requestsPath, input.path, 200, 1, click, true) != null,
                    Remaining(click, FailureEvidenceSeconds), "request-failed")) return false;
            var request = FindStall(requestsPath, input.path, 200, 1, click, true)!;
            WriteReadinessRecord(run, "blocked", new StallObservation
            {
                observedUtc = blockedAt, clickUtc = observation.clickUtc, blocked = blocked, server = request.raw,
                seconds = BlockedSeconds, evidenceSeconds = FailureEvidenceSeconds,
                programChangedUtc = ReplaceProgram(run, "clear", "{\"rules\":[]}"),
            });

            if (!WaitClick(run, "click2", observation.clickSeconds, out click2)) return false;
            WriteReadinessRecord(run, "retry", new StallObservation { clickUtc = PlayerProcessRun.Utc(click2), observedUtc = Now() });
            return true;
        }

        private static void DriveCloseDuringPrefetch(Preparation input, PlayerProcessRun run, string requestsPath,
            DateTime firstSceneAt, Observation observation)
        {
            var startedAt = ParseUtc(observation.startedUtc);
            ServerEvent? stall = null;
            if (!run.WaitUntil(() => (stall = FindStall(requestsPath, input.path, 200, 1, startedAt, false)) != null,
                    Remaining(firstSceneAt, StallSeconds), "prefetch-stalled")) return;

            var observed = Now();
            run.RequestClose();
            WriteReadinessRecord(run, "close-during-prefetch", new StallObservation
            { observedUtc = observed, closeRequestedUtc = run.CloseRequestedUtc, server = stall?.raw ?? "", seconds = StallSeconds });
            run.WaitForExit(TimeSpan.FromSeconds(observation.closeSeconds), "close");
        }

        private static Match? FindSupplyEnd(PlayerProcessRun run, string kind, string state, string unit)
        {
            var firstScene = run.LogText.IndexOf(KindCases.FirstSceneLine, StringComparison.Ordinal);
            if (firstScene < 0) return null;
            return SupplyEnd.Matches(run.LogText, firstScene).Cast<Match>().FirstOrDefault(match => match.Groups["kind"].Value == kind
                && match.Groups["state"].Value == state && match.Groups["units"].Value.Split(',').Contains(unit));
        }

        private static bool ObservedFailure(PlayerProcessRun run, string kind, string reportKind, string unit)
            => FindSupplyEnd(run, kind, "Failed", unit) is Match end
                && run.LogText.Contains("[ContentUnits] Unit " + reportKind + " failed (batch " + end.Groups["batch"].Value + ": ");

        private static PlayerGameLogLine? GameProbe(string directory, string text, DateTime after)
            => PlayerProcessRun.ReadGameLog(directory, "", new[] { text }).FirstOrDefault(line => line.message.Contains(text)
                && DateTime.TryParse(line.timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var at)
                && at >= after);

        private static bool WaitClick(PlayerProcessRun run, string name, int seconds, out DateTime utc)
        {
            var path = Path.Combine(run.CaseDirectory, name);
            var seen = run.WaitUntil(() => File.Exists(path), TimeSpan.FromSeconds(seconds), name);
            utc = seen ? File.GetLastWriteTimeUtc(path) : default;
            return seen;
        }

        private static DateTime ParseUtc(string utc)
            => DateTime.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);

        private static TimeSpan Remaining(DateTime start, int seconds) => start.AddSeconds(seconds) - DateTime.UtcNow;

        private static ServerEvent? FindStall(string requests, string path, int status, long bytes, DateTime after, bool closed)
        {
            var lines = ReadRequests(requests);
            return lines.FirstOrDefault(line => line.@event == "stall-start" && line.path == path
                && line.status == status && line.bytesSent == bytes && ParseUtc(line.utc) >= after
                && (!closed || lines.Any(other => other.@event == "client-closed" && other.path == line.path
                    && other.remote == line.remote && ParseUtc(other.utc) >= ParseUtc(line.utc))));
        }

        private static string ReplaceProgram(PlayerProcessRun run, string version, string contents)
        {
            var program = Required("PROGRAM");
            var path = program + "." + version;
            File.WriteAllText(path, contents);
            File.Replace(path, program, null);
            var now = Now();
            File.WriteAllText(Path.Combine(run.CaseDirectory, "program-" + version + ".json"), contents);
            return now;
        }

        private static ServerEvent[] ReadRequests(string path)
        {
            if (!File.Exists(path)) return Array.Empty<ServerEvent>();
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var lines = reader.ReadToEnd().Split('\n');
            return lines.Take(lines.Length - 1).Where(raw => !string.IsNullOrWhiteSpace(raw)).Select(raw =>
            {
                var parsed = JsonUtility.FromJson<ServerEvent>(raw);
                parsed.raw = raw.TrimEnd('\r');
                return parsed;
            }).ToArray();
        }

        private static void WriteReadinessRecord(PlayerProcessRun run, string name, object value)
            => File.WriteAllText(Path.Combine(run.CaseDirectory, name + ".json"), JsonUtility.ToJson(value, true));

        private static void RecordStaging(string cache, string directory)
        {
            var path = Path.Combine(cache, "staging");
            var entries = Directory.Exists(path)
                ? Directory.GetFileSystemEntries(path).Select(entry => Path.GetFileName(entry)).ToArray()
                : Array.Empty<string>();
            File.WriteAllLines(Path.Combine(directory, "staging-after.txt"), entries);
        }

        [Serializable]
        private sealed class ServerProgram { public ServerRule[] rules = Array.Empty<ServerRule>(); }

        [Serializable]
        private sealed class ServerRule { public string path = ""; public int stallAfterBytes; }

        [Serializable]
        private sealed class ServerEvent
        {
            public string utc = "", path = "", remote = "", @event = "";
            public int status, rule;
            public long bytesSent;
            [NonSerialized] public string raw = "";
        }

        [Serializable]
        private sealed class PrefetchObservation
        {
            public string firstSceneUtc = "", observedUtc = "";
            public int seconds;
        }

        [Serializable]
        private sealed class StallObservation
        {
            public string observedUtc = "", clickUtc = "", closeRequestedUtc = "", programChangedUtc = "", server = "";
            public int seconds, evidenceSeconds;
            public PlayerGameLogLine? blocked;
        }
    }
}
