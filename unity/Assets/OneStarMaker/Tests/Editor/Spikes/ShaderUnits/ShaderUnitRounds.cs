#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using Unity.Loading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using R = OneStarMaker.Tests.Editor.Spikes.ShaderUnits.ShaderUnitRun;

namespace OneStarMaker.Tests.Editor.Spikes.ShaderUnits
{
    /// <summary>
    /// round の process（HANDOFF D-3）。1 つの Unity process が 1 つの round だけを、その process の最初の Play で行う。
    /// 登録・load・解除は製品の <see cref="UnityContentDirectoryBackend"/> を無改変で使い（製品の session と検証を通さない native の登録）、
    /// R0 だけは content を使わず asset の path から Scene を load する。印（round 開始・確認点 Cn 開始/終了・probe 開始/終了・round 終了）と、
    /// 全ての log、確認点の描画の値と material・shader の観測を record に書く。答えの向きは assert しない。test が失敗するのは harness の
    /// 前提と後始末の失敗の時だけ（主の round の途中の例外も record に書いて round を終える。判断担当が印の位置で読む）。
    /// graphics device が Null の時は round 開始の印の前に Inconclusive にする（HANDOFF §5、I2b）。
    /// </summary>
    public sealed class ShaderUnitRounds
    {
        // 測定の途中の hang は round の test の Timeout（30 分）で止まる（HANDOFF §2.5 の AC-5）。
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator RPE() => Run(nameof(RPE));
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator REP() => Run(nameof(REP));
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator RBoth() => Run(nameof(RBoth));
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator RBothRev() => Run(nameof(RBothRev));
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator PP() => Run(nameof(PP));
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator PE() => Run(nameof(PE));
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator RA() => Run(nameof(RA));
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator R0() => Run(nameof(R0));

        private const string MatPlain = "MatPlain", MatEmit = "MatEmit";
        private const int BootstrapFrameLimit = 3000;

        // この process の Play の回数。Domain Reload 無効の Play では static が残るので、前の Play があれば 2 以上になる。
        private static int s_playCount;

        private enum Op { Register, Load, LoadEditor, Checkpoint, Probe }

        private sealed class Step
        {
            public Step(Op op, string unit = "", string scene = "", string label = "") { Op = op; Unit = unit; Scene = scene; Label = label; }
            public Op Op { get; }
            public string Unit { get; }
            public string Scene { get; }
            public string Label { get; }
        }

        // round の操作の列（HANDOFF D-3）。主の round（RPE・REP・RBoth・RBothRev）は probe を持たない（S0）。
        private static Step[] Script(string round)
        {
            Step Reg(string u) => new Step(Op.Register, u);
            Step Load(string u, string s) => new Step(Op.Load, u, s);
            Step Cp(string l) => new Step(Op.Checkpoint, label: l);
            Step Probe(string material) => new Step(Op.Probe, scene: material);
            const string P = ShaderUnitBuilds.ScenePlain, E = ShaderUnitBuilds.SceneEmit;
            return round switch
            {
                "RPE" => new[] { Reg(R.UP), Load(R.UP, P), Cp("C1"), Reg(R.UE), Load(R.UE, E), Cp("C2") },
                "REP" => new[] { Reg(R.UE), Load(R.UE, E), Cp("C1"), Reg(R.UP), Load(R.UP, P), Cp("C2") },
                "RBoth" => new[] { Reg(R.UP), Reg(R.UE), Load(R.UP, P), Load(R.UE, E), Cp("C1") },
                "RBothRev" => new[] { Reg(R.UE), Reg(R.UP), Load(R.UE, E), Load(R.UP, P), Cp("C1") },
                "PP" => new[] { Reg(R.UP), Load(R.UP, P), Cp("C1"), Probe(MatPlain) },
                "PE" => new[] { Reg(R.UE), Load(R.UE, E), Cp("C1"), Probe(MatEmit) },
                "RA" => new[] { Reg(R.UA), Load(R.UA, P), Load(R.UA, E), Cp("C1"), Probe(MatPlain) },
                "R0" => new[] { new Step(Op.LoadEditor, scene: P), new Step(Op.LoadEditor, scene: E), Cp("C1"), Probe(MatPlain) },
                _ => throw new ArgumentException(round),
            };
        }

