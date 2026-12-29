#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// port が観測した 1 つの個体。検査は中核の内部を読まず、ここ（port が受けた効果と、port が行った段の結果）を読む。
    /// </summary>
    internal sealed class PortInstance
    {
        /// <summary>
        /// 中核の個体。中核は終わった個体を捨てるので、終わった後に中核へ渡す（遅い完了・Remove）のも、探索の鍵が終わった個体の
        /// 記録を見るのも、ここから辿る。
        /// </summary>
        internal readonly KernelInstance Core;
        internal readonly int Id;
        internal readonly int Name;
        internal readonly int Generation;
        internal readonly int ParentId;
        internal readonly List<int> Children = new List<int>();
        /// <summary>link した既存の class。中核が出した SceneState の遷移を適用し、許可表に無い遷移は S22 の違反。</summary>
        internal SceneLifecycleManager Lifecycle = new SceneLifecycleManager();

        internal KernelCloseReason Closed;
        internal int ClosureRootId = -1;
        internal KernelEndReason Ended;
        /// <summary>出口の要る段（段の表の深さの bit）。PreLoad は始めた時から、他は成功した時から。</summary>
        internal int ExitRequired;
        internal KernelStage Running;
        /// <summary>
        /// 切り離された ViewIn が、まだ戻っていない（走っている段とは別に持つ）。ViewIn が走っている個体に ViewOut の開始が来た時だけ
        /// 立つ。個体が終わった後も、戻るまで残す（戻りが、終わった個体の記録を書き換えないため）。
        /// </summary>
        internal bool ViewInDetached;
        internal bool StabledRunning;
        internal bool StabledStarted;
        internal bool PreLoadDone;
        internal bool PhysicalHeld;
        internal bool SlotHeld;
        internal bool Added;
        internal bool Ready;
        internal bool ReleaseFailed;
        internal bool RemoveRequested;
        /// <summary>見限りの印の効果を受けた。</summary>
        internal bool Abandoned;
        /// <summary>この個体を指して Abandon を呼んだ（呼び出しの時に記録する。中核が何もしなくても残る）。</summary>
        internal bool AbandonCalled;
        /// <summary>中核からの呼び出しの中で Abandon を呼び、false が返った（中核では既に終わっている事が在る）。</summary>
        internal bool AbandonDeclinedInCallback;
        /// <summary>この個体の解放の失敗による隔離の効果を受けた（見限りの結果に載る「確定した失敗」。終わった後も残す）。</summary>
        internal bool QuarantineReceived;
        /// <summary>この個体の解放の失敗で隔離された名前が、もう空けられた（終わった後も残す）。</summary>
        internal bool Reopened;
        internal bool Retired;
        /// <summary>実体の unload の前に要る SceneState（PreUnloading か LoadCanceled）を書いた。</summary>
        internal bool WroteUnloadPrecondition;
        internal bool OnLoadedStarted;
        /// <summary>scope を残して終わる知らせを受けた（終わりの直前に来る）。</summary>
        internal bool ScopeLeft;

        internal readonly List<KernelRequest> PendingRequests = new List<KernelRequest>();
        internal bool HoldsReadyRequest;
        internal readonly List<KernelRemoval> PendingRemovals = new List<KernelRemoval>();

        // ── 出力だけに使う記録（探索の鍵に入れない。README の一覧） ──
        internal readonly List<long> History = new List<long>();
        internal readonly List<KernelStage> StartedStages = new List<KernelStage>();
        internal readonly List<SceneState> States = new List<SceneState>();
        internal readonly List<KernelRequest> AllRequests = new List<KernelRequest>();
        internal readonly List<KernelRemoval> AllRemovals = new List<KernelRemoval>();
        /// <summary>port 全体の通し番号で、枠を取った時と終わった時（契約の例が前後を見る）。</summary>
        internal int SlotTakenAt = -1;
        internal int EndedAt = -1;
        internal int AbandonedAt = -1;
        /// <summary>失敗で閉じた時の、失敗の元の「個体/段」（ほかの理由なら null）。</summary>
        internal string? FailureOrigin;
        /// <summary>終わった後に一度だけ既定値へ戻した。</summary>
        private bool _canonical;

        internal PortInstance(KernelInstance core, int name, int generation, int parentId)
        {
            Core = core;
            Id = core.Id;
            Name = name;
            Generation = generation;
            ParentId = parentId;
        }

        internal bool IsEnded => Ended != KernelEndReason.None;
        internal bool IsClosed => Closed != KernelCloseReason.None;
        internal int Canon => Name * 1000 + Generation;

        /// <summary>
        /// 終わった個体の、もう検査に使わない欄を既定値へ戻す（中核の Canonicalize と同じ理由: 同じ状態を
        /// 違う鍵にしないため）。名前・親・子・閉じた理由・終わり・解放の失敗と、実体を持っているかは残す。
        /// </summary>
        internal void Canonicalize()
        {
            if (_canonical) return;
            _canonical = true;
            Lifecycle = new SceneLifecycleManager();
            ClosureRootId = -1;
            ExitRequired = 0;
            Running = KernelStage.None;
            StabledRunning = false;
            StabledStarted = false;
            PreLoadDone = false;
            SlotHeld = false;
            Added = false;
            Ready = false;
            RemoveRequested = false;
            Abandoned = false;
            AbandonCalled = false;
            AbandonDeclinedInCallback = false;
            Retired = false;
            WroteUnloadPrecondition = false;
            OnLoadedStarted = false;
            ScopeLeft = false;
            PendingRequests.Clear();
            HoldsReadyRequest = false;
            PendingRemovals.Clear();
        }
    }

    /// <summary>port が行っている段（完了を待っている物）。</summary>
    internal sealed class PendingStage
    {
        internal readonly int InstanceId;
        internal readonly KernelStage Stage;
        internal bool CancelRequested;
        /// <summary>hook が await している撤去の個体（-1 なら待っていない）。その個体が終わるまで完了できない。</summary>
        internal int BlockedOn = -1;
        /// <summary>
        /// hook が出した Remove の、まだ決着していない待ち手。見限りの探索だけが持つ: 見限りの結果は個体の終わりより前に
        /// 渡るので、個体の終わりでは hook の待ちを解けない。鍵に入って状態を細かく分けるので、他の探索では持たせない。
        /// </summary>
        internal KernelRemoval? Awaited;
        /// <summary>もう完了しない。</summary>
        internal bool Hung;

        internal PendingStage(int instanceId, KernelStage stage)
        {
            InstanceId = instanceId;
            Stage = stage;
        }
    }

    internal enum PointKind : byte
    {
        StageStart = 1,
        Added = 2,
        State = 3,
        Initialize = 4,
        /// <summary>Ready の通知。契約の例だけが選択を置く（探索の選択の点にはしない）。</summary>
        Ready = 5,
        /// <summary>枠と終わりに関わる効果（段の欄は KernelEffectKind）。名前を空ける選択だけを置く。</summary>
        Slot = 6,
    }

    internal enum Choice : byte
    {
        Default = 0,
        SyncOk,
        SyncFail,
        RemoveSelf,
        RemoveParent,
        AddName,
        Dispose,
        /// <summary>Arg の個体（名前 × 1000 + 世代）を外す。契約の例だけが使う。</summary>
        RemoveInstance,
        /// <summary>Arg の個体（名前 × 1000 + 世代）を見限る。契約の例だけが使う。</summary>
        AbandonInstance,
        /// <summary>Arg の名前を空ける。</summary>
        ReopenName,
    }

    /// <summary>
    /// 再入の探索の選択。選択の点は（個体, 点の種類, 段か状態）で、個体の一生で 1 回だけ現れる。
    /// 見る順を変えた中核でも同じ点に同じ選択が当たるように、順番ではなくこの組で指す。
    /// </summary>
    internal readonly struct Decision
    {
        internal readonly int Instance;
        internal readonly PointKind Point;
        internal readonly int Sub;
        internal readonly Choice Choice;
        internal readonly int Arg;

        internal Decision(int instance, PointKind point, int sub, Choice choice, int arg)
        {
            Instance = instance;
            Point = point;
            Sub = sub;
            Choice = choice;
            Arg = arg;
        }

        internal bool SamePoint(int instance, PointKind point, int sub)
            => Instance == instance && Point == point && Sub == sub;
    }

    internal readonly struct EncounteredPoint
    {
        internal readonly Decision Point;
        internal readonly Decision[] Alternatives;

        internal EncounteredPoint(Decision point, Decision[] alternatives)
        {
            Point = point;
            Alternatives = alternatives;
        }
    }

    /// <summary>
    /// 検査の偽の port。段を処理待ちにし（探索が完了を選ぶ）、効果・SceneState の遷移・要求と Remove の結果を記録し、
    /// 受けた時点で検査（KernelInvariants）を当てる。論理の段の入口は Initialize → IsClosed → OnLoaded の 2 つで行う。
    /// </summary>
    internal sealed class FakeKernelPort : IKernelPort
    {
        internal SceneKernel Kernel = null!;
        internal readonly ScenarioSpec Spec;
        internal readonly int[] Budget;
        internal readonly List<PortInstance> Instances = new List<PortInstance>();
        internal readonly List<PendingStage> Pending = new List<PendingStage>();
        internal readonly int[] PhysicalCount;
        internal readonly bool[] Quarantined;
        internal bool Disposed;
        /// <summary>Dispose を呼んだ歩の中に居る（決着と記録の効果を渡してよいのは、この間だけ）。</summary>
        internal bool DisposedInThisStep;
        /// <summary>世代の上限に当たった（この枝は探索の範囲の外）。</summary>
        internal bool Pruned;

        /// <summary>この事象の間に当てる選択。探索は事象ごとに入れ替え、使った物を消す（状態の境目では空）。</summary>
        internal readonly List<Decision> Decisions = new List<Decision>();
        /// <summary>選択の無い点（既定で進めた点）。探索が次の選択を作るのに使い、状態の境目で消す。</summary>
        internal readonly List<EncounteredPoint> Encountered = new List<EncounteredPoint>();
        /// <summary>
        /// この歩で、pump の途中に入る外の事実（受け手からの同期の API、段の開始の中の同期の完了）が出た。
        /// C1 を比べない歩の印で、受け手の API の回数の制限には使わない（下の NoticeApiUsed）。
        /// </summary>
        internal bool ReactionFired;
        /// <summary>
        /// この歩で、受け手が同期の API を呼んだ（1 歩に 1 回まで）。ReactionFired と分ける: 段が同期に完了した
        /// だけの歩では、その後の通知の受け手がまだ API を呼べる。
        /// </summary>
        internal bool NoticeApiUsed;
        /// <summary>中核からの呼び出しの中に居る深さ。中の API は、効果がまだ届いていない状態で呼ばれる。</summary>
        internal int CallbackDepth;
        /// <summary>この名前の個体の ScopeCreate を、開始の中で終えずに保留する（契約の例だけ。探索では常に -1 で、開始の中で成功する）。</summary>
        internal int HeldScopeCreate = -1;
        /// <summary>DoComplete が段の失敗を返している間の、その個体と段（外では -1 と None）。</summary>
        internal int FailingId = -1;
        internal KernelStage FailingStage;
        /// <summary>この歩で受けた、最後の Remove の扱い（歩の境目では None）。</summary>
        private KernelRemoveHandling _handling;

        // ── 出力だけに使う記録（探索の鍵に入れない。README の一覧） ──
        internal readonly List<string> Violations = new List<string>();
        internal Goal Goals;
        internal ulong EffectsHash = 14695981039346656037UL;
        internal int Sequence;
        /// <summary>中核から受けた呼び出し（段の開始・取消・効果）の数。</summary>
        internal int EffectCount;
        /// <summary>受け手の中から呼んだ最初の Abandon の戻り値（呼んでいなければ null）。</summary>
        internal bool? ReactionAbandonWritten;

        internal FakeKernelPort(ScenarioSpec spec)
        {
            Spec = spec;
            Budget = (int[])spec.Budget.Clone();
            PhysicalCount = new int[spec.Definitions.Count];
            Quarantined = new bool[spec.Definitions.Count];
        }

        internal KernelDefinitions Defs => Spec.Definitions;

        internal string Label(int id) => id < 0 ? "-" : Label(Instances[id]);

        internal string Label(PortInstance x) => Defs.NameOf(x.Name) + "#" + x.Generation;

        /// <summary>中核で終わった個体（作った順）。中核は持たないので、中核の写しを取る時に渡す。</summary>
        internal List<KernelInstance> EndedCores()
        {
            var ended = new List<KernelInstance>();
            foreach (PortInstance x in Instances)
            {
                if (x.Core.IsEnded) ended.Add(x.Core);
            }

            return ended;
        }

        /// <summary>作った時に受けたのと同じ個体か（番号だけが同じ別の object を通さない）。</summary>
        private bool Knows(KernelInstance m) => m.Id >= 0 && m.Id < Instances.Count && Instances[m.Id].Core == m;

        internal PortInstance? Find(string label)
        {
            foreach (PortInstance x in Instances)
            {
                if (Label(x) == label) return x;
            }

            return null;
        }

        internal PortInstance? FindCanon(int canon)
        {
            foreach (PortInstance x in Instances)
            {
                if (x.Canon == canon) return x;
            }

            return null;
        }

        internal void Violate(string text)
        {
            if (KernelInvariants.Suspended) return;
            Violations.Add(text);
        }

        private void Hash(long a, long b, long c)
        {
            ulong h = EffectsHash;
            h = (h ^ (ulong)a) * 1099511628211UL;
            h = (h ^ (ulong)b) * 1099511628211UL;
            h = (h ^ (ulong)c) * 1099511628211UL;
            EffectsHash = h;
        }

        /// <summary>個別の番号を持たない効果を History に書く時の、番号の起点。</summary>
        private const int OtherEffectRecord = 20;

        private static void Record(PortInstance x, int kind, int a, int b)
        {
            x.History.Add(((long)kind << 32) | ((long)(a & 0xFFFF) << 16) | (long)(b & 0xFFFF));
        }

        // ── 外からの入力（探索と契約の例が出す） ──────────────────────

        internal KernelAddResult DoAdd(int name, bool fromBudget = true, KernelAddInput input = default)
        {
            if (fromBudget) Budget[B.Add]--;
            KernelInvariants.ExpectedJoin expected = KernelInvariants.Suspended ? default : KernelInvariants.ExpectJoin(this, name, -1);
            int before = Instances.Count;
            KernelAddResult r = Kernel.Add(name, input);
            Hash(1, name, r.Accepted ? 1 : 0);
            // 中核からの呼び出しの中では port の記録が中核より遅れているので、合流の期待を当てない。
            if (CallbackDepth == 0 && !KernelInvariants.Suspended) KernelInvariants.CheckAccept(this, expected, r, before, name);

            return r;
        }

        internal KernelAddResult DoAddChild(int parentId, int name, bool fromBudget = true)
        {
            if (fromBudget) Budget[B.Add]--;
            KernelInvariants.ExpectedJoin expected = KernelInvariants.Suspended ? default : KernelInvariants.ExpectJoin(this, name, parentId);
            int before = Instances.Count;
            KernelAddResult r = Kernel.AddChild(Instances[parentId].Core, name);
            Hash(2, name, r.Accepted ? 1 : 0);
            if (CallbackDepth == 0 && !KernelInvariants.Suspended) KernelInvariants.CheckAccept(this, expected, r, before, name);

            return r;
        }

        private void TrackRequest(KernelRequest request)
        {
            if (!Knows(request.Instance))
            {
                Violate("要求が、port の知らない個体を指している");
                return;
            }

            // 受理の効果は決着の効果より先に届く。port から見た要求は、決着の効果を受けるまで未決着。
            PortInstance x = Instances[request.InstanceId];
            if (x.AllRequests.Contains(request))
            {
                Violate("同じ要求を二度受理した: " + Label(x));
                return;
            }

            x.AllRequests.Add(request);
            x.PendingRequests.Add(request);
        }

        internal KernelRemoval DoRemove(int id, bool fromBudget = true)
        {
            if (fromBudget) Budget[B.Remove]--;
            PortInstance x = Instances[id];
            bool outside = CallbackDepth == 0;
            KernelRemoveHandling expected = x.IsEnded ? KernelRemoveHandling.AlreadyEnded : x.IsClosed ? KernelRemoveHandling.AlreadyClosed
                : x.RemoveRequested ? KernelRemoveHandling.AlreadyDeferred
                : x.Running == KernelStage.PreLoad ? KernelRemoveHandling.ClosedDuringPreLoad : KernelRemoveHandling.Closed;
            if (!x.IsEnded) x.RemoveRequested = true;
            KernelRemoval r = Kernel.Remove(x.Core);
            Hash(3, id, 1);
            if (outside)
            {
                // 遅らせたかは、呼び出しの後に個体が開いたままかで見る（中核の規則を写さない）。
                if (!x.IsClosed && !x.IsEnded && expected != KernelRemoveHandling.AlreadyDeferred) expected = KernelRemoveHandling.Deferred;
                if (!ReactionFired && _handling != expected) Violate("Remove の扱いが違う: " + Label(x) + "（" + _handling + " / 期待 " + expected + "）");
            }

            return r;
        }

        internal bool DoAbandon(int id, bool fromBudget = true)
        {
            if (fromBudget) Budget[B.Abandon]--;
            PortInstance x = Instances[id];
            bool expected = !Disposed && !x.IsEnded && !x.Abandoned;
            if (!Disposed && !x.IsEnded) x.AbandonCalled = true;
            bool hung = false;
            foreach (PendingStage ps in Pending) hung |= ps.InstanceId == id && ps.Hung;
            bool written = Kernel.Abandon(x.Core);
            Hash(7, id, written ? 1 : 0);
            // 中核からの呼び出しの中では、中核で終わった個体が port ではまだ終わっていない事が在る。受け付けられなかった
            // 呼び出しを、終わる直前の検査（S26）が「印の付くはずの個体」に数えないよう、断られた事を記録する。
            if (CallbackDepth > 0 && !written && x.AbandonCalled && !x.Abandoned) x.AbandonDeclinedInCallback = true;
            // 同じ理由で、戻り値の期待も当てない（契約の例 abandon_inside_notice が ReactionAbandonWritten で見る）。
            if (CallbackDepth == 0 && written != expected)
            {
                Violate("Abandon の戻り値が期待と違う: " + Label(x) + "（" + written + " / 期待 " + expected + "）");
            }

            if (written && hung) Goals |= Goal.HungAbandoned;
            return written;
        }

        /// <summary>
        /// 隔離された名前を空ける。空くのは、その名前の解放に失敗した個体が居て、もう終わっていて、閉鎖の前の時だけ。
        /// 断られた呼び出しが、中核にも port にも何も起こさない事も見る。
        /// </summary>
        internal bool DoReopen(int name)
        {
            PortInstance? failed = null;
            foreach (PortInstance x in Instances)
            {
                if (x.Name == name && x.ReleaseFailed && !x.Reopened) failed = x;
            }

            // 効果を渡している途中では port の記録が遅れているので、終わりは個体の object で見る。
            bool expected = !Disposed && failed != null && failed.Core.IsEnded;
            bool check = !KernelInvariants.Suspended;
            int effects = EffectCount;
            (ulong, ulong) before = check ? KernelExplorer.KeyOf(Kernel) : default;
            bool reopened = Kernel.Reopen(name);
            if (reopened != expected)
            {
                Violate("R1 名前を空けた結果が期待と違う: " + Defs.NameOf(name) + "（" + reopened + " / 期待 " + expected + "）");
            }

            if (EffectCount != effects) Violate("R2 名前を空ける呼び出しが効果を出した: " + Defs.NameOf(name));
            if (!reopened)
            {
                if (check && KernelExplorer.KeyOf(Kernel) != before) Violate("R2 断られた呼び出しが状態を変えた: " + Defs.NameOf(name));
                if (failed != null && !failed.Core.IsEnded && !Disposed) Goals |= Goal.ReopenRefusedWhileHeld;
                return false;
            }

            Budget[B.Reopen]--;
            Hash(9, name, 1);
            Goals |= Goal.Reopened;
            if (CallbackDepth > 0) Goals |= Goal.ReopenedInsideNotice;
            Quarantined[name] = false;
            if (failed == null) return true;
            failed.Reopened = true;
            // 空けるのは、実体が消えたと確かめた後である。
            if (failed.PhysicalHeld)
            {
                failed.PhysicalHeld = false;
                PhysicalCount[name]--;
            }

            return true;
        }

        /// <summary>走っている段を、もう完了しない事にする。中核には何も知らせない（中核からは、ただ戻らない）。</summary>
        internal void DoHang(PendingStage ps)
        {
            Budget[B.Hang]--;
            Hash(8, ps.InstanceId, (int)ps.Stage);
            ps.Hung = true;
        }

        internal void DoWithdraw(int id)
        {
            Budget[B.Withdraw]--;
            PortInstance x = Instances[id];
            KernelRequest req = x.PendingRequests[0];
            Hash(4, id, 0);
            Kernel.Withdraw(req);
        }

        internal void DoDispose(bool fromBudget = true)
        {
            if (fromBudget) Budget[B.Dispose]--;
            Hash(5, 0, 0);
            // 呼んだ時点から S10 を当てる（効果の受け手の中で呼んだ時、戻った後に渡る効果も見るため）。
            Disposed = true;
            DisposedInThisStep = true;
            Kernel.Dispose();
            if (KernelInvariants.Suspended) return;
            foreach (PortInstance x in Instances)
            {
                // 効果の受け手の中で呼んでも、決着を渡し切って戻る。
                if (!x.IsEnded || x.PendingRequests.Count > 0 || x.PendingRemovals.Count > 0)
                {
                    Violate("S33 閉鎖の呼び出しが、終わりか決着を渡し切らずに戻った: " + Label(x));
                }
            }
        }

        /// <summary>処理待ちの段を、選んだ結果で完了させる（port が段の I/O を終えた事を先に記録する）。</summary>
        internal void DoComplete(PendingStage ps, KernelStageResult result)
        {
            Pending.Remove(ps);
            if (ps.BlockedOn >= 0) Goals |= Goal.AwaitedHookReturned;
            if (result == KernelStageResult.Failed) Budget[B.Fail]--;
            if (result == KernelStageResult.ReleaseFailed) Budget[B.ReleaseFail]--;
            Hash(6, ps.InstanceId * 64 + (int)ps.Stage, (int)result);
            PortInstance x = Instances[ps.InstanceId];
            if (ps.BlockedOn >= 0 && x.AbandonCalled) Goals |= Goal.AwaitedHookReturnedAfterAbandon;
            bool failed = result == KernelStageResult.Failed || result == KernelStageResult.FailedAfterAcquire;
            bool late = failed && x.IsClosed && !Disposed;
            // 閉じた個体は前進の段をもう始めないので、この歩の中で別の段の失敗が記録される事は無い。
            bool lateSuccess = result == KernelStageResult.Succeeded && x.IsClosed;
            int recorded = LateFailuresOf(x);
            if (failed)
            {
                FailingId = x.Id;
                FailingStage = ps.Stage;
            }

            ApplyIo(x, ps.Stage, result);
            Kernel.Complete(x.Core, ps.Stage, result);
            FailingId = -1;
            FailingStage = KernelStage.None;
            if (late && LateFailuresOf(x) != recorded + 1)
            {
                // 撤去は OnStabled の戻りを待たないので、個体が終わった後に戻る失敗もここに入る。
                Violate("Δ1 閉じた後に戻った前進の hook の失敗の記録が 1 回でない: " + Label(x) + " " + ps.Stage);
            }
            else if (late && LastLateStage(x) != ps.Stage)
            {
                Violate("Δ1 遅れた失敗の段が違う: " + Label(x) + " " + ps.Stage);
            }

            if (lateSuccess && LateFailuresOf(x) != recorded)
            {
                Violate("Δ1 成功で戻った段を、失敗として記録した: " + Label(x) + " " + ps.Stage);
            }
        }

        internal static int LateFailuresOf(PortInstance x)
        {
            int n = 0;
            foreach (long h in x.History)
            {
                if ((h >> 32) == OtherEffectRecord + (int)KernelEffectKind.LateFailureRecorded) n++;
            }

            return n;
        }

        private static KernelStage LastLateStage(PortInstance x)
        {
            for (int i = x.History.Count - 1; i >= 0; i--)
            {
                if ((x.History[i] >> 32) == OtherEffectRecord + (int)KernelEffectKind.LateFailureRecorded) return (KernelStage)((x.History[i] >> 16) & 0xFFFF);
            }

            return KernelStage.None;
        }

        private void ApplyIo(PortInstance x, KernelStage stage, KernelStageResult result)
        {
            bool ok = result == KernelStageResult.Succeeded;
            Record(x, 2, (int)stage, (int)result);
            if (stage == KernelStage.Stabled)
            {
                x.StabledRunning = false;
                return;
            }

            if (stage == KernelStage.ViewIn && x.ViewInDetached)
            {
                x.ViewInDetached = false;
                return;
            }

            x.Running = KernelStage.None;
            switch (stage)
            {
                case KernelStage.PreLoad:
                    if (ok) x.PreLoadDone = true;
                    break;
                case KernelStage.PhysicalLoad:
                    if (ok || result == KernelStageResult.FailedAfterAcquire)
                    {
                        x.PhysicalHeld = true;
                        PhysicalCount[x.Name]++;
                        x.ExitRequired |= 1 << KernelStageTable.Physical;
                    }

                    break;
                case KernelStage.Logic:
                    // 中断は、Initialize が済んだ後に閉じていた時だけ返す。Initialize が済めば出口が要る（失敗では要らない）。
                    if (ok || result == KernelStageResult.Interrupted) x.ExitRequired |= 1 << KernelStageTable.Logic;
                    break;
                case KernelStage.ViewIn:
                    if (ok) x.ExitRequired |= 1 << KernelStageTable.View;
                    break;
                case KernelStage.ViewOut:
                    x.ExitRequired &= ~(1 << KernelStageTable.View);
                    break;
                case KernelStage.LogicExit:
                    x.ExitRequired &= ~(1 << KernelStageTable.Logic);
                    break;
                case KernelStage.PhysicalUnload:
                    if (ok)
                    {
                        x.PhysicalHeld = false;
                        PhysicalCount[x.Name]--;
                        x.ExitRequired &= ~(1 << KernelStageTable.Physical);
                    }
                    else
                    {
                        x.ReleaseFailed = true;
                    }

                    break;
                case KernelStage.PreLoadExit:
                    x.ExitRequired &= ~(1 << KernelStageTable.PreLoad);
                    break;
                case KernelStage.ScopeRelease:
                    if (ok) x.ExitRequired &= ~(1 << KernelStageTable.Scope);
                    else x.ReleaseFailed = true;
                    break;
            }
        }

        // ── 中核からの呼び出し ───────────────────────────────────────

        public void StartStage(KernelInstance instance, KernelStage stage)
        {
            CallbackDepth++;
            try
            {
                StartStageCore(instance, stage);
            }
            finally
            {
                CallbackDepth--;
            }
        }

        private void StartStageCore(KernelInstance instance, KernelStage stage)
        {
            Hash(10, instance.Id, (int)stage);
            EffectCount++;
            if (!Knows(instance))
            {
                Violate("中核が、知らない個体の段を始めた");
                return;
            }

            PortInstance x = Instances[instance.Id];
            if (Disposed)
            {
                Violate("S10 Dispose の後に新しい段を始めた: " + Label(x) + " " + stage);
            }

            if (stage == KernelStage.ViewOut && x.Running == KernelStage.ViewIn)
            {
                // 始めた段の完了の前に次の段を始めてよい、ただ 1 つの例外（R4）。退場してよい時かは S1・S14 が見る。
                x.Running = KernelStage.None;
                x.ViewInDetached = true;
                x.ExitRequired |= 1 << KernelStageTable.View;
            }

            if (!KernelInvariants.Suspended) KernelInvariants.OnStageStart(this, x, stage);
            if (stage == KernelStage.ViewOut || stage == KernelStage.LogicExit) x.Retired = true;
            Record(x, 1, (int)stage, 0);
            x.StartedStages.Add(stage);
            if (stage == KernelStage.Stabled)
            {
                x.StabledRunning = true;
                x.StabledStarted = true;
            }
            else
            {
                x.Running = stage;
            }

            if (stage == KernelStage.ScopeCreate)
            {
                x.ExitRequired |= 1 << KernelStageTable.Scope;
                if (HeldScopeCreate != x.Name)
                {
                    ApplyIo(x, stage, KernelStageResult.Succeeded);
                    Kernel.Complete(instance, stage, KernelStageResult.Succeeded);
                    return;
                }
            }

            if (stage == KernelStage.PreLoad)
            {
                x.ExitRequired |= 1 << KernelStageTable.PreLoad;
            }

            if (stage == KernelStage.Logic)
            {
                // Initialize（同期）。契約の例は、ここで同期に API を呼ぶ選択を置ける。
                React(x, PointKind.Initialize, 0, false);
                if (Kernel.IsClosed(instance))
                {
                    // 閉じていれば OnLoaded を始めず、入口を「中断」で返す（成功ではない）。
                    ApplyIo(x, stage, KernelStageResult.Interrupted);
                    Kernel.Complete(instance, stage, KernelStageResult.Interrupted);
                    return;
                }

                x.OnLoadedStarted = true;
            }

            var ps = new PendingStage(instance.Id, stage);
            HazardSpec? h = Spec.Hazard;
            if (h != null && h.Name == x.Name && h.Hook == stage)
            {
                int target = HazardTargetOf(x, h);
                if (target >= 0)
                {
                    Goals |= Goal.HookAwaitIssued;
                    ReactionFired = true;
                    ps.BlockedOn = target;
                    AddPending(ps);
                    KernelRemoval awaited = DoRemove(target, fromBudget: false);
                    // 決着の効果は、この呼び出しから戻った後に届く。
                    if (Spec.Abandon != AbandonMode.None) ps.Awaited = awaited;
                    return;
                }
            }

            if (IsEntryStage(stage) && (Spec.Reentry || Decisions.Count > 0))
            {
                Decision? d = Decide(x, PointKind.StageStart, (int)stage, SyncAlternatives(x, stage));
                if (d.HasValue && (d.Value.Choice == Choice.SyncOk || d.Value.Choice == Choice.SyncFail))
                {
                    // 同期の完了も、pump の途中の（見る順に依る）時点で入る事実なので、受け手の API と同じ扱い。
                    ReactionFired = true;
                    KernelStageResult result = d.Value.Choice == Choice.SyncOk ? KernelStageResult.Succeeded : KernelStageResult.Failed;
                    if (result == KernelStageResult.Failed) Budget[B.Fail]--;
                    ApplyIo(x, stage, result);
                    Kernel.Complete(instance, stage, result);
                    return;
                }
            }

            AddPending(ps);
        }

        private static bool IsEntryStage(KernelStage stage)
            => stage == KernelStage.PreLoad || stage == KernelStage.PhysicalLoad || stage == KernelStage.Logic
               || stage == KernelStage.ViewIn || stage == KernelStage.Stabled;

        private Decision[] SyncAlternatives(PortInstance x, KernelStage stage)
        {
            var alts = new List<Decision> { new Decision(x.Canon, PointKind.StageStart, (int)stage, Choice.SyncOk, 0) };
            if (Budget[B.Fail] > 0)
            {
                alts.Add(new Decision(x.Canon, PointKind.StageStart, (int)stage, Choice.SyncFail, 0));
            }

            return alts.ToArray();
        }

        private int HazardTargetOf(PortInstance x, HazardSpec h)
        {
            switch (h.Target)
            {
                case HazardTarget.Self:
                    return x.Id;
                case HazardTarget.Parent:
                    return x.ParentId >= 0 ? x.ParentId : x.Id;
                case HazardTarget.Root:
                    int t = x.Id;
                    while (Instances[t].ParentId >= 0) t = Instances[t].ParentId;
                    return t;
                default:
                    for (int i = Instances.Count - 1; i >= 0; i--)
                    {
                        if (Instances[i].Name == h.NamedTarget && !Instances[i].IsEnded) return i;
                    }

                    return -1;
            }
        }

        public void RequestCancel(KernelInstance instance, KernelStage stage)
        {
            Hash(11, instance.Id, (int)stage);
            EffectCount++;
            if (Disposed) Violate("S10 Dispose の後に取消を頼んだ");
            if (!Knows(instance)) Violate("中核が、知らない個体の取消を頼んだ");
            foreach (PendingStage ps in Pending)
            {
                if (ps.InstanceId == instance.Id && ps.Stage == stage)
                {
                    ps.CancelRequested = true;
                }
            }
        }

        /// <summary>
        /// 名指しの例の外では違反（L2）: 小さい木で 1 回の pump の上限に達するのは、規則の組が回り続けている時だけである。
        /// </summary>
        public void ContinueLater() => Violate("L2 1 回の pump の規則の適用が " + SceneKernel.PumpStepLimit + " 回に達した");

        public void Receive(in KernelEffect e)
        {
            CallbackDepth++;
            try
            {
                ReceiveCore(e);
            }
            finally
            {
                CallbackDepth--;
            }
        }

        /// <summary>
        /// Dispose を呼んだ後に渡ってよい効果か（S10）。外の仕事か利用者に見える変化を始める物は渡らない。
        /// 決着と記録は、呼んだ歩の中でだけ渡ってよい。閉鎖の後に呼んだ Remove の受理と決着は数えない。
        /// </summary>
        private bool AllowedAfterDispose(KernelEffectKind kind)
        {
            switch (kind)
            {
                case KernelEffectKind.StageStarted:
                case KernelEffectKind.CancelRequested:
                case KernelEffectKind.StateChanged:
                case KernelEffectKind.Added:
                    return false;
                case KernelEffectKind.RemovalAccepted:
                case KernelEffectKind.RemovalSettled:
                    return true;
                default:
                    return DisposedInThisStep;
            }
        }

        private void ReceiveCore(in KernelEffect e)
        {
            EffectCount++;
            Hash(12 + (int)e.Kind, e.InstanceId, (int)e.State * 64 + (int)e.CloseReason * 8 + (int)e.EndReason);
            if (Disposed && !AllowedAfterDispose(e.Kind))
            {
                Violate("S10 Dispose の後に効果を出した: " + e.Kind + " " + Label(e.InstanceId));
                return;
            }

            if (Disposed && e.Kind != KernelEffectKind.ScopeLeftBehind && !KernelInvariants.Suspended)
            {
                KernelInvariants.CheckScopesLeftFirst(this, e.Kind);
            }

            if (e.Kind == KernelEffectKind.InstanceCreated)
            {
                OnCreated(e);
                return;
            }

            if (!Knows(e.Instance))
            {
                Violate("中核が、知らない個体の効果を出した: " + e.Kind);
                return;
            }

            PortInstance x = Instances[e.InstanceId];
            switch (e.Kind)
            {
                case KernelEffectKind.SlotTaken:
                    if (!KernelInvariants.Suspended) KernelInvariants.OnSlotTaken(this, x);
                    x.SlotHeld = true;
                    x.SlotTakenAt = ++Sequence;
                    x.ExitRequired |= 1 << KernelStageTable.Slot;
                    Record(x, 3, 0, 0);
                    ReactToSlot(x, e.Kind);
                    break;
                case KernelEffectKind.StateChanged:
                    try
                    {
                        x.Lifecycle.TransitionTo(e.State);
                    }
                    catch (InvalidOperationException ex)
                    {
                        Violate("S22 許可表に無い SceneState の遷移: " + Label(x) + " " + ex.Message);
                    }

                    if (e.State == SceneState.LoadCanceled || e.State == SceneState.PreUnloading)
                    {
                        x.WroteUnloadPrecondition = true;
                    }

                    x.States.Add(e.State);
                    Record(x, 5, (int)e.State, 0);
                    React(x, PointKind.State, (int)e.State, true);
                    break;
                case KernelEffectKind.Added:
                    if (x.IsClosed) Violate("S5 閉じた個体が前進した（Added）: " + Label(x));
                    x.Added = true;
                    Record(x, 6, 0, 0);
                    React(x, PointKind.Added, 0, true);
                    break;
                case KernelEffectKind.InstanceReady:
                    if (!KernelInvariants.Suspended) KernelInvariants.OnReady(this, x);
                    x.Ready = true;
                    Record(x, 7, 0, 0);
                    if (Defs.ParentOf(x.Name) < 0) Goals |= Goal.RootReady;
                    else
                    {
                        Goals |= Goal.ChildReady;
                        if (x.Generation >= 1) Goals |= Goal.SecondGenerationChildReady;
                    }

                    foreach (PortInstance y in Instances)
                    {
                        if (y.Name == x.Name && y.Reopened) Goals |= Goal.ReadyAfterReopen;
                    }

                    React(x, PointKind.Ready, 0, false);
                    break;
                case KernelEffectKind.InstanceClosed:
                    if (x.IsClosed || x.IsEnded) Violate("閉じた個体をもう一度閉じた: " + Label(x));
                    if (!KernelInvariants.Suspended) KernelInvariants.OnClosed(this, x, e);
                    x.FailureOrigin = e.FailureOrigin == null ? null : Label(e.FailureOrigin.Id) + "/" + e.Stage;
                    x.Closed = e.CloseReason;
                    x.ClosureRootId = e.ClosureRootId;
                    Record(x, 8, (int)e.CloseReason, e.ClosureRootId < 0 ? 0 : Instances[e.ClosureRootId].Canon);
                    if (e.CloseReason == KernelCloseReason.Failed && Defs.ParentOf(x.Name) < 0 && x.Generation >= 1)
                    {
                        foreach (int c in Defs.RequiredChildren(x.Name))
                        {
                            if (Quarantined[c]) Goals |= Goal.NewParentFailsOnQuarantinedChild;
                        }
                    }

                    ReactToSlot(x, e.Kind);

                    break;
                case KernelEffectKind.NameQuarantined:
                    // 隔離の効果が届く前に、もう空けられている事が在る。
                    if (!x.Reopened) Quarantined[x.Name] = true;
                    x.QuarantineReceived = true;
                    Goals |= Goal.NameQuarantined;
                    Record(x, 9, 0, 0);
                    ReactToSlot(x, e.Kind);
                    break;
                case KernelEffectKind.SlotReleased:
                    if ((x.ExitRequired & (1 << KernelStageTable.Slot)) == 0)
                    {
                        Violate("S4 入っていない段の出口を走らせた（名前の枠）: " + Label(x));
                    }

                    x.SlotHeld = false;
                    x.ExitRequired &= ~(1 << KernelStageTable.Slot);
                    Record(x, 10, 0, 0);
                    ReactToSlot(x, e.Kind);
                    break;
                case KernelEffectKind.InstanceEnded:
                    if (!KernelInvariants.Suspended) KernelInvariants.OnEnded(this, x, e.EndReason);
                    x.Ended = e.EndReason;
                    x.EndedAt = ++Sequence;
                    Record(x, 11, (int)e.EndReason, 0);
                    if (x.Abandoned && e.EndReason != KernelEndReason.Disposed) Goals |= Goal.AbandonedEnded;
                    if (e.EndReason == KernelEndReason.Removed) Goals |= Goal.EndedRemoved;
                    if (e.EndReason == KernelEndReason.Failed) Goals |= Goal.EndedFailed;
                    if (e.EndReason == KernelEndReason.ReleaseFailed) Goals |= Goal.EndedReleaseFailed;
                    ReactToSlot(x, e.Kind);
                    break;
                case KernelEffectKind.InstanceAbandoned:
                    if (!KernelInvariants.Suspended) KernelInvariants.OnAbandoned(this, x);
                    x.Abandoned = true;
                    x.AbandonedAt = ++Sequence;
                    if (!x.AbandonCalled) Goals |= Goal.AbandonPropagated;
                    Record(x, OtherEffectRecord + (int)e.Kind, 0, 0);
                    break;
                case KernelEffectKind.RequestAccepted:
                    if (e.Request == null) Violate("受理の効果に待ち手が無い");
                    else TrackRequest(e.Request);
                    break;
                case KernelEffectKind.RemovalAccepted:
                    if (e.Removal == null) Violate("受理の効果に待ち手が無い");
                    else
                    {
                        _handling = e.RemoveHandling;
                        x.AllRemovals.Add(e.Removal);
                        x.PendingRemovals.Add(e.Removal);
                    }

                    break;
                case KernelEffectKind.RequestSettled:
                    OnRequestSettled(x, e.Request);
                    break;
                case KernelEffectKind.RemovalSettled:
                    OnRemovalSettled(x, e.Removal);
                    break;
                case KernelEffectKind.ScopeLeftBehind:
                    if (x.ScopeLeft || x.IsEnded) Violate("S31 scope を残した知らせが 2 回か、終わりの後に来た: " + Label(x));
                    x.ScopeLeft = true;
                    Record(x, OtherEffectRecord + (int)e.Kind, 0, 0);
                    break;
                default:
                    Record(x, OtherEffectRecord + (int)e.Kind, (int)e.Stage, 0);
                    break;
            }
        }

        private void OnCreated(in KernelEffect e)
        {
            if (e.InstanceId != Instances.Count)
            {
                Violate("中核の個体の番号が作った順でない");
                return;
            }

            int gen = 0;
            foreach (PortInstance y in Instances)
            {
                if (y.Name == e.NameIndex) gen++;
            }

            if (gen >= Spec.MaxGeneration[e.NameIndex])
            {
                Pruned = true;
            }

            var x = new PortInstance(e.Instance, e.NameIndex, gen, e.ParentId);
            Instances.Add(x);
            if (e.ParentId >= 0)
            {
                PortInstance p = Instances[e.ParentId];
                p.Children.Add(x.Id);
                if (p.IsClosed || p.IsEnded)
                {
                    Violate("S5 閉じた親の下に個体を作った: " + Label(x));
                }
            }

            Record(x, 0, e.ParentId < 0 ? 0 : Instances[e.ParentId].Canon, 0);
        }

        private void OnRequestSettled(PortInstance x, KernelRequest? request)
        {
            if (request == null)
            {
                Violate("要求の決着に待ち手が無い");
                return;
            }

            // 待ち手の番号（受理の順）と決着の値。上の hash だけでは、合流した要求の決着の順が逆でも同じ値になる。
            Hash(40, x.AllRequests.IndexOf(request), (int)request.Outcome.Kind * 64 + (int)request.Outcome.Reason * 4
                + (request.Outcome.ReleaseFailed ? 1 : 0) + (request.Outcome.Abandoned ? 2 : 0));
            if (!KernelInvariants.Suspended) KernelInvariants.OnRequestSettled(this, x, request);
            x.PendingRequests.Remove(request);
            if (request.Outcome.Kind == KernelRequestOutcomeKind.Ready) x.HoldsReadyRequest = true;
            if (request.Outcome.Kind == KernelRequestOutcomeKind.Withdrawn) Goals |= Goal.RequestWithdrawn;
            if (request.Outcome.Kind == KernelRequestOutcomeKind.Disposed) Goals |= Goal.WaiterDisposed;
            Record(x, 12, x.AllRequests.IndexOf(request), (int)request.Outcome.Kind * 64 + (int)request.Outcome.Reason * 2
                + (request.Outcome.ReleaseFailed ? 1 : 0) + (request.Outcome.Abandoned ? 1 << 12 : 0));
        }

        private void OnRemovalSettled(PortInstance x, KernelRemoval? removal)
        {
            if (removal == null)
            {
                Violate("Remove の決着に待ち手が無い");
                return;
            }

            Hash(41, x.AllRemovals.IndexOf(removal), (int)removal.Outcome.End * 4
                + (removal.Outcome.SubtreeReleaseFailed ? 1 : 0) + (removal.Outcome.Abandoned ? 2 : 0));
            if (removal.Outcome.Abandoned)
            {
                if (!KernelInvariants.Suspended) KernelInvariants.OnAbandonedRemovalSettled(this, x, removal.Outcome);
            }
            else if (!x.IsEnded)
            {
                Violate("S11 Remove の結果が個体の終わりの前に決着した: " + Label(x));
            }

            if (!x.PendingRemovals.Remove(removal)) Violate("受理していない Remove が決着した: " + Label(x));
            foreach (PendingStage ps in Pending)
            {
                if (ps.Awaited == removal) ps.Awaited = null;
            }

            if (removal.Outcome.End == KernelEndReason.Disposed) Goals |= Goal.WaiterDisposed;
            Record(x, 13, (int)removal.Outcome.End, (removal.Outcome.SubtreeReleaseFailed ? 1 : 0) + (removal.Outcome.Abandoned ? 2 : 0));
        }

        /// <summary>枠と終わりに関わる効果を受けた所で、名前を空ける選択を置く。</summary>
        private void ReactToSlot(PortInstance x, KernelEffectKind kind)
        {
            if (Budget[B.Reopen] > 0 || Decisions.Count > 0) React(x, PointKind.Slot, (int)kind, true);
        }

        /// <summary>効果の受け手から同期に API を呼ぶ（再入の探索・契約の例の選択）。</summary>
        private void React(PortInstance x, PointKind point, int sub, bool explored)
        {
            if (Decisions.Count == 0 && !(explored && Spec.Reentry))
            {
                return;
            }

            // 受け手からの同期の API は 1 歩に 1 回まで（再入の経路はこれで通り、組み合わせを増やしても形は増えない）。
            bool offer = explored && Spec.Reentry && !NoticeApiUsed && !HasPendingReaction();
            Decision[] alts = offer ? ReactionAlternatives(x, point, sub) : Array.Empty<Decision>();
            Decision? d = Decide(x, point, sub, alts);
            if (!d.HasValue || d.Value.Choice == Choice.Default)
            {
                return;
            }

            bool budgeted = explored && Spec.Reentry;
            ReactionFired = true;
            NoticeApiUsed = true;
            switch (d.Value.Choice)
            {
                case Choice.RemoveSelf:
                    DoRemove(x.Id, budgeted);
                    break;
                case Choice.RemoveParent:
                    DoRemove(x.ParentId >= 0 ? x.ParentId : x.Id, budgeted);
                    break;
                case Choice.AddName:
                    DoAdd(d.Value.Arg, budgeted);
                    break;
                case Choice.Dispose:
                    DoDispose(budgeted);
                    break;
                case Choice.ReopenName:
                    DoReopen(d.Value.Arg);
                    break;
                case Choice.RemoveInstance:
                    PortInstance? target = FindCanon(d.Value.Arg);
                    if (target == null) Violate("受け手の Remove が指す個体が居ない");
                    else DoRemove(target.Id, budgeted);
                    break;
                case Choice.AbandonInstance:
                    PortInstance? abandoned = FindCanon(d.Value.Arg);
                    if (abandoned == null) Violate("受け手の Abandon が指す個体が居ない");
                    else
                    {
                        bool written = DoAbandon(abandoned.Id, budgeted);
                        ReactionAbandonWritten ??= written;
                    }

                    break;
            }
        }

        private bool HasPendingReaction()
        {
            foreach (Decision d in Decisions)
            {
                if (d.Choice == Choice.RemoveSelf || d.Choice == Choice.RemoveParent || d.Choice == Choice.AddName
                    || d.Choice == Choice.Dispose || d.Choice == Choice.RemoveInstance || d.Choice == Choice.AbandonInstance
                    || d.Choice == Choice.ReopenName)
                {
                    return true;
                }
            }

            return false;
        }

        private Decision[] ReactionAlternatives(PortInstance x, PointKind point, int sub)
        {
            var alts = new List<Decision>();
            if (Budget[B.Reopen] > 0)
            {
                for (int n = 0; n < Defs.Count; n++)
                {
                    // 解放に失敗した事の無い名前は、効果の外の呼び出し（Enumerate）で見る。
                    if (Instances.Exists(y => y.Name == n && y.ReleaseFailed && !y.Reopened)) alts.Add(new Decision(x.Canon, point, sub, Choice.ReopenName, n));
                }
            }

            if (point == PointKind.Slot) return alts.ToArray();
            if (Budget[B.Remove] > 0)
            {
                if (Spec.Removable[x.Name]) alts.Add(new Decision(x.Canon, point, sub, Choice.RemoveSelf, 0));
                if (x.ParentId >= 0 && Spec.Removable[Instances[x.ParentId].Name])
                {
                    alts.Add(new Decision(x.Canon, point, sub, Choice.RemoveParent, 0));
                }
            }

            if (Budget[B.Add] > 0)
            {
                foreach (int n in Spec.Addable)
                {
                    alts.Add(new Decision(x.Canon, point, sub, Choice.AddName, n));
                }
            }

            if (Budget[B.Dispose] > 0) alts.Add(new Decision(x.Canon, point, sub, Choice.Dispose, 0));
            return alts.ToArray();
        }

        /// <summary>この点に置いた選択を使う。無ければ既定で進め、選択肢が在れば探索のために記録する。</summary>
        private Decision? Decide(PortInstance x, PointKind point, int sub, Decision[] alternatives)
        {
            for (int i = 0; i < Decisions.Count; i++)
            {
                if (Decisions[i].SamePoint(x.Canon, point, sub))
                {
                    Decision d = Decisions[i];
                    Decisions.RemoveAt(i);
                    return d;
                }
            }

            if (alternatives.Length > 0)
            {
                Encountered.Add(new EncounteredPoint(new Decision(x.Canon, point, sub, Choice.Default, 0), alternatives));
            }

            return null;
        }

        // ── 事象の後の状態の検査と、完了しうる段 ──────────────────────

        /// <summary>処理待ちの段は（個体, 段）の順に並べる（始めた順は状態ではない）。</summary>
        private void AddPending(PendingStage ps)
        {
            int i = 0;
            while (i < Pending.Count && (Pending[i].InstanceId < ps.InstanceId
                                         || (Pending[i].InstanceId == ps.InstanceId && Pending[i].Stage < ps.Stage)))
            {
                i++;
            }

            Pending.Insert(i, ps);
        }

        internal bool IsCompletable(PendingStage ps)
            => !ps.Hung && !AwaitsRemoval(ps);

        /// <summary>hook が、自分の出した Remove の決着をまだ待っている。</summary>
        internal bool AwaitsRemoval(PendingStage ps)
            => Spec.Abandon != AbandonMode.None ? ps.Awaited != null : ps.BlockedOn >= 0 && !Instances[ps.BlockedOn].IsEnded;

        internal void AfterEvent()
        {
            if (!KernelInvariants.Suspended) KernelInvariants.CheckState(this);
            foreach (PortInstance x in Instances)
            {
                if (x.IsEnded) x.Canonicalize();
            }

            ReactionFired = false;
            NoticeApiUsed = false;
            DisposedInThisStep = false;
            _handling = KernelRemoveHandling.None;
        }
    }
}
