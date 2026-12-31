#nullable enable

using System.Globalization;

namespace DebugStudio.Cli.Offline;

internal sealed record SceneRetentionLocation(int InputIndex, int Line);
internal sealed record SceneRetentionDiagnostic(string Code, string Message,
    SceneRetentionLocation? Location, SceneRetentionLocation? RelatedLocation);
internal sealed record SceneRetentionBoundary(int Frame, string ProducerSequence, string InstanceSequence,
    SceneRetentionLocation Location);
internal sealed record SceneRetentionSample(int Frame, string TraceId, string? SnapshotSequence, string Status,
    int? OwnerRefs, SceneRetentionLocation? Summary, IReadOnlyList<SceneRetentionLocation> SceneRows,
    IReadOnlyList<SceneRetentionDiagnostic> Diagnostics);
internal sealed record SceneRetentionCounts(long NonblankRows, long BlankRows, long SelectedUniqueRows,
    long ExactDuplicateRows, long SkippedServiceStatusRows, long UnassignedTelemetryRows, long OtherSessionTelemetryRows,
    long MissingSequenceRows, long ScenePhaseRows, long TargetScenePhaseRows);

internal sealed record SceneRetentionReport(string SessionId, string TargetIdentity, string Status, string? Reason,
    IReadOnlyList<SceneRetentionBoundary> Boundaries, IReadOnlyList<SceneRetentionSample> Samples,
    IReadOnlyList<SceneRetentionDiagnostic> Diagnostics, SceneRetentionCounts Counts)
{
    public int ReportVersion => 1;
    public string Scope => "identityAtSample";
    public string InputScope => "providedFiles";
    public string Attribution => "unknown";

    // The shared reader owns session selection and normalizes the rows before this report is created.
    internal static SceneRetentionReport Create(TelemetryInput input, string[] files, string sessionId, string targetIdentity)
    {
        var positions = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < files.Length; i++)
            positions.TryAdd(files[i], i + 1);

        var diagnostics = new List<ComparisonDiagnostic>(input.Diagnostics);
        var boundaries = new List<(int Frame, long ProducerSequence, long InstanceSequence, InputLocation Location)>();
        long scenePhaseRows = 0, targetScenePhaseRows = 0;
        foreach (var row in input.SelectedRows)
        {
            var record = row.Record;
            if (record.Name != "ScenePhase") continue;
            scenePhaseRows++;
            if (record.Payload?.TargetIdentity != targetIdentity) continue;
            targetScenePhaseRows++;
            if (record.Payload!.Stage != "AfterUnloading") continue;

            if (record is { Kind: "span", IsSuccess: true, UnityFrameAtEnd: int frame and >= 0,
                    ProducerSequence: long producer and > 0, Payload: { Shape: "Lifecycle", InstanceSequence: long instance and > 0 } })
                boundaries.Add((frame, producer, instance, row.Location));
            else
                diagnostics.Add(new("invalidBoundary", "AfterUnloading lacks a successful Lifecycle span, frame or producer and instance sequences.", row.Location));
        }

        var snapshots = AssetRetentionSnapshotReader.Read(input.SelectedRows, targetIdentity);
        diagnostics.AddRange(snapshots.Diagnostics);
        ReportObservationGaps(snapshots.Snapshots, diagnostics);

        // The contract admits samples only from later frames, even when the sample's producer sequence is higher.
        var boundaryFrames = boundaries.Select(boundary => boundary.Frame).ToHashSet();
        int? firstBoundary = boundaryFrames.Count > 0 ? boundaryFrames.Min() : null;
        var samples = new List<SceneRetentionSample>();
        foreach (var snapshot in snapshots.Snapshots.OrderBy(snapshot => snapshot.Frame).ThenBy(snapshot => snapshot.TraceId))
        {
            if (snapshot.Frame is not int frame)
            {
                diagnostics.AddRange(snapshot.Diagnostics);
                continue;
            }
            if (boundaryFrames.Contains(frame))
            {
                diagnostics.Add(new("sameFrameAsBoundary", "Sample shares a frame with a Scene unloading boundary.", snapshot.Location));
                diagnostics.AddRange(snapshot.Diagnostics);
                continue;
            }
            if (!firstBoundary.HasValue || frame <= firstBoundary.Value) continue;

            string status = snapshot.OwnerRefs switch { null => "unknown", 0 => "zero", _ => "positive" };
            long? sequence = snapshot.Summary?.Record.Payload?.SnapshotSequence;
            samples.Add(new(frame, DecimalId(snapshot.TraceId), sequence.HasValue ? DecimalId(sequence.Value) : null, status,
                snapshot.OwnerRefs, snapshot.Summary is { } summary ? Locate(summary.Location) : null,
                snapshot.SceneRows.Select(row => Locate(row.Location)).ToArray(), ConvertDiagnostics(snapshot.Diagnostics)));
        }

        string? reason = boundaries.Count == 0 ? "noBoundary"
            : samples.Count == 0 ? "noLaterSample"
            : samples.All(sample => !sample.OwnerRefs.HasValue) ? "noUsableSample"
            : null;
        var counts = input.Counts;
        return new(sessionId, targetIdentity, reason is null ? "observed" : "unknown", reason,
            boundaries.OrderBy(boundary => boundary.Frame).ThenBy(boundary => boundary.ProducerSequence)
                .Select(boundary => new SceneRetentionBoundary(boundary.Frame, DecimalId(boundary.ProducerSequence),
                    DecimalId(boundary.InstanceSequence), Locate(boundary.Location))).ToArray(),
            samples, ConvertDiagnostics(diagnostics),
            new(counts.NonblankRows, counts.BlankRows, counts.SelectedUniqueRows, counts.ExactDuplicateRows,
                counts.SkippedServiceStatusRows, counts.UnassignedTelemetryRows, counts.OtherSessionTelemetryRows,
                counts.MissingSequenceRows, scenePhaseRows, targetScenePhaseRows));

        SceneRetentionLocation Locate(InputLocation location) => new(positions[location.File], location.Line);

        SceneRetentionDiagnostic[] ConvertDiagnostics(IEnumerable<ComparisonDiagnostic> issues) =>
            issues.Select(issue => new SceneRetentionDiagnostic(issue.Code, issue.Message,
                issue.Location is { } location ? Locate(location) : null,
                issue.RelatedLocation is { } related ? Locate(related) : null))
                .OrderBy(issue => issue.Code, StringComparer.Ordinal).ThenBy(issue => issue.Message, StringComparer.Ordinal)
                .ThenBy(issue => issue.Location?.InputIndex).ThenBy(issue => issue.Location?.Line).ToArray();
    }

    private static void ReportObservationGaps(IReadOnlyList<AssetRetentionSnapshot> snapshots, List<ComparisonDiagnostic> diagnostics)
    {
        // A Summary can record an observation even when the sample cannot establish an owner count.
        var summaries = snapshots.Select(snapshot => snapshot.Summary).OfType<LocatedTelemetry>()
            .Where(summary => summary.Record.ProducerSequence is > 0)
            .OrderBy(summary => summary.Record.ProducerSequence);
        var seen = new HashSet<long>();
        long? previous = null;
        bool first = true;
        foreach (var summary in summaries)
        {
            var payload = summary.Record.Payload!;
            if (payload.ObservationRestarted is null)
                diagnostics.Add(new("observationRestartFlagMissing", "Summary has no observation restart flag.", summary.Location));
            else if (payload.ObservationRestarted.Value && !(first && payload.SnapshotSequence == 1))
                diagnostics.Add(new("observationRestarted", "Summary records restarted observation.", summary.Location));
            first = false;

            if (payload.SnapshotSequence is not long sequence)
            {
                diagnostics.Add(new("snapshotSequenceMissing", "Summary has no snapshot sequence.", summary.Location));
                continue;
            }
            if (sequence <= 0)
            {
                diagnostics.Add(new("snapshotSequenceInvalid", "Snapshot sequence must be positive.", summary.Location));
                continue;
            }

            if (!seen.Add(sequence))
                diagnostics.Add(new("snapshotDuplicate", "Snapshot sequence was already observed.", summary.Location));
            if (!previous.HasValue && sequence > 1)
                diagnostics.Add(new("snapshotLeadingGap", "First numbered Summary is after snapshot sequence 1.", summary.Location));
            else if (previous is long prior)
            {
                if (sequence < prior)
                    diagnostics.Add(new("snapshotReversed", "Snapshot sequence decreased in producer order.", summary.Location));
                else if (sequence - prior > 1)
                    diagnostics.Add(new("snapshotGap", "Snapshot sequence skipped one or more numbers.", summary.Location));
            }
            previous = sequence;
        }
    }

    private static string DecimalId(long value) => value.ToString(CultureInfo.InvariantCulture);
}
