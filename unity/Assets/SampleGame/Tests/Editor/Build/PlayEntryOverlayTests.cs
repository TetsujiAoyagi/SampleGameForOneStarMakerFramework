#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Editor.ContentOverlay;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 入口の上書きの段の規則（受け入れ条件 AC4 の (b)〜(f)・(h)〜(j)・(m)〜(o)）。port を fake にする。
    /// Framework の計画を作るのは、計画の分類から入口の拒否までを 1 本で見る test だけ（<see cref="Planned"/>）。
    /// </summary>
    public sealed class PlayEntryOverlayTests
    {
        private readonly List<string> _calls = new();
        private double _clock;

        private PlayEntryOverlayPorts Ports(PlayEntryOverlayPlanSummary plan, PlayEntryOverlayArtifact? reuse = null, PlayEntryOverlayArtifact? build = null,
            Action? planThrows = null, Action? reuseThrows = null)
        {
            _calls.Clear();
            _clock = 0;
            return new PlayEntryOverlayPorts
            {
                // 段ごとに時計を進め、所要がどの段の間かを確かめる。
                Now = () => _clock,
                Prepare = () => { _calls.Add("Prepare"); _clock += 1; },
                Plan = () => { _calls.Add("Plan"); _clock += 2; planThrows?.Invoke(); return plan; },
                AcknowledgeAndReuse = () => { _calls.Add("Reuse"); _clock += 3; reuseThrows?.Invoke(); return reuse; },
                AcknowledgeAndBuild = () => { _calls.Add("Build"); _clock += 4; return build ?? Built("built-1"); },
            };
        }

        private static PlayEntryOverlayArtifact Built(string identity, string? recordFailure = null) =>
            new(true, identity, @"D:\artifacts\bs2b\content\" + identity, "", recordFailure);

        private static PlayEntryUnbuildableRoot Root(string key, string reason) => new(key, "Scene", "Full", reason);

        private static PlayEntryOverlayPlanSummary Plan(PlayEntryOverlayPlanState state, int roots = 0, params PlayEntryUnbuildableRoot[] unbuildable) =>
            new(state, roots, unbuildable);

        private static string Env(PlayEntryOverlayResult result, string key) =>
            result.Environment.Single(x => x.Key == PurposeLaunchSettings.EnvironmentName(key)).Value;

        [Test]
        public void NotRequired_BuildsNothing_AndPlacesNoKey()
        {
            var result = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.NotRequired)));
            Assert.That(_calls, Is.EqualTo(new[] { "Prepare", "Plan" }));
            Assert.That(result.State, Is.EqualTo(PlayEntryOverlayState.NotRequired));
            Assert.That(result.Environment, Is.Empty);
            Assert.That(result.RegistersOverlay, Is.False);
        }

        [Test]
        public void BuildRequired_Reusable_BuildsNothing_AndPlacesThePreviousArtifact()
        {
            var result = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.BuildRequired, 2), reuse: Built("previous")));
            Assert.That(_calls, Is.EqualTo(new[] { "Prepare", "Plan", "Reuse" }));
            Assert.That(result.State, Is.EqualTo(PlayEntryOverlayState.Reused));
            Assert.That(Env(result, ContentOverlayPlayConfig.OverlayIdentityKey), Is.EqualTo("previous"));
            Assert.That(Env(result, ContentOverlayPlayConfig.OverlayPathKey), Does.EndWith("previous"));
            Assert.That(result.OverlayRootCount, Is.EqualTo(2));
        }

        [Test]
        public void BuildRequired_NotReusable_BuildsOnce_AndPlacesThisArtifact()
        {
            var result = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.BuildRequired, 1), reuse: null, build: Built("now")));
            Assert.That(_calls, Is.EqualTo(new[] { "Prepare", "Plan", "Reuse", "Build" }));
            Assert.That(result.State, Is.EqualTo(PlayEntryOverlayState.Built));
            Assert.That(Env(result, ContentOverlayPlayConfig.OverlayIdentityKey), Is.EqualTo("now"));
            Assert.That(result.BuildSeconds, Is.EqualTo(4));
        }

        [Test]
        public void UnbuildableOnly_BuildsNothing_PlacesNoKey_AndShowsTheRoots()
        {
            var result = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.UnbuildableOnly, 0, Root("B", "SourceAbsent"))));
            Assert.That(_calls, Is.EqualTo(new[] { "Prepare", "Plan" }));
            Assert.That(result.State, Is.EqualTo(PlayEntryOverlayState.UnbuildableOnly));
            Assert.That(result.Environment, Is.Empty);
            var warnings = PlayEntryOverlay.Warnings(result);
            Assert.That(warnings.Single(), Does.Contain("B (Scene, Full, SourceAbsent)"));
        }

        [Test]
        public void BuildRequiredWithUnbuildableRoots_ShowsThisPlansSet_EvenWhenReused()
        {
            // 前回の build の時は 1 つ、今回は 2 つ。示すのは今回の計画の 2 つ（再利用した preflight ではない）。
            var plan = Plan(PlayEntryOverlayPlanState.BuildRequired, 1, Root("B", "SourceAbsent"), Root("D", "SourceAbsent"));
            var result = PlayEntryOverlay.Run(Ports(plan, reuse: Built("previous")));
            Assert.That(result.State, Is.EqualTo(PlayEntryOverlayState.Reused));
            Assert.That(result.Unbuildable.Select(x => x.LogicalKey), Is.EqualTo(new[] { "B", "D" }));
            Assert.That(PlayEntryOverlay.Warnings(result).Single(), Does.Contain("(2)"));
        }

        [Test]
        public void BuildFailure_Throws_WithTheIssue()
        {
            var failed = new PlayEntryOverlayArtifact(false, "x", "", "SourceChangedDuringBuild Assets/M.mat: 1 source file(s) changed", null);
            var ex = Assert.Throws<PlayEntryOverlayException>(() => PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.BuildRequired, 1), build: failed)));
            Assert.That(ex!.Message, Does.Contain("SourceChangedDuringBuild").And.Contain("Assets/M.mat"));
        }

        [Test]
        public void PlanOrReuseCheckFailure_Throws_WithoutAShortcutResult()
        {
            Assert.Throws<InvalidOperationException>(() =>
                PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.NotRequired), planThrows: () => throw new InvalidOperationException("plan"))));
            Assert.Throws<InvalidOperationException>(() =>
                PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.BuildRequired, 1), reuseThrows: () => throw new InvalidOperationException("reuse"))));
            Assert.That(_calls, Does.Not.Contain("Build"), "再利用の確かめが失敗した時に build へ逃げない");
        }

        [Test]
        public void ReuseRecordFailure_IsSuccessful_AndShown()
        {
            var result = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.BuildRequired, 1), build: Built("now", "record locked")));
            Assert.That(result.State, Is.EqualTo(PlayEntryOverlayState.Built));
            Assert.That(result.ReuseRecordFailure, Is.EqualTo("record locked"));
            Assert.That(PlayEntryOverlay.Warnings(result).Single(), Does.Contain("record locked"));
        }

        [Test]
        public void Durations_AreSeparate_AndStagesNotRunAreNotZero()
        {
            var reused = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.BuildRequired, 1), reuse: Built("previous")));
            Assert.That(reused.PrepareSeconds, Is.EqualTo(1));
            Assert.That(reused.PlanSeconds, Is.EqualTo(2));
            Assert.That(reused.ReuseCheckSeconds, Is.EqualTo(3));
            Assert.That(reused.BuildSeconds, Is.Null);
            Assert.That(PlayEntryOverlay.FormatSeconds(reused.BuildSeconds), Is.EqualTo(PlayEntryOverlay.NotRun));
            var none = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.NotRequired)));
            Assert.That(none.ReuseCheckSeconds, Is.Null);
            Assert.That(PlayEntryOverlay.FormatSeconds(0), Is.EqualTo("0.000"));
        }

        [Test]
        public void UnbuildableReasons_FallIntoThreeGroups_AndNotInBaseIsNotShownAsBaseVersion()
        {
            var reasons = new[] { "SourceAbsent", "NotInLocalSelection", "NotInBase", "RecordMissing", "RecordUnsupported", "RecordInvalid" };
            var plan = Plan(PlayEntryOverlayPlanState.BuildRequired, 1, reasons.Select(x => Root("R-" + x, x)).ToArray());
            var result = PlayEntryOverlay.Run(Ports(plan, reuse: Built("previous")));
            Assert.That(result.State, Is.EqualTo(PlayEntryOverlayState.Reused), "NotInBase があっても Play に入る");
            var groups = result.Unbuildable.ToDictionary(x => x.Reason, x => x.Group);
            Assert.That(groups["SourceAbsent"], Is.EqualTo(PlayEntryUnbuildableGroup.LoadsFromBase));
            Assert.That(groups["NotInLocalSelection"], Is.EqualTo(PlayEntryUnbuildableGroup.LoadsFromBase));
            Assert.That(groups["NotInBase"], Is.EqualTo(PlayEntryUnbuildableGroup.FailsOnRequest));
            Assert.That(groups["RecordMissing"], Is.EqualTo(PlayEntryUnbuildableGroup.Undetermined));
            Assert.That(groups["RecordUnsupported"], Is.EqualTo(PlayEntryUnbuildableGroup.Undetermined));
            Assert.That(groups["RecordInvalid"], Is.EqualTo(PlayEntryUnbuildableGroup.Undetermined));
            var warnings = PlayEntryOverlay.Warnings(result);
            Assert.That(warnings.Count, Is.EqualTo(3));
            var baseLine = warnings.Single(x => x.StartsWith(PlayEntryOverlay.GroupMessage(PlayEntryUnbuildableGroup.LoadsFromBase), StringComparison.Ordinal));
            Assert.That(baseLine, Does.Not.Contain("R-NotInBase"));
            var failLine = warnings.Single(x => x.StartsWith(PlayEntryOverlay.GroupMessage(PlayEntryUnbuildableGroup.FailsOnRequest), StringComparison.Ordinal));
            Assert.That(failLine, Does.Contain("R-NotInBase"));
        }

        [Test]
        public void GroupMessages_NameBothCausesForBaseVersion_AndAllThreeOutcomesForUndetermined()
        {
            // 手元に無い file の原因を部分 checkout だけにしない（pin した base が checkout より新しい場合もある）。
            var loadsFromBase = PlayEntryOverlay.GroupMessage(PlayEntryUnbuildableGroup.LoadsFromBase);
            Assert.That(loadsFromBase, Does.Contain("not checked out"));
            Assert.That(loadsFromBase, Does.Contain("newer than your checkout"));
            Assert.That(loadsFromBase, Does.Contain("load the base version"));
            // 記録の無い base の組は、base の版、上書きの版（Full への fallback を含む）、要求の失敗の 3 つの可能性を、どれとも断定せずに言う。
            var undetermined = PlayEntryOverlay.GroupMessage(PlayEntryUnbuildableGroup.Undetermined);
            Assert.That(undetermined, Does.Contain("may load the base version"));
            Assert.That(undetermined, Does.Contain("the overlay version (including Full fallback)"));
            Assert.That(undetermined, Does.Contain("or fail when requested"));
            Assert.That(undetermined, Does.Not.Contain("roots in the base load the base version"), "base にある root でも上書きの Full を先に引きうる");
        }

        [Test]
        public void ConsoleLine_CutsTheRootList_AndSaysHowManyAreLeft()
        {
            var roots = Enumerable.Range(0, PlayEntryOverlay.ConsoleRootLimit + 3).Select(i => Root("R" + i, "SourceAbsent")).ToArray();
            var result = PlayEntryOverlay.Run(Ports(Plan(PlayEntryOverlayPlanState.UnbuildableOnly, 0, roots)));
            var line = PlayEntryOverlay.Warnings(result).Single();
            Assert.That(line, Does.Contain("+3 more"));
            Assert.That(line, Does.Contain("R0 ").And.Not.Contain("R" + (PlayEntryOverlay.ConsoleRootLimit + 2) + " "));
        }

        // ─── 別名の共有ビルドを base にする時 ───

        private PlayEntryOverlayPorts AliasedPorts(PlayEntryOverlayPlanSummary plan)
        {
            var ports = Ports(plan);
            ports.AliasedSupply = ("narrow", "wide");
            return ports;
        }

        private PlayRefusal Refused(PlayEntryOverlayPlanSummary plan)
        {
            var ports = AliasedPorts(plan);
            var error = Assert.Catch(() => PlayEntryOverlay.Run(ports));
            Assert.That(_calls, Is.EqualTo(new[] { "Prepare", "Plan" }), "再利用の確かめと build の前に止まる");
            var refusal = PlayRefusal.FromException(error!);
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.SharedBuildUnusable));
            Assert.That(refusal!.Reason, Does.Contain("narrow").And.Contain("wide"));
            return refusal;
        }

        [TestCase(PlayEntryOverlayPlanState.UnbuildableOnly)]
        [TestCase(PlayEntryOverlayPlanState.BuildRequired)]
        public void AliasedBase_MissingWhiteboxWithBaseFull_RefusesBeforePlay(object stateValue)
        {
            // 範囲の中の Cell の Whitebox が base にも手元にも無い。base に同じ key の Full があると要求は失敗せずに Full が載るので、続けない。
            // 理由は test で作らず、base の閉包の記録と手元の選択から計画に出させる（条件を評価する処理を通す）。
            var state = (PlayEntryOverlayPlanState)stateValue;
            var edited = state == PlayEntryOverlayPlanState.BuildRequired;
            var plan = Planned(edited, CellFull, Kept, Other);
            Assert.That(plan.State, Is.EqualTo(state));
            Assert.That(Reasons(plan), Is.EquivalentTo(new[] { "Cell/Whitebox:NotInBase", "Kept/Full:SourceAbsent" }));
            Assert.That(plan.AliasedBaseProblems, Is.Empty, "記録の状態と、base に残る主値の表現は、止める理由になっていない");
            Assert.That(Refused(plan).Reason, Does.Contain("'Cell' (Scene, Whitebox)").And.Not.Contain("Kept"));

            Assert.That(PlayEntryOverlay.Run(Ports(plan)).Unbuildable.Count, Is.EqualTo(2), "同名の base は今までどおり通知して続ける");

            // 対照: 違いは base が Cell の Whitebox も持つ事だけ。手元に source が無いだけの root になり、別名の base でも通知して続ける。
            var supplied = Planned(edited, CellFull, CellWhitebox, Kept, Other);
            Assert.That(Reasons(supplied), Is.EquivalentTo(new[] { "Cell/Whitebox:SourceAbsent", "Kept/Full:SourceAbsent" }));
            var continued = PlayEntryOverlay.Run(AliasedPorts(supplied));
            Assert.That(continued.State, Is.EqualTo(edited ? PlayEntryOverlayState.Built : PlayEntryOverlayState.UnbuildableOnly));
            Assert.That(continued.Unbuildable.Count, Is.EqualTo(2));
        }

        [TestCase(PlayEntryOverlayPlanState.NotRequired)]
        [TestCase(PlayEntryOverlayPlanState.BuildRequired)]
        public void AliasedBase_UnusableReasons_RefuseBeforePlay(object stateValue)
        {
            var state = (PlayEntryOverlayPlanState)stateValue;
            var plan = new PlayEntryOverlayPlanSummary(state, state == PlayEntryOverlayPlanState.BuildRequired ? 1 : 0, Array.Empty<PlayEntryUnbuildableRoot>(),
                aliasedBaseProblems: new[] { "fixture reason" });
            Assert.That(Refused(plan).Reason, Does.Contain("fixture reason"));
            Assert.That(() => PlayEntryOverlay.Run(Ports(plan)), Throws.Nothing, "同名の base では見ない");
        }

        [Test]
        public void AliasedBase_OutOfScopeEdits_AreReportedAsOutOfScope()
        {
            var outside = Enumerable.Range(0, PlayEntryOverlay.ConsoleRootLimit + 2).Select(i => Root("Outside" + i, "NotInLocalSelection")).ToArray();
            var plan = Plan(PlayEntryOverlayPlanState.BuildRequired, 1, outside.Append(Root("Kept", "SourceAbsent")).ToArray());
            var result = PlayEntryOverlay.Run(AliasedPorts(plan));
            Assert.That(result.Unbuildable.Count, Is.EqualTo(outside.Length + 1));
            var warnings = PlayEntryOverlay.Warnings(result);
            Assert.That(warnings.Count, Is.EqualTo(2));
            Assert.That(warnings[0], Does.StartWith(outside.Length + " root(s)").And.Contain("outside the selected scope").And.Contain("Outside0").And.Contain("+2 more"));
            Assert.That(warnings[0], Does.Not.Contain("not checked out").And.Not.Contain("newer than your checkout"), "範囲の外を file の欠けのせいにしない");
            Assert.That(warnings[1], Does.Contain("Kept").And.Not.Contain("Outside"));

            var sameName = PlayEntryOverlay.Warnings(PlayEntryOverlay.Run(Ports(plan)));
            Assert.That(sameName.Single(), Does.Contain("(" + (outside.Length + 1) + ")").And.Not.Contain("outside the selected scope"));
        }

        [Test]
        public void SuppliedSceneKeys_AreTheCopiedScenesInTheSceneResourceMap()
        {
            var keys = PlayEntryOverlay.SuppliedSceneKeys(new[] { "Title", "Scratch", "Title", "OutGameScene" },
                new HashSet<string>(new[] { "Title", "OutGameScene", "HomeScene" }, StringComparer.Ordinal));
            Assert.That(keys, Is.EqualTo(new[] { "OutGameScene", "Title" }));
        }

        // ─── 計画を実際に作る test の入力 ───

        private static readonly (string Key, string Representation) CellFull = ("Cell", "Full"), CellWhitebox = ("Cell", "Whitebox"),
            Kept = ("Kept", "Full"), Other = ("Other", "Full");

        private static string[] Reasons(PlayEntryOverlayPlanSummary plan) =>
            plan.Unbuildable.Select(x => x.LogicalKey + "/" + x.Representation + ":" + x.Reason).ToArray();

        /// <summary>
        /// <paramref name="baseRoots"/> の閉包の記録を持つ base と、Whitebox を主値にする手元の選択から計画を作り、製品の変換
        /// （<see cref="PlayOverlayPreparation"/> の Plan の port）で要約にする。手元の選択は Cell の Whitebox・Kept・Other の 3 つで、
        /// Cell の Whitebox と Kept は手元に file が無い。その 2 つが base で参照する Shared は手元で編集してある（base にある root は、file が
        /// 無いだけでは計画の結果に現れず、編集が当たると SourceAbsent になる）。Other は <paramref name="edited"/> の時だけ base と中身が違う。
        /// </summary>
        /// <remarks>変換の port は準備の後にしか呼べないので、準備は製品の宣言で行い、計画へ渡す選択と手元の file だけをここの物に替える。</remarks>
        private static PlayEntryOverlayPlanSummary Planned(bool edited, params (string Key, string Representation)[] baseRoots)
        {
            var manifest = BaseManifest(baseRoots);
            var (plan, snapshot) = LocalSelection();
            var local = new LocalFiles(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [SharedPath] = "edited",
                [PathOf(CellFull)] = BaseContent,
                [PathOf(Other)] = edited ? "edited" : BaseContent,
            });
            var ports = PlayOverlayPreparation.Create(PlayHostAccess.Default.Read().Require(), SampleGameBuildPurposes.SpringWhitebox, manifest,
                Array.Empty<string>(), "overlay-set", () => 0, (bytes, _, _, supplied, overlaySet, artifactsRoot, declaration, requirements) =>
                    ContentOverlayPlanner.Plan(bytes, Sha256(bytes), "wide", "base-revision", BuildContentCoordinator.TargetName,
                        ContentOverlayPlanner.Input(plan, snapshot, supplied, overlaySet, artifactsRoot, declaration, requirements), local));
            ports.Prepare();
            return ports.Plan();
        }

        private const string BaseContent = "base";
        private const string SharedPath = "Assets/Fixture/Shared.png";
        private static string PathOf((string Key, string Representation) root) => "Assets/Fixture/" + root.Key + "-" + root.Representation + ".unity";
        private static string GuidOf((string Key, string Representation) root) => GuidOf(PathOf(root));
        private static string GuidOf(string path) => ContentSourceHashes.Sha256Text(path).Substring(0, 32);
        private static string Sha256(byte[] bytes) => ContentSourceHashes.Sha256Text(System.Text.Encoding.UTF8.GetString(bytes));

        // root の閉包は自分の file と、Cell の Whitebox と Kept だけが参照する Shared。
        private static byte[] BaseManifest(IReadOnlyCollection<(string Key, string Representation)> roots)
        {
            static IEnumerable<string> Paths((string Key, string Representation) x) =>
                x == CellWhitebox || x == Kept ? new[] { PathOf(x), SharedPath } : new[] { PathOf(x) };

            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = "wide", revision = "base-revision", target = BuildContentCoordinator.TargetName,
                unityVersion = UnityEngine.Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "content.bin", size = 1, sha256 = new string('0', 64) } },
                sourceFiles = roots.SelectMany(Paths).Distinct().SelectMany(x => new[] { x, x + ContentSourceHashes.MetaSuffix })
                    .Select(x => new ContentSourceFile { path = x, sha256 = ContentSourceHashes.Sha256Text(BaseContent) })
                    .OrderBy(x => x.path, StringComparer.Ordinal).ToArray(),
                index = new ContentTransportIndex
                {
                    version = 1,
                    entries = roots.Select(x => new ContentTransportIndexEntry { logicalKey = x.Key, kind = "Scene", representation = x.Representation }).ToArray(),
                },
                sourceClosure = ContentSourceClosureRecord.Create(roots.Select(x => new ContentSourceClosureRootRecord(x.Key, "Scene", x.Representation,
                    GuidOf(x), Paths(x).Select(path => new BuildDependencyEntry(GuidOf(path), path))))),
            };
            return System.Text.Encoding.UTF8.GetBytes(UnityEngine.JsonUtility.ToJson(manifest));
        }

        // Cell は Whitebox を選んで Full を外す。file の無い root は、欠けを許す materialize と同じく閉包の代わりに欠けの記録を持つ。
        private static (BuildPlan Plan, BuildMaterializationSnapshot Snapshot) LocalSelection()
        {
            static BuildContentCandidate Candidate((string Key, string Representation) x) =>
                new(x.Key + "/" + x.Representation, x.Key, GuidOf(x), new BuildProvenance("fixture", x.Key));
            static BuildDependencySnapshot Closure((string Key, string Representation) x) =>
                new(GuidOf(x), PathOf(x), new[] { new BuildDependencyEntry(GuidOf(x), PathOf(x)) });
            static BuildMaterializationAbsence Absence((string Key, string Representation) x) =>
                new(x.Key + "/" + x.Representation, x.Key, GuidOf(x), PathOf(x), BuildMaterializationAbsenceReason.RootFileMissing, new[] { PathOf(x) });

            var selected = new[] { CellWhitebox, Kept, Other };
            var tags = selected.Append(CellFull).ToDictionary(x => x.Key + "/" + x.Representation,
                x => (IReadOnlyList<BuildTag>)new[] { new BuildTag(BuildRepresentationSelection.Dimension, x.Representation) }, StringComparer.Ordinal);
            var snapshot = new BuildMaterializationSnapshot(selected.Append(CellFull).Select(Candidate).ToArray(), tags, Array.Empty<BuildContentRequirement>(),
                new[] { Closure(CellFull), Closure(Other) }, Array.Empty<BuildGraphNode>(), new[] { Absence(CellWhitebox), Absence(Kept) });
            var plan = new BuildPlan(new BuildRequest(Array.Empty<BuildTag>()), selected.Select(Candidate).ToArray(), new[]
            {
                new BuildContentExclusion(Candidate(CellFull), BuildExclusionReasonCode.RepresentationNotPreferred,
                    BuildRepresentationSelection.Dimension, CellFull.Representation),
            });
            return (plan, snapshot);
        }

        /// <summary>手元の file（path と中身）。<c>.meta</c> は base と同じ中身で、file と一緒に在る。</summary>
        private sealed class LocalFiles : IContentOverlayLocalSource
        {
            private readonly Dictionary<string, string> _contents;
            internal LocalFiles(Dictionary<string, string> contents) => _contents = contents;

            public string? ResolveGuid(string guid) =>
                _contents.Keys.FirstOrDefault(x => GuidOf(x) == guid);

            public string? Sha256(string path)
            {
                var isMeta = path.EndsWith(ContentSourceHashes.MetaSuffix, StringComparison.Ordinal);
                var file = isMeta ? path.Substring(0, path.Length - ContentSourceHashes.MetaSuffix.Length) : path;
                return _contents.TryGetValue(file, out var content) ? ContentSourceHashes.Sha256Text(isMeta ? BaseContent : content) : null;
            }
        }
    }
}
