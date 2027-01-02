#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Runtime.UISystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Route = OneStarMaker.Tests.Editor.Build.RegisteredDirectoryRouteIntegrationTests;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// 遊べる Player と同じ経路（本物の Content Directory、要求時解決の loader、Director、標準の streaming backend、距離の方針）で、
    /// 解放に失敗したセルが戻るかを見る。失敗は Unity 自身に起こさせ、偽の I/O を使わない:
    /// 残り 1 つの Scene と、既に unload 中の Scene には、Unity が unload を始めない。
    /// </summary>
    public sealed class DirectoryCellReleaseRetryTests
    {
        private const string FixtureParent = "Assets/OneStarMakerGenerated/CellReleaseRetryTests";
        private const string ContentSet = "k3-cells";
        private const string World = "K3World";
        private const string CellA = "K3CellA";
        private const string CellB = "K3CellB";
        private const string Keep = "K3Keep";
        private const int FrameLimit = 600;

        // セルの中心は A が 0、B が 1000。読む半径 600、外す半径 700。
        private static readonly Vector3 NearA = new(-400f, 0f, 0f);
        private static readonly Vector3 NearB = new(1400f, 0f, 0f);
        private static readonly Vector3 Between = new(500f, 0f, 0f);
        private static readonly Vector3 Far = new(-9000f, 0f, 0f);

        private readonly List<string> _contentPaths = new();
        private string _folder = "";
        private string _deliveryRoot = "";

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            LogAssert.ignoreFailingMessages = true;
            if (EditorApplication.isPlaying) yield return new ExitPlayMode();
            // 途中で止めた SampleGame の起動の、誰も受けない例外は、回収の時に log に出る。この test の失敗にしないように、ここで出し切る。
            GC.Collect();
            GC.WaitForPendingFinalizers();
            LogAssert.ignoreFailingMessages = false;
            if (_folder.Length != 0) AssetDatabase.DeleteAsset(_folder);
            if (_deliveryRoot.Length != 0 && Directory.Exists(_deliveryRoot)) Directory.Delete(_deliveryRoot, true);
            foreach (var path in _contentPaths.Where(Directory.Exists)) Directory.Delete(path, true);
            _contentPaths.Clear();
            Route.DeleteIfEmpty(FixtureParent);
            Route.DeleteIfEmpty("Assets/OneStarMakerGenerated");
        }

        /// <summary>残り 1 つの Scene になったセルから離れると解放が失敗する。別の Scene が読まれた後の要求で、セルが戻る。</summary>
        [UnityTest]
        [Timeout(360000)]
        public IEnumerator LastRemainingCell_ComesBackAfterAnotherSceneLoads() => RunInPlay(LastRemainingCellAsync);

        /// <summary>同じ Scene の unload が既に走っていて Director の unload が始まらない時も、旧い Scene が消える前に次のセルを出さない。</summary>
        [UnityTest]
        [Timeout(360000)]
        public IEnumerator CellAlreadyUnloading_IsNotAddedWhileTheOldSceneRemains() => RunInPlay(CellAlreadyUnloadingAsync);

        private static async Task LastRemainingCellAsync(Fixture f)
        {
            await f.TickUntil(NearA, () => f.IsReady(CellA), "前提: A が出る");
            await UnloadOthersAsync(CellA);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(1), "前提: Unity に残るのは A だけ");
            var old = SceneManager.GetSceneByName(CellA);

            await f.TickUntil(Far, () => f.Scenes.Find(CellA) == null, "A の撤去が終わる");
            Assert.That(old.IsValid(), Is.True, "前提: Unity は残り 1 つの Scene の unload を始めない");

            for (var frame = 0; frame < 30; frame++)
            {
                f.Controller.Tick(NearA);
                Assert.That(old.IsValid(), Is.True, "まだ旧い Scene が残っている");
                Assert.That(f.Scenes.Find(CellA), Is.Null, "旧い Scene が残る間は出ない");
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            await f.TickUntil(Between, () => f.IsReady(CellB), "B が出る（別の Scene が読まれる）");
            await f.TickUntil(Between, () => f.IsReady(CellA), "A が戻る");
            Assert.That(old.IsValid(), Is.False, "旧い Scene は消えている");
        }

        private static async Task CellAlreadyUnloadingAsync(Fixture f)
        {
            await f.TickUntil(Between, () => f.IsReady(CellA) && f.IsReady(CellB), "前提: A と B が出る");
            var oldInstance = f.Scenes.Find(CellA);
            var old = SceneManager.GetSceneByName(CellA);

            var unload = SceneManager.UnloadSceneAsync(old);
            Assert.That(unload, Is.Not.Null, "前提: test の unload は始まる");
            f.Controller.Tick(NearB);
            var checkedAdds = 0;
            await f.TickUntil(Between, () =>
            {
                var current = f.Scenes.Find(CellA);
                if (current != null && !ReferenceEquals(current, oldInstance))
                {
                    checkedAdds++;
                    Assert.That(old.IsValid(), Is.False, "次のセルの Add が受理された時、旧い Scene は無効である");
                }

                return f.IsReady(CellA) && !ReferenceEquals(current, oldInstance);
            }, "A が戻る");
            Assert.That(checkedAdds, Is.GreaterThan(0));
        }

        // ─── 組み立て ───

        private IEnumerator RunInPlay(Func<Fixture, Task> body)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
                Assert.Ignore("The content directory fixture requires StandaloneWindows64 Player target.");

            var built = Build(out var published);
            var digest = ContentDeliveryFiles.Sha256(File.ReadAllBytes(Path.Combine(published, "transport.json")));
            var install = InstallAsync(published, digest, built.Identity);
            yield return new WaitUntil(() => install.IsCompleted);
            var installed = install.GetAwaiter().GetResult();

            // アプリの起動は Addressables の経路にして、この test が登録する directory と取り合わない。起動の後で止める。
            const string modeEnv = "SAMPLEGAME_CONTENT__RUNTIMEMODE";
            var previousMode = Environment.GetEnvironmentVariable(modeEnv, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable(modeEnv, "addressables", EnvironmentVariableTarget.Process);
            try
            {
                yield return new EnterPlayMode();
                // 起動を途中で止めた時と、解放の失敗と、Unity が unload を断る時の log は、この test の問いではない。
                LogAssert.ignoreFailingMessages = true;
                yield return StopGame();
                var run = ExerciseAsync(installed, digest, body);
                yield return new WaitUntil(() => run.IsCompleted);
                run.GetAwaiter().GetResult();
                yield return new ExitPlayMode();
            }
            finally
            {
                Environment.SetEnvironmentVariable(modeEnv, previousMode, EnvironmentVariableTarget.Process);
            }
        }

        private static async Task ExerciseAsync(ContentInstallResult installed, string digest, Func<Fixture, Task> body)
        {
            var verified = InstalledRevisionVerifier.Verify(installed.RevisionRoot, digest, installed.ContentSet, installed.Revision, installed.Target);
            var session = ContentDirectorySession.RegisterVerified(verified, new UnityContentDirectoryBackend());
            var assets = new OneStarMaker.Runtime.AssetManagement.AssetManagement();
            assets.InstallContentDirectory(session);
            Fixture? fixture = null;
            var closed = false;
            try
            {
                Assert.That(RegisteredDirectoryRoute.TryCreate(session, assets, out var route, out var reason), Is.True, reason);
                fixture = new Fixture(assets, route!.Loader);
                await fixture.OpenAsync();
                await body(fixture);

                Assert.That(CountScenes(CellA), Is.EqualTo(1), "同じ名前の Scene は 1 つだけ");
                Assert.That(CountScenes(CellB), Is.EqualTo(1), "同じ名前の Scene は 1 つだけ");
                SceneManager.CreateScene(Keep);
                await fixture.CloseWorldAsync();
                Assert.That(CountScenes(CellA) + CountScenes(CellB), Is.Zero, "全部外れた");
                await assets.CloseContentDirectoryAsync();
                closed = true;
            }
            finally
            {
                fixture?.Dispose();
                if (!closed)
                {
                    try { assets.ReleaseAll(); await assets.CloseContentDirectoryAsync(); }
                    catch (Exception cleanup) { Debug.LogWarning("[K3 cell test] cleanup after failure: " + cleanup.Message); }
                }
            }
        }

        private BuildContentResult Build(out string published)
        {
            Route.EnsureFolder(FixtureParent);
            _folder = FixtureParent + "/" + Guid.NewGuid().ToString("N");
            Route.EnsureFolder(_folder);
            _deliveryRoot = Path.Combine(Path.GetTempPath(), "osm-k3-cells", Guid.NewGuid().ToString("N"));
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var a = CreateScene(CellA);
                var b = CreateScene(CellB);
                AssetDatabase.SaveAssets();
                var artifacts = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "TestResults", "bs3-fixture"));
                var built = new BuildContentCoordinator().Build(Route.Request(ContentSet, artifacts,
                    ("k3-a", CellA, a, "Full"), ("k3-b", CellB, b, "Full")));
                Assert.That(built.IsSuccess, Is.True, built.Summary);
                _contentPaths.Add(built.ContentPath!);
                published = ContentTransportPublisher.Publish(built, Path.Combine(_deliveryRoot, "published"));
                return built;
            }
            finally
            {
                if (previous.Any(x => x.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(_folder);
                _folder = "";
            }
        }

        private string CreateScene(string name)
        {
            var path = _folder + "/" + name + ".unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(name);
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private async Task<ContentInstallResult> InstallAsync(string published, string digest, string revision)
        {
            using var cancellation = new CancellationTokenSource();
            cancellation.CancelAfter(TimeSpan.FromSeconds(60));
            var request = new ContentInstallRequest(digest, ContentSet, revision, BuildContentCoordinator.TargetName, 2, long.MaxValue);
            using var local = new LocalContentArtifactSource(published);
            return await new ContentInstaller(new ContentCacheStore(Path.Combine(_deliveryRoot, "cache")))
                .InstallAsync(request, local, cancellation.Token);
        }

        /// <summary>Play に入ると必ず起動する SampleGame を、Director ができた後に止める。以後の Scene はこの test だけが出し入れする。</summary>
        private static IEnumerator StopGame()
        {
            const BindingFlags instanceMember = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = TypeCache.GetTypesDerivedFrom<AbstractApplicationInitializer>()
                .Single(t => t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)
                    .Any(m => m.IsDefined(typeof(RuntimeInitializeOnLoadMethodAttribute), false)));
            var game = type.GetField("s_instance", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);
            var director = typeof(AbstractApplicationInitializer).GetField("_sceneDirector", instanceMember)!;
            for (var frame = 0; frame < 1800 && director.GetValue(game) == null; frame++) yield return null;
            Assert.That(director.GetValue(game), Is.Not.Null, "前提: SampleGame の起動が Director まで進む");
            yield return null;
            typeof(AbstractApplicationInitializer).GetMethod("ReleaseAll", instanceMember)!.Invoke(game, null);
            yield return null;
        }

        private static async UniTask UnloadOthersAsync(string keep)
        {
            var others = new List<Scene>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.name != keep) others.Add(scene);
            }

            foreach (var scene in others) await SceneManager.UnloadSceneAsync(scene);
        }

        private static int CountScenes(string name)
        {
            var count = 0;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).name == name) count++;
            }

            return count;
        }

        /// <summary>論理 node の World の下に、距離で出し入れするセルを 2 つ持つ世界。</summary>
        private sealed class Fixture : IDisposable
        {
            private readonly SceneDirector _director;
            private readonly GameObject _ui;
            private readonly List<ScriptableObject> _created = new();
            private ISceneInstance? _world;

            internal Fixture(OneStarMaker.Runtime.AssetManagement.AssetManagement assets, ContentRequestLoader loader)
            {
                var world = Resource(World, null, false);
                var map = ScriptableObject.CreateInstance<SceneResourceMap>();
                _created.Add(map);
                Set(map, "_dictionary", new Dictionary<string, SceneResource>
                {
                    [World] = world,
                    [CellA] = Resource(CellA, world, true),
                    [CellB] = Resource(CellB, world, true),
                });
                _ui = new GameObject("K3UI");
                UnityEngine.Object.DontDestroyOnLoad(_ui);
                var uiCommon = _ui.AddComponent<UICommon>();
                // panel を持たないので、準備の完了は誰も待たない。決着させないと、破棄の例外が後の test の間に未観測として log に出る。
                ((UniTaskCompletionSource)typeof(UICommon).GetField("_panelReady", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(uiCommon))
                    .TrySetResult();
                _director = new SceneDirector(new Factory(), uiCommon, map, new NoLoading(), assets, "Full", true, loader, "Full");
            }

            internal IScenes Scenes => _director;

            internal WorldStreamingController Controller { get; private set; } = null!;

            internal async UniTask OpenAsync()
            {
                _world = await Scenes.Add(World);
                Controller = new WorldStreamingController(
                    new StreamingCandidateSet(new[] { new StreamingCandidate(CellA, Volume(0f)), new StreamingCandidate(CellB, Volume(1000f)) }),
                    new StreamingPolicySettings(600f, 700f, 2),
                    new SceneDirectorStreamingBackend(Scenes, _world));
            }

            internal async UniTask CloseWorldAsync() => await Scenes.Remove(_world!);

            internal bool IsReady(string cell) => Scenes.Find(cell) is { IsAvailable: true };

            internal async UniTask TickUntil(Vector3 focus, Func<bool> reached, string what)
            {
                for (var frame = 0; frame < FrameLimit; frame++)
                {
                    Controller.Tick(focus);
                    if (reached()) return;
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                Assert.Fail(what + ": not reached within " + FrameLimit + " frames");
            }

            public void Dispose()
            {
                _director.Dispose();
                UnityEngine.Object.Destroy(_ui);
                foreach (var value in _created) UnityEngine.Object.Destroy(value);
            }

            private static Bounds Volume(float x) => new(new Vector3(x, 0f, 0f), new Vector3(100f, 10f, 100f));

            private SceneResource Resource(string identity, SceneResource? parent, bool hasScene)
            {
                var resource = ScriptableObject.CreateInstance<SceneResource>();
                _created.Add(resource);
                resource.Identity = identity;
                // loader は key で引くので、payload の参照は「実体が在る」印にだけ使われる。
                var payloads = new List<AssetPayload>();
                if (hasScene) payloads.Add(new AssetPayload("", new AssetReference(identity)));
                Set(resource, "_sceneAssetDescription", new SceneAssetDescription(identity, LoadType.OnDemand, payloads));
                if (parent != null)
                {
                    resource.Parent = parent;
                    ((List<SceneResource>)typeof(SceneResource).GetField("_children", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(parent)).Add(resource);
                }

                return resource;
            }

            private static void Set(object target, string field, object value)
                => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);
        }

        private sealed class Factory : ISceneFactory
        {
            public SceneBase CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery) => new(sceneResource, sceneQuery);
        }

        private sealed class NoLoading : ILoadingDisplay
        {
            public UniTask Show(LoadingDisplayType displayType, CancellationToken ct) => UniTask.CompletedTask;

            public UniTask Hide(CancellationToken ct) => UniTask.CompletedTask;
        }
    }
}
