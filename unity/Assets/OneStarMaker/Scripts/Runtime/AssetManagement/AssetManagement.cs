#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement.Cache;
using OneStarMaker.Runtime.AssetManagement.Components;
using OneStarMaker.Runtime.AssetManagement.Internal;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement
{
    /// <summary>
    /// アセットとシーンのロード寿命をスコープ付きで一元管理する。
    /// </summary>
    public sealed partial class AssetManagement : IAssetManagement, IAssetDiagnostics
    {
        // readonly ではない唯一の理由は SealAddressables。差し替えはそこで 1 回だけ起きる。
        private IAssetBackend _backend;
        private readonly IAssetResidentCache? _cache;
        private readonly AssetRegistry _registry = new();
        private readonly IContentSceneLoadObserver? _sceneLoadObserver;

        private long _sceneLoadGeneration;
        private int _releaseAllDepth;

        /// <summary>走っている <see cref="ReleaseScene"/> か <see cref="ReleaseAll"/> が、返却の失敗を集める先。無ければ失敗はそのまま投げる。</summary>
        private ReturnFailures? _returnFailures;

        /// <summary>
        /// key の共有をしない backend 呼び出し（Scene ロードと Instantiate）のうち、await 中のものの数。
        /// これらは <see cref="_inFlight"/> に載らないが、封じる前の backend で完了して registry に入りうるので、
        /// 封じる判定では in-flight として数える。
        /// </summary>
        private int _pendingUnsharedBackendCalls;

        /// <summary>
        /// 封じた時点で registry にあった Addressables 由来の key。null なら封じていない。
        /// これ以外の address key は、封じた後は registry・cache・in-flight のどこからも返さない。
        /// </summary>
        private HashSet<string>? _sealedAddressKeys;

        public AssetManagement()
            : this(new AddressableBackend())
        {
        }

        public AssetManagement(MemoryBudgetConfig? budgetConfig)
        {
            _backend = new AddressableBackend();
            _cache = budgetConfig != null
                ? new AssetResidentCache(budgetConfig, budgetConfig.HalfLifeSeconds, ReleaseBackend)
                : null;
        }

        internal AssetManagement(IAssetBackend backend)
            : this(backend, null)
        {
        }

        internal AssetManagement(IAssetBackend backend, IAssetResidentCache? cache)
            : this(backend, cache, null)
        {
        }

        /// <param name="sceneLoadObserver">
        /// content の Scene の load を観測する側。null なら観測しない（単独で使う時の正常な形）。後から差し替えられると
        /// 接続より前の load や load の途中の差し替えが生じるので、ここでだけ受け取る。
        /// </param>
        internal AssetManagement(IAssetBackend backend, IAssetResidentCache? cache, IContentSceneLoadObserver? sceneLoadObserver)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _cache = cache;
            _sceneLoadObserver = sceneLoadObserver;
        }

        /// <summary>
        /// Content Directory mode の起動で、config を読んだ直後に Addressables の取得経路を封じる。
        /// backend を <see cref="SealedAssetBackend"/> に差し替え（backend 呼び出しはどの公開 member から到達しても拒否）、
        /// backend を経由しない経路も閉じる: in-flight が 1 件でもあれば例外（封じる時点を初期化の同期区間に限る）、
        /// resident cache の Addressables 由来の entry を落とし、封じる時点で registry にある address key だけを以後も許可する
        /// （現状は config の TextAsset 1 件）。安全性が呼ぶ時点の状態に依存することを、この assert と記録で明示する。
        /// 2 回目以降は no-op。Addressables mode では呼ばない。
        /// </summary>
        internal void SealAddressables()
        {
            if (_sealedAddressKeys != null)
            {
                return;
            }

            var inFlight = _inFlight.Count + _pendingUnsharedBackendCalls;
            if (inFlight != 0)
            {
                throw new InvalidOperationException(
                    $"Cannot seal the Addressables backend while {inFlight} load(s) are in flight; seal only in the synchronous startup section.");
            }

            var allowed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var loaded in _registry.GetAllLoadedAssets())
            {
                if (loaded.Backend is not IContentDirectoryToken)
                {
                    allowed.Add(loaded.Key);
                }
            }

            // cache の key は canonical key。Addressables 由来は address: / description: で始まり、directory は directory: で始まる。
            _cache?.EvictByPrefix(AssetKey.AddressPrefix);
            _cache?.EvictByPrefix(AssetKey.DescriptionPrefix);
            _backend = new SealedAssetBackend(_backend);
            _sealedAddressKeys = allowed;
        }

        /// <summary>封じたか（診断・テスト用）。</summary>
        internal bool IsAddressablesSealed => _sealedAddressKeys != null;

        private void RejectIfSealed(AssetKey key)
        {
            if (_sealedAddressKeys != null && !_sealedAddressKeys.Contains(key.Canonical))
            {
                throw new InvalidOperationException(
                    "Addressables backend is sealed: the key was not loaded before the Content Directory mode was decided. key=" + key.Canonical);
            }
        }

        public async UniTask<IAssetHandle<T>> LoadAssetAsync<T>(
            AssetKey key,
            AssetOwner owner,
            CancellationToken ct = default) where T : UnityEngine.Object
        {
            ThrowIfBindDestroyed(owner);
            // 封じた後は registry・cache・in-flight のどれからも、記録した key 以外を返さない。
            RejectIfSealed(key);
            // 同じ取り消し済みの要求が、ほかの所有者の有無で成功にも取消にもならないよう、registry を見る前に決める。
            ct.ThrowIfCancellationRequested();
            if (_registry.TryGetAsset(key.Canonical, out var existing))
                return AcquireHandle<T>(key, existing.Backend, owner);
            if (_cache != null && _cache.TryTake(key.Canonical, out var cached))
            {
                if (IsDestroyedBind(owner))
                {
                    ReleaseUnusedAddressableToken(_backend, cached);
                    ThrowIfBindDestroyed(owner);
                }
                return AcquireHandle<T>(key, cached, owner);
            }

            return await JoinPendingAssetLoad<T>(key, owner, ct);
        }

        public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : UnityEngine.Object
        {
            RejectIfSealed(key);
            if (_registry.TryGetAsset(key.Canonical, out var existing))
                return AcquireHandle<T>(key, existing.Backend, AssetOwner.App);
            if (_cache != null && _cache.TryTake(key.Canonical, out var cached))
                return AcquireHandle<T>(key, cached, AssetOwner.App);

            var issuer = _backend;
            var token = issuer.LoadAssetSync<T>(key.Address);
            // WaitForCompletion can run a pending async load before the sync load returns.
            var handle = AcquireHandle<T>(key, token, AssetOwner.App);
            if (!ReferenceEquals(handle.Asset!.Backend, token))
                ReleaseUnusedAddressableToken(issuer, token);
            return handle;
        }

        private AssetHandle<T> AcquireHandle<T>(AssetKey key, IBackendAsset backend, AssetOwner owner)
            where T : UnityEngine.Object
        {
            ThrowIfBindDestroyed(owner);
            AttachDestroyReleaseIfNeeded(owner);
            var handle = new AssetHandle<T>(owner);
            _registry.Acquire(key.Canonical, key, backend, handle, key.Type, isInstance: false);
            return handle;
        }

        // CLR-null also occurs for the internal ID-only owner used by diagnostics.
        // A destroyed Bind still holds a GameObject reference, which compares equal to Unity null.
        private static bool IsDestroyedBind(AssetOwner owner)
            => owner.BoundObject is GameObject bound && bound == null;

        private static void ThrowIfBindDestroyed(AssetOwner owner)
        {
            if (IsDestroyedBind(owner))
                throw new OperationCanceledException("The asset's bound GameObject was destroyed.");
        }

        public async UniTask<ISceneHandle> LoadSceneAsync(
            string sceneIdentity,
            SceneAssetDescription desc,
            string variant = "",
            SceneLoadOptions options = default,
            CancellationToken ct = default)
        {
            var generation = CaptureSceneLoadGeneration();
            if (string.IsNullOrWhiteSpace(sceneIdentity))
            {
                throw new ArgumentException("Scene identity is required.", nameof(sceneIdentity));
            }

            if (desc == null)
            {
                throw new ArgumentNullException(nameof(desc));
            }

            // 封じた後は Scene 台帳の早期 return より前で拒否する。台帳には封じる前の Addressables Scene も
            // LoadContentSceneAsync が載せた directory Scene も同じ identity で入るので、台帳を見てから拒否すると
            // この Addressables 用の入口が成功してしまう。封じる前の Scene の unload は UnloadSceneAsync が受け持つ。
            if (_sealedAddressKeys != null)
            {
                throw new InvalidOperationException(
                    "Addressables backend is sealed: Scene loads by description are not available in Content Directory mode. scene=" + sceneIdentity);
            }

            if (_registry.TryGetScene(sceneIdentity, out var existing) && !existing.IsUnloaded)
            {
                return new SceneHandle(sceneIdentity, existing.Backend);
            }

            var key = AssetKey.FromDescription(desc, variant);
            IBackendScene backendScene;
            _pendingUnsharedBackendCalls++;
            try
            {
                backendScene = await _backend.LoadSceneAsync(key.Address, options, ct);
            }
            finally
            {
                _pendingUnsharedBackendCalls--;
            }

            ThrowIfSceneLoadExpired(generation);
            _registry.AddScene(sceneIdentity, backendScene);
            return new SceneHandle(sceneIdentity, backendScene);
        }

        public async UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default)
        {
            if (!_registry.TryGetScene(sceneIdentity, out var scene) || scene.IsUnloaded)
            {
                return;
            }

#if UNITY_EDITOR
            // 預かった Scene は預け元の unload で離す。directory の close の後も残るので、_contentDirectory を見ずに先に分ける
            // （下の else は封じた Addressables の backend に落ちる）。
            if (scene.Backend is AdoptedScene adopted)
            {
                await UnloadAdoptedSceneAsync(adopted);
            }
            else
#endif
            if (_contentDirectory != null && scene.Backend is IContentDirectoryToken)
            {
                await _contentDirectory.UnloadSceneAsync(scene.Backend);
            }
            else
            {
                await _backend.UnloadSceneAsync(scene.Backend, ct);
            }
            if (_registry.TryGetScene(sceneIdentity, out var current) && ReferenceEquals(current, scene))
                scene.IsUnloaded = true;
        }

        public async UniTask<GameObject> InstantiateAsync(
            AssetKey key,
            Transform? parent = null,
            bool worldSpace = false,
            CancellationToken ct = default)
        {
            IBackendInstance backendInstance;
            _pendingUnsharedBackendCalls++;
            try
            {
                backendInstance = await _backend.InstantiateAsync(key.Address, parent, worldSpace, ct);
            }
            finally
            {
                _pendingUnsharedBackendCalls--;
            }

            var instance = backendInstance.Instance;
            if (instance == null)
                throw new InvalidOperationException($"Instantiate failed: {key.Canonical}");

            var owner = AssetOwner.Bind(instance);
            if (backendInstance is IBackendAsset backendAsset)
            {
                var instanceKey = $"{key.Canonical}:instance:{owner.GameObjectId}";
                // instance エントリの辞書キーは suffix 付きだが、診断が返すべきキーは元プレハブの key。
                _registry.Acquire(instanceKey, key, backendAsset, owner, AssetType.Prefab, isInstance: true);
            }

            AttachDestroyReleaseIfNeeded(owner);
            return instance;
        }

        public void Release(IAssetHandle handle)
        {
            if (handle == null)
            {
                throw new ArgumentNullException(nameof(handle));
            }

            if (handle is not AssetAcquisition acquisition)
            {
                throw new ArgumentException(
                    $"この AssetManagement が発行していないハンドルは解放できません: {handle.GetType().Name}",
                    nameof(handle));
            }

            var last = _registry.Release(acquisition);
            if (last != null) ReleaseOrStore(last, _sceneLoadGeneration);
        }

        /// <inheritdoc/>
        public void ReleaseScene(string sceneIdentity)
        {
            // 契約: ReleaseScene は「所有アセット解放」だけ。Scene 本体の backend Unload はしない。
            // 通常の撤去では、Scene 本体の unload（UnloadSceneAsync）→ ここ、の順が必須。
            // Play Mode 終了などで未 Unload のまま来た場合は、ここではなく ReleaseAll（Shutdown）を使う。
            if (_registry.TryGetScene(sceneIdentity, out var scene) && !scene.IsUnloaded)
            {
                throw new InvalidOperationException(
                    $"ReleaseScene('{sceneIdentity}') は未アンロードの Scene 本体に対して呼べません。" +
                    " 先に UnloadSceneAsync するか、teardown なら ReleaseAll を使ってください。");
            }

            var unreturned = _registry.TakeUnreturned(sceneIdentity);
            var outer = _returnFailures;
            var failures = _returnFailures = new ReturnFailures(sceneIdentity, _sceneLoadGeneration);
            try
            {
                // 前に返せなかった物は、もう誰の取得でもないので cache へ入れず、backend へ直接返す。
                foreach (var asset in unreturned)
                {
                    ReleaseBackend(asset);
                }

                foreach (var loaded in _registry.ReleaseSceneOwned(sceneIdentity))
                {
                    ReleaseOrStore(loaded, failures.Generation);
                }
            }
            finally
            {
                _returnFailures = outer;
            }

            failures.Throw();
        }

        /// <inheritdoc/>
        public void ReleaseAll()
        {
            // A nested shutdown cannot reopen the Scene load boundary for the outer call.
            _sceneLoadGeneration++;
            _releaseAllDepth++;
            try { ReleaseAllCore(); }
            finally { _releaseAllDepth--; }
        }

        private long CaptureSceneLoadGeneration()
        {
            ThrowIfSceneLoadExpired(_sceneLoadGeneration);
            return _sceneLoadGeneration;
        }

        private bool IsSceneLoadCurrent(long generation)
            => _releaseAllDepth == 0 && _sceneLoadGeneration == generation;

        private void ThrowIfSceneLoadExpired(long generation)
        {
            if (!IsSceneLoadCurrent(generation))
                throw new ObjectDisposedException(nameof(AssetManagement), "ReleaseAll ended this Scene load's lifetime.");
        }

        private void ReleaseAllCore()
        {
            // Shutdown 契約:
            // Application.quitting / Play Mode 終了では Unity が先に Scene を解体している。
            // その状態で Addressables.UnloadSceneAsync を呼ぶと
            // 「Cannot find handle for scene」になり得るため、旧 backend は unload しない。
            // directory Scene も native UnloadSceneAsync を起こさない。token だけ同期で返し、
            // 続けて CompletePlayStop が unregister と OS lease を同じスタックで終える。
            foreach (var scene in _registry.GetScenes())
            {
                if (!scene.IsUnloaded)
                {
                    if (_contentDirectory != null && scene.Backend is IContentDirectoryToken)
                        _contentDirectory.ReleaseSceneTokenAfterPlayStop(scene.Backend);
                    _registry.MarkSceneUnloaded(scene.Identity);
                }
            }

#if UNITY_EDITOR
            // 預かった Scene も印だけを倒す（Unity が解体する）。預け元は 1 回の Play の物なので外す。
            DetachAdoptedSceneSource();
#endif
            ReleaseAllAssetsNow();
        }

        /// <summary>全部返す。返せない物が在っても最後まで進み、失敗は 1 件ずつログする（もう誰も返しに来ない）。</summary>
        private void ReleaseAllAssetsNow()
        {
            var outer = _returnFailures;
            _returnFailures = new ReturnFailures(null, _sceneLoadGeneration);
            try
            {
                foreach (var loaded in _registry.ReleaseAllAssets())
                {
                    ReleaseBackend(loaded.Backend);
                }

                _cache?.Clear();
                foreach (var asset in _registry.TakeAllUnreturned())
                {
                    ReleaseBackend(asset);
                }
            }
            finally
            {
                _returnFailures = outer;
            }
        }

        internal void NotifyGameObjectDestroyed(ulong gameObjectInstanceId)
        {
            var generation = _sceneLoadGeneration;
            foreach (var loaded in _registry.ReleaseGameObjectOwned(gameObjectInstanceId))
            {
                ReleaseOrStore(loaded, generation);
            }
        }

        internal int LoadedAssetCountForTests => _registry.AssetCount;

        internal AssetRegistry.LoadedScene? FindLoadedSceneForTests(string identity)
            => _registry.TryGetScene(identity, out var scene) ? scene : null;

        internal AssetAcquisition? GetAcquisitionForTests(AssetOwner owner, int position)
            => _registry.GetScope(owner)?[position];

        public IReadOnlyList<AssetOwner> GetOwners(AssetKey key)
        {
            if (!_registry.TryGetAsset(key.Canonical, out var loaded))
            {
                return Array.Empty<AssetOwner>();
            }

            return new List<AssetOwner>(loaded.Owners);
        }

        public IReadOnlyList<AssetKey> GetOwnedAssets(AssetOwner owner)
        {
            var keys = new List<AssetKey>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var loaded in _registry.GetAllLoadedAssets())
            {
                if (!ContainsOwner(loaded, owner))
                {
                    continue;
                }

                // instance エントリは元プレハブと同じ SourceKey を持つため、ここで畳む。
                if (!seen.Add(loaded.SourceKey.Canonical))
                {
                    continue;
                }

                keys.Add(loaded.SourceKey);
            }

            return keys;
        }

        private static bool ContainsOwner(AssetRegistry.LoadedAsset loaded, AssetOwner owner)
        {
            foreach (var entry in loaded.Owners)
            {
                if (entry.Equals(owner))
                {
                    return true;
                }
            }

            return false;
        }

        /// <param name="generation">返却を始めた時の世代。途中で <see cref="ReleaseAll"/> が走っていたら、cache に残さず返す（もう誰も空けない）。</param>
        private void ReleaseOrStore(AssetRegistry.LoadedAsset loaded, long generation)
        {
            if (_cache != null && !loaded.IsInstance && IsSceneLoadCurrent(generation))
            {
                // cache が後で追い出す時も、入れ替える時も、返却は ReleaseBackend を通す（失敗した asset がどれかを、そこで捕らえる）。
                _cache.Store(loaded.Key, loaded.Type, loaded.Backend, ReleaseBackend);
            }
            else
            {
                ReleaseBackend(loaded.Backend);
            }
        }

        private void ReleaseBackend(IBackendAsset asset)
        {
            var failures = _returnFailures;
            try
            {
                if (_contentDirectory != null && asset is IContentDirectoryToken)
                {
                    _contentDirectory.Release(asset);
                }
                else
                {
                    _backend.Release(asset);
                }
            }
            catch (Exception ex) when (failures != null)
            {
                failures.Add(ex);
                // 返却の中で ReleaseAll が走っていたら、もう次の ReleaseScene は来ないので控えない。
                if (failures.Scene != null && IsSceneLoadCurrent(failures.Generation))
                {
                    _registry.KeepUnreturned(failures.Scene, asset);
                }
            }
        }

        /// <summary>1 回の返却の間に起きた失敗。1 つの失敗で、残りの返却を止めないために集める。</summary>
        private sealed class ReturnFailures
        {
            private List<Exception>? _failures;

            /// <param name="scene">返せなかった asset を控える Scene。null なら控えず、失敗をその場でログする。</param>
            internal ReturnFailures(string? scene, long generation)
            {
                Scene = scene;
                Generation = generation;
            }

            internal string? Scene { get; }

            internal long Generation { get; }

            internal void Add(Exception failure)
            {
                if (Scene == null) Debug.LogException(failure);
                else (_failures ??= new List<Exception>(1)).Add(failure);
            }

            internal void Throw()
            {
                if (_failures == null) return;
                if (_failures.Count == 1) ExceptionDispatchInfo.Capture(_failures[0]).Throw();
                throw new AggregateException("Returning the assets of scene '" + Scene + "' failed.", _failures);
            }
        }

        private void AttachDestroyReleaseIfNeeded(AssetOwner owner)
        {
            if (owner.Kind != AssetOwnerKind.GameObject || owner.BoundObject == null)
            {
                return;
            }

            if (owner.BoundObject.GetComponent<AssetReleaseOnDestroy>() == null)
            {
                var component = owner.BoundObject.AddComponent<AssetReleaseOnDestroy>();
                component.Initialize(this);
            }
        }

        private sealed class AssetHandle<T> : AssetAcquisition, IAssetHandle<T> where T : UnityEngine.Object
        {
            public AssetHandle(AssetOwner owner) : base(owner) { }

            public string Key => Asset!.Key;

            // 返却権がなくなっても、共有中の同じ項目は最後の取得が終わるまで読める。
            public bool IsValid => Asset!.RefCount > 0 && Asset.Backend.IsValid;

            public T? Value => IsValid ? Asset!.Backend.Asset as T : null;
        }

        private sealed class SceneHandle : ISceneHandle
        {
            private readonly IBackendScene _scene;

            public SceneHandle(string identity, IBackendScene scene)
            {
                Identity = identity;
                _scene = scene;
            }

            public string Identity { get; }

            public bool IsLoaded => _scene.IsLoaded;

            public string Name => _scene.Name;

            public GameObject[] GetRootGameObjects() => _scene.GetRootGameObjects();
        }
    }
}
