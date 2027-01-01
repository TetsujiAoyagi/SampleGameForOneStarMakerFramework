#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Editor.Build.Materialization
{
    // 1 回の materialize 呼び出しで確定した候補・タグ・要求・依存閉包と、到達規則に渡す graph をまとめる。
    public sealed class BuildMaterializationSnapshot
    {
        private const string SceneResourceMapProviderKey = "osm.scene-resource-map.representation.v1";

        private readonly ReadOnlyCollection<BuildContentCandidate> _candidates;
        private readonly ReadOnlyCollection<IBuildTagProvider> _providers;
        private readonly ReadOnlyCollection<BuildContentRequirement> _requirements;
        private readonly ReadOnlyCollection<BuildDependencySnapshot> _dependencies;
        private readonly ReadOnlyCollection<BuildGraphNode> _graph;
        private readonly ReadOnlyCollection<BuildMaterializationAbsence> _absences;

        internal BuildMaterializationSnapshot(IEnumerable<BuildContentCandidate> candidates,
            IReadOnlyDictionary<string, IReadOnlyList<BuildTag>> tags,
            IEnumerable<BuildContentRequirement> requirements, IEnumerable<BuildDependencySnapshot> dependencies)
            : this(candidates, tags, requirements, dependencies, Array.Empty<BuildGraphNode>())
        {
        }

        internal BuildMaterializationSnapshot(IEnumerable<BuildContentCandidate> candidates,
            IReadOnlyDictionary<string, IReadOnlyList<BuildTag>> tags,
            IEnumerable<BuildContentRequirement> requirements, IEnumerable<BuildDependencySnapshot> dependencies,
            IEnumerable<BuildGraphNode> graph)
            : this(candidates, tags, requirements, dependencies, graph, Array.Empty<BuildMaterializationAbsence>())
        {
        }

        // 欠けの記録を持つ snapshot（欠けを許す materialize と、それを引き継ぐ合成が使う）。
        internal BuildMaterializationSnapshot(IEnumerable<BuildContentCandidate> candidates,
            IReadOnlyDictionary<string, IReadOnlyList<BuildTag>> tags,
            IEnumerable<BuildContentRequirement> requirements, IEnumerable<BuildDependencySnapshot> dependencies,
            IEnumerable<BuildGraphNode> graph, IEnumerable<BuildMaterializationAbsence> absences)
            : this(candidates, tags, requirements, dependencies, graph, absences, SceneResourceMapProviderKey)
        {
        }

        // tag の出所を名指しする snapshot。SceneResourceMap から作っていない snapshot が、その名前を名乗らないようにする。
        internal BuildMaterializationSnapshot(IEnumerable<BuildContentCandidate> candidates,
            IReadOnlyDictionary<string, IReadOnlyList<BuildTag>> tags,
            IEnumerable<BuildContentRequirement> requirements, IEnumerable<BuildDependencySnapshot> dependencies,
            IEnumerable<BuildGraphNode> graph, IEnumerable<BuildMaterializationAbsence> absences, string tagProviderKey)
        {
            _absences = Array.AsReadOnly(absences.OrderBy(x => x.StableKey, StringComparer.Ordinal).ToArray());
            _candidates = Array.AsReadOnly(candidates.OrderBy(x => x.StableKey, StringComparer.Ordinal).ToArray());
            _providers = Array.AsReadOnly<IBuildTagProvider>(new IBuildTagProvider[] { new SnapshotTagProvider(tags, tagProviderKey) });
            _requirements = Array.AsReadOnly(requirements.OrderBy(x => x.LogicalKey, StringComparer.Ordinal)
                .ThenBy(x => x.Representation, StringComparer.Ordinal).ToArray());
            _dependencies = Array.AsReadOnly(dependencies.OrderBy(x => x.RootGuid, StringComparer.Ordinal).ToArray());
            _graph = Array.AsReadOnly(graph.OrderBy(x => x.Identity, StringComparer.Ordinal).ToArray());
        }

        public IReadOnlyList<BuildContentCandidate> Candidates => _candidates;
        public IReadOnlyList<IBuildTagProvider> TagProviders => _providers;
        public IReadOnlyList<BuildContentRequirement> Requirements => _requirements;
        public IReadOnlyList<BuildDependencySnapshot> Dependencies => _dependencies;

        // SceneResourceMap の親子・ロード種別・宣言済み表現・付随 asset を Selection の形に写した graph。
        // 到達規則（BuildPurposeResolver）の入力で、SceneResource 自体は Selection へ渡さない。
        public IReadOnlyList<BuildGraphNode> Graph => _graph;

        /// <summary>
        /// 手元で source が欠けて閉包を持たない候補の記録（stable key の ordinal 順）。<see cref="SceneResourceContentMaterializer.Materialize"/> の
        /// snapshot では常に空。欠けを許す materialize の snapshot では、閉包の無い候補ごとにちょうど 1 件ある。
        /// 合成で snapshot を作り直す呼び手は、この記録を引き継ぐ（落とすと、上書きの計画が閉包の無い selected の root で例外になる）。
        /// </summary>
        public IReadOnlyList<BuildMaterializationAbsence> Absences => _absences;

        public BuildDependencySnapshot? FindDependency(string physicalKey) =>
            _dependencies.FirstOrDefault(x => string.Equals(x.RootGuid, physicalKey, StringComparison.Ordinal));

        // provider の寿命を snapshot に閉じ、未知の候補にはタグを付けない。
        private sealed class SnapshotTagProvider : IBuildTagProvider
        {
            private readonly IReadOnlyDictionary<string, IReadOnlyList<BuildTag>> _tags;
            public SnapshotTagProvider(IReadOnlyDictionary<string, IReadOnlyList<BuildTag>> tags, string stableProviderKey)
            {
                StableProviderKey = stableProviderKey;
                _tags = new ReadOnlyDictionary<string, IReadOnlyList<BuildTag>>(tags.ToDictionary(x => x.Key,
                    x => (IReadOnlyList<BuildTag>)Array.AsReadOnly(x.Value.Select(t => new BuildTag(t.Dimension, t.Value)).ToArray()), StringComparer.Ordinal));
            }
            public string StableProviderKey { get; }
            public IReadOnlyList<BuildTag> GetTags(BuildContentCandidate candidate) =>
                _tags.TryGetValue(candidate.StableKey, out var value) ? value : Array.Empty<BuildTag>();
        }
    }

    // issue が 1 件でもあれば部分的な snapshot を公開しない。
    public sealed class BuildMaterializationResult
    {
        private readonly ReadOnlyCollection<BuildMaterializationIssue> _issues;
        internal BuildMaterializationResult(BuildMaterializationSnapshot? snapshot, IEnumerable<BuildMaterializationIssue> issues)
        {
            _issues = Array.AsReadOnly(issues.Distinct()
                .OrderBy(x => x.Code.ToString(), StringComparer.Ordinal)
                .ThenBy(x => x.Subject.ToString(), StringComparer.Ordinal)
                .ThenBy(x => x.SubjectKey, StringComparer.Ordinal).ThenBy(x => x.RootGuid, StringComparer.Ordinal)
                .ThenBy(x => x.Path, StringComparer.Ordinal).ThenBy(x => x.DetailKey, StringComparer.Ordinal).ToArray());
            Snapshot = _issues.Count == 0 ? snapshot : null;
        }
        public BuildMaterializationSnapshot? Snapshot { get; }
        public IReadOnlyList<BuildMaterializationIssue> Issues => _issues;
        public bool HasErrors => _issues.Count != 0;
    }
}
