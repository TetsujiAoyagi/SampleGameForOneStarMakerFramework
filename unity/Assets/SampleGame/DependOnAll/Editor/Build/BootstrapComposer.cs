#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using UnityEditor;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>bootstrap を合成した plan と snapshot の対（同じ合成の結果を別々に持たない）。</summary>
    internal sealed class BootstrapComposition
    {
        internal BootstrapComposition(BuildPlan plan, BuildMaterializationSnapshot snapshot) { Plan = plan; Snapshot = snapshot; }
        internal BuildPlan Plan { get; }
        internal BuildMaterializationSnapshot Snapshot { get; }
    }

    /// <summary>合成する bootstrap の論理 key・表現・出所（ゲームが決め、起動の Runtime と同じ値を渡す）。</summary>
    internal sealed class BootstrapKeys
    {
        internal BootstrapKeys(string uiCommonLogicalKey, string sceneResourceMapLogicalKey, string representation, string provenanceSource)
        {
            UiCommonLogicalKey = uiCommonLogicalKey; SceneResourceMapLogicalKey = sceneResourceMapLogicalKey;
            Representation = representation; ProvenanceSource = provenanceSource;
        }
        internal string UiCommonLogicalKey { get; }
        internal string SceneResourceMapLogicalKey { get; }
        internal string Representation { get; }
        internal string ProvenanceSource { get; }
    }

    /// <summary>
    /// 宣言の選択の後に、content から起動する時（Editor の directory Play と遊べる Player）に読む UICommon の Scene と SceneResourceMap を
    /// 同じ plan/snapshot へ合成する。選択の policy は知らない。UI の path・論理 key・表現は引数で受け、GUID と閉包を照合して既存の候補との
    /// 衝突を拒否する。
    /// </summary>
    internal static class BootstrapComposer
    {
        /// <summary>asset の path から GUID と依存の閉包を読んで合成する（Unity の AssetDatabase を読む）。</summary>
        internal static BootstrapComposition ComposeFromAssets(BuildMaterializationSnapshot snapshot, BuildPlan plan,
            string uiCommonPath, string sceneResourceMapPath, BootstrapKeys keys)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            var uiGuid = RequireGuid(uiCommonPath);
            var mapGuid = RequireGuid(sceneResourceMapPath);
            var issues = new List<BuildMaterializationIssue>();
            var builder = new AssetDependencySnapshotBuilder(new UnityAssetDatabaseGateway());
            var uiClosure = builder.Build(uiGuid, keys.UiCommonLogicalKey, issues);
            var mapClosure = builder.Build(mapGuid, keys.SceneResourceMapLogicalKey, issues);
            if (issues.Count != 0 || uiClosure == null || mapClosure == null)
                throw new InvalidOperationException("Bootstrap materialization failed: " +
                    string.Join("; ", issues.Select(x => x.Code + ":" + x.SubjectKey)));
            return Compose(plan, snapshot, uiGuid, uiClosure, mapGuid, mapClosure, keys);
        }

        internal static BootstrapComposition Compose(BuildPlan plan, BuildMaterializationSnapshot snapshot, string uiGuid,
            BuildDependencySnapshot uiClosure, string mapGuid, BuildDependencySnapshot mapClosure, BootstrapKeys keys)
        {
            if (plan == null || snapshot == null)
                throw new ArgumentNullException(plan == null ? nameof(plan) : nameof(snapshot));
            if (uiClosure == null || mapClosure == null)
                throw new ArgumentNullException(uiClosure == null ? nameof(uiClosure) : nameof(mapClosure));
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            Require(uiGuid, nameof(uiGuid));
            Require(mapGuid, nameof(mapGuid));
            if (!string.Equals(uiClosure.RootGuid, uiGuid, StringComparison.Ordinal)
                || !string.Equals(mapClosure.RootGuid, mapGuid, StringComparison.Ordinal))
                throw new InvalidOperationException("Bootstrap closure root does not match the candidate physical key.");

            var ui = Candidate(keys.UiCommonLogicalKey, uiGuid, keys);
            var map = Candidate(keys.SceneResourceMapLogicalKey, mapGuid, keys);
            RejectCollision(snapshot, ui);
            RejectCollision(snapshot, map);

            var tags = new Dictionary<string, IReadOnlyList<BuildTag>>(StringComparer.Ordinal);
            foreach (var existing in snapshot.Candidates)
            {
                var values = snapshot.TagProviders.SelectMany(x => x.GetTags(existing)).ToArray();
                if (values.GroupBy(x => x.Dimension, StringComparer.Ordinal)
                    .Any(x => x.Select(y => y.Value).Distinct(StringComparer.Ordinal).Count() > 1))
                    throw new InvalidOperationException("Production snapshot contains conflicting tags.");
                tags.Add(existing.StableKey, values);
            }
            tags.Add(ui.StableKey, new[] { new BuildTag("Representation", keys.Representation) });
            tags.Add(map.StableKey, new[] { new BuildTag("Representation", keys.Representation) });

            var composedSnapshot = new BuildMaterializationSnapshot(
                snapshot.Candidates.Concat(new[] { ui, map }),
                tags,
                snapshot.Requirements.Concat(new[]
                {
                    new BuildContentRequirement(keys.UiCommonLogicalKey, BuildContentCardinality.ExactlyOne),
                    new BuildContentRequirement(keys.SceneResourceMapLogicalKey, BuildContentCardinality.ExactlyOne),
                }),
                snapshot.Dependencies.Concat(new[] { uiClosure, mapClosure }), snapshot.Graph,
                // 欠けを許す materialize の欠けの記録を引き継ぐ。落とすと上書きの計画は、閉包も欠けの記録も無い selected の root で
                // 止まる（18 章「呼び手の順と前提」）。欠けの無い snapshot では空なので、上書きでない build の結果は変わらない。
                snapshot.Absences);
            var composedPlan = new BuildPlan(
                plan.Request,
                plan.SelectedContent.Concat(new[] { ui, map }),
                plan.ExcludedContent);
            return new BootstrapComposition(composedPlan, composedSnapshot);
        }

        private static BuildContentCandidate Candidate(string logicalKey, string physicalKey, BootstrapKeys keys) =>
            new(logicalKey + "/" + keys.Representation, logicalKey, physicalKey, new BuildProvenance(keys.ProvenanceSource, logicalKey));

        private static void RejectCollision(BuildMaterializationSnapshot snapshot, BuildContentCandidate candidate)
        {
            if (snapshot.Candidates.Any(x => x.StableKey == candidate.StableKey
                || x.LogicalKey == candidate.LogicalKey
                || x.PhysicalKey == candidate.PhysicalKey))
                throw new InvalidOperationException("Bootstrap content collides with a production candidate.");
            if (snapshot.Requirements.Any(x => x.LogicalKey == candidate.LogicalKey)
                || snapshot.Dependencies.Any(x => x.RootGuid == candidate.PhysicalKey))
                throw new InvalidOperationException("Bootstrap content collides with production metadata.");
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value) || value != value.Trim())
                throw new ArgumentException("Value must be stable.", name);
        }

        private static string RequireGuid(string path)
        {
            var guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException("Bootstrap asset is missing: " + path);
            return guid.ToLowerInvariant();
        }
    }
}
