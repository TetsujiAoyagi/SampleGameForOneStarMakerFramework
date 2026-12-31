#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine;
using ZLogger;

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// InGame メニューの根の Scene。閉じる操作を受けたら自分の個体を外す。
    /// </summary>
    /// <remarks>
    /// ゲームの入力の停止と復帰は開いた側（<c>InGameMenuInput</c>）が持つ。片付けの hook は対になる入口に入った個体にだけ
    /// 呼ばれるので、ここに置くと入場の途中で閉じた時に対が崩れうる。
    /// </remarks>
    public sealed class InGameMenuScene : SceneBase
    {
        private readonly ILogger<InGameMenuScene> _logger;
        private InGameMenuView? _view;

        public InGameMenuScene(SceneResource sceneResource, ISceneQuery sceneQuery, ILoggerFactory loggerFactory)
            : base(sceneResource, sceneQuery)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            _logger = loggerFactory.CreateLogger<InGameMenuScene>();
        }

        /// <inheritdoc />
        protected override UniTask OnLoadedImpl(CancellationToken ct)
        {
            _view = UIView as InGameMenuView;
            if (_view == null)
            {
                throw new InvalidOperationException("InGameMenu.unity に InGameMenuView がありません。");
            }

            _view.CloseInput += HandleCloseInput;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        protected override UniTask OnAfterUnLoadedImpl()
        {
            // 退場の演出の間の操作も記録に残すので、撤去の始まりではなく終わりで外す。
            if (_view != null)
            {
                _view.CloseInput -= HandleCloseInput;
            }

            _view = null;
            return UniTask.CompletedTask;
        }

        private void HandleCloseInput(InGameMenuCloseRoute route, bool accepted)
        {
            var by = route.ToString();
            var frame = Time.frameCount;
            _logger.ZLogInformation($"[UI-SP-1] menu close-input by={by} accepted={accepted} frame={frame} seq={Self.Sequence}");
            if (accepted)
            {
                // 名前ではなく自分の個体を外す（同じ名前の次の世代へ届かない）。失敗は Director がログする。
                Scenes.Remove(Self);
            }
        }
    }
}
