#nullable enable

namespace DebugStudio.Cli.Offline;

internal sealed record TelemetryQueryOptions(string[] Files, HashSet<string> Names, HashSet<string> Targets,
    HashSet<string> Stages, HashSet<string> Sessions, long? FrameCapture, string? SceneRetention);

internal static class TelemetryQueryArguments
{
    internal const string Synopsis = """
        debugstudio-cli telemetry --input <file>... [--name <name>] [--target <identity>] [--stage <stage>] [--session <id>]
        debugstudio-cli telemetry --input <file>... --session <id> --frame-capture <traceId>
        debugstudio-cli telemetry --input <file>... --session <id> --scene-retention <identity>
        """;

    internal static TelemetryQueryOptions Parse(string[] args)
    {
        var files = new List<string>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        var targets = new HashSet<string>(StringComparer.Ordinal);
        var stages = new HashSet<string>(StringComparer.Ordinal);
        var sessions = new HashSet<string>(StringComparer.Ordinal);
        int sessionCount = 0;
        long? frameCapture = null;
        string? sceneRetention = null;
        for (var i = 1; i < args.Length; i++)
        {
            var option = args[i];
            if (option is not ("--input" or "--name" or "--target" or "--stage" or "--session" or "--frame-capture" or "--scene-retention"))
                throw new ComparisonInputException(2, $"Unsupported telemetry argument '{TelemetryNdjsonReader.Escape(option)}'.");
            if (++i >= args.Length || string.IsNullOrEmpty(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal))
                throw new ComparisonInputException(2, $"Missing value for '{option}'.");
            var value = args[i];
            switch (option)
            {
                case "--input":
                    if (!CompareArguments.IsLocalInput(value)) throw new ComparisonInputException(2, "The --input value must name an explicit local file.");
                    files.Add(value); break;
                case "--name": names.Add(value); break;
                case "--target": targets.Add(value); break;
                case "--stage": stages.Add(value); break;
                case "--session":
                    sessionCount++;
                    sessions.Add(value);
                    break;
                case "--frame-capture":
                    if (frameCapture.HasValue ||
                        !long.TryParse(value, System.Globalization.NumberStyles.AllowLeadingSign,
                            System.Globalization.CultureInfo.InvariantCulture, out long traceId))
                        throw new ComparisonInputException(2, "Provide one Int64 trace ID for --frame-capture.");
                    frameCapture = traceId;
                    break;
                case "--scene-retention":
                    if (sceneRetention is not null || string.IsNullOrWhiteSpace(value))
                        throw new ComparisonInputException(2, "Provide one nonblank identity for --scene-retention.");
                    sceneRetention = value;
                    break;
            }
        }
        if (files.Count == 0) throw new ComparisonInputException(2, "Telemetry requires --input.");
        bool hasRowFilters = names.Count != 0 || targets.Count != 0 || stages.Count != 0;
        if (sceneRetention is not null && (sessionCount != 1 || string.IsNullOrWhiteSpace(sessions.Single()) ||
            hasRowFilters || frameCapture.HasValue))
            throw new ComparisonInputException(2, "--scene-retention requires one nonblank --session and disallows --name, --target, --stage and --frame-capture.");
        if (frameCapture.HasValue && (sessions.Count != 1 || hasRowFilters))
            throw new ComparisonInputException(2, "--frame-capture requires one --session and disallows --name, --target and --stage.");
        return new(files.ToArray(), names, targets, stages, sessions, frameCapture, sceneRetention);
    }
}
