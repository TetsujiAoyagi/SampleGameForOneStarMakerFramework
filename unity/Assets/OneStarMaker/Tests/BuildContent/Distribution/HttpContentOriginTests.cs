#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// HTTP の取得元（<see cref="ContentOrigins.Http(string, Uri)"/>）の照会の読みと、network の失敗の振り分けの表。
    /// 共有の loopback の server が fixture の directory を配り、path ごとに fault を入れる。止まりは test が解く task で、期限は短い T か手で進める時計で測る。
    /// </summary>
    public sealed class HttpContentOriginTests
    {
        private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(500);
        private OriginFixture _fixture = null!;
        private readonly List<LoopbackHttpServer.Site> _sites = new();
        private readonly List<TaskCompletionSource<bool>> _releases = new();

        [SetUp] public void SetUp() => _fixture = new OriginFixture();

        [TearDown]
        public void TearDown()
        {
            foreach (var release in _releases) release.TrySetResult(true);
            foreach (var site in _sites) LoopbackHttpServer.Shared.Remove(site);
            _sites.Clear();
            _releases.Clear();
            _fixture.Dispose();
        }

        private static string HeadPath => ContentOriginHead.RelativePath(OriginFixture.Set, OriginFixture.Target);

        private LoopbackHttpServer.Site Serve(string root)
        {
            var site = LoopbackHttpServer.Shared.Add(root);
            _sites.Add(site);
            return site;
        }

        private TaskCompletionSource<bool> Held()
        {
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _releases.Add(release);
            return release;
        }

        private static IContentOrigin Http(Uri uri, TimeSpan? response = null, TimeSpan? idle = null, Func<TimeSpan, CancellationToken, Task>? wait = null) =>
            ContentOrigins.Http("lan", uri, response ?? TimeSpan.FromSeconds(30), idle ?? TimeSpan.FromSeconds(30), wait);

        private static string[] Outcomes(ContentAcquisitionResult result) => result.Attempts.Select(x => x.Stage + ":" + x.Outcome).ToArray();

        // ─── network の失敗の表（AC3）───

        public enum Row
        {
            ClosedPort, ResponseTimeout, IdleTimeout, HeadNotFound, RevisionNotFound, ContentNotFound, HeadServiceUnavailable,
            ManifestRedirect, ContentChunked, ContentConnectionDelimited, ManifestShortBody, DisconnectBeforeHeaders,
        }

        private sealed class Expectation
        {
            internal string[] Outcomes = Array.Empty<string>();
            internal string? ReasonContains;
            internal bool Pinned;
        }

        private static Expectation Expect(Row row) => row switch
        {
            Row.ClosedPort => new Expectation { Outcomes = new[] { "Target:Unavailable" } },
            Row.ResponseTimeout => new Expectation { Outcomes = new[] { "Target:Unavailable" }, ReasonContains = HttpContentArtifactSource.ResponseTimedOut },
            Row.IdleTimeout => new Expectation { Outcomes = new[] { "Target:Target", "Fetch:Unreachable" }, ReasonContains = HttpContentArtifactSource.BodyIdleTimedOut },
            Row.HeadNotFound => new Expectation { Outcomes = new[] { "Target:NotFound" } },
            Row.RevisionNotFound => new Expectation { Outcomes = new[] { "Fetch:NotFound" }, Pinned = true },
            Row.ContentNotFound => new Expectation { Outcomes = new[] { "Target:Target", "Fetch:Unreachable" } },
            Row.HeadServiceUnavailable => new Expectation { Outcomes = new[] { "Target:Unavailable" } },
            Row.ManifestRedirect => new Expectation { Outcomes = new[] { "Target:Target", "Fetch:Unreachable" } },
            Row.ContentChunked => new Expectation { Outcomes = new[] { "Target:Target", "Fetch:Unreachable" } },
            Row.ContentConnectionDelimited => new Expectation { Outcomes = new[] { "Target:Target", "Fetch:Unreachable" } },
            Row.ManifestShortBody => new Expectation { Outcomes = new[] { "Target:Target", "Fetch:Unreachable" } },
            _ => new Expectation { Outcomes = new[] { "Target:Target", "Fetch:Unreachable" } },
        };

        private HttpFault? Fault(Row row, string relative, TaskCompletionSource<bool> held)
        {
            const string manifest = "r1/transport.json";
            const string content = "r1/content/payload.bin";
            return row switch
            {
                Row.ResponseTimeout when relative == HeadPath => new HttpFault { StallBeforeHeaders = held.Task },
                Row.IdleTimeout when relative == content => new HttpFault { StallAfterBytes = 3, StallRelease = held.Task },
                Row.HeadNotFound when relative == HeadPath => new HttpFault { Status = 404 },
                // revision の照会（revision を指定した照会で head が別の revision を指す・無い時の所在）の 404。head も無い取得元にする。
                Row.RevisionNotFound when relative == manifest || relative == HeadPath => new HttpFault { Status = 404 },
                Row.ContentNotFound when relative == content => new HttpFault { Status = 404 },
                Row.HeadServiceUnavailable when relative == HeadPath => new HttpFault { Status = 503 },
                Row.ManifestRedirect when relative == manifest => new HttpFault { Status = 302, Location = "/elsewhere/transport.json" },
                Row.ContentChunked when relative == content => new HttpFault { Chunked = true },
                Row.ContentConnectionDelimited when relative == content => new HttpFault { ConnectionDelimited = true },
                Row.ManifestShortBody when relative == manifest => new HttpFault { CloseAfterBytes = 10 },
                Row.DisconnectBeforeHeaders when relative == content => new HttpFault { CloseBeforeHeaders = true },
                _ => null,
            };
        }

        [Test]
        public async Task NetworkFailure_IsAnOriginSideFailure_AndTheNextOriginStillDeliversTheSameTarget([Values] Row row,
            [Values(false, true)] bool withSecondOrigin)
        {
            var lanRoot = _fixture.OriginRoot(1);
            var digest = OriginFixture.Publish(lanRoot, "r1");
            OriginFixture.WriteHead(lanRoot, "r1");
            var goodRoot = _fixture.OriginRoot(2);
            OriginFixture.Publish(goodRoot, "r1");
            OriginFixture.WriteHead(goodRoot, "r1");
            var before = await InstallPrior();

            var held = Held();
            var site = Serve(lanRoot);
            site.Fault = relative => Fault(row, relative, held);
            var uri = row == Row.ClosedPort ? LoopbackHttpServer.ClosedPortUri() : site.BaseUri;
            // 短くするのは、その行が測る期限だけ（もう一方の期限を短くすると、無関係な request がその期限で落ちうる）。
            TimeSpan? response = row == Row.ResponseTimeout ? ShortTimeout : null;
            TimeSpan? idle = row == Row.IdleTimeout ? ShortTimeout : null;
            var expected = Expect(row);
            var origins = new List<ContentAcquisitionOrigin> { OriginFixture.Accept(Http(uri, response, idle)) };
            if (withSecondOrigin) origins.Add(OriginFixture.Accept(ContentOrigins.Directory("good", goodRoot)));
            var request = expected.Pinned ? _fixture.Request(new ContentPin("r1", digest)) : _fixture.Request();

            // 期限の下限: 応答の期限は request の開始（取得を始める前に測る。最初の request が head）から、無通信の期限は渡した bytes が初めて 0 より大きくなった時から。
            var clock = Stopwatch.StartNew();
            long firstBytesAt = -1;
            var progress = new SyncProgress(p => { if (p.DeliveredBytes > 0 && firstBytesAt < 0) firstBytesAt = clock.ElapsedMilliseconds; });
            var result = await ContentAcquisition.AcquireAsync(request, origins, _fixture.Store(), CancellationToken.None, progress);
            var finishedAt = clock.ElapsedMilliseconds;
            held.TrySetResult(true);

            if (!withSecondOrigin)
            {
                var lan = result.Attempts.Where(x => x.OriginId == "lan").Select(x => x.Stage + ":" + x.Outcome).ToArray();
                Assert.That(lan, Is.EqualTo(expected.Outcomes), string.Join(" | ", result.Attempts.Select(x => x.Reason)));
                if (expected.ReasonContains != null)
                    Assert.That(result.Attempts.Last(x => x.OriginId == "lan").Reason, Does.Contain(expected.ReasonContains));
                if (row == Row.ResponseTimeout) Assert.That(finishedAt, Is.GreaterThanOrEqualTo((long)ShortTimeout.TotalMilliseconds));
                if (row == Row.IdleTimeout)
                {
                    Assert.That(firstBytesAt, Is.GreaterThanOrEqualTo(0));
                    Assert.That(finishedAt - firstBytesAt, Is.GreaterThanOrEqualTo((long)ShortTimeout.TotalMilliseconds));
                }
            }
            if (withSecondOrigin)
            {
                Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
                // 同じ対象の組だけを探す（LAN が後の段で bytes を渡せればそこから、渡せなければ次の取得元から）。
                Assert.That((result.Revision, result.ManifestSha256), Is.EqualTo(("r1", digest)));
            }
            else
            {
                Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.NotFound), result.Reason);
                Assert.That(Snapshot(), Is.EqualTo(before), "installed/ は事前と同じ");
            }
            Assert.That(_fixture.Staging(), Is.Empty);
            Assert.DoesNotThrow(() => _fixture.Store().Inspect());
        }

        [Test]
        public async Task CapacityRemovedThePriorInstall_ThenTheContentWasCut_IsNotFoundAndTheRemovalIsReported()
        {
            var lanRoot = _fixture.OriginRoot(1);
            OriginFixture.Publish(lanRoot, "r1", payload: new string('x', 200));
            OriginFixture.WriteHead(lanRoot, "r1");
            await InstallPrior();
            var prior = _fixture.Store().Inspect().Entries.Single();
            var target = 200 + File.ReadAllBytes(Path.Combine(lanRoot, "r1", "transport.json")).Length + 1024;
            // 対象だけなら収まり、事前の revision と対象の和では収まらない budget。事前の revision は known-good でも lease の対象でもない。
            var budget = target + prior.Bytes / 2;
            var cut = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var site = Serve(lanRoot);
            site.Fault = relative => relative == "r1/content/payload.bin" ? new HttpFault { CloseAfterBytes = 50 } : null;
            site.OnRequest = relative => { if (relative == "r1/content/payload.bin") cut.TrySetResult(true); };

            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(budget: budget), new[] { OriginFixture.Accept(Http(site.BaseUri)) },
                _fixture.Store(), CancellationToken.None);

            Assert.That(cut.Task.IsCompleted, Is.True, "content の GET が届いて切った");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.NotFound), result.Reason);
            Assert.That(result.RemovedInstalls, Is.EqualTo(new[] { OriginFixture.Set + "/r0" }), "容量の確保が事前の revision を消した（fixture の成立）");
            Assert.That(_fixture.Installed(), Is.Empty, "対象の revision は現れない");
            Assert.That(_fixture.Staging(), Is.Empty);
            Assert.DoesNotThrow(() => _fixture.Store().Inspect());
        }

        // ─── 長い正常の転送（期限は合計で測らない）───

        [Test]
        public async Task SlowButSteadyTransfer_LongerThanThreeTimeouts_IsAcquired()
        {
            var lanRoot = _fixture.OriginRoot(1);
            var digest = OriginFixture.Publish(lanRoot, "r1", payload: new string('y', 64));
            OriginFixture.WriteHead(lanRoot, "r1");
            var clock = new ManualClock();
            var timeout = TimeSpan.FromSeconds(10);
            var step = TimeSpan.FromSeconds(9);
            var contentRequested = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var headersReleased = Held();
            var chunkGates = Enumerable.Range(0, 4).Select(_ => Held()).ToArray();
            var site = Serve(lanRoot);
            site.OnRequest = relative => { if (relative == "r1/content/payload.bin") contentRequested.TrySetResult(true); };
            site.Fault = relative => relative == "r1/content/payload.bin"
                ? new HttpFault
                {
                    StallBeforeHeaders = headersReleased.Task, Chunks = 4,
                    BeforeChunk = index => { clock.Log.Enqueue("chunk-gate#" + index); return chunkGates[index].Task; },
                }
                : null;
            var origin = ContentOrigins.Http("lan", site.BaseUri, timeout, timeout, clock.Wait);
            var acquisition = ContentAcquisition.AcquireAsync(_fixture.Request(), new[] { OriginFixture.Accept(origin) }, _fixture.Store(),
                CancellationToken.None);

            await contentRequested.Task;
            var wait = await clock.PendingAfter(0);
            clock.Advance(step);
            clock.Log.Enqueue("headers-sent");
            headersReleased.TrySetResult(true);
            var advanced = step;
            for (var index = 0; index < 4; index++)
            {
                // client が前の chunk（最初は head）を受けて次の読みの期限を張ったことを知ってから進める。
                wait = await clock.PendingAfter(wait);
                clock.Advance(step);
                advanced += step;
                chunkGates[index].TrySetResult(true);
            }
            var result = await acquisition;

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason + " / " + string.Join(", ", clock.Log));
            Assert.That(result.ManifestSha256, Is.EqualTo(digest));
            Assert.That(advanced, Is.GreaterThan(TimeSpan.FromTicks(timeout.Ticks * 3)), "この request の時計の累計が 3T を超える");
            Assert.That(clock.Log.Count(x => x.StartsWith("wait-due", StringComparison.Ordinal)), Is.Zero, string.Join(", ", clock.Log));
            TestContext.WriteLine(string.Join("\n", clock.Log));
        }

        // ─── 照会の取得口は照会ごとに閉じる ───

        [Test]
        public async Task EachQuery_ClosesItsConnectionFromTheClientSide()
        {
            var lanRoot = _fixture.OriginRoot(1);
            OriginFixture.Publish(lanRoot, "r1");
            OriginFixture.Publish(lanRoot, "r2");
            OriginFixture.WriteHead(lanRoot, "r1");
            var site = Serve(lanRoot);
            var origin = Http(site.BaseUri);
            using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(20));

            foreach (var (query, path) in new[]
                     {
                         (new ContentOriginQuery(OriginFixture.Set, OriginFixture.Target), HeadPath),
                         (new ContentOriginQuery(OriginFixture.Set, OriginFixture.Target, "r2"), "r2/transport.json"),
                     })
            {
                var closed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                site.OnClientClosed = served => { if (served.Contains(path)) closed.TrySetResult(true); };
                var answer = await origin.FindAsync(query, CancellationToken.None);
                Assert.That(answer.Kind, Is.EqualTo(ContentOriginAnswerKind.Found), answer.Reason);
                using (watchdog.Token.Register(() => closed.TrySetCanceled())) await closed.Task;
                Assert.That(site.ServerClosed.Where(x => x.Contains(path)), Is.Empty, "server が先に閉じた接続は証拠にしない");
            }
        }

        // ─── 補助 ───

        private async Task<string[]> InstallPrior()
        {
            var priorRoot = _fixture.OriginRoot(9);
            OriginFixture.Publish(priorRoot, "r0", payload: new string('p', 2000));
            OriginFixture.WriteHead(priorRoot, "r0");
            var request = new ContentAcquisitionRequest(OriginFixture.Set, OriginFixture.Target, OriginFixture.UnityVersion, 2, 1024 * 1024);
            var prior = await ContentAcquisition.AcquireAsync(request, new[] { OriginFixture.Accept(ContentOrigins.Directory("prior", priorRoot)) },
                _fixture.Store(), CancellationToken.None);
            Assert.That(prior.State, Is.EqualTo(ContentAcquisitionState.Acquired), prior.Reason);
            return Snapshot();
        }

        // installed/ の receipt の digest と、file の集合・大きさ・SHA-256。
        private string[] Snapshot()
        {
            var installed = Path.Combine(_fixture.CacheRoot, "installed");
            if (!Directory.Exists(installed)) return Array.Empty<string>();
            using var sha = SHA256.Create();
            return Directory.GetFiles(installed, "*", SearchOption.AllDirectories)
                .OrderBy(x => x, StringComparer.Ordinal)
                .Select(x => Path.GetRelativePath(installed, x) + " " + new FileInfo(x).Length + " "
                             + BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(x))).Replace("-", ""))
                .ToArray();
        }

        private sealed class SyncProgress : IProgress<ContentAcquisitionProgress>
        {
            private readonly Action<ContentAcquisitionProgress> _report;
            internal SyncProgress(Action<ContentAcquisitionProgress> report) => _report = report;
            public void Report(ContentAcquisitionProgress value) => _report(value);
        }
    }
}
