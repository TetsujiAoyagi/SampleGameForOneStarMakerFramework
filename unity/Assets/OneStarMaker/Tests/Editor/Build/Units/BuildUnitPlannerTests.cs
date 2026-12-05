#nullable enable

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位の宣言と planner（Unity なし）。木は common → boot → {group → u1, u2}。boot の共有の texture は u1 と u2 が直接参照し、
    /// framework の shader は持ち主なし。
    /// </summary>
    public sealed class BuildUnitPlannerTests
    {
        internal static BuildUnitLayout Layout(IEnumerable<BuildUnitRootAssignment>? roots = null, IReadOnlyDictionary<string, string>? owners = null,
            IEnumerable<BuildUnitDeclaration>? units = null, string bootstrap = "boot")
            => new(units ?? Tree(), bootstrap, roots ?? Assignments(), owners ?? Owners());

        internal static BuildUnitDeclaration[] Tree() => new[]
        {
            new BuildUnitDeclaration("common", null), new BuildUnitDeclaration("boot", "common"),
            new BuildUnitDeclaration("group", "boot"), new BuildUnitDeclaration("u1", "group"), new BuildUnitDeclaration("u2", "boot")
        };

        internal static BuildUnitRootAssignment[] Assignments() => new[]
        {
            new BuildUnitRootAssignment("ProbeState", "Full", "common"), new BuildUnitRootAssignment("Boot", "Full", "boot"),
            new BuildUnitRootAssignment("GroupData", "Full", "group"), new BuildUnitRootAssignment("SceneU1", "Full", "u1"),
            new BuildUnitRootAssignment("TexU1", "Full", "u1"), new BuildUnitRootAssignment("SceneU2", "Full", "u2"),
            new BuildUnitRootAssignment("TexU2", "Full", "u2")
        };

        internal static Dictionary<string, string> Owners() => new()
        {
            { "gprobe", "common" }, { "gboot", "boot" }, { "gtexcommon", "boot" }, { "ggroup", "group" },
            { "gs1", "u1" }, { "gt1", "u1" }, { "gs2", "u2" }, { "gt2", "u2" }
        };

        private static BuildUnitRootInput Root(string key, string kind, string guid, params string[] closure)
            => new(key, kind, "Full", guid, new[] { guid }.Concat(closure).Select(x => new BuildUnitClosureEntry(x, "Assets/F/" + x + ".asset")));

        internal static List<BuildUnitRootInput> Roots(params string[] extraU1Closure) => new()
        {
            Root("ProbeState", "Object", "gprobe"), Root("Boot", "Scene", "gboot", "gtexcommon"), Root("GroupData", "Object", "ggroup"),
            Root("SceneU1", "Scene", "gs1", new[] { "gtexcommon", "gshader", "gprobe", "ggroup" }.Concat(extraU1Closure).ToArray()),
            Root("TexU1", "Object", "gt1"), Root("SceneU2", "Scene", "gs2", "gtexcommon", "gshader"), Root("TexU2", "Object", "gt2")
        };

        [Test]
        public void ValidTree_PlansUnitsAncestorsClosuresAndDuplications()
        {
            var plan = BuildUnitPlanner.Plan(Roots(), Layout());

            Assert.That(plan.IsValid, Is.True, string.Join("\n", plan.Issues));
            Assert.That(plan.Units.Select(x => x.Name), Is.EqualTo(new[] { "common", "boot", "group", "u2", "u1" }), "親 → 子、同じ深さは名前の順");
            var u1 = plan.Units.Single(x => x.Name == "u1");
            Assert.That(u1.Parent, Is.EqualTo("group"));
            Assert.That(u1.Ancestors, Is.EqualTo(new[] { "common", "boot", "group" }));
            Assert.That(u1.Roots.Select(x => x.LogicalKey), Is.EqualTo(new[] { "SceneU1", "TexU1" }));
            Assert.That(u1.ClosureGuids, Is.EqualTo(new[] { "ggroup", "gprobe", "gs1", "gshader", "gt1", "gtexcommon" }));
            Assert.That(plan.Units.Single(x => x.Name == "common").Ancestors, Is.Empty);
            Assert.That(plan.Duplications.Select(x => x.Guid + ":" + string.Join(",", x.Units)), Is.EqualTo(new[]
            {
                "ggroup:group,u1", "gprobe:common,u1", "gshader:u1,u2", "gtexcommon:boot,u1,u2"
            }), "祖先・Common の持ち主の asset と持ち主の無い asset の直接参照は許し、複製の表に入る");
        }

        [Test]
        public void Plan_DoesNotDependOnInputOrder()
        {
            var forward = BuildUnitPlanner.Plan(Roots(), Layout());
            var reversed = BuildUnitPlanner.Plan(Enumerable.Reverse(Roots()).ToList(),
                Layout(Assignments().Reverse(), units: Tree().Reverse()));
            Assert.That(reversed.Units.Select(x => x.Name + "|" + string.Join(",", x.ClosureGuids)),
                Is.EqualTo(forward.Units.Select(x => x.Name + "|" + string.Join(",", x.ClosureGuids))));
        }

        [Test]
        public void SiblingAssetInClosure_IsRejectedWithTheFix()
        {
            var plan = BuildUnitPlanner.Plan(Roots("gt2"), Layout());

            Assert.That(plan.IsValid, Is.False);
            Assert.That(plan.Units, Is.Empty);
            var issue = plan.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildUnitIssueCode.SiblingAssetInClosure));
            Assert.That(issue.Unit, Is.EqualTo("u1"));
            Assert.That(issue.LogicalKey, Is.EqualTo("SceneU1"));
            Assert.That(issue.AssetPath, Is.EqualTo("Assets/F/gt2.asset"));
            Assert.That(issue.OwnerUnit, Is.EqualTo("u2"));
            Assert.That(issue.FixUnit, Is.EqualTo("boot"), "u1 と u2 の最寄りの共通の祖先");
            StringAssert.Contains("Move the asset to the folder of unit boot", issue.Message);
        }

        [Test]
        public void DescendantAssetInClosure_IsRejected()
        {
            var roots = Roots();
            roots[1] = Root("Boot", "Scene", "gboot", "gtexcommon", "gt1");
            var issue = BuildUnitPlanner.Plan(roots, Layout()).Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildUnitIssueCode.SiblingAssetInClosure));
            Assert.That(issue.Unit, Is.EqualTo("boot"));
            Assert.That(issue.FixUnit, Is.EqualTo("boot"));
        }

        [Test]
        public void RepresentationSplitAcrossUnits_IsRejected()
        {
            var roots = Roots();
            roots.Add(new BuildUnitRootInput("SceneU1", "Scene", "Whitebox", "gs1w", new[] { new BuildUnitClosureEntry("gs1w", "Assets/F/gs1w.unity") }));
            var assignments = Assignments().Append(new BuildUnitRootAssignment("SceneU1", "Whitebox", "u2"));

            var plan = BuildUnitPlanner.Plan(roots, Layout(assignments));

            var issue = plan.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildUnitIssueCode.RepresentationSplit));
            Assert.That(issue.LogicalKey, Is.EqualTo("SceneU1"));
            StringAssert.Contains("u1, u2", issue.Message);
        }

        [Test]
        public void TheSameKeyInDifferentKinds_IsNotASplit()
        {
            var roots = Roots();
            roots.Add(new BuildUnitRootInput("SceneU1", "Object", "Full", "gs1o", new[] { new BuildUnitClosureEntry("gs1o", "Assets/F/gs1o.asset") }));
            var plan = BuildUnitPlanner.Plan(roots, Layout(Assignments().Append(new BuildUnitRootAssignment("SceneU1", "Full", "u1"))));
            // 割り当ては (logical key, 表現) なので、kind だけ違う同じ key は同じ単位に入る。
            Assert.That(plan.IsValid, Is.True, string.Join("\n", plan.Issues));
        }

        [Test]
        public void TheSameKeyAssignedToDifferentUnits_IsADuplicateAssignment()
        {
            // 値の同じ割り当ては 1 つにまとまるが、同じ (logical key, 表現) を違う単位へ置く宣言は拒む。
            var layout = Layout(Assignments().Append(new BuildUnitRootAssignment("SceneU1", "Full", "u2")));
            Assert.That(layout.Validate().Select(x => x.Code + ":" + x.LogicalKey),
                Is.EqualTo(new[] { BuildUnitIssueCode.DuplicateRootAssignment + ":SceneU1" }));
        }

        [Test]
        public void EmptyUnit_UnassignedRootAndSameGuidInTwoUnits_AreIssues()
        {
            var units = Tree().Append(new BuildUnitDeclaration("extra", "boot"));
            var roots = Roots();
            roots.Add(new BuildUnitRootInput("Loose", "Object", "Full", "gloose", new[] { new BuildUnitClosureEntry("gloose", "Assets/F/gloose.asset") }));
            roots.Add(new BuildUnitRootInput("TexU1Alias", "Object", "Full", "gt1", new[] { new BuildUnitClosureEntry("gt1", "Assets/F/gt1.asset") }));
            var assignments = Assignments().Append(new BuildUnitRootAssignment("TexU1Alias", "Full", "u2"));

            var codes = BuildUnitPlanner.Plan(roots, Layout(assignments, units: units)).Issues.Select(x => x.Code + ":" + x.Unit).ToArray();

            Assert.That(codes, Does.Contain("EmptyUnit:extra"));
            Assert.That(codes, Does.Contain("UnassignedRoot:common"));
            Assert.That(codes, Does.Contain("DuplicateRootGuid:u1"));
        }

        [TestCase("Cycle")]
        [TestCase("TopNotCommon")]
        [TestCase("UnknownParent")]
        [TestCase("CaseOnly")]
        [TestCase("Dot")]
        [TestCase("UnknownBootstrap")]
        [TestCase("UnknownRootUnit")]
        [TestCase("UnknownOwner")]
        public void MalformedDeclarations_AreIssuesBeforePlanning(string variant)
        {
            var units = Tree().ToList();
            var roots = Assignments().ToList();
            var owners = Owners();
            var bootstrap = "boot";
            var expected = BuildUnitIssueCode.InvalidTreeTop;
            switch (variant)
            {
                case "Cycle":
                    units.Add(new BuildUnitDeclaration("a", "b")); units.Add(new BuildUnitDeclaration("b", "a"));
                    expected = BuildUnitIssueCode.TreeCycle; break;
                case "TopNotCommon":
                    units[0] = new BuildUnitDeclaration("common", "boot"); expected = BuildUnitIssueCode.InvalidTreeTop; break;
                case "UnknownParent":
                    units.Add(new BuildUnitDeclaration("x", "nowhere")); expected = BuildUnitIssueCode.UnknownParent; break;
                case "CaseOnly":
                    units.Add(new BuildUnitDeclaration("U1", "boot")); expected = BuildUnitIssueCode.DuplicateUnitName; break;
                case "Dot":
                    units.Add(new BuildUnitDeclaration("u.3", "boot")); expected = BuildUnitIssueCode.InvalidUnitName; break;
                case "UnknownBootstrap":
                    bootstrap = "nowhere"; expected = BuildUnitIssueCode.UnknownBootstrapUnit; break;
                case "UnknownRootUnit":
                    roots.Add(new BuildUnitRootAssignment("Other", "Full", "nowhere")); expected = BuildUnitIssueCode.UnknownRootUnit; break;
                case "UnknownOwner":
                    owners["gx"] = "nowhere"; expected = BuildUnitIssueCode.UnknownOwnerUnit; break;
            }

            var plan = BuildUnitPlanner.Plan(Roots(), new BuildUnitLayout(units, bootstrap, roots, owners));

            Assert.That(plan.IsValid, Is.False);
            Assert.That(plan.Issues.Select(x => x.Code), Does.Contain(expected), string.Join("\n", plan.Issues));
        }

        [Test]
        public void UnitNames_FollowTheSegmentRuleWithoutDots()
        {
            Assert.That(BuildUnitLayout.IsValidUnitName("u_1-A"), Is.True);
            Assert.That(BuildUnitLayout.IsValidUnitName(new string('a', 48)), Is.True);
            Assert.That(BuildUnitLayout.IsValidUnitName(new string('a', 49)), Is.False);
            Assert.That(BuildUnitLayout.IsValidUnitName("a.b"), Is.False);
            Assert.That(BuildUnitLayout.IsValidUnitName("con"), Is.False);
            Assert.That(BuildUnitLayout.IsValidUnitName(""), Is.False);
        }
    }
}
