#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// 環境の記録（script・package・設定・Unity の版）の作成と比較、Full の build と publish での扱い、検査つきの計画の上書きの build での照合。
    /// この file は作成と比較。build と publish は <c>BuildEnvironmentRecordTests.Build.cs</c>。
    /// </summary>
    public sealed partial class BuildEnvironmentRecordTests
    {
        private BuildEnvironmentTree _tree = null!;

        [SetUp]
        public void SetUpTree() => _tree = new BuildEnvironmentTree();

        [TearDown]
        public void TearDownTree() => _tree.Dispose();

        [Test]
        public void Groups_FollowNearestAsmdef()
        {
            _tree.Write("Assets/Loose.cs", "class Loose { }");
            _tree.Write("Assets/Game/Sub/Deep.cs", "class Deep { }");
            _tree.Write("Assets/Game/Editor/Editor.asmref", "{}");
            _tree.Write("Assets/Game/Editor/Tool.cs", "class Tool { }");
            Assert.That(_tree.Value().Groups.Keys.Where(x => x.Kind == BuildEnvironmentRecord.ScriptKind).Select(x => x.Name),
                Is.EquivalentTo(new[] { "Assets", "Assets/Game", "Assets/Game/Editor" }));
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("Assets/Game/Sub/Deep.cs", "class Deep { int x; }")), Is.EqualTo(new[] { "Script Assets/Game" }));
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("Assets/Game/Editor/Tool.cs", "class Tool { int x; }")), Is.EqualTo(new[] { "Script Assets/Game/Editor" }));
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("Assets/Loose.cs", "class Loose { int x; }")), Is.EqualTo(new[] { "Script Assets" }));
        }

        [Test]
        public void EveryCollectedKind_ChangesItsGroup(
            [Values(".cs", ".dll", ".asmdef", ".asmref", ".rsp", ".hlsl", ".cginc", ".hlslinc", ".glslinc")] string extension,
            [Values("", ".meta")] string suffix)
        {
            var path = "Assets/Kinds/File" + extension + suffix;
            _tree.Write("Assets/Kinds/Kinds.asmdef", "{}");
            _tree.Write(path, "v1");
            Assert.That(_tree.DifferencesAfter(() => _tree.Write(path, "v2")), Is.EqualTo(new[] { "Script Assets/Kinds" }));
            // 中身が同じでも、file が増えたか消えた事は組の値に出る。
            Assert.That(_tree.DifferencesAfter(() => _tree.Delete(path)), Is.EqualTo(new[] { "Script Assets/Kinds" }));
        }

        [Test]
        public void PipelineAssetInAssets_IsASetting()
        {
            foreach (var path in new[] { "Assets/Settings/RP.asset", "Assets/Settings/Renderer.asset" })
            {
                _tree.Write(path, "v1");
                _tree.Write(path + ".meta", "guid: x");
            }
            _tree.PointPipelineAt("Assets/Settings/RP.asset", "Assets/Settings/RP.asset", "Assets/Settings/Renderer.asset");
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("Assets/Settings/Renderer.asset", "v2")), Is.EqualTo(new[] { "Setting Assets/Settings/RP.asset" }));
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("Assets/Settings/RP.asset.meta", "guid: y")), Is.EqualTo(new[] { "Setting Assets/Settings/RP.asset" }));
            // 指された asset の閉包の file が読めない時は、飛ばさない。
            _tree.Delete("Assets/Settings/Renderer.asset");
            Assert.That(_tree.Capture().Unavailable, Does.Contain("Assets/Settings/Renderer.asset"));
        }

        [Test]
        public void PackagePathsInPipelineClosure_AreSkipped()
        {
            _tree.Write("Assets/Settings/RP.asset", "v1");
            _tree.Write("Assets/Settings/RP.asset.meta", "guid: x");
            _tree.PointPipelineAt("Assets/Settings/RP.asset", "Assets/Settings/RP.asset", "Packages/com.x.registry/Shader.shader");
            Assert.That(_tree.Value().Groups.Keys, Does.Contain((BuildEnvironmentRecord.SettingKind, "Assets/Settings/RP.asset")));
            // package の中の asset を指す設定は、package の組が持つ。
            _tree.PointPipelineAt("Packages/com.x.registry/RP.asset", "Packages/com.x.registry/RP.asset");
            Assert.That(_tree.Value().Groups.Keys.Any(x => x.Name.EndsWith("RP.asset", StringComparison.Ordinal)), Is.False);
        }

        [Test]
        public void SettingsFiles_AreComparedExceptTheProjectVersion()
        {
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("ProjectSettings/TagManager.asset", "%YAML 1.1\ntags: [x]\n")),
                Is.EqualTo(new[] { "Setting ProjectSettings/TagManager.asset" }));
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("ProjectSettings/ProjectVersion.txt", "m_EditorVersion: other")), Is.Empty);
            Assert.That(_tree.DifferencesAfter(() => _tree.UnityVersion = "9999.0.0f1"), Is.EqualTo(new[] { "UnityVersion Unity" }));
        }

        [Test]
        public void BinarySettings_IsUnavailable()
        {
            _tree.Write(BuildEnvironmentTree.Graphics, "\0\0binary");
            Assert.That(_tree.Capture().Value, Is.Null);
            Assert.That(_tree.Capture().Unavailable, Does.Contain(BuildEnvironmentTree.Graphics));
        }

        [Test]
        public void LineEndingOnly_IsEqual()
        {
            _tree.Write("Assets/Game/Lines.cs", "a\nb\nc\n");
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("Assets/Game/Lines.cs", "a\r\nb\r\nc\r\n")), Is.Empty);
            foreach (var path in new[] { BuildEnvironmentTree.Manifest, BuildEnvironmentTree.Graphics })
                Assert.That(_tree.DifferencesAfter(() => _tree.Write(path, File.ReadAllText(_tree.Full(path)).Replace("\n", "\r\n"))), Is.Empty, path);
            // NUL を含む file は text と読まず、bytes のまま比べる。
            _tree.Write("Assets/Game/Plugin.dll", "\0a\n");
            Assert.That(_tree.DifferencesAfter(() => _tree.Write("Assets/Game/Plugin.dll", "\0a\r\n")), Is.EqualTo(new[] { "Script Assets/Game" }));
        }

        [Test]
        public void AddedAndRemovedGroups_AreDifferences()
        {
            var before = _tree.Value();
            _tree.Write("Assets/Loose.cs", "class Loose { }");
            _tree.Delete("ProjectSettings/TagManager.asset");
            var differences = BuildEnvironmentRecord.Differences(before, _tree.Value());
            var added = differences.Single(x => x.Kind == ContentOverlayDifferenceKind.Script);
            Assert.That((added.Target, added.SharedValue), Is.EqualTo(("Assets", (string?)null)));
            Assert.That(added.LocalValue, Is.Not.Null);
            var removed = differences.Single(x => x.Kind == ContentOverlayDifferenceKind.Setting);
            Assert.That((removed.Target, removed.LocalValue), Is.EqualTo(("ProjectSettings/TagManager.asset", (string?)null)));
            Assert.That(removed.SharedValue, Is.Not.Null);
            Assert.That(differences.Count, Is.EqualTo(2));
        }

        [Test]
        public void PackageResolution_IsCompared()
        {
            Assert.That(_tree.DifferencesAfter(() => _tree.WriteLock(BuildEnvironmentTree.Registry("1.0.1"))), Is.EqualTo(new[] { "Package com.x.registry" }));
            string Git(string hash) => "\"com.x.git\": { \"version\": \"https://example.invalid/x.git\", \"source\": \"git\", \"hash\": \"" + hash + "\" }";
            _tree.WriteLock(BuildEnvironmentTree.Registry("1.0.1"), Git("a"));
            Assert.That(_tree.DifferencesAfter(() => _tree.WriteLock(BuildEnvironmentTree.Registry("1.0.1"), Git("b"))), Is.EqualTo(new[] { "Package com.x.git" }));
        }

        [TestCase("local")]
        [TestCase("local-tarball")]
        [TestCase("embedded")]
        public void LocalPackageContent_IsCompared(string source)
        {
            void Place(string folder, string name, string content)
            {
                if (source == "local-tarball") _tree.Write(folder + ".tgz", content);
                else _tree.Write(folder + "/Runtime/Code.cs", content);
                var value = "../" + folder + (source == "local-tarball" ? ".tgz" : "");
                _tree.WriteLock(BuildEnvironmentTree.Local(name, source, value));
                _tree.Write(BuildEnvironmentTree.Manifest, "{ \"dependencies\": { \"" + name + "\": \"file:" + value + "\", \"com.x.registry\": \"1.0.0\" } }");
            }
            Place("../place-a/pkg", "com.x.local", "v1");
            // 中身が同じで、置き場だけが違う。
            Assert.That(_tree.DifferencesAfter(() => Place("../place-b/pkg", "com.x.local", "v1")), Is.Empty);
            Assert.That(_tree.DifferencesAfter(() => Place("../place-b/pkg", "com.x.local", "v2")), Is.EqualTo(new[] { "Package com.x.local" }));
            Assert.That(_tree.DifferencesAfter(() => Place("../place-b/pkg", "com.x.renamed", "v2")),
                Is.EqualTo(new[] { "Package Packages/manifest.json", "Package com.x.local", "Package com.x.renamed" }));
            // 置き場は記録に残らない。
            var record = JsonUtility.ToJson(BuildEnvironmentRecord.ToRecord(_tree.Value()));
            Assert.That(record, Does.Not.Contain("place-b"));
        }

        [Test]
        public void IgnoredNames_AreNotCounted()
        {
            _tree.Write("../pkg/Runtime/Code.cs", "v1");
            _tree.WriteLock(BuildEnvironmentTree.Local("com.x.local", "local", "../../pkg"));
            Assert.That(_tree.DifferencesAfter(() =>
            {
                _tree.Write("Assets/Game/.hidden/A.cs", "x");
                _tree.Write("Assets/Game/Samples~/A.cs", "x");
                _tree.Write("Assets/Game/.A.cs", "x");
                _tree.Write("Assets/Game/B.cs~", "x");
                _tree.Write("../pkg/.git/HEAD", "x");
                _tree.Write("../pkg/Samples~/A.cs", "x");
            }), Is.Empty);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void CompilingOrFailed_IsUnavailable(bool compiling, bool failed)
        {
            Assert.That(_tree.Capture().Value, Is.Not.Null);
            _tree.IsCompiling = compiling;
            _tree.CompilationFailed = failed;
            Assert.That(_tree.Capture().Value, Is.Null);
            Assert.That(_tree.Capture().Unavailable, Is.Not.Empty);
        }

        [Test]
        public void UnreadableFile_IsUnavailable()
        {
            using (new FileStream(_tree.Full("Assets/Game/Code.cs"), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var capture = _tree.Capture();
                Assert.That(capture.Value, Is.Null);
                Assert.That(capture.Unavailable, Does.Contain("Assets/Game/Code.cs"));
            }
            Assert.That(_tree.Capture().Value, Is.Not.Null);
        }

        // 実 project を読むだけ。閉包の配線（GUID の指す asset が先頭、続きがその依存）を、test が自分で引いた閉包と比べる。
        [Test]
        public void UnityEnvironment_FollowsPipelineAssetsOfThisProject()
        {
            var root = Path.GetDirectoryName(Application.dataPath)!;
            var guids = new[] { "GraphicsSettings", "QualitySettings" }
                .SelectMany(x => Regex.Matches(File.ReadAllText(Path.Combine(root, "ProjectSettings", x + ".asset")), "guid: ([0-9a-f]{32})").Cast<Match>())
                .Select(x => x.Groups[1].Value).Distinct().ToArray();
            var closures = new Dictionary<string, string[]>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/", StringComparison.Ordinal))
                    closures[guid] = new[] { path }.Concat(AssetDatabase.GetDependencies(path, true).OrderByDescending(x => x, StringComparer.Ordinal)).ToArray();
            }
            Assert.That(closures, Is.Not.Empty, "この project の描画の設定は Assets/ の asset を指す");
            Assert.That(closures.Values.Max(x => x.Distinct().Count(p => p.StartsWith("Assets/", StringComparison.Ordinal))), Is.GreaterThanOrEqualTo(2));

            var expected = BuildEnvironmentRecord.Capture(root, Application.unityVersion, false, false,
                guid => closures.TryGetValue(guid, out var closure) ? closure : new[] { "" });
            var actual = UnityBuildEnvironment.Capture();
            Assert.That(actual.Unavailable, Is.Null);
            Assert.That(expected.Unavailable, Is.Null);
            Assert.That(actual.Value!.UnityVersion, Is.EqualTo(Application.unityVersion));
            Assert.That(BuildEnvironmentRecord.Differences(expected.Value!, actual.Value), Is.Empty);
            foreach (var closure in closures.Values)
                Assert.That(actual.Value.Groups.Keys, Does.Contain((BuildEnvironmentRecord.SettingKind, closure[0])));
        }
    }
}
