#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using Unity.Loading;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime
{
    /// <summary>
    /// 登録の寿命のスパイクの第 1 process（HANDOFF AC1）。fixture（texture 1 つと root）を marker 付きの folder に作り、directory D を
    /// run ごとの外部 root に build し、出力の棚卸しと digest、root の値と製品の <c>ContentDirectoryIndex.TryCreate</c> の結果、lock の名前を
    /// record に書き、fixture を消して終わる。round の process はここで書いた first.json から D の値を受け取る（driver が渡す）。
    /// 通常の回帰に混ぜないので [Explicit]。test が失敗するのは harness 自身の失敗（後始末・record）の時だけで、build の失敗や
    /// 照合の不一致は record の値（未判定の材料）にする。S4-4a の LateBuilds（git の commit 329a0b1c）の 1 directory の部分を写して縮めた。
    /// </summary>
    public sealed class LifetimeBuilds
    {
        internal const string RootVariable = "S44C_ROOT", RunIdVariable = "S44C_RUN_ID";
        internal const string Target = "StandaloneWindows64-Player";
        private const string Folder = "Assets/OsmSpikeLife";
        private const string MarkerName = "osm-spike-life.marker";
        private const string MarkerText = "osm-spike-life fixture; deleted at the end of the first process";
        private const string TexturePath = Folder + "/LifeTex.png";
        private const string RootPath = Folder + "/LifeRoot.asset";

        // 結論の範囲（HANDOFF §2.2 の成果の範囲）。各 record の先頭に書く。
        internal const string Scope = "this PC, Unity 6000.6.9f1, Active Build Target StandaloneWindows64 Player, windowed Editor, loose files, "
                                      + "one synthetic fixture, one base layer without overlay and one texture load, no scene load, "
                                      + "registration through the product's layer entry (ContentDirectoryLayers), pending rollback made by DeferRollback";

        // 製品の lock の root（RevisionProcessLease の private な literal の複製。HANDOFF §2.1 の lock の名前）。製品の root が変われば
        // 第 1 process の差が 2 つにならず未判定になり、誤った答えにはならない。
        internal static string LockRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OneStarMaker", "RevisionLocks", "v1");

        // 製品の build と同じく追加の define は渡さない（UNITY_INCLUDE_TESTS を渡すと package の test 用 code だけが compile されて build が失敗した。
        // 実測の事実の S4-4a の節）。
        private static readonly string[] ScriptingDefines = { };

        [Test, Explicit, Timeout(3600000)]
        public void FirstProcess()
        {
            string Need(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v
                ? v : throw new InvalidOperationException(name + " is not set; run this through tools/s44c-registration-lifetime.ps1.");
            var root = Path.GetFullPath(Need(RootVariable));
            var runId = Need(RunIdVariable);
            var identity = "s44c-" + runId;
            var output = Path.Combine(root, "out", "D");
            var factsPath = Path.Combine(root, "first.json");
            var recordPath = Path.Combine(root, "records", "Build.jsonl");
            // 前の実行の出力を登録しない（HANDOFF N1 (6)）。印のある root にだけ書く。
            if (File.Exists(factsPath) || File.Exists(recordPath) || Directory.Exists(output)) throw new IOException("The run root already has a first process: " + root);
            Directory.CreateDirectory(Path.GetDirectoryName(recordPath)!);
            var record = new LifetimeRecord(recordPath, LifetimeProbe.DomainId);
            var head = Git("rev-parse HEAD", out var headText) ? headText.Trim() : headText;
            record.Write("start", ("scope", Scope), ("unity", Application.unityVersion), ("os", SystemInfo.operatingSystem),
                ("buildTarget", EditorUserBuildSettings.activeBuildTarget.ToString()), ("subtarget", EditorUserBuildSettings.standaloneBuildSubtarget.ToString()),
                ("round", "Build"), ("process", "first"), ("runId", runId), ("head", head), ("identity", identity), ("target", Target), ("directory", output));

            var problems = new List<string>();
            var facts = new LifetimeJson.J { ("runId", runId), ("head", head), ("identity", identity), ("target", Target), ("directory", output) };
            var gitBeforeRead = Git("status --porcelain", out var gitBefore);
            // build が出す Error の log を test framework が test の失敗にしないよう、log を失敗にせず全件を record に書き、finally で戻す。
            var ignoreBefore = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            void OnLog(string message, string stack, LogType type) =>
                record.Write("log", ("logType", type.ToString()), ("message", message.Length > 2048 ? message.Substring(0, 2048) : message),
                    ("thread", System.Threading.Thread.CurrentThread.ManagedThreadId));
            Application.logMessageReceivedThreaded += OnLog;
            var built = false;
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 || EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
                    throw new InvalidOperationException("The spike requires the active StandaloneWindows64 Player target.");
                record.Write("leftover", ("removed", RemoveLeftovers()));
                var rootAsset = CreateFixture(identity, record);
                built = Build(record, identity, rootAsset, output, problems);
                if (built)
                {
                    var files = Inventory(output);
                    var digest = Digest(files);
                    record.Write("inventory", ("files", files.Select(x => x.Name + " " + x.Size + " " + x.Sha256).ToList()), ("digest", digest));
                    facts.Add(("digest", digest));
                    // root の値は build に渡した asset から読み、製品の照合（schema・identity・target・entry の完全さ）を同じ値で通す。
                    // build の後は作った時の object が破棄されて偽 null になった（2026-11-29 の harness の確認）ので、asset を読み直す。
                    rootAsset = AssetDatabase.LoadAssetAtPath<BuildContentRoot>(RootPath);
                    // BuildContentRoot は UnityEngine.Object なので == null で判定する。
                    if (rootAsset == null) throw new InvalidOperationException("the root asset cannot be reloaded after the build: " + RootPath);
                    var created = ContentDirectoryIndex.TryCreate(rootAsset, identity, Target, out _, out var issue);
                    record.Write("root", ("schema", rootAsset.SchemaVersion), ("buildIdentity", rootAsset.BuildIdentity), ("rootTarget", rootAsset.Target),
                        ("entries", rootAsset.Entries.Select(x => x.LogicalKey + " " + x.Kind + " " + x.StableKey).ToList()),
                        ("tryCreate", created), ("issueCode", created ? null : issue.Code.ToString()), ("issueMessage", created ? null : issue.Message));
                    facts.Add(("tryCreate", created));
                    if (!created) problems.Add("root does not pass TryCreate: " + issue.Code);
                    var locks = LockNames(identity, output, record);
                    facts.Add(("locks", locks));
                    if (locks.Count != 2) problems.Add("lock name difference is " + locks.Count + ", not 2");
                }
            }
            catch (Exception ex)
            {
                problems.Add("first process failed: " + ex.GetType().Name + ": " + ex.Message);
                record.Write("first-abort", ("error", ex.ToString()));
            }
            finally
            {
                try { DeleteFixture(); }
                catch (Exception ex) { problems.Add("fixture delete failed: " + ex.Message); }
                var fixtureRemains = FixtureExists;
                if (fixtureRemains) problems.Add("fixture folder remains");
                var gitAfterRead = Git("status --porcelain", out var gitAfter);
                // 取得に失敗した git status は前後が同じ失敗の文字列になりうるので、一致として読まない。
                if (!gitBeforeRead || !gitAfterRead) problems.Add("git status could not be read");
                else if (gitAfter != gitBefore) problems.Add("git status changed during the process");
                Application.logMessageReceivedThreaded -= OnLog;
                LogAssert.ignoreFailingMessages = ignoreBefore;
                facts.Add(("built", built));
                facts.Add(("problems", problems));
                record.Write("aftercare", ("fixtureFolderExists", fixtureRemains), ("gitBefore", gitBefore), ("gitAfter", gitAfter), ("problems", problems));
                File.WriteAllText(factsPath, LifetimeJson.Write(facts), new UTF8Encoding(false));
                record.Write("end", ("completed", true), ("problems", problems));
            }
            Assert.That(problems.Where(x => x.StartsWith("fixture", StringComparison.Ordinal) || x.StartsWith("git status", StringComparison.Ordinal)), Is.Empty,
                "the first process left changes behind: " + string.Join("; ", problems));
        }

        // ─── fixture と build ───

        private static string Disk(string assetPath) => Path.Combine(Path.GetDirectoryName(Application.dataPath)!, assetPath);

        private static bool FixtureExists => Directory.Exists(Disk(Folder)) || File.Exists(Disk(Folder) + ".meta");

        /// <summary>前回の異常終了の残りを、自分の marker がある時だけ消す。marker が無ければ何も消さずに投げる（HANDOFF N3 (1)）。</summary>
        private static bool RemoveLeftovers()
        {
            if (!FixtureExists) return false;
            var marker = Path.Combine(Disk(Folder), MarkerName);
            if (!File.Exists(marker) || File.ReadAllText(marker) != MarkerText)
                throw new InvalidOperationException(Folder + " exists without the spike marker; not touching it.");
            DeleteFixture();
            return true;
        }

        private static void DeleteFixture()
        {
            if (!FixtureExists) return;
            AssetDatabase.DeleteAsset(Folder);
            if (Directory.Exists(Disk(Folder))) Directory.Delete(Disk(Folder), true);
            if (File.Exists(Disk(Folder) + ".meta")) File.Delete(Disk(Folder) + ".meta");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        // 読める・圧縮しない・mip なしの texture 1 つと、それを Loadable の entry に持つ製品の root（schema 2）。
        private static BuildContentRoot CreateFixture(string identity, LifetimeRecord record)
        {
            AssetDatabase.CreateFolder("Assets", "OsmSpikeLife");
            File.WriteAllText(Path.Combine(Disk(Folder), MarkerName), MarkerText);
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[16 * 16];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32((byte)(i * 7), (byte)(i * 13), 200, 255);
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(Disk(TexturePath), texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var asset = AssetDatabase.LoadMainAssetAtPath(TexturePath);
            // LoadMainAssetAtPath は UnityEngine.Object を返すので == null で判定する。
            if (asset == null) throw new InvalidOperationException("missing " + TexturePath);
            // schema 2 の Object の entry は file の GUID と local file id を要る（製品の照合 ContentDirectoryIndex.TryCreate）。
            // 製品の adapter（UnityContentDirectoryAdapter）と同じ取り方にする。
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var fileGuid, out long localFileId) || string.IsNullOrWhiteSpace(fileGuid) || localFileId == 0)
                throw new InvalidOperationException("the fixture texture has no stable file/object locator: " + TexturePath);
            var entry = new BuildContentEntry("LifeTex", TexturePath, "", new Loadable<UnityEngine.Object>(LoadableObjectIdEditorUtility.CreateLoadableObjectId(asset)),
                fileGuid, localFileId, AssetType.Texture);
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            root.Initialize(identity, Target, new[] { entry });
            AssetDatabase.CreateAsset(root, RootPath);
            AssetDatabase.SaveAssets();
            record.Write("fixture", ("texture", TexturePath), ("textureGuid", AssetDatabase.AssetPathToGUID(TexturePath)), ("root", RootPath));
            return root;
        }

        private static bool Build(LifetimeRecord record, string identity, BuildContentRoot root, string output, List<string> problems)
        {
            Directory.CreateDirectory(output);
            var watch = Stopwatch.StartNew();
            record.Write("build-start", ("root", RootPath), ("output", output));
            var report = BuildPipeline.BuildContentDirectory(new BuildContentDirectoryParameters
            {
                outputPath = output, rootAssetPaths = new[] { RootPath }, name = identity,
                compression = BuildCompression.Uncompressed, options = BuildContentOptions.None, extraScriptingDefines = ScriptingDefines,
            });
            // BuildReport は UnityEngine.Object なので == null で判定する。
            var result = report == null ? "no report" : report.summary.result.ToString();
            record.Write("build-end", ("result", result), ("elapsedMs", watch.ElapsedMilliseconds), ("options", "None, Uncompressed"),
                ("extraScriptingDefines", ScriptingDefines), ("output", output));
            if (result == BuildResult.Succeeded.ToString()) return true;
            problems.Add("build failed: " + result);
            return false;
        }

        // lock の名前（HANDOFF §2.1）: lock の root の一覧を取ってから製品の read lease を 1 回取ってすぐ返し、一覧の差で決める。
        // identity も path も run ごとに違うので、差はちょうど 2 つになるはず（違えば未判定の材料）。
        private static List<string> LockNames(string identity, string output, LifetimeRecord record)
        {
            Directory.CreateDirectory(LockRoot);
            var before = new HashSet<string>(Directory.GetFiles(LockRoot).Select(x => Path.GetFileName(x)), StringComparer.OrdinalIgnoreCase);
            RevisionProcessLease.AcquireRead(identity, Target, output).Dispose();
            var names = Directory.GetFiles(LockRoot).Select(x => Path.GetFileName(x)).Where(x => !before.Contains(x)).OrderBy(x => x, StringComparer.Ordinal).ToList();
            record.Write("locks", ("root", LockRoot), ("names", names), ("count", names.Count));
            return names;
        }

        // ─── 棚卸しと digest（round の開始時に取り直して照合する。HANDOFF AC5） ───

        internal sealed class OutputFile
        {
            public string Name = "";
            public long Size;
            public string Sha256 = "";
        }

        internal static OutputFile[] Inventory(string output) =>
            Directory.GetFiles(output).OrderBy(x => x, StringComparer.Ordinal)
                .Select(x => new OutputFile { Name = Path.GetFileName(x), Size = new FileInfo(x).Length, Sha256 = Sha256(File.ReadAllBytes(x)) })
                .Concat(Directory.GetDirectories(output).OrderBy(x => x, StringComparer.Ordinal).Select(x => new OutputFile { Name = "directory:" + Path.GetFileName(x) }))
                .ToArray();

        /// <summary>棚卸しの digest: file の名前と sha256 の一覧の sha256。</summary>
        internal static string Digest(OutputFile[] files) =>
            Sha256(Encoding.UTF8.GetBytes(string.Concat(files.OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => x.Name + " " + x.Sha256 + "\n"))));

        internal static string Sha256(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(bytes).Select(x => x.ToString("x2")));
        }

        // 失敗した時は false を返し、text に失敗の理由を入れる（record に残すため）。
        private static bool Git(string arguments, out string text)
        {
            try
            {
                var repo = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
                using var process = Process.Start(new ProcessStartInfo("git", arguments)
                    { WorkingDirectory = repo, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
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
