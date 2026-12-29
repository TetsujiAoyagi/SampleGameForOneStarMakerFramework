#nullable enable

using OneStarMaker.Editor.Build.Materialization;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>BS4 の検証用 prefab を host の論理名で宣言する。</summary>
    internal static class Bs4FixtureComposer
    {
        internal const string LogicalKey = "bs4:fixture:prefab";

        internal static BuildProbePrefab Create(string prefabPath, string token) => new(prefabPath, LogicalKey, "bs4-fixture", token);
    }
}
