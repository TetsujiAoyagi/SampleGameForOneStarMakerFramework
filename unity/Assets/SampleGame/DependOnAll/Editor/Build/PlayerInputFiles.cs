#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 遊べる Player に焼き込む content 以外の入力の file を集めて hash を取る唯一の口（D11）。遊べる Player の build と、上書きを重ねて
    /// Player を起動する入口の両方がここを呼ぶ（集め方が 2 つに分かれると、同じ project でも指紋が食い違う）。
    /// 集める規則（除外）は <see cref="PlayerCompatibility"/> にあり、ここは Unity と disk の I/O だけを持つ。
    /// </summary>
    internal static class PlayerInputFiles
    {
        /// <summary>project の root（<c>unity/</c>）からの相対 path の file の列と、各 file の hash。</summary>
        internal static IReadOnlyList<PlayerInputFileEntry> Collect()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var candidates = new List<string>();

            // ProjectSettings は folder も再帰する（package が足す設定の folder を含む）。
            candidates.AddRange(FilesUnder(projectRoot, "ProjectSettings"));
            // package の版。package の中の file は入れない（Library/PackageCache の path は checkout ごとに違う）。
            candidates.Add("Packages/manifest.json");
            candidates.Add("Packages/packages-lock.json");
            candidates.AddRange(RenderPipelineClosure());
            // Resources という名前の folder は Assets の下のどこにあっても Player に入る。
            foreach (var resources in Directory.GetDirectories(Path.Combine(projectRoot, "Assets"), "Resources", SearchOption.AllDirectories))
                candidates.AddRange(FilesUnder(projectRoot, Relative(projectRoot, resources)));
            if (Directory.Exists(Path.Combine(projectRoot, "Assets", "StreamingAssets")))
                candidates.AddRange(FilesUnder(projectRoot, "Assets/StreamingAssets"));
            candidates.Add(SampleGamePlayerBuildCoordinator.PlayableStartScene);
            candidates.Add(SampleGamePlayerBuildCoordinator.PlayableStartScene + ".meta");

            var selected = PlayerCompatibility.Select(candidates);
            var entries = new List<PlayerInputFileEntry>(selected.Count);
            foreach (var path in selected)
            {
                var full = Path.Combine(projectRoot, path.Replace('/', Path.DirectorySeparatorChar));
                // 起点に挙げた file が無いのは project の壊れで、指紋から黙って抜くと比較が漏れるので止める。
                if (!File.Exists(full)) throw new FileNotFoundException("A Player input file is missing: " + path, full);
                entries.Add(new PlayerInputFileEntry(path, Sha256(File.ReadAllBytes(full))));
            }
            return entries;
        }

        /// <summary>
        /// render pipeline の asset の依存の閉包のうち Assets の下の file と、それぞれの隣の .meta（import の設定）。
        /// 起点は GraphicsSettings の既定、QualitySettings の全ての level（Standalone を除外する level も入れる側に倒す）、
        /// GraphicsSettings の render pipeline ごとの global settings の表。表は guid の参照で持つので、名前で探さず参照を辿る。
        /// </summary>
        private static IEnumerable<string> RenderPipelineClosure()
        {
            var roots = new List<UnityEngine.Object>();
            var defaultPipeline = GraphicsSettings.defaultRenderPipeline;
            if (defaultPipeline != null) roots.Add(defaultPipeline);
            for (var level = 0; level < QualitySettings.count; level++)
            {
                var pipeline = QualitySettings.GetRenderPipelineAssetAt(level);
                if (pipeline != null) roots.Add(pipeline);
            }
            roots.AddRange(GlobalSettingsMapReferences());

            var rootPaths = roots.Select(AssetDatabase.GetAssetPath).Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.Ordinal).ToArray();
            if (rootPaths.Length == 0) return Array.Empty<string>();
            var files = new List<string>();
            foreach (var path in AssetDatabase.GetDependencies(rootPaths, true))
            {
                if (!path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                files.Add(path);
                files.Add(path + ".meta");
            }
            return files;
        }

        private static IEnumerable<UnityEngine.Object> GlobalSettingsMapReferences()
        {
            var graphicsSettings = GraphicsSettings.GetGraphicsSettings();
            if (graphicsSettings == null) yield break;
            using var serialized = new SerializedObject(graphicsSettings);
            var map = serialized.FindProperty("m_RenderPipelineGlobalSettingsMap");
            if (map == null) yield break;
            var end = map.GetEndProperty();
            var cursor = map.Copy();
            if (!cursor.Next(true)) yield break;
            while (!SerializedProperty.EqualContents(cursor, end))
            {
                if (cursor.propertyType == SerializedPropertyType.ObjectReference && cursor.objectReferenceValue != null)
                    yield return cursor.objectReferenceValue;
                if (!cursor.Next(true)) yield break;
            }
        }

        private static IEnumerable<string> FilesUnder(string projectRoot, string relativeDirectory)
        {
            var full = Path.Combine(projectRoot, relativeDirectory.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(full)) return Array.Empty<string>();
            return Directory.GetFiles(full, "*", SearchOption.AllDirectories).Select(x => Relative(projectRoot, x));
        }

        private static string Relative(string projectRoot, string fullPath) =>
            PlayerCompatibility.Normalize(Path.GetFullPath(fullPath).Substring(projectRoot.TrimEnd(Path.DirectorySeparatorChar).Length));

        /// <summary>
        /// file の bytes の指紋（小文字の 16 進の SHA-256）。bytes に NUL が無ければ CRLF の組を LF にしてから hash し、NUL があれば
        /// bytes のまま hash する。同じ commit でも checkout の <c>core.autocrlf</c> で <c>.json</c>・<c>.txt</c> の改行が変わり、
        /// それで指紋が食い違うと入口が誤って止まる（利用者の repo の <c>.gitattributes</c> は当てにできないので、正規化はこちらで持つ）。
        /// <para>
        /// text と binary は NUL の有無（file の全体）だけで分け、名前や拡張子は見ない。NUL を含まない binary で、違いが CRLF と LF だけの
        /// 変更は同じ指紋になる（仕様として受け入れた見逃し）。単独の CR は変えない。規則を変えたら <see cref="PlayerCompatibilityRecord.CurrentSchemaVersion"/> を上げる
        /// （古い規則の記録を新しい規則で比べると、黙って食い違うか黙って一致する）。
        /// </para>
        /// </summary>
        internal static string Sha256(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            var content = Array.IndexOf(bytes, (byte)0) >= 0 ? bytes : WithoutCarriageReturnBeforeLineFeed(bytes);
            using var hash = SHA256.Create();
            return string.Concat(hash.ComputeHash(content).Select(x => x.ToString("x2")));
        }

        private static byte[] WithoutCarriageReturnBeforeLineFeed(byte[] bytes)
        {
            var result = new byte[bytes.Length];
            var length = 0;
            for (var i = 0; i < bytes.Length; i++)
            {
                if (bytes[i] == (byte)'\r' && i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n') continue;
                result[length++] = bytes[i];
            }
            if (length == bytes.Length) return bytes;
            Array.Resize(ref result, length);
            return result;
        }
    }
}
