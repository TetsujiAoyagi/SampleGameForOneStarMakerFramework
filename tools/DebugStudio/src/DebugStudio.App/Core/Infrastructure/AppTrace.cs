#nullable enable

using System;
using System.Diagnostics;

namespace DebugStudio.App.Core.Infrastructure;

/// <summary>
/// The only way the App writes diagnostics. A trace listener that fails must not end the release, the recovery
/// or the loop that reports to it, so neither method throws. The message is formatted in here as well, because an
/// exception can fail while it describes itself.
/// </summary>
internal static class AppTrace
{
    internal static void Error(FormattableString message)
    {
        try { Trace.TraceError(message.ToString()); }
        catch (Exception) { }
    }

    internal static void Warning(FormattableString message)
    {
        try { Trace.TraceWarning(message.ToString()); }
        catch (Exception) { }
    }
}
