#nullable enable

using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    internal enum EvKind : byte
    {
        Add,
        AddChild,
        Remove,
        Withdraw,
        Dispose,
        Complete,
        Abandon,
        /// <summary>走っている段を、もう完了しない事にする（中核は呼ばない。port だけが知る）。</summary>
        Hang,
    }

    /// <summary>探索の 1 歩（外からの入力）。個体は（名前, 世代）で指す（見る順を変えた中核でも同じ個体を指すため）。</summary>
    internal readonly struct Ev
    {
        internal readonly EvKind Kind;
        internal readonly int Instance;
        internal readonly int Name;
        internal readonly KernelStage Stage;
        internal readonly KernelStageResult Result;
        internal readonly Decision[]? Decisions;

        internal Ev(EvKind kind, int instance, int name, KernelStage stage, KernelStageResult result, Decision[]? decisions)
        {
            Kind = kind;
            Instance = instance;
            Name = name;
            Stage = stage;
            Result = result;
            Decisions = decisions;
        }

        internal Ev WithDecisions(Decision[]? d) => new Ev(Kind, Instance, Name, Stage, Result, d);

        internal string Describe(KernelDefinitions defs)
        {
            string Inst(int canon) => defs.NameOf(canon / 1000) + "#" + canon % 1000;
            string s = Kind switch
            {
                EvKind.Add => "Add(" + defs.NameOf(Name) + ")",
                EvKind.AddChild => "AddChild(" + Inst(Instance) + ", " + defs.NameOf(Name) + ")",
                EvKind.Remove => "Remove(" + Inst(Instance) + ")",
                EvKind.Withdraw => "Withdraw(" + Inst(Instance) + ")",
                EvKind.Dispose => "Dispose",
                EvKind.Abandon => "Abandon(" + Inst(Instance) + ")",
                EvKind.Hang => Inst(Instance) + ":" + Stage + " が戻らなくなる",
                _ => Inst(Instance) + ":" + Stage + "." + Result,
            };
            if (Decisions != null)
            {
                foreach (Decision d in Decisions)
                {
                    if (d.Choice == Choice.Default) continue;
                    s += " [" + Inst(d.Instance) + " " + d.Point + "/" + d.Sub + " → " + d.Choice
                         + (d.Choice == Choice.AddName ? "(" + defs.NameOf(d.Arg) + ")" : "") + "]";
                }
            }

            return s;
        }
    }

    internal sealed class ExploreResult
    {
        internal string Status = "PASS";
        internal int States;
        internal long Transitions;
        /// <summary>C1（個体を見る順を変えた 2 つの中核の比較）を実際に当てた遷移の数。</summary>
        internal long C1Compared;
        internal long Prunes;
        /// <summary>
        /// 遷移ごとの、根からその遷移までの効果の列の hash の和（順に依らない）。中核を直す前と後で、出る効果の種類・順・値が
        /// 同じかを比べるためだけに出す。
        /// </summary>
        internal ulong Effects;
        internal ulong Cycles;
        internal long Quiescent;
        internal double Seconds;
        internal Goal Reached;
        internal string? Violation;
        internal List<string>? Trace;
    }

    /// <summary>
    /// 状態の全探索。状態は入力の列の再生で作る（中核を複製しない）。重複を除く鍵は、中核と偽の port の
    /// object の全部の field を reflection で決まった順に辿って作る（欄を選んで書かない）。除くのは README の
    /// 一覧の 2 つ（SceneLifecycleManager は State だけを写す、出力だけに使う記録）だけ。
    /// </summary>
    internal static class KernelExplorer
    {
        internal const int MaxStates = 60_000_000;

        // ── 鍵 ───────────────────────────────────────────────────────

        /// <summary>出力だけに使う記録（鍵に入れない）。名指しの一覧で、README に同じ物を書く。</summary>
        internal static readonly HashSet<string> ExcludedOutputFields = new HashSet<string>
        {
            "PortInstance.History",
            "PortInstance.StartedStages",
            "PortInstance.States",
            "PortInstance.AllRequests",
            "PortInstance.AllRemovals",
            "PortInstance.SlotTakenAt",
            "PortInstance.EndedAt",
            "PortInstance.AbandonedAt",
            "FakeKernelPort.Violations",
            "FakeKernelPort.Rows",
            "FakeKernelPort.Goals",
            "FakeKernelPort.EffectsHash",
            "FakeKernelPort.CyclesHash",
            "FakeKernelPort.Sequence",
            "FakeKernelPort.EffectCount",
            "FakeKernelPort.ReactionAbandonWritten",
            // 変種の行の記号の記録の受け手（K1b）。出力だけに使い、規則の判定に使わない。
            "KernelContractVariant.RowRecorder",
        };

        /// <summary>検査の側の誤りを入れる口（判定 C の P37 が一時に名前を足す）。通常は空。</summary>
        internal static readonly HashSet<string> ExtraExcludedFields = new HashSet<string>();

        private static readonly ConcurrentDictionary<Type, FieldInfo[]> FieldCache = new ConcurrentDictionary<Type, FieldInfo[]>();

        private static FieldInfo[] FieldsOf(Type t)
        {
            return FieldCache.GetOrAdd(t, type =>
            {
                var list = new List<FieldInfo>();
                for (Type? k = type; k != null && k != typeof(object) && k != typeof(ValueType); k = k.BaseType)
                {
                    list.AddRange(k.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                                              | BindingFlags.DeclaredOnly));
                }

                return list.OrderBy(f => f.DeclaringType!.FullName, StringComparer.Ordinal)
                    .ThenBy(f => f.MetadataToken).ToArray();
            });
        }

        private static string FieldId(FieldInfo f) => f.DeclaringType!.Name + "." + f.Name;

        internal sealed class KeyWriter
        {
            internal ulong H1 = 14695981039346656037UL;
            internal ulong H2 = 0x9E3779B97F4A7C15UL;
            private readonly Dictionary<object, int> _seen = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
            internal readonly HashSet<string>? Fields;

            internal KeyWriter(bool recordFields)
            {
                Fields = recordFields ? new HashSet<string>() : null;
            }

            [ThreadStatic]
            private static KeyWriter? _cached;

            /// <summary>field を記録しない鍵の writer を、thread ごとに使い回す。</summary>
            internal static KeyWriter Rent()
            {
                KeyWriter w = _cached ??= new KeyWriter(false);
                w._cached_reset();
                return w;
            }

            private void _cached_reset()
            {
                H1 = 14695981039346656037UL;
                H2 = 0x9E3779B97F4A7C15UL;
                _seen.Clear();
            }

            internal void Add(long v)
            {
                H1 = (H1 ^ (ulong)v) * 1099511628211UL;
                ulong z = H2 + (ulong)v + 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                H2 = z ^ (z >> 31);
            }

            internal void Walk(object? o)
            {
                if (o == null)
                {
                    Add(0);
                    return;
                }

                Type t = o.GetType();
                if (IsPlainObject(t))
                {
                    // 下の分岐のどれにも当たらない object の近道（同じ値を同じ順で渡す）。
                    if (!t.IsValueType)
                    {
                        if (_seen.TryGetValue(o, out int seenIndex))
                        {
                            Add(6);
                            Add(seenIndex);
                            return;
                        }

                        _seen[o] = _seen.Count;
                    }

                    WalkObject(o, t);
                    return;
                }

                if (t.IsEnum)
                {
                    Add(1);
                    Add(Convert.ToInt64(o));
                    return;
                }

                if (t.IsPrimitive)
                {
                    Add(1);
                    Add(o is bool b ? (b ? 1 : 0) : o is ulong u ? (long)u : Convert.ToInt64(o));
                    return;
                }

                if (o is string s)
                {
                    Add(2);
                    Add(s.Length);
                    foreach (char c in s) Add(c);
                    return;
                }

                if (!t.IsValueType)
                {
                    if (_seen.TryGetValue(o, out int idx))
                    {
                        Add(6);
                        Add(idx);
                        return;
                    }

                    _seen[o] = _seen.Count;
                }

                if (o is SceneLifecycleManager lifecycle)
                {
                    // 計測の値（Stopwatch・経過時間）を入れず、その時の State だけを写す。
                    Add(3);
                    Add((long)lifecycle.State);
                    return;
                }

                if (o is int[] ia)
                {
                    Add(4);
                    Add(ia.Length);
                    foreach (int e in ia)
                    {
                        Add(1);
                        Add(e);
                    }

                    return;
                }

                if (o is bool[] ba)
                {
                    Add(4);
                    Add(ba.Length);
                    foreach (bool e in ba)
                    {
                        Add(1);
                        Add(e ? 1 : 0);
                    }

                    return;
                }

                if (o is List<int> il)
                {
                    Add(5);
                    Add(il.Count);
                    foreach (int e in il)
                    {
                        Add(1);
                        Add(e);
                    }

                    return;
                }

                if (t.IsArray)
                {
                    var a = (Array)o;
                    Add(4);
                    Add(a.Length);
                    foreach (object? e in a) Walk(e);
                    return;
                }

                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
                {
                    var l = (IList)o;
                    Add(5);
                    Add(l.Count);
                    foreach (object? e in l) Walk(e);
                    return;
                }

                if (o is Delegate || (o is IEnumerable && !(o is IList)) || t.Namespace?.StartsWith("System") == true && !t.IsValueType)
                {
                    throw new NotSupportedException("鍵が辿れない型: " + t.FullName);
                }

                WalkObject(o, t);
            }

            private void WalkObject(object o, Type t)
            {
                Add(7);
                Add(t.MetadataToken);
                if (Fields != null)
                {
                    foreach (FieldInfo f in FieldsOf(t))
                    {
                        string id = FieldId(f);
                        if (ExcludedOutputFields.Contains(id) || ExtraExcludedFields.Contains(id)) continue;
                        Fields.Add(id);
                        Walk(f.GetValue(o));
                    }

                    return;
                }

                if (ImmutableTypes.Contains(t))
                {
                    // 生成の後に変わらない object（シナリオの宣言）は、辿った結果を 1 回だけ作って使い回す。
                    (ulong a, ulong b) = ImmutableHash.GetValue(o, x =>
                    {
                        var w = new KeyWriter(false);
                        w.WalkFields(x, x.GetType());
                        return new Box(w.H1, w.H2);
                    }).Value;
                    Add((long)a);
                    Add((long)b);
                    return;
                }

                WalkFields(o, t);
            }

            internal void WalkFields(object o, Type t) => AccessorOf(t)(o, this);
        }

        private sealed class Box
        {
            internal readonly (ulong, ulong) Value;

            internal Box(ulong a, ulong b)
            {
                Value = (a, b);
            }
        }

        /// <summary>生成の後に変わらない型（全部の field が readonly で、中の配列も書き換えない）。</summary>
        private static readonly HashSet<Type> ImmutableTypes = new HashSet<Type>
        {
            typeof(ScenarioSpec), typeof(KernelDefinitions), typeof(HazardSpec),
        };

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Box> ImmutableHash =
            new System.Runtime.CompilerServices.ConditionalWeakTable<object, Box>();

        private static readonly ConcurrentDictionary<Type, bool> PlainObjects = new ConcurrentDictionary<Type, bool>();

        /// <summary>Walk の特別な分岐（enum・primitive・string・SceneLifecycleManager・配列・List・辿れない型）に当たらない型。</summary>
        private static bool IsPlainObject(Type t)
            => PlainObjects.GetOrAdd(t, type => !type.IsEnum && !type.IsPrimitive && type != typeof(string)
                && type != typeof(SceneLifecycleManager) && !type.IsArray
                && !(type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                && !typeof(Delegate).IsAssignableFrom(type) && !(typeof(IEnumerable).IsAssignableFrom(type) && !typeof(IList).IsAssignableFrom(type))
                && !(type.Namespace?.StartsWith("System") == true && !type.IsValueType));

        private static readonly ConcurrentDictionary<Type, Action<object, KeyWriter>> Accessors =
            new ConcurrentDictionary<Type, Action<object, KeyWriter>>();

        /// <summary>
        /// 型ごとに、鍵へ入れる field を決まった順に読む delegate を compile する（reflection の GetValue と同じ値を、
        /// 同じ順で KeyWriter に渡す。除く field の一覧も同じ）。
        /// </summary>
        private static Action<object, KeyWriter> AccessorOf(Type t)
        {
            return Accessors.GetOrAdd(t, type =>
            {
                var obj = System.Linq.Expressions.Expression.Parameter(typeof(object), "o");
                var w = System.Linq.Expressions.Expression.Parameter(typeof(KeyWriter), "w");
                var typed = System.Linq.Expressions.Expression.Variable(type, "x");
                var body = new List<System.Linq.Expressions.Expression>
                {
                    System.Linq.Expressions.Expression.Assign(typed, System.Linq.Expressions.Expression.Convert(obj, type)),
                };
                MethodInfo add = typeof(KeyWriter).GetMethod(nameof(KeyWriter.Add), BindingFlags.Instance | BindingFlags.NonPublic)!;
                MethodInfo walk = typeof(KeyWriter).GetMethod(nameof(KeyWriter.Walk), BindingFlags.Instance | BindingFlags.NonPublic)!;
                foreach (FieldInfo f in FieldsOf(type))
                {
                    string id = FieldId(f);
                    if (ExcludedOutputFields.Contains(id) || ExtraExcludedFields.Contains(id)) continue;
                    var value = System.Linq.Expressions.Expression.Field(typed, f);
                    Type ft = f.FieldType;
                    Type core = ft.IsEnum ? Enum.GetUnderlyingType(ft) : ft;
                    if (core.IsPrimitive && core != typeof(ulong) && core != typeof(float) && core != typeof(double))
                    {
                        System.Linq.Expressions.Expression v = ft.IsEnum
                            ? System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Convert(value, core), typeof(long))
                            : core == typeof(bool)
                                ? (System.Linq.Expressions.Expression)System.Linq.Expressions.Expression.Condition(value,
                                    System.Linq.Expressions.Expression.Constant(1L), System.Linq.Expressions.Expression.Constant(0L))
                                : System.Linq.Expressions.Expression.Convert(value, typeof(long));
                        body.Add(System.Linq.Expressions.Expression.Call(w, add, System.Linq.Expressions.Expression.Constant(1L)));
                        body.Add(System.Linq.Expressions.Expression.Call(w, add, v));
                    }
                    else
                    {
                        body.Add(System.Linq.Expressions.Expression.Call(w, walk,
                            System.Linq.Expressions.Expression.Convert(value, typeof(object))));
                    }
                }

                var block = System.Linq.Expressions.Expression.Block(new[] { typed }, body);
                return System.Linq.Expressions.Expression.Lambda<Action<object, KeyWriter>>(block, obj, w).Compile();
            });
        }

        /// <summary>中核と偽の port（中核の port の field から辿る）の鍵。</summary>
        internal static (ulong, ulong) KeyOf(SceneKernel kernel, HashSet<string>? fieldsOut = null)
        {
            KeyWriter w = fieldsOut != null ? new KeyWriter(true) : KeyWriter.Rent();
            w.Walk(kernel);
            if (fieldsOut != null)
            {
                foreach (string f in w.Fields!) fieldsOut.Add(f);
            }

            return (w.H1, w.H2);
        }

        // ── 再生 ─────────────────────────────────────────────────────

        /// <summary>backward が null なら、見る順の生成引数を渡さずに中核の既定で作る（契約の例が既定の取り違えを見る）。</summary>
        internal static (SceneKernel, FakeKernelPort) NewPair(ScenarioSpec spec, bool? backward)
        {
            var port = new FakeKernelPort(spec);
            if (spec.Today) port.Rows = new OneStarMaker.Tests.SceneSystem.KernelComparison.RowRecorder();
            SceneKernel kernel = spec.Today
                ? new SceneKernel(spec.Definitions, port, backward ?? false, OneStarMaker.Tests.SceneSystem.KernelComparison.Variants.Today(null, port.Rows))
                : backward.HasValue
                    ? new SceneKernel(spec.Definitions, port, backward.Value)
                    : new SceneKernel(spec.Definitions, port);
            port.Kernel = kernel;
            return (kernel, port);
        }

        /// <summary>1 歩を当てる。出せない歩なら false。</summary>
        internal static bool Apply(FakeKernelPort port, in Ev ev) => Apply(port, ev, out _);

        /// <summary>reacted: この歩で port の受け手が同期に API を出した（C1 を比べない歩）。</summary>
        internal static bool Apply(FakeKernelPort port, in Ev ev, out bool reacted)
        {
            reacted = false;
            port.Decisions.Clear();
            if (ev.Decisions != null) port.Decisions.AddRange(ev.Decisions);
            port.Encountered.Clear();
            port.ReactionFired = false;
            KernelStage stage = ev.Stage;
            PortInstance? x = ev.Kind == EvKind.Add || ev.Kind == EvKind.Dispose ? null : port.FindCanon(ev.Instance);
#if OSM_KERNEL_DECISION_PROBE
            ulong outerCycles = KernelDecisionProbe.Hash;
            KernelDecisionProbe.Hash = port.CyclesHash;
            KernelDecisionProbe.Write(100 + (int)ev.Kind, ev.Name, ev.Instance, (int)ev.Stage, (int)ev.Result);
#endif
            try
            {
                switch (ev.Kind)
                {
                    case EvKind.Add:
                        port.DoAdd(ev.Name);
                        break;
                    case EvKind.AddChild:
                        if (x == null) return false;
                        port.DoAddChild(x.Id, ev.Name);
                        break;
                    case EvKind.Remove:
                        if (x == null) return false;
                        port.DoRemove(x.Id);
                        break;
                    case EvKind.Withdraw:
                        if (x == null || x.PendingRequests.Count == 0) return false;
                        port.DoWithdraw(x.Id);
                        break;
                    case EvKind.Dispose:
                        port.DoDispose();
                        break;
                    case EvKind.Abandon:
                        if (x == null) return false;
                        port.DoAbandon(x.Id);
                        break;
                    case EvKind.Hang:
                        PendingStage? hung = port.Pending.Find(p => x != null && p.InstanceId == x.Id && p.Stage == stage);
                        if (hung == null) return false;
                        port.DoHang(hung);
                        break;
                    default:
                        if (x == null) return false;
                        PendingStage? ps = null;
                        foreach (PendingStage p in port.Pending)
                        {
                            if (p.InstanceId == x.Id && p.Stage == ev.Stage) ps = p;
                        }

                        if (ps == null) return false;
                        port.DoComplete(ps, ev.Result);
                        break;
                }
            }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("L2", StringComparison.Ordinal))
            {
                port.Violate(ex.Message);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                port.Violate("中核が例外を投げた: " + ex.GetType().Name + ": " + ex.Message);
            }
