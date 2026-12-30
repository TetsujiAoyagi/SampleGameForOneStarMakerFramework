#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 単位の revision を出す batch の core: 宣言の解決、単位の分け方、request の組み立て、取得元の root の解決、終了コード、結果 file。
    /// 差し替えるのは準備（AssetDatabase）と release（Unity の build）の 2 つの段だけ。checkout の UserSettings と artifacts に触れない。
    /// </summary>
    public sealed class SampleGameUnitReleaseBatchTests
    {
        private const string Revision = "20261207T000000000Z-0123456789abcdef0123456789abcdef";
        private const string IndexSha = "abababababababababababababababababababababababababababababababab";
        private string _root = "";
        private string _settingsPath = "";
        private string _artifactsRoot = "";
        private string _resultDirectory = "";
        private string _origin = "";

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-s44b5-batch-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            _settingsPath = Path.Combine(_root, "UserSettings", "OSMContentOrigin.json");
            _artifactsRoot = Path.Combine(_root, "artifacts", "bs2b");
            _resultDirectory = Path.Combine(_artifactsRoot, "batch");
            // 既定（<artifacts root>/transport）と違う取得元の root を設定 file に書く。
            _origin = Path.GetFullPath(Path.Combine(_root, "custom-origin"));
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath, JsonUtility.ToJson(new ContentOriginSettings.Settings { originRoot = _origin }));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private static IEnumerable<TestCaseData> ReleaseStates()
        {
            yield return new TestCaseData(ContentUnitReleaseState.Released, false, SampleGameContentBatch.ExitSuccess).SetName("{m}(Released)");
            yield return new TestCaseData(ContentUnitReleaseState.Rejected, false, SampleGameContentBatch.ExitInvalidArguments).SetName("{m}(Rejected)");
            yield return new TestCaseData(ContentUnitReleaseState.BuildFailed, false, SampleGameContentBatch.ExitBuildFailed).SetName("{m}(BuildFailed)");
            yield return new TestCaseData(ContentUnitReleaseState.PublishFailed, false, SampleGameContentBatch.ExitPublishFailed).SetName("{m}(PublishFailed)");
            yield return new TestCaseData(ContentUnitReleaseState.HeadFailed, false, SampleGameContentBatch.ExitOriginHeadFailed).SetName("{m}(HeadFailed)");
            yield return new TestCaseData(ContentUnitReleaseState.Released, true, SampleGameContentBatch.ExitUnexpected).SetName("{m}(Throws)");
        }

        [TestCaseSource(nameof(ReleaseStates))]
        public void ExitCode_FollowsTheReleaseState(ContentUnitReleaseState state, bool throws, int expected)
        {
            var fake = new FakeStages(state, throws);
            var outcome = Run(fake, "-osmPurpose", "spring-full");

            Assert.That(outcome.ExitCode, Is.EqualTo(expected));
            Assert.That(fake.ReleaseCalls, Is.EqualTo(1));
            var file = ReadResult();
            Assert.That(file.exitCode, Is.EqualTo(expected));
            Assert.That(file.state, Is.EqualTo(throws ? "" : state.ToString()));
        }

        [Test]
        public void LayoutIssue_ExitsThreeWithoutRelease()
        {
            // InGameScene の単位に root が無い graph（root の無い単位は layout の issue）。
            var fake = new FakeStages(ContentUnitReleaseState.Released, false, withInGameRoot: false);
            var outcome = Run(fake, "-osmPurpose", "spring-full");

            Assert.That(outcome.ExitCode, Is.EqualTo(SampleGameContentBatch.ExitSelectionFailed));
            Assert.That(fake.ReleaseCalls, Is.Zero, "layout の issue があれば release を呼ばない");
            var file = ReadResult();
            Assert.That(file.layoutIssues, Has.Some.Contains("EmptyUnit|InGameScene"));
        }

        private static IEnumerable<TestCaseData> InvalidArgumentCases()
        {
            yield return new TestCaseData((object)new string[0]).SetName("{m}(Missing)");
            yield return new TestCaseData((object)new[] { "-osmPurpose" }).SetName("{m}(NoValue)");
            yield return new TestCaseData((object)new[] { "-osmPurpose", "-logFile", "x" }).SetName("{m}(ValueIsOption)");
            yield return new TestCaseData((object)new[] { "-osmPurpose", "no-such-purpose" }).SetName("{m}(Unknown)");
        }

        [TestCaseSource(nameof(InvalidArgumentCases))]
        public void MissingOrUnknownPurpose_ExitsTwo(string[] args)
        {
            var fake = new FakeStages(ContentUnitReleaseState.Released, false);
            var outcome = Run(fake, args);

            Assert.That(outcome.ExitCode, Is.EqualTo(SampleGameContentBatch.ExitInvalidArguments));
            Assert.That(fake.PrepareCalls, Is.Zero);
            Assert.That(fake.ReleaseCalls, Is.Zero);
        }

        [Test]
        public void Released_PassesAUnitRequestAndWritesTheUnitResultFile()
        {
            // 版 1 の結果 file を同じ directory に置き、触れられないことを確かめる。
            Directory.CreateDirectory(_resultDirectory);
            var versionOne = Path.Combine(_resultDirectory, SampleGameContentBatch.ResultFileName);
            File.WriteAllText(versionOne, "{\"exitCode\":0,\"identity\":\"previous\"}");
            var before = File.ReadAllBytes(versionOne);
            var writtenBefore = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(versionOne, writtenBefore);

            var fake = new FakeStages(ContentUnitReleaseState.Released, false);
            var outcome = Run(fake, "-osmPurpose", "spring-full");

            Assert.That(outcome.ExitCode, Is.EqualTo(SampleGameContentBatch.ExitSuccess), outcome.Reason);
            var request = fake.Request!;
            Assert.That(request.Units, Is.Not.Null, "単位に分けた request");
            Assert.That(request.Units!.BootstrapUnit, Is.EqualTo("OutGameScene"));
            Assert.That(request.Units.Units.Select(x => x.Name), Is.EquivalentTo(new[] { "common", "OutGameScene", "InGameScene", "Season_Spring" }));
            Assert.That(request.Mode, Is.EqualTo(BuildContentMode.Full));
            Assert.That(request.ContentSet, Is.EqualTo("spring-full"));
            Assert.That(request.ArtifactsRoot, Is.EqualTo(_artifactsRoot));
            Assert.That(request.Plan, Is.SameAs(fake.Plan), "準備の段の plan をそのまま渡す");
            Assert.That(fake.OriginRoot, Is.EqualTo(_origin), "取得元の root は設定 file の originRoot");
            Assert.That(fake.OriginRoot, Is.Not.EqualTo(Path.GetFullPath(Path.Combine(_artifactsRoot, "transport"))));

            var file = ReadResult();
            Assert.That(file.state, Is.EqualTo("Released"));
            Assert.That(file.declaration, Is.EqualTo("spring-full"));
            Assert.That(file.revision, Is.EqualTo(Revision));
            Assert.That(file.indexSha256, Is.EqualTo(IndexSha));
            Assert.That(file.headPath, Is.EqualTo(Path.Combine(_origin, "head.json")));
            Assert.That(file.originRoot, Is.EqualTo(_origin));
            Assert.That(file.units.Select(x => x.name + "=" + x.identity), Does.Contain("Season_Spring=" + Revision + ".u.Season_Spring"));
            Assert.That(file.unitOwners.Select(x => x.unit), Does.Contain("Season_Spring"));
            Assert.That(file.commonDefinitionAssets, Is.EqualTo(1));
            Assert.That(file.layoutIssues, Is.Empty);

            Assert.That(File.ReadAllBytes(versionOne), Is.EqualTo(before), "版 1 の結果 file の bytes は変わらない");
            Assert.That(File.GetLastWriteTimeUtc(versionOne), Is.EqualTo(writtenBefore), "版 1 の結果 file は書かれていない");
        }

        private SampleGameUnitReleaseBatch.Outcome Run(FakeStages fake, params string[] args)
            => SampleGameUnitReleaseBatch.Run(args, fake.Create(), _settingsPath, _artifactsRoot, _resultDirectory);

        private SampleGameUnitReleaseBatch.ResultFile ReadResult()
        {
            var path = Path.Combine(_resultDirectory, SampleGameUnitReleaseBatch.ResultFileName);
            Assert.That(File.Exists(path), Is.True, path);
            return JsonUtility.FromJson<SampleGameUnitReleaseBatch.ResultFile>(File.ReadAllText(path));
        }

        /// <summary>
        /// 準備の段は SampleGame の単位の分け方が通る合成の graph と plan を返す（OutGameScene・InGameScene の下の PlayerScene・季節の
        /// Spring_A と、host の root の外の UICommon）。release の段は request と取得元の root を記録し、指定の段で止まった結果を返す。
        /// </summary>
        private sealed class FakeStages
        {
            private readonly ContentUnitReleaseState _state;
            private readonly bool _throws;
            private readonly bool _withInGameRoot;

            internal FakeStages(ContentUnitReleaseState state, bool throws, bool withInGameRoot = true)
            { _state = state; _throws = throws; _withInGameRoot = withInGameRoot; }

            internal int PrepareCalls;
            internal int ReleaseCalls;
            internal BuildPlan? Plan;
            internal BuildContentRequest? Request;
            internal string? OriginRoot;

            internal SampleGameUnitReleaseBatch.Stages Create() => new(Prepare, Release);

            private SampleGameUnitReleaseBatch.Prepared Prepare(BuildPurposeDeclaration declaration)
            {
                PrepareCalls++;
                var candidates = new List<BuildContentCandidate>();
                var dependencies = new List<BuildDependencySnapshot>();
                var tags = new Dictionary<string, IReadOnlyList<BuildTag>>();
                var n = 0;
                void Add(BuildContentCandidate candidate, string path, params BuildDependencyEntry[] dependenciesOfRoot)
                {
                    candidates.Add(candidate);
                    tags[candidate.StableKey] = new[] { ScenePayloadMappingPolicy.Tag("Full") };
                    dependencies.Add(new BuildDependencySnapshot(candidate.PhysicalKey, path,
                        new[] { new BuildDependencyEntry(candidate.PhysicalKey, path) }.Concat(dependenciesOfRoot)));
                }
                string G() => (++n).ToString("x32");
                var outGameDefinition = G();
                const string outGameScene = "Assets/SampleGame/OutGame/OutGameScene.unity";
                Add(ScenePayloadMappingPolicy.Candidate("OutGameScene", "Full", G(), outGameScene), outGameScene,
                    new BuildDependencyEntry(outGameDefinition, "Assets/SampleGame/OutGame/OutGameScene.asset"));
                if (_withInGameRoot)
                    Add(ScenePayloadMappingPolicy.Candidate("PlayerScene", "Full", G(), "Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.unity"),
                        "Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.unity");
                Add(ScenePayloadMappingPolicy.Candidate("Spring_A", "Full", G(), "Assets/SampleGame/InGame/InGameSession/Seasons/Spring/Spring_A.unity"),
                    "Assets/SampleGame/InGame/InGameSession/Seasons/Spring/Spring_A.unity");
                var uiGuid = G();
                Add(new BuildContentCandidate("composed|ui", "samplegame:bootstrap:uicommon", uiGuid, new BuildProvenance("composed", "ui")),
                    "Assets/OneStarMaker/Scenes/UISystem/UIScene.unity");
                var none = Array.Empty<string>();
                var full = new[] { "Full" };
                var nodes = new[]
                {
                    new BuildGraphNode("OutGameScene", null, none, BuildGraphLoad.Always, full, Array.Empty<BuildGraphAttachedAsset>(), outGameDefinition),
                    new BuildGraphNode("InGameScene", null, new[] { "PlayerScene", "Season_Spring" }, BuildGraphLoad.OnDemand, none),
                    new BuildGraphNode("PlayerScene", "InGameScene", none, BuildGraphLoad.Always, full),
                    new BuildGraphNode("Season_Spring", "InGameScene", new[] { "Spring_A" }, BuildGraphLoad.OnDemand, none),
                    new BuildGraphNode("Spring_A", "Season_Spring", none, BuildGraphLoad.OnDemand, full),
                };
                var snapshot = new BuildMaterializationSnapshot(candidates, tags, Array.Empty<BuildContentRequirement>(), dependencies, nodes);
                Plan = new BuildPlan(new BuildRequest(Array.Empty<BuildTag>()), candidates, Array.Empty<BuildContentExclusion>());
                return new SampleGameUnitReleaseBatch.Prepared(Plan, snapshot, Array.Empty<BuildPurposeRequirement>());
            }

            private ContentUnitReleaseResult Release(BuildContentRequest request, string originRoot)
            {
                ReleaseCalls++;
                Request = request;
                OriginRoot = originRoot;
                if (_throws) throw new InvalidOperationException("fixture release failure");
                var published = _state is ContentUnitReleaseState.Released or ContentUnitReleaseState.HeadFailed
                    ? new ContentUnitPublishResult(Revision, Path.Combine(originRoot, Revision, "revision.json"), IndexSha,
                        request.Units!.Units.Select(x => new ContentUnitPublishedUnit(x.Name, Revision + ".u." + x.Name,
                            Path.Combine(originRoot, Revision + ".u." + x.Name), new string('c', 64))).ToArray())
                    : null;
                var head = _state == ContentUnitReleaseState.Released
                    ? new ContentOriginHeadWriteResult(Path.Combine(originRoot, "head.json"),
                        new ContentOriginHeadFile { revision = Revision, manifestSha256 = IndexSha }, Array.Empty<string>())
                    : null;
                return new ContentUnitReleaseResult(_state, "fixture " + _state, null, published, head, null);
            }
        }
    }
}
