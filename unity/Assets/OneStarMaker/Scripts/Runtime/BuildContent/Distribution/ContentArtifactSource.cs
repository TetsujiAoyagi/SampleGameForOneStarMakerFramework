#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    public interface IContentArtifactSource : IDisposable
    {
        Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken);
    }

    public sealed class LocalContentArtifactSource : IContentArtifactSource
    {
        private readonly string _root;
        public LocalContentArtifactSource(string root) => _root = Path.GetFullPath(root ?? throw new ArgumentNullException(nameof(root)));

        public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return Task.FromResult<Stream>(new FileStream(ContentDeliveryFiles.Resolve(_root, relativePath),
                    FileMode.Open, FileAccess.Read, FileShare.Read));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Local artifact could not be opened.", ex);
            }
        }

        public void Dispose() { }
    }

    /// <summary>
    /// HTTP の取得口。base の下の相対の path を GET で読む。redirect は辿らない。
    /// <para>
    /// 期限は 2 つで、合計の上限は持たない（合計の上限は大きな file の正常な転送を切る）:
    /// 応答の期限は request を送ってから応答の head（status と header）が来るまで、無通信の期限は body の 1 回の読みで bytes が 1 つも来ない間。
    /// 無通信の期限は読みごとに張り、その読みが bytes を返した時に解く。少しずつ bytes が来続ける server は止まらないので、
    /// 止めるのは呼び手の取消である。
    /// </para>
    /// <para>
    /// 200 の応答は <c>Content-Length</c> を持つことを求める（chunked と、接続の終わりを body の終わりにする応答は受けない）。
    /// body が <c>Content-Length</c> より短く終わったら EOF を返さずに <see cref="ContentDeliveryFailureCode.TransportFailure"/> を投げる
    /// （途中の切断を「短い bytes」と読み違えて整合性の失敗にしない）。2xx 以外（404 を含む）も <see cref="ContentDeliveryFailureCode.TransportFailure"/>。
    /// </para>
    /// </summary>
    public sealed class HttpContentArtifactSource : IContentArtifactSource
    {
        internal static readonly TimeSpan DefaultResponseTimeout = TimeSpan.FromSeconds(30);
        internal static readonly TimeSpan DefaultIdleTimeout = TimeSpan.FromSeconds(30);
        internal const string ResponseTimedOut = "HTTP response headers timed out";
        internal const string BodyIdleTimedOut = "HTTP response body idle timed out";

        private readonly Uri _base;
        private readonly HttpClient _client;
        private readonly TimeSpan _responseTimeout;
        private readonly TimeSpan _idleTimeout;
        private readonly Func<TimeSpan, CancellationToken, Task> _wait;

        public HttpContentArtifactSource(Uri baseUri)
            : this(baseUri, DefaultResponseTimeout, DefaultIdleTimeout, null)
        {
        }

        /// <param name="wait">期限の待ち。既定は実時間。test は手で進める時計を渡し、時間で待たずに期限の起点と解き方を確かめる。
        /// 待ちは token の取消で終わらなければならない（期限を解いた時に取り消す）。</param>
        internal HttpContentArtifactSource(Uri baseUri, TimeSpan responseTimeout, TimeSpan idleTimeout,
            Func<TimeSpan, CancellationToken, Task>? wait)
        {
            if (baseUri == null) throw new ArgumentNullException(nameof(baseUri));
            if (!baseUri.IsAbsoluteUri || (baseUri.Scheme != "http" && baseUri.Scheme != "https"))
                throw new ArgumentException("HTTP base URI is invalid.", nameof(baseUri));
            if (responseTimeout <= TimeSpan.Zero || idleTimeout <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(responseTimeout), "HTTP timeouts must be positive.");
            // 入力は file URL でなく成果物 directory。末尾 slash の有無で親 directory に変わらない。
            _base = new UriBuilder(baseUri) { Path = baseUri.AbsolutePath.TrimEnd('/') + "/", Query = "", Fragment = "" }.Uri;
            _responseTimeout = responseTimeout;
            _idleTimeout = idleTimeout;
            _wait = wait ?? ((delay, token) => Task.Delay(delay, token));
            // HttpClient.Timeout は応答の head までしか効かず、実時間で測るので使わない。期限は全て上の待ちの関数で測る。
            _client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
        }

        internal Uri BaseUri => _base;

        public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
        {
            var opened = await OpenAsync(relativePath, cancellationToken).ConfigureAwait(false);
            // 公開の契約は「2xx 以外は全て TransportFailure」のまま（404 と読めないを区別しない）。区別が要る HTTP の取得元は OpenAsync を使う。
            if (opened.Stream == null)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Artifact request failed: " + (int)opened.Status);
            return opened.Stream;
        }

        /// <summary>
        /// 開く。200 なら stream を、404 なら stream なしで状態 code を返す。それ以外の失敗（接続できない、応答の期限、2xx と 404 以外、
        /// redirect、<c>Content-Length</c> の無い 200）は <see cref="ContentDeliveryFailureCode.TransportFailure"/> を投げる。
        /// 呼び手の取消は <see cref="OperationCanceledException"/>。
        /// </summary>
        internal async Task<(HttpStatusCode Status, Stream? Stream)> OpenAsync(string relativePath, CancellationToken cancellationToken)
        {
            if (!ContentManifestValidation.Relative(relativePath))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Artifact path is invalid.");
            var uri = new Uri(_base, string.Join("/", relativePath.Split('/').Select(Uri.EscapeDataString)));
            if (uri.Scheme != _base.Scheme || uri.Host != _base.Host || uri.Port != _base.Port
                || !uri.AbsolutePath.StartsWith(_base.AbsolutePath, StringComparison.Ordinal))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Artifact URI escapes its base.");
            cancellationToken.ThrowIfCancellationRequested();

            // 応答の期限は送信で張り、head が来た時に解く。request の task は期限・取消で待たずに捨て、後で返った応答は閉じる
            // （transport が token を見ない場合も、待っている呼び手を止めない）。
            var phase = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            // 捨てた request が後で token に触れうるので、捨てた時は phase を破棄しない（取消済みの linked source は timer を持たない）。
            var abandoned = false;
            HttpResponseMessage? response = null;
            try
            {
                var timeout = _wait(_responseTimeout, phase.Token);
                var send = _client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, phase.Token);
                if (await Task.WhenAny(send, timeout).ConfigureAwait(false) != send)
                {
                    phase.Cancel();
                    abandoned = true;
                    _ = send.ContinueWith(late =>
                    {
                        if (late.Status == TaskStatus.RanToCompletion) late.Result.Dispose();
                        else _ = late.Exception;
                    }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                    if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, ResponseTimedOut + " after " + _responseTimeout + ".");
                }
                phase.Cancel();
                ObserveQuietly(timeout);
                response = await send.ConfigureAwait(false);
                var status = response.StatusCode;
                if (status == HttpStatusCode.NotFound)
                {
                    response.Dispose();
                    return (status, null);
                }
                if (status < HttpStatusCode.OK || status >= HttpStatusCode.MultipleChoices)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Artifact request failed: " + (int)status);
                var length = response.Content.Headers.ContentLength;
                if (length == null)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure,
                        "Artifact response has no Content-Length (chunked or connection-delimited bodies are not accepted).");
                var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                return (status, new ResponseStream(stream, response, length.Value, _idleTimeout, _wait, cancellationToken));
            }
            catch (Exception ex) when (cancellationToken.IsCancellationRequested)
            {
                response?.Dispose();
                throw new OperationCanceledException("Artifact request was canceled.", ex, cancellationToken);
            }
            catch (Exception ex)
            {
                response?.Dispose();
                if (ex is ContentDeliveryException) throw;
                throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Artifact request failed: " + ex.Message, ex);
            }
            finally
            {
                if (!abandoned) phase.Dispose();
            }
        }

        public void Dispose() => _client.Dispose();

        private static void ObserveQuietly(Task task)
            => _ = task.ContinueWith(t => _ = t.Exception, CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously | TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);

        private sealed class ResponseStream : Stream
        {
            private readonly Stream _inner;
            private readonly HttpResponseMessage _response;
            private readonly long _length;
            private readonly TimeSpan _idleTimeout;
            private readonly Func<TimeSpan, CancellationToken, Task> _wait;
            private readonly CancellationToken _requestCancellation;
            private readonly CancellationTokenRegistration _abort;
            private long _received;
            private bool _disposed;

            internal ResponseStream(Stream inner, HttpResponseMessage response, long length, TimeSpan idleTimeout,
                Func<TimeSpan, CancellationToken, Task> wait, CancellationToken requestCancellation)
            {
                _inner = inner;
                _response = response;
                _length = length;
                _idleTimeout = idleTimeout;
                _wait = wait;
                _requestCancellation = requestCancellation;
                // transport 実装が ReadAsync の token を観測しない場合も、open の token の取消で接続を閉じて読みを解く。
                _abort = requestCancellation.Register(response.Dispose);
            }

            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(ResponseStream));
                if (_requestCancellation.IsCancellationRequested) throw new OperationCanceledException(_requestCancellation);
                cancellationToken.ThrowIfCancellationRequested();
                if (count == 0) return 0;
                // 無通信の期限はこの読みだけに張る。bytes が来たら解く（前の読みからの累計にしない）。
                // 捨てた読みが後で token に触れうるので、捨てた時はこの linked source を破棄しない。
                var read = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _requestCancellation);
                var abandoned = false;
                int received;
                try
                {
                    var timeout = _wait(_idleTimeout, read.Token);
                    var pending = _inner.ReadAsync(buffer, offset, count, read.Token);
                    if (await Task.WhenAny(pending, timeout).ConfigureAwait(false) != pending)
                    {
                        // 期限か取消。読みは待たずに捨て、接続を閉じて解く（buffer は後で書かれうるが、呼び手はもう使わない）。
                        read.Cancel();
                        abandoned = true;
                        _response.Dispose();
                        _ = pending.ContinueWith(t => _ = t.Exception, CancellationToken.None,
                            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                        if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                        if (_requestCancellation.IsCancellationRequested) throw new OperationCanceledException(_requestCancellation);
                        throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure,
                            BodyIdleTimedOut + " after " + _idleTimeout + " (" + _received + " of " + _length + " bytes).");
                    }
                    read.Cancel();
                    ObserveQuietly(timeout);
                    received = await pending.ConfigureAwait(false);
                }
                catch (ContentDeliveryException) { throw; }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || _requestCancellation.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is OperationCanceledException or IOException or ObjectDisposedException
                    or WebException or HttpRequestException)
                {
                    // Unity Mono の中断した HTTP stream は WebException を返す場合がある。
                    // OS/handler の例外型で caller cancellation の公開契約を変えない。
                    if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                    if (_requestCancellation.IsCancellationRequested) throw new OperationCanceledException(_requestCancellation);
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure,
                        "HTTP response body failed after " + _received + " of " + _length + " bytes.", ex);
                }
                finally
                {
                    if (!abandoned) read.Dispose();
                }
                if (received == 0)
                {
                    if (_received < _length)
                        throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure,
                            "HTTP response body ended after " + _received + " of " + _length + " bytes (Content-Length).");
                    return 0;
                }
                _received += received;
                return received;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && !_disposed)
                {
                    _disposed = true;
                    _abort.Dispose();
                    _inner.Dispose();
                    _response.Dispose();
                }
                base.Dispose(disposing);
            }

            public override bool CanRead => !_disposed && _inner.CanRead;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count)
                => ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
