#nullable enable

using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using DebugStudio.App.Core.Infrastructure;

namespace DebugStudio.App.Core.Services;

/// <summary>
/// Keeps cancellation tokens out of the HttpListener WebSocket. That socket waits for a running cancellation callback
/// while it holds its own lock, and the callback wants the same lock, so two cancelled operations can block each other
/// for good. Here cancellation aborts the socket from outside.
/// </summary>
internal sealed class AbortOnCancelWebSocket(WebSocket inner) : WebSocket
{
    private readonly WebSocket _inner = inner;
    private const int AbortedByCaller = 1, AbortedByCancellation = 2;
    private int _aborted;
    public override WebSocketCloseStatus? CloseStatus => _inner.CloseStatus;
    public override string? CloseStatusDescription => _inner.CloseStatusDescription;
    public override WebSocketState State => _inner.State;
    public override string? SubProtocol => _inner.SubProtocol;
    public override void Abort() => AbortOnce(AbortedByCaller);
    public override void Dispose() => _inner.Dispose();

    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken token) =>
        RunAsync(() => _inner.ReceiveAsync(buffer, CancellationToken.None), token);

    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType type, bool endOfMessage, CancellationToken token) =>
        RunAsync(async () => { await _inner.SendAsync(buffer, type, endOfMessage, CancellationToken.None).ConfigureAwait(false); return true; }, token);

    // The HttpListener CloseAsync takes the two socket locks in the opposite order from Abort and Dispose, so it can
    // block against them. Sending the close frame and reading the peer's close is the same handshake without that.
    // Unlike the original it needs the receive side to be idle, as it is where the CLI connection closes.
    public override Task CloseAsync(WebSocketCloseStatus status, string? description, CancellationToken token) =>
        RunAsync(async () =>
        {
            await _inner.CloseOutputAsync(status, description, CancellationToken.None).ConfigureAwait(false);
            if (_inner.State != WebSocketState.CloseSent) return true;
            var reply = await _inner.ReceiveAsync(new ArraySegment<byte>(new byte[256]), CancellationToken.None).ConfigureAwait(false);
            return reply.MessageType == WebSocketMessageType.Close ? true : throw new WebSocketException(WebSocketError.InvalidMessageType);
        }, token);

    public override Task CloseOutputAsync(WebSocketCloseStatus status, string? description, CancellationToken token) =>
        RunAsync(async () => { await _inner.CloseOutputAsync(status, description, CancellationToken.None).ConfigureAwait(false); return true; }, token);

    // Abort can complete the operation while it holds the socket's lock. Queuing to the thread pool keeps the caller
    // from continuing inside that lock.
    private Task<T> RunAsync<T>(Func<Task<T>> operation, CancellationToken token) =>
        SettleAsync(operation, token).ContinueWith(static settled => settled, CancellationToken.None,
            TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();

    private async Task<T> SettleAsync<T>(Func<Task<T>> operation, CancellationToken token)
    {
        var call = new Call(this);
        var registration = token.UnsafeRegister(static call => ((Call)call!).Cancel(), call);
        Exception? failure = null;
        try
        {
            var result = await operation().ConfigureAwait(false);
            if (call.TryEnd()) return result;
        }
        catch (Exception ex)
        {
            // The failure can arrive before the callback of a cancelled token has run, and Unregister would drop it.
            if (token.IsCancellationRequested) call.Cancel();
            if (call.TryEnd())
            {
                // Cancelling one operation ends the socket for all of them, also for one that starts later, such as the
                // next receive of a loop that was busy. They were stopped; the peer did not fail.
                if (Volatile.Read(ref _aborted) == AbortedByCancellation) throw new OperationCanceledException(CancelledMessage, ex);
                throw;
            }
            failure = ex;
        }
        // Unregister does not wait for a running callback. Dispose would.
        finally { registration.Unregister(); }
        // Cancellation came first, so the socket is cut even if the operation itself reports success.
        throw new OperationCanceledException(CancelledMessage, failure, token);
    }

    // The first reason stays. Callers also abort while they clean up after a cancellation. An abort that failed does not
    // count, so that clean-up can still cut the socket.
    private void AbortOnce(int reason)
    {
        if (Interlocked.CompareExchange(ref _aborted, reason, 0) != 0) return;
        try { _inner.Abort(); }
        catch
        {
            Volatile.Write(ref _aborted, 0);
            throw;
        }
    }

    private const string CancelledMessage = "The operation was canceled.";

    /// <summary>Either the end of the operation or its cancellation takes effect, never both.</summary>
    private sealed class Call(AbortOnCancelWebSocket owner)
    {
        private int _settled;
        internal bool TryEnd() => Interlocked.Exchange(ref _settled, 1) == 0;

        internal void Cancel()
        {
            if (!TryEnd()) return;
            try { owner.AbortOnce(AbortedByCancellation); }
            catch (Exception ex) { ReleaseSteps.ReportWarning($"Aborting the DebugStudio socket failed: {ex}"); }
        }
    }
}