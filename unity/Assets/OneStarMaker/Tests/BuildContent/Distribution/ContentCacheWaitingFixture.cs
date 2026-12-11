#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// cache の待ちの口（<see cref="ContentCacheLock.Waiting"/>）の test の差し替え。時間を使わない: 上限 0 の物（観測する側が「lock の外で成功する」と
    /// 「即座に Busy」を分ける）と、偽の時計と signal の物（待つ側が待ちの口に入ったことを観測し、test が時計を進めて解く）。
    /// </summary>
    internal static class ContentCacheTestWaiting
    {
        /// <summary>process の口を上限 0 にし、破棄で元に戻す（今までの「待たずに Busy」の期待を保つ test が使う）。</summary>
        internal static IDisposable NoWait() => Use(new ManualWaiting { LimitValue = TimeSpan.Zero });

        /// <summary>process の口を差し替え、破棄で元に戻す。</summary>
        internal static IDisposable Use(ContentCacheWaiting waiting)
        {
            var previous = ContentCacheLock.Waiting;
            ContentCacheLock.Waiting = waiting;
            return new Restore(previous);
        }

        private sealed class Restore : IDisposable
        {
            private ContentCacheWaiting? _previous;
            internal Restore(ContentCacheWaiting previous) => _previous = previous;
            public void Dispose()
            {
                var previous = Interlocked.Exchange(ref _previous, null);
                if (previous != null) ContentCacheLock.Waiting = previous;
            }
        }
    }

    /// <summary>
    /// 偽の時計の待ち方。各待ちは始まった時の偽の時刻から測り、上限は test が <see cref="Advance"/> した時だけ来る。<see cref="ContentCacheWaiter.PauseAsync"/> は
    /// test が <see cref="Advance"/> するまで止まり（<see cref="ContentCacheWaiter.Pause"/> は短い区切りで lock を取り直す）、
    /// 止まる前に種類ごとの signal（<see cref="Entered"/>）を出す。取消は止まった待ちを <see cref="OperationCanceledException"/> で解く。
    /// </summary>
    internal sealed class ManualWaiting : ContentCacheWaiting
    {
        private readonly object _gate = new();
        private TimeSpan _now;
        private TaskCompletionSource<bool> _tick = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Dictionary<ContentCacheWaitKind, TaskCompletionSource<bool>> _entered = new();
        private readonly Dictionary<ContentCacheWaitKind, int> _pauses = new();

        /// <summary>上限のある待ちの上限（既定は製品と同じ）。</summary>
        internal TimeSpan LimitValue { get; set; } = DefaultLimit;

        internal override TimeSpan Limit => LimitValue;

        internal TimeSpan Now { get { lock (_gate) return _now; } }

        internal override ContentCacheWaiter Begin(ContentCacheWaitKind kind, bool bounded)
        {
            lock (_gate) return new Waiter(this, kind, bounded ? LimitValue : (TimeSpan?)null, _now);
        }

        /// <summary>その種類の待ちが最初に止まった時に完了する。</summary>
        internal Task Entered(ContentCacheWaitKind kind)
        {
            lock (_gate) return EnteredUnsafe(kind).Task;
        }

        internal int Pauses(ContentCacheWaitKind kind)
        {
            lock (_gate) return _pauses.TryGetValue(kind, out var count) ? count : 0;
        }

        /// <summary>偽の時計を進め、止まっている全ての待ちを解く（解かれた待ちは上限を見直して取り直す）。</summary>
        internal void Advance(TimeSpan delta)
        {
            TaskCompletionSource<bool> previous;
            lock (_gate)
            {
                _now += delta;
                previous = _tick;
                _tick = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            }
            previous.TrySetResult(true);
        }

        /// <summary>時計を進めずに止まっている待ちを解く（取り直させる）。</summary>
        internal void Wake() => Advance(TimeSpan.Zero);

        private TaskCompletionSource<bool> EnteredUnsafe(ContentCacheWaitKind kind)
            => _entered.TryGetValue(kind, out var found) ? found : _entered[kind] = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        // 止まる前に今の tick を取り、それから signal を出す（test が signal を見てから進めると、必ずこの待ちが解ける）。
        private Task NextTick(ContentCacheWaitKind kind)
        {
            Task tick;
            TaskCompletionSource<bool> entered;
            lock (_gate)
            {
                tick = _tick.Task;
                _pauses[kind] = (_pauses.TryGetValue(kind, out var count) ? count : 0) + 1;
                entered = EnteredUnsafe(kind);
            }
            entered.TrySetResult(true);
            return tick;
        }

        private sealed class Waiter : ContentCacheWaiter
        {
            private readonly ManualWaiting _owner;
            private readonly ContentCacheWaitKind _kind;
            private readonly TimeSpan? _limit;
            private readonly TimeSpan _start;
            private const int RetrySlice = 20;

            internal Waiter(ManualWaiting owner, ContentCacheWaitKind kind, TimeSpan? limit, TimeSpan start)
            {
                _owner = owner;
                _kind = kind;
                _limit = limit;
                _start = start;
            }

            internal override bool Expired => _limit is { } limit && _owner.Now - _start >= limit;

            // 同期の待ち（transaction の lock）は、tick か短い区切りで抜けて lock を取り直す。偽の時計は進めないので上限の判定は変わらない。
            // main thread の同期の呼び出しが別の thread の短い区間と当たった時に、Advance を出すはずの main thread が自分で止まり続けないため。
            internal override void Pause(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                _owner.NextTick(_kind).Wait(RetrySlice, token);
            }

            internal override async Task PauseAsync(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                var tick = _owner.NextTick(_kind);
                var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (token.Register(() => canceled.TrySetCanceled(token)))
                    await await Task.WhenAny(tick, canceled.Task);
            }
        }
    }
}
