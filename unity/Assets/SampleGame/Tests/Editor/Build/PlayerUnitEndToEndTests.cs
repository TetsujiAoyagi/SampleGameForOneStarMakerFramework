#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
using KindCases = OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 準備と起動は別々の Editor process。準備だけが取得元を直接読み、起動では Player に渡す値と
    /// 実際に残った file を記録する。XML は観測の完了までを示し、製品の合否は原記録から判定する。
    /// </summary>
    public sealed partial class PlayerUnitEndToEndTests
    {
        private const int TestTimeoutMs = 3600000;
        private const string Set = "spring-full";
        private const string Target = "StandaloneWindows64-Player";
        private const string Ready = "Player ready at Cell stream spawn";

        private static string Required(string name)
        {
            var value = Environment.GetEnvironmentVariable("S45A_" + name);
            if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Missing S45A_" + name);
            return value!;
        }

        private static string RunRoot()
        {
            var run = KindCases.RunDirectory();
            if (Path.GetFileName(run) != Required("RUN_ID")) throw new InvalidOperationException("Run IDs differ.");
            var scenario = IsReadinessCase(Required("CASE")) ? "s45b" : "s45a";
            return Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(run)!)!, scenario, Required("RUN_ID"));
        }

        private static string Hash(string path)
        {
            using var stream = File.OpenRead(path);
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private static string Now() => PlayerProcessRun.Utc(DateTime.UtcNow);

        [Serializable]
        private sealed class Installed
        {
            public string identity = "", manifestSha256 = "";
        }

        // store の判定を再利用せず、実際の directory と manifest の bytes を前後で採る。
        private static Installed[] Snapshot(string cache, string directory, string name)
        {
            var root = Path.Combine(cache, "installed");
            var entries = Directory.GetDirectories(root).SelectMany(set =>
                Directory.GetDirectories(set).Select(path =>
                {
                    if (Path.GetFileName(set) != Set) throw new InvalidDataException("Unexpected installed set: " + set);
                    return new Installed
                    {
                        identity = Path.GetFileName(path),
                        manifestSha256 = Hash(Path.Combine(path, "transport.json")),
                    };
                })).OrderBy(x => x.identity, StringComparer.Ordinal).ToArray();
            File.WriteAllText(Path.Combine(directory, name + ".json"),
                JsonUtility.ToJson(new Listing { utc = Now(), installed = entries }, true));
            return entries;
        }

        [Serializable]
        private sealed class Listing
        {
            public string utc = "";
            public Installed[] installed = Array.Empty<Installed>();
        }

        [Serializable]
        private sealed class Preparation
        {
            public string runId = "", caseName = "", revision = "", digest = "", cache = "";
            public long budget;
            public string[] bootstrap = Array.Empty<string>();
            public string unit = "", identity = "", path = "";
            public long size;
        }

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public async Task AcquireBootstrap()
        {
            var origin = Required("ORIGIN");
            var input = new Preparation
            {
                runId = Required("RUN_ID"), caseName = Required("CASE"), cache = Required("CACHE"),
                revision = Required("REVISION"), digest = Required("DIGEST"),
            };
            var directory = Path.Combine(RunRoot(), input.caseName);
            if (Directory.Exists(directory) || Directory.EnumerateFileSystemEntries(input.cache).Any())
                throw new InvalidOperationException("Preparation needs a fresh case and cache.");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(origin, input.revision, "revision.json");
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(path), input.digest);
            if (!index.IsValid || index.Revision != input.revision || index.ContentSet != Set || index.Target != Target)
                throw new InvalidDataException("Invalid unit index: " + index.Detail);
            File.Copy(path, Path.Combine(directory, "revision.json"));
            input.bootstrap = index.WithAncestors(new[] { index.BootstrapUnit }).ToArray();
            // 全単位と索引・manifest を含む取得元全体の 2 倍を確保し、容量回収と観測を競合させない。
            input.budget = checked(2 * Directory.EnumerateFiles(origin, "*", SearchOption.AllDirectories)
                .Sum(file => new FileInfo(file).Length));

            var manifests = Directory.CreateDirectory(Path.Combine(directory, "manifests"));
            foreach (var unit in index.Units)
            {
                var copy = Path.Combine(manifests.FullName, unit.Name + ".json");
                File.Copy(Path.Combine(origin, unit.Identity, "transport.json"), copy);
                if (Hash(copy) != unit.ManifestSha256) throw new InvalidDataException("Manifest mismatch: " + unit.Name);
            }
            if (input.caseName == nameof(LaunchPlayableUnitsCorruptUnitHuman) || StallsDuringReadiness(input.caseName))
                SelectFault(input, index, manifests.FullName, origin);
            if (StallsDuringReadiness(input.caseName) && input.size < 2)
                throw new InvalidDataException("A one-byte stall must leave bytes in the response.");

            var request = new ContentUnitAcquisitionRequest(Set, Target, index.RootSchemaVersion,
                input.revision, input.digest, new[] { index.BootstrapUnit }, input.budget);
            var sources = new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("bootstrap", origin),
                ContentOriginTrust.AcceptDeclared) };
            // AcquireAsync は結果を返す前に lease を解放する。store 自身は root 値しか保持しない。
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
            var result = await ContentUnitAcquisition.AcquireAsync(request, new LocalContentArtifactSource(origin),
                sources, new ContentCacheStore(input.cache), timeout.Token);
            if (!result.IsSuccess) throw new InvalidOperationException(result.State + ": " + result.Reason);
            CheckBootstrap(input, index, Snapshot(input.cache, directory, "prepared"));
            File.WriteAllText(Path.Combine(directory, "preparation.json"), JsonUtility.ToJson(input, true));
        }

        private static void CheckBootstrap(Preparation input, ContentRevisionIndex index, Installed[] entries)
        {
            var expected = index.WithAncestors(new[] { index.BootstrapUnit }).Select(name => index.FindUnit(name)!).ToArray();
            if (!expected.Select(x => x.Name).SequenceEqual(input.bootstrap) || entries.Length != expected.Length
                || expected.Any(unit => !entries.Any(entry => entry.identity == unit.Identity && entry.manifestSha256 == unit.ManifestSha256))
                || Hash(Path.Combine(input.cache, "indexes", Set, input.revision + ".json")) != input.digest)
                throw new InvalidDataException("The cache must contain the pinned index and exactly the bootstrap units.");
        }

        private static void SelectFault(Preparation input, ContentRevisionIndex index, string manifests, string origin)
        {
            // HomeScene に payload は無い。InGame 到着に必要な PlayerScene の持ち主を起動前に一意に決める。
            var unit = index.Units.Single(x => x.Roots.Any(root => root.kind == "Scene" && root.logicalKey == "PlayerScene"));
            if (input.bootstrap.Contains(unit.Name)) throw new InvalidDataException("PlayerScene is in the bootstrap closure.");
            var manifest = JsonUtility.FromJson<ContentTransportManifest>(
                File.ReadAllText(Path.Combine(manifests, unit.Name + ".json")));
            var file = manifest.files.OrderByDescending(x => x.size).First(); // 同率なら記載順。
            input.unit = unit.Name;
            input.identity = unit.Identity;
            input.path = unit.Identity + "/content/" + file.path;
            input.size = file.size;
            if (file.size <= 0 || new FileInfo(Path.Combine(origin, input.path)).Length != file.size)
                throw new InvalidDataException("Fault target has no byte at offset zero or has the wrong size.");
        }

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnits() => Launch(nameof(LaunchPlayableUnits));

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnitsWrongDigest() => Launch(nameof(LaunchPlayableUnitsWrongDigest));

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnitsProtectedOverride() => Launch(nameof(LaunchPlayableUnitsProtectedOverride));

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnitsHuman() => Launch(nameof(LaunchPlayableUnitsHuman));

        [Test, Explicit, Timeout(TestTimeoutMs)]
        public void LaunchPlayableUnitsCorruptUnitHuman() => Launch(nameof(LaunchPlayableUnitsCorruptUnitHuman));

        private static IReadOnlyList<KeyValuePair<string, string>> EnvironmentFor(Preparation input)
        {
            var digest = input.digest;
            if (input.caseName == nameof(LaunchPlayableUnitsWrongDigest))
                digest = (digest[0] == '0' ? "1" : "0") + digest.Substring(1);
            var keys = new Dictionary<string, string>
            {
                ["content:unitCacheRoot"] = input.cache,
                ["content:unitDiskBudgetBytes"] = input.budget.ToString(CultureInfo.InvariantCulture),
                ["content:unitContentSet"] = Set,
                ["content:buildIdentity"] = input.revision,
                ["content:unitRevisionIndexSha256"] = digest,
            };
            if (input.caseName.EndsWith("Human", StringComparison.Ordinal) || IsReadinessCase(input.caseName))
                keys.Add("content:unitOriginHttp", Required("HTTP"));
            else
                keys.Add("content:unitOriginDirectory", Required("ORIGIN"));
            if (input.caseName == nameof(LaunchPlayableUnitsProtectedOverride))
                keys.Add("content:firstScene", "OverriddenFirstScene");
            return keys.Select(pair => new KeyValuePair<string, string>(
                PurposeLaunchSettings.EnvironmentName(pair.Key), pair.Value)).ToArray();
        }

        [Serializable]
        private sealed class Observation
        {
            public string caseName = "", startedUtc = "", clickUtc = "", observedUtc = "", closeSignalUtc = "", endedUtc = "";
            public int pid, contentEntries, firstSceneSeconds = 120, survivalSeconds = 60, failureExitSeconds = 120,
                clickSeconds = 900, observationSeconds = 600, closeSignalSeconds = 600, closeSeconds = 120;
        }

        private static void Launch(string name)
        {
            var root = RunRoot();
            var directory = Path.Combine(root, name);
            var input = JsonUtility.FromJson<Preparation>(File.ReadAllText(Path.Combine(directory, "preparation.json")));
            if (name != Required("CASE") || input.caseName != name || input.runId != Required("RUN_ID")
                || input.revision != Required("REVISION") || input.digest != Required("DIGEST") || input.cache != Required("CACHE"))
                throw new InvalidDataException("Preparation does not belong to this launch.");
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(Path.Combine(directory, "revision.json")), input.digest);
            var player = Path.Combine(root, "player");
            var content = Path.Combine(player, "content");
            var obs = new Observation { caseName = name, contentEntries = Directory.GetFileSystemEntries(content).Length };
            if (obs.contentEntries != 0) throw new InvalidDataException("The unit Player must have an empty content directory.");
            File.Copy(Path.Combine(player, KindCases.BakedConfigRelativePath), Path.Combine(directory, "baked.json"));
            var longest = Directory.EnumerateFileSystemEntries(player, "*", SearchOption.AllDirectories).Max(x => x.Length);
            if (longest > 259) throw new PathTooLongException(player);
            var (start, record) = KindCases.PrepareLaunch(KindCases.RunDirectory(), name, PlayerBuildKind.Playable, player,
                directory, EnvironmentFor(input), true, longest);
            CheckBootstrap(input, index, Snapshot(input.cache, directory, "before"));
            var clock = Stopwatch.StartNew();
            obs.startedUtc = record.startedUtc = Now();
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Player process did not start.");
            obs.pid = record.pid = process.Id;
            var run = new PlayerProcessRun(process, Path.Combine(directory, "player.log"), directory);
            var state = new KindCases.PlayerRun(run, record);
            try
            {
                File.WriteAllText(Path.Combine(directory, "started.json"), JsonUtility.ToJson(obs, true));
                if (IsReadinessCase(name)) DriveReadiness(input, index, obs, run, player);
                else Drive(input, obs, run, record, player);
            }
            finally
            {
                // 観測を打ち切った場合も、まだ書き込み得る cache を「終了後」として記録しない。
                if (!process.HasExited)
                {
                    record.killed = true;
                    try { process.Kill(); } catch (InvalidOperationException) { }
                    if (!process.WaitForExit(30000))
                    {
                        record.timeout = true;
                        record.timeoutPhase = "termination-unconfirmed";
                        File.WriteAllText(Path.Combine(directory, "unconfirmed.json"), JsonUtility.ToJson(record, true));
                        throw new TimeoutException("Player termination unconfirmed.");
                    }
                }
                obs.endedUtc = record.endedUtc = Now();
                record.seconds = clock.Elapsed.TotalSeconds;
                record.exitCode = process.ExitCode;
                state.ReadLog();
                state.CopyObservation();
                File.WriteAllText(Path.Combine(directory, "observation.json"), JsonUtility.ToJson(obs, true));
                KindCases.Finish(record, state, player, directory);
                Snapshot(input.cache, directory, "after");
                if (IsReadinessCase(name)) RecordStaging(input.cache, directory);
            }
        }

        private static void Drive(Preparation input, Observation obs, PlayerProcessRun run, KindCases.LaunchRecord record, string player)
        {
            if (input.caseName == nameof(LaunchPlayableUnitsWrongDigest) || input.caseName == nameof(LaunchPlayableUnitsProtectedOverride))
            {
                run.WaitForExit(TimeSpan.FromSeconds(obs.failureExitSeconds), "startup-failure");
                return;
            }
            if (!run.WaitForLine(KindCases.FirstSceneLine, TimeSpan.FromSeconds(obs.firstSceneSeconds), "first-scene")) return;
            if (input.caseName == nameof(LaunchPlayableUnits))
            {
                record.survivedObservation = run.Survives(TimeSpan.FromSeconds(obs.survivalSeconds));
                if (!record.survivedObservation) return;
            }
            else
            {
                // 操作担当が click の直前と、観測後に閉じる時にそれぞれ file を置く。監視の刻みで時刻を丸めない。
                var click = Path.Combine(run.CaseDirectory, "click");
                var close = Path.Combine(run.CaseDirectory, "close");
                if (!run.WaitUntil(() => File.Exists(click), TimeSpan.FromSeconds(obs.clickSeconds), "click")) return;
                var clicked = File.GetLastWriteTimeUtc(click);
                obs.clickUtc = PlayerProcessRun.Utc(clicked);
                var remaining = clicked.AddSeconds(obs.observationSeconds) - DateTime.UtcNow;
                var gameLog = Path.Combine(player, KindCases.LocalDirectoryName, "Log");
                bool Observed() => input.caseName == nameof(LaunchPlayableUnitsHuman)
                    ? PlayerProcessRun.ReadGameLog(gameLog, "", new[] { Ready }).Any(line => line.message.Contains(Ready))
                    : System.Text.RegularExpressions.Regex.IsMatch(run.LogText,
                        @"\[ContentUnits\] Unit request failed \(batch \d+: (?:[^,\r\n)]+,)*"
                        + System.Text.RegularExpressions.Regex.Escape(input.unit) + @"(?:,|\))");
                if (!run.WaitUntil(Observed, remaining, "ready-or-failure")) return;
                obs.observedUtc = Now();
                File.WriteAllText(Path.Combine(run.CaseDirectory, "observed.json"), JsonUtility.ToJson(obs, true));
                // 成功側で全 batch の終端を確認するのは操作担当。閉窓要求の送信と終了を別々に残す。
                if (!run.WaitUntil(() => File.Exists(close), TimeSpan.FromSeconds(obs.closeSignalSeconds), "close-signal")) return;
                obs.closeSignalUtc = PlayerProcessRun.Utc(File.GetLastWriteTimeUtc(close));
            }
            run.RequestClose();
            run.WaitForExit(TimeSpan.FromSeconds(obs.closeSeconds), "close");
        }
    }
}
