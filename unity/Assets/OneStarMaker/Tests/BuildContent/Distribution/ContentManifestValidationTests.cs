#nullable enable

using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    public sealed class ContentManifestValidationTests
    {
        [Test]
        public void Validate_ExactCompatibility_AcceptsImmutableSnapshot()
        {
            var manifest = Valid();
            var result = ContentManifestValidation.Validate(manifest, new string('a', 64), Request());
            manifest.files[0].path = "changed";
            Assert.That(result.Files[0].path, Is.EqualTo("content.bin"));
        }

        [TestCase("../escape")]
        [TestCase("dir\\file")]
        [TestCase("CON")]
        [TestCase("file.")]
        [TestCase("a/b/../c")]
        [TestCase("a%2fb")]
        [TestCase("a:stream")]
        public void Validate_UnsafePath_IsRejected(string path)
        {
            var manifest = Valid();
            manifest.files[0].path = path;
            Assert.Throws<ContentDeliveryException>(() => ContentManifestValidation.Validate(manifest, new string('a', 64), Request()));
        }

        [TestCase(".")]
        [TestCase("..")]
        [TestCase("set.")]
        [TestCase("CON")]
        [TestCase("日本語")]
        public void Validate_UnsafeIdentitySegment_IsRejected(string value)
        {
            var manifest = Valid();
            manifest.contentSet = value;
            Assert.Throws<ContentDeliveryException>(() => ContentManifestValidation.Validate(manifest, new string('a', 64), Request(value)));
        }

        [Test]
        public void RequiredFields_NestedFieldCannotSupplyMissingRootField()
        {
            var json = JsonUtility.ToJson(Valid()).Replace("\"version\":1,", "\"extra\":{\"version\":1},");
            Assert.Throws<ContentDeliveryException>(() => ContentManifestValidation.ValidateRequiredFields(json));
        }

        [Test]
        public void RequiredFields_MissingSizeDoesNotBecomeZeroByteFile()
        {
            var json = JsonUtility.ToJson(Valid()).Replace("\"size\":1,", "");
            Assert.Throws<ContentDeliveryException>(() => ContentManifestValidation.ValidateRequiredFields(json));
        }

        [Test]
        public void RequiredFields_DuplicateAndWrongTypeAreRejected()
        {
            var json = JsonUtility.ToJson(Valid());
            Assert.Throws<ContentDeliveryException>(() => ContentManifestValidation.ValidateRequiredFields(
                json.Replace("\"version\":1", "\"version\":1,\"version\":1")));
            Assert.Throws<ContentDeliveryException>(() => ContentManifestValidation.ValidateRequiredFields(
                json.Replace("\"size\":1", "\"size\":\"1\"")));
        }

        [Test]
        public void RequiredFields_UnknownOptionalStructureAndZeroSizeAreAllowed()
        {
            var manifest = Valid();
            manifest.files[0].size = 0;
            var json = JsonUtility.ToJson(manifest);
            json = "{\"optional\":{\"text\":\"braces } ] and quote \\\"\",\"array\":[null,true,1.5]}," + json.Substring(1);
            Assert.DoesNotThrow(() => ContentManifestValidation.ValidateRequiredFields(json));
        }

        // ═══ 宣言の運搬（AC18）: declaration は任意。無い manifest は従来どおり受理され、有る manifest は値が往復する ═══

        [Test]
        public void Declaration_AbsentInJson_IsAcceptedAndReadAsEmpty()
        {
            var json = JsonUtility.ToJson(Valid());
            var start = json.IndexOf(",\"declaration\"", System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThan(0));
            var legacy = json.Substring(0, start) + "}";
            Assert.DoesNotThrow(() => ContentManifestValidation.ValidateRequiredFields(legacy));
            var manifest = JsonUtility.FromJson<ContentTransportManifest>(legacy);
            Assert.That(manifest.declaration, Is.Not.Null);
            Assert.That(manifest.declaration.name, Is.Empty);
            Assert.DoesNotThrow(() => ContentManifestValidation.Validate(manifest, new string('a', 64), Request()));
        }

        [Test]
        public void Declaration_Present_RoundTripsAndDoesNotChangeValidation()
        {
            var manifest = Valid();
            manifest.declaration = new ContentManifestDeclaration
            {
                name = "spring-planner-whitebox",
                representation = "Whitebox",
                runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "world:cellCompanionSet", value = "Planner" } },
            };
            var json = JsonUtility.ToJson(manifest);
            Assert.DoesNotThrow(() => ContentManifestValidation.ValidateRequiredFields(json));
            var copy = JsonUtility.FromJson<ContentTransportManifest>(json);
            Assert.That(copy.declaration.name, Is.EqualTo("spring-planner-whitebox"));
            Assert.That(copy.declaration.representation, Is.EqualTo("Whitebox"));
            Assert.That(copy.declaration.runtimeDefaults[0].key, Is.EqualTo("world:cellCompanionSet"));
            Assert.That(copy.declaration.runtimeDefaults[0].value, Is.EqualTo("Planner"));
            Assert.That(copy.version, Is.EqualTo(1));
            Assert.That(copy.rootSchemaVersion, Is.EqualTo(2));
            Assert.DoesNotThrow(() => ContentManifestValidation.Validate(copy, new string('a', 64), Request()));
        }

        /// <summary>
        /// 実行中と違う Unity の版で build した transport を、検証が通し、install できる（OSM は Unity の版で拒まない）。
        /// 版は前の版・後の版の両方を見る。manifest の版は記録として検証済みの値に残る。
        /// </summary>
        [TestCase("6000.6.0f1")]
        [TestCase("6000.7.0a1")]
        public async System.Threading.Tasks.Task AcceptsAnotherUnityVersion(string unityVersion)
        {
            Assume.That(Application.unityVersion, Is.Not.EqualTo(unityVersion));
            var manifest = Valid();
            manifest.unityVersion = unityVersion;
            var validated = ContentManifestValidation.Validate(manifest, new string('a', 64), Request());
            Assert.That(validated.UnityVersion, Is.EqualTo(unityVersion));

            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "osm-compat-install-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var payload = System.Text.Encoding.UTF8.GetBytes("payload");
                var installable = Valid();
                installable.unityVersion = unityVersion;
                installable.files = new[] { new ContentTransportFile { path = "content.bin", size = payload.Length, sha256 = ContentDeliveryFiles.Sha256(payload) } };
                installable.sourceFiles = System.Array.Empty<ContentSourceFile>();
                var manifestBytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(installable));
                var digest = ContentDeliveryFiles.Sha256(manifestBytes);
                var source = new LocalContentArtifactSource(WriteArtifact(root, manifestBytes, payload));
                System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "cache"));
                var store = new ContentCacheStore(System.IO.Path.Combine(root, "cache"));
                var result = await new ContentInstaller(store).InstallAsync(
                    new ContentInstallRequest(digest, "set", "revision", "StandaloneWindows64-Player", 2, 1024 * 1024), source, System.Threading.CancellationToken.None);
                Assert.That(result, Is.Not.Null);
                Assert.That(System.IO.File.Exists(System.IO.Path.Combine(root, "cache", "installed", "set", "revision", "receipt.json")), Is.True);
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        /// <summary>Unity の版は記録として必須の欄で、空・空白は形式の不備として拒む（照合はしない）。</summary>
        [TestCase("")]
        [TestCase(" ")]
        public void RejectsBlankUnityVersion(string unityVersion)
        {
            var manifest = Valid();
            manifest.unityVersion = unityVersion;
            var error = Assert.Throws<ContentDeliveryException>(() => ContentManifestValidation.Validate(manifest, new string('a', 64), Request()));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.InvalidManifest));
        }

        private static string WriteArtifact(string root, byte[] manifestBytes, byte[] payload)
        {
            var artifact = System.IO.Path.Combine(root, "origin");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(artifact, "content"));
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(artifact, "transport.json"), manifestBytes);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(artifact, "content", "content.bin"), payload);
            return artifact;
        }

        private static ContentInstallRequest Request(string set = "set")
            => new(new string('a', 64), set, "revision", "StandaloneWindows64-Player", 2, 100);

        private static ContentTransportManifest Valid() => new()
        {
            version = 1,
            product = "OneStarMaker",
            contentSet = "set",
            revision = "revision",
            target = "StandaloneWindows64-Player",
            unityVersion = "6000.6.9f1",
            rootSchemaVersion = 2,
            playerConfigSchemaVersion = 1,
            files = new[] { new ContentTransportFile { path = "content.bin", size = 1, sha256 = new string('b', 64) } },
        };
    }
}
