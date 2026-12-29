#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Runtime.SceneSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OneStarMaker.Editor.Build.Materialization
{
    internal sealed class BootstrapAssetReader
    {
        private readonly IAssetDatabaseGateway _gateway;
        private readonly Func<string, Type, Object?> _loadAsset;
        private readonly AssetDependencySnapshotBuilder _dependencies;

        internal BootstrapAssetReader(IAssetDatabaseGateway gateway, Func<string, Type, Object?> loadAsset)
        {
            _gateway = gateway;
            _loadAsset = loadAsset;
            _dependencies = new AssetDependencySnapshotBuilder(gateway);
        }

        internal SceneResourceMap ReadMap(string path) => ReadAsset<SceneResourceMap>(path);

        internal BootstrapRoot ReadUi(BootstrapAssets input) =>
            ReadRoot(input.UiScenePath, ReadAsset<SceneAsset>(input.UiScenePath), input.UiSceneLogicalKey,
                input.Representation, input.ProvenanceSource, input.UiSceneLogicalKey);

        internal BootstrapRoot ReadMapRoot(BootstrapAssets input, SceneResourceMap map) =>
            ReadRoot(input.SceneResourceMapPath, map, input.SceneResourceMapLogicalKey,
                input.Representation, input.ProvenanceSource, input.SceneResourceMapLogicalKey);

        internal BootstrapRoot ReadProbe(BuildProbePrefab probe, string representation)
        {
            var prefab = ReadAsset<GameObject>(probe.AssetPath);
            if (!PrefabUtility.IsPartOfPrefabAsset(prefab))
                throw new InvalidOperationException("Probe is not a prefab asset: " + probe.AssetPath);
            return ReadRoot(probe.AssetPath, prefab, probe.LogicalKey, representation, probe.ProvenanceSource, probe.Token);
        }

        private T ReadAsset<T>(string path) where T : Object
        {
            T? asset;
            try { asset = _loadAsset(AssetDependencySnapshotBuilder.Normalize(path), typeof(T)) as T; }
            catch (Exception ex) { throw new InvalidOperationException("Cannot read asset: " + path, ex); }
            if (asset == null)
                throw new InvalidOperationException("Expected " + typeof(T).Name + " at " + path);
            return asset;
        }

        private BootstrapRoot ReadRoot(string path, Object asset, string key, string representation, string source, string sourceId)
        {
            var normalizedPath = AssetDependencySnapshotBuilder.Normalize(path);
            var issues = new List<BuildMaterializationIssue>();
            BuildDependencySnapshot? closure;
            try
            {
                if (!_gateway.IsMainAsset(asset) || !string.Equals(normalizedPath,
                    AssetDependencySnapshotBuilder.Normalize(_gateway.AssetPathOf(asset)), StringComparison.Ordinal))
                    throw new InvalidOperationException("The object is not the main asset at the requested path.");
                var guid = AssetDependencySnapshotBuilder.NormalizeGuid(_gateway.PathToGuid(normalizedPath));
                if (guid == null)
                    throw new InvalidOperationException("The asset has no valid GUID.");
                closure = _dependencies.Build(guid, key, issues);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Cannot materialize {key} at {path}: {ex.Message}", ex);
            }
            if (closure == null || issues.Count != 0)
                throw new InvalidOperationException($"Cannot materialize {key} at {path}: " +
                    string.Join("; ", issues.Select(x => x.Code + ":" + x.SubjectKey + ":" + x.Path + ":" + x.DetailKey)));
            if (!string.Equals(closure.RootPath, normalizedPath, StringComparison.Ordinal))
                throw new InvalidOperationException($"The GUID for {key} at {path} resolves to {closure.RootPath}.");
            return new BootstrapRoot(key, representation, source, sourceId, closure);
        }
    }
}
