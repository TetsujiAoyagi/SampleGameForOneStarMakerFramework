#nullable enable

using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// 1 つの取得元への呼び出しを、呼び手を塞がずに行い、呼び手の取消で待たずに打ち切る。打ち切った後も続く呼び出しと、
    /// 取得口・stream の寿命を、最後の資源を閉じるまで所有する（guard の 1 回の試行より長く生きる）。
    /// <list type="bullet">
    /// <item>取得元の呼び出し（照会、取得口を作る、open、read、取得口と stream の破棄）は全て thread pool の上で行う。
    /// 契約に反して I/O の間 thread を塞ぐ取得元も、呼び手（installer と、cache の lock を持つその待ち）を止めない。
    /// 払う物: 塞がれた thread は、その呼び出しが戻るまで戻らない。</item>
    /// <item>取得元に渡す token は呼び手の token ではなく、この scope の token。呼び手の取消は、その取消を thread pool で行うことだけを予約する。
    /// 取得元が token に登録した callback が塞いでも投げても、呼び手の <c>Cancel()</c>（Editor の main thread を含む）は止まらず例外も受けない。
    /// callback の例外は後片付けの失敗と同じく診断へ送る（結果を作った後に届いたものは結果に入らない）。</item>
    /// <item>寿命: 自分が開いた全ての stream の破棄（打ち切った読み・打ち切った open の後の遅れた破棄を含む）が終わってから取得口を破棄する。
    /// 打ち切った読みが戻らない間は、その stream も取得口も破棄しない（読みの最中の stream を閉じない）。</item>
    /// <item>破棄の呼び手（installer の stream の <c>using</c>、調停の結果作り）は、破棄が終わるか呼び手の取消までは待つ。取消の無い経路では、
    /// 破棄の例外は結果を作る前に診断へ入る。取消の後の待ちは直ちに打ち切られうるので、その例外が結果に入ることは保証しない。</item>
    /// </list>
    /// この型は検証・証拠・進捗の意味を持たない（guard の仕事）。打ち切りと寿命の規則だけを変えられるように分けている。
    /// </summary>
    internal sealed class ContentOriginCallScope
    {
        private readonly string _originId;
        private readonly CancellationToken _caller;
        private readonly CancellationTokenSource _own = new();
        private readonly Action<string>? _cleanupFailed;
        private readonly object _gate = new();
        private CancellationTokenRegistration _callerRegistration;
        // 開いた（または open が終わっていない）stream のうち、まだ破棄の終わっていない数。0 になるまで取得口を破棄しない。
        private int _streams;
        private IContentArtifactSource? _source;
        private bool _sourcePending;
        private bool _sourceClosing;
        private TaskCompletionSource<bool>? _sourceClosed;

        /// <param name="caller">呼び手の token。この token の取消で、呼び出しの待ちと破棄の待ちを打ち切る。呼び出しごとに渡す token の取消も
        /// その呼び出しの待ちを打ち切る（どちらの取消も、取得元へ渡す token の取消を thread pool で予約する）。</param>
        /// <param name="cleanupFailed">後片付けと取消の callback の失敗の診断を受ける。別の thread から呼ばれうる。</param>
        internal ContentOriginCallScope(string originId, CancellationToken caller, Action<string>? cleanupFailed)
        {
            _originId = originId;
            _caller = caller;
            _cleanupFailed = cleanupFailed;
            // 呼び手の取消の thread で取得元の callback を走らせない。取消の予約だけをして、すぐ戻る。
            _callerRegistration = caller.Register(ScheduleOwnCancel);
        }

        private void ScheduleOwnCancel() => ThreadPool.QueueUserWorkItem(_ => CancelOwn());

        /// <summary>取得元へ渡す token（呼び手の取消の後、thread pool の上で取り消される）。test の観測用。</summary>
        internal CancellationToken OriginToken => _own.Token;

        private void CancelOwn()
        {
            try { _own.Cancel(); }
            catch (Exception ex) { Report("a cancellation callback of the origin failed: " + Unwrap(ex).Message); }
        }

        // ─── 呼び出し ───

        /// <summary>非同期の呼び出し（照会など、資源を返さない物）。</summary>
        internal Task<T> CallAsync<T>(Func<CancellationToken, Task<T>> call, CancellationToken token)
        {
            ThrowIfCanceled(token);
            var originToken = _own.Token;
            var task = Task.Run(() => call(originToken) ?? throw new InvalidOperationException("The origin returned no task."));
            return AwaitOrAbandon(task, token, null);
        }

        /// <summary>取得口を作る（同期の呼び出し）。打ち切った後に返った取得口もこの scope が所有し、寿命の規則で破棄する。</summary>
        internal Task<IContentArtifactSource> OpenSourceAsync(Func<IContentArtifactSource> open, CancellationToken token)
        {
            ThrowIfCanceled(token);
            lock (_gate) _sourcePending = true;
            var task = Task.Run(() =>
            {
                IContentArtifactSource? source = null;
                try
                {
                    source = open() ?? throw new InvalidOperationException("The origin returned no artifact source.");
                    return source;
                }
                finally
                {
                    lock (_gate)
                    {
                        _source = source;
                        _sourcePending = false;
                        TryCloseSourceLocked();
                    }
                }
            });
            return AwaitOrAbandon(task, token, null);
        }

        /// <summary>stream を開く。打ち切った後に返った stream は破棄し、取得口の破棄はその後にする。</summary>
        internal async Task<Stream> OpenStreamAsync(IContentArtifactSource source, string relativePath, CancellationToken token)
        {
            ThrowIfCanceled(token);
            lock (_gate) _streams++;
            var originToken = _own.Token;
            var task = Task.Run(() => source.OpenReadAsync(relativePath, originToken)
                                      ?? throw new InvalidOperationException("The origin returned no task."));
            var abandoned = new StrongBox<bool>();
            Stream? stream;
            try
            {
                stream = await AwaitOrAbandon(task, token, late =>
                {
                    // 遅れて返った stream は、返した取得元の thread でその場で破棄する（誰も待っていない）。
                    if (late.Status == TaskStatus.RanToCompletion && late.Result != null)
                        DisposeNow(late.Result, "a late stream of " + relativePath, releaseStream: true);
                    else ReleaseStream();
                }, abandoned);
            }
            catch
            {
                // 打ち切った open の数は、遅れた結果が返った時に上の callback が減らす。
                if (!abandoned.Value) ReleaseStream();
                throw;
            }
            if (stream == null)
            {
                ReleaseStream();
                throw new InvalidOperationException("The origin returned no stream.");
            }
            return stream;
        }

        /// <summary>読みを始める。返る task は取得元の読みそのもので、待ちは <see cref="AwaitOrAbandon{T}"/> で打ち切る。</summary>
        internal Task<int> StartRead(Stream stream, byte[] buffer, int count)
        {
            var originToken = _own.Token;
            return Task.Run(() => stream.ReadAsync(buffer, 0, count, originToken)
                                  ?? throw new InvalidOperationException("The origin returned no task."));
        }

        // ─── 破棄 ───

        /// <summary>
        /// stream を破棄する。打ち切った読みが走っていれば、その後に破棄する。破棄が終わるか呼び手の取消まで待つ。
        /// </summary>
        internal void CloseStream(Stream stream, Task? pendingRead, string what)
        {
            if (pendingRead is { IsCompleted: false })
            {
                // 打ち切った読みは呼び手の取消の後にしか無い。誰も待たず、読みが戻った thread でその場で破棄する。
                _ = pendingRead.ContinueWith(_ => DisposeNow(stream, what + " after an abandoned read", releaseStream: true),
                    CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                return;
            }
            WaitForCaller(Task.Run(() => DisposeNow(stream, what, releaseStream: true)));
        }

        /// <summary>
        /// 取得口を、全ての stream の破棄の後に破棄する。破棄が終わるか呼び手の取消まで待つ。何度呼んでもよい。
        /// </summary>
        internal void CloseSource()
        {
            Task closed;
            lock (_gate)
            {
                if (_sourceClosed == null)
                {
                    _sourceClosed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    TryCloseSourceLocked();
                }
                closed = _sourceClosed.Task;
            }
            WaitForCaller(closed);
            // 以後の呼び手の取消は、もう誰も待っていない（遅れた呼び出しがあるのは取消が既に起きた時だけ）。
            _callerRegistration.Dispose();
        }

        /// <summary>資源を持たない scope（照会）の終わり。呼び手の token への登録を外す。</summary>
        internal void End() => _callerRegistration.Dispose();

        private void ReleaseStream()
        {
            lock (_gate)
            {
                _streams--;
                TryCloseSourceLocked();
            }
        }

        private void TryCloseSourceLocked()
        {
            if (_sourceClosed == null || _sourceClosing || _sourcePending || _streams > 0) return;
            _sourceClosing = true;
            var source = _source;
            var closed = _sourceClosed;
            if (source == null)
            {
                closed.TrySetResult(true);
                return;
            }
            _ = Task.Run(() =>
            {
                try { source.Dispose(); }
                catch (Exception ex) { Report("disposing the artifact source failed: " + ex.Message); }
                finally { closed.TrySetResult(true); }
            });
        }

        // 投げない（例外は診断へ送る）。releaseStream なら破棄の後に stream の数を減らす。
        private void DisposeNow(IDisposable disposable, string what, bool releaseStream)
        {
            try { disposable.Dispose(); }
            catch (Exception ex) { Report("disposing " + what + " failed: " + ex.Message); }
            finally { if (releaseStream) ReleaseStream(); }
        }

        private void WaitForCaller(Task task)
        {
            if (task.IsCompleted) return;
            try { task.Wait(_caller); }
            catch (OperationCanceledException) { /* 呼び手の取消で待ちをやめる。破棄は後で終わる */ }
        }

        /// <summary>
        /// 呼び手の取消で、取得元の task を待たずに打ち切る。打ち切った task が後で終われば <paramref name="onAbandonedCompletion"/> に渡し、
        /// 遅れた例外は観測して捨てる（観測されない task の例外を残さない）。
        /// </summary>
        internal async Task<T> AwaitOrAbandon<T>(Task<T> task, CancellationToken token, Action<Task<T>>? onAbandonedCompletion,
            StrongBox<bool>? abandoned = null)
        {
            if (!task.IsCompleted)
            {
                var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (_caller.Register(() => canceled.TrySetResult(true)))
                using (token.Register(() => { canceled.TrySetResult(true); ScheduleOwnCancel(); }))
                {
                    if (await Task.WhenAny(task, canceled.Task) != task)
                    {
                        if (abandoned != null) abandoned.Value = true;
                        _ = task.ContinueWith(late =>
                        {
                            if (late.IsFaulted) _ = late.Exception;
                            try { onAbandonedCompletion?.Invoke(late); }
                            catch (Exception) { /* 観測して捨てる */ }
                        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                        throw new OperationCanceledException("Content acquisition was canceled.",
                            token.IsCancellationRequested ? token : _caller);
                    }
                }
            }
            return await task;
        }

        private void ThrowIfCanceled(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            _caller.ThrowIfCancellationRequested();
        }

        private void Report(string message)
        {
            try { _cleanupFailed?.Invoke("Origin '" + _originId + "': " + message); }
            catch (Exception) { /* 診断の受け手の失敗で後片付けの結果を変えない */ }
        }

        private static Exception Unwrap(Exception ex)
            => ex is AggregateException { InnerExceptions: { Count: 1 } } aggregate ? aggregate.InnerExceptions[0] : ex;
    }
}
