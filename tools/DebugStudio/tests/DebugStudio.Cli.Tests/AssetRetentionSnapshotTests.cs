#nullable enable

using DebugStudio.Cli.Offline;
using DebugStudio.Export.Models;

namespace DebugStudio.Cli.Tests;

public sealed class AssetRetentionSnapshotTests
{
    [Theory]
    [InlineData(1, 2, "Title", 2)]
    [InlineData(1, 2, "title", 0)]
    [InlineData(0, 0, "Title", 0)]
    [InlineData(64, 65, "Title", 2)]
    public void CountsOnlyVerifiedSceneOwners(int ownerRows, int ownerRefs, string target, int expected)
    {
        var rows = new List<TelemetryExportRecord>
        {
            RetentionRecords.Summary(10, 121, 100, sceneRows: ownerRows, sceneRefs: ownerRefs, bindOmission: "OwnerLimitExceeded"),
        };
        for (int i = 0; i < ownerRows; i++)
            rows.Add(RetentionRecords.Owner(10, 121, 101 + i, i == 0 ? "Title" : $"Other-{i}", i == 0 ? 2 : 1));
        var captured = AssetRetentionSnapshotReader.Read(RetentionRecords.Locate(rows), target);
        var sample = Assert.Single(captured.Snapshots);
        Assert.Equal(expected, sample.OwnerRefs);
        Assert.Equal(ownerRows, sample.SceneRows.Count);
        Assert.Empty(sample.Diagnostics);
    }

    [Fact]
    public void SameNamedBindIsNotASceneOwner()
    {
        var captured = AssetRetentionSnapshotReader.Read(RetentionRecords.Locate([
            RetentionRecords.Summary(10, 121, 100),
            RetentionRecords.Owner(10, 121, 101, "Title", 8, stage: "Bind"),
        ]), "Title");
        var sample = Assert.Single(captured.Snapshots);
        Assert.Equal(0, sample.OwnerRefs);
        Assert.Empty(sample.SceneRows);
    }

    [Theory]
    [InlineData("noSummary", 121)]
    [InlineData("twoSummaries", 121)]
    [InlineData("differentFrame", null)]
    [InlineData("missingFrame", 121)]
    [InlineData("missingEndFrame", 121)]
    [InlineData("negativeFrame", null)]
    [InlineData("missingOwner", 121)]
    [InlineData("duplicateOwner", 121)]
    [InlineData("wrongTotal", 121)]
    [InlineData("overflowingTotal", 121)]
    [InlineData("missingOwnerRefs", 121)]
    [InlineData("emptyTarget", 121)]
    [InlineData("missingSceneCount", 121)]
    [InlineData("negativeTotal", 121)]
    [InlineData("sceneOmitted", 121)]
    [InlineData("tooManyOwners", 121)]
    [InlineData("mismatches", 121)]
    [InlineData("missingMismatches", 121)]
    [InlineData("missingOwnerSequence", 121)]
    [InlineData("missingSummarySequence", 121)]
    [InlineData("unknownStage", 121)]
    [InlineData("wrongKind", 121)]
    [InlineData("failedRow", 121)]
    [InlineData("noTrace", null)]
    public void IncompleteIsNotZero(string failure, int? expectedFrame)
    {
        var summary = RetentionRecords.Summary(10, 121, 100, sceneRows: 1, sceneRefs: 2);
        var owner = RetentionRecords.Owner(10, 121, 101, "Other", 2);
        TelemetryExportRecord[] rows = failure switch
        {
            "noSummary" => [owner],
            "twoSummaries" => [summary, owner, RetentionRecords.Summary(10, 121, 102, sceneRows: 1, sceneRefs: 2)],
            "differentFrame" => [summary, RetentionRecords.Owner(10, 122, 101, "Other", 2)],
            "missingFrame" => [summary, RetentionRecords.Owner(10, null, 101, "Other", 2)],
            "missingEndFrame" => [summary, RetentionRecords.Owner(10, 121, 101, "Other", 2, omitEndFrame: true)],
            "negativeFrame" => [summary, RetentionRecords.Owner(10, -1, 101, "Other", 2)],
            "missingOwner" => [summary],
            "duplicateOwner" => [RetentionRecords.Summary(10, 121, 100, sceneRows: 2, sceneRefs: 4), owner,
                RetentionRecords.Owner(10, 121, 102, "Other", 2)],
            "wrongTotal" => [summary, RetentionRecords.Owner(10, 121, 101, "Other", 1)],
            "overflowingTotal" => [RetentionRecords.Summary(10, 121, 100, sceneRows: 3, sceneRefs: 1),
                RetentionRecords.Owner(10, 121, 101, "A", int.MaxValue),
                RetentionRecords.Owner(10, 121, 102, "B", int.MaxValue),
                RetentionRecords.Owner(10, 121, 103, "C", 3)],
            "missingOwnerRefs" => [summary, RetentionRecords.Owner(10, 121, 101, "Other", null)],
            "emptyTarget" => [summary, RetentionRecords.Owner(10, 121, 101, "", 2)],
            "missingSceneCount" => [RetentionRecords.Summary(10, 121, 100, sceneRows: null, sceneRefs: 2), owner],
            "negativeTotal" => [RetentionRecords.Summary(10, 121, 100, sceneRefs: -1)],
            "sceneOmitted" => [RetentionRecords.Summary(10, 121, 100, sceneOmission: "OwnerLimitExceeded")],
            "tooManyOwners" => [RetentionRecords.Summary(10, 121, 100, sceneRows: 65, sceneRefs: 65),
                .. Enumerable.Range(1, 65).Select(index => RetentionRecords.Owner(10, 121, 100 + index, $"Other-{index}", 1))],
            "mismatches" => [RetentionRecords.Summary(10, 121, 100, mismatches: 1)],
            "missingMismatches" => [RetentionRecords.Summary(10, 121, 100, mismatches: null)],
            "missingOwnerSequence" => [summary, RetentionRecords.Owner(10, 121, null, "Other", 2)],
            "missingSummarySequence" => [RetentionRecords.Summary(10, 121, null)],
            "unknownStage" => [summary, RetentionRecords.Owner(10, 121, 101, "Other", 2, stage: "Unknown")],
            "wrongKind" => [summary, RetentionRecords.Owner(10, 121, 101, "Other", 2, kind: "span")],
            "failedRow" => [summary, RetentionRecords.Owner(10, 121, 101, "Other", 2, success: false)],
            "noTrace" => [RetentionRecords.Summary(null, 121, 100)],
            _ => throw new ArgumentOutOfRangeException(nameof(failure)),
        };

        var captured = AssetRetentionSnapshotReader.Read(RetentionRecords.Locate(rows), "Title");
        if (failure == "noTrace")
        {
            Assert.Empty(captured.Snapshots);
            Assert.NotNull(Assert.Single(captured.Diagnostics).Location);
            return;
        }

        var sample = Assert.Single(captured.Snapshots);
        Assert.Null(sample.OwnerRefs);
        Assert.Equal(expectedFrame, sample.Frame);
        Assert.NotEmpty(sample.Diagnostics);
        if (failure == "tooManyOwners")
        {
            Assert.Equal(65, sample.SceneRows.Count);
            Assert.Equal("invalidSceneTotals", Assert.Single(sample.Diagnostics).Code);
        }
        if (failure == "missingEndFrame")
            Assert.Equal("invalidSampleFrame", Assert.Single(sample.Diagnostics).Code);
        if (failure == "differentFrame")
        {
            var mismatch = Assert.Single(sample.Diagnostics, issue => issue.Code == "sampleFrameMismatch");
            Assert.Equal(2, mismatch.Location?.Line);
            Assert.Equal(1, mismatch.RelatedLocation?.Line);
        }
    }
}

