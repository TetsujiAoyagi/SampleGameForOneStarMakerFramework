#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OneStarMaker.Editor.Play.Player
{
    /// <summary>
    /// 遊べる Player に焼き込む content 以外の入力の file を集めて hash を取る唯一の口（D11）。遊べる Player の build と、上書きを重ねて
    /// Player を起動する入口の両方がここを呼ぶ（集め方が 2 つに分かれると、同じ project でも指紋が食い違う）。
    /// 集める規則（除外）は <see cref="PlayerCompatibility"/> にあり、ここは Unity と disk の I/O だけを持つ。
    /// </summary>
    internal static class PlayerInputFiles
    {
        /// <summary>project の root（<c>unity/</c>）からの相対 path の file の列と、各 file の hash（製品の登録の Player の配置で集める）。</summary>
        internal static IReadOnlyList<PlayerInputFileEntry> Collect() => Collect(PlayHostAccess.Default.Read().Require().Player);

        /// <summary>登録の Player の開始 Scene と、build の一時の場所の除外を <paramref name="player"/> から読んで集める。</summary>
        internal static IReadOnlyList<PlayerInputFileEntry> Collect(PlayEntryPlayerSettings player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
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
            candidates.Add(player.StartScene);
            candidates.Add(player.StartScene + ".meta");

            var selected = PlayerCompatibility.Select(candidates, player);
            var entries = new List<PlayerInputFileEntry>(selected.Count);
            foreach (var path in selected)
            {
                var full = Path.Combine(projectRoot, path.Replace('/', Path.DirectorySeparatorChar));
                // 起点に挙げた file が無いのは project の壊れで、指紋から黙って抜くと比較が漏れるので止める。
                if (!File.Exists(full)) throw new FileNotFoundException("A Player input file is missing: " + path, full);
                using var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                entries.Add(new PlayerInputFileEntry(path, Sha256(stream)));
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
        /// <remarks>
        /// 1 回の読みで、bytes のままの hash と正規化した hash を固定の大きさの buffer で並べて計算し、最後まで NUL が無ければ正規化した方を返す
        /// （file を丸ごと memory に読まない。Resources・StreamingAssets の大きな file でも memory は file の大きさに比例しない）。
        /// buffer の境界をまたぐ CRLF は、直前の CR を次の buffer へ持ち越して扱う。
        /// </remarks>
        internal static string Sha256(Stream stream) => Sha256(stream, 81920);

        internal static string Sha256(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            using var stream = new MemoryStream(bytes, false);
            return Sha256(stream);
        }

        /// <param name="bufferSize">読みの buffer の大きさ（test が境界をまたぐ CRLF を作るために小さくする）。</param>
        internal static string Sha256(Stream stream, int bufferSize)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (bufferSize <= 0) throw new ArgumentOutOfRangeException(nameof(bufferSize));
            using var raw = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var normalized = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[bufferSize];
            // 正規化した bytes の置き場。持ち越した CR を足しても buffer の大きさ + 1 を超えない。
            var output = new byte[bufferSize + 1];
            var sawNul = false;
            var pendingCr = false;
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                raw.AppendData(buffer, 0, read);
                if (sawNul) continue;
                if (Array.IndexOf(buffer, (byte)0, 0, read) >= 0)
                {
                    // NUL を含む file は bytes のまま hash する。正規化した方は以後使わないので計算をやめる。
                    sawNul = true;
                    continue;
                }
                var length = 0;
                for (var i = 0; i < read; i++)
                {
                    var b = buffer[i];
                    if (pendingCr)
                    {
                        pendingCr = false;
                        if (b == (byte)'\n') { output[length++] = b; continue; }
                        output[length++] = (byte)'\r';
                    }
                    if (b == (byte)'\r') { pendingCr = true; continue; }
                    output[length++] = b;
                }
                normalized.AppendData(output, 0, length);
            }
            if (!sawNul && pendingCr) normalized.AppendData(new[] { (byte)'\r' });
            return string.Concat((sawNul ? raw : normalized).GetHashAndReset().Select(x => x.ToString("x2")));
        }
    }
}
