#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>要求の状態。Pending 以外は一度決まったら変わらない。</summary>
    public enum SceneRequestStatus
    {
        /// <summary>まだ決着していない。</summary>
        Pending,

        /// <summary>個体が Ready に達した。</summary>
        Ready,

        /// <summary>この要求の token で取り下げた。</summary>
        Withdrawn,

        /// <summary>個体が Ready に達せずに終わる事が確定した（理由は End）。</summary>
        NotReady,

        /// <summary>受理しなかった（理由は Rejection）。個体は作らない。</summary>
        Rejected,
    }

    /// <summary>要求を受理しなかった理由。</summary>
    public enum SceneRejectReason
    {
        None = 0,

        /// <summary>
        /// 指した親、または親か祖先（名前だけの Add では、定義の祖先の各名前の最新の世代）が撤去・取消を始めていた。
        /// 閉じている部分木の中には、どの入口でも新しい世代を作らない。
        /// </summary>
        ParentLeaving,

        /// <summary>指した親が終わっていた。</summary>
        ParentEnded,

        /// <summary>Director が閉じていた。</summary>
        DirectorClosed,

        /// <summary>同じ名前の前の世代（か、その祖先）が実体の解放の失敗で終わり、名前が隔離されている。</summary>
        ReleaseFailed,
    }

    /// <summary>
    /// 1 回の Add の要求。結果は値（<see cref="SceneAddOutcome"/>）で持ち、faulted の UniTask を作らない（例外は await の時に作る）。
    /// だから await しなくても未観測例外は構造上出ない。失敗は Director が個体ごとに 1 回ログする。何度でも await できる。
    /// </summary>
    public sealed class SceneRequest
    {
        private readonly UniTaskCompletionSource<SceneAddOutcome> _outcome = new();
        private SceneAddOutcome _settled;
        private SceneTelemetry.RequestStart? _observationStart;

        internal SceneRequest(string identity, SceneInstance? instance, CancellationToken token)
        {
            Identity = identity;
            InstanceCore = instance;
            Token = token;
            if (AppTelemetry.Level == TelemetryLevel.Verbose)
            {
                try
                {
                    _observationStart = SceneTelemetry.BuildRequestStart();
                }
                catch
                {
                    // 観測元が利用できなくても、要求の受理は続ける。
                }
            }
        }

        /// <summary>要求した名前。</summary>
        public string Identity { get; }

        /// <summary>受理で決まった個体。拒否された要求は null（同期で読める）。</summary>
        public ISceneInstance? Instance => InstanceCore;

        /// <summary>同期で読める状態。Pending 以外は一度決まったら変わらない。</summary>
        public SceneRequestStatus Status => _status != SceneRequestStatus.Pending ? _status : StatusOf(KernelFacts);

        private SceneRequestStatus _status;

        /// <summary>Rejected の時の理由。</summary>
        public SceneRejectReason Rejection => _settled.Rejection;

        /// <summary>例外を投げない結果。Streaming のように try/catch を書かない呼び手が読む。</summary>
        public UniTask<SceneAddOutcome> Outcome => _outcome.Task;

        /// <summary>
        /// Ready → 個体。自分の ct で取り下げた → <see cref="OperationCanceledException"/>。
        /// Ready に達せず終わった → <see cref="SceneNotReadyException"/>。拒否 → <see cref="SceneRequestRejectedException"/>。
        /// 閉鎖 → <see cref="ObjectDisposedException"/>（Rejected(DirectorClosed) も await では ObjectDisposedException）。
        /// </summary>
        public UniTask<ISceneInstance>.Awaiter GetAwaiter() => AsUniTask().GetAwaiter();

        /// <summary>UniTask.WhenAll などへ渡すための変換。await と同じ結果。</summary>
        public UniTask<ISceneInstance> AsUniTask() => Await(this);

        internal UniTask<ISceneInstance> AsUniTask(Action<SceneAddOutcome> observe) => Await(this, observe);

        private static async UniTask<ISceneInstance> Await(SceneRequest request, Action<SceneAddOutcome>? observe = null)
        {
            var outcome = await request._outcome.Task;
            try
            {
                observe?.Invoke(outcome);
            }
            catch
            {
                // The diagnostic observer cannot replace the request's result or exception.
            }
            return request.Resolve(outcome);
        }

        private ISceneInstance Resolve(SceneAddOutcome outcome)
        {
            switch (outcome.Status)
            {
                case SceneRequestStatus.Ready:
                    return outcome.Instance!;
                case SceneRequestStatus.Withdrawn:
                    throw new OperationCanceledException("The scene request '" + Identity + "' was withdrawn.", Token);
                case SceneRequestStatus.Rejected:
                    if (outcome.Rejection == SceneRejectReason.DirectorClosed)
                    {
                        throw new ObjectDisposedException(nameof(SceneDirector));
                    }

                    throw new SceneRequestRejectedException(Identity, outcome);
                default:
                    if (outcome.End is { Reason: SceneEndReason.DirectorClosed })
                    {
                        throw new ObjectDisposedException(nameof(SceneDirector));
                    }

                    throw new SceneNotReadyException(Identity, outcome);
            }
        }

        // ─── Director が使う口 ───

        internal SceneInstance? InstanceCore { get; }

        /// <summary>この要求の取り下げの token。</summary>
        internal CancellationToken Token { get; }

        /// <summary>token の登録。決着の時に外す。</summary>
        internal CancellationTokenRegistration Registration { get; set; }

        /// <summary>取り下げを受ける Director。token の callback から呼ぶ。</summary>
        internal SceneDirector? Director { get; set; }

        internal void WithdrawCallback() => Director?.Withdraw(this);

        /// <summary>
        /// 成功（対象の Ready）で決着した後も、閉包の中の Ready の前の世代への需要を保っている。
        /// 閉包の全部が Ready に達するか終わったら外す（Ready の後の参照カウントではない）。
        /// </summary>
        internal bool HoldsDemand { get; set; }

        /// <summary>決着した結果。Pending の間は既定値。</summary>
        internal SceneAddOutcome Settled => _settled;

        internal bool IsSettled => Status != SceneRequestStatus.Pending;

        /// <summary>K2b の仮配線: 中核の要求の事実（読むだけ）。今のままの時は null。</summary>
        internal Kernel.KernelRequest? KernelFacts { get; set; }

        /// <summary>結果（個体・終わり・例外）を固定したか。中核の時、Status は固定より先に事実から見える。</summary>
        internal bool IsFixed => _status != SceneRequestStatus.Pending;

        private static SceneRequestStatus StatusOf(Kernel.KernelRequest? facts) => facts?.Outcome.Kind switch
        {
            Kernel.KernelRequestOutcomeKind.Ready => SceneRequestStatus.Ready,
            Kernel.KernelRequestOutcomeKind.Withdrawn => SceneRequestStatus.Withdrawn,
            Kernel.KernelRequestOutcomeKind.NotReady => SceneRequestStatus.NotReady,
            Kernel.KernelRequestOutcomeKind.Disposed => SceneRequestStatus.NotReady,
            _ => SceneRequestStatus.Pending,
        };

        /// <summary>結果を固定する（公開の順の 3）。継続はまだ走らせない。2 度目以降は何もしない。</summary>
        internal bool Fix(SceneAddOutcome outcome)
        {
            if (_status != SceneRequestStatus.Pending)
            {
                return false;
            }

            _settled = outcome;
            _status = outcome.Status;
            return true;
        }

        /// <summary>固定した結果を待ち手へ知らせる（公開の順の 5）。未固定なら何もしない。</summary>
        internal void Publish()
        {
            if (_status != SceneRequestStatus.Pending)
            {
                if (_observationStart is { } start)
                {
                    // 最初の公開だけを観測する。組立や sink が再入しても開始記録は消費済み。
                    _observationStart = null;
                    if (AppTelemetry.Level == TelemetryLevel.Verbose)
                    {
                        try
                        {
                            SceneTelemetry.WriteRequest(Identity, InstanceCore, _settled, start);
                        }
                        catch
                        {
                            // 観測の失敗で、確定済みの結果を待ち手から取り上げない。
                        }
                    }
                }

                _outcome.TrySetResult(_settled);
            }
        }

        public override string ToString() => "SceneRequest(" + Identity + ", " + Status + ")";
    }

    /// <summary>Add の要求の、例外を投げない結果。</summary>
    public readonly struct SceneAddOutcome
    {
        internal SceneAddOutcome(
            SceneRequestStatus status,
            ISceneInstance? instance,
            SceneEnd? end,
            SceneRejectReason rejection,
            Exception? cleanupFailure)
        {
            Status = status;
            Instance = instance;
            End = end;
            Rejection = rejection;
            CleanupFailure = cleanupFailure;
        }

        public SceneRequestStatus Status { get; }

        /// <summary>要求の個体。Rejected の時は null。</summary>
        public ISceneInstance? Instance { get; }

        /// <summary>NotReady の時の終わり（ReachedReady は常に false）。</summary>
        public SceneEnd? End { get; }

        /// <summary>Rejected の時の理由。</summary>
        public SceneRejectReason Rejection { get; }

        /// <summary>
        /// 個体を外す中で実体の解放が投げた時の例外。null でなければ個体は ReleaseFailed で終わり（WhenEnded は ReleaseFailed）、
        /// 名前は隔離された。End の理由は Ready に達しなかった原因（生成の失敗の回収なら Failed）のまま。
        /// </summary>
        public Exception? CleanupFailure { get; }

        internal static SceneAddOutcome Ready(ISceneInstance instance)
            => new(SceneRequestStatus.Ready, instance, null, SceneRejectReason.None, null);

        internal static SceneAddOutcome Withdrawn(ISceneInstance? instance)
            => new(SceneRequestStatus.Withdrawn, instance, null, SceneRejectReason.None, null);

        internal static SceneAddOutcome NotReady(ISceneInstance? instance, SceneEnd end, Exception? cleanupFailure)
            => new(SceneRequestStatus.NotReady, instance, end, SceneRejectReason.None, cleanupFailure);

        internal static SceneAddOutcome RejectedWith(SceneRejectReason reason, Exception? saved)
            => new(SceneRequestStatus.Rejected, null, null, reason, saved);
    }

    /// <summary>
    /// 1 回の Remove。結果は値で持ち、faulted の UniTask を作らない。何度でも await できる。
    /// await しなくても失敗は Director がログする。待ちの ct は待ちだけに効き、撤去は止めない。
    /// 正常な戻りは、対象と、閉じ始めの時点の対象の部分木の全部が正常に終わった事を表す。部分木の中で実体の解放が失敗していれば
    /// <see cref="SceneReleaseFailedException"/>。同じ世代への Remove は、何度・いつ await しても同じ部分木の結果を得る。
    /// </summary>
    public sealed class SceneRemoval
    {
        private readonly UniTaskCompletionSource<RemovalResult> _result = new();
        private readonly CancellationToken _waitToken;

        internal SceneRemoval(ISceneInstance? scene, CancellationToken waitToken)
        {
            Scene = scene;
            _waitToken = waitToken;
        }

        /// <summary>外す個体。名前の Remove で対象が無ければ null（await は Reason = None の SceneEnd）。</summary>
        public ISceneInstance? Scene { get; }

        /// <summary>
        /// 部分木の全部の正常な終わり → 対象の SceneEnd。待ちの ct → <see cref="OperationCanceledException"/>（撤去は続く）。
        /// 部分木の実体の解放の失敗 → <see cref="SceneReleaseFailedException"/>。閉鎖 → <see cref="ObjectDisposedException"/>（閉鎖が優先）。
        /// </summary>
        public UniTask<SceneEnd>.Awaiter GetAwaiter() => AsUniTask().GetAwaiter();

        /// <summary>UniTask.WhenAll などへ渡すための変換。await と同じ結果。</summary>
        public UniTask<SceneEnd> AsUniTask() => Await(this);

        private static async UniTask<SceneEnd> Await(SceneRemoval removal)
        {
            var result = removal._waitToken.CanBeCanceled
                ? await removal._result.Task.AttachExternalCancellation(removal._waitToken)
                : await removal._result.Task;
            if (result.Failure != null)
            {
                ExceptionDispatchInfo.Capture(result.Failure).Throw();
            }

            if (result.Closed)
            {
                throw new ObjectDisposedException(nameof(SceneDirector));
            }

            return result.End;
        }

        internal bool IsSettled => _result.Task.Status != UniTaskStatus.Pending;

        internal void Complete(SceneEnd end) => _result.TrySetResult(new RemovalResult(end, null, false));

        internal void Fail(Exception failure) => _result.TrySetResult(new RemovalResult(default, failure, false));

        internal void CompleteClosed() => _result.TrySetResult(new RemovalResult(default, null, true));

        private readonly struct RemovalResult
        {
            public RemovalResult(SceneEnd end, Exception? failure, bool closed)
            {
                End = end;
                Failure = failure;
                Closed = closed;
            }

            public SceneEnd End { get; }

            public Exception? Failure { get; }

            public bool Closed { get; }
        }
    }

    /// <summary>Add の任意の設定。合流した後発の値は使わない（個体を作った要求の値だけが効く）。</summary>
    public sealed class SceneAddOptions
    {
        /// <summary>個体を作った要求の物だけが入る。合流者の context は使わない。</summary>
        public SceneContext? Context { get; set; }

        /// <summary>Unity の Scene のロードの優先度。合流した後発の値は使わない。</summary>
        public int Priority { get; set; } = 100;

        /// <summary>要求の span の出力の水準。</summary>
        public TelemetryLevel TelemetryLevel { get; set; } = TelemetryLevel.Summary;

        /// <summary>
        /// 進捗の通知。個体を作った要求の物だけが入る（合流した要求の Progress は、どの段も受けない）。
        /// <see cref="SceneLoadPhase.Completed"/> は、個体を作った要求が Ready で決着した時だけ、Ready の公開の後に 1 回届く。
        /// 作った要求だけが先に取り下げられ、合流した要求が Ready になった時は、どの要求にも届かない。
        /// Completed の Report が投げた例外は 1 回ログされ、要求と個体の結果は変わらない。
        /// </summary>
        public IProgress<SceneLoadProgress>? Progress { get; set; }
    }

    /// <summary>
    /// Remove の任意の設定。同じ世代へ後から来た Remove の値は使わない（撤去の権限を最初に取った Remove の値だけが効く。
    /// <see cref="SceneAddOptions"/> の「個体を作った要求の値だけが効く」と同じ規則）。
    /// </summary>
    public sealed class SceneRemoveOptions
    {
        /// <summary>
        /// 撤去の span（SceneUnload）の出力の水準。撤去の権限を取った Remove が書く stage（CancelRequested・Deferred・
        /// その撤去の Completed / Failed）に効く。合流の stage（AlreadyUnloading・AlreadyDeferred）は今のまま Verbose。
        /// </summary>
        public TelemetryLevel TelemetryLevel { get; set; } = TelemetryLevel.Summary;
    }

    /// <summary>
    /// 「Ready の個体を得られなかった」の共通の基底。catch 1 つで NotReady と Rejected を受けられる。
    /// </summary>
    public abstract class SceneAddException : Exception
    {
        private protected SceneAddException(string message, SceneAddOutcome outcome)
            : base(message)
        {
            Outcome = outcome;
        }

        /// <summary>要求の結果。</summary>
        public SceneAddOutcome Outcome { get; }
    }

    /// <summary>
    /// 要求が Ready に達しないと確定した。End は確定した終わりの理由（ReachedReady は常に false）。
    /// CleanupFailure が null でなければ、個体を外す中（生成の失敗の回収を含む）で実体の解放が投げた。End の理由は Ready に
    /// 達しなかった原因のまま（回収なら Failed）で、個体の WhenEnded は <see cref="SceneEndReason.ReleaseFailed"/>。
    /// </summary>
    public sealed class SceneNotReadyException : SceneAddException
    {
        internal SceneNotReadyException(string identity, SceneAddOutcome outcome)
            : base("Scene '" + identity + "' did not reach Ready: " + (outcome.End?.Reason ?? SceneEndReason.None), outcome)
        {
            End = outcome.End ?? default;
            Instance = outcome.Instance;
            CleanupFailure = outcome.CleanupFailure;
        }

        public SceneEnd End { get; }

        public ISceneInstance? Instance { get; }

        public Exception? CleanupFailure { get; }
    }

    /// <summary>
    /// Remove の部分木の中で実体の解放が失敗した。失敗した個体は ReleaseFailed で終わり、名前は隔離された。
    /// 同じ世代への 2 回目以降の Remove も、部分木の結果の確定の後に同じ値でこの型を投げる（隔離した個体への Remove も同じ）。
    /// </summary>
    public sealed class SceneReleaseFailedException : Exception
    {
        internal SceneReleaseFailedException(SceneEnd end, IReadOnlyList<ISceneInstance> failed, Exception? firstFailure)
            : base("Releasing " + failed.Count + " scene instance(s) failed while removing a scene subtree.", firstFailure)
        {
            End = end;
            Failed = failed;
        }

        /// <summary>対象の終わり（対象自身が失敗なら ReleaseFailed）。</summary>
        public SceneEnd End { get; }

        /// <summary>対象自身を含む、その世代の部分木で解放に失敗した全部の個体。</summary>
        public IReadOnlyList<ISceneInstance> Failed { get; }
    }

    /// <summary>要求を受理しなかった。個体は作っていない。</summary>
    public sealed class SceneRequestRejectedException : SceneAddException
    {
        internal SceneRequestRejectedException(string identity, SceneAddOutcome outcome)
            : base("Scene request '" + identity + "' was rejected: " + outcome.Rejection, outcome)
        {
            Reason = outcome.Rejection;
        }

        public SceneRejectReason Reason { get; }
    }
}
