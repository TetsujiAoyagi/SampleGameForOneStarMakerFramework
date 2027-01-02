#nullable enable

using System;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace DebugStudio.App.Core.Services;

/// <summary>
/// Keeps cancellation tokens out of the HttpListener WebSocket. That socket waits for a running cancellation callback
/// while it holds its own lock, and the callback wants the same lock, so two cancelled operations can block each other
/// for good. Here cancellation aborts the socket, which is also what the socket itself does when a token is cancelled.
/// </summary>
internal sealed class AbortOnCancelWebSocket(WebSocket inner) : WebSocket
{
    private readonly WebSocket _inner = inner;
    public override WebSocketCloseStatus? CloseStatus => _inner.CloseStatus;
    public override string? CloseStatusDescription => _inner.CloseStatusDescription;
    public override WebSocketState State => _inner.State;
    public override string? SubProtocol => _inner.SubProtocol;
    public override void Abort() => _inner.Abort();
    public override void Dispose() => _inner.Dispose();

    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken token) =>
        RunAsync(() => _inner.ReceiveAsync(buffer, CancellationToken.None), token);

    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType type, bool endOfMessage, CancellationToken token) =>
        RunAsync(async () => { await _inner.SendAsync(buffer, type, endOfMessage, CancellationToken.None).ConfigureAwait(false); return true; }, token);

    public override Task CloseAsync(WebSocketCloseStatus status, string? description, CancellationToken token) =>
        RunAsync(async () => { await _inner.CloseAsync(status, description, CancellationToken.None).ConfigureAwait(false); return true; }, token);

    public override Task CloseOutputAsync(WebSocketCloseStatus status, string? description, CancellationToken token) =>
        RunAsync(async () => { await _inner.CloseOutputAsync(status, description, CancellationToken.None).ConfigureAwait(false); return true; }, token);

    private async Task<T> RunAsync<T>(Func<Task<T>> operation, CancellationToken token)
    {
        var registration = token.UnsafeRegister(static socket =>
        {
            try { ((WebSocket)socket!).Abort(); }
            catch (Exception ex) { Trace.TraceWarning($"Aborting the DebugStudio socket failed: {ex}"); }
        }, _inner);
        try
        {
            // Abort can complete the operation while it holds the socket's lock. Queuing to the thread pool keeps the
            // caller from continuing inside that lock.
            return await operation().ContinueWith(static ended => ended, CancellationToken.None,
                TaskContinuationOptions.None, TaskScheduler.Default).Unwrap().ConfigureAwait(false);
        }
        catch (Exception ex) when (token.IsCancellationRequested && ex is not OperationCanceledException)
        {
            throw new OperationCanceledException(ex.Message, ex, token);
        }
        // Unregister does not wait for a running callback. Dispose would.
        finally { registration.Unregister(); }
    }
}
