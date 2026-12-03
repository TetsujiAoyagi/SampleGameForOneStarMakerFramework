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
using E = OneStarMaker.Tests.Editor.Spikes.UnitAppend.UnitExpected;

namespace OneStarMaker.Tests.Editor.Spikes.UnitAppend
{
    /// <summary>
    /// 単位を途中に足すスパイクの fixture（HANDOFF §2.1.1、§3）。S4-4a の LateFixture を写し、folder 名を
    /// `Assets/OsmSpikeUnit` に変えた。固定 GUID の決め方（folder からの相対 path の MD5。接頭辞は folder 名に合わせて "osm-spike-unit/"）・
    /// marker・shader の作りは S4-4a と同じ。各 asset を一度 Unity に作らせ、.meta の GUID を名前から決まる値に置き換えてから最終の path に書く。
    /// S の状態で作り、<see cref="ApplyO"/> で EditTex を同じ GUID のまま O の色に書き換え、<see cref="RestoreS"/> で戻す。
    /// fixture の folder は marker で所有を示し、marker の無い folder には触れない。第 1 process の終わりに必ず消す。
    /// probe の component と ProbeState は test 用 assembly から型を参照せず、.meta の GUID から引いた MonoScript の class で作る（asmdef の参照を足さない）。
    /// </summary>
    internal sealed class UnitFixture
    {
        public const string Folder = "Assets/OsmSpikeUnit";
        private const string Stage = Folder + "/_stage";
        private const string MarkerName = "osm-spike-unit.marker";
        private const string MarkerText = "osm-spike-unit fixture; deleted at the end of the first process";

        // probe の script の .meta の GUID（Tests/Spikes/OverlayProbes/Probe*.cs.meta。S4-4a の 3 型は同じ GUID で戻した）。
        public static readonly IReadOnlyDictionary<string, string> ProbeGuids = new Dictionary<string, string>
        {
            [E.BaseOnly] = "eeb7b9b0c3fe4401b6d99aecac3954dc",
            [E.OverlayOnly] = "03a6133f5c4c49a4ac67c652b6335e45",
            [E.Both] = "9b4e586bacd946d1b8262b81de972dec",
            [E.State] = "88b851f2c9b8496bad44438b766de672",
        };

        public static string PathOf(string item)
        {
            if (E.Textures.Contains(item)) return Folder + "/" + item + ".png";
            if (E.Materials.Contains(item)) return Folder + "/" + item + ".mat";
            if (E.IsScene(item)) return Folder + "/" + item + ".unity";
            return item switch
            {
                E.SharedShader or E.U3Shader => Folder + "/" + item + ".shader",
                E.StateSo => Folder + "/" + item + ".asset",
                _ => throw new ArgumentException("No fixture path for " + item),
            };
        }

        // 単位の root は単位ごとに別の固定 GUID の別の asset にする（HANDOFF §2.1.1）。
        public static string RootPath(string directory) => Folder + "/Root_" + directory + ".asset";

        private static string Disk(string assetPath) => Path.Combine(Path.GetDirectoryName(Application.dataPath)!, assetPath);

        public static bool Exists => Directory.Exists(Disk(Folder)) || File.Exists(Disk(Folder) + ".meta");

        /// <summary>前回の異常終了の残りを、自分の marker がある時だけ消す。marker が無ければ何も消さずに投げる（HANDOFF N3）。</summary>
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

        /// <summary>S の状態の fixture を作る。Scene の作成は開いている Scene を置き換えるので、未保存の Scene があれば始めない。</summary>
        public void CreateS()
        {
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("An open scene has unsaved changes; the fixture does not replace it.");
            AssetDatabase.CreateFolder("Assets", "OsmSpikeUnit");
            File.WriteAllText(Path.Combine(Disk(Folder), MarkerName), MarkerText);
            AssetDatabase.CreateFolder(Folder, "_stage");

            CreateTexture(PathOf(E.SharedTex), Png(E.PatternSize, (x, y) => E.PatternPixel(1, x, y)));
            foreach (var tex in new[] { E.EditTex, E.U1Tex, E.U2Tex, E.U3Tex, E.KeyTex }) CreateTexture(PathOf(tex), Solid(tex, E.VS));
            CreateShader(E.SharedShader, E.SharedShaderName);
            CreateShader(E.U3Shader, E.U3ShaderName);
            var materials = new Dictionary<string, Material>();
            foreach (var mat in E.Materials) materials[mat] = CreateMaterial(mat);
            CreateState();
            // Scene は Scene 内の Renderer が material を直接参照し、ProbeBoth の _state が StateSo を指す（SceneU1d・SceneU3 は空）。
            WithScenes(() =>
            {
                foreach (var scene in E.Scenes)
                {
                    var expected = E.SceneOf(scene);
                    CreateScene(scene, expected, expected.Materials.Select(m => materials[m.Material]).ToArray(), expected.HasState);
                }
            });
            AssetDatabase.DeleteAsset(Stage);
        }

        /// <summary>EditTex を O の状態（同じ GUID、import の設定は .meta のまま、pixel だけ O の色）にする（HANDOFF §2.1.1 の build の順）。</summary>
        public void ApplyO() => Rewrite(E.VO);

        /// <summary>EditTex を S の状態に戻す。</summary>
        public void RestoreS() => Rewrite(E.VS);

