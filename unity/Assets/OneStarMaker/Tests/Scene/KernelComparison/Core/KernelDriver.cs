#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>
    /// 中核の adapter。台本を SceneKernel に流し、観測を TraceRecorder に書く。中核の静まりは API の呼び出しが戻った時点。
    /// 作りの規則（HANDOFF §2.3）: StartStage を受けたら段を処理待ちにし、台本の Complete で SceneKernel.Complete を呼ぶ。
    /// StartStage の中で Complete を呼ぶのは、Arm の「同期に終える」と「段ではない物」（ScopeRelease、UI の無い台本の
    /// ViewIn・ViewOut）と、論理の段の入口の中断（Initialize の時点の後に IsClosed を問い、閉じていれば Interrupted）だけ。
    /// </summary>
    internal sealed class KernelDriver : IKernelPort
    {
        private readonly ComparisonScript _script;
        private readonly KernelDefinitions _defs;
        private readonly SceneKernel _kernel;
        private readonly TraceRecorder _trace = new TraceRecorder();
        private readonly Dictionary<KernelInstance, int> _traceOf = new Dictionary<KernelInstance, int>();
        private readonly Dictionary<KernelInstance, SceneState> _state = new Dictionary<KernelInstance, SceneState>();
        private readonly List<PendingEntry> _pending = new List<PendingEntry>();
        private readonly List<ArmSpec> _arms = new List<ArmSpec>();
        private readonly List<(string Key, KernelRequest? Request)> _requests = new List<(string, KernelRequest?)>();
        /// <summary>Remove の結果。Removal が null なのは DoRemove の呼び出しの途中だけ（key を呼ぶ前に振るための席）。</summary>
        private readonly List<(string Key, KernelRemoval? Removal)> _removals = new List<(string, KernelRemoval?)>();
        private readonly SortedSet<string> _quarantined = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// 開始の中で終えた同期の段（ScopeRelease）の「個体 段.結果」を、終えた順に（例 <c>A#0 ScopeRelease.ReleaseFailed</c>）。
        /// 観測ではない（比べない）。gen-reach が、削った Complete の個体と結果を探索の経路と照らすのに使う。
        /// </summary>
        internal readonly List<string> SyncCompleted = new List<string>();

        private sealed class PendingEntry
        {
            internal readonly KernelInstance Instance;
            internal readonly KernelStage Stage;
            internal readonly KernelRemoval? HeldOn;

            internal PendingEntry(KernelInstance instance, KernelStage stage, KernelRemoval? heldOn)
            {
                Instance = instance;
                Stage = stage;
                HeldOn = heldOn;
            }

            internal bool Completable => HeldOn == null || HeldOn.IsSettled;
        }

        /// <param name="variant">外す契約の変更の組。null なら既定（K1a と同じ。生成引数を渡さずに作る）。</param>
        internal KernelDriver(ComparisonScript script, KernelContractVariant? variant = null)
        {
            _script = script;
            _defs = script.KernelDefinitions();
            _kernel = variant.HasValue ? new SceneKernel(_defs, this, false, variant.Value) : new SceneKernel(_defs, this);
        }

        internal SceneKernel Kernel => _kernel;

        /// <summary>終わった個体（中核は持たないので、中核の写しを取る時に渡す）。</summary>
        internal IEnumerable<KernelInstance> EndedInstances => _traceOf.Keys.Where(x => x.IsEnded);

        /// <summary>台本を全部流して写しを返す。</summary>
        internal static ComparisonTrace Run(ComparisonScript script, KernelContractVariant? variant = null)
        {
            var d = new KernelDriver(script, variant);
            d.RunAll();
            return d._trace.Render();
        }

        /// <summary>歩 from から to の手前までを出す（.NET の gen-reach が最後の歩を分けて見る）。出せない歩が在れば、その理由。</summary>
        internal string? RunRange(int from, int to)
        {
            for (int i = from; i < to; i++)
            {
                string? unissuable = Issue(_script.Steps[i]);
                if (unissuable != null) return _script.Steps[i].Text + ": " + unissuable;
                Snapshot(true);
            }

            return null;
        }

        internal void RunAll()
        {
            for (int i = 0; i < _script.Steps.Length; i++)
            {
                string? unissuable = Issue(_script.Steps[i]);
                if (unissuable != null)
                {
                    _trace.Unissuable(i, _script.Steps[i].Text + ": " + unissuable);
                    Snapshot(false);
                    return;
                }

                Snapshot(true);
            }
        }

        // ── 歩 ─────────────────────────────────────────────────────

        /// <summary>歩を出す。出せなければ理由を返す。</summary>
        private string? Issue(ScriptStep s)
        {
            switch (s.Kind)
            {
                case ScriptStepKind.Add:
                    DoAdd(s.Name, null);
                    return null;
                case ScriptStepKind.AddChild:
                {
                    KernelInstance? parent = Find(s.Label);
                    if (parent == null) return "個体が居ない";
                    DoAdd(s.Name, parent);
                    return null;
                }
                case ScriptStepKind.Remove:
                {
                    KernelInstance? x = Find(s.Label);
                    if (x == null) return "個体が居ない";
                    DoRemove(x);
                    return null;
                }
                case ScriptStepKind.Withdraw:
                {
                    KernelInstance? x = Find(s.Label);
                    if (x == null) return "個体が居ない";
                    List<KernelRequest> open = _requests.Where(r => r.Request != null && r.Request.Instance == x
                                                                    && !r.Request.IsSettled).Select(r => r.Request!).ToList();
                    if (s.Index >= open.Count) return "未決着の要求が足りない";
                    _kernel.Withdraw(open[s.Index]);
                    return null;
                }
                case ScriptStepKind.Complete:
                {
                    KernelInstance? x = Find(s.Label);
                    if (x == null) return "個体が居ない";
                    PendingEntry? p = _pending.FirstOrDefault(e => e.Instance == x && e.Stage == s.Stage && e.Completable);
                    if (p == null) return "その段が始まっていない";
                    _pending.Remove(p);
                    _kernel.Complete(p.Instance, p.Stage, s.Result);
                    return null;
                }
                case ScriptStepKind.Flow:
                    for (int n = 0; n < 1000; n++)
                    {
                        PendingEntry? p = FlowNext();
                        if (p == null) return null;
                        _pending.Remove(p);
                        _kernel.Complete(p.Instance, p.Stage, KernelStageResult.Succeeded);
                    }

                    throw new InvalidOperationException("Flow が 1000 段で終わらない");
                case ScriptStepKind.Arm:
                    _arms.Add(s.Arm!);
                    return null;
                default:
                    _kernel.Dispose();
                    return null;
            }
        }

        /// <summary>Flow が次に終える段: 個体の名付けの順（定義の順、世代）で最初の個体の、段の enum の順で最初の段。</summary>
        private PendingEntry? FlowNext()
        {
            string[] labels = _trace.Labels();
            return _pending.Where(p => p.Completable)
                .OrderBy(p => _script.DefinitionIndex(_trace.NameOf(_traceOf[p.Instance])))
                .ThenBy(p => Generation(labels[_traceOf[p.Instance]]))
                .ThenBy(p => (int)p.Stage)
                .FirstOrDefault();
        }

        private static int Generation(string label) => int.Parse(label.Substring(label.IndexOf('#') + 1));

        private void DoAdd(string name, KernelInstance? parent)
        {
            string key = "r" + _requests.Count;
            int at = _requests.Count;
            _requests.Add((key, null));
            KernelAddResult a = parent != null ? _kernel.AddChild(parent, name) : _kernel.Add(name);
            _requests[at] = (key, a.Request);
        }

        /// <summary>
        /// Remove の結果の key は、DoAdd と同じく呼ぶ前に振る。Remove の中で同期に始まった hook の Arm が出す Remove は
        /// 外側の Remove より後の key になる。Director の adapter（DirectorDriver.DoRemove）も呼ぶ前に振るので、
        /// 後で振ると 2 つの adapter で key が入れ替わり、内容が同じ写しが outcome の違いになる。
        /// </summary>
        private KernelRemoval DoRemove(KernelInstance instance)
        {
            string key = "x" + _removals.Count;
            int at = _removals.Count;
            _removals.Add((key, null));
            KernelRemoval x = _kernel.Remove(instance);
            _removals[at] = (key, x);
            return x;
        }

        private KernelInstance? Find(string label)
        {
            string[] labels = _trace.Labels();
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == label)
                {
                    foreach (KeyValuePair<KernelInstance, int> kv in _traceOf)
                    {
                        if (kv.Value == i) return kv.Key;
                    }
                }
            }

            return null;
        }

        private string LabelOf(KernelInstance instance) => _trace.Labels()[_traceOf[instance]];

        // ── 写し ─────────────────────────────────────────────────────

        private void Snapshot(bool issued)
        {
            if (_script.AwaitMap && !_pending.Any(p => p.Completable)
                && (_requests.Any(r => r.Request != null && !r.Request.IsSettled) || _removals.Any(r => r.Removal != null && !r.Removal.IsSettled)))
            {
                _trace.ScriptMark("Stopped");
            }

            var pending = _pending.Select(p => (_traceOf[p.Instance], p.Stage.ToString())).ToList();
            var outcomes = new List<(string, int, string)>();
            foreach ((string key, KernelRequest? r) in _requests)
            {
                outcomes.Add(r == null ? (key, -1, "Rejected") : (key, _traceOf[r.Instance], OutcomeText(r.Outcome)));
            }

            foreach ((string key, KernelRemoval? x) in _removals)
            {
                if (x == null) continue;
                outcomes.Add((key, _traceOf[x.Instance], x.IsSettled ? RemovalText(x.Outcome) : "Pending"));
            }

            _trace.EndStep(pending, outcomes, _quarantined.ToList(), issued);
        }

        internal static string OutcomeText(KernelRequestOutcome o)
        {
            switch (o.Kind)
            {
                case KernelRequestOutcomeKind.Pending: return "Pending";
                case KernelRequestOutcomeKind.Ready: return "Ready";
                case KernelRequestOutcomeKind.Withdrawn: return "Withdrawn";
                case KernelRequestOutcomeKind.Disposed: return "Disposed";
                default: return "NotReady(" + o.Reason + ")" + (o.ReleaseFailed ? "+RF" : "");
            }
        }

        internal static string RemovalText(KernelRemovalOutcome o) => "End(" + o.End + ")" + (o.SubtreeReleaseFailed ? "+SRF" : "");

        // ── 中核からの呼び出し ───────────────────────────────────────

        public void StartStage(KernelInstance instance, KernelStage stage)
        {
            int t = _traceOf[instance];
            bool syncView = !_script.WithUi && (stage == KernelStage.ViewIn || stage == KernelStage.ViewOut);
            if (syncView)
            {
                // UI を付けない台本の ViewIn・ViewOut は段ではない（Director は UIView が無ければ呼ばない）。記録しない。
                _kernel.Complete(instance, stage, KernelStageResult.Succeeded);
                return;
            }

            _trace.Event(TraceKind.Stage, t, stage.ToString());
            ArmSpec? arm = TakeArm(ArmTriggerKind.StageStart, LabelOf(instance), stage, SceneState.None);
            if (stage == KernelStage.ScopeRelease)
            {
                // Director では同期の呼び出し。開始の中で終える（既定は成功、Arm が在れば解放の失敗）。
                KernelStageResult result = arm != null && arm.Action == ArmActionKind.CompleteSync
                    ? arm.Result : KernelStageResult.Succeeded;
                SyncCompleted.Add(LabelOf(instance) + " " + stage + "." + result);
                _kernel.Complete(instance, stage, result);
                return;
            }

            KernelRemoval? held = null;
            // 論理の段の「決着まで保持」は、待つ hook（OnLoaded）の入口、つまり Initialize の後の閉鎖の確認を通った後で出す。
            ArmSpec? holdAtLoaded = stage == KernelStage.Logic && arm != null && arm.Action == ArmActionKind.RemoveAndHold ? arm : null;
            if (arm != null && holdAtLoaded == null)
            {
                switch (arm.Action)
                {
                    case ArmActionKind.CompleteSync:
                        _kernel.Complete(instance, stage, arm.Result);
                        return;
                    case ArmActionKind.RemoveAndHold:
                        held = RemoveToHold(arm);
                        break;
                    default:
                        RunAction(arm);
                        break;
                }
            }

            if (stage == KernelStage.Logic && _kernel.IsClosed(instance))
            {
                // Initialize の後に閉じていれば OnLoaded を始めない（中断。成功ではない）。
                _kernel.Complete(instance, stage, KernelStageResult.Interrupted);
                return;
            }

            if (holdAtLoaded != null)
            {
                held = RemoveToHold(holdAtLoaded);
            }

            _pending.Add(new PendingEntry(instance, stage, held));
        }

        private KernelRemoval? RemoveToHold(ArmSpec arm)
        {
            KernelInstance? target = Find(arm.Target);
            if (target == null)
            {
                _trace.ScriptMark("ArmTargetMissing(" + arm.Target + ")");
                return null;
            }

            return DoRemove(target);
        }

        public void RequestCancel(KernelInstance instance, KernelStage stage)
        {
            _trace.Event(TraceKind.Cancel, _traceOf[instance], stage.ToString());
        }

        public void Receive(in KernelEffect e)
        {
            switch (e.Kind)
            {
                case KernelEffectKind.InstanceCreated:
                    _traceOf[e.Instance] = _trace.Register(_defs.NameOf(e.NameIndex), e.InstanceId);
                    _state[e.Instance] = SceneState.None;
                    break;
                case KernelEffectKind.ScopeCreated:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.Instance], "scope");
                    break;
                case KernelEffectKind.StateChanged:
                {
                    int t = _traceOf[e.Instance];
                    _state[e.Instance] = e.State;
                    _trace.Event(TraceKind.Transition, t, e.State.ToString());
                    // 中核では通知と遷移が同じ物。その場の状態は、port が効果を受けた時の個体の状態（遷移の後）。
                    _trace.Event(TraceKind.Notice, t, e.State + "@" + _state[e.Instance]);
                    Fire(ArmTriggerKind.StateNotice, e.Instance, e.State);
                    break;
                }
                case KernelEffectKind.Added:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.Instance], "added");
                    Fire(ArmTriggerKind.Added, e.Instance, SceneState.None);
                    break;
                case KernelEffectKind.InstanceReady:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.Instance], "ready");
                    Fire(ArmTriggerKind.Ready, e.Instance, SceneState.None);
                    break;
                case KernelEffectKind.InstanceEnded:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.Instance], "end:" + e.EndReason);
                    break;
                case KernelEffectKind.NameQuarantined:
                    _quarantined.Add(_defs.NameOf(e.NameIndex));
                    break;
            }
        }

        private void Fire(ArmTriggerKind trigger, KernelInstance instance, SceneState state)
        {
            ArmSpec? arm = TakeArm(trigger, LabelOf(instance), KernelStage.None, state);
            if (arm != null)
            {
                RunAction(arm);
            }
        }

        private ArmSpec? TakeArm(ArmTriggerKind trigger, string label, KernelStage stage, SceneState state)
        {
            for (int i = 0; i < _arms.Count; i++)
            {
                if (_arms[i].Matches(trigger, label, stage, state))
                {
                    ArmSpec a = _arms[i];
                    _arms.RemoveAt(i);
                    return a;
                }
            }

            return null;
        }

        private void RunAction(ArmSpec arm)
        {
            switch (arm.Action)
            {
                case ArmActionKind.Remove:
                {
                    KernelInstance? target = Find(arm.Target);
                    if (target == null) _trace.ScriptMark("ArmTargetMissing(" + arm.Target + ")");
                    else DoRemove(target);
                    break;
                }
                case ArmActionKind.Add:
                    DoAdd(arm.Target, null);
                    break;
                case ArmActionKind.Dispose:
                    _kernel.Dispose();
                    break;
                default:
                    _trace.ScriptMark("ArmActionNotAllowed(" + arm.Text + ")");
                    break;
            }
        }
    }
}

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>比べる組の 1 つ。左右の写しを、Director の写しから作る（中核の側はここで流す）。</summary>
    internal sealed class ComparisonPair
    {
        internal readonly string Name;
        internal readonly System.Func<ComparisonTrace, ComparisonTrace> Left;
        internal readonly System.Func<ComparisonTrace, ComparisonTrace> Right;

        internal ComparisonPair(string name, System.Func<ComparisonTrace, ComparisonTrace> left, System.Func<ComparisonTrace, ComparisonTrace> right)
        {
            Name = name;
            Left = left;
            Right = right;
        }
    }

    /// <summary>変種が使った表の行の記号を集める（K1B-ROW）。</summary>
    internal sealed class RowRecorder : IKernelRowRecorder
    {
        internal readonly System.Collections.Generic.SortedSet<string> Rows =
            new System.Collections.Generic.SortedSet<string>(System.StringComparer.Ordinal);

        public void Used(string row) => Rows.Add(row);
    }

    /// <summary>変種の組（HANDOFF §2.3 の比べる組）。D2 で切れなかった Δ は Kept に入れ、today はその Δ を入れたままにする。</summary>
    internal static class Variants
    {
        /// <summary>切った Δ（D2 の順）。</summary>
        internal static readonly string[] Deltas = { "Δ6", "Δ7", "Δ1", "Δ4", "Δ5" };

        /// <summary>D2 で今の形で切れなかった Δ（HANDOFF §6.2）。無ければ空。</summary>
        internal static readonly string[] Kept = System.Array.Empty<string>();

        /// <summary>変種の表の行の記号（K1B-ROW）。</summary>
        internal static readonly string[] Rows =
        {
            "Δ1.i", "Δ1.ii", "Δ1.a", "Δ1.b", "Δ1.c", "Δ1.d", "Δ4", "Δ5", "Δ6.a", "Δ6.b", "Δ6.c", "Δ6.d", "Δ7.i", "Δ7.iii",
        };

        internal static string TodayName => Kept.Length == 0 ? "today" : "today-keeping-" + string.Join("-", Kept);

        private static bool Without(string delta, string? included) => delta != included && System.Array.IndexOf(Kept, delta) < 0;

        /// <summary>Δ を全部外した変種（today）。included を渡すと、その Δ だけを入れた変種（delta-&lt;Δ&gt;）。</summary>
        internal static KernelContractVariant Today(string? included = null, IKernelRowRecorder? recorder = null)
            => new KernelContractVariant(Without("Δ1", included), Without("Δ4", included), Without("Δ5", included),
                Without("Δ6", included), Without("Δ7", included), recorder);

        internal static string DeltaOfRow(string row) => row.Contains(".") ? row.Substring(0, row.IndexOf('.')) : row;
    }

    /// <summary>
    /// 比べる組（HANDOFF §2.3）: default（既定の中核 対 Director。記録だけ）、today（Δ を全部外した変種 対 Director。主の比較）、
    /// delta-&lt;Δ&gt;（today にその Δ だけを入れた変種 対 today）。
    /// </summary>
    internal static class ComparisonPairs
    {
        internal static System.Collections.Generic.List<ComparisonPair> For(ComparisonScript script)
        {
            ComparisonTrace def = KernelDriver.Run(script);
            ComparisonTrace today = KernelDriver.Run(script, Variants.Today());
            var pairs = new System.Collections.Generic.List<ComparisonPair>
            {
                new ComparisonPair(Variants.TodayName, _ => today, d => d),
                new ComparisonPair("default", _ => def, d => d),
            };
            foreach (string delta in Variants.Deltas)
            {
                if (System.Array.IndexOf(Variants.Kept, delta) >= 0) continue;
                ComparisonTrace with = KernelDriver.Run(script, Variants.Today(delta));
                pairs.Add(new ComparisonPair("delta-" + delta, _ => with, _ => today));
            }

            return pairs;
        }

        /// <summary>today の変種が、この台本で使った表の行の記号。</summary>
        internal static System.Collections.Generic.SortedSet<string> RowsUsed(ComparisonScript script)
        {
            var recorder = new RowRecorder();
            KernelDriver.Run(script, Variants.Today(null, recorder));
            return recorder.Rows;
        }
    }
}
