#nullable enable

using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    internal interface IContentDirectoryToken { }

    /// <summary>Addressables の文字列 port と分離した、revision 固定の Content Directory port。</summary>
    internal interface IContentDirectoryBackend
    {
        DirectoryRetention? CaptureRetention() => null;

        string BuildIdentity { get; }
        string Target { get; }
        string CachePrefix { get; }
        AssetKey GetObjectKey(string logicalKey, string representation);
        UniTask<IBackendAsset> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct)
            where T : UnityEngine.Object;
        UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct);
        UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct, IContentSceneLoadObservation? observation)
            => LoadSceneAsync(sceneIdentity, representation, options, ct);
        UniTask<IBackendInstance> InstantiateAsync(string logicalKey, string representation, Transform? parent, bool worldSpace, CancellationToken ct);
        UniTask UnloadSceneAsync(IBackendScene scene);
        void ReleaseSceneAfterUnityShutdown(IBackendScene scene);
        void ReleaseSceneTokenAfterPlayStop(IBackendScene scene);
        void Release(IBackendAsset asset);
        void ConfigureCacheEviction(Action evictRevisionEntries);
        // 明示 close の最初（load の gate を取る前）に呼ぶ停止の通知。受付を止め、要求の時点の供給を止め、追加の待ちの load を起こす。
        // 何度呼んでもよい。既定は何もしない（追加の待ちを持たない実装は StopAndDrainAsync で止まる）。
        void BeginStop() { }
        // 明示 close 専用。Play 停止から呼んではならない。
        UniTask StopAndDrainAsync();
        void EnsureAccepting();
        UniTask CloseAsync();
        // Play 停止専用。StopAndDrainAsync を呼んではならない。pending native を待たない。
        void CompletePlayStop();
        void BeginSynchronousShutdown();
    }

    internal enum DirectoryRetentionState { Closed, CloseFailed, Faulted, Stopping, Accepting }

    internal readonly struct DirectoryRetention
    {
        internal readonly DirectoryRetentionState State;
        internal readonly int LiveTokens;
        internal readonly int UnreleasedLayers;
        internal readonly int PendingOperations;
        internal readonly int FailedCleanups;
        internal readonly bool ReservationReturnConfirmed;
        internal int RegisteredSessions => UnreleasedLayers > 0 ? 1 : 0;

        internal DirectoryRetention(int liveTokens, int unreleasedLayers, int pendingOperations, int failedCleanups,
            bool reservationReturnConfirmed, bool closeFailed, bool faulted, bool accepting)
        {
            LiveTokens = liveTokens;
            UnreleasedLayers = unreleasedLayers;
            PendingOperations = pendingOperations;
            FailedCleanups = failedCleanups;
            ReservationReturnConfirmed = reservationReturnConfirmed;
            State = reservationReturnConfirmed ? DirectoryRetentionState.Closed
                : closeFailed ? DirectoryRetentionState.CloseFailed
                : faulted ? DirectoryRetentionState.Faulted
                : accepting ? DirectoryRetentionState.Accepting
                : DirectoryRetentionState.Stopping;
        }

        internal bool Matches(in DirectoryRetention other) =>
            State == other.State && LiveTokens == other.LiveTokens && UnreleasedLayers == other.UnreleasedLayers &&
            PendingOperations == other.PendingOperations && FailedCleanups == other.FailedCleanups &&
            ReservationReturnConfirmed == other.ReservationReturnConfirmed;
    }
}
