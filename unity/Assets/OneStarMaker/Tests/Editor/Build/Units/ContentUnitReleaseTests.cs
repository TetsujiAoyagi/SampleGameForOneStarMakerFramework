#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using Stages = OneStarMaker.Editor.Build.Content.ContentUnitRelease.Stages;
using UnitAdapter = OneStarMaker.Tests.Editor.Build.Units.BuildContentUnitsTests.UnitAdapter;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位に分けた revision を出す入口（<see cref="ContentUnitRelease"/>）。build は fake の adapter の coordinator に差し替え、
    /// publish と head は既定の段（製品の配線）をそのまま通す。失敗の経路だけ publish・head の関数を差し替える。Unity の build は起動しない。
    /// </summary>
    /// <remarks>
    /// どの test も、file を読む・欄を辿る前にその前提（State、呼び出しの回数、file の存在）を assert する
    /// （誤った実装が観測の前の例外で落ちると、どの観測が誤りを捉えたかが分からなくなるため）。
    /// </remarks>
    public sealed class ContentUnitReleaseTests
    {
        private const string Set = "7";
        private static readonly DateTime Past = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private readonly List<string> _cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var directory in _cleanup.Where(Directory.Exists)) Directory.Delete(directory, true);
            _cleanup.Clear();
        }

        // ───── 道具 ─────

        /// <summary>coordinator が許すテスト専用 root の下の短い root（AC-R2 の workspace の下の取得元の path を Mono が開ける長さに収める）。</summary>
        private string NewRoot()
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "TestResults", "bs3-fixture",
                "r" + Guid.NewGuid().ToString("N").Substring(0, 6)));
            _cleanup.Add(root);
            return root;
        }

        private static readonly UnitTopology Topology = UnitTopology.Create();

        private static BuildContentRequest Request(string root, BuildContentMode mode = BuildContentMode.Full)
            => UnitTopology.Request(Topology, root, Set, Topology.Layout(), mode);

        private static Func<BuildContentRequest, BuildContentResult> FakeBuild(UnitAdapter? adapter = null)
            => request => new BuildContentCoordinator(adapter ?? new UnitAdapter()).Build(request);

        /// <summary>build だけを fake の adapter の coordinator に差し替えた既定の段。</summary>
        private static Stages Fake() => Stages.Default.WithBuild(FakeBuild());

        private sealed class Calls { public int Build, Publish, Head; }

        private static Stages Counted(Stages stages, Calls calls) => new(
            request => { calls.Build++; return stages.Build(request); },
            (build, origin) => { calls.Publish++; return stages.Publish(build, origin); },
            published => { calls.Head++; return stages.Head(published); });

        private static string HeadPath(string origin)
            => Path.Combine(origin, ContentOriginHead.RelativePath(Set, BuildContentCoordinator.TargetName).Replace('/', Path.DirectorySeparatorChar));

        private static string Sha256(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(bytes).Select(x => x.ToString("x2")));
        }

        /// <summary>取得元の root に前の revision を出して head を置き、head の最終書き込み時刻を過去の固定値にする。</summary>
        private static (string Path, byte[] Bytes) PriorHead(string root, string origin)
        {
            var prior = ContentUnitRelease.Run(Request(root), origin, Fake());
            Assert.That(prior.State, Is.EqualTo(ContentUnitReleaseState.Released), "前提の release: " + prior.Reason);
            var head = HeadPath(origin);
            File.SetLastWriteTimeUtc(head, Past);
            return (head, File.ReadAllBytes(head));
        }

        /// <summary>前の head が bytes も最終書き込み時刻も変わっていない（書き戻しも検出する）。</summary>
        private static void AssertHeadUnchanged((string Path, byte[] Bytes) prior)
        {
            Assert.That(File.Exists(prior.Path), Is.True, "前の head が在る");
            Assert.That(File.ReadAllBytes(prior.Path), Is.EqualTo(prior.Bytes), "前の head の bytes のまま");
            Assert.That(File.GetLastWriteTimeUtc(prior.Path), Is.EqualTo(Past), "前の head を書き直していない");
        }

        /// <summary>結果の欄が到達した段の成果物だけを持つ（D-5 の表）。</summary>
        private static void AssertFields(ContentUnitReleaseResult result)
        {
            Assert.That(result.IsSuccess, Is.EqualTo(result.State == ContentUnitReleaseState.Released), "IsSuccess は Released の時だけ");
            switch (result.State)
            {
                case ContentUnitReleaseState.Rejected:
                    Assert.That(result.Build, Is.Null, "Rejected は build しない");
                    Assert.That(result.Published, Is.Null);
                    Assert.That(result.Head, Is.Null);
                    Assert.That(result.Failure, Is.Null);
                    break;
                case ContentUnitReleaseState.BuildFailed:
                    Assert.That(result.Published, Is.Null);
                    Assert.That(result.Head, Is.Null);
                    Assert.That(result.Build == null, Is.Not.EqualTo(result.Failure == null), "失敗の結果か例外のどちらか一方");
                    if (result.Build != null) Assert.That(result.Build.IsSuccess, Is.False);
                    break;
                case ContentUnitReleaseState.PublishFailed:
                    Assert.That(result.Build, Is.Not.Null, "PublishFailed は build の結果を持つ");
                    Assert.That(result.Published, Is.Null);
                    Assert.That(result.Head, Is.Null);
                    Assert.That(result.Failure, Is.Not.Null);
                    break;
                case ContentUnitReleaseState.HeadFailed:
                    Assert.That(result.Build, Is.Not.Null);
                    Assert.That(result.Published, Is.Not.Null, "HeadFailed は publish の結果を持つ");
                    Assert.That(result.Head, Is.Null);
                    Assert.That(result.Failure, Is.Not.Null);
                    break;
                case ContentUnitReleaseState.Released:
                    Assert.That(result.Build, Is.Not.Null);
                    Assert.That(result.Published, Is.Not.Null);
                    Assert.That(result.Head, Is.Not.Null);
                    Assert.That(result.Failure, Is.Null);
                    break;
                default:
                    Assert.Fail("Unknown state " + result.State);
                    break;
            }
        }

        private static async Task<ContentAcquisitionResult> Acquire(string origin, string cacheRoot)
            => await ContentAcquisition.AcquireAsync(
                new ContentAcquisitionRequest(Set, BuildContentCoordinator.TargetName,
                    ContentManifestValidation.SupportedRootSchemaVersion, 1024L * 1024 * 1024),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("origin", origin), ContentOriginTrust.AcceptDeclared) },
                new ContentCacheStore(cacheRoot), CancellationToken.None);

        private static async Task<ContentUnitIndexSearchResult> FindIndex(string origin, string revision, string digest)
        {
            using var source = new LocalContentArtifactSource(origin);
            return await ContentUnitAcquisition.FindIndexAsync(new IContentArtifactSource[] { source }, Set, BuildContentCoordinator.TargetName,
                revision, digest, CancellationToken.None);
        }

        /// <summary>directory の中の全ての file の相対 path・SHA-256・最終書き込み時刻（無い directory は空）。</summary>
        private static string[] Snapshot(string directory)
            => !Directory.Exists(directory) ? Array.Empty<string>()
                : Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal)
                    .Select(x => Path.GetRelativePath(directory, x) + "|" + Sha256(File.ReadAllBytes(x)) + "|" + File.GetLastWriteTimeUtc(x).Ticks)
                    .ToArray();

        private static void CopyTree(string source, string target)
        {
            foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
        }

        // ───── AC-R1 出せる ─────

        [Test]
        public async Task Run_PublishesUnitsIndexAndHead_AndAcquisitionFindsTheRevision()
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");

            var result = ContentUnitRelease.Run(Request(root), origin, Fake());

            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.Released), result.Reason);
            AssertFields(result);
            var published = result.Published!;
            // (a) 単位・索引・head が取得元の root に在る。期待の digest は test が索引の bytes から求める。
            var indexPath = Path.Combine(origin, published.Revision, "revision.json");
            Assert.That(File.Exists(indexPath), Is.True, "索引が取得元の root の <revision>/revision.json に在る");
            var expected = Sha256(File.ReadAllBytes(indexPath));
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(indexPath), expected);
            Assert.That(index.IsValid, Is.True, index.Detail);
            Assert.That(index.Units, Is.Not.Empty);
            foreach (var unit in index.Units)
                Assert.That(File.Exists(Path.Combine(origin, unit.Identity, "transport.json")), Is.True, unit.Name);
            var headPath = HeadPath(origin);
            Assert.That(File.Exists(headPath), Is.True, "head が取得元の root の規則の path に在る");
            // (b) head は版 2 で、今回の publish の revision と索引の digest を指す。
            var head = ContentOriginHead.Read(File.ReadAllBytes(headPath), Set, BuildContentCoordinator.TargetName);
            Assert.That(head.State, Is.EqualTo(ContentOriginHeadState.Present), head.Reason);
            Assert.That(head.Head, Is.Not.Null);
            Assert.That(head.Head!.version, Is.EqualTo(ContentOriginHead.UnitsVersion), "版 2 の head");
            Assert.That(head.Form, Is.EqualTo(ContentRevisionForm.Units));
            Assert.That(head.Head.revision, Is.EqualTo(published.Revision));
            Assert.That(head.Head.manifestSha256, Is.EqualTo(published.IndexSha256));
            Assert.That(published.IndexSha256, Is.EqualTo(expected), "publish の結果の digest は索引の bytes の SHA-256");
            Assert.That(result.Head!.HeadPath, Is.EqualTo(headPath));
            // (c) 今の取得の調停（pin なし、その root の directory の取得元）が単位の revision を返す。
            var acquired = await Acquire(origin, Path.Combine(root, "cache"));
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.UnitRevision), acquired.Reason);
            Assert.That(acquired.Revision, Is.EqualTo(published.Revision));
            Assert.That(acquired.IndexSha256, Is.EqualTo(expected));
            // (d) 索引の探索がその revision と digest で索引を見つける。
            var found = await FindIndex(origin, published.Revision, expected);
            Assert.That(found.State, Is.EqualTo(ContentUnitIndexSearchState.Found), found.Reason);
            Assert.That(found.Index, Is.Not.Null);
            Assert.That(found.Index!.Revision, Is.EqualTo(published.Revision));
        }

        [Test]
        public async Task Run_Twice_TheHeadPointsAtTheSecondRevision()
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            var first = ContentUnitRelease.Run(Request(root), origin, Fake());
            Assert.That(first.State, Is.EqualTo(ContentUnitReleaseState.Released), "前提: " + first.Reason);
            var r0 = first.Published!;

            var second = ContentUnitRelease.Run(Request(root), origin, Fake());

            Assert.That(second.State, Is.EqualTo(ContentUnitReleaseState.Released), second.Reason);
            AssertFields(second);
            var published = second.Published!;
            Assert.That(published.Revision, Is.Not.EqualTo(r0.Revision), "2 回目は別の revision");
            var indexPath = Path.Combine(origin, published.Revision, "revision.json");
            Assert.That(File.Exists(indexPath), Is.True);
            var expected = Sha256(File.ReadAllBytes(indexPath));
            Assert.That(published.IndexSha256, Is.EqualTo(expected));
            var headPath = HeadPath(origin);
            Assert.That(File.Exists(headPath), Is.True);
            var head = ContentOriginHead.Read(File.ReadAllBytes(headPath), Set, BuildContentCoordinator.TargetName);
            Assert.That(head.State, Is.EqualTo(ContentOriginHeadState.Present), head.Reason);
            Assert.That(head.Head!.revision, Is.EqualTo(published.Revision), "head は 2 回目の revision を指す");
            Assert.That(head.Head.manifestSha256, Is.EqualTo(expected));
            var acquired = await Acquire(origin, Path.Combine(root, "cache"));
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.UnitRevision), acquired.Reason);
            Assert.That(acquired.Revision, Is.EqualTo(published.Revision));
            Assert.That(acquired.IndexSha256, Is.EqualTo(expected));
            Assert.That(File.Exists(r0.IndexPath), Is.True, "1 回目の索引は残る");
            foreach (var unit in r0.Units) Assert.That(File.Exists(Path.Combine(unit.Path, "transport.json")), Is.True, "1 回目の単位 " + unit.Name);
        }

        // ───── AC-R2 build の前に拒む ─────

        [TestCase("Units")]
        [TestCase("Mode")]
        [TestCase("Subset")]
        public void Run_RejectsBeforeBuild(string condition)
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            var request = condition switch
            {
                // 7 引数の constructor（Units なし）。mode は Full、subset なし。
                "Units" => new BuildContentRequest(Topology.Plan, Topology.Snapshot, Set, root, null, null, BuildContentMode.Full),
                "Mode" => Request(root, BuildContentMode.Incremental),
                "Subset" => new BuildContentRequest(Topology.Plan.WithSelectedSubset(Topology.Plan.SelectedContent.Take(2).Select(x => x.StableKey)),
                    Topology.Snapshot, Set, root, null, null, BuildContentMode.Full, Topology.Layout()),
                _ => throw new ArgumentOutOfRangeException(nameof(condition)),
            };
            var calls = new Calls();
            ContentUnitReleaseResult result = null!;

            Assert.That(() => result = ContentUnitRelease.Run(request, origin, Counted(Fake(), calls)), Throws.Nothing);
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.Rejected), result.Reason);
            Assert.That(calls.Build, Is.Zero, "build の関数を呼ばない");
            Assert.That(Directory.Exists(origin), Is.False, "取得元の root を作らない");
            AssertReasonNames(result.Reason, condition);
            AssertFields(result);
        }

        private static void AssertReasonNames(string reason, string condition)
        {
            Assert.That(reason, Does.Contain(condition), "当たった条件の語");
            foreach (var other in new[] { "Units", "Mode", "Subset", "OriginRoot" }.Where(x => x != condition))
                Assert.That(reason.IndexOf(other, StringComparison.Ordinal), Is.EqualTo(-1), "当たらなかった条件の語 " + other + ": " + reason);
        }

        [Test]
        public void Run_AllRejections_AreReturnedInOrder()
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "work");
            // 7 引数の constructor（Units なし）に、Incremental、部分選択、作業領域と同じ取得元の root を重ねる。
            var request = new BuildContentRequest(Topology.Plan.WithSelectedSubset(Topology.Plan.SelectedContent.Take(2).Select(x => x.StableKey)),
                Topology.Snapshot, Set, root, null, null, BuildContentMode.Incremental);
            var calls = new Calls();

            var result = ContentUnitRelease.Run(request, origin, Counted(Fake(), calls));

            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.Rejected), result.Reason);
            Assert.That(result.Reason, Is.EqualTo("The request cannot be released: " +
                "Units: the request has no unit layout; only a build divided into units is released here. " +
                "Mode: only a Full build is published (the request is Incremental). " +
                "Subset: a plan narrowed to a selected subset is not published. " +
                "OriginRoot: the origin root must not be the build workspace area (<artifacts root>/work) or inside it."));
            Assert.That(calls.Build, Is.Zero, "build の関数を呼ばない");
            Assert.That(Directory.Exists(origin), Is.False, "取得元の root を作らない");
            AssertFields(result);
        }

        [TestCase("unit")]
        [TestCase("work")]
        public void Run_OriginRootUnderTheWorkspace_IsRejectedAndKeepsTheHead(string place)
        {
            var root = NewRoot();
            // 前の revision を work の外へ出し、その公開物と head を workspace の下の取得元の root へ写す（有効な版 2 の head と単位の公開物）。
            var prepared = Path.Combine(root, "o");
            PriorHead(root, prepared);
            var origin = place == "unit"
                ? Path.Combine(root, "work", BuildContentCoordinator.TargetName + BuildContentUnits.UnitWorkspaceSuffix, Set, "U1", "origin")
                : Path.Combine(root, "work");
            CopyTree(prepared, origin);
            var head = HeadPath(origin);
            File.SetLastWriteTimeUtc(head, Past);
            (string Path, byte[] Bytes) prior = (head, File.ReadAllBytes(head));
            var before = Snapshot(origin);
            var calls = new Calls();
            ContentUnitReleaseResult result = null!;

            // 実の coordinator（fake の adapter）を渡す: 検査が無いと Full の build が workspace を消し、head と公開物が無くなる。
            Assert.That(() => result = ContentUnitRelease.Run(Request(root), origin, Counted(Fake(), calls)), Throws.Nothing);
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.Rejected), result.Reason);
            Assert.That(calls.Build, Is.Zero, "build の関数を呼ばない");
            AssertHeadUnchanged(prior);
            Assert.That(Snapshot(origin), Is.EqualTo(before), "取得元の root の file の一覧・bytes・時刻が同じ");
            AssertReasonNames(result.Reason, "OriginRoot");
            AssertFields(result);
        }

        [Test]
        public void Run_PublishableRequest_CallsTheBuildOnce()
        {
            var root = NewRoot();
            var calls = new Calls();

            var result = ContentUnitRelease.Run(Request(root), Path.Combine(root, "transport"), Counted(Fake(), calls));

            Assert.That(result.State, Is.Not.EqualTo(ContentUnitReleaseState.Rejected), result.Reason);
            Assert.That(calls.Build, Is.EqualTo(1), "どの条件にも当たらない呼び出しは build する");
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.Released), result.Reason);
        }

        [Test]
        public void Run_OriginRootIsTheArtifactsRoot_IsNotRejected()
        {
            var root = NewRoot();
            var calls = new Calls();

            var result = ContentUnitRelease.Run(Request(root), root, Counted(Fake(), calls));

            Assert.That(result.State, Is.Not.EqualTo(ContentUnitReleaseState.Rejected), "入口は拒みすぎない: " + result.Reason);
            Assert.That(calls.Build, Is.EqualTo(1));
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.PublishFailed), "build の content の source を含む公開先は publish の段が止める: " + result.Reason);
            Assert.That(calls.Head, Is.Zero);
            AssertFields(result);
        }

        // ───── 受け付けを通った後の、報告の再検査 ─────

        [Test]
        public void Run_KeyThatLooksLikeASubset_IsBuiltAndRejectedAtPublish()
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            // stable key が `extra|NotInSubset` の候補を、別の理由で除外した plan。部分選択ではないので build の前には拒まない。
            // 報告の行は key に `|` が入ると理由と見分けられないので、公開の段は拒む側に倒す。
            const string key = "extra|NotInSubset";
            var topology = UnitTopology.Create(extraRoots: new[] { ("NotInSubset", UnitTopology.G(10), "Assets/Fx/Extra.asset") });
            var extra = topology.Plan.SelectedContent.Single(x => x.StableKey == key);
            var plan = new BuildPlan(topology.Plan.Request, topology.Plan.SelectedContent.Where(x => x.StableKey != key),
                new[] { new BuildContentExclusion(extra, BuildExclusionReasonCode.Unreachable, "LogicalKey", "fixture") });
            var request = new BuildContentRequest(plan, topology.Snapshot, Set, root, null, null, BuildContentMode.Full, Topology.Layout());
            var calls = new Calls();

            var result = ContentUnitRelease.Run(request, origin, Counted(Fake(), calls));

            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.PublishFailed), result.Reason);
            Assert.That(calls.Build, Is.EqualTo(1), "受け付けは候補の key を理由と読まない");
            Assert.That(calls.Publish, Is.EqualTo(1));
            Assert.That(calls.Head, Is.Zero, "head を書かない");
            AssertFields(result);
            Assert.That(result.Failure, Is.TypeOf<InvalidOperationException>());
            Assert.That(result.Failure!.Message, Is.EqualTo("A build of a selected subset cannot be published."));
            Assert.That(Directory.Exists(origin), Is.False, "取得元の root を作らない");
        }

        [TestCase("Incremental", "Only a Full build can be published (buildMode='Incremental').")]
        [TestCase("overlay", "An overlay build cannot be published.")]
        [TestCase("subset", "A build of a selected subset cannot be published.")]
        public void Run_ReportChangedAfterBuild_IsNotPublishedAndKeepsTheHead(string change, string message)
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            var prior = PriorHead(root, origin);
            var before = Snapshot(origin);
            // 受け付けを通る request で実の coordinator に build させ、publish の前に報告の file だけを変える。
            Func<BuildContentRequest, BuildContentResult> build = request =>
            {
                var built = FakeBuild()(request);
                switch (change)
                {
                    case "Incremental": ContentPublishConditionTests.Rewrite(built.OutcomePath, x => x.buildMode = "Incremental"); break;
                    case "overlay": ContentPublishConditionTests.Rewrite(built.OutcomePath, x => x.overlay = true); break;
                    case "subset": ContentPublishConditionTests.Rewrite(built.PreflightPath, x => x.excluded = new[] { "a|NotInSubset|StableKey|a" }); break;
                    default: throw new ArgumentOutOfRangeException(nameof(change), change, null);
                }
                return built;
            };
            var calls = new Calls();

            var result = ContentUnitRelease.Run(Request(root), origin, Counted(Fake().WithBuild(build), calls));

            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.PublishFailed), result.Reason);
            Assert.That(calls.Publish, Is.EqualTo(1));
            Assert.That(calls.Head, Is.Zero, "head を書かない");
            AssertFields(result);
            Assert.That(result.Failure, Is.TypeOf<InvalidOperationException>());
            Assert.That(result.Failure!.Message, Is.EqualTo(message));
            AssertHeadUnchanged(prior);
            Assert.That(Snapshot(origin), Is.EqualTo(before), "取得元の root の file の一覧・bytes・時刻が同じ");
        }

        // ───── AC-R3・AC-R4 止まった段と head ─────

        [TestCase("result")]
        [TestCase("exception")]
        public void Run_BuildFailure_DoesNotPublishOrWriteTheHead(string failure)
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            var prior = PriorHead(root, origin);
            var thrown = new IOException("fixture build failure");
            Func<BuildContentRequest, BuildContentResult> build = failure == "result"
                ? FakeBuild(new UnitAdapter { FailAt = 1 })
                : (Func<BuildContentRequest, BuildContentResult>)(_ => throw thrown);
            var calls = new Calls();
            ContentUnitReleaseResult result = null!;

            Assert.That(() => result = ContentUnitRelease.Run(Request(root), origin, Counted(Fake().WithBuild(build), calls)), Throws.Nothing);
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.BuildFailed), result.Reason);
            Assert.That(calls.Publish, Is.Zero, "publish しない");
            Assert.That(calls.Head, Is.Zero, "head を書かない");
            AssertHeadUnchanged(prior);
            AssertFields(result);
            if (failure == "result")
            {
                Assert.That(result.Build, Is.Not.Null, "成功でない build の結果を持つ");
                Assert.That(result.Failure, Is.Null);
            }
            else
            {
                Assert.That(result.Build, Is.Null);
                Assert.That(result.Failure, Is.SameAs(thrown), "build の段の例外をそのまま持つ");
            }
        }

        [TestCase("withHead")]
        [TestCase("withoutHead")]
        [TestCase("argument")]
        public void Run_PublishFailure_LeavesTheHead(string kind)
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            (string Path, byte[] Bytes)? prior = null;
            if (kind != "withoutHead") prior = PriorHead(root, origin);
            var thrown = kind == "argument" ? (Exception)new ArgumentException("fixture publish argument") : new IOException("fixture publish failure");
            var calls = new Calls();
            ContentUnitReleaseResult result = null!;

            Assert.That(() => result = ContentUnitRelease.Run(Request(root), origin,
                Counted(Fake().WithPublish((_, _) => throw thrown), calls)), Throws.Nothing);
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.PublishFailed), result.Reason);
            Assert.That(calls.Publish, Is.EqualTo(1));
            Assert.That(calls.Head, Is.Zero, "publish の失敗の後に head を書かない");
            if (prior != null) AssertHeadUnchanged(prior.Value);
            else Assert.That(File.Exists(HeadPath(origin)), Is.False, "前の head が無ければ無いまま");
            Assert.That(result.Failure, Is.SameAs(thrown), "publish の段の例外をそのまま持つ");
            AssertFields(result);
        }

        [TestCase("writer")]
        [TestCase("io")]
        public void Run_HeadFailure_KeepsThePublishAndThePreviousHead(string kind)
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            var prior = PriorHead(root, origin);
            var thrown = new IOException("fixture head failure");
            // writer: 既定の書き手の置き換えを失敗させる。io: head の関数が書き手の例外でない例外を投げる。
            Func<ContentUnitPublishResult, ContentOriginHeadWriteResult> head = kind == "writer"
                ? published => ContentOriginHeadWriter.WriteUnits(published, new ContentOriginHeadWriter.Operations(
                    (_, _, _) => throw new IOException("fixture replace failure"), File.Move, _ => { }, () => 0, windows: true))
                : (Func<ContentUnitPublishResult, ContentOriginHeadWriteResult>)(_ => throw thrown);
            var calls = new Calls();
            ContentUnitReleaseResult result = null!;

            Assert.That(() => result = ContentUnitRelease.Run(Request(root), origin, Counted(Fake().WithHead(head), calls)), Throws.Nothing);
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.HeadFailed), result.Reason);
            Assert.That(calls.Head, Is.EqualTo(1));
            AssertHeadUnchanged(prior);
            AssertFields(result);
            if (kind == "writer") Assert.That(result.Failure, Is.InstanceOf<ContentOriginHeadWriteException>(), "書き手の例外をそのまま持つ");
            else Assert.That(result.Failure, Is.SameAs(thrown));
            // AC-R4: 公開物は消さない。
            var published = result.Published!;
            Assert.That(File.Exists(published.IndexPath), Is.True, "索引は残る");
            Assert.That(published.Units, Is.Not.Empty);
            foreach (var unit in published.Units)
            {
                Assert.That(Directory.Exists(unit.Path), Is.True, "単位 " + unit.Name);
                Assert.That(File.Exists(Path.Combine(unit.Path, "transport.json")), Is.True, "単位 " + unit.Name);
            }
            Assert.That(result.Build, Is.Not.Null);
        }

        [Test]
        public void Run_HeadCleanupDiagnostics_StillReleased()
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            PriorHead(root, origin);
            FileStream? held = null;
            try
            {
                // 置き換えは成功させ、backup を開いたままにして削除を失敗させる（成否を変えない後片付けの失敗）。
                var stages = Fake().WithHead(published => ContentOriginHeadWriter.WriteUnits(published, new ContentOriginHeadWriter.Operations(
                    (source, destination, backup) =>
                    {
                        File.Replace(source, destination, backup, true);
                        held = new FileStream(backup, FileMode.Open, FileAccess.Read, FileShare.None);
                    }, File.Move, _ => { }, () => 0, windows: true)));

                var result = ContentUnitRelease.Run(Request(root), origin, stages);

                Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.Released), result.Reason);
                AssertFields(result);
                Assert.That(result.Head!.Diagnostics, Is.Not.Empty, "後片付けの失敗の診断がある");
                Assert.That(result.Head.Diagnostics, Has.Some.Contain("Could not delete"));
            }
            finally
            {
                held?.Dispose();
            }
        }

        [Test]
        public void Run_BuildArgumentException_PropagatesWithoutLaterStages()
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            var prior = PriorHead(root, origin);
            var thrown = new ArgumentException("fixture output root");
            var calls = new Calls();

            var error = Assert.Throws<ArgumentException>(() =>
                ContentUnitRelease.Run(Request(root), origin, Counted(Fake().WithBuild(_ => throw thrown), calls)));
            Assert.That(error, Is.SameAs(thrown), "呼び手の誤りは同じ例外のまま外へ出る");
            Assert.That(calls.Publish, Is.Zero);
            Assert.That(calls.Head, Is.Zero);
            AssertHeadUnchanged(prior);
        }

        [Test]
        public void Run_HeadRestoreFailure_ReturnsTheSameExceptionWithItsDiagnostics()
        {
            var root = NewRoot();
            var origin = Path.Combine(root, "transport");
            var prior = PriorHead(root, origin);
            var backup = HeadPath(origin) + ".0123.bak";
            var thrown = new ContentOriginHeadWriteException("fixture replace failure",
                new[] { "The previous head could not be restored and remains at " + backup + " (fixture)." });
            ContentUnitReleaseResult result = null!;

            Assert.That(() => result = ContentUnitRelease.Run(Request(root), origin, Fake().WithHead(_ => throw thrown)), Throws.Nothing);
            Assert.That(result.State, Is.EqualTo(ContentUnitReleaseState.HeadFailed), result.Reason);
            Assert.That(result.Failure, Is.SameAs(thrown), "包み直さない");
            Assert.That(((ContentOriginHeadWriteException)result.Failure!).Diagnostics, Has.Some.Contain(backup), "backup の path の診断が読める");
            AssertHeadUnchanged(prior);
            AssertFields(result);
        }
    }
}
