#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.Build
{
    // build と publish での環境の記録。偽の adapter を使い、Unity の Content Directory build は起動しない。
    public sealed partial class BuildEnvironmentRecordTests
    {
        private string _folder = "";
        private string _artifacts = "";
        private string _published = "";
        private OverlayPlanWorld _world = null!;
        private OverlayPlanWorld.RootDef _a = null!;
        private ContentOverlaySelectionTests.ManifestAdapter _adapter = null!;

        [SetUp]
        public void SetUpBuild()
        {
            var id = Guid.NewGuid().ToString("N").Substring(0, 8);
            // 名前が `~` で終わる folder は Unity が import しない。coordinator は閉包の file を disk から hash するので、実際に書く。
            _folder = "Assets/OsmEnvUnit-" + id + "~";
            _artifacts = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "TestResults", "bs3-fixture", "env-" + id));
            _published = Path.Combine(Path.GetTempPath(), "osm-env-publish-" + id);
            _world = new OverlayPlanWorld { Mirror = true };
            _world.Put(_folder + "/T.png");
            _world.Put(_folder + "/A.prefab");
            _a = _world.Root("A", "Full", _folder + "/A.prefab", _folder + "/T.png");
            _adapter = new ContentOverlaySelectionTests.ManifestAdapter();
        }

        [TearDown]
        public void TearDownBuild()
        {
            foreach (var path in new[] { Path.Combine(OverlayPlanWorld.ProjectRoot, _folder), _artifacts, _published })
                if (Directory.Exists(path)) Directory.Delete(path, true);
        }

        private BuildContentResult FullBuild(Func<BuildEnvironmentCapture>? environment, BuildPurposeDeclaration? declaration = null)
        {
            var (plan, snapshot) = _world.Select(new[] { _a });
            return new BuildContentCoordinator(_adapter, environment: environment).Build(
                new BuildContentRequest(plan, snapshot, "env-set", _artifacts, declaration, null, BuildContentMode.Full));
        }

        // 呼ばれるたびに次の値を返し、最後の値を返し続ける。
        private static Func<BuildEnvironmentCapture> Sequence(params BuildEnvironmentCapture[] values)
        {
            var next = 0;
            return () => values[Math.Min(next++, values.Length - 1)];
        }

        private BuildEnvironmentCapture Changed(string name = "Assets/Game/Code.cs")
        {
            var original = File.ReadAllText(_tree.Full(name));
            _tree.Write(name, original + "// changed");
            var capture = _tree.Capture();
            _tree.Write(name, original);
            return capture;
        }

        private ContentTransportManifest Publish(BuildContentResult result, string name = "p") => JsonUtility.FromJson<ContentTransportManifest>(
            File.ReadAllText(Path.Combine(ContentTransportPublisher.Publish(result, Path.Combine(_published, name)), "transport.json")));

        private static ContentReportFile Outcome(BuildContentResult result) => JsonUtility.FromJson<ContentReportFile>(File.ReadAllText(result.OutcomePath));

        private static void ExpectDroppedWarning(string reason) =>
            LogAssert.Expect(LogType.Warning, new Regex("Published without the build environment record.*" + reason));

        private void AssertBuildsWithoutRecord(Func<BuildEnvironmentCapture> environment, string reason)
        {
            var result = FullBuild(environment);
            Assert.That(result.IsSuccess, Is.True, result.Summary);
            Assert.That(Outcome(result).environment.version, Is.Zero);
            Assert.That(Outcome(result).environmentUnavailable, Does.Contain(reason));
            ExpectDroppedWarning(reason);
            var manifest = Publish(result);
            Assert.That(manifest.environment.version, Is.Zero);
            Assert.That(manifest.sourceClosure.version, Is.EqualTo(1), "閉包の記録は巻き込まない");
            Assert.That(BuildEnvironmentRecord.Read(manifest).Value, Is.Null);
        }

        [Test]
        public void FullBuild_EnvironmentChangedDuringBuild_PublishesWithoutRecord()
            => AssertBuildsWithoutRecord(Sequence(_tree.Capture(), Changed()), "Script Assets/Game");

        [TestCase(true)]
        [TestCase(false)]
        public void FullBuild_EnvironmentUnreadable_StillSucceeds(bool before)
        {
            BuildEnvironmentCapture unreadable;
            using (new FileStream(_tree.Full("Assets/Game/Code.cs"), FileMode.Open, FileAccess.Read, FileShare.None)) unreadable = _tree.Capture();
            AssertBuildsWithoutRecord(before ? Sequence(unreadable, _tree.Capture()) : Sequence(_tree.Capture(), unreadable), "Assets/Game/Code.cs");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FullBuild_WhileScriptsAreNotCompiled_HasNoRecord(bool compiling)
        {
            _tree.IsCompiling = compiling;
            _tree.CompilationFailed = !compiling;
            AssertBuildsWithoutRecord(_tree.Capture, compiling ? "compiling" : "compilation failed");
        }

        [Test]
        public void Publish_ByAnotherUnityVersion_DropsRecord()
        {
            var result = FullBuild(_tree.Capture);
            var outcome = Outcome(result);
            Assert.That(outcome.environment.version, Is.EqualTo(BuildEnvironmentRecord.Version));
            outcome.unityVersion = "9999.0.0f1";
            File.WriteAllText(result.OutcomePath, JsonUtility.ToJson(outcome));
            ExpectDroppedWarning("9999.0.0f1");
            Assert.That(Publish(result).environment.version, Is.Zero);
        }

        [Test]
        public void OnlyFullBuilds_ReadTheEnvironment()
        {
            var calls = 0;
            BuildEnvironmentCapture Count() { calls++; return _tree.Capture(); }
            var (plan, snapshot) = _world.Select(new[] { _a });
            var incremental = new BuildContentCoordinator(_adapter, environment: Count).Build(
                new BuildContentRequest(plan, snapshot, "env-set", _artifacts, null, null, BuildContentMode.Incremental));
            Assert.That(incremental.IsSuccess, Is.True, incremental.Summary);
            Assert.That(calls, Is.Zero, "日常の build は環境を hash しない");
            Assert.That(FullBuild(Count).IsSuccess, Is.True);
            Assert.That(calls, Is.EqualTo(2), "build の前と後");
        }

        [Test]
        public async Task Manifest_WithRecord_Installs()
        {
            var result = FullBuild(_tree.Capture);
            var manifest = Publish(result);
            var read = BuildEnvironmentRecord.Read(manifest);
            Assert.That(read.Unavailable, Is.Null);
            Assert.That(BuildEnvironmentRecord.Differences(read.Value!, _tree.Value()), Is.Empty, "manifest から読んだ値は、build した project の値と等しい");
            Assert.That(manifest.environment.groups.Select(x => x.kind).Distinct(), Is.EquivalentTo(new[] { "script", "package", "setting" }));
            Assert.That(JsonUtility.ToJson(manifest.environment), Does.Not.Contain(Path.GetTempPath().Replace("\\", "\\\\")).And.Not.Contain("osm-env-"));

            var bytes = File.ReadAllBytes(Path.Combine(_published, "p", "transport.json"));
            var request = new ContentInstallRequest(ContentDeliveryFiles.Sha256(bytes), "env-set", result.Identity, BuildContentCoordinator.TargetName, 2, long.MaxValue);
            using var source = new LocalContentArtifactSource(Path.Combine(_published, "p"));
            var installer = new ContentInstaller(new ContentCacheStore(Path.Combine(_published, "cache")));
            Assert.That((await installer.InstallAsync(request, source, CancellationToken.None)).AlreadyInstalled, Is.False);
            // 2 回目は installed の manifest と file を検証し直して再利用する。
            Assert.That((await installer.InstallAsync(request, source, CancellationToken.None)).AlreadyInstalled, Is.True);
        }

        [Test]
        public void Manifest_WithoutRecord_ReadsAsMissing()
        {
            // 環境を取る関数を渡さない coordinator（今までの internal の入口）は、記録も理由も残さない。
            var result = FullBuild(null);
            Assert.That(Outcome(result).environmentUnavailable, Is.Empty);
            var manifest = Publish(result);
            Assert.That(manifest.environment.version, Is.Zero);
            Assert.That(BuildEnvironmentRecord.Read(manifest).Unavailable, Does.Contain("no build environment record"));

            // 欄そのものが無い旧い manifest も同じに読む。
            var json = JsonUtility.ToJson(manifest, false);
            var legacy = Regex.Replace(json, ",\"environment\":\\{[^}]*\\}", "");
            Assert.That(legacy, Does.Not.Contain("environment"));
            Assert.That(BuildEnvironmentRecord.Read(JsonUtility.FromJson<ContentTransportManifest>(legacy)).Unavailable, Does.Contain("no build environment record"));
        }

        // 計画が持つ環境の値を返す coordinator で、T を編集した上書きを build する。
        private BuildContentResult CheckedOverlayBuild(CheckedPlanScenario scenario, Func<BuildEnvironmentCapture, Func<BuildEnvironmentCapture>> environment)
        {
            scenario.World.Edit(scenario.T, "v2");
            return scenario.Build(scenario.Check().Plan!, environment(scenario.Tree.Capture()));
        }

        private static void AssertEnvironmentFailure(BuildContentResult result)
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Issues.Single().Code, Is.EqualTo(BuildContentIssueCode.EnvironmentChangedDuringBuild));
            Assert.That(result.ContentPath, Is.Null);
        }

        [TestCase("always", 0)]
        [TestCase("during", 1)]
        [TestCase("before", 0)]
        [TestCase("unavailableBefore", 0)]
        public void CheckedOverlayBuild_EnvironmentDiffersFromPlan_Fails(string when, int unityBuilds)
        {
            using var scenario = new CheckedPlanScenario();
            var changed = Changed();
            AssertEnvironmentFailure(CheckedOverlayBuild(scenario, planned => when switch
            {
                "always" => Sequence(changed),
                "during" => Sequence(planned, changed),
                "before" => Sequence(changed, planned),
                _ => Sequence(BuildEnvironmentCapture.Failed("unreadable"), planned),
            }));
            Assert.That(scenario.Adapter.Calls, Is.EqualTo(unityBuilds), "前の照合に落ちたら Unity を呼ばない");
        }

        [Test]
        public void CheckedOverlayBuild_EnvironmentUnavailableAfterBuild_Fails()
        {
            using var scenario = new CheckedPlanScenario();
            AssertEnvironmentFailure(CheckedOverlayBuild(scenario, planned => Sequence(planned, BuildEnvironmentCapture.Failed("unreadable"))));
            Assert.That(scenario.Adapter.Calls, Is.EqualTo(1));
        }

        [Test]
        public void CheckedOverlayBuild_SameEnvironment_Succeeds()
        {
            using var scenario = new CheckedPlanScenario();
            var result = CheckedOverlayBuild(scenario, planned => Sequence(planned));
            Assert.That(result.IsSuccess, Is.True, result.Summary);
        }

        private static BuildPurposeDeclaration Padded(int padding) => new("env-set", new[] { "A" }, new BuildRequest(Array.Empty<BuildTag>()),
            new BuildRepresentationSelection(new[] { "Full" }, BuildRepresentationMode.First),
            new Dictionary<string, string> { ["padding"] = new string('x', padding) });

        // 環境の欄が無かった時の manifest の形。欄は末尾に在る。
        private static string WithoutEnvironment(ContentTransportManifest manifest)
        {
            var json = JsonUtility.ToJson(manifest, true).Replace("\r\n", "\n");
            return Regex.Replace(json, ",\n    \"environment\": \\{.*\\z", "\n}", RegexOptions.Singleline);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ManifestAtLimitWithoutEnvironment_KeepsClosure(bool captured)
        {
            Func<BuildEnvironmentCapture>? environment = captured ? _tree.Capture : null;
            var probe = Publish(FullBuild(environment, Padded(1)), "probe");
            var size = new UTF8Encoding(false).GetByteCount(WithoutEnvironment(probe));

            var result = FullBuild(environment, Padded(ContentManifestValidation.MaxManifestBytes + 1 - size));
            if (captured) LogAssert.Expect(LogType.Warning, new Regex("build environment record exceeds the manifest limit"));
            var manifest = Publish(result);
            var written = File.ReadAllText(Path.Combine(_published, "p", "transport.json"));
            Assert.That(new UTF8Encoding(false).GetByteCount(written), Is.EqualTo(ContentManifestValidation.MaxManifestBytes), "欄の無い形で上限ちょうど");
            Assert.That(written, Is.EqualTo(WithoutEnvironment(manifest)));
            Assert.That(manifest.sourceClosure.version, Is.EqualTo(1));
        }

        [TestCase("\"com.x\": { \"source\": \"registry\" }")]
        [TestCase("\"com.x\": { \"source\": \"registry\", \"version\": 1 }")]
        [TestCase("\"com.x\": { \"version\": \"1.0.0\" }")]
        [TestCase("\"com.x\": { \"source\": \"git\", \"version\": \"https://example.invalid/x.git\" }")]
        [TestCase("\" \": { \"source\": \"registry\", \"version\": \"1.0.0\" }")]
        public void MalformedPackage_IsUnavailableAndPublishesWithoutRecord(string package)
        {
            _tree.WriteLock(package);
            Assert.That(_tree.Capture().Value, Is.Null);
            AssertBuildsWithoutRecord(_tree.Capture, BuildEnvironmentTree.Lock);
        }

        [Test]
        public void MalformedPackage_BlocksCheckedPlan()
        {
            using var scenario = new CheckedPlanScenario();
            scenario.Tree.WriteLock("\"com.x\": { \"source\": \"registry\" }");
            var check = scenario.Check();
            Assert.That(check.Blockers.Single(), Does.Contain(BuildEnvironmentTree.Lock));
            Assert.That(check.Plan, Is.Null);
        }

        // 記録なし・閉包だけ・両方、の 3 つの大きさの間に上限（4 MiB）が来るよう、宣言の値で埋める。
        [TestCase(true)]
        [TestCase(false)]
        public void OversizedManifest_DropsEnvironmentBeforeClosure(bool closureFits)
        {
            var probe = Publish(FullBuild(_tree.Capture, Padded(1)), "probe");
            int Size() => new UTF8Encoding(false).GetByteCount(JsonUtility.ToJson(probe, true));
            var both = Size();
            probe.environment = new ContentBuildEnvironment();
            var closureOnly = Size();
            probe.sourceClosure = new ContentSourceClosure();
            var neither = Size();
            Assert.That(both - closureOnly, Is.GreaterThan(200));
            Assert.That(closureOnly - neither, Is.GreaterThan(200));
            const int limit = ContentManifestValidation.MaxManifestBytes;
            var padding = limit + 1 - (closureFits ? (both + closureOnly) / 2 : (closureOnly + neither) / 2);

            var result = FullBuild(_tree.Capture, Padded(padding));
            LogAssert.Expect(LogType.Warning, new Regex("build environment record exceeds the manifest limit"));
            if (!closureFits) LogAssert.Expect(LogType.Warning, new Regex("source closure record exceeds the manifest limit"));
            var manifest = Publish(result);
            Assert.That(manifest.environment.version, Is.Zero);
            Assert.That(manifest.sourceClosure.version, Is.EqualTo(closureFits ? 1 : 0));
        }
    }
}
