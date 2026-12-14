#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 取得の調停の段と止まる規則。表の行は 4 種類の取得元（<see cref="OriginKind"/>。HTTP を含む）で同じ結果になる。
    /// 一覧の差の検査は、他に cache へ書く者がいない temp の cache で行う。
    /// </summary>
    public sealed class ContentAcquisitionTests
    {
        private OriginFixture _fixture = null!;

        [SetUp] public void SetUp() => _fixture = new OriginFixture();
        [TearDown] public void TearDown() => _fixture.Dispose();

        private Task<ContentAcquisitionResult> Acquire(params IContentOrigin[] origins) =>
            ContentAcquisition.AcquireAsync(_fixture.Request(), origins.Select(OriginFixture.Accept).ToArray(), _fixture.Store(), CancellationToken.None);

        private static string[] Outcomes(ContentAcquisitionResult result) => result.Attempts.Select(x => x.Stage + ":" + x.Outcome).ToArray();

        // HANDOFF S4-3c-4 の AC3 (e): manifest の先読みの hash を native の層で失敗させると、公開の取得は例外ではなく ArrivalFailure を返し、
        // 次の取得元へ進まず、何も公開せず、attempt に先読みの失敗が残り、stream と取得口が閉じる。
        [Test]
        public async Task PreReadHashFailure_EndsAsArrivalFailure()
        {
            var faults = new NativeFaults(ContentSha256Tests.RequireNative());
            var root1 = _fixture.OriginRoot(1);
            OriginFixture.Publish(root1, "r1");
            OriginFixture.WriteHead(root1, "r1");
            var root2 = _fixture.OriginRoot(2);
            OriginFixture.Publish(root2, "r1");
            OriginFixture.WriteHead(root2, "r1");
            var first = new CloseOrderOrigin(ContentOrigins.Directory("o1", root1));
            var second = new WrappedOrigin("o2", ContentOrigins.Directory("o2", root2));
            ContentAcquisitionResult result;
            using (ContentSha256.OverrideNativeForTests(faults.Calls))
            {
                faults.Fail("append", x => x == ContentSha256Entry.Incremental);
                result = await Acquire(first, second);
            }

            Assert.That(faults.Failures, Is.GreaterThan(0), "前提: 注入が効いた");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), result.Reason);
            Assert.That(Outcomes(result), Does.Contain("Fetch:" + nameof(ContentPreReadOutcome.HashUnavailable)));
            Assert.That(second.OpenArtifactsCalls, Is.Zero, "次の取得元へ進まない");
            Assert.That(_fixture.Installed(), Is.Empty, "何も公開しない");
            Assert.That(first.Events, Is.EqualTo(new[] { "source-open", "stream-open:transport.json", "stream-close:transport.json", "source-close" }));
        }

        [Test]
        public async Task NotInstalled_IsAcquiredAndRecorded([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            var digest = OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            var origin = OriginFixture.Create(kind, "o1", root);

            var result = await Acquire(origin);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Revision, Is.EqualTo("r1"));
            Assert.That(result.ManifestSha256, Is.EqualTo(digest));
            Assert.That(result.TargetOriginId, Is.EqualTo(origin.Id));
            Assert.That(result.BytesOriginId, Is.EqualTo(origin.Id));
            Assert.That(result.DigestAuthority, Is.EqualTo(ContentDigestAuthority.Declared));
            Assert.That(result.Install!.AlreadyInstalled, Is.False);
            Assert.That(Outcomes(result), Is.EqualTo(new[] { "Target:Target", "Fetch:Installed" }));
            Assert.That(result.Attempts.Last().ReadManifest, Is.True);
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { "set/r1" }));
            Assert.That(result.RemovedInstalls, Is.Empty);
            // AC5: 取得の install は、今ある検証がそのまま受け付ける形である。
            var validated = _fixture.Store().ValidateInstalled(result.Install.RevisionRoot, digest, OriginFixture.Set, "r1", OriginFixture.Target);
            Assert.That(validated.ManifestSha256, Is.EqualTo(digest));
        }

        [Test]
        public async Task AlreadyInstalled_IsReverifiedWithoutOpeningTheArtifacts([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            Assert.That((await Acquire(OriginFixture.Create(kind, "o1", root))).State, Is.EqualTo(ContentAcquisitionState.Acquired));
            var receipt = File.ReadAllBytes(Path.Combine(_fixture.CacheRoot, "installed", "set", "r1", "receipt.json"));
            // revision の directory を消しても、到着点に在れば bytes の取得口を開かないので取得は通る（E3 と同じ形）。
            Directory.Delete(Path.Combine(root, "r1"), true);
            var counted = new WrappedOrigin("counted", OriginFixture.Create(kind, "o1", root));

            var result = await Acquire(counted);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), result.Reason);
            Assert.That(result.BytesOriginId, Is.Null);
            Assert.That(result.Install, Is.Not.Null);
            Assert.That(counted.OpenArtifactsCalls, Is.Zero);
            Assert.That(counted.OpenReadCalls, Is.Zero);
            Assert.That(File.ReadAllBytes(Path.Combine(_fixture.CacheRoot, "installed", "set", "r1", "receipt.json")), Is.EqualTo(receipt));
        }

        [Test]
        public async Task FirstOriginCorruptContent_TheSameTargetIsAcquiredFromTheNext([Values] OriginKind kind)
        {
            var first = _fixture.OriginRoot(1);
            var second = _fixture.OriginRoot(2);
            var digest = OriginFixture.Publish(first, "r1");
            OriginFixture.WriteHead(first, "r1");
            OriginFixture.Publish(second, "r1");
            File.WriteAllText(Path.Combine(first, "r1", "content", "payload.bin"), "tampered"); // 同じ大きさでない bytes

            var result = await Acquire(OriginFixture.Create(kind, "o1", first), OriginFixture.Create(kind, "o2", second));

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.ManifestSha256, Is.EqualTo(digest));
            Assert.That(result.BytesOriginId, Does.EndWith("o2"));
            Assert.That(Outcomes(result), Is.EqualTo(new[] { "Target:Target", "Fetch:Integrity", "Fetch:Installed" }));
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { "set/r1" }));
        }

        [Test]
        public async Task ManifestRewrittenWithAnotherUnityVersion_IsAnIntegrityFailureNotIncompatible([Values] OriginKind kind)
        {
            // 不合格例: head の R1 の transport.json が別の bytes（Unity の版の欄も違う）に書き換わっていて、「互換でない」と読む。
            var first = _fixture.OriginRoot(1);
            var second = _fixture.OriginRoot(2);
            OriginFixture.Publish(first, "r1");
            OriginFixture.WriteHead(first, "r1");
            OriginFixture.Publish(second, "r1");
            File.WriteAllBytes(Path.Combine(first, "r1", "transport.json"), OriginFixture.ManifestBytes("r1", Encoding.UTF8.GetBytes("payload"), "6000.0.0f1"));

            var result = await Acquire(OriginFixture.Create(kind, "o1", first), OriginFixture.Create(kind, "o2", second));

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(Outcomes(result), Is.EqualTo(new[] { "Target:Target", "Fetch:DigestMismatch", "Fetch:Installed" }));
        }

        [Test]
        public async Task HeadRevisionUnreachable_DoesNotFallBackToAnOlderRevision([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r0");
            OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            Directory.Delete(Path.Combine(root, "r1"), true);

            var result = await Acquire(OriginFixture.Create(kind, "o1", root));

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.NotFound), result.Reason);
            Assert.That(result.Revision, Is.EqualTo("r1"));
            Assert.That(_fixture.Installed(), Is.Empty);
        }

        [Test]
        public async Task EveryOriginDeliversWrongBytes_EndsAsIntegrityFailureWithoutInstalling([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r1", "payload");
            OriginFixture.WriteHead(root, "r1");
            File.WriteAllText(Path.Combine(root, "r1", "content", "payload.bin"), "PAYLOAD"); // 同じ大きさで hash が違う
            var stagingBefore = _fixture.Staging();

            var result = await Acquire(OriginFixture.Create(kind, "o1", root));

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.IntegrityFailure), result.Reason);
            Assert.That(_fixture.Installed(), Is.Empty);
            Assert.That(_fixture.Staging().Except(stagingBefore), Is.Empty);
            Assert.That(_fixture.Store().Inspect().Entries, Is.Empty, "直後に cache の lock を取り直せる");
        }

        [Test]
        public async Task HeadDeclaresAnotherDigestForAnInstalledRevision_IsRefused([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            Assert.That((await Acquire(OriginFixture.Create(kind, "o1", root))).State, Is.EqualTo(ContentAcquisitionState.Acquired));
            OriginFixture.DeclareDigest(root, new string('a', 64));
            var counted = new WrappedOrigin("counted", OriginFixture.Create(kind, "o1", root));

            var result = await Acquire(counted);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalDigestConflict), result.Reason);
            Assert.That(counted.OpenArtifactsCalls, Is.Zero);
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { "set/r1" }));
        }

        [Test]
        public async Task Pin_AcquiresThePinnedPairAndIgnoresTheHead([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            var r1 = OriginFixture.Publish(root, "r1");
            OriginFixture.Publish(root, "r2", "second");
            OriginFixture.WriteHead(root, "r2");
            OriginFixture.DeclareDigest(root, new string('b', 64)); // 申告の digest も pin と違う
            var request = _fixture.Request(new ContentPin("r1", r1));

            var result = await ContentAcquisition.AcquireAsync(request,
                new[] { new ContentAcquisitionOrigin(OriginFixture.Create(kind, "o1", root), ContentOriginTrust.PinnedOnly) }, _fixture.Store(), CancellationToken.None);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Revision, Is.EqualTo("r1"));
            Assert.That(result.DigestAuthority, Is.EqualTo(ContentDigestAuthority.Pinned));
            Assert.That(result.TargetOriginId, Is.Null);
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { "set/r1" }));
        }

        [Test]
        public async Task PinnedRevisionMissingEverywhere_EndsNotFound([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r2");
            OriginFixture.WriteHead(root, "r2");
            var request = _fixture.Request(new ContentPin("r1", new string('c', 64)));

            var result = await ContentAcquisition.AcquireAsync(request, new[] { OriginFixture.Accept(OriginFixture.Create(kind, "o1", root)) },
                _fixture.Store(), CancellationToken.None);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.NotFound), result.Reason);
            Assert.That(_fixture.Installed(), Is.Empty);
        }

        // 取得元が尽きた枝の分類の印（HANDOFF S4-3b-4 の AC1、I1 の許可の列）。pin の取得（単位の取得と同じ形）で、取得元ごとの最後の試行の種類から
        // 印が決まり、状態・理由・attempts は今のまま。取得元が尽きずに終わった取得は印を持たない。
        [TestCase("Unavailable,Unavailable", "NotFound", "Unreachable")]
        [TestCase("NotFound,NotFound", "NotFound", "Absent")]
        [TestCase("NotFound,Unavailable", "NotFound", "Unreachable")]
        [TestCase("WrongManifest,Unavailable", "IntegrityFailure", "Integrity")]
        [TestCase("Threw,Unavailable", "NotFound", "Settled")]
        [TestCase("MismatchedEntry,Unavailable", "NotFound", "Settled")]
        [TestCase("ManifestUnreachable,NotFound", "NotFound", "Unreachable")]
        [TestCase("MissingFile", "NotFound", "Unreachable")]
        [TestCase("Serves", "Acquired", "None")]
        public async Task ExhaustedOrigins_CarryTheClassificationMark(string behaviors, string state, string mark)
        {
            var root = _fixture.OriginRoot(1);
            var digest = OriginFixture.Publish(root, "r1");
            var origins = behaviors.Split(',').Select((behavior, i) => OriginFixture.Accept(Behaving("o" + (i + 1), root, behavior))).ToArray();

            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin("r1", digest)), origins, _fixture.Store(), CancellationToken.None);

            Assert.That(result.State.ToString(), Is.EqualTo(state), result.Reason);
            Assert.That(result.Exhausted.ToString(), Is.EqualTo(mark), string.Join(" | ", Outcomes(result)));
            if (mark != "None")
                Assert.That(result.Attempts.Select(x => x.OriginId).Distinct(), Is.EqualTo(origins.Select(x => x.Origin.Id)), "取得元ごとの試行が残る");
        }

        // 1 つの振る舞いの取得元。directory の取得元の file の欠けは、install の途中で取得元の側の失敗（Unreachable）になる。
        private static IContentOrigin Behaving(string id, string root, string behavior)
        {
            if (behavior == "MissingFile")
            {
                var copy = Path.Combine(Path.GetDirectoryName(root)!, "missing-" + id);
                OriginFixture.Publish(copy, "r1");
                File.Delete(Path.Combine(copy, "r1", "content", "payload.bin"));
                return ContentOrigins.Directory(id, copy);
            }
            var origin = MemoryOrigin.FromDirectory(id, root);
            switch (behavior)
            {
                case "Unavailable":
                    origin.FindOverride = (_, _) => Task.FromResult(ContentOriginAnswer.Unavailable("connection refused"));
                    break;
                case "NotFound":
                    origin.FindOverride = (_, _) => Task.FromResult(ContentOriginAnswer.NotFound("404 Not Found"));
                    break;
                case "Threw":
                    origin.FindOverride = (_, _) => throw new InvalidOperationException("origin bug");
                    break;
                case "MismatchedEntry":
                    origin.FindOverride = (query, _) => Task.FromResult(ContentOriginAnswer.Found(
                        new ContentOriginEntry(query.ContentSet, query.Target, "r9", null, "r9")));
                    break;
                case "WrongManifest":
                    origin.OpenOverride = (path, _) => path == "r1/transport.json"
                        ? Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes("{\"other\":true}"), false)) : null;
                    break;
                case "ManifestUnreachable":
                    origin.OpenOverride = (path, _) => path == "r1/transport.json"
                        ? throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "connection reset") : null;
                    break;
                case "Serves":
                    break;
                default:
                    throw new ArgumentException(behavior);
            }
            return origin;
        }

        [Test]
        public async Task OnlyPinnedOriginsWithoutAPin_EndNotFoundWithoutAnyQuery()
        {
            var origin = new MemoryOrigin("memory", new System.Collections.Generic.Dictionary<string, byte[]>());
            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(),
                new[] { new ContentAcquisitionOrigin(origin, ContentOriginTrust.PinnedOnly) }, _fixture.Store(), CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.NotFound));
            Assert.That(origin.FindCalls, Is.Zero);
            Assert.That(Outcomes(result), Is.EqualTo(new[] { "Target:PinRequired" }));
        }

        [Test]
        public async Task CorruptRoots_IsSweptAndTheTargetIsAcquired([Values] OriginKind kind)
        {
            // 壊れた roots.json は保護の意思を表さない確定した破損で、片付けの (5) が消して取得を止めない（S4-3c-2 の AC1、S4-3c-3 の AC9 (a)）。
            // 不合格例: 壊れた roots.json の InvalidManifest を、全ての取得元で数えて「整合性の失敗」で終わる。
            var first = _fixture.OriginRoot(1);
            var second = _fixture.OriginRoot(2);
            OriginFixture.Publish(first, "r1");
            OriginFixture.WriteHead(first, "r1");
            OriginFixture.Publish(second, "r1");
            Directory.CreateDirectory(Path.Combine(_fixture.CacheRoot, "control"));
            File.WriteAllText(Path.Combine(_fixture.CacheRoot, "control", "roots.json"), "{ broken");

            var result = await Acquire(OriginFixture.Create(kind, "o1", first), OriginFixture.Create(kind, "o2", second));

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(Outcomes(result), Is.EqualTo(new[] { "Target:Target", "Fetch:Installed" }));
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { "set/r1" }));
            Assert.That(File.Exists(Path.Combine(_fixture.CacheRoot, "control", "roots.json")), Is.False);
        }

        [Test]
        public async Task CapacityRemovedAnOldInstallThenBytesFailed_TheRemovalIsReportedAndNothingIsAdded([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r0", new string('x', 600));
            OriginFixture.WriteHead(root, "r0");
            Assert.That((await Acquire(OriginFixture.Create(kind, "o1", root))).State, Is.EqualTo(ContentAcquisitionState.Acquired));
            OriginFixture.Publish(root, "r1", new string('y', 600));
            OriginFixture.WriteHead(root, "r1");
            File.WriteAllText(Path.Combine(root, "r1", "content", "payload.bin"), new string('z', 600));

            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(budget: 2400),
                new[] { OriginFixture.Accept(OriginFixture.Create(kind, "o1", root)) }, _fixture.Store(), CancellationToken.None);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.IntegrityFailure), result.Reason);
            Assert.That(result.RemovedInstalls, Is.EqualTo(new[] { "set/r0" }));
            Assert.That(_fixture.Installed(), Is.Empty);
        }

        [Test]
        public async Task CorruptReceiptOfTheTarget_IsTheCacheSide([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            Assert.That((await Acquire(OriginFixture.Create(kind, "o1", root))).State, Is.EqualTo(ContentAcquisitionState.Acquired));
            File.WriteAllText(Path.Combine(_fixture.CacheRoot, "installed", "set", "r1", "receipt.json"), "{ broken");

            var result = await Acquire(OriginFixture.Create(kind, "o1", root));

            // 壊れた receipt は確定した破損で、同じ 1 回の取得の中で隔離して取り直す（S4-3c-2 の AC2）。
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Repaired, Is.True);
            Assert.That(result.Diagnostics, Has.Some.Contains("Quarantined"));
        }

        [Test]
        public async Task CacheLockHeld_EndsAsArrivalFailureWithoutTouchingTheCache([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            var store = _fixture.Store();
            ContentAcquisitionResult result;
            // 待ちの上限 0 で「待っても取れない」を即座に作る。
            using (ContentCacheTestWaiting.NoWait())
            using (store.AcquireTransaction())
                result = await ContentAcquisition.AcquireAsync(_fixture.Request(), new[] { OriginFixture.Accept(OriginFixture.Create(kind, "o1", root)) },
                    store, CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure));
            Assert.That(_fixture.Installed(), Is.Empty);
        }

        [Test]
        public async Task AnotherOperationInstalledTheTargetMeanwhile_IsAlreadyInstalledWithNoBytesOrigin()
        {
            // 段 2 の後（取得口を開く時）に、別の操作が同じ revision を同じ digest で入れる。installer は再利用で成功を返す。
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            // 別の操作の install は別の cache root で先に作り、取得口を開く時に同じ volume の rename で到着点へ入れる
            // （同期の待ちで main thread の継続を塞がない）。
            var otherCache = Path.Combine(_fixture.Root, "other-cache");
            var prepared = await ContentAcquisition.AcquireAsync(_fixture.Request(), new[] { OriginFixture.Accept(MemoryOrigin.FromDirectory("other", root)) },
                new ContentCacheStore(otherCache), CancellationToken.None);
            Assert.That(prepared.State, Is.EqualTo(ContentAcquisitionState.Acquired));
            var origin = MemoryOrigin.FromDirectory("memory", root);
            origin.OnOpenArtifacts = () =>
            {
                origin.OnOpenArtifacts = null;
                Directory.CreateDirectory(Path.Combine(_fixture.CacheRoot, "installed", "set"));
                Directory.Move(Path.Combine(otherCache, "installed", "set", "r1"), Path.Combine(_fixture.CacheRoot, "installed", "set", "r1"));
            };

            var result = await Acquire(origin);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled), result.Reason);
            Assert.That(result.BytesOriginId, Is.Null);
            Assert.That(result.Attempts.Last().Outcome, Is.EqualTo("AlreadyInstalled"));
            Assert.That(result.Attempts.Last().ReadManifest, Is.True);
        }

        // ─── LAN の取得元で足した物（進捗、どの thread でもよいこと、申告の食い違い、content fetch の取得物）───

        [Test]
        public async Task HeadDeclaresADigestTheManifestDoesNotHave_IsAnIntegrityFailure([Values] OriginKind kind)
        {
            var root = _fixture.OriginRoot(1);
            OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            OriginFixture.DeclareDigest(root, new string('d', 64));

            var result = await Acquire(OriginFixture.Create(kind, "o1", root));

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.IntegrityFailure), result.Reason);
            Assert.That(Outcomes(result), Is.EqualTo(new[] { "Target:Target", "Fetch:DigestMismatch" }));
            Assert.That(_fixture.Installed(), Is.Empty);
        }

        [Test]
        public async Task Progress_CountsDeliveredContentBytesPerOrigin_FromZero([Values] OriginKind kind)
        {
            var first = _fixture.OriginRoot(1);
            var second = _fixture.OriginRoot(2);
            const string payload = "a payload that is delivered in several reads";
            OriginFixture.Publish(first, "r1", payload);
            OriginFixture.WriteHead(first, "r1");
            OriginFixture.Publish(second, "r1", payload);
            // 先の取得元は同じ大きさで違う bytes を渡し、最後まで渡した後に整合性の失敗になる（次の取得元へ進む）。
            File.WriteAllText(Path.Combine(first, "r1", "content", "payload.bin"), payload.ToUpperInvariant());
            var reports = new List<ContentAcquisitionProgress>();
            var progress = new SyncProgress(reports.Add);

            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(),
                new[] { OriginFixture.Accept(OriginFixture.Create(kind, "o1", first)), OriginFixture.Accept(OriginFixture.Create(kind, "o2", second)) },
                _fixture.Store(), CancellationToken.None, progress);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            var total = Encoding.UTF8.GetByteCount(payload);
            Assert.That(reports.Select(x => x.TotalBytes).Distinct(), Is.EqualTo(new[] { (long)total }));
            var origins = reports.Select(x => x.OriginId).Distinct().ToArray();
            Assert.That(origins, Has.Length.EqualTo(2));
            foreach (var origin in origins)
            {
                var delivered = reports.Where(x => x.OriginId == origin).Select(x => x.DeliveredBytes).ToArray();
                Assert.That(delivered.First(), Is.Zero, "取得元ごとに 0 から数える");
                Assert.That(delivered, Is.Ordered, "取得元ごとに渡した bytes は減らない");
            }
            Assert.That(reports.Last().OriginId, Is.EqualTo(origins[1]));
            Assert.That(reports.Last().DeliveredBytes, Is.EqualTo(total), "最後の報告は全体の bytes");

            reports.Clear();
            var again = await ContentAcquisition.AcquireAsync(_fixture.Request(),
                new[] { OriginFixture.Accept(OriginFixture.Create(kind, "o1", first)) }, _fixture.Store(), CancellationToken.None, progress);
            Assert.That(again.State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled));
            Assert.That(reports, Is.Empty, "到着点に在る時は content の bytes を報告しない");
        }

        [Test]
        public async Task OnTheThreadPoolWithoutASynchronizationContext_TheRealAcquisitionInstalls()
        {
            var root = _fixture.OriginRoot(1);
            var digest = OriginFixture.Publish(root, "r1");
            OriginFixture.WriteHead(root, "r1");
            SynchronizationContext? context = new SynchronizationContext();

            var result = await Task.Run(() =>
            {
                context = SynchronizationContext.Current;
                return ContentAcquisition.AcquireAsync(_fixture.Request(), new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", root)) },
                    _fixture.Store(), CancellationToken.None);
            });

            Assert.That(context, Is.Null);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(result.ManifestSha256, Is.EqualTo(digest));
            Assert.That(_fixture.Installed(), Is.EqualTo(new[] { "set/r1" }));
        }

        [Test]
        public async Task ContentFetchLayout_AnswersAPinnedQueryOnly()
        {
            // Artifacts の content fetch の取得物（transport.json を root に持つ 1 revision の directory）を <root>/<revision>/ に置く。head は無い。
            var fetched = Path.Combine(_fixture.Root, "fetched");
            var pin = OriginFixture.Publish(fetched, "r7");
            var origin = OriginFixture.Accept(ContentOrigins.Directory("fetched", fetched));

            var pinned = await ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin("r7", pin)), new[] { origin }, _fixture.Store(),
                CancellationToken.None);
            Assert.That(pinned.State, Is.EqualTo(ContentAcquisitionState.Acquired), pinned.Reason);
            Assert.That(pinned.DigestAuthority, Is.EqualTo(ContentDigestAuthority.Pinned));
            Assert.That(pinned.ManifestSha256, Is.EqualTo(pin));

            var unpinnedCache = new ContentCacheStore(Path.Combine(_fixture.Root, "cache-unpinned"));
            var unpinned = await ContentAcquisition.AcquireAsync(_fixture.Request(), new[] { origin }, unpinnedCache, CancellationToken.None);
            Assert.That(unpinned.State, Is.EqualTo(ContentAcquisitionState.NotFound), unpinned.Reason);
        }

        private sealed class SyncProgress : IProgress<ContentAcquisitionProgress>
        {
            private readonly Action<ContentAcquisitionProgress> _report;
            internal SyncProgress(Action<ContentAcquisitionProgress> report) => _report = report;
            public void Report(ContentAcquisitionProgress value) => _report(value);
        }
    }
}
