#nullable enable

using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// HTTP の取得口。共有の loopback の server（<see cref="LoopbackHttpServer"/>）が temp の directory を配り、path ごとに fault を入れる。
    /// 期限は短い T を internal の constructor で渡し、止まりは test が解く task で作る（時間で待たない）。
    /// </summary>
    public sealed class ContentHttpArtifactSourceTests
    {
        private const string Target = "StandaloneWindows64-Player";
        private const string UnityVersion = "6000.6.9f1";
        private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(400);
        private string _root = "";
        private LoopbackHttpServer.Site? _site;
        private TaskCompletionSource<bool> _release = null!;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-dist-http", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "served", "content"));
            _site = LoopbackHttpServer.Shared.Add(Path.Combine(_root, "served"));
            _release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        [TearDown]
        public void TearDown()
        {
            _release.TrySetResult(true);
            if (_site != null) LoopbackHttpServer.Shared.Remove(_site);
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private void Serve(string relative, byte[] bytes)
        {
            var path = Path.Combine(_root, "served", relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
        }

        private string CacheRoot => Path.Combine(_root, "cache");

        [Test]
        public async Task ResponseBodyStalls_CallerCancellationStopsTheRead()
        {
            Serve("transport.json", new byte[100]);
            var stalled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _site!.Fault = path => path == "transport.json"
                ? new HttpFault { StallAfterBytes = 0, StallRelease = _release.Task, BeforeChunk = _ => { stalled.TrySetResult(true); return Task.CompletedTask; } }
                : null;
            using var source = new HttpContentArtifactSource(_site.BaseUri);
            using var cancellation = new CancellationTokenSource();
            var readTask = ReadToEnd(source, "transport.json", cancellation.Token);
            await stalled.Task;
            cancellation.Cancel();
            await CaptureException<OperationCanceledException>(async () => await readTask);
        }

        [Test]
        public async Task ResponseHeadersNeverCome_FailsWithTheResponseTimeoutAfterT()
        {
            Serve("transport.json", new byte[10]);
            _site!.Fault = _ => new HttpFault { StallBeforeHeaders = _release.Task };
            using var source = new HttpContentArtifactSource(_site.BaseUri, Short, TimeSpan.FromSeconds(30), null);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var error = await CaptureException<ContentDeliveryException>(async () => await ReadToEnd(source, "transport.json", CancellationToken.None));
            Assert.That(clock.Elapsed, Is.GreaterThanOrEqualTo(Short));
            Assert.That(error.Code, Is.EqualTo(ContentDeliveryFailureCode.TransportFailure));
            Assert.That(error.Message, Does.Contain(HttpContentArtifactSource.ResponseTimedOut));
        }

        [Test]
        public async Task BodyStopsAfterTheFirstBytes_FailsWithTheIdleTimeoutAfterT()
        {
            Serve("transport.json", new byte[100]);
            _site!.Fault = _ => new HttpFault { StallAfterBytes = 5, StallRelease = _release.Task };
            using var source = new HttpContentArtifactSource(_site.BaseUri, TimeSpan.FromSeconds(30), Short, null);
            using var stream = await source.OpenReadAsync("transport.json", CancellationToken.None);
            var buffer = new byte[100];
            var first = await stream.ReadAsync(buffer, 0, buffer.Length, CancellationToken.None);
            Assert.That(first, Is.GreaterThan(0));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var error = await CaptureException<ContentDeliveryException>(async () =>
            {
                while (await stream.ReadAsync(buffer, 0, buffer.Length, CancellationToken.None) > 0) { }
            });
            Assert.That(clock.Elapsed, Is.GreaterThanOrEqualTo(Short));
            Assert.That(error.Message, Does.Contain(HttpContentArtifactSource.BodyIdleTimedOut));
        }

        [Test]
        public async Task BodyShorterThanContentLength_IsATransportFailureNotEndOfFile()
        {
            Serve("transport.json", new byte[100]);
            _site!.Fault = _ => new HttpFault { CloseAfterBytes = 40 };
            using var source = new HttpContentArtifactSource(_site.BaseUri);
            var error = await CaptureException<ContentDeliveryException>(async () => await ReadToEnd(source, "transport.json", CancellationToken.None));
            Assert.That(error.Code, Is.EqualTo(ContentDeliveryFailureCode.TransportFailure));
        }

        [Test]
        public async Task OkWithoutContentLength_IsATransportFailure([Values(true, false)] bool chunked)
        {
            Serve("transport.json", new byte[30]);
            _site!.Fault = _ => chunked ? new HttpFault { Chunked = true } : new HttpFault { ConnectionDelimited = true };
            using var source = new HttpContentArtifactSource(_site.BaseUri);
            var error = await CaptureException<ContentDeliveryException>(async () => await ReadToEnd(source, "transport.json", CancellationToken.None));
            Assert.That(error.Code, Is.EqualTo(ContentDeliveryFailureCode.TransportFailure));
            Assert.That(error.Message, Does.Contain("Content-Length"));
        }

        [Test]
        public async Task NotFound_IsATransportFailureOnThePublicOpen_AndAStatusOnTheInternalOpen()
        {
            using var source = new HttpContentArtifactSource(_site!.BaseUri);
            var error = await CaptureException<ContentDeliveryException>(async () => await source.OpenReadAsync("missing.bin", CancellationToken.None));
            Assert.That(error.Code, Is.EqualTo(ContentDeliveryFailureCode.TransportFailure));
            var opened = await source.OpenAsync("missing.bin", CancellationToken.None);
            Assert.That(opened.Status, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(opened.Stream, Is.Null);
        }

        [Test]
        public async Task NotFound_ReturnsTransportFailureAndDoesNotPublish()
        {
            using var source = new HttpContentArtifactSource(_site!.BaseUri);
            var request = new ContentInstallRequest(new string('a', 64), "set", "revision", Target, UnityVersion, 2, 1024 * 1024);
            var exception = await CaptureException<ContentDeliveryException>(async () =>
                await new ContentInstaller(new ContentCacheStore(CacheRoot)).InstallAsync(request, source, CancellationToken.None));
            Assert.That(exception.Code, Is.EqualTo(ContentDeliveryFailureCode.TransportFailure));
            Assert.That(Directory.Exists(Path.Combine(CacheRoot, "installed")), Is.False);
        }

        [Test]
        public async Task CompleteResponseShorterThanTheManifest_ReturnsIntegrityMismatchAndDoesNotPublish()
        {
            var payload = Encoding.UTF8.GetBytes("short");
            var manifest = CreateManifest("revision", payload, declaredSize: payload.Length + 4);
            var manifestBytes = Serialize(manifest);
            Serve("transport.json", manifestBytes);
            Serve("content/payload.bin", payload);
            using var source = new HttpContentArtifactSource(_site!.BaseUri);
            var exception = await CaptureException<ContentDeliveryException>(async () => await Install(manifest, manifestBytes, source));
            Assert.That(exception.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
            Assert.That(Directory.Exists(Path.Combine(CacheRoot, "installed", "set", "revision")), Is.False);
        }

        [Test]
        public async Task FailedNextRevision_PreservesKnownGoodBytesAndPin_ThenRetrySucceeds()
        {
            var store = new ContentCacheStore(CacheRoot);
            var goodPayload = Encoding.UTF8.GetBytes("known-good");
            var goodManifest = CreateManifest("good", goodPayload);
            var good = await InstallFromServer(goodManifest, Serialize(goodManifest), goodPayload);
            Assert.That(store.DeclareSelection("owner", good.ContentSet, new ContentRetentionRoot(good.ContentSet, good.Revision, good.ManifestSha256)),
                Is.EqualTo(ContentRootWriteStatus.Written));

            var goodBytesBefore = File.ReadAllBytes(Path.Combine(good.ContentPath, "payload.bin"));
            var pinPath = Path.Combine(CacheRoot, "control", "roots.json");
            var pinBefore = File.ReadAllBytes(pinPath);
            var nextPayload = Encoding.UTF8.GetBytes("next-revision");
            var badManifest = CreateManifest("next", nextPayload, sha256: new string('0', 64));

            var failure = await CaptureException<ContentDeliveryException>(async () =>
                await InstallFromServer(badManifest, Serialize(badManifest), nextPayload));

            Assert.That(failure.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
            Assert.That(File.ReadAllBytes(Path.Combine(good.ContentPath, "payload.bin")), Is.EqualTo(goodBytesBefore));
            Assert.That(File.ReadAllBytes(pinPath), Is.EqualTo(pinBefore));
            Assert.That(Directory.Exists(Path.Combine(CacheRoot, "installed", "set", "next")), Is.False);

            var retryManifest = CreateManifest("next", nextPayload);
            var retry = await InstallFromServer(retryManifest, Serialize(retryManifest), nextPayload);
            Assert.That(File.ReadAllBytes(Path.Combine(retry.ContentPath, "payload.bin")), Is.EqualTo(nextPayload));
            Assert.That(File.ReadAllBytes(pinPath), Is.EqualTo(pinBefore), "取得の成功だけでは根を書かない（根を書くのは host の宣言）。");
        }

        private async Task<ContentInstallResult> InstallFromServer(ContentTransportManifest manifest, byte[] manifestBytes, byte[] payload)
        {
            Serve("transport.json", manifestBytes);
            Serve("content/payload.bin", payload);
            using var source = new HttpContentArtifactSource(_site!.BaseUri);
            return await Install(manifest, manifestBytes, source);
        }

        private Task<ContentInstallResult> Install(ContentTransportManifest manifest, byte[] manifestBytes, IContentArtifactSource source)
        {
            var request = new ContentInstallRequest(ContentDeliveryFiles.Sha256(manifestBytes), manifest.contentSet, manifest.revision, manifest.target,
                manifest.unityVersion, manifest.rootSchemaVersion, 1024 * 1024);
            return new ContentInstaller(new ContentCacheStore(CacheRoot)).InstallAsync(request, source, CancellationToken.None);
        }

        private static ContentTransportManifest CreateManifest(string revision, byte[] payload, long? declaredSize = null, string? sha256 = null) => new()
        {
            version = 1,
            product = "OneStarMaker",
            contentSet = "set",
            revision = revision,
            target = Target,
            unityVersion = UnityVersion,
            rootSchemaVersion = 2,
            playerConfigSchemaVersion = 1,
            files = new[]
            {
                new ContentTransportFile { path = "payload.bin", size = declaredSize ?? payload.Length, sha256 = sha256 ?? ContentDeliveryFiles.Sha256(payload) },
            },
        };

        private static byte[] Serialize(ContentTransportManifest manifest) => Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));

        private static async Task<byte[]> ReadToEnd(IContentArtifactSource source, string path, CancellationToken cancellationToken)
        {
            using var stream = await source.OpenReadAsync(path, cancellationToken);
            using var output = new MemoryStream();
            await stream.CopyToAsync(output, 81920, cancellationToken);
            return output.ToArray();
        }

        private static async Task<TException> CaptureException<TException>(Func<Task> action) where TException : Exception
        {
            Exception? failure = null;
            try { await action(); }
            catch (Exception exception) { failure = exception; }
            Assert.That(failure, Is.InstanceOf<TException>(), failure?.ToString());
            return (TException)failure!;
        }
    }
}
