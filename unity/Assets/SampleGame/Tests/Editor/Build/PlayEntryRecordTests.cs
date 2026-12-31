#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>policy と record の分離、起動の失敗の観測、RunPurpose と経路の永続。時刻は引数で注入する。</summary>
    public sealed class PlayEntryRecordTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void WiredLineIsReadIntoTheRecord(bool withOverlay)
        {
            // The real formatter only reads identity fields. Supply those fields without loading native content.
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            const string contentSet = "example";
            const string revision = "wired-revision";
            const string target = "StandaloneWindows64-Player";
            var digest = new string('a', 64);
            var index = (ContentRevisionIndex)Activator.CreateInstance(typeof(ContentRevisionIndex), fields, null,
                new object?[] { ContentRevisionIndexFailure.None, "", new ContentRevisionIndexFile
                    { contentSet = contentSet, revision = revision, target = target },
                    Array.Empty<ContentRevisionIndexUnit>(), null, digest }, null)!;
            var units = new VerifiedRevisionUnits("", "", index, Array.Empty<string>(), Array.Empty<VerifiedInstalledRevision>());
            var session = (ContentDirectorySession)FormatterServices.GetUninitializedObject(typeof(ContentDirectorySession));
            typeof(ContentDirectorySession).GetField("_verifiedUnits", fields)!.SetValue(session, units);
            var unitsProvider = new RegisteredUnitsProvider(session);
            var overlay = withOverlay
                ? (RegisteredDirectoryProvider)FormatterServices.GetUninitializedObject(typeof(RegisteredDirectoryProvider)) : null;
            if (overlay != null)
                typeof(RegisteredDirectoryProvider).GetField("<Id>k__BackingField", fields)!.SetValue(overlay, RegisteredDirectoryProvider.OverlayId);
            var route = (RegisteredDirectoryRoute)Activator.CreateInstance(typeof(RegisteredDirectoryRoute), fields, null,
                new object?[] { null, overlay, unitsProvider, null, null, null }, null)!;
            var line = AbstractApplicationInitializer.FormatWired(route);

            PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built),
                new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.BuiltRoute, "fixture", "directory", revision: "planned"));
            PlayEntryRecord.ObserveLog(line, LogType.Log, 1);
            var wired = Current.record.wired;
            Assert.That(wired.provider, Is.EqualTo(unitsProvider.Id));
            Assert.That(wired.contentSet, Is.EqualTo(contentSet));
            Assert.That(wired.revision, Is.EqualTo(revision));
            Assert.That(wired.manifestSha256, Is.EqualTo(digest));
            Assert.That(wired.overlayProvider, Is.EqualTo(overlay?.Id ?? ""));
            Assert.That(Current.record.revision, Is.EqualTo("planned"));
        }

        [Test]
        public void MatchStatesAreDistinguished()
        {
            var document = new PlayEntryRecord.Document { record = { state = "Planned" } };
            var sources = new PlayStateViewTests.Sources();
            PlayStateValue Match()
            {
                sources.Json = JsonUtility.ToJson(document);
                return PlayStateReader.Read(sources).Record.Match;
            }

            Assert.That(Match().Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            document.policy.rule = nameof(PlayEntryRule.LocalEditsRoute);
            document.policy.overlay.identity = "overlay";
            Assert.That(Match().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            document.record.state = "NotEntered";
            Assert.That(Match().Text, Is.EqualTo("NotEntered"));
            document.record.state = "StartupFailed";
            document.record.overlayCheck = "unconfirmed";
            Assert.That(Match().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            document.record.overlayCheck = "mismatch";
            Assert.That(Match().Text, Is.EqualTo("mismatch"));
            document.policy.overlay.identity = "";
            Assert.That(Match().Text, Is.EqualTo("mismatch"), "An unplanned overlay was registered.");
            document.record.overlayCheck = "";
            Assert.That(Match().Kind, Is.EqualTo(PlayStateKind.NotApplicable));
        }

        [Test]
        public void ConsoleTokensRoundTrip()
        {
            const string reason = "details: \"D:\\Scene, A\"\r\nline\\nnext";
            const string next = "Open the folder \"A, B\"\\Scene.";
            const string scene = "Title, \"active\"\\a";
            var document = new PlayEntryRecord.Document
            {
                policy = { reason = reason, warnings = new[] { reason }, snapshot = new[] { new PlayEntryRecord.SnapshotScene { identity = scene } } },
                record = { refusalCode = "NoCompatibleCandidate", nextAction = next, intake = new[] { scene } },
            };
            var line = PlayEntryRecord.FormatConsoleLine(document);
            Assert.That(line, Does.Not.Contain("\r").And.Not.Contain("\n"));
            string Token(string key)
            {
                var match = Regex.Match(line, "\\b" + key + "=\"((?:\\\\.|[^\"])*)\"");
                Assert.That(match.Success, Is.True, key);
                return Regex.Replace(match.Groups[1].Value, @"\\(.)", item => item.Groups[1].Value switch
                {
                    "n" => "\n", "r" => "\r", var other => other,
                });
            }

            Assert.That(Token("reason"), Is.EqualTo(reason));
            Assert.That(Token("next"), Is.EqualTo(next));
            Assert.That(Token("warnings"), Is.EqualTo("[" + reason + "]"));
            Assert.That(Token("intake"), Is.EqualTo("[" + scene + "]"));
            Assert.That(Token("declared"), Does.Contain(scene));
            Assert.That(line, Does.StartWith("[PlayEntry] policy: ").And.Contain(" | record: state="));
        }

        private string _savedRecord = "";
        private string? _savedPurpose;
        private string? _savedRoute;

        [SetUp]
        public void SetUp()
        {
            _savedRecord = SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty);
            _savedPurpose = EditorUserSettings.GetConfigValue(PlayEntrySettings.RunPurposeKey);
            _savedRoute = EditorUserSettings.GetConfigValue(PlayEntrySettings.RouteKey);
            SessionState.EraseString(PlayEntryRecord.SessionKey);
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, null);
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_savedRecord.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
            else SessionState.SetString(PlayEntryRecord.SessionKey, _savedRecord);
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, _savedPurpose);
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, _savedRoute);
        }

        private static PlayEntryFacts Facts(PlayEntryRoute route = PlayEntryRoute.Source, bool variant = false) =>
            new() { RunPurpose = "spring-full", Route = route, HasVariantProfile = variant };

        private static PlayEntryPlan SourcePlan() => new(PlayEntryAction.Intervene, PlayEntryRule.SourceRoute, "because", "addressables",
            new[] { new KeyValuePair<string, string>("SAMPLEGAME_CONTENT__RUNTIMEMODE", "addressables") });

        private static PlayEntryRecord.Document Current => PlayEntryRecord.Load()!;

        [Test]
        public void Planned_WritesPolicyAndRecordSeparately()
        {
            PlayEntryRecord.BeginPlanned(Facts(variant: true), SourcePlan());
            var document = Current;
            Assert.That(document.policy.action, Is.EqualTo("Intervene"));
            Assert.That(document.policy.rule, Is.EqualTo("SourceRoute"));
            Assert.That(document.policy.placedKeys, Is.EqualTo(new[] { "SAMPLEGAME_CONTENT__RUNTIMEMODE" }));
            Assert.That(document.record.state, Is.EqualTo("Planned"));
            Assert.That(document.record.initializer, Is.EqualTo(PlayEntryRecord.Unknown), "成功は Runtime の log から判定できない");
            Assert.That(document.record.variantProfileActive, Is.True);
        }

        [Test]
        public void EnteredPlay_WithoutFailure_IsEnteredPlay()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.MarkEnteredPlay(100);
            Assert.That(Current.record.state, Is.EqualTo("EnteredPlay"));
        }

        [Test]
        public void FailureBeforeEnteredPlay_StaysStartupFailed()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.ObserveLog("content:runtimeMode must be addressables or directory.", LogType.Exception, 50);
            PlayEntryRecord.MarkEnteredPlay(100);
            var record = Current.record;
            Assert.That(record.state, Is.EqualTo("StartupFailed"));
            Assert.That(record.exceptionCount, Is.EqualTo(1));
            Assert.That(record.firstFailure, Does.Contain("content:runtimeMode"));
            Assert.That(record.initializer, Is.EqualTo(PlayEntryRecord.Unknown));
        }

        [Test]
        public void ErrorInsideTheWindow_IsStartupFailed_AndKeepsTheFirstMessage()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.MarkEnteredPlay(100);
            PlayEntryRecord.ObserveLog("first", LogType.Error, 100 + PlayEntryRecord.StartupObservationSeconds - 1);
            PlayEntryRecord.ObserveLog("second", LogType.Error, 100 + PlayEntryRecord.StartupObservationSeconds - 1);
            var record = Current.record;
            Assert.That(record.state, Is.EqualTo("StartupFailed"));
            Assert.That(record.errorCount, Is.EqualTo(2));
            Assert.That(record.firstFailure, Is.EqualTo("first"));
        }

        [Test]
        public void ErrorAfterTheWindow_IsNotAStartupFailure()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.MarkEnteredPlay(100);
            PlayEntryRecord.ObserveLog("late", LogType.Error, 100 + PlayEntryRecord.StartupObservationSeconds + 1);
            Assert.That(Current.record.state, Is.EqualTo("EnteredPlay"));
            Assert.That(Current.record.errorCount, Is.Zero);
        }

        [Test]
        public void WarningsAndOrdinaryLogs_AreIgnored()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.ObserveLog("warning", LogType.Warning, 1);
            PlayEntryRecord.ObserveLog("info", LogType.Log, 1);
            Assert.That(Current.record.errorCount, Is.Zero);
            Assert.That(Current.record.sealedLog, Is.Empty);
        }

        [Test]
        public void SealedLog_IsRecorded()
        {
            PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built), SourcePlan());
            const string line = "[AppInit] Content directory mode: Addressables backend sealed after reading the configuration.";
            PlayEntryRecord.ObserveLog(line, LogType.Log, 1);
            Assert.That(Current.record.sealedLog, Is.EqualTo(line));
        }

        [Test]
        public void StopObserving_FreezesTheRecord_ButKeepsItReadable()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.MarkEnteredPlay(100);
            PlayEntryRecord.StopObserving();
            PlayEntryRecord.ObserveLog("after stop", LogType.Error, 101);
            Assert.That(Current.record.state, Is.EqualTo("EnteredPlay"));
            Assert.That(Current.record.observing, Is.False);
        }

        [Test]
        public void Blocked_CarriesReasonAndRecovery_InTheConsoleLine()
        {
            var plan = new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate, PlayRefusal.Create(PlayRefusalCode.NoCompatibleCandidate, "No verified installed content"), "directory",
                recovery: PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource);
            PlayEntryRecord.MarkBlocked(Facts(PlayEntryRoute.Built), plan, plan.Refusal!);
            var document = Current;
            Assert.That(document.record.state, Is.EqualTo("Blocked"));
            Assert.That(PlayEntryRecord.ParseRecoveries(document.policy), Is.EqualTo(plan.Recovery));

            var line = PlayEntryRecord.FormatConsoleLine(document);
            StringAssert.Contains("policy:", line);
            StringAssert.Contains("record:", line);
            StringAssert.Contains("No verified installed content", line);
            StringAssert.Contains("VerifyPlayBuild", line);
        }

        [Test]
        public void PassThroughDirectory_RevisionIsUnknown_NotGuessed()
        {
            PlayEntryRecord.BeginPlanned(Facts(), new PlayEntryPlan(PlayEntryAction.PassThrough, PlayEntryRule.ExplicitSetting, "explicit", "directory"));
            Assert.That(Current.record.revision, Is.EqualTo(PlayEntryRecord.Unknown));
        }

        [Test]
        public void BuiltPlan_RecordsTheRevision()
        {
            PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built),
                new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.BuiltRoute, "built", "directory", revision: "revision-1"));
            Assert.That(Current.record.revision, Is.EqualTo("revision-1"));
        }

        [Test]
        public void JsonRoundTrip_IsReadableThroughTheSessionKey()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            var json = SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty);
            StringAssert.Contains("\"policy\"", json);
            StringAssert.Contains("\"record\"", json);
            PlayEntryRecord.Clear();
            Assert.That(PlayEntryRecord.Load(), Is.Null);
        }

        // ═══ RunPurpose と経路の永続（P5）═══

        [Test]
        public void Settings_Defaults()
        {
            Assert.That(PlayEntrySettings.RunPurpose, Is.EqualTo("spring-full"));
            Assert.That(PlayEntrySettings.Route, Is.EqualTo(PlayEntryRoute.Source));
        }

        [Test]
        public void Settings_Persist()
        {
            PlayEntrySettings.RunPurpose = "spring-whitebox";
            PlayEntrySettings.Route = PlayEntryRoute.Built;
            Assert.That(PlayEntrySettings.RunPurpose, Is.EqualTo("spring-whitebox"));
            Assert.That(PlayEntrySettings.Route, Is.EqualTo(PlayEntryRoute.Built));
        }

        [Test]
        public void Settings_UnknownStoredValues_FallBackToDefaults()
        {
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, "renamed-purpose");
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, "Elsewhere");
            Assert.That(PlayEntrySettings.RunPurpose, Is.EqualTo("spring-full"));
            Assert.That(PlayEntrySettings.Route, Is.EqualTo(PlayEntryRoute.Source));
        }

        // ═══ Play snapshot（宣言・取り込み・由来）═══

        private const string TitleCopy = "Assets/OsmPlaySnapshot/1_2_ab/Title.unity";

        private static PlayEntryPlan SnapshotPlan() => new(PlayEntryAction.Intervene, PlayEntryRule.SnapshotRoute, "because", "directory",
            new[] { new KeyValuePair<string, string>("SAMPLEGAME_CONTENT__RUNTIMEMODE", "directory") }, revision: "revision-1");

        private static void BeginSnapshotPlay()
        {
            PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.BuiltWithOpenScenes), SnapshotPlan(), new[]
            {
                new PlayEntryRecord.SnapshotScene { identity = "Title", sourcePath = "Assets/SampleGame/Scenes/Title.unity", dirty = true, sha256 = "0123456789abcdef", active = true },
            });
        }

        [Test]
        public void Snapshot_DeclarationAndIntake_AreSeparateFields()
        {
            BeginSnapshotPlay();
            Assert.That(Current.policy.snapshot.Select(x => x.identity), Is.EqualTo(new[] { "Title" }));
            Assert.That(Current.record.intake, Is.Empty, "宣言だけでは取り込み済みにしない");

            PlayEntryRecord.ObserveLog(PlayEntryRecord.IntakeLogMarker + "scene=Title copy=" + TitleCopy + " active=true", LogType.Log, 1);
            Assert.That(Current.record.intake, Is.EqualTo(new[] { "Title" }));
            Assert.That(Current.record.origins.Single().origin, Is.EqualTo(PlayEntryRecord.OriginSnapshot));
            Assert.That(Current.record.origins.Single().path, Is.EqualTo(TitleCopy));
            Assert.That(Current.record.errorCount, Is.Zero, "取り込みの log は失敗に数えない");
        }

        [Test]
        public void Snapshot_ReloadFromAnotherPath_ChangesTheOrigin_AndWarnsOncePerIdentity()
        {
            BeginSnapshotPlay();
            PlayEntryRecord.ObserveLog(PlayEntryRecord.IntakeLogMarker + "scene=Title copy=" + TitleCopy + " active=true", LogType.Log, 1);

            var warnings = new List<string>();
            void OnLog(string message, string stack, LogType type) { if (type == LogType.Warning && message.StartsWith(PlayEntryRecord.LogPrefix, StringComparison.Ordinal)) warnings.Add(message); }
            Application.logMessageReceived += OnLog;
            try
            {
                PlayEntryRecord.MarkSourceChanged("Title", "Assets/SampleGame/Scenes/Title.unity");
                PlayEntryRecord.MarkSourceChanged("Title", "Assets/SampleGame/Scenes/Title.unity");
                PlayEntryRecord.MarkSourceChanged("NotDeclared", "Assets/Other.unity");
            }
            finally { Application.logMessageReceived -= OnLog; }

            Assert.That(warnings, Has.Count.EqualTo(1), "Warning は 1 回の Play で identity ごとに 1 回");
            Assert.That(warnings[0], Does.Contain("Title"));
            var origin = Current.record.origins.Single();
            Assert.That(origin.origin, Is.EqualTo(PlayEntryRecord.OriginSnapshotThenOther));
            Assert.That(origin.path, Is.EqualTo("Assets/SampleGame/Scenes/Title.unity"));
        }

        [Test]
        public void Snapshot_ConsoleLine_ExplainsOriginAndRelease()
        {
            BeginSnapshotPlay();
            PlayEntryRecord.ObserveLog(PlayEntryRecord.IntakeLogMarker + "scene=Title copy=" + TitleCopy + " active=true", LogType.Log, 1);
            PlayEntryRecord.MarkCopiesRemoved(true);
            var line = PlayEntryRecord.FormatConsoleLine(Current);
            Assert.That(line, Does.Contain("declared=\"[Title* from Assets/SampleGame/Scenes/Title.unity dirty sha256=0123456789ab]"));
            Assert.That(line, Does.Contain("intake=[Title]"));
            Assert.That(line, Does.Contain("origins=[Title=snapshot]"));
            Assert.That(line, Does.Contain("copiesRemoved=yes"));
            Assert.That(line, Does.Contain(PlayEntryRecord.ReleaseOwners));
        }

        [Test]
        public void NoSnapshot_KeepsTheConsoleLineAndIgnoresCopiesRemoved()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.MarkCopiesRemoved(true);
            Assert.That(Current.record.copiesRemoved, Is.Empty);
            Assert.That(PlayEntryRecord.FormatConsoleLine(Current), Does.Not.Contain("snapshot"));
        }

        private static PlayEntryPlan NoCandidatePlan() => new(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate,
            PlayRefusal.Create(PlayRefusalCode.NoCompatibleCandidate, "no candidate"), "directory",
            recovery: PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource);

        private static PlayEntryRecord.Acquisition Waited() =>
            new() { trigger = "PlayEntry", operation = 3, operationId = "op-a", startKind = "Started" };

        [Test]
        public void Acquiring_SavesTheAcquisitionFields_WithoutObserving()
        {
            PlayEntryRecord.BeginAcquiring(Facts(PlayEntryRoute.Built), PlayEntryDecision.WaitingForAcquisition(NoCandidatePlan(), Waited()));
            var document = Current;
            Assert.That((document.record.state, document.record.observing), Is.EqualTo(("Acquiring", false)));
            var acquisition = document.record.acquisition;
            Assert.That((acquisition.trigger, acquisition.operation, acquisition.operationId, acquisition.startKind, acquisition.state),
                Is.EqualTo(("PlayEntry", 3, "op-a", "Started", "")));
            StringAssert.Contains("acquisition: trigger=PlayEntry #3 start=Started state=running", PlayEntryRecord.FormatConsoleLine(document));
        }

        [Test]
        public void PlannedAfterTheAcquisition_KeepsTheResultFields()
        {
            var outcome = new ContentAcquireOutcome
            {
                operation = 3, operationId = "op-a", trigger = "PlayEntry", state = "Acquired", revision = "rev-1", manifestSha256 = "d1",
                targetOrigin = "local", bytesOrigin = "local", digestAuthority = "Declared", playRevision = "rev-1",
            };
            PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built), SourcePlan().WithAcquisition(Waited().WithOutcome(outcome)));
            var acquisition = Current.record.acquisition;
            Assert.That((acquisition.state, acquisition.revision, acquisition.manifestSha256, acquisition.targetOrigin, acquisition.bytesOrigin,
                acquisition.digestAuthority, acquisition.playRevision, acquisition.startKind),
                Is.EqualTo(("Acquired", "rev-1", "d1", "local", "local", "Declared", "rev-1", "Started")));
        }

        [Test]
        public void PlayWithoutAcquisition_HasAnEmptyAcquisitionField()
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            Assert.That(Current.record.acquisition.IsEmpty, Is.True);
            Assert.That(PlayEntryRecord.FormatConsoleLine(Current), Does.Not.Contain("acquisition:"));
        }

        [Test]
        public void CloseInterrupted_SavesTheGivenPlan_AndKeepsThePurposeAndRoute()
        {
            PlayEntryRecord.BeginAcquiring(Facts(PlayEntryRoute.BuiltWithOpenScenes), PlayEntryDecision.WaitingForAcquisition(NoCandidatePlan(), Waited()));
            var document = Current;
            var outcome = new ContentAcquireOutcome { operation = 3, operationId = "op-a", trigger = "PlayEntry", state = "Acquired", revision = "rev-1" };
            PlayEntryRecord.CloseInterrupted(PlayEntryDecision.CloseInterruptedWait(document.record.state, document.record.acquisition, outcome)!);
            var closed = Current;
            Assert.That((closed.record.state, closed.policy.runPurpose, closed.policy.route), Is.EqualTo(("Blocked", "spring-full", "BuiltWithOpenScenes")));
            Assert.That((closed.record.acquisition.state, closed.record.acquisition.revision), Is.EqualTo(("Acquired", "rev-1")));
            StringAssert.Contains("script reload", closed.policy.reason);
        }

        // ═══ 共有ビルドの供給 ═══

        private static PlayEntryFacts SharedFacts() => new()
        {
            RunPurpose = "spring-full", Supply = "all-full", Route = PlayEntryRoute.Built,
            Candidate = PlayEntryCandidate.Units("rev-1", Array.Empty<KeyValuePair<string, string>>(), false, new string('d', 64), "fixture", new[] { "boot" }),
        };

        [Test]
        public void LaunchRoot_UsesSupplyContentSet_AfterReload()
        {
            PlayEntryRecord.BeginPlanned(SharedFacts(), new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.BuiltRoute, "built", "directory", revision: "rev-1"));
            PlayEntryRecord.MarkEnteredPlay(100);
            var closed = PlayEntryRecord.StopObserving();
            Assert.That(closed!.ContentSet, Is.EqualTo("all-full"));

            // 保存した文字列だけから読み直す（reload の後と同じ）。
            var json = SessionState.GetString(PlayEntryRecord.SessionKey, "");
            Assert.That(PlayEntryRecord.LaunchOf(JsonUtility.FromJson<PlayEntryRecord.Document>(json))!.ContentSet, Is.EqualTo("all-full"));
            Assert.That(PlayEntryRecord.FormatConsoleLine(Current), Does.Contain("supply=all-full"));

            // 供給の欄が無い古い record は、供給が利用目的と同名だった。
            var old = Regex.Replace(json, "\"supply\":\"[^\"]*\",?", "");
            Assert.That(old, Does.Not.Contain("supply"));
            var document = JsonUtility.FromJson<PlayEntryRecord.Document>(old);
            Assert.That(PlayEntryRecord.LaunchOf(document)!.ContentSet, Is.EqualTo("spring-full"));
            Assert.That(PlayEntryRecord.FormatConsoleLine(document), Does.Not.Contain("supply="));
        }

        [Test]
        public void Supply_IsKeptWhenAnInterruptedWaitIsClosed_AndShownFromTheRecord()
        {
            PlayStateValue Shown() => PlayStateReader.Read(new PlayStateViewTests.Sources
                { Json = SessionState.GetString(PlayEntryRecord.SessionKey, "") }).Record.Supply;
            Assert.That((Shown().Kind, Shown().Note), Is.EqualTo((PlayStateKind.Unset, "Decided when you press Play.")));

            PlayEntryRecord.BeginAcquiring(SharedFacts(), PlayEntryDecision.WaitingForAcquisition(NoCandidatePlan(), Waited()));
            PlayEntryRecord.CloseInterrupted(PlayEntryDecision.CloseInterruptedWait(Current.record.state, Current.record.acquisition, null)!);
            Assert.That((Current.record.state, Current.policy.supply), Is.EqualTo(("Blocked", "all-full")));
            Assert.That(Shown().Text, Is.EqualTo("all-full"));

            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            Assert.That(Shown().Kind, Is.EqualTo(PlayStateKind.NotApplicable));
        }

        // ═══ Play に入らなかった押下と入場の観測（S5-a の AC5・AC6・AC8）═══

        private static PlayEntryPlan LocalEditsOverlayPlan() =>
            new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.LocalEditsRoute, "because", PlayEntryDecision.Directory, revision: "rev-1")
                .WithOverlay(new PlayEntryOverlayResult(PlayEntryOverlayState.Built, 1, Array.Empty<PlayEntryUnbuildableRoot>(), 0.1, 0.1, 0.1, 1.0,
                    new PlayEntryOverlayArtifact(true, "overlay-1", @"D:\content\overlay-1", "", null)));

        [Test]
        public void NotEnteredPlay_ClosesAsNotEntered_AndLaterErrorsDoNotChangeIt([Values] bool errorBeforeClose, [Values] bool overlayPlanned)
        {
            var lines = new List<(LogType Type, string Message)>();
            void OnLog(string message, string stack, LogType type)
            {
                if (message.StartsWith(PlayEntryRecord.LogPrefix, StringComparison.Ordinal)) lines.Add((type, message));
            }
            Application.logMessageReceived += OnLog;
            try
            {
                if (overlayPlanned) PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.BuiltWithLocalEdits), LocalEditsOverlayPlan());
                else PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
                if (errorBeforeClose)
                {
                    // 例: Play の移行の間に送った eval の timeout が Console に残す Error。
                    PlayEntryRecord.ObserveLog("Failed to handle /api/exec request: Main thread operation timed out", LogType.Error, 5);
                    Assert.That(Current.record.state, Is.EqualTo("Planned"), "入場の観測が無い間の Error は状態を変えない");
                    Assert.That(lines, Is.Empty, "入場の観測が無い間の Error は 1 行を出さない");
                }

                Assert.That(PlayEntryRecord.StopObserving(), Is.Null, "入らなかった Play は起動の根の値を返さない");
                var closed = Current.record;
                Assert.That((closed.state, closed.observing, closed.overlayCheck), Is.EqualTo(("NotEntered", false, "")));
                Assert.That(closed.errorCount, Is.EqualTo(errorBeforeClose ? 1 : 0));
                Assert.That(lines.Select(x => x.Type), Is.EqualTo(new[] { LogType.Log }), "閉じた時に Log の 1 行だけ");
                Assert.That(lines[0].Message, Does.Contain("state=NotEntered"));

                PlayEntryRecord.ObserveLog("later unrelated error", LogType.Error, 6);
                PlayEntryRecord.ObserveLog(PlayEntryRecord.ContentResolutionLogMarker + "wired=true", LogType.Log, 7);
                PlayEntryRecord.MarkEnteredPlay(8);
                Assert.That(PlayEntryRecord.StopObserving(), Is.Null);
                var after = Current.record;
                Assert.That((after.state, after.observing, after.errorCount, after.overlayCheck),
                    Is.EqualTo(("NotEntered", false, errorBeforeClose ? 1 : 0, "")), "閉じた record は後の Error・行・通知で変わらない");
                Assert.That(lines, Has.Count.EqualTo(1));
                Assert.That(lines.Select(x => x.Message), Has.None.Contains("state=StartupFailed"));
            }
            finally { Application.logMessageReceived -= OnLog; }
        }

        [Test]
        public void StartupLineWithoutEnteredPlayMode_ClosesByTheEnteredRules([Values] bool errorBeforeLine)
        {
            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            if (errorBeforeLine) PlayEntryRecord.ObserveLog("before the line", LogType.Error, 1);
            Assert.That(Current.record.state, Is.EqualTo("Planned"));
            PlayEntryRecord.ObserveLog(PlayEntryRecord.IntakeLogMarker + "scene=Title copy=" + TitleCopy + " active=true", LogType.Log, 2);
            Assert.That(Current.record.state, Is.EqualTo(errorBeforeLine ? "StartupFailed" : "Planned"), "起動の行の時点で保留した Error を起動の失敗にする");

            PlayEntryRecord.StopObserving();
            var record = Current.record;
            Assert.That((record.state, record.observing), Is.EqualTo((errorBeforeLine ? "StartupFailed" : "EnteredPlay", false)),
                "起動の行は Play に入った観測なので NotEntered にしない");
        }

        [Test]
        public void IsAwaitingPlay_OnlyForAnObservingRecordThatHasNotEnteredPlay()
        {
            Assert.That(PlayEntryRecord.IsAwaitingPlay(null), Is.False, "record 無し");

            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            Assert.That(PlayEntryRecord.IsAwaitingPlay(Current), Is.True, "observing で未入場の Planned");

            PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.BuiltWithLocalEdits), LocalEditsOverlayPlan());
            PlayEntryRecord.ObserveLog(PlayEntryRecord.OverlayRegisteredLogMarker + "identity=overlay-2 baseRevision=rev-1 path=D:\\content\\overlay-2", LogType.Log, 1);
            Assert.That((Current.record.state, Current.record.observing), Is.EqualTo(("StartupFailed", true)));
            Assert.That(PlayEntryRecord.IsAwaitingPlay(Current), Is.True, "observing で EnteredPlayMode 前の食い違いの StartupFailed");

            PlayEntryRecord.MarkEnteredPlay(2);
            Assert.That(PlayEntryRecord.IsAwaitingPlay(Current), Is.False, "EnteredPlayMode 済み");
            PlayEntryRecord.StopObserving();
            Assert.That(PlayEntryRecord.IsAwaitingPlay(Current), Is.False, "observing でない StartupFailed");

            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.MarkEnteredPlay(3);
            PlayEntryRecord.StopObserving();
            Assert.That((Current.record.state, PlayEntryRecord.IsAwaitingPlay(Current)), Is.EqualTo(("EnteredPlay", false)), "observing でない EnteredPlay");

            PlayEntryRecord.BeginPlanned(Facts(), SourcePlan());
            PlayEntryRecord.StopObserving();
            Assert.That((Current.record.state, PlayEntryRecord.IsAwaitingPlay(Current)), Is.EqualTo(("NotEntered", false)), "observing でない NotEntered");

            PlayEntryRecord.BeginAcquiring(Facts(PlayEntryRoute.Built), PlayEntryDecision.WaitingForAcquisition(NoCandidatePlan(), Waited()));
            Assert.That(PlayEntryRecord.IsAwaitingPlay(Current), Is.False, "Acquiring");

            var blocked = NoCandidatePlan();
            PlayEntryRecord.MarkBlocked(Facts(PlayEntryRoute.Built), blocked, blocked.Refusal!);
            Assert.That(PlayEntryRecord.IsAwaitingPlay(Current), Is.False, "Blocked");
        }

        [Test]
        public void Settings_BuiltWithOpenScenes_Persists()
        {
            PlayEntrySettings.Route = PlayEntryRoute.BuiltWithOpenScenes;
            Assert.That(PlayEntrySettings.Route, Is.EqualTo(PlayEntryRoute.BuiltWithOpenScenes));
        }

        [Test]
        public void Settings_UnknownPurpose_IsRejectedOnWrite()
        {
            Assert.Throws<ArgumentException>(() => PlayEntrySettings.RunPurpose = "renamed-purpose");
        }
    }
}