internal static class RetentionRecords
{
    internal const string Session = "play";
    internal const string Target = "Title";

    internal static TelemetryExportRecord Summary(long? trace, int? frame, long? producer, long? snapshot = 1,
        bool? restarted = true, int? sceneRows = 0, int? sceneRefs = 0, int? mismatches = 0,
        string? sceneOmission = null, string? bindOmission = null, string session = Session, bool success = true) =>
        Retention(trace, frame, producer, new()
        {
            Shape = "AssetRetention", Stage = "Summary", SnapshotSequence = snapshot,
            ObservationRestarted = restarted, SceneOwnerRows = sceneRows, SceneOwnerRefs = sceneRefs,
            RefCountMismatches = mismatches, SceneOwnerOmissionReason = sceneOmission, BindOwnerOmissionReason = bindOmission,
        }, session, success: success);

    internal static TelemetryExportRecord Owner(long? trace, int? frame, long? producer, string target, int? refs,
        string stage = "Scene", string kind = "sample", bool success = true, string session = Session, bool omitEndFrame = false) =>
        Retention(trace, frame, producer, new()
        {
            Shape = "AssetRetention", Stage = stage, TargetIdentity = target, OwnerRefs = refs,
        }, session, kind, success, omitEndFrame);

    internal static TelemetryExportRecord Boundary(int? frame, long? producer, string target = Target,
        string stage = "AfterUnloading", long? instance = 1, string name = "ScenePhase", string kind = "span",
        string shape = "Lifecycle", bool success = true) =>
        Row(name, kind, producer, Session, null, null, frame,
            new() { Shape = shape, Stage = stage, TargetIdentity = target, InstanceSequence = instance }, success);

    internal static LocatedTelemetry[] Locate(IEnumerable<TelemetryExportRecord> rows) =>
        rows.Select((row, index) => new LocatedTelemetry(row, new("capture.ndjson", index + 1))).ToArray();

    private static TelemetryExportRecord Retention(long? trace, int? frame, long? producer,
        TelemetryExportPayload payload, string session, string kind = "sample", bool success = true, bool omitEndFrame = false) =>
        Row("AssetRetention", kind, producer, session, trace, frame, omitEndFrame ? null : frame, payload, success);

    private static TelemetryExportRecord Row(string name, string kind, long? producer, string session, long? trace,
        int? start, int? end, TelemetryExportPayload payload, bool success) => new()
    {
        TimestampUtc = "2026-01-01T00:00:00Z", TimestampUnixTimeMilliseconds = 1767225600000,
        Stream = "telemetry", SchemaVersion = 3, Name = name, Kind = kind, SessionId = session,
        ProducerSequence = producer, TraceId = trace, UnityFrameAtStart = start, UnityFrameAtEnd = end,
        Payload = payload, IsSuccess = success,
    };
}
