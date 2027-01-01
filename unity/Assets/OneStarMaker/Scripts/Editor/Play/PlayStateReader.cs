#nullable enable

using OneStarMaker.Editor.Play.Player;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static OneStarMaker.Editor.Play.PlayStateKind;

namespace OneStarMaker.Editor.Play
{
    internal interface IPlayStateSources
    {
        PlayHostRead Host();
        string? StoredRoute();
        string? StoredRunPurpose();
        ContentOriginSettings.Resolved Origin(PlayEntryHost host);
        ContentDeliveryWindow.Settings Delivery(PlayEntryHost? host);
        PlayStateValue CacheObservation(PlayHostRead? host, string root, long budget);
        ContentPinRead Pin(string declaration);
        ContentBaseSelectionRead SelectedBase(string cacheRoot, string declaration);
        string RecordJson();
        bool Playing();
        string ActiveAdmissionId();
        bool Acquiring();
        ContentAcquireProgressView AcquireProgress();
        ContentAcquireOutcome? IndependentAcquireResult();
        PlayEntryVerifyReservation.SavedRefusal? VerifyRefusal();
        (PlayerObservationLocation.Entry? Entry, string Problem) Observation();
        PlayerOverlayAttemptRead LastPlayerAttempt(string path);
        PlayerLaunchRefusalNotice.Entry? PlayerLaunchRefusal();
    }

    internal static class PlayStateReader
    {
        private sealed class EditorSources : IPlayStateSources
        {
            public PlayHostRead Host() => PlayHostAccess.Default.Read();
            public string? StoredRoute() => PlayEntrySettings.StoredRoute;
            public string? StoredRunPurpose() => PlayEntrySettings.StoredRunPurpose;
            public ContentOriginSettings.Resolved Origin(PlayEntryHost host) =>
                ContentOriginSettings.Resolve(ContentOriginSettings.SettingsPath, Path.GetFullPath(host.DefaultOriginRoot));
            public ContentDeliveryWindow.Settings Delivery(PlayEntryHost? host) =>
                ContentDeliverySettings.Read(ContentDeliverySettings.SettingsPath, host);
            public PlayStateValue CacheObservation(PlayHostRead? host, string root, long budget) =>
                CacheWindowController.Summary(host, root, budget);
            public ContentPinRead Pin(string declaration) =>
                ContentPinFile.Read(ContentPinFile.DefaultPath, declaration, VerifyPlayLauncher.Target);
            public ContentBaseSelectionRead SelectedBase(string cacheRoot, string declaration) =>
                ContentBaseSelection.Read(ContentBaseSelection.DefaultPath, cacheRoot, declaration, VerifyPlayLauncher.Target);
            public string RecordJson() => PlayEntryRecord.LoadJson();
            public bool Playing() => EditorApplication.isPlaying;
            public string ActiveAdmissionId() => PlayEntryRecord.ActiveAdmissionId;
            public bool Acquiring() => ContentAcquireLauncher.IsRunning;
            public ContentAcquireProgressView AcquireProgress() => ContentAcquireLauncher.Progress;
            public ContentAcquireOutcome? IndependentAcquireResult() =>
                ContentAcquireLauncher.LastResult is { } last && last.trigger != ContentAcquireTriggers.PlayEntry
                    ? last : ContentAcquireOutcomes.Session.LastIndependentResult();
            public PlayEntryVerifyReservation.SavedRefusal? VerifyRefusal() => PlayEntryVerifyReservation.ReadRefusal();
            public (PlayerObservationLocation.Entry? Entry, string Problem) Observation()
            {
                var entry = PlayerObservationLocation.Session.Read(out var problem);
                return (entry, problem);
            }

            public PlayerOverlayAttemptRead LastPlayerAttempt(string path) => PlayerOverlayRecords.ReadAttemptForObservation(path);
            public PlayerLaunchRefusalNotice.Entry? PlayerLaunchRefusal() => PlayerLaunchRefusalNotice.Session.Read();
        }

        internal static PlayStateView Read() => Read(new EditorSources());

