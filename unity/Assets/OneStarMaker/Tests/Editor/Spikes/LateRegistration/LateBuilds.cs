#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using Unity.Loading;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TestTools;
using E = OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateExpected;

namespace OneStarMaker.Tests.Editor.Spikes.LateRegistration
{
    /// <summary>
    /// 第 1 process（HANDOFF AC1）。fixture を v1 で作って A を build し、source を v2 に変えて B（SceneEdit・EditedTex・SceneLate）を build し、
    /// 両方の出力の全 file の名前・size・sha256 と ContentLayout.json の写しを残し、P1〜P3・P5 の材料（first-facts）を record に書き、
    /// fixture を消して終わる。通常の回帰に混ぜないので [Explicit]。test が失敗するのは harness 自身の失敗（後始末・record）の時だけで、
    /// build の失敗や帰属の不一致は record の行（未判定の材料）にする。前提の判定は LateVerdict の純粋な関数（LatePreconditions）が決める。
    /// 製品への依存は BuildContentRoot（無改変）だけで、build は BuildPipeline.BuildContentDirectory を直接呼ぶ（a304963b と同じ）。
    /// </summary>
    public sealed class LateBuilds
    {
        public static readonly string[] Directories = { E.A, E.B };

        // 製品の build と同じく追加の define は渡さない。probe は test 制約の無い asmdef にあり、define 無しで player の script の
        // compile に入る（UNITY_INCLUDE_TESTS を渡すと package の test 用 code だけが compile されて build が失敗した。実測の事実 :314）。
        private static readonly string[] ScriptingDefines = { };

        [Test, Explicit, Timeout(3600000)]
        public void FirstProcess()
        {
            var run = LateRun.CreateFirst();
            run.WriteScope();
            var facts = new JsonObject { ["runId"] = run.RunId, ["head"] = run.Head };
            var problems = new List<string>();
            var care = LateAftercare.Begin(run);
            Exception? harness = null;
            // build が出す Error の log を test framework が test の失敗にしないよう、log を失敗にせず全件を record に書き、finally で戻す。
            var log = LateLog.Start(run);
            try
            {
                var fixture = new LateFixture();
                fixture.CreateV1();
                var built = new Dictionary<string, (LayoutDocument layout, OutputFile[] files)>();
                var a = Build(run, E.A, CreateRoot(fixture, E.A), problems);
                if (a != null) built[E.A] = a.Value;
                log.Flush("build-" + E.A);
                fixture.ApplyV2();
                run.Write("source-v2", ("editedTexGuid", LateFixture.FixedGuid(LateFixture.EditedTex)), ("sceneEditGuid", LateFixture.FixedGuid(LateFixture.SceneEdit)),
                    ("sceneLateGuid", LateFixture.FixedGuid(LateFixture.SceneLate)));
                var b = Build(run, E.B, CreateRoot(fixture, E.B), problems);
                if (b != null) built[E.B] = b.Value;
                log.Flush("build-" + E.B);
                facts["buildsSucceeded"] = built.Count == Directories.Length;
                if (built.Count == Directories.Length) Attribute(run, facts, built);
            }
            catch (Exception ex)
            {
                problems.Add("first process failed: " + ex.GetType().Name + ": " + ex.Message);
                run.Write("first-abort", ("error", ex.ToString()));
            }
            finally
            {
                try { LateAftercare.End(run, care, problems, true); }
                catch (Exception ex) { harness = ex; }
                log.Stop("after-builds");
                facts["problems"] = problems;
                File.WriteAllText(run.FirstFactsPath, LateJson.Write(facts));
                var pre = LatePreconditions.Check(facts);
                run.Write("first-facts", ("facts", facts));
                run.Write("preconditions", ("hold", pre.Count == 0), ("reasons", pre));
                run.Write("process-end", ("problems", problems));
            }
            Assert.That(harness, Is.Null, "first process aftercare failed: " + harness);
            Assert.That(problems.Where(x => x.StartsWith("fixture", StringComparison.Ordinal) || x.StartsWith("git status", StringComparison.Ordinal) || x.StartsWith("settings", StringComparison.Ordinal)), Is.Empty,
                "the first process left changes behind: " + string.Join("; ", problems));
            Assert.That(File.Exists(run.RecordPath), Is.True, "record was not written");
        }

        internal static string Output(string root, string directory) => Path.Combine(root, "out", directory);

