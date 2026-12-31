#nullable enable

using System;

namespace OneStarMaker.Editor.Play
{
    // Persisted by name. Append codes so historical refusals keep their meaning.
    public enum PlayRefusalCode
    {
        ScenesWouldBeReused,
        AddressablesSettingsMissing,
        VariantProfileActive,
        DeliveryLedgerActive,
        EnvironmentVariablesSet,
        CommandLineKeysSet,
        AppConfigKeysSet,
        SceneReloadDisabled,
        PlayModeStartSceneSet,
        NoCompatibleCandidate,
        AcquisitionRunning,
        NothingToCarry,
        UnsavedScenes,
        UiCommonOpen,
        DuplicateSceneNames,
        SnapshotReleased,
        AcquisitionRefused,
        DeclarationUnregistered,
        DeliveryLedgerIncomplete,
        DeliveryLedgerRouteInvalid,
        ScriptCompileErrors,
        EditorStateChangedWhileWaiting,
        ContentSettingsChangedWhileWaiting,
        AcquisitionOutcomeUnavailable,
        WaitAbandoned,
        ReloadInterruptedWait,
        ReloadInterruptedPlay,
        PlaySettingsReplaced,
        SelectionChanged,
        SceneResourceMapMissing,
        CompilingOrImporting,
        UnsavedAssetsCancelled,
        HostNotReady,
        HostInvalid,
        Unexpected,
        ReloadInProgress,
        PlayInProgress,
        HostUnadopted,
        PinUnreadable,
        OtherAcquisitionRunning,
        AcquireSettingsUnknown,
        AcquireRequestInvalid,
        CancelledByReload,
        Cancelled,
        NoInstalledContent,
        AcquireTargetNotFound,
        AcquireIntegrityFailure,
        AcquireTargetUnusable,
        AcquireArrivalDigestConflict,
        AcquireArrivalFailed,
        AcquireUnitIndexUnavailable,
        AcquireUnitIndexInvalid,
        AcquireUnitFailed,
        AcquireUnitsIncomplete,
        AcquireWorkerFailed,
        VerifyAlreadyReserved,
        RunPurposeChanged,
        VerifyBusy,
        PlayEntryBusy,
        DeclarationChanged,
        VerifyBuildFailed,
        VerifyPublishFailed,
        VerifyInstallFailed,
        VerifyBridgeFailed,
        VerifyEnterPlayFailed,
        PublishedResultMissing,
        PublishedResultUnreadable,
        PublishedResultIncomplete,
        PublishedBatchFailed,
        PublishedDirectoryNotSelected,
        PublishedManifestMissing,
        PublishedManifestUnreadable,
        PublishedResultMismatch,
        PublishedManifestDeclarationMissing,
        PlayerObservationUnreadable,
        PlayerStillObserved,
        PlayerObservationRecordUnreadable,
        NoPlayablePlayer,
        PlayerCompatibilityMismatch,
        PlayerInputDiffers,
        BaseInstallBusy,
        BaseInstallFailed,
        BaseNotInstalled,
        BaseInvalid,
        OverlayChangedAfterBuild,
        ExplicitEmptySetting,
        DeliveryPrepareFailed,
        DeliveryReceiveFailed,
        AddressablesBuilderMissing,
        AddressablesFastModeRequired,
        PlayerStartupFailed,
        PlayerStartupUnconfirmed,
        RecoveryUnavailable,
        SharedBuildUnusable,
        SharedBuildDivided,
        SharedBuildNotInstalled,
    }

    internal enum PlayRefusalTier { Blocking, NonBlocking }

    internal sealed class PlayRefusal
    {
        private const string ExceptionKey = "OSM.PlayRefusal";

        private PlayRefusal(PlayRefusalCode code, string reason, string detail)
        {
            Code = code;
            Reason = reason;
            Detail = detail;
            NextAction = NextActionFor(code);
            if (string.IsNullOrWhiteSpace(NextAction))
                throw new ArgumentException("A refusal requires a next action.", nameof(code));
            Tier = code is PlayRefusalCode.WaitAbandoned or PlayRefusalCode.CancelledByReload or PlayRefusalCode.Cancelled or PlayRefusalCode.NoInstalledContent
                ? PlayRefusalTier.NonBlocking : PlayRefusalTier.Blocking;
        }

