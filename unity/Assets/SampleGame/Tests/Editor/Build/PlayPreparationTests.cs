#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayPreparationTests
    {
        private const string UiPath = SampleGameBootstrapContentComposer.UiCommonPath;
        private const string MapPath = SampleGameBootstrapContentComposer.SceneResourceMapPath;
        private const string Target = "StandaloneWindows64-Player";
        private sealed class BeforeBuild : Exception { }

        [Test]
        public void PublicPreparation()
        {
            var declaration = SampleGameBuildPurposes.SpringPlannerWhitebox;
            var baseline = SampleGameContentBuild.Resolve(declaration);
            var original = SampleGameContentBuild.Materialize().Snapshot!;
            var settings = new BootstrapAssets(UiPath, "alt:ui", MapPath, "alt:map", "AltRepresentation", "alt-game");
            var prepared = SampleGameContentBuild.Prepare(declaration, settings);

            CheckSelection(baseline, prepared.Plan!, prepared.Resolution.Requirements, "alt:ui", "alt:map");
            CheckAdded(prepared.Snapshot!, "alt:ui", UiPath, "AltRepresentation", "alt-game");
            CheckAdded(prepared.Snapshot!, "alt:map", MapPath, "AltRepresentation", "alt-game");
            Assert.That(prepared.Snapshot!.Candidates.Select(x => x.LogicalKey),
                Is.EquivalentTo(original.Candidates.Select(x => x.LogicalKey).Concat(new[] { "alt:ui", "alt:map" })));
            Assert.That(prepared.Snapshot.Dependencies.Select(x => x.RootGuid),
                Is.EquivalentTo(original.Dependencies.Select(x => x.RootGuid).Concat(new[] { GuidAt(UiPath), GuidAt(MapPath) })));
        }

        [TestCase("missing-ui")]
        [TestCase("missing-map")]
        [TestCase("wrong-ui-type")]
        [TestCase("wrong-map-type")]
        public void BadAssetStops(string fault)
        {
            var ui = fault == "missing-ui" ? "Assets/NonexistentBootstrapFixture.unity" : fault == "wrong-ui-type" ? MapPath : UiPath;
            var map = fault == "missing-map" ? "Assets/NonexistentBootstrapFixture.asset" : fault == "wrong-map-type" ? UiPath : MapPath;
            var settings = new BootstrapAssets(ui, "alt:ui", map, "alt:map", "Full", "test");
            var error = Assert.Throws<InvalidOperationException>(() => SampleGameContentBuild.Prepare(SampleGameBuildPurposes.SpringFull, settings));
            Assert.That(error!.Message, Does.Contain(fault.EndsWith("map", StringComparison.Ordinal) || fault == "wrong-map-type" ? map : ui));
            Assert.That(error.Message, Does.Contain(fault == "missing-map" || fault == "wrong-map-type" ? "SceneResourceMap" : "SceneAsset"));
        }

        [TestCase("spring-full")]
        [TestCase("spring-planner-whitebox")]
        public void Routes(string name)
        {
            var declaration = SampleGameBuildPurposes.Find(name);
            var baseline = SampleGameContentBuild.Resolve(declaration);
            var original = SampleGameContentBuild.Materialize().Snapshot!;
            var map = AssetDatabase.LoadAssetAtPath<SceneResourceMap>(MapPath);
            Assert.That(map != null, Is.True);
            Assert.That(original.Graph.Select(x => x.Identity), Is.EquivalentTo(map.SceneResources.Select(x => x.Identity)));
            var (ui, mapKey, representation) = RuntimeBootstrapKeys();
            var artifactsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "artifacts", "bs2b"));
            var supplied = new[] { "Title", "PlayerScene" };
            var overlaySet = SampleGameContentBuild.OverlayContentSetOf(declaration);
            Assert.That(overlaySet, Is.EqualTo(name + "-local-edits"));
            Func<double> clock = () => 21.5;
            var testRoot = Path.Combine(Path.GetTempPath(), "osm-prepare-" + Guid.NewGuid().ToString("N"));
            try
            {
                var normalCalls = 0;
                Assert.Throws<BeforeBuild>(() => SampleGameContentBuild.BuildUnchecked(declaration, SampleGameContentBuild.MenuBuildMode,
                    null, request =>
                    {
                        normalCalls++;
                        CheckRequest(request, BuildContentMode.Incremental);
                        Assert.That(request.Units, Is.Null);
                        throw new BeforeBuild();
                    }));
                Assert.That(normalCalls, Is.EqualTo(1));

                var unitCalls = 0;
                var stages = new SampleGameUnitReleaseBatch.Stages(SampleGameUnitReleaseBatch.Stages.Default.Prepare, (request, _) =>
                {
                    unitCalls++;
                    CheckRequest(request, BuildContentMode.Full);
                    var layout = request.Units!;
                    Assert.That(layout.BootstrapUnit, Is.EqualTo("OutGameScene"));
                    Assert.That(layout.Units.Select(x => x.Name),
                        Is.EquivalentTo(new[] { "common", "OutGameScene", "InGameScene", "Season_Spring" }));
                    Assert.That(layout.Roots.Where(x => x.Unit == "common").Select(x => x.LogicalKey),
                        Is.SupersetOf(new[] { ui, mapKey }));
                    Assert.That(layout.AssetOwners, Is.Not.Empty);
                    return new ContentUnitReleaseResult(ContentUnitReleaseState.Rejected, "stopped at release", null, null, null, null);
                });
                var unit = SampleGameUnitReleaseBatch.Run(new[] { "-osmPurpose", name }, stages,
                    Path.Combine(testRoot, "no-origin.json"), artifactsRoot, testRoot);
                Assert.That(unit.Reason, Is.EqualTo("stopped at release"));
                Assert.That(unitCalls, Is.EqualTo(1));

                var install = InstallBase(testRoot, name);
                var unitBase = UnitBase(testRoot, name);
                Assert.That(unitBase.Revision, Is.Not.EqualTo(install.Revision));
                CheckOverlay(install);
                CheckOverlay(unitBase);
            }
            finally { if (Directory.Exists(testRoot)) Directory.Delete(testRoot, true); }

            void CheckArgs(BuildPlan plan, BuildMaterializationSnapshot snapshot, BuildPurposeDeclaration? actual,
                IReadOnlyList<BuildPurposeRequirement>? requirements)
            {
                Assert.That(actual, Is.SameAs(declaration));
                CheckSelection(baseline, plan, requirements!, ui, mapKey);
                Assert.That(snapshot.Candidates.Select(x => x.StableKey),
                    Is.EquivalentTo(original.Candidates.Select(x => x.StableKey).Concat(new[] { ui + "/" + representation, mapKey + "/" + representation })));
                Assert.That(snapshot.Graph.Select(x => x.Identity), Is.EqualTo(original.Graph.Select(x => x.Identity)));
                Assert.That(snapshot.Absences, Is.Empty);
                CheckAdded(snapshot, ui, UiPath, representation, "samplegame-bootstrap");
                CheckAdded(snapshot, mapKey, MapPath, representation, "samplegame-bootstrap");
            }

            void CheckRequest(BuildContentRequest request, BuildContentMode mode)
            {
                Assert.That((request.ContentSet, request.ArtifactsRoot, request.Mode), Is.EqualTo((name, artifactsRoot, mode)));
                CheckArgs(request.Plan, request.Snapshot, request.Declaration, request.Requirements);
            }

            void CheckOverlay<TBase>(TBase overlayBase) where TBase : class
            {
                var calls = 0;
                var ports = PlayOverlayPreparation.Create(PlayHostAccess.Default.Read().Require(), declaration, overlayBase, supplied, overlaySet, clock,
                    (actualBase, plan, snapshot, scenes, contentSet, root, purpose, requirements) =>
                    {
                        calls++;
                        Assert.That(actualBase, Is.SameAs(overlayBase));
                        Assert.That(scenes, Is.EqualTo(supplied));
                        Assert.That((contentSet, root), Is.EqualTo((overlaySet, artifactsRoot)));
                        CheckArgs(plan, snapshot, purpose, requirements);
                        throw new BeforeBuild();
                    });
                Assert.That(ports.Now, Is.SameAs(clock));
                ports.Prepare();
                Assert.That(calls, Is.Zero);
                Assert.Throws<BeforeBuild>(() => ports.Plan());
                Assert.That(calls, Is.EqualTo(1));
            }
        }

        [Test]
        public void SelectionStops()
        {
            var source = SampleGameBuildPurposes.SpringFull;
            var missing = new BuildPurposeDeclaration(source.Name, new[] { "missing-root-for-preparation" }, source.Filter, source.Representation);
            var calls = 0;
            BuildContentResult StopBuild(BuildContentRequest _)
            {
                calls++;
                throw new BeforeBuild();
            }

            var root = Path.Combine(Path.GetTempPath(), "osm-select-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.Throws<PurposeSelectionException>(() => SampleGameContentBuild.BuildUnchecked(missing, BuildContentMode.Full, null, StopBuild));
                Assert.Throws<PurposeSelectionException>(() => SampleGameUnitReleaseBatch.Stages.Default.Prepare(missing));
                var stages = new SampleGameUnitReleaseBatch.Stages(_ => SampleGameUnitReleaseBatch.Stages.Default.Prepare(missing), (_, _) =>
                {
                    calls++;
                    throw new BeforeBuild();
                });
                var args = new[] { "-osmPurpose", source.Name };
                var unit = SampleGameUnitReleaseBatch.Run(args, stages, Path.Combine(root, "no-origin.json"), root, root);
                Assert.That(unit.ExitCode, Is.EqualTo(SampleGameContentBatch.ExitSelectionFailed));
                Assert.That(unit.Reason, Does.Contain("missing-root-for-preparation"));

                var batch = new SampleGameContentBatch.Stages(
                    _ => SampleGameContentBuild.BuildUnchecked(missing, BuildContentMode.Full, null, StopBuild),
                    (_, _) => { calls++; throw new BeforeBuild(); }, SampleGameContentBatch.CommitResult, _ => { },
                    _ => { calls++; throw new BeforeBuild(); });
                Assert.That(SampleGameContentBatch.Run(args, batch, root), Is.EqualTo(3));
                CheckStoppedOverlay(InstallBase(root, source.Name));
                CheckStoppedOverlay(UnitBase(root, source.Name));
                Assert.That(calls, Is.Zero);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }

            void CheckStoppedOverlay<TBase>(TBase overlayBase) where TBase : class
            {
                var ports = PlayOverlayPreparation.Create(PlayHostAccess.Default.Read().Require(), missing, overlayBase, Array.Empty<string>(),
                    missing.Name + "-local-edits", () => 0, (_, _, _, _, _, _, _, _) =>
                    {
                        calls++;
                        throw new BeforeBuild();
                    });
                Assert.Throws<PlayOverlayPreparation.SelectionException>(() => ports.Prepare());
                Assert.Throws<InvalidOperationException>(() => ports.Plan());
            }
        }

        [Test]
        public void ProbeOnlyForSmoke()
        {
            var root = "Assets/ProbeRoute-" + Guid.NewGuid().ToString("N");
            var tokens = new List<string>();
            try
            {
                CheckPlayer(PlayerBuildKind.Playable, false);
                CheckPlayer(PlayerBuildKind.Smoke, true);
                CheckPlayer(PlayerBuildKind.Smoke, true);
                Assert.That(tokens.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(2));
            }
            finally { if (AssetDatabase.IsValidFolder(root)) AssetDatabase.DeleteAsset(root); }

            void CheckPlayer(PlayerBuildKind kind, bool hasProbe)
            {
                const string key = "bs4:fixture:prefab";
                var prefabPath = root + "/Bs4Probe.prefab";
                var calls = 0;
                Assert.Throws<BeforeBuild>(() => SampleGamePlayerBuildCoordinator.Build(kind, root, request =>
                {
                    calls++;
                    Assert.That(request.Mode, Is.EqualTo(BuildContentMode.Full));
                    var candidates = request.Plan.SelectedContent.Where(x => x.LogicalKey == key).ToArray();
                    Assert.That(candidates, Has.Length.EqualTo(hasProbe ? 1 : 0));
                    Assert.That(AssetDatabase.IsValidFolder(root), Is.EqualTo(hasProbe));
                    if (hasProbe)
                    {
                        var candidate = candidates.Single();
                        var representation = request.Declaration!.Representation.Primary;
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                        Assert.That(prefab != null, Is.True);
                        var marker = prefab.GetComponents<Component>().Single(x => x.GetType().Name == "Bs4ContentOnlyProbe");
                        var token = new SerializedObject(marker).FindProperty("serializedToken").stringValue;
                        Assert.That(token, Is.Not.Empty);
                        Assert.That(candidate.Provenance.SourceId, Is.EqualTo(token));
                        Assert.That(candidate.Provenance.SourceKind, Is.EqualTo("bs4-fixture"));
                        Assert.That(candidate.StableKey, Is.EqualTo(key + "/" + representation));
                        Assert.That(candidate.PhysicalKey, Is.EqualTo(GuidAt(prefabPath)));
                        var closure = request.Snapshot.FindDependency(candidate.PhysicalKey)!;
                        Assert.That(closure.Entries.Select(x => (x.Guid, x.Path)), Is.EqualTo(new[] { (candidate.PhysicalKey, prefabPath) }));
                        tokens.Add(token);
                    }
                    throw new BeforeBuild();
                }));
                Assert.That(calls, Is.EqualTo(1));
                Assert.That(Directory.Exists(root) || File.Exists(root + ".meta") || AssetDatabase.IsValidFolder(root), Is.False);
                Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null, Is.True);
            }
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(" token")]
        [TestCase("token ")]
        public void BadProbeToken(string token) =>
            Assert.Throws<ArgumentException>(() => new BuildProbePrefab(UiPath, "probe", "test", token));

        [TestCase(false)]
        [TestCase(true)]
        public void BadProbePrefab(bool hasDependency)
        {
            var name = "BadProbe-" + Guid.NewGuid().ToString("N");
            var folder = "Assets/" + name;
            string Save(GameObject source, string path)
            {
                try
                {
                    Assert.That(PrefabUtility.SaveAsPrefabAsset(source, path) != null, Is.True);
                    return path;
                }
                finally { Object.DestroyImmediate(source); }
            }

            try
            {
                var path = UiPath;
                if (hasDependency)
                {
                    Assert.That(AssetDatabase.CreateFolder("Assets", name), Is.Not.Empty);
                    // Prefab construction can dirty its Scene even after the objects are destroyed.
                    var preview = EditorSceneManager.NewPreviewScene();
                    try
                    {
                        var baseObject = ObjectFactory.CreateGameObject(preview, HideFlags.None, "Base");
                        var basePath = Save(baseObject, folder + "/Base.prefab");
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
                        path = Save(instance, folder + "/Variant.prefab");
                        Assert.That(AssetDatabase.GetDependencies(path), Does.Contain(basePath));
                    }
                    finally { EditorSceneManager.ClosePreviewScene(preview); }
                }
                var probe = new BuildProbePrefab(path, "probe", "test", "token words");
                var error = Assert.Throws<InvalidOperationException>(() =>
                    SampleGameContentBuild.Prepare(SampleGameBuildPurposes.SpringFull, SampleGameBootstrapContentComposer.Assets, probe));
                Assert.That(error!.Message, Does.Contain(path).And.Contain(hasDependency ? "depend only on itself" : "GameObject"));
            }
            finally { if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder); }
        }

        private static void CheckSelection(BuildPurposeResolution baseline, BuildPlan actual,
            IReadOnlyList<BuildPurposeRequirement> requirements, params string[] added)
        {
            string Candidate(BuildContentCandidate x) => x.StableKey + "|" + x.LogicalKey + "|" + x.PhysicalKey;
            var expected = baseline.Selection.Plan!;
            Assert.That(actual.SelectedContent.Where(x => !added.Contains(x.LogicalKey)).Select(Candidate),
                Is.EqualTo(expected.SelectedContent.Select(Candidate)));
            Assert.That(actual.SelectedContent.Where(x => added.Contains(x.LogicalKey)).Select(x => x.LogicalKey), Is.EquivalentTo(added));
            Assert.That(actual.ExcludedContent.Select(x => (Candidate(x.Candidate), x.ReasonCode, x.Dimension, x.Value)),
                Is.EqualTo(expected.ExcludedContent.Select(x => (Candidate(x.Candidate), x.ReasonCode, x.Dimension, x.Value))));
            Assert.That(actual.Request.Selections.Select(x => (x.Dimension, x.Value)), Is.EqualTo(expected.Request.Selections.Select(x => (x.Dimension, x.Value))));
            string Requirement(BuildPurposeRequirement x) => x.LogicalKey + "|" + x.Representation + "|" + string.Join("/", x.Path);
            Assert.That(requirements.Select(Requirement), Is.EqualTo(baseline.Requirements.Select(Requirement)));
        }

        private static void CheckAdded(BuildMaterializationSnapshot snapshot, string logical, string path,
            string representation, string source)
        {
            var candidate = snapshot.Candidates.Single(x => x.LogicalKey == logical);
            var guid = GuidAt(path);
            Assert.That((candidate.StableKey, candidate.PhysicalKey, candidate.Provenance.SourceKind, candidate.Provenance.SourceId),
                Is.EqualTo((logical + "/" + representation, guid, source, logical)));
            Assert.That(snapshot.TagProviders.SelectMany(x => x.GetTags(candidate)).Select(x => (x.Dimension, x.Value)),
                Is.EqualTo(new[] { ("Representation", representation) }));
            Assert.That(snapshot.Requirements.Single(x => x.LogicalKey == logical).Cardinality, Is.EqualTo(BuildContentCardinality.ExactlyOne));
            var closure = snapshot.FindDependency(guid)!;
            Assert.That(closure.RootPath, Is.EqualTo(path));
            var files = AssetDatabase.GetDependencies(path, true).Append(path).Distinct(StringComparer.Ordinal)
                .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(x) &&
                    !new[] { ".cs", ".dll", ".asmdef", ".asmref", ".meta" }.Contains(Path.GetExtension(x), StringComparer.OrdinalIgnoreCase));
            Assert.That(closure.Entries.Select(x => (x.Guid, x.Path)), Is.EquivalentTo(files.Select(x => (GuidAt(x), x))));
        }

        private static string GuidAt(string path) => AssetDatabase.AssetPathToGUID(path).ToLowerInvariant();

        private static ContentInstallResult InstallBase(string root, string name) =>
            new(root, Path.Combine(root, "content"), new ValidatedContentManifest(new string('a', 64),
                new ContentTransportManifest { contentSet = name, revision = "revision-one", target = Target },
                Array.Empty<ContentTransportFile>(), 0), true);

        private static ContentUnitOverlayBase UnitBase(string root, string name) =>
            new(root, name, Target, "revision-two", new string('b', 64));

        // The fixture assembly does not reference the runtime host. Read its public constants without adding that dependency.
        private static (string Ui, string Map, string Representation) RuntimeBootstrapKeys()
        {
            var type = Type.GetType("SampleGame.DependOnAll.DirectoryBootstrapKeys, SampleGame.DependOnAll", throwOnError: true)!;
            string Value(string field) => (string)type.GetField(field, BindingFlags.Public | BindingFlags.Static)!.GetRawConstantValue()!;
            return (Value("UiCommonScene"), Value("SceneResourceMap"), Value("Representation"));
        }
    }
}
