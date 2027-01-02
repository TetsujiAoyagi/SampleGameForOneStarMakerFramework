#nullable enable

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Tests.Editor.Build.Units;
using Unity.Loading;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    public sealed partial class ContentDirectorySessionTests
    {
        [Test, Timeout(60000)]
        public async Task RetentionSnapshotDistinguishesUnavailableLiveAndClosed()
        {
            var assets = new AssetManagement();
            Assert.That(assets.CaptureRetention().DirectoryAttached, Is.False);
            Assert.That(assets.CaptureRetention().Directory, Is.Null);
            assets.InstallContentDirectory(new FakeDirectoryPort());
            Assert.That(assets.CaptureRetention().DirectoryAttached, Is.True);
            Assert.That(assets.CaptureRetention().Directory, Is.Null);
            assets.CompleteContentDirectoryPlayStop();
            Assert.That(assets.CaptureRetention().DirectoryAttached, Is.False);

            var path = Path.Combine(Path.GetTempPath(), "osm-retention-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var source = AssetDatabase.LoadMainAssetAtPath("Assets/TutorialInfo/Icons/URP.png");
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out var guid, out long fileId), Is.True);
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            root.Initialize("build", "StandaloneWindows64", new[] {
                new BuildContentEntry("object", "stable", "Full",
                    new Loadable<UnityEngine.Object>(LoadableObjectIdEditorUtility.CreateLoadableObjectId(source)), guid, fileId)
            });
            var texture = new Texture2D(1, 1);
            var native = new FakeNativeDirectory(root)
            {
                ObjectResult = new FakeAsset(texture), FailReleaseCount = 1, FailUnregisterCount = 1,
            };
            try
            {
                var session = ContentDirectorySession.Register(path, "build", "StandaloneWindows64", native);
                assets.InstallContentDirectory(session);
                var empty = assets.CaptureRetention().Directory!.Value;
                Assert.That((empty.State, empty.LiveTokens, empty.RegisteredSessions, empty.UnreleasedLayers,
                    empty.ReservationReturnConfirmed), Is.EqualTo((DirectoryRetentionState.Accepting, 0, 1, 1, false)));
                var handle = await assets.LoadContentAssetAsync<Texture2D>("object", "Full", AssetOwner.Manual);
                Assert.That(assets.CaptureRetention().Directory!.Value.LiveTokens, Is.EqualTo(1));

                var busy = Assert.ThrowsAsync<ContentDirectoryException>(async () => await assets.CloseContentDirectoryAsync());
                Assert.That(busy!.Code, Is.EqualTo(ContentDirectoryFailureCode.ResourcesInUse));
                Assert.That(assets.CaptureRetention().Directory!.Value.State, Is.EqualTo(DirectoryRetentionState.Stopping));
                assets.Release(handle);
                var releaseFailed = assets.CaptureRetention().Directory!.Value;
                Assert.That((releaseFailed.LiveTokens, releaseFailed.FailedCleanups), Is.EqualTo((1, 1)));
                var closeFailed = Assert.ThrowsAsync<ContentDirectoryException>(async () => await assets.CloseContentDirectoryAsync());
                Assert.That(closeFailed!.Code, Is.EqualTo(ContentDirectoryFailureCode.OperationFailed));
                var failure = assets.CaptureRetention().Directory!.Value;
                Assert.That((failure.State, failure.LiveTokens, failure.RegisteredSessions, failure.UnreleasedLayers,
                    failure.ReservationReturnConfirmed), Is.EqualTo((DirectoryRetentionState.CloseFailed, 0, 1, 1, false)));
                Assert.That((native.ReleaseCount, native.UnregisterCount), Is.EqualTo((2, 1)));
                Assert.That(failure.FailedCleanups, Is.Zero);

                await session.CloseAsync();
                var closed = assets.CaptureRetention().Directory!.Value;
                Assert.That((closed.State, closed.RegisteredSessions, closed.UnreleasedLayers, closed.ReservationReturnConfirmed),
                    Is.EqualTo((DirectoryRetentionState.Closed, 0, 0, true)));
                await assets.CloseContentDirectoryAsync();
                Assert.That(assets.CaptureRetention().DirectoryAttached, Is.False);
                Assert.That(native.UnregisterCount, Is.EqualTo(2));
            }
            finally
            {
                assets.ReleaseAll();
                assets.CompleteContentDirectoryPlayStop();
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(root);
                Directory.Delete(path);
            }

            await UnitDemandHarness.WithAsync(async h =>
            {
                h.Start(new[] { "common", "boot" }, clock: UnitDemandHarness.FrozenClock);
                var gate = h.Origin.Gate(p => p.StartsWith(UnitRegistrationFixture.Identity("group") + "/content/", StringComparison.Ordinal));
                ContentUnitStartup.StartPrefetch(h.Session);
                // Only an uninstalled group opens the gate. A worker that ends first would leave this wait unfinished.
                var workerDone = h.Supply.WhenWorkerDoneAsync().AsTask();
                Assert.That(await Task.WhenAny(gate.Blocked, workerDone), Is.SameAs(gate.Blocked),
                    "the prefetch worker ended before it opened the group content");
                Assert.That(h.Supply.IsWorkerRunning, Is.True);
                Assert.That(h.Assets.CaptureRetention().Directory!.Value.PendingOperations, Is.Zero);
                h.Session.BeginStop();
                Assert.That(h.Assets.CaptureRetention().Directory!.Value.State, Is.EqualTo(DirectoryRetentionState.Stopping));
                await h.Assets.CloseContentDirectoryAsync();
                Assert.That(h.Supply.IsWorkerRunning, Is.False);
                Assert.That(h.Assets.CaptureRetention().DirectoryAttached, Is.False);
            }, new[] { "boot" });
        }

        [Test]
        public async Task RetentionSnapshotPreservesFailedAndCanceledCleanup()
        {
            var failedReturn = new DirectoryRetention(0, 0, 0, 0,
                reservationReturnConfirmed: false, closeFailed: true, faulted: true, accepting: false);
            Assert.That(failedReturn.State, Is.EqualTo(DirectoryRetentionState.CloseFailed));
            Assert.That(failedReturn.RegisteredSessions, Is.Zero);
            Assert.That(failedReturn.ReservationReturnConfirmed, Is.False);
            var fault = new DirectoryRetention(0, 2, 0, 0,
                reservationReturnConfirmed: false, closeFailed: false, faulted: true, accepting: false);
            Assert.That(fault.State, Is.EqualTo(DirectoryRetentionState.Faulted));

            var path = Path.Combine(Path.GetTempPath(), "osm-retention-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            var root = CreateRoot();
            var native = new FakeNativeDirectory(root) { FailUnloadCount = 2 };
            var assets = new AssetManagement();
            try
            {
                var session = ContentDirectorySession.Register(path, "build", "StandaloneWindows64", native);
                assets.InstallContentDirectory(session);
                using var cts = new CancellationTokenSource();
                var load = session.LoadSceneAsync("scene", "Full", default, cts.Token).AsTask();
                cts.Cancel();
                try { await load; Assert.Fail("Cancelled caller returned a scene."); }
                catch (OperationCanceledException) { }
                var pending = assets.CaptureRetention().Directory!.Value;
                Assert.That((pending.LiveTokens, pending.PendingOperations, pending.FailedCleanups), Is.EqualTo((0, 1, 0)));
                native.SceneResult.TrySetResult(new FakeScene());
                var failed = assets.CaptureRetention().Directory!.Value;
                Assert.That((failed.LiveTokens, failed.PendingOperations, failed.FailedCleanups), Is.EqualTo((0, 0, 1)));
                Assert.That(native.UnloadCount, Is.EqualTo(1));

                var close = Assert.ThrowsAsync<ContentDirectoryException>(async () => await assets.CloseContentDirectoryAsync());
                Assert.That(close!.Code, Is.EqualTo(ContentDirectoryFailureCode.OperationFailed));
                var retained = assets.CaptureRetention().Directory!.Value;
                Assert.That((retained.State, retained.FailedCleanups, retained.RegisteredSessions),
                    Is.EqualTo((DirectoryRetentionState.Stopping, 1, 1)));
                Assert.That((native.UnloadCount, native.UnregisterCount), Is.EqualTo((2, 0)));
                await assets.CloseContentDirectoryAsync();
                Assert.That((native.UnloadCount, native.UnregisterCount), Is.EqualTo((3, 1)));
                Assert.That(assets.CaptureRetention().DirectoryAttached, Is.False);
            }
            finally
            {
                assets.CompleteContentDirectoryPlayStop();
                UnityEngine.Object.DestroyImmediate(root);
                Directory.Delete(path);
            }
        }
    }
}