        internal PlayRefusalCode Code { get; }
        internal string Reason { get; }
        internal string NextAction { get; }
        internal string Detail { get; }
        internal PlayRefusalTier Tier { get; }

        internal static PlayRefusal Create(PlayRefusalCode code, string reason, string detail = "") =>
            new(code, reason, detail);

        internal PlayRefusal WithReason(string reason, string detail = "") =>
            new(Code, reason, detail.Length == 0 ? Detail : detail);

        // Preserve the exception type expected by callers while propagating the code.
        internal InvalidOperationException ToException()
        {
            var exception = new InvalidOperationException(Reason);
            AttachTo(exception);
            return exception;
        }

        internal void AttachTo(Exception exception) => exception.Data[ExceptionKey] = this;

        internal static PlayRefusal? FromException(Exception exception) => exception.Data[ExceptionKey] as PlayRefusal;

        internal string ForDisplay() => Reason + "\nNext: " + NextAction;

        // User-facing templates live with the next actions. The caller supplies the details it observed.
        internal static PlayRefusal StopPlay() =>
            Create(PlayRefusalCode.PlayInProgress, "Stop Play first.");

        internal static PlayRefusal CompileErrors() =>
            Create(PlayRefusalCode.ScriptCompileErrors, "Fix the script compile errors first.");

        internal static PlayRefusal WaitForImport() =>
            Create(PlayRefusalCode.CompilingOrImporting, "Wait until compiling and asset import finish.");

        internal static PlayRefusal ActiveVariant() =>
            Create(PlayRefusalCode.VariantProfileActive, "A Variant profile is active and overrides the representation. Clear the profile selection in the Variant settings window.");

        internal static PlayRefusal ActiveDeliverySettings() =>
            Create(PlayRefusalCode.DeliveryLedgerActive, "Content Delivery settings from 'Use For Next Play' are active. Reset them in OneStarMaker/Content/Delivery first.");

        internal static PlayRefusal UnusableSharedBuild(string runPurpose, string supply, System.Collections.Generic.IReadOnlyCollection<string> reasons) =>
            Create(PlayRefusalCode.SharedBuildUnusable, "The shared build '" + supply + "' cannot be the base for '" + runPurpose + "' (" + reasons.Count + "): " +
                string.Join(" ", System.Linq.Enumerable.Take(reasons, PlayEntryOverlay.ConsoleRootLimit)) +
                (reasons.Count > PlayEntryOverlay.ConsoleRootLimit ? " (+" + (reasons.Count - PlayEntryOverlay.ConsoleRootLimit) + " more)" : ""));

        internal static PlayRefusal DividedSharedBuild(string runPurpose, string supply, string revision) =>
            Create(PlayRefusalCode.SharedBuildDivided, "The shared build '" + supply + "' revision " + revision + " is divided into units, and '" + runPurpose +
                "' can only use a shared build that is one content directory.");

        internal static PlayRefusal EnvironmentKeys(string keys) =>
            Create(PlayRefusalCode.EnvironmentVariablesSet, "Environment variables already set outside this launcher: " + keys);

        internal static PlayRefusal CommandLineKeys(string keys) =>
            Create(PlayRefusalCode.CommandLineKeysSet, "The Editor command line sets keys this launcher controls: " + keys);

        internal static PlayRefusal AppConfigKeys(string path, string keys) =>
            Create(PlayRefusalCode.AppConfigKeysSet, path + " sets keys that must be empty for this purpose: " + keys);

        internal static PlayRefusal MissingAddressablesSettings() =>
            Create(PlayRefusalCode.AddressablesSettingsMissing, "Addressables settings are missing.");

        internal static PlayRefusal FastModeRequired() =>
            Create(PlayRefusalCode.AddressablesFastModeRequired, "Set the Addressables Play Mode Script to 'Use Asset Database' for Play As.");

        internal static PlayRefusal SceneReloadRequired() =>
            Create(PlayRefusalCode.SceneReloadDisabled, "Playing with open scenes needs Scene Reload. Enable it in Project Settings > Editor > Enter Play Mode Settings.");

