#nullable enable

using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace DebugStudio.App.Core.Composition;

/// <summary>Owns the partially acquired App until its Window has shown successfully.</summary>
internal sealed class AppStartup(AppShutdown shutdown)
{
    private MainWindow? _window;
    private Task? _recovery;
    private bool _transferred;

    internal bool CancellationRequested { get; private set; }
    internal bool Recovering => _recovery != null;

    internal void Attach(MainWindow window) => _window = window;

    internal void RequestCancellation() => CancellationRequested = true;

    internal void Transfer() => _transferred = true;

    internal Task Recover()
    {
        if (_transferred) return Task.CompletedTask;
        RequestCancellation();
        return _recovery ??= shutdown.Begin();
    }

    internal async Task RecoverAndCloseAsync()
    {
        await Recover();
        try { _window?.CloseAfterStartupRecovery(); }
        catch (Exception ex) { Trace.TraceError($"Closing incomplete DebugStudio window failed: {ex}"); }
    }
}
