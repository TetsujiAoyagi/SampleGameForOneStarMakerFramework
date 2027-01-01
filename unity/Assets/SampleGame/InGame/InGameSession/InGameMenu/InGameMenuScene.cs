#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using ZLogger;

namespace SampleGame.InGame.Menu
{
    /// <summary>子の画面が、自分だけでは決められない事を親の画面へ頼む口。</summary>
    internal interface IInGameMenuParent
    {
        /// <summary>今の子を終わらせ、その後に <paramref name="leave"/> の事をする。親だけで済まない分は、親がさらに上へ頼む。</summary>
        void LeaveChild(InGameMenuLeave leave);
    }

    /// <summary>
    /// InGame メニューの根の Scene。子の画面を自分の子の個体として開き、閉じる操作を受けたら自分の個体を外す。
    /// </summary>
    /// <remarks>
    /// ゲームの入力の停止と復帰は開いた側（<c>InGameMenuInput</c>）が持つ。片付けの hook は対になる入口に入った個体にだけ
    /// 呼ばれるので、ここに置くと入場の途中で閉じた時に対が崩れうる。
    /// </remarks>
    public sealed class InGameMenuScene : SceneBase, IInGameMenuParent
    {
        private readonly ILogger<InGameMenuScene> _logger;
        private readonly ItemListPosition _itemPosition = new();
        private InGameMenuView? _view;
        private ISceneInstance? _child;

        public InGameMenuScene(SceneResource sceneResource, ISceneQuery sceneQuery, ILoggerFactory loggerFactory)
            : base(sceneResource, sceneQuery)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            _logger = loggerFactory.CreateLogger<InGameMenuScene>();
        }

        void IInGameMenuParent.LeaveChild(InGameMenuLeave leave)
        {
            if (_view != null)
            {
                _view.RequestLeave(leave);
            }
        }

        /// <inheritdoc />
        protected override UniTask OnLoadedImpl(CancellationToken ct)
        {
            _view = UIView as InGameMenuView;
            if (_view == null)
            {
                throw new InvalidOperationException("InGameMenu.unity に InGameMenuView がありません。");
            }

            _view.CloseRequested += HandleCloseRequested;
            _view.OpenSceneRequested += HandleOpenSceneRequested;
            _view.LeaveSceneRequested += HandleLeaveSceneRequested;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        protected override UniTask OnAfterUnLoadedImpl()
        {
            if (_view != null)
            {
                _view.CloseRequested -= HandleCloseRequested;
                _view.OpenSceneRequested -= HandleOpenSceneRequested;
                _view.LeaveSceneRequested -= HandleLeaveSceneRequested;
            }

            _view = null;
            return UniTask.CompletedTask;
        }

        private void HandleCloseRequested(InGameMenuCloseRoute route)
        {
            _logger.ZLogInformation($"[InGameMenu] close requested by {route.ToString()} seq={Self.Sequence}");
            // 名前ではなく自分の個体を外す（同じ名前の次の世代へ届かない）。失敗は Director がログする。
            Scenes.Remove(Self);
        }

        private void HandleOpenSceneRequested(InGameMenuItem item)
        {
            try
            {
                var request = Scenes.AddChild(Self, IdentityOf(item), options: OptionsOf(item));
                _child = request.Instance;
                if (_child == null)
                {
                    _logger.ZLogWarning($"[InGameMenu] {item.ToString()} rejected: {request.Rejection.ToString()}");
                }
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"[InGameMenu] {item.ToString()} open failed");
                _child = null;
            }

            if (_child == null)
            {
                _view!.NotifyChildEnded();
                return;
            }

            WatchChildAsync(_child).Forget();
        }

        private void HandleLeaveSceneRequested()
        {
            if (_child != null)
            {
                Scenes.Remove(_child);
            }
        }

        // 根へ戻す契機は子の終わりの 1 か所だけにする。正常・入場の途中・ロードの失敗のどれで終わっても、根が覆われたまま残らない。
        private async UniTaskVoid WatchChildAsync(ISceneInstance child)
        {
            var end = await child.WhenEnded;
            _logger.ZLogInformation($"[InGameMenu] {child.Identity} ended seq={child.Sequence} reason={end.Reason.ToString()}");
            _child = null;

            // 根ごと終わる時は、子が先に終わる。閉じ始めた根を操作できる状態へ戻さない。
            if (_view != null && !Self.IsClosing)
            {
                _view.NotifyChildEnded();
            }
        }

        private SceneAddOptions? OptionsOf(InGameMenuItem item)
        {
            if (item != InGameMenuItem.Item)
            {
                return null;
            }

            var context = new SceneContext();
            context.Set(_itemPosition);
            return new SceneAddOptions { Context = context };
        }

        private static string IdentityOf(InGameMenuItem item) => item switch
        {
            InGameMenuItem.Equipment => "EquipmentMenu",
            InGameMenuItem.Item => "ItemMenu",
            _ => throw new ArgumentOutOfRangeException(nameof(item), item, "Scene の形の子ではありません。"),
        };
    }
}