        private static void Rewrite(string version)
        {
            File.WriteAllBytes(Disk(PathOf(E.EditTex)), Solid(E.EditTex, version));
            AssetDatabase.ImportAsset(PathOf(E.EditTex), ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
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

        /// <summary>fixture の folder からの相対 path の MD5（S4-4a と同じ規則で、接頭辞だけ folder 名に合わせる。HANDOFF §2.1.1）。</summary>
        public static string FixedGuid(string finalPath)
        {
            using var md5 = MD5.Create();
            var relative = finalPath.Substring(Folder.Length + 1);
            return string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes("osm-spike-unit/" + relative)).Select(x => x.ToString("x2")));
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

        private void CreateShader(string item, string shaderName)
        {
            var stagePath = Stage + "/" + item + ".shader";
            File.WriteAllText(Disk(stagePath), ShaderSource(shaderName));
            AssetDatabase.ImportAsset(stagePath, ImportAssetOptions.ForceSynchronousImport);
            Commit(stagePath, PathOf(item));
        }

        private Material CreateMaterial(string item)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(PathOf(item == E.U3Mat ? E.U3Shader : E.SharedShader));
            if (shader == null) throw new InvalidOperationException("Shader for " + item + " was not imported.");
            var mat = new Material(shader);
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(PathOf(E.TextureOfMaterial(item))));
            var stagePath = Stage + "/" + item + ".mat";
            AssetDatabase.CreateAsset(mat, stagePath);
            AssetDatabase.SaveAssets();
            Commit(stagePath, PathOf(item));
            return AssetDatabase.LoadAssetAtPath<Material>(PathOf(item));
        }

        private static void CreateState()
        {
            var so = ScriptableObject.CreateInstance(ProbeType(E.State));
            var serialized = new SerializedObject(so);
            var tag = serialized.FindProperty("_tag");
            var value = serialized.FindProperty("_value");
            if (tag == null || value == null) throw new InvalidOperationException(E.State + " has no _tag or _value.");
            tag.stringValue = E.StateTag;
            value.intValue = E.StateValue;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var stagePath = Stage + "/" + E.StateSo + ".asset";
            AssetDatabase.CreateAsset(so, stagePath);
            AssetDatabase.SaveAssets();
            Commit(stagePath, PathOf(E.StateSo));
            if (LoadState() == null) throw new InvalidOperationException("StateSo was not imported.");
        }

        // StateSo は Scene を作る直前に path から読み直す。CreateState の後に持ち続けた参照は、Scene の作り直し
        // （NewScene の Single）をまたぐと _state に入らなかった（2026-12-03 の B の測定の run で、build された全ての
        // SceneU1・SceneU2 の _state が null になり、layout の Scene の file が StateSo の file に依存していなかった）。
        private static UnityEngine.Object? LoadState() => AssetDatabase.LoadAssetAtPath(PathOf(E.StateSo), ProbeType(E.State));

        private void CreateScene(string item, SceneExpectation expected, Material[] materials, bool withState)
        {
            var stagePath = Stage + "/" + item + ".unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Body(expected.RootName, materials, expected.Probes, withState);
            if (!EditorSceneManager.SaveScene(scene, stagePath)) throw new InvalidOperationException("Scene save failed: " + item);
            CheckSavedState(item, stagePath, expected, withState);
            // stage の Scene を消す前に別の空の Scene へ移る。
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Commit(stagePath, PathOf(item));
        }

        // probe を持つ GameObject。Transform・MeshFilter・MeshRenderer の後に、期待の並びの順で probe を付ける（HANDOFF §2.1.1）。
        // ProbeBoth の _state は state を指すか空（state が null の Scene）。
        private static GameObject Body(string name, Material[] materials, IReadOnlyList<ProbeExpectation> probes, bool withState)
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
                if (p.FullName == E.Both)
                {
                    var stateField = so.FindProperty("_state");
                    if (stateField == null) throw new InvalidOperationException(E.Both + " has no _state.");
                    var state = withState ? LoadState() : null;
                    if (withState && state == null) throw new InvalidOperationException("StateSo could not be loaded for " + name);
                    stateField.objectReferenceValue = state;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                if (p.FullName == E.Both && withState)
                {
                    so.Update();
                    // objectReferenceValue は型の合わない物や破棄された物を黙って null にするので、書いた後に読み直す。
                    if (so.FindProperty("_state")!.objectReferenceValue == null)
                        throw new InvalidOperationException(E.Both + "._state stayed null in " + name);
                }
            }
            return go;
        }

        // 保存した Scene の YAML で、ProbeBoth の _state が StateSo の固定 GUID を指す（または空である）ことを確かめる。
        // 黙って null のまま build すると、測る経路（Scene の copy から読む StateSo）が無いまま round が走る。
        private static void CheckSavedState(string item, string stagePath, SceneExpectation expected, bool withState)
        {
            if (!expected.Probes.Any(p => p.FullName == E.Both)) return;
            var text = File.ReadAllText(Disk(stagePath));
            var match = Regex.Match(text, @"(?m)^\s*_state: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}))?");
            if (!match.Success) throw new InvalidOperationException("No _state in the saved scene " + item);
            var referenced = match.Groups[1].Value != "0";
            if (withState && (!referenced || match.Groups[2].Value != FixedGuid(PathOf(E.StateSo))))
                throw new InvalidOperationException("The saved scene " + item + " does not reference StateSo: " + match.Value.Trim());
            if (!withState && referenced)
                throw new InvalidOperationException("The saved scene " + item + " references an object in _state: " + match.Value.Trim());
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

        // stage に Unity が書いた bytes を、固定の GUID の .meta と一緒に最終の path へ移す。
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

        private static byte[] Solid(string texture, string version)
        {
            var c = E.SolidColor(texture, version);
            return Png(E.SolidSize, (x, y) => c);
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

        // keyword も multi_compile も持たない自作 shader（S4-4a と同じ作り。U3Shader は名前だけが違う）。
        private static string ShaderSource(string shaderName) => @"Shader """ + shaderName + @"""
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
