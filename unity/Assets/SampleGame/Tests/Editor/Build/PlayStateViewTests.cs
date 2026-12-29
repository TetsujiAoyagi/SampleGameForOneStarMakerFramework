#nullable enable

using OneStarMaker.Editor.Play;
using OneStarMaker.Editor.Play.Player;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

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
            internal PlayStateValue CacheSummary = PlayStateValue.Unset;
            internal ContentAcquireOutcome? Result;
            internal ContentAcquireProgressView? Progress;
            internal PlayHostRead? HostOverride;
            internal PlayerObservationLocation? Location;
            internal PlayerLaunchRefusalNotice? Notice;
            internal Func<string, PlayerOverlayAttemptRead> Attempt = _ => new(PlayerOverlayAttemptReadKind.Absent, null, "");
            internal PlayEntryHost Registration = PlayHostAccess.Default.Read().Require();

            public PlayHostRead Host() => HostOverride ?? PlayHostRead.Ready(Registration);
            public string? StoredRoute() => Route;
            public string? StoredRunPurpose() => Purpose;
            public ContentOriginSettings.Resolved Origin(PlayEntryHost host) => BadOrigin
                ? throw new IOException("bad origin JSON") : new("origin", "", Array.Empty<string>());
            public ContentDeliveryWindow.Settings Delivery(PlayEntryHost? host) =>
                new() { contentSet = ExplicitEmpty ? "" : "set", contentSetExplicit = true, representation = "Full" };
            public PlayStateValue CacheObservation(PlayHostRead? host, string root, long budget) => CacheSummary;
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

            public PlayerOverlayAttemptRead LastPlayerAttempt(string path) => Attempt(path);
            public PlayerLaunchRefusalNotice.Entry? PlayerLaunchRefusal() => Notice?.Read();
        }

        [Test]
        public void BothPlaySurfacesUseTheSameCacheObservation()
        {
            var summary = PlayStateValue.Known("Stale · 300 bytes including reservations");
            var view = PlayStateReader.Read(new Sources { CacheSummary = summary });

            Assert.That(view.Policy.CacheObservation, Is.SameAs(summary));
            Assert.That(PlayStateRows.Build(view).Single(row => row.Key == "Policy.CacheObservation").Text, Is.EqualTo(summary.Text));
            Assert.That(PlayStateRows.GameView(view).Single(row => row.Key == "Policy.CacheObservation").Text, Is.EqualTo(summary.Text));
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
                PlayEntryInterceptor.SaveAssetsResponseKey, PlayerObservationLocation.SessionKey, PlayerLaunchRefusalNotice.SessionKey, ContentAcquireOutcomes.SessionKey,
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
                var refusal = PlayRefusal.Create(PlayRefusalCode.PlayerStillObserved, "preserved AC5 notice");
                PlayerLaunchRefusalNotice.Session.Save(refusal, null);
                var expected = keys.Select(key => SessionState.GetString(key, "")).ToArray();
                for (var i = 0; i < 10; i++)
                {
                    var view = PlayStateReader.Read();
                    Assert.That(PlayStateRows.Build(view).Single(row => row.Key == "Player.LaunchRefusalReason").Text, Is.EqualTo(refusal.Reason));
                    Assert.That(PlayStateRows.GameView(view), Is.Not.Empty);
                    Assert.That(PlayEntryWindow.ToolbarLabel(), Is.Not.Empty);
                }

                Assert.That(keys.Select(key => SessionState.GetString(key, "")), Is.EqualTo(expected));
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
                Assert.That(admitted.state, Is.EqualTo(nameof(PlayEntryRecordState.StartupFailed)));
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

        [TestCase("Pending")]
        [TestCase("NewGeneration")]
        [TestCase("Corrupt")]
        [TestCase("Unreadable")]
        public void PlayerLaunchRefusalIsSeparateFromObservedAttempt(string scenario)
        {
            var root = Path.Combine(Path.GetTempPath(), "osm-r4-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var a = PlayerObservationLocation.Normalize(PlayerOverlayRecords.LastAttemptPath(Path.Combine(root, "a")));
            var bAccess = PlayHostFixture.Access(PlayHostFixture.Definition(Path.Combine(root, "b")));
            var host = bAccess.Read().Require();
            var b = PlayerObservationLocation.Normalize(PlayerOverlayRecords.LastAttemptPath(host.Player.ArtifactsRoot));
            var rawLocation = "";
            var locationWrites = 0;
            var locationErases = 0;
            var location = new PlayerObservationLocation(() => rawLocation,
                value => { locationWrites++; rawLocation = value; }, () => { locationErases++; rawLocation = ""; });
            var dialogs = new List<string>();
            var attemptWrites = 0;
            var locateCalls = 0;
            var rechecks = 0;
            var processChecks = 0;
            var installs = 0;
            var launches = 0;
            var timestamp = new DateTimeOffset(2026, 12, 24, 3, 4, 5, TimeSpan.Zero);
            string noticeJson = "";
            var noticeWrites = 0;
            var noticeErases = 0;
            var notice = new PlayerLaunchRefusalNotice(() => noticeJson,
                json => { noticeWrites++; noticeJson = json; }, () => { noticeErases++; noticeJson = ""; }, () => timestamp);
            var sources = new Sources
            {
                Location = location, Notice = notice, Registration = host, Attempt = PlayerOverlayRecords.ReadAttemptForObservation,
            };
            var ports = PlayerOverlayLaunch.ProductPorts(host, dialogs.Add);
            ports.ObservedLocation = () => (location.Read(out var problem)?.path, problem);
            ports.RecordPending = location.Write;
            ports.RecheckObserved = () =>
            {
                rechecks++;
                PlayerOverlayStartupObserver.PumpOnce(location, _ => { processChecks++; return PlayerProcessLiveness.Alive; },
                    _ => "", _ => 0, _ => throw new AssertionException("Unexpected terminal result"), _ => { });
            };
            ports.WriteAttempt = attempt => { attemptWrites++; PlayerOverlayRecords.WriteAttempt(b, attempt); };
            ports.StartProcess = _ => { launches++; throw new AssertionException("Player launched"); };
            ports.InstallBase = _ => { installs++; throw new AssertionException("Installed Player base"); };
            ports.LocatePlayer = () =>
            {
                locateCalls++;
                Assert.That(notice.Read(), Is.Null, "The old notice is cleared before LocatePlayer.");
                return PlayablePlayerChoice.NotFound("fixture has no Player");
            };
            try
            {
                location.Write(a, 42, "100");
                var prior = rawLocation;
                locationWrites = 0;
                var newGeneration = scenario == "NewGeneration";
                var pid = newGeneration ? 43 : 42;
                PlayerOverlayRecords.WriteAttempt(a, new PlayerOverlayAttempt
                {
                    outcome = nameof(PlayerOverlayOutcome.LaunchedWithoutOverlay),
                    startup = nameof(PlayerOverlayStartup.Pending),
                    pid = pid, launchedUtcTicks = newGeneration ? "200" : "100", processStartUtcTicks = "90",
                    playerLogPath = Path.Combine(root, "player.log"),
                });
                if (scenario == "Corrupt") File.WriteAllText(a, "{bad attempt");
                if (scenario == "Pending")
                    PlayerOverlayRecords.WriteAttempt(b, new PlayerOverlayAttempt { outcome = nameof(PlayerOverlayOutcome.Cancelled) });

                var aBefore = Snapshot(a);
                var bBefore = Snapshot(b);
                var unreadable = scenario is "Corrupt" or "Unreadable";
                using (var lockFile = scenario == "Unreadable" ? File.Open(a, FileMode.Open, FileAccess.Read, FileShare.None) : null)
                {
                    var expected = unreadable ? PlayRefusalCode.PlayerObservationRecordUnreadable : PlayRefusalCode.PlayerStillObserved;
                    ExpectPlayerStop(expected, a);
                    var result = PlayerOverlayLaunch.Launch(bAccess, _ => ports, notice, dialogs.Add)!;
                    Assert.That(result.Attempt.refusalCode, Is.EqualTo(expected.ToString()));
                    Assert.That(result.Attempt.detail, Does.Contain(a));
                    Assert.That(result.Attempt.nextAction, unreadable ? Does.Contain("move it aside") : Does.Contain("startup result"));
                    Assert.That(dialogs.Single(), Does.Contain(result.Attempt.detail).And.Contain(result.Attempt.nextAction));
                    Assert.That((rechecks, attemptWrites, locateCalls, locationErases, installs, launches), Is.EqualTo((1, 0, 0, 0, 0, 0)));
                    Assert.That(locationWrites, Is.EqualTo(newGeneration ? 1 : 0));
                    if (newGeneration) Assert.That(location.Read(out _)!.pid, Is.EqualTo(pid));
                    else Assert.That(rawLocation, Is.EqualTo(prior));

                    var checks = processChecks;
                    var savedNotice = noticeJson;
                    var rows = PlayStateRows.Build(PlayStateReader.Read(sources)).ToDictionary(row => row.Key);
                    for (var readIndex = 0; readIndex < 3; readIndex++)
                        Assert.That(PlayStateReader.Read(sources).Player.LaunchRefusalCode.Text, Is.EqualTo(expected.ToString()));
                    Assert.That((noticeWrites, noticeErases, noticeJson), Is.EqualTo((1, 0, savedNotice)));
                    Assert.That(rows["Player.Observation"].Text, Does.Contain(pid.ToString()));
                    Assert.That(rows["Player.LaunchRefusalCode"].Text, Is.EqualTo(expected.ToString()));
                    Assert.That(rows["Player.LaunchRefusalReason"].Text, Is.EqualTo(result.Attempt.detail));
                    Assert.That(rows["Player.LaunchRefusalNextAction"].Text, Is.EqualTo(result.Attempt.nextAction));
                    Assert.That(rows["Player.LaunchRefusalTime"].Text, Is.EqualTo(timestamp.ToString("O")));
                    Assert.That(rows["Player.LaunchRefusalRequest"].Text, Is.EqualTo(b));
                    if (unreadable)
                    {
                        Assert.That(rows["Player.Startup"].Kind, Is.EqualTo(PlayStateKind.Unreadable));
                        Assert.That(rows["Player.ObservationCode"].Text, Is.EqualTo(expected.ToString()));
                    }
                    else
                    {
                        Assert.That(rows["Player.AttemptSource"].Text, Is.EqualTo("Observed attempt: " + a));
                        Assert.That(rows["Player.AttemptPid"].Text, Is.EqualTo(pid.ToString()));
                        Assert.That(rows["Player.Startup"].Text, Is.EqualTo("Pending"));
                    }
                    Assert.That((rechecks, processChecks, attemptWrites), Is.EqualTo((1, checks, 0)));
                }
                Assert.That(Snapshot(a), Is.EqualTo(aBefore));
                Assert.That(Snapshot(b), Is.EqualTo(bBefore));

                if (scenario == "Corrupt")
                {
                    var moved = a + ".saved";
                    File.Move(a, moved);
                    ExpectPlayerStop(PlayRefusalCode.NoPlayablePlayer);
                    PlayerOverlayLaunch.Launch(bAccess, _ => ports, notice, dialogs.Add);
                    Assert.That((attemptWrites, locateCalls, locationErases), Is.EqualTo((1, 1, 1)));
                    Assert.That(Snapshot(moved), Is.EqualTo(aBefore));
                    Assert.That(PlayStateReader.Read(sources).Player.LastAttempt.Text, Is.EqualTo("NoPlayablePlayer"));
                }

                if (scenario == "Pending")
                {
                    // Same-root launch: the new recorded refusal has no process and does not belong to A's observation.
                    ports.RecordPath = () => a;
                    ports.WriteAttempt = attempt => PlayerOverlayRecords.WriteAttempt(a, attempt);
                    ExpectPlayerStop(PlayRefusalCode.NoPlayablePlayer);
                    PlayerOverlayLaunch.Launch(bAccess, _ => ports, notice, dialogs.Add);
                    var view = PlayStateReader.Read(sources).Player;
                    Assert.That(view.Observation.Text, Is.EqualTo("Observing PID 42"));
                    Assert.That(view.AttemptSource.Text, Is.EqualTo("Latest recorded attempt: " + a));
                    Assert.That(view.AttemptPid.Kind, Is.EqualTo(PlayStateKind.Unset));
                    Assert.That(view.RefusalCode.Text, Is.EqualTo("NoPlayablePlayer"));
                    Assert.That(view.Startup.Text, Is.EqualTo("NotStarted"));
                    Assert.That(view.LaunchRefusalCode.Kind, Is.EqualTo(PlayStateKind.Unset));
                }
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void PlayerLaunchRefusalNoticeFollowsEditorSession()
        {
            var key = PlayerLaunchRefusalNotice.SessionKey;
            var oldValue = SessionState.GetString(key, "");
            var rawLocation = "";
            var a = Path.Combine(Path.GetTempPath(), "fixture-a", "last-attempt.json");
            var location = new PlayerObservationLocation(() => rawLocation, value => rawLocation = value, () => rawLocation = "");
            location.Write(a, 42, "100");
            var sources = new Sources
            {
                Location = location,
                Attempt = _ => new(PlayerOverlayAttemptReadKind.Found, new PlayerOverlayAttempt
                    { pid = 42, launchedUtcTicks = "100", startup = "Pending" }, ""),
            };
            var timestamp = new DateTimeOffset(2026, 12, 24, 13, 0, 0, TimeSpan.Zero);
            var notice = PlayerLaunchRefusalNotice.ForEditorSession(() => timestamp);
            sources.Notice = notice;
            var dialogs = 0;
            PlayerOverlayLaunchPorts NeverCreate(PlayEntryHost _) => throw new AssertionException("Created a Player port for a non-Ready host");
            void ShowDialog(string _) { dialogs++; Assert.That(notice.Read(), Is.Not.Null, "save before dialog"); }
            try
            {
                notice.Clear();
                Assert.That(PlayStateReader.Read(sources).Player.LaunchRefusalCode.Kind, Is.EqualTo(PlayStateKind.Unset));
                var invalid = new PlayHostAccess(null);
                sources.HostOverride = invalid.Read();
                ExpectPlayerStop(PlayRefusalCode.HostInvalid);
                Assert.That(PlayerOverlayLaunch.Launch(invalid, NeverCreate, notice, ShowDialog), Is.Null);
                var invalidJson = SessionState.GetString(key, "");
                Assert.That(invalidJson, Is.Not.Empty);
                var unadopted = new PlayHostAccess(() => PlayHostRegistration.NotAdopted);
                Assert.That(PlayerOverlayLaunch.Launch(unadopted, NeverCreate, notice, ShowDialog), Is.Null);
                Assert.That((SessionState.GetString(key, ""), dialogs), Is.EqualTo((invalidJson, 1)));

                PlayHostAccess? registering = null;
                timestamp = timestamp.AddMinutes(1);
                registering = new PlayHostAccess(() =>
                {
                    sources.HostOverride = registering!.Read();
                    Assert.That(sources.HostOverride.State, Is.EqualTo(PlayHostState.NotReady));
                    ExpectPlayerStop(PlayRefusalCode.HostNotReady);
                    Assert.That(PlayerOverlayLaunch.Launch(registering!, NeverCreate, notice, ShowDialog), Is.Null);
                    return PlayHostRegistration.NotAdopted;
                });
                Assert.That(registering.Read().State, Is.EqualTo(PlayHostState.Unadopted));
                var replacement = SessionState.GetString(key, "");
                Assert.That(replacement, Is.Not.Empty.And.Not.EqualTo(invalidJson));
                sources.Notice = PlayerLaunchRefusalNotice.ForEditorSession(() => throw new AssertionException("Read asked for time"));
                var view = PlayStateReader.Read(sources);
                Assert.That(view.Player.Observation.Text, Is.EqualTo("Observing PID 42"));
                Assert.That(view.Player.Startup.Text, Is.EqualTo("Pending"));
                Assert.That(view.Player.LaunchRefusalCode.Text, Is.EqualTo("HostNotReady"));
                Assert.That(view.Player.LaunchRefusalRequest.Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
                Assert.That(view.Player.LaunchRefusalTime.Text, Is.EqualTo(timestamp.ToString("O")));
                var fresh = PlayHostFixture.IsolatedPlayerNotice();
                Assert.That(fresh.Read(), Is.Null);

                // A broken observation location remains a separate diagnostic from the previous request.
                rawLocation = "{bad observation";
                var ready = PlayHostAccess.Default;
                var ports = PlayerOverlayLaunch.ProductPorts(ready.Read().Require(), ShowDialog);
                ports.ObservedLocation = () => (location.Read(out var problem)?.path, problem);
                ports.LocatePlayer = () => throw new AssertionException("A broken location was admitted");
                timestamp = timestamp.AddMinutes(1);
                ExpectPlayerStop(PlayRefusalCode.PlayerObservationUnreadable);
                PlayerOverlayLaunch.Launch(ready, _ => ports, notice, ShowDialog);
                var brokenLocation = PlayStateReader.Read(sources).Player;
                Assert.That(brokenLocation.Observation.Kind, Is.EqualTo(PlayStateKind.Unreadable));
                Assert.That(brokenLocation.ObservationCode.Text, Is.EqualTo("PlayerObservationUnreadable"));
                Assert.That(brokenLocation.LaunchRefusalCode.Text, Is.EqualTo("PlayerObservationUnreadable"));
                Assert.That(brokenLocation.LaunchRefusalTime.Text, Is.EqualTo(timestamp.ToString("O")));
                Assert.That(rawLocation, Is.EqualTo("{bad observation"));
                PlayEntryWindow.DiscardObservation(location, () => true, location.EraseUnreadable);
                Assert.That(rawLocation, Is.Empty);
                Assert.That(PlayStateReader.Read(sources).Player.LaunchRefusalTime.Text, Is.EqualTo(timestamp.ToString("O")));
                location.Write(a, 42, "100");

                SessionState.SetString(key, "{broken");
                var broken = PlayStateReader.Read(sources).Player;
                Assert.That(broken.LaunchRefusalCode.Kind, Is.EqualTo(PlayStateKind.Unreadable));
                Assert.That(broken.Startup.Text, Is.EqualTo("Pending"));
                Assert.That(SessionState.GetString(key, ""), Is.EqualTo("{broken"));
            }
            finally
            {
                if (oldValue.Length == 0) SessionState.EraseString(key);
                else SessionState.SetString(key, oldValue);
            }
        }

        private static (DateTime Modified, string Bytes)? Snapshot(string path) =>
            File.Exists(path) ? (File.GetLastWriteTimeUtc(path), Convert.ToBase64String(File.ReadAllBytes(path))) : null;

        private static void ExpectPlayerStop(PlayRefusalCode code, string detail = "") =>
            LogAssert.Expect(LogType.Error, new Regex(@"(?s)^\[PlayerOverlay\].*" + code + ".*" + Regex.Escape(detail)
                + ".*" + Regex.Escape(PlayRefusal.NextActionFor(code))));

        [Test]
        public void UnreadablePlayerLocationCanBeDiscarded()
        {
            var value = "{broken";
            var erases = 0;
            var location = new PlayerObservationLocation(() => value, text => value = text, () => { erases++; value = ""; });
            var sources = new Sources { Location = location };
            var player = PlayStateReader.Read(sources).Player;
            Assert.That(player.Observation.Kind, Is.EqualTo(PlayStateKind.Unreadable));
            Assert.That(player.ObservationCode.Text, Is.EqualTo(nameof(PlayRefusalCode.PlayerObservationUnreadable)));
            Assert.That(player.ObservationNextAction.Text, Does.Contain("OneStarMaker/Play Entry").And.Not.Contain("restart"));

            var eraseCalls = 0;
            void EraseUnreadable()
            {
                eraseCalls++;
                location.EraseUnreadable();
            }
            PlayEntryWindow.DiscardObservation(location, () => false, EraseUnreadable);
            Assert.That((eraseCalls, erases), Is.EqualTo((0, 0)));
            PlayEntryWindow.DiscardObservation(location, () => true, EraseUnreadable);
            Assert.That((eraseCalls, erases), Is.EqualTo((1, 1)));
            var attempts = 0;
            var ports = new PlayerOverlayLaunchPorts
            {
                ObservedLocation = () => { var entry = location.Read(out var problem); return (entry?.path, problem); },
                LocatePlayer = () => { attempts++; return PlayablePlayerChoice.NotFound("fixture"); },
            };
            PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(attempts, Is.EqualTo(1));

            location.Write(Path.Combine(Path.GetTempPath(), "last-attempt.json"), 123, "42");
            eraseCalls = 0;
            PlayEntryWindow.DiscardObservation(location, () => throw new AssertionException("Readable location prompted."), EraseUnreadable);
            Assert.That((eraseCalls, erases), Is.EqualTo((0, 1)));
            Assert.That(location.Read(out _), Is.Not.Null);
            value = JsonUtility.ToJson(new PlayerObservationLocation.Entry { path = Path.GetTempPath(), launchedUtcTicks = "42" });
            Assert.That(PlayStateReader.Read(sources).Player.Observation.Kind, Is.EqualTo(PlayStateKind.Unreadable));
        }
    }
}
