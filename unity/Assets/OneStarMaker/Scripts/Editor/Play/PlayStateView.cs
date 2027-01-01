#nullable enable

using System;

namespace OneStarMaker.Editor.Play
{
    public enum PlayStateKind { Known, NotApplicable, Unset, Invalid, Pending, Unconfirmed, Unreadable }

    internal sealed class PlayStateValue
    {
        private PlayStateValue(PlayStateKind kind, string text, string note) { Kind = kind; Text = text; Note = note; }

        internal PlayStateKind Kind { get; }
        internal string Text { get; }
        internal string Note { get; }

        internal static PlayStateValue Known(string text, string note = "") =>
            string.IsNullOrWhiteSpace(text) ? throw new ArgumentException("Known values need text.", nameof(text))
                : new(PlayStateKind.Known, text, note);

        internal static PlayStateValue Unknown(PlayStateKind kind, string note) =>
            kind == PlayStateKind.Known || string.IsNullOrWhiteSpace(note)
                ? throw new ArgumentException("An unknown value needs a state and a reason.")
                : new(kind, "", note);

        internal static PlayStateValue Unset { get; } = Unknown(PlayStateKind.Unset, "No value has been recorded.");
    }

    internal sealed class PlayStateView
    {
        internal PolicyFields Policy { get; } = new();
        internal RecordFields Record { get; } = new();
        internal OperationsFields Operations { get; } = new();
        internal PlayerFields Player { get; } = new();
        internal string PressId { get; set; } = "";
        internal string LegacyRecord { get; set; } = "";
        internal string RecoveryDeclaration { get; set; } = "";
        internal PlayEntryRecovery AvailableRecoveries { get; set; }

        internal sealed class PolicyFields
        {
            internal PlayStateValue Host { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Route { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue RunPurpose { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue OriginRoot { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LanBase { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Pin { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Base { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue CacheRoot { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue CacheObservation { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Budget { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue ContentSet { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Representation { get; set; } = PlayStateValue.Unset;
        }

        internal sealed class RecordFields
        {
            internal PlayStateValue Membership { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue State { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue PressedAt { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Route { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue RunPurpose { get; set; } = PlayStateValue.Unset;
            /// <summary>base の共有ビルド。表示のためには選ばない（記録が無ければ、Play の時に決まると出す）。</summary>
            internal PlayStateValue Supply { get; set; } = PlayStateValue.Unknown(PlayStateKind.Unset, "Decided when you press Play.");
            internal PlayStateValue SelectionOrigin { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue EffectiveMode { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue PlanAction { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue PlacedKeys { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Initializer { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue DirectorySealed { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue VariantProfile { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue PlanRule { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Reason { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue PlannedRevision { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Form { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Digest { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue CandidateOrigin { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue WiredProvider { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue WiredContentSet { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue WiredRevision { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue WiredManifest { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue WiredOverlay { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionTrigger { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionOperation { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionStart { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionState { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionAttempts { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionReason { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionTargetOrigin { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionBytesOrigin { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionNextAction { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Match { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue CopiesRemoved { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue ErrorCount { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue ExceptionCount { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue FirstFailure { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Retention { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue RefusalCode { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue NextAction { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue RefusalTier { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Recoveries { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue RecoveryTaken { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Warnings { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Snapshot { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Intake { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue SceneOrigins { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Overlay { get; set; } = PlayStateValue.Unset;
        }

        internal sealed class OperationsFields
        {
            internal PlayStateValue Running { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue ProgressOperation { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue ProgressOrigin { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue DeliveredBytes { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue TotalBytes { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Unit { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue UnitPosition { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue UnitCount { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue UnitDeliveredBytes { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue UnitTotalBytes { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionResult { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionCode { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AcquisitionNextAction { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue VerifyTime { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue VerifyDeclaration { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue VerifyCode { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue VerifyReason { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue VerifyNextAction { get; set; } = PlayStateValue.Unset;
        }

        internal sealed class PlayerFields
        {
            internal PlayStateValue Observation { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue ObservationCode { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue ObservationNextAction { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AttemptSource { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AttemptPid { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue AttemptTime { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LaunchRefusalCode { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LaunchRefusalReason { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LaunchRefusalNextAction { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LaunchRefusalTime { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LaunchRefusalRequest { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LastAttempt { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue Startup { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue LastReason { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue RefusalCode { get; set; } = PlayStateValue.Unset;
            internal PlayStateValue NextAction { get; set; } = PlayStateValue.Unset;
        }
    }
}
