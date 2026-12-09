#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
namespace OneStarMaker.Tests.BuildContent.Distribution
{
    public sealed class ContentInstallerTests
    {
        [Test]
        public async Task Install_HashMismatch_DoesNotPublishRevision()
        { var root = Path.Combine(Path.GetTempPath(), "osm-dist", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); try { var bytes = Encoding.UTF8.GetBytes("actual"); var manifest = new ContentTransportManifest { version = 1, product = "OneStarMaker", contentSet = "set", revision = "rev", target = "StandaloneWindows64-Player", unityVersion = "6000.6.9f1", rootSchemaVersion = 2, playerConfigSchemaVersion = 1, files = new[] { new ContentTransportFile { path = "payload.bin", size = bytes.Length, sha256 = new string('0', 64) } } }; var manifestBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest)); var digest = ContentDeliveryFiles.Sha256(manifestBytes); using var source = new MemorySource(new Dictionary<string, byte[]> { { "transport.json", manifestBytes }, { "content/payload.bin", bytes } }); var request = new ContentInstallRequest(digest, "set", "rev", "StandaloneWindows64-Player", "6000.6.9f1", 2, 1024 * 1024); Exception? failure = null; try { await new ContentInstaller(new ContentCacheStore(root)).InstallAsync(request, source, CancellationToken.None); } catch (Exception exception) { failure = exception; } Assert.That(failure, Is.TypeOf<ContentDeliveryException>()); var ex = (ContentDeliveryException)failure!; Assert.That(ex.Code, Is.EqualTo(ContentDeliveryFailureCode.IntegrityMismatch)); Assert.That(Directory.Exists(Path.Combine(root, "installed", "set", "rev")), Is.False); } finally { Directory.Delete(root, true); } }
        [Test]
        public async Task Install_ExistingRevisionDifferentDigest_LeavesFinalUnchanged()
        {
            // 同じ revision に別 digest を載せようとしても final は上書きせず、
            // 既存 entry は identity の衝突で、installer は置き換えずに InstallConflict で閉じる（S4-3c-2 の AC8）。
            var root = Path.Combine(Path.GetTempPath(), "osm-dist", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var payload = Encoding.UTF8.GetBytes("good");
                var first = await InstallRevision(root, payload, "rev");
                var installed = Path.Combine(root, "installed", "set", "rev", "content", "payload.bin");
                var original = File.ReadAllBytes(installed);
                Assert.That(first.AlreadyInstalled, Is.False);

                var mutated = Encoding.UTF8.GetBytes("evil");
                var error = await CaptureInstallFailure(root, mutated, "rev");
                Assert.That(error.Code, Is.EqualTo(ContentDeliveryFailureCode.InstallConflict));
                Assert.That(File.ReadAllBytes(installed), Is.EqualTo(original));
                var receipt = File.ReadAllText(Path.Combine(root, "installed", "set", "rev", "receipt.json"));
                Assert.That(receipt, Does.Contain(first.ManifestSha256));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public async Task Install_ExistingRevisionSameDigest_IgnoresMutatedSourceBytes()
        {
            // pin 済み digest の再利用は source の content 差し替えを読まず、installed bytes を残す。
            var root = Path.Combine(Path.GetTempPath(), "osm-dist", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var payload = Encoding.UTF8.GetBytes("good");
                var first = await InstallRevision(root, payload, "rev");
                var installed = Path.Combine(root, "installed", "set", "rev", "content", "payload.bin");
                var original = File.ReadAllBytes(installed);

                var originalTransport = File.ReadAllBytes(Path.Combine(root, "installed", "set", "rev", "transport.json"));
                using var mutated = new MemorySource(new Dictionary<string, byte[]>
                {
                    { "transport.json", originalTransport },
                    { "content/payload.bin", Encoding.UTF8.GetBytes("evil") },
                });
                var request = new ContentInstallRequest(first.ManifestSha256, "set", "rev",
                    "StandaloneWindows64-Player", "6000.6.9f1", 2, 1024 * 1024);
                var second = await new ContentInstaller(new ContentCacheStore(root))
                    .InstallAsync(request, mutated, CancellationToken.None);

                Assert.That(second.AlreadyInstalled, Is.True);
                Assert.That(File.ReadAllBytes(installed), Is.EqualTo(original));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        // 公開の移動と削除の移動は ContentStagingMove の規則を通る。注入するのは ContentStagingMove の内側の rename だけで、
        // 再試行の判定（一時的な失敗か、staging があり final が無いか、上限）は製品の code のまま走る。
        private const int AccessDenied = unchecked((int)0x80070005);

        private sealed class FlakyMove
        {
            public int Calls;
            public int TransientFailures;
            public Exception? Permanent;
            public bool CreateFinalBeforeFailing;
            public void Move(string staging, string final)
            {
                Calls++;
                if (Permanent != null) throw Permanent;
                if (Calls <= TransientFailures)
                {
                    if (CreateFinalBeforeFailing) Directory.CreateDirectory(final);
                    throw new IOException("Access to the path is denied (injected).", AccessDenied);
                }
                Directory.Move(staging, final);
            }
            public Action<string, string> Through() => (staging, final)
                => ContentStagingMove.Move(staging, final, Move, _ => { }, null, _ => { }, true);
        }

        [Test]
        public async Task Install_TransientMoveFailures_RetriesAndPublishes()
        {
            var root = NewRoot();
            try
            {
                var flaky = new FlakyMove { TransientFailures = 2 };
                var store = new ContentCacheStore(root) { MoveDirectory = flaky.Through() };
                var result = await InstallRevision(store, Encoding.UTF8.GetBytes("good"), "rev");
                Assert.That(result.AlreadyInstalled, Is.False);
                Assert.That(flaky.Calls, Is.EqualTo(3));
                Assert.That(File.Exists(Path.Combine(root, "installed", "set", "rev", "receipt.json")), Is.True);
                Assert.That(Directory.GetDirectories(Path.Combine(root, "staging")), Is.Empty);
            }
            finally { Directory.Delete(root, true); }
        }

        [Test]
        public async Task Install_PermanentMoveFailure_DoesNotRetryOrPublish()
        {
            var root = NewRoot();
            try
            {
                var flaky = new FlakyMove { Permanent = new IOException("not the same device (injected)", unchecked((int)0x80070011)) };
                var store = new ContentCacheStore(root) { MoveDirectory = flaky.Through() };
                var error = await CaptureInstallFailure(store, Encoding.UTF8.GetBytes("good"), "rev");
                Assert.That(error.Code, Is.EqualTo(ContentDeliveryFailureCode.IoFailure));
                Assert.That(flaky.Calls, Is.EqualTo(1));
                Assert.That(Directory.Exists(Path.Combine(root, "installed", "set", "rev")), Is.False);
                Assert.That(Directory.GetDirectories(Path.Combine(root, "staging")), Is.Empty);
            }
            finally { Directory.Delete(root, true); }
        }

        [Test]
        public async Task Install_TransientFailureWhenFinalAppears_DoesNotMoveAgain()
        {
            // 失敗の間に final が現れたら、その final の帰属を確かめられないので移し直さない（既にある final へ入れない）。
            var root = NewRoot();
            try
            {
                var flaky = new FlakyMove { TransientFailures = 1, CreateFinalBeforeFailing = true };
                var store = new ContentCacheStore(root) { MoveDirectory = flaky.Through() };
                var error = await CaptureInstallFailure(store, Encoding.UTF8.GetBytes("good"), "rev");
                Assert.That(error.Code, Is.EqualTo(ContentDeliveryFailureCode.IoFailure));
                Assert.That(flaky.Calls, Is.EqualTo(1));
                Assert.That(File.Exists(Path.Combine(root, "installed", "set", "rev", "receipt.json")), Is.False);
            }
            finally { Directory.Delete(root, true); }
        }

        [Test]
        public async Task Evict_TransientTombstoneMoveFailures_RetriesAndDeletes()
        {
            var root = NewRoot();
            try
            {
                await InstallRevision(new ContentCacheStore(root), Encoding.UTF8.GetBytes("old"), "rev");
                var flaky = new FlakyMove { TransientFailures = 3 };
                var store = new ContentCacheStore(root) { MoveDirectory = flaky.Through() };
                var results = store.Evict(0);
                Assert.That(results, Has.Count.EqualTo(1));
                Assert.That(results[0].Status, Is.EqualTo(ContentDeleteStatus.Deleted), results[0].Reason);
                Assert.That(flaky.Calls, Is.EqualTo(4));
                Assert.That(Directory.Exists(Path.Combine(root, "installed", "set", "rev")), Is.False);
            }
            finally { Directory.Delete(root, true); }
        }

        [Test]
        public async Task Evict_PermanentTombstoneMoveFailure_DoesNotRetry()
        {
            var root = NewRoot();
            try
            {
                await InstallRevision(new ContentCacheStore(root), Encoding.UTF8.GetBytes("old"), "rev");
                var flaky = new FlakyMove { Permanent = new IOException("default HResult (injected)") };
                var store = new ContentCacheStore(root) { MoveDirectory = flaky.Through() };
                // 削除できないと budget を満たせないので Evict は投げ、削除の結果を例外の Data に載せる。
                var failure = Assert.Throws<ContentDeliveryException>(() => store.Evict(0));
                var results = (ContentDeleteResult[])failure!.Data["DeletionResults"]!;
                Assert.That(results[0].Status, Is.EqualTo(ContentDeleteStatus.DeleteFailed));
                Assert.That(flaky.Calls, Is.EqualTo(1));
                Assert.That(Directory.Exists(Path.Combine(root, "installed", "set", "rev")), Is.True);
            }
            finally { Directory.Delete(root, true); }
        }

        private static string NewRoot()
        {
            var root = Path.Combine(Path.GetTempPath(), "osm-dist", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        private static Task<ContentInstallResult> InstallRevision(string root, byte[] payload, string revision)
            => InstallRevision(new ContentCacheStore(root), payload, revision);

        private static async Task<ContentInstallResult> InstallRevision(ContentCacheStore store, byte[] payload, string revision)
        {
            var manifest = CreateManifest(revision, payload);
            var manifestBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            var digest = ContentDeliveryFiles.Sha256(manifestBytes);
            using var source = new MemorySource(new Dictionary<string, byte[]>
            {
                { "transport.json", manifestBytes },
                { "content/payload.bin", payload },
            });
            var request = new ContentInstallRequest(digest, "set", revision,
                "StandaloneWindows64-Player", "6000.6.9f1", 2, 1024 * 1024);
            return await new ContentInstaller(store)
                .InstallAsync(request, source, CancellationToken.None);
        }

        private static Task<ContentDeliveryException> CaptureInstallFailure(string root, byte[] payload, string revision)
            => CaptureInstallFailure(new ContentCacheStore(root), payload, revision);

        private static async Task<ContentDeliveryException> CaptureInstallFailure(
            ContentCacheStore store, byte[] payload, string revision)
        {
            var manifest = CreateManifest(revision, payload);
            var manifestBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            var digest = ContentDeliveryFiles.Sha256(manifestBytes);
            using var source = new MemorySource(new Dictionary<string, byte[]>
            {
                { "transport.json", manifestBytes },
                { "content/payload.bin", payload },
            });
            var request = new ContentInstallRequest(digest, "set", revision,
                "StandaloneWindows64-Player", "6000.6.9f1", 2, 1024 * 1024);
            try
            {
                await new ContentInstaller(store)
                    .InstallAsync(request, source, CancellationToken.None);
            }
            catch (ContentDeliveryException exception)
            {
                return exception;
            }

            throw new AssertionException("expected ContentDeliveryException");
        }

        private static ContentTransportManifest CreateManifest(string revision, byte[] payload)
        {
            return new ContentTransportManifest
            {
                version = 1,
                product = "OneStarMaker",
                contentSet = "set",
                revision = revision,
                target = "StandaloneWindows64-Player",
                unityVersion = "6000.6.9f1",
                rootSchemaVersion = 2,
                playerConfigSchemaVersion = 1,
                files = new[]
                {
                    new ContentTransportFile
                    {
                        path = "payload.bin",
                        size = payload.Length,
                        sha256 = ContentDeliveryFiles.Sha256(payload),
                    },
                },
            };
        }

        private sealed class MemorySource : IContentArtifactSource
        {
            private readonly IReadOnlyDictionary<string, byte[]> _values;
            internal MemorySource(IReadOnlyDictionary<string, byte[]> values) => _values = values;
            public Task<Stream> OpenReadAsync(string path, CancellationToken ct)
            {
                ct.ThrowIfCancellationRequested();
                return Task.FromResult<Stream>(new MemoryStream(_values[path], false));
            }
            public void Dispose() { }
        }
    }
}
