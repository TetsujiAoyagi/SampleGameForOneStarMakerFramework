#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.BuildStandalone
{
    /// <summary>
    /// 提供する checkout と利用する checkout の間で、検査つきの計画を通す実機の case。driver（tools/standalone-b-shared-base.ps1）が、
    /// 利用の側の編集を patch で当て、1 case ずつ別の Unity process で走らせる。全 case で同じ外部 root（環境変数 STANDALONE_B_ROOT）の下に、
    /// 取得元（o）・cache（c）・case ごとの出力先（out/&lt;case&gt;）・record（rec/&lt;case&gt;.&lt;段&gt;.json）を置く。
    /// record は、期待を確かめる前に書く。fixture の file はこの class も他の test も書き換えない。
    /// </summary>
    [Explicit]
    public sealed class BuildStandaloneSharedBaseCases
    {
        private const string Fixture = "Assets/OneStarMaker/Tests/Editor/BuildStandalone/Fixture";
        private const string Texture = Fixture + "/T.png";
        private const string EditedScriptGroup = "Assets/OneStarMaker/Scripts/Runtime";
        private readonly BuildStandaloneSharedBaseHost _host = new(Fixture);
        private string _root = "";
        private ContentInstallResult _install = null!;

        private string Origin => Path.Combine(_root, "o");

        [SetUp]
        public void SetUp()
        {
            _root = Environment.GetEnvironmentVariable("STANDALONE_B_ROOT") ?? "";
            if (_root.Length == 0) Assert.Ignore("STANDALONE_B_ROOT is not set; this case runs only from tools/standalone-b-shared-base.ps1.");
            if (!Path.IsPathRooted(_root)) throw new InvalidOperationException("STANDALONE_B_ROOT must be an absolute path: " + _root);
            BuildStandaloneSharedBaseHost.RequireTarget();
        }

        [Test]
        [Timeout(1800000)]
        public void Provide()
        {
            Begin("provide");
            var shared = _host.BuildShared(Output("provide"));
            Assert.That(shared.IsSuccess, Is.True, shared.Summary);
            var manifest = BuildStandaloneSharedBaseHost.Publish(shared, Origin);
            var settings = manifest.environment.groups.Where(x => x.kind == "setting").Select(x => x.name).ToArray();
            var record = new ProvideRecord
            {
                revision = manifest.revision,
                sourceClosureVersion = manifest.sourceClosure.version,
                environmentVersion = manifest.environment.version,
                environmentKinds = manifest.environment.groups.Select(x => x.kind).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                environmentGroups = manifest.environment.groups.Length,
                referencedSettingAssets = ReferencedSettingAssets(),
                recordedSettings = settings,
            };
            Write("provide", record);
            Assert.That(record.sourceClosureVersion, Is.EqualTo(1));
            Assert.That(record.environmentVersion, Is.EqualTo(1));
            Assert.That(record.environmentKinds, Is.EqualTo(new[] { "package", "script", "setting" }));
            Assert.That(record.referencedSettingAssets, Is.Not.Empty);
            Assert.That(record.referencedSettingAssets, Is.SubsetOf(settings));
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator NoEdit()
        {
            Begin("no-edit");
            yield return Acquire();
            var check = Check("no-edit", "checked");
            AssertDifferences(check);
            Assert.That(check.Plan!.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
            Assert.That(Builds("no-edit"), Is.Zero);
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Edit()
        {
            Begin("edit");
            yield return Acquire();
            var check = Check("edit", "checked");
            AssertDifferences(check);
            Assert.That(check.Plan!.Edits.Select(x => x.Path), Is.EqualTo(new[] { Texture }));
            AssertOverlayOfAAndB(check.Plan);
            Assert.That(check.Plan.GetReusableResult(), Is.Null);
            var overlay = Build("edit", check.Plan);

            var again = Check("edit", "again");
            AssertDifferences(again);
            Assert.That(again.Plan!.GetReusableResult()?.Identity, Is.EqualTo(overlay.Identity));
            Assert.That(Builds("edit"), Is.EqualTo(1));
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator ScriptOnly()
        {
            Begin("script-only");
            yield return Acquire();
            var stopped = Check("script-only", "stopped");
            AssertDifferences(stopped, "Script " + EditedScriptGroup);
            Assert.That(stopped.Plan, Is.Null);

            var accepted = Check("script-only", "accepted", stopped.Differences);
            Assert.That(accepted.Plan, Is.Not.Null);
            Assert.That(accepted.Plan!.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
            Assert.That(accepted.Plan.OverlayRoots, Is.Empty);
            Assert.That(accepted.Plan.AcceptedDifferences, Is.EqualTo(stopped.Differences));
            Assert.That(Builds("script-only"), Is.Zero);
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Delete()
        {
            Begin("delete");
            yield return Acquire();
            var stopped = Check("delete", "stopped");
            AssertDifferences(stopped, "MissingAsset " + Texture);
            Assert.That(stopped.Plan, Is.Null);

            var accepted = Check("delete", "accepted", stopped.Differences);
            Assert.That(accepted.Plan, Is.Not.Null);
            AssertOverlayOfAAndB(accepted.Plan!);
            var overlay = Build("delete", accepted.Plan!);
            Assert.That(Builds("delete"), Is.EqualTo(1));
            var preflight = JsonUtility.FromJson<Preflight>(File.ReadAllText(overlay.PreflightPath));
            Assert.That(preflight.overlayAcceptedDifferences.Select(x => x.kind + " " + x.target), Is.EqualTo(new[] { "MissingAsset " + Texture }));
        }

        // 同じ run でもう一度走らせた case が、前の試行の出力と record を読まないようにする。
        private void Begin(string name)
        {
            if (Directory.Exists(Output(name))) Directory.Delete(Output(name), true);
            var records = Path.Combine(_root, "rec");
            Directory.CreateDirectory(records);
            foreach (var path in Directory.GetFiles(records, name + ".*")) File.Delete(path);
        }

        private IEnumerator Acquire()
        {
            var acquisition = BuildStandaloneSharedBaseHost.AcquireAsync(Origin, Path.Combine(_root, "c"));
            yield return new WaitUntil(() => acquisition.IsCompleted);
            var acquired = acquisition.GetAwaiter().GetResult();
            Assert.That(acquired.Install, Is.Not.Null, acquired.State + " " + acquired.Reason);
            _install = acquired.Install!;
        }

        private string Output(string name) => Path.Combine(_root, "out", name);
        private int Builds(string name) => BuildStandaloneSharedBaseHost.Builds(Output(name));

        private ContentOverlayCheckedPlan Check(string name, string step, IEnumerable<ContentOverlayDifference>? accepted = null)
        {
            var check = _host.Check(_install, Output(name), accepted);
            var plan = check.Plan;
            Write(name + "." + step, new CheckRecord
            {
                baseRevision = _install.Revision,
                blockers = check.Blockers.ToArray(),
                differences = check.Differences.Select(DifferenceRecord.Of).ToArray(),
                messages = check.Differences.Select(x => x.ToString()).ToArray(),
                hasPlan = plan != null,
                state = plan?.State.ToString() ?? "",
                edits = plan?.Edits.Select(x => x.Kind + " " + x.Path).ToArray() ?? Array.Empty<string>(),
                overlayRoots = plan?.OverlayRoots.Select(x => x.Root.LogicalKey).ToArray() ?? Array.Empty<string>(),
                unbuildable = plan?.Unbuildable.Select(x => x.Root.LogicalKey).ToArray() ?? Array.Empty<string>(),
                acceptedDifferences = plan?.AcceptedDifferences.Select(DifferenceRecord.Of).ToArray() ?? Array.Empty<DifferenceRecord>(),
                // 前回の上書きを尋ねてよいのは、build の要る計画だけ（他の状態では例外）。
                reusableIdentity = plan?.State == ContentOverlayPlanState.BuildRequired ? plan.GetReusableResult()?.Identity ?? "" : "",
                builds = Builds(name),
            });
            return check;
        }

        private BuildContentResult Build(string name, ContentOverlayPlan plan)
        {
            var result = new BuildContentCoordinator().Build(new BuildContentRequest(plan));
            Write(name + ".build", new BuildRecord
            {
                success = result.IsSuccess, summary = result.Summary, identity = result.Identity, builds = Builds(name),
                preflight = File.Exists(result.PreflightPath) ? File.ReadAllText(result.PreflightPath) : "",
            });
            Assert.That(result.IsSuccess, Is.True, result.Summary);
            return result;
        }

        private static void AssertDifferences(ContentOverlayCheckedPlan check, params string[] expected)
        {
            Assert.That(check.Blockers, Is.Empty);
            Assert.That(check.Differences.Select(x => x.Kind + " " + x.Target), Is.EqualTo(expected));
        }

        private static void AssertOverlayOfAAndB(ContentOverlayPlan plan)
        {
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
            Assert.That(plan.OverlayRoots.Select(x => x.Root.LogicalKey), Is.EqualTo(new[] { "A", "B" }));
        }

        // 描画と品質の設定の file が GUID で指す、Assets/ の下の asset。製品の読み方を通さずに、file の文字から引く。
        private static string[] ReferencedSettingAssets() => new[] { "ProjectSettings/GraphicsSettings.asset", "ProjectSettings/QualitySettings.asset" }
            .SelectMany(x => Regex.Matches(File.ReadAllText(x), "guid: ([0-9a-f]{32})").Cast<Match>())
            .Select(x => AssetDatabase.GUIDToAssetPath(x.Groups[1].Value))
            .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal)).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();

        private void Write(string name, object record)
        {
            File.WriteAllText(Path.Combine(_root, "rec", name + ".json"), JsonUtility.ToJson(record, true));
        }

        [Serializable]
        private sealed class ProvideRecord
        {
            public string revision = "";
            public int sourceClosureVersion;
            public int environmentVersion;
            public string[] environmentKinds = Array.Empty<string>();
            public int environmentGroups;
            public string[] referencedSettingAssets = Array.Empty<string>();
            public string[] recordedSettings = Array.Empty<string>();
        }

        [Serializable]
        private sealed class CheckRecord
        {
            public string baseRevision = "";
            public string[] blockers = Array.Empty<string>();
            public DifferenceRecord[] differences = Array.Empty<DifferenceRecord>();
            public string[] messages = Array.Empty<string>();
            public bool hasPlan;
            public string state = "";
            public string[] edits = Array.Empty<string>();
            public string[] overlayRoots = Array.Empty<string>();
            public string[] unbuildable = Array.Empty<string>();
            public DifferenceRecord[] acceptedDifferences = Array.Empty<DifferenceRecord>();
            public string reusableIdentity = "";
            public int builds;
        }

        [Serializable]
        private sealed class DifferenceRecord
        {
            public string kind = "";
            public string target = "";
            public string sharedValue = "";
            public string localValue = "";
            internal static DifferenceRecord Of(ContentOverlayDifference x) => new()
            {
                kind = x.Kind.ToString(), target = x.Target, sharedValue = x.SharedValue ?? "", localValue = x.LocalValue ?? "",
            };
        }

        [Serializable]
        private sealed class BuildRecord
        {
            public bool success;
            public string summary = "";
            public string identity = "";
            public int builds;
            public string preflight = "";
        }

        // 上書きの preflight の、認めた違いの欄だけを読む形。
        [Serializable]
        private sealed class Preflight
        {
            public DifferenceRecord[] overlayAcceptedDifferences = Array.Empty<DifferenceRecord>();
        }
    }
}
