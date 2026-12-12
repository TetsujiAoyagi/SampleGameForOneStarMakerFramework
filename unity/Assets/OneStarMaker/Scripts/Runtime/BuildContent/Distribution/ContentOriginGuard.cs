#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// 取得元の照会と、返した取得口・stream を包む。共通の側が取得元を信用しないための受け止めを 1 か所に持つ:
    /// <list type="bullet">
    /// <item>取得元の呼び出しは <see cref="ContentOriginCallScope"/> に頼む（thread pool の上で行い、呼び手の取消で待たずに打ち切り、
    /// 遅れて返った stream と取得口を寿命の規則で破棄する）。</item>
    /// <item>取得元の側の例外を、installer へは <c>ContentDeliveryException(TransportFailure)</c> として返す（installer は他の型を
    /// 到着点の側の <c>IoFailure</c> に包むため）。取得元が自分で投げた <see cref="OperationCanceledException"/> も取得元の失敗にする。
    /// 呼び手の取消だけを <see cref="OperationCanceledException"/> で返す。</item>
    /// <item>取得口と stream の後片付け（<c>Dispose</c>）の例外は投げ直さず、<c>cleanupFailed</c> へ診断として渡す。後片付けは
    /// 成功・取消・元の失敗の結果を上書きしない。打ち切った task の後で走る遅れた後片付けの例外も観測する。</item>
    /// <item>失敗の証拠を記録する: (i) 取得元の open・read の失敗を観測した、(ii) installer へ渡した bytes そのものが対象と食い違った
    /// （<c>transport.json</c> の SHA-256 か上限、content の file の大きさか SHA-256）。hash の違いと「短い」は EOF まで渡した時だけ確定し、
    /// installer が途中で読むのを止めた時の部分の hash は数えない。「長い」は上限を超えて渡した時点で確定する。</item>
    /// <item>進捗: installer へ渡した content の file の bytes を、証拠 (ii) と同じ点で数えて報告する（同期に呼ぶ）。</item>
    /// </list>
    /// 読みは自分の buffer で受けてから installer の buffer へ写すので、打ち切った後に終わった読みは installer の buffer を書かない。
    /// </summary>
    internal sealed class ContentOriginGuard : IContentArtifactSource
    {
        internal const string ManifestPath = "transport.json";
        private readonly IContentOrigin _origin;
        private readonly ContentOriginEntry _entry;
        private readonly ContentOriginCallScope _scope;
        private readonly string _originId;
        private readonly string _targetDigest;
        private readonly Action<string>? _beforeEndOfFileReturned;
        private readonly IProgress<ContentAcquisitionProgress>? _progress;
        private IContentArtifactSource? _inner;
        private Exception? _openFailure;
        private bool _openAttempted;
        private bool _disposed;
        private Dictionary<string, ContentTransportFile> _expected = new(StringComparer.Ordinal);
        private long _totalContentBytes;
        private long _deliveredContentBytes;
        private bool _progressStarted;

        /// <param name="cleanupFailed">後片付けの例外の診断を受ける。打ち切った task の後片付けからは別の thread で呼ばれうる。</param>
        /// <param name="progress">installer へ渡した content の bytes の報告を受ける。読みの thread から同期に呼ばれる。</param>
        /// <param name="caller">この試行の呼び手の token（調停の token）。この取消で破棄の待ちを打ち切る（破棄は token を受けないので）。
        /// open・read の待ちは、それぞれに渡された token の取消でも打ち切る。</param>
        internal ContentOriginGuard(IContentOrigin origin, ContentOriginEntry entry, string targetDigest,
            Action<string>? beforeEndOfFileReturned, Action<string>? cleanupFailed = null,
            IProgress<ContentAcquisitionProgress>? progress = null, CancellationToken caller = default)
        {
            _origin = origin;
            _entry = entry;
            _originId = origin.Id;
            _targetDigest = targetDigest;
            _beforeEndOfFileReturned = beforeEndOfFileReturned;
            _progress = progress;
            _scope = new ContentOriginCallScope(origin.Id, caller, cleanupFailed);
        }

        internal bool SourceFailureObserved { get; private set; }
        internal string SourceFailureReason { get; private set; } = string.Empty;
        internal bool DeliveredMismatch { get; private set; }
        internal string DeliveredMismatchReason { get; private set; } = string.Empty;
        /// <summary>この取得元から <c>transport.json</c> を installer へ渡したか（試行の記録用）。</summary>
        internal bool ManifestRead { get; private set; }

        // ─── 照会 ───

        internal readonly struct QueryResult
        {
            internal QueryResult(ContentQueryOutcome outcome, ContentOriginEntry? entry, string reason)
            { Outcome = outcome; Entry = entry; Reason = reason; }
            internal ContentQueryOutcome Outcome { get; }
            internal ContentOriginEntry? Entry { get; }
            internal string Reason { get; }
        }

        internal static async Task<QueryResult> FindAsync(IContentOrigin origin, ContentOriginQuery query, CancellationToken token,
            Action<string>? cleanupFailed = null)
        {
            token.ThrowIfCancellationRequested();
            ContentOriginAnswer? answer;
            var scope = new ContentOriginCallScope(origin.Id, token, cleanupFailed);
            try
            {
                answer = await scope.CallAsync(originToken => origin.FindAsync(query, originToken), token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception ex) { return new QueryResult(ContentQueryOutcome.Threw, null, "Query failed: " + ex.Message); }
            finally { scope.End(); }
            if (answer == null) return new QueryResult(ContentQueryOutcome.Threw, null, "Query returned no answer.");
            if (answer.Kind == ContentOriginAnswerKind.NotFound) return new QueryResult(ContentQueryOutcome.NotFound, null, answer.Reason);
            if (answer.Kind != ContentOriginAnswerKind.Found || answer.Entry == null)
                return new QueryResult(ContentQueryOutcome.Unavailable, null, answer.Reason);
            var entry = answer.Entry;
            if (!string.Equals(entry.ContentSet, query.ContentSet, StringComparison.Ordinal)
                || !string.Equals(entry.Target, query.Target, StringComparison.Ordinal)
                || (query.Revision != null && !string.Equals(entry.Revision, query.Revision, StringComparison.Ordinal)))
                return new QueryResult(ContentQueryOutcome.MismatchedEntry, null,
                    "Answered " + entry.ContentSet + "/" + entry.Target + "/" + entry.Revision + " for a different query.");
            return new QueryResult(ContentQueryOutcome.Found, entry, string.Empty);
        }

        // ─── 調停の先の読み ───

        /// <summary>
        /// installer より先に <c>transport.json</c> を読む（上限の 1 byte 先まで）。証拠の記録はここでは残さない
        /// （証拠は installer へ渡した bytes について記録する。installer は自分で読み直すので、その間の差し替えも見る）。
        /// </summary>
        internal async Task<(ContentPreReadOutcome Outcome, byte[]? Bytes, string Reason)> PreReadManifestAsync(CancellationToken token)
        {
            try
            {
                using var stream = await OpenReadAsync(ManifestPath, token);
                var guarded = (GuardStream)stream;
                guarded.Silent = true;
                using var memory = new MemoryStream();
                var buffer = new byte[81920];
                while (true)
                {
                    var read = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                    if (read == 0) break;
                    if (memory.Length + read > ContentManifestValidation.MaxManifestBytes)
                        return (ContentPreReadOutcome.TooLarge, null, "transport.json exceeds " + ContentManifestValidation.MaxManifestBytes + " bytes.");
                    memory.Write(buffer, 0, read);
                }
                var bytes = memory.ToArray();
                var digest = ContentDeliveryFiles.Sha256(bytes);
                return digest == _targetDigest
                    ? (ContentPreReadOutcome.Matched, bytes, string.Empty)
                    : (ContentPreReadOutcome.DigestMismatch, null, "transport.json digest " + digest + " differs from the target " + _targetDigest + ".");
            }
            catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.TransportFailure)
            {
                return (ContentPreReadOutcome.Unreachable, null, ex.Message);
            }
            catch (ContentHashUnavailableException ex)
            {
                // 到着点の側で hash を計算できなかった。取得元の失敗でも bytes の不一致でもないので、結果に直して返す
                // （公開の取得から例外を漏らさない。次の取得元へも進まない: ContentAcquisitionRules.ForPreRead）。
                return (ContentPreReadOutcome.HashUnavailable, null, "transport.json could not be hashed: " + ex.Message);
            }
            finally
            {
                // 先の読みは installer へ渡した bytes ではない。open・read の失敗の観測 (i) も installer の段で取り直す。
                ManifestRead = false;
                if (_openFailure == null) { SourceFailureObserved = false; SourceFailureReason = string.Empty; }
            }
        }

        /// <summary>先の読みで検証した manifest の content の file の大きさと SHA-256。installer へ渡す bytes をこれと照合する。</summary>
        internal void SetExpectedFiles(IReadOnlyList<ContentTransportFile> files)
        {
            var expected = new Dictionary<string, ContentTransportFile>(StringComparer.Ordinal);
            long total = 0;
            foreach (var file in files)
            {
                expected["content/" + file.path] = file;
                total = checked(total + file.size);
            }
            _expected = expected;
            _totalContentBytes = total;
        }

        // ─── installer へ渡す取得口 ───

        public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_openAttempted)
            {
                // 取得口を作る呼び出しは最初の open の時に 1 回だけ行う（同期の契約だが、塞ぐ実装も打ち切れるよう scope に頼む）。
                // 投げた例外は取得元の失敗 (i) として、以後の open で返す。
                _openAttempted = true;
                try { _inner = await _scope.OpenSourceAsync(() => _origin.OpenArtifacts(_entry), cancellationToken); }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    _openFailure = ex;
                    SourceFailureObserved = true;
                    SourceFailureReason = ex.Message;
                }
            }
            if (_inner == null)
            {
                if (_openFailure == null) throw new OperationCanceledException("Content acquisition was canceled.", cancellationToken);
                throw SourceFailure(_openFailure, cancellationToken);
            }
            // 増分の hash は stream を開く前に作る。開いた後に作って失敗すると、stream が呼び手に返らず誰も閉じないので、
            // scope が数えた stream が残って取得口の close が終わらない。作れなければ stream を開かずに投げる（取得元の失敗にしない）。
            var hash = ContentSha256.CreateIncremental();
            Stream stream;
            try
            {
                stream = await _scope.OpenStreamAsync(_inner, relativePath, cancellationToken);
            }
            catch (Exception ex)
            {
                hash.Dispose();
                if (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested) throw SourceFailure(ex, cancellationToken);
                throw;
            }
            if (relativePath == ManifestPath) ManifestRead = true;
            _expected.TryGetValue(relativePath, out var expected);
            if (expected != null) ReportProgress(0);
            return new GuardStream(this, stream, relativePath, expected, hash);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            // 取得口は全ての stream の破棄の後に scope が破棄する。破棄が終わるか呼び手の取消まで待つ。
            // 投げた例外は診断にし、成功・取消・元の失敗を上書きしない。
            _scope.CloseSource();
        }

        // 取得元ごとに 0 から数える。最初の content の file を開いた時に 0 を報告し、以後は渡した bytes ごとに報告する。
        private void ReportProgress(long delivered)
        {
            if (_progress == null) return;
            if (delivered == 0 && _progressStarted) return;
            _progressStarted = true;
            _deliveredContentBytes += delivered;
            try { _progress.Report(new ContentAcquisitionProgress(_originId, _deliveredContentBytes, _totalContentBytes)); }
            catch (Exception) { /* 進捗の受け手の失敗で取得の結果を変えない */ }
        }

        private Exception SourceFailure(Exception ex, CancellationToken token)
        {
            if (token.IsCancellationRequested) return new OperationCanceledException("Content acquisition was canceled.", ex, token);
            SourceFailureObserved = true;
            if (SourceFailureReason.Length == 0) SourceFailureReason = ex.Message;
            return ex is ContentDeliveryException { Code: ContentDeliveryFailureCode.TransportFailure }
                ? ex
                : new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Origin '" + _originId + "' failed: " + ex.Message, ex);
        }

        private void MarkMismatch(string reason)
        {
            if (DeliveredMismatch) return;
            DeliveredMismatch = true;
            DeliveredMismatchReason = reason;
        }

        private sealed class GuardStream : Stream
        {
            private readonly ContentOriginGuard _owner;
            private readonly Stream _inner;
            private readonly string _path;
            private readonly ContentTransportFile? _expected;
            private readonly ContentSha256.Incremental _hash;
            private byte[] _buffer = Array.Empty<byte>();
            private Task<int>? _pending;
            private long _delivered;
            private bool _disposed;

            /// <param name="hash">呼び手が stream を開く前に作った増分の hash。この stream が所有し、破棄で閉じる。</param>
            internal GuardStream(ContentOriginGuard owner, Stream inner, string path, ContentTransportFile? expected, ContentSha256.Incremental hash)
            {
                _owner = owner;
                _inner = inner;
                _path = path;
                _expected = expected;
                _hash = hash;
            }

            /// <summary>調停の先の読み。証拠と test 用の通知を出さない。</summary>
            internal bool Silent { get; set; }

            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(GuardStream));
                cancellationToken.ThrowIfCancellationRequested();
                // 打ち切った読みが後で書くかもしれない buffer は使い回さない。
                if (_buffer.Length < count || (_pending != null && !_pending.IsCompleted)) _buffer = new byte[Math.Max(count, 1)];
                int read;
                try
                {
                    _pending = _owner._scope.StartRead(_inner, _buffer, count);
                    read = await _owner._scope.AwaitOrAbandon(_pending, cancellationToken, null);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    throw _owner.SourceFailure(ex, cancellationToken);
                }
                if (read < 0 || read > count) throw _owner.SourceFailure(new IOException("The origin returned an invalid read count."), cancellationToken);
                if (read > 0)
                {
                    Array.Copy(_buffer, 0, buffer, offset, read);
                    // hash の失敗（ContentHashUnavailableException）は読みの失敗としてそのまま投げる。取得元の失敗 (i) にも
                    // bytes の不一致 (ii) にも記録しない（到着点の側の失敗で、取得元の証拠ではない）。
                    _hash.Append(_buffer, 0, read);
                    _delivered += read;
                    if (!Silent)
                    {
                        CheckLength();
                        if (_expected != null) _owner.ReportProgress(read);
                    }
                    return read;
                }
                if (!Silent)
                {
                    CheckEndOfFile();
                    // 通知の後は token を見ない（installer も EOF の後に token を見ないので、この点が installer の取消の最後の点になる。
                    // 例外は installer の公開の lease が拒まれて実際に待つ間で、そこだけは取消を見る）。
                    _owner._beforeEndOfFileReturned?.Invoke(_path);
                }
                return 0;
            }

            private void CheckLength()
            {
                if (_path == ManifestPath && _delivered > ContentManifestValidation.MaxManifestBytes)
                    _owner.MarkMismatch("transport.json exceeded its byte limit.");
                else if (_expected != null && _delivered > _expected.size)
                    _owner.MarkMismatch(_path + " is longer than the manifest size " + _expected.size + ".");
            }

            private void CheckEndOfFile()
            {
                // 完了の失敗は投げる（下の不一致の記録へ進まない）。
                var digest = _hash.Finish();
                if (_path == ManifestPath)
                {
                    if (digest != _owner._targetDigest) _owner.MarkMismatch("transport.json digest " + digest + " differs from the target.");
                }
                else if (_expected != null)
                {
                    if (_delivered != _expected.size) _owner.MarkMismatch(_path + " size " + _delivered + " differs from the manifest size " + _expected.size + ".");
                    else if (digest != _expected.sha256) _owner.MarkMismatch(_path + " digest differs from the manifest.");
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && !_disposed)
                {
                    _disposed = true;
                    try { _hash.Dispose(); }
                    catch (Exception ex) when (ex is not OutOfMemoryException) { /* hash の handle の破棄の失敗で、stream の close と元の結果を変えない */ }
                    finally
                    {
                        // 打ち切った読みがまだ走っていれば、終わってから閉じる（読みの最中の stream を閉じない）。
                        _owner._scope.CloseStream(_inner, _pending, "the stream of " + _path);
                    }
                }
                base.Dispose(disposing);
            }

            public override bool CanRead => !_disposed;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) =>
                ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
