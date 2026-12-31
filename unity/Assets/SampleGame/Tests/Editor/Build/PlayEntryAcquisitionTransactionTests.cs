#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 検証済みの base が無い Play の取得の待ち（D-1〜D-5）。Editor の事実・副作用と取得の口を差し替え、port の呼び出しの順と tick の番号を
    /// 記録する。取得の終わりは結果の口に id の結果を置いて進める（待ちの時間を使わない）。
    /// </summary>
    public sealed class PlayEntryAcquisitionTransactionTests
    {
        private const string Revision = "revision-1";
        private readonly List<string> _calls = new();
        private readonly List<int> _applyTicks = new();
        private readonly List<int> _enterTicks = new();
        private int _tick;
        private PlayEntryPlan? _planned;
        private PlayEntryPlan? _blocked;
        private PlayEntryPlan? _acquiring;
        private World _world = new();
        private PlayEntryTransaction _transaction = null!;

        /// <summary>入口の判定と取得の口が見る世界。</summary>
        private sealed class World
        {
            internal PlayEntryRoute Route = PlayEntryRoute.Built;
            internal bool HasCandidate;
            internal bool Applied;
            internal bool Prepared;
            internal bool ExternalLedger;
            internal bool Explicit;
            internal string? Conflict;
            internal bool ReusableOpen;
            internal bool Compiling;
            internal readonly Queue<ContentAcquireStart> Starts = new();
            internal int StartCalls;
            internal string Running = "";
            internal readonly Dictionary<string, ContentAcquireOutcome> Outcomes = new();
            internal (bool Same, string Reason) SameInputs = (true, "");
            /// <summary>置いた時だけ <see cref="SameInputs"/> の代わりに使う（実の launcher の比べ直しをつなぐ case）。</summary>
            internal Func<string, (bool Same, string Reason)>? SameInputsPort;
            internal string CandidateFailure = "";
            /// <summary>押下で固定する選択（null は選択を持たない facts）と、待った後に選び直した供給。</summary>
            internal PlayEntrySelection? Selection;
            internal Func<string>? SupplyNow;

            internal PlayEntryFacts Facts()
            {
                var snapshot = PlayEntryDecision.IsSnapshotRoute(Route);
                var facts = new PlayEntryFacts
                {
                    RunPurpose = "spring-full",
                    Selection = Selection,
                    Supply = Selection?.Supply ?? "",
                    Route = Route,
                    Candidate = HasCandidate
                        ? new PlayEntryCandidate(Revision, PurposeLaunchSettings.DirectoryPlay("root", "digest", Revision, "Full",
                            SampleGameBuildPurposes.SpringFull.RuntimeDefaults, "Title"), false)
                        : null,
                    OpenScenes = snapshot ? new[] { ("Title", "Assets/SampleGame/Scenes/Title.unity") } : Array.Empty<(string, string)>(),
                    ReusableScenes = snapshot || ReusableOpen ? new[] { "Assets/SampleGame/Scenes/Title.unity" } : Array.Empty<string>(),
                    HasOnePlayLedger = Applied || ExternalLedger,
                    SnapshotMatchesOpenScenes = Prepared,
                    ConflictReason = Conflict == null ? null : PlayRefusal.Create(PlayRefusalCode.VariantProfileActive, Conflict),
                    CandidateFailure = CandidateFailure,
                };
                if (Applied)
                    facts.EnvironmentLayer = new PlayEntryConfigLayer(new Dictionary<string, string> { [PlayEntryDecision.RuntimeModeKey] = "directory" });
                if (Explicit)
                    facts.JsonLayer = new PlayEntryConfigLayer(new Dictionary<string, string> { [PlayEntryDecision.RuntimeModeKey] = "addressables" });
                return facts;
            }

            /// <summary>取得の操作 id を終わらせる（結果を置き、走っていない状態にする。<paramref name="candidate"/> は終わった後の cache）。</summary>
            internal void Finish(string id, string state, bool candidate, string trigger = ContentAcquireTriggers.PlayEntry)
            {
                Outcomes[id] = new ContentAcquireOutcome
                {
                    operation = 7, operationId = id, trigger = trigger, state = state, reason = state == "Acquired" ? "" : "fixture " + state,
                    revision = candidate ? Revision : "", playRevision = candidate ? Revision : "",
                };
                if (Running == id) Running = "";
                HasCandidate = candidate;
            }
        }

        private Action<PlayEntryFacts?, PlayEntryPlan>? _saveAcquiring;
        private Action<PlayEntryFacts?, PlayEntryPlan>? _saveBlocked;

        private static ContentAcquireStart Started(string id) => new(ContentAcquireStartKind.Started, 7, id, "", "");
        private static ContentAcquireStart Joined(string id, string trigger = ContentAcquireTriggers.Manual) =>
            new(ContentAcquireStartKind.Joined, 7, id, "", "", trigger);
        private static ContentAcquireStart Deferred(string waitFor) => new(ContentAcquireStartKind.Deferred, 0, "", waitFor, "another key is running");
        private static ContentAcquireStart Refused(string reason) => new(ContentAcquireStartKind.Refused, "", PlayRefusal.Create(PlayRefusalCode.AcquireSettingsUnknown, reason));

        [SetUp]
        public void SetUp()
        {
            _calls.Clear();
            _applyTicks.Clear();
            _enterTicks.Clear();
            _tick = 0;
            _planned = _blocked = _acquiring = null;
            _saveAcquiring = _saveBlocked = null;
            _world = new World();
            PlayEntryTransaction? transaction = null;
            transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => { _calls.Add("Collect"); return _world.Facts(); },
                CancelPlay = () => _calls.Add("Cancel"),
                IsIdle = () => true,
                ApplyForOnePlay = _ => { _calls.Add("Apply"); _applyTicks.Add(_tick); _world.Applied = true; },
                EnterPlaymode = () => { _calls.Add("Enter"); _enterTicks.Add(_tick); transaction!.OnExitingEditMode(); },
                PublishPlanned = (_, plan) => { _calls.Add("Planned:" + plan.Rule); _planned = plan; },
                PublishBlocked = (facts, plan) => { _calls.Add("Blocked:" + plan.Rule); _blocked = plan; _saveBlocked?.Invoke(facts, plan); },
                PrepareSnapshot = () => { _calls.Add("Prepare"); _world.Prepared = true; },
                ReleaseSnapshot = () => { _calls.Add("Release"); _world.Prepared = false; },
                EnumerateUnsavedAssets = () => { _calls.Add("Enumerate"); return Array.Empty<string>(); },
                ConfirmSaveAssets = (_, _) => { _calls.Add("Confirm"); return true; },
                DiscardSaveAssetsResponse = () => _calls.Add("Discard"),
                SaveAssets = () => _calls.Add("Save"),
                ApplyImports = () => _calls.Add("Imports"),
                IsCompilingOrUpdating = () => _world.Compiling,
                RunOverlay = _ => { _calls.Add("Overlay"); return new PlayEntryOverlayResult(PlayEntryOverlayState.NotRequired, 0, Array.Empty<PlayEntryUnbuildableRoot>(), 0, 0, null, null, null); },
                StartAcquisition = () =>
                {
                    _calls.Add("Start");
                    _world.StartCalls++;
                    var start = _world.Starts.Dequeue();
                    if (start.Kind == ContentAcquireStartKind.Started) _world.Running = start.OperationId;
                    return start;
                },
                RunningAcquisitionId = () => _world.Running,
                FindAcquisitionOutcome = id => _world.Outcomes.TryGetValue(id, out var outcome) ? outcome : null,
                SameAcquisitionInputs = id => _world.SameInputsPort?.Invoke(id) ?? _world.SameInputs,
                ChooseSupplyAgain = pinned => _world.SupplyNow?.Invoke() ?? pinned.Supply,
                PublishAcquiring = (facts, plan) => { _calls.Add("Acquiring"); _acquiring = plan; _saveAcquiring?.Invoke(facts, plan); },
            });
            _transaction = transaction;
        }

        private void Press()
        {
            _transaction.OnExitingEditMode();
            Tick();
        }

        private void Tick()
        {
            _tick++;
            _transaction.OnTick();
        }

        private int Count(string call) => _calls.Count(x => x == call);

        private static readonly string[] Effects = { "Apply", "Enter", "Prepare", "Enumerate", "Confirm", "Save", "Imports", "Overlay", "Discard" };

        // ─── AC1・AC7: 取得の前に何も置かず、終わった後の 1 tick で今の順を続ける ───

        [Test]
        public void NoCandidate_StartsOneAcquisition_WaitsWithoutEffects_ThenEntersOnceInTheSameTick(
            [Values("Built", "BuiltWithOpenScenes", "BuiltWithLocalEdits")] string routeName)
        {
            // 経路の型は internal なので、public の test の引数には名前で渡す。
            var route = (PlayEntryRoute)Enum.Parse(typeof(PlayEntryRoute), routeName);
            _world.Route = route;
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Cancel", "Collect", "Start", "Acquiring" }));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Acquiring));
            var waiting = _acquiring!.Acquisition!;
            Assert.That((waiting.operation, waiting.operationId, waiting.trigger, waiting.startKind), Is.EqualTo((7, "op-a", "PlayEntry", "Started")));
            StringAssert.Contains(PlayEntryDecision.AcquisitionStopNotice, _acquiring.Reason);
            Assert.That(_acquiring.Rule, Is.EqualTo(PlayEntryRule.NoVerifiedCandidate));

            Tick();
            Tick();
            Assert.That(_calls.Intersect(Effects), Is.Empty, "取得の間は確認・複製・上書き・ledger・EnterPlaymode を呼ばない");

            _world.Finish("op-a", "Acquired", candidate: true);
            var mark = _calls.Count;
            Tick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
            Assert.That(Count("Start"), Is.EqualTo(1));
            Assert.That(_applyTicks, Is.EqualTo(_enterTicks), "ledger は EnterPlaymode と同じ tick にだけ置く");
            Assert.That(_applyTicks.Single(), Is.EqualTo(_tick));
            var expectedTail = route switch
            {
                PlayEntryRoute.Built => new[] { "Apply", "Planned:BuiltRoute", "Enter" },
                PlayEntryRoute.BuiltWithOpenScenes => new[] { "Prepare", "Apply", "Planned:SnapshotRoute", "Enter" },
                _ => new[] { "Enumerate", "Discard", "Prepare", "Imports", "Overlay", "Apply", "Planned:LocalEditsRoute", "Enter" },
            };
            // 終わった後の tick: 判定の Collect の後から EnterPlaymode まで（EnterPlaymode の中の再入の Collect は数えない）。
            var afterWait = _calls.Skip(mark + 1).Take(_calls.IndexOf("Enter", mark) - mark).ToArray();
            Assert.That(afterWait, Is.EqualTo(expectedTail));
            var recorded = _planned!.Acquisition!;
            Assert.That((recorded.operationId, recorded.state, recorded.revision, recorded.startKind), Is.EqualTo(("op-a", "Acquired", Revision, "Started")));
        }

        // ─── AC2: 待ちの間の押下は取り消すだけ ───

        [Test]
        public void PressesDuringTheWait_OnlyCancel()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _calls.Clear();
            for (var i = 0; i < 3; i++)
            {
                _transaction.OnExitingEditMode();
                Tick();
            }
            Assert.That(_calls, Is.EqualTo(new[] { "Cancel", "Cancel", "Cancel" }));
            _world.Finish("op-a", "Acquired", candidate: true);
            Tick();
            Assert.That((_world.StartCalls, Count("Enter"), Count("Planned:BuiltRoute")), Is.EqualTo((1, 1, 1)));
        }

        // ─── AC3: 成功以外で終わり候補が無ければ、候補なしの rule と回復の値のまま止まり、2 回目を始めない ───

        private static IEnumerable<string> FailedStates() =>
            Enum.GetNames(typeof(ContentAcquisitionState)).Where(x => x != "Acquired" && x != "AlreadyInstalled").Concat(new[] { "Rejected", "Failed" });

        [TestCase(false)]
        [TestCase(true)]
        public void PressIdentitySurvivesAcquisitionAndSettlement(bool reload)
        {
            var oldRecord = PlayEntryRecord.LoadJson();
            var oldOutcomes = UnityEditor.SessionState.GetString(ContentAcquireOutcomes.SessionKey, "");
            _saveAcquiring = PlayEntryRecord.BeginAcquiring;
            _saveBlocked = (facts, plan) => PlayEntryRecord.MarkBlocked(facts, plan, plan.Refusal!);
            try
            {
                _world.Starts.Enqueue(Started("op-a"));
                Press();
                var waiting = PlayEntryRecord.Load()!.record;
                Assert.That(waiting.pressId, Is.Not.Empty);
                Assert.That(waiting.pressedUtcTicks, Is.Positive);

                _world.Finish("op-a", "NotFound", candidate: false);
                if (reload)
                {
                    _transaction.OnBeforeAssemblyReload();
                    ContentAcquireOutcomes.Session.Save(_world.Outcomes["op-a"]);
                    PlayEntryInterceptor.CloseInterruptedWait();
                }
                else Tick();

                var blocked = PlayEntryRecord.Load()!.record;
                Assert.That(blocked.state, Is.EqualTo(nameof(PlayEntryRecordState.Blocked)));
                Assert.That(blocked.pressId, Is.EqualTo(waiting.pressId));
                Assert.That(blocked.pressedUtcTicks, Is.EqualTo(waiting.pressedUtcTicks));
                Assert.That(blocked.acquisition.operationId, Is.EqualTo("op-a"));

                if (!reload)
                {
                    _world.Starts.Enqueue(Started("op-b"));
                    Press();
                    Assert.That(PlayEntryRecord.Load()!.record.pressId, Is.Not.EqualTo(waiting.pressId));
                }
            }
            finally
            {
                if (oldRecord.Length == 0) UnityEditor.SessionState.EraseString(PlayEntryRecord.SessionKey);
                else UnityEditor.SessionState.SetString(PlayEntryRecord.SessionKey, oldRecord);
                if (oldOutcomes.Length == 0) UnityEditor.SessionState.EraseString(ContentAcquireOutcomes.SessionKey);
                else UnityEditor.SessionState.SetString(ContentAcquireOutcomes.SessionKey, oldOutcomes);
            }
        }

        [Test]
        public void AcquisitionEndsWithoutSuccess_BlocksWithTheResultAndTheSameRecovery([ValueSource(nameof(FailedStates))] string state)
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", state, candidate: false);
            Tick();
            Tick();
            Assert.That(_blocked!.Rule, Is.EqualTo(PlayEntryRule.NoVerifiedCandidate));
            Assert.That(_blocked.Recovery, Is.EqualTo(PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource));
            StringAssert.Contains("#7", _blocked.Reason);
            StringAssert.Contains("ended " + state + ": fixture " + state, _blocked.Reason);
            Assert.That((_world.StartCalls, Count("Enter")), Is.EqualTo((1, 0)));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
        }

        [Test]
        public void AcquiredButStillNoCandidate_BlocksTheSameWay()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", "Acquired", candidate: false);
            Tick();
            Assert.That((_blocked!.Rule, _blocked.Recovery), Is.EqualTo((PlayEntryRule.NoVerifiedCandidate, PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource)));
            StringAssert.Contains("ended Acquired", _blocked.Reason);
            Assert.That(_world.StartCalls, Is.EqualTo(1));
        }

        // ─── AC4: 走っている取得に合流する・先行の待ち ───

        [Test]
        public void Joined_WaitsForTheRunningOperation_AndEntersWithItsResult()
        {
            _world.Running = "op-manual";
            _world.Starts.Enqueue(Joined("op-manual"));
            Press();
            Assert.That(_acquiring!.Acquisition!.startKind, Is.EqualTo("Joined"));
            _world.Finish("op-manual", "Acquired", candidate: true, trigger: ContentAcquireTriggers.Manual);
            Tick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
            var recorded = _planned!.Acquisition!;
            Assert.That((recorded.trigger, recorded.startKind, recorded.operationId), Is.EqualTo(("Manual", "Joined", "op-manual")));
        }

        [Test]
        public void Joined_WaitingRecordShowsTheRunningTrigger_AndNotTheCandidateStageRejection()
        {
            // 取得が走っている間の候補の段は「終わってからもう一度 Play を押す」で候補を 0 にするが、入口は待つので、待ちの record に継がない。
            _world.Running = "op-manual";
            _world.CandidateFailure = "Content acquisition is running; cancel it or wait until it finishes, then press Play again.";
            _world.Starts.Enqueue(Joined("op-manual"));
            Press();
            var waiting = _acquiring!.Acquisition!;
            Assert.That((waiting.trigger, waiting.startKind, waiting.operationId), Is.EqualTo(("Manual", "Joined", "op-manual")));
            Assert.That(_acquiring.Reason, Does.Not.Contain("Content acquisition is running"));
            StringAssert.Contains("#7 (Manual, Joined)", _acquiring.Reason);
            Assert.That((_acquiring.Rule, _acquiring.Recovery),
                Is.EqualTo((PlayEntryRule.NoVerifiedCandidate, PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource)));
        }

        [Test]
        public void Joined_WithoutACandidateAfterwards_BlocksWithoutStartingItsOwn()
        {
            _world.Running = "op-manual";
            _world.Starts.Enqueue(Joined("op-manual"));
            Press();
            _world.Finish("op-manual", "NotFound", candidate: false, trigger: ContentAcquireTriggers.Manual);
            Tick();
            Assert.That((_world.StartCalls, _blocked!.Rule), Is.EqualTo((1, PlayEntryRule.NoVerifiedCandidate)));
            StringAssert.Contains("NotFound", _blocked.Reason);
        }

        [Test]
        public void DeferredForAnotherKey_WaitsForIt_ThenStartsItsOwnOnce_AndEnters()
        {
            _world.Running = "op-cache-a";
            _world.Starts.Enqueue(Deferred("op-cache-a"));
            _world.Starts.Enqueue(Started("op-cache-b"));
            Press();
            Assert.That((_acquiring!.Acquisition!.startKind, _acquiring.Acquisition.operationId), Is.EqualTo(("Deferred", "op-cache-a")));
            _world.Finish("op-cache-a", "Acquired", candidate: false, trigger: ContentAcquireTriggers.Manual);
            Tick();
            Assert.That(_world.StartCalls, Is.EqualTo(2), "先行の待ちの後に候補が無ければ自分の取得を 1 回始める");
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Acquiring));
            Assert.That(_acquiring.Acquisition.operationId, Is.EqualTo("op-cache-b"));
            _world.Finish("op-cache-b", "Acquired", candidate: true);
            Tick();
            Assert.That((Count("Enter"), _world.StartCalls), Is.EqualTo((1, 2)));
        }

        [Test]
        public void DeferredTwice_BlocksAsAStateChange()
        {
            _world.Running = "op-cache-a";
            _world.Starts.Enqueue(Deferred("op-cache-a"));
            _world.Starts.Enqueue(Deferred("op-cache-c"));
            Press();
            _world.Finish("op-cache-a", "Acquired", candidate: false);
            Tick();
            Assert.That((_world.StartCalls, Count("Enter"), _transaction.CurrentPhase), Is.EqualTo((2, 0, PlayEntryTransaction.Phase.Idle)));
            StringAssert.Contains("Editor state changed", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.EditorStateChangedWhileWaiting));
        }

        [Test]
        public void DeferredWaitEndedCanceled_DoesNotStartItsOwn_AndBlocksWithCanceled()
        {
            _world.Running = "op-cache-a";
            _world.Starts.Enqueue(Deferred("op-cache-a"));
            Press();
            _world.Finish("op-cache-a", "Canceled", candidate: false);
            Tick();
            Assert.That((_world.StartCalls, _blocked!.Rule), Is.EqualTo((1, PlayEntryRule.NoVerifiedCandidate)));
            StringAssert.Contains("Canceled", _blocked.Reason);
        }

        // ─── AC4b: 結果が見えない ───

        [Test]
        public void NotRunningAndNoOutcome_BlocksAsUnavailable()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Running = "";
            Tick();
            Assert.That(Count("Enter"), Is.Zero);
            StringAssert.Contains("op-a", _blocked!.Reason);
            StringAssert.Contains("not available", _blocked.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.AcquisitionOutcomeUnavailable));
            Assert.That(_transaction.IsEntryIdle, Is.True);
        }

        [Test]
        public void EntryIdle_IsFalseWhileWaitingForTheTickAndForTheAcquisition()
        {
            Assert.That(_transaction.IsEntryIdle, Is.True);
            _world.Starts.Enqueue(Started("op-a"));
            _transaction.OnExitingEditMode();
            Assert.That(_transaction.IsEntryIdle, Is.False);
            Tick();
            Assert.That(_transaction.IsEntryIdle, Is.False, "取得の待ちの間（窓の Acquire content を無効にする条件）");
        }

        // ─── AC5: 取得の取消 ───

        [Test]
        public void CanceledAcquisition_WithAnotherInstalledBase_EntersWithAWarning()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", "Canceled", candidate: true);
            Tick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
            Assert.That(_planned!.Warnings, Has.Some.Contains("was canceled; playing the installed " + Revision));
        }

        [Test]
        public void CanceledAcquisition_WithoutABase_Blocks()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", "Canceled", candidate: false);
            Tick();
            Assert.That(Count("Enter"), Is.Zero);
            StringAssert.Contains("Canceled", _blocked!.Reason);
        }

        // ─── AC5b: Play の待ちだけを捨てる ───

        [Test]
        public void AbandonWait_BlocksThisPlay_AndTheLaterEndDoesNothing()
        {
            _world.Running = "op-request";
            _world.Starts.Enqueue(Joined("op-request"));
            Press();
            Assert.That(_transaction.AbandonWait(), Is.True);
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
            StringAssert.Contains("was not canceled", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.WaitAbandoned));
            _calls.Clear();
            _world.Finish("op-request", "Acquired", candidate: true, trigger: ContentAcquireTriggers.Request);
            Tick();
            Tick();
            Assert.That(_calls.Intersect(Effects.Concat(new[] { "Collect", "Start" })), Is.Empty);
        }

        [Test]
        public void AbandonWait_OutsideTheWait_OrAfterTheEndBeforeTheTick_DoesNothing()
        {
            Assert.That(_transaction.AbandonWait(), Is.False);
            Assert.That(_calls, Is.Empty);
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", "Acquired", candidate: true);
            Assert.That(_transaction.AbandonWait(), Is.False);
            Tick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
        }

        // ─── D-1: 恒久の拒否と、判定から Start までの間の Deferred ───

        [Test]
        public void Refused_BlocksAsNoCandidateWithTheReason()
        {
            _world.Starts.Enqueue(Refused("fixture settings failure"));
            Press();
            Assert.That((_blocked!.Rule, _blocked.Recovery), Is.EqualTo((PlayEntryRule.NoVerifiedCandidate, PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource)));
            StringAssert.Contains("could not start: fixture settings failure", _blocked.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.AcquisitionRefused));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
        }

        [Test]
        public void DeferredBecauseTheEditorIsBusy_BlocksAsAStateChange()
        {
            _world.Starts.Enqueue(Deferred(""));
            Press();
            StringAssert.Contains("Editor state changed", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.EditorStateChangedWhileWaiting));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
        }

        // ─── AC6: 前の行と候補がある Play は取得を始めず待たない。取得の後は D-3 の順 ───

        public enum EarlierRow { ExternalLedger, Explicit, Conflict, Source, Candidate }

        [Test]
        public void EarlierRowsAndPlaysWithACandidate_NeitherStartNorWait([Values] EarlierRow row)
        {
            switch (row)
            {
                case EarlierRow.ExternalLedger: _world.ExternalLedger = true; break;
                case EarlierRow.Explicit: _world.Explicit = true; break;
                case EarlierRow.Conflict: _world.Conflict = "fixture conflict"; break;
                case EarlierRow.Source: _world.Route = PlayEntryRoute.Source; break;
                default: _world.HasCandidate = true; break;
            }
            Press();
            Assert.That((_world.StartCalls, Count("Acquiring")), Is.EqualTo((0, 0)));
            Assert.That(_transaction.CurrentPhase, Is.Not.EqualTo(PlayEntryTransaction.Phase.Acquiring));
        }

        [Test]
        public void EnteredPlayDuringTheWait_Blocks()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _transaction.OnEnteredPlayMode();
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Acquiring), "待ちは続ける");
            _world.Finish("op-a", "Acquired", candidate: true);
            Tick();
            Assert.That(Count("Enter"), Is.Zero);
            StringAssert.Contains("Editor state changed", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.EditorStateChangedWhileWaiting));
        }

        [Test]
        public void CompilingAtTheDecision_Blocks()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", "Acquired", candidate: true);
            _world.Compiling = true;
            Tick();
            Assert.That(Count("Enter"), Is.Zero);
            StringAssert.Contains("Editor state changed", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.EditorStateChangedWhileWaiting));
        }

        [Test]
        public void EarlierRowAfterTheWait_BlocksAsAStateChangeWithTheRow(
            [Values(EarlierRow.ExternalLedger, EarlierRow.Explicit, EarlierRow.Conflict, EarlierRow.Source)] EarlierRow row)
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", "Acquired", candidate: true);
            switch (row)
            {
                case EarlierRow.ExternalLedger: _world.ExternalLedger = true; break;
                case EarlierRow.Explicit: _world.Explicit = true; break;
                case EarlierRow.Conflict: _world.Conflict = "fixture conflict"; break;
                default: _world.Route = PlayEntryRoute.Source; break;
            }
            Tick();
            Assert.That((Count("Enter"), Count("Apply")), Is.EqualTo((0, 0)), "他の入口の ledger の下や判定の外で Play に入らない");
            StringAssert.Contains("Editor state changed", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.EditorStateChangedWhileWaiting));
            var expectedRule = row switch
            {
                EarlierRow.ExternalLedger => "OnePlayLedger", EarlierRow.Explicit => "ExplicitSetting", EarlierRow.Conflict => "ConflictingState",
                _ => "SourceRoute",
            };
            StringAssert.Contains("Re-check: " + expectedRule, _blocked.Reason);
            if (row == EarlierRow.Conflict) StringAssert.Contains("fixture conflict", _blocked.Reason);
        }

        [Test]
        public void RejectAfterTheCandidate_KeepsItsRuleAndRecovery_WithTheAcquisitionLine()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.Finish("op-a", "Acquired", candidate: true);
            _world.ReusableOpen = true;
            Tick();
            Assert.That((_blocked!.Rule, _blocked.Recovery), Is.EqualTo((PlayEntryRule.BuiltWithReusableScenes, PlayEntryRecovery.EmptyScene)));
            StringAssert.Contains("Content acquisition #7", _blocked.Reason);
        }

        public enum KeyChangedThen { Intervene, NoCandidate, Reusable }

        [Test]
        public void SettingsChangedDuringTheWait([Values] KeyChangedThen then)
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            _world.SameInputs = (false, "fixture detail");
            _world.Finish("op-a", "Acquired", candidate: then != KeyChangedThen.NoCandidate);
            _world.ReusableOpen = then == KeyChangedThen.Reusable;
            Tick();
            switch (then)
            {
                case KeyChangedThen.Intervene:
                    Assert.That(Count("Enter"), Is.EqualTo(1));
                    break;
                case KeyChangedThen.NoCandidate:
                    StringAssert.Contains("content settings changed", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.ContentSettingsChangedWhileWaiting));
                    StringAssert.Contains("fixture detail", _blocked.Reason);
                    Assert.That(_world.StartCalls, Is.EqualTo(1));
                    break;
                default:
                    Assert.That((_blocked!.Rule, _blocked.Recovery), Is.EqualTo((PlayEntryRule.BuiltWithReusableScenes, PlayEntryRecovery.EmptyScene)));
                    break;
            }
        }

        // ─── AC9: reload の後に途切れた待ちを閉じる ───

        [Test]
        public void CloseInterruptedWait_ClosesOnlyAnAcquiringRecord_AndCopiesTheOutcome()
        {
            var waited = new PlayEntryRecord.Acquisition { trigger = "PlayEntry", operation = 3, operationId = "op-a", startKind = "Started" };
            Assert.That(PlayEntryDecision.CloseInterruptedWait(nameof(PlayEntryRecordState.Blocked), waited, null), Is.Null);
            Assert.That(PlayEntryDecision.CloseInterruptedWait(nameof(PlayEntryRecordState.EnteredPlay), waited, null), Is.Null);

            var closed = PlayEntryDecision.CloseInterruptedWait(nameof(PlayEntryRecordState.Acquiring), waited, null)!;
            Assert.That((closed.Action, closed.Rule), Is.EqualTo((PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate)));
            StringAssert.Contains("script reload", closed.Reason);
            Assert.That(closed.Refusal?.Code, Is.EqualTo(PlayRefusalCode.ReloadInterruptedWait));
            Assert.That(closed.Acquisition!.state, Is.Empty);

            var outcome = new ContentAcquireOutcome { operation = 3, operationId = "op-a", trigger = "PlayEntry", state = "Acquired", revision = Revision, manifestSha256 = "d" };
            var copied = PlayEntryDecision.CloseInterruptedWait(nameof(PlayEntryRecordState.Acquiring), waited, outcome)!;
            Assert.That((copied.Acquisition!.state, copied.Acquisition.revision, copied.Acquisition.operation), Is.EqualTo(("Acquired", Revision, 3)));

            var other = new ContentAcquireOutcome { operation = 4, operationId = "op-b", state = "Acquired", revision = "other" };
            Assert.That(PlayEntryDecision.CloseInterruptedWait(nameof(PlayEntryRecordState.Acquiring), waited, other)!.Acquisition!.revision, Is.Empty,
                "別の id の結果は写さない");
        }

        // ─── script の reload の直前（D-11、AC9b の (1)(2) と AC9 の閉じた transaction） ───

        [Test]
        public void PressInterruptedByReload_ReturnsAPlanOnlyWhileWaitingForTheTick()
        {
            var plan = PlayEntryDecision.PressInterruptedByReload(waitingForTick: true)!;
            Assert.That((plan.Action, plan.Rule, plan.Recovery, plan.EffectiveMode, plan.Reason),
                Is.EqualTo((PlayEntryAction.Reject, PlayEntryRule.EntryFailed, PlayEntryRecovery.None, "", PlayEntryDecision.PressInterruptedByReloadReason)));
            Assert.That(PlayEntryDecision.PressInterruptedByReload(waitingForTick: false), Is.Null);
        }

        [Test]
        public void BeforeReload_WhileWaitingForTheTick_ReturnsThePlan_AndTheClosedTransactionDoesNothingAfterwards()
        {
            _transaction.OnExitingEditMode();
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));
            var (plan, _) = _transaction.OnBeforeAssemblyReload();
            Assert.That(plan!.Reason, Is.EqualTo(PlayEntryDecision.PressInterruptedByReloadReason));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
            Assert.That(_transaction.IsEntryIdle, Is.False, "閉じた transaction は依頼の処理に idle と見せない");
            _calls.Clear();
            Tick();
            Tick();
            Assert.That(_calls, Is.Empty, "閉じた後の tick は facts を集めず、判定も取得の開始も EnterPlaymode もしない");
        }

        [Test]
        public void BeforeReload_WhileWaitingForTheTick_ReturnsThePressFacts()
        {
            _world.Route = PlayEntryRoute.BuiltWithLocalEdits;
            _transaction.OnExitingEditMode();
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));
            var (plan, facts) = _transaction.OnBeforeAssemblyReload();
            Assert.That(plan, Is.Not.Null);
            Assert.That(facts, Is.Not.Null, "reload で途切れた押下の record に押下の facts を残す");
            Assert.That((facts!.RunPurpose, facts.Route), Is.EqualTo(("spring-full", PlayEntryRoute.BuiltWithLocalEdits)));
        }

        [Test]
        public void BeforeReload_InIdleOrWhileAcquiring_ReturnsNoPlan([Values] bool acquiring)
        {
            if (acquiring)
            {
                _world.Starts.Enqueue(Started("op-a"));
                Press();
                Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Acquiring));
            }
            Assert.That(_transaction.OnBeforeAssemblyReload(), Is.EqualTo(((PlayEntryPlan?)null, (PlayEntryFacts?)null)), "取得の待ちは reload の後の初期化が閉じる");
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
        }

        [Test]
        public void ClosedTransaction_WhileAcquiringWithAnotherBase_NeitherEntersNorStartsNorWritesTheRecord_WhenTheCodeUnloadOutcomeArrives()
        {
            _world.Starts.Enqueue(Started("op-a"));
            Press();
            var waitingCalls = _calls.Count;
            Assert.That(_transaction.OnBeforeAssemblyReload().Plan, Is.Null);
            // reload の前の取消の結果が、callback と domain の unload の間の tick で読めても、別の検証済みの base で Play に入らない。
            _world.Finish("op-a", "Canceled", candidate: true);
            _world.Outcomes["op-a"].interruption = ContentAcquireInterruptions.CodeUnload;
            Tick();
            Tick();
            _transaction.OnExitingEditMode();
            Assert.That(_transaction.AbandonWait(), Is.False);
            Assert.That(_transaction.RecoverInEmptyScene(), Is.False);
            Assert.That(_calls.Skip(waitingCalls), Is.Empty, "EnterPlaymode・Start・ApplyForOnePlay・CancelPlay・record の書き込みが無い");
            Assert.That((_planned, _blocked), Is.EqualTo(((PlayEntryPlan?)null, (PlayEntryPlan?)null)));
        }

        [Test]
        public void CloseInterruptedWait_CopiesTheCodeUnloadOutcome()
        {
            var waited = new PlayEntryRecord.Acquisition { trigger = "PlayEntry", operation = 3, operationId = "op-a", startKind = "Joined" };
            var outcome = new ContentAcquireOutcome
            {
                operation = 3, operationId = "op-a", trigger = "Manual", state = "Canceled", reason = ContentAcquireLauncher.ReloadCanceledReason,
                interruption = ContentAcquireInterruptions.CodeUnload,
            };
            var closed = PlayEntryDecision.CloseInterruptedWait(nameof(PlayEntryRecordState.Acquiring), waited, outcome)!;
            Assert.That((closed.Action, closed.Rule), Is.EqualTo((PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate)));
            StringAssert.Contains("script reload", closed.Reason);
            Assert.That(closed.Refusal?.Code, Is.EqualTo(PlayRefusalCode.ReloadInterruptedWait));
            Assert.That((closed.Acquisition!.state, closed.Acquisition.operationId), Is.EqualTo(("Canceled", "op-a")));
            StringAssert.Contains(ContentAcquireLauncher.ReloadCanceledReason, closed.Acquisition.reason);
        }

        // ─── S4-3d の AC10: checkout の pin と Play を押した時の取得。始まり方と待ちの後の ⑤ の分岐を見る（pin の比べ方そのものは
        // ContentAcquireLauncherTests と実機の E 系列が持つ）。候補の段の理由は pin の行を持つ（PlayEntryCandidates が作る形の写し）。───

        private const string PinLine = "The pin file UserSettings/OSMContentPin.json pins spring-full StandaloneWindows64-Player to rev-1 (manifest x).";

        [Test]
        public void Pin_UnpinnedAcquisitionRunning_WaitsForIt_ThenStartsThePinnedOneAndEnters()
        {
            _world.Running = "op-unpinned";
            _world.CandidateFailure = PinLine + " It is not installed.";
            _world.Starts.Enqueue(Deferred("op-unpinned"));
            _world.Starts.Enqueue(Started("op-pinned"));
            Press();
            Assert.That((_acquiring!.Acquisition!.startKind, _acquiring.Acquisition.operationId), Is.EqualTo(("Deferred", "op-unpinned")),
                "pin なしの操作に合流しない");
            // pin なしの取得は head を取った。pin の組ではないので候補は無いまま。
            _world.Finish("op-unpinned", "Acquired", candidate: false, trigger: ContentAcquireTriggers.Manual);
            Tick();
            Assert.That((_world.StartCalls, _transaction.CurrentPhase), Is.EqualTo((2, PlayEntryTransaction.Phase.Acquiring)));
            _world.Finish("op-pinned", "Acquired", candidate: true);
            Tick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
            Assert.That((_planned!.Revision, _planned.Acquisition!.operationId), Is.EqualTo((Revision, "op-pinned")));
        }

        [Test]
        public void Pin_ChangedWhileWaiting_BlocksAsASettingsChange_AndDoesNotEnterWithTheOldPin()
        {
            _world.CandidateFailure = PinLine + " It is not installed.";
            _world.Starts.Enqueue(Started("op-rev-1"));
            Press();
            // 待ちの間に pin を rev-2 に書き換えた: 取得は rev-1 を取ったが、今の pin の候補（rev-2）は無い。
            _world.SameInputs = (false, "");
            _world.Finish("op-rev-1", "Acquired", candidate: false);
            Tick();
            Assert.That(Count("Enter"), Is.Zero, "rev-1 で Play に入らない");
            StringAssert.Contains("content settings changed", _blocked!.Reason);
            Assert.That(_blocked!.Refusal?.Code, Is.EqualTo(PlayRefusalCode.ContentSettingsChangedWhileWaiting));
            Assert.That((_world.StartCalls, _transaction.CurrentPhase), Is.EqualTo((1, PlayEntryTransaction.Phase.Idle)));
        }

        // ─── 共有ビルドの供給は押下で固定し、待った後に違っていれば止める ───

        private void WaitForTheSharedBuild()
        {
            _world.Route = PlayEntryRoute.BuiltWithLocalEdits;
            _world.Selection = PlayEntrySelection.Resolve(PlayHostAccess.Default.Read().Require(), "spring-full", PlayEntryRoute.BuiltWithLocalEdits,
                "spring-full", PlayEntryRoute.BuiltWithLocalEdits, PlayEntrySelection.FromSaved, "", "all-full");
            _world.Starts.Enqueue(Started("op-shared"));
            Press();
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Acquiring));
            _world.Finish("op-shared", "Acquired", candidate: true);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SupplyChangedWhileAcquiring_Refuses(bool unreadable)
        {
            // 取得の間に利用目的と同名の pin が書かれた（供給は同名に変わる）か、選び直しに失敗した。候補はあるが、待った供給と違う物で入らない。
            _world.SupplyNow = () => unreadable ? throw new InvalidOperationException("fixture graph failure") : "spring-full";
            WaitForTheSharedBuild();
            Tick();
            Assert.That(_calls.Intersect(Effects), Is.Empty);
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
            Assert.That(_blocked!.Reason, unreadable ? Does.Contain("fixture graph failure") : Does.Contain("all-full").And.Contain("spring-full"));
            Assert.That(_blocked.Refusal?.Code, Is.EqualTo(unreadable ? PlayRefusalCode.Unexpected : PlayRefusalCode.SelectionChanged));
            Assert.That(_blocked.Acquisition!.operationId, Is.EqualTo("op-shared"));
        }

        [Test]
        public void SupplyUnchangedAfterAcquiring_Enters()
        {
            WaitForTheSharedBuild();
            Tick();
            Assert.That(_blocked, Is.Null, _blocked?.Reason);
            Assert.That(Count("Enter"), Is.EqualTo(1));
        }

        [Test]
        public void Pin_Unreadable_IsRefusedAndBlocksWithThePath()
        {
            const string problem = "The pin file UserSettings/OSMContentPin.json cannot be read: it is not valid JSON.";
            _world.CandidateFailure = problem;
            _world.Starts.Enqueue(Refused(problem));
            Press();
            Assert.That((_blocked!.Rule, _blocked.Recovery), Is.EqualTo((PlayEntryRule.NoVerifiedCandidate, PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource)));
            StringAssert.Contains("could not start: " + problem, _blocked.Reason);
            Assert.That((Count("Enter"), _transaction.CurrentPhase), Is.EqualTo((0, PlayEntryTransaction.Phase.Idle)));
        }

        [Test]
        public async Task Pin_MissingAtTheOrigin_BlocksWithNotFound_NotAsASettingsChange()
        {
            // 合流の答えに、temp の pin の file を読む実の launcher の比べ直しをつなぐ。操作は実の launcher で NotFound に終わらせる。
            var root = Path.Combine(Path.GetTempPath(), "osm-pe-pin", Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(root);
            try
            {
                var pin = Path.Combine(root, "pin.json");
                File.WriteAllText(pin, "{\"version\":1,\"pins\":[{\"contentSet\":\"spring-full\",\"target\":\"" + VerifyPlayLauncher.Target
                                       + "\",\"revision\":\"r-missing\",\"manifestSha256\":\"" + new string('1', 64) + "\"}]}");
                var origin = Path.Combine(root, "transport");
                var settings = new ContentAcquireSettings(Path.Combine(root, "cache"), 1024 * 1024, "spring-full", origin, "",
                    ContentOriginSettings.Origins(origin, ""), Path.Combine(root, "selection.json"), Array.Empty<string>(), pin);
                var ports = new ContentAcquirePorts(() => null, () => settings, () => DateTime.UtcNow, _ => { },
                    (_, _, _, _, _) => Task.FromResult(new ContentHeld<ContentAcquisitionResult>(new ContentAcquisitionResult(ContentAcquisitionState.NotFound,
                        "fixture NotFound", null, null, null, null, null, null, Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(),
                        Array.Empty<string>()), Array.Empty<IDisposable>())));
                var start = ContentAcquireLauncher.Start(ports, ContentAcquireTriggers.PlayEntry);
                Assert.That(start.Kind, Is.EqualTo(ContentAcquireStartKind.Started), start.Reason);
                await ContentAcquireLauncher.Running;
                _world.SameInputsPort = id => (ContentAcquireLauncher.SameInputsAsNow(ports, id, out var reason), reason);

                _world.CandidateFailure = PinLine + " It is not installed.";
                _world.Starts.Enqueue(start);
                Press();
                _world.Finish(start.OperationId, "NotFound", candidate: false);
                Tick();
                Assert.That(_blocked!.Rule, Is.EqualTo(PlayEntryRule.NoVerifiedCandidate));
                StringAssert.Contains("ended NotFound", _blocked.Reason);
                Assert.That(_blocked.Reason, Does.Not.Contain("content settings changed"), "pin を変えていなければ設定の変更と読まない");
                Assert.That(Count("Enter"), Is.Zero);
            }
            finally
            {
                if (!ContentAcquireLauncher.IsRunning) Directory.Delete(root, true);
            }
        }
    }
}
