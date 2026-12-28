#nullable enable

using Cysharp.Threading.Tasks;

namespace OneStarMaker.Runtime.Streaming
{
    /// <summary>
    /// セルストリーミングのメカニズム層（SceneDirector 等）への差分要求インターフェース。
    /// WorldStreamingController（ポリシー層）と実装を分離する撤退ライン（21-scene-streaming.md §11）。
    /// </summary>
    public interface ISceneStreamingBackend
    {
        /// <summary>セルのロードを要求する。完了はセルの Stable 到達を保証しない（G-6）。</summary>
        UniTask RequestAdd(string cellId, int priority);

        /// <summary>
        /// セルのアンロードを要求する。ロード中のセルにも出してよく、外し方はバックエンド側が決める。
        /// 完了の時点は実装による（<see cref="SceneDirectorStreamingBackend"/> はセルの寿命の終わりで完了する）。
        /// </summary>
        UniTask RequestRemove(string cellId);

        /// <summary>
        /// セルがロード済み（Ready に達していて、撤去が受理されていない）かを観測する。再照合（G-6）の入力。
        /// Ready の前（Stable を含む）と、撤去を受理した後は false。
        /// </summary>
        bool IsLoaded(string cellId);
    }
}
