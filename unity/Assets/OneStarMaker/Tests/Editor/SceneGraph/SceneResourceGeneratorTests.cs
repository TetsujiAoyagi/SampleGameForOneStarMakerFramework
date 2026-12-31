#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Editor.SceneGraph;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace OneStarMaker.Tests.Editor.SceneGraph
{
    /// <summary>
    /// Generate が、内容の変わった asset の file だけを書き換える事を確かめる。
    /// 見るのは dirty の印ではなく disk の bytes。利用者が困るのは git の差分だからである。
    /// 既存の Assets/SceneGraphData/ と SceneMap には書き込まない。専用の一時フォルダを使う。
    /// </summary>
    [TestFixture]
    public sealed class SceneResourceGeneratorTests
    {
        private const string RootFolder = "Assets/__SceneResourceGeneratorTests__";
        private const string NodesFolder = RootFolder + "/Nodes";
        private const string OutputFolder = RootFolder + "/Output";
        private const string MapPath = OutputFolder + "/Map.asset";

        // Generate は既存の SceneResource を project 全体から identity で探すので、本物と重ならない名前にする。
        private const string Root = "GeneratorTest_Root";
        private const string A = "GeneratorTest_A";
        private const string B = "GeneratorTest_B";
        private const string C = "GeneratorTest_C";
        private const string Added = "GeneratorTest_Added";
        private const string AddedChild = "GeneratorTest_AddedChild";

        private const string EmptyAttachedAssetsLine = "  _attachedAssets: []\n";

        private readonly List<SceneNodeData> _nodes = new();
        private SceneGraphEdges _graph = null!;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(RootFolder);
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(RootFolder));
            AssetDatabase.CreateFolder(RootFolder, "Nodes");
            AssetDatabase.CreateFolder(RootFolder, "Output");

            _nodes.Clear();
            _graph = ScriptableObject.CreateInstance<SceneGraphEdges>();
            _graph.GraphName = "GeneratorTest";
            AssetDatabase.CreateAsset(_graph, RootFolder + "/Graph.asset");

            // Root ─┬─ A ── C
            //       └─ B
            var root = AddNode(Root);
            var a = AddNode(A);
            var b = AddNode(B);
            var c = AddNode(C);
            a.Payloads.Add(new AssetPayload("Low", new AssetReference("00000000000000000000000000000001")));
            _graph.AddEdge(root, a);
            _graph.AddEdge(root, b);
            _graph.AddEdge(a, c);

            Generate();
            RevertFilesToFormBeforeAFieldWasAdded();
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(RootFolder);
        }

        [Test]
        public void Generate_UnchangedGraph_WritesNothing()
        {
            var before = ReadOutput();
            Generate();

            Assert.That(ChangedSince(before), Is.Empty);
        }

        [Test]
        public void Generate_FirstRun_WritesEveryNewAsset()
        {
            // SetUp の Generate が、4 件と Map を全部新しく作っている。
            AssertHierarchy(Root, null, A, B);
            AssertHierarchy(A, Root, C);
            AssertHierarchy(B, Root);
            AssertHierarchy(C, A);
            Assert.That(Resource(A).SceneAssetDescription!.Payloads.Single().Variant, Is.EqualTo("Low"));
        }

        [Test]
        public void Generate_AddedTwoScenes_WritesBoth()
        {
            _graph.AddEdge(Node(B), AddNode(Added));
            _graph.AddEdge(Node(Added), AddNode(AddedChild));
            Generate();

            AssertHierarchy(Added, B, AddedChild);
            AssertHierarchy(AddedChild, Added);
        }

        [Test]
        public void Generate_AddedScene_WritesOnlyTheSceneItsParentAndTheMap()
        {
            var before = ReadOutput();

            _graph.AddEdge(Node(B), AddNode(Added));
            Generate();

            Assert.That(ChangedSince(before), Is.EquivalentTo(new[] { PathOf(Added), PathOf(B), MapPath }));
            AssertHierarchy(Added, B);
            AssertHierarchy(B, Root, Added);
        }

        [Test]
        public void Generate_MovedScene_WritesTheSceneAndBothParents()
        {
            var before = ReadOutput();

            _graph.RemoveEdgeByChild(Node(C));
            _graph.AddEdge(Node(B), Node(C));
            Generate();

            Assert.That(ChangedSince(before), Is.EquivalentTo(new[] { PathOf(A), PathOf(B), PathOf(C), MapPath }));
            Assert.That(Resource(C).Parent, Is.EqualTo(Resource(B)));
            Assert.That(Resource(A).Children, Is.Empty);
            Assert.That(Resource(B).Children, Is.EqualTo(new[] { Resource(C) }));
        }

        [Test]
        public void Generate_ReorderedChildren_WritesTheParent()
        {
            var before = ReadOutput();

            _graph.RemoveEdgeByChild(Node(A));
            _graph.AddEdge(Node(Root), Node(A));
            Generate();

            // 辺の順は hash に入らないので、Map は変わらない。
            Assert.That(ChangedSince(before), Is.EquivalentTo(new[] { PathOf(Root) }));
            Assert.That(Resource(Root).Children, Is.EqualTo(new[] { Resource(B), Resource(A) }));
        }

        [Test]
        public void Generate_RemovedPayload_WritesOnlyTheSceneAndTheMap()
        {
            var before = ReadOutput();

            Node(A).Payloads.Clear();
            Generate();

            Assert.That(ChangedSince(before), Is.EquivalentTo(new[] { PathOf(A), MapPath }));
            Assert.That(Resource(A).SceneAssetDescription!.Payloads, Is.Empty);
        }

        [TestCase("Low", "00000000000000000000000000000002", LoadType.OnDemand)]
        [TestCase("High", "00000000000000000000000000000001", LoadType.OnDemand)]
        [TestCase("Low", "00000000000000000000000000000001", LoadType.NecessaryAlways)]
        public void Generate_ChangedNode_WritesOnlyTheSceneAndTheMap(string variant, string guid, LoadType loadType)
        {
            var before = ReadOutput();

            var node = Node(A);
            node.NodeLoadType = loadType;
            node.Payloads[0] = new AssetPayload(variant, new AssetReference(guid));
            Generate();

            Assert.That(ChangedSince(before), Is.EquivalentTo(new[] { PathOf(A), MapPath }));
            var description = Resource(A).SceneAssetDescription!;
            Assert.That(description.LoadType, Is.EqualTo(loadType));
            Assert.That(description.Payloads.Single().Variant, Is.EqualTo(variant));
            Assert.That(description.Payloads.Single().Reference!.AssetGUID, Is.EqualTo(guid));
        }

        [Test]
        public void Generate_ParentAssetWasDeleted_ClearsTheDanglingReference()
        {
            // 消えた asset への参照は null に見えるが、file には guid が残っている。
            _graph.RemoveEdgeByChild(Node(A));
            _graph.RemoveEdgeByChild(Node(C));
            _graph.RemoveNode(Node(A));
            _nodes.Remove(Node(A));
            AssetDatabase.DeleteAsset(PathOf(A));
            Assert.That(File.ReadAllText(PathOf(C)), Does.Not.Contain("_parent: {fileID: 0}"), "参照が file に残っている前提");

            Generate();

            Assert.That(File.ReadAllText(PathOf(C)), Does.Contain("_parent: {fileID: 0}"));
        }

        /// <summary>
        /// SceneResource に field を足した後、保存し直していない file と同じ形にする。
        /// 今の形の file だけだと、無駄に保存しても同じ bytes になり、書き換えを見つけられない。
        /// </summary>
        private static void RevertFilesToFormBeforeAFieldWasAdded()
        {
            foreach (var identity in new[] { Root, A, B, C })
            {
                var path = PathOf(identity);
                var text = File.ReadAllText(path);
                Assert.That(text, Does.Contain(EmptyAttachedAssetsLine), "古い形の file を作る前提");
                File.WriteAllText(path, text.Replace(EmptyAttachedAssetsLine, string.Empty));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        private SceneNodeData AddNode(string identity)
        {
            var node = ScriptableObject.CreateInstance<SceneNodeData>();
            node.Identity = identity;
            AssetDatabase.CreateAsset(node, $"{NodesFolder}/{identity}.asset");
            _nodes.Add(node);
            _graph.AddNode(node);
            return node;
        }

        private void Generate()
        {
            Assert.That(SceneResourceGenerator.Generate(_nodes, new[] { _graph }, OutputFolder, MapPath), Is.True);
        }

        private SceneNodeData Node(string identity) => _nodes.Single(node => node.Identity == identity);

        private static string PathOf(string identity) => $"{OutputFolder}/{identity}.asset";

        private static SceneResource Resource(string identity)
            => AssetDatabase.LoadAssetAtPath<SceneResource>(PathOf(identity));

        private static void AssertHierarchy(string identity, string? parent, params string[] children)
        {
            var resource = Resource(identity);
            Assert.That(resource.Identity, Is.EqualTo(identity));
            // Is.EqualTo(null) は Unity の偽 null を null と見ないので、親が無い時は == で見る。
            if (parent == null) Assert.That(resource.Parent == null, Is.True, identity);
            else Assert.That(resource.Parent, Is.EqualTo(Resource(parent)));
            Assert.That(resource.Children, Is.EqualTo(children.Select(Resource)));
        }

        private static Dictionary<string, string> ReadOutput()
            => Directory.GetFiles(OutputFolder, "*.asset")
                .ToDictionary(path => path.Replace('\\', '/'), File.ReadAllText);

        private static List<string> ChangedSince(IReadOnlyDictionary<string, string> before)
            => ReadOutput()
                .Where(file => !before.TryGetValue(file.Key, out var text) || text != file.Value)
                .Select(file => file.Key)
                .ToList();
    }
}
