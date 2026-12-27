#nullable enable

using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 受領書に書く追加の define が、Unity に渡した options の値である事を固定する。
    /// 退行時の障害: 測定用の define が入った Player を、製品の Player と読み違える。
    /// </summary>
    public sealed class PlayerBuildKindDefinesTests
    {
        [Test]
        public void Build_ReportsTheDefinesPassedToUnity()
        {
            var pipeline = new CapturingPipeline();

            new UnityPlayerBuildAdapter(pipeline).Build("Assets/Start.unity", "work/Player.exe", "work/metadata", out var passedDefines);

            Assert.That(passedDefines, Is.SameAs(pipeline.Options.extraScriptingDefines));
            Assert.That(passedDefines, Is.Empty, "製品の Player に追加の define を渡さない");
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
