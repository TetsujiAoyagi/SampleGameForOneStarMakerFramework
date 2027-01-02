#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Editor.Build.Content;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// 環境の記録の test の世界: 一時 folder に置いた最小の project（script・package・設定）。実 project の中身に依らない。
    /// GUID の先の閉包は <see cref="Closures"/> で答える（先頭が GUID の指す asset）。
    /// </summary>
    internal sealed class BuildEnvironmentTree : IDisposable
    {
        internal const string PipelineGuid = "11111111111111111111111111111111";
        internal const string Graphics = "ProjectSettings/GraphicsSettings.asset";
        internal const string Lock = "Packages/packages-lock.json";
        internal const string Manifest = "Packages/manifest.json";

        internal BuildEnvironmentTree()
        {
            Root = Path.Combine(Path.GetTempPath(), "osm-env-" + Guid.NewGuid().ToString("N"), "project");
            Write("Assets/Game/Game.asmdef", "{}");
            Write("Assets/Game/Game.asmdef.meta", "guid: a");
            Write("Assets/Game/Code.cs", "class Code { }\n");
            Write("Assets/Game/Code.cs.meta", "guid: b");
            Write(Manifest, "{\n  \"dependencies\": {\n    \"com.x.registry\": \"1.0.0\"\n  }\n}\n");
            WriteLock(Registry("1.0.0"));
            Write("ProjectSettings/ProjectVersion.txt", "m_EditorVersion: test");
            Write("ProjectSettings/TagManager.asset", "%YAML 1.1\ntags: []\n");
            Write(Graphics, "%YAML 1.1\nm_CustomRenderPipeline: {fileID: 0}\n");
            Write("ProjectSettings/QualitySettings.asset", "%YAML 1.1\nm_QualitySettings: []\n");
        }

        internal string Root { get; }
        internal string UnityVersion { get; set; } = UnityEngine.Application.unityVersion;
        internal bool IsCompiling { get; set; }
        internal bool CompilationFailed { get; set; }
        internal Dictionary<string, string[]> Closures { get; } = new(StringComparer.Ordinal);

        internal string Full(string path) => Path.GetFullPath(Path.Combine(Root, path));

        internal void Write(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
            File.WriteAllText(Full(path), content);
        }

        internal void Delete(string path) => File.Delete(Full(path));

        internal static string Registry(string version) =>
            "\"com.x.registry\": { \"version\": \"" + version + "\", \"depth\": 0, \"source\": \"registry\", \"dependencies\": {}, \"url\": \"https://example.invalid\" }";

        internal static string Local(string name, string source, string path) =>
            "\"" + name + "\": { \"version\": \"file:" + path + "\", \"depth\": 0, \"source\": \"" + source + "\", \"dependencies\": {} }";

        internal void WriteLock(params string[] packages) => Write(Lock, "{ \"dependencies\": { " + string.Join(", ", packages) + " } }");

        /// <summary>描画の設定に、閉包 <paramref name="closure"/> を持つ asset（先頭）を指させる。</summary>
        internal void PointPipelineAt(params string[] closure)
        {
            Write(Graphics, "%YAML 1.1\nm_CustomRenderPipeline: {fileID: 11400000, guid: " + PipelineGuid + ", type: 2}\n");
            Closures[PipelineGuid] = closure;
        }

        internal BuildEnvironmentCapture Capture() => BuildEnvironmentRecord.Capture(Root, UnityVersion, IsCompiling, CompilationFailed,
            guid => Closures.TryGetValue(guid, out var closure) ? closure : new[] { "" });

        internal BuildEnvironment Value()
        {
            var capture = Capture();
            return capture.Value ?? throw new InvalidOperationException(capture.Unavailable);
        }

        /// <summary><paramref name="change"/> の前後の違いを「種類 対象」で返す。</summary>
        internal string[] DifferencesAfter(Action change)
        {
            var before = Value();
            change();
            return BuildEnvironmentRecord.Differences(before, Value()).Select(x => x.Kind + " " + x.Target).ToArray();
        }

        public void Dispose()
        {
            var parent = Path.GetDirectoryName(Root)!;
            if (Directory.Exists(parent)) Directory.Delete(parent, true);
        }
    }
}
