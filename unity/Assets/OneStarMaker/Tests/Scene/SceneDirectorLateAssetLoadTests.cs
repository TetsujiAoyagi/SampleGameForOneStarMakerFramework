#nullable enable

using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    public sealed class SceneDirectorLateAssetLoadTests : SceneDirectorTestBase
    {
        [UnityTest]
        public IEnumerator ClosedDirectorDoesNotRegisterLateAddressableScene() => UniTask.ToCoroutine(async () =>
        {
            const string identity = "DirectorLateAddressableLifetime";
            var resource = SceneTestHelper.CreateSceneResource(identity, LoadType.OnDemand);
            var description = new SceneAssetDescription();
            description.AddPayload("", new AssetReference("00000000000000000000000000000d12"));
            typeof(SceneResource).GetField("_sceneAssetDescription", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(resource, description);
            Map = SceneTestHelper.CreateSceneResourceMap(resource);
            CreatedSOs.AddRange(new ScriptableObject[] { resource, Map });

            var backend = new LifetimeBackend();
            AssetManagement = new Runtime.AssetManagement.AssetManagement(backend);
            var observer = new AssetLoadObserver(AssetManagement);
            using var director = new SceneDirector(Factory, UICommon, Map, new FakeLoadingDisplay(), observer);
            int loadedHooks = 0;
            Factory.OnCreated = scene => scene.LoadedAction = _ => { loadedHooks++; return UniTask.CompletedTask; };
            var root = new GameObject("late fake root");
            try
            {
                var add = ObserveAdd(director, identity);
                for (int frame = 0; frame < 120 && backend.SceneLoads.Count == 0; frame++) await UniTask.Yield();
                Assert.That(backend.SceneLoads, Has.Count.EqualTo(1));
                Assert.That(observer.Terminal.Task.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(AssetManagement.FindLoadedSceneForTests(identity), Is.Null);
                director.Dispose();
                AssetManagement.ReleaseAll();
                Assert.That(AssetManagement.FindLoadedSceneForTests(identity), Is.Null);

                backend.SceneLoads[0].TrySetResult(new LifetimeScene(identity, root));
                var outcome = await observer.Terminal.Task;
                Assert.That(AssetManagement.FindLoadedSceneForTests(identity), Is.Null);
                Assert.That(outcome, Is.InstanceOf<ObjectDisposedException>());
                await add;
                Assert.That(loadedHooks, Is.Zero);
                Assert.That(backend.Unloaded, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        });

        private static async UniTask ObserveAdd(IScenes director, string identity)
        {
            try { await director.Add(identity); }
            catch (ObjectDisposedException) { }
        }

        private sealed class AssetLoadObserver : IAssetManagement
        {
            private readonly IAssetManagement _assets;
            internal readonly UniTaskCompletionSource<Exception?> Terminal = new();

            internal AssetLoadObserver(IAssetManagement assets) => _assets = assets;

            public async UniTask<ISceneHandle> LoadSceneAsync(string sceneIdentity, SceneAssetDescription desc,
                string variant = "", SceneLoadOptions options = default, CancellationToken ct = default)
            {
                try
                {
                    var handle = await _assets.LoadSceneAsync(sceneIdentity, desc, variant, options, ct);
                    Terminal.TrySetResult(null);
                    return handle;
                }
                catch (Exception ex)
                {
                    Terminal.TrySetResult(ex);
                    throw;
                }
            }

            public UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default)
                where T : UnityEngine.Object => _assets.LoadAssetAsync<T>(key, owner, ct);

            public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : UnityEngine.Object
                => _assets.LoadAppAssetSync<T>(key);

            public UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner,
                CancellationToken ct = default) where T : UnityEngine.Object
                => _assets.LoadContentAssetAsync<T>(logicalKey, representation, owner, ct);

            public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation,
                SceneLoadOptions options = default, CancellationToken ct = default)
                => _assets.LoadContentSceneAsync(sceneIdentity, representation, options, ct);

            public UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false,
                CancellationToken ct = default) => _assets.InstantiateAsync(key, parent, worldSpace, ct);

            public UniTask<GameObject> InstantiateContentAsync(string key, string representation, Transform? parent = null,
                bool worldSpace = false, CancellationToken ct = default)
                => _assets.InstantiateContentAsync(key, representation, parent, worldSpace, ct);

            public UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default)
                => _assets.UnloadSceneAsync(sceneIdentity, ct);

            public void ReleaseScene(string sceneIdentity) => _assets.ReleaseScene(sceneIdentity);
            public void Release(IAssetHandle handle) => _assets.Release(handle);
            public void ReleaseAll() => _assets.ReleaseAll();
        }
    }
}
