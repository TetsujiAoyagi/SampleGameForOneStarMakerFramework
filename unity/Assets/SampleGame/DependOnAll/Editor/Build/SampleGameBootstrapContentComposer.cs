#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using SampleGame.DependOnAll;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// SampleGame の bootstrap（UICommon の Scene と SceneResourceMap）の場所と論理 key。合成そのものは機構の <see cref="BootstrapComposer"/> が行い、
    /// ここは SampleGame の値を渡す互換の入口だけを持つ。
    /// </summary>
    internal static class SampleGameBootstrapContentComposer
    {
        internal const string UiCommonLogicalKey = DirectoryBootstrapKeys.UiCommonScene;
        internal const string SceneResourceMapLogicalKey = DirectoryBootstrapKeys.SceneResourceMap;
        internal const string UiCommonPath = "Assets/OneStarMaker/Scenes/UISystem/UIScene.unity";
        internal const string SceneResourceMapPath = "Assets/OneStarMakerCommon/SceneMap/SceneResourceMap.asset";
        internal const string Representation = DirectoryBootstrapKeys.Representation;

        /// <summary>SampleGame の bootstrap の key（出所の名前を含む）。</summary>
        internal static BootstrapKeys Keys { get; } =
            new(UiCommonLogicalKey, SceneResourceMapLogicalKey, Representation, "samplegame-bootstrap");

        internal static BootstrapComposition Compose(
            BuildPlan plan,
            BuildMaterializationSnapshot snapshot,
            string uiGuid,
            BuildDependencySnapshot uiClosure,
            string mapGuid,
            BuildDependencySnapshot mapClosure) =>
            BootstrapComposer.Compose(plan, snapshot, uiGuid, uiClosure, mapGuid, mapClosure, Keys);
    }
}