        internal static PlayStateView Read(IPlayStateSources sources)
        {
            var view = new PlayStateView();
            var host = Try(sources.Host, out var hostError);
            var policy = view.Policy;
            policy.Host = hostError ?? (host == null ? PlayStateValue.Unset : PlayStateValue.Known(host.State.ToString(), host.Refusal?.ForDisplay() ?? ""));
            var route = Try(sources.StoredRoute, out var routeError);
            policy.Route = routeError ?? (string.IsNullOrEmpty(route) ? PlayStateValue.Known(nameof(PlayEntryRoute.Source), "Default route")
                : Enum.TryParse<PlayEntryRoute>(route, out var parsed) && Enum.IsDefined(typeof(PlayEntryRoute), parsed)
                    ? Value(parsed.ToString()) : Unknown(Invalid, "Unrecognized stored route: " + route));

            var purpose = Try(sources.StoredRunPurpose, out var purposeError);
            var registration = host?.Host;
            policy.RunPurpose = purposeError ?? (registration == null ? Unknown(Unconfirmed, "Play entry host is unavailable.")
                : string.IsNullOrEmpty(purpose) ? PlayStateValue.Known(registration.Default.Name, "Host default")
                : registration.TryFind(purpose, out _) ? Value(purpose) : Unknown(Invalid, "Unregistered declaration: " + purpose));
            var declaration = registration == null ? null : registration.TryFind(purpose, out var selected) ? selected?.Name : registration.Default.Name;
            if (registration != null)
            {
                var origins = Try(() => sources.Origin(registration), out var originError);
                if (originError != null) policy.OriginRoot = policy.LanBase = originError;
                else
                {
                    policy.OriginRoot = origins.RootProblem == null ? Value(origins.Root) : Unknown(origins.Unreadable ? Unreadable : Invalid, origins.RootProblem);
                    policy.LanBase = origins.LanProblem == null ? Value(origins.LanBaseUrl) : Unknown(origins.Unreadable ? Unreadable : Invalid, origins.LanProblem);
                }
            }
            else policy.OriginRoot = policy.LanBase = Unknown(Unconfirmed, "Play entry host is unavailable.");

            var delivery = Try(() => sources.Delivery(registration), out var deliveryError);
            if (deliveryError != null)
                policy.CacheRoot = policy.Budget = policy.ContentSet = policy.Representation = deliveryError;
            else if (delivery != null)
            {
                policy.CacheRoot = Value(VerifyPlayLauncher.ResolveCacheRoot(delivery.cacheRoot));
                policy.Budget = Value(delivery.budget);
                policy.CacheObservation = Try(() => sources.CacheObservation(host, policy.CacheRoot.Text, delivery.budget), out var cacheError)
                    ?? cacheError ?? PlayStateValue.Unset;
                policy.ContentSet = Setting(delivery.contentSet, delivery.contentSetExplicit);
                policy.Representation = Setting(delivery.representation, delivery.representationExplicit);
            }

            if (purposeError != null) policy.Pin = policy.Base = purposeError;
            else if (declaration != null)
            {
                var pin = Try(() => sources.Pin(declaration), out var pinError);
                policy.Pin = pinError ?? (pin == null ? PlayStateValue.Unset : pin.Problem.Length != 0 ? Unknown(Unreadable, pin.Problem)
                    : pin.Pin == null ? PlayStateValue.Unset : Value(pin.Pin.Revision + " (" + pin.Pin.ManifestSha256 + ")"));
                if (policy.CacheRoot.Kind == Known)
                {
                    var selectedBase = Try(() => sources.SelectedBase(policy.CacheRoot.Text, declaration), out var baseError);
                    policy.Base = baseError ?? (selectedBase == null ? PlayStateValue.Unset : selectedBase.Problem.Length != 0
                        ? Unknown(Unreadable, selectedBase.Problem)
                        : selectedBase.Entry == null ? PlayStateValue.Unset
                        : Value(selectedBase.Entry.revision + " (" + selectedBase.Entry.manifestSha256 + ")"));
                }
                else policy.Base = Unknown(Unconfirmed, "The selected base depends on the cache root.");
            }

            ReadRecord(sources, view);
            ReadOperations(sources, view.Operations);
            ReadPlayer(sources, registration, view.Player);
            return view;
        }

