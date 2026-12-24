#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using R3;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// NecessaryAlways の群。親の無い世代か、LoadType が NecessaryAlways でない世代を根に、その NecessaryAlways の子を推移的に含む。
    /// NecessaryAlways の子は親の手順の中でロードされ、親の Ready は子の Ready を前提にするので、締切と取消は群ごとに決める。
    /// </summary>
    internal sealed class SceneGroup
    {
        private readonly CancellationTokenSource _cts = new();

        internal SceneGroup(SceneInstance root)
        {
            Root = root;
            Members.Add(root);
        }

        /// <summary>群の根。群の需要と撤去の印は根で数える。</summary>
        internal SceneInstance Root { get; }

        /// <summary>根と、登録された NecessaryAlways の子孫。</summary>
        internal List<SceneInstance> Members { get; } = new(2);

        /// <summary>群の PreLoad が見る取消。締切の後は発火しない。</summary>
        internal CancellationToken Token => _cts.Token;

        /// <summary>根の Unity ロードが始まった（誰の手順が始めたかに依らない）。以後、群は取り消さない。</summary>
        internal bool DeadlinePassed { get; set; }

        /// <summary>締切の前に取消を決めた。</summary>
        internal bool Canceled { get; private set; }

        /// <summary>群の取消の掃除の完了（掃除は群ごとに 1 回。手順と撤去はこれに合流する）。</summary>
        internal UniTaskCompletionSource? Cleanup { get; set; }

        /// <summary>群の生成の失敗の回収の完了（回収は群ごとに 1 回）。</summary>
        internal UniTaskCompletionSource? Reclaim { get; set; }

        /// <summary>群の生成を失敗させた最初の例外。</summary>
        internal Exception? Failure { get; set; }

        /// <summary>根でない NecessaryAlways の子の撤去で、群の Ready の後に始める物。</summary>
        internal List<SceneInstance>? DeferredMemberRemovals { get; set; }

        /// <summary>
        /// 取消を決める（閉じ始めの同期の区間。取消の callback はまだ走らせない）。締切の後は何もしない。
        /// 失敗の回収は取消済みの群にも呼ぶ（決定は 1 回）。
        /// </summary>
        internal void MarkCanceled()
        {
            if (DeadlinePassed)
            {
                return;
            }

            Canceled = true;
        }

        /// <summary>
        /// 決めた取消を PreLoad の token へ伝える（区間の後）。token に登録された Game の callback の例外は
        /// <see cref="AggregateException"/> で呼び手へ返る（呼び手が 1 つずつ記録する）。
        /// </summary>
        internal void FireCancel()
        {
            if (!Canceled || _cts.IsCancellationRequested)
            {
                return;
            }

            _cts.Cancel();
        }
    }

    // ─── Instances ───
    // 世代の台帳: 受理、生成の需要と取り下げ、回収の予約、Ready・service・Ended の公開、新しい入口（IScenes）。
    //
    // 状態の持ち主は Director だけである。SceneInstance・SceneRequest・SceneGroup は印と完了の source を持つだけで判定しない。
    // 判定の規則（需要と締切と予約）は SceneDemandPolicy が持ち、ここはその入力を数えて出力を適用する。
    //
    // 決着の順（どの決着でも同じ）: 世代の印（IsClosing・予約・原因）と需要を先に確定し、その後に要求と個体の完了の source を完了させる。
    // 完了の継続から同期に再入した操作は、確定した結果を変えない。

    public partial class SceneDirector : IScenes
    {
        /// <summary>その名前の最新の世代（終わっていない物）。受理済みで未登録の世代を含む。</summary>
        private readonly Dictionary<string, SceneInstance> _latest = new(StringComparer.Ordinal);

        /// <summary>
        /// 終わっていない全部の世代（受理済みで未登録の物、名前の最新でなくなった物を含む）。名前から最新を引く _latest と分ける。
        /// 閉鎖と親の撤去は、最新でなくなった未登録の世代（通過待ちのまま次の世代に名前を譲った物）もここから終える。
        /// </summary>
        private readonly List<SceneInstance> _live = new();

        /// <summary>需要を数える要求（未決着の要求と、成功で決着した後も Ready の前の世代への需要を保つ要求）。</summary>
        private readonly List<SceneRequest> _requests = new();

        private long _sequence;
        private int _runningBuilds;

        /// <summary>要求の生成の設定。個体を作った要求の物だけが効く。</summary>
        private sealed class BuildOptions
        {
            public SceneContext? Context;
            public IProgress<SceneLoadProgress>? Progress;
            public int Priority = 100;
            public TelemetryLevel TelemetryLevel = TelemetryLevel.Summary;
            public SceneInstance? BoundParent;

            /// <summary>旧い入口の先発が SceneLoad の span と表示を持つ（世代の手順は span を作らない）。</summary>
            public bool LegacyOwnsTelemetry;

            /// <summary>生成の前に待つ先発の表示。結果が例外なら、その例外で世代を止める。</summary>
            public UniTask<Exception?>? BeforeBody;
        }

        // ─── IScenes ───

        /// <inheritdoc />
        Observable<SceneEvent> IScenes.Events => _sceneEventSubject;

        /// <inheritdoc />
        public SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            if (!_closed && _sceneResourceMap.GetSceneResource(identity) == null)
            {
                throw new ArgumentException("SceneResource not found: " + identity, nameof(identity));
            }

            return Admit(identity, null, legacy: false, ct, ToBuildOptions(options, null));
        }

        /// <inheritdoc />
        public SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            var parentInstance = OwnInstance(parent, nameof(parent));
            if (!_closed)
            {
                var resource = _sceneResourceMap.GetSceneResource(identity);
                // SceneResource は UnityEngine.Object。破棄済みを ?. で素通しさせない。
                if (resource == null)
                {
                    throw new ArgumentException("SceneResource not found: " + identity, nameof(identity));
                }

                var resourceParent = resource.Parent;
                if (resourceParent == null || !string.Equals(resourceParent.Identity, parentInstance.Identity, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "'" + identity + "' is not a direct child of '" + parentInstance.Identity + "'.", nameof(identity));
                }
            }

            return Admit(identity, parentInstance, legacy: false, ct, ToBuildOptions(options, parentInstance));
        }

        /// <inheritdoc />
        public SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            return RemoveInstance(OwnInstance(scene, nameof(scene)), ct, options?.TelemetryLevel ?? TelemetryLevel.Summary);
        }

        /// <inheritdoc />
        public SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            var found = FindLatest(identity);
            if (found == null)
            {
                var none = new SceneRemoval(null, ct);
                if (_closed)
                {
                    none.CompleteClosed();
                }
                else
                {
                    none.Complete(new SceneEnd(SceneEndReason.None, false, null));
                }

                return none;
            }

            return RemoveInstance(found, ct, options?.TelemetryLevel ?? TelemetryLevel.Summary);
        }

        /// <inheritdoc />
        public ISceneInstance? Find(string identity)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            return FindLatest(identity);
        }

        private static BuildOptions ToBuildOptions(SceneAddOptions? options, SceneInstance? boundParent)
            => new()
            {
                Context = options?.Context,
                Progress = options?.Progress,
                Priority = options?.Priority ?? 100,
                TelemetryLevel = options?.TelemetryLevel ?? TelemetryLevel.Summary,
                BoundParent = boundParent,
            };

        /// <summary>この Director が作った個体か。別の Director の個体や偽の実装は、名前で引き直さずに引数の誤りにする。</summary>
        private SceneInstance OwnInstance(ISceneInstance scene, string parameterName)
        {
            if (scene is SceneInstance instance && ReferenceEquals(instance.Owner, this))
            {
                return instance;
            }

            throw new ArgumentException("The scene instance was not created by this SceneDirector.", parameterName);
        }

        private SceneInstance? FindLatest(string identity)
            => _kernelWiring != null ? _kernelWiring.FindLatest(identity)
                : _latest.TryGetValue(identity, out var latest) && !latest.IsEnded ? latest : null;

        // ─── 受理 ───

        /// <summary>
        /// 要求を同期に受理する。同じ名前の世代が生きていて合流を閉じていなければ合流し、無ければ新しい世代を作って生成の手順を始める。
        /// 受理しない要求は Rejected で返し、個体を作らない。
        /// </summary>
        private SceneRequest Admit(string identity, SceneInstance? boundParent, bool legacy, CancellationToken ct, BuildOptions options)
        {
            if (_kernelWiring != null)
            {
                return _kernelWiring.Admit(identity, boundParent, legacy, ct, options);
            }

            if (_closed)
            {
                return Rejected(identity, legacy, ct, SceneRejectReason.DirectorClosed, null);
            }

            // 指した親の祖先の鎖に、閉じ始めた世代か隔離した世代があれば受理しない（直接の親だけを見ない。N1）。
            if (boundParent != null && !CanAttachUnder(boundParent, out var boundBlock))
            {
                return Rejected(identity, legacy, ct, boundBlock, boundBlock == SceneRejectReason.ReleaseFailed ? FirstReleaseFailureInChain(boundParent) : null);
            }

            // 同じ名前の前の世代が実体の解放の失敗で隔離されていれば、通過を待つと止まるので世代を作らない。
            if (_currentScenes.TryGetValue(identity, out var residue) && residue.Lifetime.ReleaseFailure != null)
            {
                return Rejected(identity, legacy, ct, SceneRejectReason.ReleaseFailed, residue.Lifetime.ReleaseFailure);
            }

            var generation = FindLatest(identity);
            var created = false;
            if (generation == null || generation.IsClosing)
            {
                // 名前だけの Add は、定義の祖先の鎖を各名前の最新の世代で解決する（§4.3）。閉じ始めて終わっていない祖先の下は拒み、
                // 隔離された祖先の下は ReleaseFailed で拒む。直接の親の名前の最新が旧い世代の通過を待つ次の世代なら、その世代に結ぶ。
                SceneInstance? nameParent = null;
                if (boundParent == null)
                {
                    var block = ResolveNameOnlyParent(identity, out nameParent, out var saved);
                    if (block != SceneRejectReason.None)
                    {
                        return Rejected(identity, legacy, ct, block, saved);
                    }
                }

                if (boundParent == null && nameParent != null && !nameParent.IsRegistered)
                {
                    // 次の世代 P' に結ぶ。子の生成は P' の OnStabled の後（親を指した要求で、親が Active でない時と同じ順）。
                    options.BoundParent = nameParent;
                }

                generation = new SceneInstance(this, identity, ++_sequence);
                generation.BindParentIfKnown(boundParent ?? nameParent);
                if (!generation.IsParentBound)
                {
                    // 名前だけの Add で、親がまだ Active でない（ロード中・未登録）。手順が合流する生きた祖先を受理の時点で閉包へ足し、
                    // 下の需要の評価で祖先の撤去の予約（締切の後に需要が 0 になった印）を解く（§4.4 の表の 7）。
                    AddLiveAncestorsToLineage(generation);
                }

                _latest[identity] = generation;
                _live.Add(generation);
                created = true;
            }

            var request = new SceneRequest(identity, generation, legacy, ct);
            _requests.Add(request);
            if (!legacy)
            {
                generation.HasNewRequest = true;
            }
            if (created)
            {
                generation.Build = new UniTaskCompletionSource();
            }

            if (generation.HasReachedReady)
            {
                // 既に Ready の個体へ合流した（T17）。結果は同期に決まる。
                SettleReady(request);
                request.Publish();
                return request;
            }

            request.Director = this;
            if (ct.CanBeCanceled)
            {
                if (ct.IsCancellationRequested)
                {
                    Withdraw(request);
                }
                else
                {
                    request.Registration = ct.Register(static state => ((SceneRequest)state!).WithdrawCallback(), request);
                }
            }

            // 需要の印を受理の時点で直す（締切の後・Ready の前の予約を解く。T4）。
            EvaluateClosure(generation);

            if (created)
            {
                RunGeneration(generation, options).Forget();
            }

            return request;
        }

        private SceneRequest Rejected(string identity, bool legacy, CancellationToken ct, SceneRejectReason reason, Exception? saved)
        {
            var request = new SceneRequest(identity, null, legacy, ct);
            request.Fix(SceneAddOutcome.RejectedWith(reason, saved));
            request.Publish();
            return request;
        }

        /// <summary>
        /// 名前だけの Add の祖先の鎖を、定義の祖先の各名前の最新の世代で解決する（受理の時点、同期）。
        /// 鎖の中の最新の世代が閉じ始めて終わっていなければ ParentLeaving、名前が隔離されていれば ReleaseFailed で拒む。
        /// 拒まない時、結ぶ親（直接の親の名前の最新が、撤去・取消に進んでいない Active な組か、旧い世代の通過を待つ次の世代）を返す。
        /// 祖先がまだ居なければ結ばない（手順が祖先を作る。C11 の「居ない時は祖先を作る」）。
        /// </summary>
        private SceneRejectReason ResolveNameOnlyParent(string identity, out SceneInstance? parent, out Exception? saved)
        {
            parent = null;
            saved = null;
            var resource = _sceneResourceMap.GetSceneResource(identity);
            // SceneResource は UnityEngine.Object。破棄済みを ?. で素通しさせない。
            if (resource == null)
            {
                return SceneRejectReason.None;
            }

            var direct = true;
            for (var ancestor = resource.Parent; ancestor != null; ancestor = ancestor.Parent)
            {
                var latest = FindLatest(ancestor.Identity);
                _currentScenes.TryGetValue(ancestor.Identity, out var ancestorPair);
                if (latest == null)
                {
                    // 最新が隔離されて終わっている名前（組は辞書に残る）。
                    if (ancestorPair != null && ancestorPair.Lifetime.ReleaseFailure is { } releaseFailure)
                    {
                        saved = releaseFailure;
                        return SceneRejectReason.ReleaseFailed;
                    }

                    direct = false;
                    continue;
                }

                if (latest.IsClosing)
                {
                    return SceneRejectReason.ParentLeaving;
                }

                if (direct)
                {
                    if (latest.IsRegistered)
                    {
                        if (ancestorPair != null
                            && ReferenceEquals(ancestorPair.Lifetime, latest)
                            && ancestorPair.SceneBase.Lifecycle.IsActive
                            && !IsLeaving(ancestorPair))
                        {
                            parent = latest;
                        }
                    }
                    else if (ancestorPair != null && !ReferenceEquals(ancestorPair.Lifetime, latest))
                    {
                        // 旧い世代の通過を待つ次の世代 P'。名前で引き直さず、この世代の参照に結ぶ。
                        parent = latest;
                    }
                }

                direct = false;
            }

            return SceneRejectReason.None;
        }

        /// <summary>parent の祖先の鎖で最初に見つかる隔離した世代の解放の例外。</summary>
        private static Exception? FirstReleaseFailureInChain(SceneInstance parent)
        {
            for (var node = parent; node != null; node = node.ParentCore)
            {
                if (node.ReleaseFailure != null)
                {
                    return node.ReleaseFailure;
                }
            }

            return null;
        }

        /// <summary>
        /// 定義上の祖先のうち、今その名前で生きていて合流を閉じていない世代を閉包へ足す。手順はこれらの組に合流する
        /// （閉じ始めた祖先の下の受理は、受理の時点で拒んでいる）。
        /// </summary>
        private void AddLiveAncestorsToLineage(SceneInstance generation)
        {
            var resource = _sceneResourceMap.GetSceneResource(generation.Identity);
            // SceneResource は UnityEngine.Object。破棄済みを ?. で素通しさせない。
            if (resource == null)
            {
                return;
            }

            for (var parent = resource.Parent; parent != null; parent = parent.Parent)
            {
                var ancestor = FindLatest(parent.Identity);
                if (ancestor != null && !ancestor.IsClosing)
                {
                    generation.AddLineage(ancestor);
                }
            }
        }

        /// <summary>
        /// 手順が祖先を選んだ・作った時に閉包へ足す。足した祖先の群が撤去の予約（締切の後に需要が 0）を持っていれば、
        /// 新しい需要で解けるかを評価し直す（閉包が受理の後に広がった時も、表の 7 を受理の時と同じに当てる）。
        /// </summary>
        private void ExtendLineage(SceneInstance? owner, SceneInstance ancestor)
        {
            if (owner == null || !owner.AddLineage(ancestor) || _closed)
            {
                return;
            }

            var root = GroupRootOf(ancestor);
            if (root.Reserved)
            {
                EvaluateDemand(root);
            }
        }

        // ─── 取り下げ ───

        /// <summary>要求の token の取消。決着済みなら何もしない（T6）。旧い入口の token は、対象の群の締切の後は需要を外さない。</summary>
        internal void Withdraw(SceneRequest request)
        {
            if (_kernelWiring != null)
            {
                _kernelWiring.Withdraw(request);
                return;
            }

            if (request.IsSettled || _closed)
            {
                return;
            }

            var instance = request.InstanceCore!;
            if (request.Legacy && instance.Group is { DeadlinePassed: true })
            {
                return;
            }

            request.Fix(SceneAddOutcome.Withdrawn(instance));
            request.HoldsDemand = false;
            _requests.Remove(request);
            request.Registration.Dispose();

            // 世代の印と需要を確定してから、要求の完了を知らせる（P1）。
            EvaluateClosure(instance);
            request.Publish();
        }

        // ─── 需要 ───

        /// <summary>
        /// 世代 x の需要の数。x を閉包に含む未決着の要求と、成功で決着した後も需要を保つ要求の数。
        /// IncrementalAlways の子は、親の世代が生きていて撤去に進んでいない間は 1 つの需要を持つ。
        /// </summary>
        private int CountDemand(SceneInstance x)
        {
            var count = 0;
            for (var i = 0; i < _requests.Count; i++)
            {
                var request = _requests[i];
                var target = request.InstanceCore;
                if (target != null && IsInClosure(target, x))
                {
                    count++;
                }
            }

            if (IsIncrementalChild(x) && x.ParentCore is { IsClosing: false, IsEnded: false })
            {
                count++;
            }

            return count;
        }

        private bool IsIncrementalChild(SceneInstance x)
        {
            var resource = _sceneResourceMap.GetSceneResource(x.Identity);
            return resource != null && resource.Parent != null && resource.LoadType == LoadType.IncrementalAlways;
        }

        /// <summary>
        /// x が要求の対象 target の閉包（target・解決した祖先の列・それらの NecessaryAlways / IncrementalAlways の子孫）に入るか。
        /// 需要は群の根で数えるので、ここでは target とその祖先の列に x があるかを見る。
        /// </summary>
        private static bool IsInClosure(SceneInstance target, SceneInstance x)
        {
            for (var node = target; node != null; node = node.ParentCore)
            {
                if (ReferenceEquals(node, x))
                {
                    return true;
                }
            }

            var lineage = target.Lineage;
            if (lineage != null)
            {
                for (var i = 0; i < lineage.Count; i++)
                {
                    if (ReferenceEquals(lineage[i], x))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>要求の対象の閉包に入る全部の群を評価し直す。</summary>
        private void EvaluateClosure(SceneInstance target)
        {
            _kernelWiring?.OldPath(nameof(EvaluateClosure));
            var visited = new List<SceneInstance>(4);
            for (var node = target; node != null; node = node.ParentCore)
            {
                EvaluateOnce(node, visited);
            }

            var lineage = target.Lineage;
            if (lineage != null)
            {
                for (var i = 0; i < lineage.Count; i++)
                {
                    EvaluateOnce(lineage[i], visited);
                }
            }
        }

        /// <summary>
        /// 需要を数える群の根。登録された世代は自分の群の根。まだ登録されていない NecessaryAlways の子の世代は、生きている親の世代の群の根
        /// （登録の時にその群へ入り、親の需要が群の需要になる。親への要求の閉包は NecessaryAlways の子を含む）。親が居なければ自分。
        /// </summary>
        private SceneInstance GroupRootOf(SceneInstance node)
        {
            for (var depth = 0; depth < 32; depth++)
            {
                if (node.Group != null)
                {
                    return node.Group.Root;
                }

                var resource = _sceneResourceMap.GetSceneResource(node.Identity);
                // SceneResource は UnityEngine.Object。破棄済みを ?. で素通しさせない。
                if (resource == null || resource.LoadType != LoadType.NecessaryAlways || resource.Parent == null)
                {
                    return node;
                }

                var parent = node.ParentCore ?? FindLatest(resource.Parent.Identity);
                if (parent == null || parent.IsClosing || parent.HasReachedReady)
                {
                    // 親が居ない・閉じ始めた・生成を終えた（作り直す子は自分の群の根になる）。
                    return node;
                }

                node = parent;
            }

            return node;
        }

        private void EvaluateOnce(SceneInstance node, List<SceneInstance> visited)
        {
            var own = node.Group?.Root ?? node;
            EvaluateRootOnce(own, visited);
            var tree = GroupRootOf(node);
            if (!ReferenceEquals(tree, own))
            {
                EvaluateRootOnce(tree, visited);
            }
        }

        private void EvaluateRootOnce(SceneInstance root, List<SceneInstance> visited)
        {
            if (visited.Contains(root))
            {
                return;
            }

            visited.Add(root);
            EvaluateDemand(root);
        }

        /// <summary>群の根の需要を SceneDemandPolicy で判定し、出力を適用する（Ready の前の世代だけ）。</summary>
        private void EvaluateDemand(SceneInstance root)
        {
            if (_closed || root.IsEnded || root.HasReachedReady)
            {
                return;
            }

            var group = root.Group;
            var demand = CountDemand(root);
            if (group == null)
            {
                // 未登録の NecessaryAlways の子は、登録の時に入る親の群の需要も持つ（木が求める子を外部の取り下げで止めない。N3）。
                var tree = GroupRootOf(root);
                if (!ReferenceEquals(tree, root))
                {
                    demand += CountDemand(tree);
                }
            }

            var decision = SceneDemandPolicy.Decide(new SceneDemandPolicy.Input(
                closed: false,
                failed: group?.Failure != null,
                deadlinePassed: group?.DeadlinePassed ?? false,
                rootReady: false,
                demand: demand,
                removalMarked: root.RemovalMarked,
                reserved: root.Reserved));

            switch (decision)
            {
                case SceneDemandPolicy.Action.CancelNow:
                    var reason = root.RemovalMarked ? root.DecidedReason ?? SceneEndReason.Removed : SceneEndReason.Withdrawn;
                    if (group == null)
                    {
                        CloseUnregistered(root, reason);
                    }
                    else
                    {
                        CancelGroup(group, reason);
                    }

                    break;
                case SceneDemandPolicy.Action.Reserve:
                    root.Reserved = true;
                    break;
                case SceneDemandPolicy.Action.Unreserve:
                    root.Reserved = false;
                    break;
            }
        }

        /// <summary>
        /// 未登録の世代の合流を閉じ、原因を決める。生成の手順が次の確認点で終える。この世代を祖先に持つ受理済みの世代も閉じる。
        /// </summary>
        private void CloseUnregistered(SceneInstance instance, SceneEndReason reason)
        {
            _kernelWiring?.OldPath(nameof(CloseUnregistered));
            instance.DecideReason(reason);
            CloseSubtreeOf(instance);
        }

        /// <summary>
        /// 締切の前の群の取消を決める。根は reason、NecessaryAlways の子は Withdrawn なら Withdrawn、それ以外は ParentRemoved。
        /// 閉じ始めの同期の区間で、群の member と、その部分木（子孫の別の群、未登録の世代、Lineage だけの受理）の印と決着の値を確定し、
        /// 区間の後で取消の callback と掃除を始める。掃除は群ごとに 1 つの flow が行い、生成の手順はそれに合流する。
        /// </summary>
        private void CancelGroup(SceneGroup group, SceneEndReason reason)
        {
            _kernelWiring?.OldPath(nameof(CancelGroup));
            if (group.Canceled || group.DeadlinePassed || _closed)
            {
                return;
            }

            // (A) 閉じ始めの同期の区間。
            var memberReason = reason == SceneEndReason.Withdrawn ? SceneEndReason.Withdrawn : SceneEndReason.ParentRemoved;
            for (var i = 0; i < group.Members.Count; i++)
            {
                var member = group.Members[i];
                member.DecideReason(ReferenceEquals(member, group.Root) ? reason : memberReason);
                member.MarkClosingQuietly();
            }

            group.MarkCanceled();
            // 部分木は群の根で閉じる（NecessaryAlways の子は根の部分木の member）。
            var plan = PlanSubtreeClose(new List<SceneInstance>(1) { group.Root });

            // (B) 観測と外部の code。
            for (var i = 0; i < group.Members.Count; i++)
            {
                group.Members[i].MarkClosing();
            }

            RunSubtreeClosePlan(plan);
            FireGroupCancel(group);
            CleanupCanceledGroupAsync(group).Forget();
        }

        // ─── Ready の公開 ───

        /// <summary>
        /// 個体の OnStabled が例外なく戻った時に呼ぶ。外部の code を呼ばない同期の区間で Ready・撤去の判定・要求の結果を確定し、
        /// その後に観測（通知・継続）を行い、決めた撤去を Ready の手順の外の flow として始める。
        /// Ready の成立は、その時点で撤去の所有が無く、辞書のその名前の組であり、閉鎖されていない時だけ。
        /// </summary>
        private void CompleteReady(ScenePair pair)
        {
            _kernelWiring?.OldPath(nameof(CompleteReady));
            ThrowIfClosed();
            var instance = pair.Lifetime;
            if (!IsCurrent(pair) || pair.Claim != null || instance.IsEnded || instance.HasReachedReady)
            {
                return;
            }

            // 閉じている祖先の部分木に入った世代は Ready に達しない。祖先の撤去の flow が Active に着いた所で引き取る
            // （Ready を待って外すと、この世代の OnStabled が祖先の撤去を await した時に止まる。N7）。要求は終端で NotReady に決着する。
            if (instance.ClosedByAncestor)
            {
                return;
            }

            // 1. Ready を固定する。
            instance.FixReady();

            // 2. 保留・回収の予約・需要 0 の印を判定し、撤去を決めたら IsClosing を立てる（T4 の窓はここで閉じる）。
            var removal = SceneDemandPolicy.Decide(new SceneDemandPolicy.Input(
                closed: false,
                failed: false,
                deadlinePassed: true,
                rootReady: true,
                demand: 0,
                removalMarked: instance.RemovalMarked || pair.ParentReclaim,
                reserved: instance.Reserved)) == SceneDemandPolicy.Action.RemoveAfterReady;
            if (removal)
            {
                instance.DecideReason(pair.ParentReclaim
                    ? SceneEndReason.ParentRemoved
                    : instance.RemovalMarked ? SceneEndReason.Removed : SceneEndReason.Withdrawn);
                instance.MarkClosing();
            }

            // 3. この個体を待つ全部の要求の結果を Ready に固定する。
            var settled = new List<SceneRequest>();
            for (var i = 0; i < _requests.Count; i++)
            {
                var request = _requests[i];
                if (!request.IsSettled && ReferenceEquals(request.InstanceCore, instance))
                {
                    request.Fix(SceneAddOutcome.Ready(instance));
                    request.Registration.Dispose();
                    settled.Add(request);
                }
            }

            ReleaseHeldDemands();
            ChooseLegacyDriver(instance, settled);

            // ── 観測 ──
            // 観測の間の Remove は合流を閉じるだけで、撤去は 6 で始める（通知・継続の途中で PreUnloading へ進めない）。
            instance.PublishingReady = true;
            try
            {
                // 4. Ready の通知。
                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.Ready, pair.Identity, SceneState.Stable, 0, instance));

                // 5. WhenReady と要求の完了。
                instance.PublishReady();
                for (var i = 0; i < settled.Count; i++)
                {
                    settled[i].Publish();
                }
            }
            finally
            {
                instance.PublishingReady = false;
            }

            if (_closed)
            {
                return;
            }

            // 6. 決めた撤去と、観測の間に来た Remove・旧い Unload を Ready の手順の外で始める。NecessaryAlways の子は、群の根が
            // Ready に達するか終わるまで遅らせる（親の OnLoaded は子が居る前提）。観測の間の旧い Unload は保留の印（RemovalMarked）で
            // 来るので、保留と同じく Ready の後の撤去で外す。
            var group = instance.Group;
            if (removal || instance.RemoveAfterReady || instance.RemovalMarked)
            {
                if (IsWaitingForGroupRoot(instance))
                {
                    AddDeferredMemberRemoval(group!, instance);
                }
                else
                {
                    StartRemovalAfterReady(pair, removal || !instance.RemoveAfterReady);
                }
            }

            // 群の根が Ready に達したら、遅らせた子の撤去を始める。
            if (group != null && ReferenceEquals(group.Root, instance) && group.DeferredMemberRemovals != null)
            {
                var deferred = group.DeferredMemberRemovals;
                group.DeferredMemberRemovals = null;
                for (var i = 0; i < deferred.Count; i++)
                {
                    if (_currentScenes.TryGetValue(deferred[i].Identity, out var memberPair)
                        && ReferenceEquals(memberPair.Lifetime, deferred[i])
                        && !IsLeaving(memberPair)
                        && !deferred[i].ClosedByAncestor)
                    {
                        StartRemovalAfterReady(memberPair, !deferred[i].RemoveAfterReady);
                    }
                }
            }
        }

        /// <summary>群の根の Ready を待つ子の撤去に足す（同じ個体を 2 回は足さない）。</summary>
        private static void AddDeferredMemberRemoval(SceneGroup group, SceneInstance instance)
        {
            var list = group.DeferredMemberRemovals ??= new List<SceneInstance>();
            if (!list.Contains(instance))
            {
                list.Add(instance);
            }
        }

        /// <summary>
        /// Ready に達した個体の撤去を、今は始めず Ready の後へ遅らせるか（新しい入口の Remove と旧い Unload の共通の判定）。
        /// Ready の公開の観測の最中か、群の根でない NecessaryAlways の子で群の根がまだ Ready に達していない時。
        /// </summary>
        private static bool ShouldDeferReadyRemoval(SceneInstance instance)
            => instance.PublishingReady || IsWaitingForGroupRoot(instance);

        /// <summary>群の根でない NecessaryAlways の子で、群の根がまだ Ready に達しておらず終わってもいない。</summary>
        private static bool IsWaitingForGroupRoot(SceneInstance instance)
            => instance.Group is { } group
               && !ReferenceEquals(group.Root, instance)
               && !group.Root.HasReachedReady
               && !group.Root.IsEnded;

        /// <summary>
        /// Ready の後の撤去を始める。保留・回収の予約・需要 0 で決めた撤去は Ready の後の撤去（旧い要求はその終わりを待つ）、
        /// 新しい入口の Remove を遅らせた物は Remove の撤去（SceneUnload の span を持つ）で行う。
        /// </summary>
        private void StartRemovalAfterReady(ScenePair pair, bool decidedByPolicy)
        {
            // 撤去の予約はここで消費する。以後の待ち手は実行中の撤去（所有）に合流し、その撤去が失敗して開き直した後の
            // Remove は新しい撤去を始める（予約が残ると AlreadyDeferred で所有者の無いまま待つ）。
            pair.Lifetime.RemoveAfterReady = false;
            pair.PendingUnload = false;
            if (decidedByPolicy)
            {
                StartReadyRemoval(pair);
            }
            else
            {
                RemoveForRemovalAsync(pair).Forget();
            }
        }

        /// <summary>
        /// Ready に固定した旧い要求のうち、後処理を行う 1 つを選ぶ（この世代を作った旧い先発を優先し、居なければ最初の旧い要求）。
        /// 先発が新しい入口でも、旧い要求があれば後処理の担い手が決まる。
        /// </summary>
        private static void ChooseLegacyDriver(SceneInstance instance, List<SceneRequest> settled)
        {
            if (instance.LegacyDriver != null)
            {
                return;
            }

            SceneRequest? driver = null;
            for (var i = 0; i < settled.Count; i++)
            {
                var request = settled[i];
                if (!request.Legacy)
                {
                    continue;
                }

                if (ReferenceEquals(request, instance.LegacyCreator))
                {
                    driver = request;
                    break;
                }

                driver ??= request;
            }

            if (driver != null)
            {
                instance.LegacyDriver = driver;
                instance.LegacyCompletion = new UniTaskCompletionSource();
            }
        }

        /// <summary>
        /// Ready の後の撤去（保留の消費・回収の予約）。片付けの例外は撤去の中で記録して進み、実体の解放の失敗は ReleaseFailed の終端に
        /// なるので、撤去は個体を必ず終える。旧い要求は終わりの後に部分木の解放の失敗を元の例外で受ける。
        /// </summary>
        private void StartReadyRemoval(ScenePair pair)
        {
            _kernelWiring?.OldPath(nameof(StartReadyRemoval));
            pair.PendingUnload = false;
            // 合流者と旧い入口の要求が同時に待てるよう、完了だけを source で配る。
            var done = new UniTaskCompletionSource();
            pair.Lifetime.ReadyRemoval = done.Task;
            RunReadyRemoval(pair, done).Forget();
        }

        private async UniTaskVoid RunReadyRemoval(ScenePair pair, UniTaskCompletionSource done)
        {
            // 新しい入口の Remove が締切の後・Ready の前に印を立てた撤去は、その Remove の撤去として SceneUnload の span
            // （Completed / Failed）をその Remove の水準で書く。旧い Unload の保留と政策で決めた撤去は今のまま span を持たない。
            var writesSpan = false;
            TelemetrySpan? span = null;
            var memBefore = default(RuntimeTelemetryMemorySnapshot);
            var success = false;
            try
            {
                // Ready の手順はこの撤去を await しない（手順の最後で始めて、手順はそのまま戻る）。
                if (!_closed && IsCurrent(pair))
                {
                    if (pair.Lifetime.RemoveTelemetryLevel != null)
                    {
                        writesSpan = true;
                        span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneUnload, null);
                        memBefore = span.HasValue ? CaptureTelemetryMemory() : default;
                    }

                    pair.ParentReclaim = false;
                    await RemoveScene(pair);
                    success = FirstSubtreeFailure(pair.Lifetime) == null;
                }
            }
            catch (Exception ex)
            {
                // 閉鎖と、Framework の想定外の失敗。後者で個体が終わらなければ、待ち手を止めないよう例外で決着させる。
                LogUnlessClosed(ex);
                if (!_closed && !pair.Lifetime.IsEnded)
                {
                    FailRemovals(pair.Lifetime, ex);
                }
            }
            finally
            {
                if (writesSpan && !(_closed && !success))
                {
                    FinishRemoveTelemetry(span, memBefore, pair.Lifetime, success);
                }

                done.TrySetResult();
            }
        }

        /// <summary>
        /// 成功で決着した要求が保つ需要のうち、閉包の全部が Ready に達するか終わった物を外す。
        /// 需要が減った閉包は評価し直す（締切の後・Ready の前の世代の予約）。
        /// </summary>
        private void ReleaseHeldDemands()
        {
            List<SceneInstance>? released = null;
            for (var i = _requests.Count - 1; i >= 0; i--)
            {
                var request = _requests[i];
                if (!request.IsSettled)
                {
                    continue;
                }

                if (request.Status != SceneRequestStatus.Ready || IsClosureSettled(request.InstanceCore!))
                {
                    request.HoldsDemand = false;
                    _requests.RemoveAt(i);
                    (released ??= new List<SceneInstance>()).Add(request.InstanceCore!);
                }
                else
                {
                    request.HoldsDemand = true;
                }
            }

            if (released == null || _closed)
            {
                return;
            }

            for (var i = 0; i < released.Count; i++)
            {
                EvaluateClosure(released[i]);
            }
        }

        private static bool IsClosureSettled(SceneInstance target)
        {
            for (var node = target; node != null; node = node.ParentCore)
            {
                if (!node.HasReachedReady && !node.IsEnded)
                {
                    return false;
                }
            }

            var lineage = target.Lineage;
            if (lineage != null)
            {
                for (var i = 0; i < lineage.Count; i++)
                {
                    if (!lineage[i].HasReachedReady && !lineage[i].IsEnded)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // ─── 終わりの公開 ───

        /// <summary>
        /// 個体の終わりを公開する（Fix の後に呼ぶ）。この個体を待つ未決着の要求を NotReady に固定し、需要を評価し直してから、
        /// 個体・要求・Remove の待ち手へ知らせる。
        /// </summary>
        private void PublishEnd(SceneInstance instance)
        {
            _kernelWiring?.OldPath(nameof(PublishEnd));
            if (!instance.IsEnded)
            {
                return;
            }

            // 終端は、この世代を member に持つ全部の drain の数を、外部の code より先に 1 回だけ減らす。
            NotifyDrainsTerminal(instance);

            // 終端した世代は drain に数えられる事も、自分の drain を待つ事もない。撤去・取消の掃除・回収のどの経路で終わっても、
            // ここで drain との相互参照を外す（終わった個体を利用者が保持しても、完了した drain が旧い枝の個体群を保持しない）。
            // 撤去の flow が待っている drain は flow の局所の参照で生き、外しても待ちは変わらない。
            instance.Drains = null;
            DetachDrain(instance);

            var end = instance.End!.Value;
            List<SceneRequest> settled;
            if (end.Reason == SceneEndReason.ReleaseFailed)
            {
                // 解放の失敗で終わった個体の Ready の前の要求は、Ready に達しなかった原因（回収なら Failed）と解放の例外で決着する。
                var decided = instance.DecidedReason ?? SceneEndReason.Removed;
                settled = SettleNotReady(
                    instance,
                    new SceneEnd(decided, false, decided == SceneEndReason.Failed ? instance.Failure : null),
                    instance.ReleaseFailure);
            }
            else
            {
                settled = SettleNotReady(instance, end, null);
            }
            if (_latest.TryGetValue(instance.Identity, out var latest) && ReferenceEquals(latest, instance))
            {
                _latest.Remove(instance.Identity);

                // 終わった世代の前の個体が辞書に生きて残っていれば、その名前の最新へ戻す（生きた個体を Find から消さない）。
                if (_currentScenes.TryGetValue(instance.Identity, out var livePair)
                    && !ReferenceEquals(livePair.Lifetime, instance)
                    && !livePair.Lifetime.IsEnded)
                {
                    _latest[instance.Identity] = livePair.Lifetime;
                }
            }

            _live.Remove(instance);

            // 終わった NecessaryAlways の子を、生き続ける群から外す（往復で群の member が増え続けない）。
            if (instance.Group is { } group && !ReferenceEquals(group.Root, instance))
            {
                group.Members.Remove(instance);
            }

            if (!_closed)
            {
                for (var i = 0; i < settled.Count; i++)
                {
                    EvaluateClosure(settled[i].InstanceCore!);
                }

                ReleaseHeldDemands();
            }

            instance.Publish();
            for (var i = 0; i < settled.Count; i++)
            {
                settled[i].Publish();
            }

            // Remove の待ち手は、この世代の部分木の結果の確定で決着する（個体の終端とは別の時点）。この終端で確定する祖先の結果も見る。
            SettleRemovalsWhenReady(instance);
            if (!_closed)
            {
                TrySettleResults();
            }
        }

        /// <summary>この個体を待つ未決着の要求を NotReady に固定する（観測はまだ）。新しい入口の要求の失敗は個体ごとに 1 回ログする。</summary>
        private List<SceneRequest> SettleNotReady(SceneInstance instance, SceneEnd end, Exception? cleanupFailure)
        {
            var settled = new List<SceneRequest>();
            var notReadyEnd = new SceneEnd(end.Reason, false, end.Failure);
            for (var i = _requests.Count - 1; i >= 0; i--)
            {
                var request = _requests[i];
                if (request.IsSettled || !ReferenceEquals(request.InstanceCore, instance))
                {
                    continue;
                }

                if (instance.HasReachedReady)
                {
                    // Ready の後の終わり（閉鎖を含む）。結果は Ready（ReachedReady = true の個体を返す）。
                    request.Fix(SceneAddOutcome.Ready(instance));
                }
                else
                {
                    request.Fix(SceneAddOutcome.NotReady(instance, notReadyEnd, cleanupFailure));
                    if (!request.Legacy && (end.Reason == SceneEndReason.Failed || cleanupFailure != null))
                    {
                        LogFailureOnce(instance, end.Failure);
                    }
                }

                request.Registration.Dispose();
                _requests.RemoveAt(i);
                settled.Add(request);
            }

            return settled;
        }

        /// <summary>
        /// 撤去の flow が Framework の想定外の失敗で個体を終えられずに戻った時だけ、その個体の Remove の待ち手を例外で決着させる
        /// （待ち手を止めない）。片付けの例外と実体の解放の失敗では呼ばない（どちらも個体は終端に着く）。
        /// </summary>
        private static void FailRemovals(SceneInstance instance, Exception failure)
        {
            var removals = instance.Removals;
            instance.Removals = null;
            if (removals == null)
            {
                return;
            }

            for (var i = 0; i < removals.Count; i++)
            {
                removals[i].Fail(failure);
            }
        }

        private void SettleReady(SceneRequest request)
        {
            request.Fix(SceneAddOutcome.Ready(request.InstanceCore!));
            _requests.Remove(request);
        }

        private void LogFailureOnce(SceneInstance instance, Exception? failure)
        {
            if (instance.FailureLogged || _closed)
            {
                return;
            }

            // 解放の例外（cleanupFailure）は、投げた所（回収・撤去の flow）が 1 回ログする。ここでは元の失敗だけを出す。
            // 同じ例外を複数の個体の失敗として報告する時（NecessaryAlways の子の段の失敗は祖先の失敗でもある）も、ログは例外ごとに 1 回。
            instance.FailureLogged = true;
            if (failure != null && !_loggedFailures.TryGetValue(failure, out _))
            {
                _loggedFailures.Add(failure, LoggedMark);
                Debug.LogException(failure);
            }
        }

        private static readonly object LoggedMark = new();

        /// <summary>ログした生成の失敗（例外ごとに 1 回）。例外を保持しない。</summary>
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Exception, object> _loggedFailures = new();

        /// <summary>未登録のまま終わる世代を終える（登録の前の取り下げ・親の撤去・失敗・閉鎖）。</summary>
        private void EndUnregistered(SceneInstance instance, SceneEndReason reason)
        {
            _kernelWiring?.OldPath(nameof(EndUnregistered));
            if (instance.IsEnded || instance.IsRegistered)
            {
                return;
            }

            instance.DecideReason(reason);
            instance.Fix(_closed ? SceneLifetimeEnd.DirectorClosed : SceneLifetimeEnd.CancelCleanedUp);
            PublishEnd(instance);
        }

        // ─── Remove（新しい入口） ───

        /// <summary>
        /// 個体を外す。呼び出しの中で IsClosing を立て、await はその個体の Ended まで待つ。締切の前は取消、締切の後・Ready の前は
        /// 印を立てて Ready の後に撤去、Ready の後はすぐ撤去する。待ちの token は撤去の flow に渡さない。
        /// </summary>
        private SceneRemoval RemoveInstance(SceneInstance instance, CancellationToken ct, TelemetryLevel requestedLevel)
        {
            if (_kernelWiring != null)
            {
                return _kernelWiring.Remove(instance, ct);
            }

            var removal = new SceneRemoval(instance, ct);
            if (_closed)
            {
                removal.CompleteClosed();
                return removal;
            }

            (instance.Removals ??= new List<SceneRemoval>()).Add(removal);

            // 終わった世代（隔離した個体を含む）への Remove は、その世代の部分木の結果を返す（確定の前なら確定を待つ）。
            if (instance.IsEnded)
            {
                SettleRemovalsWhenReady(instance);
                return removal;
            }

            if (!instance.IsRegistered)
            {
                CloseUnregistered(instance, SceneEndReason.Removed);
                return removal;
            }

            if (!_currentScenes.TryGetValue(instance.Identity, out var pair) || !ReferenceEquals(pair.Lifetime, instance))
            {
                return removal;
            }

            if (instance.ClosedByAncestor)
            {
                // 閉じている祖先の撤去が外す。同じ撤去に合流し、この世代の部分木の結果を待つ（新しい executor を立てない）。
                WriteRemoveOutcome(instance, SceneUnloadOutcome.AlreadyUnloading, TelemetryLevel.Verbose);
                return removal;
            }

            if (IsLeaving(pair) || pair.SceneBase.Lifecycle.IsUnloadStarted)
            {
                // 既に撤去・取消へ進んでいる。その終わりを待つ（撤去を所有した処理の結果で決着する）。
                instance.MarkClosing();
                WriteRemoveOutcome(instance, SceneUnloadOutcome.AlreadyUnloading, TelemetryLevel.Verbose);
                return removal;
            }

            if (instance.RemoveAfterReady)
            {
                // 遅らせた Remove が既にある。同じ撤去を待つ。
                WriteRemoveOutcome(instance, SceneUnloadOutcome.AlreadyDeferred, TelemetryLevel.Verbose);
                return removal;
            }

            var group = instance.Group!;
            if (!instance.HasReachedReady)
            {
                if (!group.DeadlinePassed && ReferenceEquals(group.Root, instance))
                {
                    instance.RemovalMarked = true;
                    instance.DecideReason(SceneEndReason.Removed);
                    CancelGroup(group, SceneEndReason.Removed);
                    WriteRemoveOutcome(instance, SceneUnloadOutcome.CancelRequested, TakeRemoveTelemetryLevel(instance, requestedLevel));
                    return removal;
                }

                // 締切の後・Ready の前、または群の根でない NecessaryAlways の子: 印だけを立て、Ready の後に外す（T9・T29）。
                // 原因はまだ決めない（Ready の前に失敗すれば Failed が勝つ）。閉じ始めはこの呼び出しで、部分木はここで閉じる。
                instance.RemovalMarked = true;
                CloseSubtreeOf(instance);
                WriteRemoveOutcome(instance, SceneUnloadOutcome.Deferred, TakeRemoveTelemetryLevel(instance, requestedLevel));
                return removal;
            }

            instance.DecideReason(SceneEndReason.Removed);
            CloseSubtreeOf(instance);
            var level = TakeRemoveTelemetryLevel(instance, requestedLevel);

            // Ready の公開の観測の最中（Ready の通知・継続の中の Remove）は合流だけを閉じ、撤去は公開の後に始める（T26）。
            // 群の根でない NecessaryAlways の子は、群の根が Ready に達するか終わるまで遅らせる（親の OnLoaded は子が居る前提）。
            if (ShouldDeferReadyRemoval(instance))
            {
                instance.RemoveAfterReady = true;
                if (!instance.PublishingReady)
                {
                    AddDeferredMemberRemoval(group, instance);
                }

                WriteRemoveOutcome(instance, SceneUnloadOutcome.Deferred, level);
                return removal;
            }

            RemoveForRemovalAsync(pair).Forget();
            return removal;
        }

        /// <summary>
        /// 撤去の権限を取った Remove の span の水準を個体に記録して返す。同じ世代へ先に権限を取った Remove があれば、その値が勝つ。
        /// </summary>
        private static TelemetryLevel TakeRemoveTelemetryLevel(SceneInstance instance, TelemetryLevel requestedLevel)
            => instance.RemoveTelemetryLevel ??= requestedLevel;

        /// <summary>撤去を始めなかった Remove の結果を、旧い Unload と同じ stage の語彙で記録する（elapsed は呼び出しの中なので 0）。</summary>
        private void WriteRemoveOutcome(SceneInstance instance, SceneUnloadOutcome outcome, TelemetryLevel level)
        {
            if (!AppTelemetry.IsEnabled)
                return;

            SceneTelemetry.Write(TelemetryBuilders, Foundation.Core.TelemetryStartType.SceneUnload, instance.Identity,
                TelemetryBuilders.UnloadRequest(outcome, 0, null), true, level, instance.Sequence);
        }

        private async UniTaskVoid RemoveForRemovalAsync(ScenePair pair)
        {
            _kernelWiring?.OldPath(nameof(RemoveForRemovalAsync));
            // 旧い Unload と同じ SceneUnload の span（stage は Completed / Failed、payload に個体の連番）。
            var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneUnload, null);
            var memBefore = span.HasValue ? CaptureTelemetryMemory() : default;
            var success = false;
            try
            {
                // 待ち手は個体の終端の公開（PublishEnd）で、部分木の結果の確定の後に決着する。ここは撤去を進めるだけ。
                await RemoveScene(pair);
                success = FirstSubtreeFailure(pair.Lifetime) == null;
            }
            catch (Exception ex)
            {
                var instance = pair.Lifetime;
                if (_closed && ex is ObjectDisposedException)
                {
                    return;
                }

                // Framework の想定外の失敗だけがここへ来る（片付けの例外は記録して進み、解放の失敗は終端になる）。
                LogUnlessClosed(ex);
                if (!_closed && !instance.IsEnded)
                {
                    FailRemovals(instance, ex);
                }
            }
            finally
            {
                // span が無い時も必ず 1 回呼ぶ。撤去の終端の通過を示す最後の処理なので、この後に何も置かない。
                FinishRemoveTelemetry(span, memBefore, pair.Lifetime, success);
            }
        }

        /// <summary>撤去の span を閉じる。水準は、撤去の印を立てた新しい入口の Remove の値（無ければ Summary）。</summary>
        private void FinishRemoveSpan(TelemetrySpan? span, RuntimeTelemetryMemorySnapshot memBefore, SceneInstance instance, bool success)
        {
            try
            {
                if (!SceneTelemetry.CanBuildSpan(TelemetryBuilders, span, success))
                    return;

                var memAfter = CaptureTelemetryMemory();
                var built = TelemetryBuilders.UnloadSpan(memBefore, memAfter, instance.Identity,
                    success ? SceneUnloadOutcome.Completed : SceneUnloadOutcome.Failed, instance.Sequence, notify: false);
                TelemetryBuilders.FinishSpan(span, built.Metadata, success, instance.RemoveTelemetryLevel ?? TelemetryLevel.Summary,
                    built.Tags, built.Payload);
            }
            catch (Exception ex)
            {
                // 呼び手の無い撤去の flow なので、記録の失敗はログに留める（撤去の結果は変えない）。
                LogUnlessClosed(ex);
            }
        }

        // ─── Internal: 観測の差し替え口（寿命はこの Director と同じ。既定は実処理） ───

        internal delegate void RemoveSpanFinisher(
            TelemetrySpan? span, RuntimeTelemetryMemorySnapshot memBefore, SceneInstance instance, bool success);

        /// <summary>span の前後の memory の取得。</summary>
        internal Func<RuntimeTelemetryMemorySnapshot> CaptureTelemetryMemory { get; set; }
            = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot;

        /// <summary>この Director が作る全部の Scene の観測が使う組立と span の終端。</summary>
        internal SceneTelemetry.Builders TelemetryBuilders { get; } = new();

        /// <summary>Remove の撤去の flow の観測の終端。既定は <see cref="FinishRemoveSpan"/>（constructor で入れる）。</summary>
        internal RemoveSpanFinisher FinishRemoveTelemetry { get; set; }

        // ─── Internal: テストが読む口 ───

        /// <summary>テスト用: 需要を数えている要求の数（未決着と、需要を保つ成功した要求）。</summary>
        internal int TrackedRequestCount => KernelInternalRead(nameof(TrackedRequestCount)) ? _requests.Count : 0;

        /// <summary>テスト用: 終わっていない全部の世代の数（名前の最新でなくなった未登録の世代を含む）。</summary>
        internal int LiveGenerationCount => _kernelWiring != null ? _kernelWiring.LiveInstanceCount : _live.Count;

        /// <summary>テスト用: その名前の今の組が属する群の member の数（組が無ければ 0）。</summary>
        internal int GroupMemberCount(string identity)
            => KernelInternalRead(nameof(GroupMemberCount)) && _currentScenes.TryGetValue(identity, out var pair)
                ? pair.Lifetime.Group?.Members.Count ?? 0 : 0;

        /// <summary>テスト用: 受理済みで未登録の世代を含む、終わっていない最新の世代の数。</summary>
        internal int LatestGenerationCount
        {
            get
            {
                KernelInternalRead(nameof(LatestGenerationCount));
                var count = 0;
                foreach (var instance in _latest.Values)
                {
                    if (!instance.IsEnded)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }
}
