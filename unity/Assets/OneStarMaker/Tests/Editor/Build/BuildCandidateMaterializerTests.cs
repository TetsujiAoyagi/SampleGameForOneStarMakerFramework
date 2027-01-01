#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;

namespace OneStarMaker.Tests.Editor.Build
{
    public sealed class BuildCandidateMaterializerTests
    {
        private const string GuidA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string GuidB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string GuidC = "cccccccccccccccccccccccccccccccc";
        private const string GuidT = "dddddddddddddddddddddddddddddddd";
        private const string PathA = "Assets/A.prefab";
        private const string PathB = "Assets/B.prefab";
        private const string PathC = "Assets/C.prefab";
        private const string PathT = "Assets/T.png";

        [Test]
        public void LegacySnapshot_AllThreeConstructors_KeepProviderKeyTagsOrderAndAbsences()
        {
            var candidates = new[] { Root("b", GuidB), Root("a", GuidA) };
            var tags = new Dictionary<string, IReadOnlyList<BuildTag>> { ["a"] = new[] { new BuildTag("Representation", "Full") } };
            var requirements = new[] { new BuildContentRequirement("b", BuildContentCardinality.ExactlyOne), new BuildContentRequirement("a", BuildContentCardinality.ExactlyOne) };
            var dependencies = new[] { Closure(GuidB, PathB), Closure(GuidA, PathA) };
            var absences = new[] { Absence("b"), Absence("a") };
            var graph = Array.Empty<BuildGraphNode>();
            var snapshots = new[]
            {
                new BuildMaterializationSnapshot(candidates, tags, requirements, dependencies),
                new BuildMaterializationSnapshot(candidates, tags, requirements, dependencies, graph),
                new BuildMaterializationSnapshot(candidates, tags, requirements, dependencies, graph, absences),
            };

            foreach (var snapshot in snapshots)
            {
                var provider = snapshot.TagProviders.Single();
                Assert.That(provider.StableProviderKey, Is.EqualTo("osm.scene-resource-map.representation.v1"));
                Assert.That(provider.GetTags(candidates[1]).Select(x => x.Dimension + "=" + x.Value), Is.EqualTo(new[] { "Representation=Full" }));
                Assert.That(provider.GetTags(candidates[0]), Is.Empty);
                Assert.That(snapshot.Candidates.Select(x => x.StableKey), Is.EqualTo(new[] { "a", "b" }));
                Assert.That(snapshot.Requirements.Select(x => x.LogicalKey), Is.EqualTo(new[] { "a", "b" }));
                Assert.That(snapshot.Dependencies.Select(x => x.RootGuid), Is.EqualTo(new[] { GuidA, GuidB }));
            }
            Assert.That(snapshots[0].Absences, Is.Empty);
            Assert.That(snapshots[1].Absences, Is.Empty);
            Assert.That(snapshots[2].Absences.Select(x => x.StableKey), Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void Materialize_UsesItsOwnProviderKey_AndLeavesSceneInputsEmpty()
        {
            var snapshot = Success(new FakeGateway().Asset(GuidA, PathA), Root("a", GuidA));

            Assert.That(snapshot.TagProviders.Single().StableProviderKey, Is.EqualTo("buildsystem.candidate-tags.v1"));
            Assert.That(snapshot.TagProviders.Single().GetTags(snapshot.Candidates.Single()), Is.Empty);
            Assert.That(snapshot.Requirements, Is.Empty);
            Assert.That(snapshot.Graph, Is.Empty);
            Assert.That(snapshot.Absences, Is.Empty);
        }

        [Test]
        public void RejectInvalid_Arguments_ThrowWithoutTouchingTheGateway()
        {
            // gateway が投げる状態にしておき、入力の誤りが GatewayFailure に化けないことも同時に見る。
            var gateway = new FakeGateway { Throw = true };
            var target = new BuildCandidateMaterializer(gateway);

            Assert.Throws<ArgumentNullException>(() => target.Materialize(null!));
            AssertRejected(target);
            AssertRejected(target, Root("a", GuidA), null!);
            AssertRejected(target, Root("a", GuidA.ToUpperInvariant()));
            AssertRejected(target, Root("a", GuidA.Substring(1)));
            AssertRejected(target, Root("a", "g" + GuidA.Substring(1)));
            AssertRejected(target, new BuildContentCandidate("a", "a", GuidA, Origin(), "owner"));
            AssertRejected(target, new BuildContentCandidate("s1", "same", GuidA, Origin()), new BuildContentCandidate("s2", "same", GuidB, Origin()));
            AssertRejected(target, new BuildContentCandidate("same", "l1", GuidA, Origin()), new BuildContentCandidate("same", "l2", GuidB, Origin()));
            Assert.That(gateway.Calls, Is.Zero);
        }

        [Test]
        public void KeysThatDifferOnlyInCase_AreDistinct()
        {
            var gateway = new FakeGateway().Asset(GuidA, PathA).Asset(GuidB, PathB);
            Assert.That(Success(gateway, Root("a", GuidA), Root("A", GuidB)).Candidates.Select(x => x.StableKey), Is.EqualTo(new[] { "A", "a" }));
        }

        [TestCase("RootUnresolved", BuildMaterializationIssueCode.UnresolvedRootGuid)]
        [TestCase("RootRoundTrip", BuildMaterializationIssueCode.RootGuidRoundTripMismatch)]
        [TestCase("RootFolder", BuildMaterializationIssueCode.InvalidDependencyPath)]
        [TestCase("RootFileMissing", BuildMaterializationIssueCode.MissingRootAsset)]
        [TestCase("DependencyFileMissing", BuildMaterializationIssueCode.MissingDependencyAsset)]
        [TestCase("DependencyGuidUnresolved", BuildMaterializationIssueCode.UnresolvedDependencyGuid)]
        public void NoPartialSnapshot_WhenOneRootFails(string failure, BuildMaterializationIssueCode expected)
        {
            // B は正常。A の 1 件だけを壊しても、B だけの snapshot を返さない。
            var gateway = new FakeGateway().Asset(GuidA, PathA, PathT).Asset(GuidB, PathB).Asset(GuidT, PathT);
            switch (failure)
            {
                case "RootUnresolved": gateway.GuidToPaths.Remove(GuidA); break;
                case "RootRoundTrip": gateway.PathToGuids[PathA] = GuidC; break;
                case "RootFolder": gateway.Folders.Add(PathA); break;
                case "RootFileMissing": gateway.Missing.Add(PathA); break;
                case "DependencyFileMissing": gateway.Missing.Add(PathT); break;
                case "DependencyGuidUnresolved": gateway.PathToGuids.Remove(PathT); break;
                default: throw new ArgumentOutOfRangeException(nameof(failure));
            }

            var result = new BuildCandidateMaterializer(gateway).Materialize(new[] { Root("b", GuidB), Root("a", GuidA) });

            Assert.That(result.Snapshot, Is.Null);
            var issue = result.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(expected));
            Assert.That(issue.Subject, Is.EqualTo(BuildMaterializationSubject.Dependency));
            Assert.That(issue.SubjectKey, Is.EqualTo("a"));
            Assert.That(issue.RootGuid, Is.EqualTo(GuidA));
        }

        [Test]
        public void DependencyFolder_IsLeftOutOfTheClosure()
        {
            var gateway = new FakeGateway().Asset(GuidA, PathA, "Assets/Folder", PathT).Asset(GuidT, PathT);
            gateway.Folders.Add("Assets/Folder");
            Assert.That(Success(gateway, Root("a", GuidA)).Dependencies.Single().Entries.Select(x => x.Path), Is.EqualTo(new[] { PathA, PathT }));
        }

        [Test]
        public void GatewayException_BecomesOneIssueWithoutSnapshot()
        {
            var result = new BuildCandidateMaterializer(new FakeGateway { Throw = true }).Materialize(new[] { Root("a", GuidA) });

            Assert.That(result.Snapshot, Is.Null);
            var issue = result.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildMaterializationIssueCode.GatewayFailure));
            Assert.That(issue.Subject, Is.EqualTo(BuildMaterializationSubject.Gateway));
            Assert.That(issue.DetailKey, Is.EqualTo(typeof(InvalidOperationException).FullName));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SharedDependencyWithOneGuidAndTwoPaths_IsACollision(bool reverse)
        {
            const string first = "Assets/One/T.png", second = "Assets/Two/T.png";
            var gateway = new FakeGateway().Asset(GuidA, PathA, second).Asset(GuidB, PathB, first);
            gateway.PathToGuids[first] = GuidT;
            gateway.PathToGuids[second] = GuidT;

            var result = new BuildCandidateMaterializer(gateway).Materialize(Ordered(reverse, Root("a", GuidA), Root("b", GuidB)));

            Assert.That(result.Snapshot, Is.Null);
            var issue = result.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildMaterializationIssueCode.DependencyIdentityCollision));
            Assert.That(issue.Subject, Is.EqualTo(BuildMaterializationSubject.Dependency));
            Assert.That(issue.SubjectKey, Is.EqualTo(GuidT));
            Assert.That(issue.RootGuid, Is.Null);
            Assert.That(issue.Path, Is.EqualTo(first));
            Assert.That(issue.DetailKey, Is.EqualTo(second));
        }

        [Test]
        public void StableSelection_IgnoresInputOrder_AndLaterChangesToTheInput()
        {
            var gateway = SharedTextureGateway();
            var input = new List<BuildContentCandidate> { Root("c", GuidC), Root("a", GuidA), Root("b", GuidB) };
            var forward = Success(gateway, input.ToArray());
            var target = new BuildCandidateMaterializer(gateway).Materialize(input).Snapshot!;
            input.Clear();
            var backward = Success(gateway, Root("b", GuidB), Root("a", GuidA), Root("c", GuidC));

            var expected = new[] { "C|a", "C|b", "C|c", "D|" + GuidA + "|" + PathA + "," + PathT, "D|" + GuidB + "|" + PathB + "," + PathT, "D|" + GuidC + "|" + PathC };
            Assert.That(Describe(forward), Is.EqualTo(expected));
            Assert.That(Describe(target), Is.EqualTo(expected));
            Assert.That(Describe(backward), Is.EqualTo(expected));
            foreach (var snapshot in new[] { forward, target, backward })
            {
                var selection = Select(snapshot);
                Assert.That(selection.Issues, Is.Empty);
                Assert.That(selection.Plan!.SelectedContent.Select(x => x.StableKey), Is.EqualTo(new[] { "a", "b", "c" }));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StableSelection_SameGuidUnderTwoNames_IsRejectedBySelector(bool reverse)
        {
            var gateway = SharedTextureGateway();
            var snapshot = Success(gateway, Ordered(reverse, Root("a", GuidA), Root("b", GuidA), Root("c", GuidC)));

            Assert.That(gateway.DependencyCalls, Is.EqualTo(2), "同じ GUID の閉包は 1 度だけ作る");
            Assert.That(snapshot.Dependencies.Select(x => x.RootGuid), Is.EqualTo(new[] { GuidA, GuidC }));
            var selection = Select(snapshot);
            Assert.That(selection.Plan, Is.Null);
            var issue = selection.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildValidationCode.PhysicalKeyCollision));
            Assert.That(issue.Severity, Is.EqualTo(BuildValidationSeverity.Error));
            Assert.That(issue.SubjectKey, Is.EqualTo(GuidA));
        }

        [Test]
        public void SameGuidUnderTwoNames_ReportsTheSmallestStableKeyOnce()
        {
            var result = new BuildCandidateMaterializer(new FakeGateway()).Materialize(new[] { Root("b", GuidA), Root("a", GuidA) });
            Assert.That(result.Issues.Single().SubjectKey, Is.EqualTo("a"));
        }

        [Test]
        public void Candidates_AreEnumeratedOnce()
        {
            var count = 0;
            IEnumerable<BuildContentCandidate> Source() { count++; yield return Root("a", GuidA); }
            Assert.That(new BuildCandidateMaterializer(new FakeGateway().Asset(GuidA, PathA)).Materialize(Source()).HasErrors, Is.False);
            Assert.That(count, Is.EqualTo(1));
        }

        private static FakeGateway SharedTextureGateway() => new FakeGateway()
            .Asset(GuidA, PathA, PathT).Asset(GuidB, PathB, PathT).Asset(GuidC, PathC).Asset(GuidT, PathT);

        private static BuildProvenance Origin() => new("test", "fixture");
        private static BuildContentCandidate Root(string name, string guid) => new(name, name, guid, Origin());
        private static BuildDependencySnapshot Closure(string guid, string path) => new(guid, path, new[] { new BuildDependencyEntry(guid, path) });
        private static BuildMaterializationAbsence Absence(string key) =>
            new(key, key, GuidC, null, BuildMaterializationAbsenceReason.RootUnresolved, Array.Empty<string>());

        private static BuildContentCandidate[] Ordered(bool reverse, params BuildContentCandidate[] roots) => reverse ? roots.Reverse().ToArray() : roots;

        private static void AssertRejected(BuildCandidateMaterializer target, params BuildContentCandidate[] roots) =>
            Assert.That(() => target.Materialize(roots), Throws.TypeOf<ArgumentException>());

        private static BuildMaterializationSnapshot Success(FakeGateway gateway, params BuildContentCandidate[] roots)
        {
            var result = new BuildCandidateMaterializer(gateway).Materialize(roots);
            Assert.That(result.Issues.Select(x => x.Code + " " + x.SubjectKey + " " + x.Message), Is.Empty);
            return result.Snapshot!;
        }

        private static BuildPlanResult Select(BuildMaterializationSnapshot snapshot) => new BuildTagSelector().Select(
            new BuildRequest(new[] { new BuildTag("Scope", "All") }), snapshot.Candidates, snapshot.TagProviders,
            new BuildSelectionPolicy(new BuildTagSchema(new[] { new KeyValuePair<string, IEnumerable<string>>("Scope", new[] { "All" }) })));

        private static IEnumerable<string> Describe(BuildMaterializationSnapshot snapshot) => snapshot.Candidates.Select(x => "C|" + x.StableKey)
            .Concat(snapshot.Dependencies.Select(x => "D|" + x.RootGuid + "|" + string.Join(",", x.Entries.Select(e => e.Path))));

        // GUID → path、path → GUID、欠け、folder を別々に壊せる偽の AssetDatabase。
        private sealed class FakeGateway : IAssetDatabaseGateway
        {
            private readonly Dictionary<string, string[]> _dependencies = new(StringComparer.Ordinal);
            public Dictionary<string, string> GuidToPaths { get; } = new(StringComparer.Ordinal);
            public Dictionary<string, string> PathToGuids { get; } = new(StringComparer.Ordinal);
            public HashSet<string> Missing { get; } = new(StringComparer.Ordinal);
            public HashSet<string> Folders { get; } = new(StringComparer.Ordinal);
            public bool Throw { get; set; }
            public int Calls { get; private set; }
            public int DependencyCalls { get; private set; }

            public FakeGateway Asset(string guid, string path, params string[] dependencies)
            {
                GuidToPaths[guid] = path;
                PathToGuids[path] = guid;
                _dependencies[path] = dependencies;
                return this;
            }

            public string GuidToPath(string guid)
            {
                Calls++;
                if (Throw) throw new InvalidOperationException("gateway fixture");
                return GuidToPaths.TryGetValue(guid, out var path) ? path : string.Empty;
            }
            public string PathToGuid(string path) => PathToGuids.TryGetValue(path, out var guid) ? guid : string.Empty;
            public string[] GetDependencies(string path)
            {
                DependencyCalls++;
                return _dependencies.TryGetValue(path, out var paths) ? paths : Array.Empty<string>();
            }
            public bool FileExists(string path) => !Missing.Contains(path);
            public bool IsFolder(string path) => Folders.Contains(path);
            public string AssetPathOf(UnityEngine.Object asset) => string.Empty;
            public bool IsMainAsset(UnityEngine.Object asset) => false;
        }
    }
}
