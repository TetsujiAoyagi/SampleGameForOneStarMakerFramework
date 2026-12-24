#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem.Transitions;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Transitions ───
    // 旧い SwitchScene, GoBack, ClearHistory を遷移の層（SceneTransitions）へ転送する糖衣と、その戻り方の写し

    public partial class SceneDirector
    {
        /// <summary>
        /// 兄弟シーンを切り替える。遷移の層（<see cref="Transitions"/>）の Switch の糖衣で、結果を今の戻り方へ写す。
        /// from の名前はその時点の個体（<see cref="IScenes.Find"/>）に変え、無ければ外さずに出す（その時は履歴を積まない）。
        /// 成功で正常、Show の取消で <see cref="OperationCanceledException"/>、失敗で元の例外、距離政策の候補（R-3）は失敗したタスクの
        /// <see cref="InvalidOperationException"/>。進行中の遷移と重なった時と、from が閉じ始めていた時も <see cref="InvalidOperationException"/>。
        /// </summary>
        /// <param name="fromSceneIdentify">アンロードするシーンの ID。null なら Unload なし（Add のみ）。</param>
        /// <param name="toSceneIdentify">ロードするシーンの ID。</param>
        /// <param name="ct">キャンセルトークン（Show フェーズのみ有効）。</param>
        /// <param name="context">遷移先シーンに渡す型付きコンテキスト。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        public async UniTask SwitchScene(
            string? fromSceneIdentify,
            string toSceneIdentify,
            CancellationToken ct,
            SceneContext? context = null,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
            IReadOnlyDictionary<string, string>? telemetryTags = null)
        {
            ThrowIfClosed();

            // 名前の R-3 は個体に変える前に、from と to の名前で行う（from の名前がロードされていなくても検査する）。
            ThrowIfStreamByDistanceCandidate(fromSceneIdentify);
            ThrowIfStreamByDistanceCandidate(toSceneIdentify);

            var from = fromSceneIdentify != null ? FindLatest(fromSceneIdentify) : null;
            var transition = _transitions.Switch(from, toSceneIdentify, ct, new SceneTransitionOptions
            {
                Context = context,
                LoadingDisplay = loadingDisplay,
                TelemetryTags = telemetryTags,
            });
            ThrowLegacyTransition(await transition.Result, ct);
        }

        /// <summary>
        /// ひとつ前のシーンに戻る。遷移の層の GoBack の糖衣で、戻り方は <see cref="SwitchScene"/> と同じ。
        /// 履歴が空なら <see cref="InvalidOperationException"/>。履歴は成功した時だけ取り出す。
        /// </summary>
        /// <param name="ct">キャンセルトークン（Show フェーズのみ有効）。</param>
        /// <param name="context">戻り先シーンに渡す型付きコンテキスト。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        /// <exception cref="InvalidOperationException">履歴が空の場合。</exception>
        public async UniTask GoBack(
            CancellationToken ct,
            SceneContext? context = null,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
            IReadOnlyDictionary<string, string>? telemetryTags = null)
        {
            ThrowIfClosed();
            var transition = _transitions.GoBack(ct, new SceneTransitionOptions
            {
                Context = context,
                LoadingDisplay = loadingDisplay,
                TelemetryTags = telemetryTags,
            });
            ThrowLegacyTransition(await transition.Result, ct);
        }

        /// <summary>
        /// シーン遷移履歴をクリアする（遷移の層の ClearHistory の糖衣）。
        /// タイトル画面への復帰など、履歴をリセットしたい場合に使用する。
        /// </summary>
        public void ClearHistory() => _transitions.ClearHistory();

        /// <summary>
        /// 遷移の層の結果を、旧い SwitchScene / GoBack の戻り方へ写す。Add の段は旧い AddScene と同じ写しを使う。
        /// </summary>
        private void ThrowLegacyTransition(SceneTransitionResult result, CancellationToken ct)
        {
            switch (result.Status)
            {
                case SceneTransitionStatus.Completed:
                    return;
                case SceneTransitionStatus.Rejected:
                    if (result.Rejection == SceneTransitionRejectReason.Closed)
                    {
                        throw new ObjectDisposedException(nameof(SceneDirector));
                    }

                    if (result.Rejection == SceneTransitionRejectReason.HistoryEmpty)
                    {
                        throw new InvalidOperationException("シーン履歴が空のため GoBack できません。");
                    }

                    // 重なりと、閉じ始めた from は新しい規則（今までは並行に進む・進行中の撤去に合流した）。
                    throw new InvalidOperationException(
                        "The scene transition was rejected: " + result.Rejection + " (" + (result.From?.Identity ?? "(none)") + " -> " + result.To + ").");
                case SceneTransitionStatus.Canceled:
                    throw new OperationCanceledException(ct);
            }

            switch (result.FailedStage)
            {
                case SceneTransitionStage.Show:
                    Rethrow(result.Failure);
                    return;
                case SceneTransitionStage.RemoveFrom:
                    // 今の旧い Unload と同じく、最初の解放の元の例外で投げる。閉鎖の ObjectDisposedException はそのまま。
                    if (result.Failure is SceneReleaseFailedException releaseFailed)
                    {
                        Rethrow(releaseFailed.InnerException ?? releaseFailed);
                    }

                    Rethrow(result.Failure);
                    return;
                case SceneTransitionStage.AddTo:
                    ThrowLegacyAddTo(result);
                    break;
                case SceneTransitionStage.Hide:
                    Rethrow(result.Failure);
                    return;
            }

            // Add の段の写しが正常に戻る時も、Hide が投げていれば今と同じく Hide の例外を投げる。
            if (result.DisplayFailure != null)
            {
                Rethrow(result.DisplayFailure);
            }
        }

        /// <summary>Add の段の失敗を、旧い AddScene の写し（Rejected の枝と <see cref="ThrowLegacyNotReady"/>）で今の戻り方へ写す。</summary>
        private void ThrowLegacyAddTo(SceneTransitionResult result)
        {
            if (result.ToOutcome is not { } outcome)
            {
                // Add の呼び出しが同期に投げた（引数の誤りなど）。
                Rethrow(result.Failure);
                return;
            }

            switch (outcome.Status)
            {
                case SceneRequestStatus.Ready:
                    // 新しい個体は Ready だが、Ready の前だった祖先が Ready に達しなかった。今の旧い Add の後処理と同じく、
                    // 祖先の失敗が取消の例外なら正常に戻り、他の例外ならその例外を投げ、無ければ正常に戻る。
                    if (result.Failure is { } ancestorFailure and not OperationCanceledException)
                    {
                        Rethrow(ancestorFailure);
                    }

                    return;
                case SceneRequestStatus.Rejected:
                    if (outcome.Rejection == SceneRejectReason.ReleaseFailed && outcome.CleanupFailure != null)
                    {
                        Rethrow(outcome.CleanupFailure);
                    }

                    if (outcome.Rejection is SceneRejectReason.ParentLeaving or SceneRejectReason.ParentEnded)
                    {
                        throw new InvalidOperationException($"The parent of '{result.To}' is leaving.");
                    }

                    throw new ObjectDisposedException(nameof(SceneDirector));
                default:
                    ThrowLegacyNotReady(outcome.Instance as SceneInstance, outcome);
                    return;
            }
        }

        private static void Rethrow(Exception? exception)
        {
            if (exception != null)
            {
                ExceptionDispatchInfo.Capture(exception).Throw();
            }
        }

        /// <summary>
        /// 距離政策の候補を画面遷移に乗せようとした場合に即失敗させる（R-3）。旧い SwitchScene の糖衣が名前で検査する。
        /// 遷移の層も個体と名前で同じ検査をする（GoBack は遷移の層だけ）。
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
                $"距離政策の候補 '{sceneIdentify}' を SwitchScene / GoBack に乗せることはできません（R-3）。" +
                "候補は AddScene / UnloadScene 専用です。");
        }
    }
}
