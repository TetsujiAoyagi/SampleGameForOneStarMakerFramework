#nullable enable

namespace DebugStudio.Cli.Offline;

internal static class TelemetryQueryCommand
{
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
            var input = TelemetryNdjsonReader.Read(options.Files, options.Sessions.Count == 0 ? null : options.Sessions, true, error);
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
