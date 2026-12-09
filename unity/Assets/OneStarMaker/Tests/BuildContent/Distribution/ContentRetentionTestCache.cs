#nullable enable

using System;
using System.Collections.Generic;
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
    /// <summary>
    /// 保持の test の cache（一時 directory）。entry は製品の取得（pin した directory の取得元）で入れ、contentSet ごとに名前を分ける。
    /// 時計は store の口（<see cref="ContentCacheStore.UtcNow"/>）で進め、待たない。「別の session」は同じ cache root に対する新しい store である。
    /// 期待の値は製品の method で算出せず、ここが file system を直接歩いて数える。
    /// </summary>
    internal sealed class ContentRetentionTestCache : IDisposable
    {
        internal const string SetA = OriginFixture.Set;
        internal const string SetB = "other";
        internal const string Target = OriginFixture.Target;
        internal const int Payload = 600;

        private readonly Dictionary<string, string> _digests = new(StringComparer.Ordinal);
        private readonly List<IDisposable> _held = new();

        internal ContentRetentionTestCache()
        {
            Root = Path.Combine(Path.GetTempPath(), "osm-ret", Guid.NewGuid().ToString("N").Substring(0, 10));
            CacheRoot = Path.Combine(Root, "cache");
            OriginRoot = Path.Combine(Root, "origin");
            Directory.CreateDirectory(OriginRoot);
        }

        internal string Root { get; }
        internal string CacheRoot { get; }
        internal string OriginRoot { get; }
        /// <summary>store の時計の今（test が進める）。</summary>
        internal DateTime Now { get; set; } = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        public void Dispose()
        {
            foreach (var held in _held) held.Dispose();
            if (Directory.Exists(Root))
            {
                foreach (var file in Directory.GetFiles(Root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(Root, true);
            }
        }

        /// <summary>新しい store（別の session と同じ）。時計はこの fixture の <see cref="Now"/>。</summary>
        internal ContentCacheStore Store()
        {
            var store = new ContentCacheStore(CacheRoot);
            store.UtcNow = () => Now;
            return store;
        }

        internal string Digest(string set, string revision) => _digests[set + "/" + revision];

        /// <summary>取得元に revision を置く（payload は <paramref name="size"/> bytes）。revision の名前は contentSet をまたいで重ねない。</summary>
        internal string Publish(string set, string revision, int size = Payload)
        {
            var directory = Path.Combine(OriginRoot, revision);
            Directory.CreateDirectory(Path.Combine(directory, "content"));
            var payload = Encoding.UTF8.GetBytes(revision.PadRight(size, 'p'));
            File.WriteAllBytes(Path.Combine(directory, "content", "payload.bin"), payload);
            var manifest = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = set, revision = revision, target = Target,
                unityVersion = OriginFixture.UnityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = ContentDeliveryFiles.Sha256(payload) } },
            }));
            File.WriteAllBytes(Path.Combine(directory, "transport.json"), manifest);
            var digest = ContentDeliveryFiles.Sha256(manifest);
            _digests[set + "/" + revision] = digest;
            return digest;
        }

        internal Task<ContentAcquisitionResult> Acquire(string set, string revision, long budget = 64L * 1024 * 1024,
            ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand, ContentCacheStore? store = null)
        {
            if (!_digests.ContainsKey(set + "/" + revision)) Publish(set, revision);
            var request = new ContentAcquisitionRequest(set, Target, OriginFixture.UnityVersion, 2, budget, new ContentPin(revision, Digest(set, revision)))
                { Intent = intent };
            return ContentAcquisition.AcquireAsync(request, new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", OriginRoot)) },
                store ?? Store(), CancellationToken.None);
        }

        /// <summary>取得して、状態が <paramref name="expected"/> であることを確かめる（既定は Acquired）。</summary>
        internal async Task Install(string set, string revision, ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand,
            ContentAcquisitionState expected = ContentAcquisitionState.Acquired)
        {
            var result = await Acquire(set, revision, intent: intent);
            Assert.That(result.State, Is.EqualTo(expected), result.Reason);
        }

        internal string Entry(string set, string name) => Path.Combine(CacheRoot, "installed", set, name);
        internal string Control(string name) => Path.Combine(CacheRoot, "control", name);

        internal long EntryBytes(string set, string name) => Bytes(Entry(set, name));

        /// <summary>store が使用量に数える置き場（installed・staging・tombstone・indexes）の物理の bytes。</summary>
        internal long Managed() => new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x => Bytes(Path.Combine(CacheRoot, x)));

        /// <summary>同じ形の entry 1 つを回収すれば入り、回収しなければ入らない予算（新しい entry の bytes は <paramref name="entryBytes"/> と同じ程度）。</summary>
        internal long BudgetFreeingOne(long entryBytes) => Managed() + entryBytes / 2;

        internal static long Bytes(string path)
        {
            if (File.Exists(path)) return new FileInfo(path).Length;
            return Directory.Exists(path) ? Directory.GetFiles(path, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;
        }

        /// <summary>installed の entry の名前（contentSet/名前。順は名前）。</summary>
        internal string[] Installed()
        {
            var installed = Path.Combine(CacheRoot, "installed");
            if (!Directory.Exists(installed)) return Array.Empty<string>();
            return Directory.GetDirectories(installed).SelectMany(Directory.GetDirectories)
                .Select(x => Path.GetFileName(Path.GetDirectoryName(x)) + "/" + Path.GetFileName(x)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        /// <summary>最後の片付けの記録の、installed の削除の key（contentSet/名前）。</summary>
        internal string[] LastDeleted(ContentCacheStore? store = null)
            => (store ?? Store()).Inspect().LastSweep!.Results
                .Where(x => x.Area == ContentCacheArea.Installed && x.Status == ContentDeleteStatus.Deleted)
                .Select(x => x.ContentSet + "/" + x.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        internal ContentCacheEntry InspectEntry(string set, string name, ContentCacheStore? store = null)
            => (store ?? Store()).Inspect().Entries.Single(x => x.ContentSet == set && x.Revision == name);

        internal static byte[] ReadBytes(string path) => File.ReadAllBytes(path);

        /// <summary>
        /// 記録の置き換えの失敗の注入（読みを共有して削除と書き込みを共有しない handle を開いたままにする）。<see cref="Release"/> か Dispose で外す。
        /// </summary>
        internal void HoldAgainstReplace(string path) => _held.Add(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));

        /// <summary>判定できない記録（排他で開いたまま。読みも拒む）。</summary>
        internal void HoldExclusive(string path) => _held.Add(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None));

        internal void Release()
        {
            foreach (var held in _held) held.Dispose();
            _held.Clear();
        }

        /// <summary>他の process の lease と同じ状態（process の中の台帳を通さずに OS の lease だけを持つ）。</summary>
        internal void HoldProcessLease(string set, string name)
            => _held.Add(OneStarMaker.Runtime.BuildContent.RevisionProcessLease.AcquireRead(name, Target, Path.Combine(Entry(set, name), "content")));

        internal static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        internal static ContentRetentionRoot RootOf(string set, string revision, string digest) => new(set, revision, digest);
    }
}