        internal static PlayRefusal ExistingStartScene() =>
            Create(PlayRefusalCode.PlayModeStartSceneSet, "A Play Mode start scene is already set, and this route does not overwrite it. Clear EditorSceneManager.playModeStartScene.");

        internal static PlayRefusal NothingToCarry() =>
            Create(PlayRefusalCode.NothingToCarry, "No saved scene is open, so there is nothing to carry into the built content.");

        internal static PlayRefusal UnsavedScenes(string scenes) =>
            Create(PlayRefusalCode.UnsavedScenes, "Save these scenes before playing with open scenes: " + scenes);

        internal static PlayRefusal UiCommonOpen(string scenes) =>
            Create(PlayRefusalCode.UiCommonOpen, "UICommon cannot be played from an open scene. Close it: " + scenes);

        internal static PlayRefusal DuplicateScenes(string name, string scenes) =>
            Create(PlayRefusalCode.DuplicateSceneNames, "Two open scenes are named '" + name + "'. Close one of them: " + scenes);

        internal static PlayRefusal StaleSnapshot() =>
            Create(PlayRefusalCode.SnapshotReleased, "A play snapshot from an earlier Play entry was still in place and has been released. Press Play again.");

        internal static PlayRefusal MissingMap(string path) =>
            Create(PlayRefusalCode.SceneResourceMapMissing, "SceneResourceMap is missing: " + path);

        internal static PlayRefusal MissingFastModeBuilder() =>
            Create(PlayRefusalCode.AddressablesBuilderMissing, "The Addressables 'Use Asset Database' builder is not registered.");

        internal static PlayRefusal MissingPinnedDeclaration(string name) =>
            Create(PlayRefusalCode.DeclarationUnregistered, "The declaration '" + name + "' selected when Play was pressed is no longer registered.");

        internal static PlayRefusal IncompleteLedger() =>
            Create(PlayRefusalCode.DeliveryLedgerIncomplete, "The one-play settings hold only part of the declaration and route pair.");

        internal static PlayRefusal LedgerRoute(string route) =>
            Create(PlayRefusalCode.DeliveryLedgerRouteInvalid, "The one-play settings hold an unknown route: " + route);

        internal static PlayRefusal LedgerDeclaration(string name) =>
            Create(PlayRefusalCode.DeclarationUnregistered, "The one-play settings hold an unregistered declaration: " + name);

        internal static PlayRefusal ReplacedPlaySettings() =>
            Create(PlayRefusalCode.PlaySettingsReplaced, "The Play settings placed for this Play were replaced before Play started; press Play again.");

        internal static PlayRefusal UnsavedAssetsCancelled(string assets) =>
            Create(PlayRefusalCode.UnsavedAssetsCancelled, "Play was cancelled at the unsaved assets confirmation; nothing was saved: " + assets);

        internal static PlayRefusal HostUnused() =>
            Create(PlayRefusalCode.HostUnadopted, "This project does not use the OSM Play entry.");

        internal static PlayRefusal VerifyBusy() =>
            Create(PlayRefusalCode.VerifyBusy, "Another Verify Play or From published directory operation is in progress.");

        internal static PlayRefusal VerifyReserved() =>
            Create(PlayRefusalCode.VerifyAlreadyReserved, "A Verify Play is already reserved.");

        internal static PlayRefusal EntryBusy() =>
            Create(PlayRefusalCode.PlayEntryBusy, "The Play entry is handling a Play; try again after it finishes.");

        internal static PlayRefusal Cancelled() =>
            Create(PlayRefusalCode.Cancelled, "Cancelled.");

        internal static PlayRefusal MissingBatchResult(string path) =>
            Create(PlayRefusalCode.PublishedResultMissing, "The batch result file does not exist: " + path);

        internal static PlayRefusal UnreadableBatchResult(string detail) =>
            Create(PlayRefusalCode.PublishedResultUnreadable, "The batch result file cannot be read: " + detail);

        internal static PlayRefusal BatchFailed(int exitCode) =>
            Create(PlayRefusalCode.PublishedBatchFailed, "The batch result is not a success (exitCode=" + exitCode + ").");

