#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetBuildIntegration
{
    /// <summary>
    /// BuildSystem の登録（<see cref="ContentDirectorySession"/>）を、AssetManagement の directory の口に写す。
    /// 写すのは token の型、cache の key、状態の報告、計測の通知、Scene の load の設定だけ。
    /// </summary>
    /// <remarks>
    /// 数・層・登録の状態を持たない。token が解放済みか、あと幾つ生きているか、解除してよいかは session だけが決める。
    /// ここでも数えると、片方だけが進んだ時に、使用中の登録を解除するか、解除できない登録が残る。
    /// </remarks>
    internal sealed class ContentDirectoryAssetBackend : IContentDirectoryBackend
    {
        private readonly ContentDirectorySession _session;

        internal ContentDirectoryAssetBackend(ContentDirectorySession session)
            => _session = session ?? throw new ArgumentNullException(nameof(session));

        /// <summary>包んでいる登録がこの session そのもの（参照の同一）か。</summary>
        internal bool Wraps(ContentDirectorySession session) => ReferenceEquals(_session, session);

        public string BuildIdentity => _session.BuildIdentity;
        public string Target => _session.Target;
        public string CachePrefix => _session.CachePrefix;

        public DirectoryRetention? CaptureRetention()
        {
            var state = _session.CaptureRetention();
            return new DirectoryRetention(state.LiveTokens, state.UnreleasedLayers, state.PendingOperations, state.FailedCleanups,
                state.ReservationReturnConfirmed, state.CloseFailed, state.Faulted, state.Accepting);
        }

        public AssetKey GetObjectKey(string logicalKey, string representation)
        {
            var (cacheKey, category) = _session.ResolveObjectKey(logicalKey, representation);
            return AssetKey.FromContentDirectory(cacheKey, category);
        }

        public async UniTask<IBackendAsset> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct)
            where T : UnityEngine.Object
            => new AssetToken(await _session.LoadAssetAsync<T>(logicalKey, representation, ct));

        public UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct)
            => LoadSceneAsync(sceneIdentity, representation, options, ct, null);

        // 観測つきの口を必ず実装する。interface の既定の実装は通知を捨てるので、無くても load は成功し、native の区間の計測だけが黙って欠ける。
        public async UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct,
            IContentSceneLoadObservation? observation)
        {
            if (!options.ActivateOnLoad)
            {
                // session は有効化を遅らせない load だけを持つので、ここで拒む。受付の停止と取消は、他の load と同じく設定の誤りより先に出す。
                _session.EnsureAccepting();
                ct.ThrowIfCancellationRequested();
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Deferred scene activation is not supported by content directory loads.", BuildIdentity, Target, sceneIdentity, representation);
            }

            Action? nativeStarted = null;
            Action? nativeEnded = null;
            if (observation != null)
            {
                nativeStarted = observation.NativeStarted;
                nativeEnded = observation.NativeEnded;
            }

            return new SceneToken(await _session.LoadSceneAsync(sceneIdentity, representation, options.LoadMode, ct, nativeStarted, nativeEnded));
        }

        public async UniTask<IBackendInstance> InstantiateAsync(string logicalKey, string representation, Transform? parent, bool worldSpace, CancellationToken ct)
            => new InstanceToken(await _session.InstantiateAsync(logicalKey, representation, parent, worldSpace, ct));

        public void Release(IBackendAsset asset)
        {
            if (asset is AssetToken assetToken)
            {
                _session.Release(assetToken.Inner);
            }
            else if (asset is InstanceToken instanceToken)
            {
                _session.Release(instanceToken.Inner);
            }
        }

        public UniTask UnloadSceneAsync(IBackendScene scene)
            => scene is SceneToken token ? _session.UnloadSceneAsync(token.Inner) : UniTask.CompletedTask;

        public void ReleaseSceneAfterUnityShutdown(IBackendScene scene)
        {
            if (scene is SceneToken token) _session.ReleaseSceneAfterUnityShutdown(token.Inner);
        }

        public void ReleaseSceneTokenAfterPlayStop(IBackendScene scene)
        {
            if (scene is SceneToken token) _session.ReleaseSceneTokenAfterPlayStop(token.Inner);
        }

        public void ConfigureCacheEviction(Action evictRevisionEntries) => _session.ConfigureCacheEviction(evictRevisionEntries);

        public void EnsureAccepting() => _session.EnsureAccepting();

        // 停止の口は 1 対 1 で渡す。Play 停止と同期の終了は native を待たない口で、明示 close の口へ寄せると PlayerLoop 待ちで死鎖する。
        public void BeginStop() => _session.BeginStop();
        public UniTask StopAndDrainAsync() => _session.StopAndDrainAsync();
        public UniTask CloseAsync() => _session.CloseAsync();
        public void CompletePlayStop() => _session.CompletePlayStop();
        public void BeginSynchronousShutdown() => _session.BeginSynchronousShutdown();

        private sealed class AssetToken : IBackendAsset, IContentDirectoryToken
        {
            internal AssetToken(IContentAssetToken inner) => Inner = inner;
            internal IContentAssetToken Inner { get; }
            public UnityEngine.Object? Asset => Inner.Asset;
            public bool IsValid => Inner.IsValid;
        }

        // AssetManagement は instance を IBackendAsset として解放へ渡す。両方の型を実装しないと、解放が例外も無く抜ける。
        private sealed class InstanceToken : IBackendInstance, IBackendAsset, IContentDirectoryToken
        {
            internal InstanceToken(IContentInstanceToken inner) => Inner = inner;
            internal IContentInstanceToken Inner { get; }
            public GameObject? Instance => Inner.Instance;
            public UnityEngine.Object? Asset => Inner.Asset;
            public bool IsValid => Inner.IsValid;
        }

        private sealed class SceneToken : IBackendScene, IContentDirectoryToken
        {
            internal SceneToken(IContentSceneToken inner) => Inner = inner;
            internal IContentSceneToken Inner { get; }
            public bool IsLoaded => Inner.IsLoaded;
            public string Name => Inner.Name;
            public GameObject[] GetRootGameObjects() => Inner.GetRootGameObjects();
        }
    }

    /// <summary>
    /// AssetManagement へ session を渡す口。変換は install ごとにここで 1 つだけ作り、呼び手に渡さない
    /// （呼び手が別の変換を作ると、「今 install されているのはこの登録か」の参照の比較が外れる）。
    /// </summary>
    internal static class ContentDirectoryAssetManagementExtensions
    {
        internal static void InstallContentDirectory(this AssetManagement.AssetManagement assets, ContentDirectorySession session)
            => assets.InstallContentDirectory(new ContentDirectoryAssetBackend(session));

        /// <summary><paramref name="session"/> が今 install されている登録そのものか。受付中かは見ない（session が答える）。</summary>
        internal static bool IsInstalledContentDirectory(this AssetManagement.AssetManagement assets, ContentDirectorySession session)
            => assets.InstalledContentDirectory is ContentDirectoryAssetBackend installed && installed.Wraps(session);
    }
}