        // root は製品の BuildContentRoot を無改変で使う。Scene は LoadableSceneId（製品と同じく path から作る）、Object は Loadable<Object>。
        // logical key は物の名前で、両方の root で同じにする（HANDOFF §2.1.1 の root の entry）。
        private static string CreateRoot(LateFixture fixture, string d)
        {
            var entries = new List<BuildContentEntry>();
            foreach (var item in E.RootEntries(d))
            {
                var path = LateFixture.PathOf(item);
                if (E.IsScene(item)) entries.Add(new BuildContentEntry(item, path, "", LoadableSceneIdEditorUtility.CreateLoadableSceneId(path)));
                else
                {
                    var asset = AssetDatabase.LoadMainAssetAtPath(path);
                    if (asset == null) throw new InvalidOperationException("missing " + path);
                    entries.Add(new BuildContentEntry(item, path, "", new Loadable<UnityEngine.Object>(LoadableObjectIdEditorUtility.CreateLoadableObjectId(asset))));
                }
            }
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            root.Initialize(E.BuildName(d), "StandaloneWindows64-Player", entries);
            return fixture.AddRoot(d, root);
        }

        // build の失敗は record に残して null を返す（未判定の材料）。layout は BuildHistory の増分から BuildManifestHash で対応づける（a304963b と同じ）。
        private static (LayoutDocument, OutputFile[])? Build(LateRun run, string d, string rootPath, List<string> problems)
        {
            var output = Output(run.Root, d);
            Directory.CreateDirectory(output);
            var history = Path.Combine(LateRun.RepoRoot, "unity", "Library", "BuildHistory");
            var known = Directory.Exists(history) ? new HashSet<string>(Directory.GetDirectories(history)) : new HashSet<string>();
            var watch = Stopwatch.StartNew();
            run.Write("build-start", ("directory", d), ("root", rootPath));
            var report = BuildPipeline.BuildContentDirectory(new BuildContentDirectoryParameters
            {
                outputPath = output, rootAssetPaths = new[] { rootPath }, name = E.BuildName(d),
                compression = BuildCompression.Uncompressed, options = BuildContentOptions.None, extraScriptingDefines = ScriptingDefines,
            });
            // BuildReport は UnityEngine.Object なので == null で判定する。
            var result = report == null ? "no report" : report.summary.result.ToString();
            run.Write("build-end", ("directory", d), ("result", result), ("elapsedMs", watch.ElapsedMilliseconds), ("options", "None, Uncompressed"),
                ("extraScriptingDefines", ScriptingDefines), ("root", rootPath), ("output", output));
            if (result != BuildResult.Succeeded.ToString()) { problems.Add("build " + d + " failed: " + result); return null; }

            var pointer = File.ReadAllText(Path.Combine(output, "BuildManifestHash.txt")).Trim();
            var added = Directory.GetDirectories(history).Where(x => !known.Contains(x)).Select(x => Path.Combine(x, "ContentLayout.json"))
                .Where(File.Exists).Where(x => JsonUtility.FromJson<LayoutDocument>(File.ReadAllText(x)).BuildManifestHash == pointer).ToArray();
            if (added.Length != 1) { problems.Add("layout of " + d + " cannot be matched (" + added.Length + ")"); return null; }
            var copy = Path.Combine(run.Root, "layouts", d);
            Directory.CreateDirectory(copy);
            File.Copy(added[0], Path.Combine(copy, "ContentLayout.json"), true);
            var files = Inventory(output);
            run.Write("inventory", ("directory", d), ("files", files.Select(x => x.Name + " " + x.Size + " " + x.Sha256).ToList()), ("digest", Digest(files)));
            return (JsonUtility.FromJson<LayoutDocument>(File.ReadAllText(added[0])), files);
        }

        internal static OutputFile[] Inventory(string output) =>
            Directory.GetFiles(output).OrderBy(x => x, StringComparer.Ordinal).Select(x => new OutputFile
                { Name = Path.GetFileName(x), Size = new FileInfo(x).Length, Sha256 = E.Sha256(File.ReadAllBytes(x)) })
                .Concat(Directory.GetDirectories(output).OrderBy(x => x, StringComparer.Ordinal).Select(x => new OutputFile { Name = "directory:" + Path.GetFileName(x) })).ToArray();