        internal static PlayRefusal IncompleteBatchResult(string fields) =>
            Create(PlayRefusalCode.PublishedResultIncomplete, "The batch result is missing: " + fields);

        internal static PlayRefusal NoPublishedDirectory() =>
            Create(PlayRefusalCode.PublishedDirectoryNotSelected, "No published directory was selected.");

        internal static PlayRefusal MissingPublishedManifest(string path) =>
            Create(PlayRefusalCode.PublishedManifestMissing, "transport.json is missing in " + path);

        internal static PlayRefusal PublishedDigestMismatch() =>
            Create(PlayRefusalCode.PublishedResultMismatch, "transport.json does not match the manifestSha256 of the batch result.");

        internal static PlayRefusal NoManifestDeclaration() =>
            Create(PlayRefusalCode.PublishedManifestDeclarationMissing, "The manifest has no declaration. Use the manual route in OneStarMaker/Content/Delivery.");

        internal static PlayRefusal UnreadableObservation(string detail) =>
            Create(PlayRefusalCode.PlayerObservationUnreadable, detail + " New Player launches are on hold.");

        internal static PlayRefusal PrepareWhilePlaying() =>
            Create(PlayRefusalCode.PlayInProgress, "Stop Play before preparing content.");

        internal static PlayRefusal ExplicitEmptyContentSet() =>
            Create(PlayRefusalCode.ExplicitEmptySetting, "Content set is explicitly empty.");

        internal static PlayRefusal ExplicitEmptyRepresentation() =>
            Create(PlayRefusalCode.ExplicitEmptySetting, "Representation is explicitly empty.");

