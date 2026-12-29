#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.Editor.Build
{
    public sealed class BootstrapPreparationTests
    {
        private static readonly string Source = new('a', 32);
        private static readonly string Ui = new('b', 32);
        private static readonly string Map = new('c', 32);
        private static readonly string Child = new('d', 32);
        private const string SourcePath = "Assets/Fixture/Source.unity";
        private const string UiPath = "Assets/Fixture/Ui.unity";
        private const string MapPath = "Assets/Fixture/Map.asset";

        [Test]
        public void FriendBoundary()
        {
            var tests = new[] { "OneStarMaker.Tests.Editor", "SampleGame.Tests.Editor" };
            string[] Friends(Assembly assembly) => assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
                .Select(x => new AssemblyName(x.AssemblyName).Name!)
                .OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.That(Friends(typeof(BuildPlan).Assembly), Is.EqualTo(tests.Append("OneStarMaker.Build.Materialization")
                .OrderBy(x => x, StringComparer.Ordinal).ToArray()));
            Assert.That(Friends(typeof(SceneResourceBuildPreparation).Assembly), Is.EqualTo(tests));

            var methods = typeof(SceneResourceBuildPreparation).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            Assert.That(methods.Select(x => x.Name), Is.EquivalentTo(new[] { "Prepare", "PrepareAllowingAbsentSources" }));
            var common = new[] { typeof(BuildPurposeDeclaration), typeof(IBuildNodeTagProvider), typeof(BootstrapAssets) };
            foreach (var method in methods)
            {
                Assert.That(method.ReturnType, Is.EqualTo(typeof(PreparedSceneContent)));
                var parameters = method.GetParameters();
                var expected = method.Name == "Prepare" ? common.Append(typeof(BuildProbePrefab)) : common;
                Assert.That(parameters.Select(x => x.ParameterType), Is.EqualTo(expected));
                if (method.Name == "Prepare") Assert.That(parameters.Last().IsOptional, Is.True);
            }
            Assert.That(typeof(BuildPlan).GetConstructors(), Is.Empty);
            Assert.That(typeof(BuildMaterializationSnapshot).GetConstructors(), Is.Empty);
            Assert.That(typeof(PreparedSceneContent).GetConstructors(), Is.Empty);
            Assert.That(typeof(BootstrapComposer).IsPublic, Is.False);
            Assert.That(typeof(AssetDependencySnapshotBuilder).IsPublic, Is.False);
        }

        [Test]
        public void SelectionFailure()
        {
            using var fixture = new SourceFixture();
            var prepared = fixture.Prepare("missing-root");
            Assert.That(prepared.Plan, Is.Null);
            Assert.That(prepared.Snapshot, Is.Null);
            Assert.That(prepared.Resolution.Selection.Issues.Select(x => x.SubjectKey), Does.Contain("missing-root"));
            Assert.That(fixture.LoadedPaths, Is.EqualTo(new[] { MapPath }));
            Assert.That(fixture.Gateway.ClosureReads, Is.EqualTo(new[] { SourcePath }));
            Assert.That(fixture.Gateway.GuidReads, Does.Not.Contain(MapPath).And.Not.Contain(UiPath));
        }

        [TestCase("dependency-issue", "MissingDependencyAsset")]
        [TestCase("guid-round-trip", "RootGuidRoundTripMismatch")]
        [TestCase("different-root-path", "resolves to")]
        public void BadClosure(string fault, string reason)
        {
            using var fixture = new SourceFixture();
            var gateway = fixture.Gateway;
            const string childPath = "Assets/Fixture/Missing.asset";
            if (fault == "dependency-issue")
            {
                gateway.Dependencies[UiPath] = new[] { childPath };
                var issues = new List<BuildMaterializationIssue>();
                Assert.That(new AssetDependencySnapshotBuilder(gateway).Build(Ui, "ui", issues), Is.Not.Null);
                Assert.That(issues.Select(x => x.Code), Is.EqualTo(new[] { BuildMaterializationIssueCode.MissingDependencyAsset }));
            }
            else
            {
                const string redirected = "Assets/Fixture/Other.unity";
                gateway.Paths[Ui] = redirected;
                gateway.Files.Add(redirected);
                gateway.Guids[redirected] = fault == "guid-round-trip" ? Child : Ui;
            }
            var error = Assert.Throws<InvalidOperationException>(() => fixture.Prepare("source"));
            Assert.That(error!.Message, Does.Contain(UiPath).And.Contain(reason));
            Assert.That(gateway.ClosureReads, Does.Not.Contain(MapPath));
        }

        [Test]
        public void StrictAndAbsent()
        {
            using var fixture = new SourceFixture();
            fixture.Gateway.Files.Remove(SourcePath);
            var strict = Assert.Throws<InvalidOperationException>(() => fixture.Prepare("source"));
            Assert.That(strict!.Message, Does.Contain("MissingRootAsset").And.Contain(SourcePath));
            Assert.That(fixture.LoadedPaths, Is.EqualTo(new[] { MapPath }));

            var original = new SceneResourceContentMaterializer(fixture.Gateway).MaterializeAllowingAbsentSources(fixture.MapAsset);
            var allowed = fixture.Prepare("source", allowAbsentSources: true);
            Assert.That(allowed.Plan!.SelectedContent.Select(x => x.PhysicalKey), Is.EquivalentTo(new[] { Source, Ui, Map }));
            var absence = allowed.Snapshot!.Absences.Single();
            var expected = original.Snapshot!.Absences.Single();
            Assert.That((absence.StableKey, absence.LogicalKey, absence.RootGuid, absence.RootPath, absence.Reason),
                Is.EqualTo((expected.StableKey, expected.LogicalKey, expected.RootGuid, expected.RootPath,
                    BuildMaterializationAbsenceReason.RootFileMissing)));
            Assert.That(absence.MissingPaths, Is.EqualTo(new[] { SourcePath }));
            Assert.That(allowed.Snapshot.FindDependency(Source), Is.Null);

            fixture.Gateway.Files.Remove(MapPath);
            var extra = Assert.Throws<InvalidOperationException>(() => fixture.Prepare("source", allowAbsentSources: true));
            Assert.That(extra!.Message, Does.Contain("MissingRootAsset").And.Contain(MapPath));
        }

        [TestCase("stable")]
        [TestCase("logical")]
        [TestCase("physical")]
        [TestCase("requirement")]
        [TestCase("dependency-root")]
        [TestCase("absence")]
        [TestCase("addition-logical")]
        [TestCase("addition-physical")]
        [TestCase("addition-stable")]
        [TestCase("tags")]
        [TestCase("child-guid")]
        [TestCase("child-path")]
        public void CollisionMatrix(string collision)
        {
            var original = new BuildContentCandidate(collision == "stable" ? "ui/Full" : "source/Full",
                collision == "logical" ? "ui" : "source", collision == "physical" ? Ui : Source, new BuildProvenance("test", "source"));
            var plan = new BuildPlan(new BuildRequest(Array.Empty<BuildTag>()), Array.Empty<BuildContentCandidate>(),
                new[] { new BuildContentExclusion(original, BuildExclusionReasonCode.NotInSubset, "Representation", "Full") });
            var tags = new Dictionary<string, IReadOnlyList<BuildTag>>
            {
                [original.StableKey] = collision == "tags"
                    ? new[] { new BuildTag("Representation", "Full"), new BuildTag("Representation", "Other") }
                    : new[] { new BuildTag("Representation", "Full") },
            };
            var requirements = collision == "requirement" ? new[] { new BuildContentRequirement("ui", BuildContentCardinality.ExactlyOne) }
                : Array.Empty<BuildContentRequirement>();
            var dependencies = collision == "dependency-root" ? new[] { Closure(Ui, SourcePath) } : Array.Empty<BuildDependencySnapshot>();
            var absences = collision == "absence" ? new[] { new BuildMaterializationAbsence("absent/Full", "absent", Ui, null,
                BuildMaterializationAbsenceReason.RootUnresolved, Array.Empty<string>()) } : Array.Empty<BuildMaterializationAbsence>();
            var snapshot = new BuildMaterializationSnapshot(new[] { original }, tags, requirements, dependencies, Array.Empty<BuildGraphNode>(), absences);
            var childPath = "Assets/Fixture/Shared.asset";
            var ui = Root(collision == "addition-stable" ? "ui/variant" : "ui", "Full",
                Closure(Ui, UiPath, new BuildDependencyEntry(Child, childPath)));
            var map = Root(collision == "addition-logical" ? "ui" : collision == "addition-stable" ? "ui" : "map",
                collision == "addition-stable" ? "variant/Full" : "Draft",
                Closure(collision == "addition-physical" ? Ui : Map, MapPath, new BuildDependencyEntry(
                    collision == "child-path" ? Source : Child, collision == "child-guid" ? "Assets/Fixture/Different.asset" : childPath)));
            Assert.Throws<InvalidOperationException>(() => BootstrapComposer.Compose(plan, snapshot, new[] { ui, map }), collision);
        }

        [Test]
        public void PreservesInputs()
        {
            var selected = new BuildContentCandidate("x/Full", "x", Source, new BuildProvenance("original", "x",
                new[] { new KeyValuePair<string, string>("rootPath", SourcePath) }), owner: "parent");
            var excluded = new BuildContentCandidate("x/Draft", "x", Child, new BuildProvenance("original", "x"));
            var request = new BuildRequest(new[] { new BuildTag("Representation", "Full") });
            var exclusion = new BuildContentExclusion(excluded, BuildExclusionReasonCode.NotInSubset, "Representation", "Draft");
            var plan = new BuildPlan(request, new[] { selected }, new[] { exclusion });
            var absence = new BuildMaterializationAbsence(excluded.StableKey, excluded.LogicalKey, Child, "Assets/Missing.unity",
                BuildMaterializationAbsenceReason.RootFileMissing, new[] { "Assets/Missing.unity" });
            var original = Snapshot(new[] { selected, excluded }, new[] { Closure(Source, SourcePath,
                new BuildDependencyEntry(new string('e', 32), "Assets/Fixture/Shared.asset")) },
                new[] { Node("x", Source) }, new[] { absence });
            var before = Values(plan, original);
            var ui = Root("ui", "Full", Closure(Ui, UiPath,
                new BuildDependencyEntry(new string('e', 32), "Assets\\Fixture\\Shared.asset")));
            var map = Root("map", "Full", Closure(Map, MapPath));
            var finalCollision = Root("map", "Draft", Closure(new string('f', 32), "Assets/Fixture/Probe.prefab"));
            Assert.Throws<InvalidOperationException>(() => BootstrapComposer.Compose(plan, original, new[] { ui, map }, finalCollision));
            Assert.That(Values(plan, original), Is.EqualTo(before));

            var composed = BootstrapComposer.Compose(plan, original, new[] { ui, map });
            Assert.That(Values(composed.Plan, composed.Snapshot, new[] { "ui", "map" }, new[] { Ui, Map }), Is.EqualTo(before));
            Assert.That(composed.Plan.SelectedContent.Select(x => x.StableKey), Is.EqualTo(new[] { "map/Full", "ui/Full", "x/Full" }));
            Assert.That(composed.Snapshot.Candidates.Select(x => x.StableKey),
                Is.EqualTo(new[] { "map/Full", "ui/Full", "x/Draft", "x/Full" }));
            Assert.That(composed.Snapshot.Graph, Is.EqualTo(original.Graph));
            Assert.That(composed.Snapshot.Absences, Is.EqualTo(original.Absences));
            Assert.That(Values(plan, original), Is.EqualTo(before));
        }

        [Test]
        public void CommonCount()
        {
            var snapshot = Snapshot(Array.Empty<BuildContentCandidate>(), Array.Empty<BuildDependencySnapshot>(),
                new[] { Node("first", Source), Node("duplicate", Source), Node("other", Ui), Node("unowned", Map), Node("no-guid", null) });
            var layout = new BuildUnitLayout(new[] { new BuildUnitDeclaration("common", null), new BuildUnitDeclaration("game", "common") },
                "game", Array.Empty<BuildUnitRootAssignment>(), new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [Source] = "common", [Ui] = "game", [Map.ToUpperInvariant()] = "common", [Child] = "common",
                });
            Assert.That(SceneResourceUnitLayout.CountCommonDefinitionAssets(snapshot, layout), Is.EqualTo(1));
        }

        [TestCase("key")]
        [TestCase("guid")]
        [TestCase("dependency")]
        public void ProbeCollision(string fault)
        {
            var original = Snapshot(Array.Empty<BuildContentCandidate>(), Array.Empty<BuildDependencySnapshot>(), Array.Empty<BuildGraphNode>());
            var plan = new BuildPlan(new BuildRequest(Array.Empty<BuildTag>()), Array.Empty<BuildContentCandidate>(), Array.Empty<BuildContentExclusion>());
            const string path = "Assets/Fixture/Probe.prefab";
            var ui = Root("ui", "Full", Closure(Ui, UiPath));
            var closure = fault == "dependency" ? Closure(Source, path, new BuildDependencyEntry(Child, "Assets/Fixture/Child.asset"))
                : Closure(fault == "guid" ? Ui : Source, path);
            var probe = new BootstrapRoot(fault == "key" ? "ui" : "probe", "Other", "fixture", "token", closure);
            var error = Assert.Throws<InvalidOperationException>(() => BootstrapComposer.Compose(plan, original, new[] { ui }, probe));
            Assert.That(error!.Message, Does.Contain(path));
        }

        private static BuildDependencySnapshot Closure(string guid, string path, params BuildDependencyEntry[] children) =>
            new(guid, path, new[] { new BuildDependencyEntry(guid, path) }.Concat(children));

        private static BootstrapRoot Root(string key, string representation, BuildDependencySnapshot closure) =>
            new(key, representation, "test", key, closure);

        private static BuildGraphNode Node(string name, string? definition) => new(name, null, Array.Empty<string>(),
            BuildGraphLoad.Always, new[] { "Full" }, Array.Empty<BuildGraphAttachedAsset>(), definition);

        private static BuildMaterializationSnapshot Snapshot(BuildContentCandidate[] candidates, BuildDependencySnapshot[] closures,
            BuildGraphNode[] graph, BuildMaterializationAbsence[]? absences = null) =>
            new(candidates, candidates.ToDictionary(x => x.StableKey, x => (IReadOnlyList<BuildTag>)new[] { new BuildTag("kind", "tag") }),
                candidates.Select(x => x.LogicalKey).Distinct(StringComparer.Ordinal)
                    .Select(key => new BuildContentRequirement(key, BuildContentCardinality.ExactlyOne)),
                closures, graph, absences ?? Array.Empty<BuildMaterializationAbsence>());

        private static string[] Values(BuildPlan plan, BuildMaterializationSnapshot snapshot,
            string[]? addedKeys = null, string[]? addedGuids = null)
        {
            string Candidate(BuildContentCandidate x) => x.StableKey + ":" + x.LogicalKey + ":" + x.PhysicalKey + ":" + x.Owner + ":" +
                x.Provenance.SourceKind + ":" + x.Provenance.SourceId + ":" + string.Join(",", x.Provenance.Properties);
            bool OriginalKey(string key) => addedKeys == null || !addedKeys.Contains(key, StringComparer.Ordinal);
            bool OriginalGuid(string guid) => addedGuids == null || !addedGuids.Contains(guid, StringComparer.Ordinal);
            return plan.Request.Selections.Select(x => "q:" + x.Dimension + ":" + x.Value)
                .Concat(plan.SelectedContent.Where(x => OriginalKey(x.LogicalKey)).Select(x => "s:" + Candidate(x)))
                .Concat(plan.ExcludedContent.Select(x => "e:" + Candidate(x.Candidate) + ":" + x.ReasonCode + ":" + x.Dimension + ":" + x.Value))
                .Concat(snapshot.Candidates.Where(x => OriginalKey(x.LogicalKey)).Select(x => "c:" + Candidate(x) + ":" + string.Join(",", snapshot.TagProviders
                    .SelectMany(p => p.GetTags(x)).Select(t => t.Dimension + "=" + t.Value))))
                .Concat(snapshot.Requirements.Where(x => OriginalKey(x.LogicalKey)).Select(x => "r:" + x.LogicalKey + ":" + x.Cardinality + ":" + x.Representation))
                .Concat(snapshot.Graph.Select(x => "g:" + x.Identity + ":" + x.DefinitionAssetGuid))
                .Concat(snapshot.Dependencies.Where(x => OriginalGuid(x.RootGuid))
                    .SelectMany(x => x.Entries.Select(e => "d:" + x.RootGuid + ":" + x.RootPath + ":" + e.Guid + ":" + e.Path)))
                .Concat(snapshot.Absences.Select(x => "a:" + x.StableKey + ":" + x.Reason + ":" + string.Join(",", x.MissingPaths))).ToArray();
        }

        private sealed class SourceFixture : IDisposable
        {
            private readonly SceneResource _resource = ScriptableObject.CreateInstance<SceneResource>();
            private readonly SceneAsset _uiAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/OneStarMaker/Scenes/UISystem/UIScene.unity");
            internal SceneResourceMap MapAsset { get; } = ScriptableObject.CreateInstance<SceneResourceMap>();
            internal MemoryGateway Gateway { get; } = new();
            internal List<string> LoadedPaths { get; } = new();

            internal SourceFixture()
            {
                _resource.Identity = "source";
                Set(_resource, "_sceneAssetDescription", new SceneAssetDescription("source", LoadType.OnDemand,
                    new List<AssetPayload> { new(string.Empty, new AssetReference(Source)) }));
                Set(MapAsset, "_sceneResources", new List<SceneResource> { _resource });
                Gateway.Add(Source, SourcePath);
                Gateway.Add(Ui, UiPath);
                Gateway.Add(Map, MapPath);
                Gateway.Assets.Add(_uiAsset, UiPath);
                Gateway.Assets.Add(MapAsset, MapPath);
            }

            internal PreparedSceneContent Prepare(string root, bool allowAbsentSources = false) =>
                SceneResourceBuildPreparation.Prepare(new BuildPurposeDeclaration("test", new[] { root },
                    new BuildRequest(Array.Empty<BuildTag>()), new BuildRepresentationSelection(new[] { "Full" }, BuildRepresentationMode.First)),
                    new EmptyTags(), new BootstrapAssets(UiPath, "ui", MapPath, "map", "Full", "test"), null, allowAbsentSources,
                    Gateway, (path, _) =>
                    {
                        LoadedPaths.Add(path);
                        return path == MapPath ? MapAsset : path == UiPath ? _uiAsset : null;
                    });

            public void Dispose()
            {
                Object.DestroyImmediate(MapAsset);
                Object.DestroyImmediate(_resource);
            }

            private static void Set(Object target, string field, object value) => target.GetType()
                .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);
        }

        private sealed class EmptyTags : IBuildNodeTagProvider
        {
            public string StableProviderKey => "test.empty";
            public BuildTagSchema Schema { get; } = new(Array.Empty<KeyValuePair<string, IEnumerable<string>>>());
            public IReadOnlyList<BuildTag> GetTags(BuildGraphNode node, IReadOnlyDictionary<string, BuildGraphNode> graph) => Array.Empty<BuildTag>();
        }

        private sealed class MemoryGateway : IAssetDatabaseGateway
        {
            internal Dictionary<string, string> Paths { get; } = new(StringComparer.Ordinal);
            internal Dictionary<string, string> Guids { get; } = new(StringComparer.Ordinal);
            internal HashSet<string> Files { get; } = new(StringComparer.Ordinal);
            internal Dictionary<string, string[]> Dependencies { get; } = new(StringComparer.Ordinal);
            internal Dictionary<Object, string> Assets { get; } = new();
            internal List<string> ClosureReads { get; } = new();
            internal List<string> GuidReads { get; } = new();

            internal void Add(string guid, string path)
            {
                Paths.Add(guid, path);
                Guids.Add(path, guid);
                Files.Add(path);
            }

            public string GuidToPath(string guid) => Paths.TryGetValue(guid, out var path) ? path : string.Empty;
            public string PathToGuid(string path)
            {
                GuidReads.Add(path);
                return Guids.TryGetValue(path, out var guid) ? guid : string.Empty;
            }
            public string[] GetDependencies(string path)
            {
                ClosureReads.Add(path);
                return Dependencies.TryGetValue(path, out var dependencies) ? dependencies : new[] { path };
            }
            public bool FileExists(string path) => Files.Contains(path);
            public bool IsFolder(string path) => false;
            public string AssetPathOf(Object asset) => Assets.TryGetValue(asset, out var path) ? path : string.Empty;
            public bool IsMainAsset(Object asset) => Assets.ContainsKey(asset);
        }
    }
}
