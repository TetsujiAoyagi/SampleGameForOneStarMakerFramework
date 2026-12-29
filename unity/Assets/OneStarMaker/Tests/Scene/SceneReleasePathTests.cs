#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// SceneManager に既に在った Scene と、Addressables から読んだ Scene の経路で、Unity に残っている Scene を「消えた」と言わないかを、
    /// Play の中の本物の Scene で見る。失敗は Unity 自身に起こさせる（残り 1 つの Scene の unload は始まらない）。
    /// </summary>
    public sealed class SceneReleasePathTests
    {
        private const string Target = "K3Target";
        private const string Keep = "K3Keep";
        private const string AddressedScene = "Assets/OneStarMaker/Scenes/UIScene.unity";
        private const int FrameLimit = 600;
        private const BindingFlags InstanceMember = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<ScriptableObject> _created = new();
        private string? _modeKey;
        private string? _previousMode;
        private SceneDirector? _director;
        private Runtime.AssetManagement.AssetManagement? _assets;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            _director?.Dispose();
            _director = null;
            _assets?.ReleaseAll();
            _assets = null;
            LogAssert.ignoreFailingMessages = true;
            if (EditorApplication.isPlaying) yield return new ExitPlayMode();
            // 途中で止めた Game の起動の、誰も受けない例外は、回収の時に log に出る。この test の失敗にしないように、ここで出し切る。
            GC.Collect();
            GC.WaitForPendingFinalizers();
            LogAssert.ignoreFailingMessages = false;
            if (_modeKey != null) Environment.SetEnvironmentVariable(_modeKey, _previousMode, EnvironmentVariableTarget.Process);
            _modeKey = null;
            foreach (var value in _created) if (value != null) UnityEngine.Object.DestroyImmediate(value);
            _created.Clear();
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator SceneManagerScene_LeavesTheNameOnlyWhenTheSceneIsGone()
        {
            PrepareQuietPlay();
            yield return new EnterPlayMode();
            yield return StopGame();
            yield return UniTask.ToCoroutine(() => ExerciseAsync(null, () => SceneManager.CreateScene(Target), Target));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator AddressablesScene_LeavesTheNameOnlyWhenTheSceneIsGone()
        {
            PrepareQuietPlay();
            yield return new EnterPlayMode();
            yield return StopGame();
            var payloads = new List<AssetPayload> { new("", new AssetReference(AddressedScene)) };
            yield return UniTask.ToCoroutine(() => ExerciseAsync(
                new SceneAssetDescription(Target, LoadType.OnDemand, payloads), () => { }, "UIScene"));
            yield return new ExitPlayMode();
        }

        /// <summary>解放に失敗した Scene が外で消え、同じ名前の別の Scene が開かれていても、やり直しはそれを外さない。</summary>
        [UnityTest]
        [Timeout(180000)]
        public IEnumerator SceneManagerScene_ReplacedOutside_IsNotUnloadedByTheRetry()
        {
            PrepareQuietPlay();
            yield return new EnterPlayMode();
            yield return StopGame();
            yield return UniTask.ToCoroutine(ReplacedOutsideAsync);
            yield return new ExitPlayMode();
        }

        /// <param name="description">Addressables の payload。null なら、prepare が SceneManager に置いた Scene を使う。</param>
        /// <param name="prepare">Add の前に、Scene を用意する。</param>
        /// <param name="unityName">Unity の Scene の名前。</param>
        private async UniTask ExerciseAsync(SceneAssetDescription? description, Action prepare, string unityName)
        {
            var keep = SceneManager.CreateScene(Keep);
            await UnloadAllExceptAsync(keep);
            var scenes = Open(description);

            // Scene が 2 つ以上在る普通の出し入れは、失敗にならない。
            for (var round = 0; round < 2; round++)
            {
                prepare();
                var usual = await Within(scenes.Add(Target).AsUniTask());
                var usualScene = SceneManager.GetSceneByName(unityName);
                Assert.That(usualScene.IsValid(), Is.True, "前提: Scene が出ている");
                await Within(scenes.Remove(usual).AsUniTask());
                Assert.That(usualScene.IsValid(), Is.False, "普通の撤去の後、Scene は無効");
            }

            // 残り 1 つになった Scene は、Unity が unload を始めない。
            prepare();
            var last = await Within(scenes.Add(Target).AsUniTask());
            var old = SceneManager.GetSceneByName(unityName);
            await UnloadAllExceptAsync(old);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(1), "前提: 残り 1 つ");

            var failure = await CaptureAsync(scenes.Remove(last).AsUniTask());
            Assert.That(old.IsValid(), Is.True, "前提: Scene は Unity に残っている");
            Assert.That(failure, Is.InstanceOf<SceneReleaseFailedException>(), "残っているのに、消えたと言わない: " + failure);
            var refused = scenes.Add(Target);
            Assert.That(refused.Status, Is.EqualTo(SceneRequestStatus.Rejected), "残っている間の Add は拒否される");
            Assert.That(refused.Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed));
            Assert.That(await Within(scenes.RetryRelease(last)), Is.False, "残り 1 つの間は、やり直しても残る");
            Assert.That(old.IsValid(), Is.True);

            // 別の Scene が在れば、やり直しで消え、また出せる。
            SceneManager.CreateScene(Keep + "2");
            Assert.That(await Within(scenes.RetryRelease(last)), Is.True);
            Assert.That(old.IsValid(), Is.False, "旧い Scene は無効");
            prepare();
            var again = await Within(scenes.Add(Target).AsUniTask());
            Assert.That(SceneManager.GetSceneByName(unityName).IsValid(), Is.True);
            await Within(scenes.Remove(again).AsUniTask());
            Assert.That(SceneManager.GetSceneByName(unityName).IsValid(), Is.False);
        }

        private async UniTask ReplacedOutsideAsync()
        {
            var old = SceneManager.CreateScene(Target);
            await UnloadAllExceptAsync(old);
            var scenes = Open(null);
            var last = await Within(scenes.Add(Target).AsUniTask());
            Assert.That(await CaptureAsync(scenes.Remove(last).AsUniTask()), Is.InstanceOf<SceneReleaseFailedException>(), "前提: 解放が失敗する");

            SceneManager.CreateScene(Keep);
            await SceneManager.UnloadSceneAsync(old);
            var stranger = SceneManager.CreateScene(Target);
            Assert.That(await Within(scenes.RetryRelease(last)), Is.True, "控えた Scene は、もう無い");
            Assert.That(stranger.IsValid() && stranger.isLoaded, Is.True, "同じ名前の別の Scene を外さない");
        }

        private IScenes Open(SceneAssetDescription? description)
        {
            var resource = SceneTestHelper.CreateSceneResource(Target);
            _created.Add(resource);
            if (description != null)
            {
                typeof(SceneResource).GetField("_sceneAssetDescription", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(resource, description);
            }

            var map = SceneTestHelper.CreateSceneResourceMap(resource);
            _created.Add(map);
            var ui = new GameObject("K3UI");
            UnityEngine.Object.DontDestroyOnLoad(ui);
            _assets = new Runtime.AssetManagement.AssetManagement();
            var uiCommon = ui.AddComponent<UICommon>();
            // panel を持たないので、準備の完了は誰も待たない。決着させないと、破棄の例外が後の test の間に未観測として log に出る。
            ((UniTaskCompletionSource)typeof(UICommon).GetField("_panelReady", InstanceMember)!.GetValue(uiCommon)).TrySetResult();
            _director = new SceneDirector(new FakeSceneFactory(), uiCommon, map, new NoLoading(), _assets);
            return _director;
        }

        // ─── Play の準備 ───

        /// <summary>
        /// Play に入ると必ず起動する Game を、Addressables の経路にする。Game の型の名前は書かず、Framework の型から見つける。
        /// </summary>
        private void PrepareQuietPlay()
        {
            var game = FindGame();
            _modeKey = (string)game.GetType().GetMethod("GetEnvironmentVariablePrefix", InstanceMember)!.Invoke(game, null) + "CONTENT__RUNTIMEMODE";
            _previousMode = Environment.GetEnvironmentVariable(_modeKey, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable(_modeKey, "addressables", EnvironmentVariableTarget.Process);
        }

        private static object FindGame()
            => TypeCache.GetTypesDerivedFrom<AbstractApplicationInitializer>()
                .Single(t => t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)
                    .Any(m => m.IsDefined(typeof(RuntimeInitializeOnLoadMethodAttribute), false)))
                .GetField("s_instance", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;

        /// <summary>起動した Game を、Director ができた後に止める。以後の Scene はこの test だけが出し入れする。</summary>
        private static IEnumerator StopGame()
        {
            // 起動を途中で止めた時と、解放の失敗と、Unity が unload を断る時の log は、この test の問いではない。
            LogAssert.ignoreFailingMessages = true;
            var game = FindGame();
            var director = typeof(AbstractApplicationInitializer).GetField("_sceneDirector", InstanceMember)!;
            for (var frame = 0; frame < 1800 && director.GetValue(game) == null; frame++) yield return null;
            Assert.That(director.GetValue(game), Is.Not.Null, "前提: Game の起動が Director まで進む");
            yield return null;
            typeof(AbstractApplicationInitializer).GetMethod("ReleaseAll", InstanceMember)!.Invoke(game, null);
            yield return null;
        }

        private static async UniTask UnloadAllExceptAsync(Scene keep)
        {
            var others = new List<Scene>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != keep) others.Add(scene);
            }

            foreach (var scene in others) await SceneManager.UnloadSceneAsync(scene);
        }

        private static async UniTask<T> Within<T>(UniTask<T> task)
        {
            var (completed, result) = await UniTask.WhenAny(task, UniTask.DelayFrame(FrameLimit, PlayerLoopTiming.Update));
            Assert.That(completed, Is.True, "not completed within " + FrameLimit + " frames");
            return result;
        }

        private static async UniTask<Exception?> CaptureAsync<T>(UniTask<T> task)
        {
            try
            {
                await Within(task);
                return null;
            }
            catch (Exception ex) when (ex is not AssertionException)
            {
                return ex;
            }
        }

        private sealed class NoLoading : ILoadingDisplay
        {
            public UniTask Show(LoadingDisplayType displayType, CancellationToken ct) => UniTask.CompletedTask;

            public UniTask Hide(CancellationToken ct) => UniTask.CompletedTask;
        }
    }
}
