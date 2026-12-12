#nullable enable

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// Player 自身の base の install（D-2・D-3・D-6）。要求の関数は値だけで、製品の install は一時 directory の合成の transport と実物の installer で、
    /// 待ちの関数は fake の install で確かめる。待ちは install の Task と token への反応だけで、時間の待ちを置かない（待ちの間隔は 0）。
    /// </summary>
    public sealed class PlayerBaseInstallTests
    {
        private const string Identity = "20261212T000000000Z-play";
        private const long Budget = 10L * 1024 * 1024 * 1024;
        /// <summary>取消が伝わらない誤りで止まり続けないための、取消の問い合わせの回数の上限。</summary>
        private const int MaxCancelQueries = 1000;
        /// <summary>
        /// 同じ目的の、待ちの loop の回数（loop の 1 回ごとに必ず呼ばれる表示の回数）の上限。製品が取消を 1 回受けた後に問い合わせを止めても、
        /// 取消が install に伝わらない誤りで loop が回り続けないよう、表示の側でも数えて止める。
        /// </summary>
        private const int MaxProgressCalls = 1000;

        private string _root = "";
        private string _cache = "";
        private string _transport = "";

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-pbi", Guid.NewGuid().ToString("N").Substring(0, 12));
            _cache = Path.Combine(_root, "cache");
            _transport = PlayerBaseInstall.TransportDirectoryOf(Path.Combine(_root, "playable"), Identity);
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private static PlayablePlayerChoice Player(string transportSha) =>
            PlayablePlayerLocator.Choose(new[] { new PlayablePlayerCandidate(Identity, @"D:\players\" + Identity, Identity, transportSha, true, null) });

        private static PlayerBaseInstallWaitPorts NoWait() => new() { PollInterval = TimeSpan.Zero };

        /// <summary>待ちの loop の回数を表示の呼び出しで数え、上限を超えたら AssertionException を投げる（投げた例外で待ちは <c>Failed</c> になる）。</summary>
        private static PlayerBaseInstallWaitPorts BoundedWait()
        {
            var ports = NoWait();
            var calls = 0;
            ports.ShowProgress = _ =>
            {
                if (++calls > MaxProgressCalls) throw new AssertionException("The wait kept looping; the cancel request never reached the install.");
            };
            return ports;
        }

        private PlayerBaseInstallResult InstallProduct(string receiptSha, Func<string, IContentArtifactSource>? openSource = null) =>
            PlayerBaseInstall.Install(_cache, PlayerBaseInstall.Request(Player(receiptSha), SampleGameBuildPurposes.SpringFull, Application.unityVersion, Budget),
                _transport, openSource ?? (directory => new LocalContentArtifactSource(directory)), NoWait());

        private PlayerBaseResolution Resolve(string receiptSha) =>
            PlayEntryCandidates.ResolvePlayerBase(_cache, SampleGameBuildPurposes.SpringFull, VerifyPlayLauncher.Target, Identity, receiptSha, _transport);

        private string RevisionRoot => Path.Combine(_cache, "installed", SampleGameBuildPurposes.SpringFull.Name, Identity);

        // ─── 要求（AC5） ───

        [Test]
        public void Request_UsesTheReceiptDigestTheIdentityAndTheDeclaration_WithoutReadingTheTransport()
        {
            // transport の directory は作らない（要求は transport の file を読まずに作る）。
            Assert.That(Directory.Exists(_transport), Is.False);
            var request = PlayerBaseInstall.Request(Player("receipt-sha"), SampleGameBuildPurposes.SpringFull, "6000.6.9f1", Budget);
            Assert.That(request.ManifestSha256, Is.EqualTo("receipt-sha"));
            Assert.That(request.Revision, Is.EqualTo(Identity));
            Assert.That(request.ContentSet, Is.EqualTo("spring-full"));
            Assert.That(request.Target, Is.EqualTo(VerifyPlayLauncher.Target));
            Assert.That(request.UnityVersion, Is.EqualTo("6000.6.9f1"));
            Assert.That(request.RootSchemaVersion, Is.EqualTo(VerifyPlayLauncher.RootSchemaVersion));
            Assert.That(request.DiskBudgetBytes, Is.EqualTo(Budget));
            Assert.That(request.Intent, Is.EqualTo(ContentAcquisitionIntent.Demand));
            Assert.That(request.ProtectedRevisions, Is.Empty);

            // transport に書き換えた transport.json が在っても、期待 digest は receipt の値のまま。
            WriteTransport();
            Assert.That(PlayerBaseInstall.Request(Player("receipt-sha"), SampleGameBuildPurposes.SpringFull, "6000.6.9f1", Budget).ManifestSha256,
                Is.EqualTo("receipt-sha"));
        }

        // ─── 製品の install（AC5。合成の transport と実物の installer） ───

        [Test]
        public void Install_FromTheTransportNextToThePlayer_IsResolvedAfterwards()
        {
            var sha = WriteTransport();
            Assert.That(Resolve(sha).Install, Is.Null);
            var result = InstallProduct(sha);
            Assert.That(result.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Installed), result.Reason);
            Assert.That(result.InstalledKind, Is.EqualTo("Installed"));
            var resolved = Resolve(sha);
            Assert.That(resolved.Install, Is.Not.Null, resolved.Failure);
            Assert.That(resolved.Install!.Revision, Is.EqualTo(Identity));
            Assert.That(resolved.Install.ManifestSha256, Is.EqualTo(sha));

            var again = InstallProduct(sha);
            Assert.That(again.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.AlreadyInstalled), again.Reason);
        }

        [Test]
        public void Install_WhenTheTransportDiffersFromTheReceiptDigest_FailsAndInstallsNothing()
        {
            WriteTransport();
            var receiptSha = new string('0', 64);
            var result = InstallProduct(receiptSha);
            Assert.That(result.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Failed));
            Assert.That(result.Reason, Is.Not.Empty);
            Assert.That(result.InstalledKind, Is.Empty);
            Assert.That(Directory.Exists(RevisionRoot), Is.False, "検証に落ちた transport を cache に入れない");
        }

        [Test]
        public void MissingTransport_IsNotInstalled_WithoutCreatingTheCacheRoot()
        {
            var result = InstallProduct(new string('a', 64));
            Assert.That(result.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.TransportMissing));
            Assert.That(result.Reason, Is.EqualTo(_transport));
            Assert.That(Directory.Exists(_cache), Is.False);
        }

        [Test]
        public void Install_FromTheMainThread_DoesNotNeedTheMainThread()
        {
            var sha = WriteTransport();
            // 同期 context がある thread で読まれたら faulted の Task を同期で返す取得元。install を main thread の上で始めると、
            // transport.json の読みがこの thread で走り、install が即座に失敗する。
            var original = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new SynchronizationContext());
            try
            {
                var result = InstallProduct(sha, directory => new ThreadPoolOnlySource(new LocalContentArtifactSource(directory)));
                Assert.That(result.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Installed), result.Reason);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(original);
            }
            Assert.That(Resolve(sha).Install, Is.Not.Null);
        }

        // ─── 待ち（AC6。fake の install） ───

        [Test]
        public void CancelDuringTheWait_CancelsTheToken_AndReportsCancelledAfterTheInstallEnds()
        {
            var install = new FakeInstall(onCancel: source => source.TrySetCanceled());
            var queries = 0;
            var ports = BoundedWait();
            ports.CancelRequested = () =>
            {
                if (++queries > MaxCancelQueries) throw new AssertionException("The cancel request never reached the install.");
                return true;
            };
            var result = PlayerBaseInstall.Wait(install.Start, ports);
            Assert.That(result.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Cancelled), result.Reason);
            Assert.That(result.InstalledKind, Is.Empty);
            Assert.That(install.Token.IsCancellationRequested, Is.True);
            Assert.That(install.Task!.IsCompleted, Is.True, "install の終わりを待ってから戻る");
        }

        [Test]
        public void CancelAfterTheInstallSucceeded_ReportsCancelledWithTheResult()
        {
            // installer は公開の段を取消なしで走らせるので、取消の後に成功が返りうる。
            var install = new FakeInstall(onCancel: source => source.TrySetResult(Result(existing: false)));
            var queries = 0;
            var ports = BoundedWait();
            ports.CancelRequested = () =>
            {
                if (++queries > MaxCancelQueries) throw new AssertionException("The cancel request never reached the install.");
                return true;
            };
            var result = PlayerBaseInstall.Wait(install.Start, ports);
            Assert.That(result.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Cancelled));
            Assert.That(result.InstalledKind, Is.EqualTo("Installed"));
            Assert.That(install.Token.IsCancellationRequested, Is.True);
        }

        [Test]
        public void ProgressThatThrows_StillCancelsWaitsAndClears()
        {
            var install = new FakeInstall(onCancel: source => source.TrySetCanceled());
            var cleared = 0;
            var ports = NoWait();
            ports.ShowProgress = _ => throw new InvalidOperationException("progress bar broke");
            ports.ClearProgress = () =>
            {
                Assert.That(install.Task!.IsCompleted, Is.True, "表示を消す前に install の終わりを待つ");
                cleared++;
            };
            var result = PlayerBaseInstall.Wait(install.Start, ports);
            Assert.That(result.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Failed));
            StringAssert.Contains("progress bar broke", result.Reason);
            Assert.That(install.Token.IsCancellationRequested, Is.True);
            Assert.That(install.Task!.IsCompleted, Is.True);
            Assert.That(cleared, Is.EqualTo(1));
        }

        [Test]
        public void InstallerExceptions_AreMappedToFailedOrCancelled()
        {
            var ports = NoWait();
            var delivery = PlayerBaseInstall.Wait(_ => Task.FromException<ContentInstallResult>(
                new ContentDeliveryException(ContentDeliveryFailureCode.IntegrityMismatch, "Transport manifest digest mismatch.")), ports);
            Assert.That(delivery.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Failed));
            StringAssert.Contains("IntegrityMismatch", delivery.Reason);

            var other = PlayerBaseInstall.Wait(_ => Task.FromException<ContentInstallResult>(new NotSupportedException("odd")), ports);
            Assert.That(other.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Failed));
            StringAssert.Contains("NotSupportedException: odd", other.Reason);

            var cancelled = PlayerBaseInstall.Wait(_ => Task.FromException<ContentInstallResult>(new OperationCanceledException()), ports);
            Assert.That(cancelled.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.Cancelled));

            var done = PlayerBaseInstall.Wait(_ => Task.FromResult(Result(existing: true)), ports);
            Assert.That(done.Outcome, Is.EqualTo(PlayerBaseInstallOutcome.AlreadyInstalled));
        }

        // ─── 補助 ───

        private static ContentInstallResult Result(bool existing) =>
            new(@"D:\cache\installed\spring-full\" + Identity, @"D:\cache\installed\spring-full\" + Identity + @"\content",
                new ValidatedContentManifest("manifest-sha", new ContentTransportManifest { contentSet = "spring-full", revision = Identity, target = "t" },
                    Array.Empty<ContentTransportFile>(), 0), existing);

        /// <summary>token の取消を受けた時だけ終わる install（<paramref name="onCancel"/> が終わり方を決める）。</summary>
        private sealed class FakeInstall
        {
            private readonly Action<TaskCompletionSource<ContentInstallResult>> _onCancel;
            internal FakeInstall(Action<TaskCompletionSource<ContentInstallResult>> onCancel) => _onCancel = onCancel;
            internal CancellationToken Token { get; private set; }
            internal Task<ContentInstallResult>? Task { get; private set; }

            internal Task<ContentInstallResult> Start(CancellationToken token)
            {
                Token = token;
                var source = new TaskCompletionSource<ContentInstallResult>();
                token.Register(() => _onCancel(source));
                Task = source.Task;
                return source.Task;
            }
        }

        /// <summary>同期 context がある thread で読まれたら faulted の Task を同期で返す取得元。</summary>
        private sealed class ThreadPoolOnlySource : IContentArtifactSource
        {
            private readonly IContentArtifactSource _inner;
            internal ThreadPoolOnlySource(IContentArtifactSource inner) => _inner = inner;

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken) =>
                SynchronizationContext.Current != null
                    ? Task.FromException<Stream>(new InvalidOperationException("The install read " + relativePath + " on a thread with a synchronization context."))
                    : _inner.OpenReadAsync(relativePath, cancellationToken);

            public void Dispose() => _inner.Dispose();
        }

        /// <summary>Player と一緒に出る transport と同じ形の合成の transport（宣言 spring-full）を書き、<c>transport.json</c> の SHA-256 を返す。</summary>
        private string WriteTransport()
        {
            Directory.CreateDirectory(Path.Combine(_transport, "content"));
            var payload = Encoding.UTF8.GetBytes("player base payload");
            File.WriteAllBytes(Path.Combine(_transport, "content", "payload.bin"), payload);
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = "spring-full", revision = Identity,
                target = VerifyPlayLauncher.Target, unityVersion = Application.unityVersion,
                rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = Sha(payload) } },
                declaration = new ContentManifestDeclaration
                {
                    name = "spring-full", representation = "Full",
                    runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "world:cellCompanionSet", value = "Full" } },
                },
            };
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            File.WriteAllBytes(Path.Combine(_transport, "transport.json"), bytes);
            return Sha(bytes);
        }

        private static string Sha(byte[] value)
        {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(value)).Replace("-", "").ToLowerInvariant();
        }
    }
}
