#nullable enable

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── SS-0 spike（マージしない） ───
    // docs/handoff/SCENE_SYSTEM_SS0_SPIKE.md §2 の P1〜P6 を、印 SpikeTreeClose が真の時だけ効かせる試作。
    // 既定は偽。環境変数 OSM_SPIKE_TREE_CLOSE=1 の時だけ構築時に真にする。

    public partial class SceneDirector
    {
        /// <summary>SS-0 spike: 既存の test を試作の規則で流すための環境変数。</summary>
        public static bool SpikeTreeCloseFromEnvironment
            => Environment.GetEnvironmentVariable("OSM_SPIKE_TREE_CLOSE") == "1";

        private bool? _spikeTreeClose;

        /// <summary>SS-0 spike: P1〜P6 を効かせる印。</summary>
        internal bool SpikeTreeClose
        {
            get => _spikeTreeClose ??= SpikeTreeCloseFromEnvironment;
            set => _spikeTreeClose = value;
        }

        /// <summary>P2: 先発が終わるまで持つ受理の記録。</summary>
        private readonly HashSet<AddFlight> _spikeFlights = new();

        /// <summary>P4 の drain が待った frame の数（観測用）。</summary>
        internal int SpikeDrainFrames { get; private set; }

        /// <summary>P5: 対象の Ended まで戻らない Remove。waitCt は待ちだけを止め、撤去は続く。</summary>
        internal UniTask RemoveTreeAsync(string identity, CancellationToken waitCt = default)
        {
            var request = UnloadSceneRequest(identity, LoadingDisplayType.None, TelemetryLevel.Summary, expected: null, target: null);
            if (!waitCt.CanBeCanceled)
            {
                return request;
            }

            // 待ちだけを止める。撤去の本体は最後まで進み、その例外は観測済みにする。
            var waiter = new UniTaskCompletionSource();
            async UniTaskVoid Forward()
            {
                try
                {
                    await request;
                    waiter.TrySetResult();
                }
                catch (Exception ex)
                {
                    if (!waiter.TrySetException(ex))
                    {
                        // 待ち手は既に取消で去った。
                    }
                }
            }

            Forward().Forget();
            waitCt.Register(() => waiter.TrySetCanceled(waitCt));
            return waiter.Task;
        }

        /// <summary>P6: 親の個体を指す Add。親が現役で閉じ始めていなければ、その親に結ぶ。</summary>
        internal SceneOperation BeginAddUnder(ISceneLifetime parent, string identity)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (identity == null) throw new ArgumentNullException(nameof(identity));

            var target = new UniTaskCompletionSource<ISceneLifetime?>();
            var parentPair = FindPairByLifetime(parent);
            var resource = _sceneResourceMap.GetSceneResource(identity);
            UniTask request;
            if (resource == null || resource.Parent == null || parentPair == null
                || !string.Equals(resource.Parent.Identity, parentPair.Identity, StringComparison.Ordinal))
            {
                request = UniTask.FromException(new InvalidOperationException(
                    $"spike: '{identity}' cannot be bound to the given parent (closed, ended or not its parent)."));
                target.TrySetResult(null);
            }
            else if (!parentPair.SceneBase.Lifecycle.IsActive || IsLeaving(parentPair))
            {
                request = UniTask.FromException(new InvalidOperationException(
                    $"spike: the parent of '{identity}' is closing or not active."));
                target.TrySetResult(null);
            }
            else
            {
                request = AddSceneRequest(identity, null, CancellationToken.None, null, null, LoadingDisplayType.None,
                    null, 100, TelemetryLevel.Summary, target, boundParent: parentPair);
            }

            return new SceneOperation(identity, request, target.Task);
        }

        private ScenePair? FindPairByLifetime(ISceneLifetime lifetime)
        {
            foreach (var pair in _currentScenes.Values)
            {
                if (ReferenceEquals(pair.Lifetime, lifetime))
                {
                    return pair;
                }
            }

            return null;
        }

        /// <summary>P2: 受理の時の祖先の列を作る（AdmittedParent と、その現役の祖先）。</summary>
        private void SpikeRegisterFlight(AddFlight flight)
        {
            if (!SpikeTreeClose)
            {
                return;
            }

            var parent = flight.AdmittedParent;
            while (parent != null)
            {
                flight.SpikeChain.Add(parent);
                var up = parent.SceneBase.SceneResource.Parent;
                if (up == null || !_currentScenes.TryGetValue(up.Identity, out var upPair))
                {
                    break;
                }

                parent = upPair;
            }

            _spikeFlights.Add(flight);
        }

        private void SpikeUnregisterFlight(AddFlight flight) => _spikeFlights.Remove(flight);

        /// <summary>P2: Add の途中で解決した祖先を列へ足す。</summary>
        private void SpikeBindAncestor(AddFlight flight, string identity)
        {
            if (!SpikeTreeClose || !_currentScenes.TryGetValue(identity, out var pair))
            {
                return;
            }

            if (!flight.SpikeChain.Contains(pair))
            {
                flight.SpikeChain.Add(pair);
            }
        }

        /// <summary>P2: 列の中の個体が去ったか閉じ始めたか。</summary>
        private bool SpikeChainLeft(AddFlight flight)
        {
            for (var i = 0; i < flight.SpikeChain.Count; i++)
            {
                var pair = flight.SpikeChain[i];
                if (!IsCurrent(pair) || IsLeaving(pair))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>P3: 名前だけの Add が解決する祖先が閉じ始めていたら、去るまで待つ（次の世代として作る）。</summary>
        private async UniTask SpikeWaitWhileAncestorLeaving(string identity, AddFlight flight)
        {
            if (!SpikeTreeClose)
            {
                return;
            }

            while (_currentScenes.TryGetValue(identity, out var existing) && IsLeaving(existing))
            {
                ThrowIfAdmittingParentLeft(flight);
                await UniTask.Yield();
                ThrowIfClosed();
            }
        }

        /// <summary>
        /// P4: 自分の相に入る前の drain。現役の子孫を取って 3 相で落とし、ロード中の子孫に回収を予約し、
        /// 子孫が辞書に 1 つも無く、列にこの親を持つ受理済みの Add が 0 になるまで繰り返す。
        /// </summary>
        private async UniTask SpikeDrainSubtree(ScenePair pair, UnloadClaim leader, List<UnloadClaim> owned)
        {
            while (true)
            {
                ThrowIfClosed();
                var descendants = new List<ScenePair>();
                CollectLoadedDescendants(pair, descendants, leader, owned);
                if (descendants.Count > 0)
                {
                    await RunPhases(descendants);
                    continue;
                }

                if (!SpikeHasBlocker(pair))
                {
                    return;
                }

                SpikeDrainFrames++;
                await UniTask.Yield();
            }
        }

        private bool SpikeHasBlocker(ScenePair pair)
        {
            if (HasCurrentDescendant(pair.SceneBase.SceneResource))
            {
                return true;
            }

            foreach (var flight in _spikeFlights)
            {
                if (flight.SpikeChain.Contains(pair))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasCurrentDescendant(SceneResource resource)
        {
            foreach (var child in resource.Children)
            {
                if (_currentScenes.ContainsKey(child.Identity) || HasCurrentDescendant(child))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>P5: 固定した対象の Ended まで待つ。閉鎖で終われば ObjectDisposedException。</summary>
        private static async UniTask SpikeAwaitEnded(ScenePair pair)
        {
            var end = await pair.Lifetime.Ended;
            if (end == SceneLifetimeEnd.DirectorClosed)
            {
                throw new ObjectDisposedException(nameof(SceneDirector), "spike: the director closed before the target ended.");
            }
        }

        /// <summary>診断: 辞書・所有・受理の残りを 1 行で返す。</summary>
        internal string SpikeDescribe()
        {
            var sb = new StringBuilder();
            sb.Append("scenes=[");
            foreach (var pair in _currentScenes.Values)
            {
                sb.Append(pair.Identity).Append(':').Append(pair.SceneBase.Lifecycle.State);
                if (pair.Claim != null) sb.Append("/claim");
                if (pair.PendingUnload) sb.Append("/pending");
                if (pair.ParentReclaim) sb.Append("/reclaim");
                sb.Append(' ');
            }

            sb.Append("] flights=[");
            foreach (var flight in _spikeFlights)
            {
                sb.Append(flight.Identity).Append("<-");
                for (var i = 0; i < flight.SpikeChain.Count; i++)
                {
                    sb.Append(flight.SpikeChain[i].Identity).Append(IsCurrent(flight.SpikeChain[i]) ? "" : "(gone)").Append(',');
                }

                sb.Append(' ');
            }

            sb.Append("] inflight=").Append(InFlightOperationCount).Append(" drainFrames=").Append(SpikeDrainFrames);
            return sb.ToString();
        }

        /// <summary>試作の受理の記録の数。</summary>
        internal int SpikeAdmittedFlightCount => _spikeFlights.Count;
    }
}
