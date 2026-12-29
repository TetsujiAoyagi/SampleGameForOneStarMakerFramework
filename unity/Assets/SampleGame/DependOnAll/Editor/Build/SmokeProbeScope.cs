#nullable enable
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    internal sealed class SmokeProbeScope
    {
        internal const string ProductionRoot = "Assets/OneStarMakerGenerated/BS4";
        private const string MarkerName = ".bs4-fixture-owner";
        private const string MarkerValue = "BS4-FIXTURE-V1";
        private const string PrefabName = "Bs4Probe.prefab";

        private readonly string assetRoot;
        private readonly string assetPrefab;
        private readonly string projectRoot;
        private readonly string[] folders;
        private readonly string diskRoot;
        private readonly TestHooks? hooks;

        private SmokeProbeScope(string root, TestHooks? hooks)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));
            folders = root.Split('/');
            if (folders.Length < 2 || folders[0] != "Assets" || folders.Any(folder =>
                folder.Length == 0 || folder.Trim() != folder || folder.EndsWith(".", StringComparison.Ordinal)
                || folder.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || folder.Contains('\\')))
                throw new ArgumentException("Smoke probe root must be a normalized path under Assets.", nameof(root));

            projectRoot = Path.GetDirectoryName(Path.GetFullPath(Application.dataPath))
                ?? throw new InvalidOperationException("The Unity project root could not be resolved.");
            diskRoot = Path.GetFullPath(Path.Combine(projectRoot, Path.Combine(folders)));
            assetRoot = root;
            assetPrefab = root + "/" + PrefabName;
            this.hooks = hooks;
        }

        internal static T Run<T>(string root, string token, Func<string, T> build) =>
            Run(root, token, build, null);

        internal static T Run<T>(string root, string token, Func<string, T> build, TestHooks? hooks)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Trim() != token)
                throw new ArgumentException("Smoke probe token must be nonempty and have no surrounding whitespace.", nameof(token));
            if (build == null)
                throw new ArgumentNullException(nameof(build));

            var scope = new SmokeProbeScope(root, hooks);
            scope.Remove();
            if (scope.CheckLocation())
                throw new InvalidOperationException($"Cannot create smoke probe because its directory exists: {root}");

            Exception? operationFailure = null;
            try
            {
                scope.Create(token);
                return build(scope.assetPrefab);
            }
            catch (Exception error)
            {
                operationFailure = error;
                throw;
            }
            finally
            {
                try
                {
                    scope.Remove();
                }
                catch (Exception cleanupFailure) when (operationFailure != null)
                {
                    throw new AggregateException($"Smoke probe operation and cleanup failed: {root}",
                        operationFailure!, cleanupFailure);
                }
            }
        }

        private void Create(string token)
        {
            Directory.CreateDirectory(diskRoot);
            using (var stream = new FileStream(Path.Combine(diskRoot, MarkerName), FileMode.CreateNew))
            using (var writer = new StreamWriter(stream))
                writer.Write(MarkerValue);
            hooks?.AfterMarker?.Invoke();

            var go = new GameObject("Bs4ContentOnlyProbe");
            try
            {
                var component = go.AddComponent<Bs4ContentOnlyProbe>();
                component.Configure(token);
                var save = hooks?.SavePrefab;
                var prefab = save == null ? PrefabUtility.SaveAsPrefabAsset(go, assetPrefab) : save(go, assetPrefab);
                if (prefab == null)
                    throw new InvalidOperationException($"Could not save smoke probe prefab: {assetPrefab}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private void Remove()
        {
            if (CheckLocation())
            {
                CheckOwnership();
                var deleteAsset = hooks?.DeleteAsset;
                var deleted = deleteAsset == null ? AssetDatabase.DeleteAsset(assetRoot) : deleteAsset(assetRoot);
                if (!deleted && CheckLocation())
                {
                    CheckOwnership();
                    DeleteFile(Path.Combine(diskRoot, PrefabName));
                    DeleteFile(Path.Combine(diskRoot, PrefabName + ".meta"));
                    DeleteFile(Path.Combine(diskRoot, MarkerName + ".meta"));
                    // Keep the ownership proof until the folder meta is gone, so a failed delete can be retried.
                    DeleteFile(diskRoot + ".meta");
                    DeleteFile(Path.Combine(diskRoot, MarkerName));
                    var deleteDirectory = hooks?.DeleteDirectory;
                    if (deleteDirectory == null)
                        Directory.Delete(diskRoot);
                    else
                        deleteDirectory(diskRoot);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
            }

            var diskPresent = CheckLocation();
            var folderImported = AssetDatabase.IsValidFolder(assetRoot);
            var prefabImported = AssetDatabase.LoadMainAssetAtPath(assetPrefab) != null;
            if (diskPresent || folderImported || prefabImported)
                throw new InvalidOperationException($"Smoke probe remains after cleanup: {assetRoot} "
                    + $"(on disk={diskPresent}, imported folder={folderImported}, imported prefab={prefabImported}).");
        }

        private bool CheckLocation()
        {
            if (!EntryExists(projectRoot, directory: true))
                throw new InvalidOperationException($"The Unity project root is missing: {projectRoot}");

            var path = projectRoot;
            var directoryExists = false;
            foreach (var folder in folders)
            {
                path = Path.Combine(path, folder);
                directoryExists = EntryExists(path, directory: true);
                if (directoryExists && path != diskRoot)
                    continue;
                var metaExists = EntryExists(path + ".meta", directory: false);
                if (!directoryExists && metaExists)
                    throw new InvalidOperationException($"Smoke probe location has an unowned folder meta: {path}.meta");
            }
            return directoryExists;
        }

        private void CheckOwnership()
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(diskRoot))
            {
                var name = Path.GetFileName(path);
                if (name != MarkerName && name != MarkerName + ".meta" && name != PrefabName && name != PrefabName + ".meta")
                    throw new InvalidOperationException($"Unexpected entry in smoke probe directory: {path}");
                EntryExists(path, directory: false);
            }

            var marker = Path.Combine(diskRoot, MarkerName);
            if (!EntryExists(marker, directory: false) || File.ReadAllText(marker) != MarkerValue)
                throw new InvalidOperationException($"Smoke probe ownership marker is missing or invalid: {marker}");
        }

        private bool EntryExists(string path, bool directory)
        {
            FileAttributes attributes;
            try
            {
                var getAttributes = hooks?.GetAttributes;
                attributes = getAttributes == null ? File.GetAttributes(path) : getAttributes(path);
            }
            catch (FileNotFoundException)
            {
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                return false;
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException($"Smoke probe location contains a link: {path}");
            if (((attributes & FileAttributes.Directory) != 0) != directory)
                throw new InvalidOperationException($"Smoke probe location contains an entry of the wrong kind: {path}");
            return true;
        }

        private void DeleteFile(string path)
        {
            if (!EntryExists(path, directory: false))
                return;
            var deleteFile = hooks?.DeleteFile;
            if (deleteFile == null)
                File.Delete(path);
            else
                deleteFile(path);
            if (EntryExists(path, directory: false))
                throw new IOException($"Smoke probe file remains after deletion: {path}");
        }

        internal sealed class TestHooks
        {
            internal Action? AfterMarker { get; set; }
            internal Func<GameObject, string, GameObject?>? SavePrefab { get; set; }
            internal Func<string, bool>? DeleteAsset { get; set; }
            internal Func<string, FileAttributes>? GetAttributes { get; set; }
            internal Action<string>? DeleteFile { get; set; }
            internal Action<string>? DeleteDirectory { get; set; }
        }
    }
}
