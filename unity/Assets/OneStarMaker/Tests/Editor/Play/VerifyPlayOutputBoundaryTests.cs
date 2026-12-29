#nullable enable

using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Play;
using OneStarMaker.Tests.Editor.Build;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Play
{
    public sealed class VerifyPlayOutputBoundaryTests
    {
        private static string Approved => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "artifacts", "bs2b"));

        [TestCase("outside")]
        [TestCase("neighbor")]
        [TestCase("relative")]
        [TestCase("root-junction")]
        [TestCase("transport-junction")]
        public async Task RejectsInvalidPublishParentBeforeBuildOrReuse(string path)
        {
            var definition = PlayHostDiscoveryTests.Definition();
            var id = "verify-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var approved = Path.Combine(Approved, id);
            var outside = Path.Combine(Path.GetTempPath(), id);
            definition.ContentArtifactsRoot = path switch
            {
                "neighbor" => Approved + "-" + id,
                "relative" => Path.Combine(Approved, "..", id),
                "outside" => outside,
                _ => approved,
            };
            var resolved = Path.GetFullPath(definition.ContentArtifactsRoot);
            var junction = path switch
            {
                "root-junction" => approved,
                "transport-junction" => Path.Combine(approved, "transport"),
                _ => null,
            };
            var builds = 0;
            var reuses = 0;
            var installs = 0;
            definition.BuildForVerify = _ => { builds++; throw new AssertionException("Build must not start."); };
            var host = new PlayEntryHost(definition);
            Directory.CreateDirectory(Approved);
            Directory.CreateDirectory(outside);
            if (junction != approved) Directory.CreateDirectory(resolved);
            try
            {
                if (junction != null) BuildContentFullModeTests.CreateJunction(junction, outside);
                var sentinel = Path.Combine(outside, "sentinel.txt");
                File.WriteAllText(sentinel, "unchanged");
                var before = Directory.GetFileSystemEntries(resolved);
                foreach (var useExisting in new[] { false, true })
                {
                    var effects = new VerifyPlayLauncher.DirectoryPlayEffects
                    {
                        BuildAndPublish = useExisting ? () => { reuses++; throw new AssertionException("Reuse must not start."); } : null,
                        Install = (_, _) => { installs++; throw new AssertionException("Install must not start."); },
                    };
                    var outcome = await Run(host, effects);
                    Assert.That(outcome.Stage, Is.EqualTo(VerifyPlayStage.Start));
                    Assert.That(outcome.Refusal?.Code, Is.EqualTo(PlayRefusalCode.VerifyBuildFailed));
                    Assert.That((builds, reuses, installs), Is.EqualTo((0, 0, 0)));
                    Assert.That(Directory.GetFileSystemEntries(resolved), Is.EquivalentTo(before));
                    Assert.That(Directory.GetFileSystemEntries(outside), Is.EqualTo(new[] { sentinel }));
                    Assert.That(File.ReadAllText(sentinel), Is.EqualTo("unchanged"));
                }
            }
            finally
            {
                if (junction != null && Directory.Exists(junction)) Directory.Delete(junction);
                if (Directory.Exists(resolved)) Directory.Delete(resolved, recursive: true);
                if (Directory.Exists(outside)) Directory.Delete(outside, recursive: true);
            }
        }

        [Test]
        public async Task AcceptsNormalizedApprovedDestination()
        {
            var definition = PlayHostDiscoveryTests.Definition();
            definition.ContentArtifactsRoot = Path.Combine(Approved, "fixture", "..");
            var host = new PlayEntryHost(definition);
            var installs = 0;
            var bridges = 0;
            var plays = 0;
            var effects = new VerifyPlayLauncher.DirectoryPlayEffects
            {
                ReadMapSceneNames = _ => Array.Empty<string>(),
                BuildAndPublish = () => new PublishedContent(Path.Combine(Approved, "transport", "fixture"),
                    "digest", "fixture", host.Default.Name, host.Default.Name, host.Default.Representation.Primary, host.Default.RuntimeDefaults),
                Install = (_, _) => { installs++; return Task.FromResult(new InstalledContent("fixture", "digest", "fixture")); },
                Bridge = (_, _) => bridges++,
                EnterPlaymode = () => plays++,
            };
            var outcome = await Run(host, effects);
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.PlayRequested), outcome.ToString());
            Assert.That((installs, bridges, plays), Is.EqualTo((1, 1, 1)));
        }

        [Test]
        public async Task RejectsResolvedDestinationBeforePublishOrInstall()
        {
            var definition = PlayHostDiscoveryTests.Definition();
            var folder = "verify-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            definition.ContentArtifactsRoot = Path.Combine(Approved, folder);
            var destination = Path.Combine(Approved, folder + "-escaped");
            var builds = 0;
            var installs = 0;
            definition.BuildForVerify = purpose =>
            {
                builds++;
                return new BuildContentResult(Path.Combine("..", "..", folder + "-escaped"), "", "", "", "", "", "", Array.Empty<BuildContentIssue>(),
                    purpose, BuildContentMode.Full, null, null);
            };
            var host = new PlayEntryHost(definition);
            var effects = new VerifyPlayLauncher.DirectoryPlayEffects
            {
                ReadMapSceneNames = _ => Array.Empty<string>(),
                Install = (_, _) => { installs++; throw new AssertionException("Install must not start."); },
            };
            var outcome = await Run(host, effects);
            Assert.That(outcome.Stage, Is.EqualTo(VerifyPlayStage.Produce));
            Assert.That(outcome.Refusal?.Code, Is.EqualTo(PlayRefusalCode.VerifyPublishFailed));
            Assert.That(outcome.Exception, Is.TypeOf<IOException>());
            Assert.That((builds, installs), Is.EqualTo((1, 0)));
            Assert.That(Directory.Exists(destination), Is.False);
            Assert.That(Directory.Exists(Path.Combine(definition.ContentArtifactsRoot, "transport")), Is.False);
        }

        private static Task<VerifyPlayOutcome> Run(PlayEntryHost host, VerifyPlayLauncher.DirectoryPlayEffects effects) =>
            new VerifyPlaySequence().RunAsync(new VerifyPlayLauncher.PurposeStages(host.Default, false, host.FirstSceneOf,
                new ContentDeliveryWindow.Settings(), host, effects), default);
    }
}
