#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Editor.Build.Materialization
{
    internal sealed class BootstrapComposition
    {
        internal BootstrapComposition(BuildPlan plan, BuildMaterializationSnapshot snapshot)
        {
            Plan = plan;
            Snapshot = snapshot;
        }

        internal BuildPlan Plan { get; }
        internal BuildMaterializationSnapshot Snapshot { get; }
    }

    internal sealed class BootstrapRoot
    {
        internal BootstrapRoot(string logicalKey, string representation, string provenanceSource, string sourceId,
            BuildDependencySnapshot closure)
        {
            Candidate = new BuildContentCandidate(logicalKey + "/" + representation, logicalKey, closure.RootGuid,
                new BuildProvenance(provenanceSource, sourceId));
            Tag = new BuildTag(BuildRepresentationSelection.Dimension, representation);
            Closure = closure;
        }

        internal BuildContentCandidate Candidate { get; }
        internal BuildTag Tag { get; }
        internal BuildDependencySnapshot Closure { get; }
    }

    /// <summary>追加資源の全体を照合した後、同じ合成から plan と snapshot を作る。</summary>
    internal static class BootstrapComposer
    {
        internal static BootstrapComposition Compose(BuildPlan plan, BuildMaterializationSnapshot snapshot,
            IReadOnlyList<BootstrapRoot> bootstrap, BootstrapRoot? probe = null)
        {
            var additions = bootstrap.ToList();
            if (probe != null)
            {
                var closure = probe.Closure;
                if (closure.Entries.Count != 1 || closure.Entries[0].Guid != closure.RootGuid
                    || closure.Entries[0].Path != closure.RootPath)
                    throw new InvalidOperationException("Probe must depend only on itself: " + closure.RootPath);
                additions.Add(probe);
            }

            var existingCandidates = snapshot.Candidates.Concat(plan.SelectedContent)
                .Concat(plan.ExcludedContent.Select(x => x.Candidate));
            var stable = new HashSet<string>(existingCandidates.Select(x => x.StableKey)
                .Concat(snapshot.Absences.Select(x => x.StableKey)), StringComparer.Ordinal);
            var logical = new HashSet<string>(existingCandidates.Select(x => x.LogicalKey)
                .Concat(snapshot.Requirements.Select(x => x.LogicalKey))
                .Concat(snapshot.Absences.Select(x => x.LogicalKey)), StringComparer.Ordinal);
            var physical = new HashSet<string>(existingCandidates.Select(x => x.PhysicalKey)
                .Concat(snapshot.Dependencies.Select(x => x.RootGuid))
                .Concat(snapshot.Absences.Select(x => x.RootGuid)).Select(PhysicalKey), StringComparer.Ordinal);

            var tags = new Dictionary<string, IReadOnlyList<BuildTag>>(StringComparer.Ordinal);
            foreach (var existing in snapshot.Candidates)
            {
                var values = snapshot.TagProviders.SelectMany(x => x.GetTags(existing)).ToArray();
                if (values.GroupBy(x => x.Dimension, StringComparer.Ordinal)
                    .Any(x => x.Select(y => y.Value).Distinct(StringComparer.Ordinal).Count() > 1))
                    throw new InvalidOperationException("Conflicting tags for " + existing.LogicalKey);
                tags.Add(existing.StableKey, values);
            }
            foreach (var root in additions)
            {
                var candidate = root.Candidate;
                if (!stable.Add(candidate.StableKey) || !logical.Add(candidate.LogicalKey) || !physical.Add(PhysicalKey(candidate.PhysicalKey)))
                    throw new InvalidOperationException("Content key collision for " + candidate.LogicalKey + " at " + root.Closure.RootPath);
                tags.Add(candidate.StableKey, new[] { root.Tag });
            }

            var dependencies = snapshot.Dependencies.Concat(additions.Select(x => x.Closure)).ToArray();
            ValidateDependencies(dependencies);
            var candidates = additions.Select(x => x.Candidate).ToArray();
            // 合成で欠けの記録を落とすと、上書きの計画は閉包のない selected を未記録として拒む。
            var composedSnapshot = new BuildMaterializationSnapshot(snapshot.Candidates.Concat(candidates), tags,
                snapshot.Requirements.Concat(candidates.Select(x =>
                    new BuildContentRequirement(x.LogicalKey, BuildContentCardinality.ExactlyOne))),
                dependencies, snapshot.Graph, snapshot.Absences);
            var composedPlan = new BuildPlan(plan.Request, plan.SelectedContent.Concat(candidates), plan.ExcludedContent);
            return new BootstrapComposition(composedPlan, composedSnapshot);
        }

        private static void ValidateDependencies(IEnumerable<BuildDependencySnapshot> dependencies)
        {
            var pathsByGuid = new Dictionary<string, string>(StringComparer.Ordinal);
            var guidsByPath = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var closure in dependencies)
            {
                Check(closure.RootGuid, closure.RootPath);
                foreach (var entry in closure.Entries)
                    Check(entry.Guid, entry.Path);
            }

            void Check(string value, string rawPath)
            {
                var guid = PhysicalKey(value);
                var path = AssetDependencySnapshotBuilder.Normalize(rawPath);
                if (pathsByGuid.TryGetValue(guid, out var previousPath) && previousPath != path)
                    throw new InvalidOperationException($"Dependency GUID {guid} has conflicting paths {previousPath} and {path}.");
                if (guidsByPath.TryGetValue(path, out var previousGuid) && previousGuid != guid)
                    throw new InvalidOperationException($"Dependency path {path} has conflicting GUIDs {previousGuid} and {guid}.");
                pathsByGuid[guid] = path;
                guidsByPath[path] = guid;
            }
        }

        private static string PhysicalKey(string value) => AssetDependencySnapshotBuilder.NormalizeGuid(value) ?? value;
    }
}
