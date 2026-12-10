#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using F = OneStarMaker.Tests.BuildContent.Distribution.ContentCacheFixture;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// content の検証の hash の口（HANDOFF S4-3c-4 の AC1・AC2・AC3 (a)(d)）。基準の値は外部の値（FIPS 180-2 の空の入力と "abc"）と、
    /// 同じ入力の <see cref="SHA256Managed"/>（製品の口を通らない実装）。失敗は製品の native の呼び出しの層で注入する（<see cref="NativeFaults"/>）。
    /// 差し替えと実装の選択は test ごとに元へ戻す（<see cref="ContentSha256.OverrideNativeForTests"/> の破棄）。
    /// </summary>
    public sealed class ContentSha256Tests
    {
        private const string EmptyDigest = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
        private const string AbcDigest = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
        private const int Chunk = ContentSha256.ChunkBytes;

        private string _dir = "";
        private F? _f;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "osm-sha", Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            _f?.Dispose();
            _f = null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        internal static string Managed(byte[] bytes)
        {
            using var hash = new SHA256Managed();
            return string.Concat(hash.ComputeHash(bytes).Select(x => x.ToString("x2")));
        }

        internal static byte[] Random(int length, int seed)
        {
            var bytes = new byte[length];
            new System.Random(seed).NextBytes(bytes);
            return bytes;
        }

        /// <summary>native の経路は Windows の Editor だけに在る（Player と他の platform は managed のまま）。</summary>
        internal static ContentSha256NativeCalls RequireNative()
        {
            var calls = ContentSha256.DefaultNativeCalls;
            if (calls == null) Assert.Ignore("The native SHA-256 exists only in the Windows Editor.");
            return calls!;
        }

        private static IEnumerable<int> BoundarySizes() => new[] { 0, 3, Chunk - 1, Chunk, Chunk + 1, 3 * 1024 * 1024 };

        private static byte[] Input(int size) => size == 3 ? Encoding.ASCII.GetBytes("abc") : Random(size, size);

        // ─── AC1 ───

        [Test]
        public void Bytes_MatchManagedForKnownInputs([ValueSource(nameof(BoundarySizes))] int size)
        {
            using var scope = ContentSha256.OverrideNativeForTests(ContentSha256.DefaultNativeCalls);
            var input = Input(size);
            var digest = ContentSha256.Bytes(input);
            Assert.That(digest, Is.EqualTo(Managed(input)));
            Assert.That(ContentDeliveryFiles.Sha256(input), Is.EqualTo(digest));
            if (size == 0) Assert.That(digest, Is.EqualTo(EmptyDigest));
            if (size == 3) Assert.That(digest, Is.EqualTo(AbcDigest));
        }

        [Test]
        public void File_MatchesManagedAcrossBufferBoundaries([ValueSource(nameof(BoundarySizes))] int size)
        {
            using var scope = ContentSha256.OverrideNativeForTests(ContentSha256.DefaultNativeCalls);
            var input = Input(size);
            var path = Path.Combine(_dir, "f" + size + ".bin");
            File.WriteAllBytes(path, input);
            var (digest, length) = ContentSha256.File(path);
            Assert.That(digest, Is.EqualTo(Managed(input)));
            Assert.That(length, Is.EqualTo(input.LongLength), "読んだ bytes の数");
            Assert.That(ContentDeliveryFiles.Sha256(path), Is.EqualTo(digest));
        }

        [Test]
        public void Incremental_MatchesOneShot()
        {
            using var scope = ContentSha256.OverrideNativeForTests(ContentSha256.DefaultNativeCalls);
            var input = Random(3 * 1024 * 1024 + 17, 7);
            using var hash = ContentSha256.CreateIncremental();
            var parts = new[] { 1, 7, Chunk - 9, Chunk + 3, 4096 };
            var offset = 0;
            for (var i = 0; offset < input.Length; i++)
            {
                var count = Math.Min(parts[i % parts.Length], input.Length - offset);
                hash.Append(input, offset, count);
                offset += count;
            }
            Assert.That(hash.Finish(), Is.EqualTo(Managed(input)));
        }

        [Test]
        public void Incremental_ResetsBetweenFiles()
        {
            using var scope = ContentSha256.OverrideNativeForTests(ContentSha256.DefaultNativeCalls);
            var first = Random(Chunk + 5, 1);
            var second = Encoding.ASCII.GetBytes("abc");
            using var hash = ContentSha256.CreateIncremental();
            hash.Append(first, 0, first.Length);
            Assert.That(hash.Finish(), Is.EqualTo(Managed(first)));
            hash.Append(second, 0, 1);
            hash.Append(second, 1, 2);
            Assert.That(hash.Finish(), Is.EqualTo(AbcDigest), "前の file の bytes が混ざらない");
            Assert.That(hash.Finish(), Is.EqualTo(EmptyDigest), "終えた後は空の状態");
        }

        [Test]
        public async Task ConcurrentHashes_MatchManaged()
        {
            using var scope = ContentSha256.OverrideNativeForTests(ContentSha256.DefaultNativeCalls);
            var inputs = Enumerable.Range(0, 8).Select(i => Random(Chunk + 1000 * (i + 1), 100 + i)).ToArray();
            var expected = inputs.Select(Managed).ToArray();
            var paths = inputs.Select((x, i) => { var p = Path.Combine(_dir, "c" + i + ".bin"); File.WriteAllBytes(p, x); return p; }).ToArray();
            using var start = new ManualResetEventSlim(false);
            var workers = Enumerable.Range(0, 8).Select(i => Task.Run(() =>
            {
                start.Wait();
                var wrong = new List<string>();
                for (var round = 0; round < 4; round++)
                {
                    if (ContentSha256.Bytes(inputs[i]) != expected[i]) wrong.Add(i + ":bytes");
                    if (ContentSha256.File(paths[i]).Digest != expected[i]) wrong.Add(i + ":file");
                    using var hash = ContentSha256.CreateIncremental();
                    hash.Append(inputs[i], 0, 1000);
                    hash.Append(inputs[i], 1000, inputs[i].Length - 1000);
                    if (hash.Finish() != expected[i]) wrong.Add(i + ":incremental");
                }
                return wrong;
            })).ToArray();
            start.Set();
            var results = await Task.WhenAll(workers);
            Assert.That(results.SelectMany(x => x), Is.Empty);
        }

        [Test]
        public void WindowsEditor_SelectsNative()
        {
            var native = RequireNative();
            using var scope = ContentSha256.OverrideNativeForTests(native);
            Assert.That(ContentSha256.Selected, Is.EqualTo(ContentSha256Implementation.Unselected));
            ContentSha256.Bytes(new byte[] { 1 });
            Assert.That(ContentSha256.Selected, Is.EqualTo(ContentSha256Implementation.Native));
        }

        [TestCase(typeof(DllNotFoundException))]
        [TestCase(typeof(EntryPointNotFoundException))]
        public void MissingNativeLibrary_FallsBackToManaged(Type missing)
        {
            var calls = new ContentSha256NativeCalls(
                (ContentSha256Entry _, out IntPtr hash) => { hash = IntPtr.Zero; throw (Exception)Activator.CreateInstance(missing, "fixture: bcrypt.dll is missing")!; },
                (_, _, _, _) => throw new InvalidOperationException("never called"),
                (_, _) => throw new InvalidOperationException("never called"),
                _ => 0);
            using var scope = ContentSha256.OverrideNativeForTests(calls);
            var input = Random(Chunk + 1, 3);
            Assert.That(ContentSha256.Bytes(input), Is.EqualTo(Managed(input)));
            Assert.That(ContentSha256.Selected, Is.EqualTo(ContentSha256Implementation.Managed));
            using var hash = ContentSha256.CreateIncremental();
            hash.Append(input, 0, input.Length);
            Assert.That(hash.Finish(), Is.EqualTo(Managed(input)), "選んだ後も managed で計算する");
        }

        // ─── AC3 (a) ───

        [Test]
        public void NativeFailure_ThrowsInsteadOfReturning([Values("create", "append", "finish", "missingAfterSelection")] string stage,
            [Values("bytes", "file")] string entry)
        {
            var faults = new NativeFaults(RequireNative());
            var path = Path.Combine(_dir, "abc.bin");
            File.WriteAllText(path, "abc");
            using var scope = ContentSha256.OverrideNativeForTests(faults.Calls);
            if (stage == "missingAfterSelection")
            {
                Assert.That(ContentSha256.Bytes(new byte[] { 1 }), Is.EqualTo(Managed(new byte[] { 1 })));
                Assert.That(ContentSha256.Selected, Is.EqualTo(ContentSha256Implementation.Native), "前提: native を選んだ");
                faults.ThrowOnCreate = _ => new DllNotFoundException("fixture: bcrypt.dll vanished");
            }
            else faults.Fail(stage, _ => true);

            Assert.Throws<ContentHashUnavailableException>(() =>
            {
                if (entry == "bytes") ContentDeliveryFiles.Sha256(Encoding.ASCII.GetBytes("abc"));
                else ContentDeliveryFiles.Sha256(path);
            });
            Assert.That(faults.Failures, Is.GreaterThan(0), "前提: 注入が効いた");
        }

        // ─── AC2 ───

        [TestCase("last")]
        [TestCase("afterTheFirstBuffer")]
        public async Task ChangedByteAfterTheFirstBuffer_FailsVerification(string where)
        {
            _f = new F();
            var payload = Random(2 * Chunk + 5, 11);
            _f.PublishFiles("rbig", new[] { ("payload.bin", payload) });
            var acquired = await _f.AcquireAsync("rbig", 64L * 1024 * 1024);
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            Assert.DoesNotThrow(() => _f.VerifyEntry("rbig"), "1 回目は通る");

            var file = _f.Payload("rbig");
            var written = File.GetLastWriteTimeUtc(file);
            var offset = where == "last" ? payload.Length - 1 : Chunk;
            using (var stream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite))
            {
                stream.Position = offset;
                var value = (byte)stream.ReadByte();
                stream.Position = offset;
                stream.WriteByte((byte)(value ^ 0x5a));
            }
            File.SetLastWriteTimeUtc(file, written);
            Assert.That((new FileInfo(file).Length, File.GetLastWriteTimeUtc(file)), Is.EqualTo((payload.LongLength, written)), "前提: size と更新時刻は元のまま");

            var error = Assert.Throws<ContentDeliveryException>(() => _f.VerifyEntry("rbig"));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
        }

        [Test]
        public async Task DeclaredSizeDiffers_FailsVerification()
        {
            _f = new F();
            await _f.InstallAsync(F.Healthy);
            var transport = Path.Combine(_f.Entry(F.Healthy), "transport.json");
            var manifest = JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(transport));
            manifest.files[0].size += 1;
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            File.WriteAllBytes(transport, bytes);
            var digest = Managed(bytes);
            _f.RewriteReceipt(F.Healthy, x => x.manifestSha256 = digest);
            Assert.That(manifest.files[0].sha256, Is.EqualTo(Managed(File.ReadAllBytes(_f.Payload(F.Healthy)))), "前提: digest は正しい");

            var error = Assert.Throws<ContentDeliveryException>(() => _f.VerifyEntry(F.Healthy, digest));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
        }

        // ─── AC3 (d) ───

        private (ContentOriginGuard Guard, CloseOrderOrigin Origin) GuardOver(string root, CancellationToken caller)
        {
            var origin = new CloseOrderOrigin(ContentOrigins.Directory("dir", root));
            var transport = File.ReadAllBytes(Path.Combine(root, "r1", "transport.json"));
            var payload = File.ReadAllBytes(Path.Combine(root, "r1", "content", "payload.bin"));
            var guard = new ContentOriginGuard(origin, new ContentOriginEntry(OriginFixture.Set, OriginFixture.Target, "r1", null, "r1"),
                Managed(transport), null, caller: caller);
            guard.SetExpectedFiles(new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = Managed(payload) } });
            return (guard, origin);
        }

        [Test]
        public async Task GuardHashFailure_ClosesStreamAndSourceOnce([Values("create", "append", "finish")] string stage)
        {
            var faults = new NativeFaults(RequireNative());
            var root = Path.Combine(_dir, "origin");
            OriginFixture.Publish(root, "r1", new string('g', 5000));
            // 閉じない実装で test が止まり続けないための上限（成功の経路では待たない）。鳴ったら下の assert が落ちる。
            using var safety = new CancellationTokenSource();
            safety.CancelAfter(TimeSpan.FromSeconds(60));
            var (guard, origin) = GuardOver(root, safety.Token);
            Exception? failure = null;
            using (ContentSha256.OverrideNativeForTests(faults.Calls))
            {
                faults.Fail(stage, x => x == ContentSha256Entry.Incremental);
                try
                {
                    using var stream = await guard.OpenReadAsync("content/payload.bin", CancellationToken.None);
                    var buffer = new byte[1024];
                    while (await stream.ReadAsync(buffer, 0, buffer.Length, CancellationToken.None) > 0) { }
                }
                catch (Exception ex) { failure = ex; }
                guard.Dispose();
            }

            Assert.That(failure, Is.InstanceOf<ContentHashUnavailableException>(), failure?.ToString());
            Assert.That(safety.IsCancellationRequested, Is.False, "取消なしで閉じ終えた");
            Assert.That(origin.Events, Is.EqualTo(stage == "create"
                ? new[] { "source-open", "source-close" }
                : new[] { "source-open", "stream-open:content/payload.bin", "stream-close:content/payload.bin", "source-close" }));
            Assert.That(guard.DeliveredMismatch, Is.False, "取得元の bytes の不一致として記録しない");
            Assert.That(guard.SourceFailureObserved, Is.False, "取得元の失敗として記録しない");
        }

        [Test]
        public async Task Guard_UsesTheNativeIncrementalHash()
        {
            var faults = new NativeFaults(RequireNative());
            var root = Path.Combine(_dir, "origin");
            OriginFixture.Publish(root, "r1", new string('g', 5000));
            var (guard, _) = GuardOver(root, CancellationToken.None);
            using (ContentSha256.OverrideNativeForTests(faults.Calls))
            using (guard)
            {
                using var stream = await guard.OpenReadAsync("content/payload.bin", CancellationToken.None);
                var buffer = new byte[1024];
                while (await stream.ReadAsync(buffer, 0, buffer.Length, CancellationToken.None) > 0) { }
            }
            Assert.That(guard.DeliveredMismatch, Is.False);
            Assert.That(faults.Count("data", ContentSha256Entry.Incremental), Is.GreaterThan(0));
            Assert.That(faults.Count("finish", ContentSha256Entry.Incremental), Is.EqualTo(1));
        }
    }

    /// <summary>
    /// 製品の native の呼び出しを包む test の差し替え: 呼び出しを数え、選んだ口（bytes・file・増分）と段（作成・追加・完了）で失敗の状態を返す。
    /// 失敗の時は本物を呼ばない（完了の失敗では出力の buffer は 0 のまま）。
    /// </summary>
    internal sealed class NativeFaults
    {
        internal const int StatusUnsuccessful = unchecked((int)0xC0000001);
        private readonly ContentSha256NativeCalls _real;
        private readonly object _gate = new();
        private readonly Dictionary<IntPtr, ContentSha256Entry> _entries = new();
        private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
        private Func<ContentSha256Entry, bool> _create = _ => false, _data = _ => false, _finish = _ => false;
        private int _failures;

        internal NativeFaults(ContentSha256NativeCalls real)
        {
            _real = real;
            Calls = new ContentSha256NativeCalls(Create, Data, Finish, Destroy);
        }

        internal ContentSha256NativeCalls Calls { get; }
        internal Func<ContentSha256Entry, Exception?>? ThrowOnCreate { get; set; }
        /// <summary>この口の失敗を返した回数（失敗が N 回目以降だけ、の代わりに test は <see cref="Fail"/> の述語に数えを入れる）。</summary>
        internal int Failures { get { lock (_gate) return _failures; } }
        /// <summary>失敗の注入の直前に呼ぶ（他の通知との順を test が記録する）。</summary>
        internal Action<string>? BeforeFailure { get; set; }

        internal void Fail(string stage, Func<ContentSha256Entry, bool> entries)
        {
            switch (stage)
            {
                case "create": _create = entries; break;
                case "append": _data = entries; break;
                case "finish": _finish = entries; break;
                default: throw new ArgumentOutOfRangeException(nameof(stage));
            }
        }

        internal int Count(string call, ContentSha256Entry entry)
        {
            lock (_gate) return _counts.TryGetValue(call + ":" + entry, out var value) ? value : 0;
        }

        private void Note(string call, ContentSha256Entry entry)
        {
            lock (_gate) _counts[call + ":" + entry] = Count(call, entry) + 1;
        }

        private ContentSha256Entry EntryOf(IntPtr hash)
        {
            lock (_gate) return _entries.TryGetValue(hash, out var entry) ? entry : ContentSha256Entry.Bytes;
        }

        private int Failure(string what)
        {
            BeforeFailure?.Invoke(what);
            lock (_gate) _failures++;
            return StatusUnsuccessful;
        }

        private int Create(ContentSha256Entry entry, out IntPtr hash)
        {
            Note("create", entry);
            var error = ThrowOnCreate?.Invoke(entry);
            if (error != null)
            {
                Failure("create-throws:" + entry);
                throw error;
            }
            if (_create(entry)) { hash = IntPtr.Zero; return Failure("create:" + entry); }
            var status = _real.CreateHash(entry, out hash);
            if (status >= 0) lock (_gate) _entries[hash] = entry;
            return status;
        }

        private int Data(IntPtr hash, byte[] input, int offset, int count)
        {
            var entry = EntryOf(hash);
            Note("data", entry);
            return _data(entry) ? Failure("data:" + entry) : _real.HashData(hash, input, offset, count);
        }

        private int Finish(IntPtr hash, byte[] output)
        {
            var entry = EntryOf(hash);
            Note("finish", entry);
            return _finish(entry) ? Failure("finish:" + entry) : _real.FinishHash(hash, output);
        }

        private int Destroy(IntPtr hash)
        {
            lock (_gate) _entries.Remove(hash);
            return _real.DestroyHash(hash);
        }
    }

    /// <summary>取得口と stream の open・close を順に記録する取得元（中身は包んだ取得元が返す）。</summary>
    internal sealed class CloseOrderOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;
        private readonly List<string> _events = new();

        internal CloseOrderOrigin(IContentOrigin inner) => _inner = inner;

        public string Id => _inner.Id;
        internal string[] Events { get { lock (_events) return _events.ToArray(); } }
        private void Add(string value) { lock (_events) _events.Add(value); }

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken) => _inner.FindAsync(query, cancellationToken);

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry)
        {
            Add("source-open");
            return new Source(this, _inner.OpenArtifacts(entry));
        }

        private sealed class Source : IContentArtifactSource
        {
            private readonly CloseOrderOrigin _owner;
            private readonly IContentArtifactSource _inner;
            internal Source(CloseOrderOrigin owner, IContentArtifactSource inner) { _owner = owner; _inner = inner; }

            public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                _owner.Add("stream-open:" + relativePath);
                return new Recorded(_owner, relativePath, await _inner.OpenReadAsync(relativePath, cancellationToken));
            }

            public void Dispose()
            {
                _owner.Add("source-close");
                _inner.Dispose();
            }
        }

        private sealed class Recorded : Stream
        {
            private readonly CloseOrderOrigin _owner;
            private readonly string _path;
            private readonly Stream _inner;
            private bool _closed;
            internal Recorded(CloseOrderOrigin owner, string path, Stream inner) { _owner = owner; _path = path; _inner = inner; }

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => _inner.ReadAsync(buffer, offset, count, cancellationToken);
            public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
            protected override void Dispose(bool disposing)
            {
                if (disposing && !_closed)
                {
                    _closed = true;
                    _owner.Add("stream-close:" + _path);
                    _inner.Dispose();
                }
                base.Dispose(disposing);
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
    }
}
