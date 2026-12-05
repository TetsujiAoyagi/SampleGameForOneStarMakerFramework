#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime;

namespace OneStarMaker.Tests.Bootstrap
{
    /// <summary>
    /// 単位に分けた revision の起動の key の判定（AC-B1）。config は test が key と値で作り、製品の <see cref="ContentUnitStartup.Decide"/> に
    /// そのまま渡す（key の名前は字面で書き、製品の定数を期待に使わない）。
    /// </summary>
    public sealed class ContentUnitStartupDecideTests
    {
        private static readonly string Root = Path.Combine(Path.GetTempPath(), "osm-unit-decide");
        private static readonly string Digest = new('c', 64);
        private const string Revision = "20261205T000000000Z-0123456789abcdef0123456789abcdef";

        private static readonly string[] UnitKeyNames =
        {
            "content:unitCacheRoot", "content:unitContentSet", "content:unitRevisionIndexSha256", "content:unitDiskBudgetBytes",
            "content:unitOriginDirectory", "content:unitOriginHttp",
        };

        private static Dictionary<string, string> Valid() => new()
        {
            ["content:runtimeMode"] = "directory",
            ["content:buildIdentity"] = Revision,
            ["content:representation"] = "Full",
            ["content:firstScene"] = "Title",
            ["content:unitCacheRoot"] = Path.Combine(Root, "cache"),
            ["content:unitContentSet"] = "samplegame",
            ["content:unitRevisionIndexSha256"] = Digest,
            ["content:unitDiskBudgetBytes"] = "1073741824",
            ["content:unitOriginDirectory"] = Path.Combine(Root, "origin"),
            ["content:unitOriginHttp"] = "http://192.168.0.2:8080/content/",
        };

        private static ContentUnitStartupDecision Decide(Dictionary<string, string> values, bool editorPlay = true, bool requiredPlayer = false)
            => ContentUnitStartup.Decide(new AppConfig(new IConfigProvider[] { new Values(values) }), editorPlay, requiredPlayer);

        private sealed class Values : IConfigProvider
        {
            private readonly Dictionary<string, string> _values;
            internal Values(Dictionary<string, string> values) => _values = values;
            public void Load(Dictionary<string, string> store) { foreach (var pair in _values) store[pair.Key] = pair.Value; }
        }

        [Test]
        public void ValidUnitSettings_AreUnitsWithEveryValue()
        {
            var decision = Decide(Valid());
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            var settings = decision.Settings!;
            Assert.That(settings.CacheRoot, Is.EqualTo(Path.Combine(Root, "cache")));
            Assert.That(settings.ContentSet, Is.EqualTo("samplegame"));
            Assert.That(settings.Revision, Is.EqualTo(Revision));
            Assert.That(settings.IndexSha256, Is.EqualTo(Digest));
            Assert.That(settings.DiskBudgetBytes, Is.EqualTo(1073741824L));
            Assert.That(settings.OriginDirectory, Is.EqualTo(Path.Combine(Root, "origin")));
            Assert.That(settings.OriginHttp!.AbsoluteUri, Is.EqualTo("http://192.168.0.2:8080/content/"));
            Assert.That(settings.Representation, Is.EqualTo("Full"));
        }

        [TestCase("content:unitOriginDirectory")]
        [TestCase("content:unitOriginHttp")]
        public void OneOriginIsEnough(string removed)
        {
            var values = Valid();
            values.Remove(removed);
            Assert.That(Decide(values).Kind, Is.EqualTo(ContentUnitStartupKind.Units));
        }

        [Test]
        public void NoUnitKey_IsNone()
        {
            var values = Valid();
            foreach (var key in UnitKeyNames) values.Remove(key);
            Assert.That(Decide(values).Kind, Is.EqualTo(ContentUnitStartupKind.None));
            Assert.That(Decide(new Dictionary<string, string>()).Kind, Is.EqualTo(ContentUnitStartupKind.None));
            Assert.That(Decide(new Dictionary<string, string> { ["content:runtimeMode"] = "addressables" }).Kind, Is.EqualTo(ContentUnitStartupKind.None));
        }

