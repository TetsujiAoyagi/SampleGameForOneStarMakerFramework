#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

namespace DebugStudio.App.Core.Services;

/// <summary>The short synchronization boundary shared by session ingress and shutdown.</summary>
internal sealed class SessionReceiveAdmission
{
    internal object Gate { get; } = new();
    internal Attempt? Current { get; private set; }
    private bool _closed;
    internal bool IsClosed { get { lock (Gate) return _closed; } }

    internal Attempt BeginAttempt()
    {
        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (Current is { IsRetired: false })
                throw new InvalidOperationException("DebugStudio session is already active.");
            return Current = new Attempt();
        }
    }

    internal bool Allows(Attempt attempt)
    {
        lock (Gate) return !IsClosed && ReferenceEquals(Current, attempt) && !attempt.IsRetired;
    }

    internal bool TryApply(Attempt attempt, Action action)
    {
        lock (Gate)
        {
            if (!Allows(attempt)) return false;
            action();
            return true;
        }
    }

    internal IDisposable? TryEnter(Attempt attempt)
    {
        lock (Gate)
        {
            if (!Allows(attempt)) return null;
            if (attempt.InFlight++ == 0) attempt.Drained = NewSignal();
            return new Delivery(this, attempt);
        }
    }

    internal Task Retire(Attempt attempt)
    {
        lock (Gate)
        {
            // Cancellation is signalled immediately, but callbacks may run external I/O code.
            // They must never run on the closing STA or under this gate.
            if (!attempt.IsRetired) attempt.CancellationCallbacks = attempt.Stop.CancelAsync();
            return attempt.Drained?.Task ?? Task.CompletedTask;
        }
    }

    internal Task Close()
    {
        lock (Gate)
        {
            _closed = true;
            return Current is { } attempt ? Retire(attempt) : Task.CompletedTask;
        }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal sealed class Attempt
    {
        internal Attempt() => Token = Stop.Token;
        internal CancellationTokenSource Stop { get; } = new();
        internal CancellationToken Token { get; }
        internal bool IsRetired => Token.IsCancellationRequested;
        internal int InFlight { get; set; }
        internal TaskCompletionSource? Drained { get; set; }
        internal Task CancellationCallbacks { get; set; } = Task.CompletedTask;
    }

    private sealed class Delivery(SessionReceiveAdmission owner, Attempt attempt) : IDisposable
    {
        public void Dispose()
        {
            lock (owner.Gate)
            {
                if (--attempt.InFlight == 0) attempt.Drained!.TrySetResult();
            }
        }
    }
}

internal sealed class SessionDisconnectedException()
    : InvalidOperationException("The Unity session disconnected.");
