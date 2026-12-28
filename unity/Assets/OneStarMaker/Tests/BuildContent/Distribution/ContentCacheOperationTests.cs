#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using F = OneStarMaker.Tests.BuildContent.Distribution.ContentCacheFixture;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    public sealed class ContentCacheOperationTests
    {
        private F _fixture = null!;
        private string Control(string file) => Path.Combine(_fixture.CacheRoot, "control", file);

        [SetUp] public void SetUp() => _fixture = new F();
        [TearDown] public void TearDown() => _fixture.Dispose();

        [Test]
        public async Task ObserveDuringTransferAndReturnBusyWithoutWaiting()
        {
            var digest = _fixture.Publish("rx", new string('x', 80));
            using var source = new ContentCacheConcurrencyTests.GateSource(new LocalContentArtifactSource(Path.Combine(_fixture.OriginRoot, "rx")));
            var hold = source.Hold("content/payload.bin");
            var installer = new ContentInstaller(_fixture.Store());
            var pending = installer.InstallAsync(new ContentInstallRequest(digest, F.Set, "rx", F.Target, 2, 65536),
                source, CancellationToken.None);
            try
            {
                Assert.That(await Task.WhenAny(pending, hold.Reached), Is.SameAs(hold.Reached), "The transfer never reached the payload.");
                var waiter = new CountingWaiter();
                var store = _fixture.Store();
                store.Waiting = waiter;
                var available = store.Observe();
                Assert.That(available.Status, Is.EqualTo(ContentCacheObservationStatus.Available));
                Assert.That(available.Snapshot!.Reservations.Single().IsLive, Is.True);
                Assert.That(available.Snapshot.UsedBytes, Is.GreaterThan(0));
                using (HoldTransaction())
                    Assert.That(store.Observe().Status, Is.EqualTo(ContentCacheObservationStatus.Busy));
                Assert.That(waiter.Begins, Is.Zero);
            }
            finally
            {
                hold.Release();
                await pending;
            }
        }

        [Test]
        public void ObserveMissingRootDoesNotCreateIt()
        {
            var root = Path.Combine(_fixture.Root, "absent", "cache");
            var observation = new ContentCacheStore(root).Observe();
            Assert.That(observation.Status, Is.EqualTo(ContentCacheObservationStatus.Available), observation.Reason);
            Assert.That(observation.RootExists, Is.False);
            Assert.That(Directory.Exists(root), Is.False);
            Assert.That(File.Exists(Path.Combine(root, "control", "transaction.lock")), Is.False);
        }

        [Test]
        public async Task ReclaimRechecksNewRootLeaseAndReplacement()
        {
            foreach (var name in new[] { "ra", "rb", "rc", "rd" }) await _fixture.InstallAsync(name);
            var store = _fixture.Store();
            IDisposable? read = null;
            store.OperationItemsCaptured = () =>
            {
                Declare(_fixture.Store(), "other", "ra");
                read = Lease("rb");
                ReplaceEntry("rc");
            };
            try
            {
                var result = store.EvictDetailed(0);
                Assert.That(result.Status, Is.EqualTo(ContentCacheOperationStatus.LimitNotReached));
                Assert.That(result.Deletions.Where(x => x.Area == ContentCacheArea.Installed).Select(x => (x.Key, x.Status)),
                    Is.EquivalentTo(new[]
                    {
                        ("ra", ContentDeleteStatus.Protected), ("rb", ContentDeleteStatus.DeferredBusy),
                        ("rc", ContentDeleteStatus.Undetermined), ("rd", ContentDeleteStatus.Deleted),
                    }));
                Assert.That(_fixture.InstalledNames(), Is.EquivalentTo(new[] { "ra", "rb", "rc" }));
            }
            finally { read?.Dispose(); }
        }

        [Test]
        public async Task TrimAndEvictReturnProtectedItemsAndPartialResults()
        {
            await _fixture.InstallAsync("ra");
            await _fixture.InstallAsync("rb");
            var store = _fixture.Store();
            Declare(store, "checkout", "ra");
            store.SetBudget(1);
            var trim = store.Trim(1000000);
            Assert.That(trim.Limit, Is.EqualTo(1L));
            Assert.That(trim.Status, Is.EqualTo(ContentCacheOperationStatus.LimitNotReached));
            Assert.That(trim.Deletions.Select(x => x.Status), Does.Contain(ContentDeleteStatus.Protected));
            Assert.That(trim.Deletions.Select(x => x.Status), Does.Contain(ContentDeleteStatus.Deleted));
            Assert.That(trim.Holders.Select(x => x.Kind), Does.Contain(ContentCacheHolderKind.Root));
            var evict = store.EvictDetailed(0);
            Assert.That(evict.Limit, Is.Zero);
            Assert.That(evict.Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.Protected));
            Assert.That(store.ReadBudget(), Is.EqualTo(1L));
        }

        [Test]
        public async Task TrimDistinguishesMissingBudgetFromUnreadableBudget()
        {
            await _fixture.InstallAsync("ra");
            F.Write(Control("budget.json"), "broken");
            var store = _fixture.Store();
            Assert.That(store.Observe().Budget, Is.EqualTo(ContentCacheRecordState.Corrupt));
            var corrupt = store.Trim(1);
            Assert.That(corrupt.Limit, Is.Null);
            Assert.That(File.Exists(Control("budget.json")), Is.False, "Only the corrupt record should have been swept.");
            Assert.That(Directory.Exists(_fixture.Entry("ra")), Is.True);
            Assert.That(store.Trim(1).Deletions.Any(x => x.Key == "ra" && x.Status == ContentDeleteStatus.Deleted), Is.True);
        }

        [Test]
        public async Task ReclaimKeepsIndexCopiesAddedAfterEnumeration()
        {
            await _fixture.InstallAsync("ru.u.u1");
            var directory = Path.Combine(_fixture.CacheRoot, "indexes", F.Set);
            var index = Path.Combine(directory, "ru.json");
            var first = Path.Combine(directory, "ru.units", "u1.json");
            var added = Path.Combine(directory, "ru.units", "u2.json");
            F.Write(first, "before");
            var store = _fixture.Store();
            store.OperationItemsCaptured = () =>
            {
                F.Write(index, "late index");
                F.Write(added, "late unit");
            };
            var result = store.EvictDetailed(0);
            Assert.That(result.Deletions.Any(x => x.Key == "ru.u.u1" && x.Status == ContentDeleteStatus.Deleted), Is.True);
            Assert.That(File.ReadAllText(index), Is.EqualTo("late index"));
            Assert.That(File.ReadAllText(added), Is.EqualTo("late unit"));
        }

        [Test]
        public async Task ClearAndVerifyRespectLeasesAndPreservePartialResults()
        {
            await _fixture.InstallAsync("ra");
            await _fixture.InstallAsync("rb");
            await _fixture.InstallAsync("rc");
            F.FlipByte(_fixture.Payload("ra"));
            F.FlipByte(_fixture.Payload("rb"));
            var store = _fixture.Store();
            using var held = Lease("rb");
            var verified = store.VerifyDetailed();
            Assert.That(verified.Verification.Select(row => (row.Revision, row.Status)), Is.EquivalentTo(new[]
            {
                ("ra", ContentVerifyStatus.Quarantined), ("rb", ContentVerifyStatus.DeferredBusy), ("rc", ContentVerifyStatus.Valid),
            }));
            Declare(store, "keep", "rc");
            var cleared = store.ClearDetailed();
            Assert.That(cleared.Deletions.Select(row => (row.Key, row.Status)), Is.EquivalentTo(new[]
            {
                ("rb", ContentDeleteStatus.DeferredBusy), ("rc", ContentDeleteStatus.Deleted),
            }));
            Assert.That(_fixture.InstalledNames(), Is.EqualTo(new[] { "rb" }));
        }

        [Test]
        public async Task ClearKeepsReplacementWithIdenticalReceipt()
        {
            await CheckReplacement(withoutReceipt: false);
            _fixture.Dispose();
            _fixture = new F();
            await CheckReplacement(withoutReceipt: true);
        }

        private async Task CheckReplacement(bool withoutReceipt)
        {
            await _fixture.InstallAsync("ra");
            if (withoutReceipt) File.Delete(Path.Combine(_fixture.Entry("ra"), "receipt.json"));
            var before = _fixture.Snapshot("ra");
            var store = _fixture.Store();
            store.OperationItemsCaptured = () => ReplaceEntry("ra");
            var result = store.ClearDetailed();
            Assert.That(result.Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.Undetermined));
            Assert.That(_fixture.Snapshot("ra"), Is.EquivalentTo(before));
        }

        [Test]
        public async Task VerifyKeepsReplacementAfterReadLeaseRelease()
        {
            await _fixture.InstallAsync("ra");
            F.FlipByte(_fixture.Payload("ra"));
            var before = _fixture.Snapshot("ra");
            var store = _fixture.Store();
            store.VerifyReadLeaseReleased = _ => ReplaceEntry("ra");
            var result = store.VerifyDetailed();
            Assert.That(result.Verification.Single().Status, Is.EqualTo(ContentVerifyStatus.Undetermined));
            Assert.That(_fixture.Snapshot("ra"), Is.EquivalentTo(before));
        }

        [Test]
        public async Task CleanupCancellationLeavesNextItemAndTombstoneAccounting()
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            store.BeforePhysicalRemoval = _ => throw new IOException("Fixture keeps the tombstone.");
            Assert.That(store.ClearDetailed().Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.DeleteFailed));
            var tombstone = _fixture.Children("tombstone").Single();
            var staging = Path.Combine(_fixture.CacheRoot, "staging", "early");
            F.Write(staging, "cleanup");
            using var cancel = new CancellationTokenSource();
            store.MaintenanceEntryProcessed = _ => cancel.Cancel();
            var stopped = store.EvictDetailed(0, cancel.Token);
            Assert.That(stopped.Status, Is.EqualTo(ContentCacheOperationStatus.Canceled));
            Assert.That(stopped.Deletions.Single().Status, Is.EqualTo(ContentDeleteStatus.Deleted));
            Assert.That(_fixture.Children("tombstone"), Is.EqualTo(new[] { tombstone }));
            var snapshot = store.Observe().Snapshot!;
            Assert.That(snapshot.UsageComplete, Is.True);
            Assert.That(snapshot.UsedBytes, Is.EqualTo(F.Bytes(Path.Combine(_fixture.CacheRoot, "tombstone"))));
            Assert.That(snapshot.UsedBytes, Is.Positive);
        }

        [Test]
        public async Task PartialResultsSurviveTransactionAndRecordFailure()
        {
            await CheckPartialResults(holdLock: false);
            _fixture.Dispose();
            _fixture = new F();
            await CheckPartialResults(holdLock: true);
        }

        private async Task CheckPartialResults(bool holdLock)
        {
            await _fixture.InstallAsync("ra");
            await _fixture.InstallAsync("rb");
            var store = _fixture.Store();
            store.Waiting = new CountingWaiter();
            FileStream? blocker = null;
            store.MaintenanceEntryProcessed = path =>
            {
                if (path != _fixture.Entry("ra")) return;
                if (holdLock) blocker = HoldTransaction();
                else
                {
                    File.Delete(Control("last-sweep.json"));
                    Directory.CreateDirectory(Control("last-sweep.json"));
                }
            };
            try
            {
                var result = store.ClearDetailed();
                Assert.That(result.Deletions.Any(x => x.Key == "ra" && x.Status == ContentDeleteStatus.Deleted), Is.True);
                Assert.That(result.Record, Is.EqualTo(holdLock ? ContentCacheSweepWriteStatus.Busy : ContentCacheSweepWriteStatus.Failed));
                if (holdLock)
                {
                    Assert.That(result.Status, Is.EqualTo(ContentCacheOperationStatus.Busy));
                    Assert.That(Directory.Exists(_fixture.Entry("rb")), Is.True);
                }
            }
            finally { blocker?.Dispose(); }
        }

        [Test]
        public async Task HeldStampDoesNotBlockOtherStoreEviction()
        {
            await _fixture.InstallAsync("ra");
            _fixture.Publish("rb", new string('b', 500));
            var bytes = _fixture.Store().Inspect().UsedBytes;
            var store = _fixture.Store();
            var sink = ContentCacheLog.Sink;
            var log = new List<string>();
            ContentCacheLog.Sink = log.Add;
            try
            {
                store.OperationItemsCaptured = () =>
                {
                    var result = Task.Run(() => _fixture.AcquireAsync("rb", budget: bytes + 400)).GetAwaiter().GetResult();
                    Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
                    Assert.That(_fixture.Children("tombstone"), Is.Empty);
                    Assert.That(_fixture.Store().Inspect().UsageComplete, Is.True);
                    Assert.That(Directory.Exists(_fixture.Entry("ra")), Is.False);
                    F.Write(_fixture.Payload("ra"), "replacement");
                };
                var cleared = store.ClearDetailed();
                Assert.That(cleared.Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.Undetermined));
                Assert.That(File.ReadAllText(_fixture.Payload("ra")), Is.EqualTo("replacement"));
                Assert.That(log.Count(x => x.Contains("removed=True") && x.Contains("ra")), Is.EqualTo(1));
            }
            finally { ContentCacheLog.Sink = sink; }
        }

        [Test]
        public async Task WritingBudgetDoesNotEvictAndSeedDoesNotOverwrite()
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            Assert.That(store.SetBudget(1), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.SeedBudgetIfAbsent(90), Is.EqualTo(1L));
            Assert.That(store.ReadBudget(), Is.EqualTo(1L));
            Assert.That(Directory.Exists(_fixture.Entry("ra")), Is.True);
        }

        [Test]
        public async Task ReleasePreservesOtherOwnerRows()
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            Declare(store, "mine", "ra");
            Declare(store, "old", "ra");
            Declare(store, "future", "ra");
            var path = Control("roots.json");
            var records = ContentDeliveryFiles.ReadJson<ContentRootsFile>(path);
            records.owners.Single(x => x.owner == "old").lastActivityUtc = DateTime.UtcNow.AddDays(-90).ToString("O");
            records.owners.Single(x => x.owner == "future").lastActivityUtc = DateTime.UtcNow.AddDays(90).ToString("O");
            ContentDeliveryFiles.WriteJson(path, records);
            Assert.That(store.ReleaseOwnerOnly("mine"), Is.EqualTo(ContentRootWriteStatus.Written));
            var actual = ContentDeliveryFiles.ReadJson<ContentRootsFile>(path);
            Assert.That(actual.owners.Select(row => UnityEngine.JsonUtility.ToJson(row)),
                Is.EquivalentTo(records.owners.Where(row => row.owner != "mine").Select(row => UnityEngine.JsonUtility.ToJson(row))));
            var unchanged = File.ReadAllText(path);
            Assert.That(store.ReleaseOwnerOnly("mine"), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(File.ReadAllText(path), Is.EqualTo(unchanged));
        }

        [Test]
        public async Task LogOneLinePerReclaimedOrQuarantinedEntry()
        {
            await _fixture.InstallAsync("ra");
            await _fixture.InstallAsync("rb");
            F.FlipByte(_fixture.Payload("rb"));
            var lines = new List<string>();
            var released = new List<bool>();
            var sink = ContentCacheLog.Sink;
            ContentCacheLog.Sink = line =>
            {
                lines.Add(line);
                var entry = line.Contains("rb") ? "rb" : "ra";
                released.Add(CanReacquireTransactionAndDeletion(entry));
            };
            try
            {
                _fixture.Store().VerifyDetailed();
                _fixture.Store().EvictDetailed(0);
            }
            finally { ContentCacheLog.Sink = sink; }
            Assert.That(lines, Has.Count.EqualTo(2));
            Assert.That(released, Is.EqualTo(new[] { true, true }));
            Assert.That(lines.All(line => line.Contains("renamed=True") && line.Contains("removed=True")), Is.True);
        }

        [Test]
        public async Task AutomaticReclaimAndRepairLogRenameAndPhysicalResult()
        {
            await _fixture.InstallAsync("ra");
            await _fixture.InstallAsync("rb");
            F.FlipByte(_fixture.Payload("rb"));
            var lines = new List<string>();
            var sink = ContentCacheLog.Sink;
            var store = _fixture.Store();
            var reacquired = new List<(string Operation, bool Both)>();
            ContentCacheLog.Sink = line =>
            {
                lines.Add(line);
                var prefix = " path=installed/" + F.Set + "/";
                var start = line.IndexOf(prefix, StringComparison.Ordinal);
                if (start < 0) return;
                var revision = line.Substring(start + prefix.Length).Split(' ')[0];
                var operation = line.StartsWith("[ContentCache] operation=Repair ", StringComparison.Ordinal) ? "Repair"
                    : line.StartsWith("[ContentCache] operation=Admit ", StringComparison.Ordinal) ? "Admit" : "";
                // The production sink isolates exceptions. Record the probes and assert them after the operation.
                if (operation.Length != 0) reacquired.Add((operation, CanReacquireTransactionAndDeletion(revision)));
            };
            try
            {
                store.BeforePhysicalRemoval = _ => throw new IOException("Physical removal failure.");
                var repaired = await _fixture.AcquireAsync("rb", store: store);
                Assert.That(repaired.State, Is.EqualTo(ContentAcquisitionState.Acquired), repaired.Reason);
                Assert.That(lines.Count(x => x.Contains("operation=Repair") && x.Contains("renamed=True") && x.Contains("removed=False")), Is.EqualTo(1));
                Assert.That(lines.Count(x => x.Contains("path=tombstone") && x.Contains("removed=True")), Is.EqualTo(1));
                var bytes = store.Inspect().Entries.Single(x => x.Revision == "rb").Bytes;
                _fixture.Publish("rc", new string('p', 350));
                var admitted = await _fixture.AcquireAsync("rc", budget: bytes + 100, store: _fixture.Store());
                Assert.That(admitted.State, Is.EqualTo(ContentAcquisitionState.Acquired), admitted.Reason);
                Assert.That(lines.Any(x => x.Contains("operation=Admit") && x.Contains("renamed=True") && x.Contains("removed=True")), Is.True);
                Assert.That(reacquired.Count(x => x.Operation == "Repair"), Is.EqualTo(1));
                Assert.That(reacquired.Any(x => x.Operation == "Admit"), Is.True);
                Assert.That(reacquired.All(x => x.Both), Is.True, "The log sink must run after both locks are returned.");
            }
            finally { ContentCacheLog.Sink = sink; }
        }

        [Test]
        public async Task ClearKeepsUnidentifiedFilesAndReportsAnUnsuccessfulRename()
        {
            await _fixture.InstallAsync("ra");
            var file = Path.Combine(Path.GetDirectoryName(_fixture.Entry("ra"))!, "desktop.ini");
            F.Write(file, "unidentified");
            var before = _fixture.Snapshot("ra");
            var store = _fixture.Store();

            var attempted = false;
            store.MoveDirectory = (source, _) =>
            {
                Assert.That(source, Is.EqualTo(_fixture.Entry("ra")));
                attempted = true;
                throw new IOException("Simulated rename refusal.");
            };

            var result = store.ClearDetailed();
            Assert.That(attempted, Is.True);
            Assert.That(result.Deletions.Single(row => row.Key == "desktop.ini").Status, Is.EqualTo(ContentDeleteStatus.Undetermined));
            Assert.That(File.ReadAllText(file), Is.EqualTo("unidentified"));
            var blocked = result.Deletions.Single(row => row.Key == "ra");
            Assert.That(blocked.Status, Is.EqualTo(ContentDeleteStatus.DeleteFailed));
            Assert.That(blocked.Reason, Is.EqualTo("Simulated rename refusal."));
            Assert.That(_fixture.Snapshot("ra"), Is.EquivalentTo(before));
        }

        [Test]
        public async Task CancelBeforeRenameDoesNotReportAChangedEntry()
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            using var cancel = new CancellationTokenSource();
            store.QuarantineSectionEntered = _ => cancel.Cancel();

            var result = store.ClearDetailed(cancel.Token);

            Assert.That(result.Status, Is.EqualTo(ContentCacheOperationStatus.Canceled));
            Assert.That(result.Deletions, Is.Empty);
            Assert.That(File.Exists(_fixture.Payload("ra")), Is.True);
        }

        [Test]
        public async Task ReclaimKeepsProtectedHolderWhenFinalObservationIsBusy()
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            store.Waiting = new CountingWaiter();
            Declare(store, "keeper", "ra");
            FileStream? blocker = null;
            store.MaintenanceEntryProcessed = _ => blocker ??= HoldTransaction();
            try
            {
                var result = store.EvictDetailed(0);

                Assert.That(result.Status, Is.EqualTo(ContentCacheOperationStatus.Busy));
                Assert.That(result.Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.Protected));
                Assert.That(result.Holders.Single(x => x.Kind == ContentCacheHolderKind.Root).Reason, Is.EqualTo("keeper"));
            }
            finally { blocker?.Dispose(); }
        }

        [Test]
        public async Task InvalidCleanupAreaDoesNotPreventOtherAreasBeingProcessed()
        {
            await _fixture.InstallAsync("ra");
            var destination = Path.Combine(_fixture.Root, "outside-staging");
            var staging = Path.Combine(_fixture.CacheRoot, "staging");
            Directory.Delete(staging);
            _fixture.Junction(staging, destination);
            F.Write(Path.Combine(destination, "keep"), "outside");
            var index = Path.Combine(_fixture.CacheRoot, "indexes", F.Set, "unused.tmp");
            F.Write(index, "orphan");

            var result = _fixture.Store().ClearDetailed();

            Assert.That(result.Deletions.Single(x => x.Area == ContentCacheArea.Staging).Status, Is.EqualTo(ContentDeleteStatus.Undetermined));
            Assert.That(result.Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.Deleted));
            Assert.That(File.Exists(index), Is.False);
            Assert.That(File.ReadAllText(Path.Combine(destination, "keep")), Is.EqualTo("outside"));
        }

        [Test]
        public async Task PublishedReservationDoesNotRemainAnUnknownHolder()
        {
            var digest = _fixture.Publish("rx", "payload");
            using var source = new ContentCacheConcurrencyTests.GateSource(
                new LocalContentArtifactSource(Path.Combine(_fixture.OriginRoot, "rx")));
            var hold = source.Hold("content/payload.bin");
            var install = Task.Run(() => new ContentInstaller(_fixture.Store()).InstallAsync(
                new ContentInstallRequest(digest, F.Set, "rx", F.Target, 2, 65536), source, CancellationToken.None));
            try
            {
                Assert.That(await Task.WhenAny(hold.Reached, install), Is.SameAs(hold.Reached));
                var store = _fixture.Store();
                store.OperationItemsCaptured = () =>
                {
                    hold.Release();
                    install.GetAwaiter().GetResult();
                };

                var result = await Task.Run(() => store.EvictDetailed(long.MaxValue));

                Assert.That(File.Exists(_fixture.Payload("rx")), Is.True);
                Assert.That(result.Deletions.Any(x => x.Area == ContentCacheArea.Staging), Is.False);
                Assert.That(result.Holders.Any(x => x.Kind == ContentCacheHolderKind.Reservation), Is.False);
            }
            finally
            {
                hold.Release();
                await install;
            }
        }

        private bool CanReacquireTransactionAndDeletion(string revision)
        {
            using var tx = ContentCacheLock.AcquireImmediate(_fixture.CacheRoot);
            var acquired = ContentRevisionGate.TryAcquireDelete(revision, F.Target, Path.Combine(_fixture.Entry(revision), "content"),
                out var lease, out _);
            lease?.Dispose();
            return tx != null && acquired;
        }

        private FileStream HoldTransaction() => new(Control("transaction.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        private IDisposable Lease(string entry) => ContentRevisionGate.AcquireRead(entry, F.Target, Path.Combine(_fixture.Entry(entry), "content"));

        private void Declare(ContentCacheStore store, string owner, string revision)
            => Assert.That(store.DeclareSelection(owner, F.Set, new ContentRetentionRoot(F.Set, revision, _fixture.Digest(revision))),
                Is.EqualTo(ContentRootWriteStatus.Written));

        private void ReplaceEntry(string name)
        {
            var original = _fixture.Entry(name);
            var before = _fixture.Snapshot(name);
            Directory.Move(original, Path.Combine(_fixture.Root, "retired-" + Guid.NewGuid().ToString("N")));
            foreach (var (path, bytes) in before)
            {
                var target = Path.Combine(original, path);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.WriteAllBytes(target, Convert.FromBase64String(bytes));
            }
        }

        private sealed class CountingWaiter : ContentCacheWaiting
        {
            internal int Begins;
            internal override ContentCacheWaiter Begin(ContentCacheWaitKind kind, bool bounded)
            {
                Begins++;
                return new ExpiredWaiter();
            }

            private sealed class ExpiredWaiter : ContentCacheWaiter
            {
                internal override bool Expired => true;
                internal override void Pause(CancellationToken token) => throw new InvalidOperationException("Waiter is expired.");
                internal override Task PauseAsync(CancellationToken token) => throw new InvalidOperationException("Waiter is expired.");
            }
        }
    }
}
