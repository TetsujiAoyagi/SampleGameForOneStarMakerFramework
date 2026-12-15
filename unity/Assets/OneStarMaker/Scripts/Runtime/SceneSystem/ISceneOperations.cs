#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// Scene の追加・撤去を、要求の結果と作用した個体の寿命に分けて返す任意の入口。
    /// <see cref="ISceneController"/> と同じ処理を通り、既存の呼び手の戻り・例外・合流は変えない。
    /// 追跡が要る呼び手だけがこの型を要求する。新しいコードは <see cref="IScenes"/> を使う。
    /// </summary>
    public interface ISceneOperations
    {
        /// <summary>
        /// 表示なし、外部取消なしで Add を発行する。同じ名前の Add が進行中なら、その先発に合流し、
        /// 先発の条件（priority など）を継承する。閉鎖後は失敗した Request と null の Target を返す。
        /// </summary>
        SceneOperation BeginAdd(
            string identity,
            int priority = 100,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary);

        /// <summary>
        /// Unload を発行する。表示を待つより前に相手の個体を選び、表示の間に同じ名前の別の個体へ入れ替わっても、
        /// その個体には作用しない。対象が無ければ Target は null。
        /// </summary>
        SceneOperation BeginUnload(
            string identity,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary);

        /// <summary>
        /// この入口を持つ Director の閉鎖。個体の有無と無関係に、発行の時点から観測できる。閉鎖後も取消済みとして読める。
        /// 閉鎖を知るために Request を待つ必要は無い。
        /// </summary>
        CancellationToken Closed { get; }
    }

    /// <summary>
    /// 1 回の要求。Request は従来の成否・例外・取消を返し、Target は作用した個体の寿命か、個体が成立しなかった時の null を返す。
    /// Target は例外・取消の時も含めて正常に完了し、遅くとも Request の完了時には読める。どちらも個体の終わり（Ended）を待たない。
    /// どちらも何度でも待てる。新しいコードは <see cref="IScenes"/> を使う。
    /// </summary>
    public readonly struct SceneOperation
    {
        public SceneOperation(string identity, UniTask request, UniTask<ISceneLifetime?> target)
        {
            Identity = identity ?? throw new ArgumentNullException(nameof(identity));
            Request = request;
            Target = target;
        }

        /// <summary>要求した名前。再利用される名前であり、個体の識別には使わない。</summary>
        public string Identity { get; }

        /// <summary>要求の成否。従来の AddScene / UnloadScene と同じ結果。</summary>
        public UniTask Request { get; }

        /// <summary>作用した個体の寿命。個体が成立しなかった要求は null。</summary>
        public UniTask<ISceneLifetime?> Target { get; }
    }
}
