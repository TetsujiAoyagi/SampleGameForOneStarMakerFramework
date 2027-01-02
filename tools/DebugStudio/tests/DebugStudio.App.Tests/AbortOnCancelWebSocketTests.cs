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
        Assert.Equal(1, inner.Calls);
        Assert.False(inner.SawCancellableToken);

        cancellation.Cancel();

        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(TestTimeout));
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Equal(1, inner.Aborts);
    }

    // Closing a socket that is already aborted succeeds, so the result of the operation alone would hide the abort.
    [Theory]
    [InlineData("receive")]
    [InlineData("send")]
    [InlineData("close")]
    [InlineData("close-output")]
    public async Task AnAlreadyCancelledTokenAbortsTheSocketAndReportsCancellation(string operation)
    {
        var inner = new PendingSocket();
        var cancelled = new CancellationToken(canceled: true);

        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Start(new AbortOnCancelWebSocket(inner), operation, cancelled).WaitAsync(TestTimeout));

        Assert.Equal(cancelled, error.CancellationToken);
        Assert.Equal(1, inner.Aborts);
    }

    [Fact]
    public async Task AFailureWithoutCancellationIsReportedUnchanged()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var pending = Start(new AbortOnCancelWebSocket(inner), "receive", cancellation.Token);
        var failure = new WebSocketException("peer is gone");

        inner.Receiving.SetException(failure);

        Assert.Same(failure, await Assert.ThrowsAsync<WebSocketException>(() => pending.WaitAsync(TestTimeout)));
        cancellation.Cancel();
        Assert.Equal(0, inner.Aborts);
    }

    [Fact]
    public async Task CancellingASendReportsThePendingReceiveAsCancelledToo()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var socket = new AbortOnCancelWebSocket(inner);
        var receiving = Start(socket, "receive", CancellationToken.None);
        var sending = Start(socket, "send", cancellation.Token);

        // Away from the test's own context the receive ends inside Abort, as it does in the product.
        await Task.Run(cancellation.Cancel);

        // The receive loop reports a WebSocketException as a faulted session and a cancellation as a disconnect.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => receiving.WaitAsync(TestTimeout));
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sending.WaitAsync(TestTimeout));
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Equal(1, inner.Aborts);
    }

    [Fact]
    public async Task OneCancellationOfSeveralOperationsAbortsTheSocketOnce()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var socket = new AbortOnCancelWebSocket(inner);
        var receiving = Start(socket, "receive", cancellation.Token);
        var sending = Start(socket, "send", cancellation.Token);

        cancellation.Cancel();

        foreach (var operation in new[] { receiving, sending })
        {
            var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation.WaitAsync(TestTimeout));
            Assert.Equal(cancellation.Token, error.CancellationToken);
        }
        socket.Abort(); // The CLI connection does this when it cleans up after a deadline.
        Assert.Equal(1, inner.Aborts);
    }

    [Fact]
    public async Task AnAbortByTheCallerIsNotReportedAsCancellation()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var socket = new AbortOnCancelWebSocket(inner);
        var receiving = Start(socket, "receive", cancellation.Token);

        socket.Abort();

        await Assert.ThrowsAsync<WebSocketException>(() => receiving.WaitAsync(TestTimeout));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Start(socket, "send", new CancellationToken(canceled: true)).WaitAsync(TestTimeout));
        await Assert.ThrowsAsync<WebSocketException>(() => Start(socket, "receive", cancellation.Token).WaitAsync(TestTimeout));
        Assert.Equal(1, inner.Aborts);
    }

    [Fact]
    public async Task TheCallerCanStillCutTheSocketWhenTheAbortOfTheCancellationFailed()
    {
        var inner = new PendingSocket { FailNextAbort = true };
        using var cancellation = new CancellationTokenSource();
        var socket = new AbortOnCancelWebSocket(inner);
        var receiving = Start(socket, "receive", cancellation.Token);
        cancellation.Cancel(); // The failure stays out of the code that cancels.
        Assert.False(receiving.IsCompleted);

        socket.Abort();

        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => receiving.WaitAsync(TestTimeout));
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Equal(1, inner.Aborts);
    }

    [Fact]
    public async Task CancellingASendWhileAFrameIsHandledStillEndsTheSessionAsDisconnected()
    {
        using var handling = new TestPause();
        using var cancellation = new CancellationTokenSource();
        var ended = Signal();
        var uri = AllocateUri("debugsocket");
        await using var transport = new DebugStudioServerSessionTransport(new DebugStudioServerOptions(), false,
            options => new DebugStudioWebSocketServer(options), TimeProvider.System, new()
            {
                // The send reaches the accepted socket with a token that is cancelled by then.
                WrapSocket = socket => new ObservedSendSocket(socket, (_, _) =>
                {
                    cancellation.Cancel();
                    return Task.CompletedTask;
                }),
            });
        DebugSocketConnectionState? final = null;
        transport.ConnectionStateChanged += snapshot =>
        {
            if (snapshot.State is not (DebugSocketConnectionState.Disconnected or DebugSocketConnectionState.Faulted)) return;
            final = snapshot.State;
            ended.TrySetResult();
        };
        transport.LogReceived += _ => handling.Hold();
        using var unity = new ClientWebSocket();
        var connecting = transport.ConnectAsync(new DebugSocketClientOptions { ServerUri = uri });
        await unity.ConnectAsync(uri, CancellationToken.None).WaitAsync(TestTimeout);
        await connecting.WaitAsync(TestTimeout);
        await LogAsync(unity, "busy").WaitAsync(TestTimeout);
        await handling.Entered.WaitAsync(TestTimeout);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => transport.SendMessageAsync(
            DebugSocketMessageType.InspectorQuery, new InspectorQueryEnvelopeV1 { TargetId = 1 },
            cancellationToken: cancellation.Token).WaitAsync(TestTimeout));
        // The caller may return before its raw send. The next send waits for that one and finds the socket cut.
        await Assert.ThrowsAsync<InvalidOperationException>(() => transport.SendMessageAsync(
            DebugSocketMessageType.InspectorQuery, new InspectorQueryEnvelopeV1 { TargetId = 1 }).WaitAsync(TestTimeout));
        handling.Release();

        await ended.Task.WaitAsync(TestTimeout);
        Assert.Equal(DebugSocketConnectionState.Disconnected, final);
    }

    [Theory]
    [InlineData(WebSocketMessageType.Close)]
    [InlineData(WebSocketMessageType.Binary)]
    public async Task ClosingSendsTheCloseFrameAndWaitsForThePeersClose(WebSocketMessageType reply)
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var closing = Start(new AbortOnCancelWebSocket(inner), "close", cancellation.Token);
        inner.CloseFrameSent = true;
        inner.Sending.SetResult();
        Assert.False(closing.IsCompleted);

        inner.Receiving.SetResult(new WebSocketReceiveResult(0, reply, true));

        if (reply == WebSocketMessageType.Close) await closing.WaitAsync(TestTimeout);
        else await Assert.ThrowsAsync<WebSocketException>(() => closing.WaitAsync(TestTimeout));
        Assert.Equal(2, inner.Calls);
        Assert.False(inner.SawCancellableToken);
    }

    [Fact]
    public async Task CancellingAfterCompletionDoesNotAbortTheSocket()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var pending = Start(new AbortOnCancelWebSocket(inner), "send", cancellation.Token);
        inner.Sending.SetResult();
        await pending.WaitAsync(TestTimeout);

        cancellation.Cancel();

        Assert.Equal(0, inner.Aborts);
    }

    [Fact]
    public async Task CancellingBetweenTheEndOfTheOperationAndItsReportDoesNotAbortTheSocket()
    {
        var inner = new PendingSocket();
        using var cancellation = new CancellationTokenSource();
        var pending = Start(new AbortOnCancelWebSocket(inner), "send", cancellation.Token);

        // Away from the test's own context the end of the operation is recorded before SetResult returns.
        await Task.Run(() =>
        {
            inner.Sending.SetResult();
            cancellation.Cancel();
        });

        await pending.WaitAsync(TestTimeout);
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
    /// Operations stay pending until the test ends them. Like the HttpListener socket, Abort ends a receive with a
    /// WebSocketException and a send with a cancellation that names no token, a close on the aborted socket succeeds,
    /// and a continuation may run inside Abort.
    /// </summary>
    private sealed class PendingSocket : WebSocket
    {
        [ThreadStatic] private static bool _insideAbort;
        internal static bool InsideAbort => _insideAbort;
        internal TaskCompletionSource<WebSocketReceiveResult> Receiving { get; } = new();
        internal TaskCompletionSource Sending { get; } = new();
        internal bool CloseFrameSent { get; set; }
        internal bool FailNextAbort { get; set; }
        internal bool SawCancellableToken { get; private set; }
        internal int Calls { get; private set; }
        internal int Aborts { get; private set; }

        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override WebSocketState State => Aborts > 0 ? WebSocketState.Aborted
            : CloseFrameSent ? WebSocketState.CloseSent : WebSocketState.Open;
        public override string? SubProtocol => null;
        public override void Dispose() { }

        public override void Abort()
        {
            if (FailNextAbort)
            {
                FailNextAbort = false;
                throw new InvalidOperationException("abort failed");
            }
            Aborts++;
            _insideAbort = true;
            try
            {
                Receiving.TrySetException(new WebSocketException(WebSocketError.ConnectionClosedPrematurely));
                Sending.TrySetCanceled();
            }
            finally { _insideAbort = false; }
        }

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken token) => Record(token, Receiving.Task);
        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType type, bool endOfMessage, CancellationToken token) => Record(token, Sending.Task);
        public override Task CloseOutputAsync(WebSocketCloseStatus status, string? description, CancellationToken token) =>
            Record(token, Aborts > 0 ? Task.CompletedTask : Sending.Task);
        public override Task CloseAsync(WebSocketCloseStatus status, string? description, CancellationToken token) =>
            throw new NotSupportedException("The HttpListener CloseAsync can block against Abort.");

        private T Record<T>(CancellationToken token, T operation) where T : Task
        {
            Calls++;
            SawCancellableToken |= token.CanBeCanceled;
            return operation;
        }
    }
}
