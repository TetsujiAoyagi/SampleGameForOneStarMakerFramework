#nullable enable

using System;
using OneStarMaker.Runtime.UISystem.Mvvm;

namespace SampleGame.InGame.Menu
{
    /// <summary>メニューを閉じる操作の経路。</summary>
    public enum InGameMenuCloseRoute
    {
        /// <summary>「閉じる」ボタン。</summary>
        Button,

        /// <summary>UI Toolkit の取り消し（keyboard の Escape、gamepad の east button）。</summary>
        Cancel,

        /// <summary>子の画面の「メニューを閉じる」。子が終わった後に通る。</summary>
        Child,
    }

    /// <summary>根から進める子の画面。</summary>
    public enum InGameMenuItem
    {
        /// <summary>装備。根の子の Scene で出す。</summary>
        Equipment,

        /// <summary>アイテム。根の子の Scene で出す。</summary>
        Item,

        /// <summary>ステータス。根の View の中の panel で出す。</summary>
        Status,
    }

    /// <summary>子の画面が終わった後に、根がする事。</summary>
    public readonly struct InGameMenuLeave
    {
        private InGameMenuLeave(bool closesMenu, InGameMenuItem? next)
        {
            ClosesMenu = closesMenu;
            Next = next;
        }

        /// <summary>根へ戻る。</summary>
        public static InGameMenuLeave Back => default;

        /// <summary>メニュー全体を閉じる。</summary>
        public static InGameMenuLeave CloseMenu => new(true, null);

        internal bool ReturnsToRoot => !ClosesMenu && Next == null;

        internal bool ClosesMenu { get; }

        internal InGameMenuItem? Next { get; }

        /// <summary>根を見せずに、別の子へ切り替える。</summary>
        public static InGameMenuLeave SwitchTo(InGameMenuItem next) => new(false, next);
    }

    /// <summary>
    /// InGame メニューの根の ViewModel。「今の子」を 1 つだけ持ち、遷移の途中の要求をここで落とす。
    /// </summary>
    /// <remarks>
    /// 規則は「最初の 1 つを通し、それが終わるまで残りを捨てる」。演出の間も View は残り、ボタンも Escape も届くので、
    /// 後から来た要求で望まない画面が出ないようにする。子が在る間は根を覆い、根への操作も通さない。
    /// </remarks>
    public sealed class InGameMenuViewModel : ViewModelBase
    {
        private bool _closed;
        private bool _entered;
        private InGameMenuLeave? _leave;

        /// <summary>閉じる要求。1 つの ViewModel につき 1 回まで。</summary>
        public event Action<InGameMenuCloseRoute>? CloseRequested;

        /// <summary>子を開く要求。受けた側は、子が終わったら必ず <see cref="NotifyChildEnded"/> を呼ぶ。</summary>
        public event Action<InGameMenuItem>? OpenRequested;

        /// <summary>今の子を終わらせる要求。1 つの子につき 1 回まで。</summary>
        public event Action<InGameMenuItem>? LeaveRequested;

        /// <summary>子が終わり、根へ戻った。引数は最後に開いた項目。</summary>
        public event Action<InGameMenuItem>? Returned;

        /// <summary>今の子。無ければ null。</summary>
        public InGameMenuItem? Current { get; private set; }

        /// <summary>閉じる操作を受ける。</summary>
        /// <returns>要求として通したら true。子が在る間、既に通した後、破棄の後は false。</returns>
        public bool RequestClose(InGameMenuCloseRoute route)
        {
            if (_closed || Current != null)
            {
                return false;
            }

            _closed = true;
            CloseRequested?.Invoke(route);
            return true;
        }

        /// <summary>子を開く操作を受ける。</summary>
        /// <returns>要求として通したら true。子が在る間と、閉じ始めた後は false。</returns>
        public bool RequestOpen(InGameMenuItem item)
        {
            if (_closed || Current != null)
            {
                return false;
            }

            Current = item;
            _entered = false;
            _leave = null;
            OpenRequested?.Invoke(item);
            return true;
        }

        /// <summary>今の子を終わらせる操作を受ける。入場の途中でも通す。</summary>
        /// <returns>要求として通したら true。</returns>
        public bool RequestLeave(InGameMenuLeave leave)
        {
            if (_closed || _leave != null || Current is not { } item)
            {
                return false;
            }

            _leave = leave;
            LeaveRequested?.Invoke(item);
            return true;
        }

        /// <summary>取り消しを 1 段だけ通す。子が在れば子を、無ければ根を閉じる。</summary>
        /// <returns>要求として通したら true。子の入場の途中は無視する仕様なので false。</returns>
        public bool RequestCancel()
        {
            if (Current == null)
            {
                return RequestClose(InGameMenuCloseRoute.Cancel);
            }

            return _entered && RequestLeave(InGameMenuLeave.Back);
        }

        /// <summary>根が閉じ始めた。以後の操作を捨て、子が終わっても根を操作できる状態へ戻さない。</summary>
        /// <returns>まだ終わり始めていない子が在り、一緒に消す必要が在れば true。</returns>
        public bool NotifyClosing()
        {
            _closed = true;
            return Current != null && _leave == null;
        }

        /// <summary>子の入場の演出が終わった。</summary>
        /// <returns>子が操作を受ける状態になったら true。途中で終わり始めた時と、破棄の後は false。</returns>
        public bool NotifyChildEntered()
        {
            if (_closed || Current == null || _leave != null)
            {
                return false;
            }

            _entered = true;
            return true;
        }

        /// <summary>子が終わった（失敗で終わった時も呼ぶ）。根へ戻るか、続けてメニュー全体を閉じる。</summary>
        public void NotifyChildEnded()
        {
            if (_closed || Current is not { } item)
            {
                return;
            }

            var leave = _leave;
            Current = null;
            _leave = null;
            _entered = false;

            // 全体を閉じる時と切り替える時は Returned を出さない。根が一瞬でも操作できると、別の子を開けてしまう。
            if (leave?.ClosesMenu == true)
            {
                RequestClose(InGameMenuCloseRoute.Child);
                return;
            }

            if (leave?.Next is { } next)
            {
                RequestOpen(next);
                return;
            }

            Returned?.Invoke(item);
        }

        /// <inheritdoc />
        protected override void DisposeCore()
        {
            _closed = true;
            CloseRequested = null;
            OpenRequested = null;
            LeaveRequested = null;
            Returned = null;
        }
    }
}
