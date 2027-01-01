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
    /// メニューの画面の子として開く画面の Scene。戻る時は自分の個体を外し、切り替えと全体を閉じる事は親へ頼む。
    /// 画面の違いは View が持つ。自分の子を開く画面と、値を受け取る画面だけが派生する。
    /// </summary>
    public class InGameMenuChildScene : SceneBase
    {
        private readonly ILogger<InGameMenuChildScene> _logger;
        private InGameMenuChildView? _view;

        public InGameMenuChildScene(SceneResource sceneResource, ISceneQuery sceneQuery, ILoggerFactory loggerFactory)
            : base(sceneResource, sceneQuery)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            _logger = loggerFactory.CreateLogger<InGameMenuChildScene>();
        }

        /// <inheritdoc />
        protected override UniTask OnLoadedImpl(CancellationToken ct)
        {
            _view = UIView as InGameMenuChildView;
            if (_view == null)
            {
                throw new InvalidOperationException($"{SceneResource.Identity} の Scene に InGameMenuChildView がありません。");
            }

            _view.LeaveRequested += HandleLeaveRequested;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        protected override UniTask OnAfterUnLoadedImpl()
        {
            if (_view != null)
            {
                _view.LeaveRequested -= HandleLeaveRequested;
            }

            _view = null;
            return UniTask.CompletedTask;
        }

        private void HandleLeaveRequested(InGameMenuLeave leave)
        {
            if (leave.ReturnsToRoot)
            {
                Scenes.Remove(Self);
                return;
            }

            if (ParentScene is { } parent && parent.TryGetService<IInGameMenuParent>(out var menu))
            {
                menu.LeaveChild(leave);
                return;
            }

            // 親が先に閉じ始めた。頼む相手がいないので、自分だけ終わる。
            _logger.ZLogWarning($"[InGameMenu] {Self.Identity} leaves without the parent");
            Scenes.Remove(Self);
        }
    }
}
