#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using F = OneStarMaker.Tests.BuildContent.Distribution.ContentCacheFixture;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 取得の中の修理と、再利用の検証（HANDOFF S4-3c-2 の AC2・AC5 (c)・AC6・AC8・AC9 の store の側）。
    /// 壊れた revision は利用者の操作なしに 1 回の取得で取り直され、identity の衝突と先読みは installed を変えない。
    /// </summary>
    public sealed class ContentCacheRepairTests
    {
        private F _f = null!;

        [SetUp] public void SetUp() => _f = new F();
        [TearDown] public void TearDown()
        {
            ContentDeliveryFiles.VerifyTreeObserved = null;
            _f.Dispose();
        }

        private static readonly CacheDamage[] EntryDamage =
        {
            CacheDamage.T5MissingReceipt, CacheDamage.T6BrokenReceipt, CacheDamage.T7ReceiptOfAnotherIdentity,
            CacheDamage.T8MissingContentFile, CacheDamage.T9ChangedContentFile,
        };

        // HANDOFF S4-3c-4 の AC3 (b)(c): hash を計算できない時、(b) 全 hash を含む判定は判定できない（確定した破損にしない）、
        // (c) 要求の取得の自動の修理はその entry を隔離しない。(c) は file の口だけを失敗させ（manifest と transport の digest は通す）、
        // content の木の検証に入った後に失敗した事を通知の順で確かめる。
        [Test]
        public async Task HashFailure_IsUndeterminedAndNotQuarantined()
        {
            var faults = new NativeFaults(ContentSha256Tests.RequireNative());
            await _f.InstallAsync(F.Healthy);
            var before = _f.Snapshot(F.Healthy);
            var order = new List<string>();
            ContentDeliveryFiles.VerifyTreeObserved = () => { lock (order) order.Add("verify"); };
            faults.BeforeFailure = what => { lock (order) order.Add("fail:" + what); };
            ContentEntryJudgement judged;
            ContentAcquisitionResult result;
            using (ContentSha256.OverrideNativeForTests(faults.Calls))
            {
                faults.Fail("create", _ => true);
                judged = _f.Store().JudgeInstalled(F.Set, F.Healthy, _f.Digest(F.Healthy));
                faults.Fail("create", x => x == ContentSha256Entry.File);
                lock (order) order.Clear();
                result = await _f.AcquireAsync(F.Healthy);
            }

            Assert.That(judged.Verdict, Is.EqualTo(ContentCacheVerdict.Undetermined), judged.Reason);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), result.Reason);
            Assert.That(result.Repaired, Is.False);
            string[] seen;
            lock (order) seen = order.ToArray();
            var verified = Array.IndexOf(seen, "verify");
            var failed = Array.IndexOf(seen, "fail:create:" + ContentSha256Entry.File);
            Assert.That(verified, Is.GreaterThanOrEqualTo(0), string.Join(",", seen));
            Assert.That(failed, Is.GreaterThan(verified), "content の木の検証に入った後に失敗した: " + string.Join(",", seen));
            Assert.That(_f.InstalledNames(), Is.EqualTo(new[] { F.Healthy }));
            Assert.That(_f.Snapshot(F.Healthy), Is.EqualTo(before), "隔離しない");
        }

        // AC2: 壊れを入れた後の最初の取得の 1 回で Acquired。結果の entry は登録の前の検証を通り、content は取得元と同じ bytes。
        [TestCaseSource(nameof(EntryDamage))]
        public async Task DamagedRevision_IsAcquiredInOneCall(CacheDamage damage)
        {
            await _f.InjectAsync(damage);

            var result = await _f.AcquireAsync(F.Damaged);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Repaired, Is.True);
            Assert.That(result.Diagnostics.Count(x => x.Contains("Quarantined")), Is.EqualTo(1));
            Assert.DoesNotThrow(() => _f.Store().ValidateInstalled(_f.Entry(F.Damaged), _f.Digest(F.Damaged), F.Set, F.Damaged, F.Target));
            Assert.That(File.ReadAllBytes(_f.Payload(F.Damaged)), Is.EqualTo(_f.OriginPayload(F.Damaged)));
        }

        // AC2: tombstone（印の読める物と読めない物）が元にした revision と、写しの残った revision の最初の取得も Acquired。
        [TestCase(CacheDamage.T3TombstoneReadableMarker)]
        [TestCase(CacheDamage.T4TombstoneUnreadableMarker)]
        [TestCase(CacheDamage.T10OrphanIndexCopy)]
        public async Task RevisionOfLeftover_IsAcquiredInOneCall(CacheDamage damage)
        {
            await _f.InjectAsync(damage);
            var revision = damage == CacheDamage.T10OrphanIndexCopy ? F.UnitRevision : F.Damaged;
            _f.Publish(revision, new string('r', 300));

            var result = await _f.AcquireAsync(revision);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.DoesNotThrow(() => _f.Store().ValidateInstalled(_f.Entry(revision), _f.Digest(revision), F.Set, revision, F.Target));
        }

        // AC2: 同じ identity の tombstone（印の読める物と読めない物）の物理の削除が失敗しても、その identity の取得は通る。tombstone は残り、
        // 使用量に数え続ける（期待は fixture が file system を歩いて数える）。
        [Test]
        public async Task UndeletableTombstoneOfTheSameIdentity_DoesNotBlockTheAcquisition()
        {
            var readable = _f.Tombstone(readableMarker: true);
            var unreadable = _f.Tombstone(readableMarker: false);
            F.MakeReadOnly(Path.Combine(readable, "revision", "content", "payload.bin"));
            F.MakeReadOnly(Path.Combine(unreadable, "revision", "content", "payload.bin"));
            _f.Publish(F.Damaged, new string('r', 300));

            var result = await _f.AcquireAsync(F.Damaged);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(Directory.Exists(readable) && Directory.Exists(unreadable), Is.True);
            Assert.DoesNotThrow(() => _f.Store().ValidateInstalled(_f.Entry(F.Damaged), _f.Digest(F.Damaged), F.Set, F.Damaged, F.Target));
            var expected = new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x => F.Bytes(Path.Combine(_f.CacheRoot, x)));
            Assert.That(_f.Store().Inspect().UsedBytes, Is.EqualTo(expected));
            Assert.That(expected, Is.GreaterThan(F.Bytes(_f.Entry(F.Damaged))), "tombstone の残量を含む");
        }

        // AC5 (c): installer の修理の経路は、再利用の検証の読みの lease を返してから削除の lease を取る（持ったままなら自分の削除が拒まれる）。
        [Test]
        public async Task RepairReleasesTheReadLeaseBeforeDeleting()
        {
            await _f.InjectAsync(CacheDamage.T9ChangedContentFile);
            var store = _f.Store();
            var source = ContentOrigins.Directory("o1", _f.OriginRoot)
                .OpenArtifacts(new ContentOriginEntry(F.Set, F.Target, F.Damaged, _f.Digest(F.Damaged), F.Damaged));
            var request = new ContentInstallRequest(_f.Digest(F.Damaged), F.Set, F.Damaged, F.Target, OriginFixture.UnityVersion, 2, 1024 * 1024);

            var installed = await new ContentInstaller(store).InstallAsync(request, source, CancellationToken.None);

            Assert.That(installed.Repaired, Is.True, installed.RepairReason);
            Assert.That(installed.AlreadyInstalled, Is.False);
            Assert.That(File.ReadAllBytes(_f.Payload(F.Damaged)), Is.EqualTo(_f.OriginPayload(F.Damaged)));
        }

        // AC6: 修理で取り直した entry の content を 1 byte 変えると、登録の前の検証が拒む。
        [Test]
        public async Task RepairedEntry_ChangedByte_IsRejectedByValidation()
        {
            await _f.InjectAsync(CacheDamage.T9ChangedContentFile);
            Assert.That((await _f.AcquireAsync(F.Damaged)).Repaired, Is.True);
            F.FlipByte(_f.Payload(F.Damaged));

            var error = Assert.Throws<ContentDeliveryException>(
                () => _f.Store().ValidateInstalled(_f.Entry(F.Damaged), _f.Digest(F.Damaged), F.Set, F.Damaged, F.Target));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
        }

        // AC6: 正常な entry の登録の前の検証は 1 回の呼び出しで木の全 hash を 1 回だけ走らせ（0 回でも 2 回でもない）、変えた byte を拒む。
        [Test]
        public async Task ValidateInstalled_HashesOnceAndRejectsAChangedByte()
        {
            await _f.InstallAsync(F.Healthy);
            var store = _f.Store();
            var observed = 0;
            ContentDeliveryFiles.VerifyTreeObserved = () => observed++;

            var result = store.ValidateInstalled(_f.Entry(F.Healthy), _f.Digest(F.Healthy), F.Set, F.Healthy, F.Target);

            Assert.That(observed, Is.EqualTo(1));
            Assert.That(result.ManifestSha256, Is.EqualTo(_f.Digest(F.Healthy)));
            F.FlipByte(_f.Payload(F.Healthy));
            observed = 0;
            Assert.Throws<ContentDeliveryException>(() => store.ValidateInstalled(_f.Entry(F.Healthy), _f.Digest(F.Healthy), F.Set, F.Healthy, F.Target));
            Assert.That(observed, Is.EqualTo(1));
        }

        // AC8: 同じ revision の名前で digest の違う entry は、正しい物も payload の壊れた物も置き換えない（取得は ArrivalDigestConflict、
        // installer を直接呼んでも InstallConflict で entry は残る）。payload の壊れた物は Verify（それ自身の digest で全 hash）が隔離する。
        [Test]
        public async Task IdentityCollision_IsNotReplaced([Values] bool brokenPayload, [Values] bool installerDirectly)
        {
            await _f.InstallAsync("rc", new string('A', 300));
            if (brokenPayload) F.FlipByte(_f.Payload("rc"));
            var before = _f.Snapshot("rc");
            var other = _f.Publish("rc", new string('B', 300));

            if (installerDirectly)
            {
                var source = ContentOrigins.Directory("o1", _f.OriginRoot).OpenArtifacts(new ContentOriginEntry(F.Set, F.Target, "rc", other, "rc"));
                var request = new ContentInstallRequest(other, F.Set, "rc", F.Target, OriginFixture.UnityVersion, 2, 1024 * 1024);
                // Assert.ThrowsAsync は main thread で同期に待ち、installer の継続が Unity の同期 context に戻れず止まるので、await で受ける。
                ContentDeliveryException? error = null;
                try { await new ContentInstaller(_f.Store()).InstallAsync(request, source, CancellationToken.None); }
                catch (ContentDeliveryException ex) { error = ex; }
                Assert.That(error?.Code, Is.EqualTo(ContentDeliveryFailureCode.InstallConflict));
            }
            else
            {
                var result = await _f.AcquireAsync("rc");
                Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalDigestConflict), result.Reason);
                Assert.That(result.Repaired, Is.False);
            }

            Assert.That(_f.Snapshot("rc"), Is.EqualTo(before));
            if (brokenPayload)
                Assert.That(_f.Store().Verify(CancellationToken.None).Single().Status, Is.EqualTo(ContentVerifyStatus.Quarantined));
        }

        // AC9: installed を変えない取得（Evict = false、先読み）は、壊れた対象に当たれば諦め、installed の directory の集合と bytes を変えない
        // （別の壊れた entry も消さない）。
        [TestCaseSource(nameof(EntryDamage))]
        public async Task EvictFalse_ChangesNoInstalledEntry(CacheDamage damage)
        {
            // 別の entry を先に入れてから壊す（壊れた entry がある時の install は、片付けが壊れた entry を先に隔離する）。
            await _f.InstallAsync("rother6");
            await _f.InjectAsync(damage);
            File.WriteAllText(Path.Combine(_f.Entry("rother6"), "receipt.json"), "{ broken");
            var names = _f.InstalledNames();
            var damaged = Directory.Exists(_f.Entry(F.Damaged)) ? _f.Snapshot(F.Damaged) : null;

            var result = await _f.AcquireAsync(F.Damaged, intent: ContentAcquisitionIntent.Speculative);

            Assert.That(result.State, Is.Not.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Repaired, Is.False);
            Assert.That(_f.InstalledNames(), Is.EqualTo(names));
            Assert.That(_f.Snapshot(F.Damaged), Is.EqualTo(damaged));
        }

        // AC9（I5 の経路 (b)）: installed を変えない取得は、壊れた対象を到着点の段（調停の段の規則）で諦め、取得元の段へ進まない。
        // installer の修理の枝も Evict を見るので、installed の集合と取得の失敗だけでは、調停が Evict を見ずに段 3 へ進む誤りを区別できない。
        // 同じ壊れで Evict が真なら段 3 へ進んで取り直す（DamagedRevision_IsAcquiredInOneCall）。
        [TestCaseSource(nameof(EntryDamage))]
        public async Task EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin(CacheDamage damage)
        {
            await _f.InjectAsync(damage);

            var result = await _f.AcquireAsync(F.Damaged, intent: ContentAcquisitionIntent.Speculative);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), result.Reason);
            Assert.That(result.Attempts.Where(x => x.Stage == ContentAcquisitionStage.Fetch).Select(x => x.Outcome + ": " + x.Reason), Is.Empty,
                "取得元の段へ進まない");
            Assert.That(result.Repaired, Is.False);
        }
    }
}
