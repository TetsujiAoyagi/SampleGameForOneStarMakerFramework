#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Tests.Editor.Build.Units;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// 出力先の保護: 利用者が選んだ出力先の判定と印、規約の出力先と選んだ出力先の両方に掛かるリンク・別の project の印・再利用の記録の別名の扱い。
    /// 偽の adapter と一時 folder だけで確かめ、Unity の Content Directory build は起動しない。
    /// </summary>
    public sealed class BuildOutputRootTests
    {
        public enum Place { Conventional, Chosen }

        private const string Set = "set_a";
        private readonly List<string> _links = new();
        private readonly List<string> _directories = new();
        private string _sources = "";

        private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        private static string OtherProject => Path.Combine(Path.GetTempPath(), "osm-other-project");
        private static string MarkPath(string folder) => Path.Combine(folder, BuildOutputRoot.MarkFileName);

        [TearDown]
        public void TearDown()
        {
            // リンクを先に外す。中を辿る再帰削除をリンクに向けない。
            foreach (var link in _links)
            {
                if (Directory.Exists(link)) Directory.Delete(link, false);
                else if (BuildOutputRoot.IsLink(link)) File.Delete(link);
            }
            foreach (var directory in _directories.Where(Directory.Exists)) Directory.Delete(directory, true);
            _links.Clear();
            _directories.Clear();
            _sources = "";
        }

        // ─── 選んだ出力先の判定と印 ───

        [Test]
        public void EmptyRoot_IsMarkedAndUsed([Values(false, true)] bool exists)
        {
            var root = Path.Combine(Temp(), "out");
            if (exists) Directory.CreateDirectory(root);
            var adapter = new ContentOverlaySelectionTests.ManifestAdapter();

            var first = new BuildContentCoordinator(adapter).Build(Request(root));
            Assert.That(first.IsSuccess, Is.True, first.Summary);
            Assert.That(first.ContentPath, Is.EqualTo(Path.Combine(root, "content", first.Identity)));
            var mark = File.ReadAllText(MarkPath(root));
            Assert.That(mark, Does.Contain("\"version\": 1").And.Contain(Path.GetFileName(Path.GetDirectoryName(ProjectRoot))));

            // 2 回目は自分の印を見て使う。末尾に区切りの付いた path も同じ出力先である。
            var second = new BuildContentCoordinator(adapter).Build(Request(root + Path.DirectorySeparatorChar));
            Assert.That(second.IsSuccess, Is.True, second.Summary);
            Assert.That(adapter.Calls, Is.EqualTo(2));
            Assert.That(File.ReadAllText(MarkPath(root)), Is.EqualTo(mark));
            Assert.That(Directory.Exists(first.ContentPath), Is.True, "前の成功した成果物は残る");
        }

        [Test]
        public void NonEmptyUnmarkedRoot_IsRejectedUntouched()
        {
            var root = Path.Combine(Temp(), "out");
            // build の workspace と同じ名前の既存の folder。印が無ければ build の物ではない。
            Write(Path.Combine(Workspace(root), "mine.txt"), "mine");
            var error = AssertRejected<ArgumentException>(Request(root), root);
            Assert.That(error.Message, Does.Contain(root).And.Contain("empty that folder"));
        }

        [Test]
        public void RootMarkedByAnotherProject_IsRejected()
        {
            var root = Path.Combine(Temp(), "out");
            MarkAs(root, OtherProject);
            Write(Path.Combine(Workspace(root), "theirs.txt"), "theirs");
            var error = AssertRejected<ArgumentException>(Request(root), root);
            Assert.That(error.Message, Does.Contain(MarkPath(root)).And.Contain("empty that folder"));
        }

        [TestCase("")]
        [TestCase("{ not json")]
        [TestCase("{\"version\":2,\"projectRoot\":\"$\"}")]
        public void RootWithUnreadableOrUnknownMark_IsRejected(string mark)
        {
            var root = Path.Combine(Temp(), "out");
            Write(MarkPath(root), mark.Replace("$", ProjectRoot.Replace("\\", "\\\\")));
            AssertRejected<ArgumentException>(Request(root), root);
        }

        [Test]
        public void RootWithMarkThatIsNotANormalizedAbsolutePath_IsRejected(
            [Values("current directory", "drive relative", "root relative", "not normalized")] string kind, [Values] Place place)
        {
            // 作業 directory が project の root なので、相対 path をそのまま解決すると自分の project の印に見える。
            Assert.That(Path.GetFullPath("."), Is.EqualTo(ProjectRoot).IgnoreCase);
            var project = kind switch
            {
                "current directory" => ".",
                "drive relative" => ProjectRoot.Substring(0, 2) + ".",
                "root relative" => ProjectRoot.Substring(2),
                _ => Path.Combine(ProjectRoot, "Assets", ".."),
            };
            var root = place == Place.Chosen ? Path.Combine(Temp(), "out") : NewRoot(place);
            MarkAs(root, project);
            Write(Path.Combine(Workspace(root), "mine.txt"), "mine");
            var error = AssertRejected<ArgumentException>(Request(root), root);
            Assert.That(error.Message, Does.Contain(MarkPath(root)));
        }

        [Test]
        public void RootInsideMarkedRoot_IsRejectedWithoutMark([Values(false, true)] bool ownMark, [Values(false, true)] bool workspace)
        {
            var outer = Path.Combine(Temp(), "out");
            MarkAs(outer, ownMark ? ProjectRoot : OtherProject);
            // 外側の出力先が次の build で空にする workspace の path。まだ無いので、中身を見ても分からない。
            var root = workspace ? Workspace(outer) : Path.Combine(outer, "sub");
            var error = AssertRejected<ArgumentException>(Request(root), outer);
            Assert.That(error.Message, Does.Contain(MarkPath(outer)));
            Assert.That(Directory.Exists(root), Is.False);
        }

        [Test]
        public void ProjectManagedFolder_IsRejected(
            [Values("Assets", "Packages", "ProjectSettings", "Library", "Temp", "Logs", "UserSettings", "obj")] string folder)
        {
            var root = Path.Combine(ProjectRoot, folder, "BuildOutputRootTests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            _directories.Add(root);
            var adapter = new ContentOverlaySelectionTests.ManifestAdapter();
            Assert.Throws<ArgumentException>(() => new BuildContentCoordinator(adapter).Build(Request(root)));
            Assert.That(adapter.Calls, Is.Zero);
            Assert.That(Directory.Exists(root), Is.False);
        }

        [TestCase("out", "out")]
        [TestCase("link", "link/out")]
        public void RootUnderLink_IsRejected(string link, string output)
        {
            var temp = Temp();
            var outside = Temp();
            Junction(Path.Combine(temp, link), outside);
            AssertRejected<ArgumentException>(Request(Path.Combine(temp, output.Replace('/', Path.DirectorySeparatorChar))), outside);
        }

        [Test]
        public void PlaceMark_KeepsTheMarkPlacedFirst()
        {
            // 判定の後、印を置く前に、別の project が同じ空の folder へ印を置いた時。
            var root = Path.Combine(Temp(), "out");
            BuildOutputRoot.RequireUsable(ProjectRoot, root);
            MarkAs(root, OtherProject);
            var before = Tree(root);
            Assert.Throws<ArgumentException>(() => BuildOutputRoot.PlaceMark(ProjectRoot, root));
            Assert.That(Tree(root), Is.EqualTo(before));
        }

        // ─── 2 つの project が同じ空の folder を同時に使う ───

        [Test]
        public void ConventionalBuild_RootMarkedJustBeforeTheClaim_WritesNothing([Values(false, true)] bool overlay)
        {
            // 規約の側の build が始まった後、最初の書き込みの前に、別の project が同じ空の folder を選んで build を終えた順序。
            var root = NewRoot(Place.Conventional);
            AssertClaimLost(root, overlay, () =>
            {
                MarkAs(root, OtherProject);
                Write(Path.Combine(Workspace(root), "theirs.txt"), "theirs");
                Write(ContentOverlayReuse.RecordPath(root, OverlayPlanWorld.OverlaySet), "their record");
            });
        }

        [Test]
        public void ChosenBuild_RootUsedWithoutMarkJustBeforeTheClaim_WritesNothing([Values(false, true)] bool overlay)
        {
            // 逆の順序。その folder を規約の出力先として使う project は、印を置かずに報告から書く。
            var root = Path.Combine(Temp(), "out");
            AssertClaimLost(root, overlay, () =>
            {
                Write(Path.Combine(root, "reports", "id", "preflight.json"), "theirs");
                Write(Path.Combine(Workspace(root), "theirs.txt"), "theirs");
            });
            Assert.That(File.Exists(MarkPath(root)), Is.False);
        }

        private void AssertClaimLost(string root, bool overlay, Action otherProject)
        {
            var request = overlay ? OverlayRequest(root) : Request(root);
            string[]? taken = null;
            var adapter = new ContentOverlaySelectionTests.ManifestAdapter();
            Assert.Throws<ArgumentException>(() => new BuildContentCoordinator(adapter, () =>
            {
                otherProject();
                taken = Tree(root);
            }).Build(request));
            Assert.That(taken, Is.Not.Null.And.Not.Empty);
            Assert.That(adapter.Calls, Is.Zero);
            Assert.That(Tree(root), Is.EqualTo(taken));
        }

        [Test]
        public void Build_WhileAnotherBuildClaimsAnOutput_WritesNothing([Values] Place place)
        {
            var root = place == Place.Chosen ? Path.Combine(Temp(), "out") : NewRoot(place);
            var adapter = new ContentOverlaySelectionTests.ManifestAdapter();
            var coordinator = new BuildContentCoordinator(adapter, null, TimeSpan.Zero);
            using (new ExclusionHolder())
                Assert.Throws<IOException>(() => coordinator.Build(Request(root)));
            Assert.That(adapter.Calls, Is.Zero);
            Assert.That(Tree(root), Is.Empty);
            var next = new BuildContentCoordinator(adapter).Build(Request(root));
            Assert.That(next.IsSuccess, Is.True, next.Summary);
        }

        // ─── build の workspace の中は選べない ───

        [Test]
        public void RootInsideAWorkspace_IsRejectedUntouched(
            [Values("", "set_a", "set_a/out", "SET_A/OUT")] string below, [Values("", ".units")] string suffix)
        {
            // 規約の出力先として使われている folder。印は無いので、workspace の中が空なら、印や中身では見分けられない。
            var outer = Path.Combine(Temp(), "used");
            Write(Path.Combine(outer, "reports", "id", "preflight.json"), "theirs");
            var target = Path.Combine(outer, "work", BuildContentCoordinator.TargetName + suffix);
            if (below.Any(char.IsUpper)) target = target.ToUpperInvariant();
            var root = Path.GetFullPath(Path.Combine(target, below));
            var error = AssertRejected<ArgumentException>(Request(root), outer);
            Assert.That(error.Message, Does.Contain("build workspace"));
        }

        [TestCase("work")]
        [TestCase("work/StandaloneWindows64-Player-other")]
        [TestCase("other/StandaloneWindows64-Player")]
        public void RootOutsideWorkspaces_IsUsed(string path)
        {
            var root = Path.GetFullPath(Path.Combine(Temp(), path));
            var result = new BuildContentCoordinator(new ContentOverlaySelectionTests.ManifestAdapter()).Build(Request(root));
            Assert.That(result.IsSuccess, Is.True, result.Summary);
        }

        [Test]
        public void WorkspaceInUse_CannotBeChosenByAnotherProject([Values(BuildContentMode.Incremental, BuildContentMode.Full)] BuildContentMode mode,
            [Values(false, true)] bool units)
        {
            // Unity の build が動いている間（adapter の中）に、別の project がその workspace の中を選ぶ。
            var root = NewRoot(Place.Conventional);
            var inUse = Path.Combine(units ? UnitWorkspace(root, "common") : Workspace(root), "out");
            var refused = 0;
            IContentDirectoryAdapter inner = units ? new BuildContentUnitsTests.UnitAdapter() : new ContentOverlaySelectionTests.ManifestAdapter();
            var adapter = new HookAdapter(inner, () =>
            {
                Assert.Throws<ArgumentException>(() => BuildOutputRoot.RequireUsable(OtherProject, inUse));
                refused++;
            });
            var result = new BuildContentCoordinator(adapter).Build(units ? UnitRequest(root, mode) : Request(root, mode));
            Assert.That(result.IsSuccess, Is.True, result.Summary);
            Assert.That(refused, Is.EqualTo(adapter.Calls).And.GreaterThan(0));
        }

        [Test]
        public void UnitsBuild_MarkPlacedDuringEarlierUnit_IsNotUsed([Values(BuildContentMode.Incremental, BuildContentMode.Full)] BuildContentMode mode)
        {
            var root = NewRoot(Place.Conventional);
            var theirs = Path.Combine(UnitWorkspace(root, "Boot"), "out");
            var adapter = new HookAdapter(new BuildContentUnitsTests.UnitAdapter(), () =>
            {
                MarkAs(theirs, OtherProject);
                Write(Path.Combine(theirs, "content", "id", "theirs.txt"), "theirs");
            });
            var result = new BuildContentCoordinator(adapter).Build(UnitRequest(root, mode));
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(adapter.Calls, Is.EqualTo(1), "印の置かれた 2 つ目の単位は build しない");
            var found = Directory.GetFiles(root, "theirs.txt", SearchOption.AllDirectories);
            Assert.That(found, Is.EqualTo(new[] { Path.Combine(theirs, "content", "id", "theirs.txt") }), "元の場所に残り、成果物へは写らない");
        }

        // ─── リンクを通って書かない ───

        [Test]
        public void Build_LinkOnOutputFolder_WritesNothing([Values("reports", "staging", "content", "overlay")] string folder, [Values] Place place)
        {
            var root = NewRoot(place);
            var outside = Temp();
            Write(Path.Combine(outside, "theirs.txt"), "theirs");
            Junction(Path.Combine(root, folder), outside);
            var request = folder == "overlay" ? OverlayRequest(root) : Request(root);
            var before = Tree(root);
            AssertRejected<IOException>(request, outside);
            Assert.That(Tree(root), Is.EqualTo(before));
        }

        [Test]
        public void OverlayBuild_OverlayLinkedToSiblingOutput_LeavesItsRecord()
        {
            var parent = NewRoot(Place.Conventional);
            string x = Path.Combine(parent, "X-output"), y = Path.Combine(parent, "Y-output");
            MarkAs(x, OtherProject);
            Write(ContentOverlayReuse.RecordPath(x, OverlayPlanWorld.OverlaySet), "record of X");
            Directory.CreateDirectory(y);
            // Y からは X の印が見えない（印は overlay の中ではなく X の直下に在る）。
            Junction(Path.Combine(y, "overlay"), Path.Combine(x, "overlay"));
            AssertRejected<IOException>(OverlayRequest(y), x);
            Assert.That(Directory.Exists(Path.Combine(y, "reports")), Is.False);
        }

        public enum Route { ConventionalIncremental, ConventionalFull, ChosenFull, UnitsIncremental }

        [Test]
        public void Build_LinkOnWorkspacePath_LeavesTarget(
            [Values("work", "work/<target>", "work/<target>/<contentSet>", "folder inside", "file inside")] string link, [Values] Route route)
        {
            var root = NewRoot(route == Route.ChosenFull ? Place.Chosen : Place.Conventional);
            var outside = Temp();
            var theirs = Path.Combine(outside, "theirs.txt");
            Write(theirs, "theirs");
            // 単位の build では、最後に build される単位の workspace に置く。
            var units = route == Route.UnitsIncremental;
            var workspace = units ? UnitWorkspace(root, "U1") : Workspace(root);
            switch (link)
            {
                case "work": Junction(Path.Combine(root, "work"), outside); break;
                case "work/<target>": Junction(units ? Path.GetDirectoryName(Path.GetDirectoryName(workspace))! : Path.GetDirectoryName(workspace)!, outside); break;
                case "work/<target>/<contentSet>": Junction(workspace, outside); break;
                case "folder inside":
                    Write(Path.Combine(workspace, "own.txt"), "own");
                    Junction(Path.Combine(workspace, "sub", "link"), outside);
                    break;
                case "file inside":
                    Write(Path.Combine(workspace, "own.txt"), "own");
                    // 偽の adapter と Unity が書き直す名前の file。
                    FileSymlink(Path.Combine(workspace, "manifest.txt"), theirs);
                    break;
            }
            var work = Tree(Path.Combine(root, "work"));
            var before = Tree(outside);

            int calls;
            BuildContentResult result;
            if (units)
            {
                var adapter = new BuildContentUnitsTests.UnitAdapter();
                result = new BuildContentCoordinator(adapter).Build(UnitRequest(root, BuildContentMode.Incremental));
                calls = adapter.Calls.Count;
            }
            else
            {
                var adapter = new ContentOverlaySelectionTests.ManifestAdapter();
                result = new BuildContentCoordinator(adapter).Build(Request(root,
                    route == Route.ConventionalIncremental ? BuildContentMode.Incremental : BuildContentMode.Full));
                calls = adapter.Calls;
            }

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Issues.Single().Code, Is.EqualTo(BuildContentIssueCode.BuildFailure));
            Assert.That(result.Issues.Single().Detail, Does.Contain("contains a link"));
            Assert.That(calls, Is.Zero, "リンクが在るのに Unity の build を始めた");
            Assert.That(Tree(outside), Is.EqualTo(before));
            Assert.That(Tree(Path.Combine(root, "work")), Is.EqualTo(work), "何も消さない");
            Assert.That(File.Exists(result.OutcomePath), Is.True, "失敗は報告に残る");
        }

        // ─── 再利用の記録の別名 ───

        [Test]
        public void OverlayBuild_ExistingReuseTempFile_LeavesOutsideFile(
            [Values("hard link", "symbolic link", "dangling symbolic link", "plain file")] string kind, [Values] Place place)
        {
            var root = NewRoot(place);
            // ハードリンクは volume を跨げない。一時 folder と repo の drive が違う環境でも作れるよう、同じ種類の隣の出力先に置く。
            var outside = Path.Combine(NewRoot(place), "theirs.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(outside)!);
            if (kind != "dangling symbolic link") Write(outside, "theirs");
            var record = ContentOverlayReuse.RecordPath(root, OverlayPlanWorld.OverlaySet);
            var temp = record + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(temp)!);
            switch (kind)
            {
                case "hard link": Mklink("/H ", temp, outside); break;
                case "plain file": Write(temp, "left by a previous build"); break;
                default: FileSymlink(temp, outside); break;
            }

            var result = new BuildContentCoordinator(new ContentOverlaySelectionTests.ManifestAdapter()).Build(OverlayRequest(root));

            Assert.That(result.IsSuccess, Is.True, result.Summary);
            Assert.That(result.ReuseRecordFailure, Is.Null);
            Assert.That(File.ReadAllText(record), Does.Contain(result.Identity));
            Assert.That(File.Exists(temp), Is.False);
            if (kind == "dangling symbolic link") Assert.That(File.Exists(outside), Is.False, "リンクの先に file を作らない");
            else Assert.That(File.ReadAllText(outside), Is.EqualTo("theirs"));
        }

        // ─── 別の project の印 ───

        [Test]
        public void Build_RootOwnedByAnotherProject_WritesNothing([Values(false, true)] bool overlay, [Values(false, true)] bool below)
        {
            // 自分の規約の場所の中の空の folder R を、別の project が先に選んで build した後。
            var owned = NewRoot(Place.Conventional);
            MarkAs(owned, OtherProject);
            var root = below ? Path.Combine(owned, "sub") : owned;
            Write(Path.Combine(Workspace(root), "theirs.txt"), "theirs");
            Write(ContentOverlayReuse.RecordPath(root, OverlayPlanWorld.OverlaySet), "their record");
            var error = AssertRejected<ArgumentException>(overlay ? OverlayRequest(root) : Request(root), owned);
            Assert.That(error.Message, Does.Contain(MarkPath(owned)));
        }

        [Test]
        public void OverlayBuild_RecordFolderOwnedByAnotherProject_LeavesItsMark()
        {
            // 規約の出力先 R は印を持たないので、別の project は R/overlay を選べる。印と、印に似た名前の contentSet の記録が同じ folder に並ぶ。
            const string contentSet = "osm-build-output";
            var root = NewRoot(Place.Conventional);
            var mark = MarkPath(Path.Combine(root, "overlay"));
            MarkAs(Path.GetDirectoryName(mark)!, OtherProject);
            var before = File.ReadAllBytes(mark);
            var result = new BuildContentCoordinator(new ContentOverlaySelectionTests.ManifestAdapter()).Build(OverlayRequest(root, contentSet));
            Assert.That(result.IsSuccess, Is.True, result.Summary);
            Assert.That(result.ReuseRecordFailure, Is.Null);
            Assert.That(File.ReadAllBytes(mark), Is.EqualTo(before));
            var record = ContentOverlayReuse.RecordPath(root, contentSet);
            Assert.That(record, Is.Not.EqualTo(mark).IgnoreCase);
            Assert.That(File.ReadAllText(record), Does.Contain(result.Identity));
        }

        [Test]
        public void FullBuild_WorkspaceHoldingAnotherMark_DeletesNothing([Values] Place place)
        {
            var root = NewRoot(place);
            var theirs = Path.Combine(Workspace(root), "nested", "out");
            MarkAs(theirs, OtherProject);
            Write(Path.Combine(theirs, "content", "id", "theirs.txt"), "theirs");
            AssertWorkspaceRefused(root, Set, MarkPath(theirs));
        }

        [Test]
        public void FullBuild_MarkBetweenRootAndWorkspace_DeletesNothing([Values] Place place)
        {
            // 別の出力先が work/<target> に在ると、その content folder が contentSet "content" の workspace と同じ path になる。
            var root = NewRoot(place);
            var theirs = Path.GetDirectoryName(Workspace(root))!;
            MarkAs(theirs, OtherProject);
            Write(Path.Combine(theirs, "content", "id", "theirs.txt"), "theirs");
            AssertWorkspaceRefused(root, "content", MarkPath(theirs));
        }

        [Test]
        public void UnitsBuild_LinkOrMarkOnSecondUnit_BuildsNothing([Values("link", "mark")] string found)
        {
            var root = NewRoot(Place.Conventional);
            // 単位は親 → 子の順（common、Boot、…）に build される。
            Write(Path.Combine(UnitWorkspace(root, "common"), "own.txt"), "own");
            var second = UnitWorkspace(root, "Boot");
            if (found == "link") Junction(Path.Combine(second, "link"), Temp());
            else MarkAs(Path.Combine(second, "nested"), OtherProject);
            var before = Tree(Path.Combine(root, "work"));
            var adapter = new BuildContentUnitsTests.UnitAdapter();
            var result = new BuildContentCoordinator(adapter).Build(UnitRequest(root, BuildContentMode.Full));
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(adapter.Calls, Is.Empty);
            Assert.That(Tree(Path.Combine(root, "work")), Is.EqualTo(before), "1 つ目の単位の workspace も消さない");
        }

        // ─── 規約の出力先は今までどおり ───

        [TestCase(BuildContentMode.Incremental)]
        [TestCase(BuildContentMode.Full)]
        public void ConventionalRoot_IsUsedWithoutMark(BuildContentMode mode)
        {
            var root = NewRoot(Place.Conventional);
            Write(Path.Combine(root, "someone.txt"), "already here");
            var result = new BuildContentCoordinator(new ContentOverlaySelectionTests.ManifestAdapter()).Build(Request(root, mode));
            Assert.That(result.IsSuccess, Is.True, result.Summary);
            Assert.That(Directory.GetFiles(root, BuildOutputRoot.MarkFileName, SearchOption.AllDirectories), Is.Empty);
        }

        [Test]
        public void PreflightOutput_StillRejectsMarkedRoot()
        {
            var root = NewRoot(Place.Chosen);
            Assert.That(File.Exists(MarkPath(root)), Is.True);
            Assert.Throws<ArgumentException>(() => BuildContentCoordinator.PreflightOutput(root, Path.Combine(root, "transport")));
        }

        [TestCase("incremental")]
        [TestCase("units")]
        public void ChosenRoot_RejectsIncrementalAndUnits(string kind)
        {
            var temp = Temp();
            var root = Path.Combine(temp, "out");
            var request = kind == "units" ? UnitRequest(root, BuildContentMode.Full) : Request(root, BuildContentMode.Incremental);
            var error = AssertRejected<ArgumentException>(request, temp);
            Assert.That(error.Message, Does.Contain("artifacts/bs2b"));
        }

        // ─── 補助 ───

        // 別の thread で排他を取り、Dispose まで持つ。別の process の build が持っている時と同じに見える。
        private sealed class ExclusionHolder : IDisposable
        {
            private readonly ManualResetEventSlim _settled = new();
            private readonly ManualResetEventSlim _release = new();
            private readonly Thread _thread;
            private Exception? _failure;

            public ExclusionHolder()
            {
                _thread = new Thread(() =>
                {
                    try
                    {
                        BuildOutputRoot.Exclusively(BuildOutputRoot.ExclusionTimeout, () => { _settled.Set(); _release.Wait(); });
                    }
                    catch (Exception ex) { _failure = ex; _settled.Set(); }
                }) { IsBackground = true };
                _thread.Start();
                _settled.Wait();
                Assert.That(_failure, Is.Null);
            }

            public void Dispose()
            {
                _release.Set();
                _thread.Join();
            }
        }

        private sealed class HookAdapter : IContentDirectoryAdapter
        {
            private readonly IContentDirectoryAdapter _inner;
            private readonly Action _afterBuild;
            public int Calls { get; private set; }

            public HookAdapter(IContentDirectoryAdapter inner, Action afterBuild)
            {
                _inner = inner; _afterBuild = afterBuild;
            }

            public void ValidateTarget() => _inner.ValidateTarget();

            public ContentDirectoryBuild Build(BuildContentProjectionResult projection, string identity, string workspace,
                BuildPurposeDeclaration? declaration, ContentOverlayBaseIdentity? overlayBase, string contentSet)
            {
                Calls++;
                var built = _inner.Build(projection, identity, workspace, declaration, overlayBase, contentSet);
                _afterBuild();
                return built;
            }
        }

        private static T AssertRejected<T>(BuildContentRequest request, string watched) where T : Exception
        {
            var before = Tree(watched);
            var adapter = new ContentOverlaySelectionTests.ManifestAdapter();
            var error = Assert.Throws<T>(() => new BuildContentCoordinator(adapter).Build(request))!;
            Assert.That(adapter.Calls, Is.Zero);
            Assert.That(Tree(watched), Is.EqualTo(before), "何も書かず、消さない");
            return error;
        }

        private static void AssertWorkspaceRefused(string root, string contentSet, string mark)
        {
            var before = Tree(Path.Combine(root, "work"));
            var adapter = new ContentOverlaySelectionTests.ManifestAdapter();
            var result = new BuildContentCoordinator(adapter).Build(Request(root, BuildContentMode.Full, contentSet));
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Issues.Single().Detail, Does.Contain(mark));
            Assert.That(adapter.Calls, Is.Zero);
            Assert.That(Tree(Path.Combine(root, "work")), Is.EqualTo(before));
        }

        // folder の中の全ての項目（相対 path と file の中身）。リンクは名前だけを載せ、中を辿らない。
        private static string[] Tree(string folder)
        {
            var result = new List<string>();
            void Walk(string current)
            {
                foreach (var entry in Directory.GetFileSystemEntries(current))
                {
                    var name = Path.GetRelativePath(folder, entry);
                    if (BuildOutputRoot.IsLink(entry)) result.Add(name + " (link)");
                    else if (Directory.Exists(entry)) { result.Add(name + "/"); Walk(entry); }
                    else result.Add(name + "=" + File.ReadAllText(entry));
                }
            }
            if (BuildOutputRoot.IsLink(folder)) return new[] { "(link)" };
            if (Directory.Exists(folder)) Walk(folder);
            result.Sort(StringComparer.Ordinal);
            return result.ToArray();
        }

        private string Temp()
        {
            var directory = Path.Combine(Path.GetTempPath(), "osm-outroot-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(directory);
            _directories.Add(directory);
            return directory;
        }

        // 規約の場所の空の folder か、自分の印を置いた選んだ出力先。
        private string NewRoot(Place place)
        {
            if (place == Place.Chosen)
            {
                var chosen = Path.Combine(Temp(), "out");
                MarkAs(chosen, ProjectRoot);
                return chosen;
            }
            var root = Path.GetFullPath(Path.Combine(ProjectRoot, "..", "TestResults", "bs3-fixture",
                "outroot-" + Guid.NewGuid().ToString("N").Substring(0, 8)));
            Directory.CreateDirectory(root);
            _directories.Add(root);
            return root;
        }

        // 別の project が置いた印。製品の置く操作は上の階層の印も見て拒むので、入れ子の配置を作るには file を直接書く。
        private static void MarkAs(string folder, string project) =>
            Write(MarkPath(folder), "{\"version\":1,\"projectRoot\":\"" + project.Replace("\\", "\\\\") + "\"}");

        private static void Write(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        private static string Workspace(string root, string contentSet = Set) => Path.Combine(root, "work", BuildContentCoordinator.TargetName, contentSet);

        private static string UnitWorkspace(string root, string unit) =>
            Path.Combine(root, "work", BuildContentCoordinator.TargetName + BuildContentUnits.UnitWorkspaceSuffix, Set, unit);

        private void Junction(string link, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            BuildContentFullModeTests.CreateJunction(link, target);
            _links.Add(link);
        }

        private void FileSymlink(string link, string target)
        {
            if (!Mklink("", link, target, false)) Assert.Ignore("file symlink needs Developer Mode or the symlink privilege");
            _links.Add(link);
        }

        private static bool Mklink(string option, string link, string target, bool required = true)
        {
            using var process = Process.Start(new ProcessStartInfo("cmd.exe", "/c mklink " + option + "\"" + link + "\" \"" + target + "\"")
            {
                UseShellExecute = false, CreateNoWindow = true,
            })!;
            process.WaitForExit();
            if (required) Assert.That(process.ExitCode, Is.Zero, "mklink failed");
            return process.ExitCode == 0;
        }

        private static BuildContentRequest UnitRequest(string root, BuildContentMode mode)
        {
            var topology = UnitTopology.Create();
            return UnitTopology.Request(topology, root, Set, topology.Layout(), mode);
        }

        private static BuildContentRequest Request(string root, BuildContentMode mode = BuildContentMode.Full, string contentSet = Set)
        {
            var candidate = new BuildContentCandidate("a", "one", "guid-a", new BuildProvenance("fixture", "a"));
            var plan = new BuildPlan(new BuildRequest(Array.Empty<BuildTag>()), new[] { candidate }, Array.Empty<BuildContentExclusion>());
            var snapshot = new BuildMaterializationSnapshot(new[] { candidate }, new Dictionary<string, IReadOnlyList<BuildTag>>(),
                Array.Empty<BuildContentRequirement>(),
                new[] { new BuildDependencySnapshot("guid-a", "Assets/A.prefab", new[] { new BuildDependencyEntry("guid-a", "Assets/A.prefab") }) });
            return new BuildContentRequest(plan, snapshot, contentSet, root, null, null, mode);
        }

        // 再利用の記録まで書く上書き（計画から作る build）。閉包の file は、coordinator が disk の中身を hash するので、
        // Unity が import しない folder（名前が ~ で終わる）に実際に書く。
        private BuildContentRequest OverlayRequest(string root, string contentSet = OverlayPlanWorld.OverlaySet)
        {
            if (_sources.Length == 0)
            {
                _sources = "Assets/BuildOutputRootTests-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "~";
                _directories.Add(Path.Combine(ProjectRoot, _sources));
            }
            string scene = _sources + "/A.unity", texture = _sources + "/T.png";
            var world = new OverlayPlanWorld { Mirror = true };
            world.Put(texture);
            world.Put(scene);
            var a = world.Root("A", "Full", scene, texture);
            var published = world.Publish(new[] { a });
            world.Edit(texture, "v2");
            var (plan, snapshot) = world.Select(new[] { a });
            return new BuildContentRequest(ContentOverlayPlanner.Plan(published.Bytes, published.Digest, OverlayPlanWorld.ContentSet,
                OverlayPlanWorld.Revision, BuildContentCoordinator.TargetName,
                ContentOverlayPlanner.Input(plan, snapshot, Array.Empty<string>(), contentSet, root, null, null), world.Local));
        }
    }
}
