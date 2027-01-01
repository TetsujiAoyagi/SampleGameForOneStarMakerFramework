#nullable enable

using System;
using OneStarMaker.Runtime.UISystem.Mvvm;

namespace SampleGame.InGame.Menu
{
    /// <summary>Scene の形の子の画面に共通の ViewModel。画面を離れる要求を 1 回だけ通す。</summary>
    public sealed class InGameMenuChildViewModel : ViewModelBase
    {
        private bool _entered;
        private bool _left;

        /// <summary>画面を離れ始めた。</summary>
        public bool HasLeft => _left;

        /// <summary>画面を離れる要求。1 つの ViewModel につき 1 回まで。</summary>
        public event Action<InGameMenuLeave>? LeaveRequested;

        /// <summary>入場の演出が終わり、取り消しを受けられるようになった。</summary>
        public void NotifyEntered() => _entered = true;

        /// <summary>要求とは別に、外から画面が終わり始めた。以後の操作を捨てる。</summary>
        public void NotifyLeaving() => _left = true;

        /// <summary>離れる操作を受ける。入場の途中でも通す。</summary>
        /// <returns>要求として通したら true。既に通した後と、破棄の後は false。</returns>
        public bool RequestLeave(InGameMenuLeave leave)
        {
            if (_left)
            {
                return false;
            }

            _left = true;
            LeaveRequested?.Invoke(leave);
            return true;
        }

        /// <summary>取り消しを受ける。入場の途中は無視する仕様。</summary>
        /// <returns>要求として通したら true。</returns>
        public bool RequestCancel() => _entered && RequestLeave(InGameMenuLeave.Back);

        /// <inheritdoc />
        protected override void DisposeCore()
        {
            _left = true;
            LeaveRequested = null;
        }
    }
}
