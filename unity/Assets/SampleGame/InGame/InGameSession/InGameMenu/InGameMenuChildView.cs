#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Runtime.UISystem.Behaviors;
using OneStarMaker.Runtime.UISystem.Mvvm;
using R3;
using UnityEngine.UIElements;

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// Scene の形の子の画面に共通の View。戻る・隣へ移る・全体を閉じると、出入りの演出、取り消しを受け持つ。
    /// 中身は、画面ごとの UXML と派生の View が持つ。
    /// </summary>
    public abstract class InGameMenuChildView : UIToolkitView
    {
        internal const string BackdropName = "child-backdrop";
        internal const string PanelName = "child-panel";
        internal const string BackName = "child-back-button";
        internal const string NextName = "child-next-button";
        internal const string CloseMenuName = "child-close-menu-button";

        private BehaviorRunner? _runner;
        private InGameMenuChildViewModel? _viewModel;

        /// <summary>画面を離れる要求。1 回開くごとに 1 回まで。</summary>
        public event Action<InGameMenuLeave>? LeaveRequested;

        /// <summary>隣の画面。隣へ移る操作を持たない画面では null。</summary>
        protected abstract InGameMenuItem? Next { get; }

        /// <summary>もう離れ始めたか、まだ開いていない。新しく子を開いてはいけない。</summary>
        protected bool HasLeft => _viewModel == null || _viewModel.HasLeft;

        /// <inheritdoc />
        public override UILayer GetUILayer() => UILayer.Modal;

        /// <inheritdoc />
        protected override string? InitialFocusElementName => BackName;

        /// <inheritdoc />
        protected override void OnRootCreated(VisualElement root)
        {
            _viewModel = new InGameMenuChildViewModel();
            _viewModel.LeaveRequested += leave => LeaveRequested?.Invoke(leave);
            SetViewModel(_viewModel);
            _runner = Track(InGameMenuTransition.CreateHidden(root.Require<VisualElement>(PanelName)));

            BindLeave(root, BackName, InGameMenuLeave.Back);
            if (Next is { } next)
            {
                BindLeave(root, NextName, InGameMenuLeave.SwitchTo(next));
            }

            BindLeave(root, CloseMenuName, InGameMenuLeave.CloseMenu);

            // 余白を押しても取り消しが届くよう、UXML の child-backdrop が押下を受けて focus を持つ（根のメニューと同じ）。
            EventCallback<NavigationCancelEvent> onCancel = evt =>
            {
                evt.StopPropagation();
                HandleCancel();
            };
            root.RegisterCallback(onCancel);
            Track(Disposable.Create(() => root.UnregisterCallback(onCancel)));
        }

        /// <inheritdoc />
        public override async UniTask ViewIn(CancellationToken ct)
        {
            EnsureRootCreated();
            await InGameMenuTransition.EnterAsync(_runner!, ct);
            _viewModel!.NotifyEntered();
        }

        /// <inheritdoc />
        public override UniTask ViewOut()
        {
            // 外から終わる時（InGame の終了）も、ここで離れた事にする。
            _viewModel?.NotifyLeaving();
            return _runner == null ? UniTask.CompletedTask : InGameMenuTransition.LeaveAsync(_runner);
        }

        /// <summary>この画面を離れる。子の画面から頼まれた時も、自分のボタンと同じ 1 つの口を通る。</summary>
        internal void RequestLeave(InGameMenuLeave leave) => _viewModel?.RequestLeave(leave);

        /// <summary>取り消しを受ける。画面を離れる前に取り消す物が在る画面だけが変える。</summary>
        protected virtual void HandleCancel() => _viewModel!.RequestCancel();

        private void BindLeave(VisualElement root, string name, InGameMenuLeave leave)
            => Track(root.Require<Button>(name).BindClick(() => RequestLeave(leave)));
    }
}
