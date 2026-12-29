#nullable enable

using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement
{
    /// <summary>
    /// AssetManagement が返すアセットハンドル。
    /// </summary>
    public interface IAssetHandle
    {
        /// <summary>AssetRegistry 上の正規化キー。</summary>
        string Key { get; }

        /// <summary>
        /// 共有する項目に参照が残り、backend が有効か。自分の取得を返した後も共有中は true になり得る。
        /// 最後の参照がなくなれば、同じアセットを cache から再取得してもこのハンドルは無効のまま。
        /// </summary>
        bool IsValid { get; }
    }

    /// <summary>
    /// 型付きアセットハンドル。
    /// </summary>
    public interface IAssetHandle<out T> : IAssetHandle where T : Object
    {
        /// <summary>ロード済み Unity オブジェクト。参照先が無効、または型不一致なら null。</summary>
        T? Value { get; }
    }
}
