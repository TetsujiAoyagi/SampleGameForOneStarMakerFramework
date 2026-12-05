#nullable enable

using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>directory の取得元の照会（head と revision の所在。temp の directory）。</summary>
    public sealed class IndexedContentOriginTests
    {
        private OriginFixture _fixture = null!;
        private string _root = "";
        private string _digest = "";

        [SetUp]
        public void SetUp()
        {
            _fixture = new OriginFixture();
            _root = _fixture.OriginRoot(1);
            _digest = OriginFixture.Publish(_root, "r1");
            OriginFixture.Publish(_root, "r0", "older");
        }

        [TearDown] public void TearDown() => _fixture.Dispose();

        private Task<ContentOriginAnswer> Find(string? revision = null, string? root = null) =>
            ContentOrigins.Directory("dir", root ?? _root).FindAsync(new ContentOriginQuery(OriginFixture.Set, OriginFixture.Target, revision), CancellationToken.None);

        [Test]
        public async Task HeadPresent_IsFoundWithTheDeclaredDigest()
        {
            OriginFixture.WriteHead(_root, "r1");
            var answer = await Find();
            Assert.That(answer.Kind, Is.EqualTo(ContentOriginAnswerKind.Found), answer.Reason);
            Assert.That(answer.Entry!.Revision, Is.EqualTo("r1"));
            Assert.That(answer.Entry.DeclaredManifestSha256, Is.EqualTo(_digest));
            Assert.That(answer.Entry.Location, Is.EqualTo("r1"));
        }

        [Test]
        public async Task NoHeadOrNoRoot_IsNotFound()
        {
            Assert.That((await Find()).Kind, Is.EqualTo(ContentOriginAnswerKind.NotFound));
            Assert.That((await Find(root: Path.Combine(_fixture.Root, "missing"))).Kind, Is.EqualTo(ContentOriginAnswerKind.NotFound));
        }

        [Test]
        public async Task UnsupportedOrBrokenHead_IsUnavailable()
        {
            OriginFixture.WriteHead(_root, "r1");
            var head = Path.Combine(_root, ".origin", "set", OriginFixture.Target + ".json");
            File.WriteAllText(head, File.ReadAllText(head).Replace("\"version\": 1", "\"version\": 3"));
            Assert.That((await Find()).Kind, Is.EqualTo(ContentOriginAnswerKind.Unavailable), "版 3");
            // 版 2 で form の無い head は壊れている（目的 build と読まない）。
            File.WriteAllText(head, File.ReadAllText(head).Replace("\"version\": 3", "\"version\": 2"));
            Assert.That((await Find()).Kind, Is.EqualTo(ContentOriginAnswerKind.Unavailable), "form の無い版 2");
            File.WriteAllText(head, "{ broken");
            Assert.That((await Find()).Kind, Is.EqualTo(ContentOriginAnswerKind.Unavailable));
        }

        [Test]
        public async Task UnitsHead_HeadQueryIsAUnitsEntry_RevisionQueryIgnoresTheHead()
        {
            var units = Path.Combine(_fixture.Root, "units");
            var index = UnitOriginFixture.Publish(units);
            var indexSha = ContentDeliveryFiles.Sha256(index);
            UnitOriginFixture.WriteHead(units, UnitOriginFixture.HeadJson(indexSha));

            var head = await Find(root: units);
            Assert.That(head.Kind, Is.EqualTo(ContentOriginAnswerKind.Found), head.Reason);
            Assert.That(head.Entry!.Form, Is.EqualTo(ContentRevisionForm.Units));
            Assert.That(head.Entry.Revision, Is.EqualTo(UnitOriginFixture.Revision));
            Assert.That(head.Entry.DeclaredManifestSha256, Is.EqualTo(indexSha), "申告の digest は索引の digest");
            Assert.That(head.Entry.Location, Is.EqualTo(UnitOriginFixture.Revision));

            // revision を指定した照会: head が版 2 で同じ revision でも、head が無い時と同じ答え（<revision>/transport.json の所在で決まる）。
            var withHead = await Find(UnitOriginFixture.Revision, units);
            File.Delete(Path.Combine(units, ".origin", OriginFixture.Set, OriginFixture.Target + ".json"));
            var withoutHead = await Find(UnitOriginFixture.Revision, units);
            Assert.That(withoutHead.Kind, Is.EqualTo(ContentOriginAnswerKind.NotFound), "単位の revision は transport.json を持たない");
            Assert.That(withHead.Kind, Is.EqualTo(withoutHead.Kind));
            Assert.That(withHead.Entry, Is.Null);

            // transport.json の在る revision を同じ名前で置いても、版 2 の head の digest を申告に使わない。
            OriginFixture.Publish(units, UnitOriginFixture.Revision);
            UnitOriginFixture.WriteHead(units, UnitOriginFixture.HeadJson(indexSha));
            var directory = await Find(UnitOriginFixture.Revision, units);
            Assert.That(directory.Kind, Is.EqualTo(ContentOriginAnswerKind.Found));
            Assert.That(directory.Entry!.DeclaredManifestSha256, Is.Null);
            Assert.That(directory.Entry.Form, Is.EqualTo(ContentRevisionForm.Whole));
            Assert.That(directory.Entry.Location, Is.EqualTo(UnitOriginFixture.Revision));
        }

        [Test]
        public async Task RevisionQuery_HeadRevisionCarriesTheDigest_OthersUseTheDirectoryConvention()
        {
            OriginFixture.WriteHead(_root, "r1");
            Assert.That((await Find("r1")).Entry!.DeclaredManifestSha256, Is.EqualTo(_digest));
            var older = await Find("r0");
            Assert.That(older.Kind, Is.EqualTo(ContentOriginAnswerKind.Found));
            Assert.That(older.Entry!.DeclaredManifestSha256, Is.Null);
            Assert.That(older.Entry.Location, Is.EqualTo("r0"));
            Assert.That((await Find("r9")).Kind, Is.EqualTo(ContentOriginAnswerKind.NotFound));
        }

        [Test]
        public async Task UnreadableLocation_IsUnavailable()
        {
            var origin = new IndexedContentOrigin("indexed", (_, _) => Task.FromResult(ContentOriginOpen.Unreadable("denied")),
                location => new LocalContentArtifactSource(Path.Combine(_root, location)));
            var answer = await origin.FindAsync(new ContentOriginQuery(OriginFixture.Set, OriginFixture.Target), CancellationToken.None);
            Assert.That(answer.Kind, Is.EqualTo(ContentOriginAnswerKind.Unavailable));
        }
    }
}
