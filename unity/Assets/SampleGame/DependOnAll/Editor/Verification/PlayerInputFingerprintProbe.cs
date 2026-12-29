#nullable enable

using OneStarMaker.Editor.Play.Player;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Verification
{
    /// <summary>
    /// 遊べる Player の入力の指紋を、file ごとの生の bytes の SHA-256 と並べて書く batch の probe（<c>-executeMethod</c>）。
    /// 改行の設定の違う 2 つの checkout で流し、生の hash が違う file でも指紋が一致することを見る検証が使う。
    /// 生の hash は Unity の import の後に読む（import が file を書き直すと、改行の違いが消えて正規化の効きを確かめられないので、
    /// 読み手は生の hash が違うことを前提として確かめる）。
    /// </summary>
    /// <example>Unity.exe -batchmode -nographics -projectPath unity -executeMethod SampleGame.DependOnAll.Editor.Verification.PlayerInputFingerprintProbe.Write -osmFingerprintOut &lt;json の path&gt;</example>
    public static class PlayerInputFingerprintProbe
    {
        internal const string OutputArgument = "-osmFingerprintOut";

        [Serializable]
        private sealed class Record
        {
            public string digest = "";
            public FileRecord[] files = Array.Empty<FileRecord>();
        }

        [Serializable]
        private sealed class FileRecord
        {
            public string path = "";
            public string rawSha256 = "";
            public string sha256 = "";
        }

        public static void Write()
        {
            var code = 1;
            try
            {
                var args = Environment.GetCommandLineArgs();
                var at = Array.IndexOf(args, OutputArgument);
                if (at < 0 || at + 1 >= args.Length) throw new ArgumentException(OutputArgument + " <path> is required.");
                var output = Path.GetFullPath(args[at + 1]);
                var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                var compatibility = PlayEntryPlayerCompatibility.CreateRecord("probe", SampleGamePlayHost.Definition());
                var record = new Record
                {
                    digest = compatibility.Digest,
                    files = compatibility.Files.Select(x => new FileRecord
                    {
                        path = x.Path,
                        rawSha256 = RawSha256(Path.Combine(projectRoot, x.Path.Replace('/', Path.DirectorySeparatorChar))),
                        sha256 = x.Sha256,
                    }).ToArray(),
                };
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);
                File.WriteAllText(output, JsonUtility.ToJson(record, true));
                code = 0;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
            // -quit に頼らず、全ての分岐で終了コードを返す。
            EditorApplication.Exit(code);
        }

        private static string RawSha256(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(stream).Select(x => x.ToString("x2")));
        }
    }
}
