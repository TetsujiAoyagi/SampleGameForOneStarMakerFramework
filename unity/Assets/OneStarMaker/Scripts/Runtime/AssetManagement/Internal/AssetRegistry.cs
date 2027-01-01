#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    /// <summary>
    /// ロード済みアセットと所有者を追跡する唯一の台帳。
    /// </summary>
    internal sealed class AssetRegistry
    {
        internal sealed class LoadedAsset
        {
            public LoadedAsset(string key, AssetKey sourceKey, IBackendAsset backend, AssetType type, bool isInstance)
            {
                Key = key;
                SourceKey = sourceKey;
                Backend = backend;
                Type = type;
                IsInstance = isInstance;
                RefCount = 1;
                Owners = new List<AssetOwner>();
            }

            public string Key { get; }

            /// <summary>
            /// このエントリの元になった AssetKey。台帳の辞書キー（<see cref="Key"/>）は
            /// instance エントリで suffix が付くため一致しない。文字列から復元はできないので保持する。
            /// </summary>
            public AssetKey SourceKey { get; }

            public IBackendAsset Backend { get; }
            public AssetType Type { get; }
            public bool IsInstance { get; }
            public int RefCount { get; set; }
            public List<AssetOwner> Owners { get; }
        }

        internal sealed class LoadedScene
        {
            // directory から読んだ Scene だけが持つ。行を作る時に決まり、登録が外れても消さない（外れた登録は次の登録と一致しない）。
            private readonly IContentDirectoryBackend? _sourceDirectory;
            private readonly string? _sourceRepresentation;

            public LoadedScene(string identity, IBackendScene backend)
            {
                Identity = identity;
                Backend = backend;
            }

            public LoadedScene(
                string identity, IBackendScene backend, IContentDirectoryBackend sourceDirectory, string sourceRepresentation)
                : this(identity, backend)
            {
                _sourceDirectory = sourceDirectory;
                _sourceRepresentation = sourceRepresentation;
            }

            public string Identity { get; }
            public IBackendScene Backend { get; }
            public bool IsUnloaded { get; set; }

            /// <summary>
            /// <paramref name="directory"/>（参照の同一）が <paramref name="representation"/> で読んだ Scene か。
            /// directory から読んでいない Scene は、どの登録にも偽を返す。unload 済みかは見ない。
            /// </summary>
            public bool WasLoadedFrom(IContentDirectoryBackend directory, string representation)
                => ReferenceEquals(_sourceDirectory, directory)
                    && string.Equals(_sourceRepresentation, representation, StringComparison.Ordinal);
        }

        private readonly Dictionary<string, LoadedAsset> _assets = new(StringComparer.Ordinal);
        private readonly Dictionary<string, LoadedScene> _scenes = new(StringComparer.Ordinal);

        private readonly Dictionary<string, AssetAcquisitionScope> _sceneOwned = new(StringComparer.Ordinal);
        private readonly Dictionary<ulong, AssetAcquisitionScope> _goOwned = new();

        /// <summary>
        /// 取得は全部終わったが、backend への返却が失敗した asset（返そうとしていた Scene の名前ごと）。次の <c>ReleaseScene</c> が返す。
        /// </summary>
        private readonly Dictionary<string, List<IBackendAsset>> _unreturned = new(StringComparer.Ordinal);

        public int AssetCount => _assets.Count;

        // Count the acquisition ledger directly. Source keys and the release indexes have different semantics.
        internal RegistryRetention CaptureRetention()
        {
            int app = 0, manual = 0, mismatches = 0;
            var scene = new RetainedOwnerGroup.Builder();
            var bind = new RetainedOwnerGroup.Builder();
            foreach (var asset in _assets.Values)
            {
                if (asset.Owners.Count != asset.RefCount)
                    mismatches++;

                foreach (var owner in asset.Owners)
                {
                    switch (owner.Kind)
                    {
                        case AssetOwnerKind.App: app++; break;
                        case AssetOwnerKind.Manual: manual++; break;
                        case AssetOwnerKind.Scene: scene.Add(owner.Id); break;
                        case AssetOwnerKind.GameObject:
                            bind.Add(owner.Id);
                            break;
                    }
                }
            }
            return new RegistryRetention(_assets.Count, mismatches, app, manual, scene.Snapshot(), bind.Snapshot());
        }

        public bool TryGetAsset(string key, out LoadedAsset asset) => _assets.TryGetValue(key, out asset!);

        // instance はハンドルを公開しないが、同じ登録を使って破棄通知で回収する。
        public LoadedAsset Acquire(
            string key, AssetKey sourceKey, IBackendAsset backend, AssetOwner owner, AssetType type, bool isInstance)
            => Acquire(key, sourceKey, backend, new AssetAcquisition(owner), type, isInstance);

        internal LoadedAsset Acquire(
            string key, AssetKey sourceKey, IBackendAsset backend, AssetAcquisition acquisition, AssetType type, bool isInstance)
        {
            // Bind は再登録を拒否する。既存の参照数や逆引きを変える前に済ませる。
            if (_assets.TryGetValue(key, out var loaded))
            {
                acquisition.Bind(loaded);
                loaded.RefCount++;
            }
            else
            {
                loaded = new LoadedAsset(key, sourceKey, backend, type, isInstance);
                acquisition.Bind(loaded);
                _assets.Add(key, loaded);
            }

            loaded.Owners.Add(acquisition.Owner);
            GetScope(acquisition.Owner, create: true)?.Add(acquisition);
            return loaded;
        }

        internal LoadedAsset? Release(AssetAcquisition acquisition)
        {
            var asset = acquisition.Asset;
            // 同じ key の再取得や別の台帳のハンドルは、元の取得を閉じる権利にも触れない。
            if (asset == null || acquisition.IsClosed ||
                !_assets.TryGetValue(asset.Key, out var current) || current != asset)
                return null;

            int index = asset.Owners.IndexOf(acquisition.Owner);
            if (index < 0)
                throw new InvalidOperationException("Acquisition owner is missing from the asset registry.");

            if (acquisition.Position >= 0)
            {
                var scope = GetScope(acquisition.Owner)
                    ?? throw new InvalidOperationException("Acquisition scope is missing.");
                scope.Remove(acquisition);
            }

            acquisition.IsClosed = true;
            asset.Owners.RemoveAt(index);
            asset.RefCount--;
            if (asset.RefCount > 0) return null;

            _assets.Remove(asset.Key);
            return asset;
        }

        public IReadOnlyList<LoadedAsset> ReleaseSceneOwned(string sceneIdentity)
        {
            var owner = AssetOwner.Scene(sceneIdentity);
            _sceneOwned.Remove(owner.Id, out var scope);
            _scenes.Remove(owner.Id);
            return ReleaseScope(scope);
        }

        internal void KeepUnreturned(string sceneIdentity, IBackendAsset asset)
        {
            if (!_unreturned.TryGetValue(sceneIdentity, out var assets))
            {
                assets = new List<IBackendAsset>();
                _unreturned.Add(sceneIdentity, assets);
            }

            assets.Add(asset);
        }

        /// <summary>その Scene の、返せなかった asset を一覧から外して渡す（返却の中から再入しても、2 回返さない）。</summary>
        internal IReadOnlyList<IBackendAsset> TakeUnreturned(string sceneIdentity)
            => _unreturned.Remove(sceneIdentity, out var assets) ? assets : Array.Empty<IBackendAsset>();

        internal IReadOnlyList<IBackendAsset> TakeAllUnreturned()
        {
            var all = new List<IBackendAsset>();
            foreach (var assets in _unreturned.Values) all.AddRange(assets);
            _unreturned.Clear();
            return all;
        }

        public IReadOnlyList<LoadedAsset> ReleaseGameObjectOwned(ulong gameObjectId)
        {
            _goOwned.Remove(gameObjectId, out var scope);
            return ReleaseScope(scope);
        }

        private IReadOnlyList<LoadedAsset> ReleaseScope(AssetAcquisitionScope? scope)
        {
            if (scope == null) return Array.Empty<LoadedAsset>();
            var released = new List<LoadedAsset>();
            for (int i = 0; i < scope.Count; i++)
            {
                var acquisition = scope.Take(i);
                if (acquisition == null) continue;
                var last = Release(acquisition);
                if (last != null) released.Add(last);
            }
            return released;
        }

        public IReadOnlyList<LoadedAsset> ReleaseAllAssets()
        {
            var released = new List<LoadedAsset>(_assets.Count);
            foreach (var pair in _assets)
            {
                // cache や backend が有効なままでも、既発行のハンドルをここで無効にする。
                pair.Value.RefCount = 0;
                pair.Value.Owners.Clear();
                released.Add(pair.Value);
            }

            _assets.Clear();
            _sceneOwned.Clear();
            _goOwned.Clear();
            _scenes.Clear();
            return released;
        }

        public IReadOnlyList<LoadedScene> GetScenes()
        {
            return new List<LoadedScene>(_scenes.Values);
        }

        public void AddScene(string identity, IBackendScene backend)
        {
            _scenes[identity] = new LoadedScene(identity, backend);
        }

        /// <summary>
        /// directory から読んだ Scene を登録する。<paramref name="directory"/> はロードを始めた登録で、完了した時に据わっている登録ではない。
        /// </summary>
        public void AddContentScene(
            string identity, IBackendScene backend, IContentDirectoryBackend directory, string representation)
        {
            _scenes[identity] = new LoadedScene(identity, backend, directory, representation);
        }

        public bool TryGetScene(string identity, out LoadedScene scene) => _scenes.TryGetValue(identity, out scene!);

        internal IReadOnlyList<LoadedAsset> GetAllLoadedAssets()
        {
            return new List<LoadedAsset>(_assets.Values);
        }

        public void MarkSceneUnloaded(string identity)
        {
            if (_scenes.TryGetValue(identity, out var scene))
            {
                scene.IsUnloaded = true;
            }
        }

        internal AssetAcquisitionScope? GetScope(AssetOwner owner, bool create = false)
        {
            switch (owner.Kind)
            {
                case AssetOwnerKind.Scene:
                    return FindScope(_sceneOwned, owner.Id, create);
                case AssetOwnerKind.GameObject:
                    return FindScope(_goOwned, owner.GameObjectId, create);
                case AssetOwnerKind.App:
                case AssetOwnerKind.Manual:
                    return null;
                default:
                    throw new ArgumentOutOfRangeException(nameof(owner));
            }
        }

        private static AssetAcquisitionScope? FindScope<TKey>(
            Dictionary<TKey, AssetAcquisitionScope> scopes, TKey key, bool create) where TKey : notnull
        {
            if (scopes.TryGetValue(key, out var scope)) return scope;
            if (!create) return null;
            scope = new AssetAcquisitionScope();
            scopes.Add(key, scope);
            return scope;
        }
    }
}
