#nullable enable

using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 調停が版 2 の head（単位に分けた revision）を選ぶ時（AC-A2）。調停は install せずに <see cref="ContentAcquisitionState.UnitRevision"/> を返し、
    /// 下位の取得元の head へ移らない。読めない版 2 は今の規則で次の取得元へ進む。
    /// </summary>
    public sealed class ContentUnitRevisionArbitrationTests
    {
        private OriginFixture _fixture = null!;

        [SetUp] public void SetUp() => _fixture = new OriginFixture();
        [TearDown] public void TearDown() => _fixture.Dispose();

        [Test]
        public async Task UnitsHeadAfterAPinnedOnlyOrigin_EndsAsUnitRevisionWithoutTouchingTheOthers()
        {
            // 先頭: PinnedOnly の取得元（head は別の revision の版 1）。
            var pinnedRoot = _fixture.OriginRoot(1);
            OriginFixture.Publish(pinnedRoot, "r-pinned");
            OriginFixture.WriteHead(pinnedRoot, "r-pinned");
            var pinned = MemoryOrigin.FromDirectory("pinned", pinnedRoot);
            // 2 番目: 製品の directory の取得元で、版 2 の head（字面の JSON）。
            var unitsRoot = _fixture.OriginRoot(2);
            var indexSha = ContentDeliveryFiles.Sha256(UnitOriginFixture.Publish(unitsRoot));
            UnitOriginFixture.WriteHead(unitsRoot, UnitOriginFixture.HeadJson(indexSha));
            var units = new RecordingOrigin(ContentOrigins.Directory("units", unitsRoot));
            // 後段: AcceptDeclared の有効な版 1（別の revision）。
            var laterRoot = _fixture.OriginRoot(3);
            OriginFixture.Publish(laterRoot, "r-later");
            OriginFixture.WriteHead(laterRoot, "r-later");
            var later = new RecordingOrigin(ContentOrigins.Directory("later", laterRoot));

            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(),
                new[] { new ContentAcquisitionOrigin(pinned, ContentOriginTrust.PinnedOnly), OriginFixture.Accept(units), OriginFixture.Accept(later) },
                _fixture.Store(), CancellationToken.None);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.UnitRevision), result.Reason);
            Assert.That(result.Revision, Is.EqualTo(UnitOriginFixture.Revision));
            Assert.That(result.IndexSha256, Is.EqualTo(indexSha));
            Assert.That(result.ManifestSha256, Is.Null, "索引の digest を transport の digest として返さない");
            Assert.That(result.TargetOriginId, Is.EqualTo("units"));
            Assert.That(result.Attempts.Select(x => x.Stage + ":" + x.Outcome), Is.EqualTo(new[] { "Target:PinRequired", "Target:UnitRevision" }));
            Assert.That(result.Attempts.Select(x => x.OriginId), Is.EqualTo(new[] { "pinned", "units" }));
            Assert.That(pinned.FindCalls, Is.Zero, "PinnedOnly の head を使わない");
            Assert.That(units.Queries, Is.EqualTo(new[] { "(head)" }));
            Assert.That(units.Opened, Is.Empty, "調停は索引も単位も開かない");
            Assert.That(later.Queries, Is.Empty, "版 2 を見た後に後段を照会しない");
            Assert.That(later.Opened, Is.Empty);
            Assert.That(result.Install, Is.Null);
            Assert.That(_fixture.Installed(), Is.Empty, "install しない");
        }

        [Test]
        public async Task BrokenUnitsHead_MovesToTheNextOriginByTheCurrentRules()
        {
            var unitsRoot = _fixture.OriginRoot(1);
            var indexSha = ContentDeliveryFiles.Sha256(UnitOriginFixture.Publish(unitsRoot));
            UnitOriginFixture.WriteHead(unitsRoot, UnitOriginFixture.HeadJson(indexSha, form: null));
            var laterRoot = _fixture.OriginRoot(2);
            var laterDigest = OriginFixture.Publish(laterRoot, "r-later");
            OriginFixture.WriteHead(laterRoot, "r-later");

            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(),
                new[] { OriginFixture.Accept(ContentOrigins.Directory("units", unitsRoot)), OriginFixture.Accept(ContentOrigins.Directory("later", laterRoot)) },
                _fixture.Store(), CancellationToken.None);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Revision, Is.EqualTo("r-later"));
            Assert.That(result.ManifestSha256, Is.EqualTo(laterDigest));
            Assert.That(result.IndexSha256, Is.Null);
            Assert.That(result.Attempts.First().OriginId, Is.EqualTo("units"));
            Assert.That(result.Attempts.First().Outcome, Is.EqualTo("Unavailable"), "壊れた版 2 の attempt が残る");
        }

        [Test]
        public async Task Pin_NeverReadsTheUnitsHead()
        {
            var unitsRoot = _fixture.OriginRoot(1);
            var indexSha = ContentDeliveryFiles.Sha256(UnitOriginFixture.Publish(unitsRoot));
            UnitOriginFixture.WriteHead(unitsRoot, UnitOriginFixture.HeadJson(indexSha));
            var digest = OriginFixture.Publish(unitsRoot, "r1");
            var origin = new RecordingOrigin(ContentOrigins.Directory("units", unitsRoot));

            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin("r1", digest)), new[] { OriginFixture.Accept(origin) },
                _fixture.Store(), CancellationToken.None);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(origin.Queries, Is.EqualTo(new[] { "r1" }));
            Assert.That(Directory.Exists(Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, "r1")), Is.True);
        }
    }
}
