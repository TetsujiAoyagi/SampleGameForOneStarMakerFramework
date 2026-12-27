#nullable enable

namespace OneStarMaker.Runtime.AssetDescriptions
{
    /// <summary>
    /// シーンのロードタイミングを定義する。
    /// </summary>
    public enum LoadType
    {
        /// <summary>明示的な要求（IScenes の Add / AddChild）の時だけロードする。</summary>
        OnDemand,

        /// <summary>親シーンロード時に同期的（await）にロードする。</summary>
        NecessaryAlways,

        /// <summary>親シーンロード時に非同期（Forget）でバックグラウンドロードする。</summary>
        IncrementalAlways,
    }
}
