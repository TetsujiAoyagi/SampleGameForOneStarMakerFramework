using System.Net.WebSockets;
using DebugStudio.Contracts.Protocol;

namespace DebugStudio.App.Tests;

internal sealed class TestPause : IDisposable
{
    private readonly TaskCompletionSource _entered = DebugStudioWindowHarness.Signal();
    private readonly TaskCompletionSource _release = DebugStudioWindowHarness.Signal();
    internal Task Entered => _entered.Task;

    internal Task HoldAsync()
    {
        _entered.TrySetResult();
        return _release.Task.WaitAsync(DebugStudioStaHost.Limit);
    }

    internal void Hold() => HoldAsync().GetAwaiter().GetResult();
    internal void Release() => _release.TrySetResult();
    public void Dispose() => Release();
}

internal sealed class ShutdownTestClock : TimeProvider
{
    private readonly object _gate = new();
    private TestTimer? _timer;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Assert.Equal(TimeSpan.FromSeconds(3), dueTime);
        lock (_gate) return _timer = new TestTimer(callback, state);
    }

    internal void ReachDeadline()
    {
        TestTimer timer;
        lock (_gate) timer = Assert.IsType<TestTimer>(_timer);
        timer.Fire();
    }

    private sealed class TestTimer(TimerCallback callback, object? state) : ITimer
    {
        internal void Fire() => callback(state);
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

internal sealed class ObservedSendSocket(WebSocket inner,
    Func<DebugSocketMessageType, CancellationToken, Task> beforeSend, bool forwardFirst = false) : WebSocket
{
    public override WebSocketCloseStatus? CloseStatus => inner.CloseStatus;
    public override string? CloseStatusDescription => inner.CloseStatusDescription;
    public override WebSocketState State => inner.State;
    public override string? SubProtocol => inner.SubProtocol;
    public override void Abort() => inner.Abort();
    public override void Dispose() { } // The test adapter borrows the server-owned socket.
    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
        CancellationToken cancellationToken) => inner.CloseAsync(closeStatus, statusDescription, cancellationToken);
    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
        CancellationToken cancellationToken) => inner.CloseOutputAsync(closeStatus, statusDescription, cancellationToken);
    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) =>
        inner.ReceiveAsync(buffer, cancellationToken);

    public override async Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage,
        CancellationToken cancellationToken)
    {
        Assert.True(DebugSocketProtocol.TryDeserializeEnvelope(buffer.AsMemory(), out var envelope));
        var type = (DebugSocketMessageType)envelope!.MessageType;
        if (forwardFirst) await inner.SendAsync(buffer, messageType, endOfMessage, cancellationToken);
        await beforeSend(type, cancellationToken);
        if (!forwardFirst) await inner.SendAsync(buffer, messageType, endOfMessage, cancellationToken);
    }
}
