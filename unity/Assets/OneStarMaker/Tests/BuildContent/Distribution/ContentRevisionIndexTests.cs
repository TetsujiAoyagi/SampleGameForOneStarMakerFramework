#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>revision の索引の読み口。登録も content の file も開かず、索引の bytes だけで答える。</summary>
    public sealed class ContentRevisionIndexTests
    {
        private string _root = null!;

        [SetUp] public void SetUp() => _root = Path.Combine(Path.GetTempPath(), "osm-rix", Guid.NewGuid().ToString("N").Substring(0, 10));
        [TearDown] public void TearDown() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

        private ContentRevisionIndex Read(Action<ContentRevisionIndexFile>? change = null)
        {
            var bytes = UnitOriginFixture.Publish(_root, change);
            return ContentRevisionIndex.Read(bytes, ContentDeliveryFiles.Sha256(bytes));
        }

        [Test]
        public void ValidIndex_AnswersUnitsKeysAndAncestors()
        {
            var index = Read();

            Assert.That(index.IsValid, Is.True, index.Detail);
            Assert.That(index.Units.Select(x => x.Name), Is.EqualTo(new[] { "common", "boot", "group", "u2", "u1" }), "登録の順");
            Assert.That(index.Ancestors("u1"), Is.EqualTo(new[] { "common", "boot", "group" }));
            Assert.That(index.Ancestors("common"), Is.Empty);
            Assert.That(index.WithAncestors(new[] { "u1" }), Is.EqualTo(new[] { "common", "boot", "group", "u1" }));
            Assert.That(index.FindUnitOf(BuildContentKind.Scene, "SceneU1"), Is.EqualTo("u1"));
            Assert.That(index.FindUnitOf(BuildContentKind.Scene, "SceneU1", "Whitebox"), Is.EqualTo("u1"), "表現の fallback は Full");
            Assert.That(index.FindUnitOf(BuildContentKind.Object, "SceneU1"), Is.Null, "kind が違えば別の key");
            Assert.That(index.FindUnitOf(BuildContentKind.Object, "Nowhere"), Is.Null);
            Assert.That(index.FindUnit("u2")!.Identity, Is.EqualTo(UnitOriginFixture.Identity("u2")));
            Assert.That(index.BootstrapClosureBytes, Is.EqualTo(index.FindUnit("boot")!.ContentBytes + index.FindUnit("common")!.ContentBytes));
            Assert.That(index.Duplications.Single().Units, Is.EqualTo(new[] { "u1", "u2" }));
            Assert.Throws<ArgumentException>(() => index.Ancestors("nowhere"));
        }

        [Test]
        public void FailureOrder_IsSizeThenDigestThenFormatThenVersion()
        {
            var bytes = UnitOriginFixture.Publish(_root);
            var large = new byte[ContentManifestValidation.MaxManifestBytes + 1];
            Assert.That(ContentRevisionIndex.Read(large, "0").Failure, Is.EqualTo(ContentRevisionIndexFailure.TooLarge));
            Assert.That(ContentRevisionIndex.Read(bytes, new string('0', 64)).Failure, Is.EqualTo(ContentRevisionIndexFailure.DigestMismatch));
            var notJson = Encoding.UTF8.GetBytes("not json");
            Assert.That(ContentRevisionIndex.Read(notJson, ContentDeliveryFiles.Sha256(notJson)).Failure, Is.EqualTo(ContentRevisionIndexFailure.InvalidFormat));
            var missing = Encoding.UTF8.GetBytes("{\"version\":2}");
            Assert.That(ContentRevisionIndex.Read(missing, ContentDeliveryFiles.Sha256(missing)).Failure, Is.EqualTo(ContentRevisionIndexFailure.InvalidFormat),
                "形（必須の欄）の検査は版より先");
            Assert.That(Read(x => x.version = 2).Failure, Is.EqualTo(ContentRevisionIndexFailure.UnsupportedVersion));
        }

        [TestCase("TwoTops")]
        [TestCase("MissingParent")]
        [TestCase("Cycle")]
        [TestCase("CaseOnlyNames")]
        [TestCase("KeyOverlap")]
        [TestCase("RepresentationSplit")]
        [TestCase("NoBootstrap")]
        [TestCase("IdentityMismatch")]
        [TestCase("BadDigest")]
        public void BrokenIndexes_FailValidation(string variant)
        {
            var index = Read(file =>
            {
                var u1 = file.units.Single(x => x.name == "u1");
                var u2 = file.units.Single(x => x.name == "u2");
                switch (variant)
                {
                    case "TwoTops": u2.parent = ""; break;
                    case "MissingParent": u2.parent = "nowhere"; break;
                    case "Cycle": file.units.Single(x => x.name == "group").parent = "u1"; break;
                    case "CaseOnlyNames": u2.name = "U1"; u2.identity = UnitOriginFixture.Identity("U1"); break;
                    case "KeyOverlap": u2.roots = u2.roots.Append(u1.roots[0]).ToArray(); break;
                    case "RepresentationSplit":
                        u2.roots = u2.roots.Append(new ContentTransportIndexEntry { logicalKey = "SceneU1", kind = "Scene", representation = "Whitebox" }).ToArray();
                        break;
                    case "NoBootstrap": file.bootstrapUnit = "nowhere"; break;
                    case "IdentityMismatch": u1.identity = UnitOriginFixture.Identity("u2"); break;
                    case "BadDigest": u1.manifestSha256 = "XYZ"; break;
                }
            });
            Assert.That(index.IsValid, Is.False);
            Assert.That(index.Failure, Is.EqualTo(ContentRevisionIndexFailure.InvalidIndex), index.Detail);
            Assert.That(index.Units, Is.Empty);
            Assert.Throws<InvalidOperationException>(() => index.Ancestors("u1"));
        }

        /// <summary>索引の Unity の版は記録として必須の欄で、空・空白は形式の不備として拒む。実行中と違う版は拒まない。</summary>
        [Test]
        public void RejectsBlankUnityVersion()
        {
            Assert.That(Read(x => x.unityVersion = "").Failure, Is.EqualTo(ContentRevisionIndexFailure.InvalidIndex));
            Assert.That(Read(x => x.unityVersion = " ").Failure, Is.EqualTo(ContentRevisionIndexFailure.InvalidIndex));
            var other = Read(x => x.unityVersion = "6000.6.0f1");
            Assert.That(other.IsValid, Is.True, other.Failure + ": " + other.Detail);
        }

        [Test]
        public void UnitIdentity_IsReservedByItsSeparator()
        {
            Assert.That(ContentRevisionIndex.UnitIdentity("rev", "u1"), Is.EqualTo("rev.u.u1"));
            Assert.That(ContentRevisionIndex.IsUnitIdentity("20261204T000000000Z-abc.u.u1"), Is.True);
            Assert.That(ContentRevisionIndex.IsUnitIdentity("20261204T000000000Z-0123456789abcdef0123456789abcdef"), Is.False,
                "今の build の identity は '.' を含まない");
            Assert.That(ContentManifestValidation.Segment(UnitOriginFixture.Identity(new string('a', 48))), Is.True, "103 字以内の segment");
        }
    }
}
