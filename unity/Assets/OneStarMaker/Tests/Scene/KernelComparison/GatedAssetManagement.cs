#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using UnityEngine;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>
    /// IAssetManagement の包み。ReleaseScene（段 ScopeRelease の前半。Director では同期の呼び出し）を、本物へ渡す前に
    /// DirectorDriver へ知らせ、台本が解放の失敗を置いていれば投げる。他は全部、本物（FakeAssetBackend 入り）へ渡す。
    /// </summary>
    internal sealed class GatedAssetManagement : IAssetManagement
    {
        private readonly IAssetManagement _inner;
        private readonly DirectorDriver _driver;

        internal GatedAssetManagement(IAssetManagement inner, DirectorDriver driver)
        {
            _inner = inner;
            _driver = driver;
        }

        public void ReleaseScene(string sceneIdentity)
        {
            _driver.OnReleaseScene(sceneIdentity);
            _inner.ReleaseScene(sceneIdentity);
        }

        public UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default) where T : Object
            => _inner.LoadAssetAsync<T>(key, owner, ct);

        public UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner,
            CancellationToken ct = default) where T : Object
            => _inner.LoadContentAssetAsync<T>(logicalKey, representation, owner, ct);

        public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default,
            CancellationToken ct = default)
            => _inner.LoadContentSceneAsync(sceneIdentity, representation, options, ct);

        public UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null,
            bool worldSpace = false, CancellationToken ct = default)
            => _inner.InstantiateContentAsync(logicalKey, representation, parent, worldSpace, ct);

        public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : Object => _inner.LoadAppAssetSync<T>(key);

        public UniTask<ISceneHandle> LoadSceneAsync(string sceneIdentity, SceneAssetDescription desc, string variant = "",
            SceneLoadOptions options = default, CancellationToken ct = default)
            => _inner.LoadSceneAsync(sceneIdentity, desc, variant, options, ct);

        public UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default) => _inner.UnloadSceneAsync(sceneIdentity, ct);

        public UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false,
            CancellationToken ct = default)
            => _inner.InstantiateAsync(key, parent, worldSpace, ct);

        public void Release(IAssetHandle handle) => _inner.Release(handle);

        public void ReleaseAll() => _inner.ReleaseAll();
    }
}
