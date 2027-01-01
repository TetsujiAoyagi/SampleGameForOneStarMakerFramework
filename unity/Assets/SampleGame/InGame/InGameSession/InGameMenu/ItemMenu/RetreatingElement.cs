#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.UISystem.Behaviors;
using UnityEngine.UIElements;

namespace SampleGame.InGame.Menu
{
    /// <summary>詳細が出る時に退き、戻る時に元へ戻る要素 1 つ分。今どちらに在るべきかを覚える。</summary>
    internal sealed class RetreatingElement : IDisposable
    {
        private readonly ItemRowEffects _effects;
        private bool _retreated;

        internal RetreatingElement(VisualElement element, ItemRowEffects effects)
        {
            _effects = effects;
            Runner = new BehaviorRunner(element, InterruptPolicy.FromCurrent);
        }

        internal BehaviorRunner Runner { get; }

        /// <summary>今の値から、退いた状態か元の状態へ動かす。既にそこで止まっていれば、すぐ終わる。</summary>
        internal UniTask SetAsync(bool retreated)
        {
            if (_retreated == retreated && !Runner.IsTransitioning.CurrentValue)
            {
                return UniTask.CompletedTask;
            }

            _retreated = retreated;
            return Runner.Run(retreated ? _effects.Retreat : _effects.Return, new TransitionPayload(!retreated, retreated), CancellationToken.None);
        }

        public void Dispose() => Runner.Dispose();
    }
}
