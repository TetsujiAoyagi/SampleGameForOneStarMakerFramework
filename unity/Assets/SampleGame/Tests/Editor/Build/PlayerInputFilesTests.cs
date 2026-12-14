#nullable enable

using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// この project で集めた Player の入力の集合（D11）に、起点に挙げた file が入っていること。build と入口が同じ口を使うので、
    /// 集め方の抜けは同じ checkout の比較（AC17）では見えない。ここで集合そのものを見る。
    /// </summary>
    public sealed class PlayerInputFilesTests
    {
        [Test]
        public void Collect_ContainsTheRenderPipelineAssetsTheStartSceneTheVersionAndThePackages()
        {
            var paths = PlayerInputFiles.Collect().Select(x => x.path).ToArray();
            Assert.That(paths, Is.Ordered.Using((System.Collections.Generic.IComparer<string>)System.StringComparer.Ordinal));
            foreach (var expected in new[]
                     {
                         "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset",
                         "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset.meta",
                         "Assets/Settings/PC_RPAsset.asset",
                         "Assets/Settings/PC_RPAsset.asset.meta",
                         "Assets/Settings/Mobile_RPAsset.asset",
                         "Assets/Settings/Mobile_RPAsset.asset.meta",
                         "Assets/SampleGame/DependOnAll/PlayerStart/PlayablePlayerStart.unity",
                         "Assets/SampleGame/DependOnAll/PlayerStart/PlayablePlayerStart.unity.meta",
                         "ProjectSettings/ProjectVersion.txt",
                         "ProjectSettings/TagManager.asset",
                         "Packages/manifest.json",
                         "Packages/packages-lock.json",
                     })
                Assert.That(paths, Does.Contain(expected));
            Assert.That(paths, Does.Not.Contain("ProjectSettings/EditorBuildSettings.asset"));
            Assert.That(paths.Where(x => x.StartsWith("Assets/Resources/BS4", System.StringComparison.Ordinal)), Is.Empty);
            Assert.That(paths.Where(x => x.StartsWith("Library/", System.StringComparison.Ordinal)), Is.Empty);
            Assert.That(PlayerInputFiles.Collect().All(x => x.sha256.Length == 64), Is.True);
        }

        /// <summary>同じ commit でも <c>core.autocrlf</c> の違う checkout では text の改行が変わる。NUL の無い file はそれで指紋を変えない。</summary>
        [Test]
        public void NormalizesCrLfWhenFileHasNoNul()
        {
            var lf = Encoding.UTF8.GetBytes("{\n  \"a\": 1\n}\n");
            var crlf = Encoding.UTF8.GetBytes("{\r\n  \"a\": 1\r\n}\r\n");
            Assert.That(PlayerInputFiles.Sha256(crlf), Is.EqualTo(PlayerInputFiles.Sha256(lf)));
            Assert.That(PlayerInputFiles.Sha256(lf), Is.EqualTo(RawSha256(lf)));
        }

        /// <summary>NUL を含む file は binary として bytes のまま hash し、CRLF を LF にした版と区別する。</summary>
        [Test]
        public void HashesFileWithNulAsBytes()
        {
            var withCrLf = new byte[] { 0x00, 0x01, 0x0D, 0x0A, 0x02 };
            var withLf = new byte[] { 0x00, 0x01, 0x0A, 0x02 };
            Assert.That(PlayerInputFiles.Sha256(withCrLf), Is.EqualTo(RawSha256(withCrLf)));
            Assert.That(PlayerInputFiles.Sha256(withCrLf), Is.Not.EqualTo(PlayerInputFiles.Sha256(withLf)));
        }

        private static string RawSha256(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(bytes).Select(x => x.ToString("x2")));
        }
    }
}
