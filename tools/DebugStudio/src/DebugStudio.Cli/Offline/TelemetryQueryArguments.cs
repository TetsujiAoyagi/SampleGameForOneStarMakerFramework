#nullable enable

namespace DebugStudio.Cli.Offline;

internal sealed record TelemetryQueryOptions(string[] Files, HashSet<string> Names, HashSet<string> Targets,
    HashSet<string> Stages, HashSet<string> Sessions);

internal static class TelemetryQueryArguments
{
    internal const string Synopsis = "debugstudio-cli telemetry --input <file>... [--name <name>] [--target <identity>] [--stage <stage>] [--session <id>]";

    internal static TelemetryQueryOptions Parse(string[] args)
    {
        var files = new List<string>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        var targets = new HashSet<string>(StringComparer.Ordinal);
        var stages = new HashSet<string>(StringComparer.Ordinal);
        var sessions = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 1; i < args.Length; i++)
        {
            var option = args[i];
            if (option is not ("--input" or "--name" or "--target" or "--stage" or "--session"))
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
                case "--session": sessions.Add(value); break;
            }
        }
        if (files.Count == 0) throw new ComparisonInputException(2, "Telemetry requires --input.");
        return new(files.ToArray(), names, targets, stages, sessions);
    }
}
