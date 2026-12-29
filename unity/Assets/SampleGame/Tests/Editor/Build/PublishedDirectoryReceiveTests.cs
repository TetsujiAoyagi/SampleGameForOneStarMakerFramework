#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// From published directory の照合（結果 file と published directory の組）、標準経路の cache root の既定、
    /// Delivery 窓の手の ledger との関係。published directory と結果 file は合成し、結果 file は BS5b-1 の書き手と同じ
    /// <see cref="SampleGameContentBatch.SuccessFile"/> / <see cref="SampleGameContentBatch.FailureFile"/> を JsonUtility で書く。
    /// </summary>
    public sealed class PublishedDirectoryReceiveTests
    {
        private const string LedgerKey = "OSM.ContentDelivery.PlayBridge.v1";
        private string _root = "";
        private string _published = "";
        private string _revision = "";
        private string _digest = "";
        private string _savedLedger = "";
        private readonly Dictionary<string, string?> _savedEnvironment = new();

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-bs5b2", Guid.NewGuid().ToString("N"));
            _revision = "bs5b2test" + Guid.NewGuid().ToString("N").Substring(0, 12);
            _published = Path.Combine(_root, "published");
            _digest = WritePublished(_published, _revision, "spring-full", "Full", "Full");
            _savedLedger = SessionState.GetString(LedgerKey, string.Empty);
            SessionState.EraseString(LedgerKey);
            foreach (var pair in ContentDeliveryPlayBridge.ContentValues("", "", "", ""))
                _savedEnvironment[pair.Key] = Environment.GetEnvironmentVariable(pair.Key);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var pair in _savedEnvironment) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
            if (_savedLedger.Length == 0) SessionState.EraseString(LedgerKey);
            else SessionState.SetString(LedgerKey, _savedLedger);
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private ContentBatchResult.Success Success(string? digest = null, string? identity = null, string declaration = "spring-full",
            string? publishPath = null) => new()
        {
            identity = identity ?? _revision, publishPath = publishPath ?? _published, manifestSha256 = digest ?? _digest,
            declaration = declaration, buildMode = "Full", exitCode = SampleGameContentBatch.ExitSuccess,
        };

        private static ContentBatchResult.Success Roundtrip(object written) =>
            JsonUtility.FromJson<ContentBatchResult.Success>(JsonUtility.ToJson(written, true));

        [TestCase("missing", "PublishedResultMissing")]
        [TestCase("malformed", "PublishedResultUnreadable")]
        [TestCase("incomplete", "PublishedResultIncomplete")]
        [TestCase("batch-failed", "PublishedBatchFailed")]
        [TestCase("folder", "PublishedDirectoryNotSelected")]
        [TestCase("manifest-missing", "PublishedManifestMissing")]
        [TestCase("manifest-malformed", "PublishedManifestUnreadable")]
        [TestCase("digest", "PublishedResultMismatch")]
        [TestCase("identity", "PublishedResultMismatch")]
        [TestCase("declaration", "PublishedResultMismatch")]
        [TestCase("local-representation", "PublishedResultMismatch")]
        [TestCase("local-defaults", "PublishedResultMismatch")]
        [TestCase("no-declaration", "PublishedManifestDeclarationMissing")]
        [TestCase("not-registered", "DeclarationUnregistered")]
        public async Task ReceiptRefusalsReachTheVerifyRowsAndTheConsole(string failure, string code)
        {
            const string key = PlayEntryVerifyReservation.RefusalKey;
            var before = SessionState.GetString(key, "");
            var resultFile = Path.Combine(_root, "last-result.json");
            var manifest = Path.Combine(_published, "transport.json");
            var result = Success();
            switch (failure)
            {
                case "incomplete": result.identity = ""; break;
                case "batch-failed": result.exitCode = SampleGameContentBatch.ExitBuildFailed; break;
                case "folder": result.publishPath = Path.Combine(_root, "absent"); break;
                case "manifest-missing": File.Delete(manifest); break;
                case "manifest-malformed":
                    File.WriteAllText(manifest, "{\"revision\":");
                    result.manifestSha256 = VerifyPlayLauncher.Sha256(manifest);
                    break;
                case "digest": result.manifestSha256 = new string('0', 64); break;
                case "identity": result.identity = "wrong-revision"; break;
                case "declaration": result.declaration = "spring-whitebox"; break;
                case "local-representation":
                    result.manifestSha256 = WritePublished(_published, _revision, result.declaration, "Whitebox", "Full");
                    break;
                case "local-defaults":
                    result.manifestSha256 = WritePublished(_published, _revision, result.declaration, "Full", "Planner");
                    break;
                case "no-declaration":
                    result.manifestSha256 = WritePublished(_published, _revision, "", "", null);
                    break;
                case "not-registered":
                    result.declaration = "unregistered-fixture";
                    result.manifestSha256 = WritePublished(_published, _revision, result.declaration, "Full", "Full");
                    break;
            }
            if (failure != "missing") File.WriteAllText(resultFile, failure == "malformed" ? "{\"exitCode\":" : JsonUtility.ToJson(result));
            var expectedNext = PlayRefusal.NextActionFor(Enum.Parse<PlayRefusalCode>(code));
            try
            {
                LogAssert.Expect(LogType.Error, new Regex(@"(?s)^\[VerifyPlay\] receive .* at Start: .+\nNext: " + Regex.Escape(expectedNext)));
                var refusal = await VerifyPlayLauncher.ReceiveAsync(PlayHostAccess.Default, resultFile,
                    () => failure == "folder" ? null : throw new AssertionException("Unexpected folder prompt"),
                    false, CancellationToken.None, new VerifyPlayLauncher.DirectoryPlayEffects
                    {
                        ReadMapSceneNames = _ => throw new AssertionException("Editor prechecks preceded receipt validation"),
                        Install = (_, _) => throw new AssertionException("Invalid receipt reached install"),
                    });
                Assert.That(refusal.Stage, Is.EqualTo(VerifyPlayStage.Start));
                Assert.That(refusal.Refusal?.Code.ToString(), Is.EqualTo(code));
                var stored = PlayEntryVerifyReservation.ReadRefusal()!;
                Assert.That((stored.code, stored.reason, stored.nextAction), Is.EqualTo((code, refusal.Refusal!.Reason, expectedNext)));
                var rows = PlayStateRows.Build(PlayStateReader.Read()).ToDictionary(row => row.Key);
                Assert.That(rows["Operations.VerifyCode"].Text, Is.EqualTo(code));
                Assert.That(rows["Operations.VerifyReason"].Text, Is.EqualTo(stored.reason));
                Assert.That(rows["Operations.VerifyNextAction"].Text, Is.EqualTo(expectedNext));
                Assert.That(rows["Operations.VerifyDeclaration"].Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            }
            finally
            {
                if (before.Length == 0) SessionState.EraseString(key);
                else SessionState.SetString(key, before);
            }
        }

        // ═══ AC15 ═══

        [Test]
        public void ResultFile_Success_IsAccepted_AndMatchesThePublishedDirectory()
        {
            var result = Roundtrip(Success());
            Assert.That(VerifyPlayLauncher.ValidateResultFile(result), Is.Null);
            Assert.That(VerifyPlayLauncher.ValidatePublished(result, _published, out var manifest, out var declaration), Is.Null);
            Assert.That(manifest!.revision, Is.EqualTo(_revision));
            Assert.That(declaration!.Name, Is.EqualTo("spring-full"));
        }

        [Test]
        public void ResultFile_FailureFile_IsRejected()
        {
            var result = Roundtrip(new SampleGameContentBatch.FailureFile { exitCode = SampleGameContentBatch.ExitBuildFailed, reason = "x" });
            var refusal = VerifyPlayLauncher.ValidateResultFile(result);
            Assert.That(refusal?.Reason, Does.Contain("exitCode=4"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedBatchFailed));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void ResultFile_MissingFields_AreRejected()
        {
            var result = Roundtrip(Success());
            result.identity = "";
            var refusal = VerifyPlayLauncher.ValidateResultFile(result);
            Assert.That(refusal?.Reason, Does.Contain("identity"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedResultIncomplete));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void ResultFile_ShaMismatch_IsRejectedBeforeInstall()
        {
            var changed = (_digest[0] == '0' ? "1" : "0") + _digest.Substring(1);
            var refusal = VerifyPlayLauncher.ValidatePublished(Roundtrip(Success(digest: changed)), _published, out _, out _);
            Assert.That(refusal?.Reason, Does.Contain("manifestSha256"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedResultMismatch));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void ResultFile_IdentityMismatch_IsRejected()
        {
            var refusal = VerifyPlayLauncher.ValidatePublished(Roundtrip(Success(identity: "other")), _published, out _, out _);
            Assert.That(refusal?.Reason, Does.Contain("batch identity"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedResultMismatch));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void ResultFile_DeclarationMismatch_IsRejected()
        {
            var refusal = VerifyPlayLauncher.ValidatePublished(Roundtrip(Success(declaration: "spring-whitebox")), _published, out _, out _);
            Assert.That(refusal?.Reason, Does.Contain("declaration"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedResultMismatch));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void Manifest_LocalDeclarationFieldsDiffer_IsRejected()
        {
            var other = Path.Combine(_root, "planner-as-full");
            var digest = WritePublished(other, _revision, "spring-planner-whitebox", "Full", "Planner");
            var refusal = VerifyPlayLauncher.ValidatePublished(Roundtrip(Success(digest: digest, declaration: "spring-planner-whitebox",
                publishPath: other)), other, out _, out _);
            Assert.That(refusal?.Reason, Does.Contain("representation"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedResultMismatch));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void Manifest_WithoutDeclaration_PointsToTheManualRoute()
        {
            var other = Path.Combine(_root, "no-declaration");
            var digest = WritePublished(other, _revision, "", "", null);
            var refusal = VerifyPlayLauncher.ValidatePublished(Roundtrip(Success(digest: digest, publishPath: other)), other, out _, out _);
            Assert.That(refusal?.Reason, Does.Contain("OneStarMaker/Content/Delivery"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedManifestDeclarationMissing));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void MalformedResultIsRejectedBeforeChoosingTheDirectory()
        {
            var path = Path.Combine(_root, "last-result.json");
            File.WriteAllText(path, "{ \"exitCode\":");
            var stages = new VerifyPlayLauncher.ReceivedStages(path, () => throw new AssertionException("Before folder selection."),
                false, PlayHostAccess.Default.Read().Require().FirstSceneOf, new ContentDeliveryWindow.Settings());
            var refusal = stages.CheckBeforeStart();
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PublishedResultUnreadable));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void MissingFolderAndManifestFailuresKeepDistinctCodes()
        {
            var path = Path.Combine(_root, "last-result.json");
            VerifyPlayLauncher.ReceivedStages Receive() => new(path, () => null, false,
                PlayHostAccess.Default.Read().Require().FirstSceneOf, new ContentDeliveryWindow.Settings());
            File.WriteAllText(path, JsonUtility.ToJson(Success(publishPath: Path.Combine(_root, "absent"))));
            var noFolder = Receive().CheckBeforeStart();
            Assert.That(noFolder?.Code, Is.EqualTo(PlayRefusalCode.PublishedDirectoryNotSelected));
            Assert.That(noFolder?.NextAction, Is.Not.Empty);

            var manifestPath = Path.Combine(_published, "transport.json");
            File.Delete(manifestPath);
            File.WriteAllText(path, JsonUtility.ToJson(Success()));
            var noManifest = Receive().CheckBeforeStart();
            Assert.That(noManifest?.Code, Is.EqualTo(PlayRefusalCode.PublishedManifestMissing));
            Assert.That(noManifest?.NextAction, Is.Not.Empty);

            File.WriteAllText(manifestPath, "{ \"revision\":");
            File.WriteAllText(path, JsonUtility.ToJson(Success(digest: VerifyPlayLauncher.Sha256(manifestPath))));
            var badManifest = Receive().CheckBeforeStart();
            Assert.That(badManifest?.Code, Is.EqualTo(PlayRefusalCode.PublishedManifestUnreadable));
            Assert.That(badManifest?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void PublishPath_Absent_AsksForTheFolder()
        {
            var chosen = 0;
            var result = Roundtrip(Success(publishPath: Path.Combine(_root, "elsewhere")));
            Assert.That(VerifyPlayLauncher.ResolvePublishedDirectory(result, () => { chosen++; return _published; }), Is.EqualTo(_published));
            Assert.That(chosen, Is.EqualTo(1));
            Assert.That(VerifyPlayLauncher.ResolvePublishedDirectory(Roundtrip(Success()), () => { chosen++; return null; }), Is.EqualTo(_published));
            Assert.That(chosen, Is.EqualTo(1), "publishPath が手元に有れば folder を選ばせない");
        }

        // ═══ AC20: cacheRoot="" は既定の cache root に解決される ═══
        // 既定 root（開発者の実 cache root）へは install しない。install すると開発者の root に跡を残し、容量確保で
        // 開発者の revision を消しうる。任意の root への install は下の WindowUseForNextPlay… と Framework の
        // ContentInstallerTests 等が一時 root で確かめるので、既定 root への実 install はどのテストも確かめない。

        [Test]
        public void EmptyCacheRoot_ResolvesToTheDefaultRoot()
        {
            var stages = new VerifyPlayLauncher.ReceivedStages("unused", () => null, false, SampleGameBuildPurposes.FirstSceneOf,
                new ContentDeliveryWindow.Settings { cacheRoot = "" });
            Assert.That(stages.CacheRoot, Is.EqualTo(VerifyPlayLauncher.ResolveCacheRoot("")));
        }

        // ═══ AC4: 窓の Use For Next Play と 1 回の Play で戻す ledger ═══

        [Test]
        public async Task WindowUseForNextPlay_ResetsLeftoverOnePlayLedger_AndStaysUntilManualReset()
        {
            var cacheRoot = Path.Combine(_root, "cache");
            var stages = new VerifyPlayLauncher.ReceivedStages("unused", () => null, false, SampleGameBuildPurposes.FirstSceneOf,
                new ContentDeliveryWindow.Settings { cacheRoot = cacheRoot });
            var installed = await stages.InstallAsync(VerifyPlayLauncher.ToPublished(_published, _digest, ReadManifest(_published)),
                CancellationToken.None);

            const string firstScene = "SAMPLEGAME_CONTENT__FIRSTSCENE";
            var savedFirstScene = Environment.GetEnvironmentVariable(firstScene);
            try
            {
                Environment.SetEnvironmentVariable(firstScene, null);
                ContentDeliveryPlayBridge.ApplyForOnePlay(new[] { new KeyValuePair<string, string>(firstScene, "Title") });
                ContentDeliveryPlayBridge.Apply(installed.RevisionRoot, installed.ManifestSha256, installed.Revision, "spring-full", "Full");
                var refusal = PlayAsLauncher.OfferDeliveryReset(interactive: false);
                Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.DeliveryLedgerActive));
                Assert.That(refusal?.NextAction, Is.Not.Empty);
                Assert.That(Environment.GetEnvironmentVariable(firstScene), Is.Null, "残った 1 回の Play で戻す値は先に戻す");
                Assert.That(Environment.GetEnvironmentVariable("SAMPLEGAME_CONTENT__RUNTIMEMODE"), Is.EqualTo("directory"));
                Assert.That(ContentDeliveryPlayBridge.HasManualLedger, Is.True);

                ContentDeliveryPlayBridge.HandlePlayModeStateChanged(PlayModeStateChange.EnteredEditMode);
                ContentDeliveryPlayBridge.HandleIdle(isPlaying: false, isPlayingOrWillChangePlaymode: false);
                Assert.That(Environment.GetEnvironmentVariable("SAMPLEGAME_CONTENT__MANIFESTSHA256"), Is.EqualTo(installed.ManifestSha256),
                    "手の ledger は Play の終了でも idle でも戻さない");

                ContentDeliveryPlayBridge.Reset();
                Assert.That(ContentDeliveryPlayBridge.HasManualLedger, Is.False);
            }
            finally { Environment.SetEnvironmentVariable(firstScene, savedFirstScene); }
        }

        // ─── fixture ───

        private static ContentTransportManifest ReadManifest(string published) =>
            JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(Path.Combine(published, "transport.json")));

        /// <summary>1 file の content と、宣言を持つ transport.json を書き、transport.json の SHA-256 を返す。</summary>
        internal static string WritePublished(string published, string revision, string declaration, string representation, string? companion)
        {
            Directory.CreateDirectory(Path.Combine(published, "content"));
            var payload = Encoding.UTF8.GetBytes("bs5b2 payload");
            File.WriteAllBytes(Path.Combine(published, "content", "payload.bin"), payload);
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = "spring-full", revision = revision,
                target = VerifyPlayLauncher.Target, unityVersion = Application.unityVersion,
                rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = Sha(payload) } },
                declaration = new ContentManifestDeclaration
                {
                    name = declaration, representation = representation,
                    runtimeDefaults = companion == null
                        ? Array.Empty<ContentManifestDeclarationValue>()
                        : new[] { new ContentManifestDeclarationValue { key = "world:cellCompanionSet", value = companion } },
                },
            };
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            File.WriteAllBytes(Path.Combine(published, "transport.json"), bytes);
            return Sha(bytes);
        }

        private static string Sha(byte[] value)
        {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(value)).Replace("-", "").ToLowerInvariant();
        }
    }
}
