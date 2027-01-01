#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Editor.Play
{
    internal sealed class PlayStateRow
    {
        internal PlayStateRow(string section, string field, string label, PlayStateValue value, bool summary)
        {
            Section = section;
            Key = section + "." + field;
            Label = label;
            Kind = value.Kind;
            ValueText = value.Text;
            Text = value.Kind == PlayStateKind.Known
                ? value.Text + (value.Note.Length == 0 ? "" : " (" + value.Note + ")")
                : value.Kind + ": " + value.Note;
            Summary = summary;
        }

        internal string Section { get; }
        internal string Key { get; }
        internal string Label { get; }
        internal string Text { get; }
        internal string ValueText { get; }
        internal PlayStateKind Kind { get; }
        internal bool Summary { get; }
    }

    internal static class PlayStateRows
    {
        internal static IReadOnlyList<PlayStateRow> Build(PlayStateView view)
        {
            var rows = new List<PlayStateRow>();
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.Host), "Host", view.Policy.Host, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.Route), "Route", view.Policy.Route, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.RunPurpose), "Run Purpose", view.Policy.RunPurpose, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.OriginRoot), "Origin Root", view.Policy.OriginRoot, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.LanBase), "LAN base URL", view.Policy.LanBase, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.Pin), "Pin", view.Policy.Pin, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.Base), "Base", view.Policy.Base, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.CacheRoot), "Cache Root", view.Policy.CacheRoot, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.CacheObservation), "Cache Observation", view.Policy.CacheObservation, summary: true));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.Budget), "Budget", view.Policy.Budget, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.ContentSet), "Content Set", view.Policy.ContentSet, summary: false));
            rows.Add(new(nameof(view.Policy), nameof(view.Policy.Representation), "Representation", view.Policy.Representation, summary: false));

            rows.Add(new(nameof(view.Record), nameof(view.Record.Membership), "Record belongs to", view.Record.Membership, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.State), "State", view.Record.State, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.PressedAt), "Play pressed at", view.Record.PressedAt, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Route), "Route", view.Record.Route, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.RunPurpose), "Run Purpose", view.Record.RunPurpose, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Supply), "Shared build", view.Record.Supply, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.SelectionOrigin), "Selection Origin", view.Record.SelectionOrigin, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.EffectiveMode), "Effective Mode", view.Record.EffectiveMode, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.PlanAction), "Plan action", view.Record.PlanAction, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.PlacedKeys), "Written keys", view.Record.PlacedKeys, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Initializer), "Initializer", view.Record.Initializer, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.DirectorySealed), "Directory sealed", view.Record.DirectorySealed, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.VariantProfile), "Variant profile", view.Record.VariantProfile, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.PlanRule), "Plan rule", view.Record.PlanRule, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Reason), "Reason", view.Record.Reason, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.PlannedRevision), "Planned Revision", view.Record.PlannedRevision, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Form), "Form", view.Record.Form, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Digest), "Digest", view.Record.Digest, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.CandidateOrigin), "Candidate Origin", view.Record.CandidateOrigin, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.WiredProvider), "Wired Provider", view.Record.WiredProvider, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.WiredContentSet), "Wired Content Set", view.Record.WiredContentSet, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.WiredRevision), "Wired revision", view.Record.WiredRevision, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.WiredManifest), "Wired manifest SHA-256", view.Record.WiredManifest, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.WiredOverlay), "Wired Overlay", view.Record.WiredOverlay, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionTrigger), "Acquisition Trigger", view.Record.AcquisitionTrigger, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionOperation), "Acquisition Operation", view.Record.AcquisitionOperation, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionStart), "Acquisition Start", view.Record.AcquisitionStart, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionState), "Acquisition State", view.Record.AcquisitionState, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionAttempts), "Acquisition attempts", view.Record.AcquisitionAttempts, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionReason), "Acquisition Reason", view.Record.AcquisitionReason, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionTargetOrigin), "Acquisition Target Origin", view.Record.AcquisitionTargetOrigin, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionBytesOrigin), "Acquisition Bytes Origin", view.Record.AcquisitionBytesOrigin, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.AcquisitionNextAction), "Acquisition Next Action", view.Record.AcquisitionNextAction, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Match), "Match", view.Record.Match, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.CopiesRemoved), "Copies Removed", view.Record.CopiesRemoved, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.ErrorCount), "Error Count", view.Record.ErrorCount, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.ExceptionCount), "Exception Count", view.Record.ExceptionCount, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.FirstFailure), "First Failure", view.Record.FirstFailure, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Retention), "Retention", view.Record.Retention, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.RefusalCode), "Refusal Code", view.Record.RefusalCode, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.NextAction), "Next action", view.Record.NextAction, summary: true));
            rows.Add(new(nameof(view.Record), nameof(view.Record.RefusalTier), "Refusal Tier", view.Record.RefusalTier, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Recoveries), "Recoveries", view.Record.Recoveries, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.RecoveryTaken), "Recovery Taken", view.Record.RecoveryTaken, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Warnings), "Warnings", view.Record.Warnings, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Snapshot), "Snapshot", view.Record.Snapshot, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Intake), "Intake", view.Record.Intake, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.SceneOrigins), "Scene Origins", view.Record.SceneOrigins, summary: false));
            rows.Add(new(nameof(view.Record), nameof(view.Record.Overlay), "Overlay", view.Record.Overlay, summary: false));

            rows.Add(new(nameof(view.Operations), nameof(view.Operations.Running), "Running", view.Operations.Running, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.ProgressOperation), "Progress Operation", view.Operations.ProgressOperation, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.ProgressOrigin), "Progress Origin", view.Operations.ProgressOrigin, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.DeliveredBytes), "Delivered Bytes", view.Operations.DeliveredBytes, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.TotalBytes), "Total Bytes", view.Operations.TotalBytes, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.Unit), "Unit", view.Operations.Unit, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.UnitPosition), "Unit Position", view.Operations.UnitPosition, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.UnitCount), "Unit Count", view.Operations.UnitCount, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.UnitDeliveredBytes), "Unit Delivered Bytes", view.Operations.UnitDeliveredBytes, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.UnitTotalBytes), "Unit Total Bytes", view.Operations.UnitTotalBytes, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.AcquisitionResult), "Acquisition Result", view.Operations.AcquisitionResult, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.AcquisitionCode), "Acquisition Code", view.Operations.AcquisitionCode, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.AcquisitionNextAction), "Acquisition Next Action", view.Operations.AcquisitionNextAction, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.VerifyTime), "Verify Time", view.Operations.VerifyTime, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.VerifyDeclaration), "Verify Declaration", view.Operations.VerifyDeclaration, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.VerifyCode), "Verify Code", view.Operations.VerifyCode, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.VerifyReason), "Verify Reason", view.Operations.VerifyReason, summary: false));
            rows.Add(new(nameof(view.Operations), nameof(view.Operations.VerifyNextAction), "Verify Next Action", view.Operations.VerifyNextAction, summary: false));

            rows.Add(new(nameof(view.Player), nameof(view.Player.Observation), "Observation", view.Player.Observation, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.LastAttempt), "Last Attempt", view.Player.LastAttempt, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.Startup), "Startup", view.Player.Startup, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.LastReason), "Last Reason", view.Player.LastReason, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.RefusalCode), "Refusal Code", view.Player.RefusalCode, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.NextAction), "Next action", view.Player.NextAction, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.ObservationCode), "Observation Code", view.Player.ObservationCode, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.ObservationNextAction), "Observation Next Action", view.Player.ObservationNextAction, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.AttemptSource), "Attempt Source", view.Player.AttemptSource, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.AttemptPid), "Attempt PID", view.Player.AttemptPid, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.AttemptTime), "Attempt Launch Time (UTC)", view.Player.AttemptTime, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.LaunchRefusalCode), "Previous Launch Refusal Code", view.Player.LaunchRefusalCode, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.LaunchRefusalReason), "Previous Launch Refusal Reason", view.Player.LaunchRefusalReason, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.LaunchRefusalNextAction), "Previous Launch Refusal Next Action", view.Player.LaunchRefusalNextAction, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.LaunchRefusalTime), "Previous Launch Refusal Time (UTC)", view.Player.LaunchRefusalTime, summary: false));
            rows.Add(new(nameof(view.Player), nameof(view.Player.LaunchRefusalRequest), "Previous Launch Refusal Requested Record", view.Player.LaunchRefusalRequest, summary: false));
            return rows;
        }

        internal static IReadOnlyList<PlayStateRow> GameView(PlayStateView view) => GameView(Build(view));
        internal static IReadOnlyList<PlayStateRow> GameView(IReadOnlyList<PlayStateRow> rows)
        {
            var refused = rows.Any(row => row.Key == "Record.RefusalCode" && row.Kind == PlayStateKind.Known);
            return rows.Where(row => row.Summary && (refused || row.Key is not ("Record.Reason" or "Record.NextAction"))).ToArray();
        }

        internal static IReadOnlyList<PlayStateRow> Toolbar(IReadOnlyList<PlayStateRow> rows, bool playing)
        {
            var host = rows.Single(row => row.Key == "Policy.Host");
            if (host.Kind != PlayStateKind.Known || host.ValueText != nameof(PlayHostState.Ready)) return new[] { host };
            if (playing) return GameView(rows);
            return rows.Where(row => row.Key is "Policy.Route" or "Policy.RunPurpose" or "Record.Membership" or "Record.State").ToArray();
        }
    }
}
