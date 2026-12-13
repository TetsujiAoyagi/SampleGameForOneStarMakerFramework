#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;

namespace SampleGame.InGame.Streaming
{
    /// <summary>
    /// 季節の枝ごとに作り、距離ドライバへ渡す backend。距離の Add / Remove を全部ここに通し、
    /// 旧枝が待つべき要求と個体を Framework の要求（<see cref="SceneOperation"/>）と寿命（<see cref="ISceneLifetime"/>）だけで数える。
    /// 時刻・空間の計算はしない。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 要求の終わりと個体の終わりは別に数える。距離の Remove はロード中のセルを保留して先に戻り、セルは Add が戻る前に
    /// Removed で終わりうる（逆に、要求が戻っても個体は生きている）。どちらか一方だけで閉じると、旧枝が早く終わったことになるか、
    /// 終わった個体を待ち続ける。
    /// </para>
    /// <para>
    /// 要求の終わり: 内側の Request を一度だけ観測し、成功・例外・取消のどれでも Target を引き継いだ時点。外側の呼び手の継続や
    /// 次の Tick は待たない。距離政策には元の結果をそのまま返す。
    /// 個体の終わり: 生存する個体ごとに 1 つの待ちで Ended を観測する。同じ個体への重複 Remove は同じ待ちを使う。
    /// </para>
    /// <para>
    /// Director の閉鎖は発行の前から監視し、DirectorClosed を後から読んだ時も同じ失敗として保持する。閉鎖を観測した枝は、
    /// 残件が 0 になっても待ちに成功しない。Stop は同期で新規 Add を止め、残件を完了に偽装しない。
    /// </para>
    /// </remarks>
    internal sealed class DistanceSceneOperations : ISceneStreamingBackend, IDisposable
    {
        private readonly ITrackedSceneStreamingBackend _inner;
        private readonly HashSet<ISceneLifetime> _live = new(ReferenceComparer.Instance);
        private readonly CancellationTokenRegistration _closedRegistration;
        private UniTaskCompletionSource _changed = new();
        private int _pendingRequests;
        private int _endWaits;
        private bool _stopped;
        private bool _disposed;
        private bool _closedObserved;

        internal DistanceSceneOperations(ITrackedSceneStreamingBackend inner)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            // 発行の前から閉鎖を監視する。個体が未選択の要求にも閉鎖を届けるため、Target を待たない。
            _closedRegistration = inner.Closed.Register(OnDirectorClosed);
            if (inner.Closed.IsCancellationRequested)
            {
                _closedObserved = true;
            }
        }

        /// <summary>内側の Request を観測し終えていない要求の数。</summary>
        internal int PendingRequestCount => _pendingRequests;

        /// <summary>追跡中の生存個体の数（参照単位）。</summary>
        internal int LiveTargetCount => _live.Count;

        /// <summary>実際に Ended を待っている待ちの数。生存個体ごとに 1 つ。</summary>
        internal int EndWaitCount => _endWaits;

        /// <summary>閉鎖を観測したか（事後に DirectorClosed を読んだ場合を含む）。</summary>
        internal bool HasObservedClose => _closedObserved;

        public UniTask RequestAdd(string cellId, int priority)
        {
            // Tick の同期スタックへは投げない。拒否は失敗した UniTask で返し、内側へは渡さない。
            if (_closedObserved || _inner.Closed.IsCancellationRequested)
            {
                return UniTask.FromException(new ObjectDisposedException(nameof(SceneDirector), $"距離 Add は Director の閉鎖後に拒否します: '{cellId}'。"));
            }

            if (_stopped)
            {
                return UniTask.FromException(new InvalidOperationException($"停止した季節の枝への距離 Add は拒否します: '{cellId}'。"));
            }

            return Issue(() => _inner.BeginAdd(cellId, priority));
        }

        public UniTask RequestRemove(string cellId)
        {
            // 撤去は停止後も通す。既に発行した Add に属する回収であり、旧枝の残件を減らす側の要求のため。
            return Issue(() => _inner.BeginRemove(cellId));
        }

        public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);

        /// <summary>新規の距離 Add を同期で止める。待たず、残件を完了扱いにしない。</summary>
        internal void Stop() => _stopped = true;

        /// <summary>
        /// 距離分の要求と個体が全部終わるまで待つ。閉鎖を観測していれば（待ちの前でも後でも）ObjectDisposedException で失敗する。
        /// 取消は待ちだけをやめ、追跡は続ける（同じ枝を後で再び待てる）。
        /// </summary>
        internal async UniTask WaitDrainedAsync(CancellationToken ct)
        {
            while (true)
            {
                ThrowIfClosedObserved();
                if (_pendingRequests == 0 && _live.Count == 0)
                {
                    return;
                }

                ct.ThrowIfCancellationRequested();
                await _changed.Task.AttachExternalCancellation(ct);
            }
        }

        /// <summary>枝を手放す。閉鎖の購読を解く。要求ごとの購読は持たない。</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _stopped = true;
            _closedRegistration.Dispose();
            Signal();
        }

        private UniTask Issue(Func<SceneOperation> begin)
        {
            // 発行前に数を増やす。内側が同期で投げたら数を戻して投げ直す（発行前の誤りだけが同期 throw になる）。
            _pendingRequests++;
            SceneOperation operation;
            try
            {
                operation = begin();
            }
            catch
            {
                _pendingRequests--;
                Signal();
                throw;
            }

            return ObserveAsync(operation);
        }

        private async UniTask ObserveAsync(SceneOperation operation)
        {
            try
            {
                await operation.Request;
            }
            finally
            {
                // Target は例外・取消でも正常に完了し、遅くとも Request の完了時に読める。
                var target = await operation.Target;
                Track(target);
                // 生存する対象を集合に入れてから要求の数を戻す。一時的な空を公開しない。
                _pendingRequests--;
                Signal();
            }
        }

        private void Track(ISceneLifetime? target)
        {
            if (target == null)
            {
                return;
            }

            if (!_live.Add(target))
            {
                // 同じ個体への重複（先発・合流者・重複 Remove）は既存の待ちが観測する。
                return;
            }

            WatchEndAsync(target).Forget();
        }

        private async UniTaskVoid WatchEndAsync(ISceneLifetime target)
        {
            _endWaits++;
            try
            {
                var end = await target.Ended;
                if (end == SceneLifetimeEnd.DirectorClosed)
                {
                    // 追跡打切りは資源解放でも切替の許可でもない。後から読んだ時も閉鎖として保持する。
                    _closedObserved = true;
                }
            }
            finally
            {
                _live.Remove(target);
                _endWaits--;
                Signal();
            }
        }

        private void OnDirectorClosed()
        {
            _closedObserved = true;
            Signal();
        }

        private void ThrowIfClosedObserved()
        {
            if (_closedObserved)
            {
                throw new ObjectDisposedException(nameof(SceneDirector), "季節の枝の待ちの間に Director が閉鎖されました。");
            }
        }

        private void Signal()
        {
            var changed = _changed;
            _changed = new UniTaskCompletionSource();
            changed.TrySetResult();
        }

        /// <summary>寿命は参照の同一性で数える（外部の実装が Equals を上書きしても個体を混ぜない）。</summary>
        private sealed class ReferenceComparer : IEqualityComparer<ISceneLifetime>
        {
            internal static readonly ReferenceComparer Instance = new();

            public bool Equals(ISceneLifetime? x, ISceneLifetime? y) => ReferenceEquals(x, y);

            public int GetHashCode(ISceneLifetime obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
