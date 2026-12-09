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

        // S4-3c-3 の AC16: 索引の写しと単位の記録の写しの確保（WriteRevisionIndex・WriteUnitRecords）も、有効な根が守る entry を追い出さない。
        [TestCase("IndexCopy")]
        [TestCase("UnitRecords")]
        public async Task CopyReservation_KeepsRootedEntries(string copy)
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            var digest = OriginFixture.Publish(_origin, "rooted", new string('r', 4000));
            var installed = await ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin("rooted", digest)),
                new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", _origin)) }, store, CancellationToken.None);
            Assert.That(installed.State, Is.EqualTo(ContentAcquisitionState.Acquired), installed.Reason);
            Assert.That(store.DeclareSelection("owner", OriginFixture.Set, new ContentRetentionRoot(OriginFixture.Set, "rooted", digest)),
                Is.EqualTo(ContentRootWriteStatus.Written));
            var rooted = Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, "rooted");
            var budget = ManagedBytes() + 10;

            if (copy == "IndexCopy")
            {
                var failure = Assert.Throws<ContentDeliveryException>(() => store.WriteRevisionIndex(OriginFixture.Set, UnitOriginFixture.Revision,
                    new byte[4096], budget, BootSet.Select(UnitOriginFixture.Identity)))!;
                Assert.That(failure.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            }
            else
            {
                var result = await Store(store, budget);
                Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Failed), result.Reason);
                Assert.That(result.FailureCode, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            }
            Assert.That(Directory.Exists(rooted), Is.True, "根の entry は写しの確保でも追い出されない");
        }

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
            Assert.That(result.Reason, Does.Contain("no record copy was saved"), "予約は書く前なので、何も置いていないと書く");
            Assert.That(result.Reason, Does.Not.Contain("may remain"));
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
            Assert.That(result.Reason, Does.Contain("no record copy was saved"));
            Assert.That(result.Reason, Does.Not.Contain("may remain"));
        }

        [Test]
        public async Task IoFailureAfterTheFirstCopy_FailedSaysCopiesMayRemain()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            // installed でない単位を 2 つ選ぶ（installed の単位は写しが無くても ReadUnitRecords が installed の transport.json を返すので、
            // 写しの在りかは file で直接見る）。写しは索引の順に置くので、前の A を置いた後に B の置き換えで失敗させる。
            var uninstalled = Index().Units.Select(x => x.Name).Where(x => !BootSet.Contains(x)).ToArray();
            Assert.That(uninstalled.Length, Is.GreaterThanOrEqualTo(2), "fixture の前提");
            var a = uninstalled[0];
            var b = uninstalled[1];
            Directory.CreateDirectory(Copy(b));

            var result = await Store(store);

            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Failed), result.Reason);
            Assert.That(result.FailureCode, Is.EqualTo(ContentDeliveryFailureCode.IoFailure), result.Reason);
            Assert.That(result.Reason, Does.Contain("may remain"));
            Assert.That(result.Reason, Does.Not.Contain("no record copy was saved"), "先に置いた写しが残るので、置いていないと書かない");
            Assert.That(File.Exists(Copy(a)), Is.True, "失敗の前に置いた A の写しが残る");
            Assert.That(ContentDeliveryFiles.Sha256(File.ReadAllBytes(Copy(a))), Is.EqualTo(Index().FindUnit(a)!.ManifestSha256));
            Assert.That(File.Exists(Copy(b)), Is.False, "B の写しは置けていない");
        }

        [Test]
        public async Task CancelAfterTheLastRead_SavesNothing()
        {
            var store = _fixture.Store();
            await AcquireBootSet(store);
            using var cancellation = new CancellationTokenSource();
            var last = Index().Units.Last().Identity + "/transport.json";
            using var source = new CancelAfterReading(new LocalContentArtifactSource(_origin), last, cancellation);

            var result = await Store(store, token: cancellation.Token, sources: new IContentArtifactSource[] { source });

            Assert.That(source.LastStreamEnded, Is.True, "最後の単位の stream を読み終えた後（Dispose の中）で取り消した");
            Assert.That(result.State, Is.EqualTo(ContentUnitRecordsState.Canceled), result.Reason);
            Assert.That(Directory.Exists(RecordsDirectory()), Is.False, "書き込みへ進まない");
        }

        /// <summary>
        /// 指定の path の stream が最後の読みで 0 を返した後、その stream の Dispose の中で token を取り消す source。
        /// 読みの最中の取消は ReadAsync に渡した token で今の code でも Canceled になるので、最後の読みを終えた後の点を作る。
        /// </summary>
        private sealed class CancelAfterReading : IContentArtifactSource
        {
            private readonly IContentArtifactSource _inner;
            private readonly string _path;
            private readonly CancellationTokenSource _cancellation;

            internal CancelAfterReading(IContentArtifactSource inner, string path, CancellationTokenSource cancellation)
            { _inner = inner; _path = path; _cancellation = cancellation; }

            internal bool LastStreamEnded { get; private set; }

            public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                var stream = await _inner.OpenReadAsync(relativePath, cancellationToken);
                return relativePath == _path ? new CancelOnDispose(stream, this) : stream;
            }

            public void Dispose() => _inner.Dispose();

            private sealed class CancelOnDispose : Stream
            {
                private readonly Stream _inner;
                private readonly CancelAfterReading _owner;
                private bool _ended;

                internal CancelOnDispose(Stream inner, CancelAfterReading owner) { _inner = inner; _owner = owner; }

                public override bool CanRead => true;
                public override bool CanSeek => false;
                public override bool CanWrite => false;
                public override long Length => _inner.Length;
                public override long Position { get => _inner.Position; set => throw new NotSupportedException(); }
                public override void Flush() { }
                public override int Read(byte[] buffer, int offset, int count) => Ended(_inner.Read(buffer, offset, count));
                public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
                    => Ended(await _inner.ReadAsync(buffer, offset, count, cancellationToken));
                public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
                public override void SetLength(long value) => throw new NotSupportedException();
                public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

                private int Ended(int read)
                {
                    if (read == 0) _ended = true;
                    return read;
                }

                protected override void Dispose(bool disposing)
                {
                    if (disposing)
                    {
                        _inner.Dispose();
                        if (_ended && !_owner._cancellation.IsCancellationRequested)
                        {
                            _owner.LastStreamEnded = true;
                            _owner._cancellation.Cancel();
                        }
                    }
                    base.Dispose(disposing);
                }
            }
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
