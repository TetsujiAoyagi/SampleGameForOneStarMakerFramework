#nullable enable

using OneStarMaker.Editor.Play;
using OneStarMaker.Editor.Play.Player;
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// AC1・AC2: 登録の 4 状態と、受理の後に状態を失った時の終わり方。製品の入口の関数に独立した読取器を渡し、開始側の副作用と
    /// 回収側の呼出しを別々に数える。製品の登録（<see cref="PlayHostAccess.Default"/>）は変えない。
    /// </summary>
    public sealed class PlayHostAccessTests
    {
        private string _root = "";

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-hacc", Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private PlayHostAccess Ready() => PlayHostFixture.Access(PlayHostFixture.Definition(_root));
        private static PlayHostAccess Unadopted() => new(() => PlayHostRegistration.NotAdopted);

        /// <summary>未採用・未準備（構築中の再入）・不正（欠落・例外・null・値の不正）の読取器。未準備は factory の中から読む。</summary>
        private IEnumerable<(string Name, Func<Action<PlayHostAccess>, PlayHostState> Run)> NonReady()
        {
            yield return ("unadopted", use => { var a = Unadopted(); use(a); return a.Read().State; });
            yield return ("missing", use => { var a = new PlayHostAccess(null); use(a); return a.Read().State; });
            yield return ("throwing", use => { var a = new PlayHostAccess(() => throw new InvalidOperationException("boom")); use(a); return a.Read().State; });
            yield return ("null", use => { var a = new PlayHostAccess(() => null!); use(a); return a.Read().State; });
            yield return ("invalid", use =>
            {
                var definition = PlayHostFixture.Definition(_root);
                definition.DefaultDeclaration = "not-declared";
                var a = PlayHostFixture.Access(definition);
                use(a);
                return a.Read().State;
            });
            yield return ("reentrant", use =>
            {
                PlayHostAccess? access = null;
                var state = PlayHostState.Ready;
                Exception? failure = null;
                access = new PlayHostAccess(() =>
                {
                    // factory の中の例外は登録の失敗（Invalid）に変わるので、検査の失敗は外へ持ち出して投げ直す。
                    try { use(access!); }
                    catch (Exception ex) { failure = ex; }
                    state = access!.Read().State;
                    return PlayHostRegistration.Adopt(PlayHostFixture.Definition(_root));
                });
                access.Read();
                if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
                return state;
            });
        }

        // ═══ AC1: 4 状態 ═══

        [Test]
        public void FourStates_AreDistinct_AndReadyIsBuiltOnce()
        {
            var builds = 0;
            var ready = new PlayHostAccess(() => { builds++; return PlayHostRegistration.Adopt(PlayHostFixture.Definition(_root)); });
            Assert.That(ready.Read().State, Is.EqualTo(PlayHostState.Ready));
            Assert.That(ready.ForNewOperation(), Is.SameAs(ready.Read().Host));
            Assert.That(builds, Is.EqualTo(1), "domain の間 1 回だけ作る");

            Assert.That(Unadopted().ForNewOperation(), Is.Null, "未採用は null（呼び手は何もしない）");
            var states = new Dictionary<string, PlayHostState>();
            foreach (var (name, run) in NonReady()) states[name] = run(_ => { });
            Assert.That(states, Is.EqualTo(new Dictionary<string, PlayHostState>
            {
                ["unadopted"] = PlayHostState.Unadopted, ["missing"] = PlayHostState.Invalid, ["throwing"] = PlayHostState.Invalid,
                ["null"] = PlayHostState.Invalid, ["invalid"] = PlayHostState.Invalid, ["reentrant"] = PlayHostState.NotReady,
            }));
            var invalid = new PlayHostAccess(() => throw new InvalidOperationException("boom"));
            Assert.That(Assert.Throws<InvalidOperationException>(() => invalid.ForNewOperation())!.Message, Does.Contain("boom"), "理由つきの拒否");
        }

        [Test]
        public void FourStates_NewOperationsStartOnlyWhenReady()
        {
            using var verifyRefusal = new PlayHostFixture.VerifyRefusalScope();
            foreach (var (name, run) in NonReady())
            {
                var unadopted = name == "unadopted";
                run(access =>
                {
                    // 取得: 設定を作らない（cache・取得元に触れない）。
                    Assert.Throws<InvalidOperationException>(() => ContentAcquireLauncher.LoadSettings(access, PlayHostFixture.Extra), name);
                    // 依頼: 取らない。未採用は黙り、他は理由。
                    var claim = ContentAcquireRequests.CanClaim(access);
                    Assert.That(claim.Claim, Is.False, name);
                    Assert.That(claim.Refusal?.Code, Is.EqualTo(unadopted ? null : access.Read().Refusal?.Code), name);
                    // 掃除: 印を立てず、store を開かない。
                    var marked = false;
                    var opened = false;
                    ContentRetentionHost.RunIdleReclaim(new ContentRetentionPorts
                    {
                        IsBatchMode = () => false, IdleReclaimTried = () => false, MarkIdleReclaimTried = () => marked = true,
                        OpenStore = _ => { opened = true; throw new InvalidOperationException("must not open"); }, Log = _ => { },
                    }, "owner", () => throw new InvalidOperationException("must not read inputs"), access);
                    Assert.That((marked, opened), Is.EqualTo((false, false)), name);
                    // Player: 製品の port を作らない。拒否の理由は未採用以外で 1 回。
                    var portsMade = 0;
                    var rejects = new List<string>();
                    if (!unadopted) UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error,
                        new System.Text.RegularExpressions.Regex(@"^\[PlayerOverlay\]"));
                    var result = PlayerOverlayLaunch.Launch(access, _ => { portsMade++; return new PlayerOverlayLaunchPorts(); },
                        PlayHostFixture.IsolatedPlayerNotice(), rejects.Add);
                    Assert.That((result, portsMade, rejects.Count), Is.EqualTo(((PlayerOverlayLaunchResult?)null, 0, unadopted ? 0 : 1)), name);
                    // Verify: 副作用より前に拒否（同期で終わる）。
                    PlayHostFixture.ExpectVerifyHostRefusal("verify " + PlayHostFixture.Extra, access.Read().Refusal!);
                    var verify = VerifyPlayLauncher.VerifyAsync(access, PlayHostFixture.Declare(PlayHostFixture.Extra), false);
                    Assert.That(verify.IsCompleted, Is.True, name);
                    Assert.That(verify.Result.Stage, Is.EqualTo(VerifyPlayStage.Start), name);
                });
            }
        }

        [Test]
        public void FourStates_ReadyStartsEachEntryOnce()
        {
            var access = Ready();
            Assert.That(ContentAcquireRequests.CanClaim(access), Is.EqualTo((true, (PlayRefusal?)null)));
            Assert.That(ContentAcquireLauncher.LoadSettings(access, PlayHostFixture.Extra).RunPurpose, Is.EqualTo(PlayHostFixture.Extra));
            var marks = 0;
            ContentRetentionHost.RunIdleReclaim(new ContentRetentionPorts
            {
                IsBatchMode = () => false, IdleReclaimTried = () => false, MarkIdleReclaimTried = () => marks++,
                OpenStore = _ => throw new InvalidOperationException("fixture store"), Log = _ => { },
            }, "owner", () => throw new InvalidOperationException("fixture inputs"), access);
            Assert.That(marks, Is.EqualTo(1));
            var portsMade = 0;
            Assert.Throws<InvalidOperationException>(() => PlayerOverlayLaunch.Launch(access, host =>
            {
                portsMade++;
                return new PlayerOverlayLaunchPorts { LocatePlayer = () => throw new InvalidOperationException("stop here") };
            }, PlayHostFixture.IsolatedPlayerNotice(), _ => { }), "Ready は製品の port を作って起動の段へ進む");
            Assert.That(portsMade, Is.EqualTo(1));
        }

        [Test]
        public void FourStates_UnadoptedPlay_LeavesTheEditorAlone()
        {
            var calls = new List<string>();
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => { calls.Add("Collect"); return new PlayEntryFacts { HostUnadopted = true }; },
                CancelPlay = () => calls.Add("Cancel"),
                ApplyForOnePlay = _ => calls.Add("Apply"),
                EnterPlaymode = () => calls.Add("Enter"),
                PublishPlanned = (_, _) => calls.Add("Planned"),
                PublishBlocked = (_, _) => calls.Add("Blocked"),
                ReleaseOnePlayLedger = _ => calls.Add("Release"),
            });
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(transaction.OnEnteredPlayMode(), Is.False, "窓を開かない");
            transaction.OnTick();
            Assert.That(calls, Is.EqualTo(new[] { "Collect" }), "取消・record・ledger の書込 0");
        }

        [Test]
        public void FourStates_NonReadyPress_IsRejectedWithItsReason()
        {
            foreach (var (name, run) in NonReady())
            {
                if (name == "unadopted") continue;
                run(access =>
                {
                    var calls = new List<string>();
                    PlayEntryPlan? blocked = null;
                    var transaction = new PlayEntryTransaction(new PlayEntryPorts
                    {
                        CollectFacts = _ => { calls.Add("Collect"); access.ForNewOperation(); return new PlayEntryFacts(); },
                        CancelPlay = () => calls.Add("Cancel"),
                        ApplyForOnePlay = _ => calls.Add("Apply"),
                        EnterPlaymode = () => calls.Add("Enter"),
                        StartAcquisition = () => { calls.Add("Acquire"); throw new InvalidOperationException("must not start"); },
                        PublishBlocked = (_, plan) => { calls.Add("Blocked"); blocked = plan; },
                    });
                    transaction.OnExitingEditMode();
                    transaction.OnTick();
                    Assert.That(calls, Is.EqualTo(new[] { "Collect", "Cancel", "Collect", "Blocked" }), name + ": 既定の Play に落ちない");
                    Assert.That(blocked!.Rule, Is.EqualTo(PlayEntryRule.EntryFailed), name);
                });
            }
        }

        // ═══ AC2: 受理の後に状態・選択を失う ═══

        private static PlayEntrySelection Selection(PlayEntryHost host, string declaration, PlayEntryRoute route = PlayEntryRoute.Source) =>
            PlayEntrySelection.Resolve(host, declaration, route, declaration, route, PlayEntrySelection.FromSaved, string.Empty);

        private (PlayEntryTransaction Transaction, List<string> Calls, List<PlayEntrySelection> Pins) PinnedTransaction(
            Func<PlayEntrySelection, PlayEntryFacts> pinned, PlayEntryFacts press, Action<PlayEntryPlan>? blocked = null)
        {
            var calls = new List<string>();
            var pins = new List<PlayEntrySelection>();
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => { calls.Add("Collect"); return press; },
                CollectPinnedFacts = (_, selection) => { calls.Add("CollectPinned"); pins.Add(selection); return pinned(selection); },
                CancelPlay = () => calls.Add("Cancel"),
                ApplyForOnePlay = _ => calls.Add("Apply"),
                EnterPlaymode = () => calls.Add("Enter"),
                PublishPlanned = (_, _) => calls.Add("Planned"),
                PublishBlocked = (_, plan) => { calls.Add("Blocked"); blocked?.Invoke(plan); },
                StartAcquisition = () => { calls.Add("AcquireUnpinned"); throw new InvalidOperationException("unpinned"); },
                StartAcquisitionFor = selection =>
                {
                    calls.Add("Acquire:" + selection.Declaration);
                    return new ContentAcquireStart(ContentAcquireStartKind.Refused, 0, "", "", "fixture refuses");
                },
                ReleaseOnePlayLedger = generation => calls.Add("Release:" + generation),
            });
            return (transaction, calls, pins);
        }

        private PlayEntryFacts SourceFacts(PlayEntryHost host, string declaration) =>
            new() { RunPurpose = declaration, Host = host, Selection = Selection(host, declaration), SourceEnvironment = new[] { new KeyValuePair<string, string>("ALTGAME_FIXTURE__VALUE", "1") }, IsFastMode = true };

        [Test]
        public void FinishAfterStateLoss_HostLostBeforeTheTick_ClosesOnceWithoutEntering()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var (transaction, calls, _) = PinnedTransaction(_ => throw new InvalidOperationException("host lost"), SourceFacts(host, PlayHostFixture.Extra));
            transaction.OnExitingEditMode();
            transaction.OnTick();
            transaction.OnTick();
            Assert.That(calls, Is.EqualTo(new[] { "Collect", "Cancel", "CollectPinned", "Blocked" }));
            Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.Idle));
        }

        [Test]
        public void FinishAfterStateLoss_SelectionChangedBeforeTheTick_BlocksTheAcceptedPress()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            foreach (var (label, changed) in new (string, Func<PlayEntrySelection, PlayEntrySelection>)[]
                     {
                         ("declaration", _ => Selection(host, PlayHostFixture.Other)),
                         ("route", pin => PlayEntrySelection.Resolve(host, pin.Declaration, PlayEntryRoute.Source, pin.Declaration, PlayEntryRoute.Built,
                             PlayEntrySelection.FromSaved, string.Empty)),
                         ("saved declaration", pin => PlayEntrySelection.Resolve(host, pin.Declaration, PlayEntryRoute.Source, PlayHostFixture.Other,
                             PlayEntryRoute.Source, PlayEntrySelection.FromSaved, string.Empty)),
                     })
            {
                PlayRefusal? refusal = null;
                var (transaction, calls, pins) = PinnedTransaction(pin => SourceFacts(host, PlayHostFixture.Extra).With(changed(pin)),
                    SourceFacts(host, PlayHostFixture.Extra), plan => refusal = plan.Refusal);
                transaction.OnExitingEditMode();
                transaction.OnTick();
                Assert.That(pins[0].Declaration, Is.EqualTo(PlayHostFixture.Extra), label + ": 押下で固定した選択で読む");
                Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.SelectionChanged), label);
                Assert.That(refusal?.NextAction, Is.Not.Empty);
                Assert.That(calls, Is.EqualTo(new[] { "Collect", "Cancel", "CollectPinned", "Blocked" }), label + ": A の Blocked、B の適用・起動 0");
            }
            // 変更なしなら固定した A のまま進む。
            var (same, sameCalls, _) = PinnedTransaction(pin => SourceFacts(host, PlayHostFixture.Extra), SourceFacts(host, PlayHostFixture.Extra));
            same.OnExitingEditMode();
            same.OnTick();
            Assert.That(sameCalls, Has.Member("Apply"));
            Assert.That(sameCalls, Has.Member("Enter"));
        }

        [Test]
        public void FinishAfterStateLoss_AcquisitionUsesThePinnedDeclaration()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var press = SourceFacts(host, PlayHostFixture.Extra);
            press.SourceEnvironment = null;
            press.Route = PlayEntryRoute.Built;
            var pinned = PlayEntrySelection.Resolve(host, PlayHostFixture.Extra, PlayEntryRoute.Built, PlayHostFixture.Extra, PlayEntryRoute.Built,
                PlayEntrySelection.FromSaved, string.Empty);
            press.Selection = pinned;
            var (transaction, calls, _) = PinnedTransaction(_ =>
            {
                var facts = new PlayEntryFacts { RunPurpose = PlayHostFixture.Extra, Route = PlayEntryRoute.Built, Host = host, Selection = pinned };
                return facts;
            }, press);
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(calls, Has.Member("Acquire:" + PlayHostFixture.Extra));
            Assert.That(calls, Has.No.Member("AcquireUnpinned"), "保存値で取得しない");
        }

        // ═══ AC2: Player の単一監視 ═══

        private sealed class MemoryLocation
        {
            internal string Value = "";
            internal int Erases;
            internal PlayerObservationLocation Location => new(() => Value, v => Value = v, () => { Value = ""; Erases++; });
        }

        private string WriteAttempt(string root, int pid, string ticks, PlayerOverlayStartup startup = PlayerOverlayStartup.Pending)
        {
            var path = Path.Combine(_root, root, "last-attempt.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            PlayerOverlayRecords.WriteAttempt(path, new PlayerOverlayAttempt
            {
                outcome = nameof(PlayerOverlayOutcome.Launched), pid = pid, launchedUtcTicks = ticks, startup = startup.ToString(),
                playerLogPath = Path.Combine(_root, root, "p.log"),
            });
            return path;
        }

        private static bool Pump(MemoryLocation memory, List<string> diagnoses, List<string>? reports = null,
            PlayerProcessLiveness liveness = PlayerProcessLiveness.Exited) =>
            PlayerOverlayStartupObserver.PumpOnce(memory.Location, _ => liveness, _ => null, _ => 1, a => reports?.Add(a.startup), diagnoses.Add);

        [Test]
        public void FinishAfterStateLoss_PlayerObservation_KeepsAAndRefusesBUntilAEnds()
        {
            var memory = new MemoryLocation();
            var a = WriteAttempt("a", 11, "100");
            memory.Location.Write(a, 11, "100");
            var b = PlayerObservationLocation.Normalize(Path.Combine(_root, "b", "last-attempt.json"));

            // 登録を失っても（root が B に変わっても）、観測先 A を読み続け、B の起動要求は副作用 0 で拒否する。
            var calls = new List<string>();
            var ports = new PlayerOverlayLaunchPorts
            {
                RecordPath = () => b,
                ObservedLocation = () => { var e = memory.Location.Read(out var p); return (e?.path, p); },
                LocatePlayer = () => { calls.Add("Locate"); throw new InvalidOperationException("stop after step 0"); },
                WriteAttempt = _ => calls.Add("Write"),
                Stop = _ => calls.Add("Stop"),
            };
            var refused = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(refused.Outcome, Is.EqualTo(PlayerOverlayOutcome.EntryFailed));
            Assert.That(refused.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.PlayerStillObserved)));
            Assert.That(refused.Attempt.nextAction, Is.Not.Empty);
            Assert.That(calls, Is.EqualTo(new[] { "Stop" }), "Locate・install・起動・WriteAttempt の前に返す");
            Assert.That(File.Exists(b), Is.False);

            // A が終わる（同じ世代の記録が終端になる）→ 観測先を消す → B を許す。
            var diagnoses = new List<string>();
            Assert.That(Pump(memory, diagnoses, liveness: PlayerProcessLiveness.Alive), Is.True, "Pending の間は観測を続ける");
            WriteAttempt("a", 11, "100", PlayerOverlayStartup.Failed);
            Assert.That(Pump(memory, diagnoses), Is.False);
            Assert.That(memory.Value, Is.Empty);
            Assert.Throws<InvalidOperationException>(() => PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice()));
            Assert.That(calls, Has.Member("Locate"), "A の終了後は B の起動へ進む");
        }

        [Test]
        public void FinishAfterStateLoss_PlayerObservation_SameRootReplacementAndDiskGenerations()
        {
            var diagnoses = new List<string>();
            // 同じ記録先で新しい世代の Pending: 引き取って続ける。
            var memory = new MemoryLocation();
            var path = WriteAttempt("a", 21, "200");
            memory.Location.Write(path, 20, "199");
            Assert.That(Pump(memory, diagnoses), Is.True);
            Assert.That(memory.Location.Read(out _)!.pid, Is.EqualTo(21));
            // 同じ記録先で別世代の終端: 旧キーだけを消す。
            WriteAttempt("a", 22, "300", PlayerOverlayStartup.Failed);
            Assert.That(Pump(memory, diagnoses), Is.False);
            Assert.That(memory.Value, Is.Empty);

            // 不在: 消失を記録して旧世代を終える。
            var gone = new MemoryLocation();
            gone.Location.Write(Path.Combine(_root, "gone", "last-attempt.json"), 30, "1");
            Assert.That(Pump(gone, diagnoses), Is.False);
            Assert.That(diagnoses[diagnoses.Count - 1], Does.Contain("is gone"));
            Assert.That(gone.Value, Is.Empty);

            // 破損: 診断し、キーを残す（成功を推測しない）。
            var corrupt = new MemoryLocation();
            var corruptPath = Path.Combine(_root, "corrupt", "last-attempt.json");
            Directory.CreateDirectory(Path.GetDirectoryName(corruptPath)!);
            File.WriteAllText(corruptPath, "{ not json");
            corrupt.Location.Write(corruptPath, 40, "1");
            var kept = corrupt.Value;
            Assert.That(Pump(corrupt, diagnoses), Is.False);
            Assert.That(diagnoses[diagnoses.Count - 1], Does.Contain("cannot be read"));
            Assert.That(corrupt.Value, Is.EqualTo(kept));

            // 壊れた観測先: 新しい起動を保留する（別の root へ切り替えない）。
            var broken = new MemoryLocation { Value = "{ broken" };
            Assert.That(Pump(broken, diagnoses), Is.False);
            var calls = new List<string>();
            PlayerOverlayLaunch.Run(new PlayerOverlayLaunchPorts
            {
                RecordPath = () => PlayerObservationLocation.Normalize(Path.Combine(_root, "b", "last-attempt.json")),
                ObservedLocation = () => { var e = broken.Location.Read(out var p); return (e?.path, p); },
                LocatePlayer = () => { calls.Add("Locate"); throw new InvalidOperationException("must not locate"); },
                WriteAttempt = _ => calls.Add("Write"),
            }, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(calls, Is.Empty);
        }

        [Test]
        public void FinishAfterStateLoss_OldPump_KeepsTheSubscriptionAndKeyOfANewerLocation()
        {
            var newer = PlayerObservationLocation.Normalize(Path.Combine(_root, "c", "last-attempt.json"));
            var diagnoses = new List<string>();

            // 同じ世代の Pending を観測中（生存の照会の境界）に、入口が新しい観測先を保存した: 旧い pump は記録を終端にしても、新キーを消さず
            // 購読を続ける。
            var memory = new MemoryLocation();
            var a = WriteAttempt("a", 50, "500");
            memory.Location.Write(a, 50, "500");
            var reports = new List<string>();
            var keep = PlayerOverlayStartupObserver.PumpOnce(memory.Location, _ =>
            {
                memory.Location.Write(newer, 51, "501");
                return PlayerProcessLiveness.Exited;
            }, _ => string.Empty, _ => 1, x => reports.Add(x.startup), diagnoses.Add);
            Assert.That(keep, Is.True, "新しい観測の購読を解かない");
            Assert.That(memory.Location.Read(out _)!.pid, Is.EqualTo(51));
            Assert.That(memory.Erases, Is.EqualTo(0), "旧 pump による新キーの消去 0");
            Assert.That(reports, Has.Count.EqualTo(1), "旧い世代の記録は自分の終端だけを書く");

            // 読めない記録の診断（境界）の間に新しい観測先が保存された: 購読を続け、新キーはそのまま。
            var paused = new MemoryLocation();
            var corrupt = Path.Combine(_root, "d", "last-attempt.json");
            Directory.CreateDirectory(Path.GetDirectoryName(corrupt)!);
            File.WriteAllText(corrupt, "{ not json");
            paused.Location.Write(corrupt, 60, "600");
            keep = PlayerOverlayStartupObserver.PumpOnce(paused.Location, _ => PlayerProcessLiveness.Alive, _ => null, _ => 1, _ => { },
                message => { diagnoses.Add(message); paused.Location.Write(newer, 61, "601"); });
            Assert.That(keep, Is.True);
            Assert.That(paused.Location.Read(out _)!.pid, Is.EqualTo(61));
            Assert.That(paused.Erases, Is.EqualTo(0));
        }

        [Test]
        public void FinishAfterStateLoss_SemanticallyBrokenRecords_KeepTheKeyAndRefuseB()
        {
            var b = PlayerObservationLocation.Normalize(Path.Combine(_root, "b", "last-attempt.json"));
            foreach (var (label, json) in new[]
                     {
                         ("empty object", "{}"),
                         ("unknown startup", "{\"outcome\":\"Launched\",\"startup\":\"Sideways\",\"pid\":70,\"launchedUtcTicks\":\"700\"}"),
                         ("missing generation", "{\"outcome\":\"Launched\",\"startup\":\"Pending\",\"pid\":0,\"launchedUtcTicks\":\"\"}"),
                         ("unknown outcome", "{\"outcome\":\"Exploded\",\"startup\":\"Failed\",\"pid\":70,\"launchedUtcTicks\":\"700\"}"),
                         // 欠けた startup を型の初期値（NotStarted）で補って起動前の拒否と読まない。
                         ("missing startup", "{\"outcome\":\"Launched\"}"),
                         ("missing outcome", "{\"startup\":\"NotStarted\"}"),
                         // 起動した outcome と起動前の startup、拒否の outcome と起動した startup の食い違い。
                         ("launched but not started", "{\"outcome\":\"Launched\",\"startup\":\"NotStarted\"}"),
                         ("refused but started", "{\"outcome\":\"Cancelled\",\"startup\":\"Pending\",\"pid\":70,\"launchedUtcTicks\":\"700\"}"),
                     })
            {
                var memory = new MemoryLocation();
                var path = WriteAttempt("a-" + label.Replace(' ', '-'), 70, "700");
                memory.Location.Write(path, 70, "700");
                File.WriteAllText(path, json);
                var kept = memory.Value;
                var diagnoses = new List<string>();
                Assert.That(Pump(memory, diagnoses), Is.False, label);
                Assert.That(memory.Value, Is.EqualTo(kept), label + ": キーを残す");
                Assert.That(diagnoses, Has.Count.EqualTo(1), label);
                var calls = new List<string>();
                PlayerOverlayLaunch.Run(new PlayerOverlayLaunchPorts
                {
                    RecordPath = () => b,
                    ObservedLocation = () => { var e = memory.Location.Read(out var p); return (e?.path, p); },
                    RecheckObserved = () => { calls.Add("Recheck"); Pump(memory, diagnoses); },
                    LocatePlayer = () => { calls.Add("Locate"); throw new InvalidOperationException("must not locate"); },
                    WriteAttempt = _ => calls.Add("Write"),
                }, PlayHostFixture.IsolatedPlayerNotice());
                Assert.That(calls, Is.EqualTo(new[] { "Recheck" }), label + ": B は副作用 0 で拒否");
            }

            // 正しい起動前の拒否の記録（NotStarted、pid なし）は破損ではない（同じ記録先の新しい試行として旧観測を終える）。
            var refusal = new PlayerOverlayAttempt { outcome = nameof(PlayerOverlayOutcome.NoPlayablePlayer), startup = nameof(PlayerOverlayStartup.NotStarted) };
            Assert.That(PlayerOverlayRecords.SemanticProblem(refusal), Is.Null);
            var refusalPath = Path.Combine(_root, "refusal", "last-attempt.json");
            Directory.CreateDirectory(Path.GetDirectoryName(refusalPath)!);
            PlayerOverlayRecords.WriteAttempt(refusalPath, refusal);
            Assert.That(PlayerOverlayRecords.ReadAttemptForObservation(refusalPath).Kind, Is.EqualTo(PlayerOverlayAttemptReadKind.Found), "入口が書く拒否の記録");
            // 観測先の世代の欠け（pid・時刻）は壊れた観測先として扱う。
            var broken = new MemoryLocation { Value = "{\"path\":\"" + b.Replace("\\", "/") + "\",\"pid\":0,\"launchedUtcTicks\":\"\"}" };
            Assert.That(broken.Location.Read(out var problem), Is.Null);
            Assert.That(problem, Is.Not.Empty);
        }

        [Test]
        public void FinishAfterStateLoss_PausedObservation_IsRecheckedByTheNextLaunchRequest()
        {
            var b = PlayerObservationLocation.Normalize(Path.Combine(_root, "b", "last-attempt.json"));
            var memory = new MemoryLocation();
            var a = WriteAttempt("a", 80, "800");
            memory.Location.Write(a, 80, "800");
            var diagnoses = new List<string>();
            var calls = new List<string>();
            PlayerOverlayLaunchPorts Ports() => new()
            {
                RecordPath = () => b,
                ObservedLocation = () => { var e = memory.Location.Read(out var p); return (e?.path, p); },
                RecheckObserved = () => { calls.Add("Recheck"); Pump(memory, diagnoses, liveness: PlayerProcessLiveness.Alive); },
                LocatePlayer = () => { calls.Add("Locate"); throw new InvalidOperationException("reached the launch"); },
            };

            // 一時的に読めない → pump は休止（キーは残る）。
            var original = File.ReadAllText(a);
            File.WriteAllText(a, "{ not json");
            Assert.That(Pump(memory, diagnoses), Is.False);
            // 記録が戻り Pending のまま: 次の B の要求は照合し直しても A を観測中として拒否する。
            File.WriteAllText(a, original);
            PlayerOverlayLaunch.Run(Ports(), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(calls, Is.EqualTo(new[] { "Recheck" }));
            // A が終端になった: 次の B の要求の照合し直しで観測先が消え、B の起動へ進む（reload を待たない）。
            WriteAttempt("a", 80, "800", PlayerOverlayStartup.Failed);
            calls.Clear();
            Assert.Throws<InvalidOperationException>(() => PlayerOverlayLaunch.Run(Ports(), PlayHostFixture.IsolatedPlayerNotice()));
            Assert.That(calls, Is.EqualTo(new[] { "Recheck", "Locate" }));
            Assert.That(memory.Value, Is.Empty);
        }

        // ═══ AC1: 未採用の Play の終わり（製品の Play mode の通知の分配） ═══

        private static PlayEntryPlan SnapshotPlan() => new(PlayEntryAction.Intervene, PlayEntryRule.SnapshotRoute, "because", "directory",
            new[] { new KeyValuePair<string, string>("ALTGAME_CONTENT__RUNTIMEMODE", "directory") }, revision: "revision-1");

        private static void BeginSnapshotRecord() =>
            PlayEntryRecord.BeginPlanned(new PlayEntryFacts { RunPurpose = PlayHostFixture.Extra, Route = PlayEntryRoute.BuiltWithOpenScenes }, SnapshotPlan(),
                new[] { new PlayEntryRecord.SnapshotScene { identity = "Title", sourcePath = "Assets/Alt/Title.unity", sha256 = "0123456789abcdef", active = true } });

        [Test]
        public void FourStates_PlayEnd_RewritesOnlyTheRecordItObserves()
        {
            var saved = UnityEditor.SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty);
            try
            {
                // 終わった snapshot の record が残ったまま、未採用（または非 Ready）の通常の Play を一周した: 終わりの通知は record を書かない。
                BeginSnapshotRecord();
                PlayEntryRecord.StopObserving();
                var finished = UnityEditor.SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty);
                PlayEntryInterceptor.OnPlayModeStateChanged(UnityEditor.PlayModeStateChange.EnteredEditMode);
                Assert.That(UnityEditor.SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty), Is.EqualTo(finished));

                // 対照: 観測中の（受理済みの押下の）record は、登録の状態に依らず同じ通知で閉じる。
                BeginSnapshotRecord();
                PlayEntryInterceptor.OnPlayModeStateChanged(UnityEditor.PlayModeStateChange.EnteredEditMode);
                var closed = PlayEntryRecord.Load()!;
                Assert.That(closed.record.observing, Is.False);
                Assert.That(closed.record.copiesRemoved, Is.Not.Empty);
                Assert.That(closed.record.state, Is.EqualTo(nameof(PlayEntryRecordState.NotEntered)));
            }
            finally
            {
                if (saved.Length == 0) UnityEditor.SessionState.EraseString(PlayEntryRecord.SessionKey);
                else UnityEditor.SessionState.SetString(PlayEntryRecord.SessionKey, saved);
            }
        }
    }

    internal static class PlayEntryFactsTestExtensions
    {
        /// <summary>同じ facts で選択だけを差し替える。</summary>
        internal static PlayEntryFacts With(this PlayEntryFacts facts, PlayEntrySelection selection)
        {
            facts.Selection = selection;
            facts.RunPurpose = selection.Declaration;
            return facts;
        }
    }
}