        internal static string NextActionFor(PlayRefusalCode code) => code switch
        {
            PlayRefusalCode.ScenesWouldBeReused => "Close the open scenes or choose Play in an empty scene.",
            PlayRefusalCode.AddressablesSettingsMissing => "Restore the project's Addressables settings and try again.",
            PlayRefusalCode.VariantProfileActive => "Clear the active Variant profile and retry.",
            PlayRefusalCode.DeliveryLedgerActive => "Reset Use For Next Play in OneStarMaker/Content/Delivery and retry.",
            PlayRefusalCode.EnvironmentVariablesSet => "Clear the listed environment variables and retry.",
            PlayRefusalCode.CommandLineKeysSet => "Reopen the Editor without the listed launch arguments.",
            PlayRefusalCode.AppConfigKeysSet => "Remove the listed settings from the app configuration and retry.",
            PlayRefusalCode.SceneReloadDisabled => "Enable Scene Reload in Project Settings > Editor.",
            PlayRefusalCode.PlayModeStartSceneSet => "Clear the Play Mode start scene and retry.",
            PlayRefusalCode.NoCompatibleCandidate => "Use Build with Verify Play or select Source to play the current saved Scene content.",
            PlayRefusalCode.AcquisitionRunning => "Wait for content acquisition to finish and press Play again.",
            PlayRefusalCode.NothingToCarry => "Open a saved scene or use the Built route.",
            PlayRefusalCode.UnsavedScenes => "Save the listed scenes and press Play again.",
            PlayRefusalCode.UiCommonOpen => "Close UICommon and press Play again.",
            PlayRefusalCode.DuplicateSceneNames => "Close or rename one of the scenes and press Play again.",
            PlayRefusalCode.SnapshotReleased => "Press Play again to prepare a new snapshot.",
            PlayRefusalCode.AcquisitionRefused => "Check the acquisition refusal and retry, use Build with Verify Play, or select Source to play the current saved Scene content.",
            PlayRefusalCode.DeclarationUnregistered => "Select a registered declaration and retry.",
            PlayRefusalCode.DeliveryLedgerIncomplete => "Reset Use For Next Play in OneStarMaker/Content/Delivery and apply the complete selection again.",
            PlayRefusalCode.DeliveryLedgerRouteInvalid => "Reset Use For Next Play in OneStarMaker/Content/Delivery and select a supported route.",
            PlayRefusalCode.ScriptCompileErrors => "Fix the compile errors in the Console and retry.",
            PlayRefusalCode.EditorStateChangedWhileWaiting => "Return the Editor to Edit Mode and press Play again.",
            PlayRefusalCode.ContentSettingsChangedWhileWaiting => "Check the current content settings and press Play again.",
            PlayRefusalCode.AcquisitionOutcomeUnavailable => "Press Play again to check the available content.",
            PlayRefusalCode.WaitAbandoned => "Check the acquisition in Play Entry before pressing Play again.",
            PlayRefusalCode.ReloadInterruptedWait => "Wait for script reload to finish and press Play again.",
            PlayRefusalCode.ReloadInterruptedPlay => "Wait for script reload to finish and press Play again.",
            PlayRefusalCode.PlaySettingsReplaced => "Check the current Play settings and press Play again.",
            PlayRefusalCode.SelectionChanged => "Check the current route and declaration and press Play again.",
            PlayRefusalCode.SceneResourceMapMissing => "Restore the SceneResourceMap at the reported path and retry.",
            PlayRefusalCode.CompilingOrImporting => "Wait for compilation and asset import to finish and retry.",
            PlayRefusalCode.UnsavedAssetsCancelled => "Save the required assets and press Play again.",
            PlayRefusalCode.HostNotReady => "Wait for Play entry host registration to finish and retry.",
            PlayRefusalCode.HostInvalid => "Fix the reported Play entry host registration and retry.",
            PlayRefusalCode.Unexpected => "Check the first exception in the Console, fix its cause, and retry the same operation.",
            PlayRefusalCode.ReloadInProgress => "Wait for the Editor to finish reloading and retry acquisition.",
            PlayRefusalCode.PlayInProgress => "Exit Play Mode before retrying the operation.",
            PlayRefusalCode.HostUnadopted => "Adopt the Play entry host before using this operation.",
            PlayRefusalCode.PinUnreadable => "Repair the reported content pin file and retry acquisition.",
            PlayRefusalCode.OtherAcquisitionRunning => "Wait for the active acquisition to end and retry.",
            PlayRefusalCode.AcquireSettingsUnknown => "Check the acquisition settings and retry.",
            PlayRefusalCode.AcquireRequestInvalid => "Submit a new version 1 request with a requestId using tools/content-acquire-request.ps1.",
            PlayRefusalCode.CancelledByReload => "Wait for script reload to finish before retrying.",
            PlayRefusalCode.Cancelled => "Restart the operation when you are ready.",
            PlayRefusalCode.NoInstalledContent => "Install a compatible revision or select Source to play the current saved Scene content.",
            PlayRefusalCode.AcquireTargetNotFound => "Check the origin and requested target, then publish the target if it is missing.",
            PlayRefusalCode.AcquireIntegrityFailure => "Compare the digest from the origin with the published files.",
            PlayRefusalCode.AcquireTargetUnusable => "Check the target and compatibility requirements, then rebuild the content.",
            PlayRefusalCode.AcquireArrivalDigestConflict => "Compare the artifacts with the same revision and select the correct revision.",
            PlayRefusalCode.AcquireArrivalFailed => "Check cache space, access and the reported I/O error, then retry.",
            PlayRefusalCode.AcquireUnitIndexUnavailable => "Check the origin connection and publish the unit index if it is missing.",
            PlayRefusalCode.AcquireUnitIndexInvalid => "Check the unit index digest and requested target.",
            PlayRefusalCode.AcquireUnitFailed => "Check the failed unit and its cause before retrying.",
            PlayRefusalCode.AcquireUnitsIncomplete => "Check cache space and other operations, then acquire the set again with the same index.",
            PlayRefusalCode.AcquireWorkerFailed => "Check the acquisition error, fix its cause, and retry acquisition.",
            PlayRefusalCode.VerifyAlreadyReserved => "Wait for the reserved Verify Play operation to finish.",
            PlayRefusalCode.RunPurposeChanged => "Check the selected declaration and run Verify Play again.",
            PlayRefusalCode.VerifyBusy => "Wait for the active build, install or Verify Play operation to finish.",
            PlayRefusalCode.PlayEntryBusy => "Wait for Play Entry to settle or stop waiting, then retry.",
            PlayRefusalCode.DeclarationChanged => "Review the declaration and start Verify Play again.",
            PlayRefusalCode.VerifyBuildFailed => "Fix the reported build failure and rerun Verify Play.",
            PlayRefusalCode.VerifyPublishFailed => "Fix the reported publish failure and rerun Verify Play.",
            PlayRefusalCode.VerifyInstallFailed => "Fix the reported install failure and rerun Verify Play.",
            PlayRefusalCode.VerifyBridgeFailed => "Correct the reported one-play settings and rerun Verify Play.",
            PlayRefusalCode.VerifyEnterPlayFailed => "Return the Editor to Edit Mode, check the Console and rerun Verify Play.",
            PlayRefusalCode.PublishedResultMissing => "Select the existing batch result file and retry.",
            PlayRefusalCode.PublishedResultUnreadable => "Obtain a readable batch result file and select it again.",
            PlayRefusalCode.PublishedResultIncomplete => "Obtain the complete batch output and select its result file.",
            PlayRefusalCode.PublishedBatchFailed => "Fix the batch failure and rerun the batch.",
            PlayRefusalCode.PublishedDirectoryNotSelected => "Select the published directory and retry.",
            PlayRefusalCode.PublishedManifestMissing => "Check the published directory for transport.json and retry.",
            PlayRefusalCode.PublishedManifestUnreadable => "Check that transport.json in the published directory is readable and valid.",
            PlayRefusalCode.PublishedResultMismatch => "Select the result and directory from the same batch and check the local declaration.",
            PlayRefusalCode.PublishedManifestDeclarationMissing => "Use the manual route in OneStarMaker/Content/Delivery.",
            PlayRefusalCode.PlayerObservationUnreadable => "Open OneStarMaker/Play Entry and discard the unreadable Player observation location.",
            PlayRefusalCode.PlayerStillObserved => "Wait for the observed Player startup result to be recorded, then retry the Player launch.",
            PlayRefusalCode.PlayerObservationRecordUnreadable => "Restore read access to the observed attempt file or move it aside under another name, then retry the Player launch.",
            PlayRefusalCode.NoPlayablePlayer => "Build a playable Player for the selected declaration and retry.",
            PlayRefusalCode.PlayerCompatibilityMismatch => "Rebuild the playable Player and content with matching compatibility.",
            PlayRefusalCode.PlayerInputDiffers => "Restore the matching Player input or rebuild it from current inputs.",
            PlayRefusalCode.BaseInstallBusy => "Wait for the other content operation to finish and retry.",
            PlayRefusalCode.BaseInstallFailed => "Fix the reported base install failure and retry.",
            PlayRefusalCode.BaseNotInstalled => "Install a verified base for the playable Player.",
            PlayRefusalCode.BaseInvalid => "Verify or reinstall the base for the playable Player.",
            PlayRefusalCode.OverlayChangedAfterBuild => "Review the edits and rebuild the overlay before launching again.",
            PlayRefusalCode.ExplicitEmptySetting => "Enter a value for the empty Delivery setting.",
            PlayRefusalCode.DeliveryPrepareFailed => "Correct the reported Delivery inputs and prepare the content again.",
            PlayRefusalCode.DeliveryReceiveFailed => "Check the selected result and published directory, then retry receiving them.",
            PlayRefusalCode.AddressablesBuilderMissing => "Restore the Use Asset Database builder in the Addressables settings.",
            PlayRefusalCode.AddressablesFastModeRequired => "Select Use Asset Database in the Addressables Play Mode Script and retry.",
            PlayRefusalCode.PlayerStartupFailed => "Check the Player log for the first startup failure and retry.",
            PlayRefusalCode.PlayerStartupUnconfirmed => "Check the Player log and observation location before launching again.",
            PlayRefusalCode.RecoveryUnavailable => "Read the current Play record and choose an available recovery.",
            PlayRefusalCode.SharedBuildUnusable => "Update the shared build or your checkout so that they match, or select Source to play the current saved Scene content.",
            PlayRefusalCode.SharedBuildDivided => "Publish the shared build as one content directory, or select Source to play the current saved Scene content.",
            PlayRefusalCode.SharedBuildNotInstalled => "Fix the reported acquisition or origin problem and press Play again to acquire the shared build, or select Source to play the current saved Scene content.",
            _ => throw new ArgumentOutOfRangeException(nameof(code), code, null),
        };
    }
}
