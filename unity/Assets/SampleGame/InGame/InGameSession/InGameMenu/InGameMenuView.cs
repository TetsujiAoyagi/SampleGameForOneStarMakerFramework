#nullable enable

using System;
using System.Collections.Generic;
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
    /// InGame メニューの根の View。子の画面へ進む項目と「閉じる」を持ち、Modal の層に Fade + Scale で出入りする。
    /// ステータスは別の Scene にせず、この View の中の panel で出す。
    /// </summary>
    public sealed class InGameMenuView : UIToolkitView
    {
        internal const string BackdropName = "menu-backdrop";
        internal const string PanelName = "menu-panel";
        internal const string EquipmentName = "equipment-button";
        internal const string ItemName = "item-button";
        internal const string StatusName = "status-button";
        internal const string CloseName = "close-button";
        internal const string StatusBackdropName = "status-backdrop";
        internal const string StatusPanelName = "status-panel";
        internal const string StatusBackName = "status-back-button";
        internal const string StatusNextName = "status-next-button";
        internal const string StatusCloseMenuName = "status-close-menu-button";

        private readonly Dictionary<InGameMenuItem, Button> _items = new();
        private BehaviorRunner? _runner;
        private BehaviorRunner? _statusRunner;
        private InGameMenuViewModel? _viewModel;
        private VisualElement _backdrop = null!;
        private VisualElement _statusBackdrop = null!;
        private Button _statusBackButton = null!;

        /// <summary>閉じる要求。1 回開くごとに 1 回まで。</summary>
        public event Action<InGameMenuCloseRoute>? CloseRequested;

        /// <summary>Scene の形の子を開く要求。受けた側は、子が終わったら必ず <see cref="NotifyChildEnded"/> を呼ぶ。</summary>
        internal event Action<InGameMenuItem>? OpenSceneRequested;

        /// <summary>今の Scene の形の子を終わらせる要求。</summary>
        internal event Action? LeaveSceneRequested;

        /// <inheritdoc />
        public override UILayer GetUILayer() => UILayer.Modal;

        /// <inheritdoc />
        protected override string? InitialFocusElementName => EquipmentName;

        /// <inheritdoc />
        protected override void OnRootCreated(VisualElement root)
        {
            _backdrop = root.Require<VisualElement>(BackdropName);
            _statusBackdrop = root.Require<VisualElement>(StatusBackdropName);
            _statusBackButton = root.Require<Button>(StatusBackName);

            // 破棄の時、Runner の停止で子の演出の待ちが先に進む。それより前に ViewModel を止め、閉じる要求や focus の復元を出さない。
            _viewModel = Track(new InGameMenuViewModel());
            _viewModel.CloseRequested += route => CloseRequested?.Invoke(route);
            _viewModel.OpenRequested += HandleOpenRequested;
            _viewModel.LeaveRequested += HandleLeaveRequested;
            _viewModel.Returned += HandleReturned;
            SetViewModel(_viewModel);

            InGameMenuSlideTrial.BindKeys(root, root.Require<Label>("title-label"));
            _runner = Track(InGameMenuTransition.CreateHidden(root.Require<VisualElement>(PanelName)));
            _statusRunner = Track(InGameMenuTransition.CreateHidden(root.Require<VisualElement>(StatusPanelName)));

            BindItem(root, EquipmentName, InGameMenuItem.Equipment);
            BindItem(root, ItemName, InGameMenuItem.Item);
            BindItem(root, StatusName, InGameMenuItem.Status);
            Track(root.Require<Button>(CloseName).BindClick(() => HandleCloseInput(InGameMenuCloseRoute.Button)));
            BindStatusLeave(_statusBackButton, InGameMenuLeave.Back);
            BindStatusLeave(root.Require<Button>(StatusNextName), InGameMenuLeave.SwitchTo(InGameMenuItem.Equipment));
            BindStatusLeave(root.Require<Button>(StatusCloseMenuName), InGameMenuLeave.CloseMenu);
            SetStatusFocusable(false);

            // 取り消しは focus の在る要素から上がってくる。根で受け、背面へは流さない。
            // 余白を押して focus が外れると届かなくなるので、UXML の 2 つの backdrop が押下を受けて focus を持つ。
            // 根の入場の途中は、まだどこにも focus が無いので届かない。その間の取り消しは無視する仕様。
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
        }

        /// <inheritdoc />
        public override async UniTask ViewOut()
        {
            if (_runner == null)
            {
                return;
            }

            // 子を出したまま根が外から終わる時（InGame の終了）は、子の panel だけが残って見えないように一緒に消す。
            // Scene の形の子は、Scene System が自分の退場を走らせる。
            var leavesStatus = _viewModel!.NotifyClosing() && _viewModel.Current == InGameMenuItem.Status;
            await UniTask.WhenAll(
                InGameMenuTransition.LeaveAsync(_runner),
                leavesStatus ? InGameMenuTransition.LeaveAsync(_statusRunner!) : UniTask.CompletedTask);
        }

        internal void HandleCloseInput(InGameMenuCloseRoute route) => _viewModel!.RequestClose(route);

        internal void RequestLeave(InGameMenuLeave leave) => _viewModel!.RequestLeave(leave);

        internal void NotifyChildEnded() => _viewModel!.NotifyChildEnded();

        private void BindItem(VisualElement root, string name, InGameMenuItem item)
        {
            var button = root.Require<Button>(name);
            _items.Add(item, button);
            Track(button.BindClick(() => _viewModel!.RequestOpen(item)));
        }

        // 切り替えた直後は、消えたステータスのボタンにまだ focus が残りうる。その決定で次の子を閉じない。
        private void BindStatusLeave(Button button, InGameMenuLeave leave)
            => Track(button.BindClick(() =>
            {
                if (_viewModel!.Current == InGameMenuItem.Status) RequestLeave(leave);
            }));

        // 根の入場の途中に開くと、根の初期 focus がステータスのボタンへ落ちる。見えるまでは focus の候補から外す（click は効く）。
        private void SetStatusFocusable(bool focusable)
            => _statusBackdrop.Query<Button>().ForEach(button => button.focusable = focusable);

        private void HandleOpenRequested(InGameMenuItem item)
        {
            // UI-SP 回避 N-2: 背面の遮断は pointer にしか効かない。子が在る間は根を無効にし、focus の移動・決定・取り消しも止める。
            _backdrop.SetEnabled(false);
            if (item == InGameMenuItem.Status) OpenStatusAsync().Forget();
            else OpenSceneRequested?.Invoke(item);
        }

        private void HandleLeaveRequested(InGameMenuItem item)
        {
            if (item == InGameMenuItem.Status) LeaveStatusAsync().Forget();
            else LeaveSceneRequested?.Invoke();
        }

        private void HandleReturned(InGameMenuItem item)
        {
            _backdrop.SetEnabled(true);

            // UI-SP 回避 N-4: 画面が消えても focus は戻らない。戻さないと、mouse に触るまで Escape も矢印も効かない。
            _items[item].Focus();
        }

        private async UniTaskVoid OpenStatusAsync()
        {
            _statusBackdrop.style.display = DisplayStyle.Flex;
            try
            {
                await InGameMenuTransition.EnterAsync(_statusRunner!, CancellationToken.None);
            }
            finally
            {
                if (_viewModel!.NotifyChildEntered())
                {
                    SetStatusFocusable(true);
                    _statusBackButton.Focus();
                }
            }
        }

        private async UniTaskVoid LeaveStatusAsync()
        {
            try
            {
                await InGameMenuTransition.LeaveAsync(_statusRunner!);
            }
            finally
            {
                _statusBackdrop.style.display = DisplayStyle.None;
                SetStatusFocusable(false);
                _viewModel!.NotifyChildEnded();
            }
        }
    }
}
