#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// 検査つきの計画が止まる所: 比べられない共有版と手元、共有版と手元の違い、手元の選択を隠す共有版。違いを認めて続ける所は
    /// <see cref="ContentOverlayAcceptedDifferenceTests"/>。
    /// </summary>
    public sealed class ContentOverlayCheckedPlanTests
    {
        private CheckedPlanScenario _s = null!;

        [SetUp]
        public void SetUp() => _s = new CheckedPlanScenario();

        [TearDown]
        public void TearDown() => _s.Dispose();

        private void AssertStopsWith(params string[] differences)
        {
            var result = _s.Check();
            Assert.That(CheckedPlanScenario.Text(result.Differences), Is.EqualTo(differences));
            Assert.That(result.Plan, Is.Null);
            Assert.That(result.Blockers, Is.Empty);
        }

        private void AssertBlockedOnce(string reason)
        {
            // 編集が在っても、比べられない共有版では計画を渡さない（理由は 1 件だけ）。
            _s.World.Edit(_s.T, "v2");
            var result = _s.Check();
            Assert.That(result.Blockers.Count, Is.EqualTo(1), string.Join("\n", result.Blockers));
            Assert.That(result.Blockers[0], Does.Contain(reason));
            Assert.That(result.Differences, Is.Empty);
            Assert.That(result.Plan, Is.Null);
        }

        [Test]
        public void NothingChanged_NeedsNoOverlay()
        {
            var result = _s.Check();
            Assert.That(result.Blockers, Is.Empty);
            Assert.That(result.Differences, Is.Empty);
            Assert.That(result.Plan!.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
        }

        [TestCase(0, "Missing")]
        [TestCase(2, "Unsupported")]
        [TestCase(1, "Invalid")]
        public void NoClosureRecord_Blocks(int version, string state)
        {
            if (version == 1) _s.Base.Manifest.sourceClosure.assets[0].guid = "broken";
            else _s.Base.Manifest.sourceClosure = new ContentSourceClosure { version = version };
            _s.Base.Refresh();
            AssertBlockedOnce(state);
        }

        [TestCase(0, "no build environment record")]
        [TestCase(2, "not supported")]
        [TestCase(1, "invalid")]
        public void NoEnvironmentRecord_Blocks(int version, string reason)
        {
            if (version == 1) _s.Base.Manifest.environment.groups[0].sha256 = "broken";
            else _s.Base.Manifest.environment = new ContentBuildEnvironment { version = version };
            _s.Base.Refresh();
            AssertBlockedOnce(reason);
        }

        [Test]
        public void LocalEnvironmentUnavailable_Blocks()
        {
            _s.Tree.IsCompiling = true;
            AssertBlockedOnce("compiling");
            _s.Tree.IsCompiling = false;
            using (new FileStream(_s.Tree.Full("Assets/Game/Code.cs"), FileMode.Open, FileAccess.Read, FileShare.None))
                AssertBlockedOnce("Assets/Game/Code.cs");
        }

        [Test]
        public void ScriptChanged_IsListedAndStops()
        {
            _s.ChangeScript();
            AssertStopsWith("Script Assets/Game");
        }

        [Test]
        public void PackageVersionChanged_IsListedAndStops()
        {
            _s.Tree.WriteLock(BuildEnvironmentTree.Registry("1.0.1"));
            AssertStopsWith("Package com.x.registry");
        }

        [Test]
        public void SettingChanged_IsListedAndStops()
        {
            _s.Tree.Write("ProjectSettings/TagManager.asset", "%YAML 1.1\ntags: [x]\n");
            AssertStopsWith("Setting ProjectSettings/TagManager.asset");
        }

        [Test]
        public void UnityVersionChanged_IsListedAndStops()
        {
            _s.Tree.UnityVersion = "9999.0.0f1";
            AssertStopsWith("UnityVersion Unity");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeletedDependency_IsListedAndStops(bool alsoEdited)
        {
            _s.World.Remove(_s.T);
            if (alsoEdited) _s.World.Edit(_s.P("A.prefab"), "v2");
            AssertStopsWith("MissingAsset " + _s.T);
            Assert.That(_s.Check().Differences.Single().ToString(), Does.Contain("fetch it instead of accepting"));
        }

        [TestCase("A2", "Full")]
        [TestCase("A", "Whitebox")]
        public void RenamedRootWithMissingDependency_IsListedAndStops(string logicalKey, string representation)
        {
            // T を使う手元の root は、key か表現を変えた A だけにする（B を通して挙がらないように）。
            var renamed = _s.World.Root(logicalKey, representation, _s.P("A.prefab"), _s.T);
            _s.World.Remove(_s.T);
            var result = _s.Check(null, new[] { renamed, _s.C });
            Assert.That(CheckedPlanScenario.Text(result.Differences), Is.EqualTo(new[] { "MissingAsset " + _s.T }));
            Assert.That(result.Plan, Is.Null);
        }

        // 実 AssetDatabase。消えた asset の path に別の asset が在っても、消えた asset を「手元に在る」と読まない。
        [Test]
        public void ReplacedAsset_IsNotResolved()
        {
            var folder = "Assets/OsmReplaced-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
            try
            {
                var path = folder + "/T.asset";
                AssetDatabase.CreateAsset(new AnimationClip { name = "first" }, path);
                var first = AssetDatabase.AssetPathToGUID(path);
                var source = new UnityContentOverlayLocalSource(requireSameGuid: true);
                Assert.That(source.ResolveGuid(first), Is.EqualTo(path));

                // 別の GUID の `.meta` と一緒に置く（`.meta` を置かずに同じ path へ作ると、Unity は元の GUID を使い続ける。6000.6.9f1 で観測）。
                var full = Path.Combine(OverlayPlanWorld.ProjectRoot, path);
                var (content, meta) = (File.ReadAllText(full), File.ReadAllText(full + ".meta"));
                var second = Guid.NewGuid().ToString("N");
                File.Delete(full);
                File.Delete(full + ".meta");
                AssetDatabase.Refresh();
                Assert.That(source.ResolveGuid(first), Is.Null, "消えただけ");
                File.WriteAllText(full, content);
                File.WriteAllText(full + ".meta", meta.Replace(first, second));
                AssetDatabase.Refresh();
                Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(second));
                Assert.That(source.ResolveGuid(first), Is.Null);
                Assert.That(source.ResolveGuid(second), Is.EqualTo(path));
            }
            finally { AssetDatabase.DeleteAsset(folder); }
        }

        [Test]
        public void ReplacedAssetAtTheSamePath_IsListedAndStops()
        {
            _s.World.Replace(_s.T, "U.png", "other image");
            AssertStopsWith("MissingAsset " + _s.T);
        }

        [Test]
        public void RootOnlyInBaseWithMissingAssets_IsNotReported()
        {
            _s.World.Put(_s.P("N.mat"));
            _s.World.Put(_s.P("D.prefab"));
            var d = _s.World.Root("D", "Full", _s.P("D.prefab"), _s.P("N.mat"));
            _s.Base = _s.Publish(_s.A, _s.B, _s.C, d);
            _s.World.Remove(_s.P("N.mat"));
            _s.World.Remove(_s.P("D.prefab"));
            var result = _s.Check();
            Assert.That(result.Differences, Is.Empty);
            Assert.That(result.Plan!.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
            Assert.That(result.Plan.Unbuildable, Is.Empty);
        }

        [Test]
        public void UncheckedOverlay_IsNotReusedByCheckedPlan()
        {
            _s.World.Edit(_s.T, "v2");
            ContentOverlayPlan Unchecked() => _s.World.Plan(_s.Base, new[] { _s.A, _s.B, _s.C }, artifactsRoot: _s.Artifacts);
            Assert.That(_s.Build(Unchecked()).IsSuccess, Is.True);
            Assert.That(Unchecked().GetReusableResult(), Is.Not.Null, "検査なしの計画には返る");
            var plan = _s.Check().Plan!;
            Assert.That(CheckedPlanScenario.Keys(plan), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(plan.GetReusableResult(), Is.Null);

            Assert.That(_s.Build(plan).IsSuccess, Is.True);
            Assert.That(_s.Check().Plan!.GetReusableResult(), Is.Not.Null, "同じ編集の検査つきの計画は、前回の上書きを受け取る");
        }

        // 期待の値は、検査つきの計画を足す前の鍵の入力の並び（長さを前置した行の SHA-256）から、製品の code を通さずに計算した定数。
        [Test]
        public void UncheckedPlan_KeyIsUnchanged()
        {
            var identity = new ContentOverlayBaseIdentity("base", "rev", "StandaloneWindows64-Player", new string('a', 64), null);
            var candidate = new BuildContentCandidate("sk", "Key", new string('1', 32), new BuildProvenance("fixture", "Key"));
            var hashes = new Dictionary<string, string?> { ["Assets/A.prefab"] = new string('b', 64), ["Assets/A.prefab.meta"] = null };
            string Key(IReadOnlyList<ContentOverlayDifference>? accepted) => ContentOverlayReuse.ComputeKey(identity, "overlay", "StandaloneWindows64-Player",
                "6000.0.0f1", null, new[] { (candidate, "Full", "Assets/A.prefab") }, new[] { new BuildDependencyEntry(new string('1', 32), "Assets/A.prefab") },
                hashes, accepted);
            Assert.That(Key(null), Is.EqualTo("6a2c6d0eb5880bf310af46adda1511e6d27ac6e2a341abd3f501353f1aaa67a1"));
            Assert.That(Key(Array.Empty<ContentOverlayDifference>()), Is.Not.EqualTo(Key(null)), "検査つきの印");
        }

        [Test]
        public void BaseHidingLocalSelection_Blocks()
        {
            _s.World.Put(_s.P("AW.prefab"));
            var whitebox = _s.World.Root("A", "Whitebox", _s.P("AW.prefab"));
            _s.Base = _s.Publish(_s.A, _s.B, _s.C, whitebox);
            var result = _s.Check(null, null, CheckedPlanScenario.Declaration("consumer", "Whitebox"));
            Assert.That(result.Blockers.Single(), Does.Contain("would hide the Full version"));
            Assert.That(result.Plan, Is.Null);
            // 主値が Full の宣言では隠れない。
            Assert.That(_s.Check(null, null, CheckedPlanScenario.Declaration("consumer", "Full")).Plan, Is.Not.Null);
        }

        [Test]
        public void DifferentDeclarationNameAlone_DoesNotStop()
        {
            _s.Base.Manifest.declaration = new ContentManifestDeclaration { name = "provider", representation = "Full" };
            _s.Base.Refresh();
            _s.World.Edit(_s.T, "v2");
            var result = _s.Check(null, null, CheckedPlanScenario.Declaration("consumer", "Full"));
            Assert.That(result.Blockers, Is.Empty);
            Assert.That(result.Differences, Is.Empty);
            var built = _s.Build(result.Plan!, null, "provider");
            Assert.That(built.IsSuccess, Is.True, built.Summary);
        }

        [Test]
        public void SnapshotWithAbsences_Throws()
        {
            _s.World.Remove(_s.P("B.prefab"));
            Assert.Throws<ArgumentException>(() => _s.Check());
        }
    }
}
