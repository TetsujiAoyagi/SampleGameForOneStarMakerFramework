#nullable enable

using OneStarMaker.Editor.Build.Materialization;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>SampleGame が起動時に読む UICommon の Scene と SceneResourceMap の場所と論理 key。</summary>
    internal static class SampleGameBootstrapContentComposer
    {
        internal const string UiCommonLogicalKey = DirectoryBootstrapKeys.UiCommonScene;
        internal const string SceneResourceMapLogicalKey = DirectoryBootstrapKeys.SceneResourceMap;
        internal const string UiCommonPath = "Assets/OneStarMaker/Scenes/UISystem/UIScene.unity";
        internal const string SceneResourceMapPath = "Assets/OneStarMakerCommon/SceneMap/SceneResourceMap.asset";
        internal const string Representation = DirectoryBootstrapKeys.Representation;

        internal static BootstrapAssets Assets { get; } = new(UiCommonPath, UiCommonLogicalKey,
            SceneResourceMapPath, SceneResourceMapLogicalKey, Representation, "samplegame-bootstrap");
    }
}
