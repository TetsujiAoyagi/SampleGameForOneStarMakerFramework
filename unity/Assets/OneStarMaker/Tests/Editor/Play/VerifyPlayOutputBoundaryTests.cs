#nullable enable

using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Play;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Play
{
    public sealed class VerifyPlayOutputBoundaryTests
    {
        private static string Approved => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "artifacts", "bs2b"));

        [TestCase("outside")]
        [TestCase("neighbor")]
        [TestCase("relative")]
        public async Task RejectsInvalidPublishParentBeforeBuildOrReuse(string path)
        {
            var definition = PlayHostDiscoveryTests.Definition();
            definition.ContentArtifactsRoot = path switch
            {
                "neighbor" => Approved + "-neighbor",
                "relative" => Path.Combine(Approved, "..", "elsewhere"),
                _ => Path.Combine(Path.GetTempPath(), "outside-content"),
            };
            var builds = 0;
            var installs = 0;
            definition.BuildForVerify = _ => { builds++; throw new AssertionException("Build must not start."); };
            var host = new PlayEntryHost(definition);
            var effects = new VerifyPlayLauncher.DirectoryPlayEffects
            {
                BuildAndPublish = () => { builds++; throw new AssertionException("Reuse must not start."); },
                Install = (_, _) => { installs++; throw new AssertionException("Install must not start."); },
            };
            var stages = new VerifyPlayLauncher.PurposeStages(host.Default, false, host.FirstSceneOf,
                new ContentDeliveryWindow.Settings(), host, effects);
            var outcome = await new VerifyPlaySequence().RunAsync(stages, default);
            Assert.That(outcome.Stage, Is.EqualTo(VerifyPlayStage.Start));
            Assert.That(outcome.Refusal?.Code, Is.EqualTo(PlayRefusalCode.VerifyBuildFailed));
            Assert.That((builds, installs), Is.EqualTo((0, 0)));
        }

        [Test]
        public void AcceptsNormalizedApprovedDestination()
        {
            var root = Path.Combine(Approved, "fixture", "..");
            Assert.DoesNotThrow(() => BuildContentCoordinator.PreflightOutput(root, Path.Combine(Approved, "transport", "fixture")));
        }

        [Test]
        public void RejectsResolvedDestinationBeforePublishOrInstall()
        {
            var definition = PlayHostDiscoveryTests.Definition();
            definition.ContentArtifactsRoot = Approved;
            var builds = 0;
            var installs = 0;
            definition.BuildForVerify = purpose =>
            {
                builds++;
                return new BuildContentResult(Path.Combine("..", "..", "..", "outside"), "", "", "", "", "", "", Array.Empty<BuildContentIssue>(),
                    purpose, BuildContentMode.Full, null, null);
            };
            var host = new PlayEntryHost(definition);
            var effects = new VerifyPlayLauncher.DirectoryPlayEffects
            {
                Install = (_, _) => { installs++; throw new AssertionException("Install must not start."); },
            };
            var stages = new VerifyPlayLauncher.PurposeStages(host.Default, false, host.FirstSceneOf,
                new ContentDeliveryWindow.Settings(), host, effects);
            Assert.Throws<IOException>(() => stages.Produce());
            Assert.That((builds, installs), Is.EqualTo((1, 0)));
        }
    }
}
