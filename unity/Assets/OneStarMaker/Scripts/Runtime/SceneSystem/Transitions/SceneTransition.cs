#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

namespace OneStarMaker.Runtime.SceneSystem.Transitions
{
    /// <summary>遷移の状態。Pending 以外は一度決まったら変わらない。</summary>
    public enum SceneTransitionStatus
    {
        /// <summary>まだ終わっていない（進行の印が立っている）。</summary>
        Pending,

        /// <summary>寿命の段（旧い個体の終わりと新しい個体の Ready）と表示の段が全部成功した。</summary>
        Completed,

        /// <summary>表示（Show）の間に呼び手の ct で取り消した。何も変えていない。</summary>
        Canceled,

        /// <summary>受理しなかった（理由は <see cref="SceneTransitionResult.Rejection"/>）。何も変えていない。</summary>
        Rejected,

        /// <summary>どれかの段が失敗した（最初に失敗した段は <see cref="SceneTransitionResult.FailedStage"/>）。</summary>
        Failed,
    }

    /// <summary>遷移を受理しなかった理由。</summary>
    public enum SceneTransitionRejectReason
    {
        None = 0,

        /// <summary>別の遷移が進行中だった。重なった遷移は待たずに拒否する。</summary>
        Busy,

        /// <summary>外す個体が閉じ始めていた（<see cref="ISceneInstance.IsClosing"/>）か、終わっていた。</summary>
        FromLeaving,

        /// <summary>GoBack の履歴が空だった。</summary>
        HistoryEmpty,

        /// <summary>Director が閉じていた。</summary>
        Closed,
    }

    /// <summary>遷移の段。手順の順は Show → RemoveFrom → AddTo、Hide は最後。</summary>
    public enum SceneTransitionStage
    {
        None = 0,

        /// <summary>表示の開始。</summary>
        Show,

        /// <summary>旧い個体の撤去（部分木の終わりまで）。</summary>
        RemoveFrom,

        /// <summary>新しい個体の Add と、その Ready の前の祖先の Ready。</summary>
        AddTo,

        /// <summary>表示の終わり。</summary>
        Hide,
    }

    /// <summary>遷移が履歴に与えた変化。</summary>
    public enum SceneHistoryChange
    {
        /// <summary>変えていない（寿命の段が成立しなかった、from が無い）。</summary>
        None = 0,

        /// <summary>Switch が entry を積んだ。</summary>
        Pushed,

        /// <summary>GoBack が先頭の entry を取り出した。</summary>
        Popped,

        /// <summary>寿命の段は成立したが、確定の前に ClearHistory か Director の閉鎖があったので履歴に触れなかった。</summary>
        Discarded,
    }

    /// <summary>遷移の種類。</summary>
    public enum SceneTransitionKind
    {
        Switch,
        GoBack,
    }

    /// <summary>履歴の 1 件。名前の組で、個体ではない（GoBack は From の名前を出し、To の名前の今の個体を外す）。</summary>
    public readonly struct SceneHistoryEntry
    {
        public SceneHistoryEntry(string from, string to)
        {
            From = from;
            To = to;
        }

        /// <summary>遷移で外した個体の名前。</summary>
        public string From { get; }

        /// <summary>遷移で出した名前。</summary>
        public string To { get; }

        public override string ToString() => From + " -> " + To;
    }

    /// <summary>遷移の任意の設定。</summary>
    public sealed class SceneTransitionOptions
    {
        /// <summary>出す Scene に渡す context（その個体を作った要求の値だけが効く。<see cref="SceneAddOptions.Context"/>）。</summary>
        public SceneContext? Context { get; set; }

        /// <summary>表示の種類。None なら Show も Hide も呼ばない。</summary>
        public LoadingDisplayType LoadingDisplay { get; set; } = LoadingDisplayType.BlackScreen;

        /// <summary>呼び手が付ける tag。今の遷移の span には載せない（旧い SwitchScene と同じ）。</summary>
        public IReadOnlyDictionary<string, string>? TelemetryTags { get; set; }
    }

