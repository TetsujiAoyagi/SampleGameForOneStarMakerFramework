#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class ContentDeliverySettingsTests
    {
        [Test]
        public void UnsetAndEmptyAreDistinct()
        {
            var host = PlayHostAccess.Default.Read().Require();
            var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var path = Path.Combine(root, "settings.json");
            try
            {
                var missing = ContentDeliverySettings.Read(path, host);
                Assert.That(missing.contentSet, Is.EqualTo(host.DeliveryContentSet));
                Assert.That(missing.representation, Is.EqualTo(host.DeliveryRepresentation));
                Assert.That(missing.contentSetExplicit || missing.representationExplicit, Is.False);
                ContentDeliverySettings.Save(path, missing, new ContentRetentionPorts());
                Assert.That(File.ReadAllText(path), Does.Contain("\"contentSetExplicit\": false"));
                File.WriteAllText(path, "{\"contentSet\":\"custom\",\"representation\":\"\"}");
                var legacy = ContentDeliverySettings.Read(path, host);
                Assert.That(legacy.contentSet, Is.EqualTo("custom"));
                Assert.That(legacy.contentSetExplicit, Is.True);
                Assert.That(legacy.representation, Is.EqualTo(host.DeliveryRepresentation));
                Assert.That(legacy.representationExplicit, Is.False);

                legacy.contentSet = "";
                legacy.representation = "";
                legacy.representationExplicit = true;
                ContentDeliverySettings.Save(path, legacy, new ContentRetentionPorts());
                Assert.That(File.ReadAllText(path), Does.Contain("\"contentSetExplicit\": true").And.Contain("\"representationExplicit\": true"));
                var explicitlyEmpty = ContentDeliverySettings.Read(path, host);
                Assert.That(explicitlyEmpty.contentSet, Is.Empty);
                Assert.That(explicitlyEmpty.representation, Is.Empty);
                Assert.That(ContentDeliverySettings.RefusalFor(PlayHostRead.Ready(host), explicitlyEmpty)?.Code,
                    Is.EqualTo(PlayRefusalCode.ExplicitEmptySetting));
                Assert.That(VerifyPlayLauncher.ResolveCacheRoot(explicitlyEmpty.cacheRoot), Is.Not.Empty);
            }
            finally { Directory.Delete(root, true); }
        }

        [TestCase("Prepare")]
        [TestCase("Receive")]
        public async Task DeliveryRefusalsReachTheStatusLineAndConsole(string operation)
        {
            var window = ScriptableObject.CreateInstance<ContentDeliveryWindow>();
            try
            {
                var kind = Enum.Parse<ContentDeliveryWindow.Operation>(operation);
                var expected = PlayRefusal.Create(kind == ContentDeliveryWindow.Operation.Receive
                    ? PlayRefusalCode.DeliveryReceiveFailed : PlayRefusalCode.DeliveryPrepareFailed, "fixture delivery failure");
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[ContentDelivery\] reason=.*"
                    + Regex.Escape(expected.Reason) + ".*next=.*" + Regex.Escape(expected.NextAction)));
                var refusal = await window.RunWindowOperation(kind, PlayHostAccess.Default.Read(), new ContentDeliveryWindow.Settings(),
                    false, () => throw new IOException(expected.Reason));
                Assert.That(refusal?.Code, Is.EqualTo(expected.Code));
                Assert.That(window.StatusLine, Is.EqualTo(expected.ForDisplay()));
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }

        [Test]
        public async Task ChangedDeliveryInputAfterPrepareRefusesUseForNextPlay()
        {
            const string ledgerKey = "OSM.ContentDelivery.PlayBridge.v1";
            var priorLedger = SessionState.GetString(ledgerKey, "");
            var originalEnvironment = ContentDeliveryPlayBridge.ContentValues("", "", "", "")
                .ToDictionary(pair => pair.Key, pair => Environment.GetEnvironmentVariable(pair.Key));
            var root = Path.Combine(Path.GetTempPath(), "osm-delivery", Guid.NewGuid().ToString("N").Substring(0, 8));
            var window = ScriptableObject.CreateInstance<ContentDeliveryWindow>();
            try
            {
                SessionState.EraseString(ledgerKey);
                var published = Path.Combine(root, "published");
                const string revision = "fixture-delivery";
                const string declaration = "spring-full";
                var digest = PublishedDirectoryReceiveTests.WritePublished(published, revision, declaration, "Full", "Full");
                var settings = new ContentDeliveryWindow.Settings
                {
                    sourceRoot = published,
                    cacheRoot = Path.Combine(root, "cache"),
                    contentSet = declaration,
                    contentSetExplicit = true,
                    representation = "Full",
                    representationExplicit = true,
                    revision = revision,
                    digest = digest,
                };
                var read = PlayHostAccess.Default.Read();
                var prepared = await window.PrepareFromWindow(read, settings, false, Path.Combine(root, "settings.json"));
                Assert.That(prepared, Is.Null, prepared?.ForDisplay());
                Assert.That(window.StatusLine, Does.StartWith("Prepared revision " + revision));
                Assert.That(settings.preparedDigest, Is.EqualTo(digest));
                Assert.That(Directory.Exists(settings.preparedRoot), Is.True);

                settings.digest = new string('0', 64);
                var expected = PlayRefusal.Create(PlayRefusalCode.DeliveryPrepareFailed,
                    "Inputs changed after Prepare; prepare the selected revision again.");
                LogAssert.Expect(LogType.Warning, "[ContentDelivery] reason=" + PlayEntryRecord.ConsoleToken(expected.Reason, true)
                    + " next=" + PlayEntryRecord.ConsoleToken(expected.NextAction, true));
                var refusal = await window.UsePreparedFromWindow(read, settings, false);
                Assert.That(refusal?.Code, Is.EqualTo(expected.Code));
                Assert.That(refusal?.Reason, Is.EqualTo(expected.Reason));
                Assert.That(refusal?.NextAction, Is.EqualTo(expected.NextAction));
                Assert.That(window.StatusLine, Is.EqualTo(expected.ForDisplay()));
                Assert.That(SessionState.GetString(ledgerKey, ""), Is.Empty);
                foreach (var pair in originalEnvironment)
                    Assert.That(Environment.GetEnvironmentVariable(pair.Key), Is.EqualTo(pair.Value), pair.Key);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
                foreach (var pair in originalEnvironment)
                    Environment.SetEnvironmentVariable(pair.Key, pair.Value);
                if (priorLedger.Length == 0) SessionState.EraseString(ledgerKey);
                else SessionState.SetString(ledgerKey, priorLedger);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public async Task NotReadyRefusesNewOperations()
        {
            using var verifyRefusal = new PlayHostFixture.VerifyRefusalScope();
            var settings = new ContentDeliveryWindow.Settings { representation = "custom", representationExplicit = true };
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            const string ledgerKey = "OSM.ContentDelivery.PlayBridge.v1";
            var ledgerBefore = SessionState.GetString(ledgerKey, "");
            async Task<PlayRefusal?> Run(ContentDeliveryWindow.Operation operation, PlayHostRead read, bool playing, Func<Task> execute)
            {
                PlayRefusal? refusal = null;
                await ContentDeliveryWindow.RunWindowOperation(operation, read, settings, playing, execute, result => refusal = result);
                return refusal;
            }

            Task WriteSettings()
            {
                File.WriteAllText(path, "would be a side effect");
                throw new AssertionException("A refused command reached its body.");
            }

            try
            {
                foreach (var read in new[] { PlayHostRead.Unadopted(), PlayHostRead.NotReady("registering"), PlayHostRead.Invalid("bad registration") })
                foreach (ContentDeliveryWindow.Operation operation in Enum.GetValues(typeof(ContentDeliveryWindow.Operation)))
                {
                    var refusal = await Run(operation, read, false, WriteSettings);
                    Assert.That(refusal?.Code, Is.EqualTo(read.Refusal!.Code));
                    Assert.That(refusal?.NextAction, Is.EqualTo(read.Refusal.NextAction));
                    Assert.That(settings.contentSet, Is.Empty);
                    Assert.That(File.Exists(path), Is.False);
                    Assert.That(SessionState.GetString(ledgerKey, ""), Is.EqualTo(ledgerBefore));
                }

                var host = PlayHostAccess.Default.Read().Require();
                Task<VerifyPlayOutcome>? notReady = null;
                PlayHostAccess? registering = null;
                registering = new PlayHostAccess(() =>
                {
                    PlayHostFixture.ExpectVerifyHostRefusal("verify " + host.Default.Name, registering!.Read().Refusal!);
                    notReady = VerifyPlayLauncher.VerifyAsync(registering!, host.Default, false);
                    return PlayHostRegistration.NotAdopted;
                });
                registering.Read();
                var invalid = new PlayHostAccess(null);
                var unadopted = new PlayHostAccess(() => PlayHostRegistration.NotAdopted);
                PlayHostFixture.ExpectVerifyHostRefusal("verify " + host.Default.Name, invalid.Read().Refusal!);
                PlayHostFixture.ExpectVerifyHostRefusal("verify " + host.Default.Name, unadopted.Read().Refusal!);
                foreach (var (verify, code) in new[]
                {
                    (await notReady!, PlayRefusalCode.HostNotReady),
                    (await VerifyPlayLauncher.VerifyAsync(invalid, host.Default, false), PlayRefusalCode.HostInvalid),
                    (await VerifyPlayLauncher.VerifyAsync(unadopted, host.Default, false),
                        PlayRefusalCode.HostUnadopted),
                })
                {
                    Assert.That(verify.Refusal?.Code, Is.EqualTo(code));
                    Assert.That(verify.Refusal?.NextAction, Is.Not.Empty);
                    Assert.That(SessionState.GetString(ledgerKey, ""), Is.EqualTo(ledgerBefore));
                }

                var ready = PlayHostRead.Ready(host);
                var whilePlaying = await Run(ContentDeliveryWindow.Operation.Prepare, ready, true, WriteSettings);
                Assert.That(whilePlaying?.Code, Is.EqualTo(PlayRefusalCode.PlayInProgress));
                Assert.That(whilePlaying?.NextAction, Is.Not.Empty);
                Assert.That(File.Exists(path), Is.False);
                Assert.That(SessionState.GetString(ledgerKey, ""), Is.EqualTo(ledgerBefore));

                foreach (var (operation, code) in new[]
                {
                    (ContentDeliveryWindow.Operation.Prepare, PlayRefusalCode.DeliveryPrepareFailed),
                    (ContentDeliveryWindow.Operation.UsePrepared, PlayRefusalCode.DeliveryPrepareFailed),
                    (ContentDeliveryWindow.Operation.Receive, PlayRefusalCode.DeliveryReceiveFailed),
                })
                {
                    var attempts = 0;
                    var failure = await Run(operation, ready, false, () =>
                    {
                        attempts++;
                        Assert.That(settings.contentSet, Is.EqualTo(host.DeliveryContentSet));
                        Assert.That(settings.representation, Is.EqualTo("custom"));
                        throw new IOException("fixture I/O");
                    });
                    Assert.That(attempts, Is.EqualTo(1));
                    Assert.That(failure?.Code, Is.EqualTo(code));
                    Assert.That(failure?.Reason, Does.Contain("fixture I/O"));
                    Assert.That(failure?.ForDisplay(), Does.Contain(failure!.NextAction));
                }

                using var cancellation = new CancellationTokenSource();
                ContentDeliveryWindow.CancelDownload(cancellation);
                Assert.That(cancellation.IsCancellationRequested, Is.True);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