#if OSM_KERNEL_DECISION_PROBE
            finally
            {
                port.CyclesHash = KernelDecisionProbe.Hash;
                KernelDecisionProbe.Hash = outerCycles;
            }
#endif

            port.Decisions.Clear();
            reacted = port.ReactionFired;
            port.AfterEvent();
            return true;
        }

        /// <summary>入力の列の先頭 count 歩を再生して状態を作る。既に検査した歩なので、検査を止めて流す。</summary>
        internal static (SceneKernel, FakeKernelPort) Replay(ScenarioSpec spec, Ev[] path, int count, bool backward)
        {
            (SceneKernel k, FakeKernelPort p) = NewPair(spec, backward);
            bool was = KernelInvariants.Suspended;
            KernelInvariants.Suspended = true;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    Apply(p, path[i]);
                    p.Encountered.Clear();
                }
            }
            finally
            {
                KernelInvariants.Suspended = was;
            }

            return (k, p);
        }

        /// <summary>今出せる歩（決まった順）。</summary>
        internal static void Enumerate(FakeKernelPort port, List<Ev> outList)
        {
            ScenarioSpec spec = port.Spec;
            int[] b = port.Budget;
            if (!port.Disposed)
            {
                if (b[B.Add] > 0)
                {
                    foreach (int n in spec.Addable)
                    {
                        outList.Add(new Ev(EvKind.Add, 0, n, KernelStage.None, 0, null));
                    }

                    foreach ((int parent, int child) in spec.AddChildPairs)
                    {
                        foreach (PortInstance x in port.Instances)
                        {
                            if (x.Name == parent && !x.IsEnded)
                            {
                                outList.Add(new Ev(EvKind.AddChild, x.Canon, child, KernelStage.None, 0, null));
                            }
                        }
                    }
                }

                if (b[B.Remove] > 0)
                {
                    foreach (PortInstance x in port.Instances)
                    {
                        if (!x.IsEnded && spec.Removable[x.Name]) outList.Add(new Ev(EvKind.Remove, x.Canon, 0, KernelStage.None, 0, null));
                    }
                }

                if (b[B.Withdraw] > 0)
                {
                    foreach (PortInstance x in port.Instances)
                    {
                        if (!x.IsEnded && !x.IsClosed && x.PendingRequests.Count > 0)
                        {
                            outList.Add(new Ev(EvKind.Withdraw, x.Canon, 0, KernelStage.None, 0, null));
                        }
                    }
                }

                if (b[B.Abandon] > 0)
                {
                    // 終わっていない個体の全部に、どの状態でも書ける。
                    foreach (PortInstance x in port.Instances)
                    {
                        if (!x.IsEnded) outList.Add(new Ev(EvKind.Abandon, x.Canon, 0, KernelStage.None, 0, null));
                    }
                }

                if (b[B.Hang] > 0)
                {
                    foreach (PendingStage ps in port.Pending)
                    {
                        if (port.IsCompletable(ps))
                        {
                            outList.Add(new Ev(EvKind.Hang, port.Instances[ps.InstanceId].Canon, 0, ps.Stage, 0, null));
                        }
                    }
                }

                if (b[B.Dispose] > 0) outList.Add(new Ev(EvKind.Dispose, 0, 0, KernelStage.None, 0, null));
            }

            foreach (PendingStage ps in port.Pending)
            {
                if (!port.IsCompletable(ps)) continue;
                int canon = port.Instances[ps.InstanceId].Canon;
                foreach (KernelStageResult r in ResultsFor(port, ps))
                {
                    outList.Add(new Ev(EvKind.Complete, canon, 0, ps.Stage, r, null));
                }
            }
        }

        private static IEnumerable<KernelStageResult> ResultsFor(FakeKernelPort port, PendingStage ps)
        {
            yield return KernelStageResult.Succeeded;
            if (port.Disposed) yield break; // Dispose の後の完了は、中核が捨てる事だけを見る
            switch (ps.Stage)
            {
                case KernelStage.PreLoad:
                    if (port.Budget[B.Fail] > 0) yield return KernelStageResult.Failed;
                    if (ps.CancelRequested) yield return KernelStageResult.Canceled;
                    break;
                case KernelStage.PhysicalLoad:
                case KernelStage.Logic:
                case KernelStage.ViewIn:
                case KernelStage.Stabled:
                    if (port.Budget[B.Fail] > 0) yield return KernelStageResult.Failed;
                    break;
                case KernelStage.PhysicalUnload:
                case KernelStage.ScopeRelease:
                    if (port.Budget[B.ReleaseFail] > 0) yield return KernelStageResult.ReleaseFailed;
                    break;
            }
        }

        // ── C1 の比較 ────────────────────────────────────────────────

        /// <summary>
        /// 個体を見る順を変えた 2 つの中核で比べる値: 中核の写し（個体を名前と世代で指す。枠と待っている世代を含む）、
        /// 個体ごとの効果の列（別の個体の効果どうしの前後は比べない）、要求と Remove の結果、実体の数、隔離、予算、閉鎖。
        /// </summary>
        internal static string ConfluenceView(SceneKernel kernel, FakeKernelPort port)
        {
            var sb = new StringBuilder(KernelSnapshot.Take(kernel, port.EndedCores()).Text);
            var rows = new List<string>();
            foreach (PortInstance x in port.Instances)
            {
                rows.Add(port.Label(x) + ":" + string.Join(",", x.History));
            }

            rows.Sort(StringComparer.Ordinal);
            foreach (string r in rows) sb.Append(r).Append('\n');
            sb.Append("budget=").Append(string.Join(",", port.Budget))
                .Append(" phys=").Append(string.Join(",", port.PhysicalCount))
                .Append(" quarantine=").Append(string.Join(",", port.Quarantined))
                .Append(" disposed=").Append(port.Disposed);
            return sb.ToString();
        }

        /// <summary>ConfluenceView と同じ値を、文字列を作らずに比べる（食い違った時だけ表示の文字列を作る）。</summary>
        internal static bool Confluent(SceneKernel k1, FakeKernelPort p1, SceneKernel k2, FakeKernelPort p2)
        {
            if (p1.Instances.Count != p2.Instances.Count || p1.Disposed != p2.Disposed) return false;
            if (!p1.Budget.AsSpan().SequenceEqual(p2.Budget) || !p1.PhysicalCount.AsSpan().SequenceEqual(p2.PhysicalCount)
                || !p1.Quarantined.AsSpan().SequenceEqual(p2.Quarantined))
            {
                return false;
            }

            foreach (PortInstance x in p1.Instances)
            {
                PortInstance? y = p2.FindCanon(x.Canon);
                if (y == null || !CollectionsMarshalEqual(x.History, y.History)) return false;
            }

            return KernelSnapshot.Take(k1, p1.EndedCores()).Text == KernelSnapshot.Take(k2, p2.EndedCores()).Text;
        }

        private static bool CollectionsMarshalEqual(List<long> a, List<long> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i]) return false;
            }

            return true;
        }

        // ── 探索 ─────────────────────────────────────────────────────

        internal struct Node
        {
            internal int Parent;
            internal Ev Event;
            internal int Depth;
            internal ulong EffectsHash;
            internal ulong KeyA;
            internal ulong KeyB;
            /// <summary>経路のどこかで、受け手から同期の API が出た（前から見る中核と後ろから見る中核の状態が分かれうる）。</summary>
            internal bool Reacted;
            /// <summary>生成（KernelScriptGenerator）: 経路のどこかで、同期の段の開始と完了の間に別の入力が挟まった。</summary>
            internal bool GenDoomed;
            /// <summary>生成: 最後の歩で始まり、まだ完了していない ScopeRelease の個体（-1 なら無し、-2 なら 2 つ以上）。</summary>
            internal int GenOpen;
        }

        internal sealed class Successor
        {
            internal Ev Event;
            internal ulong KeyA;
            internal ulong KeyB;
            internal ulong EffectsHash;
            internal ulong CyclesHash;
            internal string? Violation;
            internal bool Pruned;
            internal bool Reacted;
            internal bool C1Compared;
            internal Goal Goals;
            /// <summary>生成: 遷移の種類（collector の在る時だけ）。</summary>
            internal string? Kind;
            /// <summary>生成: この歩で始まった ScopeRelease の数と、1 つの時のその個体。</summary>
            internal int SrStarted;
            internal int SrCanon = -1;
        }

        private sealed class Expansion
        {
            internal readonly List<Successor> Successors = new List<Successor>();
            internal string? Violation;
            internal bool Quiescent;
        }

        private static Ev[] PathOf(List<Node> nodes, int index)
        {
            var path = new Ev[nodes[index].Depth];
            for (int i = index; nodes[i].Parent >= 0; i = nodes[i].Parent)
            {
                path[nodes[i].Depth - 1] = nodes[i].Event;
            }

            return path;
        }

        internal static ExploreResult Explore(ScenarioSpec spec, KernelScriptGenerator.Collector? collector = null)
        {
            var sw = Stopwatch.StartNew();
            var result = new ExploreResult();
            var nodes = new List<Node>();
            var seen = new HashSet<(ulong, ulong)>();

            (SceneKernel k0, FakeKernelPort p0) = NewPair(spec, false);
            p0.AfterEvent();
            (ulong a0, ulong b0) = KeyOf(k0);
            nodes.Add(new Node { Parent = -1, Depth = 0, EffectsHash = p0.EffectsHash, KeyA = a0, KeyB = b0, GenOpen = -1 });
            seen.Add((a0, b0));
            var level = new List<int> { 0 };
            while (level.Count > 0 && result.Violation == null)
            {
                var expansions = new Expansion[level.Count];
                Parallel.For(0, level.Count, i =>
                {
                    expansions[i] = Expand(spec, nodes, level[i], collector != null);
                });

                var next = new List<int>();
                for (int i = 0; i < level.Count && result.Violation == null; i++)
                {
                    Expansion ex = expansions[i];
                    if (ex.Quiescent) result.Quiescent++;
                    if (ex.Violation != null)
                    {
                        result.Status = "FAIL";
                        result.Violation = ex.Violation;
                        result.Trace = Describe(spec, PathOf(nodes, level[i]), null);
                        break;
                    }

                    foreach (Successor s in ex.Successors)
                    {
                        if (s.Pruned)
                        {
                            result.Prunes++;
                            continue;
                        }

                        result.Transitions++;
                        result.Effects += s.EffectsHash;
                        result.Cycles += s.CyclesHash;
                        if (s.C1Compared) result.C1Compared++;
                        result.Reached |= s.Goals;
                        if (s.Violation != null)
                        {
                            result.Status = "FAIL";
                            result.Violation = s.Violation;
                            result.Trace = Describe(spec, PathOf(nodes, level[i]), s.Event);
                            break;
                        }

                        collector?.Offer(nodes, level[i], s);
                        if (!seen.Add((s.KeyA, s.KeyB))) continue;
                        Node parentNode = nodes[level[i]];
                        nodes.Add(new Node
                        {
                            Parent = level[i], Event = s.Event, Depth = parentNode.Depth + 1,
                            EffectsHash = s.EffectsHash, KeyA = s.KeyA, KeyB = s.KeyB,
                            Reacted = parentNode.Reacted || s.Reacted,
                            GenDoomed = parentNode.GenDoomed || (parentNode.GenOpen != -1 && !KernelScriptGenerator.Completes(parentNode, s.Event)),
                            GenOpen = s.SrStarted == 0 ? -1 : s.SrStarted == 1 ? s.SrCanon : -2,
                        });
                        next.Add(nodes.Count - 1);
                        if (nodes.Count > MaxStates)
                        {
                            result.Status = "INCOMPLETE";
                            result.Violation = "状態の数の上限 " + MaxStates + " を超えた";
                            break;
                        }
                    }

                    if (result.Status == "INCOMPLETE") break;
                }

                if (result.Status == "INCOMPLETE") break;
                level = next;
            }

            result.States = nodes.Count;
            if (result.Status == "PASS" && (result.Reached & spec.Goals) != spec.Goals)
            {
                result.Status = "FAIL";
                result.Violation = "AC-10 到達の目標に届かなかった: " + (spec.Goals & ~result.Reached);
            }

            // 再入の無いシナリオでは、全部の遷移で C1 を比べる。比較が黙って落ちる経路を、数で塞ぐ。
            if (result.Status == "PASS" && !spec.Reentry && spec.Hazard == null && result.C1Compared != result.Transitions)
            {
                result.Status = "FAIL";
                result.Violation = "AC-10 C1 を比べていない遷移が在る: " + (result.Transitions - result.C1Compared);
            }

            result.Seconds = sw.Elapsed.TotalSeconds;
            return result;
        }

        private static List<string> Describe(ScenarioSpec spec, Ev[] path, Ev? last)
        {
            var list = path.Select(e => e.Describe(spec.Definitions)).ToList();
            if (last.HasValue) list.Add(last.Value.Describe(spec.Definitions) + "（この歩で違反）");
            return list;
        }

        private static Expansion Expand(ScenarioSpec spec, List<Node> nodes, int index, bool collect)
        {
            var ex = new Expansion();
            Node node;
            lock (nodes)
            {
                node = nodes[index];
            }

            Ev[] path;
            lock (nodes)
            {
                path = PathOf(nodes, index);
            }

            // 状態を入力の列の再生で作り直す。発見の時の鍵・効果の列と合う事を見る（E7: 中核は決定的）。
            (SceneKernel k, FakeKernelPort p) = Replay(spec, path, path.Length, false);
            (ulong ka, ulong kb) = KeyOf(k);
            if (ka != node.KeyA || kb != node.KeyB || p.EffectsHash != node.EffectsHash)
            {
                ex.Violation = "E7 同じ入力列を再生した中核が、違う鍵か違う効果の列に着いた";
                return ex;
            }

            var events = new List<Ev>();
            Enumerate(p, events);
            bool completable = events.Any(e => e.Kind == EvKind.Complete);
            if (!completable)
            {
                ex.Quiescent = true;
                int before = p.Violations.Count;
                KernelInvariants.CheckQuiescent(p);
                if (p.Violations.Count > before)
                {
                    ex.Violation = p.Violations[before];
                    return ex;
                }
            }

            bool first = true;
            foreach (Ev e in events)
            {
                if (!spec.Reentry)
                {
                    ex.Successors.Add(Run(spec, path, node.Reacted, e, first ? (k, p) : ((SceneKernel, FakeKernelPort)?)null, out _, collect));
                    first = false;
                    continue;
                }

                // 再入の探索: 既定で流し、出会った選択の点ごとに、他の選択肢で流し直す（各組を 1 回だけ）。
                var work = new Stack<Decision[]>();
                work.Push(Array.Empty<Decision>());
                while (work.Count > 0)
                {
                    Decision[] d = work.Pop();
                    Successor s = Run(spec, path, node.Reacted, e.WithDecisions(d.Length == 0 ? null : d),
                        first ? (k, p) : ((SceneKernel, FakeKernelPort)?)null, out List<EncounteredPoint> encountered);
                    first = false;
                    ex.Successors.Add(s);
                    for (int j = encountered.Count - 1; j >= 0; j--)
                    {
                        foreach (Decision alt in encountered[j].Alternatives)
                        {
                            var nd = new Decision[d.Length + j + 1];
                            Array.Copy(d, nd, d.Length);
                            for (int q = 0; q < j; q++) nd[d.Length + q] = encountered[q].Point;
                            nd[d.Length + j] = alt;
                            work.Push(nd);
                        }
                    }
                }
            }

            return ex;
        }

        private static Successor Run(ScenarioSpec spec, Ev[] path, bool pathReacted, Ev e, (SceneKernel, FakeKernelPort)? reuse,
            out List<EncounteredPoint> encountered, bool collect = false)
        {
            (SceneKernel k, FakeKernelPort p) = reuse ?? Replay(spec, path, path.Length, false);
            int before = p.Violations.Count;
            var s = new Successor { Event = e };
            string? kindHead = null;
            List<PendingStage>? srBefore = null;
            if (collect)
            {
                kindHead = KernelScriptGenerator.KindHead(p, e);
                srBefore = p.Pending.Where(x => x.Stage == KernelStage.ScopeRelease).ToList();
                p.Rows?.Rows.Clear();
            }

            Apply(p, e, out bool reacted);
            if (collect)
            {
                s.Kind = kindHead + "|" + (p.Rows == null || p.Rows.Rows.Count == 0 ? "-" : string.Join(" ", p.Rows.Rows));
                foreach (PendingStage x in p.Pending)
                {
                    if (x.Stage != KernelStage.ScopeRelease || srBefore!.Contains(x)) continue;
                    s.SrStarted++;
                    s.SrCanon = p.Instances[x.InstanceId].Canon;
                }
            }

            s.Reacted = reacted;
            encountered = new List<EncounteredPoint>(p.Encountered);
            p.Encountered.Clear();
            s.Goals = p.Goals;
            if (p.Pruned)
            {
                s.Pruned = true;
                return s;
            }

            s.EffectsHash = p.EffectsHash;
#if OSM_KERNEL_DECISION_PROBE
            s.CyclesHash = p.CyclesHash;
#endif
            if (p.Violations.Count > before)
            {
                s.Violation = p.Violations[before];
                return s;
            }

            // C1: 見る順を後ろからにした中核で同じ列を流し、比べる。再入（受け手からの同期の API、段の開始の中の
            // 同期の完了）の在る歩は、事実が pump の途中の時点で入り、結果が見る順（作った順）で決まるので比べない。
            // その歩より後も、2 つの中核の状態が分かれうるので比べない。再入のシナリオでは、再入の無い経路も、
            // 同じ状態に再入の経路が先に着くと比べない。全部の遷移で比べるのは、再入を持たないシナリオ（README）。
            if (!reacted && !pathReacted)
            {
                s.C1Compared = true;
                (SceneKernel kr, FakeKernelPort pr) = Replay(spec, path, path.Length, true);
                Apply(pr, e);
                if (pr.Violations.Count > 0)
                {
                    s.Violation = "C1 後ろから見る中核でだけ違反: " + pr.Violations[0];
                    return s;
                }

                if (!Confluent(k, p, kr, pr))
                {
                    string f = ConfluenceView(k, p);
                    string r = ConfluenceView(kr, pr);
                    s.Violation = "C1 pump の結果が個体を見る順で変わった\n" + Diff(f, r);
                    return s;
                }
            }

            (s.KeyA, s.KeyB) = KeyOf(k);
            return s;
        }

        private static string Diff(string a, string b)
        {
            string[] la = a.Split('\n');
            string[] lb = b.Split('\n');
            var sb = new StringBuilder();
            for (int i = 0; i < Math.Max(la.Length, lb.Length); i++)
            {
                string x = i < la.Length ? la[i] : "";
                string y = i < lb.Length ? lb[i] : "";
                if (x != y) sb.Append("      前から: ").Append(x).Append("\n      後ろから: ").Append(y).Append('\n');
            }

            return sb.ToString();
        }
    }
}
