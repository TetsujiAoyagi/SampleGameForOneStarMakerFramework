#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using UnityEngine;

namespace OneStarMaker.Tests.AssetManagement
{
    internal sealed class LifetimeBackend : IAssetBackend
    {
        internal readonly List<UniTaskCompletionSource<IBackendAsset>> AssetLoads = new();
        internal readonly List<UniTaskCompletionSource<IBackendScene>> SceneLoads = new();
        internal readonly List<IBackendAsset> Released = new();
        internal readonly List<IBackendScene> Unloaded = new();
        internal Func<IBackendAsset>? SyncLoad;
        internal Func<IBackendScene, UniTask>? Unload;
        internal Action<IBackendAsset>? OnRelease;

        /// <summary>LoadAssetAsync の呼び出しの中で、task を返す前に実行する。</summary>
        internal Action<UniTaskCompletionSource<IBackendAsset>>? OnAssetLoad;
        internal IBackendScene? ImmediateScene;

        public UniTask<IBackendAsset> LoadAssetAsync<T>(string address, CancellationToken ct) where T : UnityEngine.Object
        {
            var load = new UniTaskCompletionSource<IBackendAsset>();
            AssetLoads.Add(load);
            // 実物と同じく、受けた token の取消でロードごと失敗する。
            if (ct.CanBeCanceled) ct.Register(() => load.TrySetCanceled(ct));
            OnAssetLoad?.Invoke(load);
            return load.Task;
        }

        public IBackendAsset LoadAssetSync<T>(string address) where T : UnityEngine.Object => SyncLoad!();

        public UniTask<IBackendScene> LoadSceneAsync(string address, SceneLoadOptions options, CancellationToken ct)
        {
            var load = new UniTaskCompletionSource<IBackendScene>();
            SceneLoads.Add(load);
            if (ImmediateScene != null) load.TrySetResult(ImmediateScene);
            return load.Task;
        }

        public UniTask UnloadSceneAsync(IBackendScene scene, CancellationToken ct)
        {
            Unloaded.Add(scene);
            return Unload?.Invoke(scene) ?? UniTask.CompletedTask;
        }

        public void Release(IBackendAsset asset)
        {
            Released.Add(asset);
            if (asset is LifetimeAsset token) token.IsValid = false;
            OnRelease?.Invoke(asset);
        }

        public UniTask<IBackendInstance> InstantiateAsync(string address, Transform? parent, bool worldSpace, CancellationToken ct)
            => throw new NotSupportedException();
    }

    internal sealed class LifetimeAsset : IBackendAsset
    {
        internal LifetimeAsset(UnityEngine.Object asset) => Asset = asset;
        public UnityEngine.Object Asset { get; }
        public bool IsValid { get; internal set; } = true;
    }

    internal sealed class LifetimeScene : IBackendScene
    {
        private readonly GameObject[] _roots;

        internal LifetimeScene(string name, params GameObject[] roots)
        {
            Name = name;
            _roots = roots;
        }

        public string Name { get; }
        public bool IsLoaded => true;
        public GameObject[] GetRootGameObjects() => _roots;
    }
}
