#nullable enable

using System.Text.Json;
using DebugStudio.Cli.Offline;
using DebugStudio.Export.Models;

namespace DebugStudio.Cli.Tests;

public sealed class FrameCaptureReaderTests
{
    private const long CaptureId = 35;
    private const string Session = "frame-session";
    private const string Target = "Cell";
    private const int EndFrame = 600;
    private const int First = EndFrame - 479;
    private const int Last = EndFrame + 120;

    [Fact]
    public void RejectsIncompleteOrMixedCapture()
    {
        var complete = Frames().Append(Boundary("Start", 2)).Append(Boundary("End", 3))
            .Append(Trigger(First - 1)).Reverse().ToArray();
        var duplicate = complete.Append(Sample(First));
        var mixed = duplicate.Append(Sample(First, session: "foreign"));
        var report = Run(mixed);
        Assert.Equal(0, report.Exit);
        Assert.Equal("complete", report.Result!.Status);
        Assert.Equal(1, report.Result.ExactDuplicateInputRows);
        Assert.Equal(600, report.Result.Samples!.Length);
        Assert.Equal(First, report.Result.Samples[0].Frame);
        Assert.Equal(Last, report.Result.Samples[^1].Frame);
        Assert.Equal(0, report.Result.AcquisitionMissingSlots);
        Assert.Equal(0, report.Result.SavedMissingSlots);
        Assert.Equal("no-before", report.Result.Comparison!.Status);
        Assert.Equal(0, report.Result.Comparison.Before);
        Assert.Equal(119, report.Result.Comparison.After);

        var missingSlot = complete.Where(row => row.Payload?.UnityFrame != First);
        var replacement = missingSlot.Append(Sample(First + 1, sequence: 10000));
        Assert.Equal(600, replacement.Count(row => row.Kind == "sample"));
        var invalid = Run(replacement);
        Assert.Equal(2, invalid.Exit);
        Assert.Equal("invalid", invalid.Result!.Status);
        Assert.Null(invalid.Result.AcquisitionMissingSlots);
        Assert.Null(invalid.Result.Samples);
        Assert.Null(invalid.Result.Comparison);
        Assert.Equal("invalid", Run(complete.Append(Sample(Last + 1, sequence: 20000))).Result!.Status);
        Assert.Equal("invalid", Run(complete.Append(Sample(First, sequence: 20000, elapsed: -1))).Result!.Status);
        var conflict = Run(complete.Append(Sample(First, elapsed: 8)));
        Assert.Equal(2, conflict.Exit);
        Assert.Null(conflict.Result);
        Assert.Contains("Conflicting selected identity", conflict.Error);

        var missingStart = Run(complete.Where(row => row.Payload?.Stage != "Start")).Result!;
        var missingEnd = Run(complete.Where(row => row.Payload?.Stage != "End")).Result!;
        foreach (var missing in new[] { missingStart, missingEnd })
        {
            Assert.Equal("unknown", missing.Status);
            Assert.Equal("unknown", missing.Comparison!.Status);
            Assert.Null(missing.Comparison.Before);
            Assert.Null(missing.AcquisitionMissingSlots);
            Assert.Null(missing.SavedMissingSlots);
        }

        CheckShortfall(missingSlot, acquisition: 0, saved: 1);
        var acquisitionGap = missingSlot.Where(row => row.Payload?.Stage != "End").Append(Boundary("End", 3, valid: 599));
        CheckShortfall(acquisitionGap, acquisition: 1, saved: 0);
        CheckShortfall(acquisitionGap.Where(row => row.Payload?.UnityFrame != First + 1), acquisition: 1, saved: 1);

        var withoutTrigger = complete.Where(row => row.Name != "SceneLoad");
        var compared = Run(withoutTrigger.Append(Trigger(First + 10))).Result!;
        Assert.Equal("comparable", compared.Comparison!.Status);
        Assert.Equal(10, compared.Comparison.Before);
        Assert.Equal(471, compared.Comparison.Overlapping);
        Assert.Equal(119, compared.Comparison.After);
        foreach (var broken in new[] { withoutTrigger, withoutTrigger.Append(Trigger(null)), withoutTrigger.Append(Trigger(2, "Other")) })
        {
            var unknown = Run(broken).Result!;
            Assert.Equal("complete", unknown.Status);
            Assert.Equal("unknown", unknown.Comparison!.Status);
            Assert.Null(unknown.Comparison.Before);
        }

        var partial = Run(complete, suffix: "{\"schemaVersion\":");
        Assert.Equal(2, partial.Exit);
        Assert.Null(partial.Result);
        Assert.Contains("Malformed JSON", partial.Error);
        Assert.Equal(2, Run(complete, extra: ["--name", "FrameIntervalCapture"]).Exit);
        Assert.Equal(2, Run(complete, extra: ["--target", Target]).Exit);
        Assert.Equal(2, Run(complete, extra: ["--stage", "Start"]).Exit);
    }

