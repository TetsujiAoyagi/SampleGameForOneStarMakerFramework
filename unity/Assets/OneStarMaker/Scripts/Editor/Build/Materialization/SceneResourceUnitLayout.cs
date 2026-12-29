#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Editor.Build.Materialization
{
    public enum SceneResourceUnitLayoutIssueCode
    {
        UnknownBoundaryNode,
        UnknownBootstrapNode,
        InvalidFolder,
        UnitFolderMissing,
        UnitFolderOverlap,
        UnitFolderOutsideParent,
        CommonFolderOverlap,
        UnownedHostAsset,
        EmptyUnit
    }

    /// <summary>置き場の読みの issue 1 件。<see cref="Subject"/> は node の identity か単位の名前、<see cref="Path"/> は関係する folder か asset。</summary>
    public sealed class SceneResourceUnitLayoutIssue
    {
        public SceneResourceUnitLayoutIssue(SceneResourceUnitLayoutIssueCode code, string subject, string? path, string? logicalKey, string message)
        {
            Code = code;
            Subject = subject ?? throw new ArgumentNullException(nameof(subject));
            Path = path;
            LogicalKey = logicalKey;
            Message = message ?? string.Empty;
        }

        public SceneResourceUnitLayoutIssueCode Code { get; }
        public string Subject { get; }
        public string? Path { get; }
        public string? LogicalKey { get; }
        public string Message { get; }
        public override string ToString() => Code + "|" + Subject + "|" + (Path ?? "") + "|" + (LogicalKey ?? "") + ": " + Message;
    }

    /// <summary>SceneResourceMap の host が単位の分け方として選ぶ物。</summary>
    public sealed class SceneResourceUnitLayoutInput
    {
        /// <param name="boundaryNodes">単位の境界にする node の identity。node の identity が単位の名前になる。</param>
        /// <param name="bootstrapNode">bootstrap の node（境界の node の 1 つ）。</param>
        /// <param name="hostRoots">host の asset の root の folder（1 つ以上）。この下の asset はどれかの単位の folder か Common の folder に入る。</param>
        /// <param name="commonFolder">Common の folder。この下の asset の持ち主は <see cref="BuildUnitLayout.CommonUnit"/>。</param>
        /// <param name="unitFolders">境界の node ごとの単位の folder（任意）。省いた node は Full の Scene の payload の folder を使う。</param>
        public SceneResourceUnitLayoutInput(IEnumerable<string> boundaryNodes, string bootstrapNode, IEnumerable<string> hostRoots,
            string commonFolder, IReadOnlyDictionary<string, string>? unitFolders = null)
        {
            BoundaryNodes = Array.AsReadOnly((boundaryNodes ?? throw new ArgumentNullException(nameof(boundaryNodes)))
                .Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray());
            BootstrapNode = bootstrapNode ?? throw new ArgumentNullException(nameof(bootstrapNode));
            HostRoots = Array.AsReadOnly((hostRoots ?? throw new ArgumentNullException(nameof(hostRoots))).ToArray());
            // 空の列を受けると、どの asset も host の root の外（持ち主なし）と読まれ、持ち主の無い host の asset の検査が働かない。
            if (HostRoots.Count == 0)
                throw new ArgumentException("At least one host asset root folder is required; without it no host asset is checked for an owner.",
                    nameof(hostRoots));
            CommonFolder = commonFolder ?? throw new ArgumentNullException(nameof(commonFolder));
            UnitFolders = new ReadOnlyDictionary<string, string>((unitFolders ?? new Dictionary<string, string>())
                .ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal));
        }

        public IReadOnlyList<string> BoundaryNodes { get; }
        public string BootstrapNode { get; }
        public IReadOnlyList<string> HostRoots { get; }
        public string CommonFolder { get; }
        public IReadOnlyDictionary<string, string> UnitFolders { get; }
    }

    /// <summary>issue が 1 件でもあれば <see cref="Layout"/> は null。</summary>
    public sealed class SceneResourceUnitLayoutResult
    {
        internal SceneResourceUnitLayoutResult(BuildUnitLayout? layout, IEnumerable<SceneResourceUnitLayoutIssue> issues)
        {
            Issues = Array.AsReadOnly(issues
                .OrderBy(x => x.Code).ThenBy(x => x.Subject, StringComparer.Ordinal).ThenBy(x => x.Path ?? "", StringComparer.Ordinal)
                .ThenBy(x => x.LogicalKey ?? "", StringComparer.Ordinal).ToArray());
            Layout = Issues.Count == 0 ? layout : null;
        }

        public BuildUnitLayout? Layout { get; }
        public IReadOnlyList<SceneResourceUnitLayoutIssue> Issues { get; }
        public bool HasErrors => Issues.Count != 0;
    }

    /// <summary>
    /// 27 章の軸 B（Scene 固有の asset はその Scene の folder、複数の子が使う物は最寄りの共通の親の folder、全体の物は Common の folder）を、
    /// 単位の宣言 <see cref="BuildUnitLayout"/> へ読む adapter。folder を読むのはここだけで、core の planner は単位の木と持ち主の値だけを受ける。
    /// </summary>
    /// <remarks>
    /// 規則: (i) 単位の木は SceneGraph の木。境界でない node は最寄りの境界の祖先の単位に入り、境界の祖先が無ければ common。
    /// (ii) 単位の folder は明示の folder、無ければ Full の Scene の payload の folder。folder は '/' の segment の列として比べる
    /// （"Boot" と "Boot2" を入れ子と読まない）。2 つの単位の folder は、外側の単位が内側の単位の祖先の時だけ入れ子でよく、
    /// 親が common でない単位の folder は親の単位の folder の下にある（SceneGraph と folder の親子を揃える）。Common の folder は
    /// 論理の一番上で host の物理の親ではないので、単位の folder と重ならないことだけを求める。
    /// (iii) asset の持ち主は path を含む最も深い単位の folder の単位、Common の folder の下なら common。host の root の外は持ち主なし。
    /// host の root の下で持ち主の無い asset が選んだ root の閉包にあれば issue（置き場の規約の違反を素通りさせない）。
    /// (iv) root の単位は root の asset の持ち主。持ち主が無ければ宣言した node の単位、node も無い合成の root は common。
    /// (v) root の無い単位は issue。graph の探索と閉包の取り直しはせず、snapshot の graph と閉包の path だけを読む。
    /// (vi) node の定義の asset（<c>BuildGraphNode.DefinitionAssetGuid</c>）の持ち主は、(iii) の folder の持ち主がその node の単位（(i)）と
    /// 同じ時だけ common に変える。定義の asset は scene graph の索引（SceneResourceMap）の中身で、索引は起動の時に直接読まれるので、
    /// 配布では全ての単位の祖先である common に置く。folder の持ち主が node の単位と違う（軸 B の誤り）・持ち主が無い・GUID が null の
    /// 定義は (iii) のまま（planner の兄弟の検査と持ち主の無い host の asset の検査が今どおり拒む）。root の単位（(iv)）は (vi) の前の
    /// 持ち主で決め、(vi) は root の単位を変えない。GUID は materializer が実物の asset から求めた値だけが入る前提で信じる
    /// （folder の照合はしない。欄は internal で、host は入れられない）。
    /// </remarks>
    public static class SceneResourceUnitLayout
    {
        /// <summary>scene graph の定義アセットのうち、単位の割当で common が所有するアセットの数。</summary>
        public static int CountCommonDefinitionAssets(BuildMaterializationSnapshot snapshot, BuildUnitLayout layout)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            return snapshot.Graph.Select(x => x.DefinitionAssetGuid).OfType<string>().Distinct(StringComparer.Ordinal)
                .Count(x => layout.AssetOwners.TryGetValue(x, out var owner) && owner == BuildUnitLayout.CommonUnit);
        }

        public static SceneResourceUnitLayoutResult Create(BuildPlan plan, BuildMaterializationSnapshot snapshot, SceneResourceUnitLayoutInput input)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (input == null) throw new ArgumentNullException(nameof(input));
            var issues = new List<SceneResourceUnitLayoutIssue>();
            var nodes = snapshot.Graph.GroupBy(x => x.Identity, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
            var boundary = new HashSet<string>(StringComparer.Ordinal);
            foreach (var node in input.BoundaryNodes)
            {
                if (nodes.ContainsKey(node)) boundary.Add(node);
                else issues.Add(Issue(SceneResourceUnitLayoutIssueCode.UnknownBoundaryNode, node, null, null, "The boundary node is not in the scene graph."));
            }
            if (!boundary.Contains(input.BootstrapNode))
                issues.Add(Issue(SceneResourceUnitLayoutIssueCode.UnknownBootstrapNode, input.BootstrapNode, null, null, "The bootstrap node is not a boundary node."));

            var hostRoots = new List<string[]>();
            foreach (var root in input.HostRoots)
                if (Folder(root, "host root", issues) is { } segments) hostRoots.Add(segments);
            var common = Folder(input.CommonFolder, BuildUnitLayout.CommonUnit, issues);

            // (i) 単位の木。
            string UnitOfNode(string? node)
            {
                while (node != null && nodes.TryGetValue(node, out var current))
                {
                    if (boundary.Contains(node)) return node;
                    node = current.Parent;
                }
                return BuildUnitLayout.CommonUnit;
            }
            var unitParents = boundary.ToDictionary(x => x, x => UnitOfNode(nodes[x].Parent), StringComparer.Ordinal);

            // (ii) 単位の folder。
            var folders = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (var unit in boundary.OrderBy(x => x, StringComparer.Ordinal))
            {
                if (input.UnitFolders.TryGetValue(unit, out var explicitFolder))
                {
                    if (Folder(explicitFolder, unit, issues) is { } segments) folders[unit] = segments;
                    continue;
                }
                var payload = snapshot.Candidates.Where(x => x.Owner == null && string.Equals(x.LogicalKey, unit, StringComparison.Ordinal)
                        && Representation(snapshot, x) == "Full")
                    .Select(x => snapshot.FindDependency(x.PhysicalKey)?.RootPath).FirstOrDefault(x => x != null);
                if (payload == null)
                    issues.Add(Issue(SceneResourceUnitLayoutIssueCode.UnitFolderMissing, unit, null, null,
                        "The boundary node has no Full scene payload; give the unit folder explicitly."));
                else folders[unit] = Segments(payload).Take(Segments(payload).Length - 1).ToArray();
            }
            bool IsAncestorUnit(string ancestor, string unit)
            {
                var current = unitParents.TryGetValue(unit, out var p) ? p : null;
                while (current != null && current != BuildUnitLayout.CommonUnit)
                {
                    if (current == ancestor) return true;
                    current = unitParents.TryGetValue(current, out var next) ? next : null;
                }
                return false;
            }
            var ordered = folders.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray();
            for (var i = 0; i < ordered.Length; i++)
                for (var j = i + 1; j < ordered.Length; j++)
                {
                    var (a, fa) = (ordered[i].Key, ordered[i].Value);
                    var (b, fb) = (ordered[j].Key, ordered[j].Value);
                    var overlap = Same(fa, fb) ? "the same folder"
                        : Contains(fa, fb) && !IsAncestorUnit(a, b) ? "nested, but " + a + " is not an ancestor of " + b
                        : Contains(fb, fa) && !IsAncestorUnit(b, a) ? "nested, but " + b + " is not an ancestor of " + a
                        : null;
                    if (overlap != null)
                        issues.Add(Issue(SceneResourceUnitLayoutIssueCode.UnitFolderOverlap, a, Join(fa), null,
                            "The folders of units " + a + " and " + b + " (" + Join(fb) + ") overlap: " + overlap + "."));
                }
            foreach (var pair in ordered)
            {
                var parent = unitParents[pair.Key];
                if (parent != BuildUnitLayout.CommonUnit && folders.TryGetValue(parent, out var parentFolder) && !Contains(parentFolder, pair.Value))
                    issues.Add(Issue(SceneResourceUnitLayoutIssueCode.UnitFolderOutsideParent, pair.Key, Join(pair.Value), null,
                        "The unit folder is not under the folder of its parent unit " + parent + " (" + Join(parentFolder) + ")."));
                if (common != null && (Same(common, pair.Value) || Contains(common, pair.Value) || Contains(pair.Value, common)))
                    issues.Add(Issue(SceneResourceUnitLayoutIssueCode.CommonFolderOverlap, pair.Key, Join(pair.Value), null,
                        "The unit folder overlaps the Common folder " + Join(common) + "."));
            }

            // (iii) asset の持ち主。
            string? OwnerOf(string path)
            {
                var segments = Segments(path);
                string? best = null;
                var depth = -1;
                foreach (var pair in folders)
                    if (Contains(pair.Value, segments) && pair.Value.Length > depth) { best = pair.Key; depth = pair.Value.Length; }
                if (best != null) return best;
                return common != null && Contains(common, segments) ? BuildUnitLayout.CommonUnit : null;
            }
            bool InHost(string path) => hostRoots.Any(x => Contains(x, Segments(path)));
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in snapshot.Dependencies.SelectMany(x => x.Entries))
                if (OwnerOf(entry.Path) is { } owner) owners[entry.Guid] = owner;

            // (vi) 定義の asset の配布の持ち主。(iii) の表（owners）は (iv) の root の単位と持ち主の無い asset の検査に使うので変えず、
            // layout へ渡す表だけを写して上書きする。
            var distributionOwners = new Dictionary<string, string>(owners, StringComparer.Ordinal);
            foreach (var node in nodes.Values)
                if (node.DefinitionAssetGuid is { } definition && owners.TryGetValue(definition, out var folderOwner)
                    && string.Equals(folderOwner, UnitOfNode(node.Identity), StringComparison.Ordinal))
                    distributionOwners[definition] = BuildUnitLayout.CommonUnit;

            // (iv) root の単位と、(iii) の選んだ root の閉包の検査。
            var assignments = new List<BuildUnitRootAssignment>();
            foreach (var candidate in plan.SelectedContent)
            {
                var closure = snapshot.FindDependency(candidate.PhysicalKey);
                if (closure == null) continue; // 閉包の無い root は build の前の照合（projection）が止める。
                foreach (var entry in closure.Entries.Where(x => !owners.ContainsKey(x.Guid) && InHost(x.Path)))
                    issues.Add(Issue(SceneResourceUnitLayoutIssueCode.UnownedHostAsset, candidate.LogicalKey, entry.Path, candidate.LogicalKey,
                        "The asset is under the host root but in no unit folder and not in the Common folder; move it to the folder of the unit that uses it."));
                var unit = owners.TryGetValue(candidate.PhysicalKey, out var rootOwner) ? rootOwner : UnitOfNode(candidate.Owner ?? candidate.LogicalKey);
                assignments.Add(new BuildUnitRootAssignment(candidate.LogicalKey, Representation(snapshot, candidate), unit));
            }
            var units = new[] { BuildUnitLayout.CommonUnit }.Concat(boundary).ToArray();
            foreach (var unit in units.Where(x => !assignments.Any(a => a.Unit == x)).OrderBy(x => x, StringComparer.Ordinal))
                issues.Add(Issue(SceneResourceUnitLayoutIssueCode.EmptyUnit, unit, null, null, "No selected root belongs to the unit."));

            var layout = new BuildUnitLayout(
                new[] { new BuildUnitDeclaration(BuildUnitLayout.CommonUnit, null) }
                    .Concat(boundary.Select(x => new BuildUnitDeclaration(x, unitParents[x]))),
                input.BootstrapNode, assignments, distributionOwners);
            return new SceneResourceUnitLayoutResult(layout, issues);
        }

        private static string Representation(BuildMaterializationSnapshot snapshot, BuildContentCandidate candidate)
            => snapshot.TagProviders.SelectMany(x => x.GetTags(candidate))
                .Where(x => x.Dimension == BuildRepresentationSelection.Dimension).Select(x => x.Value).FirstOrDefault() ?? "";

        private static string[]? Folder(string? value, string subject, ICollection<SceneResourceUnitLayoutIssue> issues)
        {
            var segments = value == null ? Array.Empty<string>() : Segments(value);
            if (segments.Length < 2 || !string.Equals(segments[0], "Assets", StringComparison.Ordinal) || segments.Any(x => x.Length == 0 || x == "." || x == ".."))
            {
                issues.Add(Issue(SceneResourceUnitLayoutIssueCode.InvalidFolder, subject, value, null, "The folder must be a path under Assets/ separated by '/'."));
                return null;
            }
            return segments;
        }

        private static string[] Segments(string path) => path.TrimEnd('/').Split('/');
        private static string Join(string[] segments) => string.Join("/", segments);
        // Windows の path と同じく大文字小文字を区別しない。
        private static bool Same(string[] a, string[] b) => a.Length == b.Length && Contains(a, b);
        // folder が path（folder か file）を含むか。同じ列も含むとする。segment の単位で比べる。
        private static bool Contains(string[] folder, string[] path)
            => path.Length >= folder.Length && !folder.Where((x, i) => !string.Equals(x, path[i], StringComparison.OrdinalIgnoreCase)).Any();

        private static SceneResourceUnitLayoutIssue Issue(SceneResourceUnitLayoutIssueCode code, string subject, string? path, string? key, string message)
            => new SceneResourceUnitLayoutIssue(code, subject, path, key, message);
    }
}
