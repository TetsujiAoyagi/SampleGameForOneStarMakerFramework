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
        private readonly Dictionary<int, int> _traceOf = new Dictionary<int, int>();
        private readonly Dictionary<int, SceneState> _state = new Dictionary<int, SceneState>();
        private readonly List<PendingEntry> _pending = new List<PendingEntry>();
        private readonly List<ArmSpec> _arms = new List<ArmSpec>();
        private readonly List<(string Key, KernelRequest? Request)> _requests = new List<(string, KernelRequest?)>();
        private readonly List<(string Key, KernelRemoval Removal)> _removals = new List<(string, KernelRemoval)>();
        private readonly SortedSet<string> _quarantined = new SortedSet<string>(StringComparer.Ordinal);

        private sealed class PendingEntry
        {
            internal readonly int Id;
            internal readonly KernelStage Stage;
            internal readonly KernelRemoval? HeldOn;

            internal PendingEntry(int id, KernelStage stage, KernelRemoval? heldOn)
            {
                Id = id;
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

        /// <summary>台本を全部流して写しを返す。</summary>
        internal static ComparisonTrace Run(ComparisonScript script, KernelContractVariant? variant = null)
        {
            var d = new KernelDriver(script, variant);
            d.RunAll();
            return d._trace.Render();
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
                    int? parent = Find(s.Label);
                    if (parent == null) return "個体が居ない";
                    DoAdd(s.Name, parent);
                    return null;
                }
                case ScriptStepKind.Remove:
                {
                    int? id = Find(s.Label);
                    if (id == null) return "個体が居ない";
                    DoRemove(id.Value);
                    return null;
                }
                case ScriptStepKind.Withdraw:
                {
                    int? id = Find(s.Label);
                    if (id == null) return "個体が居ない";
                    List<KernelRequest> open = _requests.Where(r => r.Request != null && r.Request.InstanceId == id.Value
                                                                    && !r.Request.IsSettled).Select(r => r.Request!).ToList();
                    if (s.Index >= open.Count) return "未決着の要求が足りない";
                    _kernel.Withdraw(open[s.Index]);
                    return null;
                }
                case ScriptStepKind.Complete:
                {
                    int? id = Find(s.Label);
                    if (id == null) return "個体が居ない";
                    PendingEntry? p = _pending.FirstOrDefault(x => x.Id == id.Value && x.Stage == s.Stage && x.Completable);
                    if (p == null) return "その段が始まっていない";
                    _pending.Remove(p);
                    _kernel.Complete(p.Id, p.Stage, s.Result);
                    return null;
                }
                case ScriptStepKind.Flow:
                    for (int n = 0; n < 1000; n++)
                    {
                        PendingEntry? p = FlowNext();
                        if (p == null) return null;
                        _pending.Remove(p);
                        _kernel.Complete(p.Id, p.Stage, KernelStageResult.Succeeded);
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
                .OrderBy(p => _script.DefinitionIndex(_trace.NameOf(_traceOf[p.Id])))
                .ThenBy(p => Generation(labels[_traceOf[p.Id]]))
                .ThenBy(p => (int)p.Stage)
                .FirstOrDefault();
        }

        private static int Generation(string label) => int.Parse(label.Substring(label.IndexOf('#') + 1));

        private void DoAdd(string name, int? parent)
        {
            string key = "r" + _requests.Count;
            int at = _requests.Count;
            _requests.Add((key, null));
            KernelAddResult a = parent.HasValue ? _kernel.AddChild(parent.Value, name) : _kernel.Add(name);
            _requests[at] = (key, a.Request);
        }

        private void DoRemove(int id)
        {
            KernelRemoval? x = _kernel.Remove(id);
            if (x != null)
            {
                _removals.Add(("x" + _removals.Count, x));
            }
        }

        private int? Find(string label)
        {
            string[] labels = _trace.Labels();
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == label)
                {
                    foreach (KeyValuePair<int, int> kv in _traceOf)
                    {
                        if (kv.Value == i) return kv.Key;
                    }
                }
            }

            return null;
        }

        private string LabelOf(int id) => _trace.Labels()[_traceOf[id]];

        // ── 写し ─────────────────────────────────────────────────────

        private void Snapshot(bool issued)
        {
            if (_script.AwaitMap && !_pending.Any(p => p.Completable)
                && (_requests.Any(r => r.Request != null && !r.Request.IsSettled) || _removals.Any(r => !r.Removal.IsSettled)))
            {
                _trace.ScriptMark("Stopped");
            }

            var pending = _pending.Select(p => (_traceOf[p.Id], p.Stage.ToString())).ToList();
            var outcomes = new List<(string, int, string)>();
            foreach ((string key, KernelRequest? r) in _requests)
            {
                outcomes.Add(r == null ? (key, -1, "Rejected") : (key, _traceOf[r.InstanceId], OutcomeText(r.Outcome)));
            }

            foreach ((string key, KernelRemoval x) in _removals)
            {
                outcomes.Add((key, _traceOf[x.InstanceId], x.IsSettled ? RemovalText(x.Outcome) : "Pending"));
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

        public void StartStage(int instanceId, KernelStage stage)
        {
            int t = _traceOf[instanceId];
            bool syncView = !_script.WithUi && (stage == KernelStage.ViewIn || stage == KernelStage.ViewOut);
            if (syncView)
            {
                // UI を付けない台本の ViewIn・ViewOut は段ではない（Director は UIView が無ければ呼ばない）。記録しない。
                _kernel.Complete(instanceId, stage, KernelStageResult.Succeeded);
                return;
            }

            _trace.Event(TraceKind.Stage, t, stage.ToString());
            ArmSpec? arm = TakeArm(ArmTriggerKind.StageStart, LabelOf(instanceId), stage, SceneState.None);
            if (stage == KernelStage.ScopeRelease)
            {
                // Director では同期の呼び出し。開始の中で終える（既定は成功、Arm が在れば解放の失敗）。
                _kernel.Complete(instanceId, stage, arm != null && arm.Action == ArmActionKind.CompleteSync
                    ? arm.Result : KernelStageResult.Succeeded);
                return;
            }

            KernelRemoval? held = null;
            if (arm != null)
            {
                switch (arm.Action)
                {
                    case ArmActionKind.CompleteSync:
                        _kernel.Complete(instanceId, stage, arm.Result);
                        return;
                    case ArmActionKind.RemoveAndHold:
                    {
                        int? target = Find(arm.Target);
                        if (target != null)
                        {
                            held = _kernel.Remove(target.Value);
                            if (held != null) _removals.Add(("x" + _removals.Count, held));
                        }

                        break;
                    }
                    default:
                        RunAction(arm);
                        break;
                }
            }

            if (stage == KernelStage.Logic && _kernel.IsClosed(instanceId))
            {
                // Initialize の後に閉じていれば OnLoaded を始めない（中断。成功ではない）。
                _kernel.Complete(instanceId, stage, KernelStageResult.Interrupted);
                return;
            }

            _pending.Add(new PendingEntry(instanceId, stage, held));
        }

        public void RequestCancel(int instanceId, KernelStage stage)
        {
            _trace.Event(TraceKind.Cancel, _traceOf[instanceId], stage.ToString());
        }

        public void Receive(in KernelEffect e)
        {
            switch (e.Kind)
            {
                case KernelEffectKind.InstanceCreated:
                    _traceOf[e.InstanceId] = _trace.Register(_defs.NameOf(e.NameIndex), e.InstanceId);
                    _state[e.InstanceId] = SceneState.None;
                    break;
                case KernelEffectKind.ScopeCreated:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.InstanceId], "scope");
                    break;
                case KernelEffectKind.StateChanged:
                {
                    int t = _traceOf[e.InstanceId];
                    _state[e.InstanceId] = e.State;
                    _trace.Event(TraceKind.Transition, t, e.State.ToString());
                    // 中核では通知と遷移が同じ物。その場の状態は、port が効果を受けた時の個体の状態（遷移の後）。
                    _trace.Event(TraceKind.Notice, t, e.State + "@" + _state[e.InstanceId]);
                    Fire(ArmTriggerKind.StateNotice, e.InstanceId, e.State);
                    break;
                }
                case KernelEffectKind.Added:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.InstanceId], "added");
                    Fire(ArmTriggerKind.Added, e.InstanceId, SceneState.None);
                    break;
                case KernelEffectKind.InstanceReady:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.InstanceId], "ready");
                    Fire(ArmTriggerKind.Ready, e.InstanceId, SceneState.None);
                    break;
                case KernelEffectKind.InstanceEnded:
                    _trace.Event(TraceKind.Lifecycle, _traceOf[e.InstanceId], "end:" + e.EndReason);
                    break;
                case KernelEffectKind.NameQuarantined:
                    _quarantined.Add(_defs.NameOf(e.NameIndex));
                    break;
            }
        }

        private void Fire(ArmTriggerKind trigger, int instanceId, SceneState state)
        {
            ArmSpec? arm = TakeArm(trigger, LabelOf(instanceId), KernelStage.None, state);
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
                    int? target = Find(arm.Target);
                    if (target == null) _trace.ScriptMark("ArmTargetMissing(" + arm.Target + ")");
                    else DoRemove(target.Value);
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

    /// <summary>
    /// 比べる組（HANDOFF §2.3）: default（既定の中核 対 Director。記録だけ）、today（Δ を全部外した変種 対 Director。主の比較）、
    /// delta-&lt;Δ&gt;（today にその Δ だけを入れた変種 対 today）。
    /// </summary>
    internal static class ComparisonPairs
    {
        internal static System.Collections.Generic.List<ComparisonPair> For(ComparisonScript script)
        {
            ComparisonTrace def = KernelDriver.Run(script);
            return new System.Collections.Generic.List<ComparisonPair>
            {
                new ComparisonPair("default", _ => def, d => d),
            };
        }
    }
}
