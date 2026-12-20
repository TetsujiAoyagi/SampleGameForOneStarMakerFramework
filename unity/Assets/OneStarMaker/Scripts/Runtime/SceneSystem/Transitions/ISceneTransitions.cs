#nullable enable

using System.Collections.Generic;
using System.Threading;

namespace OneStarMaker.Runtime.SceneSystem.Transitions
{
    /// <summary>
    /// 画面の切替（Switch・GoBack・履歴・表示）の入口。寿命の公開の契約（<see cref="IScenes"/>・<see cref="ISceneInstance"/>）だけの上に在る。
    /// SceneBase には Transitions として注入される。
    /// </summary>
    /// <remarks>
    /// 手順は 1 つ: 表示の Show（呼び手の ct が効くのはここだけ）→ 引き返さない点 → 旧い個体の Remove（部分木の終わりまで）→ 新しい名前の Add
    /// → 新しい個体と、その Ready の前の祖先の Ready → 履歴の確定 → Hide。旧い個体を先に外すのはメモリの山を避けるため。
    /// 重なった遷移は待たずに拒否する（Busy）。待ち行列も遷移の連鎖も持たない。連鎖は Game が、前の遷移の <see cref="SceneTransition.Result"/>
    /// の後に次を出して作る。
    /// 履歴は寿命の段が両方成立した遷移だけが変え、確定の前の <see cref="ClearHistory"/> と Director の閉鎖に勝たない。
    /// Show を呼んだ遷移は、どの終わり方でも Hide を 1 回試みる（Hide の失敗は結果に載る。表示が消えた事は保証しない）。
    /// 遷移の Result は出す名前の個体と、その Ready の前の祖先の全部の Ready に依る。その祖先の hook（OnLoaded・OnStabled）の中で
    /// Result を await すると止まる（遷移は祖先の Ready を待ち、祖先の Ready は hook の戻りを待つ）。hook からは await せず、
    /// hook が戻った後の継続で待つ（<see cref="IScenes"/> の「自分の個体の Ready に依存する完了は await しない」の 1 例）。
    /// </remarks>
    public interface ISceneTransitions
    {
        /// <summary>
        /// from を外して to を出す。from は個体で指す（同じ名前の次の世代を外さない）。null なら外さずに出し、履歴を積まない。
        /// 閉鎖・重なり・from が閉じ始めている時は同期に Rejected。to か from の名前が距離政策の候補なら同期の
        /// <see cref="System.InvalidOperationException"/>（R-3。定義の誤り）。to が null なら同期の <see cref="System.ArgumentNullException"/>。
        /// </summary>
        SceneTransition Switch(ISceneInstance? from, string to, CancellationToken ct = default, SceneTransitionOptions? options = null);

        /// <summary>
        /// 履歴の先頭 (from, to) の to の今の個体を外し、from の名前を出す（名前への復帰で、外した個体の復元ではない）。
        /// 成功した時だけ先頭を取り出す。履歴が空なら同期に Rejected(HistoryEmpty)。先頭の 2 つの名前の R-3 は Switch と同じ。
        /// </summary>
        SceneTransition GoBack(CancellationToken ct = default, SceneTransitionOptions? options = null);

        /// <summary>履歴を消す。進行中の遷移はこの後に履歴を変えない（Discarded）。</summary>
        void ClearHistory();

        /// <summary>履歴があるか。GoBack が成功する事の保証ではない。</summary>
        bool CanGoBack { get; }

        /// <summary>遷移が進行中か（進行の印）。印は Hide の後、結果を確定する前に下りる。</summary>
        bool IsBusy { get; }

        /// <summary>進行中の遷移。進行の印が立っている間だけ非 null。</summary>
        SceneTransition? Current { get; }

        /// <summary>履歴。新しい順。最大 8 件で、溢れたら最古を捨てる。</summary>
        IReadOnlyList<SceneHistoryEntry> History { get; }
    }
}
