#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.SceneSystem;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;
using H = OneStarMaker.Tests.Editor.Build.Units.UnitDemandHarness;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    public sealed class PlayerUnitCacheStartupTests
    {
        private static readonly string[] Bootstrap = { "common", "boot" };
        private static readonly string[] Registered = { "common", "boot", "group", "u1" };
        private static readonly DateTime Clock = new(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);
        private const long Fallback = 1024 * 1024;

        private sealed class FirstScene : ISceneInstance
        {
            public string Identity => "Title";
            public ISceneInstance? Parent => null;
            public long Sequence { get; set; } = 1;
            public bool HasReachedReady { get; set; } = true;
            public bool IsClosing { get; set; }
            public bool IsAvailable => HasReachedReady && !IsClosing;
            public bool IsServicePublished { get; set; } = true;
            public UniTask<bool> WhenReady => UniTask.FromResult(HasReachedReady);
            public UniTask<SceneEnd> WhenEnded => throw new NotSupportedException();
            public bool TryGetService<T>(out T service) where T : class { service = null!; return false; }
            public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class => throw new NotSupportedException();
        }

        private static string Data(F f) => Path.Combine(f.Root, "SampleGame_Data");
        private static string Owner(F f) => PlayerUnitCacheStartup.Owner(Data(f));
        private static string Roots(F f) => Path.Combine(f.CacheRoot, "control", "roots.json");
        private static ContentUnitStartupSettings Settings(F f)
            => new(f.CacheRoot, F.Set, F.Revision, f.IndexSha, Fallback, f.Origin, null, "Full");

        private static ContentCacheRootInfo ReadLaunch(F f)
            => f.Store.Inspect().Roots.Single(root => root.Owner == Owner(f) && root.Kind == ContentRootKind.Launch && root.ContentSet == F.Set);

        private static async Task SeedSpeculative(F f)
        {
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(Path.Combine(f.Origin, F.Revision, "revision.json")), f.IndexSha);
            using var acquired = await ContentUnitAcquisition.AcquireLeasedAsync(index, new[] { "u2" }, 2, Fallback,
                Array.Empty<string>(), new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("o", f.Origin), ContentOriginTrust.AcceptDeclared) },
                f.Store, CancellationToken.None, ContentAcquisitionIntent.Speculative);
            Assert.That(acquired.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
        }

        private static void SeedPrior(F f)
        {
            var store = f.Store;
            store.UtcNow = () => Clock;
            Assert.That(store.MarkLaunched(Owner(f), new ContentRetentionRoot(F.Set, "prior", new string('a', 64)), Bootstrap),
                Is.EqualTo(ContentRootWriteStatus.Written));
        }

        [Test]
        public Task StablePlayer_RecordsRegisteredUnitsForTheSameOwner() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            await ContentUnitStartup.EnsureSnapshotUnitsAsync(h.Session, new[] { "SceneU1" }, "Full", CancellationToken.None);
            SeedPrior(h.Fixture);
            Assert.That(h.Fixture.Store.MarkLaunched(Owner(h.Fixture), new ContentRetentionRoot("other-set", "other-revision", new string('b', 64)), Bootstrap), Is.EqualTo(ContentRootWriteStatus.Written));
            var lines = new List<string>();
            await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), h.Session, Settings(h.Fixture),
                Data(h.Fixture), CancellationToken.None, lines.Add, _ => { });
            var root = ReadLaunch(h.Fixture);
            Assert.That(root.Revision, Is.EqualTo(F.Revision));
            Assert.That(root.Digest, Is.EqualTo(h.Fixture.IndexSha));
            Assert.That(root.LaunchedUnits, Is.EquivalentTo(Registered));
            var other = h.Fixture.Store.Inspect().Roots.Single(x => x.Owner == Owner(h.Fixture) && x.Kind == ContentRootKind.Launch && x.ContentSet == "other-set");
            Assert.That(other.Revision, Is.EqualTo("other-revision"));
            Assert.That(other.Digest, Is.EqualTo(new string('b', 64)));
            Assert.That(other.LaunchedUnits, Is.EquivalentTo(Bootstrap));
            Assert.That(lines, Has.Some.Contains("stage=MarkLaunched status=Written"));
        });

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public Task FailedClosingOrCanceledScene_KeepsPriorLaunch(bool closed, bool canceled) => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            SeedPrior(h.Fixture);
            var old = File.ReadAllBytes(Roots(h.Fixture));
            var lines = new List<string>();
            var availableReplacement = new FirstScene { Sequence = 2 };
            var returned = new FirstScene { HasReachedReady = closed || canceled, IsClosing = closed };
            Assert.That(availableReplacement.Identity, Is.EqualTo(returned.Identity));
            Assert.That(availableReplacement.IsAvailable, Is.True);
            await PlayerUnitCacheStartup.ContinueAsync(returned, h.Session, Settings(h.Fixture),
                Data(h.Fixture), new CancellationToken(canceled), lines.Add, _ => Assert.Fail("Unexpected prefetch"));
            Assert.That(File.ReadAllBytes(Roots(h.Fixture)), Is.EqualTo(old));
            Assert.That(lines, Is.Empty);
        });

        [Test]
        public Task UnreadableRoot_ReportsFailureWithoutReplacingTheRecord() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            SeedPrior(h.Fixture);
            var path = Roots(h.Fixture);
            const string foreign = "{\"version\":2,\"owners\":[]}";
            File.WriteAllText(path, foreign);
            var log = new List<string>();
            await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), h.Session, Settings(h.Fixture),
                Data(h.Fixture), CancellationToken.None, log.Add, _ => { });
            Assert.That(log, Has.Some.Contains("stage=MarkLaunched status=RecordUnreadable"));
            Assert.That(log, Has.Some.Contains("stage=Trim status=Skipped"));
            Assert.That(File.ReadAllText(path), Is.EqualTo(foreign));
        });

        [Test]
        public void PlayerOwner_NormalizesWindowsPathWithinItsNamespace()
        {
            if (Path.DirectorySeparatorChar != '\\') Assert.Ignore("Windows Player path semantics.");
            var original = PlayerUnitCacheStartup.Owner(@"C:\Dev\Playable\SampleGame_Data");
            Assert.That(original, Is.EqualTo("player-windows:c:/dev/playable/samplegame_data"));
            Assert.That(PlayerUnitCacheStartup.Owner("c:/DEV/playable/SAMPLEGAME_DATA/"), Is.EqualTo(original));
            Assert.That(PlayerUnitCacheStartup.Owner(@"C:\Dev\Other\SampleGame_Data"), Is.Not.EqualTo(original));
        }

        [Test]
        public Task StartupTrim_KeepsEffectiveBudgetAndReportsProtectedCapacity() => H.WithAsync(async h =>
        {
            await SeedSpeculative(h.Fixture);
            h.Start(Registered);
            var fixture = h.Fixture;
            var log = new List<string>();
            Assert.That(fixture.Store.SetBudget(1), Is.EqualTo(ContentRootWriteStatus.Written));
            await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), h.Session, Settings(fixture),
                Data(fixture), CancellationToken.None, log.Add, _ => { });
            Assert.That(log, Has.Some.Contains("stage=Trim status=LimitNotReached").And.Contains("limit=1"));
            Assert.That(log, Has.Some.Contains("holder=Root").And.Contains("/" + F.Identity("u1")));
            Assert.That(fixture.Store.Inspect().BudgetBytes, Is.EqualTo(1));
            Assert.That(Registered.All(unit => Directory.Exists(fixture.UnitRoot(unit))), Is.True);
            Assert.That(Directory.Exists(fixture.UnitRoot("u2")), Is.False);
        }, acquire: new[] { "u1" });

        [Test]
        public Task StartupTrim_KeepsUndeterminedStagingAndReportsIt() => H.WithAsync(async h =>
        {
            if (Path.DirectorySeparatorChar != '\\') Assert.Ignore("Windows staging lock ACL.");
            h.Start(Bootstrap);
            var fixture = h.Fixture;
            var staging = Path.Combine(fixture.CacheRoot, "staging");
            var id = Guid.NewGuid().ToString("N");
            var group = Directory.CreateDirectory(Path.Combine(staging, id)).FullName;
            var record = Path.Combine(staging, id + ContentStagingReservation.RecordSuffix);
            var lockPath = Path.Combine(staging, id + ContentStagingReservation.LockSuffix);
            ContentDeliveryFiles.WriteJson(record, new ContentReservationRecord
            {
                kind = ContentReservationKinds.Transfer, contentSet = F.Set, revision = F.Identity("u2"),
                digest = new string('a', 64), target = F.Target, bytes = 23,
            });
            var original = File.ReadAllBytes(record);
            File.WriteAllBytes(lockPath, Array.Empty<byte>());
            var account = Environment.UserDomainName + "\\" + Environment.UserName;
            void ChangeAcl(string arguments)
            {
                using var process = Process.Start(new ProcessStartInfo("icacls", "\"" + lockPath + "\" " + arguments)
                    { UseShellExecute = false, CreateNoWindow = true })!;
                Assert.That(process.WaitForExit(10000) && process.ExitCode == 0, Is.True);
            }
            ChangeAcl("/deny \"" + account + "\":(F)");
            try
            {
                Assert.That(ContentStagingReservation.Probe(lockPath), Is.EqualTo(ContentReservationLiveness.Undetermined));
                var log = new List<string>();
                await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), h.Session, Settings(fixture),
                    Data(fixture), CancellationToken.None, log.Add, _ => { });
                Assert.That(File.ReadAllBytes(record), Is.EqualTo(original));
                Assert.That(Directory.Exists(group), Is.True);
                Assert.That(log, Has.Some.Contains("detail=item-undetermined").And.Contains(id));
            }
            finally { ChangeAcl("/remove:d \"" + account + "\""); }
        });

        [Test]
        public Task NonUnitOrNonPlayable_DoesNotRunPlayerCacheMaintenance() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var log = new List<string>();
            Assert.That(AbstractApplicationInitializer.RouteFirstScene(false, PlayerContentKind.Playable),
                Is.EqualTo(AbstractApplicationInitializer.PlayerFirstSceneRoute.Editor));
            Assert.That(AbstractApplicationInitializer.RouteFirstScene(true, PlayerContentKind.Smoke),
                Is.EqualTo(AbstractApplicationInitializer.PlayerFirstSceneRoute.Smoke));
            await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), h.Session, null, Data(h.Fixture),
                CancellationToken.None, log.Add, _ => Assert.Fail("Unexpected prefetch"));
            await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), null, Settings(h.Fixture), Data(h.Fixture),
                CancellationToken.None, log.Add, _ => Assert.Fail("Unexpected prefetch"));
            Assert.That(File.Exists(Roots(h.Fixture)), Is.False);
            Assert.That(log, Is.Empty);
        });

        [TestCase(ContentRootWriteStatus.Busy)]
        [TestCase(ContentRootWriteStatus.RecordUnreadable)]
        public Task RootNotWritten_SkipsTrimAndContinuesPrefetch(ContentRootWriteStatus status) => H.WithAsync(async h =>
        {
            await SeedSpeculative(h.Fixture);
            h.Start(Bootstrap);
            SeedPrior(h.Fixture);
            var before = File.ReadAllBytes(Roots(h.Fixture));
            var calls = 0;
            var prefetches = 0;
            var log = new List<string>();
            Assert.That(h.Fixture.Store.SetBudget(1), Is.EqualTo(ContentRootWriteStatus.Written));
            ContentCacheOperationResult Trim(ContentCacheStore store, long budget, CancellationToken token)
            {
                Interlocked.Increment(ref calls);
                return store.Trim(budget, token);
            }
            await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), h.Session, Settings(h.Fixture), Data(h.Fixture),
                CancellationToken.None, log.Add, _ => prefetches++, (_, _, _, _) => status, Trim);
            Assert.That(calls, Is.Zero);
            Assert.That(prefetches, Is.EqualTo(1));
            Assert.That(log, Has.Some.Contains("status=" + status));
            Assert.That(File.ReadAllBytes(Roots(h.Fixture)), Is.EqualTo(before));
            Assert.That(Directory.Exists(h.Fixture.UnitRoot("u2")), Is.True);

            await PlayerUnitCacheStartup.ContinueAsync(new FirstScene(), h.Session, Settings(h.Fixture), Data(h.Fixture),
                CancellationToken.None, log.Add, _ => prefetches++, trim: Trim);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(prefetches, Is.EqualTo(2));
            Assert.That(Directory.Exists(h.Fixture.UnitRoot("u2")), Is.False);
        }, acquire: new[] { "u1" });

        [TestCase(false)]
        [TestCase(true)]
        public Task CacheMaintenanceException_LeavesPlayableStartupRunning(bool trimFailure) => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var fixture = h.Fixture;
            SeedPrior(fixture);
            var lines = new List<string>();
            var scene = new FirstScene();
            var prefetches = 0;
            var trims = 0;
            var startupThread = Thread.CurrentThread.ManagedThreadId;
            await PlayerUnitCacheStartup.ContinueAsync(scene, h.Session, Settings(fixture), Data(fixture), CancellationToken.None,
                lines.Add, session =>
                {
                    Assert.That(Thread.CurrentThread.ManagedThreadId, Is.EqualTo(startupThread));
                    Assert.That(session, Is.SameAs(h.Session));
                    prefetches++;
                },
                (store, owner, root, names) => trimFailure ? store.MarkLaunched(owner, root, names) : throw new IOException(Data(fixture)),
                (_, _, _) =>
                {
                    Interlocked.Increment(ref trims);
                    throw new IOException(Data(fixture));
                });
            Assert.That(scene.IsAvailable && scene.IsServicePublished && h.Session.IsAccepting, Is.True);
            Assert.That(prefetches, Is.EqualTo(1));
            Assert.That(trims, Is.EqualTo(trimFailure ? 1 : 0));
            Assert.That(ReadLaunch(fixture).Revision, Is.EqualTo(trimFailure ? F.Revision : "prior"));
            Assert.That(lines, Has.Some.Contains("stage=" + (trimFailure ? "Trim" : "MarkLaunched") + " status=Exception type=System.IO.IOException"));
            Assert.That(lines, Has.None.Contains(Data(fixture)));
        });

        [Test]
        public void StartupCacheReport_UsesOnlySafeStructuredValues()
        {
            const string privateText = "C:/private/input player-windows:c:/private/player_data";
            var holders = Enum.GetValues(typeof(ContentCacheHolderDetail)).Cast<ContentCacheHolderDetail>()
                .Where(detail => detail != ContentCacheHolderDetail.None)
                .Select(detail => new ContentCacheHolder(ContentCacheHolderKind.Unknown, privateText, null, privateText, detail)).ToArray();
            var deletions = new[]
            {
                new ContentDeleteResult(ContentDeleteStatus.Undetermined, privateText, privateText, ContentCacheArea.Staging, privateText, "../staging/private"),
                new ContentDeleteResult(ContentDeleteStatus.DeleteFailed, privateText, privateText, ContentCacheArea.Installed, privateText, "staging/not-installed"),
            };
            var result = new ContentCacheOperationResult(ContentCacheOperationStatus.LimitNotReached, privateText, deletions,
                Array.Empty<ContentVerifyResult>(), ContentCacheSweepWriteStatus.Failed, privateText, null, null,
                holders, ContentCacheObservationStatus.Busy);
            var lines = new List<string>();
            PlayerUnitCacheStartup.ReportTrim(result, lines.Add);
            Assert.That(lines, Has.None.Contains("private"));
            foreach (var detail in new[] { "not-probed", "usage-unknown", "roots-unreadable", "item-undetermined", "item-delete-failed" })
                Assert.That(lines, Has.Some.Contains("detail=" + detail).And.Contains("key=omitted bytes=unknown"));
            Assert.That(lines, Has.Some.Contains("area=Staging item=Undetermined key=omitted"));
            Assert.That(lines, Has.Some.Contains("observation=Busy record=Failed used=unknown limit=unknown holders=5 items=2"));
        }
    }
}
