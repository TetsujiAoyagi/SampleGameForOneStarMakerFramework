#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using F = OneStarMaker.Tests.BuildContent.Distribution.ContentCacheFixture;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 置き場（<c>installed</c>・<c>staging</c>・<c>tombstone</c>・<c>indexes</c>）そのものが読めない・junction である cache
    /// （HANDOFF S4-3c-2 の Phase D 前の外部レビューの EX-1・EX-2 と、写しの削除の境界。AC7 (d)、I6）。
    /// 1 つの entry の中の junction・列挙の拒否は <see cref="ContentCacheSweepTests"/> が見る。ここは置き場の単位で、
    /// (a) 在るが <c>Exists</c> に見えない置き場を 0 bytes・完全と数えない、(b) 単位が在るか分からない revision の写しを消さない、
    /// (c) 書く置き場の junction を通して cache の外へ書かない・installed の entry を外へ移さない、(d) 写しの junction の先を消さない、を確かめる。
    /// 正常の対照として、予約の要らない再利用（<c>AlreadyInstalled</c>）が続くことと、正常な entry の bytes が変わらないことを見る。
    /// </summary>
    public sealed class ContentCachePlaceTests
    {
        private const string Sentinel = "sentinel.bin";
        private F _f = null!;

        [SetUp] public void SetUp() => _f = new F();
        [TearDown] public void TearDown() => _f.Dispose();

        // EX-1: 置き場そのものの属性の読みを拒み、cache root の列挙も拒むと、在る置き場が File.Exists・Directory.Exists の両方で偽になる。
        // その bytes を 0・完全と数えると、上限を超える予約が通る。使用量は不明（UsageComplete 偽）で、新しい予約は UsageUnknown で失敗し、
        // 予約の要らない再利用は AlreadyInstalled のまま。
        [Test]
        public async Task HiddenManagedArea_IsNotCountedAsEmpty([Values("tombstone", "indexes")] string area)
        {
            await _f.InstallAsync(F.Healthy);
            var healthy = _f.Snapshot(F.Healthy);
            var place = Path.Combine(_f.CacheRoot, area);
            var big = new string('g', 200_000);
            if (area == "tombstone") F.Write(Path.Combine(_f.Tombstone(readableMarker: true), "revision", "content", "big.bin"), big);
            else F.Write(Path.Combine(place, F.Set, F.UnitRevision + ".json"), big);
            var placeBytes = F.Bytes(place);
            _f.Publish(F.Unrelated, new string('n', 400));
            // 置き場の bytes を数えれば予算を超え、数えなければ新しい revision が入る予算。
            var budget = F.Bytes(Path.Combine(_f.CacheRoot, "installed")) + 100_000;

            _f.Deny(place, "RA");
            _f.DenyListing(_f.CacheRoot);
            Assert.That((File.Exists(place), Directory.Exists(place)), Is.EqualTo((false, false)), "前提: Exists が在る置き場を見ない");

            var snapshot = _f.Store().Inspect();
            var reuse = await _f.AcquireAsync(F.Healthy, budget);
            var fresh = await _f.AcquireAsync(F.Unrelated, budget);
            _f.RemoveDenies();

            Assert.That(snapshot.UsageComplete, Is.False, "在る置き場を 0 bytes・完全と数えない");
            Assert.That(reuse.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), reuse.Reason);
            Assert.That(fresh.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), fresh.Reason);
            StringAssert.Contains("UsageUnknown", string.Join("\n", fresh.Attempts.Select(x => x.Reason)));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));
            Assert.That(_f.Snapshot(F.Healthy), Is.EqualTo(healthy));
            Assert.That(F.Bytes(place), Is.EqualTo(placeBytes), "読めない置き場の bytes に触らない");
        }

        // EX-1 の続き（SafeList・Directories の同じ入口）: installed/<set> を同じ形で隠すと、その set の単位が在るか分からない。
        // 「単位なし」と読んで片付けの (4) が索引の写しと単位の記録の写しを消さない。
        [Test]
        public async Task HiddenInstalledSet_KeepsTheIndexCopies()
        {
            var unit = F.UnitRevision + ContentRevisionIndex.UnitSeparator + "a";
            await _f.InstallAsync(unit);
            var copy = Path.Combine(_f.CacheRoot, "indexes", F.Set, F.UnitRevision + ".json");
            var record = Path.Combine(_f.CacheRoot, "indexes", F.Set, F.UnitRevision + ".units", "a.json");
            F.Write(copy, "index copy");
            F.Write(record, "unit record copy");
            var set = Path.Combine(_f.CacheRoot, "installed", F.Set);

            _f.Deny(set, "RA");
            _f.DenyListing(Path.Combine(_f.CacheRoot, "installed"));
            Assert.That(Directory.Exists(set), Is.False, "前提: Directory.Exists が在る set を見ない");

            _f.Store().Evict(long.MaxValue);
            _f.RemoveDenies();

            Assert.That((File.Exists(copy), File.Exists(record)), Is.EqualTo((true, true)), "単位が在るか分からない revision の写しを消さない");
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { unit }));
        }

        // EX-2: 書く置き場（staging/、installed/<set>/）そのものを cache の外の directory への junction にする。計測は link を 0 bytes と数えて
        // 先へ進むが、install は junction の先へ staging を作らず・final を公開せずに失敗する。staging の case では、既に在る正常な entry の
        // 再利用は続く。staging の木の検証と rename の前後に junction の先を見て、外へ書いた瞬間を拾う（失敗の片付けや rename で外の物が消えても見逃さない）。
        [Test]
        public async Task JunctionWritePlace_IsNotWrittenThrough([Values("staging", "installed")] string place)
        {
            var outside = Outside();
            if (place == "staging") await _f.InstallAsync(F.Healthy);
            var link = place == "staging" ? Path.Combine(_f.CacheRoot, "staging") : Path.Combine(_f.CacheRoot, "installed", F.Set);
            if (Directory.Exists(link)) Directory.Delete(link, true);
            Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            _f.Junction(link, outside);
            _f.Publish(F.Unrelated, new string('n', 400));
            var store = _f.Store();
            var move = store.MoveDirectory;
            var throughLink = new List<string>();
            store.MoveDirectory = (source, destination) =>
            {
                if (Foreign(outside).Any()) throughLink.Add("before " + source + " -> " + destination);
                move(source, destination);
                if (Foreign(outside).Any()) throughLink.Add("after " + source + " -> " + destination);
            };

            // staging の木の検証の前にも見る（今の検証は junction の祖先を拒んで install を失敗させ、外の staging を片付けるので、
            // rename だけを見ると書いた事実を見逃す）。
            ContentDeliveryFiles.VerifyTreeObserved = () =>
            {
                if (Foreign(outside).Any()) throughLink.Add("verify");
            };
            ContentAcquisitionResult fresh;
            try { fresh = await _f.AcquireAsync(F.Unrelated, store: store); }
            finally { ContentDeliveryFiles.VerifyTreeObserved = null; }

            Assert.That(throughLink, Is.Empty, "junction の先へ書かない");
            Assert.That(Foreign(outside), Is.Empty, "junction の先には sentinel だけが残る");
            Assert.That(fresh.State, Is.Not.EqualTo(ContentAcquisitionState.Acquired), fresh.Reason);
            if (place == "staging")
            {
                Assert.That((await _f.AcquireAsync(F.Healthy, store: store)).State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled));
                Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));
            }
        }

        // EX-2: tombstone/ そのものを cache の外への junction にすると、隔離（片付けの (3)）と通常の追い出しの移し先が cache の外になる。
        // installed の entry を外へ移さず、消さずに DeleteFailed で返す（entry は installed に残る）。
        [Test]
        public async Task JunctionTombstonePlace_DoesNotMoveInstalledOut()
        {
            await _f.InstallAsync("rold", new string('o', 600));
            await _f.InjectAsync(CacheDamage.T6BrokenReceipt);
            var outside = Outside();
            var tombstones = Path.Combine(_f.CacheRoot, "tombstone");
            if (Directory.Exists(tombstones)) Directory.Delete(tombstones, true);
            _f.Junction(tombstones, outside);
            var store = _f.Store();
            var move = store.MoveDirectory;
            var moved = new List<string>();
            store.MoveDirectory = (source, destination) => { moved.Add(source + " -> " + destination); move(source, destination); };

            IReadOnlyList<ContentDeleteResult> results;
            try { results = store.Evict(0); }
            catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.BudgetUnsatisfied)
            { results = (ContentDeleteResult[])ex.Data["DeletionResults"]!; }

            Assert.That(moved, Is.Empty, "installed の entry を junction の先へ移さない");
            Assert.That(Foreign(outside), Is.Empty);
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Damaged, "rold" }));
            Assert.That(results.Where(x => x.Area == ContentCacheArea.Installed).Select(x => (x.Key, x.Status)).OrderBy(x => x.Key, StringComparer.Ordinal),
                Is.EqualTo(new[] { (F.Damaged, ContentDeleteStatus.DeleteFailed), ("rold", ContentDeleteStatus.DeleteFailed) }));
        }

        // 写しの削除の境界（外部レビューの補足）: 最後の単位の追い出しが同じ transaction で消す写しも、片付けの (4) と同じ削除の前の安全の確認を通す。
        // 単位の記録の写しの directory が junction なら、その先を消さず、link も自動では消さない。普通の索引の写しは今どおり消える。
        [Test]
        public async Task CopiesBehindAJunction_AreNotDeletedWithTheLastUnit()
        {
            var unit = F.UnitRevision + ContentRevisionIndex.UnitSeparator + "a";
            await _f.InstallAsync(unit);
            var copy = Path.Combine(_f.CacheRoot, "indexes", F.Set, F.UnitRevision + ".json");
            F.Write(copy, "index copy");
            var outside = Outside();
            var records = Path.Combine(_f.CacheRoot, "indexes", F.Set, F.UnitRevision + ".units");
            _f.Junction(records, outside);

            try { _f.Store().Evict(0); }
            catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.BudgetUnsatisfied) { }

            Assert.That(_f.InstalledNames(), Is.Empty, "前提: 最後の単位は追い出された");
            Assert.That(File.Exists(Path.Combine(outside, Sentinel)), Is.True, "写しの junction の先を消さない");
            Assert.That(Directory.Exists(records), Is.True, "reparse point の写しは自動では消さない");
            Assert.That(File.Exists(copy), Is.False, "普通の索引の写しは最後の単位と一緒に消える");
        }

        private string Outside()
        {
            var outside = Path.Combine(_f.Root, "outside");
            F.Write(Path.Combine(outside, Sentinel), "sentinel");
            return outside;
        }

        private static string[] Foreign(string outside)
            => Directory.GetFileSystemEntries(outside).Select(Path.GetFileName).Where(x => x != Sentinel).ToArray()!;
    }
}
