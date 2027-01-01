#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Threading;

namespace DebugStudio.App.Core.Infrastructure;

/// <summary>One display subscription, with bounded pending work and Dispatcher-independent invalidation.</summary>
internal sealed class UiNotificationSubscription : IDisposable
{
    private readonly object _gate = new();
    private readonly Action<Action> _schedule;
    private readonly int _capacity;
    private readonly Queue<Action<Func<bool>>> _pending = new();
    private long _generation;
    private bool _scheduled;
    private bool _disposed;

    // Below Input and Render: a redraw schedules the next one while messages keep arriving. At a higher
    // priority that chain would hold back clicks, keys and painting for as long as the stream lasts.
    internal UiNotificationSubscription(Dispatcher dispatcher, int capacity = 1)
        : this(work => dispatcher.BeginInvoke(DispatcherPriority.Background, work), capacity)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
    }

    internal UiNotificationSubscription(Action<Action> schedule, int capacity = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _schedule = schedule;
        _capacity = capacity;
    }

    internal void Post(Action<Func<bool>> display)
    {
        lock (_gate)
        {
            if (_disposed) return;
            if (_pending.Count == _capacity) _pending.Dequeue();
            _pending.Enqueue(display);
            if (_scheduled) return;
            Schedule();
        }
    }

    internal Func<bool> Capture()
    {
        lock (_gate)
        {
            var generation = _generation;
            return () => IsCurrent(generation);
        }
    }

    internal bool IsDisposed { get { lock (_gate) return _disposed; } }

    internal void Reset()
    {
        lock (_gate)
        {
            _generation++;
            _pending.Clear();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _pending.Clear();
        }
    }

    private bool IsCurrent(long generation)
    {
        lock (_gate) return !_disposed && generation == _generation;
    }

    private void Schedule()
    {
        _scheduled = true;
        try { _schedule(Deliver); }
        catch (Exception ex)
        {
            _scheduled = false;
            Trace.TraceError($"Scheduling a DebugStudio display update failed: {ex}");
        }
    }

    private void Deliver()
    {
        // Draw everything that was waiting in one pass. Yielding between items would lay out the window once
        // per item. Work posted meanwhile waits for the next pass, so a stream cannot extend this one.
        // That pass is queued when the work is posted, not when this one ends: a result posted after a store
        // change must still be drawn after it, even when they belong to different subscriptions.
        int waiting;
        lock (_gate)
        {
            waiting = _pending.Count;
            _scheduled = false;
        }
        while (waiting-- > 0 && DeliverNext()) { }

        lock (_gate)
        {
            if (!_disposed && !_scheduled && _pending.Count > 0) Schedule();
        }
    }

    /// <returns>False when nothing is left to draw, or when the display failed and should yield to the others.</returns>
    private bool DeliverNext()
    {
        Action<Func<bool>> display;
        long generation;
        lock (_gate)
        {
            if (_disposed || _pending.Count == 0) return false;
            display = _pending.Dequeue();
            generation = _generation;
        }

        // Drawing never holds the subscription lock. A reentrant display can check validity again
        // between changes, and an exception never escapes into either Dispatcher or the publisher.
        try
        {
            if (IsCurrent(generation)) display(() => IsCurrent(generation));
            return true;
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Applying a DebugStudio display update failed: {ex}");
            return false;
        }
    }
}
