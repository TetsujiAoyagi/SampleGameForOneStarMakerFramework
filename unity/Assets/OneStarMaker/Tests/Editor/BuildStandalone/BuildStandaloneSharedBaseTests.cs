#nullable enable

using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.BuildStandalone
{
    /// <summary>
    /// 共有版を取った開発者の経路を、検査つきの計画で通す: 無編集では何も挙がらず、編集は使う root だけを作り直し、消した asset は止まって
    /// 挙がる。実 AssetDatabase と実 build を、一時の folder に作った asset で使う。2 つの checkout の間の経路は
    /// <see cref="BuildStandaloneSharedBaseCases"/>。
    /// </summary>
    public sealed class BuildStandaloneSharedBaseTests
    {
        private string _assets = "";
        private string _root = "";
        private BuildStandaloneSharedBaseHost _host = null!;
        private ContentInstallResult _install = null!;

        private string Output => Path.Combine(_root, "output");
        private string Texture => _assets + "/T.png";

        [SetUp]
        public void SetUp()
        {
            BuildStandaloneSharedBaseHost.RequireTarget();
            var id = Guid.NewGuid().ToString("N").Substring(0, 8);
            _root = Path.Combine(Path.GetTempPath(), "osm-shared-" + id);
            _assets = "Assets/BuildStandaloneSharedBaseTests-" + id;
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(_assets));
            WriteTexture(Color.red);
            // A と B だけが texture を使う。
            foreach (var name in new[] { "A", "B", "C" }) CreateMaterial(name, name != "C");
            AssetDatabase.SaveAssets();
            _host = new BuildStandaloneSharedBaseHost(_assets);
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
        public IEnumerator SharedBase_BuildPublishAcquirePlanOverlayAndReuse()
        {
            yield return AcquireSharedBase();
            AssertNothingToDo();

            WriteTexture(Color.blue);
            AssertOverlayOfAAndBIsBuiltOnce();
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator MetaOnlyEdit_BuildsOverlay()
        {
            yield return AcquireSharedBase();
            var importer = (TextureImporter)AssetImporter.GetAtPath(Texture);
            importer.mipmapEnabled = !importer.mipmapEnabled;
            importer.SaveAndReimport();
            AssertOverlayOfAAndBIsBuiltOnce();
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator DeletedTexture_IsListedThenRebuilt()
        {
            yield return AcquireSharedBase();
            Assert.That(AssetDatabase.DeleteAsset(Texture), Is.True);
            var builds = BuildStandaloneSharedBaseHost.Builds(Output);
            var stopped = _host.Check(_install, Output);
            Assert.That(stopped.Blockers, Is.Empty);
            Assert.That(stopped.Differences.Select(x => x.Kind + " " + x.Target), Is.EqualTo(new[] { "MissingAsset " + Texture }));
            Assert.That(stopped.Plan, Is.Null);
            Assert.That(BuildStandaloneSharedBaseHost.Builds(Output), Is.EqualTo(builds));

            var plan = _host.Check(_install, Output, stopped.Differences).Plan;
            Assert.That(plan, Is.Not.Null);
            Assert.That(plan!.OverlayRoots.Select(x => x.Root.LogicalKey), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(plan.Edits.Select(x => x.Kind + " " + x.Path), Is.EqualTo(new[] { "Removed " + Texture }));
            var overlay = new BuildContentCoordinator().Build(new BuildContentRequest(plan));
            Assert.That(overlay.IsSuccess, Is.True, overlay.Summary);
        }

        private IEnumerator AcquireSharedBase()
        {
            var shared = _host.BuildShared(Output);
            Assert.That(shared.IsSuccess, Is.True, shared.Summary);
            var origin = Path.Combine(_root, "origin");
            // build が project の設定を書き換えれば、環境の記録が書かれず（版 0）ここで落ちる。
            Assert.That(BuildStandaloneSharedBaseHost.Publish(shared, origin).environment.version, Is.EqualTo(1));
            var acquisition = BuildStandaloneSharedBaseHost.AcquireAsync(origin, Path.Combine(_root, "cache"));
            yield return new WaitUntil(() => acquisition.IsCompleted);
            var acquired = acquisition.GetAwaiter().GetResult();
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            _install = acquired.Install!;
        }

        private void AssertNothingToDo()
        {
            var check = _host.Check(_install, Output);
            Assert.That(check.Blockers, Is.Empty);
            Assert.That(check.Differences, Is.Empty);
            Assert.That(check.Plan!.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
        }

        private void AssertOverlayOfAAndBIsBuiltOnce()
        {
            ContentOverlayPlan Plan()
            {
                var check = _host.Check(_install, Output);
                Assert.That(check.Blockers, Is.Empty);
                Assert.That(check.Differences, Is.Empty);
                return check.Plan!;
            }
            var plan = Plan();
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
            Assert.That(plan.Edits.Select(x => x.Path), Is.EqualTo(new[] { Texture }));
            Assert.That(plan.OverlayRoots.Select(x => x.Root.LogicalKey), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(plan.GetReusableResult(), Is.Null);
            var overlay = new BuildContentCoordinator().Build(new BuildContentRequest(plan));
            Assert.That(overlay.IsSuccess, Is.True, overlay.Summary);

            var builds = BuildStandaloneSharedBaseHost.Builds(Output);
            var reused = Plan().GetReusableResult();
            Assert.That(reused, Is.Not.Null);
            Assert.That(reused!.Identity, Is.EqualTo(overlay.Identity));
            Assert.That(BuildStandaloneSharedBaseHost.Builds(Output), Is.EqualTo(builds));
        }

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

        private void CreateMaterial(string name, bool usesTexture)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (usesTexture) material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Texture);
            AssetDatabase.CreateAsset(material, _assets + "/" + name + ".mat");
        }
    }
}