        private static IEnumerator Run(string round)
        {
            var s = Session.Start(round);
            try
            {
                if (s.Ready)
                {
                    s.BeforePlay();
                    yield return new EnterPlayMode(false);
                    yield return s.WaitBootstrap();
                    yield return UniTask.ToCoroutine(() => s.PlayAsync());
                    yield return new ExitPlayMode();
                    s.AfterPlay();
                }
            }
            finally { s.Finish(); }
            if (s.Inconclusive != null) Assert.Inconclusive(s.Inconclusive);
            Assert.That(s.HarnessFailures, Is.Empty, string.Join("\n", s.HarnessFailures));
        }

        private sealed class Dir
        {
            public Dir(string unit) => Unit = unit;
            public string Unit { get; }
            public UnityContentDirectoryBackend Backend { get; } = new UnityContentDirectoryBackend();
        }

        private sealed class Loaded
        {
            public Loaded(string scene, Dir? owner, IBackendScene? token, Scene editorScene) { SceneName = scene; Owner = owner; Token = token; EditorScene = editorScene; }
            public string SceneName { get; }
            public Dir? Owner { get; }
            public IBackendScene? Token { get; }
            public Scene EditorScene { get; }
            public GameObject[] Roots() => Token != null ? Token.GetRootGameObjects() : EditorScene.IsValid() && EditorScene.isLoaded ? EditorScene.GetRootGameObjects() : Array.Empty<GameObject>();
        }

        private sealed class Session
        {
            private R _run = null!;
            private ShaderUnitLog? _log;
            private ShaderUnitCamera? _camera;
            private string _round = "";
            private SceneSetup[] _setup = Array.Empty<SceneSetup>();
            private SceneAsset? _startScene;
            private bool _sceneSetupTaken;
            private readonly List<(string key, string? previous)> _environment = new List<(string, string?)>();
            private readonly List<Dir> _dirs = new List<Dir>();
            private readonly List<Loaded> _loaded = new List<Loaded>();
            private string _gitBefore = "";
            private bool _gitBeforeRead, _ended;

            public bool Ready { get; private set; }
            public string? Inconclusive { get; private set; }
            public List<string> HarnessFailures { get; } = new List<string>();

