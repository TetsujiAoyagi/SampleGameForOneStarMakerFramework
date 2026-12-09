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
    /// <summary>
    /// 明示の操作 <see cref="ContentCacheStore.Clear"/>・<see cref="ContentCacheStore.Verify"/> と、使用中の entry を消さないこと
    /// （HANDOFF S4-3c-2 の AC3 の Verify の側・AC5 (a)・AC11）。
    /// </summary>
    public sealed class ContentCacheMaintenanceTests
    {
        private F _f = null!;

        [SetUp] public void SetUp() => _f = new F();
        [TearDown] public void TearDown() => _f.Dispose();

        public enum LeaseKind { Registration, Read, AnotherProcess }

        // AC3: content の破損（T8・T9）は sweep では見つからず、1 回の Verify の後にごみが残らない。
        [TestCase(CacheDamage.T8MissingContentFile)]
        [TestCase(CacheDamage.T9ChangedContentFile)]
        public async Task OneVerify_LeavesNoGarbage(CacheDamage damage)
        {
            await _f.InstallAsync(F.Healthy);
            var healthy = _f.Snapshot(F.Healthy);
            var healthyBytes = F.Bytes(_f.Entry(F.Healthy));
            await _f.InjectAsync(damage);

            _f.Store().Verify(CancellationToken.None);

            var snapshot = _f.Store().Inspect();
            Assert.That((snapshot.GarbageBytes, snapshot.UsedBytes, snapshot.UsageComplete), Is.EqualTo((0L, healthyBytes, true)));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));
            Assert.That(_f.Children("tombstone"), Is.Empty);
            Assert.That(_f.Snapshot(F.Healthy), Is.EqualTo(healthy));
        }

        // AC5 (a): 登録・読み・別の process の lease を持つ entry は、壊れていても sweep・取得の修理・Clear・Verify のどれでも installed に残る。
        // T7 は receipt が別の revision の名前を申告する entry で、lease はその path の entry に掛ける（申告された名前の側ではない）。
        [Test]
        public async Task LeasedEntry_SurvivesSweepRepairClearAndVerify(
            [Values] LeaseKind lease,
            [Values(CacheDamage.T6BrokenReceipt, CacheDamage.T7ReceiptOfAnotherIdentity, CacheDamage.T8MissingContentFile)] CacheDamage damage)
        {
            await _f.InjectAsync(damage);
            var content = Path.Combine(_f.Entry(F.Damaged), "content");
            IDisposable? held = null;
            switch (lease)
            {
                case LeaseKind.Registration: held = ContentRevisionGate.Reserve(F.Damaged, F.Target, content); break;
                case LeaseKind.Read: held = ContentRevisionGate.AcquireRead(F.Damaged, F.Target, content); break;
                default: _f.HoldProcessLease(F.Damaged); break;
            }
            try
            {
                _f.Store().Evict(long.MaxValue);
                Assert.That(Directory.Exists(_f.Entry(F.Damaged)), Is.True, "sweep");

                var acquired = await _f.AcquireAsync(F.Damaged);
                Assert.That(acquired.State, Is.Not.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
                Assert.That(Directory.Exists(_f.Entry(F.Damaged)), Is.True, "repair");

                var verified = _f.Store().Verify(CancellationToken.None).Single();
                Assert.That(verified.Status, Is.EqualTo(ContentVerifyStatus.DeferredBusy), verified.Reason);

                var cleared = _f.Store().Clear(CancellationToken.None).Single(x => x.Area == ContentCacheArea.Installed);
                Assert.That(cleared.Status, Is.EqualTo(ContentDeleteStatus.DeferredBusy), cleared.Reason);
                Assert.That(Directory.Exists(_f.Entry(F.Damaged)), Is.True, "clear");
            }
            finally { held?.Dispose(); }
        }

        // AC11: Clear は使用中でない entry（別の版を含む）・staging・tombstone・写しを全て消し、使用中の entry とその revision の写しを残す。
        [Test]
        public async Task Clear_RemovesAllButLeased()
        {
            const string busyUnit = "rx.u.u1";
            await _f.InstallAsync("ra");
            await _f.InstallAsync("rv2");
            _f.RewriteReceipt("rv2", x => x.version = 2);
            await _f.InstallAsync(busyUnit);
            F.Write(Path.Combine(_f.CacheRoot, "indexes", F.Set, "rx.json"), "busy copy");
            F.Write(Path.Combine(_f.CacheRoot, "indexes", F.Set, "rx.units", "u1.json"), "busy record");
            await _f.InjectAsync(CacheDamage.T1StagingWithMarker);
            await _f.InjectAsync(CacheDamage.T4TombstoneUnreadableMarker);
            await _f.InjectAsync(CacheDamage.T10OrphanIndexCopy);

            IReadOnlyCollection<ContentDeleteResult> results;
            using (ContentRevisionGate.Reserve(busyUnit, F.Target, Path.Combine(_f.Entry(busyUnit), "content")))
                results = _f.Store().Clear(CancellationToken.None).ToArray();

            Assert.That(results.Where(x => x.Area == ContentCacheArea.Installed).Select(x => (x.Key, x.Status)), Is.EquivalentTo(new[]
            {
                ("ra", ContentDeleteStatus.Deleted), ("rv2", ContentDeleteStatus.Deleted), (busyUnit, ContentDeleteStatus.DeferredBusy),
            }));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { busyUnit }));
            Assert.That(_f.Children("staging"), Is.Empty);
            Assert.That(_f.Children("tombstone"), Is.Empty);
            Assert.That(Directory.GetFileSystemEntries(Path.Combine(_f.CacheRoot, "indexes", F.Set)).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "rx.json", "rx.units" }));
        }

        // AC11: Verify は content の破損を隔離し、有効な entry を Valid にする。
        [Test]
        public async Task Verify_QuarantinesContentDamage()
        {
            await _f.InstallAsync(F.Healthy);
            await _f.InstallAsync("r8");
            await _f.InstallAsync("r9");
            File.Delete(_f.Payload("r8"));
            F.FlipByte(_f.Payload("r9"));

            var results = _f.Store().Verify(CancellationToken.None);

            Assert.That(results.Select(x => (x.Revision, x.Status)), Is.EquivalentTo(new[]
            {
                (F.Healthy, ContentVerifyStatus.Valid), ("r8", ContentVerifyStatus.Quarantined), ("r9", ContentVerifyStatus.Quarantined),
            }));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));
        }

        // AC11: 取消の済んだ token の Verify・Clear は entry を 1 つも消さず、全て Undetermined で返す。
        [Test]
        public async Task CanceledToken_RemovesNothing()
        {
            await _f.InstallAsync("ra");
            await _f.InstallAsync("rb");
            F.FlipByte(_f.Payload("rb"));
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();

            var verified = _f.Store().Verify(canceled.Token);
            var cleared = _f.Store().Clear(canceled.Token);

            Assert.That(verified.Select(x => x.Status), Is.EqualTo(new[] { ContentVerifyStatus.Undetermined, ContentVerifyStatus.Undetermined }));
            Assert.That(cleared.Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.Undetermined, ContentDeleteStatus.Undetermined }));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { "ra", "rb" }));
        }

        // AC11: 途中の取消（1 つ目の entry を処理した後）では、処理した entry の結果は実際の結果で、未着手の entry とその写しは残る。
        [Test]
        public async Task CanceledMidway_KeepsUntouchedEntries([Values] bool clear)
        {
            const string unit = "rb.u.u1";
            await _f.InstallAsync("ra");
            await _f.InstallAsync(unit);
            F.Write(Path.Combine(_f.CacheRoot, "indexes", F.Set, "rb.json"), "copy");
            F.FlipByte(_f.Payload("ra"));
            using var cancel = new CancellationTokenSource();
            var store = _f.Store();
            store.MaintenanceEntryProcessed = _ => cancel.Cancel();

            string[] statuses;
            if (clear) statuses = store.Clear(cancel.Token).Where(x => x.Area == ContentCacheArea.Installed).Select(x => x.Status.ToString()).ToArray();
            else statuses = store.Verify(cancel.Token).Select(x => x.Status.ToString()).ToArray();

            Assert.That(statuses, Is.EqualTo(new[] { clear ? "Deleted" : "Quarantined", "Undetermined" }));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { unit }));
            Assert.That(File.Exists(Path.Combine(_f.CacheRoot, "indexes", F.Set, "rb.json")), Is.True);
        }

        // AC11: 全ての entry が正常な cache の Verify は全て Valid で、1 つも消さない（正常の対照）。
        [Test]
        public async Task VerifyOnHealthyCache_RemovesNothing()
        {
            await _f.InstallAsync("ra");
            await _f.InstallAsync("rb");
            var a = _f.Snapshot("ra");
            var b = _f.Snapshot("rb");

            var results = _f.Store().Verify(CancellationToken.None);

            Assert.That(results.Select(x => x.Status), Is.All.EqualTo(ContentVerifyStatus.Valid));
            Assert.That(_f.Snapshot("ra"), Is.EqualTo(a));
            Assert.That(_f.Snapshot("rb"), Is.EqualTo(b));
        }

        // AC11: Clear は名前が Segment を通らない directory と reparse point を含む entry を消さずに Undetermined で返す。
        [Test]
        public async Task Clear_KeepsUnidentifiableAndReparseEntries()
        {
            await _f.InstallAsync("rj");
            var outside = Path.Combine(_f.Root, "outside");
            F.Write(Path.Combine(outside, "sentinel.bin"), "sentinel");
            _f.Junction(Path.Combine(_f.Entry("rj"), "content", "link"), outside);
            var odd = Path.Combine(_f.CacheRoot, "installed", F.Set, "bad name");
            F.Write(Path.Combine(odd, "file.bin"), "odd");

            var results = _f.Store().Clear(CancellationToken.None).Where(x => x.Area == ContentCacheArea.Installed).ToArray();

            Assert.That(results.Select(x => (x.Key, x.Status)), Is.EquivalentTo(new[]
                { ("bad name", ContentDeleteStatus.Undetermined), ("rj", ContentDeleteStatus.Undetermined) }));
            Assert.That(Directory.Exists(odd) && Directory.Exists(_f.Entry("rj")), Is.True);
            Assert.That(File.Exists(Path.Combine(outside, "sentinel.bin")), Is.True);
        }
    }
}
