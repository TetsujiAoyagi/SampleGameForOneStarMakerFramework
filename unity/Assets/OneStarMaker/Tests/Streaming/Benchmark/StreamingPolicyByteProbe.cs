#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal abstract class StreamingPolicyByteProbe : StreamingBenchmarkRunner.ITickObserver
    {
        internal int TickOffset { get; set; }
        public void BeginTick(int tick) => OpenTick(checked(TickOffset + tick));
        protected abstract void OpenTick(int tick);
        public abstract void EndTick();
        internal abstract void BeginRequest(Kind kind);
        internal abstract void EndRequest(Kind kind);

        internal sealed class Counter : StreamingPolicyByteProbe
        {
            private struct Reading
            {
                public int Start, End;
                public long Before, After;
                public Kind Kind;
            }

            private readonly int _thread = Environment.CurrentManagedThreadId;
            private readonly Reading[] _current;
            private readonly List<Window> _windows = new();
            private int _used, _position, _tick;
            private bool _tickOpen, _requestOpen;
            private readonly TextWriter _log;

            internal Counter(int requestCapacity, TextWriter log)
            {
                _current = new Reading[checked(requestCapacity + 1)];
                _log = log;
            }

            internal ulong Thread => (ulong)_thread;
            internal bool HasCompletedReadings => _windows.Count > 0 && !_tickOpen && !_requestOpen;

            protected override void OpenTick(int tick)
            {
                FlushTick();
                CheckThread();
                _tick = tick;
                _tickOpen = true;
                Open(Kind.Tick);
            }

            public override void EndTick()
            {
                var after = GC.GetAllocatedBytesForCurrentThread();
                CheckThread();
                if (!_tickOpen || _requestOpen) throw new InvalidOperationException("Unbalanced counter Tick");
                Close(0, after);
                _tickOpen = false;
            }

            internal override void BeginRequest(Kind kind)
            {
                CheckThread();
                if (!_tickOpen || _requestOpen) throw new InvalidOperationException("Unbalanced counter request");
                _requestOpen = true;
                Open(kind);
            }

            internal override void EndRequest(Kind kind)
            {
                var after = GC.GetAllocatedBytesForCurrentThread();
                CheckThread();
                if (!_requestOpen || _current[_used - 1].Kind != kind)
                    throw new InvalidOperationException("Counter request end does not match begin");
                Close(_used - 1, after);
                _requestOpen = false;
            }

            private void Open(Kind kind)
            {
                var slot = _used++;
                _current[slot].Kind = kind;
                _current[slot].Start = _position++;
                _current[slot].Before = GC.GetAllocatedBytesForCurrentThread();
            }

            private void Close(int slot, long after)
            {
                _current[slot].After = after;
                _current[slot].End = ++_position;
            }

            private void CheckThread()
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw new InvalidOperationException("Counter thread changed");
            }

            private void FlushTick()
            {
                if (_tickOpen) throw new InvalidOperationException("Counter Tick was still open");
                for (var i = 0; i < _used; i++)
                {
                    var entry = _current[i];
                    _log.WriteLine($"counter|{Thread}|{_tick}|{entry.Kind}|{entry.Start}|{entry.End}|{entry.Before}|{entry.After}");
                    _windows.Add(new Window(_tick, entry.Kind, Thread, entry.Start, entry.End,
                        checked(entry.After - entry.Before)));
                }
                _used = 0;
            }

            internal IReadOnlyList<Window> Read()
            {
                FlushTick();
                return _windows;
            }
        }
    }
}
