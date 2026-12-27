#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    /// <summary>
    /// 一回の取得を識別する。公開するハンドル自身がこの登録を兼ね、明示返却と自動回収で共有する。
    /// </summary>
    internal class AssetAcquisition
    {
        internal AssetAcquisition(AssetOwner owner) => Owner = owner;

        internal AssetOwner Owner { get; }
        internal AssetRegistry.LoadedAsset? Asset { get; private set; }
        internal bool IsClosed { get; set; }
        internal int Position { get; set; } = -1;

        internal void Bind(AssetRegistry.LoadedAsset asset)
        {
            if (Asset != null)
                throw new InvalidOperationException("An acquisition cannot be registered twice.");
            Asset = asset;
        }
    }

    /// <summary>Scene または GameObject 一つの取得順。順序が変わると cache の追い出し順も変わる。</summary>
    internal sealed class AssetAcquisitionScope
    {
        private readonly List<AssetAcquisition?> _slots = new();

        internal int Count => _slots.Count;
        internal int LiveCount { get; private set; }
        internal AssetAcquisition? this[int index] => _slots[index];

        internal void Add(AssetAcquisition acquisition)
        {
            acquisition.Position = _slots.Count;
            _slots.Add(acquisition);
            LiveCount++;
        }

        // scope ごと終了する時は、順に取り出してそのまま一覧を捨てる。
        internal AssetAcquisition? Take(int index)
        {
            var acquisition = _slots[index];
            if (acquisition == null) return null;
            _slots[index] = null;
            acquisition.Position = -1;
            LiveCount--;
            return acquisition;
        }

        internal void Remove(AssetAcquisition acquisition)
        {
            int index = acquisition.Position;
            if ((uint)index >= (uint)_slots.Count || _slots[index] != acquisition)
                throw new InvalidOperationException("Acquisition is missing from its owner scope.");

            Take(index);
            if (_slots.Count <= 2 * LiveCount) return;

            // 返却済みの枠が半数を超えた時だけ、残った登録を順に詰め直す。
            int next = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                var live = _slots[i];
                if (live == null) continue;
                live.Position = next;
                _slots[next++] = live;
            }
            _slots.RemoveRange(next, _slots.Count - next);
        }
    }
}
