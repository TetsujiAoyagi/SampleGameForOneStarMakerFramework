#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 供給の選び方の順（AC4）と、経路・設定で同名のままにする条件（AC7）。季節でない合成の graph（Area の North / South）を使い、
    /// 製品の宣言・map・pin の file は読まない。
    /// </summary>
    public sealed class SharedBuildChoiceTests
    {
        private const string World = "world";
        private const string WorldAgain = "world-again";
        private const string North = "north";
        private const string NorthBox = "north-box";
        private const string Broken = "broken";
        private string _root = "";
        private string _pin = "";
        private int _reads;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-sbc", Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_root);
            _pin = Path.Combine(_root, "pin.json");
            _reads = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private static readonly BuildTagSchema Schema = new(new[]
        {
            new KeyValuePair<string, IEnumerable<string>>("Area", new[] { "North", "South" }),
        });

        private sealed class AreaTags : IBuildNodeTagProvider
        {
            public string StableProviderKey => "test.area";
            public BuildTagSchema Schema => SharedBuildChoiceTests.Schema;
            public IReadOnlyList<BuildTag> GetTags(BuildGraphNode node, IReadOnlyDictionary<string, BuildGraphNode> graph) =>
                node.Identity == "NorthTown" ? new[] { new BuildTag("Area", "North") }
                : node.Identity == "SouthTown" ? new[] { new BuildTag("Area", "South") } : Array.Empty<BuildTag>();
        }

        private static BuildPurposeDeclaration Declare(string name, string[] areas, string root = "Hub", params string[] preference) =>
            new(name, new[] { root }, new BuildRequest(areas.Select(x => new BuildTag("Area", x))),
                new BuildRepresentationSelection(preference.Length == 0 ? new[] { "Full" } : preference, BuildRepresentationMode.First));

        private PlayEntryHost Host(params string[] sharedBuilds) => PlayHostFixture.Host(Definition(sharedBuilds));

        private PlayEntryHostDefinition Definition(params string[] sharedBuilds)
        {
            var definition = PlayHostFixture.Definition(_root, declarations: new[]
            {
                Declare(World, new[] { "North", "South" }), Declare(WorldAgain, new[] { "North", "South" }), Declare(North, new[] { "North" }),
                Declare(NorthBox, new[] { "North" }, preference: new[] { "Whitebox", "Full" }), Declare(Broken, new[] { "North" }, root: "Nowhere"),
            });
            definition.DefaultDeclaration = World;
            definition.FirstSceneOf = name => "First-" + name;
            definition.DeliveryContentSet = World;
            definition.Player = null;
            definition.NodeTags = new AreaTags();
            definition.Bootstrap = new BootstrapAssets("Assets/Alt/AltUi.unity", "AltUi", "Assets/Alt/AltMap.asset", "AltMap", "Full", "test");
            definition.SharedBuilds = sharedBuilds;
            return definition;
        }

        private BuildMaterializationResult Graph(PlayEntryHost host)
        {
            _reads++;
            var roots = new[] { ("Hub", "Full"), ("NorthTown", "Full"), ("NorthTown", "Whitebox"), ("SouthTown", "Full") };
            var candidates = roots.Select(x => new BuildContentCandidate(x.Item1 + "/" + x.Item2, x.Item1, x.Item1 + "-" + x.Item2, new BuildProvenance("test", x.Item1)));
            var tags = roots.ToDictionary(x => x.Item1 + "/" + x.Item2, x => (IReadOnlyList<BuildTag>)new[] { new BuildTag("Representation", x.Item2) });
            var graph = new[]
            {
                new BuildGraphNode("Hub", null, new[] { "NorthTown", "SouthTown" }, BuildGraphLoad.Always, new[] { "Full" }),
                new BuildGraphNode("NorthTown", "Hub", Array.Empty<string>(), BuildGraphLoad.OnDemand, new[] { "Full", "Whitebox" }),
                new BuildGraphNode("SouthTown", "Hub", Array.Empty<string>(), BuildGraphLoad.OnDemand, new[] { "Full" }),
            };
            return new BuildMaterializationResult(new BuildMaterializationSnapshot(candidates, tags, Array.Empty<BuildContentRequirement>(),
                Array.Empty<BuildDependencySnapshot>(), graph), Array.Empty<BuildMaterializationIssue>());
        }

        private SharedBuildChoice.Result Choose(PlayEntryHost host, string purpose, PlayEntryRoute route = PlayEntryRoute.BuiltWithLocalEdits) =>
            SharedBuildChoice.Choose(host, purpose, route, _pin, Graph);

        private void Pin(string contentSet) => File.WriteAllText(_pin, "{\"version\":1,\"pins\":[{\"contentSet\":\"" + contentSet + "\",\"target\":\""
            + VerifyPlayLauncher.Target + "\",\"revision\":\"rev-1\",\"manifestSha256\":\"" + new string('a', 64) + "\"}]}");

        // ═══ AC4: 決める順 ═══

        [Test]
        public void WiderSharedBuild_IsChosen_AndTheGraphIsReadOnce()
        {
            var choice = Choose(Host(World), North);
            Assert.That((choice.Supply, _reads), Is.EqualTo((World, 1)));
            Assert.That(choice.Notes, Is.Empty);
        }

        [Test]
        public void TwoSharedBuildsContainThePurpose_TheListOrderDecides()
        {
            Assert.That(Choose(Host(World, WorldAgain), North).Supply, Is.EqualTo(World));
            Assert.That(Choose(Host(WorldAgain, World), North).Supply, Is.EqualTo(WorldAgain));
        }

        [Test]
        public void NarrowerSharedBuildOrAnotherRepresentation_KeepsTheSameName()
        {
            Assert.That(Choose(Host(North), World).Supply, Is.EqualTo(World), "範囲の足りない共有ビルドを選ばない");
            Assert.That(Choose(Host(World), NorthBox).Supply, Is.EqualTo(NorthBox), "tag は含むが、Whitebox の候補を含まない");
        }

        [Test]
        public void SameNameInTheList_ComesBeforeAnEarlierWiderBuild_WithoutReadingTheGraph()
        {
            Assert.That(Choose(Host(World, North), North).Supply, Is.EqualTo(North));
            Assert.That(_reads, Is.Zero);
        }

        [Test]
        public void PinForThePurpose_KeepsTheSameName_AndAPinForTheSharedBuildDoesNot()
        {
            var host = Host(World);
            Pin(North);
            Assert.That((Choose(host, North).Supply, _reads), Is.EqualTo((North, 0)));
            Pin(World);
            Assert.That(Choose(host, North).Supply, Is.EqualTo(World), "共有ビルドの pin は、その共有ビルドの版を決めるだけ");
        }

        [Test]
        public void UnresolvableSharedBuild_IsSkippedWithTheReason()
        {
            var choice = Choose(Host(Broken, World), North);
            Assert.That(choice.Supply, Is.EqualTo(World));
            Assert.That(choice.Notes.Single(), Does.Contain(Broken).And.Contain("skipped"));
        }

        [Test]
        public void UnresolvablePurposeOrUnreadableGraph_KeepsTheSameName()
        {
            Assert.That(Choose(Host(World), Broken).Supply, Is.EqualTo(Broken));
            var unreadable = SharedBuildChoice.Choose(Host(World), North, PlayEntryRoute.BuiltWithLocalEdits, _pin,
                _ => new BuildMaterializationResult(null, Array.Empty<BuildMaterializationIssue>()));
            Assert.That(unreadable.Supply, Is.EqualTo(North));
            Assert.That(unreadable.Notes.Single(), Does.Contain("cannot be read"));
        }

        [Test]
        public void SharedBuilds_RejectUnregisteredAndRepeatedNames()
        {
            Assert.That(PlayHostFixture.Access(Definition("nowhere")).Read().IsReady, Is.False);
            Assert.That(PlayHostFixture.Access(Definition(World, World)).Read().IsReady, Is.False);
            Assert.That(PlayHostFixture.Access(Definition(World, WorldAgain)).Read().IsReady, Is.True);
        }

        // ═══ AC7: 同名のままにする条件 ═══

        [Test]
        public void BuiltRoute_KeepsRunPurposeSupply()
        {
            var host = Host(World);
            foreach (var route in new[] { PlayEntryRoute.Built, PlayEntryRoute.BuiltWithOpenScenes, PlayEntryRoute.Source })
                Assert.That(Choose(host, North, route).Supply, Is.EqualTo(North), route.ToString());
            Assert.That(_reads, Is.Zero);
            Assert.That(Choose(host, North).Supply, Is.EqualTo(World), "同じ登録でも Built + local edits は共有ビルドを使う");
        }

        [Test]
        public void HostWithoutSharedBuilds_OrWithoutThePlanningInputs_KeepsTheSameName()
        {
            Assert.That(Choose(Host(), North).Supply, Is.EqualTo(North));
            // 起動資源と tag の方針は、登録が両方そろうか両方無いかだけを受ける。
            var withoutInputs = Definition(World);
            withoutInputs.NodeTags = null;
            withoutInputs.Bootstrap = null;
            Assert.That(Choose(PlayHostFixture.Host(withoutInputs), North).Supply, Is.EqualTo(North));
            Assert.That(_reads, Is.Zero);
        }
    }
}
