#nullable enable

using System;
using System.Threading;
using R3;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// Scene System の公開の入口。SceneBase には Scenes として注入される。寿命の操作と、その観測だけを持つ。
    /// 新しいコードはこの入口を使う。旧い <see cref="ISceneController"/>・<see cref="ISceneOperations"/> は同じ個体の上の互換である。
    /// </summary>
    /// <remarks>
    /// 引数の誤り（null、存在しない名前、直接の子でない名前、この Director が作っていない個体）は同期の <see cref="ArgumentException"/>。
    /// 要求の失敗は要求の値（<see cref="SceneRequest"/>・<see cref="SceneRemoval"/>）で返し、await しなくても未観測例外を出さない。
    /// 失敗は Director が個体ごとに 1 回ログする。
    /// 個体の hook（OnPreLoaded・OnLoaded・OnStabled）の中から要求を出してよいが、自分の個体の Ready に依存する完了
    /// （自分の子孫の要求の Ready、NecessaryAlways の子から見た親の Ready・service の公開）と、自分がまだ Active でない hook からの
    /// 自分か祖先の Remove の完了は await しない。どちらも止まる。片付けの hook（OnPreUnLoaded・OnAfterUnLoaded・ViewOut・Dispose）から、
    /// 閉じている祖先の撤去の完了を await しない（祖先の撤去がその片付けの完了を待つので止まる）。旧い入口の Unload も同じ。
    /// OnStabled の中でも、その hook が戻るまで進めない撤去は待たない。例えば親 P が NecessaryAlways の子 N を
    /// 待つ間に、N の OnStabled が Remove(P) を待つと、P の Ready まで撤去が保留されて互いに止まる。
    /// 撤去の完了は hook から戻った後に待つ。既に撤去が進んでいる祖先が Active な子を外す時は、子の Ready を待たない。
    /// </remarks>
    public interface IScenes
    {
        /// <summary>
        /// 名前で Scene を出す。祖先と NecessaryAlways / IncrementalAlways の子は木の定義から Framework が作る。
        /// 同じ名前の個体が生きていて合流を閉じていなければ（<see cref="ISceneInstance.IsClosing"/> でなければ）、その個体に合流する。
        /// ct はこの要求の取り下げ。他の要求や木の需要が残っていれば、個体の生成は続く。
        /// </summary>
        SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// <summary>
        /// 親の個体の下に子を出す。identity は parent の直接の子（違えば同期の <see cref="ArgumentException"/>）。
        /// 親か祖先が撤去を始めた後・親が終わった後は受理しない（Instance は null、Status は Rejected）。
        /// 親が受理の時に Active なら子の生成はすぐ始まる。Active でなければ受理して、子の生成は親の OnStabled が戻るまで待つ。
        /// </summary>
        SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// <summary>
        /// 個体を外す。呼び出しの中で撤去の権限が行使され（IsClosing が立つ）、その時点の部分木（受理済みの要求とロード中の子孫を含む）が
        /// 閉じる。閉じている部分木には、どの入口でも新しい世代を作らない。await は、外部の処理が戻る限り有限の時間で、部分木の全部と
        /// その個体が終わった後に戻る。部分木の中で実体の解放が失敗していれば <see cref="SceneReleaseFailedException"/>。
        /// ct は待ちをやめるだけで、撤去は止めない。既に終わっていれば、その世代の部分木の結果を返す。
        /// options は撤去の span の水準だけを決める（撤去の振る舞いは変えない）。同じ世代へは撤去の権限を最初に取った Remove の値が効く。
        /// </summary>
        SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null);

        /// <summary>名前の糖衣。呼び出しの時点の <see cref="Find"/> を外す。無ければ Scene が null で、await が Reason = None を返す。</summary>
        SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null);

        /// <summary>
        /// その名前の最新の世代で、終わっていない物（IsClosing でもありうる）。無ければ null。
        /// Add が合流するのは、これが IsClosing でない時だけ。
        /// </summary>
        ISceneInstance? Find(string identity);

        /// <summary>Director の閉鎖。閉鎖後も取消済みとして読める（<see cref="ISceneOperations.Closed"/> と同じ値）。</summary>
        CancellationToken Closed { get; }

        /// <summary>観測。通知は <see cref="SceneEvent.Instance"/> を運ぶ。</summary>
        Observable<SceneEvent> Events { get; }
    }
}
