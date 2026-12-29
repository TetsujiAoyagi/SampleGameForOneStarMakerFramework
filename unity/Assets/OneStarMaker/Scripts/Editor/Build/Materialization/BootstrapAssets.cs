#nullable enable

using System;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Editor.Build.Materialization
{
    /// <summary>起動時に host が読む UI Scene と SceneResourceMap の所在と論理名。</summary>
    public sealed class BootstrapAssets
    {
        public BootstrapAssets(string uiScenePath, string uiSceneLogicalKey, string sceneResourceMapPath,
            string sceneResourceMapLogicalKey, string representation, string provenanceSource)
        {
            UiScenePath = Require(uiScenePath, nameof(uiScenePath));
            UiSceneLogicalKey = Require(uiSceneLogicalKey, nameof(uiSceneLogicalKey));
            SceneResourceMapPath = Require(sceneResourceMapPath, nameof(sceneResourceMapPath));
            SceneResourceMapLogicalKey = Require(sceneResourceMapLogicalKey, nameof(sceneResourceMapLogicalKey));
            Representation = Require(representation, nameof(representation));
            ProvenanceSource = Require(provenanceSource, nameof(provenanceSource));
        }

        public string UiScenePath { get; }
        public string UiSceneLogicalKey { get; }
        public string SceneResourceMapPath { get; }
        public string SceneResourceMapLogicalKey { get; }
        public string Representation { get; }
        public string ProvenanceSource { get; }

        internal static string Require(string value, string parameter)
        {
            if (string.IsNullOrWhiteSpace(value) || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
                throw new ArgumentException("Value must be non-empty and have no surrounding whitespace.", parameter);
            return value;
        }
    }

    /// <summary>
    /// 検証用の prefab 一件。content の依存は自身だけに限る。
    /// 検証経路への用途限定と token の管理は host が行う。
    /// </summary>
    public sealed class BuildProbePrefab
    {
        public BuildProbePrefab(string assetPath, string logicalKey, string provenanceSource, string token)
        {
            AssetPath = BootstrapAssets.Require(assetPath, nameof(assetPath));
            LogicalKey = BootstrapAssets.Require(logicalKey, nameof(logicalKey));
            ProvenanceSource = BootstrapAssets.Require(provenanceSource, nameof(provenanceSource));
            Token = BootstrapAssets.Require(token, nameof(token));
        }

        public string AssetPath { get; }
        public string LogicalKey { get; }
        public string ProvenanceSource { get; }
        public string Token { get; }
    }

    /// <summary>宣言の選択結果と、その同じ選択へ起動資源を追加した plan と snapshot。</summary>
    public sealed class PreparedSceneContent
    {
        internal PreparedSceneContent(BuildPurposeResolution resolution, BootstrapComposition? composition)
        {
            Resolution = resolution;
            Plan = composition?.Plan;
            Snapshot = composition?.Snapshot;
        }

        public BuildPurposeResolution Resolution { get; }
        /// <summary>選択に失敗した場合は null。理由は <see cref="Resolution"/> に残る。</summary>
        public BuildPlan? Plan { get; }
        /// <summary>選択に失敗した場合は null。</summary>
        public BuildMaterializationSnapshot? Snapshot { get; }
    }
}
