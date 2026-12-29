#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 取り消し → tick → 適用 → 再 Play の状態機械（AC2）。Play には入らず、Editor の事実と副作用を差し替えて、再 Play の同期発火は
    /// EnterPlaymode の差し替えの中から <see cref="PlayEntryTransaction.OnExitingEditMode"/> を呼んで再現する。
    /// </summary>
    public sealed class PlayEntryTransactionTests
    {
        private const string LedgerKey = "OSM.ContentDelivery.PlayBridge.v1";
        private const string Key = "SAMPLEGAME_PLAYENTRYTEST__VALUE";
        private static readonly IReadOnlyList<KeyValuePair<string, string>> Placed =
            new[] { new KeyValuePair<string, string>(Key, "placed") };

        private readonly List<string> _calls = new();
        private readonly List<bool> _validateArguments = new();
        private PlayEntryFacts _facts = new();
        private PlayEntryPlan? _lastBlocked;
        private bool _idle;
        private bool _saveAccepted;
        private Action _enterPlaymode = () => { };
        private Action<IReadOnlyList<KeyValuePair<string, string>>> _apply = _ => { };
        private PlayEntryTransaction _transaction = null!;
        private string _savedLedger = "";
        private string? _savedValue;

        [SetUp]
        public void SetUp()
        {
            _savedLedger = SessionState.GetString(LedgerKey, string.Empty);
            SessionState.EraseString(LedgerKey);
            _savedValue = Environment.GetEnvironmentVariable(Key);
            Environment.SetEnvironmentVariable(Key, "previous");

            _calls.Clear();
            _validateArguments.Clear();
            _lastBlocked = null;
            _idle = true;
            _saveAccepted = true;
            _facts = SourceFacts();
            _enterPlaymode = ReenterSynchronously;
            _apply = _ => { };
            _transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = validate => { _validateArguments.Add(validate); _calls.Add("Collect"); return _facts; },
                CancelPlay = () => _calls.Add("Cancel"),
                IsIdle = () => _idle,
                ApplyForOnePlay = values => { _calls.Add("Apply"); _apply(values); },
                AlignFastMode = () => _calls.Add("Align"),
                EnterPlaymode = () => { _calls.Add("Enter"); _enterPlaymode(); },
                PublishPlanned = (_, _) => _calls.Add("Planned"),
                PublishBlocked = (_, plan) => { _calls.Add("Blocked"); _lastBlocked = plan; },
                ConfirmSaveScenes = () => { _calls.Add("Confirm"); return _saveAccepted; },
                ReplaceWithEmptyScene = () => _calls.Add("Replace"),
            });
        }

        [TearDown]
        public void TearDown()
        {
            Environment.SetEnvironmentVariable(Key, _savedValue);
            if (_savedLedger.Length == 0) SessionState.EraseString(LedgerKey);
            else SessionState.SetString(LedgerKey, _savedLedger);
        }

        private static PlayEntryFacts SourceFacts(bool fastMode = true) => new() { RunPurpose = "spring-full", SourceEnvironment = Placed, IsFastMode = fastMode };

        private static PlayEntryFacts OnePlayFacts() => new() { RunPurpose = "spring-full", HasOnePlayLedger = true };

        private static PlayEntryFacts DirectoryOnePlayFacts()
        {
            var facts = OnePlayFacts();
            facts.ReusableScenes = new[] { "Title" };
            facts.EnvironmentLayer = new PlayEntryConfigLayer(new Dictionary<string, string> { [PlayEntryDecision.RuntimeModeKey] = "directory" });
            return facts;
        }

        /// <summary>EnterPlaymode の呼び出しの中で ExitingEditMode が同期で来る（Phase A の疎通で確認した順序）。</summary>
        private void ReenterSynchronously()
        {
            _facts = OnePlayFacts();
            _transaction.OnExitingEditMode();
        }

        private int Count(string call) => _calls.FindAll(x => x == call).Count;

        // ═══ 通常の流れ ═══

        [Test]
        public void SourcePlay_CancelsThenAppliesAndEntersOnce()
        {
            _transaction.OnExitingEditMode();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Cancel" }));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));

            _transaction.OnTick();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Cancel", "Collect", "Apply", "Planned", "Enter", "Collect" }),
                "再 Play の同期発火は素通りし、計画を増やさない");
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
        }

        [Test]
        public void OnlyTheFinalDecisionValidatesCandidates()
        {
            _transaction.OnExitingEditMode();
            _transaction.OnTick();
            Assert.That(_validateArguments, Is.EqualTo(new[] { false, true, false }));
        }

        [Test]
        public void PassThrough_DoesNotCancel_AndPublishesThePlan()
        {
            _facts = OnePlayFacts();
            _transaction.OnExitingEditMode();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Planned" }));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
        }

        [Test]
        public void BatchPlay_LeavesNoRecord()
        {
            _facts = new PlayEntryFacts { IsBatchMode = true };
            _transaction.OnExitingEditMode();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect" }));
        }

        [Test]
        public void Tick_WaitsUntilTheEditorIsIdle()
        {
            _transaction.OnExitingEditMode();
            _idle = false;
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.Zero);
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));
            _idle = true;
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
        }

        [Test]
        public void FastMode_IsAlignedOnlyAfterTheFinalDecision()
        {
            _facts = SourceFacts(fastMode: false);
            _transaction.OnExitingEditMode();
            Assert.That(Count("Align"), Is.Zero);
            _transaction.OnTick();
            Assert.That(_calls.IndexOf("Align"), Is.LessThan(_calls.IndexOf("Apply")));
            Assert.That(Count("Align"), Is.EqualTo(1));
        }

        // ═══ 2 度押し・再入 ═══

        [Test]
        public void SecondExitingEditMode_WhileCancelled_OnlyCancelsAgain()
        {
            _transaction.OnExitingEditMode();
            _transaction.OnExitingEditMode();
            Assert.That(Count("Cancel"), Is.EqualTo(2));
            Assert.That(Count("Collect"), Is.EqualTo(1), "計画は増やさない");
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
        }

        [Test]
        public void Reentry_WithReusableSceneOpened_IsRejected_AndDoesNotInterveneAgain()
        {
            _enterPlaymode = () =>
            {
                _facts = DirectoryOnePlayFacts();
                _transaction.OnExitingEditMode();
            };
            _transaction.OnExitingEditMode();
            _transaction.OnTick();
            Assert.That(Count("Blocked"), Is.EqualTo(1));
            Assert.That(_lastBlocked!.Rule, Is.EqualTo(PlayEntryRule.DirectoryWithReusableScenes));
            Assert.That(Count("Cancel"), Is.EqualTo(2));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.EqualTo(1), "再 Play は 1 回だけ");
        }

        [Test]
        public void OnePlayLedgerWithReusableScene_IsFinalImmediately_NotRedecidedAfterTheLedgerIsGone()
        {
            _facts = DirectoryOnePlayFacts();
            _transaction.OnExitingEditMode();
            Assert.That(Count("Blocked"), Is.EqualTo(1));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));

            // HandleIdle が一回の ledger を戻した後の状態でも、別の Play として始めない。
            _facts = SourceFacts();
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.Zero);
            Assert.That(Count("Apply"), Is.Zero);
        }

        [Test]
        public void EnteredPlayMode_WhileWaiting_DoesNotReplayAfterStop()
        {
            _transaction.OnExitingEditMode();
            _transaction.OnEnteredPlayMode();
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.Zero);
        }

        // ═══ 最終判断は tick ═══

        [Test]
        public void Tick_ReDecision_RejectsWithoutSideEffects()
        {
            _transaction.OnExitingEditMode();
            _facts = new PlayEntryFacts { RunPurpose = "spring-full", ConflictReason = PlayRefusal.Create(PlayRefusalCode.VariantProfileActive, "conflict"), IsFastMode = false };
            _transaction.OnTick();
            Assert.That(Count("Blocked"), Is.EqualTo(1));
            Assert.That(Count("Apply"), Is.Zero);
            Assert.That(Count("Enter"), Is.Zero);
            Assert.That(Count("Align"), Is.Zero, "拒否の時は Play Mode Script を変えない");
        }

        [Test]
        public void Tick_ReDecision_PassThrough_EntersWithoutPlacing()
        {
            _transaction.OnExitingEditMode();
            _facts = OnePlayFacts();
            _transaction.OnTick();
            Assert.That(Count("Apply"), Is.Zero);
            Assert.That(Count("Enter"), Is.EqualTo(1));
        }

        [Test]
        public void CollectFailure_CancelsAndBlocksAtTheTick()
        {
            var failing = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => throw new InvalidOperationException("broken"),
                CancelPlay = () => _calls.Add("Cancel"),
                PublishBlocked = (_, plan) => { _calls.Add("Blocked"); _lastBlocked = plan; },
                EnterPlaymode = () => _calls.Add("Enter"),
            });
            failing.OnExitingEditMode();
            failing.OnTick();
            Assert.That(_calls, Is.EqualTo(new[] { "Cancel", "Blocked" }));
            Assert.That(_lastBlocked!.Rule, Is.EqualTo(PlayEntryRule.EntryFailed));
            Assert.That(_lastBlocked.Reason, Does.Contain("broken"));
        }

        // ═══ 例外と ledger の戻し方（実物の ContentDeliveryPlayBridge）═══

        [Test]
        public void EnterPlaymodeFailure_BlocksAndHandleIdleRestoresTheOnePlayLedger()
        {
            _apply = ContentDeliveryPlayBridge.ApplyForOnePlay;
            _enterPlaymode = () => throw new InvalidOperationException("refused");
            _transaction.OnExitingEditMode();
            _transaction.OnTick();

            Assert.That(Count("Blocked"), Is.EqualTo(1));
            Assert.That(_lastBlocked!.Reason, Does.Contain("refused"));
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
            Assert.That(Environment.GetEnvironmentVariable(Key), Is.EqualTo("placed"), "入口は Reset を呼ばない");

            ContentDeliveryPlayBridge.HandleIdle(isPlaying: false, isPlayingOrWillChangePlaymode: false);
            Assert.That(Environment.GetEnvironmentVariable(Key), Is.EqualTo("previous"));
            Assert.That(ContentDeliveryPlayBridge.HasOnePlayLedger, Is.False);
        }

        [Test]
        public void ApplyFailure_Blocks_AndDoesNotEnter()
        {
            _apply = _ => throw new InvalidOperationException("apply failed");
            _transaction.OnExitingEditMode();
            _transaction.OnTick();
            Assert.That(Count("Blocked"), Is.EqualTo(1));
            Assert.That(Count("Enter"), Is.Zero);
        }

        [Test]
        public void ManualLedger_IsUntouchedByARejection_AndByHandleIdle()
        {
            Environment.SetEnvironmentVariable(Key, "window");
            SessionState.SetString(LedgerKey, "{\"keys\":[\"" + Key + "\"],\"previous\":[\"previous\"],\"installed\":[\"window\"]}");
            _facts = new PlayEntryFacts
            {
                RunPurpose = "spring-full", HasManualLedger = true, ReusableScenes = new[] { "Title" },
                EnvironmentLayer = new PlayEntryConfigLayer(new Dictionary<string, string> { [PlayEntryDecision.RuntimeModeKey] = "directory" }),
            };

            _transaction.OnExitingEditMode();
            Assert.That(_transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick), "手動の ledger は tick まで残る");
            _transaction.OnTick();
            ContentDeliveryPlayBridge.HandleIdle(isPlaying: false, isPlayingOrWillChangePlaymode: false);

            Assert.That(Count("Blocked"), Is.EqualTo(1));
            Assert.That(ContentDeliveryPlayBridge.HasManualLedger, Is.True);
            Assert.That(Environment.GetEnvironmentVariable(Key), Is.EqualTo("window"));
        }

        // ═══ 混成の経路（snapshot の準備と解除）═══

        private readonly List<string> _snapshotCalls = new();

        /// <summary>
        /// port の状態から facts を作る混成の経路の模擬。ApplyForOnePlay の後は実効 mode が directory で 1 回の ledger があり、
        /// 準備の後は session が開いている Scene と一致する。判定は実際の <see cref="PlayEntryDecision.Decide"/> を通す。
        /// </summary>
        private sealed class SnapshotWorld
        {
            internal bool Prepared;
            internal bool Applied;
            internal bool SkipPrepare;
            internal bool FailPrepare;

            internal PlayEntryFacts Facts()
            {
                var facts = new PlayEntryFacts
                {
                    RunPurpose = "spring-full",
                    Route = PlayEntryRoute.BuiltWithOpenScenes,
                    Candidate = new PlayEntryCandidate("revision-1", PurposeLaunchSettings.DirectoryPlay("root", "digest", "revision-1", "Full",
                        SampleGameBuildPurposes.SpringFull.RuntimeDefaults, "Title"), false),
                    OpenScenes = new[] { ("Title", "Assets/SampleGame/Scenes/Title.unity") },
                    ReusableScenes = new[] { "Assets/SampleGame/Scenes/Title.unity" },
                    HasOnePlayLedger = Applied,
                    SnapshotMatchesOpenScenes = Prepared,
                };
                if (Applied)
                    facts.EnvironmentLayer = new PlayEntryConfigLayer(new Dictionary<string, string> { [PlayEntryDecision.RuntimeModeKey] = "directory" });
                return facts;
            }
        }

        private PlayEntryTransaction SnapshotTransaction(SnapshotWorld world)
        {
            _snapshotCalls.Clear();
            PlayEntryTransaction? transaction = null;
            transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => world.Facts(),
                CancelPlay = () => _snapshotCalls.Add("Cancel"),
                IsIdle = () => _idle,
                ApplyForOnePlay = _ => { _snapshotCalls.Add("Apply"); world.Applied = true; },
                EnterPlaymode = () =>
                {
                    _snapshotCalls.Add("Enter");
                    _enterPlaymode();
                    // EnterPlaymode の中で 2 回目の ExitingEditMode が同期で来る。
                    transaction!.OnExitingEditMode();
                },
                PublishPlanned = (_, plan) => _snapshotCalls.Add("Planned:" + plan.Rule),
                PublishBlocked = (_, plan) => { _snapshotCalls.Add("Blocked:" + plan.Rule); _lastBlocked = plan; },
                PrepareSnapshot = () =>
                {
                    _snapshotCalls.Add("Prepare");
                    if (world.FailPrepare) throw new InvalidOperationException("prepare failed");
                    if (!world.SkipPrepare) world.Prepared = true;
                },
                ReleaseSnapshot = () => { _snapshotCalls.Add("Release"); world.Prepared = false; },
                CloseObservation = () => _snapshotCalls.Add("Close"),
            });
            return transaction;
        }

        private int SnapshotCount(string call) => _snapshotCalls.FindAll(x => x == call).Count;

        [Test]
        public void Snapshot_Reentry_PassesOnlyInsideTheOwnEnterPlaymode()
        {
            _enterPlaymode = () => { };
            var world = new SnapshotWorld();
            var transaction = SnapshotTransaction(world);

            transaction.OnExitingEditMode();
            Assert.That(_snapshotCalls, Is.EqualTo(new[] { "Cancel" }), "1 回目の ExitingEditMode は取り消す");
            transaction.OnTick();

            Assert.That(_snapshotCalls, Is.EqualTo(new[] { "Cancel", "Prepare", "Apply", "Planned:SnapshotRoute", "Enter" }),
                "準備 → 宣言 → ledger → 再 Play の順で、2 回目の ExitingEditMode は再入の行で素通りする");
            Assert.That(SnapshotCount("Cancel"), Is.EqualTo(1));
            Assert.That(SnapshotCount("Enter"), Is.EqualTo(1));
            Assert.That(_snapshotCalls.FindAll(x => x.StartsWith("Blocked", StringComparison.Ordinal)), Is.Empty);
        }

        [Test]
        public void Snapshot_WithoutTheSession_TheReentryIsRejected()
        {
            _enterPlaymode = () => { };
            var world = new SnapshotWorld { SkipPrepare = true };
            var transaction = SnapshotTransaction(world);
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(_snapshotCalls, Does.Contain("Blocked:DirectoryWithReusableScenes"), "session が無ければ従来の拒否");
            Assert.That(SnapshotCount("Cancel"), Is.EqualTo(2));
        }

        [Test]
        public void Snapshot_ReentryRuleOutsideTheOwnEnterPlaymode_IsCancelledAndReleased()
        {
            // 前の Play の session と ledger が残った状態で、利用者が Play を押した。
            var world = new SnapshotWorld { Prepared = true, Applied = true };
            var transaction = SnapshotTransaction(world);
            transaction.OnExitingEditMode();
            Assert.That(_snapshotCalls, Is.EqualTo(new[] { "Cancel", "Release", "Blocked:SnapshotReentry" }));
            Assert.That(_lastBlocked?.Refusal?.Code, Is.EqualTo(PlayRefusalCode.SnapshotReleased));
            Assert.That(_lastBlocked?.Refusal?.NextAction, Is.Not.Empty);
            Assert.That(_lastBlocked!.Action, Is.EqualTo(PlayEntryAction.Reject));
            Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
        }

        [Test]
        public void LedgerReplacedDuringSynchronousReentryIsRefused()
        {
            var host = PlayHostAccess.Default.Read().Require();
            var facts = SourceFacts();
            var generation = "accepted";
            PlayEntrySelection Selection(string value) => PlayEntrySelection.Resolve(host, host.Default.Name,
                PlayEntryRoute.Source, host.Default.Name, PlayEntryRoute.Source, PlayEntrySelection.FromSaved, value);
            facts.Selection = Selection(generation);
            PlayEntryTransaction? transaction = null;
            PlayRefusal? refusal = null;
            transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => facts,
                OnePlayLedgerGeneration = () => generation,
                EnterPlaymode = () =>
                {
                    generation = "replaced";
                    facts.Selection = Selection(generation);
                    transaction!.OnExitingEditMode();
                },
                PublishBlocked = (_, plan) => refusal = plan.Refusal,
            });
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.PlaySettingsReplaced));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        [Test]
        public void Snapshot_PrepareFailure_DoesNotEnter_AndReleases()
        {
            var world = new SnapshotWorld { FailPrepare = true };
            var transaction = SnapshotTransaction(world);
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(_snapshotCalls, Is.EqualTo(new[] { "Cancel", "Prepare", "Release", "Blocked:EntryFailed" }));
            Assert.That(_lastBlocked!.Reason, Does.Contain("prepare failed"));
        }

        [Test]
        public void Snapshot_EnterPlaymodeFailure_Releases()
        {
            _enterPlaymode = () => throw new InvalidOperationException("refused");
            var world = new SnapshotWorld();
            var transaction = SnapshotTransaction(world);
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(_snapshotCalls, Is.EqualTo(new[] { "Cancel", "Prepare", "Apply", "Planned:SnapshotRoute", "Enter", "Release", "Blocked:EntryFailed" }));
        }

        [Test]
        public void NotReachingPlay_ReleasesAndClosesTheObservationOnTheNextIdleTick()
        {
            _enterPlaymode = () => { };
            var world = new SnapshotWorld();
            var transaction = SnapshotTransaction(world);
            transaction.OnExitingEditMode();
            _idle = true;
            transaction.OnTick();
            _snapshotCalls.Clear();

            // EnterPlaymode の要求が Play に至らず、Editor が idle に戻った。
            transaction.OnTick();
            Assert.That(_snapshotCalls, Is.EqualTo(new[] { "Release", "Close" }));
            transaction.OnTick();
            Assert.That(_snapshotCalls, Is.EqualTo(new[] { "Release", "Close" }), "1 回だけ");
        }

        [Test]
        public void ReachingPlay_DoesNotReleaseOnTheIdleTick()
        {
            _enterPlaymode = () => { };
            var world = new SnapshotWorld();
            var transaction = SnapshotTransaction(world);
            transaction.OnExitingEditMode();
            transaction.OnTick();
            transaction.OnEnteredPlayMode();
            _snapshotCalls.Clear();
            transaction.OnTick();
            Assert.That(_snapshotCalls, Is.Empty, "Play の後の解除は EnteredEditMode が持つ");
        }

        [Test]
        public void SourcePlay_NotReachingPlay_AlsoClosesTheObservation()
        {
            var closed = 0;
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => SourceFacts(),
                CloseObservation = () => closed++,
            });
            transaction.OnExitingEditMode();
            transaction.OnTick();
            transaction.OnTick();
            Assert.That(closed, Is.EqualTo(1), "Planned のまま Play に至らない Play の観測を閉じる");
        }

        // ═══ Play の待ちの寿命（素通り・引き取り・次の押下。S5-a の AC6・AC7）═══

        /// <summary>Play の待ちの port の列だけを記録する transaction（素通りになる facts を返す）。</summary>
        private PlayEntryTransaction WaitTransaction(Func<PlayEntryFacts> facts, Action? onPlanned = null) =>
            new(new PlayEntryPorts
            {
                CollectFacts = _ => { _calls.Add("Collect"); return facts(); },
                CancelPlay = () => _calls.Add("Cancel"),
                IsIdle = () => _idle,
                PublishPlanned = (_, _) => { _calls.Add("Planned"); onPlanned?.Invoke(); },
                PublishBlocked = (_, plan) => { _calls.Add("Blocked"); _lastBlocked = plan; },
                ReleaseSnapshot = () => _calls.Add("Release"),
                CloseObservation = () => _calls.Add("Close"),
                EnterPlaymode = () => _calls.Add("Enter"),
            });

        [Test]
        public void PassThroughPlanned_NotReachingPlay_ClosesOnTheNextIdleTick([Values] bool publishThrows)
        {
            var transaction = WaitTransaction(OnePlayFacts, () => { if (publishThrows) throw new InvalidOperationException("publish failed"); });
            if (publishThrows) Assert.Throws<InvalidOperationException>(transaction.OnExitingEditMode);
            else transaction.OnExitingEditMode();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Planned" }), "素通りは取り消さない");
            Assert.That(transaction.IsEntryIdle, Is.False, "素通りの Play の待ちの間は入口が idle でない");

            _idle = false;
            transaction.OnTick();
            Assert.That(Count("Close"), Is.Zero, "Play の移行の間（idle でない）は閉じない");
            _idle = true;
            transaction.OnTick();
            transaction.OnTick();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Planned", "Release", "Close" }), "最初の idle の tick で 1 回だけ閉じる");
            Assert.That(transaction.IsEntryIdle, Is.True);
        }

        [Test]
        public void PassThroughPlanned_ReachingPlay_DoesNotClose()
        {
            var transaction = WaitTransaction(OnePlayFacts);
            transaction.OnExitingEditMode();
            transaction.OnEnteredPlayMode();
            transaction.OnTick();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Planned" }));
        }

        [Test]
        public void ResumedAwaitingPlay_ClosesOnceOnTheFirstIdleTick_UnlessPlayWasEntered([Values] bool enteredFirst)
        {
            var transaction = WaitTransaction(OnePlayFacts);
            transaction.ResumeAwaitingPlay();
            Assert.That(transaction.IsEntryIdle, Is.False);
            _idle = false;
            transaction.OnTick();
            Assert.That(_calls, Is.Empty, "引き取った直後でも idle でない tick では閉じない");
            if (enteredFirst) transaction.OnEnteredPlayMode();
            _idle = true;
            transaction.OnTick();
            transaction.OnTick();
            Assert.That(_calls, Is.EqualTo(enteredFirst ? Array.Empty<string>() : new[] { "Release", "Close" }));
        }

        [Test]
        public void ResumeAwaitingPlay_AfterTheTransactionClosedForReload_DoesNothing()
        {
            var transaction = WaitTransaction(OnePlayFacts);
            transaction.OnBeforeAssemblyReload();
            transaction.ResumeAwaitingPlay();
            transaction.OnTick();
            Assert.That(_calls, Is.Empty);
        }

        [Test]
        public void NextPress_WhileAPreviousWaitRemains_SettlesThePreviousWaitFirst()
        {
            var transaction = WaitTransaction(OnePlayFacts);
            transaction.OnExitingEditMode();
            // Play に入らず、idle の閉じの tick より先に次の押下が来た。
            transaction.OnExitingEditMode();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Planned", "Release", "Close", "Collect", "Planned" }),
                "前の待ちを確定してから新しい押下を受ける");

            transaction.OnEnteredPlayMode();
            transaction.OnTick();
            Assert.That(_calls, Has.Count.EqualTo(6), "前の待ちが新しい押下の後で閉じない");
        }

        [Test]
        public void NextPress_WhileAPreviousWaitRemains_ReleasesOnlyThePreviousOnePlayLedger([Values] bool replacedBeforeThePress)
        {
            // 「1 回の Play で戻す」ledger の模擬。値は世代で、ApplyForOnePlay が置くたびに変わる。ledger があれば判定は OnePlayLedger の素通り。
            var ledger = "";
            var generation = 0;
            PlayEntryTransaction? transaction = null;
            transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => { _calls.Add("Collect"); return ledger.Length != 0 ? OnePlayFacts() : SourceFacts(); },
                CancelPlay = () => _calls.Add("Cancel"),
                IsIdle = () => _idle,
                ApplyForOnePlay = _ => { _calls.Add("Apply"); ledger = "g" + ++generation; },
                // 入口自身の EnterPlaymode の中で同期の ExitingEditMode が来る（再入）。
                EnterPlaymode = () => { _calls.Add("Enter"); transaction!.OnExitingEditMode(); },
                PublishPlanned = (_, plan) => _calls.Add("Planned:" + plan.Rule),
                PublishBlocked = (_, plan) => _calls.Add("Blocked:" + plan.Rule),
                ReleaseSnapshot = () => _calls.Add("Release"),
                CloseObservation = () => _calls.Add("Close"),
                OnePlayLedgerGeneration = () => ledger,
                ReleaseOnePlayLedger = g =>
                {
                    var released = g.Length != 0 && g == ledger;
                    _calls.Add("ReleaseLedger:" + (released ? "released" : "kept"));
                    if (released) ledger = "";
                },
            });
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(_calls, Is.EqualTo(new[] { "Collect", "Cancel", "Collect", "Apply", "Planned:SourceRoute", "Enter", "Collect" }));
            // Play に入らず、idle の tick（ledger を戻す HandleIdle）より先に次の押下が来た。Play As が先に置き直した場合もある。
            if (replacedBeforeThePress) ledger = "g-play-as";
            _calls.Clear();
            transaction.OnExitingEditMode();

            if (replacedBeforeThePress)
            {
                Assert.That(_calls, Is.EqualTo(new[] { "Release", "Close", "ReleaseLedger:kept", "Collect", "Planned:OnePlayLedger" }),
                    "置き直された ledger は戻さず、その ledger の Play として受ける");
                Assert.That(ledger, Is.EqualTo("g-play-as"));
            }
            else
            {
                Assert.That(_calls, Is.EqualTo(new[] { "Release", "Close", "ReleaseLedger:released", "Collect", "Cancel" }),
                    "前の押下の ledger を戻してから、新しい押下を前の値の素通りにせず判定する");
                Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));
                Assert.That(ledger, Is.Empty);
            }
        }

        [Test]
        public void TickReadFailure_BlocksWithThePressFacts()
        {
            PlayEntryFacts? published = null;
            var press = new PlayEntryFacts
            {
                RunPurpose = "spring-full", Route = PlayEntryRoute.Built, HasVariantProfile = true, SourceEnvironment = Placed, IsFastMode = true,
            };
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = validate => validate ? throw new InvalidOperationException("tick read failed") : press,
                CancelPlay = () => _calls.Add("Cancel"),
                PublishBlocked = (facts, plan) => { published = facts; _lastBlocked = plan; },
            });
            transaction.OnExitingEditMode();
            Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));
            transaction.OnTick();
            Assert.That(_lastBlocked!.Rule, Is.EqualTo(PlayEntryRule.EntryFailed));
            Assert.That(_lastBlocked.Reason, Does.Contain("tick read failed"));
            Assert.That(published, Is.Not.Null);
            Assert.That((published!.RunPurpose, published.Route, published.HasVariantProfile), Is.EqualTo(("spring-full", PlayEntryRoute.Built, true)));
        }

        // ═══ 回復操作 ═══

        [Test]
        public void Recovery_SaveRefused_KeepsTheSceneAndDoesNotPlay()
        {
            _saveAccepted = false;
            Assert.That(_transaction.RecoverInEmptyScene(), Is.False);
            Assert.That(_calls, Is.EqualTo(new[] { "Confirm" }));
        }

        [Test]
        public void Recovery_SaveAccepted_ReplacesTheSceneThenEnters()
        {
            _enterPlaymode = () => { };
            Assert.That(_transaction.RecoverInEmptyScene(), Is.True);
            Assert.That(_calls, Is.EqualTo(new[] { "Confirm", "Replace", "Enter" }));
        }
    }
}
