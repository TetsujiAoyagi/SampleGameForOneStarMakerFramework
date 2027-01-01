#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.BuildStandalone
{
    /// <summary>
    /// OSM の置き場所の規約を持たない host が、自分で選んだ出力先で、共有版の build・公開・取得と、手元の編集を重ねる上書きの build を
    /// 公開 API だけで通せること。実 AssetDatabase と実 build を使う。登録・ロード・Play は確かめない。
    /// </summary>
    public sealed class BuildStandaloneOutputRouteTests
    {
        private const string SharedSet = "shared";
        private const string LocalSet = "local";
        private string _assets = "";
        private string _root = "";

        private string Output => Path.Combine(_root, "output");
        private string Origin => Path.Combine(_root, "origin");
        private string Texture => _assets + "/T.png";

        [SetUp]
        public void SetUp()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
                Assert.Ignore("The content build requires the active StandaloneWindows64 Player target.");
            var id = Guid.NewGuid().ToString("N").Substring(0, 8);
            _root = Path.Combine(Path.GetTempPath(), "osm-standalone-" + id);
            _assets = "Assets/BuildStandaloneOutputRouteTests-" + id;
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(_assets));
            WriteTexture(Color.red);
            // A だけが texture を使う。上書きに A だけが入る事で、手元の編集が届く root だけを作り直した事を見る。
            CreatePrefab("A", Texture);
            CreatePrefab("B", null);
            AssetDatabase.SaveAssets();
        }

        [TearDown]
        public void TearDown()
        {
            if (_assets.Length != 0) AssetDatabase.DeleteAsset(_assets);
            if (_root.Length != 0 && Directory.Exists(_root)) Directory.Delete(_root, true);
            _assets = _root = "";
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ChosenRoot_BuildPublishAcquireOverlayAndReuse()
        {
            // 共有版を作って公開する。
            var shared = BuildShared(Select());
            Assert.That(shared.IsSuccess, Is.True, shared.Summary);
            Assert.That(shared.ContentPath, Does.StartWith(Output + Path.DirectorySeparatorChar));
            var head = ContentOriginHeadWriter.Write(ContentTransportPublisher.Publish(shared, Path.Combine(Origin, shared.Identity)));

            // 取得する。target の名前は build の側の定数を使う。
            var acquisition = ContentAcquisition.AcquireAsync(
                new ContentAcquisitionRequest(SharedSet, BuildContentCoordinator.TargetName, BuildContentRoot.CurrentSchemaVersion, long.MaxValue / 4),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("local", Origin), ContentOriginTrust.AcceptDeclared) },
                new ContentCacheStore(Path.Combine(_root, "cache")), CancellationToken.None);
            yield return new WaitUntil(() => acquisition.IsCompleted);
            var acquired = acquisition.GetAwaiter().GetResult();
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            Assert.That(acquired.ManifestSha256, Is.EqualTo(head.Head.manifestSha256));
            Assert.That(Plan(acquired.Install!).State, Is.EqualTo(ContentOverlayPlanState.NotRequired), "編集の前は上書きが要らない");

            // 手元で編集し、上書きを作る。
            WriteTexture(Color.blue);
            var plan = Plan(acquired.Install!);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
            Assert.That(plan.OverlayRoots.Select(x => x.Root.LogicalKey), Is.EqualTo(new[] { "A" }));
            Assert.That(plan.GetReusableResult(), Is.Null);
            var published = Snapshot(Origin);
            var content = Snapshot(shared.ContentPath!);
            var overlay = new BuildContentCoordinator().Build(new BuildContentRequest(plan));
            Assert.That(overlay.IsSuccess, Is.True, overlay.Summary);
            Assert.That(overlay.ReuseRecordFailure, Is.Null);
            Assert.That(overlay.ContentPath, Does.StartWith(Output + Path.DirectorySeparatorChar));
            Assert.That(Snapshot(shared.ContentPath!), Is.EqualTo(content), "共有版の成果物は変わらない");
            Assert.That(Snapshot(Origin), Is.EqualTo(published), "公開した共有版は変わらない");

            // 同じ編集の 2 回目は build せずに前回を受け取る。
            var builds = Directory.GetDirectories(Path.Combine(Output, "reports")).Length;
            var reused = Plan(acquired.Install!).GetReusableResult();
            Assert.That(reused, Is.Not.Null);
            Assert.That(reused!.Identity, Is.EqualTo(overlay.Identity));
            Assert.That(reused.ContentPath, Is.EqualTo(overlay.ContentPath));
            Assert.That(Directory.GetDirectories(Path.Combine(Output, "reports")).Length, Is.EqualTo(builds));
        }

        [Test]
        public void FailedFullBuild_KeepsPreviousContent()
        {
            var selected = Select();
            var first = BuildShared(selected);
            Assert.That(first.IsSuccess, Is.True, first.Summary);
            ContentTransportPublisher.Publish(first, Path.Combine(Origin, first.Identity));
            var content = Snapshot(first.ContentPath!);
            var published = Snapshot(Origin);

            // 選択の後に root の asset が動くと、build は別の asset を入れずに失敗する。
            Assert.That(AssetDatabase.MoveAsset(_assets + "/A.prefab", _assets + "/Moved.prefab"), Is.Empty);
            var failed = BuildShared(selected);
            Assert.That(failed.IsSuccess, Is.False);
            Assert.That(failed.ContentPath, Is.Null);
            Assert.That(Snapshot(first.ContentPath!), Is.EqualTo(content));
            Assert.That(Snapshot(Origin), Is.EqualTo(published));
            Assert.That(Directory.GetDirectories(Path.Combine(Output, "content")), Is.EqualTo(new[] { first.ContentPath }));

            // 失敗の後も、同じ出力先で次の build が通る。
            Assert.That(AssetDatabase.MoveAsset(_assets + "/Moved.prefab", _assets + "/A.prefab"), Is.Empty);
            var next = BuildShared(Select());
            Assert.That(next.IsSuccess, Is.True, next.Summary);
            Assert.That(Snapshot(first.ContentPath!), Is.EqualTo(content));
        }

        private BuildContentResult BuildShared((BuildPlan Plan, BuildMaterializationSnapshot Snapshot) selected) =>
            new BuildContentCoordinator().Build(new BuildContentRequest(selected.Plan, selected.Snapshot, SharedSet, Output, null, null, BuildContentMode.Full));

        private ContentOverlayPlan Plan(ContentInstallResult install)
        {
            var (plan, snapshot) = Select();
            return ContentOverlayPlanner.Plan(install, plan, snapshot, Array.Empty<string>(), LocalSet, Output, null, null);
        }

        private (BuildPlan Plan, BuildMaterializationSnapshot Snapshot) Select()
        {
            var materialized = new BuildCandidateMaterializer().Materialize(new[] { Candidate("A"), Candidate("B") });
            Assert.That(materialized.Issues.Select(x => x.Code + " " + x.SubjectKey + " " + x.Path + " " + x.Message), Is.Empty);
            var snapshot = materialized.Snapshot!;
            var schema = new BuildTagSchema(new[] { new KeyValuePair<string, IEnumerable<string>>("Scope", new[] { "All" }) });
            var selection = new BuildTagSelector().Select(new BuildRequest(new[] { new BuildTag("Scope", "All") }),
                snapshot.Candidates, snapshot.TagProviders, new BuildSelectionPolicy(schema));
            Assert.That(selection.Issues, Is.Empty);
            return (selection.Plan!, snapshot);
        }

        private BuildContentCandidate Candidate(string name)
        {
            var path = _assets + "/" + name + ".prefab";
            return new BuildContentCandidate(name, name, AssetDatabase.AssetPathToGUID(path), new BuildProvenance("asset", path));
        }

        private static string[] Snapshot(string folder) => Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
            .OrderBy(x => x, StringComparer.Ordinal).Select(x => Path.GetRelativePath(folder, x) + "=" + Convert.ToBase64String(File.ReadAllBytes(x))).ToArray();

        private void WriteTexture(Color color)
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels(Enumerable.Repeat(color, 16).ToArray());
                File.WriteAllBytes(Texture, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(Texture, ImportAssetOptions.ForceSynchronousImport);
        }

        private void CreatePrefab(string name, string? texture)
        {
            var material = new Material(Shader.Find(texture == null ? "Unlit/Color" : "Unlit/Texture"));
            if (texture != null) material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            AssetDatabase.CreateAsset(material, _assets + "/" + name + ".mat");
            var root = new GameObject(name);
            try
            {
                root.AddComponent<MeshRenderer>().sharedMaterial = material;
                Assert.That(PrefabUtility.SaveAsPrefabAsset(root, _assets + "/" + name + ".prefab") != null, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
