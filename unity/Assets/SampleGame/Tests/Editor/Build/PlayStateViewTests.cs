#nullable enable

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class PlayStateViewTests
    {
        internal sealed class Sources : IPlayStateSources
        {
            internal string? Route = "Source";
            internal string? Purpose;
            internal bool IsPlaying;
            internal string Admission = "";
            internal string Json = "";
            internal bool BadOrigin;
            internal bool BadBase;
            internal bool ExplicitEmpty;
            internal ContentAcquireOutcome? Result;
            internal ContentAcquireProgressView? Progress;
            internal PlayHostRead? HostOverride;
            internal PlayerObservationLocation? Location;
            internal PlayEntryHost Registration = PlayHostAccess.RequireDefault();

            public PlayHostRead Host() => HostOverride ?? PlayHostRead.Ready(Registration);
            public string? StoredRoute() => Route;
            public string? StoredRunPurpose() => Purpose;
            public ContentOriginSettings.Resolved Origin(PlayEntryHost host) => BadOrigin
                ? throw new IOException("bad origin JSON") : new("origin", "", Array.Empty<string>());
            public ContentDeliveryWindow.Settings Delivery(PlayEntryHost? host) =>
                new() { contentSet = ExplicitEmpty ? "" : "set", contentSetExplicit = true, representation = "Full" };
            public ContentPinRead Pin(string declaration) => new("pin.json", declaration, VerifyPlayLauncher.Target, null, "");
            public ContentBaseSelectionRead SelectedBase(string cacheRoot, string declaration) =>
                BadBase ? new(null, "bad base JSON") : new(new ContentBaseSelectionEntry { revision = "new-base", manifestSha256 = "digest" }, "");
            public string RecordJson() => Json;
            public bool Playing() => IsPlaying;
            public string ActiveAdmissionId() => Admission;
            public bool Acquiring() => Progress != null;
            public ContentAcquireProgressView AcquireProgress() => Progress ?? new();
            public ContentAcquireOutcome? IndependentAcquireResult() => Result;
            public PlayEntryVerifyReservation.SavedRefusal? VerifyRefusal() => null;
            public (PlayerObservationLocation.Entry? Entry, string Problem) Observation()
            {
                if (Location == null) return (null, "");
                var entry = Location.Read(out var problem);
                return (entry, problem);
            }

            public PlayerOverlayAttemptRead LastPlayerAttempt(string path) => new(PlayerOverlayAttemptReadKind.Absent, null, "");
        }

        [Test]
        public void EachFieldReportsItsState()
        {
            var sources = new Sources { BadBase = true, BadOrigin = true, ExplicitEmpty = true, Route = "99" };
            sources.Purpose = sources.Registration.Default.Name;
            var document = new PlayEntryRecord.Document { record = { state = "Blocked", effectiveMode = "directory", observing = false } };
            sources.Json = JsonUtility.ToJson(document);
            var view = PlayStateReader.Read(sources);
            Assert.That(view.Policy.RunPurpose.Kind, Is.EqualTo(PlayStateKind.Known));
            Assert.That(view.Policy.Route.Kind, Is.EqualTo(PlayStateKind.Invalid));
            var savedRoute = PlayEntrySettings.StoredRoute;
            try
            {
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, "99");
                Assert.That((int)PlayEntrySettings.Route, Is.EqualTo(99));
            }
            finally { EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, savedRoute); }
            Assert.That(view.Policy.Pin.Kind, Is.EqualTo(PlayStateKind.Unset));
            Assert.That(view.Policy.ContentSet.Kind, Is.EqualTo(PlayStateKind.Invalid));
            Assert.That(view.Policy.Base.Kind, Is.EqualTo(PlayStateKind.Unreadable));
            Assert.That(view.Policy.Base.Note, Does.Contain("bad base JSON"));
            Assert.That(view.Policy.OriginRoot.Kind, Is.EqualTo(PlayStateKind.Unreadable));
            Assert.That(view.Record.WiredRevision.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            Assert.That(view.Record.Match.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            Assert.That(view.Record.CopiesRemoved.Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            var unknownRows = PlayStateRows.Build(view).Where(row => row.Kind != PlayStateKind.Known);
            Assert.That(unknownRows.All(row => row.Text.StartsWith(row.Kind + ": ", StringComparison.Ordinal)), Is.True);
            Assert.Throws<ArgumentException>(() => PlayStateValue.Known(""));
        }

        [Test]
        public void HostRefusalAndWholeRevisionProgressDescribeTheCurrentState()
        {
            var host = PlayHostRead.NotReady("registering host");
            var sources = new Sources { HostOverride = host, Progress = new ContentAcquireProgressView() };
            var view = PlayStateReader.Read(sources);
            Assert.That(view.Policy.Host.Note, Does.Contain(host.Refusal!.NextAction));
            Assert.That(view.Operations.Unit.Kind, Is.EqualTo(PlayStateKind.Pending));

            sources.Progress.originId = "local";
            sources.Progress.deliveredBytes = 500;
            view = PlayStateReader.Read(sources);
            Assert.That(view.Operations.DeliveredBytes.Text, Is.EqualTo("500"));
            Assert.That(view.Operations.Unit.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            Assert.That(view.Operations.UnitPosition.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            Assert.That(view.Operations.UnitCount.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            Assert.That(view.Operations.UnitDeliveredBytes.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            Assert.That(view.Operations.UnitTotalBytes.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
        }

        [Test]
        public void PlannedAndWiredRevisionsAreSeparate()
        {
            var document = new PlayEntryRecord.Document
            {
                policy = { route = "Built" },
                record = { state = "EnteredPlay", revision = "planned", effectiveMode = "directory", observing = true, enteredPlayTime = 1,
                    wired = new PlayEntryRecord.Wired { state = "wired", revision = "wired", provider = "provider", contentSet = "set", manifestSha256 = "digest" } },
            };
            var sources = new Sources();
            PlayStateView View()
            {
                sources.Json = JsonUtility.ToJson(document);
                return PlayStateReader.Read(sources);
            }

            Assert.That(View().Record.PlannedRevision.Text, Is.EqualTo("planned"));
            Assert.That(View().Record.WiredRevision.Text, Is.EqualTo("wired"));
            document.record.wired = new();
            Assert.That(View().Record.WiredRevision.Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            document.record.wired = new() { state = "unconfirmed", reason = "proof was not available" };
            Assert.That(View().Record.WiredRevision.Note, Is.EqualTo("proof was not available"));
            document.policy.route = "Source";
            Assert.That(View().Record.WiredRevision.Kind, Is.EqualTo(PlayStateKind.Unconfirmed), "explicit directory Source");
            document.record.effectiveMode = "addressables";
            document.record.revision = "";
            Assert.That(View().Record.PlannedRevision.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            Assert.That(View().Record.WiredRevision.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            document.record.wired = new();
            Assert.That(View().Record.WiredRevision.Kind, Is.EqualTo(PlayStateKind.NotApplicable));
            document.record.effectiveMode = "";
            Assert.That(View().Record.WiredRevision.Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            document.record.effectiveMode = "directory";
            document.record.wired = new() { state = "unreadable", reason = "broken line" };
            Assert.That(View().Record.WiredRevision.Kind, Is.EqualTo(PlayStateKind.Unreadable));
            document.record.observing = false;
            document.record.enteredPlayTime = 0;
            document.record.state = "Blocked";
            Assert.That(View().Record.WiredRevision.Note, Does.Contain("not entered"));
        }

        [Test]
        public void ReadingWritesNothing()
        {
            var keys = new[] { PlayEntryRecord.SessionKey, PlayEntryRecord.ActiveAdmissionKey, PlayEntryVerifyReservation.RefusalKey,
                PlayEntryInterceptor.SaveAssetsResponseKey, PlayerObservationLocation.SessionKey, ContentAcquireOutcomes.SessionKey,
                "OSM.ContentAcquire.RequestWait.v1", "OSM.ContentDelivery.PlayBridge.v1" };
            var saved = keys.Select(key => SessionState.GetString(key, "")).ToArray();
            const string openedKey = "OSM.PlayEntry.WindowOpened";
            var opened = SessionState.GetBool(openedKey, false);
            var route = PlayEntrySettings.StoredRoute;
            var purpose = PlayEntrySettings.StoredRunPurpose;
            var running = ContentAcquireLauncher.IsRunning;
            var operation = ContentAcquireLauncher.LastOperation;
            var root = Path.Combine(Application.dataPath, "..", "UserSettings");
            (string Path, DateTime Modified, string Bytes)[] Files() =>
                Directory.Exists(root) ? Directory.GetFiles(root, "OSMContent*.json").OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => (path, File.GetLastWriteTimeUtc(path), Convert.ToBase64String(File.ReadAllBytes(path)))).ToArray()
                    : Array.Empty<(string, DateTime, string)>();
            var files = Files();
            try
            {
                for (var i = 0; i < 10; i++)
                {
                    var view = PlayStateReader.Read();
                    Assert.That(PlayStateRows.Build(view), Is.Not.Empty);
                    Assert.That(PlayStateRows.GameView(view), Is.Not.Empty);
                    Assert.That(PlayEntryWindow.ToolbarLabel(), Is.Not.Empty);
                }

                Assert.That(keys.Select(key => SessionState.GetString(key, "")), Is.EqualTo(saved));
                Assert.That(SessionState.GetBool(openedKey, false), Is.EqualTo(opened));
                Assert.That(PlayEntrySettings.StoredRoute, Is.EqualTo(route));
                Assert.That(PlayEntrySettings.StoredRunPurpose, Is.EqualTo(purpose));
                Assert.That(ContentAcquireLauncher.IsRunning, Is.EqualTo(running));
                Assert.That(ContentAcquireLauncher.LastOperation, Is.EqualTo(operation));
                Assert.That(Files(), Is.EqualTo(files));
            }
            finally
            {
                for (var i = 0; i < keys.Length; i++)
                {
                    if (saved[i].Length == 0) SessionState.EraseString(keys[i]);
                    else SessionState.SetString(keys[i], saved[i]);
                }
            }
        }

        [Test]
        public void RecordKeepsWhatThePressUsed()
        {
            var document = new PlayEntryRecord.Document
            {
                policy = { route = "Built", runPurpose = "ledger-purpose" },
                record = { selectionOrigin = PlayEntrySelection.FromOnePlayLedger, state = "Blocked",
                    acquisition = new PlayEntryRecord.Acquisition { operation = 3, operationId = "original", state = "NotFound", targetOrigin = "original-origin" } },
            };
            var sources = new Sources
            {
                Route = "Source", Json = JsonUtility.ToJson(document),
                Result = new ContentAcquireOutcome { operation = 4, state = "Acquired", trigger = ContentAcquireTriggers.Manual },
            };
            sources.Purpose = sources.Registration.Default.Name;
            var view = PlayStateReader.Read(sources);
            Assert.That(view.Record.Route.Text, Is.EqualTo("Built"));
            Assert.That(view.Record.RunPurpose.Text, Is.EqualTo("ledger-purpose"));
            Assert.That(view.Record.SelectionOrigin.Text, Is.EqualTo(PlayEntrySelection.FromOnePlayLedger));
            Assert.That(view.Record.AcquisitionOperation.Text, Is.EqualTo("3"));
            Assert.That(view.Record.AcquisitionState.Text, Is.EqualTo("NotFound"));
            Assert.That(view.Record.AcquisitionTargetOrigin.Text, Is.EqualTo("original-origin"));
            Assert.That(view.Operations.AcquisitionResult.Text, Does.StartWith("#4"));
            Assert.That(view.Policy.Route.Text, Is.EqualTo("Source"));
            Assert.That(view.Policy.RunPurpose.Text, Is.EqualTo(sources.Purpose));
            Assert.That(view.Policy.Base.Text, Does.Contain("new-base"));
        }

        [Test]
        public void RecordMembershipFollowsActiveAdmission()
        {
            CheckProductAdmission();

            var sources = new Sources { IsPlaying = true, Admission = "current" };
            var record = new PlayEntryRecord.Document { record = { observing = true, state = "StartupFailed", admissionId = "current" } };
            PlayStateValue Read()
            {
                sources.Json = JsonUtility.ToJson(record);
                return PlayStateReader.Read(sources).Record.Membership;
            }

            Assert.That(Read().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            record.record.enteredPlayTime = 1;
            Assert.That(Read().Text, Is.EqualTo("現 Play"));
            Assert.That(Read().Text, Is.EqualTo("現 Play"), "a new read uses session admission independently of static state");
            sources.Admission = "";
            Assert.That(Read().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            sources.Admission = "other";
            Assert.That(Read().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            record.record.admissionId = "";
            Assert.That(Read().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
            record.record.state = "EnteredPlay";
            record.record.observing = false;
            sources.IsPlaying = false;
            Assert.That(Read().Text, Is.EqualTo("前回の Play"));
            sources.IsPlaying = true;
            Assert.That(Read().Text, Is.EqualTo("前回の Play"));
            record.record.enteredPlayTime = 0;
            Assert.That(Read().Text, Is.EqualTo("未入場"));
        }

        private static void CheckProductAdmission()
        {
            var oldRecord = PlayEntryRecord.LoadJson();
            var oldAdmission = PlayEntryRecord.ActiveAdmissionId;
            const string windowKey = "OSM.PlayEntry.WindowOpened";
            var opened = SessionState.GetBool(windowKey, false);
            var transaction = new PlayEntryTransaction(new PlayEntryPorts());
            var sources = new Sources();

            void Notify(PlayModeStateChange state) => PlayEntryInterceptor.OnPlayModeStateChanged(state, transaction);
            PlayStateValue Read()
            {
                sources.Json = PlayEntryRecord.LoadJson();
                sources.Admission = PlayEntryRecord.ActiveAdmissionId;
                return PlayStateReader.Read(sources).Record.Membership;
            }

            try
            {
                SessionState.SetBool(windowKey, true);
                PlayEntryRecord.BeginPlanned(new PlayEntryFacts { Route = PlayEntryRoute.Source },
                    new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.SourceRoute, "fixture", "addressables"));
                PlayEntryRecord.ObserveLog("fixture error before entered notification", LogType.Error, 0);
                Assert.That(Read().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
                transaction.ResumeAwaitingPlay();
                sources.IsPlaying = true;
                Notify(PlayModeStateChange.EnteredPlayMode);
                var admitted = PlayEntryRecord.Load()!.record;
                Assert.That(admitted.state, Is.EqualTo(nameof(PlayEntryState.StartupFailed)));
                Assert.That(admitted.admissionId, Is.Not.Empty.And.EqualTo(PlayEntryRecord.ActiveAdmissionId));
                Assert.That(Read().Text, Is.EqualTo("現 Play"));

                // Reload re-reads the same SessionState pair. It does not synthesize a new mode transition.
                transaction = new PlayEntryTransaction(new PlayEntryPorts());
                Assert.That(Read().Text, Is.EqualTo("現 Play"));
                Notify(PlayModeStateChange.ExitingPlayMode);
                Assert.That(PlayEntryRecord.ActiveAdmissionId, Is.Empty);
                Notify(PlayModeStateChange.EnteredEditMode);
                sources.IsPlaying = false;
                Assert.That(Read().Text, Is.EqualTo("前回の Play"));
                Assert.That(PlayEntryRecord.Load()!.record.observing, Is.False);

                var closed = PlayEntryRecord.LoadJson();
                sources.IsPlaying = true;
                Notify(PlayModeStateChange.EnteredPlayMode);
                Assert.That(Read().Text, Is.EqualTo("前回の Play"));
                Assert.That(PlayEntryRecord.ActiveAdmissionId, Is.Empty);
                Assert.That(PlayEntryRecord.LoadJson(), Is.EqualTo(closed));
            }
            finally
            {
                if (oldRecord.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
                else SessionState.SetString(PlayEntryRecord.SessionKey, oldRecord);
                if (oldAdmission.Length == 0) PlayEntryRecord.ClearActiveAdmission();
                else SessionState.SetString(PlayEntryRecord.ActiveAdmissionKey, oldAdmission);
                SessionState.SetBool(windowKey, opened);
            }
        }

        [Test]
        public void UnreadablePlayerLocationCanBeDiscarded()
        {
            var value = "{broken";
            var erases = 0;
            var location = new PlayerObservationLocation(() => value, text => value = text, () => { erases++; value = ""; });
            var sources = new Sources { Location = location };
            var player = PlayStateReader.Read(sources).Player;
            Assert.That(player.Observation.Kind, Is.EqualTo(PlayStateKind.Unreadable));
            Assert.That(player.RefusalCode.Text, Is.EqualTo(nameof(PlayRefusalCode.PlayerObservationUnreadable)));
            Assert.That(player.NextAction.Text, Does.Contain("OneStarMaker/Play Entry").And.Not.Contain("restart"));

            PlayEntryWindow.DiscardObservation(location, () => false);
            Assert.That(erases, Is.Zero);
            PlayEntryWindow.DiscardObservation(location, () => true);
            Assert.That(erases, Is.EqualTo(1));
            var attempts = 0;
            var ports = new PlayerOverlayLaunchPorts
            {
                ObservedLocation = () => { var entry = location.Read(out var problem); return (entry?.path, problem); },
                LocatePlayer = () => { attempts++; return PlayablePlayerChoice.NotFound("fixture"); },
            };
            PlayerOverlayLaunch.Run(ports);
            Assert.That(attempts, Is.EqualTo(1));

            location.Write(Path.Combine(Path.GetTempPath(), "last-attempt.json"), 123, "42");
            PlayEntryWindow.DiscardObservation(location, () => throw new AssertionException("Readable location prompted."));
            location.EraseUnreadable();
            Assert.That(erases, Is.EqualTo(1));
            Assert.That(location.Read(out _), Is.Not.Null);
            value = JsonUtility.ToJson(new PlayerObservationLocation.Entry { path = Path.GetTempPath(), launchedUtcTicks = "42" });
            Assert.That(PlayStateReader.Read(sources).Player.Observation.Kind, Is.EqualTo(PlayStateKind.Unreadable));
        }
    }
}
