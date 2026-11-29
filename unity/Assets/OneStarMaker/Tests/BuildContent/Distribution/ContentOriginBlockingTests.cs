#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 呼ばれた thread を塞ぐ取得元（契約違反）でも、呼び手の取消で取得が終わること（AC6）と、stream と取得口の寿命（AC7）。
    /// 合否は「塞ぎを解いていない」ことを確かめてから結果を見る（時間で待たない）。塞ぎを解いた後は、遅れた呼び出しの終わりを signal で知ってから、
    /// 先に返った結果と cache が変わっていないことを見る。
    /// </summary>
    public sealed class ContentOriginBlockingTests
    {
        private OriginFixture _fixture = null!;
        private string _root = "";
        private BlockingOrigin? _origin;

        [SetUp]
        public void SetUp()
        {
            _fixture = new OriginFixture();
            _root = _fixture.OriginRoot(1);
            PublishTwoFiles(_root, "r1");
            OriginFixture.WriteHead(_root, "r1");
        }

        [TearDown]
        public void TearDown()
        {
            _origin?.Release.Set();
            _fixture.Dispose();
        }

        // 2 つの content の file（a.bin、b.bin の順）を持つ revision。最後の file は b.bin。
        private static void PublishTwoFiles(string originRoot, string revision)
        {
            var directory = Path.Combine(originRoot, revision);
            Directory.CreateDirectory(Path.Combine(directory, "content"));
            var a = Encoding.UTF8.GetBytes("first file");
            var b = Encoding.UTF8.GetBytes("second file");
            File.WriteAllBytes(Path.Combine(directory, "content", "a.bin"), a);
            File.WriteAllBytes(Path.Combine(directory, "content", "b.bin"), b);
            File.WriteAllBytes(Path.Combine(directory, "transport.json"), Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = OriginFixture.Set, revision = revision, target = OriginFixture.Target,
                unityVersion = OriginFixture.UnityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[]
                {
                    new ContentTransportFile { path = "a.bin", size = a.Length, sha256 = ContentDeliveryFiles.Sha256(a) },
                    new ContentTransportFile { path = "b.bin", size = b.Length, sha256 = ContentDeliveryFiles.Sha256(b) },
                },
            })));
        }

        public enum Before { Find, OpenArtifacts, OpenRead, FirstRead, EndOfFileRead, LastEndOfFileRead, EarlierStreamDispose }

        private BlockingOrigin Blocking(BlockingOrigin.Call call, string? path = null, int readIndex = 0)
        {
            _origin = new BlockingOrigin(MemoryOrigin.FromDirectory("blocking", _root)) { BlockAt = call, BlockPath = path, BlockReadIndex = readIndex };
            return _origin;
        }

        private BlockingOrigin For(Before point) => point switch
        {
            Before.Find => Blocking(BlockingOrigin.Call.Find),
            Before.OpenArtifacts => Blocking(BlockingOrigin.Call.OpenArtifacts),
            Before.OpenRead => Blocking(BlockingOrigin.Call.OpenRead, "content/a.bin"),
            Before.FirstRead => Blocking(BlockingOrigin.Call.Read, "content/a.bin", 0),
            // memory の stream は 1 回目で全てを返すので、2 回目が EOF の読み。
            Before.EndOfFileRead => Blocking(BlockingOrigin.Call.Read, "content/a.bin", 1),
            Before.LastEndOfFileRead => Blocking(BlockingOrigin.Call.Read, "content/b.bin", 1),
            _ => Blocking(BlockingOrigin.Call.StreamDispose, "content/a.bin"),
        };

        private Task<ContentAcquisitionResult> Acquire(IContentOrigin origin, CancellationToken token) =>
            ContentAcquisition.AcquireAsync(_fixture.Request(), new[] { OriginFixture.Accept(origin) }, _fixture.Store(), token);

        private static string Fields(ContentAcquisitionResult result) =>
            result.State + "|" + string.Join(",", result.Attempts.Select(x => x.Stage + ":" + x.Outcome)) + "|" + string.Join(",", result.Diagnostics);

        [Test]
        public async Task BlockedBeforeTheLastPoint_CancelEndsAsCanceledBeforeTheBlockIsReleased([Values] Before point) =>
            await CancelBeforeTheLastPoint(point, fromMainThread: false);

        // main thread から呼ぶ形は、破棄の待ちを打ち切る経路（最後より前の stream の破棄）だけで走らせる（D-10 の「どの thread から呼んでもよい」）。
        // 他の点の main thread の組を Ignore で残すと、NUnit が Skipped:Ignored を run の root の結果まで伝えるので、別の test にしている。
        [Test]
        public async Task EarlierStreamDisposeBlockedWhileCalledFromTheMainThread_CancelEndsAsCanceledBeforeTheBlockIsReleased() =>
            await CancelBeforeTheLastPoint(Before.EarlierStreamDispose, fromMainThread: true);

        private async Task CancelBeforeTheLastPoint(Before point, bool fromMainThread)
        {
            var origin = For(point);
            using var cts = new CancellationTokenSource();
            Task<ContentAcquisitionResult> acquisition;
            if (fromMainThread)
            {
                // 塞いだ取得元の thread から取り消す（main thread は破棄の待ちの中にいる）。
                origin.OnBlocked = () => cts.Cancel();
                acquisition = Acquire(origin, cts.Token);
            }
            else
            {
                acquisition = Task.Run(() => Acquire(origin, cts.Token));
                await origin.Blocked.Task;
                cts.Cancel();
            }
            var result = await acquisition;

            Assert.That(origin.LateCallReturned.Task.IsCompleted, Is.False, "塞ぎを解く前に返った");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Canceled), result.Reason);
            Assert.DoesNotThrow(() => _fixture.Store().Inspect(), "lock が離れている");
            Assert.That(_fixture.Staging(), Is.Empty);
            Assert.That(_fixture.Installed(), Is.Empty);
            var fields = Fields(result);

            origin.Release.Set();
            await origin.LateCallReturned.Task;
            if (point is not (Before.Find or Before.OpenArtifacts)) await origin.SourceDisposed.Task;
            Assert.DoesNotThrow(() => _fixture.Store().Inspect());
            Assert.That(_fixture.Staging(), Is.Empty);
            Assert.That(_fixture.Installed(), Is.Empty, "結果を返した後に install が続かない");
            Assert.That(Fields(result), Is.EqualTo(fields));
        }

        public enum After { LastStreamDispose, SourceDispose }

        [Test]
        public async Task BlockedAfterTheLastPoint_CancelPublishesAndReturnsAcquiredBeforeTheBlockIsReleased([Values] After point,
            [Values(false, true)] bool fromMainThread)
        {
            var origin = point == After.LastStreamDispose
                ? Blocking(BlockingOrigin.Call.StreamDispose, "content/b.bin")
                : Blocking(BlockingOrigin.Call.SourceDispose);
            using var cts = new CancellationTokenSource();
            Task<ContentAcquisitionResult> acquisition;
            if (fromMainThread)
            {
                origin.OnBlocked = () => cts.Cancel();
                acquisition = Acquire(origin, cts.Token);
            }
            else
            {
                acquisition = Task.Run(() => Acquire(origin, cts.Token));
                await origin.Blocked.Task;
                cts.Cancel();
            }
            var result = await acquisition;

            Assert.That(origin.LateCallReturned.Task.IsCompleted, Is.False, "塞ぎを解く前に返った");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { OriginFixture.Set + "/r1" }));
            Assert.DoesNotThrow(() => _fixture.Store().Inspect());
            if (point == After.LastStreamDispose)
                Assert.That(origin.Calls, Has.No.Member("source-dispose"), "最後の stream の破棄が終わるまで取得口を破棄しない");
            var fields = Fields(result);

            origin.Release.Set();
            await origin.LateCallReturned.Task;
            await origin.SourceDisposed.Task;
            var calls = origin.Calls.ToList();
            if (point == After.LastStreamDispose)
                Assert.That(calls.IndexOf("source-dispose"), Is.GreaterThan(calls.IndexOf("stream-disposed content/b.bin")), string.Join(", ", calls));
            Assert.That(Fields(result), Is.EqualTo(fields));
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { OriginFixture.Set + "/r1" }));
            Assert.DoesNotThrow(() => _fixture.Store().Inspect());
        }

        [Test]
        public async Task CancellationCallbackOfTheOriginBlocksOrThrows_CancelReturnsAndTheResultIsCanceled([Values(false, true)] bool throws)
        {
            var origin = Blocking(BlockingOrigin.Call.TokenCallback);
            origin.CallbackThrows = throws;
            using var cts = new CancellationTokenSource();
            // 呼び手（main thread）が取得を呼び、取得元は読みの途中で止まる。取消の callback は取得元の token に登録されている。
            var acquisition = Acquire(origin, cts.Token);
            await origin.Blocked.Task;
            Assert.DoesNotThrow(() => cts.Cancel(), "取消の呼び出しは callback の例外を受けない");
            var result = await acquisition;

            Assert.That(origin.LateCallReturned.Task.IsCompleted, Is.False);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Canceled), result.Reason);
            Assert.DoesNotThrow(() => _fixture.Store().Inspect());
            var fields = Fields(result);
            origin.Release.Set();
            if (!throws) await origin.LateCallReturned.Task;
            Assert.That(Fields(result), Is.EqualTo(fields));
            Assert.That(_fixture.Staging(), Is.Empty);
        }

        // ─── 寿命: 取得口は全ての stream の破棄の後に破棄する（AC7）───

        [Test]
        public async Task SourceIsDisposedOnlyAfterTheBlockedReadAndTheBlockedOpenHaveReturnedAndTheirStreamsAreDisposed(
            [Values(false, true)] bool releaseOpenFirst)
        {
            var origin = new TwoBlockOrigin(MemoryOrigin.FromDirectory("two", _root));
            using var cts = new CancellationTokenSource();
            var bytes = File.ReadAllBytes(Path.Combine(_root, "r1", "transport.json"));
            var guard = new ContentOriginGuard(origin, new ContentOriginEntry(OriginFixture.Set, OriginFixture.Target, "r1", null, "r1"),
                ContentDeliveryFiles.Sha256(bytes), null, null, null, cts.Token);
            var streamA = await guard.OpenReadAsync("content/a.bin", cts.Token);
            var read = streamA.ReadAsync(new byte[16], 0, 16, cts.Token);
            await origin.ReadBlocked.Task;
            var openB = guard.OpenReadAsync("content/b.bin", cts.Token);
            await origin.OpenBlocked.Task;
            cts.Cancel();
            Assert.That(await Canceled(read), Is.True);
            Assert.That(await Canceled(openB), Is.True);
            streamA.Dispose();
            guard.Dispose();
            Assert.That(origin.Calls, Has.No.Member("source-dispose"), "どちらの塞ぎも解けていない");

            if (releaseOpenFirst)
            {
                origin.OpenGate.Set();
                await origin.OpenReturned.Task;
                Assert.That(origin.Calls, Has.No.Member("source-dispose"), "塞いだ読みが戻っていない");
                origin.ReadGate.Set();
            }
            else
            {
                origin.ReadGate.Set();
                await origin.ReadReturned.Task;
                Assert.That(origin.Calls, Has.No.Member("source-dispose"), "塞いだ open が戻っていない");
                origin.OpenGate.Set();
            }
            await origin.SourceDisposed.Task;
            var calls = origin.Calls.ToList();
            var source = calls.IndexOf("source-dispose");
            Assert.That(source, Is.GreaterThan(calls.IndexOf("stream-disposed content/a.bin")), string.Join(", ", calls));
            Assert.That(source, Is.GreaterThan(calls.IndexOf("stream-disposed content/b.bin")), string.Join(", ", calls));
            Assert.That(calls.Count(x => x == "source-dispose"), Is.EqualTo(1));
        }

        private static async Task<bool> Canceled(Task task)
        {
            try { await task; }
            catch (OperationCanceledException) { return true; }
            return false;
        }

        /// <summary>a.bin の読みと b.bin の open を、それぞれの gate で塞ぐ取得元。</summary>
        private sealed class TwoBlockOrigin : IContentOrigin
        {
            private readonly MemoryOrigin _inner;
            internal TwoBlockOrigin(MemoryOrigin inner) { _inner = inner; Id = inner.Id; }
            public string Id { get; }
            internal ManualResetEventSlim ReadGate { get; } = new(false);
            internal ManualResetEventSlim OpenGate { get; } = new(false);
            internal TaskCompletionSource<bool> ReadBlocked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal TaskCompletionSource<bool> OpenBlocked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal TaskCompletionSource<bool> ReadReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal TaskCompletionSource<bool> OpenReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal TaskCompletionSource<bool> SourceDisposed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal ConcurrentQueue<string> Calls { get; } = new();

            public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken) => _inner.FindAsync(query, cancellationToken);
            public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry) => new Source(this, _inner.OpenArtifacts(entry));

            private sealed class Source : IContentArtifactSource
            {
                private readonly TwoBlockOrigin _owner;
                private readonly IContentArtifactSource _inner;
                internal Source(TwoBlockOrigin owner, IContentArtifactSource inner) { _owner = owner; _inner = inner; }

                public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
                {
                    if (relativePath == "content/b.bin")
                    {
                        _owner.OpenBlocked.TrySetResult(true);
                        _owner.OpenGate.Wait();
                    }
                    var stream = new Recorded(_owner, await _inner.OpenReadAsync(relativePath, CancellationToken.None), relativePath);
                    // 遅れた open の結果を scope が受け取るのは、この呼び出しが戻った後。
                    if (relativePath == "content/b.bin") _ = Task.Run(() => _owner.OpenReturned.TrySetResult(true));
                    return stream;
                }

                public void Dispose()
                {
                    _owner.Calls.Enqueue("source-dispose");
                    _inner.Dispose();
                    _owner.SourceDisposed.TrySetResult(true);
                }
            }

            private sealed class Recorded : Stream
            {
                private readonly TwoBlockOrigin _owner;
                private readonly Stream _inner;
                private readonly string _path;
                internal Recorded(TwoBlockOrigin owner, Stream inner, string path) { _owner = owner; _inner = inner; _path = path; }

                public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
                {
                    if (_path == "content/a.bin")
                    {
                        _owner.ReadBlocked.TrySetResult(true);
                        _owner.ReadGate.Wait();
                        _ = Task.Run(() => _owner.ReadReturned.TrySetResult(true));
                    }
                    return await _inner.ReadAsync(buffer, offset, count, CancellationToken.None);
                }

                protected override void Dispose(bool disposing)
                {
                    if (disposing)
                    {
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
}
