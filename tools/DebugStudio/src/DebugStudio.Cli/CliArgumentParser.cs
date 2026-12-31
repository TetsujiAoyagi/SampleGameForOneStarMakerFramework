#nullable enable

using System;
using System.Globalization;
using DebugStudio.Client;

namespace DebugStudio.Cli;

public static class CliArgumentParser
{
    private static readonly Uri DefaultControlUri = DebugStudioControlPlaneDefaults.DefaultControlUri;
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

    public static CliParseResult Parse(string[] args)
    {
        if (args is null)
        {
            throw new ArgumentNullException(nameof(args));
        }

        if (args.Length == 0)
        {
            return CliParseResult.Usage("A subcommand is required.", exitCode: 2);
        }

        if (IsHelpToken(args[0]))
        {
            return CliParseResult.Usage(exitCode: 0);
        }

        if (string.Equals(args[0], "hierarchy", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(args[0], "inspect", StringComparison.OrdinalIgnoreCase))
            return ParseRead(args);

        if (!string.Equals(args[0], "send", StringComparison.OrdinalIgnoreCase))
        {
            return CliParseResult.Usage($"Unsupported subcommand '{args[0]}'.", exitCode: 2);
        }

        Uri controlUri = DefaultControlUri;
        string? commandType = null;
        var payloadJson = "{}";
        var timeout = DefaultTimeout;

        for (var index = 1; index < args.Length; index++)
        {
            var token = args[index];
            if (IsHelpToken(token))
            {
                return CliParseResult.Usage(exitCode: 0);
            }

            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                return CliParseResult.Usage($"Unexpected argument '{token}'.", exitCode: 2);
            }

            if (index + 1 >= args.Length)
            {
                return CliParseResult.Usage($"Missing value for option '{token}'.", exitCode: 2);
            }

            var value = args[++index];
            switch (token)
            {
                case "--control-uri":
                case "--uri":
                    if (!Uri.TryCreate(value, UriKind.Absolute, out var parsedUri) ||
                        parsedUri.Scheme is not ("ws" or "wss"))
                    {
                        return CliParseResult.Usage("The --control-uri value must be an absolute ws:// or wss:// URI.", exitCode: 2);
                    }

                    controlUri = parsedUri;
                    break;

                case "--command":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return CliParseResult.Usage("The --command value cannot be empty.", exitCode: 2);
                    }

                    commandType = value.Trim();
                    break;

                case "--payload":
                    payloadJson = value ?? "{}";
                    break;

                case "--timeout-seconds":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ||
                        seconds <= 0)
                    {
                        return CliParseResult.Usage("The --timeout-seconds value must be a positive number.", exitCode: 2);
                    }

                    timeout = TimeSpan.FromSeconds(seconds);
                    break;

                default:
                    return CliParseResult.Usage($"Unsupported option '{token}'.", exitCode: 2);
            }
        }

        if (string.IsNullOrWhiteSpace(commandType))
        {
            return CliParseResult.Usage("The --command option is required.", exitCode: 2);
        }

        return CliParseResult.Ok(new SendCommandCliOptions(controlUri, commandType, payloadJson, timeout));
    }

    private static CliParseResult ParseRead(string[] args)
    {
        var operation = args[0].ToLowerInvariant();
        long nodeId = 0;
        var index = 1;
        if (operation == "inspect")
        {
            if (index < args.Length && IsHelpToken(args[index])) return CliParseResult.Usage(exitCode: 0);
            if (index >= args.Length || !long.TryParse(args[index++], NumberStyles.None, CultureInfo.InvariantCulture, out nodeId) || nodeId <= 0)
                return CliParseResult.Usage("inspect requires a positive Int64 NodeId.", 2);
        }
        var uri = DefaultControlUri;
        var timeout = DefaultTimeout;
        for (; index < args.Length; index++)
        {
            var token = args[index];
            if (IsHelpToken(token)) return CliParseResult.Usage(exitCode: 0);
            if (index + 1 >= args.Length) return CliParseResult.Usage($"Missing value for option '{token}'.", 2);
            var value = args[++index];
            switch (token)
            {
                case "--control-uri":
                    if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed) || parsed.Scheme is not ("ws" or "wss"))
                        return CliParseResult.Usage("The --control-uri value must be an absolute ws:// or wss:// URI.", 2);
                    uri = parsed;
                    break;
                case "--timeout-seconds":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ||
                        !double.IsFinite(seconds) || seconds <= 0 || seconds > 60)
                        return CliParseResult.Usage("Read timeout must be greater than zero and at most 60 seconds.", 2);
                    timeout = TimeSpan.FromSeconds(seconds);
                    if (timeout <= TimeSpan.Zero) return CliParseResult.Usage("Read timeout is too small.", 2);
                    break;
                default: return CliParseResult.Usage($"Unsupported option '{token}'.", 2);
            }
        }
        return CliParseResult.Read(new ReadCommandCliOptions(uri, operation, nodeId, timeout));
    }
    public static string GetUsageText()
    {
        return """
Usage:
  debugstudio-cli send --command <name> [--control-uri <ws-uri>] [--payload <json>] [--timeout-seconds <seconds>]
  debugstudio-cli hierarchy [--control-uri <ws-uri>] [--timeout-seconds <seconds>]
  debugstudio-cli inspect <NodeId> [--control-uri <ws-uri>] [--timeout-seconds <seconds>]
  debugstudio-cli compare --input <file.ndjson> [--input <other.ndjson> ...] --baseline-session <id> --candidate-session <id> [--format text|json]
  debugstudio-cli telemetry --input <file.ndjson> [--name <name>] [--target <identity>] [--stage <stage>] [--session <id>]
  debugstudio-cli telemetry --input <file.ndjson> [--input <other.ndjson> ...] --session <id> --scene-retention <identity>

Read commands use retained hierarchy and best-effort TargetId matching. Read NodeIds again from hierarchy after each Play restart; an old ID can identify another object. Inspector reads may use a same-target GUI response and update that GUI target. Read timeout defaults to 15 seconds, maximum 60.

Example:
  debugstudio-cli send --control-uri ws://127.0.0.1:5012/cli-control/ --command debugsocket.ping --payload "{}"
""";
    }

    private static bool IsHelpToken(string token)
    {
        return string.Equals(token, "--help", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(token, "-h", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(token, "help", StringComparison.OrdinalIgnoreCase);
    }
}

public sealed record SendCommandCliOptions(
    Uri ControlUri,
    string CommandType,
    string PayloadJson,
    TimeSpan Timeout);

public sealed class CliParseResult
{
    private CliParseResult(bool success, bool showUsage, int exitCode, string? errorMessage, SendCommandCliOptions? options)
    {
        Success = success;
        ShowUsage = showUsage;
        ExitCode = exitCode;
        ErrorMessage = errorMessage;
        Options = options;
    }

    public bool Success { get; }

    public bool ShowUsage { get; }

    public int ExitCode { get; }

    public string? ErrorMessage { get; }

    public SendCommandCliOptions? Options { get; }

    public ReadCommandCliOptions? ReadOptions { get; private init; }

    public static CliParseResult Read(ReadCommandCliOptions options) =>
        new CliParseResult(true, false, 0, null, null) { ReadOptions = options };

    public static CliParseResult Ok(SendCommandCliOptions options)
    {
        return new CliParseResult(success: true, showUsage: false, exitCode: 0, errorMessage: null, options);
    }

    public static CliParseResult Usage(string? errorMessage = null, int exitCode = 0)
    {
        return new CliParseResult(success: false, showUsage: true, exitCode, errorMessage, options: null);
    }
}
