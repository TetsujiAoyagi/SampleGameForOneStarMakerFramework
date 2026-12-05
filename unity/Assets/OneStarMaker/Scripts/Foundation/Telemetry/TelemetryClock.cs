#nullable enable

using System;
using System.Diagnostics;
using System.Threading;

namespace OneStarMaker.Foundation.Telemetry
{
    internal interface ITelemetryClock
    {
        long UtcTicks { get; }
        long Timestamp { get; }
        long Frequency { get; }
    }

    internal static class TelemetryClock
    {
        private sealed class SystemClock : ITelemetryClock
        {
            public long UtcTicks => DateTime.UtcNow.Ticks;
            public long Timestamp => Stopwatch.GetTimestamp();
            public long Frequency => Stopwatch.Frequency;
        }

        private static readonly ITelemetryClock s_system = new SystemClock();
        [ThreadStatic] private static Scope? t_scope;
        internal static ITelemetryClock Current => t_scope?.Clock ?? s_system;

        // Override only the synchronous StartSpan call. A span retains its source across awaits.
        internal static IDisposable Override(ITelemetryClock clock) => new Scope(clock);

        private sealed class Scope : IDisposable
        {
            private readonly Scope? _previous;
            private readonly int _threadId;
            internal readonly ITelemetryClock Clock;
            internal Scope(ITelemetryClock clock)
            {
                Clock = clock ?? throw new ArgumentNullException(nameof(clock));
                _threadId = Thread.CurrentThread.ManagedThreadId;
                _previous = t_scope;
                t_scope = this;
            }
            public void Dispose()
            {
                if (_threadId != Thread.CurrentThread.ManagedThreadId || t_scope != this)
                    throw new InvalidOperationException("Telemetry clock scopes require same-thread LIFO disposal.");
                t_scope = _previous;
            }
        }
    }
}
