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
    }

    /// <summary>
    /// InGame メニューの根の ViewModel。閉じる要求を 1 回だけ通す。
    /// </summary>
    /// <remarks>
    /// 退場の演出の間も View は残り、ボタンも Escape も届く。2 回目以降をここで落とし、閉じる要求を個体につき 1 つにする。
    /// </remarks>
    public sealed class InGameMenuViewModel : ViewModelBase
    {
        private bool _closed;

        /// <summary>閉じる要求。1 つの ViewModel につき 1 回まで。</summary>
        public event Action<InGameMenuCloseRoute>? CloseRequested;

        /// <summary>閉じる操作を受ける。</summary>
        /// <returns>要求として通したら true。既に通した後と、破棄の後は false。</returns>
        public bool RequestClose(InGameMenuCloseRoute route)
        {
            if (_closed)
            {
                return false;
            }

            _closed = true;
            CloseRequested?.Invoke(route);
            return true;
        }

        /// <inheritdoc />
        protected override void DisposeCore()
        {
            _closed = true;
            CloseRequested = null;
        }
    }
}
