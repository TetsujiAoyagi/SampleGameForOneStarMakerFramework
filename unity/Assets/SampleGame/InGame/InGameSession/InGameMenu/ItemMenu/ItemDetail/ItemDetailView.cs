#nullable enable

using System;
using UnityEngine.UIElements;

namespace SampleGame.InGame.Menu
{
    /// <summary>Item の詳細の画面の View。表示する Item は変わらないので、自分の ViewModel は持たない。</summary>
    public sealed class ItemDetailView : InGameMenuChildView
    {
        internal const string NameLabelName = "detail-name-label";
        internal const string KindLabelName = "detail-kind-label";
        internal const string DescriptionLabelName = "detail-description-label";

        /// <summary>表示する Item。Root を作る前に渡す。</summary>
        internal ItemData? Item { get; set; }

        /// <inheritdoc />
        protected override InGameMenuItem? Next => null;

        /// <inheritdoc />
        protected override void OnRootCreated(VisualElement root)
        {
            base.OnRootCreated(root);
            var item = Item ?? throw new InvalidOperationException("詳細に表示する Item がありません。");
            root.Require<Label>(NameLabelName).text = item.Name;
            root.Require<Label>(KindLabelName).text = KindText(item.Kind);
            root.Require<Label>(DescriptionLabelName).text = item.Description;
        }

        private static string KindText(ItemKind kind) => kind switch
        {
            ItemKind.Consumable => "消耗品",
            ItemKind.Material => "素材",
            ItemKind.KeyItem => "大事な物",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }
}
