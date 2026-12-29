#nullable enable

using OneStarMaker.Editor.Play;
using OneStarMaker.Editor.Play.Player;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class PlayRefusalCatalogTests
    {
        [Test]
        public void EveryCodeHasANextAction()
        {
            foreach (PlayRefusalCode code in Enum.GetValues(typeof(PlayRefusalCode)))
            {
                var refusal = PlayRefusal.Create(code, "reason");
                Assert.That(string.IsNullOrWhiteSpace(refusal.NextAction), Is.False, code.ToString());
                Assert.That(refusal.ForDisplay(), Does.Contain(refusal.Reason).And.Contain(refusal.NextAction));
            }
        }

        [Test]
        public void ReloadOfWaitingPressPublishesRefusal()
        {
            var prior = PlayEntryRecord.LoadJson();
            try
            {
                var facts = new PlayEntryFacts { Route = PlayEntryRoute.Built, RunPurpose = "reload-fixture" };
                var transaction = new PlayEntryTransaction(new PlayEntryPorts { CollectFacts = _ => facts });
                transaction.OnExitingEditMode();
                Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));
                Assert.That(facts.PressId, Is.Not.Empty);
                var expected = PlayRefusal.Create(PlayRefusalCode.ReloadInterruptedPlay, PlayEntryDecision.PressInterruptedByReloadReason);
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[PlayEntry\].*reason=.*" + Regex.Escape(expected.Reason)
                    + ".*refusalCode=ReloadInterruptedPlay next=.*" + Regex.Escape(expected.NextAction)));
                PlayEntryInterceptor.PublishBeforeAssemblyReload(transaction);
                var record = PlayEntryRecord.Load()!.record;
                Assert.That(record.pressId, Is.EqualTo(facts.PressId));
                Assert.That(record.refusalCode, Is.EqualTo(expected.Code.ToString()));
                var rows = PlayStateRows.Build(PlayStateReader.Read());
                Assert.That(PlayEntryRecord.Load()!.policy.reason, Is.EqualTo(expected.Reason));
                Assert.That(rows.Single(row => row.Key == "Record.Reason").Text, Is.EqualTo(expected.Reason));
                Assert.That(rows.Single(row => row.Key == "Record.RefusalCode").Text, Is.EqualTo(expected.Code.ToString()));
                Assert.That(rows.Single(row => row.Key == "Record.NextAction").Text, Is.EqualTo(expected.NextAction));
            }
            finally
            {
                if (prior.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
                else SessionState.SetString(PlayEntryRecord.SessionKey, prior);
            }
        }

        [Test]
        public async Task EachRefusalPathCarriesItsCode()
        {
            using var verifyRefusal = new PlayHostFixture.VerifyRefusalScope();
            var prior = PlayEntryRecord.LoadJson();
            try
            {
                var facts = new PlayEntryFacts { Route = PlayEntryRoute.Built, RunPurpose = "fixture" };
                Check(PlayEntryDecision.Decide(facts).Refusal, PlayRefusalCode.NoCompatibleCandidate);

                facts.ConflictReason = PlayRefusal.Create(PlayRefusalCode.VariantProfileActive, "variant clash");
                Check(PlayEntryDecision.Decide(facts).Refusal, PlayRefusalCode.VariantProfileActive);
                facts.IsBatchMode = true;
                Assert.That(PlayEntryDecision.Decide(facts).Refusal, Is.Null);

            }
            finally
            {
                if (prior.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
                else SessionState.SetString(PlayEntryRecord.SessionKey, prior);
            }

            var unavailable = new[]
            {
                (new PlayHostAccess(null), PlayRefusalCode.HostInvalid),
                (new PlayHostAccess(() => PlayHostRegistration.NotAdopted), PlayRefusalCode.HostUnadopted),
            };
            var purpose = PlayHostAccess.Default.Read().Require().Default;
            foreach (var (host, code) in unavailable)
            {
                PlayHostFixture.ExpectVerifyHostRefusal("verify " + purpose.Name, host.Read().Refusal!);
                var verify = await VerifyPlayLauncher.VerifyAsync(host, purpose, interactive: false);
                Check(verify.Refusal, code);
                Assert.That(verify.Stage, Is.EqualTo(VerifyPlayStage.Start));

                var acquire = ContentAcquireLauncher.Start(new ContentAcquirePorts(() => null,
                    () => ContentAcquireLauncher.LoadSettings(host, null), () => DateTime.UtcNow,
                    _ => throw new AssertionException("Unexpected selection write."),
                    (_, _, _, _, _) => throw new AssertionException("Unexpected worker.")), ContentAcquireTriggers.Request);
                Check(acquire.Refusal, code);
                Assert.That(acquire.Kind, Is.EqualTo(ContentAcquireStartKind.Refused));

                Check(ContentDeliverySettings.RefusalFor(host.Read(), new ContentDeliveryWindow.Settings()), code);
                var reports = 0;
                if (code != PlayRefusalCode.HostUnadopted)
                    LogAssert.Expect(LogType.Error, new Regex(@"^\[PlayerOverlay\]"));
                PlayerOverlayLaunch.Launch(host, _ => throw new AssertionException("Unexpected Player ports."), PlayHostFixture.IsolatedPlayerNotice(), message =>
                {
                    reports++;
                    Assert.That(message, Does.Contain(PlayRefusal.NextActionFor(code)));
                });
                Assert.That(reports, Is.EqualTo(code == PlayRefusalCode.HostUnadopted ? 0 : 1));
            }

            Check(PlayAsLauncher.CheckEditorState(true, false, false), PlayRefusalCode.PlayInProgress);
            Check(PlayAsLauncher.CheckEditorState(false, true, false), PlayRefusalCode.ScriptCompileErrors);
            Check(PlayAsLauncher.CheckEditorState(false, false, true), PlayRefusalCode.CompilingOrImporting);
            Check(PlayEntryVerifyReservation.CheckBusy(true, false), PlayRefusalCode.VerifyBusy);
            Check(PlayAsLauncher.CheckAddressablesPlayMode(false, false), PlayRefusalCode.AddressablesSettingsMissing);
            Check(PlayAsLauncher.CheckAddressablesPlayMode(true, false), PlayRefusalCode.AddressablesFastModeRequired);
            var missingBuilder = Assert.Throws<InvalidOperationException>(() => PlayEntryInterceptor.RequireFastModeBuilder(-1));
            Check(PlayRefusal.FromException(missingBuilder!), PlayRefusalCode.AddressablesBuilderMissing);
            await CheckNotReady();
            CheckAcquisitionResults();
            var player = PlayerOverlayLaunch.Run(new PlayerOverlayLaunchPorts { ObservedLocation = () => (null, "corrupt location") }, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(player.Attempt.refusalCode, Is.EqualTo("PlayerObservationUnreadable"));
            Assert.That(player.Attempt.nextAction, Does.Contain("OneStarMaker/Play Entry"));
            var missingResult = await new VerifyPlaySequence().RunAsync(
                new VerifyPlayLauncher.ReceivedStages(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")), () => null,
                    false, PlayHostAccess.Default.Read().Require().FirstSceneOf, new ContentDeliveryWindow.Settings()), CancellationToken.None);
            Check(missingResult.Refusal, PlayRefusalCode.PublishedResultMissing);
        }

        private static async Task CheckNotReady()
        {
            var entered = false;
            var access = new PlayHostAccess(() =>
            {
                entered = true;
                throw new InvalidOperationException("registration fixture");
            });
            PlayHostAccess? reentrant = null;
            reentrant = new PlayHostAccess(() =>
            {
                var host = reentrant!;
                var purpose = PlayHostAccess.Default.Read().Require().Default;
                var op = ContentAcquireLauncher.Start(new ContentAcquirePorts(() => null,
                    () => ContentAcquireLauncher.LoadSettings(host, null), () => DateTime.UtcNow,
                    _ => throw new AssertionException("Unexpected selection write."),
                    (_, _, _, _, _) => throw new AssertionException("Unexpected worker.")), ContentAcquireTriggers.Request);
                Check(op.Refusal, PlayRefusalCode.HostNotReady);
                PlayHostFixture.ExpectVerifyHostRefusal("verify " + purpose.Name, host.Read().Refusal!);
                var verify = VerifyPlayLauncher.VerifyAsync(host, purpose, interactive: false);
                Assert.That(verify.IsCompleted, Is.True);
                Check(verify.GetAwaiter().GetResult().Refusal, PlayRefusalCode.HostNotReady);
                Check(ContentDeliverySettings.RefusalFor(host.Read(), new ContentDeliveryWindow.Settings()), PlayRefusalCode.HostNotReady);
                var reports = 0;
                LogAssert.Expect(LogType.Error, new Regex(@"^\[PlayerOverlay\]"));
                PlayerOverlayLaunch.Launch(host, _ => throw new AssertionException("Unexpected Player ports."), PlayHostFixture.IsolatedPlayerNotice(), message =>
                {
                    reports++;
                    Assert.That(message, Does.Contain(PlayRefusal.NextActionFor(PlayRefusalCode.HostNotReady)));
                });
                Assert.That(reports, Is.EqualTo(1));
                var facts = PlayEntryInterceptor.CollectFacts(host, false, null,
                    Array.Empty<string>(), Array.Empty<(string, string)>());
                Check(facts.PendingHost, PlayRefusalCode.HostNotReady);
                Assert.That(facts.Host, Is.Null);
                Assert.That(facts.Selection, Is.Null);
                Assert.That(facts.HostUnadopted, Is.False);
                return PlayHostRegistration.NotAdopted;
            });
            // Build catches factory exceptions, so the returned state proves that the nested checks finished.
            Assert.That(reentrant.Read().State, Is.EqualTo(PlayHostState.Unadopted), reentrant.Read().Reason);
            Assert.That(access.Read().State, Is.EqualTo(PlayHostState.Invalid));
            Assert.That(entered, Is.True);
            var declaration = PlayHostAccess.Default.Read().Require().Default;
            PlayHostFixture.ExpectVerifyHostRefusal("verify " + declaration.Name, access.Read().Refusal!);
            var refusal = await VerifyPlayLauncher.VerifyAsync(access, declaration, interactive: false);
            Check(refusal.Refusal, PlayRefusalCode.HostInvalid);
        }

        private static void CheckAcquisitionResults()
        {
            foreach (var (state, code) in new[]
            {
                (ContentAcquisitionState.NotFound, "AcquireTargetNotFound"),
                (ContentAcquisitionState.IntegrityFailure, "AcquireIntegrityFailure"),
                (ContentAcquisitionState.TargetUnusable, "AcquireTargetUnusable"),
                (ContentAcquisitionState.ArrivalDigestConflict, "AcquireArrivalDigestConflict"),
                (ContentAcquisitionState.ArrivalFailure, "AcquireArrivalFailed"),
                (ContentAcquisitionState.Canceled, "Cancelled"),
                (ContentAcquisitionState.Acquired, ""),
                (ContentAcquisitionState.AlreadyInstalled, ""),
                (ContentAcquisitionState.UnitRevision, ""),
            })
            {
                var outcome = new ContentAcquireOutcome();
                var result = new ContentAcquisitionResult(state, "fixture", null, "revision", "digest", null, null, null,
                    Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(), Array.Empty<string>());
                ContentAcquireLauncher.Fill(outcome, result);
                Assert.That(outcome.refusalCode, Is.EqualTo(code), state.ToString());
                Assert.That(outcome.reason, Is.EqualTo(result.Reason));
                Assert.That(outcome.nextAction.Length > 0, Is.EqualTo(code.Length > 0), state.ToString());
            }

            foreach (var (searchState, acquired, code) in new[]
            {
                (ContentUnitIndexSearchState.NotFound, (ContentUnitAcquisitionState?)null, "AcquireUnitIndexUnavailable"),
                (ContentUnitIndexSearchState.IndexInvalid, null, "AcquireUnitIndexInvalid"),
                (ContentUnitIndexSearchState.IdentityMismatch, null, "AcquireUnitIndexInvalid"),
                (ContentUnitIndexSearchState.Canceled, null, "Cancelled"),
                (ContentUnitIndexSearchState.Found, ContentUnitAcquisitionState.IndexUnavailable, "AcquireUnitIndexUnavailable"),
                (ContentUnitIndexSearchState.Found, ContentUnitAcquisitionState.IndexInvalid, "AcquireUnitIndexInvalid"),
                (ContentUnitIndexSearchState.Found, ContentUnitAcquisitionState.UnitFailed, "AcquireUnitFailed"),
                (ContentUnitIndexSearchState.Found, ContentUnitAcquisitionState.Incomplete, "AcquireUnitsIncomplete"),
                (ContentUnitIndexSearchState.Found, ContentUnitAcquisitionState.Canceled, "Cancelled"),
                (ContentUnitIndexSearchState.Found, ContentUnitAcquisitionState.Acquired, ""),
            })
            {
                var outcome = new ContentAcquireOutcome();
                var search = new ContentUnitIndexSearchResult(searchState, "fixture", null, null, 0);
                var result = acquired.HasValue ? new ContentUnitAcquisitionResult(acquired.Value, "fixture", null,
                    Array.Empty<string>(), Array.Empty<ContentUnitAcquisitionUnitResult>(), null) : null;
                var unit = new ContentUnitStepResult(result?.State.ToString() ?? searchState.ToString(), "unit fixture",
                    "revision", "digest", "origin", ContentDigestAuthority.Pinned, search, result);
                var head = new ContentAcquisitionResult(ContentAcquisitionState.UnitRevision, "head fixture", null, "revision", null,
                    "origin", null, ContentDigestAuthority.Declared, Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(), Array.Empty<string>());
                ContentAcquireLauncher.FillUnits(outcome, unit, head);
                Assert.That(outcome.refusalCode, Is.EqualTo(code), unit.State);
                Assert.That(outcome.reason, Is.EqualTo(unit.Reason));
                Assert.That(outcome.nextAction.Length > 0, Is.EqualTo(code.Length > 0), unit.State);
            }
        }

        private static void Check(PlayRefusal? refusal, PlayRefusalCode code)
        {
            Assert.That(refusal, Is.Not.Null);
            Assert.That(refusal!.Code, Is.EqualTo(code));
            Assert.That(refusal.Reason, Is.Not.Empty);
            Assert.That(refusal.NextAction, Is.Not.Empty);
        }

        [Test]
        public void RefusalsAreTypedAndUnexpectedOnlyInCatch()
        {
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            Assert.That(typeof(PlayEntryPlan).GetProperty(nameof(PlayEntryPlan.Refusal), instance)!.PropertyType, Is.EqualTo(typeof(PlayRefusal)));
            Assert.That(typeof(PlayEntryFacts).GetProperty(nameof(PlayEntryFacts.ConflictReason), instance)!.PropertyType, Is.EqualTo(typeof(PlayRefusal)));
            Assert.That(typeof(ContentAcquirePorts).GetProperty(nameof(ContentAcquirePorts.EditorBusyReason), instance)!.PropertyType,
                Is.EqualTo(typeof(Func<PlayRefusal>)));
            Assert.That(typeof(PlayEntryVerifyPorts).GetProperty(nameof(PlayEntryVerifyPorts.BusyReason), instance)!.PropertyType,
                Is.EqualTo(typeof(Func<PlayRefusal>)));
            Assert.That(typeof(IVerifyPlayStages).GetMethods().Where(m => m.Name.StartsWith("Check", StringComparison.Ordinal))
                .Select(method => method.ReturnType), Is.All.EqualTo(typeof(PlayRefusal)));

            var game = Path.Combine(Application.dataPath, "SampleGame", "DependOnAll", "Editor", "Build");
            var framework = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts", "Editor", "Play");
            var mechanism = Directory.GetFiles(framework, "*.cs", SearchOption.AllDirectories);
            var host = Directory.GetFiles(game, "*.cs", SearchOption.AllDirectories);
            Assert.That(mechanism.Any(path => Path.GetFileName(path) == "PlayEntryInterceptor.cs"), Is.True);
            Assert.That(host.Any(path => Path.GetFileName(path) == "SampleGamePlayHost.cs"), Is.True);
            var captures = mechanism.Concat(host).Where(path => Path.GetFileName(path) != "PlayRefusal.cs")
                .SelectMany(path => UnexpectedOutsideCatch(File.ReadAllText(path)).Select(line => Path.GetFileName(path) + ":" + line));
            Assert.That(captures, Is.Empty);
        }

        // Ignore literals and comments so only lexical braces and catch blocks affect the nesting.
        private static System.Collections.Generic.IEnumerable<int> UnexpectedOutsideCatch(string source)
        {
            var lexemes = Regex.Matches(source, @"//[^\r\n]*|/\*[\s\S]*?\*/|@?""(?:""""|\\.|[^""])*""|'(?:\\.|[^'])+'|\bcatch\b|[{}]|PlayRefusalCode\.Unexpected");
            var scopes = new System.Collections.Generic.Stack<bool>();
            var nextCatch = false;
            foreach (Match match in lexemes)
            {
                switch (match.Value)
                {
                    case "catch": nextCatch = true; break;
                    case "{": scopes.Push(nextCatch); nextCatch = false; break;
                    case "}": if (scopes.Count > 0) scopes.Pop(); break;
                    case "PlayRefusalCode.Unexpected":
                        if (!scopes.Contains(true)) yield return source.Take(match.Index).Count(c => c == '\n') + 1;
                        break;
                }
            }
        }
    }
}