        private static void ReadRecord(IPlayStateSources sources, PlayStateView view)
        {
            var record = view.Record;
            var json = Try(sources.RecordJson, out var readError);
            var document = readError == null && json is { Length: > 0 }
                ? Try(() => PlayEntryRecord.Parse(json), out readError) : null;
            if (document?.record == null || document.policy == null || string.IsNullOrWhiteSpace(document.record.state))
            {
                record.Membership = readError ?? (string.IsNullOrEmpty(json) ? PlayStateValue.Unset : Unknown(Unreadable, "The Play record is malformed."));
                record.State = record.Membership;
                return;
            }

            var saved = document.record;
            var policy = document.policy;
            var playing = Try(sources.Playing, out var playingError);
            var admission = Try(sources.ActiveAdmissionId, out var admissionError);
            record.Membership = saved.observing
                ? playingError ?? admissionError ?? (playing && PlayEntryRecord.HasEntered(saved)
                    && !string.IsNullOrEmpty(admission) && admission == saved.admissionId
                        ? Value("現 Play") : Unknown(Unconfirmed, "An active admission has not been confirmed."))
                : Value(PlayEntryRecord.HasEntered(saved) ? "前回の Play" : "未入場");
            record.State = Value(saved.state);
            record.PressedAt = saved.pressedUtcTicks > 0 && saved.pressedUtcTicks <= DateTime.MaxValue.Ticks
                ? Value(new DateTime(saved.pressedUtcTicks, DateTimeKind.Utc).ToString("O")) : PlayStateValue.Unset;
            record.Route = Value(policy.route);
            record.RunPurpose = Value(policy.runPurpose);
            if (policy.route == nameof(PlayEntryRoute.Source)) record.Supply = Unknown(NotApplicable, "Source uses no shared build.");
            else if (!string.IsNullOrEmpty(policy.supply)) record.Supply = Value(policy.supply);
            record.SelectionOrigin = Value(saved.selectionOrigin);
            record.EffectiveMode = Value(saved.effectiveMode);
            record.PlanRule = Value(policy.rule);
            record.PlanAction = Value(policy.action);
            record.PlacedKeys = Value(string.Join("\n", policy.placedKeys ?? Array.Empty<string>()));
            record.Initializer = Unknown(Unconfirmed, "Runtime logs cannot confirm initializer success.");
            record.DirectorySealed = string.IsNullOrEmpty(saved.sealedLog) ? Unknown(Unconfirmed, "Directory sealing was not observed.") : Value("Observed");
            record.VariantProfile = string.IsNullOrEmpty(policy.action) ? PlayStateValue.Unset : Value(saved.variantProfileActive ? "Active" : "Inactive");
            record.Reason = Value(policy.reason);
            record.PlannedRevision = saved.effectiveMode == PlayEntryDecision.Addressables
                ? Unknown(NotApplicable, "Source uses Addressables and has no planned content revision.")
                : string.IsNullOrEmpty(saved.revision) || saved.revision == PlayEntryRecord.Unknown
                    ? Unknown(Unconfirmed, "The Play plan did not resolve a revision.") : Value(saved.revision);
            record.Form = Value(saved.contentForm);
            record.Digest = Value(saved.candidateDigest);
            record.CandidateOrigin = Value(saved.candidateSource);
            var wired = saved.wired;
            var wiredState = record.Membership.Text == "未入場" ? Unknown(NotApplicable, "Play was not entered.")
                : saved.effectiveMode == PlayEntryDecision.Addressables ? Unknown(NotApplicable, "Source uses Addressables.")
                : wired?.state == "unreadable" ? Unknown(Unreadable, "Malformed ContentResolution row: " + wired.reason)
                : wired?.state == "wired" ? null : Unknown(Unconfirmed,
                    wired?.state == "unconfirmed" ? wired.reason : "No runtime wiring row was observed.");
            record.WiredProvider = wiredState ?? Value(wired?.provider);
            record.WiredContentSet = wiredState ?? Value(wired?.contentSet);
            record.WiredRevision = wiredState ?? Value(wired?.revision);
            record.WiredManifest = wiredState ?? Value(wired?.manifestSha256);
            record.WiredOverlay = wiredState ?? (string.IsNullOrEmpty(wired?.overlayProvider)
                ? Unknown(NotApplicable, "No overlay provider was wired.") : Value(wired!.overlayProvider));

            var acquisition = saved.acquisition;
            if (acquisition != null && !acquisition.IsEmpty)
            {
                record.AcquisitionTrigger = Value(acquisition.trigger);
                record.AcquisitionOperation = acquisition.operation > 0 ? Value(acquisition.operation) : PlayStateValue.Unset;
                record.AcquisitionStart = Value(acquisition.startKind);
                record.AcquisitionState = string.IsNullOrEmpty(acquisition.state)
                    ? (saved.state == nameof(PlayEntryRecordState.Acquiring) ? Unknown(Pending, "The press is waiting for acquisition.")
                        : Unknown(Unconfirmed, "No completed acquisition for this press was observed.")) : Value(acquisition.state);
                record.AcquisitionReason = Value(acquisition.reason);
                record.AcquisitionAttempts = Value(string.Join("\n", (acquisition.attempts ?? Array.Empty<ContentAcquireOutcome.Attempt>())
                    .Select(attempt => attempt.stage + " " + attempt.origin + ": " + attempt.outcome + " " + attempt.reason)));
                record.AcquisitionTargetOrigin = Value(acquisition.targetOrigin);
                record.AcquisitionBytesOrigin = Value(acquisition.bytesOrigin);
                record.AcquisitionNextAction = Value(acquisition.nextAction);
            }
            record.Match = saved.overlayCheck switch
            {
                PlayEntryRecord.OverlayUnconfirmed => Unknown(Unconfirmed, "The overlay match could not be confirmed."),
                "" or null when policy.rule != nameof(PlayEntryRule.LocalEditsRoute) || string.IsNullOrEmpty(policy.overlay?.identity) =>
                    Unknown(NotApplicable, "The Play did not request a matching overlay."),
                "" or null when saved.state == nameof(PlayEntryRecordState.NotEntered) => Value(saved.state),
                "" or null => Unknown(Unconfirmed, "The overlay match has not been observed."),
                _ => Value(saved.overlayCheck),
            };
            record.CopiesRemoved = string.IsNullOrEmpty(saved.copiesRemoved)
                ? Unknown(Unconfirmed, "Removal of the copies has not been observed.") : Value(saved.copiesRemoved);
            if (PlayEntryRecord.HasEntered(saved) || saved.observing)
            {
                const string logNote = "Editor and runtime log sources are counted together.";
                record.ErrorCount = PlayStateValue.Known(saved.errorCount.ToString(CultureInfo.InvariantCulture), logNote);
                record.ExceptionCount = PlayStateValue.Known(saved.exceptionCount.ToString(CultureInfo.InvariantCulture), logNote);
                record.FirstFailure = string.IsNullOrEmpty(saved.firstFailure) ? Unknown(Unconfirmed, "No failure observed. " + logNote)
                    : PlayStateValue.Known(saved.firstFailure, logNote);
            }
            else record.ErrorCount = record.ExceptionCount = record.FirstFailure = Unknown(NotApplicable, "Play was not entered.");

            record.Retention = Value(saved.retentionStatus);
            record.RefusalCode = Value(saved.refusalCode);
            record.NextAction = Value(saved.nextAction);
            record.RefusalTier = Value(saved.refusalTier);
            view.AvailableRecoveries = PlayEntryRecord.AvailableRecoveries(document);
            view.PressId = saved.pressId ?? "";
            view.LegacyRecord = string.IsNullOrEmpty(saved.pressId) ? json ?? "" : "";
            view.RecoveryDeclaration = policy.runPurpose ?? "";
            record.Recoveries = view.AvailableRecoveries == PlayEntryRecovery.None
                ? Unknown(NotApplicable, "This press has no available recovery.") : Value(view.AvailableRecoveries.ToString());
            record.RecoveryTaken = saved.recoveryTaken ? Value("Yes") : Value("No");
            record.Warnings = Value(string.Join("\n", policy.warnings ?? Array.Empty<string>()));
            record.Snapshot = Value(string.Join("\n", (policy.snapshot ?? Array.Empty<PlayEntryRecord.SnapshotScene>())
                .Where(scene => scene != null).Select(scene => scene.identity + (scene.active ? " (active)" : "") +
                    " from " + scene.sourcePath + (scene.dirty ? " (dirty)" : "") + " SHA-256 " + scene.sha256)));
            record.Intake = Value(string.Join(", ", saved.intake ?? Array.Empty<string>()));
            record.SceneOrigins = Value(string.Join("\n", (saved.origins ?? Array.Empty<PlayEntryRecord.SceneOrigin>())
                .Where(origin => origin != null).Select(origin => origin.identity + ": " + origin.origin + " (" + origin.path + ")")));
            var overlay = policy.overlay;
            if (overlay != null && !string.IsNullOrEmpty(overlay.state))
            {
                var roots = overlay.unbuildable ?? Array.Empty<PlayEntryRecord.UnbuildableRoot>();
                record.Overlay = Value(string.Join("\n", new[] { overlay.state, overlay.identity, overlay.contentPath,
                    overlay.reuseRecordFailure, saved.overlayRegistered, saved.overlayRegisteredBaseRevision, saved.overlayRegisteredPath }
                    .Concat(PlayEntryRecord.SupplyOf(policy) == policy.runPurpose ? Array.Empty<string>() : new[]
                    {
                        "Roots in the overlay: " + overlay.overlayRoots,
                        "Roots outside the selected scope that do not reflect your edits: " +
                        roots.Count(root => root != null && PlayEntryOverlay.IsOutOfScope(root.reason)),
                    })
                    .Concat(roots.Where(root => root != null).Select(root => root.group + " " + root.logicalKey + ": " + root.reason))
                    .Where(value => !string.IsNullOrWhiteSpace(value))));
            }
        }

