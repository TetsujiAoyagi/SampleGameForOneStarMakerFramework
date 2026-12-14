#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 単位に分けた revision の公開物を取得元の root に置く。単位は `&lt;revision&gt;.u.&lt;unit&gt;/`（transport.json と content/payload.bin）、
    /// 索引は `&lt;revision&gt;/revision.json`。木は common → boot → {group → u1, u2}。
    /// </summary>
    internal static class UnitOriginFixture
    {
        internal const string Revision = "20261204T000000000Z-0123456789abcdef0123456789abcdef";

        internal static readonly (string Name, string Parent, string[] Keys)[] Tree =
        {
            ("common", "", new[] { "ProbeState" }), ("boot", "common", new[] { "Boot" }), ("group", "boot", new[] { "GroupData" }),
            ("u1", "group", new[] { "SceneU1", "TexU1" }), ("u2", "boot", new[] { "SceneU2", "TexU2" }),
        };

        internal static string Identity(string unit) => ContentRevisionIndex.UnitIdentity(Revision, unit);

        /// <summary>単位の公開物と索引を書き、索引の bytes を返す。<paramref name="change"/> で索引を書き換えられる。</summary>
        /// <param name="payloadBytesOf">単位ごとの payload の大きさ（null なら全て <paramref name="payloadBytes"/>）。</param>
        /// <param name="manifestUnityVersion">単位の manifest に書く Unity の版（null なら <see cref="OriginFixture.UnityVersion"/>）。</param>
        internal static byte[] Publish(string originRoot, Action<ContentRevisionIndexFile>? change = null, int payloadBytes = 64,
            Func<string, int>? payloadBytesOf = null, string? manifestUnityVersion = null)
        {
            var units = new List<ContentRevisionIndexUnitFile>();
            foreach (var (name, parent, keys) in Tree)
            {
                var identity = Identity(name);
                var payload = Encoding.UTF8.GetBytes(name.PadRight(payloadBytesOf?.Invoke(name) ?? payloadBytes, '.'));
                var directory = Path.Combine(originRoot, identity);
                Directory.CreateDirectory(Path.Combine(directory, "content"));
                File.WriteAllBytes(Path.Combine(directory, "content", "payload.bin"), payload);
                var manifest = OriginFixture.ManifestBytes(identity, payload, manifestUnityVersion ?? OriginFixture.UnityVersion);
                File.WriteAllBytes(Path.Combine(directory, "transport.json"), manifest);
                units.Add(new ContentRevisionIndexUnitFile
                {
                    name = name, parent = parent, identity = identity, manifestSha256 = ContentDeliveryFiles.Sha256(manifest),
                    contentBytes = payload.Length, buildMilliseconds = 1,
                    roots = keys.Select(k => new ContentTransportIndexEntry
                        { logicalKey = k, kind = k.StartsWith("Scene") || k == "Boot" ? "Scene" : "Object", representation = "Full" }).ToArray()
                });
            }
            var file = new ContentRevisionIndexFile
            {
                version = 1, contentSet = OriginFixture.Set, revision = Revision, target = OriginFixture.Target,
                unityVersion = OriginFixture.UnityVersion, rootSchemaVersion = 2, bootstrapUnit = "boot", planDigest = new string('a', 64),
                units = units.ToArray(),
                duplication = new ContentRevisionDuplicationFile
                {
                    sources = new[] { new ContentRevisionDuplicatedSourceFile { guid = "gtexcommon", path = "Assets/Fx/Boot/TexCommon.png", units = new[] { "u1", "u2" } } }
                }
            };
            change?.Invoke(file);
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(file, true));
            var indexDirectory = Path.Combine(originRoot, Revision);
            Directory.CreateDirectory(indexDirectory);
            File.WriteAllBytes(Path.Combine(indexDirectory, ContentRevisionIndex.FileName), bytes);
            return bytes;
        }

        /// <summary>版 2 の head を字面の JSON で書く（製品の <see cref="ContentOriginHead.CreateUnits"/> を使わない）。</summary>
        internal static string HeadJson(string indexSha256, string revision = Revision, string path = Revision, string? form = "\"units\"",
            string version = "2") =>
            "{\"version\":" + version + ",\"contentSet\":\"" + OriginFixture.Set + "\",\"target\":\"" + OriginFixture.Target + "\",\"revision\":\"" + revision
            + "\"" + (form == null ? "" : ",\"form\":" + form) + ",\"manifestSha256\":\"" + indexSha256 + "\",\"path\":\"" + path + "\"}";

        internal static void WriteHead(string originRoot, string json)
        {
            var path = Path.Combine(originRoot, ".origin", OriginFixture.Set, OriginFixture.Target + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json);
        }

        internal static ContentUnitAcquisitionRequest Request(string indexSha256, string[] units, long budget = 1024 * 1024)
            => new(OriginFixture.Set, OriginFixture.Target, 2, Revision, indexSha256, units, budget);
    }

    /// <summary>照会した revision と、開いた相対 path（`&lt;entry の revision&gt;/&lt;path&gt;`）を記録する取得元の包み。</summary>
    internal sealed class RecordingOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;
        internal RecordingOrigin(IContentOrigin inner) => _inner = inner;
        public string Id => _inner.Id;
        internal List<string> Queries { get; } = new();
        internal List<string> Opened { get; } = new();

        public System.Threading.Tasks.Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, System.Threading.CancellationToken cancellationToken)
        {
            lock (Queries) Queries.Add(query.Revision ?? "(head)");
            return _inner.FindAsync(query, cancellationToken);
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry) => new Source(this, entry.Revision, _inner.OpenArtifacts(entry));

        /// <summary>索引の読みにも同じ記録を使う（取得元の root の相対 path）。</summary>
        internal IContentArtifactSource IndexSource(string originRoot) => new Source(this, null, new LocalContentArtifactSource(originRoot));

        private sealed class Source : IContentArtifactSource
        {
            private readonly RecordingOrigin _owner;
            private readonly string? _prefix;
            private readonly IContentArtifactSource _inner;
            internal Source(RecordingOrigin owner, string? prefix, IContentArtifactSource inner) { _owner = owner; _prefix = prefix; _inner = inner; }

            public System.Threading.Tasks.Task<Stream> OpenReadAsync(string relativePath, System.Threading.CancellationToken cancellationToken)
            {
                lock (_owner.Opened) _owner.Opened.Add(_prefix == null ? relativePath : _prefix + "/" + relativePath);
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }
}
