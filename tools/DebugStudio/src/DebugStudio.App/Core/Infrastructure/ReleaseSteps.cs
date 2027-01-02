#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace DebugStudio.App.Core.Infrastructure;

/// <summary>The synchronous counterpart of <see cref="OrderedAsyncDisposable"/> for the steps inside one owner's release.</summary>
internal static class ReleaseSteps
{
    /// <summary>
    /// Tries every step once, in order. A failed step, such as an unsubscription, does not keep the later ones.
    /// Reports the failures together after the last step.
    /// </summary>
    internal static void RunAll(params Action[] steps)
    {
        List<Exception>? errors = null;
        foreach (var step in steps)
        {
            try { step(); }
            catch (Exception ex)
            {
                // The caller may go on to a release that fails too and replaces the exception below.
                Trace.TraceError($"Release step failed: {ex}");
                (errors ??= new List<Exception>()).Add(ex);
            }
        }
        if (errors != null) throw new AggregateException(errors);
    }
}
