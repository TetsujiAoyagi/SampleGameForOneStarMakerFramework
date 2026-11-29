#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using E = OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateExpected;

namespace OneStarMaker.Tests.Editor.Spikes.LateRegistration
{
    /// <summary>
    /// load の後の登録のスパイクの fixture（HANDOFF §2.1.1、§3）。上書きの登録のスパイク（git の commit a304963b の OverlayFixture）を写し、
    /// B にだけある Scene `SceneLate` を足した。folder・固定 GUID の決め方・shader の名前・marker は a304963b と同じにして、P1〜P3 の
    /// 照合の前提（layout の path と GUID）を変えない。各 asset を一度 Unity に作らせ、.meta の GUID を名前から決まる値に置き換えてから
    /// 最終の path に書く。v1 で作り、A の build の後に <see cref="ApplyV2"/> で SceneEdit と EditedTex を同じ GUID のまま書き換え、SceneLate を足す。
    /// fixture の folder は marker で所有を示し、marker の無い folder には触れない。第 1 process の終わりに必ず消す。
    /// probe の component は test 用 assembly の型を参照せず、.meta の GUID から引いた MonoScript の class で付ける（asmdef の参照を足さない）。
    /// </summary>
    internal sealed class LateFixture
    {
        public const string Folder = "Assets/OsmSpikeOvl";
        private const string Stage = Folder + "/_stage";
        private const string MarkerName = "osm-spike-ovl.marker";
        private const string MarkerText = "osm-spike-ovl fixture; deleted at the end of the first process";

        // probe の script の .meta の GUID（Tests/Spikes/OverlayProbes/Probe*.cs.meta。a304963b から同じ GUID で戻した）。
        public static readonly IReadOnlyDictionary<string, string> ProbeGuids = new Dictionary<string, string>
        {
            [E.BaseOnly] = "eeb7b9b0c3fe4401b6d99aecac3954dc",
            [E.OverlayOnly] = "03a6133f5c4c49a4ac67c652b6335e45",
            [E.Both] = "9b4e586bacd946d1b8262b81de972dec",
        };

        public static string SharedShader => Folder + "/SharedShader.shader";
        public static string SharedTex => Folder + "/SharedTex.png";
        public static string SharedMat => Folder + "/SharedMat.mat";
        public static string EditedTex => Folder + "/EditedTex.png";
        public static string EditedMat => Folder + "/EditedMat.mat";
        public static string KeepTex => Folder + "/KeepTex.png";
        public static string KeepMat => Folder + "/KeepMat.mat";
        public static string SharedPrefab => Folder + "/SharedPrefab.prefab";
        public static string SceneKeep => Folder + "/SceneKeep.unity";
        public static string SceneEdit => Folder + "/SceneEdit.unity";
        public static string SceneLate => Folder + "/SceneLate.unity";
        // A の root と B の root は別の固定 GUID の別の asset にする（同じ asset を書き換えると A の handle が B の root を返しうる。HANDOFF N1 (5)）。
        public static string RootPath(string directory) => Folder + "/Root_" + directory + ".asset";

        public static string PathOf(string item) => item switch
        {
            E.SharedShader => SharedShader, E.SharedTex => SharedTex, E.SharedMat => SharedMat, E.EditedTex => EditedTex, E.EditedMat => EditedMat,
            E.KeepTex => KeepTex, E.KeepMat => KeepMat, E.SharedPrefab => SharedPrefab, E.SceneKeep => SceneKeep, E.SceneEdit => SceneEdit, E.SceneLate => SceneLate,
            _ => throw new ArgumentException("No fixture path for " + item),
        };

        private static string Disk(string assetPath) => Path.Combine(Path.GetDirectoryName(Application.dataPath)!, assetPath);

        public static bool Exists => Directory.Exists(Disk(Folder)) || File.Exists(Disk(Folder) + ".meta");

        /// <summary>前回の異常終了の残りを、自分の marker がある時だけ消す。marker が無ければ何も消さずに投げる（HANDOFF N3 (1)）。</summary>
        public static bool RemoveLeftovers()
        {
            if (!Exists) return false;
            var marker = Path.Combine(Disk(Folder), MarkerName);
            if (!File.Exists(marker) || File.ReadAllText(marker) != MarkerText)
                throw new InvalidOperationException(Folder + " exists without the spike marker; not touching it.");
            Delete();
            return true;
        }

