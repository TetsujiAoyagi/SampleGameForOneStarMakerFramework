#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.Bootstrap
{
    /// <summary>
    /// Content Directory の起動の構成の決定。最初に当たった行で結果が決まる判定の表を、失敗の code と文言まで固定する。
    /// 期待は製品の定数を使わずに字面で書く。Play に入らず、native の登録もしない。
    /// </summary>
    public sealed class ContentDirectoryStartupConfigurationTests
    {
        private const string Target = "StandaloneWindows64-Player";
        private const string UnitRevision = "20261205T000000000Z-0123456789abcdef0123456789abcdef";
        private const string PairMessage = "Installed revision path and manifest digest must be provided together.";

        private string _root = "";

        [SetUp]
        public void CreateRoot()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-cds", Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(Path.Combine(_root, "content"));
        }

        [TearDown]
        public void DeleteRoot() => Directory.Delete(_root, true);

        // ─── R1・R3: 単位 ───

        [Test]
        public void InvalidUnitKeys_AreRejectedWithTheUnitReason()
        {
            var values = UnitValues();
            values["content:unitDiskBudgetBytes"] = "0";
            AssertInvalid(() => Editor(values), "content:unitDiskBudgetBytes must be a positive integer.");
        }

        [Test]
        public void UnitKeysWithAddressables_AreRejected()
        {
            var values = UnitValues();
            values["content:runtimeMode"] = "addressables";
            AssertInvalid(() => Editor(values),
                "A revision divided into units needs content:runtimeMode=directory (it is 'addressables').");
        }

        [Test]
        public void EditorUnits_UseTheConfiguredStartupValues()
        {
            var values = UnitValues();
            values["content:representation"] = "Minimal";
            values["content:firstScene"] = " Title ";
            var configuration = Editor(values)!;
            Assert.That(configuration.Units, Is.Not.Null);
            Assert.That(configuration.BuildIdentity, Is.EqualTo(UnitRevision));
            Assert.That(configuration.Representation, Is.EqualTo("Minimal"));
            Assert.That(configuration.FirstScene, Is.EqualTo("Title"));
            Assert.That(configuration.VerifiedRevision, Is.Null);
            Assert.That(configuration.Overlay, Is.Null);
        }

        [Test]
        public void PlayerUnits_UseTheBakedStartupValues()
        {
            var baked = PlayerValues("playable");
            var configuration = Player(baked, UnitOverrides())!;
            Assert.That(configuration.Units, Is.Not.Null);
            Assert.That(configuration.BuildIdentity, Is.EqualTo(UnitRevision));
            Assert.That(configuration.Representation, Is.EqualTo("Full"));
            Assert.That(configuration.FirstScene, Is.EqualTo("Title"));
        }

        [Test]
        public void PlayerUnits_OverriddenProtectedValue_IsRejected()
        {
            var overrides = UnitOverrides();
            overrides["content:firstScene"] = "Other";
            AssertInvalid(() => Player(PlayerValues("playable"), overrides),
                "Protected Player unit content configuration was overridden.");
        }

        // ─── R2: 上書き ───

        [Test]
        public void OverlayKeysWithAddressables_AreRejected()
            => AssertInvalid(() => Editor(new Dictionary<string, string>
            {
                ["content:runtimeMode"] = "addressables",
                ["editor:contentOverlayPath"] = Path.Combine(_root, "overlay"),
                ["editor:contentOverlayIdentity"] = "overlay",
            }), "Content overlay cannot be used with content:runtimeMode=addressables.");

        [Test]
        public void OverlayWithoutInstalledPair_IsRejected()
        {
            var values = EditorDirectoryValues();
            values["editor:contentOverlayPath"] = Path.Combine(_root, "overlay");
            values["editor:contentOverlayIdentity"] = "overlay";
            AssertInvalid(() => Editor(values), "Content overlay can only be layered on a verified installed revision " +
                "(content:installedRevisionPath and content:manifestSha256).");
        }

        // ─── R4・R5: Player の照合 ───

        [Test]
        public void PlayerAddressablesOverride_IsRejected()
            => AssertInvalid(() => Player(PlayerValues("smoke"), new Dictionary<string, string> { ["content:runtimeMode"] = "addressables" }),
                "Protected Player runtime mode was overridden.", "identity");

        [TestCase("content:installedRevisionPath")]
        [TestCase("content:manifestSha256")]
        public void PlayerIncompletePair_IsRejected(string key)
            => AssertInvalid(() => Player(PlayerValues("smoke"), new Dictionary<string, string> { [key] = "value" }), PairMessage, "identity");

        // ─── R6〜R9: mode と pair ───

        [Test]
        public void Addressables_IsNotADirectoryStartup()
            => Assert.That(Editor(new Dictionary<string, string> { ["content:runtimeMode"] = "addressables" }), Is.Null);

        [Test]
        public void AddressablesWithIncompletePair_IsNotADirectoryStartup()
            => Assert.That(Editor(new Dictionary<string, string>
            { ["content:runtimeMode"] = "addressables", ["content:manifestSha256"] = "value" }), Is.Null);

        [Test]
        public void PlayerBakedForAddressables_IsNotADirectoryStartup()
        {
            var baked = PlayerValues("smoke");
            baked["content:runtimeMode"] = "addressables";
            Assert.That(Player(baked, new Dictionary<string, string>()), Is.Null);
        }

        [TestCase("content:installedRevisionPath")]
        [TestCase("content:manifestSha256")]
        public void EditorIncompletePair_IsRejected(string key)
        {
            var values = EditorDirectoryValues();
            values[key] = "value";
            AssertInvalid(() => Editor(values), PairMessage);
        }

        [Test]
        public void MissingModeWithoutPair_IsRejected()
            => AssertInvalid(() => Editor(new Dictionary<string, string>()),
                "content:runtimeMode is required unless a verified installed revision pair is provided.");

        [Test]
        public void MissingModeWithPair_StartsFromTheDirectory()
        {
            var values = InstalledValues();
            values.Remove("content:runtimeMode");
            Assert.That(Editor(values)!.VerifiedRevision, Is.Not.Null);
        }

        [TestCase("")]
        [TestCase("Directory")]
        [TestCase("other")]
        public void UnknownMode_IsRejected(string mode)
            => AssertInvalid(() => Editor(new Dictionary<string, string> { ["content:runtimeMode"] = mode }),
                "content:runtimeMode must be addressables or directory.");

        // ─── R10・R11: Editor の Play でない起動 ───

        [Test]
        public void DirectoryOutsideEditorPlayAndPlayer_IsRejected()
            => AssertInvalid(() => Decide(EditorDirectoryValues(), new ContentDirectoryStartupContext(false, false, null, _root)),
                "Content Directory runtime mode is only available in Editor Play Mode.");

        [Test]
        public void PlayerWithoutBaked_IsRejected()
            => AssertInvalid(() => Decide(PlayerValues("smoke"), new ContentDirectoryStartupContext(false, true, null, _root)),
                "Baked Player content configuration is unavailable.");

        [Test]
        public void Player_StartsFromTheBundledDirectory()
        {
            var configuration = Player(PlayerValues("smoke"), new Dictionary<string, string>())!;
            Assert.That(configuration.Path, Is.EqualTo(Path.GetFullPath(Path.Combine(_root, "content"))));
            Assert.That(configuration.BuildIdentity, Is.EqualTo("identity"));
            Assert.That(configuration.Representation, Is.EqualTo("Full"));
            Assert.That(configuration.FirstScene, Is.EqualTo("Title"));
            Assert.That(configuration.VerifiedRevision, Is.Null);
            Assert.That(configuration.Units, Is.Null);
        }

        [Test]
        public void PlayerMissingBundledDirectory_IsRejected()
        {
            var baked = PlayerValues("smoke");
            baked["content:relativeDirectory"] = "absent";
            AssertInvalid(() => Player(baked, new Dictionary<string, string>()),
                "Configured Player content directory does not exist.", "identity");
        }

        [Test]
        public void PlayerTargetMismatch_KeepsTheLowerFailure()
        {
            var baked = PlayerValues("smoke");
            baked["content:target"] = "other";
            var failure = Assert.Throws<ContentDirectoryException>(() => Player(baked, new Dictionary<string, string>()));
            Assert.That(failure!.Code, Is.EqualTo(ContentDirectoryFailureCode.TargetMismatch));
            Assert.That(failure.Message, Is.EqualTo("Player content target does not match this executable."));
        }

        [Test]
        public void PlayablePlayerWithPairAndOverlay_CarriesTheOverlay()
        {
            var baked = PlayerValues("playable");
            baked["content:buildIdentity"] = "rev";
            var overrides = InstalledPair();
            overrides["editor:contentOverlayPath"] = Path.Combine(_root, "overlay");
            overrides["editor:contentOverlayIdentity"] = "overlay";
            overrides["editor:contentOverlayDigest"] = "digest";
            var configuration = Player(baked, overrides)!;
            Assert.That(configuration.VerifiedRevision!.Identity, Is.EqualTo("rev"));
            Assert.That(configuration.Overlay!.Identity, Is.EqualTo("overlay"));
            Assert.That(configuration.Overlay.Digest, Is.EqualTo("digest"));
        }

        // ─── R12〜R16: Editor の directory ───

        [TestCase("content:directoryPath", "")]
        [TestCase("content:buildIdentity", " ")]
        [TestCase("content:representation", "")]
        public void EditorMissingRequiredValue_IsRejected(string key, string value)
        {
            var values = EditorDirectoryValues();
            values[key] = value;
            AssertInvalid(() => Editor(values), "Directory mode requires absolute directoryPath, buildIdentity, and representation.");
        }

        [Test]
        public void StartupValuesComeFromTheCaller()
        {
            // 共有版は表現 Full・初回 Scene DeclaredScene を宣言している。設定はどちらも違う値を指す。
            var values = InstalledValues();
            values["content:representation"] = "Minimal";
            values["content:firstScene"] = "ConfiguredScene";
            var configuration = Editor(values)!;
            Assert.That(configuration.Representation, Is.EqualTo("Minimal"));
            Assert.That(configuration.FirstScene, Is.EqualTo("ConfiguredScene"));
            Assert.That(configuration.BuildIdentity, Is.EqualTo("rev"));
            Assert.That(configuration.Path, Is.EqualTo(configuration.VerifiedRevision!.ContentPath));

            values.Remove("content:firstScene");
            Assert.That(Editor(values)!.FirstScene, Is.Empty, "宣言の初回 Scene で埋めない");
        }

        [Test]
        public void EditorPairWithOverlay_CarriesTheOverlay()
        {
            var values = InstalledValues();
            values["editor:contentOverlayPath"] = Path.Combine(_root, "overlay");
            values["editor:contentOverlayIdentity"] = "overlay";
            var configuration = Editor(values)!;
            Assert.That(configuration.Overlay!.Identity, Is.EqualTo("overlay"));
            Assert.That(configuration.Overlay.Digest, Is.Null);
        }

        [Test]
        public void EditorRelativePath_IsRejected()
        {
            var values = EditorDirectoryValues();
            values["content:directoryPath"] = "relative/content";
            AssertInvalid(() => Editor(values), "Content directory path is invalid.", "editor-build");
        }

        [Test]
        public void EditorMissingDirectory_IsRejected()
        {
            var values = EditorDirectoryValues();
            values["content:directoryPath"] = Path.Combine(_root, "absent");
            AssertInvalid(() => Editor(values), "Configured content directory does not exist.", "editor-build");
        }

        [TestCase(" Title ", "Title")]
        [TestCase(null, "")]
        public void EditorDirectory_IsNormalizedAndFirstSceneIsTrimmed(string? firstScene, string expected)
        {
            var values = EditorDirectoryValues();
            values["content:directoryPath"] += Path.DirectorySeparatorChar;
            if (firstScene != null) values["content:firstScene"] = firstScene;
            var configuration = Editor(values)!;
            Assert.That(configuration.Path, Is.EqualTo(Path.GetFullPath(Path.Combine(_root, "content"))).IgnoreCase);
            Assert.That(configuration.BuildIdentity, Is.EqualTo("editor-build"));
            Assert.That(configuration.Representation, Is.EqualTo("Full"));
            Assert.That(configuration.FirstScene, Is.EqualTo(expected));
        }

        // ─── 登録と配線が使う値 ───

        [Test]
        public void ConfigurationKeepsTheValuesUsedAfterTheDecision()
        {
            var values = EditorDirectoryValues();
            Assert.That(Editor(values)!.ExpectsEditorSnapshots, Is.False);
            values["editor:playSnapshotExpected"] = "true";
            values["world:mode"] = "season";
            var configuration = Editor(values)!;
            Assert.That(configuration.ExpectsEditorSnapshots, Is.True);
            Assert.That(configuration.ReadStartupValue("world:mode"), Is.EqualTo("season"));
            Assert.That(configuration.ReadStartupValue("world:absent"), Is.Null);
        }

        // ─── 組み立て ───

        private ContentDirectoryStartupConfiguration? Editor(Dictionary<string, string> values)
            => Decide(values, new ContentDirectoryStartupContext(true, false, null, _root));

        private ContentDirectoryStartupConfiguration? Player(Dictionary<string, string> baked, Dictionary<string, string> overrides)
        {
            var merged = new Dictionary<string, string>(baked);
            foreach (var pair in overrides) merged[pair.Key] = pair.Value;
            return Decide(merged, new ContentDirectoryStartupContext(false, true, new PlayerBakedContentConfiguration(Config(baked)), _root));
        }

        private static ContentDirectoryStartupConfiguration? Decide(Dictionary<string, string> values, ContentDirectoryStartupContext context)
            => ContentDirectoryStartupConfiguration.Decide(Config(values), context);

        private static AppConfig Config(Dictionary<string, string> values) => new(new IConfigProvider[] { new Values(values) });

        private static void AssertInvalid(Func<object?> decide, string message, string? buildIdentity = null)
        {
            var failure = Assert.Throws<ContentDirectoryException>(() => decide());
            Assert.That(failure!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            Assert.That(failure.Message, Is.EqualTo(message));
            if (buildIdentity == null) return;
            Assert.That(failure.BuildIdentity, Is.EqualTo(buildIdentity));
            Assert.That(failure.Target, Is.EqualTo(Target));
        }

        private Dictionary<string, string> EditorDirectoryValues() => new()
        {
            ["content:runtimeMode"] = "directory",
            ["content:directoryPath"] = Path.Combine(_root, "content"),
            ["content:buildIdentity"] = "editor-build",
            ["content:representation"] = "Full",
        };

        private static Dictionary<string, string> PlayerValues(string kind) => new()
        {
            ["content:schemaVersion"] = "1", ["content:relativeDirectory"] = "content",
            ["content:buildIdentity"] = "identity", ["content:target"] = Target,
            ["content:runtimeMode"] = "directory", ["content:contentSet"] = "set",
            ["content:representation"] = "Full", ["content:firstScene"] = "Title",
            ["content:playerKind"] = kind,
        };

        private Dictionary<string, string> UnitOverrides() => new()
        {
            ["content:buildIdentity"] = UnitRevision,
            ["content:unitCacheRoot"] = Path.Combine(_root, "cache"),
            ["content:unitContentSet"] = "set",
            ["content:unitRevisionIndexSha256"] = new string('c', 64),
            ["content:unitDiskBudgetBytes"] = "1048576",
            ["content:unitOriginDirectory"] = Path.Combine(_root, "origin"),
        };

        private Dictionary<string, string> UnitValues() => new(UnitOverrides())
        {
            ["content:runtimeMode"] = "directory",
            ["content:representation"] = "Full",
        };

        private Dictionary<string, string> InstalledValues() => new(InstalledPair())
        {
            ["content:runtimeMode"] = "directory",
            ["content:buildIdentity"] = "rev",
            ["content:representation"] = "Full",
        };

        /// <summary>install 済みの revision を 1 つ置き、その pair の 2 key を返す。manifest には表現と初回 Scene の宣言を書く。</summary>
        private Dictionary<string, string> InstalledPair()
        {
            var revision = Path.Combine(_root, "cache", "installed", "set", "rev");
            Directory.CreateDirectory(Path.Combine(revision, "content"));
            var payload = Encoding.UTF8.GetBytes("payload");
            File.WriteAllBytes(Path.Combine(revision, "content", "payload.bin"), payload);
            var manifest = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = "set", revision = "rev", target = Target, unityVersion = "6000.6.9f1",
                rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = ContentDeliveryFiles.Sha256(payload) } },
                declaration = new ContentManifestDeclaration
                {
                    name = "purpose", representation = "Full",
                    runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "content:firstScene", value = "DeclaredScene" } },
                },
            }));
            File.WriteAllBytes(Path.Combine(revision, "transport.json"), manifest);
            var digest = ContentDeliveryFiles.Sha256(manifest);
            File.WriteAllText(Path.Combine(revision, "receipt.json"), JsonUtility.ToJson(new ContentInstallReceipt
            { manifestSha256 = digest, contentSet = "set", revision = "rev", target = Target, installedUtc = "2027-01-02T00:00:00.0000000Z" }));
            return new Dictionary<string, string>
            {
                ["content:installedRevisionPath"] = revision,
                ["content:manifestSha256"] = digest,
            };
        }

        private sealed class Values : IConfigProvider
        {
            private readonly Dictionary<string, string> _values;
            internal Values(Dictionary<string, string> values) => _values = values;
            public void Load(Dictionary<string, string> store) { foreach (var pair in _values) store[pair.Key] = pair.Value; }
        }
    }
}
