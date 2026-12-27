#nullable enable

#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    /// <summary>
    /// Scene の同時ロードの幅を測るための gate。違う identity の load を幅まで同時に通し、同じ identity の load と、
    /// 全体を止める操作（close、預かり）を直列にする。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 測定用の一時の物で、製品の Player には入らない。幅を広げるかが決まった時か 2027-02-28 の早い方に、同じ guard の中を全部消す。
    /// </para>
    /// <para>
    /// 呼び出しは main thread からだけ。取った側は、成功した取得と同じ数だけ返す（取得が例外で終わった時は返さない）。
    /// </para>
    /// </remarks>
    internal sealed class MeasuredSceneLoadGate
    {
        private readonly SemaphoreSlim _permits;
        private readonly SemaphoreSlim _exclusiveTurn = new(1, 1);

        // 一度作った順番は消さない。返す時に消すと、待っている 2 本目と後から来た 3 本目が別の順番で進み、同じ Scene を二重に読む。
        private readonly Dictionary<string, SemaphoreSlim> _identityTurns = new(StringComparer.Ordinal);

        internal MeasuredSceneLoadGate(int width)
        {
            if (width is < 1 or > 2) throw new ArgumentOutOfRangeException(nameof(width), width, "The measured scene load width must be 1 or 2.");
            Width = width;
            _permits = new SemaphoreSlim(width, width);
        }

        internal int Width { get; }

        /// <summary>今すぐ取れる permit の数（テスト用）。</summary>
        internal int AvailablePermits => _permits.CurrentCount;

        /// <summary>identity の順番 → permit 1 つの順に取る。順番を待つ間は permit を持たないので、別の identity を塞がない。</summary>
        internal async UniTask EnterLoadAsync(string sceneIdentity, CancellationToken ct)
        {
            var turn = TurnOf(sceneIdentity);
            await turn.WaitAsync(ct);
            try { await _permits.WaitAsync(ct); }
            catch
            {
                turn.Release();
                throw;
            }
        }

        internal void ExitLoad(string sceneIdentity)
        {
            _permits.Release();
            TurnOf(sceneIdentity).Release();
        }

        /// <summary>
        /// 排他の順番 → 全部の permit の順に取る。順番が無いと、この操作どうしが permit を 1 つずつ持って互いを待ち、止まる。
        /// </summary>
        internal async UniTask EnterExclusiveAsync(CancellationToken ct = default)
        {
            await _exclusiveTurn.WaitAsync(ct);
            var taken = 0;
            try
            {
                for (; taken < Width; taken++) await _permits.WaitAsync(ct);
            }
            catch
            {
                if (taken > 0) _permits.Release(taken);
                _exclusiveTurn.Release();
                throw;
            }
        }

        internal void ExitExclusive()
        {
            _permits.Release(Width);
            _exclusiveTurn.Release();
        }

        private SemaphoreSlim TurnOf(string sceneIdentity)
        {
            if (!_identityTurns.TryGetValue(sceneIdentity, out var turn))
                _identityTurns.Add(sceneIdentity, turn = new SemaphoreSlim(1, 1));
            return turn;
        }
    }
}
#endif
