#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.Editor.Spikes.ShaderUnits
{
    /// <summary>
    /// round の描画と読み（HANDOFF D-5・D-6）。Play の中で空の Scene を作って active にし、その RenderSettings を ambient の Flat の黒・
    /// 反射 0・skybox なし・fog なしにする。camera は正射影（size 1、(0,0,-10)、+z 向き）で、背景は sRGB の灰 (0.5)（URP が線形へ直して
    /// clear する）、target は 64×64 の線形 ARGBHalf。確認点ごとに Render を 2 回呼び、それぞれを RGBAFloat で読んで、領域の線形の平均と
    /// 全画素の dump（JSON）と目で見る PNG（sRGB 8 bit）を書く。分類はしない。描画の間は非同期の shader の compile を止め、
    /// <see cref="Dispose"/> で元へ戻す。
    /// </summary>
    internal sealed class ShaderUnitCamera : IDisposable
    {
        public const int Size = 64;
        // 領域は画素の半開区間 [x0,x1)×[y0,y1)（y は下から）。quad は 1 単位 = 32 画素で、0.8 倍の quad の内側 20×20 画素を取る。
        // L: ScenePlain の quad（中心 (-0.5,0.5)）、R: SceneEmit の quad（(0.5,0.5)）、P: probe の quad（(0,-0.5)）、B: 左下の角（どの quad の外）。
        public static readonly (string name, int x0, int y0, int x1, int y1)[] Regions =
        {
            ("L", 6, 38, 26, 58), ("R", 38, 38, 58, 58), ("P", 22, 6, 42, 26), ("B", 0, 0, 10, 10),
        };
        public static readonly Vector3 ProbePosition = new Vector3(0f, -0.5f, 0f);
        public static readonly Color Background = new Color(0.5f, 0.5f, 0.5f, 1f);

        private readonly ShaderUnitRun _run;
        private readonly bool _asyncBefore;
        private readonly Scene _scene;
        private readonly GameObject _cameraObject;
        private readonly Camera _camera;
        private readonly RenderTexture _target;
        private readonly Texture2D _read;
        private bool _disposed;

        public ShaderUnitCamera(ShaderUnitRun run)
        {
            _run = run;
            _asyncBefore = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            _scene = SceneManager.CreateScene("S44b9Harness");
            SceneManager.SetActiveScene(_scene);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = false;
            _target = new RenderTexture(new RenderTextureDescriptor(Size, Size, RenderTextureFormat.ARGBHalf, 24) { sRGB = false }) { name = "S44b9Target" };
            _target.Create();
            _read = new Texture2D(Size, Size, TextureFormat.RGBAFloat, false, true);
            _cameraObject = new GameObject("S44b9Camera");
            SceneManager.MoveGameObjectToScene(_cameraObject, _scene);
            _cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
            _camera = _cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.orthographicSize = 1f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Background;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.targetTexture = _target;
            run.Write("camera", ("allowAsyncCompilationBefore", _asyncBefore), ("allowAsyncCompilation", ShaderUtil.allowAsyncCompilation),
                ("activeScene", SceneManager.GetActiveScene().name), ("ambientMode", RenderSettings.ambientMode.ToString()),
                ("ambientLight", Rgba(RenderSettings.ambientLight)), ("reflectionIntensity", RenderSettings.reflectionIntensity), ("fog", RenderSettings.fog),
                ("skybox", RenderSettings.skybox != null), ("background", Rgba(Background)), ("targetFormat", _target.format.ToString()),
                ("targetSRGB", _target.sRGB), ("colorSpace", QualitySettings.activeColorSpace.ToString()), ("pipeline", GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : ""),
                ("regions", Regions.Select(r => (object?)(r.name + " " + r.x0 + "," + r.y0 + "-" + r.x1 + "," + r.y1)).ToList()));
        }

        public Scene Scene => _scene;

        /// <summary>確認点 1 つの描画（2 回）と読み。dump と PNG は run の root の `dumps/` に書き、record には領域の平均と file の名前を書く。</summary>
        public Dictionary<string, object?> Capture(string round, string label)
        {
            var result = new Dictionary<string, object?>
            {
                ["anythingCompilingBefore"] = ShaderUtil.anythingCompiling,
                ["enabledLights"] = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l != null && l.isActiveAndEnabled),
                ["enabledCameras"] = Camera.allCamerasCount,
            };
            var renders = new List<object?>();
            for (var n = 1; n <= 2; n++)
            {
                _camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = _target;
                try
                {
                    _read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
                    _read.Apply(false);
                }
                finally { RenderTexture.active = previous; }
                var pixels = _read.GetPixels();
                var stem = round + "-" + label + "-r" + n;
                var dumps = Path.Combine(_run.Root, "dumps");
                Directory.CreateDirectory(dumps);
                File.WriteAllText(Path.Combine(dumps, stem + ".json"), Dump(round, label, n, pixels));
                File.WriteAllBytes(Path.Combine(dumps, stem + ".png"), Png(pixels));
                var regions = new Dictionary<string, object?>();
                foreach (var r in Regions) regions[r.name] = Mean(pixels, r.x0, r.y0, r.x1, r.y1);
                renders.Add(new Dictionary<string, object?> { ["render"] = n, ["dump"] = "dumps/" + stem + ".json", ["png"] = "dumps/" + stem + ".png", ["regions"] = regions });
            }
            result["renders"] = renders;
            result["anythingCompilingAfter"] = ShaderUtil.anythingCompiling;
            return result;
        }

        /// <summary>probe の quad（領域 P）を harness の Scene に作る。破棄は呼び出し側（probe の区間の終わり）。</summary>
        public GameObject CreateProbe(Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            SceneManager.MoveGameObjectToScene(go, _scene);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "S44b9Probe";
            go.transform.SetPositionAndRotation(ProbePosition, Quaternion.identity);
            go.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_camera != null) _camera.targetTexture = null;
            if (_cameraObject != null) Object.DestroyImmediate(_cameraObject);
            if (_target != null) { _target.Release(); Object.DestroyImmediate(_target); }
            if (_read != null) Object.DestroyImmediate(_read);
            ShaderUtil.allowAsyncCompilation = _asyncBefore;
            _run.Write("camera-disposed", ("allowAsyncCompilationRestored", ShaderUtil.allowAsyncCompilation));
        }

        public static List<object?> Rgba(Color c) => new List<object?> { (double)c.r, (double)c.g, (double)c.b, (double)c.a };

        private static List<object?> Mean(Color[] pixels, int x0, int y0, int x1, int y1)
        {
            double r = 0, g = 0, b = 0, a = 0;
            var count = 0;
            for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
            {
                var p = pixels[y * Size + x];
                r += p.r; g += p.g; b += p.b; a += p.a;
                count++;
            }
            return new List<object?> { r / count, g / count, b / count, a / count };
        }

        // 全画素の線形の RGBA（行は y=0（下）から、各行は x=0 から）。判定の正は この dump（HANDOFF AC-2）。
        private static string Dump(string round, string label, int render, Color[] pixels)
        {
            var rows = new List<object?>(Size);
            for (var y = 0; y < Size; y++)
            {
                var row = new List<object?>(Size);
                for (var x = 0; x < Size; x++) row.Add(Rgba(pixels[y * Size + x]));
                rows.Add(row);
            }
            return ShaderUnitJson.Write(new Dictionary<string, object?>
            {
                ["round"] = round, ["checkpoint"] = label, ["render"] = render, ["width"] = Size, ["height"] = Size,
                ["origin"] = "bottom-left", ["space"] = "linear", ["pixels"] = rows,
            });
        }

        // 目で見るための PNG。線形を sRGB へ直した 8 bit（判定には使わない）。
        private static byte[] Png(Color[] pixels)
        {
            var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false);
            try
            {
                image.SetPixels(pixels.Select(p => new Color(Mathf.LinearToGammaSpace(p.r), Mathf.LinearToGammaSpace(p.g), Mathf.LinearToGammaSpace(p.b), p.a)).ToArray());
                image.Apply(false);
                return image.EncodeToPNG();
            }
            finally { Object.DestroyImmediate(image); }
        }
    }
}
