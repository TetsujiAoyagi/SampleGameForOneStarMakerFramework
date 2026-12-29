#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using UnityEngine;

namespace OneStarMaker.Runtime.Streaming
{
    /// <summary>
    /// OnDemand シーンの距離政策層（21-scene-streaming.md §8 / D-3、34-ondemand-spatial-policy.md §4）。
    /// desired set 計算・差分発火・ヒステリシス・in-flight 上限・priority を担う純 C# クラス。
    /// 読むのは候補の identity と体積だけであり、格子座標も名前文法も知らない。
    /// UpdateSystem への接続は薄いアダプタに分離し、テストでは <see cref="Tick"/> を直接呼ぶ。
    /// </summary>
    public sealed class WorldStreamingController
    {
        private readonly HashSet<string> _inFlightAddCells = new(StringComparer.Ordinal);
        private readonly HashSet<string> _inFlightRemoveCells = new(StringComparer.Ordinal);
        // Controller は状態を持つ同期ポリシー層であり、再入・スレッドセーフはスコープ外。
        // hot path の Tick(Vector3) では、この 1 要素バッファを再利用して余分な GC を増やさない。
        private readonly Vector3[] _singleFocusBuffer = new Vector3[1];

        /// <summary>
        /// 直近の Add が失敗したセルと、その失敗の番号（失敗のたびに振り直す）。出るまでに枠を長く使うセルが、手前に在るだけで毎回先に
        /// 枠を取り、ほかのセルを止めないように、失敗していない候補の後ろへ回す。成功した時と、retain の外へ出た時に消す。
        /// </summary>
        private readonly Dictionary<string, long> _failedAdds = new(StringComparer.Ordinal);
        private readonly Comparison<(string cellId, float distance)> _addOrder;
        private long _lastFailure;
        private readonly Func<long>? _observationClock;
        private StreamingObservations? _observations;
        private long _policyTick;

        /// <summary>
        /// Controller を構築する。
        /// </summary>
        /// <param name="candidates">候補集合（identity ＋ 体積）。差し替えるときは丸ごと作り直す側。</param>
        /// <param name="settings">半径・in-flight 上限。候補が変わっても不変な側。</param>
        /// <param name="backend">ロード/アンロード要求先。</param>
        public WorldStreamingController(
            StreamingCandidateSet candidates,
            StreamingPolicySettings settings,
            ISceneStreamingBackend backend)
            : this(candidates, settings, backend, null)
        {
        }

        internal WorldStreamingController(StreamingCandidateSet candidates, StreamingPolicySettings settings,
            ISceneStreamingBackend backend, Func<long>? observationClock)
        {
            Candidates = candidates ?? throw new ArgumentNullException(nameof(candidates));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _observationClock = observationClock;
            _addOrder = CompareForAdd;
        }

        internal bool HasObservationState => _observations != null;

        /// <summary>候補集合（identity ＋ 体積）。</summary>
        public StreamingCandidateSet Candidates { get; }

        /// <summary>半径・in-flight 上限。</summary>
        public StreamingPolicySettings Settings { get; }

        /// <summary>ロード/アンロード要求先。</summary>
        public ISceneStreamingBackend Backend { get; }

        /// <summary>
        /// 単一注視点を受け取り、desired/retain 集合の差分をバックエンドへ発火する。
        /// 毎 Tick <see cref="ISceneStreamingBackend.IsLoaded"/> で実状態と再照合し自己修復する（G-6）。
        /// </summary>
        /// <param name="focusPosition">注視点のワールド座標。</param>
        public void Tick(Vector3 focusPosition)
        {
            _singleFocusBuffer[0] = focusPosition;
            Tick(_singleFocusBuffer);
        }

