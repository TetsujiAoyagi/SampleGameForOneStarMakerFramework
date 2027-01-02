using System.Collections.Concurrent;
using System.Diagnostics;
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

/// <summary>
/// Signals once App.OnExit blocks on a task. Install it on the STA right before that wait. The runtime hands every
/// blocking wait of the thread to this context, so an exit that does not wait never signals, however slow it is.
/// </summary>
internal sealed class OnExitWaitContext : SynchronizationContext
{
    private readonly SynchronizationContext _inner;
    private readonly Action _waiting;

    private OnExitWaitContext(SynchronizationContext inner, Action waiting)
    {
        (_inner, _waiting) = (inner, waiting);
        SetWaitNotificationRequired();
    }

    // WPF puts its own context back when the Dispatcher operation that called OnExit returns.
    internal static void Install(Action waiting) => SetSynchronizationContext(new OnExitWaitContext(Current!, waiting));

    public override int Wait(IntPtr[] waitHandles, bool waitAll, int millisecondsTimeout)
    {
        var callers = new StackTrace().GetFrames().Select(frame => frame.GetMethod()).ToArray();
        if (callers.Any(method => method?.DeclaringType == typeof(Task)) &&
            callers.Any(method => method?.DeclaringType == typeof(App) && method.Name == "OnExit")) _waiting();
        return _inner.Wait(waitHandles, waitAll, millisecondsTimeout);
    }

    public override void Post(SendOrPostCallback callback, object? state) => _inner.Post(callback, state);
    public override void Send(SendOrPostCallback callback, object? state) => _inner.Send(callback, state);
    public override SynchronizationContext CreateCopy() => this;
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

/// <summary>Records what reaches the process diagnostics (Trace) while it is in scope.</summary>
internal sealed class TraceRecorder : TraceListener
{
    private readonly ConcurrentQueue<string> _lines = new();
    internal TraceRecorder() => Trace.Listeners.Add(this);
    internal string[] Lines => _lines.ToArray();
    public override void Write(string? message) { }
    public override void WriteLine(string? message) => _lines.Enqueue(message ?? "");

    protected override void Dispose(bool disposing)
    {
        Trace.Listeners.Remove(this);
        base.Dispose(disposing);
    }
}

/// <summary>A process diagnostics (Trace) listener that fails on every message while it is in scope.</summary>
internal sealed class FailingTraceListener : TraceListener
{
    internal int Attempts;
    internal FailingTraceListener() => Trace.Listeners.Add(this);
    public override void Write(string? message) => Fail();
    public override void WriteLine(string? message) => Fail();

    private void Fail()
    {
        Interlocked.Increment(ref Attempts);
        throw new InvalidOperationException("diagnostics failed");
    }

    protected override void Dispose(bool disposing)
    {
        Trace.Listeners.Remove(this);
        base.Dispose(disposing);
    }
}

/// <summary>Stands in for the socket that a listener owns. Releasing it ends the connection and then fails.</summary>
internal sealed class FailingReleaseSocket(WebSocket inner) : WebSocket
{
    internal const string Message = "socket release failed";
    public override void Dispose()
    {
        inner.Dispose();
        throw new InvalidOperationException(Message);
    }

    public override WebSocketCloseStatus? CloseStatus => inner.CloseStatus;
    public override string? CloseStatusDescription => inner.CloseStatusDescription;
    public override WebSocketState State => inner.State;
    public override string? SubProtocol => inner.SubProtocol;
    public override void Abort() => inner.Abort();
    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
        CancellationToken cancellationToken) => throw new NotSupportedException();
    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
        CancellationToken cancellationToken) => throw new NotSupportedException();
    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage,
        CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal sealed class ObservedSendSocket(WebSocket inner,
    Func<DebugSocketMessageType, CancellationToken, Task> beforeSend, bool forwardFirst = false,
    Action? aborted = null) : WebSocket
{
    public override WebSocketCloseStatus? CloseStatus => inner.CloseStatus;
    public override string? CloseStatusDescription => inner.CloseStatusDescription;
    public override WebSocketState State => inner.State;
    public override string? SubProtocol => inner.SubProtocol;
    public override void Abort()
    {
        inner.Abort();
        aborted?.Invoke();
    }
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
