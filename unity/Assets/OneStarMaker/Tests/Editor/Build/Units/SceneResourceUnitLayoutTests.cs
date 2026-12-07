#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>置き場（27 章の軸 B）から単位の宣言を読む adapter。snapshot の graph と閉包の path だけを読む。</summary>
    public sealed class SceneResourceUnitLayoutTests
    {
        [Test]
        public void FolderTree_DerivesTheUnitTreeOwnersAndRootUnits()
        {
            var t = UnitTopology.Create();
            var result = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input());

            Assert.That(result.HasErrors, Is.False, string.Join("\n", result.Issues));
            var layout = result.Layout!;
            Assert.That(layout.Units.Select(x => x.Name + "<" + (x.Parent ?? "")), Is.EquivalentTo(new[]
            {
                "common<", "Boot<common", "Group<Boot", "U1<Group", "U2<Boot"
            }));
            Assert.That(layout.BootstrapUnit, Is.EqualTo("Boot"));
            Assert.That(layout.Roots.Select(x => x.LogicalKey + "=" + x.Unit), Is.EquivalentTo(new[]
            {
                "Boot=Boot", UnitTopology.AttachedKey("Boot", "ProbeState") + "=common", UnitTopology.AttachedKey("Group", "GroupData") + "=Group",
                "U1=U1", UnitTopology.AttachedKey("U1", "TexU1") + "=U1", "U2=U2", UnitTopology.AttachedKey("U2", "TexU2") + "=U2"
            }), "ProbeState は Boot の付随 asset だが、置き場が Common の folder なので common の root");
            Assert.That(layout.AssetOwners[UnitTopology.G(3)], Is.EqualTo("Boot"), "U1 と U2 が使う物は LCA の Boot の folder");
            Assert.That(layout.AssetOwners[UnitTopology.G(4)], Is.EqualTo("Group"), "Scene を持たない Group は明示した folder で境界になる");
            Assert.That(layout.AssetOwners[UnitTopology.G(6)], Is.EqualTo("U1"), "最も深い単位の folder");
            Assert.That(layout.AssetOwners.ContainsKey(UnitTopology.G(9)), Is.False, "host の root の外は持ち主なし");

            var plan = BuildUnitPlanner.Plan(t.Plan.SelectedContent.Select(c =>
            {
                var d = t.Snapshot.FindDependency(c.PhysicalKey)!;
                return new BuildUnitRootInput(c.LogicalKey, c.LogicalKey.Contains(':') ? "Object" : "Scene", "Full", c.PhysicalKey,
                    d.Entries.Select(e => new BuildUnitClosureEntry(e.Guid, e.Path)));
            }), layout);
            Assert.That(plan.IsValid, Is.True, string.Join("\n", plan.Issues));
            Assert.That(plan.Units.Single(x => x.Name == "U1").Ancestors, Is.EqualTo(new[] { "common", "Boot", "Group" }));
        }

        [Test]
        public void ComposedRootOutsideTheGraphAndHost_GoesToCommon()
        {
            var t = UnitTopology.Create(extraRoots: new[] { ("UICommon", UnitTopology.G(10), "Assets/OneStarMaker/Scenes/UICommon.unity") });
            var layout = t.Layout();
            Assert.That(layout.Roots.Single(x => x.LogicalKey == "UICommon").Unit, Is.EqualTo("common"));
        }

        [Test]
        public void EmptyHostRoots_AreRejectedWithAReason()
        {
            // 空の列を受けると、どの asset も host の root の外と読まれ、持ち主の無い host の asset が素通りする。
            var ex = Assert.Throws<System.ArgumentException>(() => new SceneResourceUnitLayoutInput(
                new[] { "Boot", "Group", "U1", "U2" }, "Boot", System.Array.Empty<string>(), UnitTopology.CommonFolder));
            Assert.That(ex!.ParamName, Is.EqualTo("hostRoots"));
            StringAssert.Contains("host asset root", ex.Message);
        }

        [Test]
        public void FolderComparison_UsesSegmentsNotPrefixes()
        {
            // Boot2 は Boot の folder の下ではない（文字列の prefix で比べると Boot の持ち物と読む）。
            var t = UnitTopology.Create(u1Closure: new[] { (UnitTopology.G(20), "Assets/Fx/Boot2/Other.asset") });
            var result = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input());
            var issue = result.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(SceneResourceUnitLayoutIssueCode.UnownedHostAsset));
            Assert.That(issue.Path, Is.EqualTo("Assets/Fx/Boot2/Other.asset"));
            Assert.That(issue.LogicalKey, Is.EqualTo("U1"));
        }

        [Test]
        public void SiblingFoldersNested_AreRejected()
        {
            // U2（Boot の子）の folder を U1 の folder の下に置く。U1 は U2 の祖先ではない。
            var t = UnitTopology.Create(paths: new Dictionary<string, string>
            {
                { UnitTopology.G(7), "Assets/Fx/Boot/Group/U1/U2/SceneU2.unity" }, { UnitTopology.G(8), "Assets/Fx/Boot/Group/U1/U2/TexU2.png" }
            });
            var issues = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input()).Issues;
            Assert.That(issues.Select(x => x.Code), Does.Contain(SceneResourceUnitLayoutIssueCode.UnitFolderOverlap), string.Join("\n", issues));
        }

        [Test]
        public void BoundaryNodeWithoutPayloadOrFolder_IsRejected()
        {
            var t = UnitTopology.Create();
            var issues = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input(new Dictionary<string, string>())).Issues;
            Assert.That(issues.Select(x => x.Code + ":" + x.Subject), Does.Contain("UnitFolderMissing:Group"));
        }

        [Test]
        public void ChildFolderOutsideTheParentFolder_IsRejected()
        {
            var t = UnitTopology.Create(paths: new Dictionary<string, string>
            {
                { UnitTopology.G(5), "Assets/Fx/Elsewhere/U1/SceneU1.unity" }, { UnitTopology.G(6), "Assets/Fx/Elsewhere/U1/TexU1.png" }
            });
            var issues = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input()).Issues;
            Assert.That(issues.Select(x => x.Code + ":" + x.Subject), Does.Contain("UnitFolderOutsideParent:U1"), string.Join("\n", issues));
        }

        [Test]
        public void CommonFolderOverlappingAUnitFolder_IsRejected()
        {
            var t = UnitTopology.Create();
            var issues = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input(commonFolder: "Assets/Fx/Boot/Common")).Issues;
            Assert.That(issues.Select(x => x.Code + ":" + x.Subject), Does.Contain("CommonFolderOverlap:Boot"), string.Join("\n", issues));
        }

        [Test]
        public void HostAssetOutsideEveryUnitFolder_IsRejectedWithTheRoot()
        {
            var t = UnitTopology.Create(u1Closure: new[] { (UnitTopology.G(21), "Assets/Fx/Loose/Thing.asset") });
            var issue = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input()).Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(SceneResourceUnitLayoutIssueCode.UnownedHostAsset));
            Assert.That(issue.Path, Is.EqualTo("Assets/Fx/Loose/Thing.asset"));
            Assert.That(issue.LogicalKey, Is.EqualTo("U1"));
        }

        [Test]
        public void BoundaryNodeWithoutRoots_IsAnEmptyUnit()
        {
            var empty = new BuildGraphNode("Empty", "Boot", System.Array.Empty<string>(), BuildGraphLoad.OnDemand, System.Array.Empty<string>());
            var t = UnitTopology.Create(extraNodes: new[] { empty });
            var input = UnitTopology.Input(new Dictionary<string, string> { { "Group", UnitTopology.GroupFolder }, { "Empty", "Assets/Fx/Boot/Empty" } },
                new[] { "Boot", "Group", "U1", "U2", "Empty" });
            var issues = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, input).Issues;
            Assert.That(issues.Select(x => x.Code + ":" + x.Subject), Is.EqualTo(new[] { "EmptyUnit:Empty" }));
        }

        [Test]
        public void SiblingAssetReference_IsRejectedByThePlannerAfterTheAdapter()
        {
            // SceneU1 が U2 の folder の texture を直接参照する（27 章 §5 の違反）。adapter は持ち主を読むだけで、拒むのは planner。
            var t = UnitTopology.Create(u1Closure: new[] { (UnitTopology.G(8), "Assets/Fx/Boot/U2/TexU2.png") });
            var layout = t.Layout();
            var plan = BuildUnitPlanner.Plan(t.Plan.SelectedContent.Select(c =>
            {
                var d = t.Snapshot.FindDependency(c.PhysicalKey)!;
                return new BuildUnitRootInput(c.LogicalKey, "Scene", "Full", c.PhysicalKey, d.Entries.Select(e => new BuildUnitClosureEntry(e.Guid, e.Path)));
            }), layout);
            var issue = plan.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildUnitIssueCode.SiblingAssetInClosure));
            Assert.That((issue.Unit, issue.OwnerUnit, issue.FixUnit), Is.EqualTo(("U1", "U2", "Boot")));
        }

        [Test]
        public void SceneAndObjectWithTheSameKeyAndRepresentation_AreOneAssignment()
        {
            // U1 の Scene と同じ logical key・表現の Object の root を U1 の folder に置く。adapter は候補ごとに割り当てを 1 行出すので、
            // 同じ単位への同じ割り当てが 2 行になる。宣言は 1 つで、正しい宣言として build の前に通る。
            var t = UnitTopology.Create(extraRoots: new[] { ("U1", UnitTopology.G(11), "Assets/Fx/Boot/Group/U1/U1Data.asset") });
            var result = SceneResourceUnitLayout.Create(t.Plan, t.Snapshot, UnitTopology.Input());

            Assert.That(result.HasErrors, Is.False, string.Join("\n", result.Issues));
            var layout = result.Layout!;
            Assert.That(layout.Roots.Where(x => x.LogicalKey == "U1").Select(x => x.Representation + "=" + x.Unit), Is.EqualTo(new[] { "Full=U1" }));
            Assert.That(layout.Validate(), Is.Empty);
            var plan = BuildUnitPlanner.Plan(t.Plan.SelectedContent.Select(c =>
            {
                var d = t.Snapshot.FindDependency(c.PhysicalKey)!;
                var kind = c.PhysicalKey == UnitTopology.G(11) || c.LogicalKey.Contains(':') ? "Object" : "Scene";
                return new BuildUnitRootInput(c.LogicalKey, kind, "Full", c.PhysicalKey, d.Entries.Select(e => new BuildUnitClosureEntry(e.Guid, e.Path)));
            }), layout);
            Assert.That(plan.IsValid, Is.True, string.Join("\n", plan.Issues));
        }

        // ---- 定義の asset の持ち主（規則 (vi)）----
        // 合成の root「Map」（host の root の外、common に入る）が SceneResourceMap の役で、閉包に定義の asset を直接持つ。
        private const string MapPath = "Assets/OneStarMakerCommon/SceneMap/Map.asset";
        private static readonly string MapGuid = UnitTopology.G(40);
        // U1 の定義の asset。file の名前は node の identity と違う任意の名前。
        private static readonly (string Guid, string Path) U1Definition = (UnitTopology.G(30), "Assets/Fx/Boot/Group/U1/AnyName.asset");

        [Test]
        public void DefinitionAssetInChildFolder_IsOwnedByCommon()
        {
            var (plan, snapshot) = MapFixture(new Dictionary<string, string> { { "U1", U1Definition.Guid } }, new[] { U1Definition });
            var result = SceneResourceUnitLayout.Create(plan, snapshot, UnitTopology.Input());

            Assert.That(result.HasErrors, Is.False, string.Join("\n", result.Issues));
            var layout = result.Layout!;
            Assert.That(layout.AssetOwners[U1Definition.Guid], Is.EqualTo("common"), "自分の node の単位の folder にある定義の asset は common");
            var (_, withoutRule) = MapFixture(new Dictionary<string, string>(), new[] { U1Definition });
            var unchanged = SceneResourceUnitLayout.Create(plan, withoutRule, UnitTopology.Input()).Layout!;
            Assert.That(unchanged.AssetOwners[U1Definition.Guid], Is.EqualTo("U1"), "GUID の無い node では folder の持ち主のまま");
            Assert.That(layout.Roots.Select(x => x.LogicalKey + "|" + x.Representation + "=" + x.Unit),
                Is.EquivalentTo(unchanged.Roots.Select(x => x.LogicalKey + "|" + x.Representation + "=" + x.Unit)), "root の割り当ては規則の無い時と同じ");
            var units = PlanUnits(plan, snapshot, layout);
            Assert.That(units.IsValid, Is.True, string.Join("\n", units.Issues));
        }

        [TestCase("ScriptableObject", "Assets/Fx/Boot/Group/U1/Data.asset", null)]
        [TestCase("SceneResourceWithoutNode", "Assets/Fx/Boot/Group/U1/OtherResource.asset", null)]
        [TestCase("IdentityNamedAsset", "Assets/Fx/Boot/Group/U1/U1.asset", null)]
        [TestCase("DefinitionInSiblingFolder", "Assets/Fx/Boot/Group/U1/SiblingDefinition.asset", "U2")]
        public void NonDefinitionOrMisplacedAsset_IsStillRejected(string kind, string path, string? definitionOf)
        {
            // (1) の定義の asset に、同じ U1 の folder の別の asset を 1 つ足す。definitionOf が在る時は、その asset は U2（U1 の兄弟）の
            // 定義の asset（軸 B の誤り: U2 の定義が U1 の folder にある）。どれも map の閉包にあり、common の root が U1 の持ち物を参照する。
            var extra = (Guid: UnitTopology.G(31), Path: path);
            var definitions = new Dictionary<string, string> { { "U1", U1Definition.Guid } };
            if (definitionOf != null) definitions[definitionOf] = extra.Guid;
            var (plan, snapshot) = MapFixture(definitions, new[] { U1Definition, extra });
            var result = SceneResourceUnitLayout.Create(plan, snapshot, UnitTopology.Input());

            Assert.That(result.HasErrors, Is.False, kind + ": " + string.Join("\n", result.Issues));
            Assert.That(result.Layout!.AssetOwners[extra.Guid], Is.EqualTo("U1"), kind);
            var issue = PlanUnits(plan, snapshot, result.Layout!).Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildUnitIssueCode.SiblingAssetInClosure), kind);
            Assert.That((issue.Unit, issue.AssetPath, issue.OwnerUnit), Is.EqualTo(("common", path, "U1")), kind);
        }

        [Test]
        public void DefinitionOutsideUnitFolders_IsStillUnownedHostAsset()
        {
            // host の root の下で、どの単位の folder にも Common の folder にも無い定義の asset。規則は持ち主の無い定義を拾わない。
            var loose = (Guid: U1Definition.Guid, Path: "Assets/Fx/Loose/U1Definition.asset");
            var (plan, snapshot) = MapFixture(new Dictionary<string, string> { { "U1", loose.Guid } }, new[] { loose });
            var issue = SceneResourceUnitLayout.Create(plan, snapshot, UnitTopology.Input()).Issues.Single();

            Assert.That(issue.Code, Is.EqualTo(SceneResourceUnitLayoutIssueCode.UnownedHostAsset));
            Assert.That((issue.Path, issue.LogicalKey), Is.EqualTo((loose.Path, "Map")));

            // host の root の外にある定義の asset は持ち主なしのまま残る（D-2 の (3)）。host の root の下の形だけでは、持ち主の無い
            // asset の検査が規則 (vi) の前の表を読むので、規則を持ち主の無い定義へ広げる誤りも同じ issue を出して区別できない。
            // その誤りが見えるのは、ここで持ち主の表に common が入る形だけである。
            var outside = (Guid: U1Definition.Guid, Path: "Assets/Other/U1Definition.asset");
            var (outsidePlan, outsideSnapshot) = MapFixture(new Dictionary<string, string> { { "U1", outside.Guid } }, new[] { outside });
            var result = SceneResourceUnitLayout.Create(outsidePlan, outsideSnapshot, UnitTopology.Input());

            Assert.That(result.Issues, Is.Empty, string.Join("\n", result.Issues));
            Assert.That(result.Layout!.AssetOwners.ContainsKey(outside.Guid), Is.False, "host の root の外の定義は持ち主なし（common に上げない）");
            var units = PlanUnits(outsidePlan, outsideSnapshot, result.Layout!);
            Assert.That(units.IsValid, Is.True, string.Join("\n", units.Issues));
        }

        [Test]
        public void DefinitionRule_DoesNotChangeRootAssignment()
        {
            // U1 の定義の asset が、それ自身 U1 の root（Object の root）でもある形。持ち主の表では common に上がるが、root の単位は
            // 規則の前の folder の持ち主（U1）で決まる。
            var definitionRoot = (Key: "U1", Guid: UnitTopology.G(11), Path: "Assets/Fx/Boot/Group/U1/U1Data.asset");
            var (plan, snapshot) = MapFixture(new Dictionary<string, string> { { "U1", definitionRoot.Guid } },
                new[] { (definitionRoot.Guid, definitionRoot.Path) }, new[] { definitionRoot });
            var result = SceneResourceUnitLayout.Create(plan, snapshot, UnitTopology.Input());

            Assert.That(result.HasErrors, Is.False, string.Join("\n", result.Issues));
            var layout = result.Layout!;
            Assert.That(layout.AssetOwners[definitionRoot.Guid], Is.EqualTo("common"));
            Assert.That(layout.Roots.Where(x => x.LogicalKey == "U1").Select(x => x.Unit).Distinct(), Is.EqualTo(new[] { "U1" }),
                "root の単位は規則の前の持ち主で決まる");
            Assert.That(layout.Roots.Single(x => x.LogicalKey == "Map").Unit, Is.EqualTo("common"));
        }

        [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
        [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        [TestCase("gggggggggggggggggggggggggggggggg")]
        [TestCase("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]
        [TestCase("")]
        public void DefinitionAssetGuid_RejectsNonCanonicalValues(string value)
        {
            var ex = Assert.Throws<ArgumentException>(() => new BuildGraphNode("U1", null, Array.Empty<string>(), BuildGraphLoad.OnDemand,
                Array.Empty<string>(), null, value));
            Assert.That(ex!.ParamName, Is.EqualTo("definitionAssetGuid"));
            Assert.That(new BuildGraphNode("U1", null, Array.Empty<string>(), BuildGraphLoad.OnDemand, Array.Empty<string>(), null, null)
                .DefinitionAssetGuid, Is.Null);
            Assert.That(new BuildGraphNode("U1", null, Array.Empty<string>(), BuildGraphLoad.OnDemand, Array.Empty<string>(), null, UnitTopology.G(30))
                .DefinitionAssetGuid, Is.EqualTo(UnitTopology.G(30)));
        }

        // UnitTopology に合成の root「Map」を足し、Map の閉包に mapClosure を加え、graph の node に定義の asset の GUID を入れた写し。
        private static (BuildPlan Plan, BuildMaterializationSnapshot Snapshot) MapFixture(IReadOnlyDictionary<string, string> definitions,
            IEnumerable<(string Guid, string Path)> mapClosure, IEnumerable<(string Key, string Guid, string Path)>? extraRoots = null)
        {
            var t = UnitTopology.Create(extraRoots: new[] { ("Map", MapGuid, MapPath) }.Concat(extraRoots ?? Array.Empty<(string, string, string)>()));
            var closure = mapClosure.Select(x => new BuildDependencyEntry(x.Guid, x.Path)).ToArray();
            var dependencies = t.Snapshot.Dependencies.Select(d => d.RootGuid == MapGuid
                ? new BuildDependencySnapshot(d.RootGuid, d.RootPath, d.Entries.Concat(closure))
                : d);
            var tags = t.Snapshot.Candidates.ToDictionary(x => x.StableKey,
                x => (IReadOnlyList<BuildTag>)new[] { ScenePayloadMappingPolicy.Tag("Full") });
            var graph = t.Snapshot.Graph.Select(n => new BuildGraphNode(n.Identity, n.Parent, n.Children, n.Load, n.SceneRepresentations,
                n.AttachedAssets, definitions.TryGetValue(n.Identity, out var guid) ? guid : null));
            return (t.Plan, new BuildMaterializationSnapshot(t.Snapshot.Candidates, tags, t.Snapshot.Requirements, dependencies, graph));
        }

        private static BuildUnitPlan PlanUnits(BuildPlan plan, BuildMaterializationSnapshot snapshot, BuildUnitLayout layout)
            => BuildUnitPlanner.Plan(plan.SelectedContent.Select(c =>
            {
                var d = snapshot.FindDependency(c.PhysicalKey)!;
                var scene = !c.LogicalKey.Contains(':') && c.Provenance.SourceKind != "fixture";
                return new BuildUnitRootInput(c.LogicalKey, scene ? "Scene" : "Object", "Full", c.PhysicalKey,
                    d.Entries.Select(e => new BuildUnitClosureEntry(e.Guid, e.Path)));
            }), layout);
    }
}
