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
    /// 根のメニューの子として開く画面の Scene。戻る時は自分の個体を外し、切り替えと全体を閉じる事は根へ頼む。
    /// 画面の違いは View が持つので、装備とアイテムで同じ型を使う。
    /// </summary>
    public sealed class InGameMenuChildScene : SceneBase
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

            if (ParentScene is { } parent && parent.TryGetService<IInGameMenuRoot>(out var root))
            {
                root.LeaveChild(leave);
                return;
            }

            // 根が先に閉じ始めた。頼む相手がいないので、自分だけ終わる。
            _logger.ZLogWarning($"[InGameMenu] {Self.Identity} leaves without the root");
            Scenes.Remove(Self);
        }
    }
}
