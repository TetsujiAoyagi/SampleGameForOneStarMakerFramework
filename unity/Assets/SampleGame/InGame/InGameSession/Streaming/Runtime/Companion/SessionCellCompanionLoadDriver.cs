#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.InGame.World;
using ZLogger;

namespace SampleGame.InGame.Streaming
{
    /// <summary>
    /// resident Cell の structural children を一つの profile policy で選び、セルの個体を親に明示ロードする。
    /// </summary>
    /// <remarks>
    /// 枝ごとに controller が作り、その枝の季節の個体と resident の名前の出所（その枝の距離の driver）を生成の時に固定して持つ。
    /// 旧い枝の driver が照合の残りを走らせても、次の枝の季節・driver を参照しない。
    /// セルの個体は名前で引き、親が自分の季節の個体と同じ参照で Ready（IsAvailable）な物だけを companion の親にする。
    /// 1 回の照合の中では引いたセルの個体の参照を使い続け、名前で引き直さない。セルが外れた後の Add は Framework が拒否し
    /// （ParentLeaving / ParentEnded）、それはセルが外れた時の正常な結果なので警告しない。companion はセルの撤去が部分木として閉じる。
    /// </remarks>
    internal sealed class SessionCellCompanionLoadDriver : IDisposable
    {
        private readonly IScenes _scenes;
        private readonly ISceneInstance _season;
        private readonly Func<IReadOnlyList<string>> _residentCellsProvider;
        private readonly CellCompanionSet _companionSet;
        private readonly Microsoft.Extensions.Logging.ILogger _logger;
        private readonly HashSet<string> _inFlightAdds = new(StringComparer.Ordinal);
        private CancellationTokenSource? _loopCts;
        private bool _disposed;

        /// <param name="scenes">Scene System の入口。</param>
        /// <param name="season">この枝の季節の個体。セルの親がこれと同じ参照の時だけ、そのセルに companion を出す。</param>
        /// <param name="residentCellsProvider">この枝の距離の driver の resident の名前。</param>
        internal SessionCellCompanionLoadDriver(
            IScenes scenes,
            ISceneInstance season,
            Func<IReadOnlyList<string>> residentCellsProvider,
            CellCompanionSet companionSet,
            Microsoft.Extensions.Logging.ILogger logger)
        {
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _season = season ?? throw new ArgumentNullException(nameof(season));
            _residentCellsProvider = residentCellsProvider ?? throw new ArgumentNullException(nameof(residentCellsProvider));
            _companionSet = companionSet;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        internal bool IsRunning => !_disposed && _loopCts is { IsCancellationRequested: false };

        internal IReadOnlyList<string> GetLoadedCompanionIdentities()
        {
            var loaded = new List<string>();
            var residents = _residentCellsProvider();
            for (var i = 0; i < residents.Count; i++)
            {
                var cell = FindOwnCell(residents[i], out var cellScene);
                if (cell == null)
                {
                    continue;
                }

                var children = cellScene!.SceneResource.Children;
                for (var j = 0; j < children.Count; j++)
                {
                    var child = children[j];
                    if (child == null
                        || child.Parent == null
                        || !child.Parent.StreamByDistance
                        || !CellCompanionRoleClassifier.TryClassify(child.Identity, out var role)
                        || !CellCompanionPolicy.Includes(_companionSet, role))
                    {
                        continue;
                    }

                    var instance = _scenes.Find(child.Identity);
                    if (instance == null || !instance.IsAvailable || !ReferenceEquals(instance.Parent, cell))
                    {
                        continue;
                    }

                    loaded.Add(child.Identity);
                }
            }
            return loaded.Count == 0 ? Array.Empty<string>() : loaded.ToArray();
        }

        internal void Start()
        {
            ThrowIfDisposed();
            if (_loopCts != null)
            {
                return;
            }

            _loopCts = new CancellationTokenSource();
            RunLoopAsync(_loopCts.Token).Forget();
            _logger.ZLogInformation($"SessionCellCompanionLoadDriver loop started");
        }

        internal void Stop()
        {
            if (_loopCts == null || _loopCts.IsCancellationRequested)
            {
                return;
            }
            _loopCts.Cancel();
            _logger.ZLogInformation($"SessionCellCompanionLoadDriver loop stopped");
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            Stop();
            _loopCts?.Dispose();
            _loopCts = null;
            _inFlightAdds.Clear();
            _disposed = true;
        }

        /// <summary>
        /// resident のセルを 1 回照合し、足りない companion を出す。loop は自分の token（Dispose で取り消される）で呼ぶ。
        /// 季節と resident の出所は生成の時に固定した物なので、破棄された旧い枝の driver が呼ばれても次の枝には出さない。
        /// </summary>
        internal async UniTask ReconcileOnceAsync(CancellationToken ct)
        {
            if (ct.IsCancellationRequested)
            {
                return;
            }

            var residents = _residentCellsProvider();
            for (var i = 0; i < residents.Count && !ct.IsCancellationRequested; i++)
            {
                var cell = FindOwnCell(residents[i], out var cellScene);
                if (cell == null)
                {
                    continue;
                }

                var selected = SelectChildren(cellScene!.SceneResource.Children);
                for (var j = 0; j < selected.Count && !ct.IsCancellationRequested; j++)
                {
                    await TryAddAsync(cell, selected[j], ct);
                }
            }
        }

        /// <summary>
        /// 名前の最新の世代が、この枝の季節の個体を親に持ち Ready（IsAvailable）なセルなら、その個体と Scene を返す。
        /// </summary>
        private ISceneInstance? FindOwnCell(string cellIdentity, out CellScene? cellScene)
        {
            cellScene = null;
            var cell = _scenes.Find(cellIdentity);
            if (cell == null
                || !ReferenceEquals(cell.Parent, _season)
                || !cell.IsAvailable
                || !cell.TryGetService(out CellScene scene))
            {
                return null;
            }

            cellScene = scene;
            return cell;
        }

        private IReadOnlyList<string> SelectChildren(IReadOnlyList<SceneResource> children)
        {
            var byRole = new Dictionary<CellCompanionRole, List<string>>();
            for (var i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child == null)
                {
                    continue;
                }
                if (child.Parent == null || !child.Parent.StreamByDistance)
                {
                    _logger.ZLogWarning($"Non-structural resource found in Cell Children: {child.Identity}");
                    continue;
                }
                if (!CellCompanionRoleClassifier.TryClassify(child.Identity, out var role))
                {
                    _logger.ZLogWarning($"Unknown Cell companion role: {child.Identity}");
                    continue;
                }
                if (!CellCompanionPolicy.Includes(_companionSet, role))
                {
                    continue;
                }
                if (!byRole.TryGetValue(role, out var identities))
                {
                    identities = new List<string>();
                    byRole.Add(role, identities);
                }
                identities.Add(child.Identity);
            }

            var result = new List<string>();
            foreach (var pair in byRole)
            {
                if (pair.Value.Count != 1)
                {
                    _logger.ZLogWarning($"Duplicate Cell companion role {pair.Key}; none selected: {string.Join(",", pair.Value)}");
                    continue;
                }
                result.Add(pair.Value[0]);
            }
            return result;
        }

