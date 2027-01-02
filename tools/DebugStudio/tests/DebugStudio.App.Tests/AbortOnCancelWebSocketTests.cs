#nullable enable

using System.Net.WebSockets;
using DebugStudio.App.Core.Services;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Server;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

[Collection("DebugStudioHttpListener")]
public sealed class AbortOnCancelWebSocketTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData("receive")]
    [InlineData("send")]
    [InlineData("close")]
    [InlineData("close-output")]
    public async Task CancellationAbortsTheSocketWithoutHandingItTheToken(string operation)
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var pending = Start(new AbortOnCancelWebSocket(inner), operation, cancellation.Token);

        Assert.False(pending.IsCompleted);
        // A token that the inner socket can observe brings the deadlock back.
        Assert.False(inner.Token!.Value.CanBeCanceled);

        cancellation.Cancel();

        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(TestTimeout));
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Equal(1, inner.Aborts);
    }

    [Fact]
    public async Task AnAlreadyCancelledTokenAbortsTheSocketAndReportsCancellation()
    {
        var inner = new PendingSocket();
        var cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Start(new AbortOnCancelWebSocket(inner), "send", cancelled).WaitAsync(TestTimeout));

        Assert.Equal(1, inner.Aborts);
    }

    [Fact]
    public async Task AFailureWithoutCancellationIsReportedUnchanged()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var pending = Start(new AbortOnCancelWebSocket(inner), "receive", cancellation.Token);
        var failure = new WebSocketException("peer is gone");

        inner.Pending.SetException(failure);

        Assert.Same(failure, await Assert.ThrowsAsync<WebSocketException>(() => pending.WaitAsync(TestTimeout)));
        Assert.Equal(0, inner.Aborts);
    }

    [Fact]
    public async Task CancellingAfterCompletionDoesNotAbortTheSocket()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var pending = Start(new AbortOnCancelWebSocket(inner), "send", cancellation.Token);
        inner.Pending.SetResult(new WebSocketReceiveResult(0, WebSocketMessageType.Binary, true));
        await pending.WaitAsync(TestTimeout);

        cancellation.Cancel();

        Assert.Equal(0, inner.Aborts);
    }

    [Fact]
    public async Task TheCallerNeverContinuesInsideTheAbortThatHoldsTheSocketLock()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var socket = new AbortOnCancelWebSocket(inner);
        var caller = ContinueAsync();

        // The product cancels from the thread pool. The test's own context would keep continuations out of Abort by itself.
        await Task.Run(cancellation.Cancel);

        Assert.False(await caller.WaitAsync(TestTimeout));

        async Task<bool> ContinueAsync()
        {
            try { await Start(socket, "receive", cancellation.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            return PendingSocket.InsideAbort;
        }
    }

    [Fact]
    public async Task TheSessionTransportWrapsTheAcceptedSocket()
    {
        WebSocket? accepted = null;
        var uri = AllocateUri("debugsocket");
        await using var transport = new DebugStudioServerSessionTransport(new DebugStudioServerOptions(), false,
            options => new DebugStudioWebSocketServer(options), TimeProvider.System, new()
            {
                WrapSocket = socket => accepted = socket,
            });
        using var unity = new ClientWebSocket();
        var connecting = transport.ConnectAsync(new DebugSocketClientOptions { ServerUri = uri });
        await unity.ConnectAsync(uri, CancellationToken.None).WaitAsync(TestTimeout);
        await connecting.WaitAsync(TestTimeout);

        Assert.IsType<AbortOnCancelWebSocket>(accepted);

        await transport.DisconnectAsync().WaitAsync(TestTimeout);
        Assert.Equal(DebugSocketConnectionState.Disconnected, transport.State);
    }

    private static Task Start(WebSocket socket, string operation, CancellationToken token) => operation switch
    {
        "receive" => socket.ReceiveAsync(new ArraySegment<byte>(new byte[1]), token),
        "send" => socket.SendAsync(new ArraySegment<byte>(new byte[1]), WebSocketMessageType.Binary, true, token),
        "close" => socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, token),
        "close-output" => socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, token),
        _ => throw new ArgumentOutOfRangeException(nameof(operation)),
    };

    /// <summary>
    /// One operation stays pending until the test ends it. Like the HttpListener socket, Abort completes it, and the
    /// continuation may run inside Abort.
    /// </summary>
    private sealed class PendingSocket : WebSocket
    {
        [ThreadStatic] private static bool _insideAbort;
        internal static bool InsideAbort => _insideAbort;
        internal TaskCompletionSource<WebSocketReceiveResult> Pending { get; } = new();
        internal CancellationToken? Token { get; private set; }
        internal int Aborts { get; private set; }

        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override WebSocketState State => Aborts == 0 ? WebSocketState.Open : WebSocketState.Aborted;
        public override string? SubProtocol => null;
        public override void Dispose() { }

        public override void Abort()
        {
            Aborts++;
            _insideAbort = true;
            try { Pending.TrySetException(new WebSocketException(WebSocketError.ConnectionClosedPrematurely)); }
            finally { _insideAbort = false; }
        }

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken token) => Wait(token);
        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType type, bool endOfMessage, CancellationToken token) => Wait(token);
        public override Task CloseAsync(WebSocketCloseStatus status, string? description, CancellationToken token) => Wait(token);
        public override Task CloseOutputAsync(WebSocketCloseStatus status, string? description, CancellationToken token) => Wait(token);

        private Task<WebSocketReceiveResult> Wait(CancellationToken token)
        {
            Token = token;
            return Pending.Task;
        }
    }
}
