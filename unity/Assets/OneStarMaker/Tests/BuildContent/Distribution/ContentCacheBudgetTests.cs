#nullable enable

using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using C = OneStarMaker.Tests.BuildContent.Distribution.ContentRetentionTestCache;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// cache root の予算の記録（AC12）: 記録が在れば容量の確保は記録の値を使い、呼び手の値を使わない。記録が無ければ呼び手の値で、記録は書かない。
    /// <c>Evict(target)</c> の目標は記録に依らない。
    /// </summary>
    public sealed class ContentCacheBudgetTests
    {
        private const string A = C.SetA;
        private C _c = null!;

        [SetUp] public void SetUp() => _c = new C();
        [TearDown] public void TearDown() => _c.Dispose();

        private Task<ContentInstallResult> Install(ContentCacheStore store, string revision, long callBudget)
            => new ContentInstaller(store).InstallAsync(new ContentInstallRequest(_c.Digest(A, revision), A, revision, C.Target, OriginFixture.UnityVersion, 2,
                callBudget), new LocalContentArtifactSource(Path.Combine(_c.OriginRoot, revision)), CancellationToken.None);

        // (a) SetBudget(B) の後、B より大きい値を渡した取得が B で判定される（B を超えると回収が起き、BudgetUnsatisfied の availableBytes は B）。
        [Test]
        public async Task RecordedBudget_OverridesTheCallValue()
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            var recorded = _c.BudgetFreeingOne(_c.EntryBytes(A, "ra"));
            Assert.That(_c.Store().SetBudget(recorded), Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await _c.Acquire(A, "rc", 64L * 1024 * 1024);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/ra" }), "記録の予算を超えたので回収が起きた");

            Assert.That(_c.Store().SetBudget(1), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection("owner", A, C.RootOf(A, "rb", _c.Digest(A, "rb"))), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection("owner2", A, C.RootOf(A, "rc", _c.Digest(A, "rc"))), Is.EqualTo(ContentRootWriteStatus.Written));
            _c.Publish(A, "rd");
            // Assert.ThrowsAsync は main thread で同期に待ち、installer の継続が Unity の同期 context に戻れず止まるので、await で受ける。
            ContentDeliveryException? failure = null;
            try { await Install(_c.Store(), "rd", 64L * 1024 * 1024); }
            catch (ContentDeliveryException ex) { failure = ex; }
            Assert.That(failure, Is.Not.Null, "取得は失敗する");
            Assert.That(failure!.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            Assert.That(failure.AvailableBytes, Is.EqualTo(1));
        }

        // (a) manifest の合計が渡した値より大きく B より小さい取得は成功する（manifest の事前の判定も記録の値を使う）。
        [Test]
        public async Task ManifestLargerThanTheCallValue_FitsTheRecordedBudget()
        {
            Assert.That(_c.Store().SetBudget(64L * 1024 * 1024), Is.EqualTo(ContentRootWriteStatus.Written));
            _c.Publish(A, "rbig", 4000);
            const long callBudget = 1000;
            Assert.That(4000, Is.GreaterThan(callBudget), "前提: 合計が渡した値より大きい");

            var installed = await Install(_c.Store(), "rbig", callBudget);
            Assert.That(installed.AlreadyInstalled, Is.False);

            _c.Publish(A, "rbig2", 4000);
            var acquired = await _c.Acquire(A, "rbig2", callBudget);
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
        }

        // (a) 索引の写しの確保と組の確認も記録の値で判定される。対照: 記録が無ければ同じ呼び出しが渡した値で拒まれる。
        [TestCase("IndexCopy")]
        [TestCase("SetCheck")]
        public async Task CopiesAndSetCheck_UseTheRecordedBudget(string operation)
        {
            await _c.Install(A, "rv.u.a");
            var store = _c.Store();
            var copy = new byte[8 * 1024];
            var units = new[] { new ContentDemandUnit("rv.u.b", new string('c', 64), C.Target, 8 * 1024) };
            void Run()
            {
                if (operation == "IndexCopy") Assert.That(store.WriteRevisionIndex(A, "rv", copy, 1, new[] { "rv.u.a" }), Is.True);
                else store.CheckDemandFits(A, "rv", units, null, 1, new[] { "rv.u.a" });
            }

            var control = Assert.Throws<ContentDeliveryException>(Run)!;
            Assert.That(control.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied), "対照: 記録が無ければ渡した値（1 byte）で拒まれる");

            Assert.That(store.SetBudget(64L * 1024 * 1024), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.DoesNotThrow(Run);
        }

        // (b) 記録が無い時は渡した値で判定され、記録は書かれない。
        [Test]
        public async Task NoRecord_UsesTheCallValueAndWritesNothing()
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");

            var result = await _c.Acquire(A, "rc", _c.BudgetFreeingOne(_c.EntryBytes(A, "ra")));

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/ra" }));
            Assert.That(File.Exists(_c.Control("budget.json")), Is.False);
            Assert.That(_c.Store().Inspect().BudgetBytes, Is.Null);
        }

        // (d) Evict(target) は記録に依らず target まで回収する。
        [Test]
        public async Task Evict_UsesItsTargetNotTheRecord()
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            Assert.That(_c.Store().SetBudget(64L * 1024 * 1024), Is.EqualTo(ContentRootWriteStatus.Written));

            var results = _c.Store().Evict(_c.Managed() - 1);

            Assert.That(results.Where(x => x.Area == ContentCacheArea.Installed && x.Status == ContentDeleteStatus.Deleted).Select(x => x.Key),
                Is.EqualTo(new[] { "ra" }));
            Assert.That(_c.Store().Inspect().BudgetBytes, Is.EqualTo(64L * 1024 * 1024));
        }

        // AC9 (d): 判定できない・別の版の budget.json を SetBudget は書き換えずに RecordUnreadable を返す。
        [TestCase("Exclusive")]
        [TestCase("Version2")]
        public void SetBudget_DoesNotOverwriteAnUnreadableRecord(string form)
        {
            var store = _c.Store();
            Assert.That(store.SetBudget(1000), Is.EqualTo(ContentRootWriteStatus.Written));
            var path = _c.Control("budget.json");
            if (form == "Version2") C.Write(path, "{\"version\":2,\"bytes\":5}");
            var original = C.ReadBytes(path);
            if (form == "Exclusive") _c.HoldExclusive(path);

            var status = store.SetBudget(2000);
            _c.Release();

            Assert.That(status, Is.EqualTo(ContentRootWriteStatus.RecordUnreadable));
            Assert.That(C.ReadBytes(path), Is.EqualTo(original));
        }

        // ─── 予算だけを読む口（HANDOFF S4-3c-4 の AC6） ───

        // 記録が無い・壊れた（確定した破損）・別の版・読めない（判定できない）・正常の全てで、Inspect の予算と同じ値（正常だけが値、他は null）。
        // 確定した破損は、JSON として読めない記録に加えて、値を持つ記録（bytes が 0、版が 1 未満）も置く。値を持たない記録だけでは、
        // 確定した破損の記録の値を返す誤った実装も null を返して通ってしまう。
        [TestCase("absent", null)]
        [TestCase("broken", null)]
        [TestCase("brokenZeroBytes", null)]
        [TestCase("brokenVersionZero", null)]
        [TestCase("foreign", null)]
        [TestCase("unreadable", null)]
        [TestCase("valid", 4321L)]
        public async Task ReadBudget_EqualsInspectBudgetInEveryRecordState(string state, long? expected)
        {
            await _c.Install(A, "ra");
            var path = _c.Control(ContentRetentionRecords.BudgetName);
            switch (state)
            {
                case "broken": C.Write(path, "{ broken"); break;
                case "brokenZeroBytes": C.Write(path, "{\"version\":1,\"bytes\":0}"); break;
                case "brokenVersionZero": C.Write(path, "{\"version\":0,\"bytes\":5}"); break;
                case "foreign": C.Write(path, "{\"version\":2,\"bytes\":5}"); break;
                case "unreadable":
                    Assert.That(_c.Store().SetBudget(5), Is.EqualTo(ContentRootWriteStatus.Written));
                    _c.HoldExclusive(path);
                    break;
                case "valid": Assert.That(_c.Store().SetBudget(4321), Is.EqualTo(ContentRootWriteStatus.Written)); break;
            }

            var read = _c.Store().ReadBudget();
            var inspected = _c.Store().Inspect().BudgetBytes;

            Assert.That(read, Is.EqualTo(expected));
            Assert.That(read, Is.EqualTo(inspected));
        }

        [Test]
        public async Task ReadBudget_DoesNotWalkInstalled()
        {
            await _c.Install(A, "ra");
            Assert.That(_c.Store().SetBudget(4321), Is.EqualTo(ContentRootWriteStatus.Written));
            var walks = 0;
            ContentCacheStore.MeasureObserved = () => walks++;
            try
            {
                Assert.That(_c.Store().ReadBudget(), Is.EqualTo(4321L));
                Assert.That(walks, Is.Zero, "予算だけを読む口は木を歩かない");
                _c.Store().Inspect();
                Assert.That(walks, Is.GreaterThan(0), "対照: Inspect は歩く");
            }
            finally { ContentCacheStore.MeasureObserved = null; }
        }

        // lock を別の store が握っている時は Inspect と同じ code で投げる（null を返すと host が設定の値で記録を作る合図になる）。
        [Test]
        public async Task ReadBudget_ThrowsBusyLikeInspect()
        {
            await _c.Install(A, "ra");
            Assert.That(_c.Store().SetBudget(4321), Is.EqualTo(ContentRootWriteStatus.Written));
            // 待ちの上限 0 で「待っても取れない」を即座に作る（上限まで待つ形は ContentCacheConcurrencyTests の AC2）。
            using (ContentCacheTestWaiting.NoWait())
            using (_c.Store().AcquireTransaction())
            {
                var read = Assert.Throws<ContentDeliveryException>(() => _c.Store().ReadBudget());
                var inspect = Assert.Throws<ContentDeliveryException>(() => _c.Store().Inspect());
                Assert.That(read!.Code, Is.EqualTo(inspect!.Code));
                Assert.That(read.Code, Is.EqualTo(ContentDeliveryFailureCode.Busy));
            }
        }
    }
}
