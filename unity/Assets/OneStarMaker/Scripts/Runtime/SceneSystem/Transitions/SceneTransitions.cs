#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem.Transitions
{
    /// <summary>
    /// 遷移の層の実装。状態（履歴・履歴の版・進行の印）と手順を持ち、寿命の公開の契約（<see cref="IScenes"/>・<see cref="ISceneInstance"/>・
    /// <see cref="SceneRequest"/>・<see cref="SceneRemoval"/>）と <see cref="ILoadingDisplay"/>・<see cref="SceneResourceMap"/> だけを使う。
    /// </summary>
    /// <remarks>
    /// 寿命の調停（SceneDirector）の internal に触れない事は IL の検査（SceneTransitionsBoundaryTests）が確かめる。
    /// 寿命を調停する側の型・reflection・dynamic をここで使わない。個体の代わりに名前で照合しない（外す個体は受けた参照を最後まで使う）。
    /// 寿命は Director と同じ。閉鎖は <see cref="IScenes.Closed"/> で知る: 閉鎖の後の遷移は Rejected(Closed)、Show の途中なら Show の取消、
    /// 引き返さない点の後は IScenes が拒否・失敗を返した段の失敗で終わる。どの経路でも Hide と進行の印の解除を通る。
    /// </remarks>
    public sealed class SceneTransitions : ISceneTransitions
    {
        /// <summary>履歴の最大保持数。溢れたら最古を捨てる。</summary>
        private const int MaxHistoryCount = 8;

        private readonly IScenes _scenes;
        private readonly ILoadingDisplay _loadingDisplay;
        private readonly SceneResourceMap _sceneResourceMap;

        // 新しい順（index 0 が先頭）。
        private readonly List<SceneHistoryEntry> _history = new();
        private readonly ReadOnlyCollection<SceneHistoryEntry> _historyView;

        // ClearHistory と Director の閉鎖のたびに進む。遷移は受理の時に捕まえ、寿命の段の後に変わっていなければ履歴を確定する。
        private long _historyVersion;
        private SceneTransition? _current;

        // ─── 観測の差し替え口（寿命はこの個体と同じ。既定は実処理。寿命の調停の型は渡さない） ───

        /// <summary>span の終わりに添える値。</summary>
        internal readonly struct SpanObservation
        {
            internal readonly Metadata Metadata;
            internal readonly Foundation.Core.TelemetryTagType? Tags;
            internal readonly TelemetryPayload Payload;

            internal SpanObservation(in Metadata metadata, Foundation.Core.TelemetryTagType? tags, in TelemetryPayload payload)
            {
                Metadata = metadata;
                Tags = tags;
                Payload = payload;
            }
        }

        internal delegate SpanObservation SpanBuilder(
            in RuntimeTelemetryMemorySnapshot before, in RuntimeTelemetryMemorySnapshot after, string from, string to);

        internal delegate double SpanFinisher(in TelemetrySpan? span, in Metadata metadata, bool isSuccess, TelemetryLevel level,
            Foundation.Core.TelemetryTagType? tags, in TelemetryPayload payload);

        internal Func<RuntimeTelemetryMemorySnapshot> CaptureTelemetryMemory { get; set; }
            = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot;

        internal SpanBuilder BuildSpanTelemetry { get; set; } = BuildSpan;

        internal SpanFinisher FinishTelemetrySpan { get; set; } = AppTelemetry.FinishSpan;

        public SceneTransitions(IScenes scenes, ILoadingDisplay loadingDisplay, SceneResourceMap sceneResourceMap)
        {
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _loadingDisplay = loadingDisplay ?? throw new ArgumentNullException(nameof(loadingDisplay));
            // ScriptableObject は破棄されると偽 null になる。`??` は破棄された map を通すので Unity の == で見る。
            if (sceneResourceMap == null)
            {
                throw new ArgumentNullException(nameof(sceneResourceMap));
            }

            _sceneResourceMap = sceneResourceMap;
            _historyView = _history.AsReadOnly();
        }

        /// <inheritdoc />
        public bool CanGoBack => _history.Count > 0;

        /// <inheritdoc />
        public bool IsBusy => _current != null;

        /// <inheritdoc />
        public SceneTransition? Current => _current;

        /// <inheritdoc />
        public IReadOnlyList<SceneHistoryEntry> History => _historyView;

        /// <inheritdoc />
        public void ClearHistory()
        {
            // 版を進めてから消す。確定の前の遷移は版の違いで履歴に触れない（消えた entry を戻さない、空の履歴に Pop を当てない）。
            _historyVersion++;
            _history.Clear();
        }

        /// <inheritdoc />
        public SceneTransition Switch(ISceneInstance? from, string to, CancellationToken ct = default, SceneTransitionOptions? options = null)
        {
            if (to == null)
            {
                throw new ArgumentNullException(nameof(to));
            }

            var transition = new SceneTransition(SceneTransitionKind.Switch, from, to);
            if (_scenes.Closed.IsCancellationRequested)
            {
                return Reject(transition, SceneTransitionRejectReason.Closed);
            }

            // R-3 は定義の誤りなので拒否の理由にしない。進行の印・Show・履歴に触る前に投げる。from が無ければ to だけ。
            ThrowIfStreamByDistanceCandidate(from?.Identity);
            ThrowIfStreamByDistanceCandidate(to);

            if (_current != null)
            {
                return Reject(transition, SceneTransitionRejectReason.Busy);
            }

            if (from != null && IsLeaving(from))
            {
                return Reject(transition, SceneTransitionRejectReason.FromLeaving);
            }

            Begin(transition, from, to, popsHistory: false, ct, options ?? new SceneTransitionOptions());
            return transition;
        }

        /// <inheritdoc />
        public SceneTransition GoBack(CancellationToken ct = default, SceneTransitionOptions? options = null)
        {
            if (_scenes.Closed.IsCancellationRequested)
            {
                return Reject(new SceneTransition(SceneTransitionKind.GoBack, null, string.Empty), SceneTransitionRejectReason.Closed);
            }

            if (_history.Count > 0)
            {
                ThrowIfStreamByDistanceCandidate(_history[0].From);
                ThrowIfStreamByDistanceCandidate(_history[0].To);
            }

            if (_current != null)
            {
                return Reject(new SceneTransition(SceneTransitionKind.GoBack, null, string.Empty), SceneTransitionRejectReason.Busy);
            }

            if (_history.Count == 0)
            {
                return Reject(new SceneTransition(SceneTransitionKind.GoBack, null, string.Empty), SceneTransitionRejectReason.HistoryEmpty);
            }

            // 戻り先の名前を出し、先頭の To の今の個体を外す（無ければ外さずに出す）。個体はこの時点で捕まえ、最後まで使う。
            var entry = _history[0];
            var leaving = _scenes.Find(entry.To);
            var transition = new SceneTransition(SceneTransitionKind.GoBack, leaving, entry.From);
            if (leaving != null && IsLeaving(leaving))
            {
                return Reject(transition, SceneTransitionRejectReason.FromLeaving);
            }

            Begin(transition, leaving, entry.From, popsHistory: true, ct, options ?? new SceneTransitionOptions());
            return transition;
        }

        private static bool IsLeaving(ISceneInstance instance)
            => instance.IsClosing || instance.WhenEnded.Status != UniTaskStatus.Pending;

        private SceneTransition Reject(SceneTransition transition, SceneTransitionRejectReason reason)
        {
            transition.Complete(new SceneTransitionResult(
                transition.Kind, SceneTransitionStatus.Rejected, reason, SceneTransitionStage.None, null,
                transition.From, null, null, transition.To, null, null, SceneHistoryChange.None, null,
                _scenes.Closed.IsCancellationRequested));
            return transition;
        }

        private void Begin(
            SceneTransition transition, ISceneInstance? from, string to, bool popsHistory, CancellationToken ct, SceneTransitionOptions options)
        {
            // 印は同期の区間で立てる（同じ frame の 2 回目を拒否する）。下ろすのは RunAsync の終わりだけ。
            _current = transition;
            RunAsync(transition, from, to, popsHistory, _historyVersion, ct, options).Forget();
        }

        private async UniTask RunAsync(
            SceneTransition transition,
            ISceneInstance? from,
            string to,
            bool popsHistory,
            long version,
            CancellationToken ct,
            SceneTransitionOptions options)
        {
            var status = SceneTransitionStatus.Completed;
            var failedStage = SceneTransitionStage.None;
            Exception? failure = null;
            var running = SceneTransitionStage.Show;
            SceneRemoval? removal = null;
            SceneEnd? fromEnd = null;
            SceneRequest? request = null;
            SceneAddOutcome? outcome = null;
            var historyChange = SceneHistoryChange.None;
            Exception? displayFailure = null;
            var displayType = options.LoadingDisplay;
            var showCalled = displayType != LoadingDisplayType.None;
            TelemetrySpan? span = null;
            RuntimeTelemetryMemorySnapshot memBefore = default;

            void Fail(SceneTransitionStage stage, Exception? exception)
            {
                if (status != SceneTransitionStatus.Completed || failedStage != SceneTransitionStage.None)
                {
                    return;
                }

                status = SceneTransitionStatus.Failed;
                failedStage = stage;
                failure = exception;
            }

            try
            {
                span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneTransition, null);
                if (span.HasValue)
                    memBefore = CaptureTelemetryMemory();

                if (showCalled)
                {
                    // 呼び手の ct が効くのは Show だけ。閉鎖も Show の取消として届く（閉鎖は失敗で、呼び手の取消は Canceled）。
                    using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _scenes.Closed);
                    try
                    {
                        await _loadingDisplay.Show(displayType, linked.Token);

                        // Show は取消で必ず投げる契約を持たない（取消を受けて正常に戻る実装がある）。閉鎖と呼び手の取消を確かめてから
                        // 引き返さない点を越える（閉鎖を先に見る。閉鎖は失敗、呼び手の取消は Canceled）。
                        _scenes.Closed.ThrowIfCancellationRequested();
                        ct.ThrowIfCancellationRequested();
                    }
                    // 閉鎖が呼び手の取消に勝つ。閉鎖の後に呼び手も取り消してから Show の継続が走ると両方が立つが、それも Show の失敗
                    // （ClosedByDirector）にする。Canceled にするのは閉鎖が立っていない時だけ（Show が投げた時も、投げずに戻った時も同じ）。
                    catch (OperationCanceledException) when (ct.IsCancellationRequested && !_scenes.Closed.IsCancellationRequested)
                    {
                        status = SceneTransitionStatus.Canceled;
                    }
                    catch (Exception ex)
                    {
                        Fail(SceneTransitionStage.Show, ex);
                    }
                }

                // ── 引き返さない点。ここから先は呼び手の ct を見ない。
                if (status == SceneTransitionStatus.Completed && failedStage == SceneTransitionStage.None && from != null)
                {
                    running = SceneTransitionStage.RemoveFrom;

                    // 受けた参照に Remove を呼ぶ。Show の間に外部が外し始めていても、同じ世代への Remove は最初の撤去に合流し、
                    // その終わりを待つ。同じ名前の次の世代には触れない。
                    removal = _scenes.Remove(from);
                    try
                    {
                        fromEnd = await removal;
                    }
                    catch (Exception ex)
                    {
                        // 解放の失敗（SceneReleaseFailedException）と閉鎖（ObjectDisposedException）。型はそのまま持つ。Add しない。
                        Fail(SceneTransitionStage.RemoveFrom, ex);
                    }
                }

                if (status == SceneTransitionStatus.Completed && failedStage == SceneTransitionStage.None)
                {
                    running = SceneTransitionStage.AddTo;
                    request = _scenes.Add(to, CancellationToken.None, new SceneAddOptions { Context = options.Context });
                    var settled = await request.Outcome;
                    outcome = settled;
                    if (settled.Status != SceneRequestStatus.Ready)
                    {
                        Fail(SceneTransitionStage.AddTo, settled.End?.Failure ?? settled.CleanupFailure);
                    }
                    else
                    {
                        await AwaitAncestorsReady(settled.Instance!, Fail);
                    }
                }

                if (status == SceneTransitionStatus.Completed && failedStage == SceneTransitionStage.None)
                {
                    historyChange = CommitHistory(version, from, to, popsHistory);
                }
            }
            catch (Exception ex)
            {
                // 段の中で IScenes が同期に投げた（引数の誤りなど）。その段の失敗にする。
                Fail(running, ex);
            }

            if (showCalled)
            {
                try
                {
                    await _loadingDisplay.Hide(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    // 表示の失敗は別に持つ。それまでの段の結果（取消・他の段の失敗・確定した履歴）は保つ。
                    displayFailure = ex;
                    Fail(SceneTransitionStage.Hide, ex);
                }
            }

            FinishSpan(span, memBefore, from, to, status == SceneTransitionStatus.Completed);

            // 進行の印を下ろしてから結果を確定する（Result の継続が走る時には次の遷移を受理できる）。
            if (ReferenceEquals(_current, transition))
            {
                _current = null;
            }

            transition.Complete(new SceneTransitionResult(
                transition.Kind, status, SceneTransitionRejectReason.None, failedStage, failure, from, removal, fromEnd, to,
                request, outcome, historyChange, displayFailure, _scenes.Closed.IsCancellationRequested));
        }

        /// <summary>
        /// 新しい個体の祖先のうち、まだ Ready でない物の Ready を根に近い方から待つ。NecessaryAlways の子を名前で出すと、子が親より先に
        /// Ready に達しうる。親がその後で失敗すると子も閉じるので、子の Ready だけで完了にすると着いていない画面を履歴に載せる。
        /// </summary>
        private static async UniTask AwaitAncestorsReady(ISceneInstance target, Action<SceneTransitionStage, Exception?> fail)
        {
            var pending = new List<ISceneInstance>();
            for (var ancestor = target.Parent; ancestor != null; ancestor = ancestor.Parent)
            {
                if (!ancestor.HasReachedReady)
                {
                    pending.Add(ancestor);
                }
            }

            for (var i = pending.Count - 1; i >= 0; i--)
            {
                if (!await pending[i].WhenReady)
                {
                    var end = await pending[i].WhenEnded;
                    fail(SceneTransitionStage.AddTo, end.Failure);
                    return;
                }
            }
        }

        private SceneHistoryChange CommitHistory(long version, ISceneInstance? from, string to, bool popsHistory)
        {
            if (!popsHistory && from == null)
            {
                return SceneHistoryChange.None;
            }

            if (version != _historyVersion)
            {
                return SceneHistoryChange.Discarded;
            }

            if (popsHistory)
            {
                _history.RemoveAt(0);
                return SceneHistoryChange.Popped;
            }

            if (_history.Count >= MaxHistoryCount)
            {
                _history.RemoveAt(_history.Count - 1);
            }

            _history.Insert(0, new SceneHistoryEntry(from!.Identity, to));
            return SceneHistoryChange.Pushed;
        }

        private void FinishSpan(
            TelemetrySpan? span,
            RuntimeTelemetryMemorySnapshot memBefore,
            ISceneInstance? from,
            string to,
            bool success)
        {
            try
            {
                if (!span.HasValue)
                    return;
                if (!AppTelemetry.IsEnabled)
                {
                    FinishTelemetrySpan(span, default, success, TelemetryLevel.Verbose, null, default);
                    return;
                }

                var memAfter = CaptureTelemetryMemory();
                var built = BuildSpanTelemetry(memBefore, memAfter, from?.Identity ?? "(none)", to);
                FinishTelemetrySpan(span, built.Metadata, success, TelemetryLevel.Summary, built.Tags, built.Payload);
            }
            catch (Exception ex)
            {
                // 観測の失敗で進行の印を残さない（結果の確定と印の解除を必ず通す）。
                Debug.LogException(ex);
            }
        }

        /// <summary>遷移の span に添える値の組立の既定。観測の primitive はここだけに置く。</summary>
        private static SpanObservation BuildSpan(
            in RuntimeTelemetryMemorySnapshot before, in RuntimeTelemetryMemorySnapshot after, string from, string to)
        {
            var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(before, after, AppTelemetry.Thresholds);
            if (tags.HasValue)
            {
                AppTelemetry.NotifyBottleneck(
                    ZString.Format(
                        "[⚠ Memory] managed={0:F1}MB native={1:F1}MB after SwitchScene {2} → {3}",
                        RuntimeTelemetryMetadataFactory.GetManagedDeltaMb(before, after),
                        RuntimeTelemetryMetadataFactory.GetNativeDeltaMb(before, after),
                        from,
                        to));
            }

            // 遷移先の名前を target に載せ、memory の差分を payload で返す。
            var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                before,
                after,
                targetIdentity: to);
            return new SpanObservation(metadata, tags, payload);
        }

        /// <summary>
        /// 距離政策の候補を画面遷移に乗せようとした時に同期に失敗させる（R-3）。名前が登録されていない・定義が破棄されている時は拒否しない。
        /// </summary>
        private void ThrowIfStreamByDistanceCandidate(string? sceneIdentify)
        {
            if (string.IsNullOrEmpty(sceneIdentify))
            {
                return;
            }

            var resource = _sceneResourceMap.GetSceneResource(sceneIdentify);
            // SceneResource は UnityEngine.Object。未登録・破棄済みを拒否しない。
            if (resource == null)
            {
                return;
            }

            if (!resource.StreamByDistance)
            {
                return;
            }

            throw new InvalidOperationException(
                $"距離政策の候補 '{sceneIdentify}' を画面遷移（Switch / GoBack）に乗せることはできません。" +
                "候補は IScenes の Add / AddChild / Remove で出し入れしてください。");
        }
    }
}
