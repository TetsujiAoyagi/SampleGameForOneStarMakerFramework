#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Play;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
using KindCases = OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayerUnitEndToEndTests
    {
        private const string CacheTrimEnd = "stage=Trim status=";
        private const string StartRequested = "Start requested.";
        private const string StartIgnored = "Start ignored";
        private const string SupplyWait = "[ContentUnits] supply wait units=";
        private const int BodyIdleSeconds = 30;
        private const long CacheBudget = 32L * 1024 * 1024 * 1024;

        [Test, Explicit, Timeout(270000)]
        public async Task BExitSmoke()
        {
            var input = await PrepareCacheCase(nameof(BExitSmoke));
            ArmStall(input);
            RunCachePlayer(input, "interrupted", run => InterruptAcquisition(input, run, kill: true));
        }

        [Test, Explicit, Timeout(720000)]
        public Task RecoverClose() => RecoverCache(nameof(RecoverClose), kill: false);

        [Test, Explicit, Timeout(720000)]
        public Task RecoverKill() => RecoverCache(nameof(RecoverKill), kill: true);

        private static async Task RecoverCache(string name, bool kill)
        {
            var input = await PrepareCacheCase(name);
            ArmStall(input);
            Reservation? interrupted = null;
            RunCachePlayer(input, "interrupted", run => interrupted = InterruptAcquisition(input, run, kill));
            Assert.That(interrupted, Is.Not.Null);

            // Hold the next response until the startup Trim has finished and the old staging has been inventoried.
            RunCachePlayer(input, "reacquire", run =>
            {
                WaitForCacheTrim(run);
                SaveReservation(run, "after-trim", interrupted!);
                ReplaceProgram(run, "normal", "{\"rules\":[]}");
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Required("PROGRAM"))!, "release"), "");
                EnterAndClose(input, run);
            });

            MarkServerInterval(input, "warm-before");
            RunCachePlayer(input, "warm", run =>
            {
                WaitForCacheTrim(run);
                EnterAndClose(input, run);
            });
            MarkServerInterval(input, "warm-after");
        }

        private static void MarkServerInterval(Preparation input, string name)
        {
            using var client = new WebClient();
            var body = client.DownloadString(Required("HTTP") + ".scenario/" + input.runId + "/ready");
            File.WriteAllText(Path.Combine(Required("CASE_DIR"), name + ".json"), body);
        }

        private static async Task<Preparation> PrepareCacheCase(string name)
        {
            Assert.That(Required("CASE"), Is.EqualTo(name));
            Assert.That(Application.platform, Is.EqualTo(RuntimePlatform.WindowsEditor));
            var cache = Required("CACHE");
            Assert.That(Directory.EnumerateFileSystemEntries(cache), Is.Empty);
            var input = ReadCacheInput(name, cache, Required("ORIGIN"), Required("REVISION"), Required("DIGEST"), "");
            await AcquireForCase(input, Required("ORIGIN"), new[] { ReadIndex(input).BootstrapUnit });
            CheckBootstrap(input, ReadIndex(input), Snapshot(cache, Required("CASE_DIR"), "prepared"));
            return input;
        }

        private static Preparation ReadCacheInput(string name, string cache, string origin, string revision, string digest, string suffix)
        {
            var input = new Preparation
            {
                runId = Required("RUN_ID"), caseName = name, cache = cache,
                revision = revision, digest = digest, budget = CacheBudget,
            };
            var directory = Required("CASE_DIR");
            File.Copy(Path.Combine(origin, revision, "revision.json"), Path.Combine(directory, "revision" + suffix + ".json"));
            var index = ReadIndex(input, suffix);
            input.bootstrap = index.WithAncestors(new[] { index.BootstrapUnit }).ToArray();
            var manifests = Directory.CreateDirectory(Path.Combine(directory, "manifests" + suffix));
            foreach (var unit in index.Units)
            {
                var copy = Path.Combine(manifests.FullName, unit.Name + ".json");
                File.Copy(Path.Combine(origin, unit.Identity, "transport.json"), copy);
                Assert.That(Hash(copy), Is.EqualTo(unit.ManifestSha256));
            }
            SelectFault(input, index, manifests.FullName, origin);
            Assert.That(input.size, Is.GreaterThan(1));
            File.WriteAllText(Path.Combine(directory, "preparation" + suffix + ".json"), JsonUtility.ToJson(input, true));
            return input;
        }

        private static ContentRevisionIndex ReadIndex(Preparation input, string suffix = "")
        {
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(Path.Combine(Required("CASE_DIR"), "revision" + suffix + ".json")), input.digest);
            Assert.That(index.IsValid && index.ContentSet == Set && index.Target == Target && index.Revision == input.revision,
                Is.True, index.Detail);
            return index;
        }

        private static async Task AcquireForCase(Preparation input, string origin, IEnumerable<string> units, string suffix = "")
        {
            var index = ReadIndex(input, suffix);
            var request = new ContentUnitAcquisitionRequest(Set, Target, index.RootSchemaVersion,
                input.revision, input.digest, units.ToArray(), input.budget);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            var result = await ContentUnitAcquisition.AcquireAsync(request, new LocalContentArtifactSource(origin),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("fixture", origin), ContentOriginTrust.AcceptDeclared) },
                new ContentCacheStore(input.cache), timeout.Token);
            Assert.That(result.IsSuccess, Is.True, result.State + ": " + result.Reason);
        }

        private static void ArmStall(Preparation input)
        {
            var origin = Required("ORIGIN");
            var parent = Path.GetDirectoryName(Path.Combine(origin, input.path))!;
            var target = Path.GetFileName(input.path);
            Assert.That(Directory.EnumerateFiles(parent).Count(f => Path.GetFileName(f).StartsWith(target, StringComparison.Ordinal)), Is.EqualTo(1));
            var json = JsonUtility.ToJson(new ServerProgram { rules = new[] { new ServerRule { path = input.path, stallAfterBytes = 1 } } });
            var program = Required("PROGRAM");
            File.WriteAllText(program + ".arm", json);
            File.Replace(program + ".arm", program, null);
            File.WriteAllText(Path.Combine(Required("CASE_DIR"), "program-stall.json"), json);
        }

        private static void RunCachePlayer(Preparation input, string phase, Action<PlayerProcessRun> drive, string? origin = null)
        {
            var player = Required("PLAYER");
            Assert.That(Directory.EnumerateFileSystemEntries(Path.Combine(player, "content")), Is.Empty);
            var longest = Directory.EnumerateFileSystemEntries(player, "*", SearchOption.AllDirectories).Max(x => x.Length);
            Assert.That(longest, Is.LessThanOrEqualTo(259));
            var directory = Path.Combine(Required("CASE_DIR"), phase);
            var environment = EnvironmentFor(input)
                .Where(pair => pair.Key != PurposeLaunchSettings.EnvironmentName("content:unitOriginDirectory"))
                .Concat(new[]
                {
                    new KeyValuePair<string, string>(PurposeLaunchSettings.EnvironmentName(
                        origin == null ? "content:unitOriginHttp" : "content:unitOriginDirectory"), origin ?? Required("HTTP"))
                }).ToArray();
            var (start, record) = KindCases.PrepareLaunch(KindCases.RunDirectory(), phase, PlayerBuildKind.Playable, player,
                directory, environment, true, longest);
            File.Copy(Path.Combine(player, KindCases.BakedConfigRelativePath), Path.Combine(directory, "baked.json"));
            SaveCacheState(input.cache, directory, "before");
            record.startedUtc = Now();
            var clock = Stopwatch.StartNew();
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Player process did not start.");
            record.pid = process.Id;
            var run = new PlayerProcessRun(process, Path.Combine(directory, "player.log"), directory);
            var state = new KindCases.PlayerRun(run, record);
            var outcome = "aborted";
            try
            {
                File.WriteAllText(Path.Combine(directory, "started.json"), JsonUtility.ToJson(record, true));
                drive(run);
                outcome = "observed";
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(directory, "failure.txt"), Now() + "\n" + ex);
                throw;
            }
            finally
            {
                if (!process.HasExited)
                {
                    record.killed = true;
                    File.WriteAllText(Path.Combine(directory, "cleanup-kill.txt"), $"{Now()} pid={process.Id}");
                    process.Kill();
                }
                if (!process.WaitForExit(5000))
                    throw new TimeoutException("Player termination unconfirmed.");
                File.WriteAllText(Path.Combine(directory, "terminal.txt"), $"{Now()} pid={record.pid} state={outcome}");
                record.endedUtc = Now();
                record.seconds = clock.Elapsed.TotalSeconds;
                record.exitCode = process.ExitCode;
                state.ReadLog();
                state.CopyObservation();
                KindCases.Finish(record, state, player, directory);
                SaveCacheState(input.cache, directory, "after");
            }
        }

        private static void SaveCacheState(string cache, string directory, string name)
        {
            if (Directory.Exists(Path.Combine(cache, "installed"))) Snapshot(cache, directory, name);
            var roots = Path.Combine(cache, "control", "roots.json");
            if (File.Exists(roots)) File.Copy(roots, Path.Combine(directory, name + "-roots.json"));
            var sweep = Path.Combine(cache, "control", "last-sweep.json");
            if (File.Exists(sweep)) File.Copy(sweep, Path.Combine(directory, name + "-sweep.json"));
        }

        private static void WaitForCacheTrim(PlayerProcessRun run)
        {
            Assert.That(run.WaitForLine("kind=playable stable=True", TimeSpan.FromSeconds(90), "title-ready"), Is.True);
            Assert.That(run.WaitForLine(CacheTrimEnd, TimeSpan.FromSeconds(30), "startup-trim"), Is.True);
        }

        private static Reservation InterruptAcquisition(Preparation input, PlayerProcessRun run, bool kill)
        {
            WaitForCacheTrim(run);
            var process = run.Process;
            var started = process.StartTime.ToUniversalTime();
            var requests = Required("REQUESTS");
            ServerEvent? stall = null;
            var stalled = run.WaitUntil(() => (stall = FindStall(requests, input.path, 200, 1, started, false)) != null,
                TimeSpan.FromSeconds(90), "one-byte-stall");
            Assert.That(stalled, Is.True, "No body stall for the target payload.");
            var stallAt = ParseUtc(stall!.utc);
            File.WriteAllText(Path.Combine(run.CaseDirectory, "stall-start.json"), stall.raw);
            var reservation = FindReservation(input, input.identity);
            Assert.That(reservation, Is.Not.Null, "No live reservation for the stalled unit.");
            Assert.That(reservation!.Intent, Is.EqualTo(nameof(ContentAcquisitionIntent.Speculative)));
            SaveReservation(run, "stall-observed", reservation!);

            ClickAndWaitForPrefetch(input, run, stallAt);
            Assert.That(FindReservation(input, input.identity)?.Id, Is.EqualTo(reservation!.Id), "Reservation changed before interruption.");
            SaveReservation(run, "before-interruption", reservation);
            Assert.That(!process.HasExited && Remaining(stallAt, BodyIdleSeconds) > TimeSpan.Zero, Is.True,
                "Player exited or body idle deadline elapsed before intentional interruption.");
            var operation = kill ? "intentional-kill" : "window-close";
            File.WriteAllText(Path.Combine(run.CaseDirectory, operation + ".txt"),
                $"{Now()} pid={process.Id} started={PlayerProcessRun.Utc(started)} stall={stall.utc} reservation={reservation.Id}");
            if (kill) process.Kill();
            else
            {
                run.RequestClose();
                Assert.That(run.CloseMessageSent, Is.True, "WM_CLOSE was not sent.");
                File.AppendAllText(Path.Combine(run.CaseDirectory, operation + ".txt"), "\nWM_CLOSE sent " + run.CloseRequestedUtc);
            }
            var remaining = Remaining(stallAt, BodyIdleSeconds);
            var waits = kill ? Math.Max(0, (int)remaining.TotalMilliseconds) : 30000;
            Assert.That(process.WaitForExit(waits), Is.True, "Player termination unconfirmed.");
            File.WriteAllText(Path.Combine(run.CaseDirectory, "exit-signal.txt"), $"{Now()} pid={process.Id} exitCode={process.ExitCode}");
            var withinDeadline = Remaining(stallAt, BodyIdleSeconds) > TimeSpan.Zero;
            SaveReservation(run, "immediately-after-exit", reservation);
            if (kill)
            {
                Assert.That(withinDeadline, Is.True, "Exit signal missed the body idle deadline.");
                Assert.That(File.Exists(reservation.RecordPath) && Hash(reservation.RecordPath) == reservation.RecordHash &&
                    Directory.Exists(reservation.StagingPath), Is.True, "The interrupted reservation record or staging did not survive.");
                Assert.That(Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(reservation.LockPath)!)
                    .Contains(reservation.LockPath, StringComparer.OrdinalIgnoreCase), Is.False, "The reservation lock survived.");
            }
            else Assert.That(process.ExitCode, Is.Zero);
            Assert.That(Directory.Exists(Path.Combine(input.cache, "installed", Set, input.identity)), Is.False);
            return reservation;
        }

        private static void ClickAndWaitForPrefetch(Preparation input, PlayerProcessRun run, DateTime stallAt)
        {
            var mark = CompletePlayerLog(run.LogText);
            // Prefetch has no start line. The worker runs one speculative batch at a time and
            // tries each unit at most once. The stalled live reservation identifies that batch.
            var ended = new Regex(@"\[ContentUnits\] supply batch=\d+ kind=Prefetch units=" + Regex.Escape(input.unit) + @"\s");
            Assert.That(ended.IsMatch(mark), Is.False, "The stalled unit's prefetch already ended before the click.");
            var click = ClickTitle(run, Remaining(stallAt, BodyIdleSeconds));
            WaitForAcceptedStart(run, click, Remaining(stallAt, BodyIdleSeconds));
            var waitPattern = new Regex(Regex.Escape(SupplyWait) + @"\S+ behindPrefetch=" + Regex.Escape(input.unit) + @"(?:\s|$)");
            Match? wait = null;
            Assert.That(run.WaitUntil(() =>
            {
                if (run.LogText.Length < mark.Length) return false;
                var current = CompletePlayerLog(run.LogText).Substring(mark.Length);
                wait = waitPattern.Match(current);
                return wait.Success && !ended.IsMatch(current.Substring(0, wait.Index));
            },
                Remaining(stallAt, BodyIdleSeconds), "request-behind-prefetch"), Is.True, "Start did not join the stalled prefetch.");
            File.WriteAllText(Path.Combine(run.CaseDirectory, "prefetch-match.txt"), $"{Now()} unit={input.unit}\n{wait!.Value.TrimEnd()}");
        }

        private static void WaitForAcceptedStart(PlayerProcessRun run, DateTime click, TimeSpan limit)
        {
            var player = Required("PLAYER");
            var directory = Path.Combine(player, KindCases.LocalDirectoryName, "Log");
            PlayerGameLogLine? entry = null;
            var observed = run.WaitUntil(() =>
            {
                entry = PlayerProcessRun.ReadGameLog(directory, "", new[] { StartRequested, StartIgnored }).FirstOrDefault(line =>
                    DateTime.TryParse(line.timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var utc) && utc >= click);
                return entry != null;
            }, limit, "start-log");
            Assert.That(observed, Is.True, "No new Title Start log after the click.");
            WriteReadinessRecord(run, "title-start", LocateGameLine(directory, entry!));
            Assert.That(entry!.message, Does.Contain(StartRequested), "Title delivered Start ignored.");
        }

        private static void EnterAndClose(Preparation input, PlayerProcessRun run)
        {
            var click = ClickTitle(run, TimeSpan.FromSeconds(10));
            WaitForAcceptedStart(run, click, TimeSpan.FromSeconds(10));
            var log = Path.Combine(Required("PLAYER"), KindCases.LocalDirectoryName, "Log");
            Assert.That(WaitForGameLine(run, log, Ready, click, 120, "entry-ready", out var entry, out _), Is.True);
            WriteReadinessRecord(run, "entry-ready", entry!);
            Assert.That(Directory.Exists(Path.Combine(input.cache, "installed", Set, input.identity)), Is.True);
            RequestReadinessClose(run);
            Assert.That(run.WaitForExit(TimeSpan.FromSeconds(30), "natural-exit"), Is.True);
            Assert.That(run.Process.ExitCode, Is.Zero);
        }
    }
}