            public static Session Start(string round)
            {
                var s = new Session { _round = round };
                s._run = R.Open(round);
                s._run.WriteScope();
                var domainReloadDisabled = EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0;
                var targetOk = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64 && EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Player;
                var outputs = R.Units.Select(u => (object?)(u + "=" + Directory.Exists(R.Output(s._run.Root, u)))).ToList();
                var outputsPresent = round == "R0" || Script(round).Where(x => x.Op == Op.Register).All(x => Directory.Exists(R.Output(s._run.Root, x.Unit)));
                s._gitBeforeRead = ShaderUnitGit.Read("status --porcelain", out s._gitBefore);
                s._run.Write("round-header", ("round", round), ("script", Script(round).Select(x => (object?)(x.Op + " " + x.Unit + " " + x.Scene + " " + x.Label).Trim()).ToList()),
                    ("domainReloadDisabled", domainReloadDisabled), ("targetOk", targetOk), ("outputs", outputs), ("outputsPresent", outputsPresent),
                    ("gitStatus", s._gitBefore), ("gitRead", s._gitBeforeRead), ("shaderCacheBefore", R.ShaderCacheListing()));
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                {
                    s.Inconclusive = "graphics device is Null; the round needs -WithGraphics (HANDOFF §5).";
                    s._run.Write("round-abort", ("reason", s.Inconclusive), ("beforeRoundStart", true));
                    return s;
                }
                for (var i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("An open scene has unsaved changes.");
                // Play は空の untitled Scene から始める。Play の初期 Scene の設定を退避して外し、Finish で戻す。
                s._setup = EditorSceneManager.GetSceneManagerSetup();
                s._startScene = EditorSceneManager.playModeStartScene;
                s._sceneSetupTaken = true;
                EditorSceneManager.playModeStartScene = null;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                s.QuietGameBootstrap();
                s.Ready = domainReloadDisabled && targetOk && outputsPresent;
                if (!s.Ready)
                {
                    s._run.Write("round-abort", ("reason", "the Play conditions do not hold; Play was not entered"), ("beforeRoundStart", true));
                    s.HarnessFailures.Add("the Play conditions do not hold");
                }
                return s;
            }

            public void BeforePlay()
            {
                _log = ShaderUnitLog.Start(_run);
                _run.Write("mark", ("mark", "enter-play"));
            }

            // 製品の起動（Game の bootstrap）の非同期の後半が終わるまで待つ。起動の log を round の区間に混ぜないため（VFX の PlayTests と同じ目印）。
            public IEnumerator WaitBootstrap()
            {
                var host = AbstractApplicationInitializer.ActiveVfxRuntimeHost;
                var frames = 0;
                for (; host != null && !host.IsSceneLifecycleBound && frames < BootstrapFrameLimit; frames++) yield return null;
                _run.Write("bootstrap", ("hostPresent", host != null), ("sceneLifecycleBound", host != null && host.IsSceneLifecycleBound), ("frames", frames),
                    ("frameLimit", BootstrapFrameLimit), ("scenes", Scenes()));
            }

            public async UniTask PlayAsync()
            {
                s_playCount++;
                var listing = Listing();
                _run.Write("play-state", ("playCount", s_playCount), ("isPlaying", Application.isPlaying), ("directories", listing));
                if (!Application.isPlaying || s_playCount != 1 || listing.Count != 0)
                {
                    _run.Write("round-abort", ("reason", "play count, Play state or a leftover directory"), ("beforeRoundStart", true));
                    HarnessFailures.Add("play count, Play state or a leftover directory");
                    return;
                }
                try { _camera = new ShaderUnitCamera(_run); }
                catch (Exception ex)
                {
                    _run.Write("round-abort", ("reason", "the camera could not be prepared"), ("error", ex.ToString()), ("beforeRoundStart", true));
                    HarnessFailures.Add("camera: " + ex.Message);
                    return;
                }
                _run.Write("mark", ("mark", "round-start"));
                string? stoppedAt = null;
                try
                {
                    foreach (var step in Script(_round))
                    {
                        stoppedAt = step.Op + " " + step.Unit + " " + step.Scene + " " + step.Label;
                        await StepAsync(step);
                    }
                    stoppedAt = null;
                }
                catch (Exception ex)
                {
                    // round 開始の後の失敗は harness の失敗にせず、印の位置と一緒に残す（I2: 未判定に落とさない）。
                    _run.Write("round-error", ("at", stoppedAt), ("error", ex.GetType().FullName + ": " + ex.Message), ("exception", ex.ToString()));
                }
                await CleanupAsync();
                _run.Write("mark", ("mark", "round-end"), ("stoppedAt", stoppedAt));
                _ended = true;
            }

            private async UniTask StepAsync(Step step)
            {
                switch (step.Op)
                {
                    case Op.Register:
                    {
                        var d = new Dir(step.Unit);
                        _dirs.Add(d);
                        _run.Write("op-begin", ("op", "register"), ("unit", step.Unit));
                        var ok = d.Backend.Register(R.Output(_run.Root, step.Unit));
                        var roots = ok ? d.Backend.GetRoots().Select(r => (object?)(r == null ? "null" : r.BuildIdentity)).ToList() : new List<object?>();
                        _run.Write("op-end", ("op", "register"), ("unit", step.Unit), ("handleValid", ok), ("roots", roots), ("directories", Listing()));
                        if (!ok) throw new InvalidOperationException("register " + step.Unit + " returned an invalid handle");
                        return;
                    }
                    case Op.Load:
                    {
                        var d = _dirs.First(x => x.Unit == step.Unit);
                        var roots = d.Backend.GetRoots();
                        if (roots.Length != 1) throw new InvalidOperationException(step.Unit + " has " + roots.Length + " roots");
                        var entry = roots[0].Entries.FirstOrDefault(x => x.LogicalKey == step.Scene) ?? throw new InvalidOperationException(step.Unit + " has no entry " + step.Scene);
                        _run.Write("op-begin", ("op", "load"), ("unit", step.Unit), ("scene", step.Scene), ("sceneId", entry.SceneId.ToString()));
                        var token = await d.Backend.LoadSceneAsync(entry, SceneLoadOptions.Default);
                        _loaded.Add(new Loaded(step.Scene, d, token, default));
                        _run.Write("op-end", ("op", "load"), ("unit", step.Unit), ("scene", step.Scene), ("loaded", token.IsLoaded), ("scenes", Scenes()));
                        return;
                    }
                    case Op.LoadEditor:
                    {
                        var path = ShaderUnitBuilds.ScenePath(step.Scene);
                        _run.Write("op-begin", ("op", "load-editor"), ("scene", step.Scene), ("path", path));
                        var operation = EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
                        if (operation == null) throw new InvalidOperationException("LoadSceneAsyncInPlayMode did not start: " + path);
                        await operation;
                        var scene = SceneManager.GetSceneByPath(path);
                        _loaded.Add(new Loaded(step.Scene, null, null, scene));
                        _run.Write("op-end", ("op", "load-editor"), ("scene", step.Scene), ("loaded", scene.IsValid() && scene.isLoaded), ("scenes", Scenes()));
                        return;
                    }
                    case Op.Checkpoint:
                        Checkpoint(step.Label);
                        return;
                    case Op.Probe:
                        Probe(step.Scene);
                        return;
                }
            }

            private void Checkpoint(string label)
            {
                _run.Write("mark", ("mark", "checkpoint-start"), ("checkpoint", label));
                var capture = _camera!.Capture(_round, label);
                var materials = Materials();
                var shaders = materials.Select(m => m.shaderId).Where(x => x.Length != 0).Distinct().ToList();
                _run.Write("checkpoint", ("checkpoint", label), ("capture", capture), ("materials", materials.Select(m => (object?)m.record).ToList()),
                    ("shaderEntityIds", shaders.Cast<object?>().ToList()), ("sameShaderEntityId", materials.Count >= 2 ? shaders.Count == 1 : (object?)null),
                    ("directories", Listing()), ("scenes", Scenes()));
                _run.Write("mark", ("mark", "checkpoint-end"), ("checkpoint", label));
            }

            // 載せた Scene の quad の material と shader の観測（名前、EntityId、AssetDatabase.Contains、keyword、pass の数）。
            private List<(Dictionary<string, object?> record, string shaderId)> Materials()
            {
                var list = new List<(Dictionary<string, object?>, string)>();
                foreach (var loaded in _loaded)
                {
                    var quad = loaded.Roots().FirstOrDefault(x => x != null && x.name == loaded.SceneName + "Quad");
                    var renderer = quad != null ? quad.GetComponent<MeshRenderer>() : null;
                    var material = renderer != null ? renderer.sharedMaterial : null;
                    var record = MaterialRecord(material);
                    record["scene"] = loaded.SceneName;
                    record["unit"] = loaded.Owner?.Unit ?? "";
                    record["quadFound"] = quad != null;
                    list.Add((record, record["shaderEntityId"] as string ?? ""));
                }
                return list;
            }

            private static Dictionary<string, object?> MaterialRecord(Material? material)
            {
                var shader = material != null ? material.shader : null;
                return new Dictionary<string, object?>
                {
                    ["material"] = material != null ? material.name : null,
                    ["materialEntityId"] = material != null ? Id(material) : "",
                    ["materialInAssetDatabase"] = material != null && AssetDatabase.Contains(material),
                    ["shaderKeywords"] = material != null ? material.shaderKeywords.Cast<object?>().ToList() : new List<object?>(),
                    ["emissionEnabled"] = material != null && material.IsKeywordEnabled("_EMISSION"),
                    ["shader"] = shader != null ? shader.name : null,
                    ["shaderEntityId"] = shader != null ? Id(shader) : "",
                    ["shaderInAssetDatabase"] = shader != null && AssetDatabase.Contains(shader),
                    ["shaderSupported"] = shader != null && shader.isSupported,
                    ["passCount"] = material != null ? material.passCount : -1,
                };
            }

            // probe（HANDOFF D-4）: 確認点 C1 の後に、載せた material の写しの _EMISSION を切り替えて領域 P に描く。終わったら quad と写しを破棄する。
            private void Probe(string materialName)
            {
                _run.Write("mark", ("mark", "probe-start"));
                Material? copy = null;
                GameObject? quad = null;
                try
                {
                    var source = Materials().Select(x => x.record).FirstOrDefault(x => (x["material"] as string) == materialName);
                    var original = FindLoadedMaterial(materialName) ?? throw new InvalidOperationException("probe source material not loaded: " + materialName);
                    copy = new Material(original) { name = materialName + "Probe" };
                    var enable = materialName == MatPlain;
                    if (enable) copy.EnableKeyword("_EMISSION"); else copy.DisableKeyword("_EMISSION");
                    var probe = MaterialRecord(copy);
                    probe["sourceShaderEntityId"] = Id(original.shader);
                    probe["sameShaderAsSource"] = copy.shader == original.shader;
                    probe["requestedEmission"] = enable;
                    quad = _camera!.CreateProbe(copy);
                    var capture = _camera.Capture(_round, "P");
                    _run.Write("probe", ("source", source), ("probeMaterial", probe), ("capture", capture));
                }
                finally
                {
                    if (quad != null) Object.DestroyImmediate(quad);
                    if (copy != null) Object.DestroyImmediate(copy);
                    _run.Write("mark", ("mark", "probe-end"));
                }
            }

            private Material? FindLoadedMaterial(string name)
            {
                foreach (var loaded in _loaded)
                foreach (var go in loaded.Roots())
                {
                    if (go == null) continue;
                    var renderer = go.GetComponent<MeshRenderer>();
                    if (renderer != null && renderer.sharedMaterial != null && renderer.sharedMaterial.name == name) return renderer.sharedMaterial;
                }
                return null;
            }

            // 載せた順の逆に Scene を下ろし、登録の逆順に解除する。1 つの失敗で残りを止めず、全てを record に書く。
            private async UniTask CleanupAsync()
            {
                var errors = new List<object?>();
                if (_camera != null)
                {
                    try { _camera.Dispose(); }
                    catch (Exception ex) { errors.Add("camera: " + ex.Message); }
                }
                foreach (var loaded in Enumerable.Reverse(_loaded).ToList())
                {
                    try
                    {
                        if (loaded.Token != null && loaded.Owner != null) await loaded.Owner.Backend.UnloadSceneAsync(loaded.Token);
                        else if (loaded.EditorScene.IsValid() && loaded.EditorScene.isLoaded) { var op = SceneManager.UnloadSceneAsync(loaded.EditorScene); if (op != null) await op; }
                    }
                    catch (Exception ex) { errors.Add("unload " + loaded.SceneName + ": " + ex.Message); }
                }
                _loaded.Clear();
                foreach (var d in Enumerable.Reverse(_dirs).ToList())
                {
                    try { d.Backend.Unregister(); }
                    catch (Exception ex) { errors.Add("unregister " + d.Unit + ": " + ex.Message); }
                }
                _dirs.Clear();
                if (_camera != null && _camera.Scene.IsValid() && _camera.Scene.isLoaded)
                {
                    try { var op = SceneManager.UnloadSceneAsync(_camera.Scene); if (op != null) await op; }
                    catch (Exception ex) { errors.Add("unload harness scene: " + ex.Message); }
                }
                try { await Resources.UnloadUnusedAssets(); }
                catch (Exception ex) { errors.Add("unload unused: " + ex.Message); }
                var remaining = Listing();
                _run.Write("round-cleanup", ("remaining", remaining), ("scenes", Scenes()), ("errors", errors));
                if (remaining.Count != 0 || errors.Count != 0) HarnessFailures.Add("cleanup: " + remaining.Count + " directories remain, " + errors.Count + " errors");
            }

            public void AfterPlay()
            {
                _run.Write("mark", ("mark", "exit-play"));
                _log?.Stop();
                _log = null;
            }

            public void Finish()
            {
                _log?.Stop();
                _log = null;
                foreach (var (key, previous) in _environment) Environment.SetEnvironmentVariable(key, previous, EnvironmentVariableTarget.Process);
                if (_sceneSetupTaken)
                {
                    EditorSceneManager.playModeStartScene = _startScene;
                    if (EditorApplication.isPlaying) HarnessFailures.Add("finished while still in Play; the scene setup was not restored");
                    else if (_setup.All(x => File.Exists(Path.Combine(R.RepoRoot, "unity", x.path))) && _setup.Any(x => x.isActive))
                        EditorSceneManager.RestoreSceneManagerSetup(_setup);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
                if (Ready && !_ended) HarnessFailures.Add(_round + ": no round-end mark");
                var gitRead = ShaderUnitGit.Read("status --porcelain", out var git);
                if (!_gitBeforeRead || !gitRead) HarnessFailures.Add("git status could not be read");
                else if (git != _gitBefore) HarnessFailures.Add("git status changed during the round");
                _run.Write("process-end", ("harnessFailures", HarnessFailures.Cast<object?>().ToList()), ("ended", _ended), ("gitStatus", git),
                    ("shaderCacheAfter", R.ShaderCacheListing()), ("allowAsyncCompilation", ShaderUtil.allowAsyncCompilation));
            }

            // project の Game の bootstrap は Play に入ると必ず起動する。process の環境変数で addressables mode を与えて Content Directory を
            // 登録させず、DebugSocket を止める（S4-4b-0・VFX の PlayTests と同じ）。Game の名前は書かず Framework の型から接頭辞を発見する。
            private void QuietGameBootstrap()
            {
                var initializers = TypeCache.GetTypesDerivedFrom<AbstractApplicationInitializer>()
                    .Where(t => !t.IsAbstract && t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                        .Any(m => m.IsDefined(typeof(RuntimeInitializeOnLoadMethodAttribute), false))).ToArray();
                var method = initializers.Length == 1 ? initializers[0].GetMethod("GetEnvironmentVariablePrefix",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null) : null;
                // constructor の副作用を避けるため、初期化しない instance で override を呼ぶ。
                var prefix = method?.Invoke(FormatterServices.GetUninitializedObject(initializers[0]), null) as string;
                if (prefix != null)
                {
                    foreach (var (key, value) in new[] { (prefix + "CONTENT__RUNTIMEMODE", "addressables"), (prefix + "DEBUGSOCKET__ENABLED", "false") })
                    {
                        _environment.Add((key, Environment.GetEnvironmentVariable(key, EnvironmentVariableTarget.Process)));
                        Environment.SetEnvironmentVariable(key, value, EnvironmentVariableTarget.Process);
                    }
                }
                _run.Write("environment", ("gameBootstrap", initializers.Length), ("prefix", prefix), ("set", _environment.Select(x => (object?)x.key).ToList()));
            }

            private static List<object?> Listing() => ContentLoadManager.GetContentDirectories().Select(h =>
                (object?)(h.IsValid ? h.BuildName : "invalid")).ToList();

            private static List<object?> Scenes() => Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Select(x => (object?)(x.name + (x.isLoaded ? "" : " (not loaded)") + (x == SceneManager.GetActiveScene() ? " (active)" : ""))).ToList();

            private static string Id(Object o) => EntityId.ToULong(o.GetEntityId()).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
