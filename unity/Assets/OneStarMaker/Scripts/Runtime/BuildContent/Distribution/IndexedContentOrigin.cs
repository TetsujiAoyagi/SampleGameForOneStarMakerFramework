#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    internal enum ContentOriginOpenState { Opened, Missing, Unreadable }

    /// <summary>取得元の root からの相対の所在を開いた結果。今の取得口は「無い」と「読めない」を区別しないので、開く関数が自分で区別する。</summary>
    internal readonly struct ContentOriginOpen
    {
        private ContentOriginOpen(ContentOriginOpenState state, Stream? stream, string reason)
        {
            State = state;
            Stream = stream;
            Reason = reason;
        }

        internal static ContentOriginOpen Opened(Stream stream) => new(ContentOriginOpenState.Opened, stream, string.Empty);
        internal static ContentOriginOpen Missing(string reason) => new(ContentOriginOpenState.Missing, null, reason);
        internal static ContentOriginOpen Unreadable(string reason) => new(ContentOriginOpenState.Unreadable, null, reason);

        internal ContentOriginOpenState State { get; }
        internal Stream? Stream { get; }
        internal string Reason { get; }
    }

    /// <summary>
    /// head の file と revision の所在を読んで答える取得元。呼ばれるたびに読み、状態を持たない。
    /// 配置の規約: head は <see cref="ContentOriginHead.RelativePath"/>、revision を指定した照会で head と違う revision は root の直下の
    /// revision の名前の directory。directory の列挙は使わない（cloud の object storage でも同じ形で答えられるように）。
    /// <para>
    /// 版 2 の head（単位に分けた revision）は、revision を指定しない照会にだけ形つきの entry で答える。revision を指定した照会では
    /// head を版 1 の時だけ使い、版 2 の時は head が無い時と同じく <c>&lt;revision&gt;/transport.json</c> の所在で答える
    /// （索引の digest を transport の digest として照合させない）。
    /// </para>
    /// </summary>
    internal sealed class IndexedContentOrigin : IContentOrigin
    {
        private readonly Func<string, CancellationToken, Task<ContentOriginOpen>> _open;
        private readonly Func<string, IContentArtifactSource> _artifacts;

        internal IndexedContentOrigin(string id, Func<string, CancellationToken, Task<ContentOriginOpen>> open,
            Func<string, IContentArtifactSource> artifacts)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Origin id is required.", nameof(id));
            Id = id;
            _open = open ?? throw new ArgumentNullException(nameof(open));
            _artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
        }

        public string Id { get; }

        public async Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            var head = await ReadHead(query, cancellationToken);
            if (query.Revision == null)
            {
                return head.State switch
                {
                    ContentOriginHeadState.Present => ContentOriginAnswer.Found(ToEntry(head.Head!, head.Form)),
                    ContentOriginHeadState.None => ContentOriginAnswer.NotFound(head.Reason),
                    _ => ContentOriginAnswer.Unavailable(head.Reason),
                };
            }
            if (head.State == ContentOriginHeadState.Present && head.Form == ContentRevisionForm.Whole
                && string.Equals(head.Head!.revision, query.Revision, StringComparison.Ordinal))
                return ContentOriginAnswer.Found(ToEntry(head.Head, ContentRevisionForm.Whole));

            // head と違う revision（または head を読めない時、head が単位の revision の時）は、root の直下の revision の名前の directory を所在にする。
            // 申告の digest はここには無い（pin で照合する経路だけが使う）。
            var opened = await _open(query.Revision + "/transport.json", cancellationToken);
            switch (opened.State)
            {
                case ContentOriginOpenState.Opened:
                    opened.Stream!.Dispose();
                    return ContentOriginAnswer.Found(new ContentOriginEntry(query.ContentSet, query.Target, query.Revision, null, query.Revision));
                case ContentOriginOpenState.Missing:
                    return ContentOriginAnswer.NotFound("Revision " + query.Revision + " is not in this origin: " + opened.Reason);
                default:
                    return ContentOriginAnswer.Unavailable("Revision " + query.Revision + " cannot be read: " + opened.Reason);
            }
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            return _artifacts(entry.Location);
        }

        private async Task<ContentOriginHeadRead> ReadHead(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            var opened = await _open(ContentOriginHead.RelativePath(query.ContentSet, query.Target), cancellationToken);
            if (opened.State == ContentOriginOpenState.Missing)
                return new ContentOriginHeadRead(ContentOriginHeadState.None, null, "No head: " + opened.Reason);
            if (opened.State == ContentOriginOpenState.Unreadable)
                return new ContentOriginHeadRead(ContentOriginHeadState.Invalid, null, "Head cannot be read: " + opened.Reason);
            byte[] bytes;
            using (var stream = opened.Stream!)
            using (var memory = new MemoryStream())
            {
                var buffer = new byte[8192];
                try
                {
                    while (true)
                    {
                        var read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                        if (read == 0) break;
                        // 上限の 1 byte 先まで読めば「超えた」と分かる。それ以上は読まない。
                        if (memory.Length + read > ContentOriginHead.MaxBytes)
                            return new ContentOriginHeadRead(ContentOriginHeadState.Invalid, null, "Head exceeds " + ContentOriginHead.MaxBytes + " bytes.");
                        memory.Write(buffer, 0, read);
                    }
                }
                catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.TransportFailure)
                {
                    // 読みの途中の切断・無通信の期限は「答えられない」（head なしと区別する）。
                    return new ContentOriginHeadRead(ContentOriginHeadState.Invalid, null, "Head cannot be read: " + ex.Message);
                }
                bytes = memory.ToArray();
            }
            return ContentOriginHead.Read(bytes, query.ContentSet, query.Target);
        }

        private static ContentOriginEntry ToEntry(ContentOriginHeadFile head, ContentRevisionForm form) =>
            new(head.contentSet, head.target, head.revision, head.manifestSha256, head.path, form);
    }

    /// <summary>host が組み立てる取得元の入口。</summary>
    public static class ContentOrigins
    {
        /// <summary>
        /// 手元の directory の取得元。root の下に head（<c>.origin/</c>）と、publish が公開した 1 revision の directory を持つ。
        /// file の不在は <see cref="File.Exists"/> で自分で確かめて「無い」と答え、root が無い時も「無い」と答える（設定の場所が
        /// まだ作られていなくても拒まない）。
        /// </summary>
        public static IContentOrigin Directory(string id, string root)
        {
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root))
                throw new ArgumentException("Origin root must be an absolute path.", nameof(root));
            var full = Path.GetFullPath(root);
            return new IndexedContentOrigin(id, (relative, token) => Task.FromResult(OpenFile(full, relative, token)),
                location => new LocalContentArtifactSource(ContentDeliveryFiles.Resolve(full, location)));
        }

        /// <summary>
        /// LAN などの HTTP の取得元。<paramref name="baseUri"/> の下に手元の取得元の root と同じ配置（<c>.origin/</c> の head と、
        /// revision の directory）を置いた static な server を読む。server の契約: GET で相対の path の file をそのまま返す、無い file は 404、
        /// redirect しない、200 の応答は <c>Content-Length</c> を持つ、<c>.</c> で始まる directory と拡張子の無い file も返す。
        /// <para>
        /// 照会の 404 は「無い」（head なし、revision なし）、それ以外の失敗（接続できない、期限、2xx と 404 以外、redirect、
        /// <c>Content-Length</c> の無い 200、途中の切断）は「答えられない」。期限は <see cref="HttpContentArtifactSource"/> の応答と無通信の期限。
        /// 照会ごとに取得口を作って閉じ、照会をまたぐ状態を持たない。
        /// </para>
        /// </summary>
        public static IContentOrigin Http(string id, Uri baseUri)
            => Http(id, baseUri, HttpContentArtifactSource.DefaultResponseTimeout, HttpContentArtifactSource.DefaultIdleTimeout, null);

        internal static IContentOrigin Http(string id, Uri baseUri, TimeSpan responseTimeout, TimeSpan idleTimeout,
            Func<TimeSpan, CancellationToken, Task>? wait)
        {
            if (baseUri == null) throw new ArgumentNullException(nameof(baseUri));
            HttpContentArtifactSource Create(Uri uri) => new(uri, responseTimeout, idleTimeout, wait);
            // 形の検査（絶対の http(s)）をここで済ませ、照会の時に初めて失敗しないようにする。
            var root = Create(baseUri);
            var normalized = root.BaseUri;
            root.Dispose();
            return new IndexedContentOrigin(id, (relative, token) => OpenHttp(Create(normalized), relative, token),
                location =>
                {
                    if (!ContentManifestValidation.Relative(location))
                        throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Origin location is invalid: " + location);
                    var revision = new Uri(normalized, string.Join("/", location.Split('/').Select(Uri.EscapeDataString)) + "/");
                    return Create(revision);
                });
        }

        // 取得口はこの照会だけのもの。返す stream が取得口を所有し、「stream → 取得口」の順に閉じる。開けなかった時と取り消した時はその場で閉じる。
        private static async Task<ContentOriginOpen> OpenHttp(HttpContentArtifactSource source, string relative, CancellationToken token)
        {
            try
            {
                var opened = await source.OpenAsync(relative, token).ConfigureAwait(false);
                if (opened.Stream == null)
                {
                    source.Dispose();
                    return ContentOriginOpen.Missing("HTTP " + (int)opened.Status + " for " + relative);
                }
                return ContentOriginOpen.Opened(new OwningStream(opened.Stream, source));
            }
            catch (ContentDeliveryException ex)
            {
                source.Dispose();
                return ContentOriginOpen.Unreadable(ex.Message);
            }
            catch
            {
                source.Dispose();
                throw;
            }
        }

        private sealed class OwningStream : Stream
        {
            private readonly Stream _inner;
            private readonly IDisposable _owner;
            private bool _disposed;

            internal OwningStream(Stream inner, IDisposable owner)
            {
                _inner = inner;
                _owner = owner;
            }

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
                => _inner.ReadAsync(buffer, offset, count, cancellationToken);

            protected override void Dispose(bool disposing)
            {
                if (disposing && !_disposed)
                {
                    _disposed = true;
                    try { _inner.Dispose(); }
                    finally { _owner.Dispose(); }
                }
                base.Dispose(disposing);
            }

            public override bool CanRead => !_disposed;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count)
                => _inner.ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        private static ContentOriginOpen OpenFile(string root, string relative, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            string path;
            try { path = ContentDeliveryFiles.Resolve(root, relative); }
            catch (ContentDeliveryException ex) { return ContentOriginOpen.Unreadable(ex.Message); }
            if (!File.Exists(path)) return ContentOriginOpen.Missing(path);
            try { return ContentOriginOpen.Opened(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ContentOriginOpen.Unreadable(ex.Message); }
        }
    }
}
