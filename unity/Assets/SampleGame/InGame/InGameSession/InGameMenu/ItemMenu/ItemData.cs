#nullable enable

using System;
using System.Collections.Generic;

namespace SampleGame.InGame.Menu
{
    /// <summary>Item の種別。一覧の行の表示の形式を選ぶのに使う。</summary>
    public enum ItemKind
    {
        /// <summary>消耗品。</summary>
        Consumable,

        /// <summary>素材。</summary>
        Material,

        /// <summary>大事な物。</summary>
        KeyItem,
    }

    /// <summary>一覧に出す Item 1 件。保存も効果も持たない、表示を確かめるためのダミー。</summary>
    public sealed class ItemData
    {
        public ItemData(int id, string name, ItemKind kind, string description)
        {
            Id = id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Kind = kind;
            Description = description ?? throw new ArgumentNullException(nameof(description));
        }

        /// <summary>一覧の中で重ならない番号。</summary>
        public int Id { get; }

        public string Name { get; }

        public ItemKind Kind { get; }

        public string Description { get; }
    }

    /// <summary>ダミーの Item の固定の表。</summary>
    internal static class ItemTable
    {
        private static readonly (string Name, ItemKind Kind, string Description)[] Families =
        {
            ("回復薬", ItemKind.Consumable, "体力を少し戻す"),
            ("解毒薬", ItemKind.Consumable, "毒を消す"),
            ("携帯食料", ItemKind.Consumable, "空腹を満たす"),
            ("鉄鉱石", ItemKind.Material, "武具の素材になる"),
            ("古い鍵", ItemKind.KeyItem, "どこかの扉に合う"),
            ("薬草", ItemKind.Material, "薬の素材になる"),
            ("発煙筒", ItemKind.Consumable, "位置を知らせる"),
            ("木材", ItemKind.Material, "加工しやすい"),
            ("地図の切れ端", ItemKind.KeyItem, "集めると場所が分かる"),
            ("布", ItemKind.Material, "包帯にも使える"),
        };

        private static readonly string[] Grades = { "I", "II", "III", "IV", "V" };

        /// <summary>50 件の表を作る。番号は 1 から。</summary>
        internal static IReadOnlyList<ItemData> CreateDefault()
        {
            var items = new List<ItemData>(Families.Length * Grades.Length);
            foreach (var grade in Grades)
            {
                foreach (var (name, kind, description) in Families)
                {
                    items.Add(new ItemData(items.Count + 1, $"{name} {grade}", kind, description));
                }
            }

            return items;
        }
    }
}
