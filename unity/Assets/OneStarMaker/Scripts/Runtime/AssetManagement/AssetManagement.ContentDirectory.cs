#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Foundation.Telemetry;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement
{
    public sealed partial class AssetManagement
    {
        private IContentDirectoryBackend? _contentDirectory;
        private readonly SemaphoreSlim _contentAssetLoadGate = new(1, 1);
        private readonly SemaphoreSlim _contentSceneLoadGate = new(1, 1);
        private readonly Dictionary<string, string> _contentSceneRepresentations = new(StringComparer.Ordinal);

#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
        // null なら（設定が無ければ）今の gate をそのまま使う。幅 1 と 2 の比較に gate の実装の差を混ぜないよう、測る時は幅 1 もこちらを通す。
        private MeasuredSceneLoadGate? _measuredSceneLoadGate;

        internal MeasuredSceneLoadGate? MeasuredSceneLoadGate => _measuredSceneLoadGate;

        /// <summary>
        /// 測定用の gate へ切り替える。directory を登録する前に 1 回だけ。load の途中で替えると、取った gate と返す gate が食い違う。
        /// </summary>
        internal void UseMeasuredSceneLoadGate(int width)
        {
            if (_contentDirectory != null)
                throw new InvalidOperationException("The measured scene load width must be set before a content directory is installed.");
            if (_measuredSceneLoadGate != null)
                throw new InvalidOperationException("The measured scene load width is already set.");
            _measuredSceneLoadGate = new MeasuredSceneLoadGate(width);
        }

#endif
        internal string? FindContentSceneRepresentationForTests(string identity)
            => _contentSceneRepresentations.TryGetValue(identity, out var representation) ? representation : null;

        internal void InstallContentDirectory(IContentDirectoryBackend session)
        {
            if (_contentDirectory != null) throw new InvalidOperationException("A content directory session is already installed.");
            _contentDirectory = session ?? throw new ArgumentNullException(nameof(session));
            session.ConfigureCacheEviction(() =>
            {
                if (IsInstalledContentDirectory(session)) EvictContentDirectoryCache();
            });
        }

        /// <summary>
        /// <paramref name="directory"/> が今登録している directory そのもの（参照の同一）か。受付中かは見ない（directory 側が答える）。
        /// 要求時解決の供給元が「自分の候補はこの AssetManagement が今読む directory の物か」を答えるために使う。
        /// identity を public に出さず、登録を知る側（供給元）が自分の登録を渡して尋ねる形にしている。
        /// </summary>
        internal bool IsInstalledContentDirectory(IContentDirectoryBackend directory)
            => _contentDirectory != null && ReferenceEquals(_contentDirectory, directory);

        internal async UniTask CloseContentDirectoryAsync()
        {
            var directory = RequireContentDirectory();
            var generation = _sceneLoadGeneration;
            // load の gate を取る前に停止を通知する。単位の session で追加の待ちに入った load は gate を持ったまま待つので、
            // 先に起こして受付の拒否で終わらせないと、close が gate を待つ死鎖になる。
            directory.BeginStop();
            if (!IsInstalledContentDirectory(directory)) return;
            await _contentAssetLoadGate.WaitAsync();
            try
            {
                if (!IsInstalledContentDirectory(directory)) return;
#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
                if (_measuredSceneLoadGate != null) await _measuredSceneLoadGate.EnterExclusiveAsync();
                else
#endif
                await _contentSceneLoadGate.WaitAsync();
                try
                {
                    if (!IsInstalledContentDirectory(directory)) return;
                    await directory.StopAndDrainAsync();
                }
#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
                finally { if (_measuredSceneLoadGate != null) _measuredSceneLoadGate.ExitExclusive(); else _contentSceneLoadGate.Release(); }
#else
                finally { _contentSceneLoadGate.Release(); }
#endif
            }
            finally { _contentAssetLoadGate.Release(); }
            // native terminal より先に scene 台帳を列挙すると、遅れて成功した Scene が列挙から漏れる。
            // 受付停止と terminal 待ちの後、唯一の owner 台帳にある Scene を unload する。
            foreach (var scene in _registry.GetScenes())
            {
                if (!IsInstalledContentDirectory(directory) || !IsSceneLoadCurrent(generation)) break;
                if (!scene.IsUnloaded && scene.Backend is IContentDirectoryToken
                    && _registry.TryGetScene(scene.Identity, out var current) && ReferenceEquals(current, scene))
                {
                    await directory.UnloadSceneAsync(scene.Backend);
                    if (!IsInstalledContentDirectory(directory) || !IsSceneLoadCurrent(generation)) break;
                    if (_registry.TryGetScene(scene.Identity, out current) && ReferenceEquals(current, scene))
                    {
                        scene.IsUnloaded = true;
                        ReleaseScene(scene.Identity);
                    }
                }
            }
            // ReleaseAll alone ends the old Scene rows, but the same directory still needs to close.
            if (!IsInstalledContentDirectory(directory)) return;
            await directory.CloseAsync();
            UninstallContentDirectoryIfCurrent(directory);
        }

        // Play 停止は Application.quitting の同期 ReleaseAll から呼ばれる。
        // UniTask.GetResult は未完了なら throw するだけで待たない。native UnloadSceneAsync を
        // ここで待つと PlayerLoop 待ちになり、同じメインスレッドで死鎖しうる。
        internal void CompleteContentDirectoryPlayStop()
        {
            var directory = _contentDirectory;
            if (directory == null) return;
            directory.CompletePlayStop();
            UninstallContentDirectoryIfCurrent(directory);
        }

        private void UninstallContentDirectoryIfCurrent(IContentDirectoryBackend directory)
        {
            if (!IsInstalledContentDirectory(directory)) return;
            _contentDirectory = null;
            _contentSceneRepresentations.Clear();
        }

        internal UniTask CompleteContentDirectoryPlayStopAsync()
        {
            CompleteContentDirectoryPlayStop();
            return UniTask.CompletedTask;
        }

        public async UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner, CancellationToken ct = default) where T : UnityEngine.Object
        {
            ThrowIfBindDestroyed(owner);
            var directory = RequireContentDirectory();
            var key = directory.GetObjectKey(logicalKey, representation);
            // registry を確認してから native load と Acquire を終えるまで直列化する。
            // 同時 caller が別 token を発行すると、後着 token は台帳に採用されず解放不能になる。
            await _contentAssetLoadGate.WaitAsync(ct);
            try
            {
                ThrowIfBindDestroyed(owner);
                directory.EnsureAccepting();
                IBackendAsset backend;
                if (_registry.TryGetAsset(key.Canonical, out var existing))
                {
                    // 共有 token は最初の caller が指定した型を記憶しない。二人目も実 Object で検査する。
                    var actual = existing.Backend.Asset;
                    if (actual == null || !typeof(T).IsInstanceOfType(actual))
                        throw new ContentDirectoryException(ContentDirectoryFailureCode.TypeMismatch, "Loaded content does not match the requested type.", directory.BuildIdentity, directory.Target, logicalKey, representation);
                    return AcquireHandle<T>(key, existing.Backend, owner);
                }
                else if (_cache != null && _cache.TryTake(key.Canonical, out var cached))
                {
                    var actual = cached.Asset;
                    if (actual == null || !typeof(T).IsInstanceOfType(actual))
                    {
                        directory.Release(cached);
                        throw new ContentDirectoryException(ContentDirectoryFailureCode.TypeMismatch, "Cached content does not match the requested type.", directory.BuildIdentity, directory.Target, logicalKey, representation);
                    }
                    backend = cached;
                }
                else
                    backend = await directory.LoadAssetAsync<T>(logicalKey, representation, ct);
                if (IsDestroyedBind(owner))
                {
                    directory.Release(backend);
                    ThrowIfBindDestroyed(owner);
                }
                return AcquireHandle<T>(key, backend, owner);
            }
            finally { _contentAssetLoadGate.Release(); }
        }

        public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default, CancellationToken ct = default)
            => LoadContentSceneCoreAsync(sceneIdentity, representation, options, ct, null, null);

        // Test-only clock injection follows the same gate, session and completion path as the public entry point.
        internal UniTask<ISceneHandle> LoadContentSceneWithProbeClock(string sceneIdentity, string representation,
            Func<LoadProbeTelemetry.Point> capture, Func<long> now, SceneLoadOptions options = default, CancellationToken ct = default)
            => LoadContentSceneCoreAsync(sceneIdentity, representation, options, ct,
                capture ?? throw new ArgumentNullException(nameof(capture)), now ?? throw new ArgumentNullException(nameof(now)));

        private async UniTask<ISceneHandle> LoadContentSceneCoreAsync(string sceneIdentity, string representation,
            SceneLoadOptions options, CancellationToken ct, Func<LoadProbeTelemetry.Point>? capture, Func<long>? now)
        {
            var generation = CaptureSceneLoadGeneration();
            var directory = RequireContentDirectory();
            // activation を保留すると native operation が terminal に達せず、返却 handle も渡せない。
            // この公開入口では完了まで所有するため、保留要求は開始前に拒否する。
            if (!options.ActivateOnLoad)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Deferred scene activation is not supported by content directory loads.", directory.BuildIdentity, directory.Target, sceneIdentity, representation);
            var probe = AppTelemetry.IsEnabled
                ? capture == null
                    ? new ContentSceneLoadProbe(LoadProbeTelemetry.Capture())
                    : new ContentSceneLoadProbe(capture(), now!)
                : null;
            var stage = "Failed";
            var success = false;
            var gateAcquired = false;
            try
            {
#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
                if (_measuredSceneLoadGate != null) await _measuredSceneLoadGate.EnterLoadAsync(sceneIdentity, ct);
                else
#endif
                await _contentSceneLoadGate.WaitAsync(ct);
                gateAcquired = true;
                if (probe != null) probe.GateAcquired();
                ThrowIfSceneLoadExpired(generation);
                directory.EnsureAccepting();
#if UNITY_EDITOR
                RejectReservedContentScene(directory, sceneIdentity, representation);
#endif
                if (_registry.TryGetScene(sceneIdentity, out var existing) && !existing.IsUnloaded)
                {
                    // Scene 台帳は identity 単位。異なる表現を同じ Scene と偽って返さない。
                    // 台帳は Addressables の Scene も同じ identity で持ち、表現の記録は Scene の unload では消えない。
                    // directory が読んだ Scene（token）でなければ、表現の記録が残っていても directory の Scene と偽って返さない。
                    if (existing.Backend is not IContentDirectoryToken
                        || !_contentSceneRepresentations.TryGetValue(sceneIdentity, out var loadedRepresentation)
                        || !string.Equals(loadedRepresentation, representation, StringComparison.Ordinal))
                        throw new ContentDirectoryException(ContentDirectoryFailureCode.EntryAmbiguous,
                            "Scene identity is already loaded with a different representation.", directory.BuildIdentity, directory.Target, sceneIdentity, representation);
                    stage = "AlreadyLoaded";
                    success = true;
                    return new SceneHandle(sceneIdentity, existing.Backend);
                }
                var scene = await directory.LoadSceneAsync(sceneIdentity, representation, options, ct, probe);
                if (!IsSceneLoadCurrent(generation))
                {
                    directory.ReleaseSceneTokenAfterPlayStop(scene);
                    ThrowIfSceneLoadExpired(generation);
                }
                _registry.AddScene(sceneIdentity, scene);
                _contentSceneRepresentations[sceneIdentity] = representation;
                stage = "Completed";
                success = true;
                return new SceneHandle(sceneIdentity, scene);
            }
            catch (OperationCanceledException)
            {
                stage = "Canceled";
                throw;
            }
            finally
            {
                LoadProbeTelemetry.Point? end;
                try { end = probe?.CaptureEndTime(); }
#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
                finally
                {
                    if (gateAcquired && _measuredSceneLoadGate != null) _measuredSceneLoadGate.ExitLoad(sceneIdentity);
                    else if (gateAcquired) _contentSceneLoadGate.Release();
                }
#else
                finally { if (gateAcquired) _contentSceneLoadGate.Release(); }
#endif
                if (end.HasValue) probe!.Complete(sceneIdentity, stage, success, end.Value);
            }
        }

        public async UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null, bool worldSpace = false, CancellationToken ct = default)
        {
            var directory = RequireContentDirectory();
            var backendInstance = await directory.InstantiateAsync(logicalKey, representation, parent, worldSpace, ct);
            var instance = backendInstance.Instance;
            if (instance == null)
            {
                // session は Instantiate の成功時点で live token を発行済み。GameObject が
                // 得られなくても token を返してから失敗を報告する。
                if (backendInstance is IBackendAsset failedAsset) directory.Release(failedAsset);
                throw new ContentDirectoryException(ContentDirectoryFailureCode.OperationFailed, "Content prefab instantiation returned null.", directory.BuildIdentity, directory.Target, logicalKey, representation);
            }
            var owner = AssetOwner.Bind(instance);
            if (backendInstance is IBackendAsset backendAsset)
            {
                var source = directory.GetObjectKey(logicalKey, representation);
                _registry.Acquire(source.Canonical + ":instance:" + owner.GameObjectId, source, backendAsset, owner, AssetType.Prefab, true);
            }
            AttachDestroyReleaseIfNeeded(owner);
            return instance;
        }

        private IContentDirectoryBackend RequireContentDirectory()
            => _contentDirectory ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.DirectoryNotRegistered, "No Content Directory session is installed.");

        private void EvictContentDirectoryCache()
        {
            if (_contentDirectory == null) return;
            _cache?.EvictByPrefix(_contentDirectory.CachePrefix);
        }
    }
}
