#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using F = OneStarMaker.Tests.BuildContent.Distribution.ContentCacheFixture;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 自動の片付け（sweep）と、壊れた・半端な cache での関係の無い取得（HANDOFF S4-3c-2 の AC1・AC3・AC4・AC5 (b)・AC7・AC10・AC14・AC15）。
    /// どの case にも、壊れていない・lease の無い・今回の取得と関係の無い正常な entry（<see cref="F.Healthy"/>）を置き、その bytes が変わらないことを
    /// 正常の対照にする（消しすぎる実装を落とす）。
    /// </summary>
    public sealed class ContentCacheSweepTests
    {
        private F _f = null!;

        [SetUp] public void SetUp() => _f = new F();
        [TearDown] public void TearDown() => _f.Dispose();

        private static readonly CacheDamage[] All = Enum.GetValues(typeof(CacheDamage)).Cast<CacheDamage>().ToArray();
        private static readonly CacheDamage[] Swept = All.Where(x => x is not (CacheDamage.T8MissingContentFile or CacheDamage.T9ChangedContentFile)).ToArray();

        // AC1: どの壊れでも、関係の無い revision の取得が Acquired（T6・T7・T11 で InstallConflict を投げない）。正常な entry は変わらない。
        [TestCaseSource(nameof(All))]
        public async Task UnrelatedAcquisition_Succeeds(CacheDamage damage)
        {
            await _f.InstallAsync(F.Healthy);
            var healthy = _f.Snapshot(F.Healthy);
            await _f.InjectAsync(damage);
            _f.Publish(F.Unrelated, new string('n', 400));

            var result = await _f.AcquireAsync(F.Unrelated);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_f.Snapshot(F.Healthy), Is.EqualTo(healthy));
        }

        // AC3: 1 回の sweep の後にごみが残らない。期待は fixture が file system を歩いて数え、製品の値と file system の両方で確かめる。
        [TestCaseSource(nameof(Swept))]
        public async Task OneSweep_LeavesNoGarbage(CacheDamage damage)
        {
            await _f.InstallAsync(F.Healthy);
            var healthy = _f.Snapshot(F.Healthy);
            var healthyBytes = F.Bytes(_f.Entry(F.Healthy));
            await _f.InjectAsync(damage);

            _f.Store().Evict(long.MaxValue);

            var snapshot = _f.Store().Inspect();
            Assert.That(snapshot.GarbageBytes, Is.Zero);
            Assert.That(snapshot.UsageComplete, Is.True);
            Assert.That(snapshot.UsedBytes, Is.EqualTo(healthyBytes));
            AssertNoGarbageOnDisk();
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));
            Assert.That(_f.Snapshot(F.Healthy), Is.EqualTo(healthy));
            if (damage == CacheDamage.T11BrokenKnownGood)
                Assert.That(File.Exists(Path.Combine(_f.CacheRoot, "control", "known-good.json")), Is.False);
        }

        private void AssertNoGarbageOnDisk()
        {
            Assert.That(_f.Children("staging"), Is.Empty);
            Assert.That(_f.Children("tombstone"), Is.Empty);
            Assert.That(_f.TemporaryFiles(), Is.Empty);
            var indexes = Path.Combine(_f.CacheRoot, "indexes", F.Set);
            Assert.That(Directory.Exists(indexes) ? Directory.GetFileSystemEntries(indexes) : Array.Empty<string>(), Is.Empty, "孤立した写し");
        }

        // AC4 (a): 削除の lease を別の process が持つ壊れた entry は DeferredBusy で残り、bytes を数え続け、lease が去れば次の sweep で片付く。
        [Test]
        public async Task HeldByAnotherProcess_IsReportedAndCountedThenSwept()
        {
            await _f.InstallAsync(F.Healthy);
            var healthyBytes = F.Bytes(_f.Entry(F.Healthy));
            var broken = new[] { "rb5", "rb6", "rb7" };
            foreach (var revision in broken) await _f.InstallAsync(revision);
            File.Delete(Path.Combine(_f.Entry("rb5"), "receipt.json"));
            File.WriteAllText(Path.Combine(_f.Entry("rb6"), "receipt.json"), "{ broken");
            _f.RewriteReceipt("rb7", x => x.revision = "rother");
            var brokenBytes = broken.Sum(x => F.Bytes(_f.Entry(x)));
            foreach (var revision in broken) _f.HoldProcessLease(revision);

            var results = _f.Store().Evict(long.MaxValue);

            Assert.That(results.Where(x => x.Area == ContentCacheArea.Installed).Select(x => (x.Key, x.Status)),
                Is.EquivalentTo(broken.Select(x => (x, ContentDeleteStatus.DeferredBusy))));
            var held = _f.Store().Inspect();
            Assert.That(held.GarbageBytes, Is.EqualTo(brokenBytes));
            Assert.That(held.UsedBytes, Is.EqualTo(healthyBytes + brokenBytes));
            Assert.That(_f.InstalledNames(), Is.EquivalentTo(broken.Append(F.Healthy)));

            _f.ReleaseHeld();
            _f.Store().Evict(long.MaxValue);
            var after = _f.Store().Inspect();
            Assert.That((after.GarbageBytes, after.UsedBytes, after.UsageComplete), Is.EqualTo((0L, healthyBytes, true)));
            AssertNoGarbageOnDisk();
        }

        // AC4 (b)(c)(d): 物理の削除の失敗（read-only の file）は DeleteFailed で残って数え続け、後の段（staging・写し・control）は片付く。
        // control の消せない一時 file は Area = Control の DeleteFailed で、取得は失敗しない。障害を外した次の sweep で AC3 の値になる。
        [Test]
        public async Task PhysicalDeleteFailure_IsCountedUntilNextSweep()
        {
            await _f.InstallAsync(F.Healthy);
            var healthyBytes = F.Bytes(_f.Entry(F.Healthy));
            var tomb = _f.Tombstone(readableMarker: true);
            F.MakeReadOnly(Path.Combine(tomb, "revision", "content", "payload.bin"));
            await _f.InstallAsync("rb5");
            File.Delete(Path.Combine(_f.Entry("rb5"), "receipt.json"));
            F.MakeReadOnly(_f.Payload("rb5"));
            var controlTemporary = Path.Combine(_f.CacheRoot, "control", "known-good.json.0123.tmp");
            F.Write(controlTemporary, "{}");
            F.MakeReadOnly(controlTemporary);
            await _f.InjectAsync(CacheDamage.T2StagingWithoutMarker);
            await _f.InjectAsync(CacheDamage.T10OrphanIndexCopy);

            var results = _f.Store().Evict(long.MaxValue);

            // 再帰の削除は read-only の file で止まるまでに他の file を物理に消すので、残りは sweep の後に file system を歩いて数える。
            Assert.That(Directory.Exists(_f.Entry("rb5")), Is.False, "rb5 は tombstone へ移った");
            var stuckBytes = F.Bytes(Path.Combine(_f.CacheRoot, "tombstone"));
            Assert.That(stuckBytes, Is.GreaterThanOrEqualTo(new FileInfo(Path.Combine(tomb, "revision", "content", "payload.bin")).Length
                + _f.OriginPayload("rb5").Length), "read-only の file は残る");

            Assert.That(results.Where(x => x.Status == ContentDeleteStatus.DeleteFailed).Select(x => x.Area),
                Is.EquivalentTo(new[] { ContentCacheArea.Tombstone, ContentCacheArea.Installed, ContentCacheArea.Control }));
            Assert.That(_f.Children("staging"), Is.Empty, "(d) 後の段の staging が片付く");
            Assert.That(Directory.GetFileSystemEntries(Path.Combine(_f.CacheRoot, "indexes", F.Set)), Is.Empty, "(d) 後の段の写しが片付く");
            var stuck = _f.Store().Inspect();
            Assert.That(stuck.GarbageBytes, Is.EqualTo(stuckBytes), "rename しただけの bytes を返した容量に数えない");
            Assert.That(stuck.UsedBytes, Is.EqualTo(healthyBytes + stuckBytes));
            _f.Publish(F.Unrelated, new string('n', 300));
            Assert.That((await _f.AcquireAsync(F.Unrelated)).State, Is.EqualTo(ContentAcquisitionState.Acquired), "(c) 取得は失敗しない");

            foreach (var file in Directory.GetFiles(_f.CacheRoot, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
            _f.Store().Evict(long.MaxValue);
            var after = _f.Store().Inspect();
            Assert.That(after.GarbageBytes, Is.Zero);
            Assert.That(after.UsedBytes, Is.EqualTo(healthyBytes + F.Bytes(_f.Entry(F.Unrelated))));
            AssertNoGarbageOnDisk();
        }

        // AC4 (d)・I7: sweep の 1 つの段が例外で失敗しても（tombstone の置き場の列挙を ACL の Deny で拒む）、後の段（写し・control）は片付き、
        // 失敗した段は結果に残る。段の中の削除の失敗（上の test）は例外にならないので、段の例外で残りの段を止める実装はこの test だけが落とす。
        [Test]
        public async Task FailedSweepStage_DoesNotStopTheLaterStages()
        {
            await _f.InstallAsync(F.Healthy);
            var healthyBytes = F.Bytes(_f.Entry(F.Healthy));
            var tomb = _f.Tombstone(readableMarker: true);
            await _f.InjectAsync(CacheDamage.T2StagingWithoutMarker);
            await _f.InjectAsync(CacheDamage.T10OrphanIndexCopy);
            await _f.InjectAsync(CacheDamage.T12LeftoverTemporaryFiles);
            var tombstones = Path.Combine(_f.CacheRoot, "tombstone");
            _f.DenyListing(tombstones);
            Assert.Catch(() => Directory.GetFileSystemEntries(tombstones), "前提: tombstone の置き場を列挙できない");

            var results = _f.Store().Evict(long.MaxValue);

            Assert.That(results.Where(x => x.Area == ContentCacheArea.Tombstone).Select(x => (x.Status, x.Key)),
                Is.EqualTo(new[] { (ContentDeleteStatus.DeleteFailed, nameof(ContentCacheArea.Tombstone)) }), "失敗した段が結果に残る");
            Assert.That(_f.Children("staging"), Is.Empty, "前の段の staging が片付く");
            Assert.That(Directory.GetFileSystemEntries(Path.Combine(_f.CacheRoot, "indexes", F.Set)), Is.Empty, "後の段の写しと一時 file が片付く");
            Assert.That(Directory.GetFiles(Path.Combine(_f.CacheRoot, "control"), "*.tmp"), Is.Empty, "後の段の control の一時 file が片付く");
            Assert.That(_f.Store().Inspect().UsageComplete, Is.False, "列挙できない tombstone を 0 bytes と数えない");
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));

            _f.RemoveDenies();
            Assert.That(Directory.Exists(tomb), Is.True, "失敗した段の tombstone は次の sweep まで残る");
            _f.Store().Evict(long.MaxValue);
            var after = _f.Store().Inspect();
            Assert.That((after.GarbageBytes, after.UsedBytes, after.UsageComplete), Is.EqualTo((0L, healthyBytes, true)));
            AssertNoGarbageOnDisk();
        }

        // AC5 (b): 隔離の削除の lease を取った直後に receipt を正しい物へ書き戻すと、lease の下の判定のやり直しで隔離されない。
        [Test]
        public async Task JudgementChangedUnderLease_IsNotQuarantined()
        {
            await _f.InstallAsync(F.Damaged);
            var receiptPath = Path.Combine(_f.Entry(F.Damaged), "receipt.json");
            var good = File.ReadAllBytes(receiptPath);
            File.WriteAllText(receiptPath, "{ broken");
            var store = _f.Store();
            store.QuarantineLeaseAcquired = _ => File.WriteAllBytes(receiptPath, good);

            var results = store.Evict(long.MaxValue);

            Assert.That(results.Single(x => x.Area == ContentCacheArea.Installed).Status, Is.EqualTo(ContentDeleteStatus.Undetermined));
            Assert.That(File.ReadAllBytes(receiptPath), Is.EqualTo(good));
            Assert.DoesNotThrow(() => _f.Store().ValidateInstalled(_f.Entry(F.Damaged), _f.Digest(F.Damaged), F.Set, F.Damaged, F.Target));
        }

        // AC7 (a): 有効な entry の receipt・transport・content の file を排他で開いたままでも、sweep・取得・Verify はその entry を消さない。
        [Test]
        public async Task TransientReadFailure_KeepsTheEntry([Values("receipt.json", "transport.json", "content/payload.bin")] string file)
        {
            await _f.InstallAsync(F.Damaged);
            var before = _f.Snapshot(F.Damaged);
            using (_f.Lock(Path.Combine(_f.Entry(F.Damaged), file)))
            {
                _f.Store().Evict(long.MaxValue);
                var acquired = await _f.AcquireAsync(F.Damaged);
                Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), acquired.Reason);
                Assert.That(acquired.Repaired, Is.False);
                var verified = _f.Store().Verify(default);
                Assert.That(verified.Single().Status, Is.EqualTo(ContentVerifyStatus.Undetermined), verified.Single().Reason);
                Assert.That(Directory.Exists(_f.Entry(F.Damaged)), Is.True);
            }
            Assert.That(_f.Snapshot(F.Damaged), Is.EqualTo(before));
        }

        // AC7 (b): content の下に junction（reparse point）を置いた entry も残り、判定は Undetermined。
        [Test]
        public async Task ReparsePoint_KeepsTheEntry()
        {
            await _f.InstallAsync(F.Damaged);
            var outside = Path.Combine(_f.Root, "outside");
            F.Write(Path.Combine(outside, "sentinel.bin"), "sentinel");
            _f.Junction(Path.Combine(_f.Entry(F.Damaged), "content", "link"), outside);

            _f.Store().Evict(long.MaxValue);
            var acquired = await _f.AcquireAsync(F.Damaged);
            var verified = _f.Store().Verify(default);

            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), acquired.Reason);
            Assert.That(verified.Single().Status, Is.EqualTo(ContentVerifyStatus.Undetermined), verified.Single().Reason);
            Assert.That(Directory.Exists(_f.Entry(F.Damaged)), Is.True);
            Assert.That(File.Exists(Path.Combine(outside, "sentinel.bin")), Is.True);
        }

        // AC7 (c): 別の版の receipt（version 2・別の target）と manifest（別の unityVersion、receipt と自己一致）の entry、control の未知の file は、
        // sweep・取得・Verify で残り（entry は Foreign）、Clear では entry が消える。
        [Test]
        public async Task ForeignReceipt_KeepsTheEntryUntilClear()
        {
            foreach (var revision in new[] { "rv2", "rtg", "ruv" }) await _f.InstallAsync(revision);
            _f.RewriteReceipt("rv2", x => x.version = 2);
            _f.RewriteReceipt("rtg", x => x.target = "Android-Player");
            var foreignDigest = _f.MakeForeignManifest("ruv");
            var unknown = Path.Combine(_f.CacheRoot, "control", "future.dat");
            F.Write(unknown, "future");

            _f.Store().Evict(long.MaxValue);
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { "rtg", "ruv", "rv2" }));
            Assert.That(_f.Store().Inspect().ForeignPaths.Select(Path.GetFileName), Is.EquivalentTo(new[] { "rtg", "rv2" }));
            foreach (var revision in new[] { "rv2", "rtg" })
                Assert.That((await _f.AcquireAsync(revision)).State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure));
            var pinnedForeign = await ContentAcquisition.AcquireAsync(new ContentAcquisitionRequest(F.Set, F.Target, OriginFixture.UnityVersion, 2,
                1024 * 1024, new ContentPin("ruv", foreignDigest)), _f.Origins(), _f.Store(), default);
            Assert.That(pinnedForeign.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), pinnedForeign.Reason);
            var verified = _f.Store().Verify(default);
            Assert.That(verified.Select(x => x.Status), Is.All.EqualTo(ContentVerifyStatus.Foreign));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { "rtg", "ruv", "rv2" }));
            Assert.That(File.Exists(unknown), Is.True);

            var cleared = _f.Store().Clear(default);
            Assert.That(cleared.Where(x => x.Area == ContentCacheArea.Installed).Select(x => x.Status), Is.All.EqualTo(ContentDeleteStatus.Deleted));
            Assert.That(_f.InstalledNames(), Is.Empty);
        }

        // AC7 (d): 別の entry の content の下に junction がある cache で、Inspect は投げずに使用量が測れ（junction は辿らず 0）、関係の無い取得が通る。
        [Test]
        public async Task OtherEntryJunction_IsNotFollowedAndUsageIsComplete()
        {
            await _f.InstallAsync(F.Healthy);
            await _f.InstallAsync(F.Damaged);
            var outside = Path.Combine(_f.Root, "outside");
            F.Write(Path.Combine(outside, "sentinel.bin"), new string('x', 5000));
            _f.Junction(Path.Combine(_f.Entry(F.Damaged), "content", "link"), outside);
            var expected = F.Bytes(Path.Combine(_f.CacheRoot, "installed"));

            var snapshot = _f.Store().Inspect();

            Assert.That(snapshot.UsageComplete, Is.True);
            Assert.That(snapshot.UsedBytes, Is.EqualTo(expected));
            _f.Publish(F.Unrelated, new string('n', 300));
            Assert.That((await _f.AcquireAsync(F.Unrelated)).State, Is.EqualTo(ContentAcquisitionState.Acquired));
        }

        // AC7 (d): 通常の追い出しが要る予算で、junction を含む entry は消さずに飛ばす。他に安全な候補があればそれを回収して Acquired、
        // 無ければ何も消さずに BudgetUnsatisfied（取得は ArrivalFailure）。junction の先の sentinel は残る。
        [Test]
        public async Task JunctionEntry_IsNeverAnEvictionCandidate([Values] bool safeCandidate)
        {
            await _f.InstallAsync(F.Damaged, new string('a', 600));
            if (safeCandidate) await _f.InstallAsync("rold", new string('o', 600));
            var outside = Path.Combine(_f.Root, "outside");
            F.Write(Path.Combine(outside, "sentinel.bin"), "sentinel");
            _f.Junction(Path.Combine(_f.Entry(F.Damaged), "content", "link"), outside);
            _f.Publish(F.Unrelated, new string('n', 600));
            var budget = _f.Store().Inspect().UsedBytes + 100;

            var result = await _f.AcquireAsync(F.Unrelated, budget);

            Assert.That(Directory.Exists(_f.Entry(F.Damaged)), Is.True);
            Assert.That(File.Exists(Path.Combine(outside, "sentinel.bin")), Is.True);
            Assert.That(_f.Store().Inspect().LastSweep!.Results.Where(x => x.Key == F.Damaged).Select(x => x.Status),
                Is.EqualTo(new[] { ContentDeleteStatus.Undetermined }));
            if (safeCandidate)
            {
                Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
                Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Damaged, F.Unrelated }));
            }
            else
            {
                Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), result.Reason);
                StringAssert.Contains("BudgetUnsatisfied", string.Join("\n", result.Attempts.Select(x => x.Reason)));
                Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Damaged }));
            }
        }

        // AC7 (d): 別の entry の directory の列挙を拒む cache で、Inspect は投げずに UsageComplete が偽。既に在る正常な entry の取得は
        // AlreadyInstalled、新しい revision の取得は UsageUnknown で失敗し（ArrivalFailure）、先読みも何も消さずに失敗する。
        [Test]
        public async Task OtherEntryUnlistable_UsageUnknownBlocksOnlyNewReservations()
        {
            await _f.InstallAsync(F.Healthy);
            await _f.InstallAsync(F.Damaged);
            _f.DenyListing(Path.Combine(_f.Entry(F.Damaged), "content"));
            _f.Publish(F.Unrelated, new string('n', 300));
            _f.Publish("rpre", new string('q', 300));
            var installed = _f.InstalledNames();

            var snapshot = _f.Store().Inspect();
            var reuse = await _f.AcquireAsync(F.Healthy);
            var fresh = await _f.AcquireAsync(F.Unrelated);
            var prefetch = await _f.AcquireAsync("rpre", evict: false);

            Assert.That(snapshot.UsageComplete, Is.False);
            Assert.That(reuse.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), reuse.Reason);
            Assert.That(fresh.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), fresh.Reason);
            StringAssert.Contains("UsageUnknown", string.Join("\n", fresh.Attempts.Select(x => x.Reason)));
            Assert.That(prefetch.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), prefetch.Reason);
            Assert.That(_f.InstalledNames(), Is.EqualTo(installed));
        }

        // AC10: 切れ目（install・削除・写しの書き込みのどこで落ちたか）ごとの disk の状態を fixture で作り、次の sweep で AC3 の値に寄る。
        [TestCase("StagingDirectoryOnly")]
        [TestCase("StagingMarkerOnly")]
        [TestCase("StagingMarkerAndPartialFile")]
        [TestCase("StagingThroughReceipt")]
        [TestCase("TombstoneDirectoryOnly")]
        [TestCase("TombstoneMarkerOnly")]
        [TestCase("TombstoneMarkerAndPayload")]
        [TestCase("TombstonePartialPayload")]
        [TestCase("TombstoneMarkerLeft")]
        [TestCase("IndexTemporaryOnly")]
        [TestCase("IndexTemporaryAndOldCopy")]
        [TestCase("CopiesAfterLastUnitEvicted")]
        [TestCase("KnownGoodTemporary")]
        [TestCase("RenameFailedDuringQuarantine")]
        public async Task CrashCut_IsConvergedByNextSweep(string cut)
        {
            await _f.InstallAsync(F.Healthy);
            var healthyBytes = F.Bytes(_f.Entry(F.Healthy));
            var staging = Path.Combine(_f.CacheRoot, "staging", Guid.NewGuid().ToString("N"));
            var tomb = Path.Combine(_f.CacheRoot, "tombstone", Guid.NewGuid().ToString("N"));
            var marker = "{\"version\":1,\"cacheRoot\":\"" + _f.CacheRoot.Replace("\\", "\\\\") + "\",\"stagingRoot\":\"" + staging.Replace("\\", "\\\\")
                         + "\",\"contentSet\":\"set\",\"revision\":\"" + F.Damaged + "\"}";
            switch (cut)
            {
                case "StagingDirectoryOnly": Directory.CreateDirectory(staging); break;
                case "StagingMarkerOnly": F.Write(Path.Combine(staging, "staging-owner.json"), marker); break;
                case "StagingMarkerAndPartialFile":
                    F.Write(Path.Combine(staging, "staging-owner.json"), marker);
                    F.Write(Path.Combine(staging, "content", "payload.bin"), "par");
                    break;
                case "StagingThroughReceipt":
                    // receipt まで書いた staging を完成した entry と読まない（公開点は rename だけ）。
                    await _f.InstallAsync(F.Damaged);
                    Directory.Move(_f.Entry(F.Damaged), staging);
                    break;
                case "TombstoneDirectoryOnly": Directory.CreateDirectory(tomb); break;
                case "TombstoneMarkerOnly":
                    // 印を書いた後・rename の前（payload はまだ無い）。
                    Directory.Delete(Path.Combine(_f.Tombstone(true), "revision"), true);
                    break;
                case "TombstoneMarkerAndPayload": _f.Tombstone(true); break;
                case "TombstonePartialPayload":
                    File.Delete(Path.Combine(_f.Tombstone(true), "revision", "content", "payload.bin"));
                    break;
                case "TombstoneMarkerLeft":
                    // payload の削除の後・印の削除の前。印が壊れて読めない時も lease 無しで消える。
                    Directory.Delete(Path.Combine(_f.Tombstone(false), "revision"), true);
                    break;
                case "IndexTemporaryOnly":
                    F.Write(Path.Combine(_f.CacheRoot, "indexes", F.Set, "ru.json.1.tmp"), "tmp");
                    break;
                case "IndexTemporaryAndOldCopy":
                    F.Write(Path.Combine(_f.CacheRoot, "indexes", F.Set, "ru.json.1.tmp"), "tmp");
                    F.Write(Path.Combine(_f.CacheRoot, "indexes", F.Set, "ru.json"), "old copy");
                    break;
                case "CopiesAfterLastUnitEvicted":
                    await _f.InjectAsync(CacheDamage.T10OrphanIndexCopy);
                    F.Write(Path.Combine(_f.CacheRoot, "indexes", F.Set, "ru.units", "u2.json.2.tmp"), "tmp");
                    break;
                case "KnownGoodTemporary":
                    F.Write(Path.Combine(_f.CacheRoot, "control", "known-good.json.3.tmp"), "{}");
                    break;
                case "RenameFailedDuringQuarantine":
                {
                    await _f.InstallAsync(F.Damaged);
                    File.WriteAllText(Path.Combine(_f.Entry(F.Damaged), "receipt.json"), "{ broken");
                    var failing = _f.Store();
                    failing.MoveDirectory = (_, _) => throw new IOException("fixture rename failure");
                    var first = failing.Evict(long.MaxValue);
                    Assert.That(first.Single(x => x.Area == ContentCacheArea.Installed).Status, Is.EqualTo(ContentDeleteStatus.DeleteFailed));
                    Assert.That(_f.Children("tombstone"), Is.Not.Empty, "rename の前に作った tombstone の印が残る");
                    break;
                }
                default: throw new ArgumentOutOfRangeException(nameof(cut));
            }

            _f.Store().Evict(long.MaxValue);

            var snapshot = _f.Store().Inspect();
            Assert.That((snapshot.GarbageBytes, snapshot.UsedBytes, snapshot.UsageComplete), Is.EqualTo((0L, healthyBytes, true)));
            AssertNoGarbageOnDisk();
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));
            _f.Publish(F.Unrelated, new string('n', 300));
            Assert.That((await _f.AcquireAsync(F.Unrelated)).State, Is.EqualTo(ContentAcquisitionState.Acquired));
        }

        // AC14: 片付けを走らせた操作の後の LastSweep。壊れた記録は書き直し、書けない記録でも sweep と取得は失敗しない。
        [Test]
        public async Task LastSweep_IsRecordedAndNeverFailsTheOperation()
        {
            await _f.InjectAsync(CacheDamage.T2StagingWithoutMarker);
            await _f.InjectAsync(CacheDamage.T12LeftoverTemporaryFiles);
            var before = DateTime.UtcNow;
            var results = _f.Store().Evict(long.MaxValue);
            var after = DateTime.UtcNow;

            var record = _f.Store().Inspect().LastSweep!;
            Assert.That(record.Utc, Is.InRange(before, after));
            Assert.That(record.Results.Count, Is.EqualTo(results.Count));
            Assert.That(results.Count, Is.GreaterThan(0));

            var path = Path.Combine(_f.CacheRoot, "control", "last-sweep.json");
            File.WriteAllText(path, "{ broken");
            Assert.That(_f.Store().Inspect().LastSweep, Is.Null);
            var rewritten = DateTime.UtcNow;
            _f.Store().Evict(long.MaxValue);
            Assert.That(_f.Store().Inspect().LastSweep!.Utc, Is.GreaterThanOrEqualTo(rewritten));

            F.MakeReadOnly(path);
            Assert.DoesNotThrow(() => _f.Store().Evict(long.MaxValue));
            _f.Publish(F.Unrelated, new string('n', 300));
            Assert.That((await _f.AcquireAsync(F.Unrelated)).State, Is.EqualTo(ContentAcquisitionState.Acquired));
        }

        // AC15 (a)(b): 有効な known-good.json を排他で開いたまま（保護の意思が読めない）、予算を超える取得は正常な entry を 1 つも消さずに
        // BudgetUnsatisfied で終わり（ごみは片付く）、空き容量に入る取得は Acquired。
        [Test]
        public async Task UnreadableKnownGood_ProtectsEveryValidEntry()
        {
            await _f.InstallAsync("ra", new string('a', 600));
            await _f.InstallAsync("rb", new string('b', 600));
            var store = _f.Store();
            store.MarkKnownGood(store.ValidateInstalled(_f.Entry("ra"), _f.Digest("ra"), F.Set, "ra", F.Target));
            await _f.InjectAsync(CacheDamage.T2StagingWithoutMarker);
            _f.Publish("rbig", new string('g', 600));
            _f.Publish("rsmall", new string('s', 10));
            var used = F.Bytes(Path.Combine(_f.CacheRoot, "installed"));

            using (_f.Lock(Path.Combine(_f.CacheRoot, "control", "known-good.json")))
            {
                var big = await _f.AcquireAsync("rbig", used + 100);
                Assert.That(big.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), big.Reason);
                StringAssert.Contains("BudgetUnsatisfied", string.Join("\n", big.Attempts.Select(x => x.Reason)));
                Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { "ra", "rb" }));
                Assert.That(_f.Children("staging"), Is.Empty, "ごみは片付く");

                var small = await _f.AcquireAsync("rsmall", used + 2000);
                Assert.That(small.State, Is.EqualTo(ContentAcquisitionState.Acquired), small.Reason);
                Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { "ra", "rb", "rsmall" }));
            }
        }

        // AC15 (c)(d): 読めない・別の版の known-good.json を MarkKnownGood は上書きしない。確定した破損は sweep の (5) が消し、MarkKnownGood は書ける。
        [Test]
        public async Task UnreadableKnownGood_IsNotOverwrittenByMarkKnownGood()
        {
            await _f.InstallAsync("ra");
            var store = _f.Store();
            var install = store.ValidateInstalled(_f.Entry("ra"), _f.Digest("ra"), F.Set, "ra", F.Target);
            store.MarkKnownGood(install);
            var path = Path.Combine(_f.CacheRoot, "control", "known-good.json");
            var original = File.ReadAllBytes(path);
            using (_f.Lock(path))
                Assert.That(Assert.Throws<ContentDeliveryException>(() => store.MarkKnownGood(install))!.Code, Is.EqualTo(ContentDeliveryFailureCode.InstallConflict));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));

            F.Write(path, "{\"version\":2,\"items\":[]}");
            var future = File.ReadAllBytes(path);
            Assert.Throws<ContentDeliveryException>(() => store.MarkKnownGood(install));
            _f.Store().Evict(long.MaxValue);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(future), "別の版の記録は sweep も消さない");

            F.Write(path, "{ broken");
            _f.Store().Evict(long.MaxValue);
            Assert.That(File.Exists(path), Is.False);
            Assert.DoesNotThrow(() => store.MarkKnownGood(install));
            Assert.That(File.Exists(path), Is.True);
        }

        // AC15 (a)(c)、独立レビュー IR1-1: 在るが File.Exists に見えない known-good.json（file の属性と中身の読みを拒み、親の列挙も拒む）を、
        // 記録なし（空の保護）と読まない。予算を超える取得は正常な entry を 1 つも消さずに BudgetUnsatisfied、MarkKnownGood は書き換えずに失敗する。
        [Test]
        public async Task HiddenKnownGood_ProtectsEveryValidEntryAndIsNotOverwritten()
        {
            await _f.InstallAsync("ra", new string('a', 600));
            await _f.InstallAsync("rb", new string('b', 600));
            var store = _f.Store();
            var install = store.ValidateInstalled(_f.Entry("ra"), _f.Digest("ra"), F.Set, "ra", F.Target);
            store.MarkKnownGood(install);
            var control = Path.Combine(_f.CacheRoot, "control");
            var path = Path.Combine(control, "known-good.json");
            var original = File.ReadAllBytes(path);
            _f.Publish("rbig", new string('g', 600));
            var used = F.Bytes(Path.Combine(_f.CacheRoot, "installed"));

            _f.Deny(path, "RD,RA");
            _f.DenyListing(control);
            Assert.That(File.Exists(path), Is.False, "前提: File.Exists が在る記録を見ない");

            var big = await _f.AcquireAsync("rbig", used + 100);
            Assert.That(big.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), big.Reason);
            StringAssert.Contains("BudgetUnsatisfied", string.Join("\n", big.Attempts.Select(x => x.Reason)));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { "ra", "rb" }));
            Assert.That(Assert.Throws<ContentDeliveryException>(() => store.MarkKnownGood(install))!.Code,
                Is.EqualTo(ContentDeliveryFailureCode.InstallConflict));

            _f.RemoveDenies();
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));
        }

        // AC7 (e)、独立レビュー IR1-2: 表に無い型の例外（receipt の読みから包まれずに上がる InvalidOperationException）は、その entry の判定に
        // 留まり判定できないになる。Inspect は投げずに UnverifiedPaths に入れ、sweep は消さず、関係の無い取得は Acquired、その revision の取得は
        // 修理せずに ArrivalFailure、Verify はその entry を Undetermined・他を Valid で返す。
        [Test]
        public async Task UnknownFailureType_StaysInTheEntryJudgement()
        {
            await _f.InstallAsync(F.Healthy);
            await _f.InstallAsync(F.Damaged);
            var healthy = _f.Snapshot(F.Healthy);
            var damaged = _f.Snapshot(F.Damaged);
            _f.Publish(F.Unrelated, new string('n', 300));
            var receipt = Path.Combine("installed", F.Set, F.Damaged, "receipt.json");
            ContentDeliveryFiles.ReadJsonObserved = path =>
            {
                if (path.EndsWith(receipt, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("injected unknown failure");
            };
            try
            {
                var snapshot = _f.Store().Inspect();
                Assert.That(snapshot.UnverifiedPaths.Select(x => Path.GetFullPath(x)), Has.Member(Path.GetFullPath(_f.Entry(F.Damaged))));
                Assert.That(snapshot.CorruptPaths, Is.Empty);

                var swept = _f.Store().Evict(long.MaxValue);
                Assert.That(swept.Where(x => x.Area == ContentCacheArea.Installed), Is.Empty);

                var unrelated = await _f.AcquireAsync(F.Unrelated);
                Assert.That(unrelated.State, Is.EqualTo(ContentAcquisitionState.Acquired), unrelated.Reason);
                var target = await _f.AcquireAsync(F.Damaged);
                Assert.That(target.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), target.Reason);
                Assert.That(target.Repaired, Is.False);

                var verified = _f.Store().Verify(default);
                Assert.That(verified.Single(x => x.Revision == F.Damaged).Status, Is.EqualTo(ContentVerifyStatus.Undetermined));
                Assert.That(verified.Single(x => x.Revision == F.Healthy).Status, Is.EqualTo(ContentVerifyStatus.Valid));
            }
            finally { ContentDeliveryFiles.ReadJsonObserved = null; }
            Assert.That(_f.Snapshot(F.Damaged), Is.EqualTo(damaged));
            Assert.That(_f.Snapshot(F.Healthy), Is.EqualTo(healthy));
        }

        // AC7 (e)、独立レビュー IR1-2 の続き: 全 hash の段（verifier の木の検証）から包まれずに上がる型の例外も、Verify と取得の到着点の判定に留まる。
        [Test]
        public async Task UnknownFailureTypeInTheTree_IsUndetermined()
        {
            await _f.InstallAsync(F.Damaged);
            var before = _f.Snapshot(F.Damaged);
            ContentDeliveryFiles.VerifyTreeObserved = () => throw new InvalidOperationException("injected unknown failure");
            try
            {
                var verified = _f.Store().Verify(default);
                Assert.That(verified.Single().Status, Is.EqualTo(ContentVerifyStatus.Undetermined), verified.Single().Reason);
                var target = await _f.AcquireAsync(F.Damaged);
                Assert.That(target.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), target.Reason);
                Assert.That(target.Repaired, Is.False);
            }
            finally { ContentDeliveryFiles.VerifyTreeObserved = null; }
            Assert.That(_f.Snapshot(F.Damaged), Is.EqualTo(before));
        }
    }
}