    /// <summary>
    /// 遷移の結果。段ごとに分けて持つ。例外を投げずに読む値で、<see cref="SceneTransition.Result"/> は何度 await しても同じ値を返す。
    /// </summary>
    public readonly struct SceneTransitionResult
    {
        internal SceneTransitionResult(
            SceneTransitionKind kind,
            SceneTransitionStatus status,
            SceneTransitionRejectReason rejection,
            SceneTransitionStage failedStage,
            Exception? failure,
            ISceneInstance? from,
            SceneRemoval? fromRemoval,
            SceneEnd? fromEnd,
            string to,
            SceneRequest? toRequest,
            SceneAddOutcome? toOutcome,
            SceneHistoryChange historyChange,
            Exception? displayFailure,
            bool closedByDirector)
        {
            Kind = kind;
            Status = status;
            Rejection = rejection;
            FailedStage = failedStage;
            Failure = failure;
            From = from;
            FromRemoval = fromRemoval;
            FromEnd = fromEnd;
            To = to;
            ToRequest = toRequest;
            ToOutcome = toOutcome;
            HistoryChange = historyChange;
            DisplayFailure = displayFailure;
            ClosedByDirector = closedByDirector;
        }

        public SceneTransitionKind Kind { get; }

        public SceneTransitionStatus Status { get; }

        /// <summary>Rejected の時の理由。</summary>
        public SceneTransitionRejectReason Rejection { get; }

        /// <summary>
        /// 手順の順（Show → RemoveFrom → AddTo）で最初に失敗した段。Hide は、他に失敗した段が無く取消でもない時だけ入る。
        /// Failed でなければ None。
        /// </summary>
        public SceneTransitionStage FailedStage { get; }

        /// <summary>
        /// <see cref="FailedStage"/> の例外（Hide の段なら Hide の例外）。Show・Hide の例外、撤去の await の例外
        /// （<see cref="SceneReleaseFailedException"/>、閉鎖の <see cref="ObjectDisposedException"/>）、Add の段の元の例外
        /// （生成の失敗、Ready に達しなかった祖先の <see cref="SceneEnd.Failure"/>）。例外なしの失敗は null。
        /// </summary>
        public Exception? Failure { get; }

        /// <summary>外す個体（受けた参照。GoBack は受理の時の先頭の entry の To の個体）。無ければ null。</summary>
        public ISceneInstance? From { get; }

        /// <summary>外す個体の撤去の値。撤去を始めなかった（拒否・Show で終わった・from が無い）なら null。</summary>
        public SceneRemoval? FromRemoval { get; }

        /// <summary>撤去が正常に終わった時の外した個体の終わり。撤去が失敗・未実行なら null。</summary>
        public SceneEnd? FromEnd { get; }

        /// <summary>出す Scene の名前。</summary>
        public string To { get; }

        /// <summary>出す Scene の要求。Add を呼ばなかったなら null。</summary>
        public SceneRequest? ToRequest { get; }

        /// <summary>出す Scene の要求の結果。Add を呼ばなかった・決着の前に終わったなら null。</summary>
        public SceneAddOutcome? ToOutcome { get; }

        /// <summary>この遷移が履歴に与えた変化。</summary>
        public SceneHistoryChange HistoryChange { get; }

        /// <summary>Hide が投げた例外。Hide を呼ばなかった・成功したなら null。表示が消えた事は保証しない。</summary>
        public Exception? DisplayFailure { get; }

        /// <summary>結果を確定した時点で Director の閉鎖が要求済みだったか。状態と履歴の変化は変えない。</summary>
        public bool ClosedByDirector { get; }

        public override string ToString()
            => "SceneTransitionResult(" + Kind + ", " + Status
               + (Rejection != SceneTransitionRejectReason.None ? ", " + Rejection : "")
               + (FailedStage != SceneTransitionStage.None ? ", at " + FailedStage : "")
               + ", history " + HistoryChange
               + (DisplayFailure != null ? ", display failed" : "")
               + (ClosedByDirector ? ", closed" : "") + ")";
    }

    /// <summary>
    /// 1 回の遷移の要求。<see cref="Status"/> は同期に読め、拒否は受理の呼び出しが戻った時点で確定している。
    /// <see cref="Result"/> は例外を投げない固定の値で、何人が何回 await しても同じ値を返す（<see cref="SceneRequest.Outcome"/> と同じ）。
    /// </summary>
    public sealed class SceneTransition
    {
        private readonly UniTaskCompletionSource<SceneTransitionResult> _result = new();

        internal SceneTransition(SceneTransitionKind kind, ISceneInstance? from, string to)
        {
            Kind = kind;
            From = from;
            To = to;
        }

        public SceneTransitionKind Kind { get; }

        /// <summary>外す個体。無ければ null。</summary>
        public ISceneInstance? From { get; }

        /// <summary>出す Scene の名前。</summary>
        public string To { get; }

        /// <summary>同期に読める状態。Pending 以外は一度決まったら変わらない。</summary>
        public SceneTransitionStatus Status { get; private set; }

        /// <summary>例外を投げない結果。終わるのは、Hide を試み、進行の印を下ろした後。</summary>
        public UniTask<SceneTransitionResult> Result => _result.Task;

        /// <summary><see cref="Result"/> を待つ。</summary>
        public UniTask<SceneTransitionResult>.Awaiter GetAwaiter() => Result.GetAwaiter();

        internal void Complete(SceneTransitionResult result)
        {
            if (Status != SceneTransitionStatus.Pending)
            {
                return;
            }

            Status = result.Status;
            _result.TrySetResult(result);
        }

        public override string ToString() => "SceneTransition(" + Kind + ", " + (From?.Identity ?? "(none)") + " -> " + To + ", " + Status + ")";
    }
}
