#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Runtime.UISystem.Behaviors;
using OneStarMaker.Runtime.UISystem.Behaviors.Library;
using OneStarMaker.Runtime.UISystem.Mvvm;
using R3;
using UnityEngine;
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
        internal const string StatusName = "status-button";
        internal const string CloseName = "close-button";
        internal const string StatusBackdropName = "status-backdrop";
        internal const string StatusPanelName = "status-panel";
        internal const string StatusBackName = "status-back-button";
        internal const string StatusCloseMenuName = "status-close-menu-button";

        private const float Duration = 0.25f;
        private const float HiddenScale = 0.9f;

        private BehaviorRunner? _runner;
        private BehaviorRunner? _statusRunner;
        private InGameMenuViewModel? _viewModel;
        private VisualElement _backdrop = null!;
        private VisualElement _statusBackdrop = null!;
        private Button _statusButton = null!;
        private Button _statusBackButton = null!;

        /// <summary>閉じる要求。1 回開くごとに 1 回まで。</summary>
        public event Action<InGameMenuCloseRoute>? CloseRequested;

        /// <inheritdoc />
        public override UILayer GetUILayer() => UILayer.Modal;

        /// <inheritdoc />
        protected override string? InitialFocusElementName => StatusName;

        /// <inheritdoc />
        protected override void OnRootCreated(VisualElement root)
        {
            _backdrop = Require<VisualElement>(root, BackdropName);
            _statusBackdrop = Require<VisualElement>(root, StatusBackdropName);
            _statusButton = Require<Button>(root, StatusName);
            _statusBackButton = Require<Button>(root, StatusBackName);

            // 破棄の時、Runner の停止で子の演出の待ちが先に進む。それより前に ViewModel を止め、閉じる要求や focus の復元を出さない。
            _viewModel = Track(new InGameMenuViewModel());
            _viewModel.CloseRequested += route => CloseRequested?.Invoke(route);
            _viewModel.OpenRequested += HandleOpenRequested;
            _viewModel.LeaveRequested += _ => LeaveStatusAsync().Forget();
            _viewModel.Returned += HandleReturned;
            SetViewModel(_viewModel);

            _runner = CreateHiddenRunner(Require<VisualElement>(root, PanelName));
            _statusRunner = CreateHiddenRunner(Require<VisualElement>(root, StatusPanelName));

            Track(_statusButton.BindClick(() => _viewModel.RequestOpen(InGameMenuItem.Status)));
            Track(Require<Button>(root, CloseName).BindClick(() => HandleCloseInput(InGameMenuCloseRoute.Button)));
            Track(_statusBackButton.BindClick(() => _viewModel.RequestLeave(InGameMenuLeave.Back)));
            Track(Require<Button>(root, StatusCloseMenuName)
                .BindClick(() => _viewModel.RequestLeave(InGameMenuLeave.CloseMenu)));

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
            await EnterAsync(_runner!, ct);
        }

        /// <inheritdoc />
        public override async UniTask ViewOut()
        {
            if (_runner == null)
            {
                return;
            }

            // 子を出したまま根が外から終わる時（InGame の終了）は、子の panel だけが残って見えないように一緒に消す。
            var leavesStatus = _viewModel!.NotifyClosing();
            await UniTask.WhenAll(
                LeaveAsync(_runner),
                leavesStatus ? LeaveAsync(_statusRunner!) : UniTask.CompletedTask);
        }

        internal void HandleCloseInput(InGameMenuCloseRoute route) => _viewModel!.RequestClose(route);

        private void HandleOpenRequested(InGameMenuItem item)
        {
            // UI-SP 回避 N-2: 背面の遮断は pointer にしか効かない。子が在る間は根を無効にし、focus の移動・決定・取り消しも止める。
            _backdrop.SetEnabled(false);
            OpenStatusAsync().Forget();
        }

        private void HandleReturned(InGameMenuItem item)
        {
            _backdrop.SetEnabled(true);

            // UI-SP 回避 N-4: 画面が消えても focus は戻らない。戻さないと、mouse に触るまで Escape も矢印も効かない。
            _statusButton.Focus();
        }

        private async UniTaskVoid OpenStatusAsync()
        {
            _statusBackdrop.style.display = DisplayStyle.Flex;
            try
            {
                await EnterAsync(_statusRunner!, CancellationToken.None);
            }
            finally
            {
                if (_viewModel!.NotifyChildEntered())
                {
                    _statusBackButton.Focus();
                }
            }
        }

        private async UniTaskVoid LeaveStatusAsync()
        {
            try
            {
                await LeaveAsync(_statusRunner!);
            }
            finally
            {
                _statusBackdrop.style.display = DisplayStyle.None;
                _viewModel!.NotifyChildEnded();
            }
        }

        private BehaviorRunner CreateHiddenRunner(VisualElement panel)
        {
            panel.style.opacity = 0f;
            panel.style.scale = new Scale(new Vector3(HiddenScale, HiddenScale, 1f));
            return Track(new BehaviorRunner(panel, InterruptPolicy.Rewind));
        }

        private static UniTask EnterAsync(BehaviorRunner runner, CancellationToken ct)
            => runner.Run(
                new ParallelBehavior(
                    new FadeBehavior(0f, 1f, Duration),
                    new ScaleBehavior(HiddenScale, 1f, Duration)),
                new TransitionPayload(false, true),
                ct);

        // 入場の途中で閉じた時に見た目が跳ばないよう、今の値から始める。
        private static UniTask LeaveAsync(BehaviorRunner runner)
            => runner.Run(
                new ParallelBehavior(
                    new FadeBehavior(1f, 0f, Duration, startFromCurrent: true),
                    new ScaleBehavior(1f, HiddenScale, Duration, startFromCurrent: true)),
                new TransitionPayload(true, false),
                CancellationToken.None);

        private static T Require<T>(VisualElement root, string name)
            where T : VisualElement
            => root.Q<T>(name) ?? throw new InvalidOperationException($"{name} が見つかりません。");
    }
}
