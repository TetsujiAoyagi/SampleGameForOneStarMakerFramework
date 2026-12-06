#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 単位の記録の写し（<see cref="ContentUnitAcquisition.StoreUnitRecordsAsync"/> と <c>ReadUnitRecords</c>）。
    /// 上書きの計画が bootstrap の組の外の単位の記録を読むために、取得の操作が組の取得の後に全ての単位の transport.json を置く。
    /// </summary>
    public sealed class ContentUnitRecordCopyTests
    {
        private static readonly string[] BootSet = { "common", "boot" };

        private OriginFixture _fixture = null!;
        private string _origin = null!;
        private byte[] _index = null!;
        private string _indexSha = null!;
        private RecordingOrigin _recording = null!;

        [SetUp]
        public void SetUp()
        {
            _fixture = new OriginFixture();
            _origin = _fixture.OriginRoot(1);
            _index = UnitOriginFixture.Publish(_origin);
            _indexSha = ContentDeliveryFiles.Sha256(_index);
            _recording = new RecordingOrigin(ContentOrigins.Directory("o1", _origin));
        }

        [TearDown] public void TearDown() => _fixture.Dispose();

        private ContentRevisionIndex Index() => ContentRevisionIndex.Read(_index, _indexSha);

        private async Task AcquireBootSet(ContentCacheStore store)
        {
            var result = await ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(_indexSha, new[] { "boot" }), _recording.IndexSource(_origin),
                new[] { OriginFixture.Accept(_recording) }, store, CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            _recording.Opened.Clear();
        }

        private Task<ContentUnitRecordsResult> Store(ContentCacheStore store, long budget = 1024 * 1024, string[]? protectedUnits = null,
            CancellationToken token = default, params IContentArtifactSource[] sources)
            => ContentUnitAcquisition.StoreUnitRecordsAsync(sources.Length == 0 ? new[] { _recording.IndexSource(_origin) } : sources, store, Index(),
                budget, protectedUnits ?? BootSet, token);

        private string RecordsDirectory() => Path.Combine(_fixture.CacheRoot, "indexes", OriginFixture.Set, UnitOriginFixture.Revision + ".units");
        private string Copy(string unit) => Path.Combine(RecordsDirectory(), unit + ".json");
        private string OriginRecord(string unit) => Path.Combine(_origin, UnitOriginFixture.Identity(unit), "transport.json");

        private long ManagedBytes()
            => new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x =>
            {
                var root = Path.Combine(_fixture.CacheRoot, x);
                return Directory.Exists(root) ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0L;
            });

        [Test]
        public async Task StoreUnitRecords_SavesEveryUnitRecordCheckedByTheIndexDigest_AndOpensNoContent()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);

            var result = await Store(store);

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Stored), result.Reason);
            foreach (var unit in Index().Units)
            {
                Assert.That(File.Exists(Copy(unit.Name)), Is.True, unit.Name);
                Assert.That(ContentDeliveryFiles.Sha256(File.ReadAllBytes(Copy(unit.Name))), Is.EqualTo(unit.ManifestSha256), unit.Name);
            }
            Assert.That(_recording.Opened.Where(x => x.Contains("/content/")), Is.Empty, string.Join(",", _recording.Opened));
            Assert.That(_recording.Opened.OrderBy(x => x, StringComparer.Ordinal),
                Is.EqualTo(Index().Units.Select(x => x.Identity + "/transport.json").OrderBy(x => x, StringComparer.Ordinal)));
            Assert.That(Directory.Exists(Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, UnitOriginFixture.Identity("u2"))), Is.False,
                "選んでいない単位を install しない");
        }

        [Test]
        public async Task RecordWithAnotherDigest_IsNotSaved_AndTheOtherUnitsAre()
        {
            // 取得元の u2 の記録を書き換える。受信した bytes の自前の hash で照合する実装は、この bytes を置いてしまう。
            File.AppendAllText(OriginRecord("u2"), " ");
            var store = _fixture.Store();
            await AcquireBootSet(store);

            var result = await Store(store);

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Incomplete), result.Reason);
            Assert.That(result.Units.Single(x => x.Unit == "u2").Stored, Is.False);
            StringAssert.Contains("another digest", result.Units.Single(x => x.Unit == "u2").Reason);
            Assert.That(File.Exists(Copy("u2")), Is.False);
            foreach (var unit in new[] { "common", "boot", "group", "u1" }) Assert.That(File.Exists(Copy(unit)), Is.True, unit);
        }

        [Test]
        public async Task LaterSource_IsUsedWhenTheFirstHasAnotherDigest()
        {
            var second = _fixture.OriginRoot(2);
            UnitOriginFixture.Publish(second);
            File.AppendAllText(OriginRecord("u2"), " ");
            var store = _fixture.Store();
            await AcquireBootSet(store);

            var result = await Store(store, sources: new IContentArtifactSource[] { new LocalContentArtifactSource(_origin), new LocalContentArtifactSource(second) });

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Stored), result.Reason);
            Assert.That(ContentDeliveryFiles.Sha256(File.ReadAllBytes(Copy("u2"))), Is.EqualTo(Index().FindUnit("u2")!.ManifestSha256));
        }

        [Test]
        public async Task SameBytes_AreNotRewritten()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            Assert.That((await Store(store)).State, Is.EqualTo(ContentUnitRecordsState.Stored));
            var old = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            foreach (var unit in Index().Units) File.SetLastWriteTimeUtc(Copy(unit.Name), old);

            var again = await Store(store);

            Assert.That(again.State, Is.EqualTo(ContentUnitRecordsState.Stored), again.Reason);
            foreach (var unit in Index().Units) Assert.That(File.GetLastWriteTimeUtc(Copy(unit.Name)), Is.EqualTo(old), unit.Name);
        }

        [Test]
        public async Task BudgetWithoutRoom_SavesNoCopy_AndDoesNotEvictTheProtectedSet()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            var used = ManagedBytes();

            var result = await Store(store, budget: used);

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Failed), result.Reason);
            Assert.That(result.FailureCode, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            Assert.That(Directory.Exists(RecordsDirectory()) && Directory.GetFiles(RecordsDirectory()).Length != 0, Is.False, "どの写しも置かない");
            var cache = ContentUnitAcquisition.Inspect(store, Index());
            Assert.That(cache.IsInstalled("common") && cache.IsInstalled("boot"), Is.True, "呼び手の組を追い出さない");
        }

        [Test]
        public async Task BudgetHoldingTheCopies_SavesThemAndCountsThemAsUsage()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            var used = ManagedBytes();
            var records = Index().Units.Sum(x => new FileInfo(OriginRecord(x.Name)).Length);

            var result = await Store(store, budget: used + records);

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Stored), result.Reason);
            Assert.That(ManagedBytes(), Is.EqualTo(used + records));
        }

        [Test]
        public async Task NoInstalledUnit_SavesNoCopy()
        {
            var result = await Store(_fixture.Store());

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Failed), result.Reason);
            Assert.That(Directory.Exists(RecordsDirectory()), Is.False);
        }

        [Test]
        public async Task Canceled_SavesNoCopy()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();

            var result = await Store(store, token: canceled.Token);

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Canceled), result.Reason);
            Assert.That(Directory.Exists(RecordsDirectory()), Is.False);
        }

        [Test]
        public async Task ReadUnitRecords_ChecksTheIndexDigestAgain_AndAChangedCopyOfAnUninstalledUnitIsNoRecord()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            await Store(store);
            File.AppendAllText(Copy("u2"), " ");
            File.AppendAllText(Copy("common"), " ");

            var records = ContentUnitAcquisition.ReadUnitRecords(store, Index());

            Assert.That(records.Select(x => x.Key), Is.EqualTo(Index().Units.Select(x => x.Name)), "索引の単位の順");
            Assert.That(records.Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal), Is.EqualTo(new[] { "boot", "common", "group", "u1", "u2" }));
            Assert.That(records.Single(x => x.Key == "u2").Value, Is.Null, "書き換えた写しを根拠にしない");
            Assert.That(ContentDeliveryFiles.Sha256(records.Single(x => x.Key == "common").Value!), Is.EqualTo(Index().FindUnit("common")!.ManifestSha256),
                "installed の単位は installed の transport.json で読める");
            Assert.That(records.Single(x => x.Key == "u1").Value, Is.Not.Null);
        }

        [Test]
        public async Task ReadUnitRecords_WithoutCopies_HasRecordsOnlyForInstalledUnits()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);

            var records = ContentUnitAcquisition.ReadUnitRecords(store, Index());

            Assert.That(records.Where(x => x.Value != null).Select(x => x.Key), Is.EqualTo(BootSet));
        }

        [Test]
        public async Task EvictingTheLastUnit_RemovesTheCopies_AndTheirUsage()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            await Store(store);
            Assert.That(Directory.GetFiles(RecordsDirectory()).Length, Is.EqualTo(5));

            store.Evict(0);

            Assert.That(Directory.Exists(RecordsDirectory()), Is.False, "最後の単位を消した transaction で写しも消える");
            Assert.That(ManagedBytes(), Is.EqualTo(0));
        }
    }
}
