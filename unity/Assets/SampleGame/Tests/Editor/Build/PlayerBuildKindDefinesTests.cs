#nullable enable

using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 受領書に書く追加の define が、Unity に渡した options の値である事と、測定用の define が測定用の種類だけに在る事を固定する。
    /// 退行時の障害: 測定用の define が入った Player を、製品の Player と読み違える。
    /// </summary>
    public sealed class PlayerBuildKindDefinesTests
    {
        [TestCase("Smoke")]
        [TestCase("Playable")]
        public void Build_PassesNoDefineToTheProductPlayers(string kind)
            => Assert.That(BuiltDefines(kind), Is.Empty, "製品の Player に追加の define を渡さない");

        [Test]
        public void Build_PassesOneDefineToTheMeasurementPlayer()
            => Assert.That(BuiltDefines("SceneLoadWidth"), Is.EqualTo(new[] { "OSM_SCENE_LOAD_WIDTH_MEASUREMENT" }));

        [Test]
        public void MeasurementPlayer_DiffersFromThePlayablePlayerOnlyInTheDefineAndTheOutput()
        {
            var playable = SampleGamePlayerBuildCoordinator.SettingsOf(PlayerBuildKind.Playable);
            var measurement = SampleGamePlayerBuildCoordinator.SettingsOf(PlayerBuildKind.SceneLoadWidth);

            Assert.That(measurement.Declaration, Is.SameAs(playable.Declaration));
            Assert.That(measurement.UsesProbe, Is.EqualTo(playable.UsesProbe));
            Assert.That(measurement.PlayerKindValue, Is.EqualTo(playable.PlayerKindValue));
            Assert.That(measurement.CopiesBootstrap, Is.EqualTo(playable.CopiesBootstrap));
            Assert.That(measurement.ArtifactsDirectoryName, Is.Not.EqualTo(playable.ArtifactsDirectoryName));
        }

        private static string[] BuiltDefines(string kind)
        {
            var pipeline = new CapturingPipeline();
            var settings = SampleGamePlayerBuildCoordinator.SettingsOf((PlayerBuildKind)System.Enum.Parse(typeof(PlayerBuildKind), kind));

            new UnityPlayerBuildAdapter(pipeline).Build(settings, "Assets/Start.unity", "work/Player.exe", "work/metadata", out var passedDefines);

            Assert.That(passedDefines, Is.SameAs(pipeline.Options.extraScriptingDefines));
            return passedDefines;
        }

        private sealed class CapturingPipeline : IUnityPlayerBuildPipeline
        {
            internal BuildPlayerOptions Options { get; private set; }

            public BuildReport Build(BuildPlayerOptions options)
            {
                Options = options;
                return null!;
            }
        }
    }
}
