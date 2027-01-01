#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.UISystem.Behaviors;

namespace SampleGame.InGame.Menu
{
    /// <summary>行の演出の設定。1 組を全部の行で共有し、走っている演出の状態は行の Runner が持つ。</summary>
    internal sealed class ItemRowEffects
    {
        internal ItemRowEffects(
            BehaviorAsset? select, BehaviorAsset? deselect, BehaviorAsset? decide,
            BehaviorAsset? emphasize, BehaviorAsset? retreat, BehaviorAsset? @return)
        {
            Select = Build(select, nameof(select));
            Deselect = Build(deselect, nameof(deselect));
            Decide = Build(decide, nameof(decide));
            Emphasize = Build(emphasize, nameof(emphasize));
            Retreat = Build(retreat, nameof(retreat));
            Return = Build(@return, nameof(@return));
            Selected = new EndOf(Select);
            Deselected = new EndOf(Deselect);
        }

        internal IUIBehavior Select { get; }

        internal IUIBehavior Deselect { get; }

        internal IUIBehavior Decide { get; }

        /// <summary>詳細が出る前に、選択中の行をもう一段目立たせる。戻す時は <see cref="Select"/> を使う。</summary>
        internal IUIBehavior Emphasize { get; }

        /// <summary>詳細が出る前に、選んでいない行とボタンを退かせる。</summary>
        internal IUIBehavior Retreat { get; }

        internal IUIBehavior Return { get; }

        /// <summary>演出なしで、選択の演出の終わりの見た目にする。</summary>
        internal IUIBehavior Selected { get; }

        /// <summary>演出なしで、解除の演出の終わりの見た目にする。</summary>
        internal IUIBehavior Deselected { get; }

        private static IUIBehavior Build(BehaviorAsset? asset, string name)
            => asset != null
                ? asset.Build()
                : throw new InvalidOperationException($"{nameof(ItemMenuView)} に行の演出 {name} が割り当てられていません。");

        private sealed class EndOf : IUIBehavior
        {
            private readonly IUIBehavior _behavior;

            internal EndOf(IUIBehavior behavior) => _behavior = behavior;

            public UniTask ExecuteAsync(UIBehaviorContext context, CancellationToken ct)
            {
                (_behavior as ISnapBehavior)?.SnapToEnd(context);
                return UniTask.CompletedTask;
            }
        }
    }
}
