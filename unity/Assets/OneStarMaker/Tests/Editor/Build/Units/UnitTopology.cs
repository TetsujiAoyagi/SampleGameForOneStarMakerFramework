#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.AssetDescriptions;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 合成の SceneResourceMap の写し（plan と snapshot）。graph は Boot → {Group → U1, U2}、Group は Scene を持たず GroupData を付随 asset に持つ。
    /// folder は 27 章の軸 B の形（`Assets/Fx/` が host の root、`Assets/Fx/Common` が Common の folder）。TexCommon は U1 と U2 の Scene が
    /// 直接参照するので LCA の Boot の folder にあり（Boot の Scene 自身は参照しない）、Lit は host の root の外（持ち主なし）。
    /// </summary>
    internal sealed class UnitTopology
    {
        internal const string HostRoot = "Assets/Fx";
        internal const string CommonFolder = "Assets/Fx/Common";
        internal const string GroupFolder = "Assets/Fx/Boot/Group";

        internal static readonly IReadOnlyDictionary<string, string> Paths = new Dictionary<string, string>
        {
            { "g01", "Assets/Fx/Common/ProbeState.asset" }, { "g02", "Assets/Fx/Boot/Boot.unity" }, { "g03", "Assets/Fx/Boot/TexCommon.png" },
            { "g04", "Assets/Fx/Boot/Group/GroupData.asset" }, { "g05", "Assets/Fx/Boot/Group/U1/SceneU1.unity" },
            { "g06", "Assets/Fx/Boot/Group/U1/TexU1.png" }, { "g07", "Assets/Fx/Boot/U2/SceneU2.unity" }, { "g08", "Assets/Fx/Boot/U2/TexU2.png" },
            { "g09", "Assets/OneStarMaker/Shared/Lit.shader" }
        };

        private UnitTopology(BuildPlan plan, BuildMaterializationSnapshot snapshot) { Plan = plan; Snapshot = snapshot; }

        internal BuildPlan Plan { get; }
        internal BuildMaterializationSnapshot Snapshot { get; }

        /// <param name="u1Closure">SceneU1 の閉包に足す GUID と path（兄弟の asset の参照などを作る）。</param>
        /// <param name="paths">path の差し替え（GUID → path）。</param>
        /// <param name="extraRoots">plan と snapshot に足す root（合成の root など。logical key、GUID、path）。</param>
        internal static UnitTopology Create(IEnumerable<(string Guid, string Path)>? u1Closure = null, IReadOnlyDictionary<string, string>? paths = null,
            IEnumerable<(string Key, string Guid, string Path)>? extraRoots = null, IEnumerable<BuildGraphNode>? extraNodes = null)
        {
            var path = Paths.ToDictionary(x => x.Key, x => x.Value);
            foreach (var pair in paths ?? new Dictionary<string, string>()) path[pair.Key] = pair.Value;
            var extraU1 = (u1Closure ?? Array.Empty<(string, string)>()).ToArray();
            foreach (var (guid, p) in extraU1) path[guid] = p;
            var candidates = new List<BuildContentCandidate>();
            var dependencies = new List<BuildDependencySnapshot>();
            var tags = new Dictionary<string, IReadOnlyList<BuildTag>>();
            void Add(BuildContentCandidate candidate, params string[] closure)
            {
                candidates.Add(candidate);
                tags[candidate.StableKey] = new[] { ScenePayloadMappingPolicy.Tag("Full") };
                dependencies.Add(new BuildDependencySnapshot(candidate.PhysicalKey, path[candidate.PhysicalKey],
                    new[] { candidate.PhysicalKey }.Concat(closure).Distinct().Select(g => new BuildDependencyEntry(g, path[g]))));
            }
            Add(ScenePayloadMappingPolicy.Candidate("Boot", "Full", "g02", path["g02"]));
            Add(ScenePayloadMappingPolicy.AttachedCandidate("Boot", "ProbeState", "Full", "g01", path["g01"]));
            Add(ScenePayloadMappingPolicy.AttachedCandidate("Group", "GroupData", "Full", "g04", path["g04"]));
            Add(ScenePayloadMappingPolicy.Candidate("U1", "Full", "g05", path["g05"]), new[] { "g03", "g09" }.Concat(extraU1.Select(x => x.Guid)).ToArray());
            Add(ScenePayloadMappingPolicy.AttachedCandidate("U1", "TexU1", "Full", "g06", path["g06"]));
            Add(ScenePayloadMappingPolicy.Candidate("U2", "Full", "g07", path["g07"]), "g03", "g09");
            Add(ScenePayloadMappingPolicy.AttachedCandidate("U2", "TexU2", "Full", "g08", path["g08"]));
            foreach (var (key, guid, p) in extraRoots ?? Array.Empty<(string, string, string)>())
            {
                path[guid] = p;
                Add(new BuildContentCandidate("extra|" + key, key, guid, new BuildProvenance("fixture", key)));
            }
            var nodes = new List<BuildGraphNode>
            {
                new("Boot", null, new[] { "Group", "U2" }, BuildGraphLoad.Always, new[] { "Full" }, new[] { Attached("ProbeState") }),
                new("Group", "Boot", new[] { "U1" }, BuildGraphLoad.OnDemand, Array.Empty<string>(), new[] { Attached("GroupData") }),
                new("U1", "Group", Array.Empty<string>(), BuildGraphLoad.OnDemand, new[] { "Full" }, new[] { Attached("TexU1") }),
                new("U2", "Boot", Array.Empty<string>(), BuildGraphLoad.OnDemand, new[] { "Full" }, new[] { Attached("TexU2") }),
            };
            nodes.AddRange(extraNodes ?? Array.Empty<BuildGraphNode>());
            var snapshot = new BuildMaterializationSnapshot(candidates, tags, Array.Empty<BuildContentRequirement>(), dependencies, nodes);
            var plan = new BuildPlan(new BuildRequest(Array.Empty<BuildTag>()), candidates, Array.Empty<BuildContentExclusion>());
            return new UnitTopology(plan, snapshot);
        }

        private static BuildGraphAttachedAsset Attached(string name) => new(name, new[] { "Full" });

        internal static SceneResourceUnitLayoutInput Input(IReadOnlyDictionary<string, string>? unitFolders = null,
            IEnumerable<string>? boundary = null, string commonFolder = CommonFolder)
            => new(boundary ?? new[] { "Boot", "Group", "U1", "U2" }, "Boot", new[] { HostRoot }, commonFolder,
                unitFolders ?? new Dictionary<string, string> { { "Group", GroupFolder } });

        internal BuildUnitLayout Layout(SceneResourceUnitLayoutInput? input = null)
        {
            var result = SceneResourceUnitLayout.Create(Plan, Snapshot, input ?? Input());
            if (result.Layout == null) throw new InvalidOperationException(string.Join("\n", result.Issues));
            return result.Layout;
        }

        internal static string AttachedKey(string node, string name) => AttachedAssetDescription.LogicalKey(node, name);

        internal static BuildContentRequest Request(UnitTopology topology, string root, string contentSet, BuildUnitLayout layout,
            BuildContentMode mode = BuildContentMode.Full, BuildPurposeDeclaration? declaration = null)
            => new(topology.Plan, topology.Snapshot, contentSet, root, declaration, null, mode, layout);

        // coordinator が許すテスト専用 root の下の、テストごとの root。
        internal static string NewArtifactsRoot(ICollection<string> cleanup)
        {
            var root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "TestResults", "bs3-fixture",
                "s44b1-" + Guid.NewGuid().ToString("N").Substring(0, 8)));
            cleanup.Add(root);
            return root;
        }
    }
}
