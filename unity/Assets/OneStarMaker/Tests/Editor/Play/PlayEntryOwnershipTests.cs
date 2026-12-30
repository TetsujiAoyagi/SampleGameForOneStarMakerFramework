#nullable enable

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Play;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;

namespace OneStarMaker.Tests.Editor.Play
{
    public sealed class PlayEntryOwnershipTests
    {
        [TestCase(PlayHostState.Unadopted)]
        [TestCase(PlayHostState.NotReady)]
        [TestCase(PlayHostState.Invalid)]
        public void OwnedEntryContinuesWhenHostIsUnavailable(PlayHostState state)
        {
            var saved = PlayEntryRecord.LoadJson();
            var admission = SessionState.GetString(PlayEntryRecord.ActiveAdmissionKey, "");
            try
            {
                var facts = new PlayEntryFacts { RunPurpose = "harbor", Route = PlayEntryRoute.Source };
                var plan = new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.SourceRoute, "harbor", "addressables");
                PlayEntryRecord.BeginPlanned(facts, plan);
                var transaction = new PlayEntryTransaction(new PlayEntryPorts());
                transaction.ResumeAwaitingPlay();
                var refused = state switch
                {
                    PlayHostState.Unadopted => PlayHostRead.Unadopted(),
                    PlayHostState.NotReady => PlayHostRead.NotReady("waiting"),
                    _ => PlayHostRead.Invalid("invalid"),
                };
                Assert.That(PlayEntryRecord.Load()!.record.sawStartupLine, Is.False);
                PlayEntryInterceptor.OnPlayModeStateChanged(PlayModeStateChange.EnteredPlayMode, transaction, () => refused);
                var entered = PlayEntryRecord.Load()!;
                Assert.That(entered.record.state, Is.EqualTo(nameof(PlayEntryRecordState.EnteredPlay)));
                Assert.That(entered.record.enteredPlayTime, Is.GreaterThan(0));
                PlayEntryInterceptor.OnPlayModeStateChanged(PlayModeStateChange.EnteredEditMode, transaction, () => refused);
                var finished = PlayEntryRecord.LoadJson();
                Assert.That(PlayEntryRecord.Load()!.record.observing, Is.False);
                PlayEntryInterceptor.OnPlayModeStateChanged(PlayModeStateChange.EnteredEditMode, transaction, () => refused);
                Assert.That(PlayEntryRecord.LoadJson(), Is.EqualTo(finished));
            }
            finally
            {
                if (saved.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
                else SessionState.SetString(PlayEntryRecord.SessionKey, saved);
                if (admission.Length == 0) SessionState.EraseString(PlayEntryRecord.ActiveAdmissionKey);
                else SessionState.SetString(PlayEntryRecord.ActiveAdmissionKey, admission);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task WaitReservationAndLeaseReleaseExactlyOnceAfterReloadOrStop(bool reload)
        {
            var recordBefore = PlayEntryRecord.LoadJson();
            var verifyBefore = SessionState.GetString(PlayEntryVerifyReservation.RefusalKey, "");
            var root = Path.Combine(Path.GetTempPath(), "osm-play-ownership-" + Guid.NewGuid().ToString("N"));
            var host = new PlayEntryHost(PlayHostDiscoveryTests.Definition());
            var ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var finish = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var lease = new CountingLease();
            ContentHeld<ContentAcquisitionResult>? held = null;
            var ports = new ContentAcquirePorts(() => null,
                () => new ContentAcquireSettings(root, 4096, "harbor", root, "",
                    Array.Empty<ContentAcquisitionOrigin>(), "", Array.Empty<string>(), host: host),
                () => DateTime.UtcNow, _ => { }, async (_, _, _, _, token) =>
                {
                    held = new ContentHeld<ContentAcquisitionResult>(new ContentAcquisitionResult(
                        ContentAcquisitionState.Acquired, "", null, "held", new string('a', 64), null, null, null,
                        Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(), Array.Empty<string>()), new[] { lease });
                    using var registration = token.Register(() => finish.TrySetResult(true));
                    ready.TrySetResult(true);
                    await finish.Task.ConfigureAwait(false);
                    return held;
                });
            var starts = 0;
            var closes = 0;
            ContentAcquireStart? start = null;
            var facts = new PlayEntryFacts { Host = host, RunPurpose = "harbor", Route = PlayEntryRoute.Built };
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => facts,
                IsIdle = () => true,
                StartAcquisition = () =>
                {
                    starts++;
                    var operation = ContentAcquireLauncher.Start(ports, ContentAcquireTriggers.PlayEntry);
                    start = operation;
                    return operation;
                },
                PublishAcquiring = PlayEntryRecord.BeginAcquiring,
                PublishBlocked = (press, plan) => PlayEntryRecord.MarkBlocked(press, plan, plan.Refusal!),
            });
            void CountClose() => closes++;
            try
            {
                transaction.OnExitingEditMode();
                transaction.OnTick();
                Assert.That(starts, Is.EqualTo(1));
                Assert.That(start?.Kind, Is.EqualTo(ContentAcquireStartKind.Started));
                var id = start!.OperationId;
                Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Acquiring));
                var waiting = PlayEntryRecord.Load()!;
                Assert.That(waiting.record.state, Is.EqualTo(nameof(PlayEntryRecordState.Acquiring)));
                Assert.That(waiting.record.acquisition?.operationId, Is.EqualTo(id));
                await ready.Task;
                Assert.That((held!.IsHolding, lease.Releases), Is.EqualTo((true, 0)));

