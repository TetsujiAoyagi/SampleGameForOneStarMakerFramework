#nullable enable

using DebugStudio.Cli.Offline;
using DebugStudio.Export.Models;
using static DebugStudio.Cli.Tests.RetentionRecords;

namespace DebugStudio.Cli.Tests;

public sealed class SceneRetentionReportTests
{
    [Fact]
    public void UsesOnlyStrictlyLaterFrames()
    {
        TelemetryExportRecord[] boundaries = [
            Boundary(180, 90), Boundary(120, 20), Boundary(118, 18, instance: null),
            Boundary(116, 16, name: "SceneUnload", stage: "Completed"), Boundary(173, 73, stage: "PreLoading"),
            Boundary(180, 91),
        ];
        TelemetryExportRecord[] onlySame = [.. boundaries, Summary(180, 180, 95, sceneRows: 1, sceneRefs: 1)];
        var noLater = Report(onlySame);
        Assert.Equal("noLaterSample", noLater.Reason);
        Assert.Equal(new[] { "20", "90", "91" }, noLater.Boundaries.Select(boundary => boundary.ProducerSequence));
        Assert.Empty(noLater.Samples);
        Assert.Contains(noLater.Diagnostics, issue => issue.Code == "sameFrameAsBoundary");
        Assert.Contains(noLater.Diagnostics, issue => issue.Code == "sceneTotalsMismatch");
        Assert.Contains(noLater.Diagnostics, issue => issue.Code == "invalidBoundary" && issue.Location!.Line == 3);
        var noBoundary = Report([
            boundaries[2], boundaries[3], Boundary(119, 21, success: false),
            Boundary(119, 22, kind: "sample"), Boundary(119, 23, shape: "AssetRetention"), Summary(120, 120, 25),
        ]);
        Assert.Equal("noBoundary", noBoundary.Reason);
        Assert.Empty(noBoundary.Boundaries);
        Assert.Equal(new[] { 1, 3, 4, 5 }, noBoundary.Diagnostics.Where(issue => issue.Code == "invalidBoundary")
            .Select(issue => issue.Location!.Line));

        var noUsable = Report([.. onlySame, Summary(181, 181, 96, sceneRows: 1, sceneRefs: 1)]);
        Assert.Equal("noUsableSample", noUsable.Reason);
        Assert.Equal("unknown", Assert.Single(noUsable.Samples).Status);

        TelemetryExportRecord[] observations = [
            Boundary(120, 20), Summary(119, 119, 19), Summary(120, 120, 21, snapshot: 2, restarted: false),
            Summary(121, 121, 30, snapshot: 3, restarted: false),
            Summary(150, 150, 40, snapshot: 4, restarted: false, sceneRows: 1, sceneRefs: 1),
            Summary(180, 180, 50, snapshot: 5, restarted: false, sceneRows: 1, sceneRefs: 2),
            Owner(180, 180, 51, Target, 2),
        ];
        foreach (var rows in new[] { observations, observations.Append(Boundary(173, 45, stage: "PreLoading")).ToArray() })
        {
            var report = Report(rows.Reverse());
            Assert.Equal("observed", report.Status);
            Assert.Equal("unknown", report.Attribution);
            Assert.Equal(new[] { 121, 150, 180 }, report.Samples.Select(sample => sample.Frame));
            Assert.Equal(new[] { "zero", "unknown", "positive" }, report.Samples.Select(sample => sample.Status));
            Assert.Equal(new int?[] { 0, null, 2 }, report.Samples.Select(sample => sample.OwnerRefs));
        }
    }

    [Fact]
    public void ReportsObservationGaps()
    {
        var report = Report([
            Summary(9, 127, 95, snapshot: 7, restarted: false),
            Summary(1, 110, 10, snapshot: 2, restarted: false),
            Summary(2, 111, 12, snapshot: 3, restarted: false),
            Summary(3, null, 15, snapshot: 5, restarted: false),
            Boundary(120, 20),
            Summary(4, 122, 90, snapshot: 6),
            Summary(5, 123, 91, snapshot: 4, restarted: false),
            Summary(6, 124, 92, snapshot: 6, restarted: false),
            Summary(7, 125, 93, snapshot: null, restarted: null),
            Summary(8, 126, 94, snapshot: 0, restarted: false),
        ]);
        Assert.Equal("observed", report.Status);
        Assert.Equal(new[] { 122, 123, 124, 125, 126, 127 }, report.Samples.Select(sample => sample.Frame));
        Assert.Contains(report.Diagnostics, issue => issue.Code == "snapshotLeadingGap" && issue.Location!.Line == 2);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "snapshotGap" && issue.Location!.Line == 4);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "sampleFrameUnknown" && issue.Location!.Line == 4);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "observationRestarted" && issue.Location!.Line == 6);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "snapshotReversed" && issue.Location!.Line == 7);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "snapshotDuplicate" && issue.Location!.Line == 8);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "snapshotSequenceMissing" && issue.Location!.Line == 9);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "observationRestartFlagMissing" && issue.Location!.Line == 9);
        Assert.Contains(report.Diagnostics, issue => issue.Code == "snapshotSequenceInvalid" && issue.Location!.Line == 10);

        var consecutive = Report([
            Summary(1, 110, 10), Boundary(120, 20),
            Summary(2, 121, 21, snapshot: 2, restarted: false, success: false),
            Summary(3, 122, 1000, snapshot: 3, restarted: false),
        ]);
        Assert.Empty(consecutive.Diagnostics);
        Assert.Collection(consecutive.Samples, sample =>
        {
            Assert.Equal("unknown", sample.Status);
            Assert.Null(sample.OwnerRefs);
            Assert.Contains(sample.Diagnostics, issue => issue.Code == "invalidSampleRow");
        }, sample =>
        {
            Assert.Equal("zero", sample.Status);
            Assert.Equal(0, sample.OwnerRefs);
        });
        Assert.Equal("noLaterSample", Report([Boundary(120, 20)]).Reason);
    }

    private static SceneRetentionReport Report(IEnumerable<TelemetryExportRecord> rows)
    {
        var located = Locate(rows);
        return SceneRetentionReport.Create(new(located, new(located.Length, 0, located.Length, 0, 0, 0, 0, 0), []),
            ["capture.ndjson"], Session, Target);
    }
}
