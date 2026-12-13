#nullable enable

using System.Threading;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Runtime.Streaming
{
    /// <summary>
    /// 既存の <see cref="ISceneStreamingBackend"/> に足す任意の能力。セルの要求を、要求の結果と作用した個体の寿命に分けて返す。
    /// 独自の操作型や寿命表は持たず、SceneSystem の <see cref="SceneOperation"/> と閉鎖の信号をそのまま転送する。
    /// 既存の backend の interface と呼び出しは変えない。追跡が要る呼び手（季節の枝）だけがこの型を要求する。
    /// </summary>
    public interface ITrackedSceneStreamingBackend : ISceneStreamingBackend
    {
        /// <summary>セルの Add を発行する。完了はセルの Stable 到達を保証しない（G-6）。</summary>
        SceneOperation BeginAdd(string cellId, int priority);

        /// <summary>セルの Remove を発行する。窓内キャンセル/保留はバックエンド側で収束する。</summary>
        SceneOperation BeginRemove(string cellId);

        /// <summary>委譲先の閉鎖。個体の有無と無関係に、発行の時点から観測できる。</summary>
        CancellationToken Closed { get; }
    }
}
