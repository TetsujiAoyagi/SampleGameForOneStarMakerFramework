#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// Scene System の公開の入口。SceneBase には Scenes として注入される。寿命の操作と、その観測だけを持つ。
    /// 画面の切替は <see cref="Transitions.ISceneTransitions"/> がこの入口の上に組む。
    /// </summary>
    /// <remarks>
    /// 引数の誤り（null、存在しない名前、直接の子でない名前、この Director が作っていない個体）は同期の <see cref="ArgumentException"/>。
    /// 要求の失敗は要求の値（<see cref="SceneRequest"/>・<see cref="SceneRemoval"/>）で返し、await しなくても未観測例外を出さない。
    /// 失敗は Director が例外ごとに 1 回ログする。
    /// 操作は main thread で呼ぶ（ct の取消は別の thread からでもよい）。
    /// 個体の hook（OnPreLoaded・OnLoaded・OnStabled）の中から要求を出してよいが、自分の個体の Ready に依存する完了
    /// （NecessaryAlways の子から見た親の Ready・service の公開を含む）は await しない。止まる。
    /// Remove の完了は、OnStabled の中でだけ待てる（撤去は OnStabled の戻りを待たない）。ほかの hook（OnPreLoaded・OnLoaded と、
    /// 片付けの OnPreUnLoaded・OnAfterUnLoaded・ViewOut・Dispose）の中で自分か祖先の撤去を待つと、撤去がその hook の戻りを待つので止まる。
    /// 例外: NecessaryAlways の子への Remove は親の Ready まで遅れるので、その子と、その必須の子孫の OnStabled の中でも待たない。
    /// </remarks>
    public interface IScenes
    {
        /// <summary>
        /// 名前で Scene を出す。祖先と NecessaryAlways / IncrementalAlways の子は木の定義から Framework が作る。
        /// 同じ名前の個体が生きていて閉じていなければ（<see cref="ISceneInstance.IsClosing"/> でなければ）、その個体に合流する。
        /// ct はこの要求の取り下げ。他の要求や木の需要が残っていれば、個体の生成は続く。
        /// </summary>
        SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// <summary>
        /// 親の個体の下に子を出す。identity は parent の直接の子（違えば同期の <see cref="ArgumentException"/>）。
        /// 親か祖先が閉じた後・親が終わった後は受理しない（Instance は null、Status は Rejected）。
        /// 親が受理の時に Active なら子の生成はすぐ始まる。Active でなければ受理して、親が Active になった時に始める（親の OnStabled の戻りは待たない）。
        /// </summary>
        SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// <summary>
        /// 個体を外す。呼び出しの中で IsClosing が立ち、その時点の部分木（受理済みの要求とロード中の子孫を含む）が閉じる。閉じている
        /// 部分木には、どの入口でも新しい世代を作らない。ロード中の個体は、走っている段の戻りの後に、残りの入口の hook を呼ばずに外れる。
        /// await は、外部の処理が戻る限り有限の時間で、部分木の全部とその個体が終わった後に戻る。
        /// NecessaryAlways の子は、親が Ready に達するか閉じるまで遅れて外れる。部分木の中で実体の解放が失敗していれば <see cref="SceneReleaseFailedException"/>。
        /// ct は待ちをやめるだけで、撤去は止めない。既に終わっていれば、その世代の部分木の結果を返す。
        /// options は撤去の span の水準だけを決める（撤去の振る舞いは変えない）。同じ世代へは最初の Remove の値が効く。
        /// </summary>
        SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null);

        /// <summary>名前の糖衣。呼び出しの時点の <see cref="Find"/> を外す。無ければ Scene が null で、await が Reason = None を返す。</summary>
        SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null);

        /// <summary>
        /// 解放に失敗して残った実体（Unity の Scene と、Scene 所有の asset）の片付けをやり直す。対象は、呼んだ時点で、渡した個体とその子孫のうち
        /// 解放に失敗して残っている全部で、失敗した段から行う（途中の失敗で止めず、残りも試す）。この呼び出しで始める分は、深い個体から順に 1 つずつ
        /// 行う。前の呼び出しで既に走っている分は、その終わりを待たずに並んで進み、結果だけを合わせて待つ。渡した個体は、終わっていても
        /// 生きていてもよい。片付いた個体の名前は空き、また <see cref="Add"/> できる。やり直しは次の frame から始まる。
        /// 結果は、真 = 全部片付いた（対象が初めから無い時も真）、偽 = まだ残っているか、Director が閉じた。片付けの失敗は例外にせず、
        /// Director がログする（同じ失敗が続く間は初めの 1 回）。撤去の途中でまだ失敗していない物は対象でないので、
        /// <see cref="Remove(ISceneInstance, CancellationToken, SceneRemoveOptions)"/> の <see cref="SceneReleaseFailedException"/> を受けてから呼ぶ。
        /// 走っているやり直しが在る個体は、その結果を受ける。ct は待ちをやめるだけで、始めたやり直しは続く。戻り値は 1 回だけ await する。
        /// 終わった個体の結果（<see cref="ISceneInstance.WhenEnded"/>、Remove の失敗）は変わらず、OnAfterUnLoaded は呼ばない
        /// （<see cref="SceneBase"/> の Dispose は呼ぶ）。hook の中で待てる所は、同じ個体の Remove と同じ。
        /// </summary>
        UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default);

        /// <summary>
        /// その名前の最新の世代で、終わっていない物（IsClosing でもありうる）。無ければ null。
        /// Add が合流するのは、これが IsClosing でない時だけ。
        /// </summary>
        ISceneInstance? Find(string identity);

        /// <summary>Director の閉鎖。閉鎖後も取消済みとして読める。</summary>
        CancellationToken Closed { get; }

        /// <summary>観測。通知は <see cref="SceneEvent.Instance"/> を運ぶ。</summary>
        Observable<SceneEvent> Events { get; }
    }
}
