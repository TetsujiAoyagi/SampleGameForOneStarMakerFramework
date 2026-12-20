#nullable enable

using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using System;
using System.Collections.Generic;
using System.Threading;

namespace OneStarMaker.Runtime.SceneSystem
{
    public interface ISceneController
    {
        /// <summary>
        /// シーンを追加する。必要に応じて親シーンも再帰的にロードする。
        /// キャンセルは対象の群（その個体と NecessaryAlways の子）の締切、つまり群の根の Unity Scene ロードの開始の前だけ有効（キャンセル窓）。
        /// 締切の後の取消は無視され、Add は正常に戻り、個体は残る。
        /// 同じ個体の規則（<see cref="IScenes"/> と同じ世代と需要）の上で、戻り方だけを今と同じに写す旧い入口である。
        /// 新しいコードは <see cref="IScenes.Add"/> を使う（個体の参照・Ready・取り下げを要求ごとに返す）。これは糖衣で、保証は新しい入口で読む。
        /// </summary>
        /// <param name="sceneIdentify">シーンの一意識別子。</param>
        /// <param name="afterOnLoadedTask">ロード後に追加実行するタスク。</param>
        /// <param name="ct">キャンセルトークン（PreLoad フェーズのみ有効）。</param>
        /// <param name="context">遷移先シーンに渡す型付きコンテキスト（Shared Context）。</param>
        /// <param name="progress">進捗通知。IsCancelable で窓の状態を確認可能。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        /// <param name="priority">Unity Scene ロードの優先度。同一 identity で in-flight に合流した後発呼び出しの priority は無視される（I-5 と同じ意味論）。</param>
        /// <param name="telemetryLevel">AddScene スパンのテレメトリ出力レベル。</param>
        UniTask AddScene(
            string sceneIdentify,
            Func<UniTask>? afterOnLoadedTask,
            CancellationToken ct,
            SceneContext? context = null,
            IProgress<SceneLoadProgress>? progress = null,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            IReadOnlyDictionary<string, string>? telemetryTags = null,
            int priority = 100,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary);

        /// <summary>
        /// シーンをアンロードする。子シーンも再帰的にアンロードされる。
        /// アンロード処理はキャンセル不可。開始したら必ず最終状態まで到達する。
        /// ロード中のシーンに対しては、キャンセル窓内ならキャンセル、窓外なら保留（即座に戻る）にし、個体の Ready の後に Director が外す。
        /// 新しいコードは <see cref="IScenes.Remove(ISceneInstance, CancellationToken, SceneRemoveOptions)"/> を使う（個体を指し、Ended まで待てる）。
        /// これは糖衣で、保証は新しい入口で読む。
        /// </summary>
        /// <param name="sceneIdentify">シーンの一意識別子。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        /// <param name="telemetryLevel">UnloadScene スパンのテレメトリ出力レベル。</param>
        UniTask UnloadScene(
            string sceneIdentify,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            IReadOnlyDictionary<string, string>? telemetryTags = null,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary);

        /// <summary>
        /// 兄弟シーンを切り替える。遷移の層（<see cref="Transitions.ISceneTransitions.Switch"/>）の糖衣で、結果を今の戻り方へ写す。
        /// 手順は Show（ct が効くのはここだけ）→ 旧い Scene の撤去 → 新しい Scene の Add とその Ready → Hide。旧い Scene を先に外すのはメモリの山を避けるため。
        /// from の名前はその時点の個体に変え、無ければ外さずに出す（その時は履歴を積まない）。履歴は成功した時だけ積む。
        /// 成功で正常、Show の取消で <see cref="OperationCanceledException"/>、失敗で元の例外、距離政策の候補は失敗したタスクの
        /// <see cref="InvalidOperationException"/>、閉鎖の後は <see cref="ObjectDisposedException"/>。
        /// 進行中の遷移と重なった時と、from が閉じ始めていた時は <see cref="InvalidOperationException"/>（重なった遷移は待たずに拒否する）。
        /// 新しいコードは SceneBase の Transitions を使う（外す Scene を個体で指し、段ごとの結果を読める）。
        /// </summary>
        /// <param name="fromSceneIdentify">アンロードするシーンの ID。null なら Unload なし（Add のみ）。</param>
        /// <param name="toSceneIdentify">ロードするシーンの ID。</param>
        /// <param name="ct">キャンセルトークン（Show フェーズのみ有効）。</param>
        /// <param name="context">遷移先シーンに渡す型付きコンテキスト。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        UniTask SwitchScene(
               string? fromSceneIdentify,
               string toSceneIdentify,
               CancellationToken ct,
               SceneContext? context = null,
               LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
               IReadOnlyDictionary<string, string>? telemetryTags = null);


        /// <summary>
        /// ひとつ前のシーンに戻る。遷移の層の GoBack の糖衣で、戻り方は <see cref="SwitchScene"/> と同じ。
        /// 履歴の先頭の遷移先の今の個体を外し、遷移元の名前を出す。成功した時だけ履歴から取り出す。
        /// </summary>
        /// <param name="ct">キャンセルトークン（Show フェーズのみ有効）。</param>
        /// <param name="context">戻り先シーンに渡す型付きコンテキスト。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        /// <exception cref="InvalidOperationException">履歴が空の場合、進行中の遷移と重なった場合。</exception>
        UniTask GoBack(
            CancellationToken ct,
            SceneContext? context = null,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
            IReadOnlyDictionary<string, string>? telemetryTags = null);


        /// <summary>
        /// シーン遷移履歴をクリアする（遷移の層の ClearHistory の糖衣）。進行中の遷移はこの後に履歴を変えない。
        /// タイトル画面への復帰など、履歴をリセットしたい場合に使用する。
        /// </summary>
        void ClearHistory();
    }
}
