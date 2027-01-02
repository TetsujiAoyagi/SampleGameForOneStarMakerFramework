#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    public sealed class ContentDeliveryFailureMatrixTests
    {
        private const string Target = "StandaloneWindows64-Player";
        private const string PlaceholderHash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        // Unity の版は照合しないので、互換の不一致は root schema の版だけで起きる。manifest 2・要求 3 は要求との照合で、
        // manifest 3・要求 3 は runtime の知る版との照合で拒む（どちらも CompatibilityMismatch）。
        [TestCase("set", "other", Target, 2, 2, ContentDeliveryFailureCode.IdentityMismatch)]
        [TestCase("set", "revision", "OtherTarget", 2, 2, ContentDeliveryFailureCode.TargetMismatch)]
        [TestCase("set", "revision", Target, 2, 3, ContentDeliveryFailureCode.CompatibilityMismatch)]
        [TestCase("set", "revision", Target, 3, 3, ContentDeliveryFailureCode.CompatibilityMismatch)]
        public void ManifestMismatch_ReturnsStructuredFailure(
            string set, string revision, string target, int manifestRootSchema, int requestRootSchema, ContentDeliveryFailureCode expected)
        {
            var request = new ContentInstallRequest(PlaceholderHash, set, revision, target, requestRootSchema, 100);
            var manifest = CreateManifest();
            manifest.rootSchemaVersion = manifestRootSchema;
            var error = Assert.Throws<ContentDeliveryException>(
                () => ContentManifestValidation.Validate(manifest, PlaceholderHash, request));
            Assert.That(error!.Code, Is.EqualTo(expected));
        }

        [Test]
        public void CacheTransaction_ConcurrentInspectorReturnsBusy()
        {
            var root = CreateTemporaryDirectory();
            try
            {
                var store = new ContentCacheStore(root);
                // 待ちの上限 0 で今の期待（即座に Busy）を保つ。上限まで待つ形は ContentCacheConcurrencyTests の AC2。
                using (ContentCacheTestWaiting.NoWait())
                using (store.AcquireTransaction())
                {
                    var error = Assert.Throws<ContentDeliveryException>(() => store.Inspect());
                    Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.Busy));
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void CorruptReceipt_IsQuarantinedBySweepInsteadOfStoppingEviction()
        {
            // 壊れた receipt（構文の誤り）は確定した破損で、片付けが隔離する。関係の無い確保を止めない（S4-3c-2 の AC1・AC3）。
            var root = CreateTemporaryDirectory();
            try
            {
                var revisionRoot = Path.Combine(root, "installed", "set", "revision");
                Directory.CreateDirectory(revisionRoot);
                File.WriteAllText(Path.Combine(revisionRoot, "receipt.json"), "{");
                var results = new ContentCacheStore(root).Evict(0);
                Assert.That(results.Single(x => x.Area == ContentCacheArea.Installed).Status, Is.EqualTo(ContentDeleteStatus.Deleted));
                Assert.That(Directory.Exists(revisionRoot), Is.False);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void ReadLease_BlocksDeleteAndReleaseAllowsRetry()
        {
            var parent = CreateTemporaryDirectory();
            var contentPath = Path.Combine(parent, "content");
            Directory.CreateDirectory(contentPath);
            try
            {
                using (ContentRevisionGate.AcquireRead("revision", Target, contentPath))
                {
                    Assert.That(
                        ContentRevisionGate.TryAcquireDelete("revision", Target, contentPath, out _, out var rejection),
                        Is.False);
                    Assert.That(rejection, Is.EqualTo(ContentDirectoryFailureCode.RevisionBusy));
                }

                Assert.That(
                    ContentRevisionGate.TryAcquireDelete("revision", Target, contentPath, out var lease, out _),
                    Is.True);
                lease!.Dispose();
            }
            finally
            {
                Directory.Delete(parent, true);
            }
        }

        [Test]
        public void DeleteFailure_LeavesOwnedTombstoneAndNextEvictionRetriesCleanup()
        {
            var root = CreateTemporaryDirectory();
            try
            {
                var revisionRoot = Path.Combine(root, "installed", "set", "revision");
                var contentPath = Path.Combine(revisionRoot, "content");
                Directory.CreateDirectory(contentPath);
                var heldPath = Path.Combine(contentPath, "held.bin");
                File.WriteAllText(heldPath, "bytes");
                File.SetAttributes(heldPath, FileAttributes.ReadOnly);
                ContentDeliveryFiles.WriteJson(
                    Path.Combine(revisionRoot, "receipt.json"),
                    new ContentInstallReceipt
                    {
                        contentSet = "set",
                        revision = "revision",
                        target = Target,
                        manifestSha256 = PlaceholderHash,
                        installedUtc = DateTime.UtcNow.ToString("O"),
                    });
                var store = new ContentCacheStore(root);

                var failure = Assert.Throws<ContentDeliveryException>(() => store.Evict(0));
                Assert.That(failure!.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));

                // 残った tombstone は同じ identity の確保を拒まない（S4-3c-2 の A1-6）。消せない間は DeleteFailed で残り続ける。
                using (store.AcquireTransaction())
                    Assert.DoesNotThrow(() => store.EnsureCapacityUnsafe(0, long.MaxValue, "set", "revision"));
                Assert.That(Directory.GetDirectories(Path.Combine(root, "tombstone")), Is.Not.Empty);

                // Windows の recursive delete は read-only file を物理削除できない。
                // 属性を戻した後の明示 retry だけが tombstone cleanup を完了する。
                var tombstoneFile = Directory.GetFiles(
                    Path.Combine(root, "tombstone"), "held.bin", SearchOption.AllDirectories)[0];
                File.SetAttributes(tombstoneFile, FileAttributes.Normal);

                var retry = store.Evict(0);
                Assert.That(retry, Has.Some.Property("Status").EqualTo(ContentDeleteStatus.Deleted));
                Assert.That(Directory.GetDirectories(Path.Combine(root, "tombstone")), Is.Empty);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                        File.SetAttributes(file, FileAttributes.Normal);
                    Directory.Delete(root, true);
                }
            }
        }

        [TestCase("wrong-cache", "digest", "set")]
        [TestCase("cache", "wrong-digest", "set")]
        [TestCase("cache", "digest", "wrong-set")]
        public void ValidateInstalled_WrongAuthorityInput_IsRejected(
            string cacheChoice, string digestChoice, string setChoice)
        {
            var parent = CreateTemporaryDirectory();
            try
            {
                var cacheRoot = Path.Combine(parent, "cache");
                var fixture = CreateInstalled(cacheRoot, Array.Empty<ContentSourceFile>());
                var selectedRoot = cacheChoice == "cache" ? cacheRoot : Path.Combine(parent, "other-cache");
                var digest = digestChoice == "digest" ? fixture.Digest : new string('f', 64);
                var contentSet = setChoice == "set" ? "set" : "other";

                var error = Assert.Throws<ContentDeliveryException>(
                    () => new ContentCacheStore(selectedRoot).ValidateInstalled(
                        fixture.Root, digest, contentSet, "revision", Target));

                Assert.That(
                    error!.Code,
                    Is.EqualTo(ContentDeliveryFailureCode.InstallConflict)
                        .Or.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
            }
            finally
            {
                Directory.Delete(parent, true);
            }
        }

        [Test]
        public async Task InstallFailure_WithStagingCleanupFailure_PreservesPrimaryAndReportsPath()
        {
            var cacheRoot = CreateTemporaryDirectory();
            var payload = Encoding.UTF8.GetBytes("actual");
            var manifest = CreateManifest();
            manifest.files[0].size = payload.Length;
            manifest.files[0].sha256 = new string('0', 64);
            var manifestBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            var digest = Hash(manifestBytes);
            using var source = new CleanupBlockingSource(cacheRoot, manifestBytes, payload);
            try
            {
                var request = new ContentInstallRequest(digest, "set", "revision", Target, 2, 1024 * 1024);

                var error = await CaptureException<ContentDeliveryException>(async () =>
                    await new ContentInstaller(new ContentCacheStore(cacheRoot)).InstallAsync(
                        request, source, CancellationToken.None));

                Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
                Assert.That(error.Data["ContentDeliveryCleanupFailure"], Is.TypeOf<IOException>());
                var staging = error.Data["ContentDeliveryStagingPath"] as string;
                Assert.That(staging, Is.Not.Null.And.Not.Empty);
                Assert.That(Directory.Exists(staging!), Is.True);
            }
            finally
            {
                source.Dispose();
                if (Directory.Exists(cacheRoot)) Directory.Delete(cacheRoot, true);
            }
        }

        [Test]
        public void ValidateInstalled_ResultDoesNotAuthorizeRegistrationAfterDeletion()
        {
            var cacheRoot = CreateTemporaryDirectory();
            try
            {
                var fixture = CreateInstalled(cacheRoot, Array.Empty<ContentSourceFile>());
                var installed = new ContentCacheStore(cacheRoot).ValidateInstalled(
                    fixture.Root, fixture.Digest, "set", "revision", Target);
                Directory.Delete(installed.RevisionRoot, true);

                var error = Assert.Throws<ContentDirectoryException>(
                    () => ContentDirectorySession.Register(installed.ContentPath, "revision", Target, null!));
                Assert.That(error!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            }
            finally
            {
                if (Directory.Exists(cacheRoot))
                {
                    Directory.Delete(cacheRoot, true);
                }
            }
        }

        [Test]
        public void InspectInstalled_ReportsMissingAndChangedWithoutInvalidatingInstall()
        {
            var cacheRoot = CreateTemporaryDirectory();
            var projectRoot = CreateTemporaryDirectory();
            try
            {
                Directory.CreateDirectory(Path.Combine(projectRoot, "Assets"));
                File.WriteAllText(Path.Combine(projectRoot, "Assets", "changed.txt"), "new");
                var sources = new[]
                {
                    new ContentSourceFile
                    {
                        path = "Assets/missing.txt",
                        sha256 = Hash(Encoding.UTF8.GetBytes("missing")),
                    },
                    new ContentSourceFile
                    {
                        path = "Assets/changed.txt",
                        sha256 = Hash(Encoding.UTF8.GetBytes("old")),
                    },
                };
                var fixture = CreateInstalled(cacheRoot, sources);
                var installed = new ContentCacheStore(cacheRoot).ValidateInstalled(
                    fixture.Root, fixture.Digest, "set", "revision", Target);

                var advice = ContentSourceAdvisor.InspectInstalled(installed, projectRoot);
                Assert.That(advice.Status, Is.EqualTo(ContentSourceStatus.Missing));
                Assert.That(advice.Paths, Does.Contain("Assets/missing.txt"));
                Assert.That(Directory.Exists(installed.RevisionRoot), Is.True, "source 診断は成果物を破棄しない");

                File.WriteAllText(Path.Combine(projectRoot, "Assets", "missing.txt"), "missing");
                advice = ContentSourceAdvisor.InspectInstalled(installed, projectRoot);
                Assert.That(advice.Status, Is.EqualTo(ContentSourceStatus.Changed));
                Assert.That(advice.Paths, Does.Contain("Assets/changed.txt"));
            }
            finally
            {
                Directory.Delete(cacheRoot, true);
                Directory.Delete(projectRoot, true);
            }
        }

        [Test]
        public void InspectInstalled_TamperedSourceFiles_IsRejectedBeforeSourceInspection()
        {
            var cacheRoot = CreateTemporaryDirectory();
            var projectRoot = CreateTemporaryDirectory();
            try
            {
                var fixture = CreateInstalled(
                    cacheRoot,
                    new[] { new ContentSourceFile { path = "Assets/source.txt", sha256 = PlaceholderHash } });
                var installed = new ContentCacheStore(cacheRoot).ValidateInstalled(
                    fixture.Root, fixture.Digest, "set", "revision", Target);
                var manifest = CreateManifest();
                manifest.sourceFiles = new[]
                {
                    new ContentSourceFile { path = "../outside.txt", sha256 = PlaceholderHash },
                };
                File.WriteAllText(Path.Combine(fixture.Root, "transport.json"), JsonUtility.ToJson(manifest));

                var error = Assert.Throws<ContentDeliveryException>(
                    () => ContentSourceAdvisor.InspectInstalled(installed, projectRoot));
                Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch));
            }
            finally
            {
                Directory.Delete(cacheRoot, true);
                Directory.Delete(projectRoot, true);
            }
        }

        [Test]
        public void InspectInstalled_InvalidSourceFilesCannotProduceInstalledAuthority()
        {
            var cacheRoot = CreateTemporaryDirectory();
            try
            {
                var fixture = CreateInstalled(
                    cacheRoot,
                    new[] { new ContentSourceFile { path = "../outside.txt", sha256 = PlaceholderHash } });

                var error = Assert.Throws<ContentDeliveryException>(
                    () => new ContentCacheStore(cacheRoot).ValidateInstalled(
                        fixture.Root, fixture.Digest, "set", "revision", Target));

                Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.InvalidManifest));
            }
            finally
            {
                Directory.Delete(cacheRoot, true);
            }
        }

        [Test]
        public void VerificationToReservationGap_DeleteCanWinButNativeRegistrationDoesNotStart()
        {
            var root = CreateTemporaryDirectory();
            try
            {
                var fixture = CreateInstalled(root, Array.Empty<ContentSourceFile>());
                var verified = InstalledRevisionVerifier.Verify(
                    fixture.Root, fixture.Digest, "set", "revision", Target);
                Assert.That(
                    ContentRevisionGate.TryAcquireDelete("revision", Target, verified.ContentPath, out var deletion, out _),
                    Is.True);
                Directory.Delete(fixture.Root, true);
                deletion!.Dispose();

                var backend = new TrackingNativeDirectory();
                var error = Assert.Throws<ContentDirectoryException>(
                    () => ContentDirectorySession.RegisterVerified(verified, backend));
                Assert.That(error!.Code, Is.EqualTo(ContentDirectoryFailureCode.RegistrationFailed));
                Assert.That(error.InnerException, Is.TypeOf<ContentDeliveryException>());
                Assert.That(backend.RegisterCalls, Is.Zero,
                    "予約後の managed metadata 再検証が失敗した場合は native 登録へ進まない");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static InstalledFixture CreateInstalled(string cacheRoot, ContentSourceFile[] sources)
        {
            var revisionRoot = Path.Combine(cacheRoot, "installed", "set", "revision");
            var contentPath = Path.Combine(revisionRoot, "content");
            Directory.CreateDirectory(contentPath);
            var payload = new byte[] { 1 };
            File.WriteAllBytes(Path.Combine(contentPath, "file"), payload);
            var manifest = CreateManifest();
            manifest.files[0].sha256 = Hash(payload);
            manifest.sourceFiles = sources;
            var manifestBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            var digest = Hash(manifestBytes);
            File.WriteAllBytes(Path.Combine(revisionRoot, "transport.json"), manifestBytes);
            ContentDeliveryFiles.WriteJson(
                Path.Combine(revisionRoot, "receipt.json"),
                new ContentInstallReceipt
                {
                    version = 1,
                    manifestSha256 = digest,
                    contentSet = "set",
                    revision = "revision",
                    target = Target,
                    installedUtc = DateTime.UtcNow.ToString("O"),
                });
            return new InstalledFixture(revisionRoot, digest);
        }

        private static ContentTransportManifest CreateManifest()
        {
            return new ContentTransportManifest
            {
                version = 1,
                product = "OneStarMaker",
                contentSet = "set",
                revision = "revision",
                target = Target,
                unityVersion = "6000.6.9f1",
                rootSchemaVersion = 2,
                playerConfigSchemaVersion = 1,
                files = new[]
                {
                    new ContentTransportFile { path = "file", size = 1, sha256 = PlaceholderHash },
                },
                sourceFiles = Array.Empty<ContentSourceFile>(),
            };
        }

        private static string Hash(byte[] bytes)
        {
            return ContentDeliveryFiles.Sha256(bytes);
        }

        private static async Task<TException> CaptureException<TException>(Func<Task> action)
            where TException : Exception
        {
            Exception? failure = null;
            try { await action(); }
            catch (Exception exception) { failure = exception; }
            Assert.That(failure, Is.InstanceOf<TException>());
            return (TException)failure!;
        }

        private static string CreateTemporaryDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "osm-dist-matrix", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private readonly struct InstalledFixture
        {
            internal InstalledFixture(string root, string digest)
            {
                Root = root;
                Digest = digest;
            }

            internal string Root { get; }

            internal string Digest { get; }
        }

        private sealed class CleanupBlockingSource : IContentArtifactSource
        {
            private readonly string _cacheRoot;
            private readonly IReadOnlyDictionary<string, byte[]> _values;
            private FileStream? _heldMarker;

            internal CleanupBlockingSource(string cacheRoot, byte[] manifest, byte[] payload)
            {
                _cacheRoot = cacheRoot;
                _values = new Dictionary<string, byte[]>
                {
                    { "transport.json", manifest },
                    { "content/file", payload },
                };
            }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (relativePath == "content/file")
                {
                    var stagingRoot = Path.Combine(_cacheRoot, "staging");
                    var staging = Directory.GetDirectories(stagingRoot)[0];
                    _heldMarker = new FileStream(Path.Combine(staging, "staging-owner.json"),
                        FileMode.Open, FileAccess.Read, FileShare.Read);
                }
                return Task.FromResult<Stream>(new MemoryStream(_values[relativePath], writable: false));
            }

            public void Dispose()
            {
                _heldMarker?.Dispose();
                _heldMarker = null;
            }
        }

        private sealed class TrackingNativeDirectory : IContentNativeDirectory
        {
            internal int RegisterCalls { get; private set; }

            public bool Register(string path)
            {
                RegisterCalls++;
                return true;
            }

            public BuildContentRoot[] GetRoots() => throw new InvalidOperationException();
            public void Unregister() => throw new InvalidOperationException();
            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry)
                where T : UnityEngine.Object => throw new InvalidOperationException();
            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode) =>
                throw new InvalidOperationException();
            public UniTask<IContentInstanceToken> InstantiateAsync(
                BuildContentEntry entry, Transform? parent, bool worldSpace) =>
                throw new InvalidOperationException();
            public void Release(IContentAssetToken asset) => throw new InvalidOperationException();
            public UniTask UnloadSceneAsync(IContentSceneToken scene) => throw new InvalidOperationException();
        }
    }
}
