#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.Spikes.ShaderUnits
{
    /// <summary>
    /// 単位の間で id が同じで bytes の違う shader のスパイク（docs/handoff/CONTENT_UNIT_SHADER_RENDER.md）の run の root と record。
    /// driver（tools/s44b9-shader-units.ps1）が run の外部 root を環境変数 <see cref="RootVariable"/> で渡す。process ごとの record は
    /// `records/&lt;process&gt;.jsonl`（1 行 1 JSON）で、既にあれば上書きせずに止める（前の run の記録と混ぜない）。harness は記録だけを書き、
    /// 色の分類も答えも出さない（判断担当が生の値から出す。HANDOFF D-6）。
    /// </summary>
    internal sealed class ShaderUnitRun
    {
        public const string RootVariable = "OSM_S44B9_RUN";
        public const string LitName = "Universal Render Pipeline/Lit";
        public const string UP = "UP", UE = "UE", UA = "UA";
        public static readonly string[] Units = { UP, UE, UA };

        // 成果の範囲（HANDOFF §2.4）。各 process の record の先頭に書く。
        public const string Scope = "this PC, Unity 6000.6.9f1, Active Build Target StandaloneWindows64 Player, Enter Play Mode with Domain Reload disabled, "
                                    + "run-tests.ps1 -WithGraphics batch (graphics API recorded), loose files, one synthetic fixture, the same Library, "
                                    + "native registration without the product's session and verification, synchronous shader compilation for rendering, "
                                    + "CleanBuildCache for the fixture builds, the variant recorder installed in the Editor, the Library shader cache state per round, "
                                    + "each material in exactly one unit and loaded through the direct reference of its Scene";

        private readonly object _lock = new object();
        private long _seq;

        private ShaderUnitRun(string root, string process)
        {
            Root = root;
            Process = process;
            RecordPath = Path.Combine(root, "records", process + ".jsonl");
            Head = ShaderUnitGit.Read("rev-parse HEAD", out var head) ? head.Trim() : head;
        }

        public string Root { get; }
        public string Process { get; }
        public string RecordPath { get; }
        public string Head { get; }

        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        public static string Output(string root, string unit) => Path.Combine(root, "out", unit);

        /// <summary>driver の外で走った時は Ignore にする（[Explicit] の test を手で選んだ時も run の root が無ければ何もしない）。</summary>
        public static ShaderUnitRun Open(string process)
        {
            var root = Environment.GetEnvironmentVariable(RootVariable);
            if (string.IsNullOrWhiteSpace(root)) Assert.Ignore(RootVariable + " is not set; this case runs only from tools/s44b9-shader-units.ps1.");
            if (!Path.IsPathRooted(root)) throw new InvalidOperationException(RootVariable + " must be an absolute path: " + root);
            var run = new ShaderUnitRun(Path.GetFullPath(root!), process);
            Directory.CreateDirectory(Path.GetDirectoryName(run.RecordPath)!);
            if (File.Exists(run.RecordPath)) throw new IOException("Record already exists: " + run.RecordPath);
            return run;
        }

        public void WriteScope() => Write("scope", ("scope", Scope), ("graphicsDeviceType", SystemInfo.graphicsDeviceType.ToString()),
            ("graphicsDeviceName", SystemInfo.graphicsDeviceName), ("colorSpace", QualitySettings.activeColorSpace.ToString()),
            ("activeBuildTarget", EditorUserBuildSettings.activeBuildTarget + "/" + EditorUserBuildSettings.standaloneBuildSubtarget),
            ("enterPlayMode", EditorSettings.enterPlayModeOptionsEnabled + "/" + EditorSettings.enterPlayModeOptions));

        public void Write(string type, params (string key, object? value)[] fields)
        {
            var line = new Dictionary<string, object?>
            {
                ["process"] = Process, ["seq"] = 0L, ["type"] = type,
                ["at"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), ["head"] = Head, ["unity"] = Application.unityVersion,
            };
            foreach (var (key, value) in fields) line[key] = value;
            // log の捕捉は他の thread からも書くので、行の番号と追記を 1 つの lock で揃える（番号の順が file の順）。
            lock (_lock)
            {
                line["seq"] = ++_seq;
                File.AppendAllText(RecordPath, ShaderUnitJson.Write(line) + "\n");
            }
        }

        /// <summary>file の一覧（root からの相対 path、size、SHA-256）。directory が無ければ空。</summary>
        public static List<object?> Inventory(string directory)
        {
            if (!Directory.Exists(directory)) return new List<object?>();
            var full = Path.GetFullPath(directory).TrimEnd('\\', '/');
            return Directory.GetFiles(full, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal).Select(x => (object?)new Dictionary<string, object?>
            {
                ["path"] = x.Substring(full.Length + 1).Replace('\\', '/'), ["size"] = new FileInfo(x).Length, ["sha256"] = Sha256(File.ReadAllBytes(x)),
            }).ToList();
        }

        /// <summary>Library/ShaderCache の一覧（名前・size・更新時刻）。cache の状態を round ごとに残す（HANDOFF D-3）。</summary>
        public static List<object?> ShaderCacheListing()
        {
            var cache = Path.Combine(RepoRoot, "unity", "Library", "ShaderCache");
            if (!Directory.Exists(cache)) return new List<object?>();
            return Directory.GetFiles(cache, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal).Select(x =>
            {
                var info = new FileInfo(x);
                return (object?)(x.Substring(cache.Length + 1).Replace('\\', '/') + " " + info.Length + " " + info.LastWriteTimeUtc.ToString("o", CultureInfo.InvariantCulture));
            }).ToList();
        }

        public static string Sha256(byte[] bytes)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>
    /// Unity の log の捕捉（HANDOFF §5 の Error の数え方）。<see cref="Application.logMessageReceivedThreaded"/> で他の thread の log も受け、
    /// 受けた時に時刻・種類・thread と一緒に record の行にする（印との前後は record の seq で読む）。log を test の失敗にしない
    /// （<see cref="LogAssert.ignoreFailingMessages"/>）。購読と LogAssert は Stop で必ず元へ戻す。
    /// </summary>
    internal sealed class ShaderUnitLog
    {
        private readonly ShaderUnitRun _run;
        private readonly bool _ignoreBefore;
        private readonly int _mainThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
        private bool _stopped;

        private ShaderUnitLog(ShaderUnitRun run)
        {
            _run = run;
            _ignoreBefore = LogAssert.ignoreFailingMessages;
        }

        public static ShaderUnitLog Start(ShaderUnitRun run)
        {
            var log = new ShaderUnitLog(run);
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceivedThreaded += log.OnLog;
            run.Write("log-capture", ("subscribed", true), ("ignoreFailingMessagesBefore", log._ignoreBefore));
            return log;
        }

        public void Stop()
        {
            if (_stopped) return;
            _stopped = true;
            Application.logMessageReceivedThreaded -= OnLog;
            LogAssert.ignoreFailingMessages = _ignoreBefore;
            _run.Write("log-capture", ("subscribed", false), ("ignoreFailingMessagesRestored", LogAssert.ignoreFailingMessages));
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            // record の書き込みの失敗で log の発生元を壊さない（その時は Editor.log が照合の正になる。HANDOFF AC-7）。
            try
            {
                _run.Write("log", ("logType", type.ToString()), ("message", message), ("stackTrace", stackTrace),
                    ("mainThread", System.Threading.Thread.CurrentThread.ManagedThreadId == _mainThread));
            }
            catch (Exception) { }
        }
    }

    internal static class ShaderUnitGit
    {
        // 失敗した時は false を返し、text に失敗の理由を入れる（record に残すため）。
        public static bool Read(string arguments, out string text)
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo("git", arguments)
                    { WorkingDirectory = ShaderUnitRun.RepoRoot, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                if (process == null) { text = "unknown (git did not start)"; return false; }
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                text = process.ExitCode == 0 ? output : "unknown (exit " + process.ExitCode + ")";
                return process.ExitCode == 0;
            }
            catch (Exception ex) { text = "unknown (" + ex.Message + ")"; return false; }
        }
    }

    /// <summary>record の JSON の書き出し（null、文字列、真偽、整数、浮動小数、辞書、列だけ）。浮動小数は往復できる形で書く。</summary>
    internal static class ShaderUnitJson
    {
        public static string Write(object? value)
        {
            var sb = new StringBuilder();
            Append(sb, value);
            return sb.ToString();
        }

        private static void Append(StringBuilder sb, object? value)
        {
            switch (value)
            {
                case null: sb.Append("null"); return;
                case string s: AppendString(sb, s); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case int or long or short or byte or uint: sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); return;
                case float f: AppendDouble(sb, f); return;
                case double d: AppendDouble(sb, d); return;
                case IDictionary<string, object?> map:
                    sb.Append('{');
                    var first = true;
                    foreach (var kv in map)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        AppendString(sb, kv.Key);
                        sb.Append(':');
                        Append(sb, kv.Value);
                    }
                    sb.Append('}');
                    return;
                case IEnumerable list:
                    sb.Append('[');
                    var head = true;
                    foreach (var item in list)
                    {
                        if (!head) sb.Append(',');
                        head = false;
                        Append(sb, item);
                    }
                    sb.Append(']');
                    return;
                default: AppendString(sb, value.ToString() ?? ""); return;
            }
        }

        private static void AppendDouble(StringBuilder sb, double d)
        {
            // NaN・無限は JSON の数にならないので文字列で残す（値を落とさない）。
            if (double.IsNaN(d) || double.IsInfinity(d)) AppendString(sb, d.ToString(CultureInfo.InvariantCulture));
            else sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void AppendString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
