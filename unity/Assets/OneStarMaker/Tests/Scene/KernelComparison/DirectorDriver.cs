#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>台本の Complete の失敗・解放の失敗で、gate が投げる例外。</summary>
    internal sealed class KernelComparisonFault : Exception
    {
        internal KernelComparisonFault(string message) : base("[kernel-comparison] " + message)
        {
        }
    }

    /// <summary>
    /// 中核へ配線した SceneDirector の adapter。TestableSceneDirector を偽の factory（GatedScene）・偽の実体の I/O（名前ごとの
    /// SceneLoadGates、UnitySceneUnloadAction）・ReleaseScene の包みで組み立て、段の完了を台本で握って動かす。
    /// 歩の後、UniTask.Yield(PlayerLoopTiming.Update) で 1 frame ずつ進め、観測の写しが続けて Q frame 変わらなければ
    /// 静まったとする（600 frame で静まらなければ道具の不成立）。
    /// 読むのは公開の口（IScenes、ISceneInstance、SceneRequest、SceneRemoval、SceneEvent）と、SceneBase.Lifecycle.State、
    /// 隔離（osm.scenes の写しの releaseFailed）、拒否の相手の名前（SceneRequest.RejectedBy）だけで、配線の印や中核を読まない。
    /// </summary>
    internal sealed class DirectorDriver
    {
        internal const int DefaultQuietFrames = 3;
        internal const int MaxFrames = 600;

        private readonly ComparisonScript _script;
        private readonly int _quietFrames;
        private readonly TraceRecorder _trace = new TraceRecorder();
        private readonly List<Inst> _instances = new List<Inst>();
        private readonly List<GatedScene> _scenes = new List<GatedScene>();
        private readonly List<Gate> _gates = new List<Gate>();
        private readonly List<ArmSpec> _arms = new List<ArmSpec>();
        private readonly List<ReqRec> _requests = new List<ReqRec>();
        private readonly List<RemRec> _removals = new List<RemRec>();
        private readonly Dictionary<GatedScene, PendingLogic> _logicAtInitialize = new Dictionary<GatedScene, PendingLogic>();
        private readonly List<Object> _objects = new List<Object>();
        private TestableSceneDirector _director = null!;
        private bool _binding;
        private bool _disposed;
        private string? _failure;

        /// <summary>台本が失敗させた段の例外の文と、その失敗を 1 行ログするはずか（閉鎖の後の失敗は、もう誰の結果でもない）。</summary>
        private readonly List<(string Text, bool Logged)> _faults = new List<(string, bool)>();

        /// <summary>閉じていない個体の段が自分で投げた取消の数。それぞれ 1 行ログするはず。</summary>
        private int _ownCancellations;

        private readonly List<string> _errorLogs = new List<string>();

        private sealed class Inst
        {
            internal readonly ISceneInstance Instance;
            internal readonly int Trace;
            internal GatedScene? Scene;
            internal SceneState Last;
            internal bool PhysicalStarted;
            internal bool EndRecorded;

            internal Inst(ISceneInstance instance, int trace)
            {
                Instance = instance;
                Trace = trace;
            }
        }

        private sealed class Gate
        {
            internal readonly Inst Inst;
            internal readonly KernelStage Stage;
            internal readonly UniTaskCompletionSource Source;
            internal readonly CancellationToken Token;
            internal readonly RemRec? HeldOn;
            internal CancellationTokenRegistration CancelWatch;

            internal Gate(Inst inst, KernelStage stage, UniTaskCompletionSource source, CancellationToken token, RemRec? heldOn)
            {
                Inst = inst;
                Stage = stage;
                Source = source;
                Token = token;
                HeldOn = heldOn;
            }

            internal bool Completable => HeldOn == null || HeldOn.Text != null;
        }

        private readonly struct PendingLogic
        {
            internal readonly ArmSpec? Arm;
            internal readonly RemRec? HeldOn;

            internal PendingLogic(ArmSpec? arm, RemRec? heldOn)
            {
                Arm = arm;
                HeldOn = heldOn;
            }
        }

        private sealed class ReqRec
        {
            internal readonly string Key;
            internal readonly CancellationTokenSource Source = new CancellationTokenSource();
            internal SceneRequest? Request;

            internal ReqRec(string key)
            {
                Key = key;
            }
        }

        private sealed class RemRec
        {
            internal readonly string Key;
            internal readonly Inst Target;
            /// <summary>決着の文字列。未決着は null。</summary>
            internal string? Text;

            internal RemRec(string key, Inst target)
            {
                Key = key;
                Target = target;
            }
        }

        private DirectorDriver(ComparisonScript script, int quietFrames)
        {
            _script = script;
            _quietFrames = quietFrames;
        }

        private IScenes Scenes => _director;

        /// <summary>
        /// 台本を全部流して、写しと、ログの食い違い（台本が失敗させた段ごとに 1 行、ほかの Error は 0。合えば null）を返す。
        /// 道具の不成立（静まらない、Instance が null の通知、adapter の例外）は例外で返す。
        /// </summary>
        internal static async UniTask<(ComparisonTrace Trace, string? Logs)> Run(ComparisonScript script, int quietFrames = DefaultQuietFrames)
        {
            var d = new DirectorDriver(script, quietFrames);
            Application.logMessageReceived += d.OnLog;
            try
            {
                ComparisonTrace trace;
                try
                {
                    d.Build();
                    await d.RunSteps();
                    trace = d._trace.Render();
                    if (!d._disposed)
                    {
                        // 失敗は要求の決着の時にログする。写しを取った後に残りを流し切って、台本が途中で終わっても行数を見る。
                        await d.RunFlow();
                    }
                }
                finally
                {
                    d.TearDown();
                }

                // 片付けの後に遅れて出るログも拾う。
                for (int i = 0; i < 5; i++)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                if (d._failure != null)
                {
                    throw new InvalidOperationException("道具の不成立: " + d._failure);
                }

                return (trace, d.CheckLogs());
            }
            finally
            {
                Application.logMessageReceived -= d.OnLog;
            }
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errorLogs.Add(message);
            }
            else if (type == LogType.Warning && message.Contains("[kernel-comparison]"))
            {
                _errorLogs.Add(message); // 閉じた後に戻った段の失敗は、警告で 1 行出る。
            }
        }

        private static bool IsCancellation(string log) => log.StartsWith(nameof(OperationCanceledException), StringComparison.Ordinal);

        private string? CheckLogs()
        {
            var errors = new List<string>();
            foreach ((string text, bool logged) in _faults)
            {
                int n = _errorLogs.RemoveAll(m => m.Contains(text));
                if (n != (logged ? 1 : 0)) errors.Add("失敗のログが " + n + " 行（期待 " + (logged ? 1 : 0) + "）: " + text);
            }

            // async の hook を通ると取消の例外の文は失われるので、行の数で照らす。
            int cancellations = _errorLogs.RemoveAll(IsCancellation);
            if (cancellations != _ownCancellations) errors.Add("自分で投げた取消のログが " + cancellations + " 行（期待 " + _ownCancellations + "）");
            errors.AddRange(_errorLogs.Select(m => "台本が期待していない Error: " + m));
            return errors.Count == 0 ? null : string.Join("\n", errors);
        }

        /// <summary>段の失敗の例外。文は 1 つずつ違う（ログの行と 1 対 1 で照らす）。</summary>
        private KernelComparisonFault NewFault(string identity, KernelStage stage, KernelStageResult result)
        {
            var fault = new KernelComparisonFault("<" + _script.Id + " " + _faults.Count + "> " + identity + " " + stage + " " + result);
            _faults.Add((fault.Message, !_disposed));
            return fault;
        }

        /// <summary>取消の例外。閉じていない個体が自分で投げた物は失敗で、1 行ログする。頼まれた取消はログしない。</summary>
        private OperationCanceledException NewCancellation(ISceneInstance instance, KernelStage stage, CancellationToken ct)
        {
            if (!_disposed && !instance.IsClosing) _ownCancellations++;
            return new OperationCanceledException(_script.Id + " " + instance.Identity + " " + stage, ct);
        }

        // ── 組み立てと片付け ─────────────────────────────────────────

        private void Build()
        {
            var resources = new Dictionary<string, SceneResource>();
            foreach (ScriptDefinition def in _script.Definitions)
            {
                SceneResource? parent = def.Parent == null ? null : resources[def.Parent];
                SceneResource r = SceneTestHelper.CreateSceneResource(def.Name, LoadTypeOf(def.Kind), parent);
                if (parent != null)
                {
                    SceneTestHelper.AddChild(parent, r);
                }

                resources[def.Name] = r;
                _objects.Add(r);
            }

            SceneResourceMap map = SceneTestHelper.CreateSceneResourceMap(resources.Values.ToArray());
            _objects.Add(map);
            var uiGo = new GameObject("KernelComparison_UICommon");
            _objects.Add(uiGo);
            UICommon ui = uiGo.AddComponent<UICommon>();
            var assets = new GatedAssetManagement(new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend()), this);
            _director = new TestableSceneDirector(new GatedSceneFactory(this), ui, map, assets)
            {
                UnitySceneUnloadAction = UnloadAction,
                RootObjectsFactory = RootObjects,
            };
            _director.OnSceneEvent.Subscribe(OnEvent);
        }

        private static LoadType LoadTypeOf(KernelChildKind kind) => kind switch
        {
            KernelChildKind.Required => LoadType.NecessaryAlways,
            KernelChildKind.Incremental => LoadType.IncrementalAlways,
            _ => LoadType.OnDemand,
        };

        private void TearDown()
        {
            try
            {
                _director?.Dispose();
            }
            catch (Exception)
            {
                // 片付けの例外は観測に入れない（写しは既に取った）。
            }

            foreach (Object o in _objects)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }
        }

        // ── 歩 ─────────────────────────────────────────────────────

        private async UniTask RunSteps()
        {
            for (int i = 0; i < _script.Steps.Length; i++)
            {
                ScriptStep s = _script.Steps[i];
                string? unissuable = s.Kind == ScriptStepKind.Flow ? await RunFlow() : Issue(s);
                if (unissuable != null)
                {
                    _trace.Unissuable(i, s.Text + ": " + unissuable);
                    Snapshot(false);
                    return;
                }

                if (s.Kind != ScriptStepKind.Flow)
                {
                    await Settle();
                }

                Snapshot(true);
            }
        }

        private string? Issue(ScriptStep s)
        {
            Observe();
            switch (s.Kind)
            {
                case ScriptStepKind.Add:
                    DoAdd(s.Name, null);
                    return null;
                case ScriptStepKind.AddChild:
                {
                    Inst? parent = Find(s.Label);
                    if (parent == null) return "個体が居ない";
                    DoAdd(s.Name, parent);
                    return null;
                }
                case ScriptStepKind.Remove:
                {
                    Inst? target = Find(s.Label);
                    if (target == null) return "個体が居ない";
                    DoRemove(target);
                    return null;
                }
                case ScriptStepKind.Withdraw:
                {
                    Inst? target = Find(s.Label);
                    if (target == null) return "個体が居ない";
                    List<ReqRec> open = _requests.Where(r => r.Request != null && ReferenceEquals(r.Request.Instance, target.Instance)
                                                              && OutcomeOf(r) == "Pending").ToList();
                    if (s.Index >= open.Count) return "未決着の要求が足りない";
                    open[s.Index].Source.Cancel();
                    return null;
                }
                case ScriptStepKind.Complete:
                {
                    Inst? target = Find(s.Label);
                    if (target == null) return "個体が居ない";
                    Gate? g = _gates.FirstOrDefault(x => x.Inst == target && x.Stage == s.Stage && x.Completable);
                    if (g == null) return "その段が始まっていない";
                    CompleteGate(g, s.Result);
                    return null;
                }
                case ScriptStepKind.Arm:
                    _arms.Add(s.Arm!);
                    return null;
                default:
                    DisposeDirector();
                    return null;
            }
        }

        private void DisposeDirector()
        {
            // 閉鎖の前に失敗させた段も、1 行ログしたはずの物として数え続ける。片付けの途中で閉じて、まだログしていない失敗が在る台本は
            // ログの照合で落ちる（今の台本には無い）。実際の行数へ期待を合わせると、出るはずの行の欠落が見えなくなる。
            _disposed = true;
            _director.Dispose();
        }

        private async UniTask<string?> RunFlow()
        {
            await Settle();
            for (int n = 0; n < 1000; n++)
            {
                string[] labels = _trace.Labels();
                Gate? g = _gates.Where(x => x.Completable)
                    .OrderBy(x => _script.DefinitionIndex(_trace.NameOf(x.Inst.Trace)))
                    .ThenBy(x => Generation(labels[x.Inst.Trace]))
                    .ThenBy(x => (int)x.Stage)
                    .FirstOrDefault();
                if (g == null) return null;
                CompleteGate(g, KernelStageResult.Succeeded);
                await Settle();
            }

            throw new InvalidOperationException("Flow が 1000 段で終わらない");
        }

        private static int Generation(string label) => int.Parse(label.Substring(label.IndexOf('#') + 1));

        private void DoAdd(string name, Inst? parent)
        {
            var rec = new ReqRec("r" + _requests.Count);
            _requests.Add(rec);
            rec.Request = parent == null
                ? Scenes.Add(name, rec.Source.Token)
                : Scenes.AddChild(parent.Instance, name, rec.Source.Token);
            if (rec.Request.Instance != null)
            {
                Discover(rec.Request.Instance);
            }
        }

        private RemRec DoRemove(Inst target)
        {
            var rec = new RemRec("x" + _removals.Count, target);
            _removals.Add(rec);
            WatchRemoval(rec, Scenes.Remove(target.Instance)).Forget();
            return rec;
        }

        private static async UniTaskVoid WatchRemoval(RemRec rec, SceneRemoval removal)
        {
            try
            {
                SceneEnd end = await removal;
                rec.Text = "End(" + EndName(end.Reason) + ")";
            }
            catch (SceneReleaseFailedException ex)
            {
                rec.Text = "End(" + EndName(ex.End.Reason) + ")+SRF";
            }
            catch (ObjectDisposedException)
            {
                rec.Text = "End(Disposed)";
            }
            catch (Exception ex)
            {
                rec.Text = "Error(" + ex.GetType().Name + ")";
            }
        }

        internal static string EndName(SceneEndReason reason) => reason switch
        {
            SceneEndReason.ParentRemoved => "ParentClosed",
            SceneEndReason.DirectorClosed => "Disposed",
            _ => reason.ToString(),
        };

        private void CompleteGate(Gate g, KernelStageResult result)
        {
            _gates.Remove(g);
            g.CancelWatch.Dispose();
            switch (result)
            {
                case KernelStageResult.Succeeded:
                    g.Source.TrySetResult();
                    break;
                case KernelStageResult.Canceled:
                    g.Source.TrySetException(NewCancellation(g.Inst.Instance, g.Stage, g.Token));
                    break;
                default:
                    g.Source.TrySetException(NewFault(g.Inst.Instance.Identity, g.Stage, result));
                    break;
            }

            Observe();
        }

        // ── 静まりと写し ─────────────────────────────────────────────

        private async UniTask Settle()
        {
            Observe();
            string last = Signature();
            int quiet = 0;
            for (int f = 0; f < MaxFrames; f++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
                Observe();
                string now = Signature();
                if (now == last)
                {
                    if (++quiet >= _quietFrames)
                    {
                        return;
                    }
                }
                else
                {
                    quiet = 0;
                    last = now;
                }
            }

            throw new InvalidOperationException("UNSETTLED " + _script.Id + ": " + MaxFrames + " frame で静まらない");
        }

        private string Signature()
            => _trace.EventCount + "|" + _gates.Count + "|" + _instances.Count + "|"
               + string.Join(",", _requests.Select(OutcomeOf)) + "|" + string.Join(",", _removals.Select(r => r.Text ?? "Pending"))
               + "|" + string.Join(",", Quarantined()) + "|" + _failure;

        private void Snapshot(bool issued)
        {
            Observe();
            if (_script.AwaitMap && !_gates.Any(g => g.Completable)
                && (_requests.Any(r => r.Request != null && OutcomeOf(r) == "Pending") || _removals.Any(r => r.Text == null)))
            {
                _trace.ScriptMark("Stopped");
            }

            var pending = _gates.Select(g => (g.Inst.Trace, g.Stage.ToString())).ToList();
            var outcomes = new List<(string, int, string)>();
            foreach (ReqRec r in _requests)
            {
                Inst? inst = r.Request?.Instance == null ? null : Discover(r.Request.Instance);
                outcomes.Add((r.Key, inst?.Trace ?? -1, OutcomeOf(r)));
            }

            foreach (RemRec r in _removals)
            {
                outcomes.Add((r.Key, r.Target.Trace, r.Text ?? "Pending"));
            }

            _trace.EndStep(pending, outcomes, Quarantined(), issued);
        }

        /// <summary>写しの表: SceneRequest の結果を比べる語彙へ。</summary>
        private static string OutcomeOf(ReqRec r)
        {
            if (r.Request == null) return "Pending";
            UniTask<SceneAddOutcome> task = r.Request.Outcome;
            if (task.Status == UniTaskStatus.Pending) return "Pending";
            SceneAddOutcome o = task.GetAwaiter().GetResult();
            switch (o.Status)
            {
                case SceneRequestStatus.Ready: return "Ready";
                case SceneRequestStatus.Withdrawn: return "Withdrawn";
                case SceneRequestStatus.Rejected: return KernelDriver.RejectedText(o.Rejection.ToString(), r.Request.RejectedBy);
                case SceneRequestStatus.NotReady:
                {
                    SceneEndReason reason = o.End?.Reason ?? SceneEndReason.None;
                    if (reason == SceneEndReason.DirectorClosed) return "Disposed";
                    // 隔離された名前の後ろで待っていた個体の要求も CleanupFailure を持つが、それは前の世代の解放の失敗である。
                    UniTask<SceneEnd> ended = r.Request.Instance!.WhenEnded;
                    bool ownRelease = o.CleanupFailure != null && (ended.Status == UniTaskStatus.Pending
                        || ended.GetAwaiter().GetResult().Reason == SceneEndReason.ReleaseFailed);
                    return "NotReady(" + EndName(reason) + ")" + (ownRelease ? "+RF" : "");
                }
                default:
                    return "Pending";
            }
        }

        /// <summary>隔離されている名前（osm.scenes が利用者に見せる写しから読む）。</summary>
        private List<string> Quarantined()
            => _director.CaptureDebugSnapshot().Scenes.Where(s => s.ReleaseFailed).Select(s => s.Id).ToList();

        /// <summary>見えている個体を全部辿り、SceneState の変化と終わりを記録する（hook・gate・通知の各時点と、静まりの各 frame）。</summary>
        private void Observe()
        {
            foreach (ScriptDefinition d in _script.Definitions)
            {
                ISceneInstance? x = Scenes.Find(d.Name);
                if (x != null)
                {
                    Discover(x);
                }
            }

            BindScenes();
            foreach (Inst x in _instances)
            {
                ObserveState(x);
                if (!x.EndRecorded && x.Instance.WhenEnded.Status != UniTaskStatus.Pending)
                {
                    x.EndRecorded = true;
                    SceneEnd end = x.Instance.WhenEnded.GetAwaiter().GetResult();
                    _trace.Event(TraceKind.Lifecycle, x.Trace, "end:" + EndName(end.Reason));
                }
            }
        }

        private void ObserveState(Inst x)
        {
            if (x.Scene == null) return;
            SceneState now = x.Scene.State;
            if (now != x.Last)
            {
                x.Last = now;
                _trace.Event(TraceKind.Transition, x.Trace, now.ToString());
            }
        }

        private Inst Discover(ISceneInstance x)
        {
            foreach (Inst known in _instances)
            {
                if (ReferenceEquals(known.Instance, x)) return known;
            }

            if (x.Parent != null)
            {
                Discover(x.Parent);
            }

            var inst = new Inst(x, _trace.Register(x.Identity, x.Sequence));
            _instances.Add(inst);
            BindScenes();
            return inst;
        }

        /// <summary>まだ個体に結んでいない GatedScene を、Self で結ぶ（結んだ時点を scope の生成として記録する）。</summary>
        private void BindScenes()
        {
            if (_binding) return;
            _binding = true;
            try
            {
                foreach (GatedScene scene in _scenes)
                {
                    if (_instances.Any(i => i.Scene == scene)) continue;
                    ISceneInstance? self = scene.TrySelf();
                    if (self == null) continue;
                    Inst inst = Discover(self);
                    if (inst.Scene != null)
                    {
                        _failure ??= "1 つの個体に 2 つの SceneBase が結ばれた: " + self;
                        continue;
                    }

                    inst.Scene = scene;
                    _trace.Event(TraceKind.Lifecycle, inst.Trace, "scope");
                }
            }
            finally
            {
                _binding = false;
            }
        }

        private Inst? Find(string label)
        {
            Observe();
            string[] labels = _trace.Labels();
            foreach (Inst x in _instances)
            {
                if (labels[x.Trace] == label) return x;
            }

            return null;
        }

        private string LabelOf(Inst x) => _trace.Labels()[x.Trace];

        private Inst? InstOf(GatedScene scene)
        {
            BindScenes();
            foreach (Inst x in _instances)
            {
                if (x.Scene == scene) return x;
            }

            return null;
        }

        /// <summary>
        /// 同じ名前の、まだ Dispose されていない SceneBase（実体の unload・ReleaseScene は名前だけを渡す）。多くて 1 つである事は、
        /// 作られた時に確かめる（<see cref="OnSceneCreated"/>）。
        /// </summary>
        private GatedScene? LiveSceneOf(string identity)
            => _scenes.FirstOrDefault(s => s.Identity == identity && !s.IsDisposed && InstOf(s) != null);

        // ── Director からの呼び出し ─────────────────────────────────

        internal void OnSceneCreated(GatedScene scene)
        {
            // 次の世代の SceneBase は、旧い世代の Dispose の後に作られる。重なると、名前だけの呼び出しをどちらの世代の物とも読めてしまう。
            if (_scenes.Any(s => s.Identity == scene.Identity && !s.IsDisposed))
            {
                _failure ??= "旧い世代の SceneBase が残る間に、次の世代の SceneBase が作られた: " + scene.Identity;
            }

            _scenes.Add(scene);
        }

        private void OnEvent(SceneEvent e)
        {
            try
            {
                if (e.Instance == null)
                {
                    _failure ??= "Instance が null の通知: " + e;
                    return;
                }

                Inst inst = Discover(e.Instance);
                BindScenes();
                switch (e.Type)
                {
                    case SceneEventType.StateChanged:
                    {
                        // その場の状態は、通知の callback の入口で読む（通知と遷移の前後を残す）。
                        SceneState current = inst.Scene?.State ?? SceneState.None;
                        _trace.Event(TraceKind.Notice, inst.Trace, e.State + "@" + current);
                        Observe();
                        Fire(ArmTriggerKind.StateNotice, inst, e.State);
                        if (e.State == SceneState.Loading && inst.Scene != null)
                        {
                            // 実体のロードの gate は名前ごとなので、その世代の Loading の通知の中で張り替える。
                            inst.PhysicalStarted = true;
                            _director.SceneLoadGates[e.SceneIdentify] = HoldSource(inst.Scene, KernelStage.PhysicalLoad, CancellationToken.None);
                        }

                        break;
                    }
                    case SceneEventType.Added:
                        Observe();
                        _trace.Event(TraceKind.Lifecycle, inst.Trace, "added");
                        Fire(ArmTriggerKind.Added, inst, SceneState.None);
                        break;
                    case SceneEventType.Ready:
                        Observe();
                        _trace.Event(TraceKind.Lifecycle, inst.Trace, "ready");
                        Fire(ArmTriggerKind.Ready, inst, SceneState.None);
                        break;
                    default:
                        Observe();
                        break;
                }
            }
            catch (Exception ex)
            {
                _failure ??= "通知の受け手の例外: " + ex;
            }
        }

        /// <summary>段を握る。hook はこの Task を待つ。</summary>
        internal UniTask Hold(GatedScene scene, KernelStage stage, CancellationToken ct) => HoldSource(scene, stage, ct).Task;

        private UniTaskCompletionSource HoldSource(GatedScene scene, KernelStage stage, CancellationToken ct)
        {
            var source = new UniTaskCompletionSource();
            try
            {
                Observe();
                Inst? inst = InstOf(scene);
                if (inst == null)
                {
                    _failure ??= "個体に結ばれていない SceneBase の hook: " + scene.Identity + " " + stage;
                    source.TrySetResult();
                    return source;
                }

                _trace.Event(TraceKind.Stage, inst.Trace, stage.ToString());
                ArmSpec? arm = TakeArm(ArmTriggerKind.StageStart, LabelOf(inst), stage, SceneState.None);
                RemRec? held = null;
                if (arm != null)
                {
                    switch (arm.Action)
                    {
                        case ArmActionKind.CompleteSync:
                            SetResult(source, arm.Result, ct, inst, stage);
                            return source;
                        case ArmActionKind.RemoveAndHold:
                        {
                            Inst? target = Find(arm.Target);
                            if (target != null) held = DoRemove(target);
                            break;
                        }
                        default:
                            RunAction(arm);
                            break;
                    }
                }

                AddGate(inst, stage, source, ct, held);
            }
            catch (Exception ex)
            {
                _failure ??= "hook の adapter の例外: " + ex;
                source.TrySetResult();
            }

            return source;
        }

        private void AddGate(Inst inst, KernelStage stage, UniTaskCompletionSource source, CancellationToken ct, RemRec? held)
        {
            var gate = new Gate(inst, stage, source, ct, held);
            _gates.Add(gate);
            if (stage == KernelStage.PreLoad && ct.CanBeCanceled)
            {
                // 取消の依頼の観測は、PreLoad の ct の取消の callback。
                gate.CancelWatch = ct.Register(() => _trace.Event(TraceKind.Cancel, inst.Trace, "PreLoad"));
            }
        }

        private void SetResult(UniTaskCompletionSource source, KernelStageResult result, CancellationToken ct, Inst inst,
            KernelStage stage)
        {
            switch (result)
            {
                case KernelStageResult.Succeeded:
                    source.TrySetResult();
                    break;
                case KernelStageResult.Canceled:
                    source.TrySetException(NewCancellation(inst.Instance, stage, ct));
                    break;
                default:
                    source.TrySetException(NewFault(inst.Instance.Identity, stage, result));
                    break;
            }
        }

        /// <summary>論理の段の開始（OnInitialize）。段の開始と Arm はここ。OnLoadedImpl が呼ばれなければ中断。</summary>
        internal void LogicInitialize(GatedScene scene)
        {
            try
            {
                Observe();
                Inst? inst = InstOf(scene);
                if (inst == null)
                {
                    _failure ??= "個体に結ばれていない SceneBase の OnInitialize: " + scene.Identity;
                    return;
                }

                _trace.Event(TraceKind.Stage, inst.Trace, KernelStage.Logic.ToString());
                ArmSpec? arm = TakeArm(ArmTriggerKind.StageStart, LabelOf(inst), KernelStage.Logic, SceneState.None);
                // 「同期に終える」と「決着まで保持」は、待つ hook（OnLoadedImpl）の入口で行う。他の Arm は Initialize の時点で行う。
                if (arm != null && arm.Action != ArmActionKind.CompleteSync && arm.Action != ArmActionKind.RemoveAndHold)
                {
                    RunAction(arm);
                    arm = null;
                }

                _logicAtInitialize[scene] = new PendingLogic(arm, null);
            }
            catch (Exception ex)
            {
                _failure ??= "OnInitialize の adapter の例外: " + ex;
            }
        }

        internal UniTask HoldLogic(GatedScene scene, CancellationToken ct)
        {
            var source = new UniTaskCompletionSource();
            Inst? inst = InstOf(scene);
            if (inst == null || !_logicAtInitialize.TryGetValue(scene, out PendingLogic at))
            {
                _failure ??= "OnInitialize の無い OnLoadedImpl: " + scene.Identity;
                source.TrySetResult();
                return source.Task;
            }

            _logicAtInitialize.Remove(scene);
            RemRec? held = null;
            if (at.Arm != null && at.Arm.Action == ArmActionKind.CompleteSync)
            {
                SetResult(source, at.Arm.Result, ct, inst, KernelStage.Logic);
                return source.Task;
            }

            if (at.Arm != null)
            {
                Inst? target = Find(at.Arm.Target);
                if (target == null) _trace.ScriptMark("ArmTargetMissing(" + at.Arm.Target + ")");
                else held = DoRemove(target);
            }

            AddGate(inst, KernelStage.Logic, source, ct, held);
            return source.Task;
        }

        /// <summary>実体の unload。実体のロードを始めていない世代へ呼べば、道具の不成立にする（中核にその段は無い）。</summary>
        private UniTask UnloadAction(string identity)
        {
            GatedScene? scene = LiveSceneOf(identity);
            Inst? inst = scene == null ? null : InstOf(scene);
            if (scene == null || inst == null || !inst.PhysicalStarted)
            {
                _failure ??= "実体を持つ世代の無い unload: " + identity;
                return UniTask.CompletedTask;
            }

            return Hold(scene, KernelStage.PhysicalUnload, CancellationToken.None);
        }

        /// <summary>ReleaseScene（段 ScopeRelease。同期）。Arm が解放の失敗を置いていれば投げる。</summary>
        internal void OnReleaseScene(string identity)
        {
            Observe();
            GatedScene? scene = LiveSceneOf(identity);
            Inst? inst = scene == null ? null : InstOf(scene);
            if (inst == null)
            {
                _failure ??= "ReleaseScene の相手の SceneBase が居ない: " + identity;
                return;
            }

            _trace.Event(TraceKind.Stage, inst.Trace, KernelStage.ScopeRelease.ToString());
            ArmSpec? arm = TakeArm(ArmTriggerKind.StageStart, LabelOf(inst), KernelStage.ScopeRelease, SceneState.None);
            if (arm != null && arm.Action == ArmActionKind.CompleteSync && arm.Result != KernelStageResult.Succeeded)
            {
                throw NewFault(identity, KernelStage.ScopeRelease, arm.Result);
            }
        }

        private GameObject[] RootObjects(string identity)
        {
            if (!_script.WithUi)
            {
                return Array.Empty<GameObject>();
            }

            var go = new GameObject("KernelComparison_View_" + identity);
            _objects.Add(go);
            GatedViews.View view = go.AddComponent<GatedViews.View>();
            view.Driver = this;
            view.Owner = LiveSceneOf(identity);
            return new[] { go };
        }

        // ── Arm ────────────────────────────────────────────────────

        private void Fire(ArmTriggerKind trigger, Inst inst, SceneState state)
        {
            ArmSpec? arm = TakeArm(trigger, LabelOf(inst), KernelStage.None, state);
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
                    Inst? target = Find(arm.Target);
                    if (target == null) _trace.ScriptMark("ArmTargetMissing(" + arm.Target + ")");
                    else DoRemove(target);
                    break;
                }
                case ArmActionKind.Add:
                    DoAdd(arm.Target, null);
                    break;
                case ArmActionKind.Dispose:
                    DisposeDirector();
                    break;
                default:
                    _trace.ScriptMark("ArmActionNotAllowed(" + arm.Text + ")");
                    break;
            }
        }
    }
}