                PlayEntryRecord.Changed += CountClose;
                AssertReservationReleased(host, reload);
                if (reload)
                {
                    PlayEntryInterceptor.PublishBeforeAssemblyReload(transaction);
                    ContentAcquireLauncher.BeforeAssemblyReload();
                    PlayEntryInterceptor.CloseInterruptedWait();
                    PlayEntryInterceptor.CloseInterruptedWait();
                    Assert.That(transaction.AbandonWait(), Is.False);
                }
                else
                {
                    Assert.That(transaction.AbandonWait(), Is.True);
                    Assert.That(transaction.AbandonWait(), Is.False);
                    Assert.That(ContentAcquireLauncher.RunningOperationId, Is.EqualTo(id));
                    Assert.That(ContentAcquireLauncher.Cancel(id), Is.True);
                }
                await ContentAcquireLauncher.Running;
                Assert.That(ContentAcquireLauncher.TryGetOutcome(id, out var ended), Is.True);
                Assert.That(ended.operationId, Is.EqualTo(id));
                Assert.That(ContentAcquireLauncher.Cancel(id), Is.False);
                Assert.That((held.IsHolding, lease.Releases), Is.EqualTo((false, 1)));
                var closed = PlayEntryRecord.Load()!;
                Assert.That(closes, Is.EqualTo(1));
                Assert.That(closed.record.pressId, Is.EqualTo(waiting.record.pressId));
                Assert.That(closed.record.state, Is.EqualTo(nameof(PlayEntryRecordState.Blocked)));
                Assert.That(closed.record.acquisition?.operationId, Is.EqualTo(id));
                if (reload) Assert.That(closed.record.acquisition?.state, Is.EqualTo(ended.state));
            }
            finally
            {
                PlayEntryRecord.Changed -= CountClose;
                finish.TrySetResult(true);
                await ContentAcquireLauncher.Running;
                ContentAcquireLauncher.ReopenAdmissionForTests();
                if (recordBefore.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
                else SessionState.SetString(PlayEntryRecord.SessionKey, recordBefore);
                if (verifyBefore.Length == 0) SessionState.EraseString(PlayEntryVerifyReservation.RefusalKey);
                else SessionState.SetString(PlayEntryVerifyReservation.RefusalKey, verifyBefore);
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
            }
        }

        private static void AssertReservationReleased(PlayEntryHost host, bool reload)
        {
            Action? scheduled = null;
            var accepted = 0;
            var reported = 0;
            var builds = 0;
            var stopped = false;
            var reservation = new PlayEntryVerifyReservation();
            var ports = new PlayEntryVerifyPorts
            {
                Host = () => host,
                CurrentRunPurpose = _ => "harbor",
                Schedule = action => { accepted++; scheduled = action; },
                BusyReason = () => stopped ? PlayRefusal.StopPlay() : null,
                Report = _ => reported++,
                Verify = _ => { builds++; return Task.FromResult(VerifyPlayOutcome.PlayRequested()); },
            };
            Assert.That(reservation.Reserve("harbor", ports), Is.Null);
            Assert.That(reservation.IsReserved, Is.True);
            Assert.That(reservation.Reserve("harbor", ports), Is.Not.Null);
            if (reload)
            {
                Assert.That(reservation.CloseBeforeReload(), Is.True);
                Assert.That(reservation.CloseBeforeReload(), Is.False);
            }
            else stopped = true;
            scheduled!();
            scheduled();
            Assert.That(accepted, Is.EqualTo(1));
            Assert.That(reservation.IsReserved, Is.False);
            Assert.That(builds, Is.Zero);
            Assert.That(reported, Is.EqualTo(reload ? 0 : 1));
        }

        private sealed class CountingLease : IDisposable
        {
            internal int Releases { get; private set; }
            public void Dispose() => Releases++;
        }
    }
}
