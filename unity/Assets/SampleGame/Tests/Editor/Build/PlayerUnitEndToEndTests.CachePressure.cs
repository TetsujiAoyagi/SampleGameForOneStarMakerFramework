#nullable enable

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayerUnitEndToEndTests
    {
        private const string OtherOwner = "fixture-other-player";

        [Test, Explicit, Timeout(720000)]
        public async Task LaunchRoots()
        {
            var a = await PrepareCacheCase(nameof(LaunchRoots));
            var b = ReadCacheInput(a.caseName, a.cache, Required("ORIGIN_B"), Required("REVISION_B"), Required("DIGEST_B"), "-b");
            var bIndex = ReadIndex(b, "-b");
            var store = new ContentCacheStore(a.cache);
            Assert.That(store.MarkLaunched(OtherOwner, new ContentRetentionRoot(Set, a.revision, a.digest), a.bootstrap),
                Is.EqualTo(ContentRootWriteStatus.Written));
            RunCachePlayer(a, "launch-a", CloseAfterWritten);

            await AcquireForCase(b, Required("ORIGIN_B"), new[] { ContentRevisionIndex.CommonUnit }, "-b");
            var bBoot = bIndex.FindUnit(bIndex.BootstrapUnit)!;
            Assert.That(Directory.Exists(store.RevisionRoot(Set, bBoot.Identity)), Is.False,
                "The failure fixture must be missing B bootstrap.");
            var roots = Path.Combine(a.cache, "control", "roots.json");
            var before = File.ReadAllBytes(roots);
            RunCachePlayer(b, "missing-b", run =>
            {
                Assert.That(run.WaitForExit(TimeSpan.FromSeconds(90), "invalid-bootstrap-exit"), Is.True);
                Assert.That(run.Process.ExitCode, Is.Not.Zero);
                Assert.That(run.LogText, Does.Contain("InvalidConfiguration").And.Contain("bootstrap units of " + b.revision));
                Assert.That(run.LogText, Does.Not.Contain("kind=playable stable=True"));
                Assert.That(File.ReadAllBytes(roots), Is.EqualTo(before));
            }, Required("ORIGIN_B"));

            using (var helper = Process.GetProcessById(int.Parse(Required("SERVER_PID"), CultureInfo.InvariantCulture)))
            {
                var state = Path.GetDirectoryName(Required("PROGRAM"))!;
                File.WriteAllText(Path.Combine(state, "stop"), "");
                Assert.That(helper.WaitForExit(10000) && helper.ExitCode == 0, Is.True, "Origin did not stop normally.");
            }
            RunCachePlayer(a, "offline-a", CloseAfterWritten);
            await AcquireForCase(b, Required("ORIGIN_B"), new[] { bIndex.BootstrapUnit }, "-b");
            RunCachePlayer(b, "launch-b", CloseAfterWritten, Required("ORIGIN_B"));
        }

        private static void CloseAfterWritten(PlayerProcessRun run)
        {
            WaitForCacheTrim(run);
            Assert.That(run.LogText, Does.Contain("stage=MarkLaunched status=Written"));
            RequestReadinessClose(run);
            Assert.That(run.WaitForExit(TimeSpan.FromSeconds(30), "natural-exit"), Is.True);
            Assert.That(run.Process.ExitCode, Is.Zero);
        }

        [Test, Explicit, Timeout(600000)]
        public async Task Pressure()
        {
            var a = await PrepareCacheCase(nameof(Pressure));
            var b = ReadCacheInput(a.caseName, a.cache, Required("ORIGIN_B"), Required("REVISION_B"), Required("DIGEST_B"), "-b");
            var bIndex = ReadIndex(b, "-b");
            var leaseUnit = bIndex.FindUnit("InGameScene")!;
            var candidate = bIndex.FindUnit("Season_Spring")!;
            Assert.That(leaseUnit, Is.Not.Null);
            Assert.That(candidate, Is.Not.Null);
            Assert.That(b.bootstrap, Does.Not.Contain(candidate.Name));
            Assert.That(bIndex.WithAncestors(new[] { candidate.Name }), Does.Contain(leaseUnit.Name));
            var store = new ContentCacheStore(a.cache);
            await AcquireForCase(b, Required("ORIGIN_B"), new[] { bIndex.BootstrapUnit }, "-b");
            using (var acquired = await ContentUnitAcquisition.AcquireLeasedAsync(bIndex, new[] { leaseUnit.Name, candidate.Name },
                bIndex.RootSchemaVersion, CacheBudget, Array.Empty<string>(),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("fixture", Required("ORIGIN_B")), ContentOriginTrust.AcceptDeclared) },
                store, CancellationToken.None, ContentAcquisitionIntent.Speculative))
                Assert.That(acquired.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), acquired.Result.Reason);
            Assert.That(Directory.Exists(store.RevisionRoot(Set, candidate.Identity)), Is.True);
            Assert.That(Directory.Exists(store.RevisionRoot(Set, leaseUnit.Identity)), Is.True);
            Assert.That(store.MarkLaunched(OtherOwner, new ContentRetentionRoot(Set, b.revision, b.digest), b.bootstrap),
                Is.EqualTo(ContentRootWriteStatus.Written));
            SaveCacheState(a.cache, Required("CASE_DIR"), "pressure-prepared");

            var signals = Directory.CreateDirectory(Path.Combine(Required("CASE_DIR"), "lease")).FullName;
            using var helper = StartLease(store, leaseUnit, signals);
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(570));
            Task<ContentAcquisitionResult>? acquisition = null;
            try
            {
                var ready = Path.Combine(signals, "lease-ready.json");
                WaitForFileCondition(signals, () => File.Exists(ready) || helper.HasExited, TimeSpan.FromSeconds(15));
                Assert.That(File.Exists(ready) && !helper.HasExited, Is.True, "Read lease helper did not become ready.");
                Assert.That(JsonUtility.FromJson<LeaseReady>(File.ReadAllText(ready)).pid, Is.EqualTo(helper.Id));
                acquisition = StartHeldTransfer(bIndex, store, cancel.Token, out var heldIdentity, out var payload);
                var requests = Required("HOLD_REQUESTS");
                var started = DateTime.UtcNow;
                WaitForFileCondition(Path.GetDirectoryName(requests)!,
                    () => FindStall(requests, payload, 200, 1, started.AddSeconds(-1), false) != null || acquisition.IsCompleted,
                    TimeSpan.FromSeconds(35));
                var stall = FindStall(requests, payload, 200, 1, started.AddSeconds(-1), false);
                Assert.That(stall, Is.Not.Null, "Holding transfer did not send its first byte.");
                File.WriteAllText(Path.Combine(Required("CASE_DIR"), "holding-stall.json"), stall!.raw);
                var reservation = FindReservation(a, heldIdentity);
                Assert.That(reservation, Is.Not.Null);
                SetPressureBudget(a, b, leaseUnit, reservation!, store);

                RunCachePlayer(a, "pressure", run =>
                {
                    WaitForCacheTrim(run);
                    SaveReservation(run, "after-startup-trim", reservation!);
                    SaveCacheState(a.cache, run.CaseDirectory, "after-startup-trim");
                    SavePressureUsage(store, run, "after-startup-trim");
                    Assert.That(run.LogText, Does.Contain("stage=Trim status=LimitNotReached"));
                    Assert.That(Directory.Exists(store.RevisionRoot(Set, candidate.Identity)), Is.False);
                    Assert.That(Directory.Exists(store.RevisionRoot(Set, leaseUnit.Identity)), Is.True);
                    var click = ClickTitle(run, TimeSpan.FromSeconds(10));
                    WaitForAcceptedStart(run, click, TimeSpan.FromSeconds(10));
                    var request = new Regex(@"\[ContentUnits\] supply start batch=(\d+) kind=Request units=" + Regex.Escape(a.unit) + @"(?:\s|,)");
                    Assert.That(run.WaitUntil(() =>
                    {
                        var batch = request.Match(run.LogText);
                        return batch.Success && Regex.IsMatch(run.LogText,
                            @"\[ContentUnits\] Unit request failed \(batch " + batch.Groups[1].Value + @": [^\r\n]+BudgetUnsatisfied") &&
                            Regex.IsMatch(run.LogText, @"\[ContentUnits\] supply batch=" + batch.Groups[1].Value +
                                @" kind=Request [^\r\n]* state=Failed [^\r\n]* registerCalls=0(?:\s|$)");
                    }, TimeSpan.FromSeconds(50), "request-budget-refusal"), Is.True);
                    var log = Path.Combine(Required("PLAYER"), "OneStarMakerLocal", "Log");
                    Assert.That(WaitForGameLine(run, log, Blocked, click, 60, "title-retry-ready", out var blocked, out _), Is.True);
                    WriteReadinessRecord(run, "request-blocked", blocked!);
                    Assert.That(Directory.Exists(store.RevisionRoot(Set, a.identity)), Is.False);
                    Assert.That(!helper.HasExited && !acquisition.IsCompleted &&
                        FindReservation(a, heldIdentity)?.Id == reservation!.Id, Is.True, "Pressure fixture lost protection before refusal.");
                    SaveReservation(run, "after-request-refusal", reservation!);
                    SaveCacheState(a.cache, run.CaseDirectory, "after-request-refusal");
                    SavePressureUsage(store, run, "after-request-refusal");

                    ReleasePressure(helper, signals, cancel, acquisition);
                    Assert.That(FindReservation(a, heldIdentity), Is.Null);
                    SaveReservation(run, "after-release", reservation!);
                    var reclaim = store.Trim(a.budget);
                    File.WriteAllText(Path.Combine(run.CaseDirectory, "fixture-reclaim.txt"),
                        $"{Now()} {reclaim.Status} used={reclaim.UsedBytes} limit={reclaim.Limit}");
                    SaveCacheState(a.cache, run.CaseDirectory, "after-release");
                    SavePressureUsage(store, run, "after-release");
                    EnterAndClose(a, run);
                });
            }
            finally { ReleasePressure(helper, signals, cancel, acquisition); }
        }

        private static void SavePressureUsage(ContentCacheStore store, PlayerProcessRun run, string stage)
        {
            var snapshot = store.Inspect();
            File.WriteAllText(Path.Combine(run.CaseDirectory, stage + "-usage.txt"),
                $"{Now()} used={snapshot.UsedBytes} reserved={snapshot.ReservedBytes} budget={snapshot.BudgetBytes}");
        }

        private static Task<ContentAcquisitionResult> StartHeldTransfer(ContentRevisionIndex index,
            ContentCacheStore store, CancellationToken token, out string identity, out string payload)
        {
            var manifest = JsonUtility.FromJson<ContentTransportManifest>(
                File.ReadAllText(Path.Combine(Required("CASE_DIR"), "manifests-b", index.BootstrapUnit + ".json")));
            identity = "pressure-holding-" + Guid.NewGuid().ToString("N");
            manifest.revision = identity;
            manifest.sourceFiles = Array.Empty<ContentSourceFile>();
            var root = Path.Combine(Required("HOLD_ROOT"), identity);
            var content = Directory.CreateDirectory(Path.Combine(root, "content"));
            var bytes = new byte[64 * 1024 * 1024];
            var file = Path.Combine(content.FullName, "payload.bin");
            File.WriteAllBytes(file, bytes);
            manifest.files = new[] { new ContentTransportFile { path = "payload.bin", size = bytes.LongLength, sha256 = Hash(file) } };
            var manifestPath = Path.Combine(root, "transport.json");
            File.WriteAllText(manifestPath, JsonUtility.ToJson(manifest), new UTF8Encoding(false));
            payload = identity + "/content/payload.bin";
            var program = Required("HOLD_PROGRAM");
            var json = JsonUtility.ToJson(new ServerProgram { rules = new[] { new ServerRule { path = payload, stallAfterBytes = 1 } } });
            File.WriteAllText(program + ".arm", json);
            File.Replace(program + ".arm", program, null);
            File.WriteAllText(Path.Combine(Required("CASE_DIR"), "holding-program.json"), json);
            var origin = ContentOrigins.Http("holding", new Uri(Required("HOLD_HTTP")),
                TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(720), null);
            var request = new ContentAcquisitionRequest(Set, Target, index.RootSchemaVersion, CacheBudget, new ContentPin(identity, Hash(manifestPath)));
            return Task.Run(() => ContentAcquisition.AcquireAsync(request,
                new[] { new ContentAcquisitionOrigin(origin, ContentOriginTrust.AcceptDeclared) }, store, token));
        }

        private static void SetPressureBudget(Preparation a, Preparation b, ContentRevisionIndexUnit leaseUnit, Reservation held, ContentCacheStore store)
        {
            var indexA = ReadIndex(a);
            var indexB = ReadIndex(b, "-b");
            long Physical(string path) => Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length);
            long BootstrapBytes(Preparation input, ContentRevisionIndex index)
                => input.bootstrap.Sum(name => Physical(store.RevisionRoot(Set, index.FindUnit(name)!.Identity)));
            var indexBytes = Physical(Path.Combine(a.cache, "indexes"));
            var leaseBytes = Physical(store.RevisionRoot(Set, leaseUnit.Identity));
            var protectedBytes = checked(BootstrapBytes(a, indexA) + BootstrapBytes(b, indexB) + leaseBytes + indexBytes);
            var requestBytes = indexA.Units.Where(unit => !a.bootstrap.Contains(unit.Name)).Sum(unit =>
            {
                var manifest = Path.Combine(Required("CASE_DIR"), "manifests", unit.Name + ".json");
                // The installed manifest and the index's cached copy are independently accounted.
                return checked(unit.ContentBytes + 2 * new FileInfo(manifest).Length + 4096);
            });
            var limit = checked(protectedBytes + requestBytes);
            Assert.That(held.Bytes, Is.GreaterThan(limit), "The reservation alone must exceed the limit even after every candidate is reclaimed.");
            Assert.That(store.SetBudget(limit), Is.EqualTo(ContentRootWriteStatus.Written));
            File.WriteAllText(Path.Combine(Required("CASE_DIR"), "pressure-budget.txt"),
                $"{Now()} protected={protectedBytes} leaseBytes={leaseBytes} indexBytes={indexBytes} allRemainingUnitsEstimate={requestBytes} " +
                $"reserved={held.Bytes} limit={limit} fallback={a.budget} installed={Physical(Path.Combine(a.cache, "installed"))}");
        }

        [Serializable]
        private sealed class LeaseReady { public int pid; }

        private static Process StartLease(ContentCacheStore store, ContentRevisionIndexUnit unit, string signals)
        {
            var content = Path.Combine(store.RevisionRoot(Set, unit.Identity), "content");
            using (RevisionProcessLease.AcquireRead(unit.Identity, Target, content)) { }
            // Mirror the existing S5-c2 probe. The helper opens only the real revision lease files.
            var keyMethod = typeof(RevisionProcessLease).GetMethod("IdentityKey", BindingFlags.Static | BindingFlags.NonPublic)!;
            var identity = (string)keyMethod.Invoke(null, new object[] { unit.Identity, Target });
            var location = ContentDeliveryFiles.Sha256(Encoding.UTF8.GetBytes(Path.GetFullPath(content).ToUpperInvariant()));
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OneStarMaker", "RevisionLocks", "v1");
            var start = new ProcessStartInfo("pwsh")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                Arguments = $"-NoProfile -File \"{Required("LEASE_SCRIPT")}\" -IdentityLock \"{Path.Combine(folder, identity + ".lock")}\" " +
                    $"-PathLock \"{Path.Combine(folder, location + ".lock")}\" -Signals \"{signals}\" -Revision {unit.Identity} -HoldSeconds 720",
            };
            return Process.Start(start) ?? throw new InvalidOperationException("Read lease helper did not start.");
        }

        private static void ReleasePressure(Process helper, string signals, CancellationTokenSource cancel, Task<ContentAcquisitionResult>? acquisition)
        {
            cancel.Cancel();
            var release = Path.Combine(signals, "lease-release");
            if (!File.Exists(release)) File.WriteAllText(release, "");
            if (!helper.WaitForExit(10000))
            {
                File.WriteAllText(Path.Combine(signals, "helper-cleanup-kill.txt"), $"{Now()} pid={helper.Id}");
                helper.Kill();
                helper.WaitForExit(5000);
                Assert.Fail("Read lease helper did not exit after release.");
            }
            Assert.That(helper.ExitCode, Is.Zero);
            if (acquisition == null) return;
            Assert.That(acquisition.Wait(TimeSpan.FromSeconds(10)), Is.True, "Holding acquisition did not finish after cancel.");
            File.WriteAllText(Path.Combine(signals, "acquisition-terminal.txt"), $"{Now()} {acquisition.Result.State}");
            Assert.That(acquisition.Result.State, Is.EqualTo(ContentAcquisitionState.Canceled));
        }

        private static void WaitForFileCondition(string path, Func<bool> condition, TimeSpan limit)
        {
            using var watcher = new FileSystemWatcher(path);
            var elapsed = Stopwatch.StartNew();
            while (!condition() && elapsed.Elapsed < limit)
                watcher.WaitForChanged(WatcherChangeTypes.Created | WatcherChangeTypes.Changed | WatcherChangeTypes.Renamed, 250);
        }
    }
}
