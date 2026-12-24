#nullable enable

using System;
using System.IO;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class ContentDeliverySettingsTests
    {
        [Test]
        public void UnsetAndEmptyAreDistinct()
        {
            var host = PlayHostAccess.RequireDefault();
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

        [Test]
        public void NotReadyRefusesNewOperations()
        {
            var settings = new ContentDeliveryWindow.Settings { representation = "custom", representationExplicit = true };
            foreach (var read in new[] { PlayHostRead.Unadopted(), PlayHostRead.NotReady("registering"), PlayHostRead.Invalid("bad registration") })
            {
                var refusal = ContentDeliverySettings.RefusalFor(read, settings);
                Assert.That(refusal?.Code.ToString(), Is.EqualTo("Host" + read.State));
                Assert.That(refusal?.NextAction, Is.Not.Empty);
                Assert.That(settings.contentSet, Is.Empty);
            }
            var host = PlayHostAccess.RequireDefault();
            ContentDeliverySettings.ApplyDefaults(settings, host);
            Assert.That(settings.contentSet, Is.EqualTo(host.DeliveryContentSet));
            Assert.That(settings.representation, Is.EqualTo("custom"));
            Assert.That(ContentDeliverySettings.RefusalFor(PlayHostRead.Ready(host), settings), Is.Null);

            var source = File.ReadAllText(Path.Combine(Application.dataPath, "SampleGame", "DependOnAll", "Editor", "Build", "ContentDeliveryWindow.cs"));
            Assert.That(source, Does.Contain("if (ReadyForOperation()) UsePrepared();"));
            Assert.That(source.Split(new[] { "if (!ReadyForOperation()) return;" }, StringSplitOptions.None).Length, Is.EqualTo(3));
            Assert.That(source, Does.Contain("if (_cts != null && GUILayout.Button(\"Cancel download\")) _cts.Cancel();"));
        }
    }
}
