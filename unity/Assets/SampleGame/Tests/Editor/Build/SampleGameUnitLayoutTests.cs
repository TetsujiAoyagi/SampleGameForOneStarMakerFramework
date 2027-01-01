#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 実 SceneResourceMap の単位の分け方（Unity の build はしない）。期待は 27 章 §3 の置き場の木から literal で書き、製品の導出を使わない。
    /// 実 build の計画の所属は実機の case（E1 の units.json）で読む。
    /// </summary>
    public sealed class SampleGameUnitLayoutTests
    {
        private const string MapPath = "Assets/OneStarMakerCommon/SceneMap/SceneResourceMap.asset";
        private const string UiCommonKey = "samplegame:bootstrap:uicommon";
        private const string MapKey = "samplegame:bootstrap:scene-resource-map";

        [Test]
        public void EveryNodeCarriesItsDefinitionAsset()
        {
            var expected = DefinitionGuidsFromTheMap();
            var graph = SampleGameContentBuild.Materialize().Snapshot!.Graph;

            Assert.That(graph.Select(x => x.Identity), Is.EquivalentTo(expected.Keys));
            foreach (var node in graph)
                Assert.That(node.DefinitionAssetGuid, Is.EqualTo(expected[node.Identity]), node.Identity);
        }

        [Test]
        public void EveryDeclaration_HasNoLayoutIssue()
        {
            Assert.That(SampleGameBuildPurposes.All, Is.Not.Empty);
            foreach (var declaration in SampleGameBuildPurposes.All)
            {
                var prepared = SampleGameUnitReleaseBatch.Stages.Default.Prepare(declaration);
                var result = SampleGameUnitLayout.Create(prepared.Plan, prepared.Snapshot);
                Assert.That(result.Issues.Select(x => x.ToString()), Is.Empty, declaration.Name);
                Assert.That(result.Layout, Is.Not.Null, declaration.Name);
            }
        }

        [TestCase("spring-full", new[] { "Spring" })]
        [TestCase("all-full", new[] { "Autumn", "Spring", "Summer", "Winter" })]
        public void Layout_MatchesTheFolderTree(string name, string[] seasons)
        {
            var layout = Layout(name, out _, out _);

            var units = new[] { "common<", "OutGameScene<common", "InGameScene<common" }
                .Concat(seasons.Select(x => "Season_" + x + "<InGameScene"));
            Assert.That(layout.Units.Select(x => x.Name + "<" + (x.Parent ?? "")), Is.EquivalentTo(units));
            Assert.That(layout.BootstrapUnit, Is.EqualTo("OutGameScene"));

            var roots = layout.Roots.GroupBy(x => x.LogicalKey).ToDictionary(x => x.Key, x => x.Select(y => y.Unit).Distinct().ToArray());
            var expectedRoots = new Dictionary<string, string>
            {
                [UiCommonKey] = "common", [MapKey] = "common",
                ["Title"] = "OutGameScene", ["HpGauge"] = "OutGameScene", ["ConfirmDialog"] = "OutGameScene",
                ["PlayerScene"] = "InGameScene", ["InGameMenu"] = "InGameScene", ["EquipmentMenu"] = "InGameScene", ["ItemMenu"] = "InGameScene", ["ItemDetail"] = "InGameScene",
                ["Spring_Cell_0_0"] = "Season_Spring", ["Spring_Lighting"] = "Season_Spring",
            };
            if (seasons.Contains("Summer")) expectedRoots["Summer_Cell_0_0"] = "Season_Summer";
            foreach (var pair in expectedRoots)
                Assert.That(roots.TryGetValue(pair.Key, out var unit) ? unit : Array.Empty<string>(), Is.EqualTo(new[] { pair.Value }), pair.Key);
            Assert.That(roots.Keys.Where(x => x.StartsWith("Summer_", StringComparison.Ordinal)), seasons.Contains("Summer") ? Is.Not.Empty : Is.Empty,
                "選ばない季節の root は無い");

            // 定義の asset（map が直接参照する SceneResource の .asset）は全て common。
            var definitions = DefinitionGuidsFromTheMap().Values.OfType<string>()
                .Where(x => AssetDatabase.GUIDToAssetPath(x).StartsWith("Assets/SampleGame/", StringComparison.Ordinal)).ToArray();
            Assert.That(definitions, Is.Not.Empty);
            var notCommon = definitions.Where(x => !layout.AssetOwners.TryGetValue(x, out var owner) || owner != "common")
                .Select(x => AssetDatabase.GUIDToAssetPath(x) + "=" + (layout.AssetOwners.TryGetValue(x, out var owner) ? owner : "(none)")).ToArray();
            Assert.That(notCommon, Is.Empty);
        }

        [Test]
        public void DirectReads_AreInTheBootstrapOrAncestorUnits()
        {
            var layout = Layout("spring-full", out var plan, out var snapshot);
            var bootstrapSet = new[] { "common", "OutGameScene" };
            var unitOf = layout.Roots.GroupBy(x => x.LogicalKey).ToDictionary(x => x.Key, x => x.Select(y => y.Unit).Distinct().Single());

            // (a) 起動の時に直接読む物（UICommon・map・初回 Scene）は起動の組の単位にある。
            foreach (var key in new[] { UiCommonKey, MapKey, "Title" })
                Assert.That(bootstrapSet, Does.Contain(unitOf[key]), key);

            // (b) 付随 asset の root は、所有する node の Scene の単位かその祖先の単位にある。
            var parents = layout.Units.ToDictionary(x => x.Name, x => x.Parent);
            var graph = snapshot.Graph.ToDictionary(x => x.Identity);
            var attached = plan.SelectedContent.Where(x => x.Owner != null).ToArray();
            Assert.That(attached, Is.Not.Empty);
            foreach (var candidate in attached)
            {
                // node の Scene の単位: node が Scene の root を持てばその root の単位、持たない（payload の無い node）なら node が属する単位
                // （自分か祖先の境界の node。単位の名前は境界の node の identity）。
                string? sceneUnit = unitOf.TryGetValue(candidate.Owner!, out var own) ? own : null;
                var node = candidate.Owner;
                while (sceneUnit == null && node != null)
                {
                    if (parents.ContainsKey(node)) sceneUnit = node;
                    else node = graph.TryGetValue(node, out var current) ? current.Parent : null;
                }
                var rootUnit = unitOf[candidate.LogicalKey];
                var allowed = new List<string>();
                for (var cursor = sceneUnit ?? "common"; cursor != null; cursor = parents[cursor]) allowed.Add(cursor);
                Assert.That(allowed, Does.Contain(rootUnit), candidate.LogicalKey + " (owner " + candidate.Owner + ")");
            }
        }

        private static BuildUnitLayout Layout(string name, out BuildPlan plan, out BuildMaterializationSnapshot snapshot)
        {
            var prepared = SampleGameUnitReleaseBatch.Stages.Default.Prepare(SampleGameBuildPurposes.Find(name));
            plan = prepared.Plan;
            snapshot = prepared.Snapshot;
            var result = SampleGameUnitLayout.Create(plan, snapshot);
            Assert.That(result.Issues.Select(x => x.ToString()), Is.Empty, name);
            return result.Layout!;
        }

        // identity → その SceneResource の asset の GUID。製品の materializer と別の API（object の GUID と local id）で、map の一覧から求める。
        private static Dictionary<string, string?> DefinitionGuidsFromTheMap()
        {
            var map = AssetDatabase.LoadAssetAtPath<SceneResourceMap>(MapPath);
            Assert.That(map != null, Is.True, MapPath);
            var guids = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (var resource in map!.SceneResources)
            {
                Assert.That(resource != null, Is.True, "map の SceneResource が欠けている");
                guids[resource!.Identity] = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(resource, out var guid, out long _) && AssetDatabase.IsMainAsset(resource)
                    ? guid
                    : null;
            }
            return guids;
        }
    }
}
