#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// 見直しの形（変わった個体だけを見直す）が、毎周、全部の個体を見直す形と同じ決定を出す事の検査。
    /// 乱数の操作の列（API と段の完了。port の中からの再入を含む）を中核に流し、port へ渡った効果の列と終わりの状態を比べる。
    /// 操作の選び方は、中核の見える状態だけに依る。2 つの形が同じ決定を出す限り、同じ種からは同じ列になる。
    /// </summary>
    internal static class KernelRecheckChecks
    {
        internal const int OpsPerRun = 200;

        // 突き合わせが働くために、列の中で起きていなければならない事（起きた回数を数える）。
        internal const int EvTwoOpenSiblings = 0;
        internal const int EvDeferredRemoveFired = 1;
        internal const int EvQuarantineWithWaiter = 2;
        internal const int EvAbandonWithWaiter = 3;
        internal const int EvReentrantAdd = 4;
        internal const int EvReentrantRemove = 5;
        internal const int EvViewInDetached = 6;
        internal const int EvParentWaitsReleaseFailedChild = 7;
        internal const int EvCount = 8;
        internal static readonly string[] EventNames =
        {
            "two_open_siblings", "deferred_remove_fired", "quarantine_with_waiter", "abandon_with_waiter",
            "reentrant_add", "reentrant_remove", "viewin_detached", "parent_waits_release_failed_child",
        };

        internal sealed class Tree
        {
            internal readonly string Id;
            internal readonly KernelDefinitions Defs;
            /// <summary>Add で選ぶ名前を、種ごとにこの数へ絞る（0 なら全部）。名前の多い木で、個体どうしが出会うようにする。</summary>
            internal readonly int Focus;

            internal Tree(string id, KernelDefinitions defs, int focus)
            {
                Id = id;
                Defs = defs;
                Focus = focus;
            }
        }

        /// <summary>必須の子・要求の子・定義の持ち物の子を混ぜた 3 段の木。</summary>
        internal static Tree Mixed() => new Tree("mixed", Defs.Of(
            "R", "A:R:req", "B:R:dem", "C:R:inc", "A1:A:req", "A2:A:dem", "A3:A:inc", "B1:B:req", "B2:B:dem", "C1:C:dem", "C2:C:req",
            "S", "S1:S:dem", "S2:S1:dem", "S3:S1:req"), 0);

        /// <summary>名前が少なく、世代が重なりやすい木。</summary>
        internal static Tree Few() => new Tree("few", Defs.Of("P", "N:P:req", "C:P:dem", "K:C:req"), 0);

        private struct Rng
        {
            private ulong _s;

            internal Rng(ulong seed)
            {
                _s = seed * 0x9E3779B97F4A7C15UL + 0x1234567UL;
                if (_s == 0) _s = 1;
            }

            internal int Next(int bound)
            {
                _s ^= _s << 13;
                _s ^= _s >> 7;
                _s ^= _s << 17;
                return (int)((_s >> 11) % (ulong)bound);
            }
        }

        private sealed class Pending
        {
            internal KernelInstance Instance = null!;
            internal KernelStage Stage;
            internal bool CancelRequested;
            /// <summary>返さない段。</summary>
            internal bool Never;
        }

        internal sealed class RunResult
        {
            internal ulong Effects = 14695981039346656037UL;
            internal int EffectCount;
            internal string State = "";
            internal bool StepLimit;
            internal string? Error;
            internal readonly long[] Events = new long[EvCount];
            internal List<string>? Trace;
        }

        private sealed class Port : IKernelPort
        {
            internal SceneKernel Kernel = null!;
            internal readonly RunResult Result;
            private readonly KernelDefinitions _defs;
            private Rng _rng;
            private readonly int[] _focus;
            private readonly List<Pending> _pending = new List<Pending>();
            /// <summary>作られた個体の全部（終わった物を含む）。</summary>
            internal readonly List<KernelInstance> Seen = new List<KernelInstance>();
            private readonly List<KernelRequest> _requests = new List<KernelRequest>();
            /// <summary>Remove を呼んだ時に閉じなかった（遅らせた）個体。</summary>
            private readonly HashSet<KernelInstance> _deferred = new HashSet<KernelInstance>(ReferenceEqualityComparer.Instance);
            private int _reentryBudget;
            /// <summary>最外の API の中か（port の中からの再入では真のまま）。</summary>
            private int _depth;
            /// <summary>掃除の検査（最外の API を抜けた所でだけ見る）。</summary>
            internal Func<SceneKernel, List<KernelInstance>, string?>? CleanCheck;

            internal Port(KernelDefinitions defs, ulong seed, int focus, RunResult result)
            {
                _defs = defs;
                _rng = new Rng(seed);
                Result = result;
                int n = focus > 0 && focus < defs.Count ? focus : defs.Count;
                _focus = new int[n];
                for (int i = 0; i < n; i++) _focus[i] = n == defs.Count ? i : _rng.Next(defs.Count);
            }

            private void Hash(int value)
            {
                unchecked
                {
                    Result.Effects = (Result.Effects ^ (uint)value) * 1099511628211UL;
                }
            }

            // ── port ────────────────────────────────────────────────

            public void StartStage(KernelInstance instance, KernelStage stage)
            {
                Note("start", instance, (int)stage);
                Hash(-3);
                Hash(instance.Id);
                Hash((int)stage);
                if (stage == KernelStage.ViewOut && instance.ViewInDetached) Result.Events[EvViewInDetached]++;
                int roll = _rng.Next(100);
                if (roll < 55 || stage == KernelStage.ScopeCreate)
                {
                    // 開始の中で返す。
                    Kernel.Complete(instance, stage, PickResult(instance, stage, false));
                    return;
                }

                _pending.Add(new Pending { Instance = instance, Stage = stage, Never = roll >= 97 });
            }

            public void RequestCancel(KernelInstance instance, KernelStage stage)
            {
                Note("cancel", instance, (int)stage);
                Hash(-4);
                Hash(instance.Id);
                Hash((int)stage);
                foreach (Pending p in _pending)
                {
                    if (p.Instance == instance && p.Stage == stage) p.CancelRequested = true;
                }
            }

            /// <summary>この列の規模では、1 回の pump の上限に達しない（達したら、規則の組が回り続けている）。</summary>
            public void ContinueLater()
            {
                Result.StepLimit = true;
                Result.Error ??= "L2 1 回の pump の規則の適用が上限に達した";
            }

            public void Receive(in KernelEffect effect)
            {
                KernelInstance m = effect.Instance;
                Note(effect.Kind.ToString(), m, (int)effect.Stage * 1000 + (int)effect.State * 10 + (int)effect.CloseReason);
                Result.EffectCount++;
                Hash((int)effect.Kind);
                Hash(effect.InstanceId);
                Hash((int)effect.Stage);
                Hash((int)effect.State);
                Hash((int)effect.CloseReason);
                Hash((int)effect.EndReason);
                Hash(effect.ClosureRootId);
                if (effect.Request != null)
                {
                    KernelRequestOutcome o = effect.Request.Outcome;
                    Hash((int)o.Kind * 64 + (int)o.Reason * 4 + (o.ReleaseFailed ? 1 : 0) + (o.Abandoned ? 2 : 0));
                }

                if (effect.Removal != null)
                {
                    KernelRemovalOutcome o = effect.Removal.Outcome;
                    Hash((int)o.End * 8 + (effect.Removal.IsSettled ? 1 : 0) + (o.SubtreeReleaseFailed ? 2 : 0) + (o.Abandoned ? 4 : 0));
                }

                switch (effect.Kind)
                {
                    case KernelEffectKind.InstanceCreated:
                        Seen.Add(m);
                        if (m.Parent != null && !m.IsClosed)
                        {
                            foreach (KernelInstance x in m.Parent.Children)
                            {
                                if (x != m && x.Name == m.Name && !x.IsClosed)
                                {
                                    Result.Events[EvTwoOpenSiblings]++;
                                    break;
                                }
                            }
                        }

                        break;
                    case KernelEffectKind.RequestAccepted:
                        if (effect.Request != null) _requests.Add(effect.Request);
                        break;
                    case KernelEffectKind.InstanceClosed:
                        if (effect.CloseReason == KernelCloseReason.Removed && _deferred.Remove(m)) Result.Events[EvDeferredRemoveFired]++;
                        break;
                    case KernelEffectKind.NameQuarantined:
                        if (WaiterInLine(m, false)) Result.Events[EvQuarantineWithWaiter]++;
                        if (m.Parent != null && !m.Parent.IsEnded && m.Parent.IsClosed) Result.Events[EvParentWaitsReleaseFailedChild]++;
                        break;
                    case KernelEffectKind.InstanceAbandoned:
                        if (WaiterInLine(m, true)) Result.Events[EvAbandonWithWaiter]++;
                        break;
                }

                if (_reentryBudget > 0 && !Kernel.IsDisposed && _rng.Next(100) < 9)
                {
                    _reentryBudget--;
                    Reenter();
                }
            }

            /// <summary>同じ名前の列に、まだ枠を取っていない閉じていない個体が居るか（behindOnly なら m より後ろだけ）。</summary>
            private bool WaiterInLine(KernelInstance m, bool behindOnly)
            {
                bool passed = !behindOnly;
                foreach (KernelInstance x in Kernel.Slots.Generations(m.Name))
                {
                    if (x == m)
                    {
                        passed = true;
                        continue;
                    }

                    if (passed && !x.IsClosed && !x.IsEnded && x.Depth == KernelStageTable.Slot) return true;
                }

                return false;
            }

            private KernelStageResult PickResult(KernelInstance instance, KernelStage stage, bool cancelRequested)
            {
                int roll = _rng.Next(100);
                switch (stage)
                {
                    case KernelStage.PreLoad:
                        if (cancelRequested && roll < 70) return KernelStageResult.Canceled;
                        return roll < 88 ? KernelStageResult.Succeeded : KernelStageResult.Failed;
                    case KernelStage.Logic:
                        if (Kernel.IsClosed(instance)) return roll < 80 ? KernelStageResult.Interrupted : KernelStageResult.Failed;
                        return roll < 90 ? KernelStageResult.Succeeded : KernelStageResult.Failed;
                    case KernelStage.PhysicalUnload:
                    case KernelStage.ScopeRelease:
                        return roll < 92 ? KernelStageResult.Succeeded : KernelStageResult.ReleaseFailed;
                    default:
                        if (stage == KernelStage.PhysicalLoad && roll >= 96) return KernelStageResult.FailedAfterAcquire;
                        return roll < 92 ? KernelStageResult.Succeeded : KernelStageResult.Failed;
                }
            }

            // ── 操作 ────────────────────────────────────────────────

            private void Reenter()
            {
                // 待たせてある段を、別の個体の通知の中から返す事も在る（同じ pump の中で、待ち手が候補へ戻る道）。
                int roll = _rng.Next(100);
                if (roll < 22 && DoComplete()) return;
                roll = _rng.Next(100);
                if (roll < 30) DoAdd(true);
                else if (roll < 42) DoAddChild(true);
                else if (roll < 77) DoRemove(true);
                else if (roll < 87) DoWithdraw();
                else if (roll < 98) DoAbandon();
                else Call(() => Kernel.Dispose());
            }

            /// <summary>外からの 1 操作。</summary>
            internal void Operate()
            {
                _reentryBudget = 3;
                int roll = _rng.Next(100);
                if (roll < 42 && DoComplete()) return;
                roll = _rng.Next(100);
                if (roll < 40) DoAdd(false);
                else if (roll < 52) DoAddChild(false);
                else if (roll < 86) DoRemove(false);
                else if (roll < 95) DoWithdraw();
                else DoAbandon();
            }

            /// <summary>残っている段（返さない段を除く）を全部成功で返す。返した数。</summary>
            internal int Drain()
            {
                int done = 0;
                for (int guard = 0; guard < 4000; guard++)
                {
                    int at = _pending.FindIndex(p => !p.Never);
                    if (at < 0 || Kernel.IsDisposed || Result.StepLimit) break;
                    Pending p = _pending[at];
                    _pending.RemoveAt(at);
                    _reentryBudget = 0;
                    Call(() => Kernel.Complete(p.Instance, p.Stage, KernelStageResult.Succeeded));
                    done++;
                }

                return done;
            }

            /// <summary>
            /// API を呼ぶ。最外の呼び出しを抜けた所でだけ、候補と足した欄が残っていない事を見る（再入の API から戻った時点では、外側の
            /// pump がまだ処理していない候補が残っているのが正しい）。
            /// </summary>
            private void Call(Action api)
            {
                if (Result.StepLimit) return;
                _depth++;
                try
                {
                    api();
                }
                finally
                {
                    _depth--;
                }

                if (_depth == 0 && CleanCheck != null) Result.Error ??= CleanCheck(Kernel, Seen);
            }

            private void DoAdd(bool reentrant)
            {
                int name = _focus[_rng.Next(_focus.Length)];
                Hash(-10);
                Hash(name);
                Call(() =>
                {
                    if (Kernel.Add(name).Accepted && reentrant) Result.Events[EvReentrantAdd]++;
                });
            }

            private void DoAddChild(bool reentrant)
            {
                KernelInstance? parent = PickLive();
                if (parent == null) return;
                var children = new List<int>();
                for (int n = 0; n < _defs.Count; n++)
                {
                    if (_defs.ParentOf(n) == parent.Name) children.Add(n);
                }

                if (children.Count == 0) return;
                int name = children[_rng.Next(children.Count)];
                Hash(-11);
                Hash(parent.Id);
                Hash(name);
                Call(() =>
                {
                    if (Kernel.AddChild(parent, name).Accepted && reentrant) Result.Events[EvReentrantAdd]++;
                });
            }

            private void DoRemove(bool reentrant)
            {
                // 10 回に 1 回は、終わった個体も相手にする。
                KernelInstance? m = Seen.Count > 0 && _rng.Next(10) == 0 ? Seen[_rng.Next(Seen.Count)] : PickLive();
                if (m == null) return;
                Hash(-12);
                Hash(m.Id);
                Call(() =>
                {
                    bool open = !m.IsClosed && !m.IsEnded;
                    Kernel.Remove(m);
                    if (reentrant) Result.Events[EvReentrantRemove]++;
                    if (open && !m.IsClosed && !m.IsEnded && m.RemoveDeferred) _deferred.Add(m);
                });
            }

            private void DoWithdraw()
            {
                _requests.RemoveAll(r => r.IsSettled);
                if (_requests.Count == 0) return;
                KernelRequest request = _requests[_rng.Next(_requests.Count)];
                Hash(-13);
                Hash(request.InstanceId);
                Call(() => Kernel.Withdraw(request));
            }

            private void DoAbandon()
            {
                KernelInstance? m = PickLive();
                if (m == null) return;
                Hash(-14);
                Hash(m.Id);
                Call(() => Kernel.Abandon(m));
            }

            private bool DoComplete()
            {
                var ready = new List<int>();
                for (int i = 0; i < _pending.Count; i++)
                {
                    if (!_pending[i].Never) ready.Add(i);
                }

                if (ready.Count == 0) return false;
                int at = ready[_rng.Next(ready.Count)];
                Pending p = _pending[at];
                _pending.RemoveAt(at);
                KernelStageResult result = PickResult(p.Instance, p.Stage, p.CancelRequested);
                Hash(-15);
                Hash(p.Instance.Id);
                Hash((int)p.Stage);
                Hash((int)result);
                Call(() => Kernel.Complete(p.Instance, p.Stage, result));
                return true;
            }

            private KernelInstance? PickLive()
            {
                IReadOnlyList<KernelInstance> live = Kernel.Instances;
                return live.Count == 0 ? null : live[_rng.Next(live.Count)];
            }

            private void Note(string what, KernelInstance m, int detail)
            {
                Result.Trace?.Add(what + " " + KernelSnapshot.Label(_defs, m) + " " + detail);
            }
        }

        /// <summary>1 本の列を流す。rescanAll は、毎周、全部の個体を見直す向き。</summary>
        internal static RunResult Run(Tree tree, int seed, bool backward, bool rescanAll, bool trace = false, bool clean = false)
        {
            var result = new RunResult { Trace = trace ? new List<string>() : null };
            var port = new Port(tree.Defs, (ulong)seed, tree.Focus, result);
            port.Kernel = new SceneKernel(tree.Defs, port, backward, rescanAll);
            if (clean) port.CleanCheck = LeftOver;
            try
            {
                for (int i = 0; i < OpsPerRun && !result.StepLimit; i++) port.Operate();
                port.Drain();
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                result.Error ??= "例外: " + ex.GetType().Name + ": " + ex.Message;
            }

            var ended = new List<KernelInstance>();
            foreach (KernelInstance x in port.Seen)
            {
                if (x.IsEnded) ended.Add(x);
            }

            result.State = KernelSnapshot.Take(port.Kernel, ended).Text;
            return result;
        }

        /// <summary>
        /// 最外の API を抜けた時に、候補・待ち手・控えが空で、個体に足した欄（Recheck*）が既定値である事。残っていれば、その説明。
        /// 個体は、中核の一覧でなく、作られた全部（終わった物を含む）を見る: 途中で Dispose されると、一覧は先に空になる。
        /// </summary>
        internal static string? LeftOver(SceneKernel kernel, List<KernelInstance> seen)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (FieldInfo f in typeof(KernelInstance).GetFields(flags))
            {
                if (!f.Name.StartsWith("Recheck", StringComparison.Ordinal)) continue;
                foreach (KernelInstance x in seen)
                {
                    object? v = f.GetValue(x);
                    if (v != null && !(v is bool b && !b)) return "pump の外で、個体 " + x.Id + " の " + f.Name + " が既定値でない";
                }
            }

            foreach (FieldInfo holder in typeof(SceneKernel).GetFields(flags))
            {
                object? o = holder.GetValue(kernel);
                if (o is IList direct && !(o is Array) && holder.Name == "_closingCandidates" && direct.Count > 0) return "pump の外で、" + holder.Name + " が空でない";
                if (o == null || (holder.Name != "_recheck" && holder.Name != "_mates")) continue;
                foreach (FieldInfo f in o.GetType().GetFields(flags))
                {
                    object? v = f.GetValue(o);
                    if (v is IList list && list.Count > 0) return "pump の外で、" + holder.Name + "." + f.Name + " が空でない";
                    if (f.Name == "_active" && v is bool active && active) return "pump の外で、" + holder.Name + " が pump の中のまま";
                    // 並びでない欄も、生成の時に決まる物（readonly）を除いて既定値である事（探索の鍵と費用の検査は、全部の欄を見る）。
                    if (!f.IsInitOnly && !(v is IList) && v != null && !v.Equals(f.FieldType.IsValueType ? Activator.CreateInstance(f.FieldType) : null))
                    {
                        return "pump の外で、" + holder.Name + "." + f.Name + " が既定値でない";
                    }
                }
            }

            return null;
        }

        internal static ulong HashText(string text)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in text)
            {
                h = unchecked((h ^ c) * 1099511628211UL);
            }

            return h;
        }

        /// <summary>
        /// 2 つの向き（変わった個体だけ・毎周全員）で同じ列を流し、効果の列と終わりの状態を比べる。違えば、最初の差の説明。
        /// events には、列の中で起きた事の回数を足す。
        /// </summary>
        internal static string? Diff(Tree tree, int seed, bool backward, long[] events)
        {
            RunResult a = Run(tree, seed, backward, false);
            RunResult b = Run(tree, seed, backward, true);
            for (int i = 0; i < EvCount; i++) events[i] += a.Events[i];
            if (a.Error != null || b.Error != null) return Where(tree, seed, backward) + " " + (a.Error ?? b.Error);
            if (a.Effects == b.Effects && a.EffectCount == b.EffectCount && a.State == b.State) return null;
            a = Run(tree, seed, backward, false, true);
            b = Run(tree, seed, backward, true, true);
            int n = Math.Min(a.Trace!.Count, b.Trace!.Count);
            int at = 0;
            while (at < n && a.Trace[at] == b.Trace[at]) at++;
            var text = new StringBuilder(Where(tree, seed, backward));
            if (at < n || a.Trace.Count != b.Trace.Count)
            {
                text.Append(" 効果の列が " + (at + 1) + " 件目で違う: 変わった個体だけ=[" + (at < a.Trace.Count ? a.Trace[at] : "無し")
                            + "] 毎周全員=[" + (at < b.Trace.Count ? b.Trace[at] : "無し") + "]");
            }
            else
            {
                text.Append(" 効果の列は同じで、終わりの状態が違う");
            }

            return text.ToString();
        }

        internal static string Where(Tree tree, int seed, bool backward)
            => "tree=" + tree.Id + " seed=" + seed + " dir=" + (backward ? "backward" : "forward");

        // ── 検査 ────────────────────────────────────────────────

        private const int Seeds = 200;
        /// <summary>L1（1 つの親と 255 の子）の撤去で、個体を見た回数の上限。毎周全員を見直す形の 1,421,458 の 10%。</summary>
        private const long LooksLimit = 142_000;

        internal static List<(string Id, Func<(string? Error, string Stats)> Run)> All()
            => new List<(string, Func<(string?, string)>)>
            {
                ("recheck:diff", CheckDiff),
                ("recheck:clean", CheckClean),
                ("recheck:looks", CheckLooks),
            };

        private static Tree[] Trees() => new[] { Mixed(), Few() };

        /// <summary>2 つの見直し方で、効果の列と終わりの状態が同じ。列の中で、突き合わせに要る 8 つの事が全部起きている。</summary>
        private static (string? Error, string Stats) CheckDiff()
        {
            var events = new long[EvCount];
            int failures = 0;
            string? first = null;
            foreach (Tree tree in Trees())
            {
                for (int seed = 0; seed < Seeds; seed++)
                {
                    for (int dir = 0; dir < 2; dir++)
                    {
                        string? why = Diff(tree, seed, dir == 1, events);
                        if (why == null) continue;
                        failures++;
                        first ??= why;
                    }
                }
            }

            var stats = new StringBuilder("runs=" + Trees().Length * Seeds * 2 + " differing=" + failures);
            string? missing = null;
            for (int i = 0; i < EvCount; i++)
            {
                stats.Append(' ').Append(EventNames[i]).Append('=').Append(events[i]);
                if (events[i] == 0) missing ??= "列の中で 1 回も起きていない（突き合わせが成立しない）: " + EventNames[i];
            }

            return (first ?? missing, stats.ToString());
        }

        /// <summary>最外の API を抜けるたびに、候補・待ち手・控えが空で、足した欄が既定値。</summary>
        private static (string? Error, string Stats) CheckClean()
        {
            int failures = 0;
            string? first = null;
            foreach (Tree tree in Trees())
            {
                for (int seed = 0; seed < Seeds; seed++)
                {
                    for (int dir = 0; dir < 2; dir++)
                    {
                        RunResult r = Run(tree, seed, dir == 1, false, false, true);
                        if (r.Error == null) continue;
                        failures++;
                        first ??= Where(tree, seed, dir == 1) + " " + r.Error;
                    }
                }
            }

            return (first, "runs=" + Trees().Length * Seeds * 2 + " dirty=" + failures);
        }

        private sealed class SyncPort : IKernelPort
        {
            internal SceneKernel Kernel = null!;

            public void StartStage(KernelInstance instance, KernelStage stage) => Kernel.Complete(instance, stage, KernelStageResult.Succeeded);

            public void RequestCancel(KernelInstance instance, KernelStage stage)
            {
            }

            public void Receive(in KernelEffect effect)
            {
            }

            public void ContinueLater() => throw new InvalidOperationException("L2 上限の規模の内で、続きを頼まれた");
        }

        /// <summary>L1 の 256 個体の撤去で、個体を見た回数が上限以下（後から遅くなった時に落とす）。</summary>
        private static (string? Error, string Stats) CheckLooks()
        {
            const int count = 256;
            var names = new string[count];
            names[0] = "N0";
            for (int i = 1; i < count; i++) names[i] = "N" + i + ":N0:dem";
            KernelDefinitions defs = Defs.Of(names);
            var port = new SyncPort();
            var kernel = new SceneKernel(defs, port);
            port.Kernel = kernel;
            for (int i = 0; i < count; i++) kernel.Add(i);
            KernelInstance root = kernel.Instances[0];
            int alive = kernel.Instances.Count;
            long before = KernelScanProbe.Count;
            kernel.Remove(root);
            long looks = KernelScanProbe.Count - before;
            string stats = "instances=" + alive + " looks=" + looks + " limit=" + LooksLimit;
            if (alive != count || kernel.Instances.Count != 0) return ("256 個体の撤去が 1 回の呼び出しで終わらない: 前=" + alive + " 後=" + kernel.Instances.Count, stats);
            return (looks <= LooksLimit ? null : "個体を見た回数が上限を超えた", stats);
        }
    }
}
