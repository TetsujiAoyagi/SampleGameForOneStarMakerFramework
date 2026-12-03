#nullable enable

using System;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime
{
    internal static class TelemetryLevelResolver
    {
        internal static TelemetryLevel Resolve(string? value, bool debugBuild, out bool invalid)
        {
            invalid = false;
            if (string.IsNullOrEmpty(value)) return debugBuild ? TelemetryLevel.Verbose : TelemetryLevel.Summary;
            if (string.Equals(value, "verbose", StringComparison.OrdinalIgnoreCase)) return TelemetryLevel.Verbose;
            if (string.Equals(value, "summary", StringComparison.OrdinalIgnoreCase)) return TelemetryLevel.Summary;
            if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase)) return TelemetryLevel.Off;
            invalid = true;
            return debugBuild ? TelemetryLevel.Verbose : TelemetryLevel.Summary;
        }
    }
}
