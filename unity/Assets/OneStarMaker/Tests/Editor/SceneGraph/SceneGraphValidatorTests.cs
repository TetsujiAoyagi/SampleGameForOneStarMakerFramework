#nullable enable

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Editor.SceneGraph;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.SceneGraph
{
    /// <summary>
    /// SceneGraphValidator.ValidateAll の V-1（サイクル検出）を検証する。
    /// Generate は全グラフの Edge を 1 本の木として書くので、グラフ（ファイル）を跨ぐ閉路も Error になる。
    /// ScriptableObject.CreateInstance のみに依存し、AssetDatabase へは触れない。
    /// </summary>
    [TestFixture]
    public sealed class SceneGraphValidatorTests
    {
        private readonly List<Object> _created = new();

        private T CreateInstance<T>() where T : ScriptableObject
        {
            var obj = ScriptableObject.CreateInstance<T>();
            _created.Add(obj);
            return obj;
        }

        private SceneNodeData CreateNode(string identity)
        {
            var node = CreateInstance<SceneNodeData>();
            node.Identity = identity;
            node.name = identity;
            return node;
        }

        private SceneGraphEdges CreateGraph(string graphName, params (SceneNodeData Parent, SceneNodeData Child)[] edges)
        {
            var graph = CreateInstance<SceneGraphEdges>();
            graph.GraphName = graphName;
            foreach (var (parent, child) in edges)
            {
                graph.AddNode(parent);
                graph.AddNode(child);
                graph.AddEdge(parent, child);
            }
            return graph;
        }

        private static List<SceneGraphValidator.ValidationResult> Errors(
            IReadOnlyList<SceneNodeData> nodes,
            IReadOnlyList<SceneGraphEdges> graphs)
        {
            return SceneGraphValidator.ValidateAll(nodes, graphs)
                .Where(r => r.Severity == SceneGraphValidator.Severity.Error)
                .ToList();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _created.Clear();
        }

        [Test]
        public void ValidateAll_TwoNodeCycleSplitAcrossTwoGraphs_ReportsOneError()
        {
            var a = CreateNode("A");
            var b = CreateNode("B");
            var graph1 = CreateGraph("G1", (a, b));
            var graph2 = CreateGraph("G2", (b, a));

            var errors = Errors(new[] { a, b }, new[] { graph1, graph2 });

            Assert.AreEqual(1, errors.Count, string.Join("\n", errors));
            StringAssert.Contains("Cycle detected", errors[0].Message);
            StringAssert.Contains("G1", errors[0].Message);
            StringAssert.Contains("G2", errors[0].Message);
        }

        [Test]
        public void ValidateAll_ThreeNodeCycleAcrossGraphs_ReportsOneErrorNamingAllNodes()
        {
            var a = CreateNode("A");
            var b = CreateNode("B");
            var c = CreateNode("C");
            var graph1 = CreateGraph("G1", (a, b), (b, c));
            var graph2 = CreateGraph("G2", (c, a));

            var errors = Errors(new[] { a, b, c }, new[] { graph1, graph2 });

            Assert.AreEqual(1, errors.Count, string.Join("\n", errors));
            StringAssert.Contains("A -[G1]-> B", errors[0].Message);
            StringAssert.Contains("B -[G1]-> C", errors[0].Message);
            StringAssert.Contains("C -[G2]-> A", errors[0].Message);
        }

        [Test]
        public void ValidateAll_AcyclicTreeAcrossGraphs_HasNoErrors()
        {
            // Root → A, Root → B（G1）、A → A1、B → B1（G2）。同じ Edge が 2 つのグラフにあっても閉路ではない。
            var root = CreateNode("Root");
            var a = CreateNode("A");
            var b = CreateNode("B");
            var a1 = CreateNode("A1");
            var b1 = CreateNode("B1");
            var graph1 = CreateGraph("G1", (root, a), (root, b));
            var graph2 = CreateGraph("G2", (a, a1), (b, b1), (root, a));

            var errors = Errors(new[] { root, a, b, a1, b1 }, new[] { graph1, graph2 });

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void ValidateAll_SelfLoop_StillReportsSelfReferencingEdge()
        {
            var a = CreateNode("A");
            var graph = CreateGraph("G1", (a, a));

            var errors = Errors(new[] { a }, new[] { graph });

            Assert.AreEqual(1, errors.Count, string.Join("\n", errors));
            StringAssert.Contains("Self-referencing edge", errors[0].Message);
        }
    }
}
