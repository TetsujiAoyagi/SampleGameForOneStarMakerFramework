#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Play
{
    /// <summary><see cref="PlayEntryTransaction"/> が使う Editor の事実と副作用。Unity 無しの単体テストで差し替える。</summary>
    internal sealed class PlayEntryPorts
    {
        /// <summary>引数が真なら候補の content まで検証する（content ツリー全体を見るので、最終判定だけで真にする）。</summary>
        internal Func<bool, PlayEntryFacts> CollectFacts { get; set; } = _ => throw new InvalidOperationException("CollectFacts is not set.");
        /// <summary>
        /// 押下で固定した選択で facts を集め直す（Scene・明示設定・pin・base・予算・候補は毎回読み、宣言と経路だけを固定の値にする）。
        /// 製品は保存値ではなく引数の宣言と経路で読む。null なら <see cref="CollectFacts"/>（選択を固定しない test）。
        /// </summary>
        internal Func<bool, PlayEntrySelection, PlayEntryFacts>? CollectPinnedFacts { get; set; }
        internal Action CancelPlay { get; set; } = () => { };
        internal Func<bool> IsIdle { get; set; } = () => true;
        internal Action<IReadOnlyList<KeyValuePair<string, string>>> ApplyForOnePlay { get; set; } = _ => { };
        internal Action AlignFastMode { get; set; } = () => { };
        internal Action EnterPlaymode { get; set; } = () => { };
        /// <summary>これから Play に入る計画を record に書く。観測はここから始まる。</summary>
        internal Action<PlayEntryFacts?, PlayEntryPlan> PublishPlanned { get; set; } = (_, _) => { };
        internal Action<PlayEntryFacts?, PlayEntryPlan> PublishBlocked { get; set; } = (_, _) => { };
        /// <summary>未保存の Scene の確認。偽なら利用者が拒んだ。</summary>
        internal Func<bool> ConfirmSaveScenes { get; set; } = () => true;
        internal Action ReplaceWithEmptyScene { get; set; } = () => { };
        /// <summary>混成の経路の準備（開いている Scene の複製、開始 Scene、宣言）。失敗は例外で、準備は自分の作った物を戻してから投げる。</summary>
        internal Action PrepareSnapshot { get; set; } = () => { };
        /// <summary>押下の facts（その登録）で複製を準備する口。設定されていれば <see cref="PrepareSnapshot"/> の代わりに呼ぶ。</summary>
        internal Action<PlayEntryFacts?>? PrepareSnapshotFor { get; set; }
        /// <summary>snapshot の解除。何度呼んでも同じ結果になる。</summary>
        internal Action ReleaseSnapshot { get; set; } = () => { };
        internal Action<PlayRefusal> ShowPendingHost { get; set; } = _ => { };
        /// <summary>record の観測を閉じる（Play に至らずに idle へ戻った時）。</summary>
        internal Action CloseObservation { get; set; } = () => { };
        /// <summary>今の「1 回の Play で戻す」ledger の世代（無ければ空）。</summary>
        internal Func<string> OnePlayLedgerGeneration { get; set; } = () => string.Empty;
        /// <summary>世代が引数の「1 回の Play で戻す」ledger だけを戻す（置き直された ledger は触らない）。</summary>
        internal Action<string> ReleaseOnePlayLedger { get; set; } = _ => { };

        // ─── 経路 Built + local edits だけが呼ぶ port ───

        /// <summary>検出できた未保存の asset（Scene 以外）の path。開いている Scene の未保存の内容は含めない（複製が届ける）。</summary>
        internal Func<IReadOnlyList<string>> EnumerateUnsavedAssets { get; set; } = () => Array.Empty<string>();
        /// <summary>未保存の asset を全て保存して続けるかの確認。真なら「保存して続ける」。判定用の先置きの応答があればそれを使って消す。</summary>
        internal Func<IReadOnlyList<string>, string, bool> ConfirmSaveAssets { get; set; } = (_, _) => false;
        /// <summary>確認を出さない Play で、判定用の先置きの応答を消す（残った応答が後の Play の確認に答えない）。</summary>
        internal Action DiscardSaveAssetsResponse { get; set; } = () => { };
        /// <summary>project の未保存の asset を全て保存する。</summary>
        internal Action SaveAssets { get; set; } = () => { };
        /// <summary>複製と保存した file の import を反映する（計画は disk と AssetDatabase の内容で決まる）。</summary>
        internal Action ApplyImports { get; set; } = () => { };
        /// <summary>script の compile 中か asset の import 中。</summary>
        internal Func<bool> IsCompilingOrUpdating { get; set; } = () => false;
        /// <summary>上書きの段（準備 → 計画 → 認める → 再利用か build）。失敗は例外。</summary>
        internal Func<PlayEntryFacts, PlayEntryOverlayResult> RunOverlay { get; set; } =
            _ => throw new InvalidOperationException("RunOverlay is not set.");

        // ─── 検証済みの base が無い Play の取得の待ちだけが呼ぶ port ───

        /// <summary>
        /// きっかけ「Play の入口」の取得の開始（launcher の始まり方）。既定は理由の無い恒久の拒否で、取得を配線しない test では
        /// 候補なしの計画のまま止まる（取得を足す前と同じ動き）。
        /// </summary>
        internal Func<ContentAcquireStart> StartAcquisition { get; set; } =
            () => new ContentAcquireStart(ContentAcquireStartKind.Refused, 0, string.Empty, string.Empty, string.Empty);
        /// <summary>走っている取得の操作の id（走っていなければ空）。</summary>
        internal Func<string> RunningAcquisitionId { get; set; } = () => string.Empty;
        /// <summary>id の取得の結果（まだ・もう無ければ null）。</summary>
        internal Func<string, ContentAcquireOutcome?> FindAcquisitionOutcome { get; set; } = _ => null;
        /// <summary>id の操作の取得の入力と今の設定が合流になるか。偽の時は理由（今の設定が読めない時の例外の文など）を返す。</summary>
        internal Func<string, (bool Same, string Reason)> SameAcquisitionInputs { get; set; } = _ => (true, string.Empty);
        /// <summary>固定した選択の宣言で取得を始める（合流の key も同じ宣言で作る）。null なら <see cref="StartAcquisition"/>。</summary>
        internal Func<PlayEntrySelection, ContentAcquireStart>? StartAcquisitionFor { get; set; }
        /// <summary>固定した選択の宣言で、id の操作の入力と合流になるか。null なら <see cref="SameAcquisitionInputs"/>。</summary>
        internal Func<string, PlayEntrySelection, (bool Same, string Reason)>? SameAcquisitionInputsFor { get; set; }
        /// <summary>固定した選択について、供給を今の pin と手元の graph で選び直す（取得を待った後だけ呼ぶ）。null なら比べない。</summary>
        internal Func<PlayEntrySelection, string>? ChooseSupplyAgain { get; set; }
        /// <summary>Play を待たせて取得の終わりを待つ record を書く。</summary>
        internal Action<PlayEntryFacts?, PlayEntryPlan> PublishAcquiring { get; set; } = (_, _) => { };
    }

    /// <summary>
    /// Play の取り消し → tick → 適用 → 再 Play の順序を持つ状態機械。1 回の介入の間だけメモリに状態を持ち、Play 中の再 compile で
    /// 消えても Play に至らないだけで、置いた値は ledger の規則で戻る。
    /// <para>
    /// 入口は ledger の Reset を呼ばない。Reset は移行中に例外を投げ、手動の ledger も消すので、拒否・例外のどの経路でも
    /// 一回の ledger は次の idle tick で ContentDeliveryPlayBridge.HandleIdle が戻す。
    /// </para>
    /// <para>
    /// 検証済みの base が無い Play（判定が <see cref="PlayEntryRule.NoVerifiedCandidate"/>）は、取得の操作を始めるか走っている操作に乗り、
    /// 相 <see cref="Phase.Acquiring"/> でその操作の id の結果が残るまで待ってから判定をやり直す（取得は非同期で長いので tick に入れない）。
    /// ledger は待ちの前に置かない（待ちの間の idle で戻る）。終わりは update の tick で読み、非同期の継続で状態を動かさない。
    /// 待ちの状態もメモリにだけあり、domain reload で消えた待ちは <see cref="PlayEntryDecision.CloseInterruptedWait"/> が record から閉じる。
    /// </para>
    /// </summary>
    internal sealed class PlayEntryTransaction
    {
        internal enum Phase { Idle, WaitingForTick, Entering, Acquiring }

        private readonly PlayEntryPorts _ports;
        private Phase _phase = Phase.Idle;
        // Play に入る計画を record に書いた（入口自身の EnterPlaymode、素通りの Play、reload の前の domain から引き取った待ち）が、
        // EnteredPlayMode をまだ見ていない。Play に至らずに idle へ戻ったら、準備と観測を閉じる。
        private bool _awaitingPlay;
        // Play の待ちを持った時の「1 回の Play で戻す」ledger の世代（待っていた Play のための ledger。無ければ空）。
        private string _awaitedLedger = string.Empty;
        // 相 WaitingForTick の押下の時点の facts（判定の前の収集）。reload で途切れた押下と、判定の tick の収集の失敗の record に使う。
        private PlayEntryFacts? _pressFacts;
        // 新しい押下が固定した宣言と経路（押下の初回の facts から）。待ちの間の二度押しでは上書きしない。待ちの後の収集・取得・Play の直前に
        // 今の選択と照合し、違えば候補の有無より先に止める（保存値の読み直しで、押した時と別の宣言の Play・取得・record にしない）。
        private PlayEntrySelection? _pinned;
        // 入口自身が介入の値を置いた「1 回の Play で戻す」ledger の世代。EnterPlaymode の中の同期の再入で、facts の世代と照合する。
        private string _enteringLedger = string.Empty;

        // ─── 取得の待ち（1 回の押下の間） ───
        // 待っている操作の id と取得の欄。始まり方が Deferred の時は、合流の key が違って先に走っていた操作の id。
        private string _waitId = string.Empty;
        private PlayEntryRecord.Acquisition _waited = new();
        private PlayEntryFacts? _waitFacts;
        // この押下で自分の取得を始めた（Started か Joined）。1 回の押下で始める取得は高々 1 回。
        private bool _ownStarted;
        // 待ちの間に Play に入ったのを見た（他の入口の ledger の下の Play を含む）。待ちの後に判定の外の Play を許さない。
        private bool _sawPlay;
        // script の reload の直前に閉じた。寿命は transaction（domain）で、新しい domain の transaction は開いている。閉じた後は
        // tick・ExitingEditMode・待ちを捨てる口・空 Scene の回復が何もしない: reload が始まった世代から Play を要求する理由は無く、
        // callback と domain の unload の間に tick が来ても、待ちの後の Play の要求や結果つきの閉じを起こさない（待ちは reload の後の
        // 初期化だけが閉じる）。相の enum の値は足さない。
        private bool _closedForReload;
        private string _pressId = "";
        private long _pressedUtcTicks;

        internal PlayEntryTransaction(PlayEntryPorts ports) => _ports = ports ?? throw new ArgumentNullException(nameof(ports));

        internal Phase CurrentPhase => _phase;

        /// <summary>入口が何もしていない（再 Play も取得の待ちも無い）。取得の依頼の処理はこの時だけ取得を始める。</summary>
        internal bool IsEntryIdle => !_closedForReload && _phase == Phase.Idle && !_awaitingPlay;

        /// <summary>
        /// script の reload の直前（入口の callback が呼ぶ）。どの相でも transaction を閉じて相を Idle に戻し、取り消した押下の判定を
        /// 待っていた時（相 WaitingForTick）だけ、record に残す計画と押下の時点の facts を返す（押下が理由なしに消えず、RunPurpose・経路・
        /// Variant の有無も残るように）。他の相は計画も facts も null。
        /// </summary>
        internal (PlayEntryPlan? Plan, PlayEntryFacts? Facts) OnBeforeAssemblyReload()
        {
            var waiting = _phase == Phase.WaitingForTick;
            var plan = PlayEntryDecision.PressInterruptedByReload(waiting);
            var facts = waiting ? _pressFacts : null;
            _closedForReload = true;
            _phase = Phase.Idle;
            _pressFacts = null;
            return (plan, facts);
        }

        /// <summary>
        /// reload の後の初期化（入口の static constructor が呼ぶ）: 前の domain が Play に入る計画を書いたまま EnteredPlayMode を見ずに reload
        /// した（record が <see cref="PlayEntryRecord.IsAwaitingPlay"/>）時に、その Play の待ちを引き取る。Play に入れば EnteredPlayMode が待ちを消し、
        /// 入らなければ最初の idle の tick で観測を閉じる。
        /// </summary>
        internal void ResumeAwaitingPlay()
        {
            if (_closedForReload) return;
            BeginAwaitingPlay();
        }

        /// <summary>ExitingEditMode。ここの判定は取り消すかどうかにだけ使い、最終の判断は tick で行う。</summary>
        internal void OnExitingEditMode()
        {
            if (_closedForReload) return;
            // 取り消しの次の tick までに、または取得の待ちの間に 2 度目の Play が来ても、計画も取得も増やさずに取り消すだけにする
            // （待ちもやめない。待ちをやめる操作は AbandonWait と取得の Cancel）。
            if (_phase == Phase.WaitingForTick || _phase == Phase.Acquiring)
            {
                _ports.CancelPlay();
                return;
            }

            var entering = _phase == Phase.Entering;
            // 前の押下の Play の待ちが残っている（Play に至らず、idle の閉じの tick より先に次の押下が来た）。入口自身の EnterPlaymode の中の
            // 同期の再入ではないので、新しい押下を受ける前に前の待ちを確定する: 前の record を新しい計画が閉じずに上書きせず、前の待ちが
            // 後で新しい押下の record と複製を閉じないように。待っていた Play のための「1 回の Play で戻す」ledger も、ここで戻す
            // （移行中は idle の戻しが効かず、残すと新しい押下の判定が前の押下の値で素通りする）。その後に置き直された ledger は戻さない。
            if (_awaitingPlay && !entering)
            {
                var awaitedLedger = _awaitedLedger;
                SettleAwaitingPlay();
                _ports.ReleaseOnePlayLedger(awaitedLedger);
            }
            // 入口自身の EnterPlaymode の中の再入は、押下で固定した選択で読む（保存値や他の ledger の対で別の計画を作らない）。
            if (!entering)
            {
                _pressId = Guid.NewGuid().ToString("N");
                _pressedUtcTicks = DateTime.UtcNow.Ticks;
            }
            var facts = entering ? TryCollectPinned(validateCandidate: false, out var failure) : TryCollect(validateCandidate: false, out failure);
            // 明示の未採用: 取り消し・record・窓・ledger のどれにも触れない（Unity の Play のまま）。
            if (facts is { HostUnadopted: true }) return;
            if (facts?.PendingHost is { } pending)
            {
                _ports.CancelPlay();
                _ports.ShowPendingHost(pending);
                return;
            }
            if (!entering) _pinned = facts?.Selection;
            if (entering && _enteringLedger.Length != 0 && facts?.Selection != null
                && !string.Equals(facts.Selection.LedgerGeneration, _enteringLedger, StringComparison.Ordinal))
            {
                // 入口が置いた ledger が再入の前に置き換わった（別の操作の値の下で Play に入らない）。
                _ports.CancelPlay();
                _ports.PublishBlocked(facts, PlayEntryDecision.EntryFailed(
                    PlayRefusal.ReplacedPlaySettings()));
                return;
            }
            var plan = facts != null ? PlayEntryDecision.Decide(facts) : failure!;

            if (plan.Action == PlayEntryAction.PassThrough && plan.Rule == PlayEntryRule.SnapshotReentry && !entering)
            {
                // 入口自身の EnterPlaymode の外で再入の行に当たった。前の Play の session の残りを別の Play の許可にしない。
                _ports.CancelPlay();
                _ports.ReleaseSnapshot();
                _ports.PublishBlocked(facts, PlayEntryDecision.StaleSnapshot(plan));
                return;
            }

            if (plan.Action == PlayEntryAction.PassThrough)
            {
                // 再入の素通りは tick で書いた計画のまま。行 3 の一回の ledger は入口自身が置いたもの。
                // 素通りの Play も Play の待ちを持つ（他の購読者が Play を取り消すと、観測が開いたまま残るので）。待ちは計画を書く前に
                // 持つ: 書く途中で投げても、書けた観測を idle の tick が閉じる。
                if (!entering && plan.Rule != PlayEntryRule.BatchMode && plan.Rule != PlayEntryRule.TestRunnerScene)
                {
                    BeginAwaitingPlay();
                    _ports.PublishPlanned(facts, plan);
                }
                return;
            }

            _ports.CancelPlay();
            // 再入は再 Play の中なのでこれ以上割り込まない。一回の ledger を見た行 2 の拒否は、次の tick までに ledger が戻ると
            // 判定の前提が消えて別の Play に化けるので、ここで確定する。
            if (entering || plan.Rule == PlayEntryRule.DirectoryWithReusableScenes && facts is { HasOnePlayLedger: true })
                _ports.PublishBlocked(facts, plan);
            else
            {
                _phase = Phase.WaitingForTick;
                _ownStarted = false;
                _pressFacts = facts;
            }
        }

        /// <summary>Play に入った。取り消しが効かなかった時に、Play を抜けた後の tick で再 Play しない。</summary>
        /// <returns>入口がこの Play を待っていた（計画を書いた押下の Play）なら真。窓を開くかなど、押下を所有する時だけの処理に使う。</returns>
        internal bool OnEnteredPlayMode()
        {
            if (_phase == Phase.Acquiring)
            {
                // 取得の待ちの間の Play（取り消しが効かなかった、他の入口が Play に入った）。待ちは続け、終わった後の判定で止める。
                _sawPlay = true;
                return false;
            }
            var owned = _awaitingPlay;
            _phase = Phase.Idle;
            _awaitingPlay = false;
            return owned;
        }

        /// <summary>
        /// 窓の「Stop waiting for Play」: この Play の待ちだけを捨てる（取得は取り消さない）。相が <see cref="Phase.Acquiring"/> で、
        /// 待っている取得がまだ終わっていない時だけ効く（eval からも呼べるので、ボタンの無効に頼らない。終わった後は次の idle の tick が判定する）。
        /// </summary>
        internal bool AbandonWait()
        {
            if (_closedForReload || _phase != Phase.Acquiring || _ports.FindAcquisitionOutcome(_waitId) != null) return false;
            _phase = Phase.Idle;
            _ports.PublishBlocked(_waitFacts, PlayEntryDecision.AcquisitionWaitAbandoned(_waited));
            return true;
        }

        /// <summary>update の tick。再判定・適用・EnterPlaymode は 1 つの同期呼び出しの中で続けて行い、間に他の callback を挟まない。</summary>
        internal void OnTick()
        {
            if (_closedForReload) return;
            if (_awaitingPlay && _phase == Phase.Idle && _ports.IsIdle())
            {
                // 再 Play の要求が Play に至らなかった（受理されない、移行の中断、再入での拒否、素通りの Play の取り消し、reload の後に
                // 引き取った待ち）。置いた複製と開始 Scene を戻し、開いた観測を閉じる。ledger は ContentDeliveryPlayBridge.HandleIdle が戻す。
                SettleAwaitingPlay();
            }
            if (_phase == Phase.Acquiring)
            {
                TickAcquiring();
                return;
            }
            if (_phase != Phase.WaitingForTick || !_ports.IsIdle()) return;
            _phase = Phase.Idle;
            var pressFacts = _pressFacts;
            _pressFacts = null;

            var facts = TryCollectPinned(validateCandidate: true, out var failure);
            if (facts?.PendingHost is { } pending)
            {
                _ports.ShowPendingHost(pending);
                return;
            }
            // 押した後に選択・宣言が変わった: 候補の有無より先に、押下の時点の facts で止める。
            var changed = PlayEntrySelection.Compare(_pinned, facts?.Selection);
            if (changed != null)
            {
                _ports.PublishBlocked(pressFacts ?? facts, PlayEntryDecision.EntryFailed(changed));
                return;
            }
            var plan = facts != null ? PlayEntryDecision.Decide(facts) : failure!;
            if (plan.Action == PlayEntryAction.Reject)
            {
                // 検証済みの base が無い Play だけが取得を待つ。前の行（明示設定・ledger・競合など）は今のまま止まる。
                // 判定の tick の収集が失敗した時は、押下の時点の facts で record を書く（RunPurpose・経路・Variant の有無を落とさない）。
                if (plan.Rule == PlayEntryRule.NoVerifiedCandidate && facts != null) StartAcquisition(facts, plan, retry: false);
                else _ports.PublishBlocked(facts ?? pressFacts, plan);
                return;
            }
            Proceed(facts, plan);
        }

        // Play の待ちを確定する: 置いた複製と開始 Scene を戻し、観測を閉じる（record が Play に入ったかで閉じ方を決める）。
        private void BeginAwaitingPlay()
        {
            _awaitingPlay = true;
            _awaitedLedger = _ports.OnePlayLedgerGeneration();
        }

        private void SettleAwaitingPlay()
        {
            _awaitingPlay = false;
            _awaitedLedger = string.Empty;
            _ports.ReleaseSnapshot();
            _ports.CloseObservation();
        }

        /// <summary>
        /// 取得を始める（D-1）。始めた・乗った操作の id、または合流の key が違って先に走っている操作の id を待つ。
        /// Editor が忙しい・2 度目の Deferred は状態が変わったとして、恒久の拒否は候補なしの計画に理由を足して止める。
        /// </summary>
        private void StartAcquisition(PlayEntryFacts facts, PlayEntryPlan noCandidate, bool retry)
        {
            var start = _pinned != null && _ports.StartAcquisitionFor != null ? _ports.StartAcquisitionFor(_pinned) : _ports.StartAcquisition();
            var waited = new PlayEntryRecord.Acquisition
            {
                // 合流は走っている操作を始めたきっかけを待ちの間から示す。先行の待ち（Deferred）は結果が出た時に写す。
                trigger = start.Kind == ContentAcquireStartKind.Started ? ContentAcquireTriggers.PlayEntry
                    : start.Kind == ContentAcquireStartKind.Joined ? start.Trigger : string.Empty,
                operation = start.Operation, operationId = start.Kind == ContentAcquireStartKind.Deferred ? start.WaitFor : start.OperationId,
                startKind = start.Kind.ToString(), reason = start.Reason,
            };
            switch (start.Kind)
            {
                case ContentAcquireStartKind.Started:
                case ContentAcquireStartKind.Joined:
                    _ownStarted = true;
                    BeginWait(facts, noCandidate, waited);
                    return;
                case ContentAcquireStartKind.Deferred when start.WaitFor.Length != 0 && !retry:
                    BeginWait(facts, noCandidate, waited);
                    return;
                case ContentAcquireStartKind.Deferred:
                    // 判定から Start までの間に Editor が忙しくなった、または先行の待ちの後にまた始められなかった。
                    _ports.PublishBlocked(facts, PlayEntryDecision.AcquisitionStateChanged(waited));
                    return;
                default:
                    _ports.PublishBlocked(facts, start.Refusal == null ? noCandidate : PlayEntryDecision.AcquisitionRefused(noCandidate, start.Refusal));
                    return;
            }
        }

        private void BeginWait(PlayEntryFacts facts, PlayEntryPlan noCandidate, PlayEntryRecord.Acquisition waited)
        {
            _phase = Phase.Acquiring;
            _waitId = waited.operationId;
            _waited = waited;
            _waitFacts = facts;
            _sawPlay = false;
            _ports.PublishAcquiring(facts, PlayEntryDecision.WaitingForAcquisition(noCandidate, waited));
        }

        /// <summary>
        /// 取得の待ちの tick。待っている id の結果が残るまで待ち、残った次の idle の tick で判定をやり直して D-3 の順で決める。
        /// 走っていないのに結果が無ければ、結果が見えないとして止める（fail-closed）。
        /// </summary>
        private void TickAcquiring()
        {
            if (!_ports.IsIdle()) return;
            var outcome = _ports.FindAcquisitionOutcome(_waitId);
            if (outcome == null)
            {
                if (string.Equals(_ports.RunningAcquisitionId(), _waitId, StringComparison.Ordinal)) return;
                _phase = Phase.Idle;
                _ports.PublishBlocked(_waitFacts, PlayEntryDecision.AcquisitionOutcomeUnavailable(_waited));
                return;
            }
            _phase = Phase.Idle;
            var waited = _waited.WithOutcome(outcome);
            var deferred = _waited.startKind == nameof(ContentAcquireStartKind.Deferred);
            var canceled = string.Equals(outcome.state, nameof(ContentAcquisitionState.Canceled), StringComparison.Ordinal);

            // ① 待ちの間に Play に入った、または今 compile・import 中。
            if (_sawPlay || _ports.IsCompilingOrUpdating())
            {
                _ports.PublishBlocked(_waitFacts, PlayEntryDecision.AcquisitionStateChanged(waited));
                return;
            }
            var facts = TryCollectPinned(validateCandidate: true, out var failure);
            if (facts == null)
            {
                _ports.PublishBlocked(_waitFacts, PlayEntryDecision.WithAcquisitionResult(failure!, waited));
                return;
            }
            // 待ちの間に選択・宣言が変わった: 互換の候補があっても、押下の時点の facts で止める（自分の待ちだけを閉じ、取得は取り消さない）。
            PlayRefusal? changed;
            try
            {
                changed = PlayEntrySelection.Compare(_pinned, facts.Selection)
                    ?? (_pinned == null || _ports.ChooseSupplyAgain == null ? null : _pinned.CompareSupply(_ports.ChooseSupplyAgain(_pinned)));
            }
            catch (Exception ex)
            {
                changed = (PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message))
                    .WithReason("Could not check the shared build after the acquisition: " + ex.Message);
            }
            if (changed != null)
            {
                _ports.PublishBlocked(_waitFacts, PlayEntryDecision.WithAcquisitionResult(PlayEntryDecision.EntryFailed(changed), waited));
                return;
            }
            var plan = PlayEntryDecision.Decide(facts);
            // ② 候補なしより前の行（素通りの行を含む）。入口は待ちの後に判定の外で Play を許さず、他の入口の ledger の下で Play に入らない。
            if (plan.Rule < PlayEntryRule.NoVerifiedCandidate)
            {
                _ports.PublishBlocked(facts, PlayEntryDecision.AcquisitionStateChanged(waited, plan));
                return;
            }
            // ③ 介入: 今の順を同じ tick で続ける。
            if (plan.Action == PlayEntryAction.Intervene)
            {
                Proceed(facts, canceled ? plan.WithAcquisition(waited, warning: PlayEntryDecision.AcquisitionCanceledWarning(waited, plan.Revision))
                    : plan.WithAcquisition(waited));
                return;
            }
            if (plan.Rule == PlayEntryRule.NoVerifiedCandidate)
            {
                // ④ 先行の待ちの後に候補が無ければ、取り消されていない限り自分の取得を 1 回始める。
                if (deferred && !canceled && !_ownStarted)
                {
                    StartAcquisition(facts, plan, retry: true);
                    return;
                }
                // ⑤ 待っていた取得の入力と今の設定が合流にならない。
                if (!deferred)
                {
                    var (same, reason) = _pinned != null && _ports.SameAcquisitionInputsFor != null
                        ? _ports.SameAcquisitionInputsFor(_waitId, _pinned)
                        : _ports.SameAcquisitionInputs(_waitId);
                    if (!same)
                    {
                        _ports.PublishBlocked(facts, PlayEntryDecision.AcquisitionSettingsChanged(waited, reason));
                        return;
                    }
                }
            }
            // ⑥ 候補なし（取得の結果を足す。回復の値は変えない）、⑦ 候補の後の拒否の行（rule・回復の値のまま）。
            _ports.PublishBlocked(facts, PlayEntryDecision.WithAcquisitionResult(plan, waited));
        }

        /// <summary>介入の計画を適用して再 Play する（未保存の asset の確認 → 複製 → 上書きの段 → ledger → 計画の公開 → EnterPlaymode）。</summary>
        private void Proceed(PlayEntryFacts? facts, PlayEntryPlan plan)
        {
            var snapshot = PlayEntryDecision.IsSnapshotRule(plan.Rule);
            var localEdits = plan.Rule == PlayEntryRule.LocalEditsRoute;
            try
            {
                // Play Mode Script は拒否の時に変えない。ここまで来た後の失敗でも元に戻さない（永続の変更を仕様にしている）。
                if (plan.AlignFastMode) _ports.AlignFastMode();
                // 新しい経路は、複製の前に未保存の asset を確かめる。Unity の複製の保存は未保存の asset を全て file に書くので、
                // 確かめずに進むと入口が利用者の未保存の編集を黙って確定する。「やめる」なら何も書かずに止める。
                if (localEdits && !ConfirmUnsavedAssets(facts!, plan)) return;
                // 複製の準備 → 宣言 → ledger → 再 Play の順。再 Play の同期の ExitingEditMode が見る session と ledger を先に揃える。
                if (snapshot)
                {
                    if (_ports.PrepareSnapshotFor != null) _ports.PrepareSnapshotFor(facts);
                    else _ports.PrepareSnapshot();
                }
                // 新しい経路の上書きの段は、複製の後・ledger の前に置く。複製の保存が source を書いても計画の hash が拾い、
                // 計画より後の source の変更は build の前後の hash が失敗にする。
                if (localEdits) plan = RunOverlay(facts!, plan);
                if (plan.Action == PlayEntryAction.Intervene)
                {
                    _ports.ApplyForOnePlay(plan.Environment);
                    _enteringLedger = _ports.OnePlayLedgerGeneration();
                }
                _ports.PublishPlanned(facts, plan);
                _phase = Phase.Entering;
                BeginAwaitingPlay();
                _ports.EnterPlaymode();
            }
            catch (Exception ex)
            {
                _awaitingPlay = false;
                if (snapshot) _ports.ReleaseSnapshot();
                var failed = PlayEntryDecision.EntryFailed((PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message))
                    .WithReason("Play could not start: " + ex.Message));
                _ports.PublishBlocked(facts, plan.Acquisition == null ? failed : PlayEntryDecision.WithAcquisitionResult(failed, plan.Acquisition));
            }
            finally
            {
                // EnterPlaymode の中で同期の ExitingEditMode まで済んでいる。以後の ExitingEditMode は新しい Play の押下として扱う。
                _phase = Phase.Idle;
                _enteringLedger = string.Empty;
            }
        }

        /// <summary>確認の文に必ず入れる 1 文（test が照合する）。</summary>
        internal const string SaveAllAssetsNotice = "Continuing will save all unsaved assets in the project.";

        /// <summary>
        /// 未保存の asset の確認。検出が 0 件なら確認も保存もせずに進む（先置きの応答だけを消す）。1 件以上なら確認し、
        /// 「保存して続ける」なら保存して進み、「やめる」なら Blocked を書いて偽を返す（保存・複製・計画・ledger のどれも呼ばない）。
        /// 0 件は「未保存の asset が無い」ことの証明ではないので、そうとは表示しない。
        /// </summary>
        private bool ConfirmUnsavedAssets(PlayEntryFacts facts, PlayEntryPlan plan)
        {
            var unsaved = _ports.EnumerateUnsavedAssets();
            if (unsaved.Count == 0)
            {
                _ports.DiscardSaveAssetsResponse();
                return true;
            }
            var message = "These assets have unsaved changes:\n" + string.Join("\n", unsaved) + "\n\n" + SaveAllAssetsNotice +
                          " Choose Cancel to stay in Edit mode without saving.";
            if (!_ports.ConfirmSaveAssets(unsaved, message))
            {
                _ports.PublishBlocked(facts, new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.LocalEditsRoute,
                    PlayRefusal.UnsavedAssetsCancelled(string.Join(", ", unsaved)),
                    plan.EffectiveMode, revision: plan.Revision));
                return false;
            }
            _ports.SaveAssets();
            return true;
        }

        /// <summary>
        /// import の反映 → 上書きの段。compile 中・import 中は、import の反映の直後と ledger の直前の 2 か所で見て止める
        /// （その間に domain reload が起きると、Play に至るかが決まらない）。失敗は例外で、呼び手が Blocked にする。
        /// </summary>
        private PlayEntryPlan RunOverlay(PlayEntryFacts facts, PlayEntryPlan plan)
        {
            _ports.ApplyImports();
            if (_ports.IsCompilingOrUpdating())
                throw PlayRefusal.Create(PlayRefusalCode.CompilingOrImporting, "Scripts are compiling or assets are importing after the import step. Press Play again when it finishes.").ToException();
            var overlay = _ports.RunOverlay(facts);
            if (_ports.IsCompilingOrUpdating())
                throw PlayRefusal.Create(PlayRefusalCode.CompilingOrImporting, "Scripts are compiling or assets are importing after the overlay step. Press Play again when it finishes.").ToException();
            // 上書きの key の環境変数名は押下の facts の登録の接頭辞で作る。
            return plan.WithOverlay(overlay, facts.Host);
        }

        /// <summary>
        /// 利用者が選んだ回復操作「空 Scene で Play」。未保存の内容は Unity の保存確認を通し、拒まれたら Scene を残して Play しない。
        /// 後は通常の Play と同じ判定に通す。
        /// </summary>
        internal bool RecoverInEmptyScene()
        {
            if (_closedForReload) return false;
            if (!_ports.ConfirmSaveScenes()) return false;
            _ports.ReplaceWithEmptyScene();
            _ports.EnterPlaymode();
            return true;
        }

        private PlayEntryFacts AttachPress(PlayEntryFacts facts)
        {
            facts.PressId = _pressId;
            facts.PressedUtcTicks = _pressedUtcTicks;
            return facts;
        }

        // 押下で固定した選択があれば、その宣言と経路で集め直す（無ければ今の保存値で集める）。
        private PlayEntryFacts? TryCollectPinned(bool validateCandidate, out PlayEntryPlan? failure)
        {
            if (_pinned == null || _ports.CollectPinnedFacts == null) return TryCollect(validateCandidate, out failure);
            failure = null;
            var pinned = _pinned;
            try { return AttachPress(_ports.CollectPinnedFacts(validateCandidate, pinned)); }
            catch (Exception ex)
            {
                failure = PlayEntryDecision.EntryFailed((PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message))
                    .WithReason("Could not read the Editor state: " + ex.Message));
                return null;
            }
        }

        private PlayEntryFacts? TryCollect(bool validateCandidate, out PlayEntryPlan? failure)
        {
            failure = null;
            try { return AttachPress(_ports.CollectFacts(validateCandidate)); }
            catch (Exception ex)
            {
                failure = PlayEntryDecision.EntryFailed((PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message))
                    .WithReason("Could not read the Editor state: " + ex.Message));
                return null;
            }
        }
    }
}
