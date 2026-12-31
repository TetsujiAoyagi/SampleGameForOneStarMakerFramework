#nullable enable

using System.Text.Json;
using DebugStudio.Cli.Offline;
using DebugStudio.Export.Models;
using static DebugStudio.Cli.Tests.RetentionRecords;

namespace DebugStudio.Cli.Tests;

public sealed class SceneRetentionCommandTests : IDisposable
{
    private const string ManualBoundary =
        """{"@timestamp":"2026-01-01T00:00:00Z","timestampUnixTimeMilliseconds":1767225600000,"stream":"telemetry","schemaVersion":3,"name":"ScenePhase","kind":"span","sessionId":"play","producerSequence":1,"unityFrameAtEnd":120,"isSuccess":true,"payload":{"shape":"Lifecycle","targetIdentity":"Title","stage":"AfterUnloading","instanceSequence":1}}""";
    private static readonly JsonSerializerOptions ExportOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("debugstudio-retention-");

    [Theory]
    [InlineData("missingSession")]
    [InlineData("duplicateSession")]
    [InlineData("duplicateTarget")]
    [InlineData("blankSession")]
    [InlineData("blankTarget")]
    [InlineData("name")]
    [InlineData("stage")]
    [InlineData("target")]
    [InlineData("frameCapture")]
    [InlineData("missingFile")]
    [InlineData("validTail")]
    [InlineData("invalidTail")]
    [InlineData("foreignZeroSequence")]
    [InlineData("conflictingIdentity")]
    [InlineData("invalidType")]
    public void ValidatesModeAndInput(string example)
    {
        string file = Path.Combine(directory.FullName, "input.ndjson");
        string content = example switch
        {
            "invalidTail" => ManualBoundary + "\n{",
            "foreignZeroSequence" => ManualBoundary + "\n" + Export(Summary(121, 121, 0, session: "foreign")),
            "conflictingIdentity" => ManualBoundary + "\n" + Export(Boundary(122, 1)),
            "invalidType" => ManualBoundary + "\n" + ManualBoundary.Replace("\"instanceSequence\":1", "\"instanceSequence\":\"1\"", StringComparison.Ordinal),
            _ => ManualBoundary,
        };
        if (example != "missingFile")
            File.WriteAllText(file, content);
        string[] filters = example switch
        {
            "missingSession" => ["--scene-retention", Target],
            "duplicateSession" => ["--session", Session, "--session", Session, "--scene-retention", Target],
            "duplicateTarget" => ["--session", Session, "--scene-retention", Target, "--scene-retention", Target],
            "blankSession" => ["--session", " ", "--scene-retention", Target],
            "blankTarget" => ["--session", Session, "--scene-retention", " "],
            "name" or "stage" or "target" => ["--session", Session, "--scene-retention", Target, $"--{example}", Target],
            "frameCapture" => ["--session", Session, "--scene-retention", Target, "--frame-capture", "1"],
            _ => ["--session", Session, "--scene-retention", Target],
        };
        var result = Execute(["telemetry", "--input", file, .. filters]);
        if (example == "validTail")
        {
            using var report = ReadReport(result);
            Assert.Equal("noLaterSample", report.RootElement.GetProperty("reason").GetString());
            Assert.Single(report.RootElement.GetProperty("boundaries").EnumerateArray());
            return;
        }
        Assert.Equal(example == "missingFile" ? 1 : 2, result.ExitCode);
        Assert.Empty(result.Output);
        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void MergesRollingFiles()
    {
        var summary = Summary(long.MinValue, 121, 9007199254740995, sceneRows: 1, sceneRefs: 2);
        var detail = Owner(long.MinValue, 121, 9007199254740996, Target, 2);
        string first = Write("first.ndjson", Export(Boundary(120, 9007199254740993, instance: long.MaxValue)), Export(summary));
        string second = Write("second.ndjson", Export(detail),
            Export(Summary(0, 122, 9007199254740997, snapshot: 2, restarted: false)),
            Export(Summary(long.MaxValue, 122, 9007199254740998, snapshot: 3, restarted: false)),
            Export(Summary(long.MinValue, 121, 9007199254740995, sceneRows: 0, sceneRefs: 0, session: "foreign")),
            Export(Boundary(119, 2, stage: "PreLoading")));
        string replay = Write("replay.ndjson", Export(summary));

        using var original = ReadReport(Run(first, second));
        using var reversed = ReadReport(Run(second, first, replay));
        var before = original.RootElement;
        var after = reversed.RootElement;
        Assert.Equal("observed", after.GetProperty("status").GetString());
        var samples = after.GetProperty("samples").EnumerateArray().ToArray();
        Assert.Equal(new[] { "-9223372036854775808", "0", "9223372036854775807" },
            samples.Select(sample => sample.GetProperty("traceId").GetString()));
        Assert.Equal(new[] { 2, 0, 0 }, samples.Select(sample => sample.GetProperty("ownerRefs").GetInt32()));
        var boundary = Assert.Single(after.GetProperty("boundaries").EnumerateArray());
        Assert.Equal("9223372036854775807", boundary.GetProperty("instanceSequence").GetString());
        Assert.Equal("9007199254740993", boundary.GetProperty("producerSequence").GetString());
        Assert.Equal(2, boundary.GetProperty("location").GetProperty("inputIndex").GetInt32());
        Assert.Equal(1, samples[0].GetProperty("sceneRows")[0].GetProperty("inputIndex").GetInt32());
        Assert.Equal(1, before.GetProperty("samples")[0].GetProperty("summary").GetProperty("inputIndex").GetInt32());
        Assert.Equal(2, samples[0].GetProperty("summary").GetProperty("inputIndex").GetInt32());
        foreach (var key in new[] { "nonblankRows", "exactDuplicateRows" })
            Assert.Equal(before.GetProperty("counts").GetProperty(key).GetInt64() + 1,
                after.GetProperty("counts").GetProperty(key).GetInt64());
        Assert.Equal(1, after.GetProperty("counts").GetProperty("otherSessionTelemetryRows").GetInt64());
        Assert.Equal(before.GetProperty("samples").EnumerateArray().Select(Reading), samples.Select(Reading));
        using var repeatedPath = ReadReport(Run(first, second, first));
        Assert.Equal(1, repeatedPath.RootElement.GetProperty("samples")[0].GetProperty("summary").GetProperty("inputIndex").GetInt32());
        Assert.DoesNotContain(directory.FullName, after.GetRawText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("mixed", "observed", null, 1, 1)]
    [InlineData("summaryOnly", "unknown", "noBoundary", 0, 0)]
    [InlineData("differentName", "unknown", "noBoundary", 1, 0)]
    [InlineData("earlierPhase", "unknown", "noBoundary", 1, 1)]
    [InlineData("doubleSummary", "unknown", "noUsableSample", 1, 1)]
    [InlineData("missingSequence", "unknown", "noUsableSample", 1, 1)]
    public void ReportsEvidenceThroughCli(string example, string status, string? reason, int phaseRows, int targetRows)
    {
        var sample = Summary(121, 121, 2);
        string[] rows = example switch
        {
            "mixed" => [ManualBoundary, Export(sample),
                Export(Summary(150, 150, 3, snapshot: 2, restarted: false, sceneRows: 1, sceneRefs: 1)),
                Export(Summary(180, 180, 4, snapshot: 3, restarted: false, sceneRows: 1, sceneRefs: 2)),
                Export(Owner(180, 180, 5, Target, 2))],
            "summaryOnly" => [Export(sample)],
            "differentName" => [Export(Boundary(120, 1, target: "title")), Export(sample)],
            "earlierPhase" => [Export(Boundary(120, 1, stage: "PreLoading")), Export(sample)],
            "doubleSummary" => [ManualBoundary, Export(sample), Export(Summary(121, 121, 3))],
            "missingSequence" => [ManualBoundary, Export(Summary(121, 121, null))],
            _ => throw new ArgumentOutOfRangeException(nameof(example)),
        };
        using var report = ReadReport(Run(Write("capture.ndjson", rows)));
        var root = report.RootElement;
        Assert.Equal(1, root.GetProperty("reportVersion").GetInt32());
        Assert.Equal("identityAtSample", root.GetProperty("scope").GetString());
        Assert.Equal("unknown", root.GetProperty("attribution").GetString());
        Assert.Equal(status, root.GetProperty("status").GetString());
        Assert.Equal(reason, root.GetProperty("reason").GetString());
        Assert.Equal(phaseRows, root.GetProperty("counts").GetProperty("scenePhaseRows").GetInt64());
        Assert.Equal(targetRows, root.GetProperty("counts").GetProperty("targetScenePhaseRows").GetInt64());

        var samples = root.GetProperty("samples");
        if (example == "mixed")
        {
            Assert.Equal(0, samples[0].GetProperty("ownerRefs").GetInt32());
            Assert.Equal(JsonValueKind.Null, samples[1].GetProperty("ownerRefs").ValueKind);
            Assert.Equal(2, samples[2].GetProperty("ownerRefs").GetInt32());
            Assert.Equal(4, samples[2].GetProperty("summary").GetProperty("line").GetInt32());
            Assert.Equal(5, samples[2].GetProperty("sceneRows")[0].GetProperty("line").GetInt32());
            Assert.Contains(samples[1].GetProperty("diagnostics").EnumerateArray(),
                issue => issue.GetProperty("location").GetProperty("line").GetInt32() == 3);
        }
        else if (reason == "noUsableSample")
        {
            Assert.Equal(JsonValueKind.Null, Assert.Single(samples.EnumerateArray()).GetProperty("ownerRefs").ValueKind);
        }
        else
        {
            Assert.Empty(samples.EnumerateArray());
        }
    }

    private static (int Frame, string? Trace, string? Status, int Refs) Reading(JsonElement sample) =>
        (sample.GetProperty("frame").GetInt32(), sample.GetProperty("traceId").GetString(),
            sample.GetProperty("status").GetString(), sample.GetProperty("ownerRefs").GetInt32());

    private static string Export(TelemetryExportRecord row) => JsonSerializer.Serialize(row, ExportOptions);

    private string Write(string name, params string[] rows)
    {
        string path = Path.Combine(directory.FullName, name);
        File.WriteAllLines(path, rows);
        return path;
    }

    private static (int ExitCode, string Output, string Error) Run(params string[] files) =>
        Execute(["telemetry", .. files.SelectMany(file => new[] { "--input", file }), "--session", Session, "--scene-retention", Target]);

    private static (int ExitCode, string Output, string Error) Execute(string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exitCode = TelemetryQueryCommand.Execute(args, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    private static JsonDocument ReadReport((int ExitCode, string Output, string Error) result)
    {
        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Error);
        return JsonDocument.Parse(result.Output);
    }

    public void Dispose() => directory.Delete(recursive: true);
}