        public static void Delete()
        {
            AssetDatabase.DeleteAsset(Folder);
            if (Directory.Exists(Disk(Folder))) Directory.Delete(Disk(Folder), true);
            if (File.Exists(Disk(Folder) + ".meta")) File.Delete(Disk(Folder) + ".meta");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>v1 の fixture を作る。Scene の作成は開いている Scene を置き換えるので、未保存の Scene があれば始めない。</summary>
        public void CreateV1()
        {
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("An open scene has unsaved changes; the fixture does not replace it.");
            AssetDatabase.CreateFolder("Assets", "OsmSpikeOvl");
            File.WriteAllText(Path.Combine(Disk(Folder), MarkerName), MarkerText);
            AssetDatabase.CreateFolder(Folder, "_stage");

            CreateTexture(SharedTex, Png(E.PatternSize, (x, y) => E.PatternPixel(1, x, y)));
            CreateTexture(KeepTex, Png(E.PatternSize, (x, y) => E.PatternPixel(2, x, y)));
            CreateTexture(EditedTex, Solid(E.V1));
            File.WriteAllText(Disk(Stage + "/SharedShader.shader"), ShaderSource);
            AssetDatabase.ImportAsset(Stage + "/SharedShader.shader", ImportAssetOptions.ForceSynchronousImport);
            Commit(Stage + "/SharedShader.shader", SharedShader);
            var shared = CreateMaterial(SharedMat, SharedTex);
            var edited = CreateMaterial(EditedMat, EditedTex);
            var keep = CreateMaterial(KeepMat, KeepTex);
            CreatePrefab(shared);
            // Scene は prefab instance を置かず、Scene 内の Renderer が material を直接参照する（HANDOFF §2.1.1 の参照の図）。
            WithScenes(() =>
            {
                CreateScene(SceneKeep, E.SceneKeep, E.Single, new[] { shared, edited, keep });
                CreateScene(SceneEdit, E.SceneEdit, E.V1, new[] { shared, edited });
            });
            AssetDatabase.DeleteAsset(Stage);
        }

        /// <summary>
        /// source を v2 に変える。SceneEdit と EditedTex を同じ GUID のまま書き換え、B にだけある SceneLate を足す。他の asset には触れない
        /// （HANDOFF §2.1 の A / B）。SceneLate は A の build の後に作るので、A の layout には載らない（P5 が確かめる）。
        /// </summary>
        public void ApplyV2()
        {
            // EditedTex は .meta（GUID と import の設定）を残し、pixel だけを v2 の単色にして import し直す。
            File.WriteAllBytes(Disk(EditedTex), Solid(E.V2));
            AssetDatabase.ImportAsset(EditedTex, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            AssetDatabase.CreateFolder(Folder, "_stage");
            var shared = AssetDatabase.LoadAssetAtPath<Material>(SharedMat);
            var edited = AssetDatabase.LoadAssetAtPath<Material>(EditedMat);
            WithScenes(() =>
            {
                CreateScene(SceneEdit, E.SceneEdit, E.V2, new[] { shared, edited });
                CreateScene(SceneLate, E.SceneLate, E.V2, new[] { shared, edited });
            });
            AssetDatabase.DeleteAsset(Stage);
        }

        /// <summary>build の root（呼び出し側が作った ScriptableObject）を固定 GUID で置く。</summary>
        public string AddRoot(string directory, ScriptableObject root)
        {
            AssetDatabase.CreateFolder(Folder, "_stage");
            var stagePath = Stage + "/" + Path.GetFileName(RootPath(directory));
            AssetDatabase.CreateAsset(root, stagePath);
            AssetDatabase.SaveAssets();
            Commit(stagePath, RootPath(directory));
            AssetDatabase.DeleteAsset(Stage);
            return RootPath(directory);
        }

        /// <summary>fixture の folder からの相対 path の MD5（a304963b と同じ規則。HANDOFF §2.1.1）。</summary>
        public static string FixedGuid(string finalPath)
        {
            using var md5 = MD5.Create();
            var relative = finalPath.Substring(Folder.Length + 1);
            return string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes("osm-spike-ovl/" + relative)).Select(x => x.ToString("x2")));
        }