        // 棚卸しの digest: file の名前と sha256 の一覧の sha256。round の開始時に取り直して照合する（HANDOFF AC7）。
        internal static string Digest(OutputFile[] files) =>
            E.Sha256(Encoding.UTF8.GetBytes(string.Concat(files.OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => x.Name + " " + x.Sha256 + "\n"))));

        internal static List<string> Digests(string root) => Directories.Select(d => d + "=" + Digest(Inventory(Output(root, d)))).ToList();

        private static void Attribute(LateRun run, JsonObject facts, Dictionary<string, (LayoutDocument layout, OutputFile[] files)> built)
        {
            facts["digests"] = Directories.Select(d => d + "=" + Digest(built[d].files)).ToList();
            // P1: MonoScript をまとめた file。BuildContentRoot の script を含む serialized file として引く（どの build も使う script）。
            var probeRoot = ScriptableObject.CreateInstance<BuildContentRoot>();
            var rootScript = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(probeRoot));
            UnityEngine.Object.DestroyImmediate(probeRoot);
            var scriptFact = new JsonObject();
            foreach (var d in Directories)
            {
                var (layout, files) = built[d];
                var candidates = layout.SerializedFiles.Where(x => !x.IsBuiltIn && x.SourceAssets.Contains(rootScript)).ToArray();
                var file = candidates.Length == 1 ? files.FirstOrDefault(x => Stem(x.Name) == candidates[0].ContentHash) : null;
                var sources = new List<string>();
                if (file != null)
                {
                    Set(scriptFact, d, candidates[0].ID, file);
                    // 一覧の path は、probe の script の .meta の GUID から引いた path と照合する（file 名では引かない。HANDOFF AC1 の P1）。
                    foreach (var probe in LateFixture.ProbeGuids)
                        if (candidates[0].SourceAssets.Contains(AssetDatabase.GUIDToAssetPath(probe.Value))) sources.Add(probe.Key);
                }
                facts["scriptSources" + d] = sources;
                run.Write("script-file", ("directory", d), ("rootScript", rootScript), ("candidates", candidates.Length), ("id", candidates.FirstOrDefault()?.ID),
                    ("file", file?.Name), ("sha256", file?.Sha256), ("sourceAssets", candidates.FirstOrDefault()?.SourceAssets), ("probes", sources),
                    ("probePaths", LateFixture.ProbeGuids.Select(x => x.Key + "=" + AssetDatabase.GUIDToAssetPath(x.Value)).ToList()));
            }
            Complete(scriptFact);
            facts["scriptFile"] = scriptFact;

