#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 要求の時点の取得の口（検証済みの索引を受け、取得の read lease を結果に持たせる）と、公開の取得の写しの後の cache の読み直し。
    /// </summary>
    public sealed class ContentUnitLeasedAcquisitionTests
    {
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

        private Task<ContentUnitAcquisitionResult> Acquire(string[] units, ContentCacheStore store, long budget = 1024 * 1024)
            => ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(_indexSha, units, budget), _recording.IndexSource(_origin),
                new[] { OriginFixture.Accept(_recording) }, store, CancellationToken.None);

        private ContentRevisionIndex Index() => ContentRevisionIndex.Read(_index, _indexSha);

        private string Content(string unit) => Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, UnitOriginFixture.Identity(unit), "content");

        private bool CanDelete(string unit)
        {
            if (!ContentRevisionGate.TryAcquireDelete(UnitOriginFixture.Identity(unit), OriginFixture.Target, Content(unit), out var lease, out _)) return false;
            lease!.Dispose();
            return true;
        }

        [Test]
        public async Task LeasedAcquisition_HoldsTheReadLeasesUntilDisposed_AndNeverOpensTheIndex()
        {
            var store = _fixture.Store();
            Assert.That((await Acquire(new[] { "boot" }, store)).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            var openedBefore = _recording.Opened.Count;

            var acquisition = await ContentUnitAcquisition.AcquireLeasedAsync(Index(), new[] { "u2" }, OriginFixture.UnityVersion, 2, 1024 * 1024,
                new[] { UnitOriginFixture.Identity("common"), UnitOriginFixture.Identity("boot"), UnitOriginFixture.Identity("u2") },
                new[] { OriginFixture.Accept(_recording) }, store, CancellationToken.None);
            try
            {
                Assert.That(acquisition.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), acquisition.Result.Reason);
                Assert.That(acquisition.Result.Selected, Is.EqualTo(new[] { "u2" }), "祖先を自動で足さない（呼び手が欠けた分だけを渡す）");
                var opened = _recording.Opened.Skip(openedBefore).ToArray();
                Assert.That(opened.Where(x => x.EndsWith(ContentRevisionIndex.FileName, StringComparison.Ordinal)), Is.Empty, "索引を取得元から読み直さない");
                Assert.That(opened.All(x => x.StartsWith(UnitOriginFixture.Identity("u2") + "/", StringComparison.Ordinal)), Is.True, string.Join("\n", opened));
                Assert.That(CanDelete("u2"), Is.False, "取得の lease の間は削除の許可が拒まれる");
                Assert.Throws<ContentDeliveryException>(() => store.Evict(0), "lease の間の追い出しは u2 を消せず、予算を満たせない");
                Assert.That(Directory.Exists(Content("u2")), Is.True, "lease の間の追い出しは u2 を消せない");
            }
            finally { acquisition.Dispose(); }
            Assert.That(CanDelete("u2"), Is.True, "lease を返した後は通る");
            acquisition.Dispose();
        }

        [Test]
        public async Task FailedLeasedAcquisition_HoldsNoLease()
        {
            var store = _fixture.Store();
            Directory.Delete(Path.Combine(_origin, UnitOriginFixture.Identity("u2")), true);

            var acquisition = await ContentUnitAcquisition.AcquireLeasedAsync(Index(), new[] { "u2" }, OriginFixture.UnityVersion, 2, 1024 * 1024,
                new[] { UnitOriginFixture.Identity("u2") }, new[] { OriginFixture.Accept(_recording) }, store, CancellationToken.None);

            Assert.That(acquisition.Result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), acquisition.Result.Reason);
            acquisition.Dispose();
        }

        [Test]
        public async Task CacheState_IsReadAgainAfterTheIndexCopyEvictsUnchosenUnits()
        {
            // 全ての単位が cache に在り、索引の写しだけが無い状態で {common, boot} を取る。予算は 2 つの単位と写しがちょうど入る大きさなので、
            // 写しの予約が選んでいない単位を追い出す。写しの前の読みを返すと Whole になる。
            var store = _fixture.Store();
            Assert.That((await Acquire(new[] { "u1", "u2" }, store)).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            File.Delete(Path.Combine(_fixture.CacheRoot, "indexes", OriginFixture.Set, UnitOriginFixture.Revision + ".json"));
            var bootstrap = TreeBytes(Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, UnitOriginFixture.Identity("common")))
                            + TreeBytes(Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, UnitOriginFixture.Identity("boot")));

            var result = await Acquire(new[] { "boot" }, store, bootstrap + _index.LongLength);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Cache!.Presence, Is.EqualTo(ContentRevisionPresence.Partial));
            Assert.That(result.Cache.Units.Where(x => x.Value).Select(x => x.Key), Is.EqualTo(new[] { "common", "boot" }));
        }

        private static long TreeBytes(string root)
            => Directory.Exists(root) ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;
    }
}
