#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位の列の登録の単体 test の組み立て。単位を temp の取得元に公開し、製品の単位の取得で temp の cache に install する（索引の写しも置く）。
    /// native は単位ごとに fake（登録・解除を共通の log に書く）で、root は索引の root と同じ entry を持つ合成の物。
    /// 木は common → boot → {group → u1, u2}。test が求めた時だけ boot の直下に独立した u3 を足す（既定の木は変えない）。
    /// 回収の順の test が求めた時だけ、u3 に加えて pair（boot の直下）・u4（pair の子）・u5（u1 の子）を足す。
    /// </summary>
    internal sealed class UnitRegistrationFixture
    {
        internal const string Set = "s44set";
        internal const string Revision = "20261204T000000000Z-0123456789abcdef0123456789abcdef";
        internal const string Target = "StandaloneWindows64-Player";
        internal const string UnityVersion = "6000.6.9f1";

        internal static readonly (string Name, string Parent, (string Key, BuildContentKind Kind, string Guid)[] Roots)[] Tree =
        {
            ("common", "", new[] { ("ProbeState", BuildContentKind.Object, "a1000000000000000000000000000001") }),
            ("boot", "common", new[] { ("Boot", BuildContentKind.Scene, "a1000000000000000000000000000002") }),
            ("group", "boot", new[] { ("GroupData", BuildContentKind.Object, "a1000000000000000000000000000003") }),
            ("u1", "group", new[] { ("SceneU1", BuildContentKind.Scene, "a1000000000000000000000000000004"), ("TexU1", BuildContentKind.Object, "a1000000000000000000000000000005") }),
            ("u2", "boot", new[] { ("SceneU2", BuildContentKind.Scene, "a1000000000000000000000000000006"), ("TexU2", BuildContentKind.Object, "a1000000000000000000000000000007") }),
        };

        /// <summary>既定の木に、boot の直下の独立した単位 u3 を足した木（予算の対照の test が使う）。</summary>
        internal static readonly (string Name, string Parent, (string Key, BuildContentKind Kind, string Guid)[] Roots)[] TreeWithU3 =
            Tree.Concat(new[] { ("u3", "boot", new[] { ("SceneU3", BuildContentKind.Scene, "a1000000000000000000000000000008") }) }).ToArray();

        /// <summary>u3 の木に pair・u4・u5 を足した木（回収の順の test が使う）。索引の順は common, boot, group, pair, u2, u3, u1, u4, u5。</summary>
        internal static readonly (string Name, string Parent, (string Key, BuildContentKind Kind, string Guid)[] Roots)[] TreeWithPair =
            TreeWithU3.Concat(new[]
            {
                ("pair", "boot", new[] { ("PairData", BuildContentKind.Object, "a1000000000000000000000000000009") }),
                ("u4", "pair", new[] { ("SceneU4", BuildContentKind.Scene, "a100000000000000000000000000000a") }),
                ("u5", "u1", new[] { ("SceneU5", BuildContentKind.Scene, "a100000000000000000000000000000b") }),
            }).ToArray();

        private readonly List<UnityEngine.Object> _objects = new();

        private UnitRegistrationFixture(string root, string indexSha,
            (string Name, string Parent, (string Key, BuildContentKind Kind, string Guid)[] Roots)[] tree)
        { Root = root; IndexSha = indexSha; Units = tree; }

        private static (string Name, string Parent, (string Key, BuildContentKind Kind, string Guid)[] Roots)[] TreeFor(bool withU3, bool withPair)
            => withPair ? TreeWithPair : withU3 ? TreeWithU3 : Tree;

        /// <summary>この fixture の木（索引の単位の順）。</summary>
        internal (string Name, string Parent, (string Key, BuildContentKind Kind, string Guid)[] Roots)[] Units { get; }

        /// <summary>単位の content の bytes（公開した payload.bin の大きさ。fixture の固定値で、製品の method で算出しない）。</summary>
        internal static long PayloadBytes(string unit) => Encoding.UTF8.GetByteCount(PayloadText(unit));

        // u4 だけは大きくする: 回収の順の test（先に回収する列の 2 つを消して初めて u4 が入る予算）が、installed の directory の大きさで
        // 「group・u1・u2 のどの 1 つを消しても収まらず、どの 2 つを消せば収まる」を組めるように（directory は payload に加えて単位ごとの
        // metadata を持つので、payload の差だけでは足りない）。u4 を取る木は回収の順の test の物だけ。
        private static string PayloadText(string unit) => unit == "u4" ? "payload-u4-" + new string('w', 500) : "payload-" + unit;

        internal string Root { get; }
        internal string CacheRoot => Path.Combine(Root, "cache");
        internal string Origin => Path.Combine(Root, "origin");
        internal string IndexSha { get; }
        internal ContentCacheStore Store => new(CacheRoot);
        internal List<string> Log { get; } = new();
        internal Dictionary<string, OverlayRegistrationFixture.LayerNative> Natives { get; } = new();

        internal static string Identity(string unit) => ContentRevisionIndex.UnitIdentity(Revision, unit);

        /// <summary>単位の root に足す entry（索引の root と native の root の両方に入る）。表現を Full 以外にできる。</summary>
        internal readonly struct ExtraRoot
        {
            internal ExtraRoot(string unit, string key, BuildContentKind kind, string representation, string guid)
            { Unit = unit; Key = key; Kind = kind; Representation = representation; Guid = guid; }
            internal string Unit { get; }
            internal string Key { get; }
            internal BuildContentKind Kind { get; }
            internal string Representation { get; }
            internal string Guid { get; }
        }

        /// <param name="acquire">cache に取る単位（祖先は自動）。既定は全ての単位（u1 と u2）。</param>
        /// <param name="extra">単位の root に足す entry（既定は無し）。</param>
        /// <param name="withU3">boot の直下に独立した単位 u3 を足した木で公開する（既定は足さない）。</param>
        /// <param name="withPair">u3 に加えて pair・u4・u5 を足した木（<see cref="TreeWithPair"/>）で公開する（既定は足さない）。</param>
        /// <param name="indexUnityVersion">索引に書く Unity の版（既定は単位の manifest と同じ <see cref="UnityVersion"/>）。</param>
        internal static async Task<UnitRegistrationFixture> CreateAsync(IReadOnlyList<string>? acquire = null, IReadOnlyList<ExtraRoot>? extra = null,
            bool withU3 = false, bool withPair = false, string indexUnityVersion = UnityVersion)
        {
            var root = Path.Combine(Path.GetTempPath(), "osm-s44b1-units", Guid.NewGuid().ToString("N").Substring(0, 10));
            var origin = Path.Combine(root, "origin");
            extra ??= Array.Empty<ExtraRoot>();
            var tree = TreeFor(withU3, withPair);
            var index = Publish(origin, extra, tree, indexUnityVersion);
            var sha = ContentDeliveryFiles.Sha256(index);
            var fixture = new UnitRegistrationFixture(root, sha, tree);
            var result = await ContentUnitAcquisition.AcquireAsync(
                new ContentUnitAcquisitionRequest(Set, Target, 2, Revision, sha, acquire ?? new[] { "u1", "u2" }, 1024 * 1024),
                new LocalContentArtifactSource(origin), new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("o", origin), ContentOriginTrust.AcceptDeclared) },
                fixture.Store, CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            foreach (var (name, _, roots) in tree)
                fixture.Natives[name] = new OverlayRegistrationFixture.LayerNative(name, fixture.Log)
                {
                    Root = fixture.NewRoot(Identity(name), roots.Select(x => Entry(x.Key, x.Kind, x.Guid))
                        .Concat(extra.Where(x => x.Unit == name).Select(x => x.Kind == BuildContentKind.Scene
                            ? OverlayRegistrationFixture.SceneEntry(x.Key, x.Representation, x.Guid)
                            : OverlayRegistrationFixture.ObjectEntry(x.Key, x.Representation, x.Guid))).ToArray())
                };
            return fixture;
        }

        internal static BuildContentEntry Entry(string key, BuildContentKind kind, string guid)
            => kind == BuildContentKind.Scene ? OverlayRegistrationFixture.SceneEntry(key, "Full", guid) : OverlayRegistrationFixture.ObjectEntry(key, "Full", guid);

        internal BuildContentRoot NewRoot(string identity, IReadOnlyList<BuildContentEntry> entries, string? declarationName = "purpose")
        {
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            var declaration = declarationName == null ? null
                : new BuildContentDeclaration(declarationName, "Full", Array.Empty<KeyValuePair<string, string>>());
            root.Initialize(identity, Target, entries, declaration, null);
            _objects.Add(root);
            return root;
        }

        internal VerifiedRevisionUnits Verify(params string[] units)
            => InstalledRevisionUnits.Verify(Store, Set, Revision, IndexSha, units, Target);

        internal ContentDirectorySession Register(params string[] units)
            => ContentDirectorySession.RegisterVerifiedUnits(Verify(units), name => Natives[name]);

        internal string UnitRoot(string unit) => Path.Combine(CacheRoot, "installed", Set, Identity(unit));

        /// <summary>どの単位の登録の予約も gate に残っていないか（単位ごとの削除の許可が取れるか）。</summary>
        internal bool NoReservation()
        {
            foreach (var (name, _, _) in Units)
            {
                if (!Directory.Exists(UnitRoot(name))) continue;
                if (!ContentRevisionGate.TryAcquireDelete(Identity(name), Target, Path.Combine(UnitRoot(name), "content"), out var lease, out _)) return false;
                lease!.Dispose();
            }
            return true;
        }

        internal async Task CleanupAsync()
        {
            if (ContentDirectoryLayers.HasPendingRollback)
            {
                foreach (var native in Natives.Values) native.FailUnregisterCount = 0;
                var session = Register("common");
                await session.CloseAsync();
            }
            foreach (var value in _objects)
                if (value != null) UnityEngine.Object.DestroyImmediate(value);
            if (Directory.Exists(Root)) Directory.Delete(Root, true);
        }

        internal static async Task WithAsync(Func<UnitRegistrationFixture, Task> body, IReadOnlyList<string>? acquire = null,
            IReadOnlyList<ExtraRoot>? extra = null, bool withU3 = false, bool withPair = false)
        {
            var fixture = await CreateAsync(acquire, extra, withU3, withPair);
            try { await body(fixture); }
            finally { await fixture.CleanupAsync(); }
        }

        // 単位の公開物（transport.json と content/payload.bin）と索引を取得元の root に書き、索引の bytes を返す。
        private static byte[] Publish(string origin, IReadOnlyList<ExtraRoot> extra,
            (string Name, string Parent, (string Key, BuildContentKind Kind, string Guid)[] Roots)[] tree, string indexUnityVersion)
        {
            var units = new List<ContentRevisionIndexUnitFile>();
            foreach (var (name, parent, roots) in tree)
            {
                var identity = Identity(name);
                var payload = Encoding.UTF8.GetBytes(PayloadText(name));
                Directory.CreateDirectory(Path.Combine(origin, identity, "content"));
                File.WriteAllBytes(Path.Combine(origin, identity, "content", "payload.bin"), payload);
                var manifest = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentTransportManifest
                {
                    version = 1, product = "OneStarMaker", contentSet = Set, revision = identity, target = Target, unityVersion = UnityVersion,
                    rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                    files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = ContentDeliveryFiles.Sha256(payload) } },
                }));
                File.WriteAllBytes(Path.Combine(origin, identity, "transport.json"), manifest);
                units.Add(new ContentRevisionIndexUnitFile
                {
                    name = name, parent = parent, identity = identity, manifestSha256 = ContentDeliveryFiles.Sha256(manifest), contentBytes = payload.Length,
                    roots = roots.Select(x => new ContentTransportIndexEntry { logicalKey = x.Key, kind = x.Kind.ToString(), representation = "Full" })
                        .Concat(extra.Where(x => x.Unit == name)
                            .Select(x => new ContentTransportIndexEntry { logicalKey = x.Key, kind = x.Kind.ToString(), representation = x.Representation }))
                        .ToArray()
                });
            }
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentRevisionIndexFile
            {
                version = 1, contentSet = Set, revision = Revision, target = Target, unityVersion = indexUnityVersion, rootSchemaVersion = 2,
                bootstrapUnit = "boot", planDigest = new string('b', 64), units = units.ToArray()
            }, true));
            Directory.CreateDirectory(Path.Combine(origin, Revision));
            File.WriteAllBytes(Path.Combine(origin, Revision, ContentRevisionIndex.FileName), bytes);
            return bytes;
        }
    }
}
