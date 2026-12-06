#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.ContentUnitProbes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace OneStarMaker.Tests.Editor.ContentUnits
{
    /// <summary>
    /// 単位の build の Play の検証の合成 fixture（docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「製品の経路で単位を作って載せる」）。asset は commit 済みで、GUID は .meta の値に固定する
    /// （下の <see cref="Guids"/>）。folder の木は 27 章の軸 B の形で、host の root が <see cref="Root"/>、Common の folder が `Common`。
    /// SceneResourceMap は asset にせず、build の case が memory の中に作る（<see cref="CreateMap"/>）。SceneGraph の Editor の機能は
    /// project の全ての SceneResource を走査するので、fixture の node を asset にすると製品の graph の作業に混ざる。
    /// texture は Texture2D の .asset（CPU で読める、mip なし、RGBA32）。png は Git LFS で管理され、source の遮断の patch で消せない。
    /// 値（probe の tag と値、texture の幅・高さ・pixel）は下の定数が正で、<see cref="Author"/> がこの定数から asset を作った。
    /// </summary>
    internal static class ContentUnitFixture
    {
        internal const string Root = "Assets/OneStarMaker/Tests/Editor/ContentUnits/Fixture";
        internal const string CommonFolder = Root + "/Common";
        internal const string GroupFolder = Root + "/Boot/Group";

        internal const string ProbeStatePath = CommonFolder + "/ProbeState.asset";
        internal const string BootPath = Root + "/Boot/Boot.unity";
        internal const string TexCommonPath = Root + "/Boot/TexCommon.asset";
        internal const string GroupDataPath = GroupFolder + "/GroupData.asset";
        internal const string SceneU1Path = GroupFolder + "/U1/SceneU1.unity";
        internal const string TexU1Path = GroupFolder + "/U1/TexU1.asset";
        internal const string SceneU2Path = Root + "/Boot/U2/SceneU2.unity";
        internal const string TexU2Path = Root + "/Boot/U2/TexU2.asset";

        // node（= 単位の名前）。SceneResourceMap の graph は Boot → {Group → U1, U2}。
        internal const string Boot = "Boot";
        internal const string Group = "Group";
        internal const string U1 = "U1";
        internal const string U2 = "U2";
        internal static readonly string[] Units = { "common", Boot, Group, U1, U2 };

        // 付随 asset の logical key（`<所有 node>:<名前>`）。
        internal static string ProbeStateKey => AttachedAssetDescription.LogicalKey(Boot, "ProbeState");
        internal static string GroupDataKey => AttachedAssetDescription.LogicalKey(Group, "GroupData");
        internal static string TexU1Key => AttachedAssetDescription.LogicalKey(U1, "TexU1");
        internal static string TexU2Key => AttachedAssetDescription.LogicalKey(U2, "TexU2");
        /// <summary>TexCommon を Boot の付随 asset にした map（<see cref="CreateMap(List{UnityEngine.Object}, bool)"/> の第 2 引数）だけの key。</summary>
        internal static string TexCommonKey => AttachedAssetDescription.LogicalKey(Boot, "TexCommon");

        // probe の固定値。
        internal const string ProbeStateTag = "common-state";
        internal const int ProbeStateValue = 11;
        internal const string GroupDataTag = "group-data";
        internal const int GroupDataValue = 22;
        internal const string BootTag = "boot";
        internal const int BootValue = 101;
        internal const string U1Tag = "u1";
        internal const int U1Value = 201;
        internal const string U2Tag = "u2";
        internal const int U2Value = 301;

        /// <summary>texture の固定値（幅・高さ・pixel の式）。pixel の hash は <see cref="PixelSha256"/>。</summary>
        internal static readonly (string Path, int Width, int Height, Func<int, int, Color32> Pixel)[] Textures =
        {
            (TexCommonPath, 8, 4, (x, y) => new Color32((byte)(x * 32), (byte)(y * 64), 200, 255)),
            (TexU1Path, 4, 4, (x, y) => new Color32((byte)(255 - x * 40), 16, (byte)(y * 50), 255)),
            (TexU2Path, 4, 8, (x, y) => new Color32(10, (byte)(x * 60), (byte)(255 - y * 30), 255)),
        };

        /// <summary>fixture の asset の GUID（commit した .meta の値）。source の遮断の確認はこの GUID が AssetDatabase で読めないことを見る。</summary>
        internal static readonly IReadOnlyDictionary<string, string> Guids = new Dictionary<string, string>
        {
            [ProbeStatePath] = "7299770c290f59f41b63e9ee03a5a787",
            [BootPath] = "58b821ac14db52f42acd6f5aa1bf013a",
            [TexCommonPath] = "de433dcdae2ebb048ab82b9b63976363",
            [GroupDataPath] = "31536def0c93eea4ca9d402283a24637",
            [SceneU1Path] = "36a8c1dada0452144bbcd1b53cf38e6a",
            [TexU1Path] = "271c0e5cd1856884ba554d4f7342e926",
            [SceneU2Path] = "ba4a42b05dd38da4799e8bee93ed51bd",
            [TexU2Path] = "2498f2b9ad807b8479dee02673af5166",
        };

        /// <summary>pixel の hash: GetPixels32 の並び（下の行から、行の中は左から）の r, g, b, a の bytes の SHA-256（小文字の hex）。</summary>
        internal static string PixelSha256(Color32[] pixels)
        {
            var bytes = new byte[pixels.Length * 4];
            for (var i = 0; i < pixels.Length; i++)
            {
                bytes[i * 4] = pixels[i].r;
                bytes[i * 4 + 1] = pixels[i].g;
                bytes[i * 4 + 2] = pixels[i].b;
                bytes[i * 4 + 3] = pixels[i].a;
            }
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(bytes).Select(x => x.ToString("x2")));
        }

        /// <summary>式から作った固定の pixel の列（<see cref="Texture2D.GetPixels32()"/> と同じ並び）。</summary>
        internal static Color32[] ExpectedPixels(string path)
        {
            var t = Textures.Single(x => x.Path == path);
            var pixels = new Color32[t.Width * t.Height];
            for (var y = 0; y < t.Height; y++)
                for (var x = 0; x < t.Width; x++)
                    pixels[y * t.Width + x] = t.Pixel(x, y);
            return pixels;
        }

        /// <summary>adapter の入力（§5 の合成 fixture）。境界の node は全ての node、bootstrap は Boot、Group の folder は明示。</summary>
        internal static SceneResourceUnitLayoutInput LayoutInput() => new(new[] { Boot, Group, U1, U2 }, Boot, new[] { Root }, CommonFolder,
            new Dictionary<string, string> { [Group] = GroupFolder });

        /// <summary>
        /// memory の SceneResourceMap（graph は Boot → {Group → U1, U2}）。Boot の付随 asset は ProbeState、Group は Scene を持たない論理 node で
        /// GroupData を付随 asset に持つ。U1・U2 は TexU1・TexU2。作った物は <paramref name="created"/> に足す（呼び手が破棄する）。
        /// </summary>
        /// <param name="texCommonIsBootRoot">
        /// 真なら TexCommon も Boot の付随 asset（root）にする（S4-4b-4 の上書きの case だけ。上書きの計画の合成の場合は TexCommon を Boot の root に数える）。
        /// 偽（既定）は S4-4b-1〜S4-4b-3 の case の形のまま。
        /// </param>
        internal static SceneResourceMap CreateMap(List<UnityEngine.Object> created, bool texCommonIsBootRoot = false)
        {
            SceneResource Node(string identity, LoadType load, string? scenePath, string attachedName, string attachedPath,
                string? secondName = null, string? secondPath = null)
            {
                var resource = ScriptableObject.CreateInstance<SceneResource>();
                created.Add(resource);
                resource.Identity = identity;
                // Scene の payload を持たない論理 node（Group）も、payload の無い description を持つ（description の無い node は materializer が拒む）。
                Set(resource, "_sceneAssetDescription", new SceneAssetDescription(identity, load, scenePath == null ? new List<AssetPayload>()
                    : new List<AssetPayload> { new(string.Empty, new AssetReference(Guid(scenePath))) }));
                var attached = new List<AttachedAssetDescription>
                {
                    new(attachedName, new List<AssetPayload> { new(string.Empty, new AssetReference(Guid(attachedPath))) })
                };
                if (secondName != null && secondPath != null)
                    attached.Add(new AttachedAssetDescription(secondName, new List<AssetPayload> { new(string.Empty, new AssetReference(Guid(secondPath))) }));
                Set(resource, "_attachedAssets", attached);
                return resource;
            }

            var boot = texCommonIsBootRoot
                ? Node(Boot, LoadType.NecessaryAlways, BootPath, "ProbeState", ProbeStatePath, "TexCommon", TexCommonPath)
                : Node(Boot, LoadType.NecessaryAlways, BootPath, "ProbeState", ProbeStatePath);
            var group = Node(Group, LoadType.OnDemand, null, "GroupData", GroupDataPath);
            var u1 = Node(U1, LoadType.OnDemand, SceneU1Path, "TexU1", TexU1Path);
            var u2 = Node(U2, LoadType.OnDemand, SceneU2Path, "TexU2", TexU2Path);
            Link(boot, group, u2);
            Link(group, u1);
            var map = ScriptableObject.CreateInstance<SceneResourceMap>();
            created.Add(map);
            Set(map, "_sceneResources", new List<SceneResource> { boot, group, u1, u2 });
            map.RebuildDictionary();
            return map;
        }

        private static void Link(SceneResource parent, params SceneResource[] children)
        {
            Set(parent, "_children", children.ToList());
            foreach (var child in children) child.Parent = parent;
        }

        internal static string Guid(string path) => Guids[path].Length != 0 ? Guids[path]
            : throw new InvalidOperationException("The fixture GUID of " + path + " is not recorded.");

        private static void Set(object target, string field, object value) => target.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);

        /// <summary>
        /// fixture の asset を定数から作る（一度だけ実行し、結果の asset と .meta を commit した。作り直す時は folder を消してから呼び、
        /// <see cref="Guids"/> を新しい .meta の値に直す）。Scene の material は Scene の中に置き（asset にしない）、TexCommon を直接参照する。
        /// </summary>
        internal static string Author()
        {
            if (AssetDatabase.IsValidFolder(Root)) throw new InvalidOperationException(Root + " exists; delete it before authoring again.");
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("An open scene has unsaved changes.");
            foreach (var folder in new[] { CommonFolder, Root + "/Boot/U2", GroupFolder + "/U1" }) CreateFolders(folder);

            CreateState(ProbeStatePath, ProbeStateTag, ProbeStateValue);
            CreateState(GroupDataPath, GroupDataTag, GroupDataValue);
            foreach (var t in Textures)
            {
                var texture = new Texture2D(t.Width, t.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                texture.SetPixels32(ExpectedPixels(t.Path));
                texture.Apply(false, false);
                AssetDatabase.CreateAsset(texture, t.Path);
            }
            AssetDatabase.SaveAssets();

            var shader = Shader.Find("Unlit/Texture");
            if (shader == null) throw new InvalidOperationException("The built-in shader Unlit/Texture is not found.");
            var texCommon = AssetDatabase.LoadAssetAtPath<Texture2D>(TexCommonPath);
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                CreateScene(BootPath, "BootRoot", BootTag, BootValue, null, "", "");
                CreateScene(SceneU1Path, "U1Root", U1Tag, U1Value, () => new Material(shader) { name = "MatU1", mainTexture = texCommon }, ProbeStateKey, GroupDataKey);
                CreateScene(SceneU2Path, "U2Root", U2Tag, U2Value, () => new Material(shader) { name = "MatU2", mainTexture = texCommon }, "", "");
            }
            finally
            {
                if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            AssetDatabase.SaveAssets();
            return string.Join("\n", Guids.Keys.Select(x => x + " " + AssetDatabase.AssetPathToGUID(x)));
        }

        private static void CreateFolders(string path)
        {
            var parts = path.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static void CreateState(string path, string tag, int value)
        {
            var state = ScriptableObject.CreateInstance<ProbeState>();
            var so = new SerializedObject(state);
            so.FindProperty("_tag").stringValue = tag;
            so.FindProperty("_value").intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(state, path);
        }

        // material は新しい Scene を開いた後に作る（NewScene の Single は参照の無い memory の物を破棄する）。
        private static void CreateScene(string path, string rootName, string tag, int value, Func<Material>? material, string stateKey, string groupKey)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject(rootName);
            if (material != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                go.AddComponent<MeshRenderer>().sharedMaterial = material();
            }
            var probe = go.AddComponent<UnitProbe>();
            var so = new SerializedObject(probe);
            so.FindProperty("_tag").stringValue = tag;
            so.FindProperty("_value").intValue = value;
            so.FindProperty("_stateKey").stringValue = stateKey;
            so.FindProperty("_groupKey").stringValue = groupKey;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene, path)) throw new InvalidOperationException("Scene save failed: " + path);
        }

        /// <summary>source の遮断で消す file（fixture の asset と .meta、folder の .meta）。driver の patch はこの集合を消す。</summary>
        internal static IEnumerable<string> SourceFiles(string projectRoot) => Directory
            .GetFiles(Path.Combine(projectRoot, Root.Replace('/', Path.DirectorySeparatorChar)), "*", SearchOption.AllDirectories)
            .Concat(new[] { Path.Combine(projectRoot, Root.Replace('/', Path.DirectorySeparatorChar) + ".meta") });
    }
}
