#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Threading.Tasks;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class PlayEntryBuildRecoveryTests
    {
        private static PlayEntryRecord.Document Blocked(string id = "press-a") => new()
        {
            policy = { runPurpose = PlayHostAccess.Default.Read().Require().Default.Name, route = "Built", rule = "NoVerifiedCandidate",
                recoveries = new[] { "VerifyPlayBuild", "SwitchToSource" } },
            record = { pressId = id, state = "Blocked", refusalCode = "NoCompatibleCandidate" },
        };

        [Test]
        public void BuildIsOfferedOnlyWithoutACompatibleCandidate()
        {
            var doc = Blocked();
            var sources = new PlayStateViewTests.Sources();
            PlayEntryRecovery Read()
            {
                sources.Json = JsonUtility.ToJson(doc);
                return PlayStateReader.Read(sources).AvailableRecoveries;
            }
            const PlayEntryRecovery both = PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource;
            Assert.That(Read(), Is.EqualTo(both));
            doc.record.refusalCode = "AcquisitionRefused";
            Assert.That(Read(), Is.EqualTo(both), "a refused start still has the candidate decision's recovery");
            sources.Result = new ContentAcquireOutcome { state = "Failed", refusalCode = "AcquireWorkerFailed", operation = 4 };
            Assert.That(Read(), Is.EqualTo(both));
            doc.record.state = "Acquiring";
            Assert.That(Read(), Is.EqualTo(PlayEntryRecovery.None));
            doc.record.state = "Blocked";
            doc.policy.route = "Source";
            Assert.That(Read().HasFlag(PlayEntryRecovery.VerifyPlayBuild), Is.False);
            doc.policy.route = "Built";
            doc.policy.recoveries = Array.Empty<string>();
            Assert.That(Read(), Is.EqualTo(PlayEntryRecovery.None));
        }

        [Test]
        public async Task BuildIsOfferedOncePerRecord()
        {
            var priorRecord = PlayEntryRecord.LoadJson();
            var priorRefusal = SessionState.GetString(PlayEntryVerifyReservation.RefusalKey, "");
            var doc = Blocked();
            var declaration = doc.policy.runPurpose;
            var reservation = new PlayEntryVerifyReservation();
            Action? scheduled = null;
            var verifies = 0;
            var busy = false;
            var changedDeclaration = false;
            var ports = new PlayEntryVerifyPorts
            {
                Host = () => PlayHostAccess.Default.Read().Require(), Schedule = action => scheduled = action,
                CurrentRunPurpose = _ => changedDeclaration ? "other" : declaration,
                BusyReason = () => busy ? PlayRefusal.Create(PlayRefusalCode.VerifyBusy, "busy") : null,
                Verify = _ =>
                {
                    verifies++;
                    Assert.That(PlayEntryRecord.Load()?.record.recoveryTaken, Is.True);
                    return Task.FromResult(VerifyPlayOutcome.PlayRequested());
                },
            };
            void Save(PlayEntryRecord.Document record) => SessionState.SetString(PlayEntryRecord.SessionKey, JsonUtility.ToJson(record));
            bool Took() => PlayEntryRecord.Load()!.record.recoveryTaken;

            try
            {
                Save(doc);
                Assert.That(reservation.Reserve(declaration, ports, "press-a"), Is.Null);
                Assert.That(reservation.Reserve(declaration, ports, "press-a")?.Code, Is.EqualTo(PlayRefusalCode.VerifyAlreadyReserved));
                Assert.That(Took(), Is.False);
                busy = true;
                scheduled!();
                busy = false;
                Assert.That(verifies, Is.Zero);
                Assert.That(Took(), Is.False);
                Assert.That(reservation.IsReserved, Is.False);

                Assert.That(reservation.Reserve(declaration, ports, "press-a"), Is.Null);
                changedDeclaration = true;
                scheduled!();
                changedDeclaration = false;
                Assert.That(verifies, Is.Zero);
                Assert.That(Took(), Is.False);

                Assert.That(reservation.Reserve(declaration, ports, "press-a"), Is.Null);
                Save(Blocked("other"));
                scheduled!();
                Assert.That(verifies, Is.Zero);
                Assert.That(Took(), Is.False);

                Save(doc);
                Assert.That(reservation.Reserve(declaration, ports, "press-a"), Is.Null);
                scheduled!();
                Assert.That(verifies, Is.EqualTo(1));
                Assert.That(Took(), Is.True);
                Assert.That(reservation.Reserve(declaration, ports, "press-a")?.Code, Is.EqualTo(PlayRefusalCode.RecoveryUnavailable));

                foreach (var outcome in new[]
                {
                    VerifyPlayOutcome.Rejected(VerifyPlayStage.Start, PlayRefusal.Create(PlayRefusalCode.VerifyBusy, "busy")),
                    VerifyPlayOutcome.Cancelled(VerifyPlayStage.Start),
                    VerifyPlayOutcome.Failed(VerifyPlayStage.Start, PlayRefusal.Create(PlayRefusalCode.VerifyBuildFailed, "fixture"), new Exception("fixture")),
                    VerifyPlayOutcome.Cancelled(VerifyPlayStage.Produce),
                })
                {
                    Save(doc);
                    ports.Verify = _ => Task.FromResult(outcome);
                    Assert.That(reservation.Reserve(declaration, ports, "press-a"), Is.Null);
                    scheduled!();
                    Assert.That(Took(), Is.EqualTo(outcome.Stage != VerifyPlayStage.Start));
                    Assert.That(reservation.IsReserved, Is.False);
                }

                Save(doc);
                var finished = new TaskCompletionSource<VerifyPlayOutcome>();
                var reported = new TaskCompletionSource<bool>();
                ports.Verify = _ => finished.Task;
                ports.Report = _ => reported.TrySetResult(true);
                Assert.That(reservation.Reserve(declaration, ports, "press-a"), Is.Null);
                scheduled!();
                var replacement = Blocked("replacement");
                replacement.record.recoveryTaken = true;
                Save(replacement);
                finished.SetResult(VerifyPlayOutcome.Cancelled(VerifyPlayStage.Start));
                await reported.Task;
                Assert.That(PlayEntryRecord.Load()!.record.pressId, Is.EqualTo("replacement"));
                Assert.That(Took(), Is.True);

                var old = Blocked("");
                Save(old);
                var legacy = PlayEntryRecord.LoadJson();
                old.policy.reason = "different legacy record";
                Save(old);
                Assert.That(reservation.Reserve(declaration, ports, "", legacy)?.Code, Is.EqualTo(PlayRefusalCode.RecoveryUnavailable));
                Assert.That(PlayEntryRecord.Load()!.record.pressId, Is.Empty);
                Save(doc);
                Assert.That(reservation.Reserve(declaration, ports, "", legacy)?.Code, Is.EqualTo(PlayRefusalCode.RecoveryUnavailable));
                Save(Blocked(""));
                Assert.That(reservation.Reserve(declaration, ports, "", legacy), Is.Null);
                Assert.That(PlayEntryRecord.Load()!.record.pressId, Is.Not.Empty);
                Assert.That(Took(), Is.False);
                scheduled!();
            }
            finally
            {
                if (priorRecord.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
                else SessionState.SetString(PlayEntryRecord.SessionKey, priorRecord);
                if (priorRefusal.Length == 0) SessionState.EraseString(PlayEntryVerifyReservation.RefusalKey);
                else SessionState.SetString(PlayEntryVerifyReservation.RefusalKey, priorRefusal);
            }
        }
    }
}
