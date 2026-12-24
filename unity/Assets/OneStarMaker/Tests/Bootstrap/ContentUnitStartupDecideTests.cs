#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.BuildContent;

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

        private static ContentUnitStartupDecision Decide(Dictionary<string, string> values, bool editorPlay = true, bool requiredPlayer = false,
            PlayerContentKind kind = PlayerContentKind.Smoke)
            => ContentUnitStartup.Decide(new AppConfig(new IConfigProvider[] { new Values(values) }), editorPlay, requiredPlayer, kind);

        private sealed class Values : IConfigProvider
        {
            private readonly Dictionary<string, string> _values;
            internal Values(Dictionary<string, string> values) => _values = values;
            public void Load(Dictionary<string, string> store) { foreach (var pair in _values) store[pair.Key] = pair.Value; }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PlayerWithoutUnitKeys_KeepsOrdinaryStartup(bool playable)
        {
            var decision = Decide(WithoutUnitKeys(Valid()), false, true,
                playable ? PlayerContentKind.Playable : PlayerContentKind.Smoke);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.None));
        }

        [Test]
        public void PlayablePlayer_WithUnits_AcceptsTheRevision()
        {
            var decision = Decide(Valid(), false, true, PlayerContentKind.Playable);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            Assert.That(decision.Settings!.Revision, Is.EqualTo(Revision));
            Assert.That(decision.Settings.Overlay, Is.Null);
        }

        [Test]
        public void SmokePlayer_WithUnits_KeepsRejection()
        {
            var decision = Decide(Valid(), false, true, PlayerContentKind.Smoke);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Is.EqualTo("A Player cannot start a revision divided into units (" +
                string.Join(", ", UnitKeyNames) + ")."));
        }

        [Test]
        public void OutsideEditorAndPlayer_KeepsRejection()
        {
            var decision = Decide(Valid(), false, false, PlayerContentKind.Playable);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Is.EqualTo("A revision divided into units is only available in Editor Play Mode."));
        }

        [Test]
        public void UnitOverlay_IsRestrictedToEditorPlay()
        {
            var values = WithOverlay();
            Assert.That(Decide(values, false, true, PlayerContentKind.Playable).Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(Decide(values).Kind, Is.EqualTo(ContentUnitStartupKind.Units));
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

        // ─── 単位の base に重ねる上書きの key の組（判定の表の行ごと。行の名前は test の名前に書く） ───

        private const string OverlayPath = "editor:contentOverlayPath";
        private const string OverlayIdentity = "editor:contentOverlayIdentity";
        private const string BaseUnits = "content:unitOverlayBaseUnits";

        private static Dictionary<string, string> WithOverlay(string? baseUnits = "common,boot,group,u1")
        {
            var values = Valid();
            values[OverlayPath] = Path.Combine(Root, "overlay");
            values[OverlayIdentity] = "overlay-build";
            if (baseUnits != null) values[BaseUnits] = baseUnits;
            return values;
        }

        private static Dictionary<string, string> WithoutUnitKeys(Dictionary<string, string> values)
        {
            foreach (var key in UnitKeyNames) values.Remove(key);
            return values;
        }

        [Test]
        public void Row1_NoUnitKeysNoOverlayNoBaseUnits_IsNone()
            => Assert.That(Decide(WithoutUnitKeys(Valid())).Kind, Is.EqualTo(ContentUnitStartupKind.None));

        [TestCase(false)]
        [TestCase(true)]
        public void Row2_NoUnitKeysButBaseUnits_IsRejected_NotNone(bool withOverlayKeys)
        {
            var values = WithoutUnitKeys(withOverlayKeys ? WithOverlay() : Valid());
            values[BaseUnits] = "group";
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected), "新しい key だけの config を目的 build の判定へ流さない");
            Assert.That(decision.Reason, Does.Contain(BaseUnits));
        }

        [Test]
        public void Row3_UnitKeysWithoutOverlay_IsAUnitPlayWithoutOverlay()
        {
            var decision = Decide(Valid());
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            Assert.That(decision.Settings!.Overlay, Is.Null);
        }

        [TestCase("group")]
        [TestCase("")]
        public void Row4_UnitKeysAndBaseUnitsWithoutOverlay_IsRejected(string value)
        {
            var values = Valid();
            values[BaseUnits] = value;
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Does.Contain(BaseUnits));
        }

        [TestCase(OverlayPath, true)]
        [TestCase(OverlayIdentity, true)]
        [TestCase(OverlayPath, false)]
        [TestCase(OverlayIdentity, false)]
        public void Row5_OnlyOneOverlayKey_IsRejected(string missing, bool withBaseUnits)
        {
            var values = WithOverlay(withBaseUnits ? "common,boot,group,u1" : null);
            values.Remove(missing);
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Does.Contain(missing));
        }

        [Test]
        public void Row6_BothOverlayKeysWithoutBaseUnits_IsRejected_TheMissingKeyIsNotAnEmptySet()
        {
            var decision = Decide(WithOverlay(baseUnits: null));
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Does.Contain(BaseUnits));
        }

        [Test]
        public void Row6Control_TheSameSettingsWithOnlyTheBootstrapSet_IsAUnitOverlayPlay()
        {
            // 起動の組が bootstrap の組だけの計画の形。値は空にならない。
            var decision = Decide(WithOverlay(baseUnits: "common,boot"));
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            Assert.That(decision.Settings!.Overlay!.BaseUnits, Is.EqualTo(new[] { "common", "boot" }));
        }

        [TestCase(OverlayPath, "")]
        [TestCase(OverlayPath, "  ")]
        [TestCase(OverlayIdentity, "")]
        [TestCase(OverlayIdentity, " ")]
        public void Row7_EmptyOverlayPathOrIdentity_IsRejected(string key, string value)
        {
            var values = WithOverlay();
            values[key] = value;
            Assert.That(Decide(values).Kind, Is.EqualTo(ContentUnitStartupKind.Rejected), key);
        }

        [TestCase("")]
        [TestCase("common,boot,,u1")]
        [TestCase(",common,boot")]
        [TestCase("common,boot,")]
        [TestCase("common,boot,boot")]
        [TestCase("common,gr oup")]
        public void Row8_BaseUnitsEmptyOrWithAnEmptyElementOrADuplicateOrABadName_IsRejected(string value)
        {
            var decision = Decide(WithOverlay(value));
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected), value);
            Assert.That(decision.Reason, Does.Contain(BaseUnits));
        }

        [Test]
        public void Row10_BothOverlayKeysAndAValidList_IsAUnitOverlayPlay()
        {
            // 索引への所属と bootstrap の組の包含（Row9）は索引を読む Install が見る（ContentUnitOverlayStartupTests）。
            var decision = Decide(WithOverlay("common,boot,group,u1"));
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            var overlay = decision.Settings!.Overlay!;
            Assert.That(overlay.Path, Is.EqualTo(Path.Combine(Root, "overlay")));
            Assert.That(overlay.Identity, Is.EqualTo("overlay-build"));
            Assert.That(overlay.BaseUnits, Is.EqualTo(new[] { "common", "boot", "group", "u1" }));
        }

        [Test]
        public void OverlayDigestWithUnitKeys_IsStillRejected()
        {
            var values = WithOverlay();
            values["editor:contentOverlayDigest"] = new string('d', 64);
            var decision = Decide(values);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Rejected));
            Assert.That(decision.Reason, Does.Contain("editor:contentOverlayDigest"));
        }

        [Test]
        public void TheBaseUnitsKeyName_IsTheWrittenOne()
            => Assert.That(ContentUnitStartup.UnitOverlayBaseUnitsKey, Is.EqualTo(BaseUnits));
    }
}
