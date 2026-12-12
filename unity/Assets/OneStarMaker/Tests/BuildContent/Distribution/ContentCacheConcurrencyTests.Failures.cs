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
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    // 失敗経路の受け入れ条件（AC5〜AC8・AC13）。
    public sealed partial class ContentCacheConcurrencyTests
    {
        // ─── AC5: 片付けの段 (1) と Clear は予約の生存 × 記録で分ける ───

        public enum Liveness { Live, Dead, Undetermined }
        public enum Record { Valid, Missing, Corrupt }
        public enum Cleaner { Sweep, Clear }

        [Test]
        public async Task AC5_StagingIsKeptOrRemovedByLiveness([Values] Liveness liveness, [Values] Record record, [Values] Cleaner cleaner)
        {
            var digest1 = Publish("r1", 30);
            await Install(_fixture.Store(), "r1", digest1, Source("r1"));
            var (_, guid) = FakeReservation("rx", new string('c', 64), 100, live: liveness == Liveness.Live,
                record: record == Record.Corrupt ? "{ not json" : null);
            var lockPath = Path.Combine(StagingRoot, guid + ContentStagingReservation.LockSuffix);
            var recordPath = Path.Combine(StagingRoot, guid + ContentStagingReservation.RecordSuffix);
            if (record == Record.Missing) File.Delete(recordPath);
            if (liveness == Liveness.Undetermined)
            {
                File.WriteAllBytes(lockPath, Array.Empty<byte>());
                var acl = new Acl();
                _cleanup.Add(acl);
                acl.Deny(lockPath, "F");
            }
            var installedBytes = TreeBytes(Path.Combine(_fixture.CacheRoot, "installed"));

            var results = cleaner == Cleaner.Sweep ? Observer().Evict(long.MaxValue) : Observer().Clear(CancellationToken.None);

            var staging = results.Where(x => x.Area == ContentCacheArea.Staging && x.Key == guid).Select(x => x.Status).Distinct().ToArray();
            // 在否は親の列挙で見る（Deny の ACL の付いた file の属性の読みは拒まれうる）。
            var listed = Directory.GetFileSystemEntries(StagingRoot).Select(Path.GetFileName).ToArray();
            if (liveness == Liveness.Dead)
            {
                Assert.That(listed, Is.Empty, "死んだ予約の 3 つの物は消える: " + Describe(results));
                Assert.That(staging, Is.All.EqualTo(ContentDeleteStatus.Deleted), Describe(results));
                Assert.That(Observer().Inspect().UsedBytes, Is.EqualTo(cleaner == Cleaner.Clear ? 0 : installedBytes), "使用量・予約に数えない");
                return;
            }
            Assert.That(listed, Does.Contain(guid), "生きている・判定できない予約の staging は残る");
            Assert.That(listed, Does.Contain(guid + ContentStagingReservation.LockSuffix));
            Assert.That(listed.Contains(guid + ContentStagingReservation.RecordSuffix), Is.EqualTo(record != Record.Missing));
            Assert.That(staging, Is.EqualTo(new[] { liveness == Liveness.Live ? ContentDeleteStatus.DeferredBusy : ContentDeleteStatus.Undetermined }),
                Describe(results));
            if (cleaner == Cleaner.Clear) return;
            var snapshot = Observer().Inspect();
            if (liveness == Liveness.Live && record == Record.Valid)
            {
                Assert.That(snapshot.UsedBytes, Is.EqualTo(installedBytes + 100), "生きている予約は予約の bytes で数え、staging を歩かない");
                Assert.That(snapshot.UsageComplete, Is.True);
                return;
            }
            Assert.That(snapshot.UsageComplete, Is.False, "使用量の分からない予約が在る");
            var digest2 = Publish("r2", 30);
            var error = await Thrown<ContentDeliveryException>(Install(Observer(), "r2", digest2, Source("r2")));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.UsageUnknown), "新しい予約は作らない");
            Assert.That((await Install(Observer(), "r1", digest1, Source("r1"))).AlreadyInstalled, Is.True, "予約の要らない再利用は続く");
        }

        [Test]
        public void AC5_LeftoversWithoutLivenessAreRemoved()
        {
            var (_, recordOnly) = FakeReservation("rx", new string('c', 64), 100, live: false, directory: false);
            var (_, directoryOnly) = FakeReservation("ry", new string('c', 64), 100, live: false);
            File.Delete(Path.Combine(StagingRoot, directoryOnly + ContentStagingReservation.RecordSuffix));
            var unmarked = Path.Combine(StagingRoot, "not-a-guid");
            Directory.CreateDirectory(unmarked);
            File.WriteAllText(Path.Combine(unmarked, "x.bin"), "x");

            Observer().Evict(long.MaxValue);

            Assert.That(Directory.GetFileSystemEntries(StagingRoot), Is.Empty, "記録だけ・directory だけの guid と印の読めない staging は消える");
            Assert.That(recordOnly.Length + directoryOnly.Length, Is.EqualTo(64));
        }

        // ─── AC6: install の切れ目ごとの失敗の後に、予約と staging が収束する ───

        public enum Cut { RecordWrite, AfterAdmission, SourceRead, Hashing, AfterHash, Rename, Cancel }

        [Test]
        public async Task AC6_FailureAtEachCut_LeavesNoReservation([Values] Cut cut)
        {
            var digest = Publish("ra", 40, 50);
            var store = _fixture.Store();
            var usedBefore = Observer().Inspect().UsedBytes;
            var source = Source("ra");
            var injected = 0;
            using var cancellation = new CancellationTokenSource();
            GateSource.Holding? hold = null;
            var hooks = new ContentInstallHooks();
            switch (cut)
            {
                case Cut.RecordWrite:
                    hooks.RecordWriting = _ => { injected++; throw new IOException("fixture record write failure"); };
                    break;
                case Cut.AfterAdmission:
                    hooks.Point = (point, _) => { if (point == ContentInstallPoint.Admitted) { injected++; throw new IOException("fixture after admission"); } };
                    break;
                case Cut.SourceRead:
                case Cut.Cancel:
                    hold = source.Hold("content/f1.bin");
                    break;
                case Cut.Hashing:
                    ContentDeliveryFiles.VerifyTreeObserved = root =>
                    {
                        if (!root.StartsWith(StagingRoot, StringComparison.OrdinalIgnoreCase)) return;
                        injected++;
                        throw new IOException("fixture hash failure");
                    };
                    break;
                case Cut.AfterHash:
                    hooks.Point = (point, _) => { if (point == ContentInstallPoint.Verified) { injected++; throw new IOException("fixture after hash"); } };
                    break;
                case Cut.Rename:
                    store.MoveDirectory = (_, _) => { injected++; throw new IOException("fixture rename failure"); };
                    break;
            }
            store.InstallHooks = hooks;
            var install = Install(store, "ra", digest, source, token: cancellation.Token);
            if (hold != null)
            {
                await Reached(hold.Reached, install, "content の読み");
                injected++;
                if (cut == Cut.SourceRead) hold.Fail(new IOException("fixture source failure"));
                else
                {
                    cancellation.Cancel();
                    hold.Release();
                }
            }
            if (cut == Cut.Cancel) await Thrown<OperationCanceledException>(install);
            else await Thrown<ContentDeliveryException>(install);
            Assert.That(injected, Is.GreaterThan(0), "注入の口が呼ばれた");
            AssertConverged(usedBefore);
            Assert.That(Directory.Exists(Final("ra")), Is.False);
        }

        // 失敗の後の片付けで、予約の 3 つの物が 0 になり、使用量が install の前と同じ。生存の file は閉じている（無いか、排他で開ける）。
        private void AssertConverged(long usedBefore)
        {
            foreach (var lockFile in Directory.Exists(StagingRoot) ? Directory.GetFiles(StagingRoot, "*" + ContentStagingReservation.LockSuffix) : Array.Empty<string>())
                using (new FileStream(lockFile, FileMode.Open, FileAccess.Read, FileShare.None)) { }
            Observer().Evict(long.MaxValue);
            Assert.That(Directory.Exists(StagingRoot) ? Directory.GetFileSystemEntries(StagingRoot) : Array.Empty<string>(), Is.Empty);
            Assert.That(Observer().Inspect().UsedBytes, Is.EqualTo(usedBefore));
        }

        [TestCase(true, TestName = "AC6_PublishLeaseRejected_WaitsAndPublishesTheSameStaging")]
        [TestCase(false, TestName = "AC6_PublishLeaseRejectedUntilTheLimit_IsBusyAndNotPublished")]
        public async Task AC6_PublishLease(bool released)
        {
            var digest = Publish("ra", 40);
            var usedBefore = Observer().Inspect().UsedBytes;
            // 同じ revision 名の別の contentSet の entry の削除の lease（identity の key が衝突する）。
            var other = Path.Combine(_fixture.Root, "other-cache", "installed", "other", "ra", "content");
            Assert.That(ContentRevisionGate.TryAcquireDelete("ra", OriginFixture.Target, other, out var deletion, out _), Is.True);
            _cleanup.Add(deletion!);
            var source = Source("ra");
            var install = Install(_fixture.Store(), "ra", digest, source);
            await Reached(_waiting.Entered(ContentCacheWaitKind.PublishLease), install, "公開の lease の待ち");
            if (released)
            {
                deletion!.Dispose();
                _waiting.Wake();
                Assert.That((await install).AlreadyInstalled, Is.False);
                Assert.That(source.Opens("content/f0.bin"), Is.EqualTo(1), "同じ staging で公開する（取得元の読みは 1 回）");
                return;
            }
            _waiting.Advance(ContentCacheWaiting.DefaultLimit);
            var error = await Thrown<ContentDeliveryException>(install);
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.Busy));
            Assert.That(Directory.Exists(Final("ra")), Is.False, "lease 無しで公開しない");
            AssertConverged(usedBefore);
        }

        // 公開の lease の待ちは、実際に待っている間だけ呼び手の取消を見る（A1-1 (c)）。待ちに入った後の取消と、最後の読みの後・待ちの前に
        // 来ていた取消のどちらも Canceled で、staging と予約は installer 自身が片付ける（片付けの sweep の前に staging が空）。
        // 取消の後に偽の時計を上限まで進めるので、取消を見ない実装は時間に依らず Busy になって赤になる。
        [TestCase(false, TestName = "AC6_PublishLeaseWaitCanceled_IsCanceledAndLeavesNoReservation")]
        [TestCase(true, TestName = "AC6_PublishLeaseWaitCanceledBeforeTheWait_IsCanceledAndLeavesNoReservation")]
        public async Task AC6_PublishLeaseWaitCanceled(bool canceledBeforeTheWait)
        {
            var digest = Publish("ra", 40);
            var usedBefore = Observer().Inspect().UsedBytes;
            var other = Path.Combine(_fixture.Root, "other-cache", "installed", "other", "ra", "content");
            Assert.That(ContentRevisionGate.TryAcquireDelete("ra", OriginFixture.Target, other, out var deletion, out _), Is.True);
            _cleanup.Add(deletion!);
            using var cancellation = new CancellationTokenSource();
            var store = _fixture.Store();
            var verified = 0;
            if (canceledBeforeTheWait)
                store.InstallHooks = new ContentInstallHooks
                {
                    Point = (point, _) => { if (point == ContentInstallPoint.Verified) { verified++; cancellation.Cancel(); } },
                };
            var install = Install(store, "ra", digest, Source("ra"), token: cancellation.Token);
            if (!canceledBeforeTheWait)
            {
                await Reached(_waiting.Entered(ContentCacheWaitKind.PublishLease), install, "公開の lease の待ち");
                cancellation.Cancel();
            }
            else
            {
                // 取消を見る待ちは待ちに入る前に投げる（Entered は来ない）。取消を見ない待ちは待ちに入るので、その後に時計を進める。
                await Task.WhenAny(install, _waiting.Entered(ContentCacheWaitKind.PublishLease));
            }
            _waiting.Advance(ContentCacheWaiting.DefaultLimit);
            await Thrown<OperationCanceledException>(install);
            if (canceledBeforeTheWait) Assert.That(verified, Is.EqualTo(1), "取消は全 hash の後（最後の読みの後）に来た");
            Assert.That(Directory.Exists(Final("ra")), Is.False, "取り消した install は公開しない");
            Assert.That(Directory.Exists(StagingRoot) ? Directory.GetFileSystemEntries(StagingRoot) : Array.Empty<string>(), Is.Empty,
                "installer が staging・予約の記録・生存の file を片付けた");
            AssertConverged(usedBefore);
        }

        // 公開の区間の中（rename の後）で呼び手が取り消す。公開の後の観測（Finish）は取消を見ないので、取得は Acquired で、
        // 検証した entry の読みの lease を持って返る（成功した公開を Canceled にし、lease を捨てない。A1-5・I5）。
        [Test]
        public async Task AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease()
        {
            var digest = Publish("ra", 40);
            var store = _fixture.Store();
            using var cancellation = new CancellationTokenSource();
            var published = 0;
            store.InstallHooks = new ContentInstallHooks { RecordDeleting = _ => { published++; cancellation.Cancel(); } };
            using (var held = await Task.Run(() => ContentAcquisition.AcquireHeldAsync(_fixture.Request(new ContentPin("ra", digest)),
                       new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", OriginRoot)) }, store, cancellation.Token)))
            {
                Assert.That(published, Is.EqualTo(1), "公開の区間の中で取り消した");
                Assert.That(held.Result.State, Is.EqualTo(ContentAcquisitionState.Acquired), held.Result.Reason);
                Assert.That(held.IsHolding, Is.True, "読みの lease を持って返る");
                var during = EvictAll(Observer());
                Assert.That(during.Where(x => x.Key == "ra").Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }), Describe(during));
            }
            var after = EvictAll(Observer());
            Assert.That(after.Where(x => x.Key == "ra").Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.Deleted }),
                "保持を返した後は消せる: " + Describe(after));
        }

        [TestCase(true, TestName = "AC6_RecordDeletionFailsAfterRename_StaysInstalledWithTheLease")]
        [TestCase(false, TestName = "AC6_UsageRecordFailsAfterRename_StaysInstalledWithTheLease")]
        public async Task AC6_FailureAfterRename(bool recordDeletion)
        {
            var digest = Publish("ra", 40);
            var store = _fixture.Store();
            var injected = 0;
            if (recordDeletion)
                store.InstallHooks = new ContentInstallHooks { RecordDeleting = _ => { injected++; throw new IOException("fixture record deletion failure"); } };
            else
            {
                Directory.CreateDirectory(Path.Combine(_fixture.CacheRoot, "control"));
                var usage = Path.Combine(_fixture.CacheRoot, "control", "usage.json");
                File.WriteAllText(usage, "{}");
                _cleanup.Add(new FileStream(usage, FileMode.Open, FileAccess.Read, FileShare.None));
                injected++;
            }
            using (var leased = await Task.Run(() => new ContentInstaller(store).InstallLeasedAsync(Request("ra", digest), Source("ra"), CancellationToken.None)))
            {
                Assert.That(leased.Result.AlreadyInstalled, Is.False, "公開した install を失敗にしない");
                if (!recordDeletion) Assert.That(leased.Result.UsageRecord, Is.EqualTo(ContentUsageRecordOutcome.Failed));
                Assert.That(ContentRevisionGate.TryAcquireDelete("ra", OriginFixture.Target, Path.Combine(Final("ra"), "content"), out var probe, out _), Is.False,
                    "読みの lease を持って返る");
                probe?.Dispose();
            }
            Assert.That(injected, Is.GreaterThan(0));
            Observer().Evict(long.MaxValue);
            Assert.That(Directory.Exists(StagingRoot) ? Directory.GetFileSystemEntries(StagingRoot) : Array.Empty<string>(), Is.Empty, "残った記録は次の片付けで消える");
        }

        // ─── AC7: 検証した staging は公開まで守られ、検証の前の書き換えは公開されない ───

        [Test]
        public async Task AC7_VerifiedStagingSurvivesClearAndSweep_AndPublishes()
        {
            var digest = Publish("ra", 40, 50);
            var store = _fixture.Store();
            var source = Source("ra");
            using var gate = new SemaphoreSlim(0);
            var verified = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var closedBeforeHash = false;
            ContentDeliveryFiles.VerifyTreeObserved = root =>
            {
                if (root.StartsWith(StagingRoot, StringComparison.OrdinalIgnoreCase)) closedBeforeHash = source.Disposed().Contains("content/f1.bin");
            };
            store.InstallHooks = new ContentInstallHooks
            {
                Point = (point, _) =>
                {
                    if (point != ContentInstallPoint.Verified) return;
                    verified.TrySetResult(true);
                    gate.Wait();
                },
            };
            var install = Install(store, "ra", digest, source);
            await Reached(verified.Task, install, "全 hash の後・公開の前");
            Assert.That(closedBeforeHash, Is.True, "最後の content の stream を閉じた後に全 hash を始める");
            Observer().Clear(CancellationToken.None);
            Observer().Evict(long.MaxValue);
            Assert.That(Directory.GetDirectories(StagingRoot).Length, Is.EqualTo(1), "A の staging は消えない");
            gate.Release();
            Assert.That((await install).AlreadyInstalled, Is.False);
            Assert.DoesNotThrow(() => Observer().ValidateInstalled(Final("ra"), digest, OriginFixture.Set, "ra", OriginFixture.Target));
        }

        [Test]
        public async Task AC7_StagingRewrittenBeforeTheHash_IsNotPublished()
        {
            var digest = Publish("ra", 40, 50);
            var source = Source("ra");
            var hold = source.Hold("content/f1.bin");
            var install = Install(_fixture.Store(), "ra", digest, source);
            await Reached(hold.Reached, install, "2 つ目の content の読み");
            var written = Directory.GetFiles(StagingRoot, "f0.bin", SearchOption.AllDirectories).Single();
            var bytes = File.ReadAllBytes(written);
            bytes[0] ^= 0xFF;
            File.WriteAllBytes(written, bytes);
            hold.Release();
            var error = await Thrown<ContentDeliveryException>(install);
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
            Assert.That(Directory.Exists(Final("ra")), Is.False);
        }

        // ─── AC8: 再利用・到着点・登録の前の検証の全 hash は lock の外で、読みの lease の中 ───

        public enum Judge { Reuse, Arrival, Validate }

        [Test]
        public async Task AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease([Values] Judge judge)
        {
            var digest = Publish("ra", 40);
            await Install(_fixture.Store(), "ra", digest, Source("ra"));
            using var gate = new SemaphoreSlim(0);
            var hashing = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var once = 0;
            ContentDeliveryFiles.VerifyTreeObserved = root =>
            {
                if (!root.StartsWith(Final("ra"), StringComparison.OrdinalIgnoreCase) || Interlocked.Exchange(ref once, 1) != 0) return;
                hashing.TrySetResult(true);
                gate.Wait();
            };
            var store = new ContentCacheStore(_fixture.CacheRoot);
            Task running = judge switch
            {
                Judge.Reuse => Install(store, "ra", digest, Source("ra")),
                Judge.Arrival => Task.Run(() => ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin("ra", digest)),
                    new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", OriginRoot)) }, store, CancellationToken.None)),
                _ => Task.Run(() => store.ValidateInstalled(Final("ra"), digest, OriginFixture.Set, "ra", OriginFixture.Target)),
            };
            await Reached(hashing.Task, running, "全 hash");

            Assert.DoesNotThrow(() => Observer().Inspect(), "上限 0 の Inspect は lock の外で成功する");
            var evicted = EvictAll(Observer());
            Assert.That(evicted.Where(x => x.Key == "ra").Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }), Describe(evicted));
            var cleared = Observer().Clear(CancellationToken.None);
            Assert.That(cleared.Where(x => x.Key == "ra").Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }), Describe(cleared));
            Assert.That(Directory.Exists(Final("ra")), Is.True);
            gate.Release();
            await running;
            if (running is Task<ContentAcquisitionResult> acquisition)
                Assert.That(acquisition.Result.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), acquisition.Result.Reason);
        }

        // ─── AC13: Clear・Verify は entry ごとの区間、修理は所有者を 1 つに決める ───

        [TestCase(true, TestName = "AC13_VerifyHashingTheSecondEntry_LetsOthersProceed")]
        [TestCase(false, TestName = "AC13_ClearBetweenEntries_LetsOthersProceed")]
        public async Task AC13_Maintenance(bool verify)
        {
            var digest1 = Publish("r1", 30);
            var digest2 = Publish("r2", 30);
            var digest3 = Publish("r3", 30);
            await Install(_fixture.Store(), "r1", digest1, Source("r1"));
            await Install(_fixture.Store(), "r2", digest2, Source("r2"));
            using var gate = new SemaphoreSlim(0);
            var stopped = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var store = _fixture.Store();
            var count = 0;
            if (verify)
                ContentDeliveryFiles.VerifyTreeObserved = root =>
                {
                    if (!root.Contains(Path.Combine("installed", OriginFixture.Set)) || Interlocked.Increment(ref count) != 2) return;
                    stopped.TrySetResult(true);
                    gate.Wait();
                };
            else
                store.MaintenanceEntryProcessed = _ =>
                {
                    if (Interlocked.Increment(ref count) != 1) return;
                    stopped.TrySetResult(true);
                    gate.Wait();
                };
            Task running = verify ? Task.Run(() => store.Verify(CancellationToken.None)) : Task.Run(() => store.Clear(CancellationToken.None));
            await Reached(stopped.Task, running, verify ? "2 つ目の entry の全 hash" : "entry の間");
            Assert.DoesNotThrow(() => Observer().Inspect());
            Assert.That((await Install(Observer(), "r3", digest3, Source("r3"))).AlreadyInstalled, Is.False);
            gate.Release();
            await running;
            if (running is Task<IReadOnlyList<ContentVerifyResult>> verified)
                Assert.That(verified.Result.Select(x => x.Status), Is.All.EqualTo(ContentVerifyStatus.Valid));
        }

        private async Task<string> DamagedEntry(string revision = "rx", int size = 40)
        {
            var digest = Publish(revision, size);
            await Install(_fixture.Store(), revision, digest, Source(revision));
            var payload = Path.Combine(Final(revision), "content", "f0.bin");
            var bytes = File.ReadAllBytes(payload);
            bytes[0] ^= 0xFF;
            File.WriteAllBytes(payload, bytes);
            return digest;
        }

        private Task<ContentAcquisitionResult> Acquire(ContentCacheStore store, string revision, string digest, GateOrigin? origin = null,
            long budget = 1024 * 1024)
            => Task.Run(() => ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin(revision, digest), budget),
                new[] { OriginFixture.Accept((IContentOrigin?)origin ?? ContentOrigins.Directory("o1", OriginRoot)) }, store, CancellationToken.None));

        // (i) A が修理の所有を持ち、削除の lease の中で止まった間に、B が到着点を観測する。
        [Test]
        public async Task AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner()
        {
            var digest = await DamagedEntry();
            var storeA = _fixture.Store();
            using var gate = new SemaphoreSlim(0);
            var leased = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            storeA.QuarantineLeaseAcquired = _ =>
            {
                leased.TrySetResult(true);
                gate.Wait();
            };
            var a = Acquire(storeA, "rx", digest);
            await Reached(leased.Task, a, "A の削除の lease の中");
            var b = Acquire(new ContentCacheStore(_fixture.CacheRoot), "rx", digest);
            await Reached(_waiting.Entered(ContentCacheWaitKind.SameIdentity), b, "B の修理の予約への合流");
            gate.Release();
            var resultA = await a;
            Assert.That((resultA.State, resultA.Repaired), Is.EqualTo((ContentAcquisitionState.Acquired, true)), resultA.Reason);
            _waiting.Wake();
            var resultB = await b;
            Assert.That(resultB.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), resultB.Reason);
        }

        // (ii) B が到着点の判定の全 hash（読みの lease）で止まった間に、A が修理の所有を作る。
        [Test]
        public async Task AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins()
        {
            var digest = await DamagedEntry();
            using var gate = new SemaphoreSlim(0);
            var hashing = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var calls = 0;
            ContentDeliveryFiles.VerifyTreeObserved = root =>
            {
                if (!root.StartsWith(Final("rx"), StringComparison.OrdinalIgnoreCase) || Interlocked.Increment(ref calls) != 1) return;
                hashing.TrySetResult(true);
                gate.Wait();
            };
            var b = Acquire(new ContentCacheStore(_fixture.CacheRoot), "rx", digest);
            await Reached(hashing.Task, b, "B の到着点の全 hash");
            var a = Acquire(_fixture.Store(), "rx", digest);
            await Reached(_waiting.Entered(ContentCacheWaitKind.LeaseConflict), a, "A の削除の lease の待ち");
            gate.Release();
            await Reached(_waiting.Entered(ContentCacheWaitKind.SameIdentity), b, "B の修理の予約への合流");
            _waiting.Wake();
            var resultA = await a;
            Assert.That((resultA.State, resultA.Repaired), Is.EqualTo((ContentAcquisitionState.Acquired, true)), resultA.Reason);
            _waiting.Wake();
            var resultB = await b;
            Assert.That(resultB.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), resultB.Reason);
        }

        // 修理の判定のやり直し（削除の lease の中の全 hash）は lock の外: その全 hash で止めた間の上限 0 の Inspect が成功する（S1）。
        [Test]
        public async Task AC13_RepairRejudgementHash_IsOutsideTheLock()
        {
            var digest = await DamagedEntry();
            var store = _fixture.Store();
            using var gate = new SemaphoreSlim(0);
            var hashing = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var leased = 0;
            var once = 0;
            store.QuarantineLeaseAcquired = _ => Interlocked.Exchange(ref leased, 1);
            ContentDeliveryFiles.VerifyTreeObserved = root =>
            {
                // 削除の lease を取った後の、final の全 hash（判定のやり直し）で 1 回だけ止める。
                if (Volatile.Read(ref leased) == 0 || !root.StartsWith(Final("rx"), StringComparison.OrdinalIgnoreCase)
                    || Interlocked.Exchange(ref once, 1) != 0) return;
                hashing.TrySetResult(true);
                gate.Wait();
            };
            var a = Acquire(store, "rx", digest);
            await Reached(hashing.Task, a, "修理の判定のやり直しの全 hash");
            Exception? observed = null;
            try { Observer().Inspect(); }
            catch (Exception ex) { observed = ex; }
            finally { gate.Release(); }
            Assert.That(observed, Is.Null, "上限 0 の Inspect は判定のやり直しの間も lock の外で成功する");
            var result = await a;
            Assert.That((result.State, result.Repaired), Is.EqualTo((ContentAcquisitionState.Acquired, true)), result.Reason);
        }

        // 隔離の tombstone への rename・物理の削除・利用の行の削除は 1 つの区間: 区間の口（入った時と出る前）が同じ番号で、その間に
        // この process の区間が増えない。入った時は entry と利用の行が在り、出る前には entry・tombstone・利用の行のどれも無い。
        [Test]
        public async Task AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection()
        {
            var digest = await DamagedEntry();
            var store = _fixture.Store();
            var usage = Path.Combine(_fixture.CacheRoot, "control", "usage.json");
            var tombstone = Path.Combine(_fixture.CacheRoot, "tombstone");
            bool HasRow() => File.Exists(usage)
                && JsonUtility.FromJson<ContentUsageFile>(File.ReadAllText(usage)).rows.Any(x => x.contentSet == OriginFixture.Set && x.name == "rx");
            bool HasTombstone() => Directory.Exists(tombstone) && Directory.GetFileSystemEntries(tombstone).Length > 0;
            var entered = new List<(long Section, long Sections, bool Final, bool Row)>();
            var leaving = new List<(long Section, long Sections, bool Final, bool Tombstone, bool Row)>();
            store.QuarantineSectionEntered = section => entered.Add((section, ContentCacheLock.Sections, Directory.Exists(Final("rx")), HasRow()));
            store.QuarantineSectionLeaving = section => leaving.Add((section, ContentCacheLock.Sections, Directory.Exists(Final("rx")), HasTombstone(), HasRow()));

            var result = await Acquire(store, "rx", digest);

            Assert.That((result.State, result.Repaired), Is.EqualTo((ContentAcquisitionState.Acquired, true)), result.Reason);
            Assert.That(entered.Count, Is.EqualTo(1), "隔離の区間に 1 回入る");
            Assert.That(leaving.Count, Is.EqualTo(1), "隔離の 3 つの操作を終えた後、同じ区間の中で出る口を通る");
            Assert.That((entered[0].Final, entered[0].Row), Is.EqualTo((true, true)), "入った時は entry と利用の行が在る");
            Assert.That((leaving[0].Final, leaving[0].Tombstone, leaving[0].Row), Is.EqualTo((false, false, false)),
                "出る前に rename・物理の削除・利用の行の削除を全て終えている");
            Assert.That(leaving[0].Section, Is.EqualTo(entered[0].Section), "同じ区間の番号");
            Assert.That(leaving[0].Sections, Is.EqualTo(entered[0].Sections), "間で lock を返して取り直さない");
        }

        // (iii) 長く続く無関係の読みの lease: 修理は上限で所有を返して Busy、entry は消えず、取得元から読まない。
        [Test]
        public async Task AC13iii_LongLivedLease_RepairGivesUpAtTheLimit()
        {
            var digest = await DamagedEntry();
            var lease = ContentRevisionGate.AcquireRead("rx", OriginFixture.Target, Path.Combine(Final("rx"), "content"));
            _cleanup.Add(lease);
            var origin = new GateOrigin(ContentOrigins.Directory("o1", OriginRoot));
            var a = Acquire(_fixture.Store(), "rx", digest, origin);
            await Reached(_waiting.Entered(ContentCacheWaitKind.LeaseConflict), a, "削除の lease の待ち");
            Assert.DoesNotThrow(() => Observer().Inspect(), "lease の待ちは transaction の外");
            _waiting.Advance(ContentCacheWaiting.DefaultLimit);
            var result = await a;
            Assert.That(result.State, Is.Not.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Reason, Does.Contain("Busy"));
            Assert.That(Directory.Exists(Final("rx")), Is.True, "entry を消さない");
            Assert.That(_waiting.Pauses(ContentCacheWaitKind.LeaseConflict), Is.EqualTo(1), "無限に再試行しない");
            Assert.That(Census().Groups.Where(x => x.Kept), Is.Empty, "修理の所有を返す");
        }

        // 容量の変種（今の修理の契約）: 壊れた X だけが在り、根で守った他の entry の外に回収できる物が無い。
        [TestCase(true, TestName = "AC13_RepairCapacity_FitsAfterQuarantine_IsRepairedWithoutEvictingOthers")]
        [TestCase(false, TestName = "AC13_RepairCapacity_DoesNotFit_IsBudgetUnsatisfiedAndNotesTheQuarantine")]
        public async Task AC13_RepairCapacity(bool fits)
        {
            var (installed, _) = await RootedEntry();
            var digest = await DamagedEntry("rx", 40);
            var reservedX = Reserved("rx", digest, 40);
            var result = await Acquire(_fixture.Store(), "rx", digest, budget: installed + reservedX - (fits ? 0 : 1));
            Assert.That(Directory.Exists(Final("r0")), Is.True, "他の entry を消さない");
            if (fits)
            {
                Assert.That((result.State, result.Repaired), Is.EqualTo((ContentAcquisitionState.Acquired, true)), result.Reason);
                return;
            }
            Assert.That(result.State, Is.Not.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Reason, Does.Contain("BudgetUnsatisfied"));
            Assert.That(result.Diagnostics.Any(x => x.Contains("Quarantined")), Is.True, "隔離した事を診断に残す: " + string.Join(" | ", result.Diagnostics));
        }

        public enum Rejudge { Valid, Absent, IdentityCollision, Undetermined }

        // 削除の lease の中の判定のやり直しの 4 つの分岐。
        [Test]
        public async Task AC13_RepairRejudgementBranches([Values] Rejudge branch)
        {
            var digest = await DamagedEntry();
            var payload = Path.Combine(Final("rx"), "content", "f0.bin");
            var damaged = File.ReadAllBytes(payload);
            var store = _fixture.Store();
            var quarantined = 0;
            store.QuarantineSectionEntered = _ => quarantined++;
            store.InstallHooks = new ContentInstallHooks
            {
                RepairJudgement = judgement =>
                {
                    switch (branch)
                    {
                        case Rejudge.Valid:
                            // 別の操作が直した: entry を元の bytes に戻して「正常」を返す。
                            var restored = (byte[])damaged.Clone();
                            restored[0] ^= 0xFF;
                            File.WriteAllBytes(payload, restored);
                            return new ContentEntryJudgement(ContentCacheVerdict.Valid, "fixture valid", judgement?.Receipt);
                        case Rejudge.Absent:
                            Directory.Delete(Final("rx"), true);
                            return null;
                        case Rejudge.IdentityCollision:
                            return new ContentEntryJudgement(ContentCacheVerdict.IdentityCollision, "fixture collision", judgement?.Receipt);
                        default:
                            return new ContentEntryJudgement(ContentCacheVerdict.Undetermined, "fixture undetermined", judgement?.Receipt);
                    }
                },
            };
            var result = await Acquire(store, "rx", digest);
            Assert.That(quarantined, Is.Zero, "やり直しが確定した破損でなければ隔離しない");
            Assert.That(Census().Groups.Where(x => x.Kept), Is.Empty, "所有を返す");
            switch (branch)
            {
                case Rejudge.Valid:
                    Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), result.Reason);
                    break;
                case Rejudge.Absent:
                    Assert.That((result.State, result.Repaired), Is.EqualTo((ContentAcquisitionState.Acquired, false)), result.Reason);
                    break;
                default:
                    Assert.That(result.State, Is.Not.EqualTo(ContentAcquisitionState.Acquired).And.Not.EqualTo(ContentAcquisitionState.AlreadyInstalled),
                        result.Reason);
                    Assert.That(File.ReadAllBytes(payload), Is.EqualTo(damaged), "entry を消さない");
                    break;
            }
        }
    }
}
