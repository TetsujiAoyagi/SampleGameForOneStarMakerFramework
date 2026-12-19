#nullable enable

using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using SampleGame.Common;
using ZLogger;

namespace SampleGame.OutGame.Home
{
    public class HomeScene : SceneBase
    {
        private readonly ILogger<HomeScene> _logger;

        public HomeScene(
            SceneResource sceneResource,
            ISceneQuery sceneQuery,
            ISceneController sceneController,
            ILoggerFactory loggerFactory)
            : base(sceneResource, sceneQuery, sceneController)
        {
            if (loggerFactory == null)
            {
                throw new System.ArgumentNullException(nameof(loggerFactory));
            }

            // Scene ごとのカテゴリを維持するため、文字列カテゴリではなく型付き logger を使用する。
            // DebugStudio 側で発生元 Scene を絞り込めることを優先する。
            _logger = loggerFactory.CreateLogger<HomeScene>();

            _logger.ZLogInformation($"Create HomeScene");

        }


        protected override UniTask OnStabledImpl()
        {
            _logger.ZLogInformation($"OnStabledImpl HomeScene");
            // 自分を出している遷移（Title → Home）は自分の Ready を待つので、ここでは待たずに始めて戻る。
            // 着いたら（Ready と、その遷移の結果の後に）InGame へ進む。初期セルは Session 側 WorldStreamingController が Focus から載せる。
            EnterInGameAsync().Forget();
            return UniTask.CompletedTask;
        }

        private async UniTaskVoid EnterInGameAsync()
        {
            var result = await SceneFlow.EnterInGameAfterArrival(Transitions, Self);
            if (result is { } settled && settled.Status != SceneTransitionStatus.Completed)
            {
                _logger.ZLogError(settled.Failure ?? settled.DisplayFailure, $"Home → InGame 失敗 {settled}");
            }
        }
    }
}
