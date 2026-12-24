#nullable enable

using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using SampleGame.Common;
using UnityEngine;
using ZLogger;

namespace SampleGame.InGame.Result
{
    /// <summary>
    /// InGame 終了の受け。遷移の前に世界操作の受付だけ止める。
    /// </summary>
    /// <remarks>
    /// drain は lifecycle 内で await しない。遅延 companion Add が Session 終了中に祖先を再ロードしないようにする。
    /// </remarks>
    public class ResultScene : SceneBase
    {
        private readonly ILogger<ResultScene> _logger;

        public ResultScene(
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

            _logger = loggerFactory.CreateLogger<ResultScene>();
            _logger.ZLogInformation($"Create ResultScene");
        }

        protected override UniTask OnStabledImpl()
        {
            // 同期の受付停止だけ。枝 drain は待たない。
            ResolveSessionServices().StopWorldOperations();
            // 自分の祖先（InGame）を外す遷移は、hook の中で待たずに始めて戻る（Ready に達してから InGame を外す）。
            ExitInGameSceneAsync().Forget();
            return UniTask.CompletedTask;
        }

        private IInGameSessionServices ResolveSessionServices()
        {
            var parent = SceneResource.Parent
                ?? throw new System.InvalidOperationException("Result には InGameSession 親が必要です。");

            if (SceneQuery.GetLoadedScene(parent.Identity) is not IInGameSessionServices services)
            {
                throw new System.InvalidOperationException(
                    $"親シーン '{parent.Identity}' は IInGameSessionServices を提供していません。");
            }

            return services;
        }

        private async UniTaskVoid ExitInGameSceneAsync()
        {
            var result = await SceneFlow.EnterOutGameAfterArrival(Transitions, Self, SceneIds.Title, null);
            if (result is { } settled && settled.Status != SceneTransitionStatus.Completed)
            {
                _logger.ZLogError(settled.Failure ?? settled.DisplayFailure, $"Result → Title 失敗 {settled}");
            }
        }
    }
}
