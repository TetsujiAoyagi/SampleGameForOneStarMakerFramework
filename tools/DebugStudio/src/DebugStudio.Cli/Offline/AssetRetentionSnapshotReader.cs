#nullable enable

using DebugStudio.Export.Models;

namespace DebugStudio.Cli.Offline;

internal sealed record AssetRetentionSnapshot(long TraceId, int? Frame, int? OwnerRefs, LocatedTelemetry? Summary,
    IReadOnlyList<LocatedTelemetry> SceneRows, InputLocation Location, IReadOnlyList<ComparisonDiagnostic> Diagnostics);

internal sealed record AssetRetentionSnapshots(IReadOnlyList<AssetRetentionSnapshot> Snapshots,
    IReadOnlyList<ComparisonDiagnostic> Diagnostics);

internal static class AssetRetentionSnapshotReader
{
    private const int MaxSceneOwners = 64;

    internal static AssetRetentionSnapshots Read(IEnumerable<LocatedTelemetry> rows, string targetIdentity)
    {
        var diagnostics = new List<ComparisonDiagnostic>();
        var groups = new Dictionary<long, List<LocatedTelemetry>>();
        foreach (var row in rows)
        {
            if (row.Record.Name != "AssetRetention") continue;
            if (row.Record.TraceId is not long traceId)
            {
                diagnostics.Add(new("missingTraceId", "Asset retention row has no trace ID.", row.Location));
                continue;
            }
            if (!groups.TryGetValue(traceId, out var group))
                groups.Add(traceId, group = []);
            group.Add(row);
        }

        var snapshots = groups.OrderBy(pair => pair.Key)
            .Select(pair => ReadSnapshot(pair.Key, pair.Value, targetIdentity)).ToArray();
        return new(snapshots, diagnostics);
    }

    internal static bool HasSampleEnvelope(TelemetryExportRecord record) =>
        record is { Kind: "sample", IsSuccess: true, ProducerSequence: > 0, Payload.Shape: "AssetRetention" };

    private static AssetRetentionSnapshot ReadSnapshot(long traceId, List<LocatedTelemetry> rows, string targetIdentity)
    {
        var diagnostics = new List<ComparisonDiagnostic>();
        var summaries = new List<LocatedTelemetry>();
        var sceneRows = new List<LocatedTelemetry>();
        var owners = new HashSet<string>(StringComparer.Ordinal);
        long sceneRefs = 0;
        int targetRefs = 0;
        int? frame = null;
        InputLocation? frameLocation = null;
        bool conflictingFrame = false;

        // File order can change when the same rolling files are supplied in a different order.
        foreach (var row in rows.OrderBy(row => row.Record.ProducerSequence ?? long.MaxValue)
                     .ThenBy(row => row.Location.File, StringComparer.Ordinal).ThenBy(row => row.Location.Line))
        {
            var record = row.Record;
            var payload = record.Payload;
            if (!HasSampleEnvelope(record))
                diagnostics.Add(new("invalidSampleRow", "Expected a successful AssetRetention sample with a producer sequence.", row.Location));

            ObserveFrame(record.UnityFrameAtStart, row.Location);
            if (record.UnityFrameAtEnd != record.UnityFrameAtStart)
                ObserveFrame(record.UnityFrameAtEnd, row.Location);
            if (record.UnityFrameAtStart is not >= 0 || record.UnityFrameAtStart != record.UnityFrameAtEnd)
                diagnostics.Add(new("invalidSampleFrame", "Expected matching nonnegative start and end frames.", row.Location));

            switch (payload?.Stage)
            {
                case "Summary":
                    summaries.Add(row);
                    break;
                case "Scene":
                    sceneRows.Add(row);
                    if (string.IsNullOrEmpty(payload.TargetIdentity) || payload.OwnerRefs is not > 0)
                    {
                        diagnostics.Add(new("invalidSceneOwner", "Expected a Scene identity and a positive acquisition count.", row.Location));
                        break;
                    }
                    if (!owners.Add(payload.TargetIdentity))
                        diagnostics.Add(new("duplicateSceneOwner", "Scene identity occurs in multiple detail rows.", row.Location));
                    sceneRefs += payload.OwnerRefs.Value;
                    if (payload.TargetIdentity == targetIdentity)
                        targetRefs = payload.OwnerRefs.Value;
                    break;
                case "Bind":
                    break;
                default:
                    diagnostics.Add(new("unknownSampleStage", "Expected Summary, Scene or Bind.", row.Location));
                    break;
            }
        }

        var summary = summaries.Count == 1 ? summaries[0] : null;
        var location = summary?.Location ?? summaries.FirstOrDefault()?.Location ?? sceneRows.FirstOrDefault()?.Location
            ?? rows[0].Location;
        if (conflictingFrame || frame is null)
        {
            frame = null;
            diagnostics.Add(new("sampleFrameUnknown", "The rows do not identify a single nonnegative capture frame.", location));
        }

        if (summary is null)
        {
            if (summaries.Count == 0)
                diagnostics.Add(new("missingSummary", "The sample has no Summary row.", location));
            else
                foreach (var repeated in summaries.Skip(1))
                    diagnostics.Add(new("duplicateSummary", "The sample has multiple Summary rows.", repeated.Location, location));
        }
        else
        {
            var payload = summary.Record.Payload!;
            if (payload.RefCountMismatches != 0)
                diagnostics.Add(new("refCountMismatches", "Summary must explicitly report zero reference count mismatches.", location));
            if (payload.SceneOwnerOmissionReason is not null)
                diagnostics.Add(new("sceneOwnersOmitted", "Summary reports omitted Scene owner details.", location));
            if (payload.SceneOwnerRows is not (>= 0 and <= MaxSceneOwners) || payload.SceneOwnerRefs is not >= 0)
                diagnostics.Add(new("invalidSceneTotals", "Summary must declare the Scene owner count and acquisition total.", location));
            else if (payload.SceneOwnerRows != sceneRows.Count || payload.SceneOwnerRows != owners.Count ||
                     payload.SceneOwnerRefs != sceneRefs)
                diagnostics.Add(new("sceneTotalsMismatch", "Scene detail rows do not match the Summary owner count and acquisition total.", location));
        }

        return new(traceId, frame, diagnostics.Count == 0 ? targetRefs : null, summary, sceneRows, location, diagnostics);

        void ObserveFrame(int? candidate, InputLocation location)
        {
            if (candidate is not int value) return;
            if (value < 0)
            {
                conflictingFrame = true;
                return;
            }
            if (frame is null)
            {
                frame = value;
                frameLocation = location;
            }
            else if (value != frame.Value)
            {
                conflictingFrame = true;
                diagnostics.Add(new("sampleFrameMismatch", "Rows for the same snapshot disagree on the frame.", location, frameLocation));
            }
        }
    }
}
