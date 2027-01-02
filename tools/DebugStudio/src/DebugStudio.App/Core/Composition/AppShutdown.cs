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
    internal SessionService? Session { get; set; }
    internal IAsyncDisposable? SessionLifetime { get; set; }
    internal IAsyncDisposable? SharedLifetime { get; set; }
    internal IAsyncDisposable? AutoListen { get; set; }
    internal IAsyncDisposable? Cli { get; set; }
    internal IAsyncDisposable? Log { get; set; }
    internal IAsyncDisposable? Telemetry { get; set; }
    internal Action? StopDisplay { get; init; }
    internal Action? Cutoff { get; init; }
    internal Action? WritersDrained { get; init; }
    internal Task? ProducerCompletion { get; private set; }
    private Task _delivery = Task.CompletedTask;
    private Task? _completion;

    internal AppShutdown() { }

    internal AppShutdown(SessionService? session, IAsyncDisposable? autoListen, IAsyncDisposable? cli,
        IAsyncDisposable? log, IAsyncDisposable? telemetry, IAsyncDisposable lifetime,
        Action? cutoff = null, Action? drained = null)
    {
        Session = session;
        AutoListen = autoListen;
        Cli = cli;
        Log = log;
        Telemetry = telemetry;
        SharedLifetime = lifetime;
        Cutoff = cutoff;
        WritersDrained = drained;
    }

    internal void CloseAdmission()
    {
        _delivery = Session?.CloseAdmission() ?? Task.CompletedTask;
        Cutoff?.Invoke();
    }

    internal Task Begin(Action? saveLayout = null)
    {
        if (_completion != null) return _completion;

        // Publish the completion before invoking observers. All preparation belongs to the STA,
        // but neither the final drain nor its completion can need to re-enter that Dispatcher.
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _completion = completion.Task;
        TryPrepare(CloseAdmission, "Closing receive admission");
        TryPrepare(saveLayout, "Saving window layout");
        TryPrepare(StopDisplay, "Stopping display");
        _ = Task.Run(async () =>
        {
            try { await CompleteAsync().ConfigureAwait(false); }
            catch (Exception ex) { Trace.TraceError($"Window cleanup failed: {ex}"); }
            finally { completion.TrySetResult(); }
        });
        return _completion;
    }

    private static void TryPrepare(Action? action, string operation)
    {
        try { action?.Invoke(); }
        catch (Exception ex) { Trace.TraceError($"{operation} failed: {ex}"); }
    }

    internal async Task CompleteAsync()
    {
        try
        {
            var transport = StopTransportAsync();
            ProducerCompletion = new OrderedAsyncDisposable(Cli!, AutoListen!).DisposeAsync().AsTask();
            await Task.WhenAll(transport, ProducerCompletion).ConfigureAwait(false);
        }
        catch (Exception ex) { Trace.TraceError($"Stopping DebugStudio communication failed: {ex}"); }

        try
        {
            try { await _delivery.ConfigureAwait(false); }
            catch (Exception ex) { Trace.TraceError($"Finishing accepted deliveries failed: {ex}"); }
            await new OrderedAsyncDisposable(Log!, Telemetry!).DisposeAsync().ConfigureAwait(false);
            WritersDrained?.Invoke();
        }
        finally
        {
            await new OrderedAsyncDisposable((SessionLifetime ?? Session)!, SharedLifetime!)
                .DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task StopTransportAsync()
    {
        if (Session != null) await Session.StopForCloseAsync().ConfigureAwait(false);
    }
}
