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
                Assert.That(File.Exists(_fixture.Payload("ra")), Is.True, "The newly rooted file must remain.");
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

        [TestCase(false)]
        [TestCase(true)]
        public async Task ReclaimUsesCurrentReceiptForRootClassification(bool trim)
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            var usagePath = Control("usage.json");
            var usage = ContentDeliveryFiles.ReadJson<ContentUsageFile>(usagePath);
            usage.rows.Single(x => x.name == "ra").speculative = true;
            ContentDeliveryFiles.WriteJson(usagePath, usage);
            Declare(store, "keeper", "ra");
            var receiptPath = Path.Combine(_fixture.Entry("ra"), "receipt.json");
            store.OperationItemsCaptured = () =>
            {
                var receipt = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(receiptPath);
                receipt.installedUtc = DateTime.Parse(receipt.installedUtc).AddDays(1).ToString("O");
                ContentDeliveryFiles.WriteJson(receiptPath, receipt);
            };

            var result = trim ? store.Trim(1) : store.EvictDetailed(0);
            Assert.That(File.Exists(_fixture.Payload("ra")), Is.True);
            Assert.That(result.Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.Undetermined));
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
            Assert.That(File.Exists(_fixture.Payload("ra")), Is.True, "The replacement payload must remain.");
            Assert.That(_fixture.Snapshot("ra"), Is.EquivalentTo(before));
            Assert.That(result.Deletions.Single(x => x.Key == "ra").Status, Is.EqualTo(ContentDeleteStatus.Undetermined));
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
            Assert.That(File.Exists(_fixture.Payload("ra")), Is.True, "The replacement payload must remain.");
            Assert.That(_fixture.Snapshot("ra"), Is.EquivalentTo(before));
            Assert.That(result.Verification.Single().Status, Is.EqualTo(ContentVerifyStatus.Undetermined));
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

        [TestCase(ContentCacheArea.Staging)]
        [TestCase(ContentCacheArea.Tombstone)]
        [TestCase(ContentCacheArea.Control)]
        public async Task CleanupCancellationDuringRevalidationLeavesItem(ContentCacheArea area)
        {
            await _fixture.InstallAsync("ra");
            var staging = Path.Combine(_fixture.CacheRoot, "staging", Guid.NewGuid().ToString("N"));
            var record = staging + ContentStagingReservation.RecordSuffix;
            var paths = area switch
            {
                ContentCacheArea.Staging => new[] { Path.Combine(staging, "payload"), record, record + ".0123.tmp",
                    staging + ContentStagingReservation.LockSuffix },
                ContentCacheArea.Tombstone => Directory.GetFiles(_fixture.Tombstone(readableMarker: true), "*", SearchOption.AllDirectories),
                _ => new[] { Control("roots.json.0123.tmp") },
            };
            if (area != ContentCacheArea.Tombstone)
                foreach (var path in paths) F.Write(path, "leftover");

            var original = paths.ToDictionary(path => path, File.ReadAllBytes);
            using var reached = new ManualResetEventSlim();
            using var resume = new ManualResetEventSlim();
            using var cancel = new CancellationTokenSource();
            var store = _fixture.Store();
            store.BeforeExplicitCleanupChange = _ =>
            {
                reached.Set();
                Assert.That(resume.Wait(SignalLimit), Is.True);
            };
            var worker = Task.Run(() => store.ClearDetailed(cancel.Token));
            try
            {
                Assert.That(reached.Wait(SignalLimit), Is.True, "Cleanup did not reach the first physical change.");
                using var section = ContentCacheLock.AcquireImmediate(_fixture.CacheRoot);
                Assert.That(section, Is.Null, "Cleanup is revalidating inside its transaction.");
                cancel.Cancel();
            }
            finally { resume.Set(); }
            var stopped = await worker;
            foreach (var path in paths)
            {
                Assert.That(File.Exists(path), Is.True, path);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(original[path]), path);
            }
            Assert.That(stopped.Status, Is.EqualTo(ContentCacheOperationStatus.Canceled));
            Assert.That(stopped.Deletions.Select(x => (x.Key, x.Status)), Is.EqualTo(new[] { ("ra", ContentDeleteStatus.Deleted) }));
            Assert.That(stopped.Record, Is.EqualTo(ContentCacheSweepWriteStatus.Written));
            var snapshot = store.Observe().Snapshot!;
            Assert.That(snapshot.LastSweep!.Results.Select(x => x.Key), Is.EqualTo(new[] { "ra" }));
            if (area == ContentCacheArea.Tombstone)
                Assert.That(snapshot.UsedBytes, Is.EqualTo(F.Bytes(Path.Combine(_fixture.CacheRoot, "tombstone"))));
        }

        [Test]
        public async Task ObserveDistinguishesUsageRecordStates()
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            var path = Control("usage.json");
            var recorded = File.ReadAllBytes(path);

            AssertUsage(ContentCacheRecordState.Recorded, hasTimestamp: true);
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                AssertUsage(ContentCacheRecordState.Unreadable, hasTimestamp: false);
            using (HoldTransaction())
                Assert.That(store.Observe().Usage, Is.Null);
            File.Delete(path);
            AssertUsage(ContentCacheRecordState.Missing, hasTimestamp: false);
            File.WriteAllText(path, "{ broken");
            AssertUsage(ContentCacheRecordState.Corrupt, hasTimestamp: false);
            File.WriteAllText(path, "{\"version\":2,\"next\":1,\"rows\":[]}");
            AssertUsage(ContentCacheRecordState.Foreign, hasTimestamp: false);
            File.WriteAllBytes(path, recorded);
            AssertUsage(ContentCacheRecordState.Recorded, hasTimestamp: true);

            void AssertUsage(ContentCacheRecordState state, bool hasTimestamp)
            {
                var observation = store.Observe();
                Assert.That(observation.Status, Is.EqualTo(ContentCacheObservationStatus.Available), observation.Reason);
                Assert.That(observation.Usage, Is.EqualTo(state));
                Assert.That(observation.Entries.Single().Entry.LastUsedUtc.HasValue, Is.EqualTo(hasTimestamp));
            }
        }

        private static readonly TimeSpan SignalLimit = TimeSpan.FromSeconds(10);
        private const long OldBudget = 1024 * 1024;
        private const long NewBudget = OldBudget * 2;

        [TestCase("budget.json")]
        [TestCase("roots.json")]
        public async Task CancelRecordWriteWhileWaitingForTransaction(string record)
        {
            var store = await SeedRecordWrite();
            var before = File.ReadAllBytes(Control(record));
            using var cancel = new CancellationTokenSource();
            using var waiting = new SignaledWaiting();
            store.Waiting = waiting;
            Task<CancellationToken?> worker;
            bool endedWhileHeld;
            bool waitingReached;
            using (HoldTransaction())
            {
                worker = Task.Run(() => RunCanceledWrite(store, record, cancel.Token));
                waitingReached = waiting.Reached.Wait(SignalLimit);
                cancel.Cancel();
                endedWhileHeld = worker.Wait(SignalLimit);
            }
            waiting.Release.Set();
            Assert.That(worker.Wait(SignalLimit), Is.True, "The worker did not stop after releasing the competing handle.");
            Assert.That(waitingReached, Is.True, "No pause after the OS sharing violation.");
            Assert.That(File.ReadAllBytes(Control(record)), Is.EqualTo(before));
            Assert.That(_fixture.TemporaryFiles(), Is.Empty);
            Assert.That(endedWhileHeld, Is.True, "The worker still needed the competing handle to be released.");
            Assert.That(await worker, Is.EqualTo(cancel.Token));
            await AcquireAfterRecordWrite();
        }

        [TestCase("budget.json")]
        [TestCase("roots.json")]
        public async Task CancelRecordWriteBeforeReplacement(string record)
        {
            var store = await SeedRecordWrite();
            var before = File.ReadAllBytes(Control(record));
            using var reached = new ManualResetEventSlim();
            using var resume = new ManualResetEventSlim();
            using var cancel = new CancellationTokenSource();
            store.BeforeExplicitRecordWrite = name =>
            {
                Assert.That(name, Is.EqualTo(record));
                reached.Set();
                Assert.That(resume.Wait(SignalLimit), Is.True);
            };
            var worker = Task.Run(() => RunCanceledWrite(store, record, cancel.Token));
            try
            {
                Assert.That(reached.Wait(SignalLimit), Is.True, "The record was not re-read before replacement.");
                using var section = ContentCacheLock.AcquireImmediate(_fixture.CacheRoot);
                Assert.That(section, Is.Null, "The write must retain its transaction.");
                cancel.Cancel();
            }
            finally { resume.Set(); }
            var caught = await worker;
            Assert.That(File.ReadAllBytes(Control(record)), Is.EqualTo(before));
            Assert.That(_fixture.TemporaryFiles(), Is.Empty);
            Assert.That(caught, Is.EqualTo(cancel.Token));
            await AcquireAfterRecordWrite();
            store.BeforeExplicitRecordWrite = null;
            Assert.That(WriteRecord(store, record, CancellationToken.None), Is.EqualTo(ContentRootWriteStatus.Written));
            AssertRecordChanged(record, before);
        }

        [TestCase("budget.json")]
        [TestCase("roots.json")]
        public async Task RecordWriteFinishesAfterStartDespiteCancellation(string record)
        {
            var store = await SeedRecordWrite();
            var before = File.ReadAllBytes(Control(record));
            using var reached = new ManualResetEventSlim();
            using var resume = new ManualResetEventSlim();
            using var cancel = new CancellationTokenSource();
            string? temporary = null;
            store.ExplicitRecordTemporaryWritten = path =>
            {
                temporary = path;
                reached.Set();
                Assert.That(resume.Wait(SignalLimit), Is.True);
            };
            var worker = Task.Run(() => WriteRecord(store, record, cancel.Token));
            try
            {
                Assert.That(reached.Wait(SignalLimit), Is.True, "The atomic replacement did not prepare its temporary file.");
                Assert.That(File.Exists(temporary), Is.True);
                Assert.That(File.ReadAllBytes(Control(record)), Is.EqualTo(before));
                cancel.Cancel();
            }
            finally { resume.Set(); }
            Assert.That(await worker, Is.EqualTo(ContentRootWriteStatus.Written));
            AssertRecordChanged(record, before);
            Assert.That(_fixture.TemporaryFiles(), Is.Empty);
            using (var reopened = ContentCacheLock.AcquireImmediate(_fixture.CacheRoot))
                Assert.That(reopened, Is.Not.Null);
            await AcquireAfterRecordWrite();
        }

        [TestCase("budget.json")]
        [TestCase("roots.json")]
        public async Task RecordWriteOverloadsPreserveTheOneArgumentContract(string record)
        {
            var store = await SeedRecordWrite();
            var budget = record == "budget.json";
            var path = Control(record);
            var original = File.ReadAllBytes(path);
            Func<ContentRootWriteStatus> legacy = budget ? () => store.SetBudget(NewBudget) : () => store.ReleaseOwnerOnly("mine");
            Func<ContentRootWriteStatus> cancellable = () => WriteRecord(store, record, CancellationToken.None);
            var member = budget ? nameof(ContentCacheStore.SetBudget) : nameof(ContentCacheStore.ReleaseOwnerOnly);
            var parameter = budget ? typeof(long) : typeof(string);
            Assert.That(typeof(ContentCacheStore).GetMethod(member, new[] { parameter }), Is.Not.Null);
            Assert.That(typeof(ContentCacheStore).GetMethod(member, new[] { parameter, typeof(CancellationToken) })!
                .GetParameters()[1].IsOptional, Is.False);
            Assert.That(legacy(), Is.EqualTo(ContentRootWriteStatus.Written));
            var written = File.ReadAllBytes(path);
            File.WriteAllBytes(path, original);
            Assert.That(cancellable(), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(written));
            if (!budget)
            {
                Assert.That(legacy(), Is.EqualTo(ContentRootWriteStatus.Written));
                Assert.That(cancellable(), Is.EqualTo(ContentRootWriteStatus.Written));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(written));
            }
            store.Waiting = new CountingWaiter();
            using (HoldTransaction())
            {
                Assert.That(legacy(), Is.EqualTo(ContentRootWriteStatus.Busy));
                Assert.That(cancellable(), Is.EqualTo(ContentRootWriteStatus.Busy));
            }
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.That(legacy(), Is.EqualTo(ContentRootWriteStatus.RecordUnreadable));
                Assert.That(cancellable(), Is.EqualTo(ContentRootWriteStatus.RecordUnreadable));
            }
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(written));
            foreach (var (json, expected) in new[]
            {
                (budget ? "{\"version\":2,\"bytes\":1}" : "{\"version\":2,\"owners\":[]}", ContentRootWriteStatus.RecordUnreadable),
                ("{ broken", budget ? ContentRootWriteStatus.Written : ContentRootWriteStatus.RecordUnreadable),
            })
            {
                foreach (var call in new[] { legacy, cancellable })
                {
                    File.WriteAllText(path, json);
                    Assert.That(call(), Is.EqualTo(expected));
                    if (expected == ContentRootWriteStatus.RecordUnreadable) Assert.That(File.ReadAllText(path), Is.EqualTo(json));
                    else Assert.That(File.ReadAllBytes(path), Is.EqualTo(written));
                }
            }
            if (budget)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => store.SetBudget(0));
                Assert.Throws<ArgumentOutOfRangeException>(() => store.SetBudget(0, CancellationToken.None));
            }
            else
            {
                Assert.Throws<ArgumentException>(() => store.ReleaseOwnerOnly(""));
                Assert.Throws<ArgumentException>(() => store.ReleaseOwnerOnly("", CancellationToken.None));
            }
        }

        private async Task<ContentCacheStore> SeedRecordWrite()
        {
            await _fixture.InstallAsync("ra");
            var store = _fixture.Store();
            Assert.That(store.SetBudget(OldBudget), Is.EqualTo(ContentRootWriteStatus.Written));
            Declare(store, "mine", "ra");
            Declare(store, "other", "ra");
            return store;
        }

        private static ContentRootWriteStatus WriteRecord(ContentCacheStore store, string record, CancellationToken token)
            => record == "budget.json" ? store.SetBudget(NewBudget, token) : store.ReleaseOwnerOnly("mine", token);

        private static CancellationToken? RunCanceledWrite(ContentCacheStore store, string record, CancellationToken token)
        {
            try { WriteRecord(store, record, token); }
            catch (OperationCanceledException ex) { return ex.CancellationToken; }
            return null;
        }

        private void AssertRecordChanged(string record, byte[] before)
        {
            var bytes = File.ReadAllBytes(Control(record));
            Assert.That(bytes, Is.Not.EqualTo(before));
            if (record == "budget.json")
            {
                Assert.That(ContentDeliveryFiles.ReadJson<ContentBudgetFile>(Control(record)).bytes, Is.EqualTo(NewBudget));
                return;
            }
            var oldRows = UnityEngine.JsonUtility.FromJson<ContentRootsFile>(System.Text.Encoding.UTF8.GetString(before)).owners;
            var newRows = ContentDeliveryFiles.ReadJson<ContentRootsFile>(Control(record)).owners;
            Assert.That(newRows.Select(row => UnityEngine.JsonUtility.ToJson(row)),
                Is.EqualTo(oldRows.Where(row => row.owner != "mine").Select(row => UnityEngine.JsonUtility.ToJson(row))));
        }

        private async Task AcquireAfterRecordWrite()
        {
            _fixture.Publish("after", "new acquisition");
            var result = await _fixture.AcquireAsync("after", store: _fixture.Store());
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(File.ReadAllText(_fixture.Payload("after")), Is.EqualTo("new acquisition"));
        }

        private sealed class SignaledWaiting : ContentCacheWaiting, IDisposable
        {
            internal readonly ManualResetEventSlim Reached = new();
            internal readonly ManualResetEventSlim Release = new();

            internal override ContentCacheWaiter Begin(ContentCacheWaitKind kind, bool bounded) => new Waiter(this);

            public void Dispose()
            {
                Reached.Dispose();
                Release.Dispose();
            }

            private sealed class Waiter : ContentCacheWaiter
            {
                private readonly SignaledWaiting _owner;
                internal Waiter(SignaledWaiting owner) => _owner = owner;
                internal override bool Expired => _owner.Release.IsSet;
                internal override void Pause(CancellationToken token)
                {
                    _owner.Reached.Set();
                    WaitHandle.WaitAny(new[] { token.WaitHandle, _owner.Release.WaitHandle });
                    token.ThrowIfCancellationRequested();
                }
                internal override Task PauseAsync(CancellationToken token) => throw new InvalidOperationException("Expected a synchronous transaction.");
            }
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
