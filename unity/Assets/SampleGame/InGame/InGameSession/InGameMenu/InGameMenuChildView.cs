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

        /// <summary>隣の画面。</summary>
        protected abstract InGameMenuItem Next { get; }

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
            BindLeave(root, NextName, InGameMenuLeave.SwitchTo(Next));
            BindLeave(root, CloseMenuName, InGameMenuLeave.CloseMenu);

            // 余白を押しても取り消しが届くよう、UXML の child-backdrop が押下を受けて focus を持つ（根のメニューと同じ）。
            EventCallback<NavigationCancelEvent> onCancel = evt =>
            {
                evt.StopPropagation();
                _viewModel.RequestCancel();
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
            => _runner == null ? UniTask.CompletedTask : InGameMenuTransition.LeaveAsync(_runner);

        private void BindLeave(VisualElement root, string name, InGameMenuLeave leave)
            => Track(root.Require<Button>(name).BindClick(() => _viewModel!.RequestLeave(leave)));
    }
}
