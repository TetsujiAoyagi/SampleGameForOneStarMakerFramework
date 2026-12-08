#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Spikes.ShaderUnits
{
    /// <summary>
    /// build の途中で残った Lit の variant を記録する（HANDOFF D-4）。旗は static で、harness の build の呼び出しの周りで
    /// <see cref="Begin"/>・<see cref="End"/>（try/finally）が立てて下ろし、書き先も同じ時に渡す。旗の無い build では何もせずに返る。
    /// test の asmdef にあるので harvest までは全ての Editor の build で登録されるが、variant の列を変えない（読むだけ）。
    /// callbackOrder を最大にして、他の stripping の後に残った variant を見る。記録は build の variant の一覧で、serialized file の
    /// bytes の棚卸しではなく、描画が使った pass も示さない。
    /// </summary>
    internal sealed class ShaderVariantRecorder : IPreprocessShaders
    {
        private static string? s_path;
        private static int s_lit, s_other, s_errors;

        public int callbackOrder => int.MaxValue;

        public static void Begin(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (File.Exists(path)) throw new IOException("Variant record already exists: " + path);
            File.WriteAllText(path, "");
            s_lit = 0; s_other = 0; s_errors = 0;
            s_path = path;
        }

        /// <summary>旗を下ろし、この build の callback の回数（Lit、それ以外、記録の失敗）を返す。</summary>
        public static (int lit, int other, int errors) End()
        {
            s_path = null;
            return (s_lit, s_other, s_errors);
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            var path = s_path;
            if (path == null) return;
            if (shader == null || shader.name != ShaderUnitRun.LitName) { s_other++; return; }
            s_lit++;
            // 記録の失敗で build を止めない（回数を残し、判断担当が「記録が無い」と読めるようにする）。
            try
            {
                var lines = new List<string>(data.Count);
                for (var i = 0; i < data.Count; i++)
                {
                    var keywords = data[i].shaderKeywordSet.GetShaderKeywords().Select(k => k.name).OrderBy(x => x, StringComparer.Ordinal).ToList();
                    lines.Add(ShaderUnitJson.Write(new Dictionary<string, object?>
                    {
                        ["call"] = s_lit, ["pass"] = snippet.passName, ["passType"] = snippet.passType.ToString(),
                        ["snippet"] = snippet.shaderType.ToString(), ["platform"] = data[i].shaderCompilerPlatform.ToString(),
                        ["keywords"] = keywords,
                    }));
                }
                if (lines.Count == 0)
                    lines.Add(ShaderUnitJson.Write(new Dictionary<string, object?> { ["call"] = s_lit, ["pass"] = snippet.passName, ["snippet"] = snippet.shaderType.ToString(), ["variants"] = 0 }));
                File.AppendAllText(path, string.Join("\n", lines) + "\n");
            }
            catch (Exception) { s_errors++; }
        }
    }
}
