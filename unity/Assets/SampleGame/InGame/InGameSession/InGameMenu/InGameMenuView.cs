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
    /// InGame メニューの根の View。見出しと「閉じる」だけを持ち、Modal の層に Fade + Scale で出入りする。
    /// </summary>
    public sealed class InGameMenuView : UIToolkitView
    {
        internal const string BackdropName = "menu-backdrop";
        internal const string PanelName = "menu-panel";
        internal const string CloseName = "close-button";

        private const float Duration = 0.25f;
        private const float HiddenScale = 0.9f;

        private BehaviorRunner? _runner;
        private InGameMenuViewModel? _viewModel;

        /// <summary>閉じる要求。1 回開くごとに 1 回まで。</summary>
        public event Action<InGameMenuCloseRoute>? CloseRequested;

        /// <inheritdoc />
        public override UILayer GetUILayer() => UILayer.Modal;

        /// <inheritdoc />
        protected override string? InitialFocusElementName => CloseName;

        /// <inheritdoc />
        protected override void OnRootCreated(VisualElement root)
        {
            var panel = root.Q<VisualElement>(PanelName)
                ?? throw new InvalidOperationException("menu-panel が見つかりません。");
            var closeButton = root.Q<Button>(CloseName)
                ?? throw new InvalidOperationException("close-button が見つかりません。");

            _viewModel = new InGameMenuViewModel();
            _viewModel.CloseRequested += route => CloseRequested?.Invoke(route);
            SetViewModel(_viewModel);

            panel.style.opacity = 0f;
            panel.style.scale = new Scale(new Vector3(HiddenScale, HiddenScale, 1f));
            _runner = Track(new BehaviorRunner(panel, InterruptPolicy.Rewind));

            Track(closeButton.BindClick(() => HandleCloseInput(InGameMenuCloseRoute.Button)));

            // 取り消しは focus の在る要素から上がってくる。根で受け、背面へは流さない。
            // 余白を押して focus が外れると届かなくなるので、UXML の menu-backdrop が押下を受けて focus を持つ。
            // 入場の途中は、まだどこにも focus が無いので届かない。その間の取り消しは無視する仕様。
            EventCallback<NavigationCancelEvent> onCancel = evt =>
            {
                evt.StopPropagation();
                HandleCloseInput(InGameMenuCloseRoute.Cancel);
            };
            root.RegisterCallback(onCancel);
            Track(Disposable.Create(() => root.UnregisterCallback(onCancel)));
        }

        /// <inheritdoc />
        public override async UniTask ViewIn(CancellationToken ct)
        {
            EnsureRootCreated();
            await _runner!.Run(
                new ParallelBehavior(
                    new FadeBehavior(0f, 1f, Duration),
                    new ScaleBehavior(HiddenScale, 1f, Duration)),
                new TransitionPayload(false, true),
                ct);
        }

        /// <inheritdoc />
        public override async UniTask ViewOut()
        {
            if (_runner == null)
            {
                return;
            }

            // 入場の途中で閉じた時に見た目が跳ばないよう、今の値から始める。
            await _runner.Run(
                new ParallelBehavior(
                    new FadeBehavior(1f, 0f, Duration, startFromCurrent: true),
                    new ScaleBehavior(1f, HiddenScale, Duration, startFromCurrent: true)),
                new TransitionPayload(true, false),
                CancellationToken.None);
        }

        internal void HandleCloseInput(InGameMenuCloseRoute route) => _viewModel!.RequestClose(route);
    }
}
