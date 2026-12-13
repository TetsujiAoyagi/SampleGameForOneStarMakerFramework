#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Transitions ───
    // SwitchScene, GoBack, ClearHistory, ExecuteTransitionPlan

    public partial class SceneDirector
    {
        /// <summary>
        /// 兄弟シーンを切り替える。
        /// ローディング表示 → 旧シーンアンロード → 新シーンロード → ローディング終了
        /// をアトミックに行い、遷移中のちらつきを防ぐ。
        /// 遷移履歴をスタックに記録し、<see cref="GoBack"/> による巻き戻しを可能にする。
        ///
        /// キャンセルポリシー:
        ///   ct が効くのは _loadingDisplay.Show() のみ（フェードイン中のキャンセル）。
        ///   Show 完了後は PoNR（ポイント・オブ・ノーリターン）。
        ///   以降の Unload / AddScene / Hide は全て CancellationToken.None で実行し、
        ///   旧シーンが消えたまま宙ぶらりんになる状態を原理的に排除する。
        ///
        /// Unload → Add の順序は意図的:
        ///   旧シーンのメモリを先に解放してから新シーンをロードすることで、
        ///   両シーンが同時に存在するメモリピークを回避する。
        ///   PoNR 通過後のため、キャンセルによる画面消失リスクはない。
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
            await SwitchSceneCore(fromSceneIdentify, toSceneIdentify, ct, context, loadingDisplay,
                recordHistory: true, telemetryTags: telemetryTags, expectedFrom: null);
        }

        /// <summary>
        /// ひとつ前のシーンに戻る。
        /// <see cref="SwitchScene"/> で記録された遷移履歴をスタックから取り出し、
        /// 逆方向の遷移を行う。
        ///
        /// キャンセルポリシーは SwitchScene と同一:
        ///   ct が効くのは Show のフェードイン中のみ。
        ///   キャンセルされた場合、履歴はそのまま残る（何も変化しない）。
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
            if (_sceneHistory.Count == 0)
            {
                throw new InvalidOperationException("シーン履歴が空のため GoBack できません。");
            }

            var entry = _sceneHistory.Peek();

            // SwitchSceneCore 内で Show が ct でキャンセルされた場合は
            // OperationCanceledException が throw され、Pop は実行されない → 履歴は残る。
            await SwitchSceneCore(
                entry.ToSceneId,
                entry.FromSceneId,
                ct,
                context,
                loadingDisplay,
                recordHistory: false,
                telemetryTags: telemetryTags,
                expectedFrom: null);

            // PoNR 通過 + 遷移成功後にのみ Pop
            _sceneHistory.Pop();
        }

        /// <summary>
        /// シーン遷移履歴をクリアする。
        /// タイトル画面への復帰など、履歴をリセットしたい場合に使用する。
        /// </summary>
        public void ClearHistory() => _sceneHistory.Clear();

        // ─── Private: Core switch logic ───

        /// <summary>
        /// SwitchScene / GoBack 共通のコア実装。
        /// expectedFrom は Add が起動した遷移計画の元の組。表示から戻った時にその組が消失・交代していれば、
        /// 履歴・後発の個体・遷移先を変えずに終える（旧要求は正常復帰し、表示は一度だけ閉じる）。
        /// </summary>
        private async UniTask SwitchSceneCore(
            string? fromSceneIdentify,
            string toSceneIdentify,
            CancellationToken ct,
            SceneContext? context,
            LoadingDisplayType loadingDisplay,
            bool recordHistory,
            IReadOnlyDictionary<string, string>? telemetryTags,
            ScenePair? expectedFrom)
        {
            ThrowIfClosed();

            // 距離政策候補ガード（R-3）: OnDemand の候補は AddScene / UnloadScene 専用。
            // 履歴・TransitionPlan を汚染しないよう、span 開始・Show・履歴記録より前に失敗させる。
            ThrowIfStreamByDistanceCandidate(fromSceneIdentify);
            ThrowIfStreamByDistanceCandidate(toSceneIdentify);

            // 文字列タグの持ち回りはやめ、操作種別は StartType、数値は Payload（併記で Metadata）に寄せる。
            // これにより scene 遷移でも追加ヒープ確保を増やさず transport へ流せる。
            var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneTransition, null);
            var success = false;

            // ── メモリスナップショット: Before ──
            var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();

            var showedLoading = loadingDisplay != LoadingDisplayType.None;
            if (showedLoading)
            {
                // ★ キャンセル可能なのはここだけ。フェードイン中に ct がキャンセルされれば
                //    OperationCanceledException が throw され、何も変異せずに終了する。
                await _loadingDisplay.Show(loadingDisplay, ct);
            }

            // ★ ポイント・オブ・ノーリターン ★
            // Show 完了後はコミット。以降は CancellationToken.None で実行する。

            try
            {
                // 解体後は履歴を書かず、後続のロードもしない（表示は finally で閉じる）。
                ThrowIfClosed();

                // Add 由来の計画: 表示の間に元の組が消えた・交代したら、この計画は終わったものとして何も変えない。
                if (expectedFrom != null && (!IsCurrent(expectedFrom) || IsLeaving(expectedFrom)))
                {
                    success = true;
                    return;
                }

                // 履歴記録（PoNR 通過後に記録するため、キャンセル時の巻き戻しが不要）
                if (recordHistory && fromSceneIdentify != null)
                {
                    if (_sceneHistory.Count >= MaxSceneHistoryCount)
                    {
                        // 最古のエントリ（スタック底）を破棄して空きを作る
                        var items = _sceneHistory.ToArray(); // top-first order
                        _sceneHistory.Clear();
                        for (var i = items.Length - 2; i >= 0; i--)
                        {
                            _sceneHistory.Push(items[i]);
                        }
                    }
                    _sceneHistory.Push(new SceneHistoryEntry(fromSceneIdentify, toSceneIdentify));
                }

                // 旧シーンのアンロード（メモリ解放を先行）。元の組が分かっている時はその組だけを相手にする。
                if (fromSceneIdentify != null)
                {
                    await UnloadSceneRequest(fromSceneIdentify, LoadingDisplayType.None, TelemetryLevel.Summary, expectedFrom, target: null);
                }

                // 新シーンのロード（非キャンセル）
                // ※ loadingDisplay は意図的にデフォルト None。
                //    SwitchScene が Show/Hide を管理しているため、AddScene 内で二重表示させない。
                await AddScene(toSceneIdentify, null, CancellationToken.None, context);

                // NOTE: SceneTransitionPlan のチェックはここでは行わない。
                // AddScene 内で Stable 到達後に CreateTransitionPlan() → ExecuteTransitionPlan() が
                // 既に実行されるため、ここで重複チェックすると二重実行・無限ループのリスクがある。
                success = true;
            }
            finally
            {
                if (showedLoading)
                {
                    await _loadingDisplay.Hide(CancellationToken.None);
                }

                var memAfter = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
                var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(memBefore, memAfter, AppTelemetry.Thresholds);
                if (tags.HasValue)
                {
                    AppTelemetry.NotifyBottleneck(
                        ZString.Format(
                            "[\u26a0 Memory] managed={0:F1}MB native={1:F1}MB after SwitchScene {2} \u2192 {3}",
                            RuntimeTelemetryMetadataFactory.GetManagedDeltaMb(memBefore, memAfter),
                            RuntimeTelemetryMetadataFactory.GetNativeDeltaMb(memBefore, memAfter),
                            fromSceneIdentify ?? "(none)",
                            toSceneIdentify));
                }

                // Contract v3: 遷移先 identity を target に載せ、memory delta を payload で返す。
                var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                    memBefore,
                    memAfter,
                    targetIdentity: toSceneIdentify);

                AppTelemetry.FinishSpan(span, metadata, success, TelemetryLevel.Summary, tags, payload);
            }
        }

        /// <summary>
        /// 距離政策の候補を画面遷移に乗せようとした場合に即失敗させる。
        /// GoBack / ExecuteTransitionPlan も SwitchSceneCore を経由するため、ここで全経路を守る。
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
                $"距離政策の候補 '{sceneIdentify}' を SwitchScene / GoBack / TransitionPlan に乗せることはできません（R-3）。" +
                "候補は AddScene / UnloadScene 専用です。");
        }

        // ─── Private: SceneTransitionPlan execution ───

        /// <summary>
        /// SceneTransitionPlan を解釈し、安全な順序で実行する。
        /// Stable 到達後に呼ばれることを前提とする。
        /// </summary>
        /// <remarks>
        /// 計画を発行した元の組を渡す。表示の待ちの間に同じ名前の別の個体へ交代しても、その個体・遷移先・履歴を変えない。
        /// 距離候補を拒否する R-3 と、通常の SwitchScene / GoBack の契約は変えない。
        /// </remarks>
        private async UniTask ExecuteTransitionPlan(ScenePair origin, SceneTransitionPlan plan)
        {
            var currentSceneIdentify = origin.Identity;
            if (plan.NextSceneId != null)
            {
                // 兄弟切り替え: 現在のシーンをアンロードし、次のシーンをロード
                await SwitchSceneCore(
                    currentSceneIdentify,
                    plan.NextSceneId,
                    CancellationToken.None,
                    plan.Context,
                    plan.LoadingDisplay,
                    recordHistory: true,
                    telemetryTags: null,
                    expectedFrom: origin);
            }
            else
            {
                // Unload のみ
                await UnloadSceneRequest(currentSceneIdentify, plan.LoadingDisplay, TelemetryLevel.Summary, origin, target: null);
            }
        }
    }
}
