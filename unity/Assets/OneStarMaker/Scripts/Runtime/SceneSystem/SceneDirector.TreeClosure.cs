#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 閉じる個体 1 つの部分木の drain。閉じ始めの時点の部分木の世代を member に持ち、各 member の状態（ロード中 → Active → 終端）の
    /// 遷移ごとに 1 回だけ数を減らす。数が 0 になった時に完了の source を完了させる（frame の照合と timeout を使わない）。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 状態の持ち主は閉じる個体ごとで、Director 全体と寿命が違うので別の class にする。Unity の型に依らず、数の増減と完了だけを持つ。
    /// member の key は参照で比べる（Equals を上書きしない型を渡す。SceneInstance は上書きしない）。
    /// </para>
    /// <para>
    /// 閉じ始めの同期の区間で member を登録し、<see cref="Seal"/> で締める。締めた後の登録は受けない（閉じている部分木には新しい世代を
    /// 結ばない、という不変条件の上で数を有限にする）。登録の前に終端した member は終端として登録すれば数に入らないので、
    /// 登録の前の終端の通知を取りこぼしても数は狂わない。1 つの member は閉じている祖先の数だけの drain の member になりうる。
    /// </para>
    /// <para>
    /// 完了の source の継続は完了させた呼び出しの中で同期に走りうる。待つ側（撤去の flow）は待ちの後に一度 yield してから先へ進む。
    /// </para>
    /// </remarks>
    internal sealed class SubtreeDrain
    {
        private enum MemberState
        {
            Loading,
            Active,
            Terminal,
        }

        private readonly Dictionary<object, MemberState> _members = new();
        private readonly List<object> _order = new();
        private readonly UniTaskCompletionSource _noLoading = new();
        private readonly UniTaskCompletionSource _allTerminal = new();
        private bool _sealed;

        /// <summary>まだ終端していない member の数（部分木の残り）。</summary>
        internal int Live { get; private set; }

        /// <summary>Active でも終端でもない member の数。</summary>
        internal int Loading { get; private set; }

        /// <summary>閉鎖で打ち切った。待つ側は閉鎖として扱う（数は 0 になっていない）。</summary>
        internal bool IsClosed { get; private set; }

        /// <summary>登録の順の member。</summary>
        internal IReadOnlyList<object> Members => _order;

        /// <summary>Active でも終端でもない member が 0 になった（または閉鎖）。</summary>
        internal UniTask WhenNoLoading => _noLoading.Task;

        /// <summary>全部の member が終端した（または閉鎖）。</summary>
        internal UniTask WhenAllTerminal => _allTerminal.Task;

        internal bool Contains(object member) => _members.ContainsKey(member);

        /// <summary>
        /// member を今の状態で登録する。締めた後と、同じ member の 2 回目は登録せずに false を返す。
        /// </summary>
        internal bool Register(object member, bool active, bool terminal)
        {
            if (_sealed || _members.ContainsKey(member))
            {
                return false;
            }

            var state = terminal ? MemberState.Terminal : active ? MemberState.Active : MemberState.Loading;
            _members.Add(member, state);
            _order.Add(member);
            if (state != MemberState.Terminal)
            {
                Live++;
            }

            if (state == MemberState.Loading)
            {
                Loading++;
            }

            return true;
        }

        /// <summary>登録を締める。この時点で数が 0 なら完了させる。</summary>
        internal void Seal()
        {
            _sealed = true;
            Check();
        }

        /// <summary>member が Active に着いた。ロード中の member だけを 1 回減らす。</summary>
        internal void MarkActive(object member)
        {
            if (!_members.TryGetValue(member, out var state) || state != MemberState.Loading)
            {
                return;
            }

            _members[member] = MemberState.Active;
            Loading--;
            Check();
        }

        /// <summary>member が終端した。Active を経ずに終端した member は 2 つの数を 1 回ずつ減らす。2 回目以降は何もしない。</summary>
        internal void MarkTerminal(object member)
        {
            if (!_members.TryGetValue(member, out var state) || state == MemberState.Terminal)
            {
                return;
            }

            if (state == MemberState.Loading)
            {
                Loading--;
            }

            Live--;
            _members[member] = MemberState.Terminal;
            Check();
        }

        /// <summary>Director の閉鎖。待つ側を起こす（待つ側は閉鎖を確かめて ObjectDisposedException で終わる）。</summary>
        internal void Close()
        {
            IsClosed = true;
            _noLoading.TrySetResult();
            _allTerminal.TrySetResult();
        }

        private void Check()
        {
            if (!_sealed)
            {
                return;
            }

            if (Loading == 0)
            {
                _noLoading.TrySetResult();
            }

            if (Live == 0)
            {
                _allTerminal.TrySetResult();
            }
        }
    }

    // ─── TreeClosure ───
    // 親の個体の閉鎖が、受理済みの要求とロード中の子孫まで閉じる規則（木の契約）。
    //   CanAttachUnder      … 結ぶ前の判定の 1 か所。受理と内部の生成の全部がここを通る。
    //   閉じ始め（Plan / Run）… 線形化点。(A) 外部の code を呼ばずに部分木・印・決着の値・drain を確定し、(B) その後で観測を行う。
    //   DrainAndRemove      … 撤去の flow の順: drain（部分木が Active か終端）→ 所有の無い Active な世代の 1 回の 3 相 → 別の executor の終端。
    //   RunCleanup          … 片付けの code（Game の hook・ViewOut・取消の callback・Dispose）の例外を記録して続ける関数。
    //   Quarantine          … 実体の解放の失敗を ReleaseFailed の終端にする（再試行しない）。
    //   部分木の結果        … 世代に結ぶ。全部の member の終端と executor の相の終わりで確定し、Remove はその確定を待つ。

    public partial class SceneDirector
    {
        /// <summary>実体の解放の失敗で ReleaseFailed に終わり、辞書に残っている個体。部分木の結果の失敗の集合はここから引く。</summary>
        private readonly List<SceneInstance> _quarantined = new();

        /// <summary>終わったが、部分木の結果がまだ確定していない世代（その Remove を待たせている）。</summary>
        private readonly List<SceneInstance> _unsettledResults = new();

        /// <summary>executor の相を保っている個体（<see cref="SceneInstance.PhaseHolds"/> が 1 以上）。</summary>
        private readonly List<SceneInstance> _phaseHeld = new();

        /// <summary>閉じ始めの同期の区間で確定した物。区間の後で観測へ回す。</summary>
        private sealed class SubtreeClosePlan
        {
            /// <summary>合流を閉じた世代（service の公開の終わりを区間の後で行う）。</summary>
            public readonly List<SceneInstance> Marked = new();

            /// <summary>区間の中で終わりを固定した未登録の世代（公開を区間の後で行う）。</summary>
            public readonly List<SceneInstance> EndedUnregistered = new();

            /// <summary>区間の中で取消を決めた群（取消の callback と掃除を区間の後で行う）。</summary>
            public readonly List<SceneGroup> CanceledGroups = new();
        }

        // ─── 結ぶ前の判定（N1） ───

        /// <summary>
        /// parent の下に世代を結んでよいか。parent の世代の参照の祖先の鎖（ParentCore と Lineage）に、閉じ始めた世代か隔離した世代が
        /// あれば結ばない。受理（新旧の入口）と内部の生成（NecessaryAlways / IncrementalAlways の子、祖先の自動生成）の全部がここを通る。
        /// </summary>
        /// <returns>結んでよければ true。拒む時は理由（直接の親の終わり・閉じ始め・隔離）を返す。</returns>
        private static bool CanAttachUnder(SceneInstance? parent, out SceneRejectReason reason)
        {
            reason = SceneRejectReason.None;
            if (parent == null)
            {
                return true;
            }

            if (parent.ReleaseFailure != null)
            {
                reason = SceneRejectReason.ReleaseFailed;
                return false;
            }

            if (parent.IsEnded)
            {
                reason = SceneRejectReason.ParentEnded;
                return false;
            }

            // 祖先の鎖の全部を見る（N1）。鎖は作成時に生きた親を指すので循環せず、固定の段数で打ち切らない。
            for (var node = parent; node != null; node = node.ParentCore)
            {
                if (node.ReleaseFailure != null)
                {
                    reason = SceneRejectReason.ReleaseFailed;
                    return false;
                }

                if (node.IsClosing)
                {
                    reason = SceneRejectReason.ParentLeaving;
                    return false;
                }

                if (node.Lineage is { } lineage)
                {
                    for (var i = 0; i < lineage.Count; i++)
                    {
                        if (lineage[i].ReleaseFailure != null)
                        {
                            reason = SceneRejectReason.ReleaseFailed;
                            return false;
                        }

                        if (lineage[i].IsClosing)
                        {
                            reason = SceneRejectReason.ParentLeaving;
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// x が root の部分木に入るか（x の世代の参照の祖先の鎖、ParentCore と Lineage に root がある）。名前で引かない
        /// （隔離した個体を次の世代の部分木に数えない）。
        /// </summary>
        private static bool IsUnder(SceneInstance x, SceneInstance root)
        {
            // 祖先の鎖の全部を辿る（固定の段数で打ち切ると、深い世代が部分木の数えから漏れる）。
            var node = x;
            while (node != null)
            {
                if (node.Lineage is { } lineage)
                {
                    for (var i = 0; i < lineage.Count; i++)
                    {
                        if (ReferenceEquals(lineage[i], root))
                        {
                            return true;
                        }
                    }
                }

                var parent = node.ParentCore;
                if (ReferenceEquals(parent, root))
                {
                    return true;
                }

                node = parent;
            }

            return false;
        }

        private static int DepthOf(SceneInstance instance)
        {
            var depth = 0;
            for (var node = instance.ParentCore; node != null; node = node.ParentCore)
            {
                depth++;
            }

            return depth;
        }

        // ─── 閉じ始め（線形化点） ───

        /// <summary>
        /// instance の閉じ始め（Remove・保留・未登録の世代の取り下げ）。まだなら部分木を閉じる。
        /// 呼び手は instance の原因を先に決める。instance の合流は区間の中で閉じ、service の公開は区間の後で終える。
        /// </summary>
        private void CloseSubtreeOf(SceneInstance instance)
        {
            _kernelWiring?.OldPath(nameof(CloseSubtreeOf));
            instance.MarkClosingQuietly();
            if (instance.SubtreeCloseStarted)
            {
                instance.MarkClosing();
                return;
            }

            var plan = PlanSubtreeClose(new List<SceneInstance>(1) { instance });
            instance.MarkClosing();
            RunSubtreeClosePlan(plan);
        }

        /// <summary>
        /// 閉じ始めの同期の区間（§4.2 の (A)）。外部の code（購読者の callback、UniTask の継続、取消の callback、Game の hook）を
        /// 1 つも呼ばずに、roots の部分木の membership、各 member の印（合流の閉じ・祖先の閉鎖・原因）、締切の前の群の取消の決定、
        /// 未登録の世代の終わり、roots ごとの drain の登録を確定する。roots 自身の原因と合流は呼び手が決める。
        /// </summary>
        private SubtreeClosePlan PlanSubtreeClose(IReadOnlyList<SceneInstance> roots)
        {
            var plan = new SubtreeClosePlan();
            var fresh = new List<SceneInstance>(roots.Count);
            for (var i = 0; i < roots.Count; i++)
            {
                var root = roots[i];
                if (root.SubtreeCloseStarted || root.IsEnded)
                {
                    continue;
                }

                root.SubtreeCloseStarted = true;
                root.MarkClosingQuietly();
                fresh.Add(root);
            }

            if (fresh.Count == 0 || _closed)
            {
                return plan;
            }

            var snapshot = new List<SceneInstance>(_live);
            var members = new List<SceneInstance>();
            for (var i = 0; i < snapshot.Count; i++)
            {
                var x = snapshot[i];
                if (x.IsEnded || ContainsReference(roots, x))
                {
                    continue;
                }

                SceneInstance? owner = null;
                for (var r = 0; r < fresh.Count; r++)
                {
                    if (IsUnder(x, fresh[r]))
                    {
                        owner = fresh[r];
                        break;
                    }
                }

                if (owner == null)
                {
                    continue;
                }

                // 群の取り下げで閉じる根の、同じ群の NecessaryAlways の子は Withdrawn。それ以外は親の撤去に伴う ParentRemoved。
                var withdrawn = owner.DecidedReason == SceneEndReason.Withdrawn
                                && x.Group != null
                                && ReferenceEquals(x.Group, owner.Group);
                x.DecideReason(withdrawn ? SceneEndReason.Withdrawn : SceneEndReason.ParentRemoved);
                var newlyMarked = !x.ClosedByAncestor;
                x.MarkClosedByAncestor();
                x.SubtreeCloseStarted = true;
                members.Add(x);
                if (newlyMarked)
                {
                    plan.Marked.Add(x);
                }

                if (!x.IsRegistered)
                {
                    // 受理済みで未登録の世代（Lineage だけの受理を含む）は作らずに、この区間で終わりを固定する。
                    // 生成の手順は次の確認点で閉じを見て、組も祖先も作らずに抜ける。
                    x.Fix(SceneEndReason.Withdrawn);
                    plan.EndedUnregistered.Add(x);
                    continue;
                }

                if (!TryGetCurrentPair(x, out var pair))
                {
                    continue;
                }

                var group = x.Group;
                if (group != null && ReferenceEquals(group.Root, x) && !group.DeadlinePassed && !group.Canceled)
                {
                    // 締切の前の群は取り消す（掃除は群の掃除の flow）。群の NecessaryAlways の子は x の部分木なので同じ区間で印が立つ。
                    group.MarkCanceled();
                    plan.CanceledGroups.Add(group);
                }
                else if (!pair.SceneBase.Lifecycle.IsActive && !pair.SceneBase.Lifecycle.IsUnloadStarted
                         && group is not { Canceled: true })
                {
                    // 締切の後のロード中: Active に着いた時点で祖先の撤去の flow が引き取る（Ready に達しない）。診断の印。
                    pair.ParentReclaim = true;
                }
            }

            // drain の登録（区間の中）。各 root の部分木の登録済みの世代を、今の状態で数える。
            for (var r = 0; r < fresh.Count; r++)
            {
                var root = fresh[r];
                var drain = new SubtreeDrain();
                for (var i = 0; i < members.Count; i++)
                {
                    var x = members[i];
                    if (!x.IsRegistered || !IsUnder(x, root))
                    {
                        continue;
                    }

                    RegisterDrainMember(drain, x);
                }

                drain.Seal();
                root.Drain = drain;
            }

            return plan;
        }

        /// <summary>閉じ始めの区間の後（§4.2 の (B)）。service の公開の終わり、未登録の世代の終わりの公開、群の取消の callback と掃除の開始。</summary>
        private void RunSubtreeClosePlan(SubtreeClosePlan plan)
        {
            for (var i = 0; i < plan.Marked.Count; i++)
            {
                plan.Marked[i].MarkClosing();
            }

            for (var i = 0; i < plan.EndedUnregistered.Count; i++)
            {
                PublishEnd(plan.EndedUnregistered[i]);
            }

            for (var i = 0; i < plan.CanceledGroups.Count; i++)
            {
                var group = plan.CanceledGroups[i];
                FireGroupCancel(group);
                CleanupCanceledGroupAsync(group).Forget();
            }
        }

        private void RegisterDrainMember(SubtreeDrain drain, SceneInstance x)
        {
            var active = false;
            if (TryGetCurrentPair(x, out var pair))
            {
                var lifecycle = pair.SceneBase.Lifecycle;
                active = lifecycle.IsActive || lifecycle.IsUnloadStarted;
            }

            if (drain.Register(x, active, x.IsEnded))
            {
                (x.Drains ??= new List<SubtreeDrain>(1)).Add(drain);
            }
        }

        /// <summary>閉じ始めに drain を作らなかった世代（祖先の閉鎖で閉じ、自分の executor が後から付いた物）の drain を今の部分木で作る。</summary>
        private SubtreeDrain EnsureDrain(SceneInstance root)
        {
            if (root.Drain is { } existing)
            {
                return existing;
            }

            var drain = new SubtreeDrain();
            var snapshot = new List<SceneInstance>(_live);
            for (var i = 0; i < snapshot.Count; i++)
            {
                var x = snapshot[i];
                if (x.IsRegistered && !x.IsEnded && IsUnder(x, root))
                {
                    RegisterDrainMember(drain, x);
                }
            }

            drain.Seal();
            root.Drain = drain;
            return drain;
        }

        /// <summary>世代が Active（Initializing）に着いた。member に持つ全部の drain へ届ける（数の確定で、外部の code の前に呼ぶ）。</summary>
        private static void NotifyDrainsActive(SceneInstance instance)
        {
            if (instance.Drains is not { } drains)
            {
                return;
            }

            for (var i = drains.Count - 1; i >= 0 && i < drains.Count; i--)
            {
                drains[i].MarkActive(instance);
            }
        }

        /// <summary>世代が終端した。member に持つ全部の drain へ届ける。</summary>
        private static void NotifyDrainsTerminal(SceneInstance instance)
        {
            if (instance.Drains is not { } drains)
            {
                return;
            }

            for (var i = drains.Count - 1; i >= 0 && i < drains.Count; i--)
            {
                drains[i].MarkTerminal(instance);
            }
        }

        // ─── 撤去の flow の (i)〜(iii) ───

        /// <summary>
        /// 撤去の flow の (i)〜(iii)。subtreeRoots の drain（部分木が Active か終端になる）を待ち、所有の無い Active な世代を
        /// cohort（呼び手が既に所有を取った世代を含む）と一緒に 1 回の 3 相で外し、別の executor が持つ世代の終端を待つ。
        /// 閉じ始めの時点でロード中だった世代は、Active に着いた時点で cohort に入る（Ready に達しない）。
        /// </summary>
        private async UniTask DrainAndRemoveAsync(
            IReadOnlyList<SceneInstance> subtreeRoots,
            List<ScenePair> cohort,
            UnloadClaim? leader,
            List<UnloadClaim> owned)
        {
            _kernelWiring?.OldPath(nameof(DrainAndRemoveAsync));
            var drains = new List<SubtreeDrain>(subtreeRoots.Count);
            for (var i = 0; i < subtreeRoots.Count; i++)
            {
                drains.Add(EnsureDrain(subtreeRoots[i]));
            }

            // (i) 部分木の全部の世代が Active か終端になるまで待つ。
            for (var i = 0; i < drains.Count; i++)
            {
                await drains[i].WhenNoLoading;
                ThrowIfClosed();
            }

            // 完了の source の継続は member の遷移の呼び出しの中で同期に走りうる。member の手順を先へ進めてから引き取る。
            KernelWiringClock.Pause();
            await UniTask.Yield();
            KernelWiringClock.Resume();
            ThrowIfClosed();

            // (ii) 所有の無い Active な世代の所有を取り、cohort と一緒に 1 回の 3 相で外す（深い方から）。
            var candidates = new List<SceneInstance>();
            for (var d = 0; d < drains.Count; d++)
            {
                var members = drains[d].Members;
                for (var i = 0; i < members.Count; i++)
                {
                    var x = (SceneInstance)members[i];
                    if (!ContainsReference(candidates, x))
                    {
                        candidates.Add(x);
                    }
                }
            }

            candidates.Sort((a, b) => DepthOf(b).CompareTo(DepthOf(a)));
            for (var i = 0; i < candidates.Count; i++)
            {
                var x = candidates[i];
                if (x.IsEnded || !TryGetCurrentPair(x, out var pair) || ContainsPair(cohort, pair))
                {
                    continue;
                }

                var lifecycle = pair.SceneBase.Lifecycle;
                if (pair.Claim != null || lifecycle.IsUnloadStarted || lifecycle.IsLoadCanceled || !lifecycle.IsActive)
                {
                    continue;
                }

                x.DecideReason(SceneEndReason.ParentRemoved);
                owned.Add(TakeClaim(pair, leader));
                cohort.Add(pair);
            }

            await RunCohortPhases(cohort);

            // (iii) 別の executor（その世代自身の撤去、取消の掃除、回収）が持つ世代の終端を待つ。
            for (var i = 0; i < drains.Count; i++)
            {
                await drains[i].WhenAllTerminal;
                ThrowIfClosed();
            }

            KernelWiringClock.Pause();
            await UniTask.Yield();
            KernelWiringClock.Resume();
            ThrowIfClosed();
        }

        /// <summary>
        /// cohort の 1 回の 3 相。各相は始めた処理を全部決着させてから次の相へ進む（兄弟の ViewOut・PreUnload が全部済むまで Unity の
        /// Scene を外さない）。片付けの code の例外は相の中で記録されて進み、実体の解放に失敗した個体だけが ReleaseFailed で終わって
        /// 次の相から外れる。相が投げるのは閉鎖（ObjectDisposedException）と、Framework の想定外の失敗だけ。
        /// </summary>
        private async UniTask RunCohortPhases(List<ScenePair> cohort)
        {
            if (cohort.Count == 0)
            {
                return;
            }

            HoldPhases(cohort);
            try
            {
                var phase = new UniTask[cohort.Count];
                for (var i = 0; i < cohort.Count; i++)
                {
                    phase[i] = PhasePreUnload(cohort[i]);
                }

                await AwaitAllSettled(phase, cohort.Count);

                var unloads = new UniTask<bool>[cohort.Count];
                for (var i = 0; i < cohort.Count; i++)
                {
                    unloads[i] = PhaseUnityUnload(cohort[i]);
                }

                var released = await UniTask.WhenAll(unloads);
                ThrowIfClosed();

                var survivors = new List<ScenePair>(cohort.Count);
                for (var i = 0; i < cohort.Count; i++)
                {
                    if (released[i])
                    {
                        survivors.Add(cohort[i]);
                    }
                }

                var after = new UniTask[survivors.Count];
                for (var i = 0; i < survivors.Count; i++)
                {
                    after[i] = PhaseAfterUnloadAndDispose(survivors[i]);
                }

                await AwaitAllSettled(after, survivors.Count);
            }
            finally
            {
                ReleasePhases(cohort);
            }
        }

        private void HoldPhases(List<ScenePair> pairs)
        {
            for (var i = 0; i < pairs.Count; i++)
            {
                var instance = pairs[i].Lifetime;
                if (instance.PhaseHolds++ == 0)
                {
                    _phaseHeld.Add(instance);
                }
            }
        }

        private void ReleasePhases(List<ScenePair> pairs)
        {
            for (var i = 0; i < pairs.Count; i++)
            {
                var instance = pairs[i].Lifetime;
                if (instance.PhaseHolds > 0 && --instance.PhaseHolds == 0)
                {
                    _phaseHeld.Remove(instance);
                }
            }

            if (!_closed)
            {
                TrySettleResults();
            }
        }

        // ─── 片付けの code の例外（記録して続ける） ───

        /// <summary>
        /// 片付けの code（Game の hook・UIView の ViewOut・Dispose の override）を走らせ、例外を Director のログに 1 回記録して続ける。
        /// 投げた片付けの残りは実行されない。撤去は止めず、その個体も兄弟・祖先・子孫も先へ進む（通常の撤去・取消の掃除・回収で同じ）。
        /// 閉鎖の後の例外は記録せずに呼び手へ返す（閉鎖として終える）。
        /// </summary>
        private async UniTask RunCleanup(SceneInstance instance, string cleanup, Func<UniTask> body)
        {
            try
            {
                await body();
            }
            catch (Exception ex) when (!_closed)
            {
                LogCleanupFailure(instance, cleanup, ex);
            }
        }

        /// <summary><see cref="RunCleanup"/> の同期版（Dispose）。</summary>
        private void RunCleanupSync(SceneInstance instance, string cleanup, Action body)
        {
            // 両方の配線が Dispose を直接渡す。資源の解放や破棄が閉鎖へ再入しても、この個体を観測する。
            var lifecycle = body.Target is SceneBase scene && scene.Lifecycle.State == SceneState.AfterUnloading
                ? scene.Lifecycle : null;
            try
            {
                body();
            }
            catch (Exception ex) when (!_closed)
            {
                LogCleanupFailure(instance, cleanup, ex);
            }

            // 閉鎖後の例外は従来どおり呼び手へ返るので、この段は閉じない。
            lifecycle?.CloseCurrentPhase();
        }

        /// <summary>SceneBase の片付けの hook の例外を受ける handler（hook の例外を記録して、正規の遷移へ進める）。</summary>
        private Action<string, Exception> CleanupHandler(ScenePair pair)
            => (hook, ex) => LogCleanupFailure(pair.Lifetime, hook, ex);

        /// <summary>締切の前の群の取消の callback を走らせる。Game の callback の例外は 1 つずつ記録し、取消と掃除は続ける。</summary>
        private void FireGroupCancel(SceneGroup group)
        {
            try
            {
                group.FireCancel();
            }
            catch (AggregateException callbackFailures) when (!_closed)
            {
                foreach (var inner in callbackFailures.InnerExceptions)
                {
                    LogCleanupFailure(group.Root, "cancel callback", inner);
                }
            }
            catch (Exception ex) when (!_closed)
            {
                LogCleanupFailure(group.Root, "cancel callback", ex);
            }
        }

        private static void LogCleanupFailure(SceneInstance instance, string cleanup, Exception ex)
            => Debug.LogError(
                $"[SceneDirector] Cleanup failure: {cleanup} of {instance.Identity} (instance {instance.Sequence}) threw; "
                + $"the rest of that cleanup is skipped and the removal continues: {ex}");

        // ─── 実体の解放の失敗（ReleaseFailed の終端） ───

        /// <summary>
        /// 実体の解放（Unity の Scene の unload、ReleaseScene）が投げた個体を ReleaseFailed で終える。組は Director の閉鎖まで辞書に
        /// 残して名前を隔離する（同じ名前の Add は拒否、この個体への Remove は部分木の結果の失敗）。Removed の通知は出さない。
        /// ログは個体ごとに 1 回。撤去の所有は外して完了させ、残りの相から外す（再試行しない。所有を別の executor へ移し直さない）。
        /// </summary>
        private void Quarantine(ScenePair pair, Exception releaseFailure)
        {
            _kernelWiring?.OldPath(nameof(Quarantine));
            ThrowIfClosed();
            var instance = pair.Lifetime;
            if (instance.IsEnded)
            {
                return;
            }

            Debug.LogException(releaseFailure);
            instance.FixReleaseFailed(releaseFailure);
            _quarantined.Add(instance);
            pair.PendingUnload = false;
            pair.ParentReclaim = false;
            var claim = pair.Claim;
            if (claim != null)
            {
                DetachClaim(claim);
            }

            try
            {
                PublishEnd(instance);
            }
            finally
            {
                claim?.Completion.TrySetResult();
            }
        }

        // ─── 部分木の撤去の結果（世代に結ぶ） ───

        /// <summary>
        /// root の部分木の結果が確定したか。root が終端し、root を祖先に持つ生きた世代が無く、root と部分木の個体を外す executor の相が
        /// 全部終わった時に確定する（個体の終端とは別の時点。相をまたぐ失敗は確定の前に集合へ入る）。
        /// </summary>
        private bool IsSubtreeResultSettled(SceneInstance root)
        {
            if (!root.IsEnded)
            {
                return false;
            }

            for (var i = 0; i < _live.Count; i++)
            {
                if (IsUnder(_live[i], root))
                {
                    return false;
                }
            }

            for (var i = 0; i < _phaseHeld.Count; i++)
            {
                var held = _phaseHeld[i];
                if (ReferenceEquals(held, root) || IsUnder(held, root))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>root 自身を含む、root の部分木で解放に失敗した全部の個体（隔離の順）。閉じ始めの前に隔離された個体も含む。</summary>
        private List<ISceneInstance> CollectSubtreeFailures(SceneInstance root)
        {
            var failed = new List<ISceneInstance>();
            for (var i = 0; i < _quarantined.Count; i++)
            {
                var candidate = _quarantined[i];
                if (ReferenceEquals(candidate, root) || IsUnder(candidate, root))
                {
                    failed.Add(candidate);
                }
            }

            return failed;
        }

        /// <summary>root の部分木で最初に解放に失敗した個体の解放の例外。無ければ null。</summary>
        private Exception? FirstSubtreeFailure(SceneInstance root)
        {
            for (var i = 0; i < _quarantined.Count; i++)
            {
                var candidate = _quarantined[i];
                if (ReferenceEquals(candidate, root) || IsUnder(candidate, root))
                {
                    return candidate.ReleaseFailure;
                }
            }

            return null;
        }

        /// <summary>終わった個体の Remove の待ち手を、部分木の結果が確定していれば決着させ、まだなら確定まで待たせる。</summary>
        private void SettleRemovalsWhenReady(SceneInstance instance)
        {
            if (instance.Removals == null || !instance.IsEnded)
            {
                return;
            }

            if (_closed || instance.End!.Value.Reason == SceneEndReason.DirectorClosed || IsSubtreeResultSettled(instance))
            {
                CompleteRemovals(instance);
                return;
            }

            if (!_unsettledResults.Contains(instance))
            {
                _unsettledResults.Add(instance);
            }
        }

        /// <summary>確定を待たせている結果のうち、確定した物の Remove を決着させる（終端の公開と相の終わりの後に呼ぶ）。</summary>
        private void TrySettleResults()
        {
            if (_unsettledResults.Count == 0)
            {
                return;
            }

            var pending = new List<SceneInstance>(_unsettledResults);
            for (var i = 0; i < pending.Count; i++)
            {
                var instance = pending[i];
                if (_closed || IsSubtreeResultSettled(instance))
                {
                    _unsettledResults.Remove(instance);
                    CompleteRemovals(instance);
                }
            }
        }

        private void CompleteRemovals(SceneInstance instance)
        {
            var removals = instance.Removals;
            instance.Removals = null;
            if (removals == null)
            {
                return;
            }

            var end = instance.End!.Value;
            if (_closed || end.Reason == SceneEndReason.DirectorClosed)
            {
                for (var i = 0; i < removals.Count; i++)
                {
                    removals[i].CompleteClosed();
                }

                return;
            }

            var failed = CollectSubtreeFailures(instance);
            if (failed.Count == 0)
            {
                for (var i = 0; i < removals.Count; i++)
                {
                    removals[i].Complete(end);
                }

                return;
            }

            var failure = new SceneReleaseFailedException(end, failed, ((SceneInstance)failed[0]).ReleaseFailure);
            for (var i = 0; i < removals.Count; i++)
            {
                removals[i].Fail(failure);
            }
        }

        // ─── 終端の待ち ───

        /// <summary>個体の終端を待つ（撤去の所有の完了や辞書からの除去ではなく、終端だけを待つ）。閉鎖なら ObjectDisposedException。</summary>
        private async UniTask AwaitTerminal(SceneInstance instance)
        {
            if (!instance.IsEnded)
            {
                await instance.WhenEnded;
            }

            ThrowIfClosed();
        }

        // ─── 小さな helper ───

        private bool TryGetCurrentPair(SceneInstance instance, out ScenePair pair)
        {
            if (_currentScenes.TryGetValue(instance.Identity, out var found) && ReferenceEquals(found.Lifetime, instance))
            {
                pair = found;
                return true;
            }

            pair = null!;
            return false;
        }

        private static bool ContainsReference(IReadOnlyList<SceneInstance> list, SceneInstance item)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], item))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsPair(List<ScenePair> list, ScenePair item)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], item))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