        private static void ReadOperations(IPlayStateSources sources, PlayStateView.OperationsFields operations)
        {
            var acquiring = Try(sources.Acquiring, out var acquireError);
            operations.Running = acquireError ?? (acquiring ? Unknown(Pending, "Content acquisition is in progress.") : Value("Idle"));
            if (acquiring)
            {
                var progress = Try(sources.AcquireProgress, out var progressError);
                var pending = Unknown(Pending, "The acquisition has not reported progress.");
                var waiting = progress == null || progress.originId.Length == 0;
                operations.ProgressOperation = progressError ?? (progress == null ? pending : Value(progress.operation));
                operations.ProgressOrigin = progressError ?? (waiting ? pending : Value(progress!.originId));
                operations.DeliveredBytes = progressError ?? (waiting ? pending : Value(progress!.deliveredBytes));
                operations.TotalBytes = progressError ?? (waiting ? pending : Value(progress!.totalBytes));
                var noUnit = string.IsNullOrEmpty(progress?.unit);
                var unitState = waiting || progress?.originId == "units" ? pending
                    : Unknown(NotApplicable, "Revision acquisition has no individual units.");
                operations.Unit = progressError ?? (noUnit ? unitState : Value(progress!.unit));
                operations.UnitPosition = progressError ?? (noUnit ? unitState : Value(progress!.unitPosition));
                operations.UnitCount = progressError ?? (noUnit ? unitState : Value(progress!.unitCount));
                operations.UnitDeliveredBytes = progressError ?? (noUnit ? unitState : Value(progress!.unitDeliveredBytes));
                operations.UnitTotalBytes = progressError ?? (noUnit ? unitState : Value(progress!.unitTotalBytes));
            }
            var last = Try(sources.IndependentAcquireResult, out var outcomeError);
            var description = Try(() => last == null ? null : ContentAcquireLauncher.Describe(last), out var descriptionError);
            operations.AcquisitionResult = outcomeError ?? descriptionError ?? Value(description);
            operations.AcquisitionCode = outcomeError ?? Value(last?.refusalCode);
            operations.AcquisitionNextAction = outcomeError ?? Value(last?.nextAction);
            var verify = Try(sources.VerifyRefusal, out var verifyError);
            operations.VerifyTime = verifyError ?? Value(verify?.timestamp);
            operations.VerifyDeclaration = verifyError ?? (verify != null && string.IsNullOrEmpty(verify.declaration)
                ? Unknown(Unconfirmed, "The published declaration was not confirmed.") : Value(verify?.declaration));
            operations.VerifyCode = verifyError ?? Value(verify?.code);
            operations.VerifyReason = verifyError ?? Value(verify?.reason);
            operations.VerifyNextAction = verifyError ?? Value(verify?.nextAction);
        }

