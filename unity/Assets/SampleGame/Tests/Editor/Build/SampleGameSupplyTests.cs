#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 本番の 6 宣言と実 SceneResourceMap での供給の選択（AC4。期待値は計画の表から書く）と、1 つの Play の中で供給の名前を使う所が
    /// 全て同じ共有ビルドを指すこと（AC8）。content の build は行わない。
    /// </summary>
    public sealed class SampleGameSupplyTests
    {
        private string _root = "";
        private string _savedRecord = "";
        private string? _savedPurpose;
        private string? _savedRoute;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-sup", Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_root);
            _savedRecord = SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty);
            _savedPurpose = EditorUserSettings.GetConfigValue(PlayEntrySettings.RunPurposeKey);
            _savedRoute = EditorUserSettings.GetConfigValue(PlayEntrySettings.RouteKey);
            SessionState.EraseString(PlayEntryRecord.SessionKey);
        }

        [TearDown]
        public void TearDown()
        {
            if (_savedRecord.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
            else SessionState.SetString(PlayEntryRecord.SessionKey, _savedRecord);
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, _savedPurpose);
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, _savedRoute);
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        // 共有ビルドの一覧だけを替えた本番の登録。pin の file は無い path を渡す。
        private string Supply(BuildPurposeDeclaration sharedBuild, BuildPurposeDeclaration runPurpose)
        {
            var definition = SampleGamePlayHost.Definition();
            definition.SharedBuilds = new[] { sharedBuild.Name };
            var choice = SharedBuildChoice.Choose(PlayHostFixture.Host(definition), runPurpose.Name, PlayEntryRoute.BuiltWithLocalEdits, Path.Combine(_root, "no-pin.json"));
            Assert.That(choice.Notes, Is.Empty);
            return choice.Supply;
        }

        // ═══ AC4 ═══

        [Test]
        public void SharedBuildContainingEveryRoot_IsChosen()
        {
            Assert.That(Supply(SampleGameBuildPurposes.AllFull, SampleGameBuildPurposes.SpringFull), Is.EqualTo("all-full"));
            Assert.That(Supply(SampleGameBuildPurposes.SpringFullWhitebox, SampleGameBuildPurposes.SpringFull), Is.EqualTo("spring-full-whitebox"));
            Assert.That(Supply(SampleGameBuildPurposes.SpringFullWhitebox, SampleGameBuildPurposes.SpringWhitebox), Is.EqualTo("spring-full-whitebox"));
            Assert.That(Supply(SampleGameBuildPurposes.Bs4SpringFull, SampleGameBuildPurposes.SpringFull), Is.EqualTo("bs4-spring-full"));
        }

        [Test]
        public void SharedBuildMissingSeasons_IsNotChosen() =>
            Assert.That(Supply(SampleGameBuildPurposes.SpringFull, SampleGameBuildPurposes.AllFull), Is.EqualTo("all-full"));

        [Test]
        public void AllFull_IsNotChosenFor_SpringWhitebox() =>
            Assert.That(Supply(SampleGameBuildPurposes.AllFull, SampleGameBuildPurposes.SpringWhitebox), Is.EqualTo("spring-whitebox"));

        [Test]
        public void SpringFull_IsNotChosenFor_SpringPlannerWhitebox() =>
            Assert.That(Supply(SampleGameBuildPurposes.SpringFull, SampleGameBuildPurposes.SpringPlannerWhitebox), Is.EqualTo("spring-planner-whitebox"));

        [Test]
        public void ProductHost_PublishesOnlyAllFull() =>
            Assert.That(PlayHostAccess.Default.Read().Require().SharedBuilds, Is.EqualTo(new[] { "all-full" }));

        // ═══ AC8: 取得・押下・上書きの base・回収・起動の根 ═══

        [Test]
        public async Task OnePlay_UsesTheSameSharedBuild_ForAcquirePressOverlayReclaimAndLaunchRoot()
        {
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False, "前の test の取得が残っている");
            // 押下と回収は checkout の pin の file を読む。利用目的の pin がある checkout では同名が正しい答えなので、この場面にならない。
            Assume.That(ContentPinFile.Read(ContentPinFile.DefaultPath, "spring-full", VerifyPlayLauncher.Target).Pin, Is.Null);
            (string Purpose, string Supply)? overlayNames = null;
            ContentInstallResult? overlayBase = null;
            var definition = SampleGamePlayHost.Definition();
            definition.OverlayPorts = (declaration, install, _, contentSet, _) =>
            {
                overlayBase = install;
                Assert.That((declaration.Name, contentSet), Is.EqualTo(("spring-full", SampleGameContentBuild.OverlayContentSetOf(declaration))),
                    "手元の選択と上書きの contentSet は利用目的の名前");
                PlayEntryOverlayPorts ports = null!;
                ports = new PlayEntryOverlayPorts
                {
                    Prepare = () => { },
                    Plan = () => { overlayNames = ports.AliasedSupply; return new PlayEntryOverlayPlanSummary(PlayEntryOverlayPlanState.NotRequired, 0, Array.Empty<PlayEntryUnbuildableRoot>()); },
                    AcknowledgeAndReuse = () => null,
                    AcknowledgeAndBuild = () => throw new InvalidOperationException("the overlay must not be built"),
                };
                return ports;
            };
            var host = PlayHostFixture.Host(definition);
            PlayEntrySettings.SetRunPurpose(host, "spring-full");
            PlayEntrySettings.Route = PlayEntryRoute.BuiltWithLocalEdits;

            // 押下。
            var pressed = PlayEntryInterceptor.SelectionOf(host, null);
            Assert.That((pressed.Declaration, pressed.Supply), Is.EqualTo(("spring-full", "all-full")));
            // 回収。
            Assert.That(ContentRetentionHost.ProductInputs(host).ContentSet, Is.EqualTo(pressed.Supply));
            // 取得（窓のボタンと同じく保存した選択で選ぶ）。要求・結果・合流の key が供給の名前になる。
            var settings = ContentAcquireLauncher.ChooseSupply(new ContentAcquireSettings(Path.Combine(_root, "cache"), 1024 * 1024, "spring-full",
                Path.Combine(_root, "origin"), "", ContentOriginSettings.Origins(Path.Combine(_root, "origin"), ""), Path.Combine(_root, "selection.json"),
                Array.Empty<string>(), Path.Combine(_root, "no-pin.json"), host));
            ContentAcquisitionRequest? requested = null;
            var started = ContentAcquireLauncher.Start(new ContentAcquirePorts(() => null, () => settings, () => DateTime.UtcNow, _ => { },
                ContentAcquireLauncherTests.Unheld((request, _, _, _, _) =>
                {
                    requested = request;
                    return Task.FromResult(new ContentAcquisitionResult(ContentAcquisitionState.NotFound, "fixture", null, null, null, null, null, null,
                        Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(), Array.Empty<string>()));
                }), null), ContentAcquireTriggers.PlayEntry);
            Assert.That(started.Kind, Is.EqualTo(ContentAcquireStartKind.Started), started.Reason);
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.TryGetOutcome(started.OperationId, out var outcome), Is.True);
            Assert.That((requested!.ContentSet, outcome.contentSet, outcome.keyRunPurpose, outcome.runPurpose),
                Is.EqualTo((pressed.Supply, pressed.Supply, pressed.Supply, "spring-full")));

            // 候補と上書きの base。
            var cache = Path.Combine(_root, "cache");
            await PlayEntryCandidatesTests.InstallInto(_root, cache, "rev-shared", "all-full", contentSet: "all-full");
            var selected = PlayEntryCandidates.Select(cache, host.Find(pressed.Supply), VerifyPlayLauncher.Target, host.FirstSceneOf, runPurpose: host.Find(pressed.Declaration));
            Assert.That(selected.Candidate, Is.Not.Null, selected.Failure);
            var facts = new PlayEntryFacts
            {
                Host = host, Selection = pressed, RunPurpose = pressed.Declaration, Supply = pressed.Supply, Route = pressed.Route, Candidate = selected.Candidate,
            };
            var overlay = PlayEntryInterceptor.RunOverlay(facts);
            Assert.That(overlayBase!.ContentSet, Is.EqualTo(pressed.Supply));
            Assert.That(overlayNames, Is.EqualTo(((string, string)?)("spring-full", pressed.Supply)));

            // 起動の根。
            PlayEntryRecord.BeginPlanned(facts, new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.LocalEditsRoute, "fixture", "directory",
                revision: "rev-shared").WithOverlay(overlay));
            PlayEntryRecord.MarkEnteredPlay(100);
            Assert.That(PlayEntryRecord.StopObserving()!.ContentSet, Is.EqualTo(pressed.Supply));
        }

        // ═══ AC7 の反例: 一覧に広い共有ビルドだけを書いても、経路 Built は install 済みの同名を使う ═══

        [Test]
        public async Task BuiltRoute_StillPlaysTheInstalledSameNameBuild_WhenOnlyAWiderBuildIsListed()
        {
            var host = PlayHostAccess.Default.Read().Require();
            PlayEntrySettings.SetRunPurpose(host, "spring-full");
            PlayEntrySettings.Route = PlayEntryRoute.Built;
            var selection = PlayEntryInterceptor.SelectionOf(host, null);
            Assert.That(selection.Supply, Is.EqualTo("spring-full"));
            var cache = Path.Combine(_root, "cache");
            await PlayEntryCandidatesTests.InstallInto(_root, cache, "rev-same");
            var selected = PlayEntryCandidates.Select(cache, host.Find(selection.Supply), VerifyPlayLauncher.Target, host.FirstSceneOf,
                runPurpose: host.Find(selection.Declaration));
            var plan = PlayEntryDecision.Decide(new PlayEntryFacts
            {
                Host = host, RunPurpose = "spring-full", Supply = selection.Supply, Route = PlayEntryRoute.Built, Candidate = selected.Candidate,
                CandidateFailure = selected.Failure,
            });
            Assert.That((plan.Action, plan.Rule, plan.Revision), Is.EqualTo((PlayEntryAction.Intervene, PlayEntryRule.BuiltRoute, "rev-same")), plan.Reason);

            var missing = PlayEntryDecision.Decide(new PlayEntryFacts
                { Host = host, RunPurpose = "spring-full", Supply = "spring-full", Route = PlayEntryRoute.Built });
            Assert.That(missing.Rule, Is.EqualTo(PlayEntryRule.NoVerifiedCandidate));
            Assert.That(missing.Reason, Does.Contain("Built + local edits").And.Contain("all-full"));
        }
    }
}
