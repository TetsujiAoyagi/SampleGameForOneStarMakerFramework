#nullable enable

using System;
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
        public void WaitReservationAndLeaseReleaseExactlyOnceAfterReloadOrStop(bool reload)
        {
            var host = new PlayEntryHost(PlayHostDiscoveryTests.Definition());
            var starts = 0;
            var closes = 0;
            var facts = new PlayEntryFacts { Host = host, RunPurpose = "harbor", Route = PlayEntryRoute.Built };
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => facts,
                IsIdle = () => true,
                StartAcquisition = () =>
                {
                    starts++;
                    return new ContentAcquireStart(ContentAcquireStartKind.Started, 1, "owned-wait", "", "");
                },
                PublishBlocked = (_, _) => closes++,
            });
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Acquiring));
            if (reload)
            {
                transaction.OnBeforeAssemblyReload();
                Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
                Assert.That(transaction.AbandonWait(), Is.False);
            }
            else
            {
                Assert.That(transaction.AbandonWait(), Is.True);
                Assert.That(transaction.AbandonWait(), Is.False);
                Assert.That(closes, Is.EqualTo(1));
            }

            Action? scheduled = null;
            var accepted = 0;
            var reservation = new PlayEntryVerifyReservation();
            var ports = new PlayEntryVerifyPorts
            {
                Host = () => host,
                CurrentRunPurpose = _ => "harbor",
                Schedule = action => scheduled = action,
                Verify = _ => { accepted++; return Task.FromResult(VerifyPlayOutcome.PlayRequested()); },
            };
            Assert.That(reservation.Reserve("harbor", ports), Is.Null);
            Assert.That(reservation.IsReserved, Is.True);
            Assert.That(reservation.Reserve("harbor", ports), Is.Not.Null);
            scheduled!();
            Assert.That(accepted, Is.EqualTo(1));
            Assert.That(reservation.IsReserved, Is.False);

            var lease = new CountingLease();
            using var held = new ContentHeld<object>(new object(), new[] { lease });
            Assert.That(held.IsHolding, Is.True);
            held.Dispose();
            held.Dispose();
            Assert.That(lease.Releases, Is.EqualTo(1));
        }

        private sealed class CountingLease : IDisposable
        {
            internal int Releases { get; private set; }
            public void Dispose() => Releases++;
        }
    }
}
