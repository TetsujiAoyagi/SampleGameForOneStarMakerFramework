#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Editor.ContentOverlay;
using OneStarMaker.Runtime.BuildContent;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// record の上書きの欄（受け入れ条件 AC4 の (l)・(o)）。入口の計画と、起動の log の上書きつきの登録の行の突き合わせ。時刻は引数で注入する。
    /// </summary>
    public sealed class PlayEntryOverlayRecordTests
    {
        private string _savedRecord = "";

        [SetUp]
        public void SetUp()
        {
            _savedRecord = SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty);
            SessionState.EraseString(PlayEntryRecord.SessionKey);
        }

        [TearDown]
        public void TearDown()
        {
            if (_savedRecord.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
            else SessionState.SetString(PlayEntryRecord.SessionKey, _savedRecord);
        }

        private static PlayEntryRecord.Document Current => PlayEntryRecord.Load()!;
        private static PlayEntryFacts Facts() => new() { RunPurpose = "spring-full", Route = PlayEntryRoute.BuiltWithLocalEdits };

        private static PlayEntryOverlayResult Overlay(PlayEntryOverlayState state, string? identity, string? contentPath = null) =>
            new(state, identity == null ? 0 : 2,
                new[] { new PlayEntryUnbuildableRoot("B", "Scene", "Full", "SourceAbsent"), new PlayEntryUnbuildableRoot("N", "Scene", "Full", "NotInBase") },
                0.25, 1.5, identity == null ? null : 0.75, state == PlayEntryOverlayState.Built ? 12.0 : null,
                identity == null ? null : new PlayEntryOverlayArtifact(true, identity, contentPath ?? @"D:\content\" + identity, "", null));

        private static PlayEntryPlan LocalEditsPlan(PlayEntryOverlayResult overlay) =>
            new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.LocalEditsRoute, "because", PlayEntryDecision.Directory, revision: "rev-1")
                .WithOverlay(overlay);

        private static string Registered(string identity) => ContentOverlayPlayConfig.RegisteredLogMarker + "identity=" + identity +
                                                              " baseRevision=rev-1 path=D:\\content\\" + identity;

        private static string Registered(string identity, string baseRevision, string path) =>
            ContentOverlayPlayConfig.RegisteredLogMarker + "identity=" + identity + " baseRevision=" + baseRevision + " path=" + path;

        private const string Resolution = PlayEntryRecord.ContentResolutionLogMarker + "wired=true provider=registered-content-directory";

        [Test]
        public void PlannedOverlay_MatchingRegistration_IsMatched()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            PlayEntryRecord.ObserveLog(Registered("overlay-1"), LogType.Log, 10);
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            PlayEntryRecord.MarkEnteredPlay(12);
            var record = Current.record;
            Assert.That(record.overlayRegistered, Is.EqualTo("overlay-1"));
            Assert.That(record.overlayCheck, Is.EqualTo("matched"));
            Assert.That(record.state, Is.EqualTo("EnteredPlay"));
        }

        [Test]
        public void PlannedOverlay_WithoutTheRegistrationLine_IsMismatch()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Reused, "overlay-1")));
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            PlayEntryRecord.MarkEnteredPlay(12);
            var record = Current.record;
            Assert.That(record.overlayCheck, Is.EqualTo("mismatch"));
            Assert.That(record.state, Is.EqualTo("StartupFailed"));
            Assert.That(record.firstFailure, Does.Contain("overlay-1"));
        }

        [Test]
        public void PlannedOverlay_DifferentIdentity_IsMismatch()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            PlayEntryRecord.ObserveLog(Registered("overlay-2"), LogType.Log, 10);
            PlayEntryRecord.MarkEnteredPlay(12);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("mismatch"));
            Assert.That(Current.record.state, Is.EqualTo("StartupFailed"));
        }

        [Test]
        public void NoOverlayPlanned_ButRegistered_IsMismatch()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.NotRequired, null)));
            PlayEntryRecord.ObserveLog(Registered("overlay-9"), LogType.Log, 10);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("mismatch"));
            Assert.That(Current.record.state, Is.EqualTo("StartupFailed"));
        }

        [Test]
        public void NoOverlayPlanned_NoRegistration_IsNotAMismatch()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.UnbuildableOnly, null)));
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            PlayEntryRecord.MarkEnteredPlay(12);
            PlayEntryRecord.StopObserving();
            Assert.That(Current.record.overlayCheck, Is.Empty);
            Assert.That(Current.record.state, Is.EqualTo("EnteredPlay"));
        }

        [Test]
        public void PassThroughPlay_RecordsTheRegistration_WithoutChecking()
        {
            var plan = new PlayEntryPlan(PlayEntryAction.PassThrough, PlayEntryRule.ExplicitSetting, "explicit", PlayEntryDecision.Directory);
            PlayEntryRecord.BeginPlanned(new PlayEntryFacts { RunPurpose = "spring-full" }, plan);
            PlayEntryRecord.ObserveLog(Registered("host-overlay"), LogType.Log, 10);
            PlayEntryRecord.MarkEnteredPlay(12);
            Assert.That(Current.record.overlayRegistered, Is.EqualTo("host-overlay"));
            Assert.That(Current.record.overlayCheck, Is.Empty);
            Assert.That(Current.record.state, Is.EqualTo("EnteredPlay"));
        }

        [Test]
        public void Policy_KeepsTheFourDurations_TheGroups_AndNotRunStages()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Reused, "overlay-1")));
            var overlay = Current.policy.overlay;
            Assert.That(overlay.state, Is.EqualTo("Reused"));
            Assert.That(overlay.overlayRoots, Is.EqualTo(2));
            Assert.That(overlay.prepareSeconds, Is.EqualTo("0.250"));
            Assert.That(overlay.planSeconds, Is.EqualTo("1.500"));
            Assert.That(overlay.reuseCheckSeconds, Is.EqualTo("0.750"));
            Assert.That(overlay.buildSeconds, Is.EqualTo(PlayEntryOverlay.NotRun), "行わなかった build は 0 ではない");
            Assert.That(overlay.unbuildable.Select(x => x.logicalKey + ":" + x.group),
                Is.EqualTo(new[] { "B:LoadsFromBase", "N:FailsOnRequest" }));
            var line = PlayEntryRecord.FormatConsoleLine(Current);
            Assert.That(line, Does.Contain("overlay: state=Reused").And.Contain("loadsFromBase=1").And.Contain("failsOnRequest=1")
                .And.Contain("build=not-run"));
            Assert.That(Current.policy.warnings.Count(x => x.StartsWith(PlayEntryOverlay.GroupMessage(PlayEntryUnbuildableGroup.FailsOnRequest),
                StringComparison.Ordinal)), Is.EqualTo(1));
        }

        // ═══ 照合の 3 つ（identity・base の revision・path）と、install の先の観測（S5-a の AC1〜AC4）═══

        [TestCase(@"D:\content\overlay-1", "D:/content/overlay-1", false)]
        [TestCase(@"D:\content\overlay-1", @"D:\content\overlay-1\", false)]
        [TestCase(@"D:\content dir\overlay 1", @"D:\content dir\overlay 1", false)]
        [TestCase(@"D:\content\overlay-1", @"d:\CONTENT\Overlay-1", true)]
        public void PlannedOverlay_SamePathInAnotherSpelling_IsMatched(string plannedPath, string registeredPath, bool windowsOnly)
        {
            if (windowsOnly && Path.DirectorySeparatorChar != '\\') Assert.Ignore("大小文字を区別しないのは Windows だけ（Runtime の規則と同じ）");
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1", plannedPath)));
            PlayEntryRecord.ObserveLog(Registered("overlay-1", "rev-1", registeredPath), LogType.Log, 10);
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            PlayEntryRecord.MarkEnteredPlay(12);
            var record = Current.record;
            Assert.That(record.overlayRegisteredPath, Is.EqualTo(registeredPath), "path は行末まで読む（空白で切らない）");
            Assert.That(record.overlayCheck, Is.EqualTo("matched"));
            Assert.That(record.state, Is.EqualTo("EnteredPlay"));
        }

        [TestCase(@"D:\a\b", @"D:\a\b")]
        [TestCase(@"D:\a\b", "D:/a/b")]
        [TestCase(@"D:\a\b\", @"D:\a\b")]
        [TestCase(@"D:\A\B", @"d:\a\b")]
        [TestCase(@"D:\a\x\..\b", @"D:\a\b")]
        [TestCase(@"D:\a\.\b", @"D:\a\b")]
        [TestCase(@"D:\a\b", @"D:\a\c")]
        [TestCase(@"D:\", "D:/")]
        [TestCase(@"D:\", @"D:\\")]
        [TestCase(@"D:\", @"E:\")]
        [TestCase(@"a\b", @"a\b")]
        [TestCase(@"a\b", @"D:\a\b")]
        [TestCase("", "")]
        [TestCase(@"D:\a b\c", @"D:\a b\c\")]
        public void OverlayPathRule_AgreesWithTheRuntimeNormalization(string left, string right)
        {
            var runtime = ContentRevisionGate.TryNormalize("identity", "target", left, out var a)
                          && ContentRevisionGate.TryNormalize("identity", "target", right, out var b)
                          && string.Equals(a, b, StringComparison.Ordinal);
            Assert.That(PlayEntryOverlayCheck.SamePath(left, right), Is.EqualTo(runtime));
        }

        [Test]
        public void PlannedOverlay_DifferentBaseRevision_IsMismatch()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            PlayEntryRecord.ObserveLog(Registered("overlay-1", "rev-2", @"D:\content\overlay-1"), LogType.Log, 10);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("mismatch"));
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            PlayEntryRecord.MarkEnteredPlay(12);
            var record = Current.record;
            Assert.That((record.overlayCheck, record.state, record.overlayRegisteredBaseRevision), Is.EqualTo(("mismatch", "StartupFailed", "rev-2")));
            Assert.That(record.firstFailure, Does.Contain("rev-2"));
        }

        [Test]
        public void PlannedOverlay_DifferentPath_IsMismatch()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            PlayEntryRecord.ObserveLog(Registered("overlay-1", "rev-1", @"D:\content\other"), LogType.Log, 10);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("mismatch"));
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            PlayEntryRecord.MarkEnteredPlay(12);
            var record = Current.record;
            Assert.That((record.overlayCheck, record.state, record.overlayRegisteredPath), Is.EqualTo(("mismatch", "StartupFailed", @"D:\content\other")));
        }

        [Test]
        public void PlannedOverlay_EnteredWithoutAnyStartupLine_IsMismatchAtClose()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            PlayEntryRecord.MarkEnteredPlay(12);
            PlayEntryRecord.StopObserving();
            var record = Current.record;
            Assert.That((record.overlayCheck, record.state, record.observing), Is.EqualTo(("mismatch", "StartupFailed", false)));
            Assert.That(record.firstFailure, Does.Contain("overlay-1"));
        }

        [Test]
        public void PlannedOverlay_RegisteredButStartupFailsBeforeResolution_IsNeverMatched()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            PlayEntryRecord.ObserveLog(Registered("overlay-1"), LogType.Log, 10);
            Assert.That(Current.record.overlayCheck, Is.Empty, "登録の行は install の前に出るので、行の直後は一致と言わない");
            PlayEntryRecord.ObserveLog("install failed", LogType.Exception, 11);
            Assert.That(Current.record.overlayCheck, Is.Empty);
            PlayEntryRecord.MarkEnteredPlay(12);
            Assert.That(Current.record.overlayCheck, Is.Empty);
            PlayEntryRecord.StopObserving();
            var record = Current.record;
            Assert.That((record.overlayCheck, record.state), Is.EqualTo(("unconfirmed", "StartupFailed")));
        }

        [Test]
        public void Mismatch_IsNotClearedLaterInTheSamePlay([Values] bool errorFirst)
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            if (errorFirst) PlayEntryRecord.ObserveLog("earlier error", LogType.Error, 9);
            PlayEntryRecord.ObserveLog(Registered("overlay-2", "rev-9", @"D:\content\overlay-2"), LogType.Log, 10);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("mismatch"));

            PlayEntryRecord.ObserveLog(Registered("overlay-1"), LogType.Log, 11);
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 12);
            PlayEntryRecord.MarkEnteredPlay(13);
            PlayEntryRecord.StopObserving();
            var record = Current.record;
            Assert.That((record.overlayCheck, record.state), Is.EqualTo(("mismatch", "StartupFailed")));
            Assert.That((record.overlayRegistered, record.overlayRegisteredBaseRevision, record.overlayRegisteredPath),
                Is.EqualTo(("overlay-2", "rev-9", @"D:\content\overlay-2")), "食い違いを示した観測の欄を後の行で書き換えない");
            if (errorFirst) Assert.That(record.firstFailure, Is.EqualTo("earlier error"));
            else Assert.That(record.firstFailure, Does.Contain("overlay-2"));
        }

        [Test]
        public void Matched_ThenSameRegistration_StaysMatched_ThenADifferentOne_IsMismatch()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            PlayEntryRecord.ObserveLog(Registered("overlay-1"), LogType.Log, 10);
            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("matched"));
            PlayEntryRecord.ObserveLog(Registered("overlay-1"), LogType.Log, 12);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("matched"), "同じ登録の再観測は得た証拠を消さない");
            PlayEntryRecord.ObserveLog(Registered("overlay-2"), LogType.Log, 13);
            Assert.That((Current.record.overlayCheck, Current.record.state), Is.EqualTo(("mismatch", "StartupFailed")));
        }

        [Test]
        public void PendingRegistrationInTheSavedRecord_IsMatchedByTheResolutionLine()
        {
            PlayEntryRecord.BeginPlanned(Facts(), LocalEditsPlan(Overlay(PlayEntryOverlayState.Built, "overlay-1")));
            // 一致する登録を観測した途中の record を、登録の行の分岐を通さずに直接置く（reload を挟んで別の domain が続きを読むのと同じ）。
            var document = Current;
            document.record.overlayRegistered = "overlay-1";
            document.record.overlayRegisteredBaseRevision = "rev-1";
            document.record.overlayRegisteredPath = @"D:\content\overlay-1";
            document.record.sawStartupLine = true;
            SessionState.SetString(PlayEntryRecord.SessionKey, JsonUtility.ToJson(document));

            PlayEntryRecord.ObserveLog(Resolution, LogType.Log, 11);
            Assert.That(Current.record.overlayCheck, Is.EqualTo("matched"));
        }
    }
}
