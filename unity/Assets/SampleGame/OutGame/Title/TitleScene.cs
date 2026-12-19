#nullable enable

using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using SampleGame.Common;
using SampleGame.OutGame.Background;
using System;
using System.Threading;
using ZLogger;

namespace SampleGame.OutGame.Title
{
    /// <summary>
    /// タイトル画面シーン。
    /// </summary>
    public sealed class TitleScene : SceneBase
    {
        private readonly ILogger<TitleScene> _logger;

        public TitleScene(SceneResource sceneResource, ISceneQuery sceneQuery, ISceneController sceneController, ILoggerFactory loggerFactory)
            : base(sceneResource, sceneQuery, sceneController)
        {
            if (loggerFactory == null)
            {
                throw new System.ArgumentNullException(nameof(loggerFactory));
            }

            // Scene ごとのカテゴリを維持するため、文字列カテゴリではなく型付き logger を使用する。
            // DebugStudio 側で発生元 Scene を絞り込めることを優先する。
            _logger = loggerFactory.CreateLogger<TitleScene>();

            _logger.ZLogInformation($"Create TitleScene");
        }

        protected override void OnInitialize()
        {
            _logger.ZLogInformation($"Initialized.");
        }


        protected override async UniTask OnLoadedImpl(CancellationToken ct)
        {
            _logger.ZLogInformation($"Loaded.");

            if (UIView is TitleView titleView)
            {
                titleView.OnStartRequested += HandleStartRequested;

                if (titleView.BackgroundDefinition != null)
                {
                    RequestParentBackground(titleView.BackgroundDefinition);
                }
            }

            await UniTask.CompletedTask;
        }

        protected override UniTask OnPreUnLoadedImpl()
        {
            if (UIView is TitleView titleView)
            {
                titleView.OnStartRequested -= HandleStartRequested;
            }

            return UniTask.CompletedTask;
        }

        private void HandleStartRequested()
        {
            // 購読は Ready の前の OnLoaded なので、Ready の前の押下と、遷移の間の連打がここに届く。どちらも遷移を出さずに落とす。
            if (!SceneFlow.CanStartSwitch(Self, Transitions.IsBusy))
            {
                _logger.ZLogInformation($"Start ignored (not ready or a transition is in progress).");
                return;
            }

            _logger.ZLogInformation($"Start requested.");
            // 投げっぱなし
            SwitchToHomeAsync().Forget();
        }

        private async UniTaskVoid SwitchToHomeAsync()
        {
            // 外す Scene は自分の個体で指す（同じ名前の次の世代を外さない）。
            var result = await Transitions.Switch(Self, SceneIds.HomeScene.idToName()).Result;
            if (result.Status != SceneTransitionStatus.Completed)
            {
                _logger.ZLogError(result.Failure ?? result.DisplayFailure, $"Title → Home 失敗 {result}");
                // 必要なら UI にエラー表示。再 throw しない（Forget 経路）
            }
        }

        private void RequestParentBackground(OutGameBackgroundDefinition definition)
        {
            var parent = SceneResource.Parent
                ?? throw new System.InvalidOperationException("TitleScene には OutGame 親シーンが必要です。");

            if (SceneQuery.GetLoadedScene(parent.Identity) is not IOutGameBackgroundRequests requests)
            {
                throw new System.InvalidOperationException(
                    $"親シーン '{parent.Identity}' は共有背景要求を提供していません。");
            }

            requests.Request(definition);
        }
    }
}
