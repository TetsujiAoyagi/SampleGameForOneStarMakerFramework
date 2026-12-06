#nullable enable

using System;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>head の形の規則（作りと読みの往復、読みの規則の表）。</summary>
    public sealed class ContentOriginHeadTests
    {
        private const string Set = OriginFixture.Set;
        private const string Target = OriginFixture.Target;
        private static readonly string Digest = new('a', 64);

        private static ContentOriginHeadRead Read(string json) => ContentOriginHead.Read(Encoding.UTF8.GetBytes(json), Set, Target);

        private static string Head(string version = "1", string set = "\"set\"", string revision = "\"r1\"", string digest = "", string path = "\"r1\"") =>
            "{\"version\":" + version + ",\"contentSet\":" + set + ",\"target\":\"" + Target + "\",\"revision\":" + revision
            + ",\"manifestSha256\":" + (digest.Length == 0 ? "\"" + Digest + "\"" : digest) + ",\"path\":" + path + "}";

        [Test]
        public void CreateThenRead_RoundTripsTheManifestIdentityAndDigest()
        {
            var manifest = OriginFixture.ManifestBytes("r1", Encoding.UTF8.GetBytes("payload"));
            var draft = ContentOriginHead.Create(manifest, "r1");
            Assert.That(draft.RelativePath, Is.EqualTo(".origin/set/StandaloneWindows64-Player.json"));
            var read = ContentOriginHead.Read(draft.Bytes, Set, Target);
            Assert.That(read.State, Is.EqualTo(ContentOriginHeadState.Present), read.Reason);
            Assert.That(read.Head!.revision, Is.EqualTo("r1"));
            Assert.That(read.Head.manifestSha256, Is.EqualTo(ContentDeliveryFiles.Sha256(manifest)));
            Assert.That(read.Head.path, Is.EqualTo("r1"));
        }

        [Test]
        public void Create_RejectsAnInvalidManifestOrPath()
        {
            Assert.Throws<ContentDeliveryException>(() => ContentOriginHead.Create(Encoding.UTF8.GetBytes("{}"), "r1"));
            Assert.Throws<ArgumentException>(() => ContentOriginHead.Create(OriginFixture.ManifestBytes("r1", new byte[1]), "../r1"));
        }

        [TestCase("0", ContentOriginHeadState.None)]
        [TestCase("3", ContentOriginHeadState.Unsupported)]
        [TestCase("-1", ContentOriginHeadState.Invalid)]
        [TestCase("\"1\"", ContentOriginHeadState.Invalid)]
        public void Version(string version, ContentOriginHeadState expected) => Assert.That(Read(Head(version)).State, Is.EqualTo(expected));

        [Test]
        public void ValidHead_IsPresent()
        {
            var read = Read(Head());
            Assert.That(read.State, Is.EqualTo(ContentOriginHeadState.Present));
            Assert.That(read.Form, Is.EqualTo(ContentRevisionForm.Whole), "版 1 は目的 build");
        }

        // 版 2（単位に分けた revision）は字面の JSON で書き、製品の作り方（CreateUnits）を正例の生成に使わない。
        private static string UnitsHead(string? form = "\"units\"", string path = "\"r1\"", string digest = "", string version = "2") =>
            "{\"version\":" + version + ",\"contentSet\":\"set\",\"target\":\"" + Target + "\",\"revision\":\"r1\""
            + (form == null ? "" : ",\"form\":" + form)
            + ",\"manifestSha256\":" + (digest.Length == 0 ? "\"" + Digest + "\"" : digest) + ",\"path\":" + path + "}";

        [Test]
        public void UnitsHead_WrittenAsText_IsPresentWithTheUnitsFormAndItsValues()
        {
            var read = Read(UnitsHead());
            Assert.That(read.State, Is.EqualTo(ContentOriginHeadState.Present), read.Reason);
            Assert.That(read.Form, Is.EqualTo(ContentRevisionForm.Units));
            Assert.That(read.Head!.revision, Is.EqualTo("r1"));
            Assert.That(read.Head.manifestSha256, Is.EqualTo(Digest));
            Assert.That(read.Head.path, Is.EqualTo("r1"));
            Assert.That(read.Head.version, Is.EqualTo(2));
        }

        [TestCase("no form", ContentOriginHeadState.Invalid)]
        [TestCase("form is a number", ContentOriginHeadState.Invalid)]
        [TestCase("unknown form", ContentOriginHeadState.Unsupported)]
        [TestCase("empty form", ContentOriginHeadState.Unsupported)]
        [TestCase("path under another directory", ContentOriginHeadState.Invalid)]
        [TestCase("path is another revision", ContentOriginHeadState.Invalid)]
        [TestCase("upper-case digest", ContentOriginHeadState.Invalid)]
        [TestCase("short digest", ContentOriginHeadState.Invalid)]
        [TestCase("version 3 with the units form", ContentOriginHeadState.Unsupported)]
        public void UnitsHead_RejectedShapes(string shape, ContentOriginHeadState expected)
        {
            var json = shape switch
            {
                "no form" => UnitsHead(form: null),
                "form is a number" => UnitsHead(form: "2"),
                "unknown form" => UnitsHead(form: "\"whole\""),
                "empty form" => UnitsHead(form: "\"\""),
                "path under another directory" => UnitsHead(path: "\"other/r1\""),
                "path is another revision" => UnitsHead(path: "\"r2\""),
                "upper-case digest" => UnitsHead(digest: "\"" + new string('A', 64) + "\""),
                "short digest" => UnitsHead(digest: "\"" + new string('a', 63) + "\""),
                _ => UnitsHead(version: "3"),
            };
            var read = Read(json);
            Assert.That(read.State, Is.EqualTo(expected), shape + ": " + read.Reason);
            Assert.That(read.Head, Is.Null, shape);
        }

        [TestCase("revision is a number")]
        [TestCase("upper-case digest")]
        [TestCase("absolute path")]
        [TestCase("parent path")]
        [TestCase("other content set")]
        [TestCase("missing field")]
        [TestCase("not json")]
        [TestCase("duplicate key")]
        public void MalformedHead_IsInvalid(string shape)
        {
            var json = shape switch
            {
                "revision is a number" => Head(revision: "5"),
                "upper-case digest" => Head(digest: "\"" + new string('A', 64) + "\""),
                "absolute path" => Head(path: "\"C:/r1\""),
                "parent path" => Head(path: "\"../r1\""),
                "other content set" => Head(set: "\"other\""),
                "missing field" => "{\"version\":1,\"contentSet\":\"set\",\"target\":\"" + Target + "\",\"revision\":\"r1\",\"path\":\"r1\"}",
                "not json" => "{ broken",
                _ => "{\"version\":1,\"version\":1}",
            };
            Assert.That(Read(json).State, Is.EqualTo(ContentOriginHeadState.Invalid), shape);
        }

        [Test]
        public void HeadOverTheLimit_IsInvalid() =>
            Assert.That(ContentOriginHead.Read(new byte[ContentOriginHead.MaxBytes + 1], Set, Target).State, Is.EqualTo(ContentOriginHeadState.Invalid));
    }
}
