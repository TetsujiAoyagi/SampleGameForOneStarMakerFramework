using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Reflection;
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

/// <summary>Forwards every call to the real object, except DisposeAsync, which goes to the given release.</summary>
public class DisposeObserver<T> : DispatchProxy where T : class, IAsyncDisposable
{
    private T _inner = null!;
    private IAsyncDisposable _release = null!;

    internal static T Around(T inner, IAsyncDisposable release)
    {
        var proxy = Create<T, DisposeObserver<T>>();
        var observer = (DisposeObserver<T>)(object)proxy;
        observer._inner = inner;
        observer._release = release;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? arguments) =>
        method!.Name == nameof(IAsyncDisposable.DisposeAsync) ? _release.DisposeAsync()
            : method.Invoke(_inner, BindingFlags.DoNotWrapExceptions, null, arguments, null);
}
