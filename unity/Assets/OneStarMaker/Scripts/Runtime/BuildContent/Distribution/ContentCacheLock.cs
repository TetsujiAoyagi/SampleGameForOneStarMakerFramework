#nullable enable

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>cache の待ちの種類（待ちの口が test に知らせる）。</summary>
    internal enum ContentCacheWaitKind
    {
        /// <summary>cache root の transaction（<c>control/transaction.lock</c>）。上限まで。</summary>
        Transaction,
        /// <summary>同じ identity の生きている予約が外れるまで（install の合流）。上限を置かない。</summary>
        SameIdentity,
        /// <summary>修理の削除の lease と、別の読みの lease の競合。上限まで。</summary>
        LeaseConflict,
        /// <summary>公開の段の読みの lease が別の削除で拒まれた時。上限まで。</summary>
        PublishLease,
    }

    /// <summary>
    /// 1 回の待ち。<see cref="Expired"/> が真になるまで、取り直しの前に <see cref="Pause"/>・<see cref="PauseAsync"/> で間をあける。
    /// 待ちの間に呼び手の取消が来れば <see cref="OperationCanceledException"/>。
    /// </summary>
    internal abstract class ContentCacheWaiter : IDisposable
    {
        internal abstract bool Expired { get; }
        internal abstract void Pause(CancellationToken token);
        internal abstract Task PauseAsync(CancellationToken token);
        public virtual void Dispose() { }
    }

    /// <summary>
    /// 待ち方（上限、取り直しの間隔、時計）。process の internal の口で、test は偽の時計と signal の物に差し替える
    /// （<see cref="ContentCacheLock.Waiting"/>）。上限は測定から決めた閾値ではなく、止まった process や古い版の長い区間が lock を握り続ける時に
    /// 呼び手（Editor の main thread を含む）を止め続けないための安全の値。
    /// </summary>
    internal class ContentCacheWaiting
    {
        /// <summary>製品の既定の上限。</summary>
        internal static readonly TimeSpan DefaultLimit = TimeSpan.FromSeconds(10);

        internal static readonly ContentCacheWaiting Default = new();

        /// <summary>上限のある待ちの上限。</summary>
        internal virtual TimeSpan Limit => DefaultLimit;

        /// <summary>1 回の待ちを始める。<paramref name="bounded"/> が偽なら上限を置かない（同じ identity の待ち）。</summary>
        internal virtual ContentCacheWaiter Begin(ContentCacheWaitKind kind, bool bounded) => new ClockWaiter(bounded ? Limit : (TimeSpan?)null,
            kind == ContentCacheWaitKind.Transaction ? TimeSpan.FromMilliseconds(20) : TimeSpan.FromMilliseconds(100));

        private sealed class ClockWaiter : ContentCacheWaiter
        {
            private readonly Stopwatch _watch = Stopwatch.StartNew();
            private readonly TimeSpan? _limit;
            private readonly TimeSpan _interval;

            internal ClockWaiter(TimeSpan? limit, TimeSpan interval)
            {
                _limit = limit;
                _interval = interval;
            }

            internal override bool Expired => _limit is { } limit && _watch.Elapsed >= limit;

            internal override void Pause(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                token.WaitHandle.WaitOne(_interval);
                token.ThrowIfCancellationRequested();
            }

            internal override Task PauseAsync(CancellationToken token) => Task.Delay(_interval, token);
        }
    }

    /// <summary>
    /// cache root の transaction（<c>control/transaction.lock</c> を <see cref="FileShare.None"/> で開く OS の排他。別の process にも効く）の
    /// 取得・待ち・<see cref="ContentDeliveryFailureCode.Busy"/> への写し（HANDOFF CONTENT_CACHE_LOCK の A1-3）。
    /// <para>
    /// transaction は「cache の中の名前空間と容量の帳簿を一貫して変える」短い区間だけを守る。取得元の I/O と content の全 hash は区間に入れない
    /// （それらは対象を所有する lease、staging には予約の生存の file、installed の entry には revision の読みの lease の中で、lock の外で行う）。
    /// 区間の中で <c>await</c> しない（main thread の呼び手が同期で待つので、区間の中の非同期の待ちは他の呼び手を上限まで止める）。
    /// 型だけでは閉じない（<see cref="Func{TResult}"/> は Task も受け、<see cref="Action"/> は async の lambda も受ける）ので、
    /// <see cref="Run{T}"/> は区間を始める前に delegate を検査して投げる。区間の中で lease を待たない（lease を持つ側が transaction を取り直すので循環する）。
    /// </para>
    /// <para>
    /// 共有違反の間は上限まで呼び手の取消を見ながら取り直し、上限を超えたら <see cref="ContentDeliveryFailureCode.Busy"/>。
    /// 共有違反以外の I/O の失敗は待たずに <see cref="ContentDeliveryFailureCode.LockUnavailable"/>。待ちの取消は
    /// <see cref="OperationCanceledException"/>（Busy にしない）。
    /// </para>
    /// </summary>
    internal static class ContentCacheLock
    {
        private static ContentCacheWaiting _waiting = ContentCacheWaiting.Default;
        private static long _sections;

        /// <summary>process の待ち方（test だけが差し替え、TearDown で <see cref="ContentCacheWaiting.Default"/> に戻す）。</summary>
        internal static ContentCacheWaiting Waiting
        {
            get => Volatile.Read(ref _waiting);
            set => Volatile.Write(ref _waiting, value ?? ContentCacheWaiting.Default);
        }

        /// <summary>この process で transaction を取った回数（区間の番号。test が 2 つの口が同じ区間かを見る）。</summary>
        internal static long Sections => Interlocked.Read(ref _sections);

        /// <summary>1 つの区間（transaction を持つ間）。<see cref="Number"/> はこの process で取るたびに増える。</summary>
        internal sealed class Section : IDisposable
        {
            private FileStream? _stream;
            internal Section(FileStream stream, long number) { _stream = stream; Number = number; }
            internal long Number { get; }
            public void Dispose() => Interlocked.Exchange(ref _stream, null)?.Dispose();
        }

        /// <summary>transaction を取る（取れるまで上限まで待つ）。呼び手は区間を <c>using</c> で閉じる。</summary>
        internal static Section Acquire(string cacheRoot, ContentCacheWaiting? waiting = null, CancellationToken cancellationToken = default)
        {
            ContentCacheWaiter? waiter = null;
            try
            {
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        return OpenSection(cacheRoot);
                    }
                    catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33)
                    {
                        waiter ??= (waiting ?? Waiting).Begin(ContentCacheWaitKind.Transaction, bounded: true);
                        if (waiter.Expired)
                            throw new ContentDeliveryException(ContentDeliveryFailureCode.Busy,
                                "Content cache lock is held by another operation beyond the wait limit.", ex);
                        waiter.Pause(cancellationToken);
                    }
                    catch (ContentDeliveryException) { throw; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        throw new ContentDeliveryException(ContentDeliveryFailureCode.LockUnavailable, "Content cache lock is unavailable.", ex);
                    }
                }
            }
            finally { waiter?.Dispose(); }
        }

        /// <summary>観測用の 1 回試行。共有違反だけを Busy にし、waiter を使わない。</summary>
        internal static Section? AcquireImmediate(string cacheRoot)
        {
            try { return OpenSection(cacheRoot, createParents: false); }
            catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33) { return null; }
        }

        private static Section OpenSection(string cacheRoot, bool createParents = true)
        {
            var directory = Path.Combine(cacheRoot, "control");
            var path = Path.Combine(directory, "transaction.lock");
            var drive = Path.GetPathRoot(cacheRoot)!;
            ContentDeliveryFiles.RejectReparseAncestors(drive, path);
            if (createParents) Directory.CreateDirectory(directory);
            else
            {
                // The observation must never create a missing root, including if the root disappears after its initial check.
                if (!CreateDirectoryW(directory, IntPtr.Zero))
                {
                    var error = Marshal.GetLastWin32Error();
                    if (error != 183) throw new IOException(new Win32Exception(error).Message, unchecked((int)0x80070000) | error);
                }
                ContentDeliveryFiles.RejectReparseAncestors(drive, path);
            }
            var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return new Section(stream, Interlocked.Increment(ref _sections));
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateDirectoryW(string path, IntPtr security);

        /// <summary>区間の中で <paramref name="body"/> を同期に走らせる。async の delegate は区間を始めずに拒む。</summary>
        internal static T Run<T>(string cacheRoot, Func<T> body, ContentCacheWaiting? waiting = null, CancellationToken cancellationToken = default)
        {
            RequireSynchronous(body ?? throw new ArgumentNullException(nameof(body)), typeof(T));
            using (Acquire(cacheRoot, waiting, cancellationToken)) return body();
        }

        /// <summary>区間の番号を渡す形（admission の口が区間の番号を test へ渡す）。</summary>
        internal static T Run<T>(string cacheRoot, Func<long, T> body, ContentCacheWaiting? waiting = null, CancellationToken cancellationToken = default)
        {
            RequireSynchronous(body ?? throw new ArgumentNullException(nameof(body)), typeof(T));
            using var section = Acquire(cacheRoot, waiting, cancellationToken);
            return body(section.Number);
        }

        internal static void Run(string cacheRoot, Action body, ContentCacheWaiting? waiting = null, CancellationToken cancellationToken = default)
        {
            RequireSynchronous(body ?? throw new ArgumentNullException(nameof(body)), typeof(void));
            using (Acquire(cacheRoot, waiting, cancellationToken)) body();
        }

        // 戻り値が Task 系、または delegate の method が async（状態機械の属性を持つ）なら区間を始めない。
        private static void RequireSynchronous(Delegate body, Type result)
        {
            if (typeof(Task).IsAssignableFrom(result) || result.Name.StartsWith("ValueTask", StringComparison.Ordinal)
                || body.Method.IsDefined(typeof(AsyncStateMachineAttribute), false))
                throw new InvalidOperationException("A content cache lock section must be synchronous; do not await inside the cache transaction.");
        }
    }
}
