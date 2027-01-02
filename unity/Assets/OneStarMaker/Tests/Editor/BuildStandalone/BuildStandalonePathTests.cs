#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.BuildStandalone
{
    /// <summary>
    /// SceneResourceMap も内部公開も使わずに、root の指定から影響する root の特定までが通ることを、実際の asset で確かめる。
    /// この assembly はどの assembly からも内部を公開されていない。Runtime は取得の型（<c>OneStarMaker.Runtime.BuildContent</c> とその
    /// <c>Distribution</c>）のためだけに参照し、<c>SceneResourceMap</c> や AssetManagement の型は使わない。その条件がこの assembly の test の前提である。
    /// </summary>
    public sealed class BuildStandalonePathTests
    {
        [Test]
        public void SharedTexture_EditSelectsExactlyTheRootsThatReachIt()
        {
            var name = "BuildStandalonePathTests-" + Guid.NewGuid().ToString("N");
            var folder = "Assets/" + name;
            Assert.That(AssetDatabase.IsValidFolder(folder), Is.False);
            AssetDatabase.CreateFolder("Assets", name);
            try
            {
                string texture = folder + "/T.png", unrelated = folder + "/Unrelated.txt";
                string a = folder + "/A.prefab", b = folder + "/B.prefab", c = folder + "/C.prefab";
                WriteTexture(texture, Color.red);
                File.WriteAllText(unrelated, "before");
                AssetDatabase.ImportAsset(unrelated, ImportAssetOptions.ForceSynchronousImport);
                // T へは Material を経由して届く。直接の依存だけを見る実装では A と B を見落とす。
                CreatePrefab(a, CreateMaterial(folder + "/A.mat", texture));
                CreatePrefab(b, CreateMaterial(folder + "/B.mat", texture));
                CreatePrefab(c, CreateMaterial(folder + "/C.mat", null));
                AssetDatabase.SaveAssets();

                WriteTexture(texture, Color.blue);
                AssertOverlay(Select(a, b, c, texture), texture, "A", "B");

                var contents = PrefabUtility.LoadPrefabContents(a);
                try
                {
                    contents.transform.localScale = new Vector3(2f, 1f, 1f);
                    PrefabUtility.SaveAsPrefabAsset(contents, a);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
                AssertOverlay(Select(a, b, c, a), a, "A");

                File.WriteAllText(unrelated, "after");
                AssetDatabase.ImportAsset(unrelated, ImportAssetOptions.ForceSynchronousImport);
                var none = Select(a, b, c, unrelated);
                Assert.That(none.Edits, Is.EqualTo(new[] { unrelated }));
                Assert.That(none.Roots, Is.Empty);
                Assert.That(none.Plan, Is.Null);
                Assert.That(none.IsOverlayRequired, Is.False);
                var unmatched = none.Unmatched.Single();
                Assert.That(unmatched.Path, Is.EqualTo(unrelated));
                Assert.That(unmatched.Reason, Is.EqualTo(ContentOverlayUnmatchedReason.NotInAnyClosure));
            }
            finally
            {
                AssetDatabase.DeleteAsset(folder);
            }
            Assert.That(Directory.Exists(folder), Is.False);
        }

        private static void AssertOverlay(ContentOverlaySelectionResult result, string edit, params string[] roots)
        {
            Assert.That(result.Edits, Is.EqualTo(new[] { edit }));
            Assert.That(result.Unmatched, Is.Empty);
            Assert.That(result.Roots.Select(x => x.Root.LogicalKey), Is.EqualTo(roots));
            foreach (var root in result.Roots) Assert.That(root.Edits, Is.EqualTo(new[] { edit }));
            Assert.That(result.Plan!.SelectedContent.Select(x => x.LogicalKey), Is.EqualTo(roots));
        }

        private static ContentOverlaySelectionResult Select(string a, string b, string c, string edit)
        {
            var materialized = new BuildCandidateMaterializer().Materialize(new[] { Candidate("A", a), Candidate("B", b), Candidate("C", c) });
            Assert.That(materialized.Issues.Select(x => x.Code + " " + x.SubjectKey + " " + x.Path + " " + x.Message), Is.Empty);
            var snapshot = materialized.Snapshot!;

            var schema = new BuildTagSchema(new[] { new KeyValuePair<string, IEnumerable<string>>("Scope", new[] { "All" }) });
            var selection = new BuildTagSelector().Select(new BuildRequest(new[] { new BuildTag("Scope", "All") }),
                snapshot.Candidates, snapshot.TagProviders, new BuildSelectionPolicy(schema));
            Assert.That(selection.Issues, Is.Empty);
            Assert.That(selection.Plan!.SelectedContent.Select(x => x.LogicalKey), Is.EqualTo(new[] { "A", "B", "C" }));
            Assert.That(selection.Plan.ExcludedContent, Is.Empty);

            return ContentOverlaySelection.Select(selection.Plan, snapshot, new[] { edit });
        }

        private static BuildContentCandidate Candidate(string name, string path) =>
            new(name, name, AssetDatabase.AssetPathToGUID(path), new BuildProvenance("asset", path));

        private static void WriteTexture(string path, Color color)
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels(Enumerable.Repeat(color, 16).ToArray());
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Material CreateMaterial(string path, string? texturePath)
        {
            var material = new Material(Shader.Find(texturePath == null ? "Unlit/Color" : "Unlit/Texture"));
            if (texturePath != null) material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void CreatePrefab(string path, Material material)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                root.AddComponent<MeshRenderer>().sharedMaterial = material;
                Assert.That(PrefabUtility.SaveAsPrefabAsset(root, path) != null, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
