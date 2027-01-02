#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace DebugStudio.App.Core.Infrastructure;

/// <summary>Runs the steps inside one owner's release. <see cref="OrderedAsyncDisposable"/> does the same across owners.</summary>
internal static class ReleaseSteps
{
    /// <summary>
    /// Tries every step once, in order. A failed step, such as an unsubscription, does not keep the later ones.
    /// Throws the failures together after the last step.
    /// </summary>
    internal static void RunAll(params Action[] steps) => ThrowIfAny(TryAll(steps));

    /// <summary>The same, followed by the one release that has to be awaited.</summary>
    internal static async ValueTask RunAllAsync(Func<ValueTask> last, params Action[] steps)
    {
        var errors = TryAll(steps);
        try { await last().ConfigureAwait(false); }
        catch (Exception ex) { errors.Add(ex); }
        ThrowIfAny(errors);
    }

    /// <summary>Diagnostics for a release. A trace listener that fails must not end the release that reports to it.</summary>
    internal static void ReportError(string message)
    {
        try { Trace.TraceError(message); }
        catch (Exception) { }
    }

    /// <inheritdoc cref="ReportError"/>
    internal static void ReportWarning(string message)
    {
        try { Trace.TraceWarning(message); }
        catch (Exception) { }
    }

    private static List<Exception> TryAll(Action[] steps)
    {
        var errors = new List<Exception>();
        foreach (var step in steps)
        {
            try { step(); }
            catch (Exception ex) { errors.Add(ex); }
        }
        return errors;
    }

    private static void ThrowIfAny(List<Exception> errors)
    {
        if (errors.Count > 0) throw new AggregateException(errors);
    }
}