        [TestCase("content:unitCacheRoot")]
        [TestCase("content:unitContentSet")]
        [TestCase("content:unitRevisionIndexSha256")]
        [TestCase("content:unitDiskBudgetBytes")]
        [TestCase("content:unitOriginDirectory")]
        [TestCase("content:unitOriginHttp")]
        public void EachUnitKeyAlone_IsRejectedNotNone(string key)
        {
            var values = new Dictionary<string, string> { ["content:runtimeMode"] = "directory", [key] = Valid()[key] };
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected), key);
            Assert.That(decision.Reason, Is.Not.Empty);
        }

        [TestCase("content:unitCacheRoot", null, "content:unitCacheRoot")]
        [TestCase("content:unitCacheRoot", "", "content:unitCacheRoot")]
        [TestCase("content:unitCacheRoot", "relative/cache", "content:unitCacheRoot")]
        [TestCase("content:unitContentSet", null, "content:unitContentSet")]
        [TestCase("content:unitContentSet", "", "content:unitContentSet")]
        [TestCase("content:unitContentSet", "a/b", "content:unitContentSet")]
        [TestCase("content:unitRevisionIndexSha256", null, "content:unitRevisionIndexSha256")]
        [TestCase("content:unitRevisionIndexSha256", "", "content:unitRevisionIndexSha256")]
        [TestCase("content:unitRevisionIndexSha256", "ABC", "content:unitRevisionIndexSha256")]
        [TestCase("content:unitDiskBudgetBytes", null, "content:unitDiskBudgetBytes")]
        [TestCase("content:unitDiskBudgetBytes", "", "content:unitDiskBudgetBytes")]
        [TestCase("content:unitDiskBudgetBytes", "0", "content:unitDiskBudgetBytes")]
        [TestCase("content:unitDiskBudgetBytes", "-5", "content:unitDiskBudgetBytes")]
        [TestCase("content:unitDiskBudgetBytes", "lots", "content:unitDiskBudgetBytes")]
        [TestCase("content:unitOriginDirectory", "", "content:unitOriginDirectory")]
        [TestCase("content:unitOriginDirectory", "relative/origin", "content:unitOriginDirectory")]
        [TestCase("content:unitOriginHttp", "", "content:unitOriginHttp")]
        [TestCase("content:unitOriginHttp", "ftp://host/content/", "content:unitOriginHttp")]
        [TestCase("content:unitOriginHttp", "/content/", "content:unitOriginHttp")]
        [TestCase("content:buildIdentity", null, "content:buildIdentity")]
        [TestCase("content:buildIdentity", "", "content:buildIdentity")]
        [TestCase("content:buildIdentity", "a/b", "content:buildIdentity")]
        [TestCase("content:buildIdentity", "20261205T000000000Z-0123456789abcdef0123456789abcdef.u.boot", "content:buildIdentity")]
        [TestCase("content:representation", null, "content:representation")]
        [TestCase("content:representation", " ", "content:representation")]
        public void MissingEmptyOrMalformedValue_IsRejectedNamingTheKey(string key, string? value, string named)
        {
            var values = Valid();
            if (value == null) values.Remove(key);
            else values[key] = value;
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected), key + "=" + value);
            Assert.That(decision.Reason, Does.Contain(named));
        }

        [Test]
        public void NoOrigin_IsRejected()
        {
            var values = Valid();
            values.Remove("content:unitOriginDirectory");
            values.Remove("content:unitOriginHttp");
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Does.Contain("content:unitOriginDirectory").And.Contain("content:unitOriginHttp"));
        }

        [TestCase("addressables")]
        [TestCase(null)]
        [TestCase("")]
        [TestCase("Directory")]
        public void ModeOtherThanDirectory_IsRejected(string? mode)
        {
            var values = Valid();
            if (mode == null) values.Remove("content:runtimeMode");
            else values["content:runtimeMode"] = mode;
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected), mode);
            Assert.That(decision.Reason, Does.Contain("content:runtimeMode"));
        }

        [TestCase("content:installedRevisionPath")]
        [TestCase("content:manifestSha256")]
        [TestCase("content:directoryPath")]
        [TestCase("editor:contentOverlayPath")]
        [TestCase("editor:contentOverlayIdentity")]
        [TestCase("editor:contentOverlayDigest")]
        public void CombinedWithAnotherStartupKey_IsRejected(string key)
        {
            var values = Valid();
            values[key] = "";
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected), key);
            Assert.That(decision.Reason, Does.Contain(key));
        }

        [Test]
        public void RequiredPlayer_IsRejected()
        {
            var decision = Decide(Valid(), editorPlay: false, requiredPlayer: true);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Does.Contain("Player"));
        }

        [Test]
        public void NotEditorPlay_IsRejected()
        {
            var decision = Decide(Valid(), editorPlay: false);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Does.Contain("Editor Play Mode"));
        }

        [Test]
        public void TheUnitKeySetIsTheSixNames()
            => Assert.That(ContentUnitStartup.UnitKeys.OrderBy(x => x), Is.EqualTo(UnitKeyNames.OrderBy(x => x)));
    }
}
