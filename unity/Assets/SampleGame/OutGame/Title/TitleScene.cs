#nullable enable

using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.ContentResolution;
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
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(120);
        private readonly ILogger<TitleScene> _logger;
        private readonly Func<CancellationToken, UniTask<ContentReadiness.Result>>? _ensureContentReady;
        private readonly Action<CancellationTokenSource, TimeSpan> _setDeadline;
        private readonly Func<Action, IDisposable>? _offerStart;
        private IDisposable? _startOffer;
        private CancellationTokenSource? _startLifetime = new();
        private bool _waitingForContent;

        /// <param name="offerStart">
        /// 開始を受け付けられるようになったら、押下と同じ開始の処理を渡す。戻り値は受付を閉じる時に Dispose する。
        /// </param>
        public TitleScene(SceneResource sceneResource, ISceneQuery sceneQuery, ILoggerFactory loggerFactory,
            Func<CancellationToken, UniTask<ContentReadiness.Result>>? ensureContentReady = null,
            Action<CancellationTokenSource, TimeSpan>? setDeadline = null,
            Func<Action, IDisposable>? offerStart = null)
            : base(sceneResource, sceneQuery)
        {
            if (loggerFactory == null)
            {
                throw new System.ArgumentNullException(nameof(loggerFactory));
            }

            // Scene ごとのカテゴリを維持するため、文字列カテゴリではなく型付き logger を使用する。
            // DebugStudio 側で発生元 Scene を絞り込めることを優先する。
            _logger = loggerFactory.CreateLogger<TitleScene>();
            _ensureContentReady = ensureContentReady;
            _setDeadline = setDeadline ?? ((source, timeout) => source.CancelAfter(timeout));
            _offerStart = offerStart;

            _logger.ZLogInformation($"Create TitleScene");
        }

        protected override void OnInitialize()
        {
            _logger.ZLogInformation($"Initialized.");
        }


        protected override async UniTask OnLoadedImpl(CancellationToken ct)
        {
            _logger.ZLogInformation($"Loaded.");

            var titleView = UIView as TitleView;
            if (titleView != null)
            {
                titleView.OnStartRequested += HandleStartRequested;

                if (titleView.BackgroundDefinition != null)
                {
                    RequestParentBackground(titleView.BackgroundDefinition);
                }
            }

            await UniTask.CompletedTask;
        }

        protected override UniTask OnStabledImpl()
        {
            // 自分を出している遷移は自分の Ready を待つので、hook の中では待たない。
            if (_offerStart != null) OfferStartWhenIdleAsync(_offerStart).Forget();
            return UniTask.CompletedTask;
        }

        private async UniTaskVoid OfferStartWhenIdleAsync(Func<Action, IDisposable> offerStart)
        {
            if (!await Self.WhenReady) return;
            while (Transitions.Current is { } running) await running.Result;

            // 待つ間に受付が閉じていたら渡さない。
            if (_startLifetime == null || !SceneFlow.CanStartSwitch(Self, Transitions.IsBusy)) return;
            _startOffer = offerStart(HandleStartRequested);
        }

        protected override UniTask OnPreUnLoadedImpl()
        {
            StopStartWait();
            return UniTask.CompletedTask;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) StopStartWait();
            base.Dispose(disposing);
        }

        private void StopStartWait()
        {
            var source = _startLifetime;
            if (source == null) return;
            _startLifetime = null;
            _startOffer?.Dispose();
            _startOffer = null;

            var view = UIView as TitleView;
            if (view != null) view.OnStartRequested -= HandleStartRequested;

            // 同期終了は PreUnload を通らない。受付を閉じてから通知し、再入しても同じ source を解放しない。
            try { source.Cancel(); }
            finally { source.Dispose(); }
        }

        private void HandleStartRequested() => StartAsync().Forget();

        private async UniTask StartAsync()
        {
            if (_startLifetime == null || _waitingForContent) return;
            // 購読は Ready の前の OnLoaded なので、Ready 前と遷移中の押下も届く。
            if (!SceneFlow.CanStartSwitch(Self, Transitions.IsBusy))
            {
                _logger.ZLogInformation($"Start ignored (not ready or a transition is in progress).");
                return;
            }

            _logger.ZLogInformation($"Start requested.");
            if (_ensureContentReady != null)
            {
                var lifetimeToken = _startLifetime.Token;
                ContentReadiness.Result result;
                _waitingForContent = true;
                try
                {
                    // 期限と Title の寿命は押下の待ちだけを取り消す。供給は自分の寿命を持つ。
                    using var attempt = CancellationTokenSource.CreateLinkedTokenSource(lifetimeToken);
                    _setDeadline(attempt, StartTimeout);
                    var wait = _ensureContentReady(attempt.Token);
                    if (wait.Status == UniTaskStatus.Pending) SetStartSubtitle("Preparing content…");
                    result = await wait;
                }
                finally { _waitingForContent = false; }

                // ViewOut の間は PreUnload がまだ呼ばれていない。失敗の反映にも個体の受付を確認する。
                if (lifetimeToken.IsCancellationRequested || !Self.IsAvailable) return;
                if (result.Status != ContentReadiness.Status.Ready)
                {
                    _logger.ZLogWarning($"Start blocked: content is not ready (status={result.Status} kind={result.FailureKind})");
                    SetStartSubtitle("Content is not ready. Press Start to retry.");
                    return;
                }
                SetStartSubtitle(TitleViewModel.DefaultSubtitle);
                if (!SceneFlow.CanStartSwitch(Self, Transitions.IsBusy)) return;
            }

            SwitchToHomeAsync().Forget();
        }

        private void SetStartSubtitle(string text)
        {
            var view = UIView as TitleView;
            if (view != null) view.SetStartSubtitle(text);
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
