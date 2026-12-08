#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using Unity.Loading;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Spikes.ShaderUnits
{
    /// <summary>
    /// build の process（HANDOFF D-2・D-4）。fixture の Scene を root にした 3 つの directory（UP: ScenePlain、UE: SceneEmit、
    /// UA: 両方）を、製品の adapter と同じ引数に <see cref="BuildContentOptions.CleanBuildCache"/> だけを足して
    /// <see cref="BuildPipeline.BuildContentDirectory"/> で別々に build する。build ごとに Lit の variant を記録し、
    /// ContentLayout.json を BuildManifestHash で対にして写し、出力の全 file の一覧を record に書く。
    /// <para>
    /// root は製品の <see cref="BuildContentRoot"/>（entry は Scene の LoadableSceneId）。BuildContentDirectory は root を asset の path でしか
    /// 受けないので、root は build の間だけ <see cref="TempFolder"/> に置き、finally で消す（S4-4b-0 と製品の adapter と同じ。HANDOFF §6 の
    /// B 適応）。fixture の asset は変えない。前後の git status が違えば harness の失敗にする（I1）。
    /// </para>
    /// 通常の回帰に混ぜないので [Explicit]。test が失敗するのは build の失敗と harness の失敗（後始末・record・git status）の時で、
    /// driver はその時 round を呼ばない。
    /// </summary>
    public sealed class ShaderUnitBuilds
    {
        internal const string FixtureFolder = "Assets/OneStarMaker/Tests/Editor/Spikes/ShaderUnits/Fixture";
        internal const string ScenePlain = "ScenePlain", SceneEmit = "SceneEmit";
        internal const string TempFolder = "Assets/OsmSpikeShaderRoots";
        internal const string Target = "StandaloneWindows64-Player";
        // 製品の build と同じく追加の define は渡さない（S4-4a の実測: UNITY_INCLUDE_TESTS を渡すと build が失敗した）。
        private static readonly string[] ScriptingDefines = { };

        internal static string ScenePath(string scene) => FixtureFolder + "/" + scene + ".unity";
        internal static string Identity(string unit) => "s44b9-" + unit;

        internal static string[] RootScenes(string unit) => unit switch
        {
            ShaderUnitRun.UP => new[] { ScenePlain },
            ShaderUnitRun.UE => new[] { SceneEmit },
            ShaderUnitRun.UA => new[] { ScenePlain, SceneEmit },
            _ => throw new ArgumentException(unit),
        };

        [Test, Explicit, Timeout(3600000)]
        public void Build()
        {
            var run = ShaderUnitRun.Open("build");
            run.WriteScope();
            var problems = new List<string>();
            var built = 0;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
            {
                run.Write("build-abort", ("reason", "the active build target is not the StandaloneWindows64 Player"));
                Assert.Fail("The spike requires the active StandaloneWindows64 Player target.");
            }
            // 前の run の残りの root があれば、自分が作った物と区別できないので消さずに止める。
            if (AssetDatabase.IsValidFolder(TempFolder) || Directory.Exists(Path.Combine(ShaderUnitRun.RepoRoot, "unity", TempFolder)))
            {
                run.Write("build-abort", ("reason", "the temporary root folder already exists"), ("folder", TempFolder));
                Assert.Fail("Temporary root folder already exists: " + TempFolder);
            }
            var gitBeforeRead = ShaderUnitGit.Read("status --porcelain", out var gitBefore);
            run.Write("process-start", ("gitStatus", gitBefore), ("gitRead", gitBeforeRead), ("fixture", FixtureMaterials()));
            var log = ShaderUnitLog.Start(run);
            try
            {
                AssetDatabase.CreateFolder("Assets", Path.GetFileName(TempFolder));
                foreach (var unit in ShaderUnitRun.Units)
                {
                    if (BuildUnit(run, unit, problems)) built++;
                }
            }
            catch (Exception ex)
            {
                problems.Add("build process failed: " + ex.GetType().Name + ": " + ex.Message);
                run.Write("build-process-exception", ("error", ex.ToString()));
            }
            finally
            {
                try { if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder); }
                catch (Exception ex) { problems.Add("temporary root folder delete failed: " + ex.Message); }
                if (AssetDatabase.IsValidFolder(TempFolder)) problems.Add("temporary root folder remains");
                var gitAfterRead = ShaderUnitGit.Read("status --porcelain", out var gitAfter);
                // 取得に失敗した git status は前後が同じ失敗の文字列になりうるので、一致として読まない。
                if (!gitBeforeRead || !gitAfterRead) problems.Add("git status could not be read");
                else if (gitAfter != gitBefore) problems.Add("git status changed during the build process");
                log.Stop();
                run.Write("process-end", ("built", built), ("gitStatus", gitAfter), ("problems", problems.Cast<object?>().ToList()));
            }
            Assert.That(problems, Is.Empty, string.Join("; ", problems));
            Assert.That(built, Is.EqualTo(ShaderUnitRun.Units.Length));
        }

        // fixture の material の保存された keyword と flags（AC-1 の補助。判断担当は checkout の .mat を読む）。
        private static List<object?> FixtureMaterials() => new[] { "MatPlain", "MatEmit" }.Select(name =>
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(FixtureFolder + "/" + name + ".mat");
            return (object?)new Dictionary<string, object?>
            {
                ["name"] = name, ["found"] = m != null,
                ["shader"] = m != null && m.shader != null ? m.shader.name : "",
                ["keywords"] = m != null ? m.shaderKeywords.Cast<object?>().ToList() : new List<object?>(),
                ["globalIlluminationFlags"] = m != null ? (int)m.globalIlluminationFlags : -1,
            };
        }).ToList();

        private static bool BuildUnit(ShaderUnitRun run, string unit, List<string> problems)
        {
            var entries = new List<BuildContentEntry>();
            foreach (var scene in RootScenes(unit))
            {
                var path = ScenePath(scene);
                entries.Add(new BuildContentEntry(scene, path, "", LoadableSceneIdEditorUtility.CreateLoadableSceneId(path)));
            }
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            root.Initialize(Identity(unit), Target, entries);
            var rootPath = TempFolder + "/Root_" + unit + ".asset";
            AssetDatabase.CreateAsset(root, rootPath);
            AssetDatabase.SaveAssets();

            var output = ShaderUnitRun.Output(run.Root, unit);
            Directory.CreateDirectory(output);
            var history = Path.Combine(ShaderUnitRun.RepoRoot, "unity", "Library", "BuildHistory");
            var known = Directory.Exists(history) ? new HashSet<string>(Directory.GetDirectories(history)) : new HashSet<string>();
            var variants = Path.Combine(run.Root, "variants", unit + ".jsonl");
            var watch = Stopwatch.StartNew();
            run.Write("build-start", ("unit", unit), ("root", rootPath), ("scenes", RootScenes(unit).Cast<object?>().ToList()), ("output", output),
                ("options", "CleanBuildCache, Uncompressed"), ("extraScriptingDefines", ScriptingDefines.Cast<object?>().ToList()));
            BuildReport? report;
            (int lit, int other, int errors) calls;
            ShaderVariantRecorder.Begin(variants);
            try
            {
                report = BuildPipeline.BuildContentDirectory(new BuildContentDirectoryParameters
                {
                    outputPath = output, rootAssetPaths = new[] { rootPath }, name = Identity(unit),
                    compression = BuildCompression.Uncompressed, options = BuildContentOptions.CleanBuildCache, extraScriptingDefines = ScriptingDefines,
                });
            }
            finally { calls = ShaderVariantRecorder.End(); }
            // BuildReport は UnityEngine.Object なので == null で判定する。
            var result = report == null ? "no report" : report.summary.result.ToString();
            run.Write("build-end", ("unit", unit), ("result", result), ("elapsedMs", watch.ElapsedMilliseconds),
                ("variantRecord", variants), ("litCallbacks", calls.lit), ("otherCallbacks", calls.other), ("recordErrors", calls.errors));
            if (result != BuildResult.Succeeded.ToString()) { problems.Add("build " + unit + " failed: " + result); return false; }

            var pointerPath = Path.Combine(output, "BuildManifestHash.txt");
            var pointer = File.Exists(pointerPath) ? Clean(File.ReadAllText(pointerPath)) : "";
            var created = Directory.Exists(history) ? Directory.GetDirectories(history).Where(x => !known.Contains(x)).ToList() : new List<string>();
            var matched = created.Select(x => Path.Combine(x, "ContentLayout.json")).Where(File.Exists)
                .Where(x => Clean(JsonUtility.FromJson<LayoutHash>(File.ReadAllText(x)).BuildManifestHash) == pointer && pointer.Length != 0).ToList();
            string? copied = null;
            if (matched.Count == 1)
            {
                copied = Path.Combine(run.Root, "layouts", unit, "ContentLayout.json");
                Directory.CreateDirectory(Path.GetDirectoryName(copied)!);
                File.Copy(matched[0], copied, false);
            }
            run.Write("layout", ("unit", unit), ("buildManifestHash", pointer), ("createdHistory", created.Cast<object?>().ToList()),
                ("matched", matched.Cast<object?>().ToList()), ("copy", copied));
            run.Write("inventory", ("unit", unit), ("files", ShaderUnitRun.Inventory(output)));
            if (copied == null) problems.Add("layout of " + unit + " cannot be matched (" + matched.Count + ")");
            return copied != null;
        }

        // 改行と BOM を除いて比べる（HANDOFF D-0）。
        private static string Clean(string? value) => (value ?? "").Trim().Trim('﻿').Trim();

        [Serializable]
        private sealed class LayoutHash
        {
            public string BuildManifestHash = "";
        }
    }
}
