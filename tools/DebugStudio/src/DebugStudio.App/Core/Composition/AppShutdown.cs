#nullable enable

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.App.Core.Services;

namespace DebugStudio.App.Core.Composition;

/// <summary>Stops new work and retains the writer subscriptions until admitted deliveries finish.</summary>
internal sealed class AppShutdown
{
    private readonly SessionService? _session;
    private readonly OrderedAsyncDisposable _producers;
    private readonly OrderedAsyncDisposable _writers;
    private readonly IAsyncDisposable _viewModel;
    private readonly Action? _cutoff;
    private readonly Action? _drained;
    private Task _delivery = Task.CompletedTask;

    internal AppShutdown(SessionService? session, IAsyncDisposable? autoListen, IAsyncDisposable? cli,
        IAsyncDisposable? log, IAsyncDisposable? telemetry, IAsyncDisposable viewModel,
        Action? cutoff = null, Action? drained = null)
    {
        _session = session;
        _producers = new OrderedAsyncDisposable(cli!, autoListen!);
        _writers = new OrderedAsyncDisposable(log!, telemetry!);
        _viewModel = viewModel;
        _cutoff = cutoff;
        _drained = drained;
    }

    internal void CloseAdmission()
    {
        _delivery = _session?.CloseAdmission() ?? Task.CompletedTask;
        _cutoff?.Invoke();
    }

    internal async Task CompleteAsync()
    {
        var stopTransport = _session?.StopForCloseAsync() ?? Task.CompletedTask;
        try
        {
            await Task.WhenAll(stopTransport, _producers.DisposeAsync().AsTask()).ConfigureAwait(false);
        }
        catch (Exception ex) { Trace.TraceError($"Stopping DebugStudio communication failed: {ex}"); }

        // The transport's deadline can expire while a router callback still owns an accepted delivery.
        // Its save subscription must remain installed until that callback has returned from enqueue.
        await _delivery.ConfigureAwait(false);
        try
        {
            await _writers.DisposeAsync().ConfigureAwait(false);
            _drained?.Invoke();
        }
        finally { await _viewModel.DisposeAsync().ConfigureAwait(false); }
    }
}