        /// <summary>
        /// 引いたセルの個体 <paramref name="cell"/> を親に companion を 1 つ出す。セルを名前で引き直さない。
        /// 照合の間にセルが外れていれば Framework が拒否する（警告しない。次の照合がセルの今の個体を引き直す）。
        /// </summary>
        internal async UniTask TryAddAsync(ISceneInstance cell, string childIdentity, CancellationToken ct)
        {
            var existing = _scenes.Find(childIdentity);
            if (!CellCompanionLoadRules.ShouldAdd(
                    ReferenceEquals(cell.Parent, _season),
                    roleIsIncluded: true,
                    existing != null && !existing.IsClosing && ReferenceEquals(existing.Parent, cell),
                    _inFlightAdds.Contains(childIdentity))
                || ct.IsCancellationRequested)
            {
                return;
            }

            if (!_inFlightAdds.Add(childIdentity))
            {
                return;
            }

            try
            {
                // 発行の直前に driver の token（Dispose で取り消される）を見る。token は要求の取り下げとしても渡す。
                if (ct.IsCancellationRequested)
                {
                    return;
                }

                var outcome = await _scenes.AddChild(cell, childIdentity, ct).Outcome;
                switch (outcome.Status)
                {
                    case SceneRequestStatus.Ready:
                    case SceneRequestStatus.Withdrawn:
                        // 取り下げは session の終了・枝の切替で driver を破棄した時。
                        return;
                    case SceneRequestStatus.Rejected
                        when outcome.Rejection == SceneRejectReason.ParentLeaving
                             || outcome.Rejection == SceneRejectReason.ParentEnded:
                        // セルが外れた（閉じ始めた・終わった）時の正常な結果。
                        return;
                    case SceneRequestStatus.NotReady
                        when outcome.End is { Reason: SceneEndReason.Removed or SceneEndReason.ParentRemoved }:
                        // ロードの途中で、自分かセルが外れた時の正常な結果。
                        return;
                    default:
                        _logger.ZLogWarning($"Cell companion AddChild failed: {childIdentity} ({outcome.Status}, {outcome.Rejection})");
                        return;
                }
            }
            catch (Exception ex)
            {
                _logger.ZLogWarning(ex, $"Cell companion AddChild failed: {childIdentity}");
            }
            finally
            {
                _inFlightAdds.Remove(childIdentity);
            }
        }

        private async UniTaskVoid RunLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await ReconcileOnceAsync(ct);
                    await UniTask.Delay(TimeSpan.FromSeconds(WorldCellCatalog.TickIntervalSeconds), cancellationToken: ct);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"SessionCellCompanionLoadDriver loop failed");
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SessionCellCompanionLoadDriver));
        }
    }
}
