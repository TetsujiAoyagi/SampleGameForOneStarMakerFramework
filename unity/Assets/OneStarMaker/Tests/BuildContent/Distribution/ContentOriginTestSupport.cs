#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>調停の表を同じように走らせる 4 種類の取得元。</summary>
    public enum OriginKind
    {
        /// <summary>製品の directory の取得元。</summary>
        Directory,
        /// <summary>directory でも HTTP でもない memory の取得元（file system を使わない、別の実装）。</summary>
        Memory,
        /// <summary>directory の取得元を別の型と別の id で包んだ物（型や id での分岐を検出する）。</summary>
        Wrapped,
        /// <summary>製品の HTTP の取得元（共有の loopback の server が同じ directory を配る。中身は request ごとに読む）。</summary>
        Http,
    }

    /// <summary>temp の取得元の root と cache root。取得元の中身は directory に書き、memory の取得元はその写しを持つ。</summary>
    internal sealed class OriginFixture : IDisposable
    {
        internal const string Set = "set";
        internal const string Target = "StandaloneWindows64-Player";
        internal const string UnityVersion = "6000.6.9f1";

        internal OriginFixture()
        {
            Root = Path.Combine(Path.GetTempPath(), "osm-org", Guid.NewGuid().ToString("N").Substring(0, 10));
            CacheRoot = Path.Combine(Root, "cache");
            System.IO.Directory.CreateDirectory(Root);
        }

        internal string Root { get; }
        internal string CacheRoot { get; }
        internal string OriginRoot(int index) => Path.Combine(Root, "origin" + index);

        public void Dispose()
        {
            LoopbackHttpServer.RemoveFixtureSites(Root);
            if (System.IO.Directory.Exists(Root)) System.IO.Directory.Delete(Root, true);
        }

        internal ContentCacheStore Store() => new(CacheRoot);

        internal ContentAcquisitionRequest Request(ContentPin? pin = null, long budget = 1024 * 1024) =>
            new(Set, Target, 2, budget, pin);

        /// <summary>revision の directory（<c>transport.json</c> と <c>content/payload.bin</c>）を root の直下に置き、manifest の digest を返す。</summary>
        internal static string Publish(string originRoot, string revision, string payload = "payload", string unityVersion = UnityVersion)
        {
            var directory = Path.Combine(originRoot, revision);
            System.IO.Directory.CreateDirectory(Path.Combine(directory, "content"));
            var bytes = Encoding.UTF8.GetBytes(payload);
            File.WriteAllBytes(Path.Combine(directory, "content", "payload.bin"), bytes);
            var manifest = ManifestBytes(revision, bytes, unityVersion);
            File.WriteAllBytes(Path.Combine(directory, "transport.json"), manifest);
            return ContentDeliveryFiles.Sha256(manifest);
        }

        internal static byte[] ManifestBytes(string revision, byte[] payload, string unityVersion = UnityVersion) =>
            Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = Set, revision = revision, target = Target,
                unityVersion = unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = ContentDeliveryFiles.Sha256(payload) } },
            }));

        /// <summary>root の head を、その revision の directory の <c>transport.json</c> に向ける（製品の形の規則で作る）。</summary>
        internal static void WriteHead(string originRoot, string revision)
        {
            var draft = ContentOriginHead.Create(File.ReadAllBytes(Path.Combine(originRoot, revision, "transport.json")), revision);
            var path = Path.Combine(originRoot, draft.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, draft.Bytes);
        }

        /// <summary>head の申告の digest だけを書き換える（到着点の同じ revision と違う digest を申告する取得元）。</summary>
        internal static void DeclareDigest(string originRoot, string digest)
        {
            var path = Path.Combine(originRoot, ContentOriginHead.RelativePath(Set, Target).Replace('/', Path.DirectorySeparatorChar));
            var head = JsonUtility.FromJson<ContentOriginHeadFile>(File.ReadAllText(path));
            head.manifestSha256 = digest;
            File.WriteAllText(path, JsonUtility.ToJson(head, true));
        }

        internal static IContentOrigin Create(OriginKind kind, string id, string originRoot) => kind switch
        {
            OriginKind.Directory => ContentOrigins.Directory(id, originRoot),
            OriginKind.Memory => MemoryOrigin.FromDirectory(id, originRoot),
            OriginKind.Http => ContentOrigins.Http(id, LoopbackHttpServer.Shared.Add(originRoot).BaseUri),
            _ => new WrappedOrigin("wrapped-" + id, ContentOrigins.Directory(id, originRoot)),
        };

        internal static ContentAcquisitionOrigin Accept(IContentOrigin origin) => new(origin, ContentOriginTrust.AcceptDeclared);

        /// <summary>cache の <c>installed/&lt;set&gt;/&lt;revision&gt;</c> の一覧。</summary>
        internal string[] Installed()
        {
            var installed = Path.Combine(CacheRoot, "installed");
            if (!System.IO.Directory.Exists(installed)) return Array.Empty<string>();
            return System.IO.Directory.GetDirectories(installed).SelectMany(System.IO.Directory.GetDirectories)
                .Select(x => Path.GetFileName(Path.GetDirectoryName(x)) + "/" + Path.GetFileName(x)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        internal string[] Staging()
        {
            var staging = Path.Combine(CacheRoot, "staging");
            return System.IO.Directory.Exists(staging) ? System.IO.Directory.GetDirectories(staging).OrderBy(x => x, StringComparer.Ordinal).ToArray() : Array.Empty<string>();
        }
    }

    /// <summary>
    /// memory の取得元。file system を使わず、相対 path → bytes の表から、directory の取得元と同じ配置の規約で答える
    /// （head の読みは製品の形の規則 <see cref="ContentOriginHead.Read"/>）。振る舞いの悪い取得元は override で作る。
    /// </summary>
    internal sealed class MemoryOrigin : IContentOrigin
    {
        private readonly Dictionary<string, byte[]> _files;

        internal MemoryOrigin(string id, Dictionary<string, byte[]> files)
        {
            Id = id;
            _files = files;
        }

        internal static MemoryOrigin FromDirectory(string id, string root)
        {
            var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            if (System.IO.Directory.Exists(root))
                foreach (var path in System.IO.Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                    files[Path.GetRelativePath(root, path).Replace('\\', '/')] = File.ReadAllBytes(path);
            return new MemoryOrigin(id, files);
        }

        public string Id { get; }
        internal Dictionary<string, byte[]> Files() => new(_files, StringComparer.Ordinal);
        internal int FindCalls { get; private set; }
        internal int OpenArtifactsCalls { get; private set; }
        internal int OpenReadCalls { get; set; }
        internal Func<ContentOriginQuery, CancellationToken, Task<ContentOriginAnswer>>? FindOverride { get; set; }
        /// <summary>(location 付きの相対 path, token) → stream。null を返せば既定の動き。</summary>
        internal Func<string, CancellationToken, Task<Stream>?>? OpenOverride { get; set; }
        internal Action? OnOpenArtifacts { get; set; }
        /// <summary>取得口の Dispose が投げる例外（null なら投げない）。</summary>
        internal Func<Exception>? DisposeThrows { get; set; }

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            FindCalls++;
            if (FindOverride != null) return FindOverride(query, cancellationToken);
            var headPath = ContentOriginHead.RelativePath(query.ContentSet, query.Target);
            ContentOriginHeadRead? head = _files.TryGetValue(headPath, out var bytes) ? ContentOriginHead.Read(bytes, query.ContentSet, query.Target) : null;
            if (query.Revision == null)
            {
                if (head == null || head.State == ContentOriginHeadState.None) return Task.FromResult(ContentOriginAnswer.NotFound("no head"));
                if (head.State != ContentOriginHeadState.Present) return Task.FromResult(ContentOriginAnswer.Unavailable(head.Reason));
                return Task.FromResult(ContentOriginAnswer.Found(new ContentOriginEntry(head.Head!.contentSet, head.Head.target, head.Head.revision,
                    head.Head.manifestSha256, head.Head.path, head.Form)));
            }
            if (head?.Head != null && head.Form == ContentRevisionForm.Whole && head.Head.revision == query.Revision)
                return Task.FromResult(ContentOriginAnswer.Found(new ContentOriginEntry(query.ContentSet, query.Target, query.Revision,
                    head.Head.manifestSha256, head.Head.path)));
            return Task.FromResult(_files.ContainsKey(query.Revision + "/transport.json")
                ? ContentOriginAnswer.Found(new ContentOriginEntry(query.ContentSet, query.Target, query.Revision, null, query.Revision))
                : ContentOriginAnswer.NotFound("no revision"));
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry)
        {
            OpenArtifactsCalls++;
            OnOpenArtifacts?.Invoke();
            return new Artifacts(this, entry.Location);
        }

        private sealed class Artifacts : IContentArtifactSource
        {
            private readonly MemoryOrigin _owner;
            private readonly string _location;
            internal Artifacts(MemoryOrigin owner, string location) { _owner = owner; _location = location; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                _owner.OpenReadCalls++;
                var path = _location + "/" + relativePath;
                var overridden = _owner.OpenOverride?.Invoke(path, cancellationToken);
                if (overridden != null) return overridden;
                if (!_owner._files.TryGetValue(path, out var bytes))
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "Missing in memory: " + path);
                return Task.FromResult<Stream>(new MemoryStream(bytes, false));
            }

            public void Dispose()
            {
                var error = _owner.DisposeThrows?.Invoke();
                if (error != null) throw error;
            }
        }
    }

    /// <summary>別の型と id で包んだ取得元。開いた回数を数える（到着点に在る時に bytes の取得口を開かないことの確認）。</summary>
    internal sealed class WrappedOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;
        internal WrappedOrigin(string id, IContentOrigin inner) { Id = id; _inner = inner; }

        public string Id { get; }
        internal int OpenArtifactsCalls { get; private set; }
        internal int OpenReadCalls { get; private set; }

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken) => _inner.FindAsync(query, cancellationToken);

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry)
        {
            OpenArtifactsCalls++;
            return new Counting(this, _inner.OpenArtifacts(entry));
        }

        private sealed class Counting : IContentArtifactSource
        {
            private readonly WrappedOrigin _owner;
            private readonly IContentArtifactSource _inner;
            internal Counting(WrappedOrigin owner, IContentArtifactSource inner) { _owner = owner; _inner = inner; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                _owner.OpenReadCalls++;
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }

    /// <summary>bytes を返す stream。指定の読み（0 始まりの回数）で、signal が来るまで待つ・例外を投げる。待ちは token を見ない（取消に応じない取得元）。</summary>
    internal sealed class ControlledStream : Stream
    {
        private readonly MemoryStream _inner;
        private int _reads;
        internal ControlledStream(byte[] bytes) => _inner = new MemoryStream(bytes, false);

        /// <summary>この回の読みの前に待つ（null なら待たない）。EOF の読みも 1 回に数える。</summary>
        internal Func<int, Task?>? BeforeRead { get; set; }
        internal int? ThrowAtRead { get; set; }
        internal bool Disposed { get; private set; }
        /// <summary>Dispose が投げる例外（null なら投げない）。</summary>
        internal Exception? ThrowOnDispose { get; set; }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            var index = _reads++;
            var gate = BeforeRead?.Invoke(index);
            if (gate != null) await gate;
            if (ThrowAtRead == index) throw new IOException("fixture read failure at " + index);
            return _inner.Read(buffer, offset, Math.Min(count, 7));
        }

        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
            if (disposing && ThrowOnDispose != null) throw ThrowOnDispose;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    /// <summary>HTTP の応答の fault（1 つの path に当てる）。止まりは test が完了させる task で解く（時間で待たない）。</summary>
    internal sealed class HttpFault
    {
        /// <summary>応答の head を送る前に、この task の完了まで止まる。</summary>
        internal Task? StallBeforeHeaders { get; set; }
        /// <summary>head を送らずに接続を閉じる。</summary>
        internal bool CloseBeforeHeaders { get; set; }
        internal int? Status { get; set; }
        internal string? Location { get; set; }
        /// <summary>200 を chunked で返す（Content-Length なし）。</summary>
        internal bool Chunked { get; set; }
        /// <summary>200 を Content-Length なしで返し、接続の終わりで body を終える。</summary>
        internal bool ConnectionDelimited { get; set; }
        /// <summary>この bytes を送った後に止まる（Content-Length は全体の大きさのまま）。</summary>
        internal int? StallAfterBytes { get; set; }
        internal Task? StallRelease { get; set; }
        /// <summary>この bytes を送った後に接続を閉じる（Content-Length は全体の大きさのまま）。</summary>
        internal int? CloseAfterBytes { get; set; }
        internal int? FlipByteAt { get; set; }
        /// <summary>body を chunk に分けて送る。各 chunk の前に呼ぶ（引数は chunk の番号。返る task の完了まで待つ）。</summary>
        internal Func<int, Task>? BeforeChunk { get; set; }
        internal int Chunks { get; set; } = 1;
    }

    /// <summary>
    /// test の間で共有する loopback の HTTP/1.1 server。keep-alive で応答し、fault または site の解除を検出した時に接続を閉じる。
    /// <c>/&lt;key&gt;/&lt;relative&gt;</c> を、登録した directory の file として返す（無ければ 404）。request ごとに fault の関数を見る。
    /// 接続の記録: 各接続で応答した path と、client の側が接続を閉じたこと（server が読んで EOF を見た）を残す。
    /// </summary>
    internal sealed class LoopbackHttpServer
    {
        private static LoopbackHttpServer? s_shared;
        private static readonly object s_sharedGate = new();

        private readonly TcpListener _listener;
        private readonly ConcurrentDictionary<string, Site> _sites = new(StringComparer.Ordinal);
        private int _connections;

        internal sealed class Site
        {
            private Func<string, HttpFault?>? _fault;
            private Action<string>? _onRequest;
            private Action<string[]>? _onClientClosed;

            internal Site(string key, string root, Uri baseUri) { Key = key; Root = root; BaseUri = baseUri; }
            internal string Key { get; }
            internal string Root { get; }
            internal Uri BaseUri { get; }
            internal object Gate { get; } = new();
            internal bool Removed { get; set; }
            internal Func<string, HttpFault?>? Fault
            {
                get { lock (Gate) return _fault; }
                set { lock (Gate) _fault = value; }
            }
            /// <summary>応答した request の相対 path（到着の順）。</summary>
            internal ConcurrentQueue<string> Requests { get; } = new();
            /// <summary>client の側が閉じた接続ごとの、その接続で応答した相対 path の列。</summary>
            internal ConcurrentQueue<string[]> ClientClosed { get; } = new();
            internal ConcurrentQueue<string[]> ServerClosed { get; } = new();
            /// <summary>request が届いた時（応答の前）に呼ぶ。</summary>
            internal Action<string>? OnRequest
            {
                get { lock (Gate) return _onRequest; }
                set { lock (Gate) _onRequest = value; }
            }
            internal Action<string[]>? OnClientClosed
            {
                get { lock (Gate) return _onClientClosed; }
                set { lock (Gate) _onClientClosed = value; }
            }

            internal void RequireRegistration()
            {
                if (Removed) throw new ObjectDisposedException(nameof(Site));
            }

            // site の解除と同期処理の開始を直列化する。返った Task はロックの外で待つ。
            internal T StartWhileRegistered<T>(Func<T> start)
            {
                lock (Gate)
                {
                    RequireRegistration();
                    return start();
                }
            }
        }

        private LoopbackHttpServer()
        {
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _ = Task.Run(AcceptLoop);
        }

        internal int Port { get; }

        internal static LoopbackHttpServer Shared
        {
            get
            {
                lock (s_sharedGate) return s_shared ??= new LoopbackHttpServer();
            }
        }

        /// <summary>directory を配る site を足す。site は test の間だけ使い、<see cref="Remove"/> で外す。</summary>
        internal Site Add(string root)
        {
            var key = Guid.NewGuid().ToString("N").Substring(0, 12);
            var site = new Site(key, root, new Uri("http://127.0.0.1:" + Port + "/" + key + "/"));
            _sites[key] = site;
            return site;
        }

        internal void Remove(Site site)
        {
            lock (site.Gate)
            {
                site.Removed = true;
                _sites.TryRemove(site.Key, out _);
            }
        }

        internal static void RemoveFixtureSites(string root)
        {
            LoopbackHttpServer? server;
            lock (s_sharedGate) server = s_shared;
            if (server == null) return;
            foreach (var site in server._sites.Values)
                if (string.Equals(Path.GetDirectoryName(site.Root), root, StringComparison.Ordinal))
                    server.Remove(site);
        }

        /// <summary>閉じた port の URL（接続できない）。</summary>
        internal static Uri ClosedPortUri()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return new Uri("http://127.0.0.1:" + port + "/closed/");
        }

        private async Task AcceptLoop()
        {
            while (true)
            {
                TcpClient client;
                try { client = await _listener.AcceptTcpClientAsync(); }
                catch (Exception) { return; }
                _ = Serve(client, Interlocked.Increment(ref _connections));
            }
        }

        private async Task Serve(TcpClient client, int connection)
        {
            var served = new List<string>();
            Site? lastSite = null;
            var closedByServer = false;
            try
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    while (true)
                    {
                        if (lastSite != null)
                            lock (lastSite.Gate) lastSite.RequireRegistration();
                        var request = await ReadHeaders(stream);
                        if (request == null) break;
                        var path = request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal)).Split(' ')[1];
                        var segments = path.TrimStart('/').Split(new[] { '/' }, 2);
                        if (!_sites.TryGetValue(segments[0], out var site))
                        {
                            await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\n\r\n", lastSite);
                            continue;
                        }
                        lastSite = site;
                        var relative = segments.Length > 1 ? Uri.UnescapeDataString(segments[1]) : string.Empty;
                        var fault = site.StartWhileRegistered(() =>
                        {
                            served.Add(relative);
                            site.Requests.Enqueue(relative);
                            site.OnRequest?.Invoke(relative);
                            site.RequireRegistration();
                            return site.Fault?.Invoke(relative);
                        });
                        if (!await Respond(stream, site, relative, fault))
                        {
                            closedByServer = true;
                            break;
                        }
                    }
                }
            }
            catch (Exception)
            {
                closedByServer = true;
            }
            if (lastSite == null) return;
            lock (lastSite.Gate)
            {
                if (lastSite.Removed) return;
                var list = served.ToArray();
                if (closedByServer) lastSite.ServerClosed.Enqueue(list);
                else
                {
                    lastSite.ClientClosed.Enqueue(list);
                    lastSite.OnClientClosed?.Invoke(list);
                }
            }
        }

        // false を返したら server が接続を閉じる（fault）。
        private static async Task<bool> Respond(NetworkStream stream, Site site, string relative, HttpFault? fault)
        {
            if (fault?.StallBeforeHeaders != null) await fault.StallBeforeHeaders;
            lock (site.Gate) site.RequireRegistration();
            if (fault?.CloseBeforeHeaders == true) return false;
            if (fault?.Status != null && fault.Status != 200)
            {
                var location = fault.Location != null ? "Location: " + fault.Location + "\r\n" : string.Empty;
                await Write(stream, "HTTP/1.1 " + fault.Status + " Fault\r\n" + location + "Content-Length: 0\r\n\r\n", site);
                return true;
            }
            var path = Path.Combine(site.Root, relative.Replace('/', Path.DirectorySeparatorChar));
            var body = site.StartWhileRegistered(() => relative.Length == 0 || !File.Exists(path) ? null : File.ReadAllBytes(path));
            if (body == null)
            {
                await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\n\r\n", site);
                return true;
            }
            if (fault?.FlipByteAt is int flip && flip < body.Length) body[flip] ^= 0xFF;
            if (fault?.Chunked == true)
            {
                await Write(stream, "HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\n\r\n", site);
                await Write(stream, body.Length.ToString("x") + "\r\n", site);
                await site.StartWhileRegistered(() => stream.WriteAsync(body, 0, body.Length));
                await Write(stream, "\r\n0\r\n\r\n", site);
                return true;
            }
            if (fault?.ConnectionDelimited == true)
            {
                await Write(stream, "HTTP/1.1 200 OK\r\nConnection: close\r\n\r\n", site);
                await site.StartWhileRegistered(() => stream.WriteAsync(body, 0, body.Length));
                return false;
            }
            await Write(stream, "HTTP/1.1 200 OK\r\nContent-Length: " + body.Length + "\r\n\r\n", site);
            var limit = fault?.CloseAfterBytes ?? fault?.StallAfterBytes ?? body.Length;
            limit = Math.Min(limit, body.Length);
            var chunks = Math.Max(1, fault?.Chunks ?? 1);
            var size = (limit + chunks - 1) / Math.Max(1, chunks);
            var sent = 0;
            for (var index = 0; sent < limit || (index == 0 && limit == 0); index++)
            {
                var beforeChunk = site.StartWhileRegistered(() => fault?.BeforeChunk?.Invoke(index));
                if (beforeChunk != null) await beforeChunk;
                var count = Math.Min(Math.Max(size, 1), limit - sent);
                if (count > 0) await site.StartWhileRegistered(() => stream.WriteAsync(body, sent, count));
                await site.StartWhileRegistered(() => stream.FlushAsync());
                sent += count;
                if (limit == 0) break;
            }
            if (fault?.CloseAfterBytes != null) return false;
            if (fault?.StallAfterBytes != null)
            {
                if (fault.StallRelease != null) await fault.StallRelease;
                if (sent < body.Length) await site.StartWhileRegistered(() => stream.WriteAsync(body, sent, body.Length - sent));
            }
            return true;
        }

        private static async Task<string?> ReadHeaders(Stream stream)
        {
            using var buffer = new MemoryStream();
            var value = new byte[1];
            while (buffer.Length < 16 * 1024)
            {
                var read = await stream.ReadAsync(value, 0, 1);
                if (read == 0) return null;
                buffer.WriteByte(value[0]);
                if (buffer.Length >= 4)
                {
                    var bytes = buffer.GetBuffer();
                    var end = buffer.Length;
                    if (bytes[end - 4] == '\r' && bytes[end - 3] == '\n' && bytes[end - 2] == '\r' && bytes[end - 1] == '\n')
                        return Encoding.ASCII.GetString(bytes, 0, (int)end);
                }
            }
            throw new InvalidDataException("HTTP request headers exceeded the fixture limit.");
        }

        private static async Task Write(Stream stream, string value, Site? site)
        {
            var bytes = Encoding.ASCII.GetBytes(value);
            await (site == null ? stream.WriteAsync(bytes, 0, bytes.Length)
                : site.StartWhileRegistered(() => stream.WriteAsync(bytes, 0, bytes.Length)));
            await (site == null ? stream.FlushAsync() : site.StartWhileRegistered(() => stream.FlushAsync()));
        }
    }

    /// <summary>
    /// 手で進める時計（HTTP の取得口の期限の待ちに渡す）。各待ちは自分が始まった時刻から測る。test は「待ちが始まった」ことを signal で知ってから進める。
    /// 記録（<see cref="Log"/>）は待ちの開始・解除・満了と、時計を進めた量を順に残す。
    /// </summary>
    internal sealed class ManualClock
    {
        private readonly object _gate = new();
        private readonly List<Pending> _pending = new();
        private TaskCompletionSource<bool> _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TimeSpan _now;
        private int _index;

        private sealed class Pending
        {
            internal int Index;
            internal TimeSpan Due;
            internal TaskCompletionSource<bool> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        internal ConcurrentQueue<string> Log { get; } = new();
        internal TimeSpan Now { get { lock (_gate) return _now; } }

        internal Task Wait(TimeSpan delay, CancellationToken token)
        {
            Pending pending;
            lock (_gate)
            {
                pending = new Pending { Index = ++_index, Due = _now + delay };
                _pending.Add(pending);
                Log.Enqueue("wait-start#" + pending.Index + " " + delay.TotalMilliseconds + "ms at " + _now.TotalMilliseconds);
                Signal();
            }
            token.Register(() =>
            {
                lock (_gate)
                {
                    if (!_pending.Remove(pending)) return;
                    Log.Enqueue("wait-cancel#" + pending.Index);
                    Signal();
                }
                pending.Completion.TrySetCanceled();
            });
            return pending.Completion.Task;
        }

        internal void Advance(TimeSpan delta)
        {
            var due = new List<Pending>();
            lock (_gate)
            {
                _now += delta;
                Log.Enqueue("advance " + delta.TotalMilliseconds + "ms to " + _now.TotalMilliseconds);
                foreach (var pending in _pending.ToArray())
                    if (pending.Due <= _now)
                    {
                        _pending.Remove(pending);
                        Log.Enqueue("wait-due#" + pending.Index);
                        due.Add(pending);
                    }
                Signal();
            }
            foreach (var pending in due) pending.Completion.TrySetResult(true);
        }

        /// <summary>番号が <paramref name="after"/> より大きい待ちが 1 つだけ pending になるまで待ち、その番号を返す。</summary>
        internal async Task<int> PendingAfter(int after)
        {
            while (true)
            {
                Task changed;
                lock (_gate)
                {
                    var candidates = _pending.Where(x => x.Index > after).ToArray();
                    if (candidates.Length == 1) return candidates[0].Index;
                    changed = _changed.Task;
                }
                await changed;
            }
        }

        private void Signal()
        {
            var previous = _changed;
            _changed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            previous.TrySetResult(true);
        }
    }

    /// <summary>
    /// 呼ばれた thread を signal で塞ぐ取得元（契約違反の取得元）。どの呼び出しを塞ぐかを選び、塞いだことを知らせ、test が解く。
    /// 塞ぎは token を見ない。中身は memory の取得元の写し。
    /// </summary>
    internal sealed class BlockingOrigin : IContentOrigin
    {
        internal enum Call { Find, OpenArtifacts, OpenRead, Read, StreamDispose, SourceDispose, TokenCallback }

        private readonly MemoryOrigin _inner;
        internal BlockingOrigin(MemoryOrigin inner) { _inner = inner; Id = inner.Id; }

        public string Id { get; }
        internal Call? BlockAt { get; set; }
        /// <summary>塞ぐ対象の相対 path（OpenRead・Read・StreamDispose）。null ならどの path でも。</summary>
        internal string? BlockPath { get; set; }
        /// <summary>塞ぐ読みの番号（0 始まり。Read のとき。EOF の読みも数える）。</summary>
        internal int BlockReadIndex { get; set; }
        /// <summary>TokenCallback のとき、callback が塞がずに投げる。</summary>
        internal bool CallbackThrows { get; set; }
        internal TaskCompletionSource<bool> Blocked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal ManualResetEventSlim Release { get; } = new(false);
        internal TaskCompletionSource<bool> LateCallReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>取得口の Dispose が終わった時（内側の破棄の後）。</summary>
        internal TaskCompletionSource<bool> SourceDisposed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>塞いだ thread の上で、塞ぐ直前に呼ぶ（その thread から取消を送る case に使う）。</summary>
        internal Action? OnBlocked { get; set; }
        /// <summary>呼び出しの記録（順と thread）。</summary>
        internal ConcurrentQueue<string> Calls { get; } = new();
        internal ConcurrentQueue<int> Threads { get; } = new();
        private int _blockedOnce;

        private bool ShouldBlock(Call call, string? path = null)
            => BlockAt == call && (BlockPath == null || path == null || path == BlockPath) && Interlocked.Exchange(ref _blockedOnce, 1) == 0;

        private void BlockHere()
        {
            OnBlocked?.Invoke();
            Blocked.TrySetResult(true);
            Release.Wait();
            LateCallReturned.TrySetResult(true);
        }

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            Calls.Enqueue("find");
            Threads.Enqueue(Thread.CurrentThread.ManagedThreadId);
            if (ShouldBlock(Call.Find)) BlockHere();
            return _inner.FindAsync(query, cancellationToken);
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry)
        {
            Calls.Enqueue("open-artifacts");
            if (ShouldBlock(Call.OpenArtifacts)) BlockHere();
            return new Source(this, _inner.OpenArtifacts(entry));
        }

        private sealed class Source : IContentArtifactSource
        {
            private readonly BlockingOrigin _owner;
            private readonly IContentArtifactSource _inner;
            internal Source(BlockingOrigin owner, IContentArtifactSource inner) { _owner = owner; _inner = inner; }

            public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                _owner.Calls.Enqueue("open " + relativePath);
                if (_owner.ShouldBlock(Call.OpenRead, relativePath)) _owner.BlockHere();
                if (_owner.BlockAt == Call.TokenCallback && relativePath.StartsWith("content/", StringComparison.Ordinal)
                    && Interlocked.Exchange(ref _owner._blockedOnce, 1) == 0)
                {
                    cancellationToken.Register(() =>
                    {
                        _owner.Calls.Enqueue("token-callback");
                        if (_owner.CallbackThrows) throw new InvalidOperationException("callback failure (fixture)");
                        _owner.BlockHere();
                    });
                    _owner.Blocked.TrySetResult(true);
                }
                var inner = await _inner.OpenReadAsync(relativePath, cancellationToken);
                return new BlockingStream(_owner, inner, relativePath);
            }

            public void Dispose()
            {
                _owner.Calls.Enqueue("source-dispose");
                if (_owner.ShouldBlock(Call.SourceDispose)) _owner.BlockHere();
                _inner.Dispose();
                _owner.Calls.Enqueue("source-disposed");
                _owner.SourceDisposed.TrySetResult(true);
            }
        }

        private sealed class BlockingStream : Stream
        {
            private readonly BlockingOrigin _owner;
            private readonly Stream _inner;
            private readonly string _path;
            private int _reads;
            internal BlockingStream(BlockingOrigin owner, Stream inner, string path) { _owner = owner; _inner = inner; _path = path; }

            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                var index = _reads++;
                if (_owner.BlockAt == Call.Read && (_owner.BlockPath == null || _owner.BlockPath == _path) && index == _owner.BlockReadIndex
                    && Interlocked.Exchange(ref _owner._blockedOnce, 1) == 0)
                    _owner.BlockHere();
                if (_owner.BlockAt == Call.TokenCallback && _path.StartsWith("content/", StringComparison.Ordinal) && index == 0)
                {
                    // 読みの途中で止まる（token を見て、取消で callback が走る）。
                    var stalled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    using (cancellationToken.Register(() => stalled.TrySetCanceled()))
                        await stalled.Task;
                }
                return await _inner.ReadAsync(buffer, offset, count, cancellationToken);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _owner.Calls.Enqueue("stream-dispose " + _path);
                    if (_owner.ShouldBlock(Call.StreamDispose, _path)) _owner.BlockHere();
                    _inner.Dispose();
                    _owner.Calls.Enqueue("stream-disposed " + _path);
                }
                base.Dispose(disposing);
            }

            public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
