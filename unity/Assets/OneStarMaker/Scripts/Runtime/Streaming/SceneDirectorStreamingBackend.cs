#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Runtime.Streaming
{
    /// <summary>
    /// SceneDirector を差し替え可能な境界（<see cref="ISceneStreamingBackend"/>）へ接続する本実装。
    /// WorldStreamingController からの RequestAdd / RequestRemove / IsLoaded を
    /// SceneDirector の AddScene / UnloadScene / ライフサイクル観測へ委譲する。
    /// 追跡付きの <see cref="ITrackedSceneStreamingBackend"/> も同じ指定（priority・Verbose・表示なし）で SceneDirector の
    /// <see cref="ISceneOperations"/> へ渡す。指定はこの型の 1 箇所にまとめ、従来の入口と追跡付きの入口で変えない。
    /// </summary>
    public sealed class SceneDirectorStreamingBackend : ITrackedSceneStreamingBackend
    {
        private readonly ISceneOperations _operations;
        private readonly ISceneQuery _query;

        /// <summary>
        /// SceneDirectorStreamingBackend を構築する。
        /// </summary>
        /// <param name="sceneDirector">委譲先の SceneDirector。</param>
        public SceneDirectorStreamingBackend(SceneDirector sceneDirector)
            : this(sceneDirector, sceneDirector)
        {
        }

        /// <summary>
        /// 追跡付きの入口と読み取りの口から構築する。Scene は SceneBase に注入された <c>SceneOperations</c> と <c>SceneQuery</c> を渡す
        /// （Director の具象へ downcast しない）。両方とも同じ Director の物を渡す。
        /// </summary>
        /// <param name="operations">追跡付きの Add / Unload の入口。</param>
        /// <param name="query">ロード済みの Scene の読み取り。</param>
        public SceneDirectorStreamingBackend(ISceneOperations operations, ISceneQuery query)
        {
            _operations = operations ?? throw new ArgumentNullException(nameof(operations));
            _query = query ?? throw new ArgumentNullException(nameof(query));
        }

        /// <inheritdoc />
        /// <remarks>
        /// <see cref="SceneDirector.AddScene"/> と同じ本体へ委譲する。
        /// セルは R-4 で <see cref="LoadingDisplayType.None"/>、H-3 で <see cref="TelemetryLevel.Verbose"/> を指定する。
        /// 完了は Stable 到達を保証しない（G-6）。例外・OCE は呼び出し側が観測する。
        /// </remarks>
        public UniTask RequestAdd(string cellId, int priority) => BeginAdd(cellId, priority).Request;

        /// <inheritdoc />
        /// <remarks>
        /// <see cref="SceneDirector.UnloadScene"/> と同じ本体へ委譲する（H-3: <see cref="TelemetryLevel.Verbose"/>）。
        /// 窓内キャンセル・保留アンロードの収束は SceneDirector 側が担う。
        /// </remarks>
        public UniTask RequestRemove(string cellId) => BeginRemove(cellId).Request;

        /// <inheritdoc />
        public SceneOperation BeginAdd(string cellId, int priority)
            => _operations.BeginAdd(cellId, priority, TelemetryLevel.Verbose);

        /// <inheritdoc />
        public SceneOperation BeginRemove(string cellId)
            => _operations.BeginUnload(cellId, LoadingDisplayType.None, TelemetryLevel.Verbose);

        /// <inheritdoc />
        public CancellationToken Closed => _operations.Closed;

        /// <inheritdoc />
        /// <remarks>
        /// セルが <see cref="SceneState.Stable"/> に到達した場合のみ <see langword="true"/> を返す。
        /// Loading / PreLoading / Initializing / アンロード中 / 未登録は <see langword="false"/>。
        /// <see cref="ISceneQuery.IsSceneLoaded"/>（Loading 中も true）は使用しない。
        /// </remarks>
        public bool IsLoaded(string cellId)
        {
            var scene = _query.GetLoadedScene(cellId);
            return scene != null && scene.Lifecycle.State == SceneState.Stable;
        }
    }
}
