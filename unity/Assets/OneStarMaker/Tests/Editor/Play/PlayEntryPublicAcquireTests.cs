#nullable enable

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Play;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.Editor.Play
{
    public sealed class PlayEntryPublicAcquireTests
    {
        [Test]
        public async Task CancelRejectsStaleIdAndCancelsCurrentIdOnce()
        {
            var root = Path.Combine(Path.GetTempPath(), "osm-acquire", Guid.NewGuid().ToString("N"));
            var host = new PlayEntryHost(PlayHostDiscoveryTests.Definition());
            var cancellations = 0;
            var first = new TaskCompletionSource<ContentHeld<ContentAcquisitionResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var second = new TaskCompletionSource<ContentHeld<ContentAcquisitionResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            ContentAcquirePorts Ports(bool waitForCancel) => new(
                () => null,
                () => new ContentAcquireSettings(root, 4096, "harbor", root, "",
                    Array.Empty<ContentAcquisitionOrigin>(), "", Array.Empty<string>(), host: host),
                () => DateTime.UtcNow, _ => { },
                async (_, _, _, _, token) =>
                {
                    if (!waitForCancel) return await first.Task;
                    using var registration = token.Register(() =>
                    {
                        Interlocked.Increment(ref cancellations);
                        second.TrySetResult(CancelledResult());
                    });
                    started.TrySetResult(true);
                    return await second.Task;
                });

            try
            {
                var a = ContentAcquireLauncher.Start(Ports(false), ContentAcquireTriggers.Manual);
                Assert.That(a.Kind, Is.EqualTo(ContentAcquireStartKind.Started));
                first.TrySetResult(CancelledResult());
                await ContentAcquireLauncher.Running;
                var b = ContentAcquireLauncher.Start(Ports(true), ContentAcquireTriggers.Manual);
                Assert.That(b.Kind, Is.EqualTo(ContentAcquireStartKind.Started));
                await started.Task;
                Assert.That(PlayEntry.CancelAcquire(a.OperationId).Status, Is.EqualTo(PlayEntryCommandStatus.Refused));
                Assert.That(cancellations, Is.Zero);
                Assert.That(PlayEntry.CancelAcquire(b.OperationId).Status, Is.EqualTo(PlayEntryCommandStatus.Cancelled));
                PlayEntry.CancelAcquire(b.OperationId);
                await ContentAcquireLauncher.Running;
                Assert.That(cancellations, Is.EqualTo(1));
            }
            finally
            {
                first.TrySetResult(CancelledResult());
                second.TrySetResult(CancelledResult());
                await ContentAcquireLauncher.Running;
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        private static ContentHeld<ContentAcquisitionResult> CancelledResult() =>
            new(new ContentAcquisitionResult(ContentAcquisitionState.Canceled, "Canceled.", null, null, null, null, null, null,
                Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(), Array.Empty<string>()), Array.Empty<IDisposable>());
    }
}