            // P2・P3・P5: 帰属は固定 GUID で引く（Scene は LoadableSceneIds の GUID、他は GUID から path、root の entry は GUID と LFID も）。
            var fileFacts = new List<object?>();
            foreach (var item in new[] { E.SceneEdit, E.EditedTex, E.SharedTex, E.SharedMat, E.SharedShader, E.EditedMat, E.SceneLate })
            {
                var path = LateFixture.PathOf(item);
                var fact = new JsonObject { ["item"] = item };
                foreach (var d in Directories)
                {
                    var (layout, files) = built[d];
                    var sf = Attribute(layout, path, out var detail);
                    var file = sf == null ? null : files.FirstOrDefault(x => Stem(x.Name) == sf.ContentHash);
                    if (sf != null && file != null) Set(fact, d, sf.ID, file);
                    run.Write("attribution", ("directory", d), ("item", item), ("path", path), ("guid", LateFixture.FixedGuid(path)),
                        ("id", sf?.ID), ("file", file?.Name), ("sha256", file?.Sha256), ("detail", detail));
                }
                Complete(fact);
                fileFacts.Add(fact);
            }
            facts["files"] = fileFacts;
            // P5: A の layout の source に SceneLate が無い（path でも GUID の Scene の id でも）。
            var la = built[E.A].layout;
            var lateGuid = LateFixture.FixedGuid(LateFixture.SceneLate);
            facts["sceneLateInLayoutA"] = la.SerializedFiles.Any(x => x.SourceAssets.Contains(LateFixture.SceneLate)) || la.LoadableSceneIds.Any(x => x.GUID == lateGuid);
            // 観測（判定に使わない）: 両方にある同じ id で中身が違う file を全件、source asset 付きで。
            var lb = built[E.B].layout;
            foreach (var sa in la.SerializedFiles.Where(x => x.ContentHash.Length != 0))
            {
                var sb = lb.SerializedFiles.FirstOrDefault(x => x.ID == sa.ID);
                if (sb == null || sb.ContentHash == sa.ContentHash) continue;
                run.Write("observe-differed-id", ("id", sa.ID), ("sourcesA", sa.SourceAssets), ("sourcesB", sb.SourceAssets));
            }
        }

        private static void Set(JsonObject fact, string d, string id, OutputFile file)
        {
            fact["found" + d] = true; fact["id" + d] = id; fact["name" + d] = file.Name; fact["sha" + d] = file.Sha256;
        }

        // 見つからなかった側は found が false（欄を欠かさない。判定は欠けた値を肯定に読まない）。
        private static void Complete(JsonObject fact)
        {
            foreach (var d in Directories)
                if (!fact.Has("found" + d)) fact["found" + d] = false;
        }

        // 固定 GUID が指す source の serialized file。Scene は layout の LoadableSceneIds の GUID が指す file。他は GUID を path に戻して
        // SourceAssets から引き、LoadableObjectIds に載る物（root の entry）は GUID が指す file とも一致することを確かめる。候補が 0・複数なら null。
        private static LayoutSerializedFile? Attribute(LayoutDocument layout, string path, out string detail)
        {
            var guid = LateFixture.FixedGuid(path);
            if (AssetDatabase.GUIDToAssetPath(guid) != path) { detail = "guid does not resolve to the path"; return null; }
            if (path.EndsWith(".unity", StringComparison.Ordinal))
            {
                var scenes = layout.LoadableSceneIds.Where(x => x.GUID == guid).ToArray();
                var sceneFile = scenes.Length == 1 ? layout.SerializedFiles.FirstOrDefault(x => x.Index == scenes[0].SerializedFile) : null;
                detail = "loadable scene ids=" + scenes.Length + (sceneFile != null ? " index=" + sceneFile.Index : "");
                return sceneFile;
            }
            var candidates = layout.SerializedFiles.Where(x => !x.IsBuiltIn && x.SourceAssets.Contains(path)).ToArray();
            if (candidates.Length != 1) { detail = "serialized files: " + candidates.Length; return null; }
            var sf = candidates[0];
            var loadables = layout.LoadableObjectIds.Where(x => x.GUID == guid).ToArray();
            if (loadables.Any(x => x.SerializedFile != sf.Index)) { detail = "loadable id points to another serialized file"; return null; }
            detail = "index=" + sf.Index + " sources=" + string.Join(",", sf.SourceAssets) + " loadables=" + string.Join(",", loadables.Select(x => x.GUID + ":" + x.LFID));
            return sf;
        }

        private static string Stem(string name) => name.Contains('.') ? name.Substring(0, name.IndexOf('.')) : name;
    }

    // ContentLayout.json（Version 2）の、帰属に使う欄だけの写し（a304963b と同じ）。
    [Serializable] internal sealed class LayoutDocument
    {
        public int Version;
        public string BuildManifestHash = "";
        public LayoutSerializedFile[] SerializedFiles = Array.Empty<LayoutSerializedFile>();
        public LayoutObjectId[] LoadableObjectIds = Array.Empty<LayoutObjectId>();
        public LayoutSceneId[] LoadableSceneIds = Array.Empty<LayoutSceneId>();
    }

    [Serializable] internal sealed class LayoutSerializedFile
    {
        public int Index;
        public string ID = "";
        public bool IsBuiltIn;
        public string[] SourceAssets = Array.Empty<string>();
        public string ContentHash = "";
    }

    [Serializable] internal sealed class LayoutObjectId
    {
        public string GUID = "";
        public long LFID;
        public int SerializedFile = -1;
    }

    [Serializable] internal sealed class LayoutSceneId
    {
        public string GUID = "";
        public string Path = "";
        public int SerializedFile = -1;
    }

    internal sealed class OutputFile
    {
        public string Name = "";
        public long Size;
        public string Sha256 = "";
    }

    /// <summary>
    /// 1 回の実行の外部 root と、process ごとの JSONL の record。root と実行 id と process の名前は driver が環境変数で渡す
    /// （S44A_ROOT、S44A_RUN_ID、S44A_PROCESS）。record は `records/&lt;process&gt;.jsonl` で、既にあれば上書きせずに止める。
    /// 各行は header（実行 id、head、Unity の版、target、Enter Play Mode の設定、process、round、seq、時刻）と field を持ち、行ごとに追記する。
    /// </summary>
    internal sealed class LateRun
    {
        public const string RootVariable = "S44A_ROOT", RunIdVariable = "S44A_RUN_ID", ProcessVariable = "S44A_PROCESS";
        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        private const string MarkerName = "late-run.marker";
        private long _seq;

        private LateRun(string root, string runId, string process)
        {
            Root = root; RunId = runId; Process = process;
            Head = LateGit.Read("rev-parse HEAD", out var head) ? head.Trim() : head;
            RecordPath = Path.Combine(root, "records", process + ".jsonl");
        }

        public string Root { get; }
        public string RunId { get; }
        public string Process { get; }
        public string Head { get; }
        public string RecordPath { get; }
        public string Round { get; set; } = "";
        public string FirstFactsPath => Path.Combine(Root, "first-facts.json");

        // 結論の範囲（HANDOFF §2.2 の「成果の範囲」）。各 process の record の先頭に書く。
        public const string Scope = "this PC, Unity 6000.6.9f1, Active Build Target StandaloneWindows64 Player, Enter Play Mode with Domain Reload disabled, "
                                    + "run-tests.ps1 batch (-nographics), loose files, one synthetic fixture, A and B built in the same Library, "
                                    + "native registration without the product's session and verification";

        private static LateRun Open()
        {
            string Need(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : throw new InvalidOperationException(name + " is not set; run this through tools/s44a-late-registration.ps1.");
            var run = new LateRun(Path.GetFullPath(Need(RootVariable)), Need(RunIdVariable), Need(ProcessVariable));
            Directory.CreateDirectory(Path.GetDirectoryName(run.RecordPath)!);
            if (File.Exists(run.RecordPath)) throw new IOException("Record already exists: " + run.RecordPath);
            return run;
        }

        // 第 1 process は、まだ印の無い root にだけ書く（前の実行の出力を登録しない。HANDOFF N1 (6)）。
        public static LateRun CreateFirst()
        {
            var run = Open();
            var marker = Path.Combine(run.Root, MarkerName);
            if (File.Exists(marker) || Directory.Exists(Output(run.Root))) throw new IOException("The run root already has a first process: " + run.Root);
            File.WriteAllText(marker, run.RunId);
            return run;
        }

        // round の process は、第 1 process が印を置いた root を開く。
        public static LateRun OpenRound()
        {
            var run = Open();
            var marker = Path.Combine(run.Root, MarkerName);
            if (!File.Exists(marker)) throw new IOException("The run root has no first process: " + run.Root);
            return run;
        }

        private static string Output(string root) => Path.Combine(root, "out");

        public void WriteScope() => Write("scope", ("scope", Scope), ("unityVersion", Application.unityVersion));

        public void Write(string type, params (string key, object? value)[] fields)
        {
            var line = new JsonObject
            {
                ["runId"] = RunId, ["head"] = Head, ["unity"] = Application.unityVersion,
                ["target"] = EditorUserBuildSettings.activeBuildTarget + "/" + EditorUserBuildSettings.standaloneBuildSubtarget,
                ["enterPlayMode"] = EditorSettings.enterPlayModeOptionsEnabled + "/" + EditorSettings.enterPlayModeOptions,
                ["process"] = Process, ["round"] = Round, ["seq"] = ++_seq, ["type"] = type,
                ["at"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            };
            foreach (var (key, value) in fields) line[key] = value;
            File.AppendAllText(RecordPath, LateJson.Write(line) + "\n");
        }
    }

    /// <summary>
    /// Unity の log の捕捉。log を test の失敗にせず（<see cref="LogAssert.ignoreFailingMessages"/>）、種類を問わず発生順に unity-log の行として
    /// record に書く（HANDOFF §2.2 の (j)）。行の phase は、その時点で呼び出し側が置いた区切り。購読と LogAssert は Stop で必ず元へ戻す。
    /// </summary>
    internal sealed class LateLog
    {
        private readonly LateRun _run;
        private readonly bool _ignoreBefore;
        private readonly object _lock = new object();
        private readonly List<(string phase, string type, string message, bool main)> _pending = new List<(string, string, string, bool)>();
        private readonly int _mainThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
        private string _phase = "";
        private bool _stopped;

        private LateLog(LateRun run)
        {
            _run = run;
            _ignoreBefore = LogAssert.ignoreFailingMessages;
        }

        public static LateLog Start(LateRun run)
        {
            var log = new LateLog(run);
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceivedThreaded += log.OnLog;
            run.Write("log-capture", ("subscribed", true), ("ignoreFailingMessagesBefore", log._ignoreBefore));
            return log;
        }

        /// <summary>溜まった log を、溜まった時の phase で書き出し、次の phase を置く。</summary>
        public void Flush(string nextPhase)
        {
            (string phase, string type, string message, bool main)[] logs;
            lock (_lock) { logs = _pending.ToArray(); _pending.Clear(); _phase = nextPhase; }
            foreach (var l in logs)
                _run.Write("unity-log", ("phase", l.phase), ("logType", l.type), ("message", l.message), ("mainThread", l.main));
        }

        public void Stop(string finalPhase)
        {
            if (_stopped) return;
            _stopped = true;
            Application.logMessageReceivedThreaded -= OnLog;
            Flush(finalPhase);
            LogAssert.ignoreFailingMessages = _ignoreBefore;
            _run.Write("log-capture", ("subscribed", false), ("ignoreFailingMessagesRestored", LogAssert.ignoreFailingMessages));
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            var main = System.Threading.Thread.CurrentThread.ManagedThreadId == _mainThread;
            lock (_lock) _pending.Add((_phase, type.ToString(), message, main));
        }
    }

    /// <summary>process の前後の比較と fixture の後始末（HANDOFF N3、AC8）。git status・設定の前後が違えば problems に足す。</summary>
    internal sealed class LateAftercare
    {
        private string _git = "", _settings = "";
        private bool _gitRead;

        public static LateAftercare Begin(LateRun run)
        {
            // Active Build Target は変えずに確かめる（違えば止める。HANDOFF N3 (2)）。
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
                throw new InvalidOperationException("The spike requires the active StandaloneWindows64 Player target.");
            var care = new LateAftercare { _settings = Settings() };
            care._gitRead = LateGit.Read("status --porcelain", out care._git);
            // marker の無い fixture の folder があれば RemoveLeftovers が投げ、何も消さずに止まる。
            var removed = LateFixture.RemoveLeftovers();
            run.Write("process-start", ("leftoverFixtureRemoved", removed), ("settings", care._settings), ("gitStatus", care._git), ("gitRead", care._gitRead));
            return care;
        }

        public static void End(LateRun run, LateAftercare care, List<string> problems, bool deleteFixture)
        {
            if (deleteFixture)
            {
                try { LateFixture.Delete(); }
                catch (Exception ex) { problems.Add("fixture delete failed: " + ex.Message); }
            }
            var fixture = LateFixture.Exists;
            var gitRead = LateGit.Read("status --porcelain", out var git);
            var settings = Settings();
            if (fixture) problems.Add("fixture folder remains");
            // 取得に失敗した git status は前後が同じ失敗の文字列になりうるので、一致として読まない。
            if (!care._gitRead || !gitRead) problems.Add("git status could not be read");
            else if (git != care._git) problems.Add("git status changed during the process");
            if (settings != care._settings) problems.Add("settings changed during the process");
            run.Write("process-aftercare", ("fixtureFolderExists", fixture), ("gitStatus", git), ("settings", settings), ("problems", problems));
        }

        // Build Settings、active target、Enter Play Mode の設定、Play の初期 Scene。
        private static string Settings()
        {
            var start = UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene;
            return EditorUserBuildSettings.activeBuildTarget + "/" + EditorUserBuildSettings.standaloneBuildSubtarget
                   + " scenes=" + string.Join(";", EditorBuildSettings.scenes.Select(x => x.path + ":" + x.enabled))
                   + " epm=" + EditorSettings.enterPlayModeOptionsEnabled + "/" + EditorSettings.enterPlayModeOptions
                   + " startScene=" + (start != null ? AssetDatabase.GetAssetPath(start) : "");
        }
    }

    internal static class LateGit
    {
        // 失敗した時は false を返し、text に失敗の理由を入れる（record に残すため）。
        public static bool Read(string arguments, out string text)
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo("git", arguments)
                    { WorkingDirectory = LateRun.RepoRoot, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                if (process == null) { text = "unknown (git did not start)"; return false; }
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                text = process.ExitCode == 0 ? output : "unknown (exit " + process.ExitCode + ")";
                return process.ExitCode == 0;
            }
            catch (Exception ex) { text = "unknown (" + ex.Message + ")"; return false; }
        }
    }
}
