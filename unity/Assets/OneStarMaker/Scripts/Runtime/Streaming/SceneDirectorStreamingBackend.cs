#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Runtime.Streaming
{
    /// <summary>
    /// Scene System の入口（<see cref="IScenes"/>）を差し替え可能な境界（<see cref="ISceneStreamingBackend"/>）へ接続する本実装。
    /// WorldStreamingController は名前だけを扱うので、どの枝の要求かは backend が持つ親の個体で決める。
    /// 親を持つ backend は、その親の下の個体だけを出し・外し・読む。同じ名前の親の次の世代（次の枝）の下の個体には触れない。
    /// </summary>
    /// <remarks>
    /// 親は構築の時に受けた個体の参照で持ち、差し替えない（名前から解き直さない）。枝ごとに別の backend を作る。
    /// 親が閉じ始めた後・終わった後の Add は Framework が拒否するので、旧い枝の backend の遅れた要求は次の枝に作用しない。
    /// セルの要求の span は H-3 の <see cref="TelemetryLevel.Verbose"/> で書く（Add も Remove も）。
    /// </remarks>
    public sealed class SceneDirectorStreamingBackend : ISceneStreamingBackend
    {
        private readonly IScenes _scenes;
        private readonly ISceneInstance? _parent;
        private readonly Func<string, Exception?>? _rejectAdd;

        /// <summary>
        /// 解放に失敗して残っている物を部分木に持つ、セルの個体（セルの名前ごと）。終わった個体は Find では見つからず、失敗したのがセル自身でなく
        /// 子だけの事もあるので、個体で控える。次の要求が、出す前に片付けをやり直す。
        /// </summary>
        private readonly Dictionary<string, ISceneInstance> _unreleased = new(StringComparer.Ordinal);

        /// <summary>やり直しを待っている要求の、待ちの取消（セルの名前ごと）。</summary>
        private readonly Dictionary<string, CancellationTokenSource> _retryWaits = new(StringComparer.Ordinal);

        /// <summary>
        /// 親を持たない backend を構築する（セルを名前の最新の世代として扱う）。
        /// </summary>
        /// <param name="sceneDirector">委譲先の SceneDirector。</param>
        public SceneDirectorStreamingBackend(SceneDirector sceneDirector)
            : this(sceneDirector, null)
        {
        }

        /// <summary>
        /// 入口と、任意の親の個体から構築する。Scene は SceneBase に注入された <c>Scenes</c> を渡す。
        /// </summary>
        /// <param name="scenes">Scene System の入口。</param>
        /// <param name="parent">セルの親の個体（枝の根）。null なら親を見ない。</param>
        public SceneDirectorStreamingBackend(IScenes scenes, ISceneInstance? parent = null)
            : this(scenes, parent, null)
        {
        }

        /// <summary>枝の Add を発行する直前に、ゲームの停止ゲートを評価する。</summary>
        /// <param name="scenes">Scene System の入口。</param>
        /// <param name="parent">セルの親の個体。</param>
        /// <param name="rejectAdd">拒否時の例外を返す。null を返した場合は発行する。</param>
        public SceneDirectorStreamingBackend(IScenes scenes, ISceneInstance? parent, Func<string, Exception?>? rejectAdd)
        {
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _parent = parent;
            _rejectAdd = rejectAdd;
        }

        /// <inheritdoc />
        /// <remarks>
        /// 親があれば <see cref="IScenes.AddChild"/>、無ければ <see cref="IScenes.Add"/> を出す。
        /// 完了は要求の Ready で、拒否・NotReady・取り下げは例外（呼び出し側が観測する。G-6 の再照合が拾う）。
        /// そのセルの前の個体に、解放に失敗して残っている物が在れば、先に <see cref="IScenes.RetryRelease"/> で片付け、片付いた時だけ出す。
        /// 片付かなければ失敗で終わる（旧い Scene と同じ名前の Scene を重ねない）。
        /// </remarks>
        public UniTask RequestAdd(string cellId, int priority) => RequestAdd(cellId, priority, null);

        internal UniTask RequestAdd(string cellId, int priority, StreamingAttempt? observation)
        {
            var rejection = RejectionOf(cellId, observation);
            if (rejection != null) return UniTask.FromException(rejection);
            return _unreleased.TryGetValue(cellId, out var previous)
                ? AddAfterRetry(cellId, priority, previous, observation)
                : IssueAdd(cellId, priority, observation);
        }

        private Exception? RejectionOf(string cellId, StreamingAttempt? observation)
        {
            var rejection = _rejectAdd?.Invoke(cellId);
            if (rejection != null && observation != null) observation.Outcome = StreamingAddEnd.GateRejected;
            return rejection;
        }

        private async UniTask AddAfterRetry(string cellId, int priority, ISceneInstance previous, StreamingAttempt? observation)
        {
            if (!_retryWaits.TryGetValue(cellId, out var wait))
            {
                wait = new CancellationTokenSource();
                _retryWaits.Add(cellId, wait);
            }

            bool released;
            try
            {
                released = await _scenes.RetryRelease(previous, wait.Token);
                // 片付いたのと同時に離れた時も、出さない。
                wait.Token.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                if (observation != null) observation.Outcome = StreamingAddEnd.Canceled;
                throw;
            }
            finally
            {
                if (_retryWaits.TryGetValue(cellId, out var current) && ReferenceEquals(current, wait)) _retryWaits.Remove(cellId);
            }

            if (!released)
            {
                if (observation != null) observation.Outcome = StreamingAddEnd.Rejected;
                throw new InvalidOperationException("The previous scene of cell '" + cellId + "' is still not released.");
            }

            if (_unreleased.TryGetValue(cellId, out var held) && ReferenceEquals(held, previous)) _unreleased.Remove(cellId);
            // 待っている間に、枝が止まったかもしれない。
            var rejection = RejectionOf(cellId, observation);
            if (rejection != null) throw rejection;
            await IssueAdd(cellId, priority, observation);
        }

        private UniTask IssueAdd(string cellId, int priority, StreamingAttempt? observation)
        {
            var options = new SceneAddOptions { Priority = priority, TelemetryLevel = TelemetryLevel.Verbose };
            var request = _parent != null
                ? _scenes.AddChild(_parent, cellId, default, options)
                : _scenes.Add(cellId, default, options);
            return HoldIfUnreleased(cellId, request.Instance,
                observation == null ? request.AsUniTask().AsUniTask() : ObserveAdd(request, observation));
        }

        /// <summary>出すか外すかが失敗した時、その個体の部分木に解放に失敗した物が残っていれば、次の要求のために控える。</summary>
        private async UniTask HoldIfUnreleased(string cellId, ISceneInstance? instance, UniTask operation)
        {
            try
            {
                await operation;
            }
            catch (Exception ex) when (instance != null && LeavesUnreleased(instance, ex))
            {
                _unreleased[cellId] = instance;
                throw;
            }
        }

        private static bool LeavesUnreleased(ISceneInstance instance, Exception failure)
            => failure is SceneReleaseFailedException
               || (failure is SceneNotReadyException && instance is SceneInstance { ReleaseFailures: { Count: > 0 } });

        // Keep the outcome callback and its capture off the plain Add path.
        private static UniTask ObserveAdd(SceneRequest request, StreamingAttempt observation)
        {
            // The synchronous return carries the accepted generation, even if Find has already moved on.
            if (request.Instance is SceneInstance { Owner: SceneDirector director } instance)
            {
                observation.DirectorObservationId = director.DirectorObservationId;
                observation.InstanceSequence = instance.Sequence;
                observation.Owner.Bound(observation);
            }
            observation.Outcome = StreamingAddEnd.Unknown;
            return request.AsUniTask(outcome => observation.Outcome = Classify(outcome)).AsUniTask();
        }

        private static StreamingAddEnd Classify(SceneAddOutcome outcome)
            => outcome.Status switch
            {
                SceneRequestStatus.Ready => StreamingAddEnd.Completed,
                SceneRequestStatus.Withdrawn => StreamingAddEnd.Canceled,
                SceneRequestStatus.Rejected when outcome.Rejection is SceneRejectReason.ParentLeaving
                    or SceneRejectReason.ParentEnded or SceneRejectReason.DirectorClosed
                    or SceneRejectReason.ReleaseFailed => StreamingAddEnd.Rejected,
                SceneRequestStatus.NotReady => outcome.End?.Reason switch
                {
                    SceneEndReason.Withdrawn => StreamingAddEnd.Canceled,
                    SceneEndReason.Removed => StreamingAddEnd.RemovedBeforeReady,
                    SceneEndReason.ParentRemoved => StreamingAddEnd.ParentRemoved,
                    SceneEndReason.Failed or SceneEndReason.ReleaseFailed => StreamingAddEnd.Failed,
                    _ => StreamingAddEnd.Unknown,
                },
                _ => StreamingAddEnd.Unknown,
            };

        /// <inheritdoc />
        /// <remarks>
        /// 名前の最新の世代が、この backend の親の下に在る時だけ、その個体の <see cref="IScenes.Remove(ISceneInstance, System.Threading.CancellationToken, SceneRemoveOptions)"/> を出す。
        /// 別の親の個体（次の枝の同じ名前のセル）には何もせず完了する。完了はその個体の寿命の終わり
        /// （ロード中の個体は、走っている段の戻りの後に外れてから）。
        /// 前の個体の片付けのやり直しを待っている要求が在れば、その待ちを取り消す（要求は取消で終わり、後から出ない。始めた片付けは続く）。
        /// </remarks>
        public UniTask RequestRemove(string cellId)
        {
            if (_retryWaits.Remove(cellId, out var wait)) wait.Cancel();
            var instance = _scenes.Find(cellId);
            if (instance == null || !IsUnderOwnParent(instance))
            {
                return UniTask.CompletedTask;
            }

            var removal = _scenes.Remove(instance, default, new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose });
            return HoldIfUnreleased(cellId, instance, removal.AsUniTask().AsUniTask());
        }

        /// <inheritdoc />
        /// <remarks>
        /// 名前の最新の世代が Ready に達していて撤去が受理されていない（<see cref="ISceneInstance.IsAvailable"/>）時だけ true。
        /// 親があれば、その個体の <see cref="ISceneInstance.Parent"/> が親と同じ参照である事も求める。
        /// </remarks>
        public bool IsLoaded(string cellId)
        {
            var instance = _scenes.Find(cellId);
            return instance != null && instance.IsAvailable && IsUnderOwnParent(instance);
        }

        private bool IsUnderOwnParent(ISceneInstance instance)
            => _parent == null || ReferenceEquals(instance.Parent, _parent);
    }
}
