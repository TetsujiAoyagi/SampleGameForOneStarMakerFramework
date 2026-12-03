#nullable enable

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
            Assert.That(layout.AssetOwners["g03"], Is.EqualTo("Boot"), "U1 と U2 が使う物は LCA の Boot の folder");
            Assert.That(layout.AssetOwners["g04"], Is.EqualTo("Group"), "Scene を持たない Group は明示した folder で境界になる");
            Assert.That(layout.AssetOwners["g06"], Is.EqualTo("U1"), "最も深い単位の folder");
            Assert.That(layout.AssetOwners.ContainsKey("g09"), Is.False, "host の root の外は持ち主なし");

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
            var t = UnitTopology.Create(extraRoots: new[] { ("UICommon", "g10", "Assets/OneStarMaker/Scenes/UICommon.unity") });
            var layout = t.Layout();
            Assert.That(layout.Roots.Single(x => x.LogicalKey == "UICommon").Unit, Is.EqualTo("common"));
        }

        [Test]
        public void FolderComparison_UsesSegmentsNotPrefixes()
        {
            // Boot2 は Boot の folder の下ではない（文字列の prefix で比べると Boot の持ち物と読む）。
            var t = UnitTopology.Create(u1Closure: new[] { ("g20", "Assets/Fx/Boot2/Other.asset") });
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
                { "g07", "Assets/Fx/Boot/Group/U1/U2/SceneU2.unity" }, { "g08", "Assets/Fx/Boot/Group/U1/U2/TexU2.png" }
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
                { "g05", "Assets/Fx/Elsewhere/U1/SceneU1.unity" }, { "g06", "Assets/Fx/Elsewhere/U1/TexU1.png" }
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
            var t = UnitTopology.Create(u1Closure: new[] { ("g21", "Assets/Fx/Loose/Thing.asset") });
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
            var t = UnitTopology.Create(u1Closure: new[] { ("g08", "Assets/Fx/Boot/U2/TexU2.png") });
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
    }
}
