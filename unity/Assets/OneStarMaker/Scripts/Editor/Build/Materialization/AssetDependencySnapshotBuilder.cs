#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OneStarMaker.Editor.Build.Materialization
{
    // root ごとに Unity アセットの依存閉包を確定し、候補選択へ渡す不変の入力を作る。
    internal sealed class AssetDependencySnapshotBuilder
    {
        private readonly IAssetDatabaseGateway _gateway;
        public AssetDependencySnapshotBuilder(IAssetDatabaseGateway gateway) => _gateway = gateway;

        public BuildDependencySnapshot? Build(string rootGuid, string subjectKey, ICollection<BuildMaterializationIssue> issues)
            => Build(rootGuid, subjectKey, issues, null);

        // 欠け（root の GUID が解決しない・root の file が無い・依存の file が無い）を issue にせず結果として分けて返す。
        // closure と absence のどちらか一方が値を持つか、構造の失敗（GUID と path の不一致、不正な path、依存の GUID が無い、衝突）で
        // issue が足されて両方 null になる。構造の失敗は欠けの記録に読み替えない。
        public BuildDependencySnapshot? BuildAllowingAbsence(string rootGuid, string subjectKey, ICollection<BuildMaterializationIssue> issues,
            out (BuildMaterializationAbsenceReason Reason, string? RootPath, IReadOnlyList<string> MissingPaths)? absence)
        {
            var sink = new List<(BuildMaterializationAbsenceReason Reason, string? RootPath, string? Path)>();
            var before = issues.Count;
            var closure = Build(rootGuid, subjectKey, issues, sink);
            absence = null;
            if (sink.Count == 0 || issues.Count != before) return issues.Count != before ? null : closure;
            absence = (sink[0].Reason, sink[0].RootPath, sink.Where(x => x.Path != null).Select(x => x.Path!).ToArray());
            return null;
        }

        private BuildDependencySnapshot? Build(string rootGuid, string subjectKey, ICollection<BuildMaterializationIssue> issues,
            List<(BuildMaterializationAbsenceReason Reason, string? RootPath, string? Path)>? absences)
        {
            var rootPath = Normalize(_gateway.GuidToPath(rootGuid));
            if (string.IsNullOrEmpty(rootPath))
            {
                if (absences != null) { absences.Add((BuildMaterializationAbsenceReason.RootUnresolved, null, null)); return null; }
                Add(issues, BuildMaterializationIssueCode.UnresolvedRootGuid, subjectKey, rootGuid);
                return null;
            }
            if (!string.Equals(NormalizeGuid(_gateway.PathToGuid(rootPath)), rootGuid, StringComparison.Ordinal))
            {
                Add(issues, BuildMaterializationIssueCode.RootGuidRoundTripMismatch, subjectKey, rootGuid, rootPath);
                return null;
            }
            if (!IsContent(rootPath) || _gateway.IsFolder(rootPath))
            {
                Add(issues, BuildMaterializationIssueCode.InvalidDependencyPath, subjectKey, rootGuid, rootPath);
                return null;
            }
            if (!_gateway.FileExists(rootPath))
            {
                if (absences != null) { absences.Add((BuildMaterializationAbsenceReason.RootFileMissing, rootPath, rootPath)); return null; }
                Add(issues, BuildMaterializationIssueCode.MissingRootAsset, subjectKey, rootGuid, rootPath);
                return null;
            }

            // AssetDatabase の列挙順や root 自身の列挙有無に依存しないよう、集合化してから整列する。
            var paths = new HashSet<string>(StringComparer.Ordinal) { rootPath };
            foreach (var raw in _gateway.GetDependencies(rootPath) ?? Array.Empty<string>())
            {
                var path = Normalize(raw);
                if (IsContent(path) && !_gateway.IsFolder(path)) paths.Add(path);
            }

            var entries = new List<BuildDependencyEntry>();
            var guidPaths = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in paths.OrderBy(x => x, StringComparer.Ordinal))
            {
                if (!_gateway.FileExists(path))
                {
                    if (absences != null) absences.Add((BuildMaterializationAbsenceReason.DependencyMissing, rootPath, path));
                    else Add(issues, BuildMaterializationIssueCode.MissingDependencyAsset, subjectKey, rootGuid, path);
                    continue;
                }
                var guid = NormalizeGuid(_gateway.PathToGuid(path));
                if (guid == null)
                {
                    Add(issues, BuildMaterializationIssueCode.UnresolvedDependencyGuid, subjectKey, rootGuid, path);
                    continue;
                }
                if (guidPaths.TryGetValue(guid, out var previous) && !string.Equals(previous, path, StringComparison.Ordinal))
                {
                    issues.Add(new BuildMaterializationIssue(BuildMaterializationIssueCode.DependencyIdentityCollision,
                        BuildMaterializationSubject.Dependency, subjectKey, rootGuid, path, previous));
                    continue;
                }
                guidPaths[guid] = path;
                entries.Add(new BuildDependencyEntry(guid, path));
            }
            if (absences != null && absences.Count != 0) return null;
            return new BuildDependencySnapshot(rootGuid, rootPath, entries);
        }

        // 別 root 間でも同一 GUID が異なるパスを指す場合は、成功 snapshot にしない。1 root の閉包の中の衝突は Build が見る。
        internal static void AddCrossRootCollisions(IEnumerable<BuildDependencySnapshot> dependencies, ICollection<BuildMaterializationIssue> issues)
        {
            foreach (var group in dependencies.SelectMany(x => x.Entries)
                .GroupBy(x => x.Guid, StringComparer.Ordinal))
            {
                var paths = group.Select(x => x.Path).Distinct(StringComparer.Ordinal)
                    .OrderBy(x => x, StringComparer.Ordinal).ToArray();
                for (var i = 1; i < paths.Length; i++)
                    issues.Add(new BuildMaterializationIssue(
                        BuildMaterializationIssueCode.DependencyIdentityCollision,
                        BuildMaterializationSubject.Dependency, group.Key,
                        path: paths[0], detailKey: paths[i]));
            }
        }

        // GUID とパスの表記を固定し、同じアセットの照合結果が実行環境で揺れないようにする。
        internal static string Normalize(string? path) => (path ?? string.Empty).Replace('\\', '/');
        internal static string? NormalizeGuid(string? guid)
        {
            if (guid == null || guid.Length != 32 || guid.Any(c => !Uri.IsHexDigit(c))) return null;
            return guid.ToLowerInvariant();
        }
        internal static bool IsContent(string path)
        {
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) return false;
            var extension = Path.GetExtension(path);
            return !extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".dll", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".asmdef", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".asmref", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(path, "Resources/unity_builtin_extra", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(path, "Library/unity default resources", StringComparison.OrdinalIgnoreCase);
        }
        private static void Add(ICollection<BuildMaterializationIssue> issues, BuildMaterializationIssueCode code,
            string subjectKey, string? guid = null, string? path = null) => issues.Add(new BuildMaterializationIssue(
                code, BuildMaterializationSubject.Dependency, subjectKey, guid, path));
    }
}