    [Theory]
    [InlineData("-35", -35L)]
    [InlineData("0", 0L)]
    public void CaptureTraceIdAcceptsSignedProducerIds(string text, long expected)
    {
        var options = TelemetryQueryArguments.Parse(["telemetry", "--input", "rolling.ndjson", "--session", Session, "--frame-capture", text]);
        Assert.Equal(expected, options.FrameCapture);
    }

    private static void CheckShortfall(IEnumerable<TelemetryExportRecord> rows, int acquisition, int saved)
    {
        var report = Run(rows).Result!;
        Assert.Equal("incomplete", report.Status);
        Assert.Equal(acquisition, report.AcquisitionMissingSlots);
        Assert.Equal(saved, report.SavedMissingSlots);
    }

    private static IEnumerable<TelemetryExportRecord> Frames() =>
        Enumerable.Range(First, 600).Select(frame => Sample(frame));

    private static TelemetryExportRecord Sample(int frame, long? sequence = null, string session = Session, long elapsed = 0) =>
        Row("FrameIntervalCapture", "sample", sequence ?? frame + 1000, session,
            new() { Shape = "FrameInterval", TargetIdentity = Target, UnityFrame = frame, IntervalMicroseconds = elapsed });

    private static TelemetryExportRecord Boundary(string stage, long sequence, int valid = 600) =>
        Row("FrameIntervalCapture", "event", sequence, Session, new()
        {
            Shape = "FrameInterval", TargetIdentity = Target, Stage = stage, FirstFrame = First, LastFrame = Last,
            ExpectedSlots = 600, TriggerProducerSequence = stage == "Start" ? 1 : null,
            ValidSlots = stage == "End" ? valid : null, MissingSlots = stage == "End" ? 600 - valid : null,
        });

    private static TelemetryExportRecord Trigger(int? start, string target = Target) =>
        Row("SceneLoad", "span", 1, Session, new() { Shape = "TimingMemory", TargetIdentity = target, Stage = "Completed" },
            start, EndFrame);

    private static TelemetryExportRecord Row(string name, string kind, long sequence, string session,
        TelemetryExportPayload payload, int? start = null, int? end = null) => new()
    {
        TimestampUtc = "2026-12-22T00:00:00Z", TimestampUnixTimeMilliseconds = 1, Stream = "telemetry",
        Name = name, Kind = kind, SchemaVersion = 3, SessionId = session, ProducerSequence = sequence,
        TraceId = name == "FrameIntervalCapture" ? CaptureId : 4, SpanId = sequence == 2 ? CaptureId : 1000 + sequence,
        IsSuccess = true, UnityFrameAtStart = start, UnityFrameAtEnd = end, Payload = payload,
    };

    private static (int Exit, FrameCaptureReport? Result, string Error) Run(IEnumerable<TelemetryExportRecord> rows,
        string suffix = "", string[]? extra = null)
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, string.Join("\n", rows.Select(TelemetryNdjsonReaderTests.Json)) + "\n" + suffix);
            using var output = new StringWriter();
            using var error = new StringWriter();
            string[] args = ["telemetry", "--input", file, "--session", Session, "--frame-capture", "35", .. extra ?? []];
            int exit = TelemetryQueryCommand.Execute(args, output, error);
            var report = output.GetStringBuilder().Length == 0 ? null :
                JsonSerializer.Deserialize<FrameCaptureReport>(output.ToString(),
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            return (exit, report, error.ToString());
        }
        finally { File.Delete(file); }
    }
}
