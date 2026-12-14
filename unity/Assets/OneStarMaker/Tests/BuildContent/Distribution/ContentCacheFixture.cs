#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>S4-3c-2 の壊れの種類（HANDOFF §2.2 の T1〜T12）。</summary>
    public enum CacheDamage
    {
        T1StagingWithMarker = 1, T2StagingWithoutMarker, T3TombstoneReadableMarker, T4TombstoneUnreadableMarker,
        T5MissingReceipt, T6BrokenReceipt, T7ReceiptOfAnotherIdentity, T8MissingContentFile, T9ChangedContentFile,
        T10OrphanIndexCopy, T11BrokenRoots, T12LeftoverTemporaryFiles,
    }

    /// <summary>
    /// 壊れを入れた cache の fixture。entry は製品の取得（pin した directory の取得元）で入れ、壊れは disk を直接書き換えて作る。
    /// 期待の値は製品の method で算出せず、この fixture が file system を直接歩いて数える。
    /// junction・read-only・ACL の拒否は TearDown で外してから消す（再帰の削除を link の先へ向けない）。
    /// </summary>
    internal sealed class ContentCacheFixture : IDisposable
    {
        internal const string Set = OriginFixture.Set;
        internal const string Target = OriginFixture.Target;
        internal const string Damaged = "rbad";
        internal const string Healthy = "rok";
        internal const string Unrelated = "rnew";
        internal const string UnitRevision = "ru";

        private readonly OriginFixture _origin = new();
        private readonly Dictionary<string, string> _digests = new(StringComparer.Ordinal);
        private readonly List<string> _junctions = new();
        private readonly List<string> _denied = new();
        private readonly List<IDisposable> _held = new();

        internal string CacheRoot => _origin.CacheRoot;
        internal string Root => _origin.Root;
        internal string OriginRoot => _origin.OriginRoot(1);
        internal ContentCacheStore Store() => new(CacheRoot);

        public void Dispose()
        {
            foreach (var held in _held) held.Dispose();
            RemoveDenies();
            foreach (var junction in _junctions.Where(Directory.Exists)) Directory.Delete(junction, false);
            if (Directory.Exists(Root))
                foreach (var file in Directory.GetFiles(Root, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);
            _origin.Dispose();
        }

        internal string Digest(string revision) => _digests[revision];

        internal string Publish(string revision, string payload)
        {
            var digest = OriginFixture.Publish(OriginRoot, revision, payload);
            _digests[revision] = digest;
            return digest;
        }

        /// <summary>
        /// 複数の file（入れ子の directory を含む）を持つ revision を取得元に出し、manifest の digest を返す。
        /// path は manifest の書き方（<c>/</c> 区切り）で、大小文字だけ違う directory の区切りも書いたとおりに manifest へ載せる。
        /// </summary>
        internal string PublishFiles(string revision, IReadOnlyList<(string Path, byte[] Bytes)> files)
        {
            var directory = Path.Combine(OriginRoot, revision);
            foreach (var (path, bytes) in files)
            {
                var full = Path.Combine(directory, "content", path.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllBytes(full, bytes);
            }
            var manifest = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = Set, revision = revision, target = Target,
                unityVersion = OriginFixture.UnityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = files.Select(x => new ContentTransportFile { path = x.Path, size = x.Bytes.Length, sha256 = ContentDeliveryFiles.Sha256(x.Bytes) }).ToArray(),
            }));
            File.WriteAllBytes(Path.Combine(directory, "transport.json"), manifest);
            var digest = ContentDeliveryFiles.Sha256(manifest);
            _digests[revision] = digest;
            return digest;
        }

        /// <summary>入れた revision を製品の検証（読みの lease の中の全 hash 1 回）に通す。</summary>
        internal VerifiedInstalledRevision VerifyEntry(string revision, string? digest = null)
            => InstalledRevisionVerifier.VerifyInsideLease(Entry(revision), digest ?? Digest(revision), Set, revision, Target);

        /// <summary>file の symlink を作る（Developer Mode か権限が要る。作れなければ test を Ignore にする）。</summary>
        internal void FileSymlink(string link, string target)
        {
            var exit = Run("cmd.exe", "/c mklink \"" + link + "\" \"" + target + "\"");
            if (exit != 0) Assert.Ignore("file symlink needs Developer Mode or the symlink privilege");
        }

        /// <summary>
        /// 空の directory を大小文字を区別する directory にする（NTFS の per-directory の属性。管理者権限は要らない）。
        /// 作れない環境（NTFS でない、OS が対応しない）では test を Ignore にする。
        /// </summary>
        internal void CaseSensitive(string directory)
        {
            var exit = Run("fsutil.exe", "file setCaseSensitiveInfo \"" + directory + "\" enable");
            if (exit != 0) Assert.Ignore("a case-sensitive directory could not be made here (fsutil setCaseSensitiveInfo failed)");
        }

        internal ContentAcquisitionRequest Request(string revision, long budget = 1024 * 1024,
            ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand)
        {
            var request = _origin.Request(new ContentPin(revision, _digests[revision]), budget);
            request.Intent = intent;
            return request;
        }

        internal ContentAcquisitionOrigin[] Origins() => new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", OriginRoot)) };

        internal Task<ContentAcquisitionResult> AcquireAsync(string revision, long budget = 1024 * 1024,
            ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand, ContentCacheStore? store = null)
            => ContentAcquisition.AcquireAsync(Request(revision, budget, intent), Origins(), store ?? Store(), CancellationToken.None);

        /// <summary>取得元に出して製品の取得で入れる（Acquired でなければ失敗）。</summary>
        internal async Task InstallAsync(string revision, string? payload = null)
        {
            if (!_digests.ContainsKey(revision)) Publish(revision, payload ?? new string('p', 300) + revision);
            var result = await AcquireAsync(revision);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
        }

        internal string Entry(string revision) => Path.Combine(CacheRoot, "installed", Set, revision);
        internal string Payload(string revision) => Path.Combine(Entry(revision), "content", "payload.bin");
        internal byte[] OriginPayload(string revision) => File.ReadAllBytes(Path.Combine(OriginRoot, revision, "content", "payload.bin"));

        /// <summary>entry の全ての file の相対 path と bytes（壊れていない entry が変わらないことの照合）。</summary>
        internal Dictionary<string, string> Snapshot(string revision)
        {
            var root = Entry(revision);
            return Directory.GetFiles(root, "*", SearchOption.AllDirectories)
                .ToDictionary(x => Path.GetRelativePath(root, x), x => Convert.ToBase64String(File.ReadAllBytes(x)));
        }

        /// <summary>fixture が数える物理の bytes（reparse point は辿らない）。</summary>
        internal static long Bytes(string path)
        {
            if (File.Exists(path)) return new FileInfo(path).Length;
            if (!Directory.Exists(path)) return 0;
            long total = 0;
            foreach (var item in Directory.GetFileSystemEntries(path))
            {
                var attributes = File.GetAttributes(item);
                if ((attributes & FileAttributes.ReparsePoint) != 0) continue;
                total += (attributes & FileAttributes.Directory) != 0 ? Bytes(item) : new FileInfo(item).Length;
            }
            return total;
        }

        internal string[] InstalledNames()
        {
            var set = Path.Combine(CacheRoot, "installed", Set);
            return Directory.Exists(set) ? Directory.GetFileSystemEntries(set).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray()! : Array.Empty<string>();
        }

        internal string[] Children(string area)
        {
            var path = Path.Combine(CacheRoot, area);
            return Directory.Exists(path) ? Directory.GetFileSystemEntries(path) : Array.Empty<string>();
        }

        internal string[] TemporaryFiles()
            => new[] { "indexes", "control" }.Select(x => Path.Combine(CacheRoot, x)).Where(Directory.Exists)
                .SelectMany(x => Directory.GetFiles(x, "*.tmp", SearchOption.AllDirectories)).ToArray();

        // ─── 壊れの注入 ───

        /// <summary>
        /// 壊れを入れる。T5〜T9 は <see cref="Damaged"/> を入れてから壊す。T3・T4 は <see cref="Damaged"/> の tombstone、T10 は
        /// <see cref="UnitRevision"/> の写し（installed の単位は 0）を作る。
        /// </summary>
        internal async Task InjectAsync(CacheDamage damage)
        {
            switch (damage)
            {
                case CacheDamage.T1StagingWithMarker:
                {
                    var staging = Path.Combine(CacheRoot, "staging", Guid.NewGuid().ToString("N"));
                    Write(Path.Combine(staging, "staging-owner.json"), JsonUtility.ToJson(new ContentStagingMarker
                        { cacheRoot = CacheRoot, stagingRoot = staging, contentSet = Set, revision = Damaged }, true));
                    Write(Path.Combine(staging, "content", "payload.bin"), new string('s', 200));
                    break;
                }
                case CacheDamage.T2StagingWithoutMarker:
                    Write(Path.Combine(CacheRoot, "staging", Guid.NewGuid().ToString("N"), "content", "payload.bin"), new string('s', 200));
                    break;
                case CacheDamage.T3TombstoneReadableMarker:
                    Tombstone(readableMarker: true);
                    break;
                case CacheDamage.T4TombstoneUnreadableMarker:
                    Tombstone(readableMarker: false);
                    break;
                case CacheDamage.T5MissingReceipt:
                    await InstallAsync(Damaged);
                    File.Delete(Path.Combine(Entry(Damaged), "receipt.json"));
                    break;
                case CacheDamage.T6BrokenReceipt:
                    await InstallAsync(Damaged);
                    File.WriteAllText(Path.Combine(Entry(Damaged), "receipt.json"), "{ broken");
                    break;
                case CacheDamage.T7ReceiptOfAnotherIdentity:
                    await InstallAsync(Damaged);
                    RewriteReceipt(Damaged, x => x.revision = "rother");
                    break;
                case CacheDamage.T8MissingContentFile:
                    await InstallAsync(Damaged);
                    File.Delete(Payload(Damaged));
                    break;
                case CacheDamage.T9ChangedContentFile:
                    await InstallAsync(Damaged);
                    FlipByte(Payload(Damaged));
                    break;
                case CacheDamage.T10OrphanIndexCopy:
                    Write(Path.Combine(CacheRoot, "indexes", Set, UnitRevision + ".json"), new string('i', 150));
                    Write(Path.Combine(CacheRoot, "indexes", Set, UnitRevision + ".units", "u1.json"), new string('j', 120));
                    break;
                case CacheDamage.T11BrokenRoots:
                    Write(Path.Combine(CacheRoot, "control", "roots.json"), "{ broken");
                    break;
                case CacheDamage.T12LeftoverTemporaryFiles:
                    Write(Path.Combine(CacheRoot, "indexes", Set, "rx.json." + Guid.NewGuid().ToString("N") + ".tmp"), new string('t', 90));
                    Write(Path.Combine(CacheRoot, "control", "known-good.json." + Guid.NewGuid().ToString("N") + ".tmp"), "{}");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(damage));
            }
        }

        /// <summary>tombstone（payload は <see cref="Damaged"/> の entry の形）を作り、その directory を返す。</summary>
        internal string Tombstone(bool readableMarker)
        {
            var tomb = Path.Combine(CacheRoot, "tombstone", Guid.NewGuid().ToString("N"));
            var original = Entry(Damaged);
            Write(Path.Combine(tomb, "marker.json"), readableMarker
                ? "{\"version\":1,\"cacheRoot\":" + Json(CacheRoot) + ",\"revisionRoot\":" + Json(original) + ",\"contentPath\":"
                  + Json(Path.Combine(original, "content")) + ",\"contentSet\":\"" + Set + "\",\"revision\":\"" + Damaged
                  + "\",\"target\":\"" + Target + "\",\"digest\":\"\"}"
                : "{ broken");
            Write(Path.Combine(tomb, "revision", "content", "payload.bin"), new string('d', 250));
            return tomb;
        }

        internal void RewriteReceipt(string revision, Action<ContentInstallReceipt> change)
        {
            var path = Path.Combine(Entry(revision), "receipt.json");
            var receipt = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(path));
            change(receipt);
            File.WriteAllText(path, JsonUtility.ToJson(receipt, true), new UTF8Encoding(false));
        }

        /// <summary>
        /// manifest の unityVersion を別の値にし、receipt の digest をその manifest に合わせる（自己一致した、別の Unity で作った entry）。
        /// OSM は Unity の版で拒まないので、この entry は Foreign ではなく検証を通る。
        /// </summary>
        internal string MakeForeignManifest(string revision)
        {
            var transport = Path.Combine(Entry(revision), "transport.json");
            var bytes = OriginFixture.ManifestBytes(revision, File.ReadAllBytes(Payload(revision)), "2022.3.0f1");
            File.WriteAllBytes(transport, bytes);
            var digest = ContentDeliveryFiles.Sha256(bytes);
            RewriteReceipt(revision, x => x.manifestSha256 = digest);
            return digest;
        }

        internal static void FlipByte(string path)
        {
            var bytes = File.ReadAllBytes(path);
            bytes[0] ^= 0x5a;
            File.WriteAllBytes(path, bytes);
        }

        internal static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        internal static void MakeReadOnly(string path) => File.SetAttributes(path, FileAttributes.ReadOnly);

        /// <summary>他の process の lease と同じ状態（process の中の台帳を通さずに OS の lease だけを持つ）。</summary>
        internal void HoldProcessLease(string revision)
            => _held.Add(OneStarMaker.Runtime.BuildContent.RevisionProcessLease.AcquireRead(revision, Target, Path.Combine(Entry(revision), "content")));

        internal void ReleaseHeld()
        {
            foreach (var held in _held) held.Dispose();
            _held.Clear();
        }

        internal FileStream Lock(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.None);

        /// <summary>
        /// 記録の置き換えの失敗の注入: 別の handle が、読みを共有して削除と書き込みを共有しない形で file を開いたままにする
        /// （読みは通り、置き換えだけが失敗する）。test は注入が効いた事（置き換えの後の bytes が前と同じ）を自分で確かめる。
        /// </summary>
        internal FileStream HoldAgainstReplace(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        /// <summary>junction を作る（管理者権限は要らない）。外は TearDown が先に外す。</summary>
        internal void Junction(string link, string target)
        {
            Directory.CreateDirectory(target);
            var exit = Run("cmd.exe", "/c mklink /J \"" + link + "\" \"" + target + "\"");
            Assert.That(exit, Is.Zero, "mklink /J failed");
            _junctions.Add(link);
        }

        /// <summary>現在の user に、その directory の列挙（ListDirectory）の Deny の ACL を付ける。TearDown が外す。</summary>
        internal void DenyListing(string directory) => Deny(directory, "RD");

        /// <summary>現在の user に、その path の <paramref name="rights"/>（icacls の略号。継承しない）の Deny の ACL を付ける。TearDown が外す。</summary>
        internal void Deny(string path, string rights)
        {
            var exit = Run("icacls", "\"" + path + "\" /deny \"" + Account + "\":(" + rights + ")");
            Assert.That(exit, Is.Zero, "icacls /deny failed");
            _denied.Add(path);
        }

        /// <summary>test が足した Deny の ACL を、TearDown を待たずに外す（外した後の bytes を読むため）。
        /// 付けた順の逆に外す（親の列挙の Deny が残る間は、属性の読めない子の file の ACL に icacls が届かない）。</summary>
        internal void RemoveDenies()
        {
            for (var i = _denied.Count - 1; i >= 0; i--) Run("icacls", "\"" + _denied[i] + "\" /remove:d \"" + Account + "\"");
            _denied.Clear();
        }

        private static string Account => Environment.UserDomainName + "\\" + Environment.UserName;

        private static int Run(string file, string arguments)
        {
            using var process = Process.Start(new ProcessStartInfo(file, arguments)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            })!;
            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode;
        }

        private static string Json(string value) => "\"" + value.Replace("\\", "\\\\") + "\"";
    }
}
