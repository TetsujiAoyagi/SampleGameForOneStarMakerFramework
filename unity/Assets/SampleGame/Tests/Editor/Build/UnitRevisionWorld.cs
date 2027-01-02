#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using Unity.Loading;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 単位に分けた revision の入口の test の世界。temp の取得元に単位の公開物（公開の索引の DTO と transport の manifest）を手で作り、
    /// 公開の取得で temp の cache に install する。木は common → boot → {group → u1, u2}、bootstrap は boot。content set は spring-full。
    /// </summary>
    internal sealed class UnitRevisionWorld : IDisposable
    {
        internal const string Revision = "20261205T000000000Z-0123456789abcdef0123456789abcdef";
        internal const string Set = "spring-full";
        internal const string Lan = "http://192.168.0.2:8080/content/";
        internal const long Budget = 1L << 30;

        internal static readonly (string Name, string Parent, (string Key, string Kind, string Guid)[] Roots)[] Tree =
        {
            ("common", "", new[] { ("ProbeState", "Object", "b1000000000000000000000000000001") }),
            ("boot", "common", new[] { ("Boot", "Scene", "b1000000000000000000000000000002") }),
            ("group", "boot", new[] { ("GroupData", "Object", "b1000000000000000000000000000003") }),
            ("u1", "group", new[] { ("SceneU1", "Scene", "b1000000000000000000000000000004"), ("TexU1", "Object", "b1000000000000000000000000000005") }),
            ("u2", "boot", new[] { ("SceneU2", "Scene", "b1000000000000000000000000000006"), ("TexU2", "Object", "b1000000000000000000000000000007") }),
        };

        private readonly List<UnityEngine.Object> _objects = new();

        internal UnitRevisionWorld(string declaration = Set)
        {
            Root = Path.Combine(Path.GetTempPath(), "osm-unit-entry", Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(Root);
            IndexBytes = Publish(declaration);
            IndexSha = Sha(IndexBytes);
        }

        internal string Root { get; }
        internal string Cache => Path.Combine(Root, "cache");
        internal string Origin => Path.Combine(Root, "origin");
        internal string SelectionPath => Path.Combine(Root, "selection.json");
        internal string PinPath => Path.Combine(Root, "pin.json");
        internal byte[] IndexBytes { get; }
        internal string IndexSha { get; }
        internal ContentCacheStore Store => new(Cache);
        internal static string Identity(string unit) => ContentRevisionIndex.UnitIdentity(Revision, unit);
        internal string IndexPath => Path.Combine(Origin, Revision, ContentRevisionIndex.FileName);

        public void Dispose()
        {
            foreach (var value in _objects)
                if (value != null) UnityEngine.Object.DestroyImmediate(value);
            if (Directory.Exists(Root)) Directory.Delete(Root, true);
        }

        /// <summary>launcher と同じ形の設定（手元の取得元 → LAN）。</summary>
        internal ContentAcquireSettings Settings(string lan = Lan, string pinPath = "", IReadOnlyList<ContentAcquisitionOrigin>? origins = null) =>
            new(Cache, Budget, Set, Origin, lan, origins ?? ContentOriginSettings.Origins(Origin, lan), SelectionPath, Array.Empty<string>(), pinPath);

        /// <summary>版 2 の head を字面の JSON で書く。</summary>
        internal void WriteHead()
        {
            var path = Path.Combine(Origin, ".origin", Set, VerifyPlayLauncher.Target + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "{\"version\":2,\"contentSet\":\"" + Set + "\",\"target\":\"" + VerifyPlayLauncher.Target + "\",\"revision\":\"" + Revision
                                    + "\",\"form\":\"units\",\"manifestSha256\":\"" + IndexSha + "\",\"path\":\"" + Revision + "\"}");
        }

        internal string WritePin(string revision, string digest)
        {
            File.WriteAllText(PinPath, "{\"version\":1,\"pins\":[{\"contentSet\":\"" + Set + "\",\"target\":\"" + VerifyPlayLauncher.Target
                                       + "\",\"revision\":\"" + revision + "\",\"manifestSha256\":\"" + digest + "\"}]}");
            return PinPath;
        }

        internal ContentPinRead Pin(string revision, string digest) => ContentPinFile.Read(WritePin(revision, digest), Set, VerifyPlayLauncher.Target);

        /// <summary>公開の取得で単位の組（祖先を含む）を cache に取る。</summary>
        internal async Task InstallUnitsAsync(params string[] units)
        {
            var result = await ContentUnitAcquisition.AcquireAsync(
                new ContentUnitAcquisitionRequest(Set, VerifyPlayLauncher.Target, 2, Revision, IndexSha, units, Budget),
                new LocalContentArtifactSource(Origin),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("fixture", Origin), ContentOriginTrust.AcceptDeclared) }, Store,
                CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
        }

        internal Task InstallBootstrapAsync() => InstallUnitsAsync("boot");

        /// <summary>目的 build を取得元に公開し、pin で cache に取って install の時刻を固定する。digest を返す。</summary>
        internal async Task<string> InstallWholeAsync(string revision, DateTime installedUtc)
        {
            var directory = Path.Combine(Origin, revision);
            var digest = WriteManifest(directory, revision, Set, "whole-" + revision);
            var result = await ContentAcquisition.AcquireAsync(
                new ContentAcquisitionRequest(Set, VerifyPlayLauncher.Target, 2, Budget, new ContentPin(revision, digest)),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("fixture", Origin), ContentOriginTrust.AcceptDeclared) }, Store,
                CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            var receipt = Path.Combine(Cache, "installed", Set, revision, "receipt.json");
            File.WriteAllText(receipt, Regex.Replace(File.ReadAllText(receipt), "\"installedUtc\"\\s*:\\s*\"[^\"]*\"",
                "\"installedUtc\":\"" + installedUtc.ToString("o") + "\""));
            return digest;
        }

        internal ContentBaseSelectionRead Record(DateTime selectedUtc, string? digest = null) => new(new ContentBaseSelectionEntry
        {
            cacheRoot = Cache, contentSet = Set, target = VerifyPlayLauncher.Target, revision = Revision, manifestSha256 = digest ?? IndexSha,
            form = "units", selectedUtc = selectedUtc.ToUniversalTime().ToString("O"),
        }, string.Empty);

        internal void RemoveInstalledUnit(string unit) => Directory.Delete(Path.Combine(Cache, "installed", Set, Identity(unit)), true);

        internal static DateTime At(int seconds) => new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);

        // ─── 公開物 ───

        private byte[] Publish(string declaration)
        {
            var units = new List<ContentRevisionIndexUnitFile>();
            foreach (var (name, parent, roots) in Tree)
            {
                var identity = Identity(name);
                var digest = WriteManifest(Path.Combine(Origin, identity), identity, declaration, "payload-" + name);
                units.Add(new ContentRevisionIndexUnitFile
                {
                    name = name, parent = parent, identity = identity, manifestSha256 = digest, contentBytes = ("payload-" + name).Length,
                    roots = roots.Select(x => new ContentTransportIndexEntry { logicalKey = x.Key, kind = x.Kind, representation = "Full" }).ToArray(),
                });
            }
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentRevisionIndexFile
            {
                version = 1, contentSet = Set, revision = Revision, target = VerifyPlayLauncher.Target, unityVersion = Application.unityVersion,
                rootSchemaVersion = 2, bootstrapUnit = "boot", planDigest = new string('d', 64), units = units.ToArray(),
            }, true));
            Directory.CreateDirectory(Path.Combine(Origin, Revision));
            File.WriteAllBytes(IndexPath, bytes);
            return bytes;
        }

        private static string WriteManifest(string directory, string revision, string declaration, string payloadText)
        {
            Directory.CreateDirectory(Path.Combine(directory, "content"));
            var payload = Encoding.UTF8.GetBytes(payloadText);
            File.WriteAllBytes(Path.Combine(directory, "content", "payload.bin"), payload);
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = Set, revision = revision, target = VerifyPlayLauncher.Target,
                unityVersion = Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = Sha(payload) } },
                declaration = new ContentManifestDeclaration
                {
                    name = declaration, representation = "Full",
                    runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "world:cellCompanionSet", value = "Full" } },
                },
            };
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            File.WriteAllBytes(Path.Combine(directory, "transport.json"), bytes);
            return Sha(bytes);
        }

        internal static string Sha(byte[] value)
        {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(value)).Replace("-", "").ToLowerInvariant();
        }

        // ─── 起動の登録の fake の native（AC-C6） ───

        internal List<string> NativeLog { get; } = new();

        internal IContentNativeDirectory Native(string unit)
        {
            var (_, _, roots) = Tree.Single(x => x.Name == unit);
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            root.Initialize(Identity(unit), VerifyPlayLauncher.Target, roots.Select(x => Entry(x.Key, x.Kind, x.Guid)).ToArray(),
                new BuildContentDeclaration(Set, "Full", Array.Empty<KeyValuePair<string, string>>()), null);
            _objects.Add(root);
            return new FakeNative(unit, NativeLog, root);
        }

        private static BuildContentEntry Entry(string key, string kind, string guid)
        {
            if (kind == "Scene")
            {
                object scene = default(LoadableSceneId);
                typeof(LoadableSceneId).GetField("m_SceneGUID", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(scene, new GUID(guid));
                return new BuildContentEntry(key, key + "-Full-" + guid.Substring(0, 6), "Full", (LoadableSceneId)scene);
            }
            object id = default(LoadableObjectId);
            typeof(LoadableObjectId).GetField("m_GUID", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(id, new GUID(guid));
            typeof(LoadableObjectId).GetField("m_LocalIdentifierInFile", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(id, 1001L);
            return new BuildContentEntry(key, key + "-Full-" + guid.Substring(0, 6) + "-1001", "Full",
                new Loadable<UnityEngine.Object>((LoadableObjectId)id), guid, 1001, AssetType.Texture);
        }

        private sealed class FakeNative : IContentNativeDirectory
        {
            private readonly string _name;
            private readonly List<string> _log;
            private readonly BuildContentRoot _root;
            internal FakeNative(string name, List<string> log, BuildContentRoot root) { _name = name; _log = log; _root = root; }

            public bool Register(string path) { _log.Add(_name + " register"); return true; }
            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() => _log.Add(_name + " unregister");
            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode) => throw new NotSupportedException();
            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => throw new NotSupportedException();
            public void Release(IContentAssetToken asset) { }
            public UniTask UnloadSceneAsync(IContentSceneToken scene) => UniTask.CompletedTask;
        }
    }
}
