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
        [TearDown]
        public void TearDown()
        {
            ContentCacheStore.MeasureListed = null;
            _f.Dispose();
        }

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

        // ─── 列挙の値の走査（HANDOFF S4-3c-4 の AC4・AC5） ───

        // AC4: 4 つの置き場の中の junction は、その link 自身を 0 と数え、先の bytes を数えない（再帰の指定で先へ進む実装を落とす）。
        [Test]
        public async Task JunctionInsideTheCache_IsNotCounted([Values("installed", "staging", "tombstone", "indexes")] string place)
        {
            await _f.InstallAsync(F.Healthy);
            var before = _f.Store().Inspect();
            var outside = Outside();
            F.Write(Path.Combine(outside, "big.bin"), new string('x', 1024 * 1024));
            Directory.CreateDirectory(Path.Combine(_f.CacheRoot, place));
            _f.Junction(Path.Combine(_f.CacheRoot, place, "jx"), outside);

            var after = _f.Store().Inspect();

            Assert.That(after.UsedBytes, Is.EqualTo(before.UsedBytes), "junction の先の 1 MiB を数えない");
            Assert.That(after.UsageComplete, Is.True);
        }

        // AC4: content の中の directory の junction と file の symlink（中身は同じ bytes）を、検証は reparse point として拒む。
        [Test]
        public async Task ReparseInsideContent_FailsVerifyTree([Values("directoryJunction", "fileSymlink")] string kind)
        {
            _f.PublishFiles("rlink", new[] { ("payload.bin", Bytes(300, 1)), ("sub/x.bin", Bytes(200, 2)) });
            var acquired = await _f.AcquireAsync("rlink");
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            Assert.DoesNotThrow(() => _f.VerifyEntry("rlink"));
            var content = Path.Combine(_f.Entry("rlink"), "content");
            var outside = Path.Combine(_f.Root, "linked");
            Directory.CreateDirectory(outside);
            string link;
            if (kind == "directoryJunction")
            {
                link = Path.Combine(content, "sub");
                Directory.Move(link, Path.Combine(outside, "sub"));
                _f.Junction(link, Path.Combine(outside, "sub"));
            }
            else
            {
                link = Path.Combine(content, "payload.bin");
                File.Move(link, Path.Combine(outside, "payload.bin"));
                _f.FileSymlink(link, Path.Combine(outside, "payload.bin"));
            }
            Assert.That(File.GetAttributes(link) & FileAttributes.ReparsePoint, Is.EqualTo(FileAttributes.ReparsePoint), "前提: link を作った");

            var error = Assert.Throws<ContentDeliveryException>(() => _f.VerifyEntry("rlink"));
            Assert.That(Chain(error!).OfType<ContentReparsePointException>(), Is.Not.Empty, error!.ToString());
        }

        // AC4（G3）: manifest が大小文字だけ違う directory の区切りを持つ entry（disk の上は同じ directory）は、入り、検証を通る。
        [Test]
        public async Task CaseOnlyDifferentDirectories_Verify()
        {
            _f.PublishFiles("rcase", new[] { ("Data/a.bin", Bytes(120, 3)), ("data/b.bin", Bytes(80, 4)) });
            var acquired = await _f.AcquireAsync("rcase");
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            Assert.DoesNotThrow(() => _f.VerifyEntry("rcase"));
        }

        // AC4・I1（発見 C の B-1）: 大小文字を区別する directory の上で、manifest の file の隣に大小文字だけ違う file（manifest に無い
        // bytes）が在る entry は、列挙が同じ path（大小文字を区別しない）を 2 度返すので、file の集合の不一致で検証に落ちる。
        [Test]
        public async Task CaseOnlyDuplicateFile_FailsVerifyTree()
        {
            _f.PublishFiles("rdup", new[] { ("payload.bin", Bytes(150, 8)) });
            var acquired = await _f.AcquireAsync("rdup");
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            var content = Path.Combine(_f.Entry("rdup"), "content");
            // 属性は空の directory に付けてから file を移し、名前を content に戻す（名前を変えても属性は残る）。
            var sensitive = content + ".case";
            Directory.CreateDirectory(sensitive);
            _f.CaseSensitive(sensitive);
            File.Move(Path.Combine(content, "payload.bin"), Path.Combine(sensitive, "payload.bin"));
            Directory.Delete(content);
            Directory.Move(sensitive, content);
            Assert.DoesNotThrow(() => _f.VerifyEntry("rdup"), "前提: manifest どおりの中身なら、大小文字を区別する directory でも通る");
            File.WriteAllBytes(Path.Combine(content, "PAYLOAD.BIN"), Bytes(150, 9));
            Assert.That(Directory.GetFiles(content).Length, Is.EqualTo(2), "前提: 大小文字だけ違う 2 つの file が並ぶ");

            var error = Assert.Throws<ContentDeliveryException>(() => _f.VerifyEntry("rdup"));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch), error.ToString());
        }

        // AC5: 正常な cache（入れ子・空の directory を含む）の使用量は、item ごとに属性と大きさを問い直す歩き方の合計と bytes まで一致する。
        [Test]
        public async Task Measure_EqualsTheItemByItemWalk()
        {
            await _f.InstallAsync(F.Healthy);
            _f.PublishFiles("rnest", new[] { ("a/b/c.bin", Bytes(700, 5)), ("a/d.bin", Bytes(50, 6)), ("e.bin", Bytes(1, 7)) });
            var acquired = await _f.AcquireAsync("rnest");
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            Directory.CreateDirectory(Path.Combine(_f.CacheRoot, "staging", "empty", "inner"));
            F.Write(Path.Combine(_f.CacheRoot, "staging", "s1", "deep", "f.bin"), new string('s', 333));
            _f.Tombstone(readableMarker: true);
            await _f.InjectAsync(CacheDamage.T10OrphanIndexCopy);
            var expected = new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x => F.Bytes(Path.Combine(_f.CacheRoot, x)));

            var snapshot = _f.Store().Inspect();

            Assert.That(snapshot.UsedBytes, Is.EqualTo(expected));
            Assert.That(snapshot.UsageComplete, Is.True);
        }

        // AC5（I4 の境界）: 列挙の後、値を使う前に消えた file は、その回の値に列挙の時の大きさで入る（投げず、Complete を偽にしない）。
        [Test]
        public async Task FileVanishingAfterEnumeration_IsCountedAtTheListingSize()
        {
            await _f.InstallAsync(F.Healthy);
            var content = Path.GetFullPath(Path.Combine(_f.Entry(F.Healthy), "content"));
            var listed = F.Bytes(_f.Entry(F.Healthy));
            var deleted = false;
            ContentCacheStore.MeasureListed = directory =>
            {
                if (deleted || !string.Equals(directory.TrimEnd(Path.DirectorySeparatorChar), content, StringComparison.OrdinalIgnoreCase)) return;
                File.Delete(_f.Payload(F.Healthy));
                deleted = true;
            };

            var snapshot = _f.Store().Inspect();
            ContentCacheStore.MeasureListed = null;

            Assert.That((deleted, File.Exists(_f.Payload(F.Healthy))), Is.EqualTo((true, false)), "前提: 列挙の後に本物の file system で消した");
            Assert.That(snapshot.Entries.Single(x => x.Revision == F.Healthy).Bytes, Is.EqualTo(listed), "列挙の時の大きさで数える");
            Assert.That(snapshot.UsageComplete, Is.True, "境界の通りの値で、使用量を不明にしない");
        }

        private static byte[] Bytes(int length, int seed)
        {
            var bytes = new byte[length];
            new Random(seed).NextBytes(bytes);
            return bytes;
        }

        private static IEnumerable<Exception> Chain(Exception error)
        {
            for (var item = error; item != null; item = item.InnerException) yield return item;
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
