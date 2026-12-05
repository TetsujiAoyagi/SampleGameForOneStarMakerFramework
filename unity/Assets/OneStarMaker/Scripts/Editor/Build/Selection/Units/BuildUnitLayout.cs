#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace OneStarMaker.Build.Selection
{
    /// <summary>単位の木の 1 つの単位（名前と親の単位の名前）。一番上の <see cref="BuildUnitLayout.CommonUnit"/> だけが親を持たない。</summary>
    public sealed class BuildUnitDeclaration
    {
        public BuildUnitDeclaration(string name, string? parent)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Parent = parent;
        }

        public string Name { get; }
        public string? Parent { get; }
    }

    /// <summary>root（logical key と表現）を置く単位。</summary>
    public sealed class BuildUnitRootAssignment
    {
        public BuildUnitRootAssignment(string logicalKey, string representation, string unit)
        {
            LogicalKey = logicalKey ?? throw new ArgumentNullException(nameof(logicalKey));
            Representation = representation ?? throw new ArgumentNullException(nameof(representation));
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
        }

        public string LogicalKey { get; }
        public string Representation { get; }
        public string Unit { get; }
    }

    /// <summary>
    /// 1 つの build の revision を配布の単位に分ける宣言。単位の木（一番上は <see cref="CommonUnit"/>）、bootstrap の単位、
    /// root → 単位、asset の GUID → 持ち主の単位（持ち主のある asset だけ）を不変の値で持つ。
    /// </summary>
    /// <remarks>
    /// folder も SceneGraph も知らない（host の folder の構成は core に入れない）。SceneResourceMap を使う host は
    /// Materialization の adapter から作り、BuildSystem を単独で使う利用者は自分で作る。持ち主の無い asset（framework・package の物）は
    /// どの単位にも写ってよい。形の検査（<see cref="Validate"/>）は値を作った後に行い、constructor は null だけを拒む:
    /// 宣言の誤りを例外でなく理由つきの issue として build の前に返すため。
    /// </remarks>
    public sealed class BuildUnitLayout
    {
        /// <summary>Common の単位の予約名。単位の木の一番上で、親を持たない唯一の単位。</summary>
        public const string CommonUnit = "common";

        /// <summary>単位の名前の最大の長さ。単位の identity（revision 52 字 + ".u." + 名前）を 103 字以内に収める。</summary>
        public const int MaxUnitNameLength = 48;

        private readonly ReadOnlyCollection<BuildUnitDeclaration> _units;
        private readonly ReadOnlyCollection<BuildUnitRootAssignment> _roots;
        private readonly ReadOnlyDictionary<string, string> _assetOwners;

        public BuildUnitLayout(IEnumerable<BuildUnitDeclaration> units, string bootstrapUnit,
            IEnumerable<BuildUnitRootAssignment> roots, IReadOnlyDictionary<string, string> assetOwners)
        {
            if (units == null) throw new ArgumentNullException(nameof(units));
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            if (assetOwners == null) throw new ArgumentNullException(nameof(assetOwners));
            BootstrapUnit = bootstrapUnit ?? throw new ArgumentNullException(nameof(bootstrapUnit));
            _units = Array.AsReadOnly(units.Select(x => x ?? throw new ArgumentException("Units cannot contain null.", nameof(units)))
                .Select(x => new BuildUnitDeclaration(x.Name, x.Parent))
                .OrderBy(x => x.Name, StringComparer.Ordinal).ToArray());
            // 値の同じ割り当て (logical key, 表現, 単位) は 1 つにまとめる。割り当ての key は (logical key, 表現) で root の kind を含まないので、
            // kind だけ違う同じ key の root（同じ logical key・表現の Scene と Object）は同じ単位への同じ宣言になる。adapter は選んだ候補ごとに
            // 1 行を出すので、そうした host では同じ行が 2 つ来る。違う単位への同じ (logical key, 表現) は Validate が DuplicateRootAssignment で拒む。
            _roots = Array.AsReadOnly(roots.Select(x => x ?? throw new ArgumentException("Roots cannot contain null.", nameof(roots)))
                .Select(x => new BuildUnitRootAssignment(x.LogicalKey, x.Representation, x.Unit))
                .GroupBy(x => (x.LogicalKey, x.Representation, x.Unit)).Select(x => x.First())
                .OrderBy(x => x.LogicalKey, StringComparer.Ordinal).ThenBy(x => x.Representation, StringComparer.Ordinal)
                .ThenBy(x => x.Unit, StringComparer.Ordinal).ToArray());
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in assetOwners)
                owners[pair.Key ?? throw new ArgumentException("Asset GUIDs cannot be null.", nameof(assetOwners))] =
                    pair.Value ?? throw new ArgumentException("Asset owners cannot be null.", nameof(assetOwners));
            _assetOwners = new ReadOnlyDictionary<string, string>(owners);
        }

        /// <summary>単位の宣言（名前の ordinal 順）。</summary>
        public IReadOnlyList<BuildUnitDeclaration> Units => _units;
        public string BootstrapUnit { get; }
        /// <summary>root の単位（logical key、表現、単位の ordinal 順。値の同じ割り当ては 1 つにまとめてある）。</summary>
        public IReadOnlyList<BuildUnitRootAssignment> Roots => _roots;
        /// <summary>asset の GUID → 持ち主の単位。ここに無い GUID は持ち主なし（どの単位に写ってもよい）。</summary>
        public IReadOnlyDictionary<string, string> AssetOwners => _assetOwners;

        /// <summary>
        /// 単位の名前の規則: 1〜<see cref="MaxUnitNameLength"/> 字の英数字・<c>-</c>・<c>_</c>（transport の path segment の文字から <c>.</c> を除いた物。
        /// <c>.</c> は単位の identity の区切り <c>.u.</c> に使う）。Windows の予約名（CON 等）は不可。
        /// </summary>
        public static bool IsValidUnitName(string? name)
        {
            if (string.IsNullOrEmpty(name) || name!.Length > MaxUnitNameLength) return false;
            if (!name.All(c => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_')) return false;
            return !ReservedDeviceNames.Contains(name, StringComparer.OrdinalIgnoreCase);
        }

        private static readonly string[] ReservedDeviceNames =
        {
            "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        /// <summary>
        /// 宣言の形を検査する。木の環・一番上が <see cref="CommonUnit"/> でない・親が宣言に無い・名前の規則の違反と、大文字小文字だけ違う名前
        /// （Windows の path で同じ folder になる）・bootstrap が木に無い・root や持ち主の単位が木に無い・同じ root の違う単位への割り当て。
        /// root と閉包を見る検査（兄弟の asset、表現の分割、空の単位）は <see cref="BuildUnitPlanner"/> が行う。
        /// </summary>
        public IReadOnlyList<BuildUnitIssue> Validate()
        {
            var issues = new List<BuildUnitIssue>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var unit in _units)
            {
                if (!IsValidUnitName(unit.Name))
                    issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.InvalidUnitName, unit.Name,
                        "The unit name must be 1-" + MaxUnitNameLength + " characters of letters, digits, '-' or '_' and not a device name."));
                if (!names.Add(unit.Name))
                    issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.DuplicateUnitName, unit.Name, "The unit is declared more than once."));
            }
            foreach (var group in _units.Select(x => x.Name).Distinct(StringComparer.Ordinal)
                         .GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(x => x.Count() > 1))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.DuplicateUnitName, group.OrderBy(x => x, StringComparer.Ordinal).First(),
                    "Unit names differ only in case: " + string.Join(", ", group.OrderBy(x => x, StringComparer.Ordinal)) + "."));
            var tops = _units.Where(x => x.Parent == null).Select(x => x.Name).ToArray();
            if (tops.Length != 1 || !string.Equals(tops[0], CommonUnit, StringComparison.Ordinal))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.InvalidTreeTop, CommonUnit,
                    "The unit tree must have exactly one top unit named '" + CommonUnit + "' (tops: " +
                    (tops.Length == 0 ? "none" : string.Join(", ", tops.OrderBy(x => x, StringComparer.Ordinal))) + ")."));
            foreach (var unit in _units.Where(x => x.Parent != null && !names.Contains(x.Parent)))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.UnknownParent, unit.Name, "The parent unit '" + unit.Parent + "' is not declared."));
            var parents = _units.GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First().Parent, StringComparer.Ordinal);
            foreach (var unit in _units.Select(x => x.Name).Distinct(StringComparer.Ordinal))
            {
                // 親を辿って自分に戻れば環。宣言に無い親で止まる道は UnknownParent が報告する。
                var seen = new HashSet<string>(StringComparer.Ordinal) { unit };
                var current = parents[unit];
                while (current != null && parents.TryGetValue(current, out var next))
                {
                    if (!seen.Add(current))
                    {
                        if (string.Equals(current, unit, StringComparison.Ordinal))
                            issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.TreeCycle, unit, "The unit is its own ancestor."));
                        break;
                    }
                    current = next;
                }
            }
            if (!names.Contains(BootstrapUnit))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.UnknownBootstrapUnit, BootstrapUnit, "The bootstrap unit is not declared."));
            foreach (var root in _roots.Where(x => !names.Contains(x.Unit)))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.UnknownRootUnit, root.Unit,
                    "The root " + root.LogicalKey + " (" + root.Representation + ") is assigned to an undeclared unit.", logicalKey: root.LogicalKey));
            foreach (var group in _roots.GroupBy(x => (x.LogicalKey, x.Representation)).Where(x => x.Count() > 1))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.DuplicateRootAssignment, group.First().Unit,
                    "The root " + group.Key.LogicalKey + " (" + group.Key.Representation + ") is assigned more than once: " +
                    string.Join(", ", group.Select(x => x.Unit)) + ".", logicalKey: group.Key.LogicalKey));
            foreach (var owner in _assetOwners.Where(x => !names.Contains(x.Value)).OrderBy(x => x.Key, StringComparer.Ordinal))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.UnknownOwnerUnit, owner.Value,
                    "The asset " + owner.Key + " is owned by an undeclared unit.", assetGuid: owner.Key));
            return BuildUnitIssue.Canonical(issues);
        }
    }
}
