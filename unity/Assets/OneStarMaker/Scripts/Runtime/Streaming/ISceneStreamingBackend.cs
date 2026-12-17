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
        /// セルのアンロードを要求する。ロード中のセルの取消・Ready の後への遅らせはバックエンド側で収束する。
        /// 完了の時点は実装による（<see cref="SceneDirectorStreamingBackend"/> はセルの寿命の終わりで完了する）。
        /// </summary>
        UniTask RequestRemove(string cellId);

        /// <summary>
        /// セルがロード済み（Ready に達していて、撤去・取消が始まっていない）かを観測する。再照合（G-6）の入力。
        /// Ready の前（Stable を含む）と、撤去の始まった後は false。
        /// </summary>
        bool IsLoaded(string cellId);
    }
}
