#nullable enable

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>共有版と手元の違いを認めて続ける検査つきの計画: 認めの照合、消えた asset の分類、鍵、記録。</summary>
    public sealed class ContentOverlayAcceptedDifferenceTests
    {
        private CheckedPlanScenario _s = null!;

        [SetUp]
        public void SetUp() => _s = new CheckedPlanScenario();

        [TearDown]
        public void TearDown() => _s.Dispose();

        // 共有版にだけ在り、手元では選ばない root。
        private OverlayPlanWorld.RootDef AddBaseOnlyRoot(string dependency)
        {
            _s.World.Put(_s.P("D.prefab"));
            var d = _s.World.Root("D", "Full", _s.P("D.prefab"), dependency);
            _s.Base = _s.Publish(_s.A, _s.B, _s.C, d);
            return d;
        }

        [Test]
        public void AcceptedDeletion_RebuildsOnlyRootsThatUsedIt()
        {
            _s.World.Remove(_s.T);
            var plan = _s.Accepted();
            Assert.That(CheckedPlanScenario.Keys(plan), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(plan.Unbuildable, Is.Empty);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
            Assert.That(plan.Edits.Select(x => x.Kind + " " + x.Path), Is.EqualTo(new[] { "Removed " + _s.T }));
            Assert.That(plan.UnmatchedEdits, Is.Empty);
            Assert.That(plan.OverlayRoots.All(x => x.Edits.SequenceEqual(new[] { _s.T })), Is.True);
            var result = _s.Build(plan);
            Assert.That(result.IsSuccess, Is.True, result.Summary);
        }

        [Test]
        public void AcceptedDeletionSharedWithBaseOnlyRoot_NeedsNoAcknowledge()
        {
            var d = AddBaseOnlyRoot(_s.T);
            // 同じ配置で T を編集しただけなら、D は作り直せない root になる（今までどおり）。
            _s.World.Edit(_s.T, "v2");
            Assert.That(_s.Check().Plan!.Unbuildable.Select(x => (x.Root.RootGuid, x.Reason)),
                Is.EqualTo(new[] { (d.RootGuid, ContentOverlayUnbuildableReason.NotInLocalSelection) }));

            _s.World.Remove(_s.T);
            var plan = _s.Accepted();
            Assert.That(CheckedPlanScenario.Keys(plan), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(plan.Unbuildable, Is.Empty);
            Assert.DoesNotThrow(() => _ = new BuildContentRequest(plan));
        }

        [Test]
        public void AcceptedReplacement_AttributesRemovalByGuid()
        {
            var t = OverlayPlanWorld.Guid("T.png");
            var u = _s.World.Replace(_s.T, "U.png", "other image");
            // 手元の C は、T と同じ path に置いた U を使う。
            var c = new OverlayPlanWorld.RootDef(_s.C.StableKey, "C", "Full", _s.C.RootGuid, _s.C.Deps.Concat(new[] { u }).ToArray());
            var selected = new[] { _s.A, _s.B, c };
            Assert.That(CheckedPlanScenario.Keys(_s.Accepted(selected)), Is.EqualTo(new[] { "A", "B", "C" }));

            // 公開の Edits は path だけを持ち、T と U は同じ path なので、どちらの編集が当たったかは種類と GUID で見る。
            var record = ContentSourceClosureRecord.Read(_s.Base.Manifest);
            var roots = ContentOverlayPlanner.LocalRoots(_s.Input(selected), record);
            var environment = _s.Tree.Value();
            var check = ContentOverlayCheck.Collect(_s.Base.Manifest, environment, environment, roots, _s.World.Local);
            var detection = ContentOverlayEditDetection.Detect(_s.Base.Manifest, record, roots, _s.World.Local, check.MissingGuids);
            string[] EditsOf(string key) => ContentOverlayPlanner.EditsOf(detection, roots.Single(x => x.Identity.LogicalKey == key))
                .Select(x => x.Kind + " " + x.Guid).ToArray();
            Assert.That(EditsOf("A"), Is.EqualTo(new[] { "Removed " + t }));
            Assert.That(EditsOf("B"), Is.EqualTo(new[] { "Removed " + t }));
            Assert.That(EditsOf("C"), Is.EqualTo(new[] { "Added " + u }));
        }

        [Test]
        public void Accept_RequiresExactSet()
        {
            _s.ChangeScript();
            _s.Tree.WriteLock(BuildEnvironmentTree.Registry("1.0.1"));
            _s.World.Remove(_s.T);
            var all = _s.Check().Differences.ToArray();
            Assert.That(CheckedPlanScenario.Text(all), Is.EquivalentTo(new[] { "Script Assets/Game", "Package com.x.registry", "MissingAsset " + _s.T }));

            void AssertRejected(params ContentOverlayDifference[] accepted)
            {
                var result = _s.Check(accepted);
                Assert.That(result.Plan, Is.Null);
                Assert.That(result.Differences, Is.EqualTo(all), "今回の違いの全てを挙げる");
            }
            AssertRejected();
            foreach (var left in all)
            {
                AssertRejected(all.Where(x => x != left).ToArray());
                // 種類と対象が同じで、片側の値だけが違う（前に認めた時の値）。
                AssertRejected(all.Where(x => x != left).Append(new ContentOverlayDifference(left.Kind, left.Target, left.SharedValue, "stale")).ToArray());
                AssertRejected(all.Where(x => x != left).Append(new ContentOverlayDifference(left.Kind, left.Target, "stale", left.LocalValue)).ToArray());
            }
            AssertRejected(all.Append(new ContentOverlayDifference(ContentOverlayDifferenceKind.Script, "Assets/Other", "a", "b")).ToArray());

            // host が保存した集合（同じ値の別の object、別の順）で認められる。
            var saved = all.Reverse().Select(x => new ContentOverlayDifference(x.Kind, x.Target, x.SharedValue, x.LocalValue)).ToArray();
            var accepted = _s.Check(saved);
            Assert.That(accepted.Plan!.AcceptedDifferences, Is.EqualTo(all));

            _s.ChangeScript("again");
            Assert.That(_s.Check(saved).Plan, Is.Null, "認めた後に同じ script をもう一度変えると、また止まる");
        }

        [Test]
        public void AcceptedSetWithNoDifference_ReturnsPlan()
        {
            var original = File.ReadAllText(_s.Tree.Full("Assets/Game/Code.cs"));
            _s.ChangeScript();
            var accepted = _s.Check().Differences;
            Assert.That(accepted, Is.Not.Empty);
            _s.Tree.Write("Assets/Game/Code.cs", original);
            var result = _s.Check(accepted);
            Assert.That(result.Differences, Is.Empty);
            Assert.That(result.Plan, Is.Not.Null);
            Assert.That(result.Plan!.AcceptedDifferences, Is.Empty);
        }

        [Test]
        public void Acknowledge_KeepsAcceptedDifferencesAndEnvironment()
        {
            AddBaseOnlyRoot(_s.P("M.mat"));
            _s.World.Edit(_s.P("M.mat"), "v2");
            _s.ChangeScript();
            var plan = _s.Accepted();
            Assert.That(plan.Unbuildable.Count, Is.EqualTo(1));
            var acknowledged = plan.Acknowledge(plan.Unbuildable.Select(x => x.Root));
            Assert.That(CheckedPlanScenario.Text(acknowledged.AcceptedDifferences), Is.EqualTo(new[] { "Script Assets/Game" }));

            var ok = _s.Build(acknowledged);
            Assert.That(ok.IsSuccess, Is.True, ok.Summary);
            _s.ChangeScript("after the plan");
            var failed = _s.Build(acknowledged);
            Assert.That(failed.IsSuccess, Is.False);
            Assert.That(failed.Issues.Single().Code, Is.EqualTo(BuildContentIssueCode.EnvironmentChangedDuringBuild));
        }

        [Test]
        public void AcceptedScriptAlone_NeedsNoOverlayButKeepsDifference()
        {
            _s.ChangeScript();
            Assert.That(_s.Check().Plan, Is.Null, "認める前は止まる");
            var plan = _s.Accepted();
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
            Assert.That(plan.OverlayRoots, Is.Empty);
            Assert.That(CheckedPlanScenario.Text(plan.AcceptedDifferences), Is.EqualTo(new[] { "Script Assets/Game" }));
        }

        [Test]
        public void AcceptedScriptWithAssetEdit_PlansAsIfEqualAndIsRecorded()
        {
            _s.World.Edit(_s.T, "v2");
            // 手元で足した root は、asset の編集が無くても今までどおり上書きに入る。
            _s.World.Put(_s.P("E.prefab"));
            var selected = new[] { _s.A, _s.B, _s.C, _s.World.Root("E", "Full", _s.P("E.prefab")) };
            var equal = _s.Check(null, selected).Plan!;
            _s.ChangeScript();
            var plan = _s.Accepted(selected);
            Assert.That(CheckedPlanScenario.Keys(plan), Is.EqualTo(new[] { "A", "B", "E" }));
            Assert.That(CheckedPlanScenario.Keys(plan), Is.EqualTo(CheckedPlanScenario.Keys(equal)));
            Assert.That(plan.Edits.Select(x => x.Kind + " " + x.Path), Is.EqualTo(equal.Edits.Select(x => x.Kind + " " + x.Path)));

            var result = _s.Build(plan);
            Assert.That(result.IsSuccess, Is.True, result.Summary);
            var accepted = plan.AcceptedDifferences.Single();
            var recorded = JsonUtility.FromJson<ContentReportFile>(File.ReadAllText(result.PreflightPath)).overlayAcceptedDifferences.Single();
            Assert.That((recorded.kind, recorded.target, recorded.sharedValue, recorded.localValue),
                Is.EqualTo(("Script", "Assets/Game", accepted.SharedValue, accepted.LocalValue)));
        }

        [Test]
        public void AcceptedThenChangedAgain_DoesNotReusePrevious()
        {
            _s.World.Edit(_s.T, "v2");
            _s.ChangeScript();
            Assert.That(_s.Build(_s.Accepted()).IsSuccess, Is.True);
            Assert.That(_s.Accepted().GetReusableResult(), Is.Not.Null, "同じ認めの計画は、前回の上書きを受け取る");
            _s.ChangeScript("again");
            Assert.That(_s.Accepted().GetReusableResult(), Is.Null);
        }
    }
}
