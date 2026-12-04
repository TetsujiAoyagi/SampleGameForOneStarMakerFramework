#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace OneStarMaker.Build.Selection
{
    /// <summary>root の閉包の 1 file（GUID と、診断に使う path）。</summary>
    public sealed class BuildUnitClosureEntry
    {
        public BuildUnitClosureEntry(string guid, string path)
        {
            Guid = guid ?? throw new ArgumentNullException(nameof(guid));
            Path = path ?? throw new ArgumentNullException(nameof(path));
        }

        public string Guid { get; }
        public string Path { get; }
    }

    /// <summary>planner の入力の root 1 つ（logical key、kind、表現、root の GUID、root の既知の閉包）。</summary>
    public sealed class BuildUnitRootInput
    {
        private readonly ReadOnlyCollection<BuildUnitClosureEntry> _closure;

        public BuildUnitRootInput(string logicalKey, string kind, string representation, string guid, IEnumerable<BuildUnitClosureEntry> closure)
        {
            LogicalKey = logicalKey ?? throw new ArgumentNullException(nameof(logicalKey));
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
            Representation = representation ?? throw new ArgumentNullException(nameof(representation));
            Guid = guid ?? throw new ArgumentNullException(nameof(guid));
            if (closure == null) throw new ArgumentNullException(nameof(closure));
            _closure = Array.AsReadOnly(closure.Select(x => x ?? throw new ArgumentException("Closure entries cannot be null.", nameof(closure)))
                .OrderBy(x => x.Path, StringComparer.Ordinal).ThenBy(x => x.Guid, StringComparer.Ordinal).ToArray());
        }

        public string LogicalKey { get; }
        public string Kind { get; }
        public string Representation { get; }
        public string Guid { get; }
        public IReadOnlyList<BuildUnitClosureEntry> Closure => _closure;
    }

    /// <summary>計画した単位 1 つ。<see cref="Ancestors"/> は一番上（common）から親までの列。</summary>
    public sealed class BuildPlannedUnit
    {
        internal BuildPlannedUnit(string name, string? parent, IReadOnlyList<string> ancestors, IReadOnlyList<BuildUnitRootInput> roots,
            IReadOnlyList<string> closureGuids)
        { Name = name; Parent = parent; Ancestors = ancestors; Roots = roots; ClosureGuids = closureGuids; }

        public string Name { get; }
        public string? Parent { get; }
        public IReadOnlyList<string> Ancestors { get; }
        /// <summary>単位の root（logical key、表現の ordinal 順）。</summary>
        public IReadOnlyList<BuildUnitRootInput> Roots { get; }
        /// <summary>単位の root の閉包の和（GUID の ordinal 順）。</summary>
        public IReadOnlyList<string> ClosureGuids { get; }
    }

    /// <summary>2 つ以上の単位の閉包に入る source の asset（その単位の directory に Unity が写す）。</summary>
    public sealed class BuildUnitDuplication
    {
        internal BuildUnitDuplication(string guid, string path, IReadOnlyList<string> units) { Guid = guid; Path = path; Units = units; }
        public string Guid { get; }
        public string Path { get; }
        /// <summary>閉包に入る単位（名前の ordinal 順）。</summary>
        public IReadOnlyList<string> Units { get; }
    }

    /// <summary>
    /// 単位の計画。issue が 1 件でもあれば <see cref="Units"/> と <see cref="Duplications"/> は空で、単位の build をしない。
    /// </summary>
    public sealed class BuildUnitPlan
    {
        internal BuildUnitPlan(BuildUnitLayout layout, IReadOnlyList<BuildPlannedUnit> units, IReadOnlyList<BuildUnitDuplication> duplications,
            IReadOnlyList<BuildUnitIssue> issues)
        {
            Layout = layout;
            Issues = issues;
            Units = issues.Count == 0 ? units : Array.Empty<BuildPlannedUnit>();
            Duplications = issues.Count == 0 ? duplications : Array.Empty<BuildUnitDuplication>();
        }

        public BuildUnitLayout Layout { get; }
        /// <summary>単位（単位の木の親 → 子、同じ深さは名前の ordinal 順。登録の順と同じ）。</summary>
        public IReadOnlyList<BuildPlannedUnit> Units { get; }
        /// <summary>複製の表（GUID の ordinal 順）。</summary>
        public IReadOnlyList<BuildUnitDuplication> Duplications { get; }
        public IReadOnlyList<BuildUnitIssue> Issues { get; }
        public bool IsValid => Issues.Count == 0;
    }

    /// <summary>
    /// root と閉包と単位の宣言から単位の計画を作り、配置を検査する純粋な関数（Unity を参照しない）。
    /// </summary>
    /// <remarks>
    /// 検査は 2 つ: (a) 単位 X の root の閉包に、持ち主が X でも X の祖先でもない単位の asset（兄弟・従兄弟・子孫の物）が入らない
    /// （入ると Unity がそれを X の directory に集め、同じ物が 2 つの単位に別の実体として入る。直し方は両方の最寄りの共通の祖先の
    /// 単位の folder へ移すこと）。(b) 1 つの (logical key, kind) の表現が 1 つの単位にある（表現の fallback を単位の中で閉じ、
    /// 登録した単位の集合で要求の答えが変わらないようにする）。祖先・Common の持ち主の asset と、持ち主の無い asset の直接の参照は許す
    /// （子の単位に写り、値は同じだが実体は別。同じ実体を要する物は祖先の単位から key で引く）。
    /// 検査は入力の並びに依らない。
    /// </remarks>
    public static class BuildUnitPlanner
    {
        public static BuildUnitPlan Plan(IEnumerable<BuildUnitRootInput> roots, BuildUnitLayout layout)
        {
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            var rootList = roots.Select(x => x ?? throw new ArgumentException("Roots cannot contain null.", nameof(roots)))
                .OrderBy(x => x.LogicalKey, StringComparer.Ordinal).ThenBy(x => x.Representation, StringComparer.Ordinal)
                .ThenBy(x => x.Kind, StringComparer.Ordinal).ThenBy(x => x.Guid, StringComparer.Ordinal).ToArray();
            var shape = layout.Validate();
            if (shape.Count != 0)
                return new BuildUnitPlan(layout, Array.Empty<BuildPlannedUnit>(), Array.Empty<BuildUnitDuplication>(), shape);

            var parents = layout.Units.ToDictionary(x => x.Name, x => x.Parent, StringComparer.Ordinal);
            var ancestors = parents.Keys.ToDictionary(x => x, x => AncestorsOf(x, parents), StringComparer.Ordinal);
            var assignments = layout.Roots.ToDictionary(x => (x.LogicalKey, x.Representation), x => x.Unit);
            var issues = new List<BuildUnitIssue>();
            var placed = new List<(BuildUnitRootInput Root, string Unit)>();
            foreach (var root in rootList)
            {
                if (assignments.TryGetValue((root.LogicalKey, root.Representation), out var unit)) placed.Add((root, unit));
                else issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.UnassignedRoot, BuildUnitLayout.CommonUnit,
                    "The root " + root.LogicalKey + " (" + root.Representation + ") has no unit.", logicalKey: root.LogicalKey, assetGuid: root.Guid));
            }

            // 同じ GUID の root を 2 つの単位に置くと、2 つの directory が同じ native の id の root を持つ（登録で拒まれる物を作らない）。
            foreach (var group in placed.GroupBy(x => x.Root.Guid, StringComparer.Ordinal))
            {
                var units = group.Select(x => x.Unit).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                if (units.Length > 1)
                    issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.DuplicateRootGuid, units[0],
                        "The same asset is a root of units " + string.Join(", ", units) + ".", assetGuid: group.Key));
            }
            foreach (var group in placed.GroupBy(x => (x.Root.LogicalKey, x.Root.Kind)))
            {
                var units = group.Select(x => x.Unit).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                if (units.Length > 1)
                    issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.RepresentationSplit, units[0],
                        "The representations of " + group.Key.LogicalKey + " (" + group.Key.Kind + ") are split across units " +
                        string.Join(", ", units) + "; put every representation of one key in one unit.", logicalKey: group.Key.LogicalKey));
            }
            foreach (var (root, unit) in placed)
                foreach (var entry in root.Closure)
                {
                    if (!layout.AssetOwners.TryGetValue(entry.Guid, out var owner)) continue;
                    if (string.Equals(owner, unit, StringComparison.Ordinal) || ancestors[unit].Contains(owner, StringComparer.Ordinal)) continue;
                    var fix = CommonAncestor(unit, owner, ancestors);
                    issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.SiblingAssetInClosure, unit,
                        "The root " + root.LogicalKey + " of unit " + unit + " depends on " + entry.Path + ", owned by unit " + owner +
                        ", which is not the unit or its ancestor. Move the asset to the folder of unit " + fix + ".",
                        logicalKey: root.LogicalKey, assetGuid: entry.Guid, assetPath: entry.Path, ownerUnit: owner, fixUnit: fix));
                }
            var byUnit = placed.GroupBy(x => x.Unit, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Select(y => y.Root).ToArray(), StringComparer.Ordinal);
            foreach (var unit in parents.Keys.Where(x => !byUnit.ContainsKey(x)))
                issues.Add(BuildUnitIssue.Create(BuildUnitIssueCode.EmptyUnit, unit,
                    "The unit has no root. Choose other boundary nodes, or give the unit content."));

            var canonical = BuildUnitIssue.Canonical(issues);
            if (canonical.Count != 0)
                return new BuildUnitPlan(layout, Array.Empty<BuildPlannedUnit>(), Array.Empty<BuildUnitDuplication>(), canonical);

            var planned = parents.Keys
                .OrderBy(x => ancestors[x].Count).ThenBy(x => x, StringComparer.Ordinal)
                .Select(x => new BuildPlannedUnit(x, parents[x], ancestors[x], Array.AsReadOnly(byUnit[x]),
                    Array.AsReadOnly(byUnit[x].SelectMany(r => r.Closure).Select(e => e.Guid).Distinct(StringComparer.Ordinal)
                        .OrderBy(g => g, StringComparer.Ordinal).ToArray())))
                .ToArray();
            var paths = rootList.SelectMany(x => x.Closure).GroupBy(x => x.Guid, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => x.Select(e => e.Path).OrderBy(p => p, StringComparer.Ordinal).First(), StringComparer.Ordinal);
            var duplications = planned.SelectMany(u => u.ClosureGuids.Select(g => (Guid: g, Unit: u.Name)))
                .GroupBy(x => x.Guid, StringComparer.Ordinal)
                .Where(x => x.Count() > 1)
                .OrderBy(x => x.Key, StringComparer.Ordinal)
                .Select(x => new BuildUnitDuplication(x.Key, paths[x.Key],
                    Array.AsReadOnly(x.Select(y => y.Unit).OrderBy(y => y, StringComparer.Ordinal).ToArray())))
                .ToArray();
            return new BuildUnitPlan(layout, Array.AsReadOnly(planned), Array.AsReadOnly(duplications), canonical);
        }

        // 一番上から親までの列。形の検査（環なし、親は宣言にある）を通った宣言だけに使う。
        private static IReadOnlyList<string> AncestorsOf(string unit, IReadOnlyDictionary<string, string?> parents)
        {
            var list = new List<string>();
            var current = parents[unit];
            while (current != null)
            {
                list.Add(current);
                current = parents[current];
            }
            list.Reverse();
            return Array.AsReadOnly(list.ToArray());
        }

        // 2 つの単位の最寄りの共通の祖先（自分自身を含む）。木の一番上は common なので必ずある。
        private static string CommonAncestor(string a, string b, IReadOnlyDictionary<string, IReadOnlyList<string>> ancestors)
        {
            var chainA = ancestors[a].Concat(new[] { a }).ToArray();
            var chainB = new HashSet<string>(ancestors[b].Concat(new[] { b }), StringComparer.Ordinal);
            return chainA.Last(chainB.Contains);
        }
    }
}