        /// <summary>
        /// 複数注視点を受け取り、desired/retain 集合の差分をバックエンドへ発火する（CAM-08）。
        /// desired = 各 focus の loadRadius 内候補の和集合。
        /// retain = 各 focus の unloadRadius 内候補の和集合。
        /// priority は候補の体積中心から最寄り focus への距離昇順。直近の Add が失敗した候補は、失敗していない候補の後ろに、失敗の古い順で並ぶ。
        /// </summary>
        /// <param name="focusPositions">注視点のワールド座標列（1 件以上）。</param>
        public void Tick(IReadOnlyList<Vector3> focusPositions)
        {
            if (focusPositions is null)
            {
                throw new ArgumentNullException(nameof(focusPositions));
            }

            if (focusPositions.Count == 0)
            {
                throw new ArgumentException("注視点は 1 件以上必要です。", nameof(focusPositions));
            }

            // Consume the first evaluation at entry, even when policy stops before TickEnd.
            _policyTick++;
            if (AppTelemetry.Level != TelemetryLevel.Off)
                _observations ??= new StreamingObservations(_observationClock);
            var observing = _observations?.BeginTick(_policyTick) == true;
            var success = false;
            try
            {
                TickPolicy(focusPositions, observing ? _observations : null);
                success = true;
            }
            finally
            {
                if (observing) _observations!.EndTick(success);
            }
        }

        private void TickPolicy(IReadOnlyList<Vector3> focusPositions, StreamingObservations? observations)
        {
            var candidates = Candidates.Candidates;
            var desiredOrdered = new List<(string cellId, float distance)>();
            var retain = new HashSet<string>(StringComparer.Ordinal);
            var loaded = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                var cellId = candidate.Identity;
                // 距離は体積の中心（§34 §5）。identity から座標を復元しない。
                var center = candidate.Volume.center;
                var nearestDistance = GetNearestFocusDistance(focusPositions, center);

                if (Backend.IsLoaded(cellId))
                {
                    loaded.Add(cellId);
                }

                if (nearestDistance <= Settings.LoadRadius)
                {
                    desiredOrdered.Add((cellId, nearestDistance));
                }

                if (nearestDistance <= Settings.UnloadRadius)
                {
                    retain.Add(cellId);
                }
                else
                {
                    _failedAdds.Remove(cellId);
                }
            }

            desiredOrdered.Sort(_addOrder);

            observations?.ObservePolicy(Candidates, focusPositions.Count, desiredOrdered, retain, loaded,
                _inFlightAddCells, _inFlightRemoveCells);
            IssueRemovesOutsideRetain(loaded, retain, observations);
            IssueAddsForDesired(desiredOrdered, loaded, observations);
        }

        private void IssueRemovesOutsideRetain(HashSet<string> loaded, HashSet<string> retain, StreamingObservations? observations)
        {
            var toUnload = new HashSet<string>(StringComparer.Ordinal);

            foreach (var cellId in loaded)
            {
                if (!retain.Contains(cellId))
                {
                    toUnload.Add(cellId);
                }
            }

            foreach (var cellId in _inFlightAddCells)
            {
                if (!retain.Contains(cellId))
                {
                    toUnload.Add(cellId);
                }
            }

            foreach (var cellId in toUnload)
            {
                IssueRemove(cellId, observations);
            }
        }

        private void IssueAddsForDesired(
            List<(string cellId, float distance)> desiredOrdered,
            HashSet<string> loaded, StreamingObservations? observations)
        {
            var issuedThisTick = new HashSet<string>(StringComparer.Ordinal);
            var priority = 0;

            foreach (var (cellId, _) in desiredOrdered)
            {
                // 空き枠は発行ごとに再評価する。即時完了するバックエンドでは
                // 発行直後に in-flight が同期的に空くため、1 Tick で maxInFlight を
                // 超える件数を順次発行できる（未完了の同時数は常に maxInFlight 以下）。
                if (_inFlightAddCells.Count >= Settings.MaxInFlight)
                {
                    break;
                }

                if (loaded.Contains(cellId))
                {
                    continue;
                }

                if (_inFlightAddCells.Contains(cellId))
                {
                    continue;
                }

                // Remove 保留中のセルへ再 Add すると Backend 側で Add/Remove が競合する。
                // Remove 完了後の次 Tick の再照合（G-6）に委ねる。
                if (_inFlightRemoveCells.Contains(cellId))
                {
                    continue;
                }

                if (issuedThisTick.Contains(cellId))
                {
                    continue;
                }

                IssueAdd(cellId, priority, observations);
                issuedThisTick.Add(cellId);
                priority++;
            }
        }

