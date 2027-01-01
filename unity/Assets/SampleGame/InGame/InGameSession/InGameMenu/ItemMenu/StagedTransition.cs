#nullable enable

using System;
using Cysharp.Threading.Tasks;

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// 別々の要素の演出を、段の並びの 1 組として前へ進め、逆の順で戻す。どこからでも向きを変えられる。
    /// </summary>
    /// <remarks>
    /// UI-SP 回避 N-19: SequenceBehavior は 1 つの Runner の 1 つの対象に働き、終わった後に逆の順で戻す口も無い。
    /// 段の演出は取り消さず、同じ Runner に新しい演出を重ねて向きを変える（外からの取り消しは、終わりの見た目へ跳ぶため）。
    /// だから段の中身は、「今の値から始まる」演出で、途中で重ねられたら待ちが終わる物にする。
    /// </remarks>
    internal sealed class StagedTransition : IDisposable
    {
        private readonly (Func<UniTask> Enter, Func<UniTask> Leave)[] _stages;

        // 元の状態から動いた段の数。着いていない段も数え、戻す時はここから逆に辿る。
        private int _touched;
        private int _generation;
        private bool _disposed;

        internal StagedTransition(params (Func<UniTask> Enter, Func<UniTask> Leave)[] stages)
            => _stages = stages ?? throw new ArgumentNullException(nameof(stages));

        /// <summary>最初の段から順に進める。既に着いている段は、段の側がすぐ終わる。</summary>
        /// <returns>最後の段まで着いたら true。途中で向きが変わるか、止められたら false。</returns>
        internal async UniTask<bool> ForwardAsync()
        {
            var generation = ++_generation;
            for (var i = 0; i < _stages.Length && !_disposed; i++)
            {
                _touched = Math.Max(_touched, i + 1);
                await _stages[i].Enter();
                if (generation != _generation)
                {
                    return false;
                }
            }

            return !_disposed;
        }

        /// <summary>動いた段だけを、最後の段から逆の順に戻す。</summary>
        /// <returns>全部が元の状態に着いたら true。途中で向きが変わるか、止められたら false。</returns>
        internal async UniTask<bool> BackwardAsync()
        {
            var generation = ++_generation;
            while (_touched > 0 && !_disposed)
            {
                await _stages[_touched - 1].Leave();
                if (generation != _generation)
                {
                    return false;
                }

                _touched--;
            }

            return !_disposed;
        }

        /// <summary>次の段へ進むのを止める。今の段の演出は、そのまま終わりまで動く。</summary>
        internal void Stop() => _generation++;

        public void Dispose()
        {
            _disposed = true;
            Stop();
        }
    }
}
