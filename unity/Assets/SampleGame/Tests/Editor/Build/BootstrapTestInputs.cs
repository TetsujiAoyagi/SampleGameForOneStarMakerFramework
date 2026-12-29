#nullable enable

using System;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    // 合成側の pure contract に対する既存 fixture。製品の公開準備口は実 asset の path だけを受ける。
    internal static class BootstrapTestInputs
    {
        internal static BootstrapComposition Compose(BuildPlan plan, BuildMaterializationSnapshot snapshot,
            string uiGuid, BuildDependencySnapshot uiClosure, string mapGuid, BuildDependencySnapshot mapClosure,
            BootstrapAssets? assets = null)
        {
            var input = assets ?? SampleGameBootstrapContentComposer.Assets;
            if (uiGuid != uiClosure.RootGuid || mapGuid != mapClosure.RootGuid)
                throw new ArgumentException("Fixture GUIDs must match their root closures.");
            return BootstrapComposer.Compose(plan, snapshot, new[]
            {
                new BootstrapRoot(input.UiSceneLogicalKey, input.Representation, input.ProvenanceSource, input.UiSceneLogicalKey, uiClosure),
                new BootstrapRoot(input.SceneResourceMapLogicalKey, input.Representation, input.ProvenanceSource, input.SceneResourceMapLogicalKey, mapClosure),
            });
        }

        internal static BootstrapComposition ComposeProbe(BuildPlan plan, BuildMaterializationSnapshot snapshot,
            string guid, string path, string representation, string token)
        {
            var input = Bs4FixtureComposer.Create(path, token);
            var closure = new BuildDependencySnapshot(guid, path, new[] { new BuildDependencyEntry(guid, path) });
            var probe = new BootstrapRoot(input.LogicalKey, representation, input.ProvenanceSource, input.Token, closure);
            return BootstrapComposer.Compose(plan, snapshot, Array.Empty<BootstrapRoot>(), probe);
        }
    }
}
