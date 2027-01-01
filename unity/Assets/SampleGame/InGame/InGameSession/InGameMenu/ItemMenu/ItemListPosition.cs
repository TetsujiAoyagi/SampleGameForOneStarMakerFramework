#nullable enable

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// 一覧の位置の控え。別の画面へ切り替えると一覧は作り直されるので、根のメニューが持ち、開くたびに渡す。
    /// メニュー全体を閉じると、根と一緒に消える。
    /// </summary>
    internal sealed class ItemListPosition
    {
        /// <summary>選択中だった番号。まだ控えていないか、並びが空だったら null。</summary>
        internal int? SelectedId { get; set; }

        internal float ScrollY { get; set; }
    }
}