        private static void WithScenes(Action create)
        {
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try { create(); }
            finally
            {
                if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        // 読める・圧縮しない・mip なしの texture。版と「壊れた」の判定に load 後の pixel の sha256 を使う（HANDOFF §2.1.1）。
        private void CreateTexture(string finalPath, byte[] png)
        {
            var stagePath = Stage + "/" + Path.GetFileName(finalPath);
            File.WriteAllBytes(Disk(stagePath), png);
            AssetDatabase.ImportAsset(stagePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(stagePath);
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Commit(stagePath, finalPath);
        }

        private Material CreateMaterial(string finalPath, string texturePath)
        {
            var mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(SharedShader));
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            var stagePath = Stage + "/" + Path.GetFileName(finalPath);
            AssetDatabase.CreateAsset(mat, stagePath);
            AssetDatabase.SaveAssets();
            Commit(stagePath, finalPath);
            return AssetDatabase.LoadAssetAtPath<Material>(finalPath);
        }

        private void CreatePrefab(Material material)
        {
            var stagePath = Stage + "/SharedPrefab.prefab";
            var go = Body(E.RootName(E.SharedPrefab, E.Single), new[] { material }, E.Probes(E.SharedPrefab, E.Single));
            try { PrefabUtility.SaveAsPrefabAsset(go, stagePath); }
            finally { UnityEngine.Object.DestroyImmediate(go); }
            Commit(stagePath, SharedPrefab);
        }

        private void CreateScene(string finalPath, string item, string version, Material[] materials)
        {
            var stagePath = Stage + "/" + Path.GetFileName(finalPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Body(E.RootName(item, version), materials, E.Probes(item, version));
            if (!EditorSceneManager.SaveScene(scene, stagePath)) throw new InvalidOperationException("Scene save failed: " + finalPath);
            // stage の Scene を消す前に別の空の Scene へ移る。
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Commit(stagePath, finalPath);
        }

        // probe を持つ GameObject。Transform・MeshFilter・MeshRenderer の後に、期待の並びの順で probe を付ける（HANDOFF §2.1.1）。
        private static GameObject Body(string name, Material[] materials, IReadOnlyList<ProbeExpectation> probes)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            foreach (var p in probes)
            {
                var component = go.AddComponent(ProbeType(p.FullName));
                var so = new SerializedObject(component);
                var tag = so.FindProperty("_tag");
                var value = so.FindProperty("_value");
                if (tag == null || value == null) throw new InvalidOperationException(p.FullName + " has no _tag or _value.");
                tag.stringValue = p.Tag;
                value.intValue = p.Value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return go;
        }

        private static Type ProbeType(string fullName)
        {
            var path = AssetDatabase.GUIDToAssetPath(ProbeGuids[fullName]);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            // MonoScript は UnityEngine.Object なので == null で判定する。
            var type = script == null ? null : script.GetClass();
            if (type == null || type.FullName != fullName) throw new InvalidOperationException("Probe script " + fullName + " is not at " + path);
            return type;
        }

        // stage に Unity が書いた bytes を、固定の GUID の .meta と一緒に最終の path へ移す。既にある時は同じ GUID のまま上書きする（ApplyV2）。
        private static void Commit(string stagePath, string finalPath)
        {
            var bytes = File.ReadAllBytes(Disk(stagePath));
            var meta = File.ReadAllText(Disk(stagePath + ".meta"));
            AssetDatabase.DeleteAsset(stagePath);
            var guid = FixedGuid(finalPath);
            meta = Regex.Replace(meta, @"(?m)^guid: [0-9a-f]{32}", "guid: " + guid);
            File.WriteAllText(Disk(finalPath + ".meta"), meta);
            File.WriteAllBytes(Disk(finalPath), bytes);
            AssetDatabase.ImportAsset(finalPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            if (AssetDatabase.AssetPathToGUID(finalPath) != guid)
                throw new InvalidOperationException("Fixture GUID was not kept: " + finalPath);
        }

        private static byte[] Solid(string version)
        {
            var c = E.EditedColor(version);
            return Png(E.EditedTexSize, (x, y) => c);
        }

        // pixel は GetPixels32 と同じ index（y×幅+x、y=0 は最下行）で SetPixels32 に書く（HANDOFF §2.1.1 の版の読み）。
        private static byte[] Png(int size, Func<int, int, byte[]> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[size * size];
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var p = pixel(x, y);
                    pixels[y * size + x] = new Color32(p[0], p[1], p[2], p[3]);
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                return texture.EncodeToPNG();
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        // keyword も multi_compile も持たない自作 shader（URP の Lit を使わず、shader の file を build の組み合わせで変えない）。
        private const string ShaderSource = @"Shader ""OsmSpikeOvl/SharedShader""
{
    Properties { _MainTex (""Texture"", 2D) = ""white"" {} }
    SubShader
    {
        Tags { ""RenderType"" = ""Opaque"" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""
            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            fixed4 frag(v2f i) : SV_Target { return tex2D(_MainTex, i.uv); }
            ENDCG
        }
    }
}
";
    }
}
