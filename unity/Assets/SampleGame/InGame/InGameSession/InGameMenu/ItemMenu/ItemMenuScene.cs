#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using ZLogger;

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// アイテムの画面の Scene。詳細を自分の子の個体として開き、詳細の終わりで一覧を操作できる状態へ戻す。
    /// 詳細から頼まれた「全体を閉じる」は、自分の画面を離れる要求として根へ渡す。
    /// </summary>
    public sealed class ItemMenuScene : InGameMenuChildScene, IInGameMenuParent
    {
        internal const string DetailIdentity = "ItemDetail";

        private readonly ILogger<ItemMenuScene> _logger;
        private ItemMenuView? _view;

        public ItemMenuScene(SceneResource sceneResource, ISceneQuery sceneQuery, ILoggerFactory loggerFactory)
            : base(sceneResource, sceneQuery, loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<ItemMenuScene>();
        }

        void IInGameMenuParent.LeaveChild(InGameMenuLeave leave)
        {
            if (_view != null)
            {
                _view.RequestLeave(leave);
            }
        }

        /// <inheritdoc />
        protected override async UniTask OnLoadedImpl(CancellationToken ct)
        {
            await base.OnLoadedImpl(ct);
            _view = UIView as ItemMenuView;
            if (_view == null)
            {
                throw new InvalidOperationException("ItemMenu.unity に ItemMenuView がありません。");
            }

            _view.Position = Context?.Get<ItemListPosition>() ?? _view.Position;
            _view.DetailRequested += HandleDetailRequested;
        }

        /// <inheritdoc />
        protected override UniTask OnAfterUnLoadedImpl()
        {
            if (_view != null)
            {
                _view.DetailRequested -= HandleDetailRequested;
            }

            _view = null;
            return base.OnAfterUnLoadedImpl();
        }

        private void HandleDetailRequested(ItemData item)
        {
            ISceneInstance? detail = null;
            try
            {
                var context = new SceneContext();
                context.Set(item);
                var request = Scenes.AddChild(Self, DetailIdentity, options: new SceneAddOptions { Context = context });
                detail = request.Instance;
                if (detail == null)
                {
                    _logger.ZLogWarning($"[ItemMenu] detail rejected: {request.Rejection.ToString()}");
                }
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"[ItemMenu] detail open failed");
            }

            if (detail == null)
            {
                NotifyDetailEnded();
                return;
            }

            WatchDetailAsync(detail).Forget();
        }

        // 一覧へ戻す契機は詳細の終わりの 1 か所だけにする（根のメニューと同じ）。
        private async UniTaskVoid WatchDetailAsync(ISceneInstance detail)
        {
            var end = await detail.WhenEnded;
            _logger.ZLogInformation($"[ItemMenu] detail ended seq={detail.Sequence} reason={end.Reason.ToString()}");
            NotifyDetailEnded();
        }

        private void NotifyDetailEnded()
        {
            // 画面ごと終わる時は、詳細が先に終わる。閉じ始めた一覧を操作できる状態へ戻さない。
            if (_view != null && !Self.IsClosing)
            {
                _view.NotifyDetailEnded();
            }
        }
    }
}
