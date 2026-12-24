#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using UnityEngine;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>1 つの名前の ReleaseScene だけを失敗させ、投げた回数を数える包み（代わりの検査用）。他は中身へ渡す。</summary>
    internal sealed class ReleaseSceneFault : IAssetManagement
    {
        private readonly IAssetManagement _inner;
        private readonly string _identity;
        private readonly Exception _fault;

        internal ReleaseSceneFault(IAssetManagement inner, string identity, Exception fault)
        {
            _inner = inner;
            _identity = identity;
            _fault = fault;
        }

        internal int Thrown { get; private set; }

        public void ReleaseScene(string sceneIdentity)
        {
            if (sceneIdentity == _identity)
            {
                Thrown++;
                throw _fault;
            }

            _inner.ReleaseScene(sceneIdentity);
        }

        public UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default) where T : UnityEngine.Object
            => _inner.LoadAssetAsync<T>(key, owner, ct);

        public UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner,
            CancellationToken ct = default) where T : UnityEngine.Object
            => _inner.LoadContentAssetAsync<T>(logicalKey, representation, owner, ct);

        public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default,
            CancellationToken ct = default)
            => _inner.LoadContentSceneAsync(sceneIdentity, representation, options, ct);

        public UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null,
            bool worldSpace = false, CancellationToken ct = default)
            => _inner.InstantiateContentAsync(logicalKey, representation, parent, worldSpace, ct);

        public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : UnityEngine.Object => _inner.LoadAppAssetSync<T>(key);

        public UniTask<ISceneHandle> LoadSceneAsync(string sceneIdentity, SceneAssetDescription desc, string variant = "",
            SceneLoadOptions options = default, CancellationToken ct = default)
            => _inner.LoadSceneAsync(sceneIdentity, desc, variant, options, ct);

        public UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default) => _inner.UnloadSceneAsync(sceneIdentity, ct);

        public UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false, CancellationToken ct = default)
            => _inner.InstantiateAsync(key, parent, worldSpace, ct);

        public void Release(IAssetHandle handle) => _inner.Release(handle);

        public void ReleaseAll() => _inner.ReleaseAll();
    }
}