        private void IssueAdd(string cellId, int priority, StreamingObservations? observations)
        {
            _inFlightAddCells.Add(cellId);

            var attempt = observations?.Issued(cellId, add: true, priority: priority);
            try
            {
                var task = attempt != null && Backend is SceneDirectorStreamingBackend standard
                    ? standard.RequestAdd(cellId, priority, attempt)
                    : Backend.RequestAdd(cellId, priority);
                ObserveAddCompletionAsync(cellId, task, attempt).Forget();
            }
            catch
            {
                _inFlightAddCells.Remove(cellId);
                if (attempt != null) observations!.Ended(attempt, success: false);
                throw;
            }
        }

        private void IssueRemove(string cellId, StreamingObservations? observations)
        {
            if (_inFlightRemoveCells.Contains(cellId))
            {
                return;
            }

            // 保留中の Add はここでは解放しない。RequestAdd の完了までは
            // _inFlightAddCells に保持し続けることで、Add 未完了のセルが desired に
            // 戻った際の二重 RequestAdd を防ぐ（完了後は G-6 再照合が回収する）。
            _inFlightRemoveCells.Add(cellId);

            var attempt = observations?.Issued(cellId, add: false);
            try
            {
                var task = Backend.RequestRemove(cellId);
                ObserveRemoveCompletionAsync(cellId, task, attempt).Forget();
            }
            catch
            {
                _inFlightRemoveCells.Remove(cellId);
                if (attempt != null) observations!.Ended(attempt, success: false);
                throw;
            }
        }

        /// <summary>
        /// RequestAdd の完了を観測して in-flight から除去する。
        /// UniTask は二重 await 不可のため、消費はこの 1 箇所の await のみ（施行表 §5）。
        /// 完了済みタスクなら await は同期的に継続し、同一 Tick 内で in-flight が空く。
        /// 例外・キャンセルもここで観測し、未観測例外を残さない。
        /// </summary>
        private async UniTaskVoid ObserveAddCompletionAsync(string cellId, UniTask task, StreamingAttempt? attempt)
        {
            var success = false;
            try
            {
                await task;
                success = true;
                _failedAdds.Remove(cellId);
            }
            catch (OperationCanceledException)
            {
                // 観測済み。離れたので待ちをやめただけで、失敗ではない。
            }
            catch (Exception)
            {
                // 観測済み。失敗したセルは次 Tick の IsLoaded 再照合（G-6）で再発行される。
                _failedAdds[cellId] = ++_lastFailure;
            }
            finally
            {
                _inFlightAddCells.Remove(cellId);
                if (attempt != null) _observations!.Ended(attempt, success);
            }
        }

        /// <summary>RequestRemove の完了観測。<see cref="ObserveAddCompletionAsync"/> と同じ規約。</summary>
        private async UniTaskVoid ObserveRemoveCompletionAsync(string cellId, UniTask task, StreamingAttempt? attempt)
        {
            var success = false;
            try
            {
                await task;
                success = true;
            }
            catch (Exception)
            {
                // 観測済み。
            }
            finally
            {
                _inFlightRemoveCells.Remove(cellId);
                if (attempt != null) _observations!.Ended(attempt, success);
            }
        }

        private int CompareForAdd(
            (string cellId, float distance) left,
            (string cellId, float distance) right)
        {
            // 番号は 1 から振るので、失敗していない候補（0）が先に来る。
            _failedAdds.TryGetValue(left.cellId, out var leftFailure);
            _failedAdds.TryGetValue(right.cellId, out var rightFailure);
            var failureCompare = leftFailure.CompareTo(rightFailure);
            return failureCompare != 0 ? failureCompare : CompareByDistance(left, right);
        }

        private static int CompareByDistance(
            (string cellId, float distance) left,
            (string cellId, float distance) right)
        {
            var distanceCompare = left.distance.CompareTo(right.distance);
            if (distanceCompare != 0)
            {
                return distanceCompare;
            }

            return StringComparer.Ordinal.Compare(left.cellId, right.cellId);
        }

        private static float GetXzDistance(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>複数 focus のうち候補の体積中心に最も近い focus への XZ 距離。</summary>
        private static float GetNearestFocusDistance(IReadOnlyList<Vector3> focusPositions, Vector3 volumeCenter)
        {
            var nearest = float.MaxValue;

            for (var i = 0; i < focusPositions.Count; i++)
            {
                var distance = GetXzDistance(focusPositions[i], volumeCenter);
                if (distance < nearest)
                {
                    nearest = distance;
                }
            }

            return nearest;
        }
    }
}