        private static void ReadPlayer(IPlayStateSources sources, PlayEntryHost? host, PlayStateView.PlayerFields player)
        {
            var notice = Try(sources.PlayerLaunchRefusal, out var noticeError);
            player.LaunchRefusalCode = noticeError ?? Value(notice?.code);
            player.LaunchRefusalReason = noticeError ?? Value(notice?.reason);
            player.LaunchRefusalNextAction = noticeError ?? Value(notice?.nextAction);
            player.LaunchRefusalTime = noticeError ?? Value(notice?.timestamp);
            player.LaunchRefusalRequest = noticeError ?? (notice != null && string.IsNullOrEmpty(notice.requestedRecordPath)
                ? Unknown(Unconfirmed, "The requested record location was not resolved.") : Value(notice?.requestedRecordPath));

            var observation = Try(sources.Observation, out var observationError);
            if (observationError != null || !string.IsNullOrEmpty(observation.Problem))
            {
                var refusal = PlayRefusal.Create(PlayRefusalCode.PlayerObservationUnreadable, observationError?.Note ?? observation.Problem);
                player.Observation = observationError ?? Unknown(Unreadable, observation.Problem);
                player.ObservationCode = Value(refusal.Code.ToString());
                player.ObservationNextAction = Value(refusal.NextAction);
            }
            else player.Observation = observation.Entry == null ? Value("No active observation") : Value("Observing PID " + observation.Entry.pid);
            var path = observation.Entry?.path ?? (host?.Player is { } layout ? PlayerOverlayRecords.LastAttemptPath(layout.ArtifactsRoot) : null);
            if (path == null) return;
            var attempt = Try(() => sources.LastPlayerAttempt(path), out var attemptError);
            var problem = attemptError ?? (attempt.Kind is PlayerOverlayAttemptReadKind.Corrupt or PlayerOverlayAttemptReadKind.Unreadable
                ? Unknown(Unreadable, attempt.Problem) : null);
            player.LastAttempt = problem ?? Value(attempt.Attempt?.outcome);
            player.Startup = problem ?? Value(attempt.Attempt?.startup);
            var saved = attempt.Attempt;
            player.LastReason = problem ?? Value(string.IsNullOrEmpty(saved?.startupReason) ? saved?.detail : saved!.startupReason);
            if (saved != null)
            {
                player.AttemptSource = Value((observation.Entry?.IsSameGeneration(saved) == true
                    ? "Observed attempt: " : "Latest recorded attempt: ") + path);
                if (saved.pid > 0) player.AttemptPid = Value(saved.pid);
                if (long.TryParse(saved.launchedUtcTicks, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
                    && ticks > 0 && ticks <= DateTime.MaxValue.Ticks)
                    player.AttemptTime = Value(new DateTime(ticks, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture));
            }
            if (observation.Entry != null && problem != null)
            {
                player.ObservationCode = Value(nameof(PlayRefusalCode.PlayerObservationRecordUnreadable));
                player.ObservationNextAction = Value(PlayRefusal.NextActionFor(PlayRefusalCode.PlayerObservationRecordUnreadable));
            }
            player.RefusalCode = Value(saved?.refusalCode);
            player.NextAction = Value(saved?.nextAction);
        }

        private static PlayStateValue Setting(string? value, bool explicitValue) => explicitValue && string.IsNullOrWhiteSpace(value)
            ? Unknown(Invalid, PlayRefusal.NextActionFor(PlayRefusalCode.ExplicitEmptySetting)) : Value(value);
        private static PlayStateValue Value(string? value) => string.IsNullOrWhiteSpace(value) ? PlayStateValue.Unset : PlayStateValue.Known(value!);
        private static PlayStateValue Value(long value) => Value(value.ToString(CultureInfo.InvariantCulture));
        private static PlayStateValue Unknown(PlayStateKind kind, string note) => PlayStateValue.Unknown(kind, note);

        private static T? Try<T>(Func<T> read, out PlayStateValue? error)
        {
            try { error = null; return read(); }
            catch (Exception ex)
            {
                error = Unknown(Unreadable, string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message);
                return default;
            }
        }
    }
}
