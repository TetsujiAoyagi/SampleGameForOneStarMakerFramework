#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>環境を取った結果。<see cref="Value"/> と <see cref="Unavailable"/>（取れない理由）のどちらか一方だけが値を持つ。</summary>
    internal sealed class BuildEnvironmentCapture
    {
        private BuildEnvironmentCapture(BuildEnvironment? value, string? unavailable) { Value = value; Unavailable = unavailable; }
        internal static BuildEnvironmentCapture Of(BuildEnvironment value) => new(value, null);
        internal static BuildEnvironmentCapture Failed(string reason) => new(null, reason);
        public BuildEnvironment? Value { get; }
        public string? Unavailable { get; }
    }

    /// <summary>build の結果を変えうる project の条件（不変）: Unity の版と、種類・名前・SHA-256 の組。</summary>
    internal sealed class BuildEnvironment
    {
        private readonly Dictionary<(string Kind, string Name), string> _groups = new();
        internal BuildEnvironment(string unityVersion, IEnumerable<(string Kind, string Name, string Sha256)> groups)
        {
            UnityVersion = unityVersion;
            foreach (var group in groups) _groups.Add((group.Kind, group.Name), group.Sha256);
        }
        public string UnityVersion { get; }
        public IReadOnlyDictionary<(string Kind, string Name), string> Groups => _groups;
    }

    /// <summary>
    /// 環境の記録の規則を 1 か所に持つ: project の file からの作成、manifest の欄への写し、読み、比較。Unity の API を使わない
    /// （入力は <see cref="UnityBuildEnvironment"/> が集める）。
    /// </summary>
    /// <remarks>
    /// 比較を「build の結果を変える変更だけ」に狭めない。どの script が効くかを言えないので、違いは全て違いとして答える。
    /// 列挙した file が読めない時は、その file を「無い」と読まず、環境の全体を「取れない」にする。
    /// </remarks>
    internal static class BuildEnvironmentRecord
    {
        internal const int Version = 1;
        internal const string ScriptKind = "script";
        internal const string PackageKind = "package";
        internal const string SettingKind = "setting";
        private const string Meta = ContentSourceHashes.MetaSuffix;
        private const string AssetsPrefix = "Assets/";
        private const string PackageManifest = "Packages/manifest.json";
        private const string PackageLock = "Packages/packages-lock.json";

        // script の組に入れる拡張子。shader の include は、asset の依存の答えに出るかを確かめていないので、ここで数える。
        private static readonly HashSet<string> ScriptExtensions = new(StringComparer.OrdinalIgnoreCase)
            { ".cs", ".dll", ".asmdef", ".asmref", ".rsp", ".hlsl", ".cginc", ".hlslinc", ".glslinc" };
        // 先の asset まで設定に数える file。EditorBuildSettings などほかの file の先は、Scene の全体を設定に数えてしまうので辿らない。
        private static readonly string[] PipelineSettings = { "ProjectSettings/GraphicsSettings.asset", "ProjectSettings/QualitySettings.asset" };
        private static readonly Regex GuidReference = new("guid: ([0-9a-f]{32})", RegexOptions.CultureInvariant);
        private static readonly Regex LocalDependency = new("(\"[^\"]+\"\\s*:\\s*)\"file:[^\"]*\"", RegexOptions.CultureInvariant);

        /// <summary>project の今の環境を取る。取れない時は例外にせず、理由を返す（Full の build の成否を変えないため）。</summary>
        /// <param name="projectRoot">Unity の project の root（<c>Assets/</c> の親）。</param>
        /// <param name="closureOfGuid">GUID の指す asset の path を先頭に、その依存の閉包の path を続けて返す。解決しなければ先頭が空文字。</param>
        internal static BuildEnvironmentCapture Capture(string projectRoot, string unityVersion, bool isCompiling, bool compilationFailed,
            Func<string, string[]> closureOfGuid)
        {
            // disk の script と、Editor が読み込み済みの assembly が違う間の値は、build に使われた script の記録にならない。
            if (isCompiling) return BuildEnvironmentCapture.Failed("Scripts are still compiling.");
            if (compilationFailed) return BuildEnvironmentCapture.Failed("Script compilation failed.");
            try
            {
                var groups = new List<(string, string, string)>();
                AddScripts(projectRoot, groups);
                AddPackages(projectRoot, groups);
                AddSettings(projectRoot, closureOfGuid, groups);
                return BuildEnvironmentCapture.Of(new BuildEnvironment(unityVersion, groups));
            }
            catch (Exception ex) { return BuildEnvironmentCapture.Failed("The build environment cannot be read: " + ex.Message); }
        }

        /// <summary>manifest に書く形にする。</summary>
        internal static ContentBuildEnvironment ToRecord(BuildEnvironment value) => new()
        {
            version = Version,
            groups = Ordered(value.Groups.Keys)
                .Select(x => new ContentBuildEnvironmentGroup { kind = x.Kind, name = x.Name, sha256 = value.Groups[x] }).ToArray(),
        };

        /// <summary>base の manifest の記録を読む。「あり」でなければ（無い・未対応の版・壊れている）理由を返す。</summary>
        internal static BuildEnvironmentCapture Read(ContentTransportManifest manifest)
        {
            var record = manifest.environment;
            if (record == null || record.version == 0) return BuildEnvironmentCapture.Failed("no build environment record");
            if (record.version != Version) return BuildEnvironmentCapture.Failed("build environment record version " + record.version + " is not supported");
            if (record.groups == null || record.groups.Length == 0) return BuildEnvironmentCapture.Failed("the build environment record is invalid: no groups");
            var seen = new HashSet<(string, string)>();
            foreach (var group in record.groups)
                if (group == null || (group.kind != ScriptKind && group.kind != PackageKind && group.kind != SettingKind)
                    || string.IsNullOrWhiteSpace(group.name) || !ContentManifestValidation.Hash(group.sha256) || !seen.Add((group.kind, group.name)))
                    return BuildEnvironmentCapture.Failed("the build environment record is invalid: a group is malformed or duplicated");
            return BuildEnvironmentCapture.Of(new BuildEnvironment(manifest.unityVersion, record.groups.Select(x => (x.kind, x.name, x.sha256))));
        }

        /// <summary>2 つの環境の違いを全て返す（同じなら空）。片側にだけ在る組も違いに数える。</summary>
        internal static IReadOnlyList<ContentOverlayDifference> Differences(BuildEnvironment shared, BuildEnvironment local)
        {
            var result = new List<ContentOverlayDifference>();
            if (!string.Equals(shared.UnityVersion, local.UnityVersion, StringComparison.Ordinal))
                result.Add(new ContentOverlayDifference(ContentOverlayDifferenceKind.UnityVersion, "Unity", shared.UnityVersion, local.UnityVersion));
            foreach (var key in Ordered(shared.Groups.Keys.Union(local.Groups.Keys)))
            {
                var inShared = shared.Groups.TryGetValue(key, out var a);
                var inLocal = local.Groups.TryGetValue(key, out var b);
                if (inShared && inLocal && string.Equals(a, b, StringComparison.Ordinal)) continue;
                var kind = key.Kind == ScriptKind ? ContentOverlayDifferenceKind.Script
                    : key.Kind == PackageKind ? ContentOverlayDifferenceKind.Package : ContentOverlayDifferenceKind.Setting;
                result.Add(new ContentOverlayDifference(kind, key.Name, inShared ? a : null, inLocal ? b : null));
            }
            return result;
        }

        private static IEnumerable<(string Kind, string Name)> Ordered(IEnumerable<(string Kind, string Name)> keys) =>
            keys.OrderBy(x => x.Kind, StringComparer.Ordinal).ThenBy(x => x.Name, StringComparer.Ordinal);

        // Assets/ の script を、最寄りの asmdef・asmref の在る folder ごとにまとめる（file ごとに書くと manifest の上限に近づく）。
        private static void AddScripts(string projectRoot, List<(string, string, string)> groups)
        {
            var members = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            void Walk(string folder, string group)
            {
                var files = Names(projectRoot, folder, Directory.GetFiles);
                if (files.Any(x => HasExtension(x, ".asmdef") || HasExtension(x, ".asmref"))) group = folder;
                foreach (var file in files.Where(IsScript))
                {
                    if (!members.TryGetValue(group, out var list)) members[group] = list = new List<string>();
                    list.Add(folder + "/" + file);
                }
                foreach (var child in Names(projectRoot, folder, Directory.GetDirectories)) Walk(folder + "/" + child, group);
            }
            Walk("Assets", "Assets");
            groups.AddRange(members.Select(x => (ScriptKind, x.Key, HashFiles(projectRoot, x.Value))));
        }

        private static void AddPackages(string projectRoot, List<(string, string, string)> groups)
        {
            // `file:` の置き場の違いだけで別の値にしない。package の名前、他の依存の版、registry などの設定は比較に残す。
            var manifest = LocalDependency.Replace(ReadText(projectRoot, PackageManifest), "$1\"file:\"");
            groups.Add((PackageKind, PackageManifest, ContentSourceHashes.Sha256Text(manifest)));

            var root = ContentManifestValidation.ReadJsonObject(ReadText(projectRoot, PackageLock));
            if (!root.TryGetValue("dependencies", out var value) || !(value is Dictionary<string, object?> packages))
                throw new InvalidDataException(PackageLock + " has no dependencies.");
            foreach (var pair in packages)
            {
                if (!(pair.Value is Dictionary<string, object?> fields)) throw new InvalidDataException(PackageLock + " has a malformed entry: " + pair.Key);
                if (string.IsNullOrWhiteSpace(pair.Key)) throw new InvalidDataException(PackageLock + " has a package without a name.");
                string Field(string name) => fields.TryGetValue(name, out var x) && x is string text ? text : "";
                // 何を使うかを言えない package を空の値で記録すると、手元の環境が分からないまま「違い」として認められてしまう。
                string Required(string name) => string.IsNullOrWhiteSpace(Field(name))
                    ? throw new InvalidDataException(PackageLock + " has no " + name + " for " + pair.Key + ".") : Field(name);
                var source = Required("source");
                var version = Required("version");
                // 中身を project か PC の file で持つ package は、中身を hash する（lock file の版は置き場の path で、中身の変更を表さない）。
                var identity = source switch
                {
                    "embedded" => HashFolder(LocalPath(projectRoot, version)),
                    "local" => HashFolder(LocalPath(projectRoot, version)),
                    "local-tarball" => HashBytes(File.ReadAllBytes(LocalPath(projectRoot, version))),
                    "builtin" or "registry" => Lines(new[] { version, Field("url"), Field("hash") }),
                    // ほかの source の版は置き場の URL で、解決した中身は hash だけが持つ。
                    _ => Lines(new[] { version, Field("url"), Required("hash") }),
                };
                groups.Add((PackageKind, pair.Key, ContentSourceHashes.Sha256Text(Lines(new[] { source, identity }))));
            }
        }

        // lock file の `file:` の値は Packages/ からの相対 path か絶対 path。
        private static string LocalPath(string projectRoot, string version)
        {
            if (!version.StartsWith("file:", StringComparison.Ordinal)) throw new InvalidDataException(PackageLock + " has a local package without a file path.");
            return Path.GetFullPath(Path.Combine(projectRoot, "Packages", version.Substring("file:".Length)));
        }

        private static void AddSettings(string projectRoot, Func<string, string[]> closureOfGuid, List<(string, string, string)> groups)
        {
            var files = new List<string>();
            void Walk(string folder)
            {
                files.AddRange(Directory.GetFiles(Path.Combine(projectRoot, folder)).Select(x => folder + "/" + Path.GetFileName(x)));
                foreach (var child in Directory.GetDirectories(Path.Combine(projectRoot, folder))) Walk(folder + "/" + Path.GetFileName(child));
            }
            Walk("ProjectSettings");
            // Unity の版は manifest の unityVersion と比べる。
            foreach (var file in files.Where(x => x != "ProjectSettings/ProjectVersion.txt"))
                groups.Add((SettingKind, file, HashFile(projectRoot, file)));

            var guids = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var file in PipelineSettings)
            {
                var text = ReadText(projectRoot, file);
                if (!text.StartsWith("%YAML", StringComparison.Ordinal))
                    throw new InvalidDataException(file + " is not a text asset, so the assets it uses are unknown.");
                foreach (Match match in GuidReference.Matches(text)) guids.Add(match.Groups[1].Value);
            }
            foreach (var guid in guids)
            {
                var closure = closureOfGuid(guid);
                // Packages/ の下の asset と built-in の resource は、package の組と Unity の版が持つ。
                if (!closure[0].StartsWith(AssetsPrefix, StringComparison.Ordinal)) continue;
                var paths = closure.Where(x => x.StartsWith(AssetsPrefix, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal)
                    .SelectMany(x => new[] { x, x + Meta });
                groups.Add((SettingKind, closure[0], HashFiles(projectRoot, paths)));
            }
        }

        private static bool IsScript(string name) =>
            ScriptExtensions.Contains(Path.GetExtension(HasExtension(name, Meta) ? name.Substring(0, name.Length - Meta.Length) : name));

        private static bool HasExtension(string name, string extension) => name.EndsWith(extension, StringComparison.OrdinalIgnoreCase);

        // folder の直下の名前。Unity が import しない名前（`.` で始まるか `~` で終わる）は数えない（`.git` などで毎回違いになるのを避ける）。
        private static string[] Names(string root, string folder, Func<string, string[]> list) =>
            list(Path.Combine(root, folder)).Select(x => Path.GetFileName(x)!)
                .Where(x => !x.StartsWith(".", StringComparison.Ordinal) && !x.EndsWith("~", StringComparison.Ordinal)).ToArray();

        private static string HashFolder(string folder)
        {
            var files = new List<string>();
            void Walk(string relative)
            {
                files.AddRange(Names(folder, relative, Directory.GetFiles).Select(x => relative + "/" + x));
                foreach (var child in Names(folder, relative, Directory.GetDirectories)) Walk(relative + "/" + child);
            }
            Walk(".");
            return HashFiles(folder, files);
        }

        private static string HashFiles(string root, IEnumerable<string> paths) => ContentSourceHashes.Sha256Text(
            Lines(paths.OrderBy(x => x, StringComparer.Ordinal).SelectMany(x => new[] { x, HashFile(root, x) })));

        private static string HashFile(string root, string path) => HashBytes(ReadBytes(root, path));

        // text（NUL を含まない file）は改行を LF に揃えてから hash する。checkout の改行の設定の違いを、中身の違いに数えない。
        private static string HashBytes(byte[] bytes)
        {
            if (Array.IndexOf(bytes, (byte)0) < 0 && Array.IndexOf(bytes, (byte)'\r') >= 0)
            {
                var text = new List<byte>(bytes.Length);
                for (var i = 0; i < bytes.Length; i++)
                    if (bytes[i] != '\r') text.Add(bytes[i]);
                    else if (i + 1 == bytes.Length || bytes[i + 1] != '\n') text.Add((byte)'\n');
                bytes = text.ToArray();
            }
            using var hash = SHA256.Create();
            return string.Concat(hash.ComputeHash(bytes).Select(x => x.ToString("x2", CultureInfo.InvariantCulture)));
        }

        private static string ReadText(string root, string path) =>
            new StreamReader(new MemoryStream(ReadBytes(root, path)), new UTF8Encoding(false)).ReadToEnd().Replace("\r\n", "\n").Replace('\r', '\n');

        // 読めない file は「無い」と読まず、path を付けて失敗にする。文には project からの相対 path だけを書く。
        private static byte[] ReadBytes(string root, string path)
        {
            try { return File.ReadAllBytes(Path.Combine(root, path)); }
            catch (Exception ex) { throw new IOException(path + " cannot be read (" + ex.GetType().Name + ").", ex); }
        }

        // 長さを前置して連結の境界を一意にする。
        private static string Lines(IEnumerable<string> values)
        {
            var text = new StringBuilder();
            foreach (var value in values) text.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value).Append('\n');
            return text.ToString();
        }
    }
}
