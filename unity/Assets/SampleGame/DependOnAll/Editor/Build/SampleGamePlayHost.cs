#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.IO;
using System.Linq;
using OneStarMaker.Editor.Build.Content;
using UnityEngine;

[assembly: PlayEntryHostAttribute(typeof(SampleGame.DependOnAll.Editor.Build.SampleGamePlayHost))]

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// SampleGame の登録。宣言・既定・初回 Scene・表現・成果物の配置・build と上書きの関数をゲームの表から渡す。
    /// 値を組むだけで、渡す関数は呼ばない（機構の読取の途中で機構へ戻らない）。
    /// </summary>
    internal sealed class SampleGamePlayHost : IPlayEntryHostProvider
    {
        internal const string LocalPublishOriginId = "samplegame-local-publish";
        internal const string LanOriginId = "samplegame-lan";
        internal const string PlayableBuildGuidance = "Build the playable Player with OneStarMaker/Content/Build Spring Playable Player.";

        public SampleGamePlayHost() { }

        public PlayEntryHostDefinition CreateDefinition() => Definition();

        internal static PlayEntryHostDefinition Definition()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return new PlayEntryHostDefinition
            {
                Declarations = SampleGameBuildPurposes.All,
                DefaultDeclaration = SampleGameBuildPurposes.SpringFull.Name,
                SharedBuilds = new[] { SampleGameBuildPurposes.AllFull.Name },
                FirstSceneOf = SampleGameBuildPurposes.FirstSceneOf,
                SceneVariantOf = SceneVariantOf,
                EnvironmentPrefix = LaunchDefaults.EnvironmentVariablePrefix,
                AppConfigPath = LaunchDefaults.ConfigFilePath,
                SceneResourceMapPath = SampleGameBootstrapContentComposer.SceneResourceMapPath,
                UiCommonPath = SampleGameBootstrapContentComposer.UiCommonPath,
                ContentArtifactsRoot = SampleGameContentBuild.ArtifactsRoot,
                BuildForVerify = declaration => SampleGameContentBuild.BuildResult(declaration, BuildContentMode.Full),
                OverlayContentSetOf = SampleGameContentBuild.OverlayContentSetOf,
                PlayerOverlayContentSetOf = SampleGameContentBuild.PlayerOverlayContentSetOf,
                Bootstrap = SampleGameBootstrapContentComposer.Assets,
                NodeTags = new SeasonSceneTagPolicy(),
                LocalPublishOriginId = LocalPublishOriginId,
                LanOriginId = LanOriginId,
                DefaultOriginRoot = Path.Combine(SampleGameContentBuild.ArtifactsRoot, "transport"),
                DeliveryContentSet = SampleGameBuildPurposes.Bs4SpringFull.Name,
                DeliveryRepresentation = DirectoryBootstrapKeys.Representation,
                Player = new PlayEntryPlayerDefinition
                {
                    Declaration = SampleGameBuildPurposes.SpringFull.Name,
                    ArtifactsRoot = SampleGamePlayerBuildCoordinator.ArtifactsRootOf(projectRoot, PlayerBuildKind.Playable),
                    Executable = SampleGamePlayerBuildCoordinator.PlayerExecutable,
                    StartScene = SampleGamePlayerBuildCoordinator.PlayableStartScene,
                    BuildGuidance = PlayableBuildGuidance,
                    MutationAssetRoot = PlayerBuildProjectMutationLayout.AssetRoot,
                    MutationRuntimeConfig = PlayerBuildProjectMutationLayout.RuntimeConfig,
                    MutationMarker = PlayerBuildProjectMutationLayout.Marker,
                },
            };
        }

        internal static OneStarMaker.Build.Selection.BuildPurposeDeclaration Find(string name) =>
            SampleGameBuildPurposes.All.FirstOrDefault(purpose => string.Equals(purpose.Name, name, StringComparison.Ordinal))
            ?? throw new ArgumentException("Unknown build purpose: " + name, nameof(name));

        /// <summary>表現の主値を source の Play の Variant へ写す。Full は空（Variant 無し）。</summary>
        internal static string SceneVariantOf(string primary) => primary switch
        {
            "Full" => string.Empty,
            "Whitebox" => "Whitebox",
            _ => throw new ArgumentException("Unsupported representation for Play As: " + primary, nameof(primary)),
        };
    }

    /// <summary>SampleGame の Player build が一時に書く場所（build の mutation と、指紋から外す規則が同じ値を使う）。</summary>
    internal static class PlayerBuildProjectMutationLayout
    {
        internal const string AssetRoot = "Assets/Resources/BS4";
        internal const string RuntimeConfig = "Assets/StreamingAssets/bs4-runtime.json";
        internal const string Marker = ".bs4-owner";
    }
}
