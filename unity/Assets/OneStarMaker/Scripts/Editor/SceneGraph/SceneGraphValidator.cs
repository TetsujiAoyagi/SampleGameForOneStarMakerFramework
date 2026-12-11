#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace OneStarMaker.Editor.SceneGraph
{
    /// <summary>
    /// シーングラフのバリデーションを行う。
    /// 操作時（軽量チェック）と Generate 時（全網羅チェック）の両方で使用する。
    /// </summary>
    public static class SceneGraphValidator
    {
        public enum Severity
        {
            Info,
            Warning,
            Error,
        }

        public readonly struct ValidationResult
        {
            public Severity Severity { get; }
            public string Message { get; }
            public SceneNodeData? RelatedNode { get; }

            public ValidationResult(Severity severity, string message, SceneNodeData? relatedNode = null)
            {
                Severity = severity;
                Message = message;
                RelatedNode = relatedNode;
            }

            public override string ToString() => $"[{Severity}] {Message}";
        }

        // ─── 操作時の軽量チェック ───

        /// <summary>
        /// エッジ追加でサイクルが発生するかチェックする。
        /// </summary>
        public static bool WouldCreateCycle(
            SceneGraphEdges edges,
            SceneNodeData proposedParent,
            SceneNodeData proposedChild)
        {
            return edges.WouldCreateCycle(proposedParent, proposedChild);
        }

        /// <summary>
        /// Identity が有効かチェックする。
        /// </summary>
        public static bool IsValidIdentity(string identity, SceneNodeData? self, IEnumerable<SceneNodeData> allNodes)
        {
            if (string.IsNullOrWhiteSpace(identity))
                return false;

            foreach (var node in allNodes)
            {
                if (node != self && node.Identity == identity)
                    return false;
            }
            return true;
        }

        // ─── Generate 時の全網羅チェック ───

        /// <summary>
        /// Generate 前の全バリデーションを実行する。
        /// Error がひとつでもあれば Generate をブロックすべき。
        /// </summary>
        public static List<ValidationResult> ValidateAll(
            IReadOnlyList<SceneNodeData> allNodes,
            IReadOnlyList<SceneGraphEdges> allGraphEdges)
        {
            var results = new List<ValidationResult>();

            ValidateIdentities(allNodes, results);
            ValidateNullReferences(allNodes, allGraphEdges, results);
            ValidateCycles(allGraphEdges, results);
            ValidateSceneAssetDescriptions(allNodes, results);
            ValidateOrphanedNodes(allNodes, allGraphEdges, results);

            return results;
        }

        private static void ValidateIdentities(
            IReadOnlyList<SceneNodeData> allNodes,
            List<ValidationResult> results)
        {
            var identities = new Dictionary<string, SceneNodeData>();

            foreach (var node in allNodes)
            {
                if (node == null) continue;

                // V-3: 空文字チェック
                if (string.IsNullOrWhiteSpace(node.Identity))
                {
                    results.Add(new ValidationResult(
                        Severity.Error,
                        $"Node '{node.name}' has empty identity.",
                        node));
                    continue;
                }

                // V-2: 重複チェック
                if (identities.TryGetValue(node.Identity, out var existing))
                {
                    results.Add(new ValidationResult(
                        Severity.Error,
                        $"Duplicate identity '{node.Identity}' between '{node.name}' and '{existing.name}'.",
                        node));
                }
                else
                {
                    identities[node.Identity] = node;
                }
            }
        }

        private static void ValidateNullReferences(
            IReadOnlyList<SceneNodeData> allNodes,
            IReadOnlyList<SceneGraphEdges> allGraphEdges,
            List<ValidationResult> results)
        {
            // V-6: 壊れた SO 参照
            foreach (var graphEdges in allGraphEdges)
            {
                if (graphEdges == null) continue;

                for (int i = 0; i < graphEdges.Edges.Count; i++)
                {
                    var edge = graphEdges.Edges[i];
                    if (edge.Parent == null || edge.Child == null)
                    {
                        results.Add(new ValidationResult(
                            Severity.Error,
                            $"Graph '{graphEdges.GraphName}' edge [{i}] has null reference (Parent={edge.Parent}, Child={edge.Child})."));
                    }
                }
            }
        }

        private static void ValidateCycles(
            IReadOnlyList<SceneGraphEdges> allGraphEdges,
            List<ValidationResult> results)
        {
            // V-1: サイクル検出。Generate は全グラフの Edge を 1 本の木として SceneResource に書くので、
            // グラフ（ファイル）を跨いだ閉路も同じ閉路として扱う。全 Edge を親 → 子の隣接に結合して DFS する。
            var adjacency = new Dictionary<SceneNodeData, List<(SceneNodeData Child, string GraphName)>>();
            var order = new List<SceneNodeData>();

            foreach (var graphEdges in allGraphEdges)
            {
                if (graphEdges == null) continue;

                foreach (var edge in graphEdges.Edges)
                {
                    if (edge.Parent == null || edge.Child == null) continue;

                    if (edge.Parent == edge.Child)
                    {
                        results.Add(new ValidationResult(
                            Severity.Error,
                            $"Self-referencing edge in '{graphEdges.GraphName}': {edge.Parent.Identity}.",
                            edge.Parent));
                        continue;
                    }

                    if (!adjacency.TryGetValue(edge.Parent, out var children))
                    {
                        children = new List<(SceneNodeData, string)>();
                        adjacency.Add(edge.Parent, children);
                        order.Add(edge.Parent);
                    }
                    children.Add((edge.Child, graphEdges.GraphName));
                }
            }

            // 白（未訪問）/ 灰（DFS の経路上）/ 黒（完了）。灰への辺が閉路を閉じる。
            var onPath = new HashSet<SceneNodeData>();
            var done = new HashSet<SceneNodeData>();
            var path = new List<SceneNodeData>();
            var pathGraphs = new List<string>();
            var reported = new HashSet<string>();

            foreach (var root in order)
            {
                if (done.Contains(root)) continue;
                VisitForCycles(root, adjacency, onPath, done, path, pathGraphs, reported, results);
            }
        }

        private static void VisitForCycles(
            SceneNodeData node,
            Dictionary<SceneNodeData, List<(SceneNodeData Child, string GraphName)>> adjacency,
            HashSet<SceneNodeData> onPath,
            HashSet<SceneNodeData> done,
            List<SceneNodeData> path,
            List<string> pathGraphs,
            HashSet<string> reported,
            List<ValidationResult> results)
        {
            onPath.Add(node);
            path.Add(node);

            if (adjacency.TryGetValue(node, out var children))
            {
                foreach (var (child, graphName) in children)
                {
                    if (done.Contains(child)) continue;

                    if (onPath.Contains(child))
                    {
                        pathGraphs.Add(graphName);
                        ReportCycle(child, path, pathGraphs, reported, results);
                        pathGraphs.RemoveAt(pathGraphs.Count - 1);
                        continue;
                    }

                    pathGraphs.Add(graphName);
                    VisitForCycles(child, adjacency, onPath, done, path, pathGraphs, reported, results);
                    pathGraphs.RemoveAt(pathGraphs.Count - 1);
                }
            }

            path.RemoveAt(path.Count - 1);
            onPath.Remove(node);
            done.Add(node);
        }

        /// <summary>
        /// path の末尾から closingNode へ戻る辺で閉じた閉路を 1 件の Error にする。
        /// pathGraphs[i] は path[i] → path[i + 1] の辺（末尾は閉じる辺）のグラフ名。
        /// 同じ閉路（同じノード列の回転）は 1 回だけ報告する。
        /// </summary>
        private static void ReportCycle(
            SceneNodeData closingNode,
            List<SceneNodeData> path,
            List<string> pathGraphs,
            HashSet<string> reported,
            List<ValidationResult> results)
        {
            var startIndex = path.LastIndexOf(closingNode);
            var count = path.Count - startIndex;

            // 回転に依らない鍵: EntityId 列を最小値から始まるように回す。
            var ids = new ulong[count];
            var minOffset = 0;
            for (int i = 0; i < count; i++)
            {
                ids[i] = EntityId.ToULong(path[startIndex + i].GetEntityId());
                if (ids[i] < ids[minOffset]) minOffset = i;
            }
            var key = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++)
            {
                key.Append(ids[(minOffset + i) % count]).Append(',');
            }
            if (!reported.Add(key.ToString())) return;

            var message = new System.Text.StringBuilder("Cycle detected: ");
            for (int i = 0; i < count; i++)
            {
                message.Append(path[startIndex + i].Identity)
                    .Append(" -[").Append(pathGraphs[startIndex + i]).Append("]-> ");
            }
            message.Append(closingNode.Identity).Append('.');

            results.Add(new ValidationResult(Severity.Error, message.ToString(), closingNode));
        }

        private static void ValidateSceneAssetDescriptions(
            IReadOnlyList<SceneNodeData> allNodes,
            List<ValidationResult> results)
        {
            // V-4: Payloads が空（シーン参照がない） — R-8: Info に格下げ（空 Payload を許容）
            foreach (var node in allNodes)
            {
                if (node == null) continue;

                if (node.Payloads.Count == 0)
                {
                    results.Add(new ValidationResult(
                        Severity.Info,
                        $"Node '{node.Identity}' has no scene payloads.",
                        node));
                }
            }
        }

        private static void ValidateOrphanedNodes(
            IReadOnlyList<SceneNodeData> allNodes,
            IReadOnlyList<SceneGraphEdges> allGraphEdges,
            List<ValidationResult> results)
        {
            // V-5: 孤立ノード（どのグラフにもルートでもなく、エッジにも含まれない）
            var referenced = new HashSet<SceneNodeData>();

            foreach (var graphEdges in allGraphEdges)
            {
                if (graphEdges == null) continue;
                foreach (var edge in graphEdges.Edges)
                {
                    if (edge.Parent != null) referenced.Add(edge.Parent);
                    if (edge.Child != null) referenced.Add(edge.Child);
                }
            }

            foreach (var node in allNodes)
            {
                if (node == null) continue;
                if (!referenced.Contains(node))
                {
                    // ルートノード（エッジに登場しないが、他が子として参照していない）はOK
                    // 本当の孤立 = グラフのどのエッジにも登場しない
                    results.Add(new ValidationResult(
                        Severity.Warning,
                        $"Node '{node.Identity}' is not referenced by any edge.",
                        node));
                }
            }
        }
    }
}
