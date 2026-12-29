#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using OneStarMaker.Runtime.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Operations ───
    // Director の閉鎖の口と、framework の内側・test が読む口。

    public partial class SceneDirector
    {
        /// <inheritdoc />
        public CancellationToken Closed => _closedToken;

        // ─── Internal: Update の活性化の gate が読む口 ───

        /// <summary>
        /// 遷移の途中の個体が 1 つでも在るか。scope の生成を終え、終わっておらず、閉じているか Stable でない個体を数える。
        /// UpdateSystemHost の活性化の gate が判定のたびに読む。
        /// </summary>
        /// <remarks>
        /// 終わった個体（解放に失敗して名前が隔離された個体を含む）は数えないので、gate が閉じ続ける事は無い。
        /// 数は、公開の事実を写す所（SceneProjection）が、状態・閉じた事・終わりを写す時に増減する。
        /// </remarks>
        internal bool HasSceneInTransition => _projection.InTransitionCount > 0;

        // ─── Internal: 残数を読む口（配線が実際に持つ数。片付いた往復の後は 0 に戻る） ───

        /// <summary>終わっていない個体の数（名前の順番を待つ世代と、祖先を含む）。</summary>
        internal int LiveGenerationCount => _projection.LiveInstanceCount;

        /// <summary>決着していない要求の数。</summary>
        internal int OpenRequestCount => _projection.OpenRequestCount;

        /// <summary>決着していない撤去の数。</summary>
        internal int OpenRemovalCount => _projection.OpenRemovalCount;

        /// <summary>始めて、まだ戻っていない段の数（factory・hook・Unity の Scene の I/O・UI）。閉鎖の後も、戻るまで数える。</summary>
        internal int OpenStageCount => _kernelHost.OpenStageCount;

        // ─── Internal: テストアクセサ ───

        /// <summary>テスト用: 指定シーンが管理下にあるか。</summary>
        internal bool ContainsScene(string sceneIdentify) => _projection.FindScope(sceneIdentify) != null;

        /// <summary>テスト用: 指定シーンの状態を取得する。</summary>
        internal SceneState GetSceneState(string sceneIdentify)
            => _projection.FindScope(sceneIdentify)?.Lifecycle?.State
                ?? throw new KeyNotFoundException($"Scene not found: {sceneIdentify}");

        /// <summary>テスト用: 今その名前で SceneBase を持つ個体。無ければ null。</summary>
        internal ISceneInstance? GetCurrentInstance(string sceneIdentify) => _projection.FindScope(sceneIdentify)?.Instance;

        /// <summary>テスト用: シーン遷移履歴のエントリ数。</summary>
        internal int SceneHistoryCount => _transitions.History.Count;

        // ─── Internal: 観測の口（寿命はこの Director と同じ。差し替えなければ実処理） ───

        internal long DirectorObservationId => _telemetry.DirectorObservationId;

        /// <summary>span の前後の memory の取得。</summary>
        internal Func<RuntimeTelemetryMemorySnapshot> CaptureTelemetryMemory
        {
            get => _telemetry.CaptureMemory;
            set => _telemetry.CaptureMemory = value;
        }

        /// <summary>この Director が作る全部の Scene の観測が使う組立と span の終端。</summary>
        internal SceneTelemetry.Builders TelemetryBuilders => _telemetry.Builders;

        /// <summary>撤去の観測の終端。</summary>
        internal RemoveSpanFinisher FinishRemoveTelemetry
        {
            get => _telemetry.FinishRemove;
            set => _telemetry.FinishRemove = value;
        }
    }
}
