#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 寿命の中核（<see cref="SceneKernel"/>）の、製品の側の入口と出口。公開の要求を中核の入力に直し、中核が出した段を
    /// <see cref="SceneStageRunner"/> へ、効果を <see cref="SceneProjection"/> へ渡し、段の結果を中核へ返す。
    /// いつ始め、いつ閉じ、いつ終わるかは、全部中核が決める。
    /// </summary>
    /// <remarks>
    /// 中核は 1 つの thread で動く。Add・Remove・Dispose は main thread で呼ぶ事。hook の戻りと token の取消は別の thread からも来うるので、
    /// ここで main thread へ揃えてから渡す。
    /// </remarks>
    internal sealed class SceneKernelHost : IKernelPort
    {
        private readonly object _owner;
        private readonly SceneResourceMap _map;
        private readonly SceneStageRunner _stages;
        private readonly SceneProjection _projection;

        // 定義の木は、最初の要求の時に 1 回読む。以後に SceneResourceMap を作り直しても読み直さない。
        // 3 つは EnsureKernel が揃えて置く（_names の番号は、_resources の位置と中核の定義の番号である）。
        private Dictionary<string, int> _names = new(StringComparer.Ordinal);
        private List<SceneResource> _resources = new();
        private SceneKernel? _kernel;

        private readonly SceneReleaseHolds _holds;

        private bool _closed;
        private Action? _onScenesDisposed;
        private bool _continueScheduled;
        private bool _limitReported;

        /// <param name="owner">作った個体の持ち主（<see cref="SceneInstance.Owner"/>）。</param>
        internal SceneKernelHost(object owner, SceneResourceMap map, SceneStageRunner stages, SceneProjection projection)
        {
            _owner = owner;
            _map = map;
            _stages = stages;
            _projection = projection;
            _holds = new SceneReleaseHolds(RunCounted, node => stages.DisposeScene(node), OpenName);
            projection.Bind(_holds);
        }

        /// <summary>始めて、まだ戻っていない段の数（撤去が待たない OnStabled と、切り離した ViewIn を含む）。</summary>
        internal int OpenStageCount { get; private set; }

        // ── 公開の要求 ──

        /// <summary>要求を同期に受理する。parent が null なら、祖先は名前で解決する。</summary>
        internal SceneRequest Add(SceneAddCall call, SceneInstance? parent)
        {
            if (_closed)
            {
                return Rejected(call, SceneRejectReason.DirectorClosed, null, null);
            }

            if (parent != null && parent.Facts == null)
            {
                // 終わった個体は中核の個体を持たない。
                return parent.ReleaseFailure != null
                    ? Rejected(call, SceneRejectReason.ReleaseFailed, parent.Identity, parent.ReleaseFailure)
                    : Rejected(call, SceneRejectReason.ParentEnded, parent.Identity, null);
            }

            SceneKernel kernel = EnsureKernel();
            if (!_names.TryGetValue(call.Identity, out int name))
            {
                throw new ArgumentException("SceneResource not found: " + call.Identity, "identity");
            }

            var input = new KernelAddInput(call, call.Token.IsCancellationRequested);
            KernelAddResult result = parent == null ? kernel.Add(name, input) : kernel.AddChild(parent.Facts!, name, input);
            if (!result.Accepted)
            {
                SceneRejectReason reason = ReasonOf(result.Rejection);
                return Rejected(call, reason, result.RejectedBy < 0 ? null : kernel.Definitions.NameOf(result.RejectedBy),
                    reason == SceneRejectReason.ReleaseFailed ? _holds.FailureOf(result.RejectedBy) : null);
            }

            SceneRequest request = RequestOf(result.Request!);
            if (call.Progress != null && ReferenceEquals(result.Request!.Instance.Tag, call))
            {
                ReportCompletedAsync(request, call.Progress).Forget();
            }

            return request;
        }

        internal SceneRemoval Remove(SceneInstance instance, CancellationToken wait, TelemetryLevel level)
        {
            if (!_closed && instance.Facts != null)
            {
                // 撤去の権限を最初に取った Remove の値が残る。
                instance.RemoveTelemetryLevel ??= level;
                SceneRemoval accepted = RemovalOf(_kernel!.Remove(instance.Facts));
                accepted.WaitToken = wait;
                return accepted;
            }

            var removal = new SceneRemoval(instance) { WaitToken = wait };
            if (_closed)
            {
                removal.CompleteClosed();
            }
            else
            {
                SceneProjection.CompleteRemoval(instance, removal);
            }

            return removal;
        }

        /// <summary>部分木に残っている、解放に失敗した個体をやり直す。</summary>
        internal UniTask<bool> RetryRelease(SceneInstance instance, CancellationToken wait) => _holds.Retry(instance, wait);

        /// <summary>解放に失敗した個体が片付いた。その個体の記録を消すのと、名前を空けるのを、続けて行う。</summary>
        private void OpenName(SceneNode node)
        {
            _projection.ForgetScope(node);
            _kernel!.Reopen(node.Facts.Name);
        }

        /// <summary>その名前の、終わっていない一番新しい個体。</summary>
        internal SceneInstance? Find(string identity)
            => !_closed && _kernel != null && _names.TryGetValue(identity, out int name) && _kernel.Find(name) is { } facts
                ? NodeOf(facts).Instance
                : null;

        /// <summary>要求の token が取り消された。どの thread からも呼ばれうる。</summary>
        internal void Withdraw(KernelRequest request) => WithdrawOnMainThread(request).Forget();

        private async UniTaskVoid WithdrawOnMainThread(KernelRequest request)
        {
            await UniTask.SwitchToMainThread();
            _kernel!.Withdraw(request);
        }

        private static SceneRequest Rejected(SceneAddCall call, SceneRejectReason reason, string? by, Exception? saved)
        {
            var request = new SceneRequest(call.Identity, null, call.Token) { RejectedBy = by };
            request.Fix(SceneAddOutcome.RejectedWith(reason, saved));
            request.Publish();
            return request;
        }

        private static SceneRejectReason ReasonOf(KernelRejectReason reason) => reason switch
        {
            KernelRejectReason.Disposed => SceneRejectReason.DirectorClosed,
            KernelRejectReason.ReleaseFailed => SceneRejectReason.ReleaseFailed,
            KernelRejectReason.ParentEnded => SceneRejectReason.ParentEnded,
            KernelRejectReason.ParentLeaving => SceneRejectReason.ParentLeaving,
            _ => throw new InvalidOperationException("The scene request was refused for a reason that has no public value: " + reason),
        };

        /// <summary>
        /// Completed は、個体を作った要求が Ready で決着した時だけ、Ready の公開の後に 1 回届ける。Report の例外は 1 回ログし、
        /// 個体と要求の結果は変えない。
        /// </summary>
        private static async UniTaskVoid ReportCompletedAsync(SceneRequest creator, IProgress<SceneLoadProgress> progress)
        {
            SceneAddOutcome outcome = await creator.Outcome;
            if (outcome.Status != SceneRequestStatus.Ready)
            {
                return;
            }

            try
            {
                progress.Report(new SceneLoadProgress(SceneLoadPhase.Completed, false, creator.Identity));
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        // ── 閉鎖 ──

        /// <summary>
        /// 閉鎖する。順は、中核の事実を閉じる → 閉鎖の token（IScenes.Closed）を取り消す → 残った SceneBase を破棄する → 決着を渡す。
        /// 走っている PreLoad へ渡した ct は取り消さない（それだけを待つ hook は、閉鎖では戻らない）。token の取消で同期に戻った hook も、
        /// 破棄の中からの要求も、もう何も始めない。効果を渡している最中に呼ばれても、残りの決着をその場で渡し切ってから戻る。
        /// 実体と asset は返さない（直後の AssetManagement.ReleaseAll が返す）。
        /// </summary>
        /// <param name="cancelClosedToken">閉鎖の token を取り消す。例外を投げない事。</param>
        /// <param name="onScenesDisposed">SceneBase の破棄の後、最初の決着の前に 1 回呼ぶ。</param>
        internal void Close(Action cancelClosedToken, Action onScenesDisposed)
        {
            _closed = true;
            _projection.BeginClose();
            _holds.BeginClose();
            _onScenesDisposed = onScenesDisposed;
            _kernel?.BeginDispose();
            cancelClosedToken();
            _holds.DisposeScopes();
            _kernel?.FinishDispose();
            FinishScenes();
            _holds.SettleClosed();
        }

        private void FinishScenes()
        {
            Action? finish = _onScenesDisposed;
            _onScenesDisposed = null;
            if (finish != null)
            {
                _projection.ForgetScopes();
                finish();
            }
        }

        // ── IKernelPort（例外を中核へ投げない） ──

        void IKernelPort.StartStage(KernelInstance instance, KernelStage stage) => RunStage(NodeOf(instance), stage).Forget();

        void IKernelPort.RequestCancel(KernelInstance instance, KernelStage stage) => _stages.CancelPreLoad(NodeOf(instance));

        void IKernelPort.Receive(in KernelEffect effect)
        {
            if (_closed && effect.Kind != KernelEffectKind.ScopeLeftBehind)
            {
                FinishScenes();
            }

            try
            {
                Apply(effect);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        void IKernelPort.ContinueLater()
        {
            if (!_limitReported)
            {
                _limitReported = true;
                Debug.LogError(
                    "[SceneDirector] The scene lifetime kernel reached its step limit in one call. It continues in the next frame. "
                    + "Too many scenes change at once, or a lifetime rule does not settle.");
            }

            if (!_continueScheduled)
            {
                _continueScheduled = true;
                ContinueInNextFrame().Forget();
            }
        }

        private async UniTaskVoid ContinueInNextFrame()
        {
            await UniTask.Yield(PlayerLoopTiming.Update);
            _continueScheduled = false;
            _kernel!.Continue();
            if (!_continueScheduled)
            {
                _limitReported = false; // 続きの連なりが終わった。次に上限へ達したら、また 1 回知らせる。
            }
        }

        private async UniTask<KernelStageResult> RunCounted(SceneNode node, KernelStage stage)
        {
            OpenStageCount++;
            KernelStageResult result = await _stages.Run(_kernel!, node, stage);
            await UniTask.SwitchToMainThread();
            OpenStageCount--;
            return result;
        }

        private async UniTaskVoid RunStage(SceneNode node, KernelStage stage)
        {
            KernelStageResult result = await RunCounted(node, stage);
            if (stage == KernelStage.ScopeCreate)
            {
                _projection.ScopeOpened(node);
            }

            _kernel!.Complete(node.Facts, stage, result);
        }

        private void Apply(in KernelEffect effect)
        {
            SceneNode node = NodeOf(effect.Instance);
            switch (effect.Kind)
            {
                case KernelEffectKind.RequestAccepted:
                    RequestOf(effect.Request!);
                    break;
                case KernelEffectKind.RequestSettled:
                    _projection.RequestSettled(node, effect.Request!);
                    break;
                case KernelEffectKind.RemovalAccepted:
                    RemovalOf(effect.Removal!);
                    _projection.RemovalAccepted(node, effect.RemoveHandling);
                    break;
                case KernelEffectKind.RemovalSettled:
                    _projection.RemovalSettled(node, effect.Removal!);
                    break;
                case KernelEffectKind.ScopeLeftBehind:
                    if (_closed)
                    {
                        _stages.DisposeScene(node);
                    }
                    else
                    {
                        _holds.KeepScope(node);
                    }

                    break;
                default:
                    _projection.Apply(effect, node);
                    break;
            }
        }

        // ── 中核の object に付く物。API の戻りと最初の効果の、早い方で作る ──

        /// <summary>個体に付く物。親から順に作る。</summary>
        private SceneNode NodeOf(KernelInstance facts)
        {
            if (facts.External is SceneNode known)
            {
                return known;
            }

            SceneInstance? parent = facts.Parent == null ? null : NodeOf(facts.Parent).Instance;
            SceneResource resource = _resources[facts.Name];
            var node = new SceneNode(facts, new SceneInstance(_owner, resource.Identity, facts.Id + 1, parent, facts), resource);
            facts.External = node;
            _projection.InstanceCreated();
            return node;
        }

        private SceneRequest RequestOf(KernelRequest facts)
        {
            if (facts.External is SceneRequest known)
            {
                return known;
            }

            SceneNode node = NodeOf(facts.Instance);
            var call = (SceneAddCall)facts.Tag!;
            var request = new SceneRequest(call.Identity, node.Instance, call.Token) { Facts = facts, Host = this };
            facts.External = request;
            _projection.RequestAccepted(node, facts);
            if (!facts.IsSettled && call.Token.CanBeCanceled)
            {
                // hook が始まる前に登録する。もう取り消されていれば、この中で取り下がる。
                request.Registration = call.Token.Register(static state => ((SceneRequest)state!).WithdrawCallback(), request);
            }

            return request;
        }

        private SceneRemoval RemovalOf(KernelRemoval facts)
        {
            if (facts.External is SceneRemoval known)
            {
                return known;
            }

            var removal = new SceneRemoval(NodeOf(facts.Instance).Instance);
            facts.External = removal;
            return removal;
        }

        // ── 定義の木 ──

        /// <summary>
        /// 中核を返す。まだ無ければ定義を読んで作る。読めなければ例外を投げ、失敗は覚えない（次の要求が読み直す）。
        /// 表は local に作り、中核の生成まで済んだ時だけ欄へ置く。途中まで作った表が残ると、定義を直した後の中核の番号が表とずれる。
        /// </summary>
        private SceneKernel EnsureKernel()
        {
            if (_kernel != null)
            {
                return _kernel;
            }

            ThrowIfParentsFormCycle();
            var names = new Dictionary<string, int>(StringComparer.Ordinal);
            var resources = new List<SceneResource>();
            var kernel = new SceneKernel(ReadDefinitions(names, resources), this);
            _names = names;
            _resources = resources;
            _kernel = kernel;
            return kernel;
        }

        /// <summary>
        /// 親の定義が循環していれば投げる。循環は Unity ごと落とすので、表を作る前に、登録された全部について済ませる。
        /// 登録済みの名前を飛ばす表作りの中で行うと、同じ identity の別の SceneResource を挟む循環を、登録の順によって見落とす。
        /// 比べるのも object でなく identity である。1 つでも在れば全部の要求を拒む（壊れた定義の一部だけで動き出さない）。
        /// </summary>
        /// <exception cref="InvalidOperationException">循環が在る。message に、循環した identity が親の向きに並ぶ。</exception>
        private void ThrowIfParentsFormCycle()
        {
            var chain = new List<string>();
            foreach (SceneResource registered in _map.RegisteredResources)
            {
                chain.Clear();
                for (SceneResource? current = registered; current != null; current = current.Parent)
                {
                    string identity = current.Identity;
                    int first = chain.FindIndex(known => string.Equals(known, identity, StringComparison.Ordinal));
                    chain.Add(identity);
                    if (first >= 0)
                    {
                        throw new InvalidOperationException(
                            "The parents of the scene definitions form a cycle: "
                            + string.Join(" → ", chain.GetRange(first, chain.Count - first))
                            + ". No scene can be added until the parents are fixed.");
                    }
                }
            }
        }

        /// <summary>定義の表を作る。親の鎖に循環が無い事を、先に確かめておく事（ここは親へ再帰する）。</summary>
        private KernelDefinitions ReadDefinitions(Dictionary<string, int> names, List<SceneResource> resources)
        {
            var definitions = new List<KernelDefinition>();
            foreach (SceneResource resource in _map.RegisteredResources)
            {
                Visit(resource);
            }

            return new KernelDefinitions(definitions);

            // 親を先に並べる。SceneResource は UnityEngine.Object なので、破棄済みを通さない。
            void Visit(SceneResource resource)
            {
                if (resource == null || names.ContainsKey(resource.Identity))
                {
                    return;
                }

                SceneResource? parent = resource.Parent;
                if (parent != null)
                {
                    Visit(parent);
                }

                names.Add(resource.Identity, definitions.Count);
                resources.Add(resource);
                definitions.Add(new KernelDefinition(
                    resource.Identity, parent != null ? parent.Identity : null, KindOf(resource, parent)));
            }
        }

        private static KernelChildKind KindOf(SceneResource resource, SceneResource? parent)
        {
            if (parent == null)
            {
                return KernelChildKind.Root;
            }

            // 親の一覧に無い子は、自動では作らない。
            foreach (SceneResource child in parent.Children)
            {
                if (child == resource)
                {
                    return resource.LoadType switch
                    {
                        LoadType.NecessaryAlways => KernelChildKind.Required,
                        LoadType.IncrementalAlways => KernelChildKind.Incremental,
                        _ => KernelChildKind.OnDemand,
                    };
                }
            }

            return KernelChildKind.OnDemand;
        }
    }
}
