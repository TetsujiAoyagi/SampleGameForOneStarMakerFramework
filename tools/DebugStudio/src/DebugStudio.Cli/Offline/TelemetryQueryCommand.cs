#nullable enable

using System.Text.Json;
using System.Text.Json.Serialization;

namespace DebugStudio.Cli.Offline;

internal static class TelemetryQueryCommand
{
    private static readonly JsonSerializerOptions CaptureOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
    private static readonly JsonSerializerOptions RetentionOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal static int Execute(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length == 2 && args[1] is "--help" or "-h" or "help")
        {
            error.WriteLine(TelemetryQueryArguments.Synopsis);
            return 0;
        }
        try
        {
            var options = TelemetryQueryArguments.Parse(args);
            var input = TelemetryNdjsonReader.Read(options.Files, options.Sessions.Count == 0 ? null : options.Sessions,
                skipPartial: !options.FrameCapture.HasValue && options.SceneRetention is null, error);
            if (options.SceneRetention is { } sceneIdentity)
            {
                var result = SceneRetentionReport.Create(input, options.Files, options.Sessions.Single(), sceneIdentity);
                output.WriteLine(JsonSerializer.Serialize(result, RetentionOptions));
                return 0;
            }
            if (options.FrameCapture is long captureId)
            {
                var result = FrameCaptureReader.Read(input, options.Sessions.Single(), captureId);
                output.WriteLine(JsonSerializer.Serialize(result, CaptureOptions));
                return result.Status == "invalid" ? 2 : 0;
            }
            foreach (var row in input.SelectedRows)
            {
                var record = row.Record;
                if (!Matches(options.Names, record.Name) || !Matches(options.Targets, record.Payload?.TargetIdentity) ||
                    !Matches(options.Stages, record.Payload?.Stage)) continue;
                output.WriteLine(row.OriginalLine);
            }
            return 0;
        }
        catch (ComparisonInputException ex)
        {
            error.WriteLine(ex.Message);
            return ex.ExitCode;
        }
    }

    private static bool Matches(HashSet<string> values, string? value) => values.Count == 0 || value is not null && values.Contains(value);
}
