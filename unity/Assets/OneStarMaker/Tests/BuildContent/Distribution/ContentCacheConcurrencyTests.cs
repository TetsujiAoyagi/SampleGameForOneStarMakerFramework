#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// cache の lock を狭めた後の並行の取得・観測・回収（HANDOFF CONTENT_CACHE_LOCK の AC1〜AC13・AC15）。
    /// 「別の process」は同じ cache root の別の store と、test が直接持つ OS の handle で模す。時間を使わず、止める点は取得元の signal と
    /// 製品の internal の口で作る。観測する側は待ちの上限を 0 にして「lock の外で成功する」と「即座に Busy」を分け、待つ側は待ちの口に
    /// 入ったことを signal で観測してから判定する。
    /// </summary>
    public sealed partial class ContentCacheConcurrencyTests
    {
        private OriginFixture _fixture = null!;
        private ManualWaiting _waiting = null!;
        private IDisposable _restoreWaiting = null!;
        private readonly List<IDisposable> _cleanup = new();

        [SetUp]
        public void SetUp()
        {
            _fixture = new OriginFixture();
            _waiting = new ManualWaiting();
            _restoreWaiting = ContentCacheTestWaiting.Use(_waiting);
        }

        [TearDown]
        public void TearDown()
        {
            ContentDeliveryFiles.VerifyTreeObserved = null;
            // 止めたままの待ちを解く（失敗した test が残した task を終わらせる）。
            _waiting.Advance(TimeSpan.FromDays(1));
            for (var i = _cleanup.Count - 1; i >= 0; i--)
            {
                try { _cleanup[i].Dispose(); }
                catch (Exception) { /* 後片付けの失敗で他の後片付けを止めない */ }
            }
            _cleanup.Clear();
            _restoreWaiting.Dispose();
            _fixture.Dispose();
        }

        private string OriginRoot => _fixture.OriginRoot(1);

        /// <summary>上限 0 の観測する側の store（同じ cache root の別の store）。</summary>
        private ContentCacheStore Observer() => new(_fixture.CacheRoot) { Waiting = new ManualWaiting { LimitValue = TimeSpan.Zero } };

        // ─── 取得元と install ───

        /// <summary>content の file を <paramref name="sizes"/> の大きさで置いた revision を取得元に置き、manifest の digest を返す。</summary>
        private string Publish(string revision, params int[] sizes) => Publish(OriginRoot, revision, revision, sizes);

        private static string Publish(string originRoot, string revision, string fill, params int[] sizes)
        {
            var directory = Path.Combine(originRoot, revision);
            Directory.CreateDirectory(Path.Combine(directory, "content"));
            var files = new List<ContentTransportFile>();
            for (var i = 0; i < sizes.Length; i++)
            {
                var bytes = Encoding.UTF8.GetBytes((fill + "-" + i + ".").PadRight(sizes[i], '.').Substring(0, sizes[i]));
                var name = "f" + i + ".bin";
                File.WriteAllBytes(Path.Combine(directory, "content", name), bytes);
                files.Add(new ContentTransportFile { path = name, size = bytes.Length, sha256 = ContentDeliveryFiles.Sha256(bytes) });
            }
            var manifest = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = OriginFixture.Set, revision = revision, target = OriginFixture.Target,
                unityVersion = OriginFixture.UnityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1, files = files.ToArray(),
            }));
            File.WriteAllBytes(Path.Combine(directory, "transport.json"), manifest);
            return ContentDeliveryFiles.Sha256(manifest);
        }

        private GateSource Source(string revision, string? originRoot = null)
            => new(new LocalContentArtifactSource(Path.Combine(originRoot ?? OriginRoot, revision)));

        private static ContentInstallRequest Request(string revision, string digest, long budget = 1024 * 1024,
            ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand)
            => new(digest, OriginFixture.Set, revision, OriginFixture.Target, OriginFixture.UnityVersion, 2, budget) { Intent = intent };

        private static Task<ContentInstallResult> Install(ContentCacheStore store, string revision, string digest, IContentArtifactSource source,
            long budget = 1024 * 1024, CancellationToken token = default, ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand)
            => Task.Run(() => new ContentInstaller(store).InstallAsync(Request(revision, digest, budget, intent), source, token));

        /// <summary>
        /// 予約の bytes = 公開した後の entry の大きさ。test が作った fixture の大きさと、test の中で直列化した受領の印と置き場の印の長さから計算する
        /// （製品の値を読まない）。
        /// </summary>
        private long Reserved(string revision, string digest, params int[] sizes)
        {
            var root = new ContentCacheStore(_fixture.CacheRoot).RootPath;
            var receipt = JsonUtility.ToJson(new ContentInstallReceipt
            {
                manifestSha256 = digest, contentSet = OriginFixture.Set, revision = revision, target = OriginFixture.Target,
                installedUtc = new DateTime(2026, 12, 10, 1, 2, 3, DateTimeKind.Utc).AddTicks(1234567).ToString("O"),
            }, true);
            var marker = JsonUtility.ToJson(new ContentStagingMarker
            {
                cacheRoot = root, stagingRoot = Path.Combine(root, "staging", new string('0', 32)), contentSet = OriginFixture.Set, revision = revision,
            }, true);
            return sizes.Sum(x => (long)x) + File.ReadAllBytes(Path.Combine(OriginRoot, revision, "transport.json")).LongLength
                   + Encoding.UTF8.GetByteCount(receipt) + Encoding.UTF8.GetByteCount(marker);
        }

        private string Final(string revision) => Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, revision);

        private string StagingRoot => Path.Combine(_fixture.CacheRoot, "staging");

        private ContentStagingCensus Census() => ContentStagingReservation.Census(StagingRoot);

        /// <summary>予算の保証の対象の物理の bytes（installed・staging・tombstone・indexes。予約の記録と生存の file は対象外）。</summary>
        private long PhysicalBytes()
        {
            long total = 0;
            foreach (var area in new[] { "installed", "staging", "tombstone", "indexes" })
            {
                var directory = Path.Combine(_fixture.CacheRoot, area);
                if (!Directory.Exists(directory)) continue;
                foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
                {
                    var name = Path.GetFileName(file);
                    if (area == "staging" && Path.GetDirectoryName(file) == directory
                        && (name.EndsWith(ContentStagingReservation.LockSuffix, StringComparison.Ordinal) || name.Contains(ContentStagingReservation.RecordSuffix)))
                        continue;
                    total += new FileInfo(file).Length;
                }
            }
            return total;
        }

        private static long TreeBytes(string root)
            => Directory.Exists(root) ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;

        private static async Task Reached(Task signal, Task running, string what)
        {
            Assert.That(await Task.WhenAny(signal, running), Is.SameAs(signal), what + " に届く前に終わった");
            Assert.That(running.IsCompleted, Is.False, what + " で止まっている");
        }

        /// <summary>
        /// 失敗を await で受ける。<c>Assert.ThrowsAsync</c> と <c>Throws</c> の async の lambda は main thread で同期に待ち、
        /// 継続が Unity の同期 context に戻れず止まる（<c>ContentCacheBudgetTests</c> と同じ理由）。
        /// </summary>
        private static async Task<T> Thrown<T>(Task running) where T : Exception
        {
            try
            {
                await running;
            }
            catch (T ex)
            {
                return ex;
            }
            Assert.Fail(typeof(T).Name + " を投げずに終わった");
            throw new InvalidOperationException();
        }

        // ─── AC1・AC11: 取得元の読みと全 hash の間、lock を握らない ───

        public enum StopPoint { TransportRead, ContentRead, StagingHash }

        [Test]
        public async Task AC1_ObserversAndOtherInstallsProceedWhileAnInstallReadsOrHashes([Values] StopPoint point)
        {
            var digestA = Publish("ra", 40, 50);
            var digestB = Publish("rb", 30);
            var store = _fixture.Store();
            var source = Source("ra");
            GateSource.Holding? hold = null;
            using var hash = new SemaphoreSlim(0);
            var hashReached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (point == StopPoint.TransportRead) hold = source.Hold("transport.json");
            if (point == StopPoint.ContentRead) hold = source.Hold("content/f1.bin");
            if (point == StopPoint.StagingHash)
            {
                var once = 0;
                ContentDeliveryFiles.VerifyTreeObserved = root =>
                {
                    if (!root.StartsWith(StagingRoot, StringComparison.OrdinalIgnoreCase) || Interlocked.Exchange(ref once, 1) != 0) return;
                    hashReached.TrySetResult(true);
                    hash.Wait();
                };
            }
            var installA = Install(store, "ra", digestA, source);
            await Reached(hold?.Reached ?? hashReached.Task, installA, point.ToString());

            var observer = Observer();
            Assert.DoesNotThrow(() => observer.Inspect(), "上限 0 の Inspect は lock の外で成功する");
            Assert.DoesNotThrow(() => observer.ReadBudget());
            Assert.DoesNotThrow(() => observer.Evict(long.MaxValue));
            var installB = await Install(new ContentCacheStore(_fixture.CacheRoot), "rb", digestB, Source("rb"));
            Assert.That(installB.AlreadyInstalled, Is.False);
            Assert.That(Directory.Exists(Final("rb")), Is.True);

            hold?.Release();
            hash.Release();
            var resultA = await installA;
            Assert.That(resultA.AlreadyInstalled, Is.False);
            Assert.That(Directory.Exists(Final("ra")), Is.True);
        }

        [Test]
        public async Task AC11_InspectDuringTheTransfer_ShowsTheReservationButNotTheEntry()
        {
            var digestA = Publish("ra", 40, 50);
            var store = _fixture.Store();
            var source = Source("ra");
            var hold = source.Hold("content/f1.bin");
            var installA = Install(store, "ra", digestA, source);
            await Reached(hold.Reached, installA, "content の 2 つ目の読み");

            var snapshot = Observer().Inspect();
            var reserved = Reserved("ra", digestA, 40, 50);
            Assert.That(snapshot.Reservations.Select(x => (x.ContentSet, x.Revision, x.Bytes, x.IsLive, x.Speculative)),
                Is.EqualTo(new[] { (OriginFixture.Set, "ra", (long?)reserved, true, false) }));
            Assert.That(snapshot.ReservedBytes, Is.EqualTo(reserved));
            Assert.That(snapshot.GarbageBytes, Is.Zero, "生きている予約の staging をごみに数えない");
            Assert.That(snapshot.UsedBytes, Is.EqualTo(reserved), "使用量は予約の bytes を含み、書き込み中の staging を歩かない");
            Assert.That(snapshot.UsageComplete, Is.True);
            Assert.That(snapshot.Entries, Is.Empty, "書き込み中を entry に出さない");

            hold.Release();
            await installA;
            var after = Observer().Inspect();
            Assert.That(after.Reservations, Is.Empty);
            Assert.That(after.Entries.Select(x => x.Revision), Is.EqualTo(new[] { "ra" }));
        }

        // ─── AC2: lock を待つ ───

        [Test]
        public void AC2a_ZeroLimit_IsBusyAtOnce()
        {
            var store = Observer();
            using (HoldTransaction())
            {
                var error = Assert.Throws<ContentDeliveryException>(() => store.Inspect());
                Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.Busy));
            }
        }

        [Test]
        public async Task AC2b_WaitsUntilTheHolderCloses()
        {
            var store = _fixture.Store();
            var held = HoldTransaction();
            var inspect = Task.Run(() => store.Inspect());
            await Reached(_waiting.Entered(ContentCacheWaitKind.Transaction), inspect, "lock の待ち");
            held.Dispose();
            _waiting.Wake();
            Assert.That((await inspect).Entries, Is.Empty);
        }

        [Test]
        public async Task AC2c_LimitReached_IsBusy()
        {
            var store = _fixture.Store();
            using (HoldTransaction())
            {
                var inspect = Task.Run(() => store.Inspect());
                await Reached(_waiting.Entered(ContentCacheWaitKind.Transaction), inspect, "lock の待ち");
                _waiting.Advance(ContentCacheWaiting.DefaultLimit);
                var error = await Thrown<ContentDeliveryException>(inspect);
                Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.Busy));
            }
        }

        [Test]
        public async Task AC2d_CancelWhileWaitingForTheLock_IsCanceledNotBusy()
        {
            var digest = Publish("ra", 10);
            var store = _fixture.Store();
            using var cancellation = new CancellationTokenSource();
            using (HoldTransaction())
            {
                var install = Install(store, "ra", digest, Source("ra"), token: cancellation.Token);
                await Reached(_waiting.Entered(ContentCacheWaitKind.Transaction), install, "lock の待ち");
                cancellation.Cancel();
                await Thrown<OperationCanceledException>(install);
            }
            Assert.That(Census().Groups, Is.Empty, "予約を作っていない");
        }

        [Test]
        public void AC2e_LockFileUnopenable_IsLockUnavailableWithoutWaiting()
        {
            var store = _fixture.Store();
            Directory.CreateDirectory(Path.Combine(_fixture.CacheRoot, "control"));
            File.WriteAllText(Path.Combine(_fixture.CacheRoot, "control", "transaction.lock"), "");
            var acl = new Acl();
            _cleanup.Add(acl);
            acl.Deny(Path.Combine(_fixture.CacheRoot, "control", "transaction.lock"), "F");
            var error = Assert.Throws<ContentDeliveryException>(() => store.Inspect());
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.LockUnavailable));
            Assert.That(_waiting.Pauses(ContentCacheWaitKind.Transaction), Is.Zero, "共有違反以外の失敗は待たない");
        }

        [Test]
        public async Task AC2f_CancelWhileWaitingForTheSameIdentity_LeavesNoReservation()
        {
            var digest = Publish("ra", 40, 50);
            var sourceA = Source("ra");
            var hold = sourceA.Hold("content/f1.bin");
            var installA = Install(_fixture.Store(), "ra", digest, sourceA);
            await Reached(hold.Reached, installA, "A の content の読み");
            using var cancellation = new CancellationTokenSource();
            var installB = Install(new ContentCacheStore(_fixture.CacheRoot), "ra", digest, Source("ra"), token: cancellation.Token);
            await Reached(_waiting.Entered(ContentCacheWaitKind.SameIdentity), installB, "同じ identity の待ち");
            cancellation.Cancel();
            await Thrown<OperationCanceledException>(installB);
            Assert.That(Census().Groups.Count, Is.EqualTo(1), "B は予約・staging を作っていない（A の予約だけ）");
            hold.Release();
            await installA;
        }

        [Test]
        public void AC2g_ProductDefaultLimit_IsTenSeconds()
        {
            Assert.That(ContentCacheWaiting.Default.Limit, Is.EqualTo(TimeSpan.FromSeconds(10)));
            Assert.That(ContentCacheWaiting.DefaultLimit, Is.EqualTo(TimeSpan.FromSeconds(10)));
        }

        private IDisposable HoldTransaction()
        {
            Directory.CreateDirectory(Path.Combine(_fixture.CacheRoot, "control"));
            return new FileStream(Path.Combine(_fixture.CacheRoot, "control", "transaction.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        // ─── AC3: 予約による容量の会計 ───

        private async Task<(long Installed, string Digest)> RootedEntry()
        {
            var digest = Publish("r0", 64);
            var store = _fixture.Store();
            await Install(store, "r0", digest, Source("r0"));
            Assert.That(store.DeclareSelection("test-owner", OriginFixture.Set, new ContentRetentionRoot(OriginFixture.Set, "r0", digest)),
                Is.EqualTo(ContentRootWriteStatus.Written));
            return (TreeBytes(Path.Combine(_fixture.CacheRoot, "installed")), digest);
        }

        [Test]
        public async Task AC3_BudgetExactlyFits_IsInstalled()
        {
            var (installed, _) = await RootedEntry();
            var digest = Publish("ra", 40, 50);
            var result = await Install(_fixture.Store(), "ra", digest, Source("ra"), installed + Reserved("ra", digest, 40, 50));
            Assert.That(result.AlreadyInstalled, Is.False, "予算 = 使用量 + 公開後の大きさ ちょうどで入る（余りを要求しない）");
        }

        [Test]
        public async Task AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder([Values] bool speculative)
        {
            var (installed, _) = await RootedEntry();
            var digestA = Publish("ra", 40, 50);
            var digestB = Publish("rb", 30);
            var reservedA = Reserved("ra", digestA, 40, 50);
            var reservedB = Reserved("rb", digestB, 30);
            var budget = installed + reservedA + reservedB - 1;
            var sourceA = Source("ra");
            var hold = sourceA.Hold("content/f1.bin");
            var installA = Install(_fixture.Store(), "ra", digestA, sourceA, installed + reservedA,
                intent: speculative ? ContentAcquisitionIntent.Speculative : ContentAcquisitionIntent.Demand);
            await Reached(hold.Reached, installA, "A の content の 1 つ目を書いた後");
            Assert.That(PhysicalBytes(), Is.LessThanOrEqualTo(installed + reservedA));

            var error = await Thrown<ContentDeliveryException>(Install(Observer(), "rb", digestB, Source("rb"), budget));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            Assert.That(Directory.Exists(Final("r0")), Is.True, "何も追い出さない");
            var holder = ContentCapacityHolder.From(error).Single(x => x.Kind == ContentCapacityHolderKind.Reserved);
            Assert.That((holder.ContentSet, holder.Name, holder.Bytes, holder.Speculative), Is.EqualTo((OriginFixture.Set, "ra", reservedA, speculative)));

            var installB = await Install(_fixture.Store(), "rb", digestB, Source("rb"), budget + 1);
            Assert.That(installB.AlreadyInstalled, Is.False);
            Assert.That(PhysicalBytes(), Is.LessThanOrEqualTo(budget + 1));
            hold.Release();
            Assert.That((await installA).AlreadyInstalled, Is.False);
            Assert.That(PhysicalBytes(), Is.LessThanOrEqualTo(budget + 1));
        }

        [Test]
        public async Task AC3_LoweredBudget_KeepsTheReservation_AndCountsItForTheNextAdmission()
        {
            var (installed, _) = await RootedEntry();
            var digestA = Publish("ra", 40, 50);
            var digestB = Publish("rb", 30);
            var reservedA = Reserved("ra", digestA, 40, 50);
            var sourceA = Source("ra");
            var hold = sourceA.Hold("content/f1.bin");
            var installA = Install(_fixture.Store(), "ra", digestA, sourceA, installed + reservedA);
            await Reached(hold.Reached, installA, "A の content の 1 つ目を書いた後");
            Assert.That(Observer().SetBudget(reservedA - 1), Is.EqualTo(ContentRootWriteStatus.Written));

            var error = await Thrown<ContentDeliveryException>(Install(Observer(), "rb", digestB, Source("rb"), long.MaxValue / 4));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            Assert.That(ContentCapacityHolder.From(error).Any(x => x.Kind == ContentCapacityHolderKind.Reserved && x.Name == "ra"), Is.True);
            hold.Release();
            Assert.That((await installA).AlreadyInstalled, Is.False, "予算を下げても既に在る予約は取り消さない");
        }

        [Test]
        public async Task AC3_UnitSetCheck_CountsTheReservation()
        {
            var (installed, _) = await RootedEntry();
            var digestA = Publish("ra", 40, 50);
            var reservedA = Reserved("ra", digestA, 40, 50);
            var sourceA = Source("ra");
            var hold = sourceA.Hold("content/f1.bin");
            var installA = Install(_fixture.Store(), "ra", digestA, sourceA, installed + reservedA);
            await Reached(hold.Reached, installA, "A の content の 1 つ目を書いた後");

            var units = new[] { new ContentDemandUnit("rv.u.x", new string('b', 64), OriginFixture.Target, 100) };
            var store = Observer();
            var error = Assert.Throws<ContentDeliveryException>(() =>
                store.CheckDemandFits(OriginFixture.Set, "rv", units, null, installed + reservedA + 100 - 1, Array.Empty<string>()));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            Assert.That(ContentCapacityHolder.From(error).Any(x => x.Kind == ContentCapacityHolderKind.Reserved && x.Name == "ra"), Is.True);
            Assert.DoesNotThrow(() => store.CheckDemandFits(OriginFixture.Set, "rv", units, null, installed + reservedA + 100, Array.Empty<string>()));
            hold.Release();
            await installA;
        }

        // 合流の credit: A が単位 boot を転送の途中で止めた間に、B が {common, boot} を要求する。
        [TestCase(0, true, TestName = "AC3_JoinCredit_BudgetFits_JoinsTheTransferAndAcquires")]
        [TestCase(-1, true, TestName = "AC3_JoinCredit_OneByteShort_FailsWithoutEvicting")]
        [TestCase(0, false, TestName = "AC3_JoinCredit_OtherDigest_GetsNoCredit")]
        public async Task AC3_JoinCredit(int delta, bool sameDigest)
        {
            var (installed, _) = await RootedEntry();
            var unitOrigin = _fixture.OriginRoot(2);
            // boot の content を管理の file より大きくする（credit が無ければ組の確認が必ず落ちる大きさ）。
            var indexBytes = UnitOriginFixture.Publish(unitOrigin, payloadBytesOf: x => x == "boot" ? 4096 : 64);
            var indexSha = ContentDeliveryFiles.Sha256(indexBytes);
            var boot = UnitOriginFixture.Identity("boot");
            var common = UnitOriginFixture.Identity("common");
            // A の取得元: 同じ digest なら索引の取得元そのもの、違えば同じ名前の別の bytes。
            var aOrigin = unitOrigin;
            if (!sameDigest)
            {
                aOrigin = _fixture.OriginRoot(3);
                Publish(aOrigin, boot, "other", 4096);
            }
            var digestA = ContentDeliveryFiles.Sha256(File.ReadAllBytes(Path.Combine(aOrigin, boot, "transport.json")));
            var reservedA = ReservedAt(aOrigin, boot, digestA, 4096);
            var reservedCommon = ReservedAt(unitOrigin, common, ContentDeliveryFiles.Sha256(File.ReadAllBytes(Path.Combine(unitOrigin, common, "transport.json"))), 64);
            // 合流できる時は common の admission まで進む予算。1 byte 足りない側は組の確認の下限（単位の content の bytes。manifest と印は含めない）から作る。
            var budget = delta == 0
                ? installed + reservedA + reservedCommon + indexBytes.LongLength
                : installed + reservedA + 64 + indexBytes.LongLength + delta;
            var sourceA = Source(boot, aOrigin);
            var payload = Directory.GetFiles(Path.Combine(aOrigin, boot, "content")).Single();
            var hold = sourceA.Hold("content/" + Path.GetFileName(payload));
            var installA = Install(_fixture.Store(), boot, digestA, sourceA, installed + reservedA);
            await Reached(hold.Reached, installA, "A の boot の転送");

            var unitSet = Task.Run(() => ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(indexSha, new[] { "boot" }, budget),
                new LocalContentArtifactSource(unitOrigin), new[] { OriginFixture.Accept(ContentOrigins.Directory("o2", unitOrigin)) },
                new ContentCacheStore(_fixture.CacheRoot), CancellationToken.None));
            if (delta == 0 && sameDigest)
            {
                await Reached(_waiting.Entered(ContentCacheWaitKind.SameIdentity), unitSet, "boot の合流の待ち");
                hold.Release();
                await installA;
                _waiting.Wake();
                var result = await unitSet;
                Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
                Assert.That(result.Units.Select(x => (x.Unit, x.Result.State)),
                    Is.EqualTo(new[] { ("common", ContentAcquisitionState.Acquired), ("boot", ContentAcquisitionState.AlreadyInstalled) }));
                return;
            }
            var failed = await unitSet;
            hold.Release();
            await installA;
            Assert.That(failed.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), failed.Reason);
            Assert.That(failed.Reason, Does.Contain("BudgetUnsatisfied"));
            Assert.That(Directory.Exists(Final("r0")), Is.True, "何も追い出さない");
            Assert.That(failed.CapacityHolders.Any(x => x.Kind == ContentCapacityHolderKind.Reserved && x.Name == boot), Is.True);
            Assert.That(failed.Units, Is.Empty, sameDigest ? "1 byte 足りないと組の確認で止まる" : "digest の違う予約には credit が無く、組の確認で止まる");
        }

        private long ReservedAt(string originRoot, string revision, string digest, params int[] sizes)
        {
            var root = new ContentCacheStore(_fixture.CacheRoot).RootPath;
            var receipt = JsonUtility.ToJson(new ContentInstallReceipt
            {
                manifestSha256 = digest, contentSet = OriginFixture.Set, revision = revision, target = OriginFixture.Target,
                installedUtc = new DateTime(2026, 12, 10, 1, 2, 3, DateTimeKind.Utc).AddTicks(1234567).ToString("O"),
            }, true);
            var marker = JsonUtility.ToJson(new ContentStagingMarker
            {
                cacheRoot = root, stagingRoot = Path.Combine(root, "staging", new string('0', 32)), contentSet = OriginFixture.Set, revision = revision,
            }, true);
            return sizes.Sum(x => (long)x) + File.ReadAllBytes(Path.Combine(originRoot, revision, "transport.json")).LongLength
                   + Encoding.UTF8.GetByteCount(receipt) + Encoding.UTF8.GetByteCount(marker);
        }

        // ─── AC4: 同じ revision の 2 つの install は合流する ───

        public enum FirstEnds { Publishes, SourceFails, Dies }

        [Test]
        public async Task AC4_SameRevision_SecondJoinsTheFirst([Values] FirstEnds end)
        {
            var digest = Publish("ra", 40, 50);
            var hashes = new List<string>();
            ContentDeliveryFiles.VerifyTreeObserved = root => { lock (hashes) hashes.Add(root); };
            var sourceB = Source("ra");
            Task<ContentInstallResult>? installA = null;
            GateSource.Holding? hold = null;
            GateSource? sourceA = null;
            FileStream? fakeOwner = null;
            if (end == FirstEnds.Dies)
                fakeOwner = FakeReservation("ra", digest, 1000, live: true).Owner;
            else
            {
                sourceA = Source("ra");
                hold = sourceA.Hold("content/f1.bin");
                installA = Install(_fixture.Store(), "ra", digest, sourceA);
                await Reached(hold.Reached, installA, "A の content の読み");
            }
            var installB = Install(new ContentCacheStore(_fixture.CacheRoot), "ra", digest, sourceB);
            await Reached(_waiting.Entered(ContentCacheWaitKind.SameIdentity), installB, "B の同じ identity の待ち");

            switch (end)
            {
                case FirstEnds.Publishes:
                    hold!.Release();
                    Assert.That((await installA!).AlreadyInstalled, Is.False);
                    _waiting.Wake();
                    Assert.That((await installB).AlreadyInstalled, Is.True);
                    Assert.That(hashes.Count(x => x.StartsWith(Final("ra"), StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1),
                        "合流した側も final を自分で 1 回全 hash する");
                    Assert.That(sourceA!.Opens("content/f0.bin") + sourceB.Opens("content/f0.bin"), Is.EqualTo(1), "取得元の content の読みは A の 1 回");
                    break;
                case FirstEnds.SourceFails:
                    hold!.Fail(new IOException("fixture source failure"));
                    await Thrown<ContentDeliveryException>(installA!);
                    _waiting.Wake();
                    Assert.That((await installB).AlreadyInstalled, Is.False, "先が失敗したら自分で取る");
                    break;
                case FirstEnds.Dies:
                    fakeOwner!.Dispose();
                    _waiting.Wake();
                    Assert.That((await installB).AlreadyInstalled, Is.False, "先の持ち主が死んだら自分で取る");
                    Observer().Evict(long.MaxValue);
                    break;
            }
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { OriginFixture.Set + "/ra" }));
            Assert.That(Census().Groups.Where(x => x.Kept), Is.Empty);
            Assert.That(Directory.GetDirectories(StagingRoot), Is.Empty);
            Assert.That(Directory.GetFiles(StagingRoot, "*" + ContentStagingReservation.RecordSuffix), Is.Empty);
        }

        // admission の時には無かった final が、公開の時に在る（同じ名前で digest の違う、合流しない install が先に公開した）。
        // A の公開の段は final の存在を確かめて rename せず、再利用の判定で identity の衝突として失敗し、先の final を置き換えない（I4）。
        [Test]
        public async Task AC4_FinalAppearsBeforeThePublication_IsNotReplaced()
        {
            var digestA = Publish("ra", 40, 50);
            var otherOrigin = _fixture.OriginRoot(2);
            var digestB = Publish(otherOrigin, "ra", "other", 30);
            Assert.That(digestB, Is.Not.EqualTo(digestA));
            var sourceA = Source("ra");
            var hold = sourceA.Hold("content/f1.bin");
            var installA = Install(_fixture.Store(), "ra", digestA, sourceA);
            await Reached(hold.Reached, installA, "A の content の読み");

            // B は digest が違うので A に合流せず、admission の時に final が無いので自分で取って先に公開する。
            var installB = await Install(new ContentCacheStore(_fixture.CacheRoot), "ra", digestB, Source("ra", otherOrigin));
            Assert.That(installB.AlreadyInstalled, Is.False);

            hold.Release();
            var error = await Thrown<ContentDeliveryException>(installA);
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.InstallConflict), "公開の段で final を見つけ、identity の衝突で失敗する: " + error.Message);
            var receipt = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(Path.Combine(Final("ra"), "receipt.json")));
            Assert.That(receipt.manifestSha256, Is.EqualTo(digestB), "先に公開した final を置き換えない");
            Assert.DoesNotThrow(() => Observer().ValidateInstalled(Final("ra"), digestB, OriginFixture.Set, "ra", OriginFixture.Target));
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { OriginFixture.Set + "/ra" }));
            Observer().Evict(long.MaxValue);
            Assert.That(Directory.GetFileSystemEntries(StagingRoot), Is.Empty, "A の staging と予約は残らない");
        }

        // 同じ identity に digest の違う予約が並ぶ時の合流: A（X・D1。別の process の転送の途中を test が持つ予約で模し、guid の順の先頭か末尾に固定する）
        // → B（X・D2）を転送の途中で止める → C（X・D2）。C は A を見て合流を諦めず B に合流し、予約を足さず、取得元の content を読まない。
        // A を先頭に置く case が、同じ identity の最初の 1 件だけを見る admission を赤にする（guid の順に依らない）。
        private static string FixedGuid(bool first) => new(first ? '0' : 'f', 32);

        [TestCase(true, TestName = "AC4_OtherDigestReservation_JoinsTheMatchingTransfer_OtherFirstInGuidOrder")]
        [TestCase(false, TestName = "AC4_OtherDigestReservation_JoinsTheMatchingTransfer_OtherLastInGuidOrder")]
        public async Task AC4_OtherDigestReservation_JoinsTheMatchingTransfer(bool otherFirst)
        {
            var digest = Publish("ra", 40, 50);
            var otherDigest = Publish(_fixture.OriginRoot(2), "ra", "other", 30);
            var other = FakeReservation("ra", otherDigest, 1000, live: true, guid: FixedGuid(otherFirst));
            var sourceB = Source("ra");
            var hold = sourceB.Hold("content/f1.bin");
            var installB = Install(_fixture.Store(), "ra", digest, sourceB);
            await Reached(hold.Reached, installB, "B の content の読み");
            Assert.That(Census().Groups.Count(x => x.Known && x.Record!.IsTransfer), Is.EqualTo(2), "B は digest の違う A に合流せず自分の予約を作る");

            var sourceC = Source("ra");
            var installC = Install(new ContentCacheStore(_fixture.CacheRoot), "ra", digest, sourceC);
            await Reached(_waiting.Entered(ContentCacheWaitKind.SameIdentity), installC, "C の同じ identity の待ち");
            Assert.That(Census().Groups.Count(x => x.Known), Is.EqualTo(2), "C は予約を足さない");
            hold.Release();
            Assert.That((await installB).AlreadyInstalled, Is.False);
            _waiting.Wake();
            Assert.That((await installC).AlreadyInstalled, Is.True, "C は B の公開を自分で全 hash して再利用する");
            Assert.That(sourceC.Opens("content/f0.bin") + sourceC.Opens("content/f1.bin"), Is.Zero, "C は取得元の content を読まない");
            Assert.That(sourceB.Opens("content/f0.bin"), Is.EqualTo(1));
            var receipt = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(Path.Combine(Final("ra"), "receipt.json")));
            Assert.That(receipt.manifestSha256, Is.EqualTo(digest));

            other.Owner!.Dispose();
            Observer().Evict(long.MaxValue);
            Assert.That(Directory.GetFileSystemEntries(StagingRoot), Is.Empty);
        }

        // 組の取得の形: 組の確認は B の予約に credit を与えるので、boot の admission も B に合流しなければならない（合流しなければ
        // credit した分を二重に確保して BudgetUnsatisfied になる）。予算は A・B の予約と common・索引の写しがちょうど入る値。
        [TestCase(true, TestName = "AC3_JoinCredit_OtherDigestReservation_JoinsTheCreditedTransfer_OtherFirstInGuidOrder")]
        [TestCase(false, TestName = "AC3_JoinCredit_OtherDigestReservation_JoinsTheCreditedTransfer_OtherLastInGuidOrder")]
        public async Task AC3_JoinCredit_OtherDigestReservation_JoinsTheCreditedTransfer(bool otherFirst)
        {
            var (installed, _) = await RootedEntry();
            var unitOrigin = _fixture.OriginRoot(2);
            var indexBytes = UnitOriginFixture.Publish(unitOrigin, payloadBytesOf: x => x == "boot" ? 4096 : 64);
            var indexSha = ContentDeliveryFiles.Sha256(indexBytes);
            var boot = UnitOriginFixture.Identity("boot");
            var common = UnitOriginFixture.Identity("common");
            const long otherBytes = 1000;
            var other = FakeReservation(boot, new string('c', 64), otherBytes, live: true, guid: FixedGuid(otherFirst));
            var digestB = ContentDeliveryFiles.Sha256(File.ReadAllBytes(Path.Combine(unitOrigin, boot, "transport.json")));
            Assert.That(digestB, Is.Not.EqualTo(new string('c', 64)));
            var reservedB = ReservedAt(unitOrigin, boot, digestB, 4096);
            var reservedCommon = ReservedAt(unitOrigin, common, ContentDeliveryFiles.Sha256(File.ReadAllBytes(Path.Combine(unitOrigin, common, "transport.json"))), 64);
            var budget = installed + otherBytes + reservedB + reservedCommon + indexBytes.LongLength;
            var sourceB = Source(boot, unitOrigin);
            var payload = Directory.GetFiles(Path.Combine(unitOrigin, boot, "content")).Single();
            var hold = sourceB.Hold("content/" + Path.GetFileName(payload));
            var installB = Install(_fixture.Store(), boot, digestB, sourceB, installed + otherBytes + reservedB);
            await Reached(hold.Reached, installB, "B の boot の転送");

            var unitSet = Task.Run(() => ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(indexSha, new[] { "boot" }, budget),
                new LocalContentArtifactSource(unitOrigin), new[] { OriginFixture.Accept(ContentOrigins.Directory("o2", unitOrigin)) },
                new ContentCacheStore(_fixture.CacheRoot), CancellationToken.None));
            await Reached(_waiting.Entered(ContentCacheWaitKind.SameIdentity), unitSet, "boot の B への合流の待ち");
            Assert.That(Census().Groups.Count(x => x.Known), Is.EqualTo(2), "boot の予約を足さない");
            hold.Release();
            Assert.That((await installB).AlreadyInstalled, Is.False);
            _waiting.Wake();
            var result = await unitSet;
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Units.Select(x => (x.Unit, x.Result.State)),
                Is.EqualTo(new[] { ("common", ContentAcquisitionState.Acquired), ("boot", ContentAcquisitionState.AlreadyInstalled) }));
            Assert.That(sourceB.Opens("content/" + Path.GetFileName(payload)), Is.EqualTo(1));

            other.Owner!.Dispose();
            Observer().Evict(long.MaxValue);
            Assert.That(Directory.GetFileSystemEntries(StagingRoot), Is.Empty);
        }

        /// <summary>test が持つ予約（生存の file の handle を test が持つ。別の process の install を模す）。</summary>
        private (FileStream? Owner, string Guid) FakeReservation(string revision, string digest, long bytes, bool live, string? record = null,
            bool directory = true, string? guid = null)
        {
            guid ??= Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(StagingRoot);
            FileStream? owner = null;
            if (live)
            {
                owner = new FileStream(Path.Combine(StagingRoot, guid + ContentStagingReservation.LockSuffix), FileMode.CreateNew, FileAccess.ReadWrite,
                    FileShare.None, 1, FileOptions.DeleteOnClose);
                _cleanup.Add(owner);
            }
            var recordPath = Path.Combine(StagingRoot, guid + ContentStagingReservation.RecordSuffix);
            if (record != null) File.WriteAllText(recordPath, record);
            else
                File.WriteAllText(recordPath, JsonUtility.ToJson(new ContentReservationRecord
                {
                    kind = ContentReservationKinds.Transfer, contentSet = OriginFixture.Set, revision = revision, digest = digest, target = OriginFixture.Target,
                    intent = nameof(ContentAcquisitionIntent.Demand), bytes = bytes,
                }, true));
            if (directory)
            {
                Directory.CreateDirectory(Path.Combine(StagingRoot, guid, "content"));
                File.WriteAllBytes(Path.Combine(StagingRoot, guid, "content", "partial.bin"), new byte[17]);
            }
            return (owner, guid);
        }

        // ─── AC9: 単位の組の取得は、先に取った単位を組の終わりまで lease で守る ───

        private static readonly string[] Pair = { "common", "boot" };

        private string UnitContent(string unit)
            => Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, UnitOriginFixture.Identity(unit), "content");

        private Task<ContentUnitLeasedAcquisition> AcquirePair(ContentRevisionIndex index, IContentOrigin origin, ContentCacheStore store, string[]? units = null,
            CancellationToken token = default)
            => Task.Run(() => ContentUnitAcquisition.AcquireLeasedAsync(index, units ?? Pair, OriginFixture.UnityVersion, 2, 1024 * 1024,
                (units ?? Pair).Select(UnitOriginFixture.Identity).ToArray(), new[] { OriginFixture.Accept(origin) }, store, token));

        private (ContentRevisionIndex Index, GateOrigin Gate) UnitOrigin()
        {
            var originRoot = _fixture.OriginRoot(1);
            var indexBytes = UnitOriginFixture.Publish(originRoot);
            return (ContentRevisionIndex.Read(indexBytes, ContentDeliveryFiles.Sha256(indexBytes)), new GateOrigin(ContentOrigins.Directory("o1", originRoot)));
        }

        [TestCase(false, TestName = "AC9a_FirstUnitAcquiredNewly_IsLeasedWhileTheSecondPreReads")]
        [TestCase(true, TestName = "AC9b_FirstUnitAlreadyInstalled_IsLeasedWhileTheSecondPreReads")]
        public async Task AC9_FirstUnitIsLeasedUntilTheSetEnds(bool firstAlreadyInstalled)
        {
            var (index, gate) = UnitOrigin();
            var store = _fixture.Store();
            if (firstAlreadyInstalled)
                using (var first = await AcquirePair(index, gate, store, new[] { "common" }))
                    Assert.That(first.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), first.Result.Reason);

            // 2 つ目の単位の manifest の事前の読み（lock の外）で止める。
            var hold = gate.Hold(UnitOriginFixture.Identity("boot"), "transport.json");
            var running = AcquirePair(index, gate, store);
            await Reached(hold.Reached, running, "2 つ目の単位の事前の読み");

            var other = Observer();
            var during = EvictAll(other);
            Assert.That(Directory.Exists(UnitContent("common")), Is.True, "1 つ目の単位は組の取得の lease で守られる");
            Assert.That(during.Where(x => x.Key == UnitOriginFixture.Identity("common")).Select(x => x.Status),
                Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }), Describe(during));

            hold.Release();
            using (var acquisition = await running)
            {
                Assert.That(acquisition.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), acquisition.Result.Reason);
            }
            var after = EvictAll(other);
            Assert.That(after.Where(x => x.Key == UnitOriginFixture.Identity("common")).Select(x => x.Status),
                Is.EqualTo(new[] { ContentDeleteStatus.Deleted }), "lease を返した後は消せる: " + Describe(after));
        }

        public enum SecondEnds { Fails, Canceled }

        [Test]
        public async Task AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease([Values] SecondEnds end)
        {
            var (index, gate) = UnitOrigin();
            using var cancellation = new CancellationTokenSource();
            var hold = gate.Hold(UnitOriginFixture.Identity("boot"), "transport.json");
            var running = AcquirePair(index, gate, _fixture.Store(), token: cancellation.Token);
            await Reached(hold.Reached, running, "2 つ目の単位の事前の読み");
            if (end == SecondEnds.Fails) hold.Fail(new IOException("fixture source failure"));
            else
            {
                cancellation.Cancel();
                hold.Release();
            }
            using (var acquisition = await running)
                Assert.That(acquisition.Result.State, Is.EqualTo(end == SecondEnds.Fails ? ContentUnitAcquisitionState.UnitFailed : ContentUnitAcquisitionState.Canceled),
                    acquisition.Result.Reason);
            var after = EvictAll(Observer());
            Assert.That(after.Where(x => x.Key == UnitOriginFixture.Identity("common")).Select(x => x.Status),
                Is.EqualTo(new[] { ContentDeleteStatus.Deleted }), "取得が返った後は 1 つ目の lease が返っている: " + Describe(after));
        }

        [Test]
        public async Task AC9_UsageRecordFailsAfterPublishing_TheUnitKeepsItsLease()
        {
            var (index, gate) = UnitOrigin();
            var store = _fixture.Store();
            // 利用の記録を読めなくする（判定できない記録は書き換えない = 記録の失敗）。
            Directory.CreateDirectory(Path.Combine(_fixture.CacheRoot, "control"));
            var usage = Path.Combine(_fixture.CacheRoot, "control", "usage.json");
            File.WriteAllText(usage, "{}");
            var blocker = new FileStream(usage, FileMode.Open, FileAccess.Read, FileShare.None);
            _cleanup.Add(blocker);
            using var acquisition = await AcquirePair(index, gate, store, new[] { "common" });
            Assert.That(acquisition.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), acquisition.Result.Reason);
            Assert.That(acquisition.Result.Units.Single().Result.UsageRecord, Is.EqualTo(ContentUsageRecordOutcome.Failed));
            var during = EvictAll(Observer());
            Assert.That(during.Where(x => x.Key == UnitOriginFixture.Identity("common")).Select(x => x.Status),
                Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }), Describe(during));
        }

        // 最後の単位の公開の区間の中（rename の後）で呼び手が取り消す。公開の後の観測は取消を見ないので、組は Acquired で、
        // 全ての単位の lease を持って返る（取消で成功した公開を Canceled にし、lease を捨てない。I5）。
        [Test]
        public async Task AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease()
        {
            var (index, gate) = UnitOrigin();
            var store = _fixture.Store();
            using var cancellation = new CancellationTokenSource();
            var published = 0;
            store.InstallHooks = new ContentInstallHooks { RecordDeleting = _ => { if (Interlocked.Increment(ref published) == Pair.Length) cancellation.Cancel(); } };
            using (var acquisition = await AcquirePair(index, gate, store, token: cancellation.Token))
            {
                Assert.That(published, Is.EqualTo(Pair.Length), "両方の単位を公開し、最後の公開の区間の中で取り消した");
                Assert.That(cancellation.IsCancellationRequested, Is.True);
                Assert.That(acquisition.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), acquisition.Result.Reason);
                var during = EvictAll(Observer());
                foreach (var unit in Pair)
                    Assert.That(during.Where(x => x.Key == UnitOriginFixture.Identity(unit)).Select(x => x.Status),
                        Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }), unit + " は組の lease で守られる: " + Describe(during));
            }
            var after = EvictAll(Observer());
            Assert.That(after.Where(x => x.Key == UnitOriginFixture.Identity("common")).Select(x => x.Status),
                Is.EqualTo(new[] { ContentDeleteStatus.Deleted }), "lease を返した後は消せる: " + Describe(after));
        }

        // ─── AC12: path の別名（8.3 の短い名前か subst の drive）で開いた store の間でも保護が効く ───

        [Test]
        public async Task AC12_ReadLeaseThroughTheLongName_ProtectsAgainstEvictionThroughTheAlias()
        {
            using var alias = CacheRootAlias.Create(_fixture.Root);
            TestContext.WriteLine(alias.Describe());
            var digest = OriginFixture.Publish(OriginRoot, "r1");
            var longStore = new ContentCacheStore(alias.LongPath);
            var installed = await new ContentInstaller(longStore).InstallAsync(
                new ContentInstallRequest(digest, OriginFixture.Set, "r1", OriginFixture.Target, OriginFixture.UnityVersion, 2, 1024 * 1024),
                new LocalContentArtifactSource(Path.Combine(OriginRoot, "r1")), CancellationToken.None);
            var aliasStore = new ContentCacheStore(alias.AliasPath);

            using (ContentRevisionGate.AcquireRead("r1", OriginFixture.Target, installed.ContentPath))
            {
                var during = EvictAll(aliasStore);
                Assert.That(Directory.Exists(installed.ContentPath), Is.True, alias.Describe());
                Assert.That(during.Where(x => x.Key == "r1").Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }),
                    alias.Describe() + " " + Describe(during));
            }
            var after = EvictAll(aliasStore);
            Assert.That(after.Where(x => x.Key == "r1").Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.Deleted }), Describe(after));
        }

        [Test]
        public async Task AC12_LiveReservationThroughTheLongName_SurvivesTheSweepThroughTheAlias()
        {
            using var alias = CacheRootAlias.Create(_fixture.Root);
            TestContext.WriteLine(alias.Describe());
            var digest = Publish("ra", 40, 50);
            var source = Source("ra");
            var hold = source.Hold("content/f1.bin");
            var install = Task.Run(() => new ContentInstaller(new ContentCacheStore(alias.LongPath)).InstallAsync(Request("ra", digest), source, CancellationToken.None));
            await Reached(hold.Reached, install, "content の読み");
            var aliasStore = new ContentCacheStore(alias.AliasPath);
            var results = aliasStore.Evict(long.MaxValue);
            Assert.That(results.Where(x => x.Area == ContentCacheArea.Staging).Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }),
                alias.Describe() + " " + Describe(results));
            Assert.That(Directory.GetDirectories(Path.Combine(alias.LongPath, "staging")).Length, Is.EqualTo(1), "生きている staging は消えない");
            hold.Release();
            Assert.That((await install).AlreadyInstalled, Is.False);
        }

        // ─── AC15: admission の容量の確保と予約の作成は 1 つの区間 ───

        [Test]
        public async Task AC15_AdmissionHooksAreInsideOneSection()
        {
            var digest = Publish("ra", 40);
            var store = _fixture.Store();
            var sections = new List<long>();
            var observations = new List<string>();
            store.InstallHooks = new ContentInstallHooks
            {
                CapacityReserved = section =>
                {
                    sections.Add(section);
                    observations.Add(ObserveBusy("capacity"));
                },
                LivenessCreated = (section, staging) =>
                {
                    sections.Add(section);
                    observations.Add(ObserveBusy("liveness"));
                    observations.Add(Directory.Exists(staging) ? "directory-before-liveness" : "directory-after-liveness");
                    observations.Add(File.Exists(staging + ContentStagingReservation.LockSuffix) ? "liveness-file" : "no-liveness-file");
                },
            };
            var result = await Install(store, "ra", digest, Source("ra"));
            Assert.That(result.AlreadyInstalled, Is.False, "止めた点を進めると install は続く");
            Assert.That(observations, Is.EqualTo(new[] { "capacity:Busy", "liveness:Busy", "directory-after-liveness", "liveness-file" }));
            Assert.That(sections.Count, Is.EqualTo(2));
            Assert.That(sections.Distinct().Count(), Is.EqualTo(1), "2 つの口の区間の番号が同じ（間で lock を返して取り直していない）");
        }

        private string ObserveBusy(string point)
        {
            try
            {
                Observer().Inspect();
                return point + ":Succeeded";
            }
            catch (ContentDeliveryException ex) { return point + ":" + ex.Code; }
        }

        [Test]
        public void AC15_AsyncDelegatesAreRejectedBeforeTheSection()
        {
            var root = new ContentCacheStore(_fixture.CacheRoot).RootPath;
            var before = ContentCacheLock.Sections;
            Assert.Throws<InvalidOperationException>(() => ContentCacheLock.Run(root, () => Task.CompletedTask));
            Assert.Throws<InvalidOperationException>(() => ContentCacheLock.Run(root, async () => { await Task.Yield(); }));
            Action asyncAction = async () => await Task.Yield();
            Assert.Throws<InvalidOperationException>(() => ContentCacheLock.Run(root, asyncAction));
            Assert.That(ContentCacheLock.Sections, Is.EqualTo(before), "区間を始めていない");
            Assert.That(ContentCacheLock.Run(root, () => 1), Is.EqualTo(1));
        }

        // ─── 共有の道具 ───

        /// <summary>Evict(0) の結果（予算を満たせずに投げた時も、その削除の結果）。</summary>
        internal static IReadOnlyList<ContentDeleteResult> EvictAll(ContentCacheStore store)
        {
            try { return store.Evict(0); }
            catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.BudgetUnsatisfied)
            {
                return (IReadOnlyList<ContentDeleteResult>)ex.Data["DeletionResults"]!;
            }
        }

        internal static string Describe(IEnumerable<ContentDeleteResult> results)
            => string.Join("; ", results.Select(x => x.Area + " " + x.Key + " " + x.Status + " (" + x.Reason + ")"));

        /// <summary>
        /// 取得口の包み。選んだ相対 path の最初の開きを、test が解くまで止める（止まったことを signal で知らせ、失敗させることもできる）。
        /// 開きの回数を path ごとに数え、渡した stream の破棄を記録する。
        /// </summary>
        internal sealed class GateSource : IContentArtifactSource
        {
            private readonly IContentArtifactSource _inner;
            private readonly List<Holding> _holds = new();
            private readonly Dictionary<string, int> _opens = new(StringComparer.Ordinal);
            private readonly List<string> _disposed = new();

            internal GateSource(IContentArtifactSource inner) => _inner = inner;

            internal sealed class Holding
            {
                private readonly TaskCompletionSource<bool> _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
                private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
                internal Holding(string path) => Path = path;
                internal string Path { get; }
                internal Task Reached => _reached.Task;
                internal Task Released => _release.Task;
                internal void Arrive() => _reached.TrySetResult(true);
                internal void Release() => _release.TrySetResult(true);
                internal void Fail(Exception error) => _release.TrySetException(error);
            }

            internal Holding Hold(string path)
            {
                var holding = new Holding(path);
                Adopt(holding);
                return holding;
            }

            internal void Adopt(Holding holding)
            {
                lock (_holds) _holds.Add(holding);
            }

            internal int Opens(string path)
            {
                lock (_opens) return _opens.TryGetValue(path, out var count) ? count : 0;
            }

            /// <summary>破棄された stream の path（破棄の順）。</summary>
            internal string[] Disposed()
            {
                lock (_disposed) return _disposed.ToArray();
            }

            public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                lock (_opens) _opens[relativePath] = (_opens.TryGetValue(relativePath, out var count) ? count : 0) + 1;
                Holding? holding;
                lock (_holds)
                {
                    holding = _holds.FirstOrDefault(x => x.Path == relativePath);
                    if (holding != null) _holds.Remove(holding);
                }
                if (holding != null)
                {
                    holding.Arrive();
                    await holding.Released;
                }
                return new Tracked(this, relativePath, await _inner.OpenReadAsync(relativePath, cancellationToken));
            }

            public void Dispose() => _inner.Dispose();

            private sealed class Tracked : Stream
            {
                private readonly GateSource _owner;
                private readonly string _path;
                private readonly Stream _inner;
                internal Tracked(GateSource owner, string path, Stream inner) { _owner = owner; _path = path; _inner = inner; }
                public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
                    => _inner.ReadAsync(buffer, offset, count, cancellationToken);
                public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
                protected override void Dispose(bool disposing)
                {
                    if (disposing)
                    {
                        _inner.Dispose();
                        lock (_owner._disposed) _owner._disposed.Add(_path);
                    }
                    base.Dispose(disposing);
                }
                public override bool CanRead => true;
                public override bool CanSeek => false;
                public override bool CanWrite => false;
                public override long Length => throw new NotSupportedException();
                public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
                public override void Flush() { }
                public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
                public override void SetLength(long value) => throw new NotSupportedException();
                public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            }
        }

        /// <summary>
        /// 取得元の包み。選んだ entry の選んだ相対 path の読みの開きを、test が解くまで止める（止まったことを signal で知らせる）。
        /// </summary>
        internal sealed class GateOrigin : IContentOrigin
        {
            private readonly IContentOrigin _inner;
            private readonly List<(string Revision, GateSource.Holding Holding)> _holds = new();

            internal GateOrigin(IContentOrigin inner) => _inner = inner;

            public string Id => _inner.Id;

            /// <summary>entry の revision と相対 path の最初の開きを止める。</summary>
            internal GateSource.Holding Hold(string revision, string path)
            {
                var holding = new GateSource.Holding(path);
                lock (_holds) _holds.Add((revision, holding));
                return holding;
            }

            public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken) => _inner.FindAsync(query, cancellationToken);

            public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry)
            {
                var source = new GateSource(_inner.OpenArtifacts(entry));
                lock (_holds)
                    foreach (var (revision, holding) in _holds.Where(x => x.Revision == entry.Revision).ToArray())
                    {
                        _holds.Remove((revision, holding));
                        source.Adopt(holding);
                    }
                return source;
            }
        }

        /// <summary>
        /// cache root の長い名前と別名。8.3 の短い名前が長い名前と違えばそれを、違わなければ subst の drive を使う。
        /// どちらも作れない環境では証拠不足として扱う（合格にしない）。
        /// </summary>
        internal sealed class CacheRootAlias : IDisposable
        {
            private readonly string? _substDrive;

            private CacheRootAlias(string longPath, string aliasPath, string kind, string? substDrive)
            {
                LongPath = longPath;
                AliasPath = aliasPath;
                Kind = kind;
                _substDrive = substDrive;
            }

            internal string LongPath { get; }
            internal string AliasPath { get; }
            internal string Kind { get; }

            internal string Describe() => Kind + ": " + LongPath + " = " + AliasPath;

            internal static CacheRootAlias Create(string parent)
            {
                var longPath = Path.Combine(parent, "long-named-cache-root");
                Directory.CreateDirectory(longPath);
                var shortPath = ShortPath(longPath);
                if (shortPath != null && !string.Equals(shortPath.TrimEnd('\\'), longPath.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    return new CacheRootAlias(longPath, shortPath, "8.3", null);
                foreach (var letter in "QRSTUVWXYZ")
                {
                    var drive = letter + ":";
                    if (Directory.Exists(drive + "\\")) continue;
                    if (RunSubst("\"" + drive + "\" \"" + longPath + "\"") != 0) continue;
                    if (Directory.Exists(drive + "\\")) return new CacheRootAlias(longPath, drive + "\\", "subst", drive);
                    RunSubst(drive + " /D");
                }
                Assert.Inconclusive("Neither an 8.3 short name nor a subst drive could be made for " + longPath + "; the alias case is not evidenced.");
                throw new InvalidOperationException();
            }

            public void Dispose()
            {
                if (_substDrive != null) RunSubst(_substDrive + " /D");
            }

            private static int RunSubst(string arguments)
            {
                using var process = Process.Start(new ProcessStartInfo("subst.exe", arguments) { UseShellExecute = false, CreateNoWindow = true })!;
                process.WaitForExit();
                return process.ExitCode;
            }

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            private static extern uint GetShortPathName(string longPath, StringBuilder shortPath, uint length);

            private static string? ShortPath(string path)
            {
                var buffer = new StringBuilder(1024);
                var length = GetShortPathName(path, buffer, (uint)buffer.Capacity);
                return length == 0 || length >= buffer.Capacity ? null : buffer.ToString();
            }
        }

        /// <summary>現在の user の Deny の ACL（icacls）。破棄で外す。</summary>
        internal sealed class Acl : IDisposable
        {
            private readonly List<string> _denied = new();

            internal void Deny(string path, string rights)
            {
                Assert.That(Run("\"" + path + "\" /deny \"" + Account + "\":(" + rights + ")"), Is.Zero, "icacls /deny failed");
                _denied.Add(path);
            }

            public void Dispose()
            {
                for (var i = _denied.Count - 1; i >= 0; i--) Run("\"" + _denied[i] + "\" /remove:d \"" + Account + "\"");
                _denied.Clear();
            }

            private static string Account => Environment.UserDomainName + "\\" + Environment.UserName;

            private static int Run(string arguments)
            {
                using var process = Process.Start(new ProcessStartInfo("icacls", arguments)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                })!;
                process.StandardOutput.ReadToEnd();
                process.StandardError.ReadToEnd();
                process.WaitForExit();
                return process.ExitCode;
            }
        }
    }
}
