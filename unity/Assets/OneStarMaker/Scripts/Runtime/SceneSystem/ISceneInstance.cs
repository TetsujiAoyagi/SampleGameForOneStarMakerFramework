#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// Scene の 1 つの個体（世代）。要求の受理の時に作られ、同じ参照は同じ個体を表す。同じ名前の次の個体とは別の参照になる。
    /// 観測と service の取得だけを持つ。撤去の権限・所有権・参照カウントは持たない（撤去は <see cref="IScenes.Remove(ISceneInstance, CancellationToken, SceneRemoveOptions)"/> が持つ）。
    /// SceneBase への参照は撤去の開始で外す。Ended の後も参照を持ち続けてよく、撤去済みの Scene を保持しない。
    /// </summary>
    /// <remarks>
    /// 節目の順: 受理 → 登録 → 締切（その個体の群の Unity ロードの開始）→ Stable（service の公開）→ Ready → 撤去の開始 → Ended。
    /// どこからでも Ended（<see cref="SceneEndReason"/>）へ進みうる。継いだ <see cref="ISceneLifetime.Ended"/> は旧い 3 値の写しで、
    /// 掃除の経路で決まる（3 相の撤去は Removed、取消の掃除は CancelCleanedUp、閉鎖は DirectorClosed）。
    /// </remarks>
    public interface ISceneInstance : ISceneLifetime
    {
        /// <summary>定義（SceneResource）の名前。名前は再利用されるので、個体の照合には参照を使う。</summary>
        string Identity { get; }

        /// <summary>この個体の親の個体。root は null。一度決まったら変わらない。</summary>
        ISceneInstance? Parent { get; }

        /// <summary>観測用の連番。Director の中で受理の順に単調に増える。永続 ID ではなく、照合には参照を使う。</summary>
        long Sequence { get; }

        /// <summary>Ready に達した事実。一度立てば落ちない。</summary>
        bool HasReachedReady { get; }

        /// <summary>
        /// この世代への合流を閉じた（Remove・親の撤去・閉鎖・取消の決定・回収の予約の確定）。単調。
        /// 立った後の同じ名前の Add は、この世代の通過を待つ次の世代を作る。
        /// </summary>
        bool IsClosing { get; }

        /// <summary>Ready に達していて、撤去・取消が始まっておらず、終わっていない。</summary>
        bool IsAvailable { get; }

        /// <summary>service の公開の間（Stable に着いていて、撤去・取消が始まっていない間）。</summary>
        bool IsServicePublished { get; }

        /// <summary>true = Ready に達した、false = 達せずに終わった。何度でも待て、例外を投げない。</summary>
        UniTask<bool> WhenReady { get; }

        /// <summary>
        /// 終わりの詳細。何度でも待て、例外を投げない。実体の解放が投げた個体も <see cref="SceneEndReason.ReleaseFailed"/> で完了する
        /// （部分木の撤去の結果は <see cref="IScenes.Remove(ISceneInstance, CancellationToken, SceneRemoveOptions)"/> で読む）。
        /// </summary>
        UniTask<SceneEnd> WhenEnded { get; }

        /// <summary>service の公開の間で、SceneBase が T の時だけ true。</summary>
        bool TryGetService<T>(out T service) where T : class;

        /// <summary>
        /// service の公開を待つ。公開の間に呼べば同期に完了する。
        /// 公開の時に SceneBase が T でなければ <see cref="InvalidCastException"/>。
        /// 公開されずに撤去・取消・失敗・閉鎖が始まった、または公開が既に終わっていれば <see cref="SceneServiceUnavailableException"/>。
        /// 待ちの ct は <see cref="OperationCanceledException"/>。公開の後で撤去が始まっても、既に完了した待ちは取り消さない
        /// （返した service を持ち続けた時の安全は保証しない）。
        /// 個体の hook の中で、自分の祖先の公開を待つ形は止まりうる（NecessaryAlways の子は親の OnLoaded より前に OnStabled を終える）。
        /// NecessaryAlways の子は、hook から戻った後の継続で待つ。
        /// </summary>
        UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class;
    }

    /// <summary>
    /// 個体の終わりの理由。None は「外す物が無かった」（名前の Remove で対象が無い時）だけに使い、個体の終わりには現れない。
    /// 値は後続で足しうるので、switch には default を書く。
    /// </summary>
    public enum SceneEndReason
    {
        /// <summary>外す物が無かった（名前の Remove の対象が無い）。</summary>
        None = 0,

        /// <summary>撤去の権限で外された（Remove、旧い Unload、保留の消費）。</summary>
        Removed,

        /// <summary>親の個体の撤去・失敗に伴って外された。</summary>
        ParentRemoved,

        /// <summary>この個体を求める要求が全部取り下げられた（締切の前は取消の掃除、後は Ready の後に Framework が撤去）。</summary>
        Withdrawn,

        /// <summary>個体の手順が Ready の前に例外で失敗し、回収された。</summary>
        Failed,

        /// <summary>Director の閉鎖で追跡を打ち切った。資源の解放を意味しない。</summary>
        DirectorClosed,

        /// <summary>
        /// 実体の解放（Unity の Scene の unload、Scene が所有する asset の解放）が投げた。正常な終わりではない。
        /// 名前は Director の閉鎖まで隔離され、同じ名前の Add は <see cref="SceneRejectReason.ReleaseFailed"/> で拒まれる。
        /// </summary>
        ReleaseFailed,
    }

    /// <summary>個体の終わりの詳細。</summary>
    public readonly struct SceneEnd
    {
        public SceneEnd(SceneEndReason reason, bool reachedReady, Exception? failure)
        {
            Reason = reason;
            ReachedReady = reachedReady;
            Failure = failure;
        }

        /// <summary>終わりの理由。</summary>
        public SceneEndReason Reason { get; }

        /// <summary>終わる前に Ready に達していたか。</summary>
        public bool ReachedReady { get; }

        /// <summary>Failed の時の元の例外、ReleaseFailed の時の解放の例外。それ以外は null。</summary>
        public Exception? Failure { get; }

        public override string ToString() => "SceneEnd(" + Reason + (ReachedReady ? ", ReachedReady" : "") + ")";
    }

    /// <summary>
    /// 個体の service が公開されていない（公開の前に撤去・失敗・閉鎖が始まった、または公開が終わった）。
    /// 理由は <see cref="Instance"/> の WhenEnded で読む。
    /// </summary>
    public sealed class SceneServiceUnavailableException : InvalidOperationException
    {
        public SceneServiceUnavailableException(ISceneInstance instance)
            : base("The service of scene '" + instance.Identity + "' is not published.")
        {
            Instance = instance;
        }

        /// <summary>service を求めた個体。</summary>
        public ISceneInstance Instance { get; }
    }
}
