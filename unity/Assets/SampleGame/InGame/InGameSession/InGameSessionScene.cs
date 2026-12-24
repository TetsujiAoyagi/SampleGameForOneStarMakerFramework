#nullable enable

using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.InGame.Player;
using SampleGame.InGame.Streaming;
using System.Threading;
using UnityEngine;
using ZLogger;

namespace SampleGame.InGame
{
    /// <summary>
    /// InGame セッションの親シーン。
    /// PlayerScene / InGameUI へのサービスハブ。季節枝と両 driver の composition は
    /// <see cref="SessionSeasonController"/> に委譲する。
    /// </summary>
    /// <remarks>
    /// OnLoaded は SceneBase に注入された口（Scenes・Self・SceneVolumes）だけで季節枝を組み立てる。
    /// OnStabled は Ensure を Forget して即 return する（lifecycle の hook の中で子の要求の Ready を await しない）。
    /// OnPreUnload は Dispose のみで drain を await しない。
    /// </remarks>
    public class InGameSession : SceneBase, IInGameSessionServices
    {
        private static readonly IReadOnlyList<string> EmptyResidents = System.Array.Empty<string>();

        private readonly ILogger<InGameSession> _logger;
        private readonly CellCompanionSet _companionSet;
        private SessionSeasonController? _seasonController;
        private CancellationTokenSource? _sessionCts;
        private IFlightReadModel? _flight;

        /// <inheritdoc />
        public IFlightReadModel? Flight => _flight;

        /// <inheritdoc />
        public Vector3? FocusWorldPosition => _flight?.Position;

        /// <inheritdoc />
        public string? CurrentCellIdentity => _seasonController?.CurrentCellIdentity;

        /// <inheritdoc />
        public IReadOnlyList<string> ResidentCellIdentities
            => _seasonController?.GetResidentCellIdentities() ?? EmptyResidents;

        /// <inheritdoc />
        public IReadOnlyList<string> LoadedChildSceneIdentities
            => _seasonController?.GetLoadedCompanionIdentities() ?? EmptyResidents;

        /// <inheritdoc />
        public bool IsStreamingActive => _seasonController is { IsStreamingActive: true };

        /// <inheritdoc />
        public bool IsWorldReady => _seasonController is { IsWorldReady: true };

        public InGameSession(
            SceneResource sceneResource,
            ISceneQuery sceneQuery,
            ISceneController sceneController,
            ILoggerFactory loggerFactory,
            CellCompanionSet companionSet)
            : base(sceneResource, sceneQuery, sceneController)
        {
            if (loggerFactory == null)
            {
                throw new System.ArgumentNullException(nameof(loggerFactory));
            }

            _logger = loggerFactory.CreateLogger<InGameSession>();
            _companionSet = companionSet;
            _logger.ZLogInformation($"Create InGameSession");
        }

        /// <inheritdoc />
        public UniTask WaitUntilWorldReady(CancellationToken ct)
        {
            if (_seasonController == null)
            {
                throw new System.InvalidOperationException("SessionSeasonController が未生成です。");
            }

            return _seasonController.WaitUntilWorldReady(ct);
        }

        /// <inheritdoc />
        public void StopWorldOperations()
        {
            _seasonController?.StopWorldOperations();
        }

        /// <inheritdoc />
        public void RegisterFlight(IFlightReadModel flight)
        {
            _flight = flight ?? throw new System.ArgumentNullException(nameof(flight));
            _logger.ZLogInformation($"Flight registered for session hub (Focus supplier for Cell Streaming)");
        }

        /// <inheritdoc />
        public void UnregisterFlight(IFlightReadModel flight)
        {
            if (_flight == null || !ReferenceEquals(_flight, flight))
            {
                return;
            }

            _flight = null;
            _logger.ZLogInformation($"Flight unregistered from session hub");
        }

        /// <summary>
        /// active な Season 枝の major Event を要求する。同じアセンブリの開始 binder だけが呼ぶ（公開面には出さない）。
        /// controller が無い・停止後は拒否する。
        /// </summary>
        internal MajorEventRequestResult RequestMajorEvent(string eventIdentity)
            => _seasonController?.RequestMajorEvent(eventIdentity) ?? MajorEventRequestResult.Rejected;

        protected override UniTask OnLoadedImpl(CancellationToken ct)
        {
            // 季節枝の組み立ては SceneBase に注入された口だけで行う（Director の具象へ downcast しない）。
            // 季節はこの Session の個体（Self）を親に出す。
            _sessionCts = new CancellationTokenSource();
            _seasonController = new SessionSeasonController(
                Scenes,
                Self,
                SceneVolumes,
                _companionSet,
                () => FocusWorldPosition,
                _logger);

            _logger.ZLogInformation($"[InGameSession] SessionSeasonController created");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnStabledImpl()
        {
            // 自分の個体の Ready に依存する完了（子孫の要求の Ready）を hook の中で await しない（IScenes の remarks の契約）。Ensure は Forget。
            var sessionCt = _sessionCts != null ? _sessionCts.Token : CancellationToken.None;
            _seasonController?.BeginInitialEnsure(sessionCt);
            _logger.ZLogInformation($"[InGameSession] initial season ensure started");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnPreUnLoadedImpl()
        {
            // 発行済みの await はしない。残留 loading 子は FW のツリー Unload が所有する。
            _seasonController?.Dispose();
            _seasonController = null;
            if (_sessionCts != null)
            {
                _sessionCts.Cancel();
                _sessionCts.Dispose();
                _sessionCts = null;
            }

            _flight = null;
            return UniTask.CompletedTask;
        }

        protected override UniTask OnAfterUnLoadedImpl()
        {
            return UniTask.CompletedTask;
        }
    }
}
