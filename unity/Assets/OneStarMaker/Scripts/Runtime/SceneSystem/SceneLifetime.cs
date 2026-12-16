#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>Scene の個体が終わった理由（旧い 3 値。<see cref="ISceneInstance"/> は <see cref="SceneEndReason"/> で細かく読む）。</summary>
    public enum SceneLifetimeEnd
    {
        /// <summary>通常の撤去で辞書から外れた（Removed の通知と同じ時点）。</summary>
        Removed,

        /// <summary>ロードの取消後の掃除で辞書から外れた（CancelCleanedUp の通知と同じ時点）。</summary>
        CancelCleanedUp,

        /// <summary>
        /// SceneDirector の解体で追跡を打ち切った。資源の解放や、次の切替を始めてよい事を意味しない。
        /// 実資源の解放は解体の後の ReleaseAll が持つ。
        /// </summary>
        DirectorClosed,
    }

    /// <summary>
    /// SceneDirector が選んだ 1 つの Scene 個体の寿命。同じ参照は同じ個体を表し、同じ名前の次の個体とは別の参照になる。
    /// 個体の終わりを後から何度でも待てる。永続 ID、参照カウント、所有権や解放の権利は渡さない。
    /// </summary>
    public interface ISceneLifetime
    {
        /// <summary>個体の終わり。終わった後に待っても同じ理由で即座に返る。例外や取消では終わらない。</summary>
        UniTask<SceneLifetimeEnd> Ended { get; }
    }

    /// <summary>
    /// SceneDirector が世代ごとに 1 つだけ作る個体の参照（<see cref="ISceneInstance"/> の実装）。
    /// 受理の時に作り、登録の時に組（ScenePair）へ結ぶ。祖先や NecessaryAlways / IncrementalAlways の子として
    /// Director が作った組は、登録の時に作る。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 状態の持ち主は Director である。この型は印と完了の source を持つだけで、判定はしない。
    /// 結果は「固定（Fix）」と「観測（Publish）」に分ける。固定は外部の code を呼ばない同期の区間で行い、
    /// 観測は固定の後に行う。観測の継続から同期に再入した操作は、固定済みの結果を変えない。
    /// </para>
    /// <para>
    /// service の公開の間（Stable に着いてから撤去・取消が始まるまで）だけ、SceneBase へ <see cref="TryGetService{T}"/> で辿れる。
    /// 合流を閉じた時（<see cref="IsClosing"/>）に参照を外すので、旧い BeginAdd の Target をこの型へ cast しても、
    /// 公開の間の外では SceneBase に届かない。Ended の後も参照を持ち続けてよい。
    /// </para>
    /// </remarks>
    internal sealed class SceneInstance : ISceneInstance
    {
        private readonly UniTaskCompletionSource<bool> _ready = new();
        private readonly UniTaskCompletionSource<SceneEnd> _ended = new();
        private readonly UniTaskCompletionSource<SceneLifetimeEnd> _legacyEnded = new();
        private List<UniTaskCompletionSource<SceneBase?>>? _serviceWaiters;
        private SceneBase? _service;
        private ServicePhase _servicePhase;
        private SceneEnd? _end;
        private SceneLifetimeEnd _legacyEnd;
        private bool _parentBound;

        private enum ServicePhase
        {
            NotYet,
            Published,
            Over,
        }

        internal SceneInstance(object owner, string identity, long sequence)
        {
            Owner = owner;
            Identity = identity;
            Sequence = sequence;
        }

        /// <summary>この個体を作った Director。別の Director の個体を引数に受けた時の照合に使う。</summary>
        internal object Owner { get; }

        public string Identity { get; }

        public ISceneInstance? Parent => ParentCore;

        internal SceneInstance? ParentCore { get; private set; }

        public long Sequence { get; }

        public bool HasReachedReady { get; private set; }

        public bool IsClosing { get; private set; }

        public bool IsAvailable => HasReachedReady && !IsClosing && !_end.HasValue;

        public bool IsServicePublished => _servicePhase == ServicePhase.Published;

        public UniTask<bool> WhenReady => _ready.Task;

        public UniTask<SceneEnd> WhenEnded => _ended.Task;

        public UniTask<SceneLifetimeEnd> Ended => _legacyEnded.Task;

        // ─── Director が使う印（状態の持ち主は Director） ───

        /// <summary>終わりの理由が固定済みか（観測の前を含む）。</summary>
        internal bool IsEnded => _end.HasValue;

        /// <summary>旧い名前。終わりの理由が固定済みか。</summary>
        internal bool IsFixed => _end.HasValue;

        /// <summary>固定した終わり。未固定なら null。</summary>
        internal SceneEnd? End => _end;

        /// <summary>
        /// 終わりの原因として先に決めた理由（取消の決定・撤去の印・失敗の時点で決まり、掃除の経路の終わりで使う）。最初の決定を保つ。
        /// </summary>
        internal SceneEndReason? DecidedReason { get; private set; }

        /// <summary>Failed の時の元の例外。</summary>
        internal Exception? Failure { get; private set; }

        /// <summary>
        /// 回収・撤去の中で実体の解放が投げ、終われずに残っている時の解放の例外。立っている間、新しい Remove はこの例外で即座に失敗し、
        /// 同じ名前の新しい要求は世代を作らずに拒まれる。
        /// </summary>
        internal Exception? ReleaseFailure { get; private set; }

        /// <summary>締切の後の撤去の印（Remove・旧い Unload の保留・親の撤去）。Ready の後に撤去する。</summary>
        internal bool RemovalMarked { get; set; }

        /// <summary>
        /// 撤去の所有を取ったのに、実際の撤去を始める前に撤去が失敗で中断され、合流を開き直した前の世代。
        /// 中断の間に受理されて通過を待っていた次の世代は、この個体へ戻して終える（旧い入口はこの個体で戻る）。
        /// </summary>
        internal SceneInstance? ReturnedTo { get; set; }

        /// <summary>締切の後に需要が 0 になった世代の回収の予約。新しい需要で解ける（公開の順の 2 まで）。</summary>
        internal bool Reserved { get; set; }

        /// <summary>
        /// 生成の失敗の回収で外す個体（失敗した群の member と、その回収が外す子孫・回収の予約を置いた子）。この個体の撤去・掃除では、
        /// 片付けの hook（PreUnload・AfterUnload）の例外をログして先へ進む（revision 13）。撤去を誰が何のために始めたかを、
        /// 非同期に引き渡した先（Ready の後の撤去を含む）まで個体で持つ。通常の Remove・Unload の個体には立たない。
        /// </summary>
        internal bool FailureReclaim { get; set; }

        /// <summary>この世代が属する NecessaryAlways の群。登録の時に決まる。</summary>
        internal SceneGroup? Group { get; set; }

        /// <summary>
        /// この世代の生成の手順が選んだ・作った祖先（root から順）。親の参照が結ばれる前でも需要の閉包を数えられるようにする。
        /// </summary>
        internal List<SceneInstance>? Lineage { get; set; }

        /// <summary>組（ScenePair）に結んだ。BeginAdd の Target は登録された個体だけを返す。</summary>
        internal bool IsRegistered { get; set; }

        /// <summary>
        /// 旧い入口の要求が、Ready に達しなかった時に今と同じ型で受ける例外（受理の後に親が去った OnDemand の子の取消、
        /// 撤去の始まった祖先の下に受理された Add の InvalidOperationException）。null なら理由から写す。
        /// </summary>
        internal Exception? LegacyFailure { get; set; }

        /// <summary>受理の時に作った世代の生成の手順の完了。手順の無い世代（祖先・子として作った物）では null。</summary>
        internal UniTaskCompletionSource? Build { get; set; }

        /// <summary>旧い入口の遷移計画（CreateTransitionPlan）を解釈した。個体ごとに 1 回。</summary>
        internal bool TransitionPlanned { get; set; }

        /// <summary>Ready の後に Director が始めた撤去（保留の消費・回収の予約）。旧い要求はこの終わりまで待ってから戻る。</summary>
        internal UniTask? ReadyRemoval { get; set; }

        /// <summary>
        /// Ready の後に Director が始めた撤去が、個体を終えられずに戻った時の例外（解放の失敗、撤去の hook の失敗）。
        /// 旧い入口の要求は、その撤去の終わりを待った後にこの例外を投げる（撤去の失敗を正常な戻りに変えない）。
        /// </summary>
        internal Exception? ReadyRemovalFailure { get; set; }

        /// <summary>この個体の Ended を待つ新しい入口の Remove。終わり・解放の失敗・閉鎖で一度だけ完了させる。</summary>
        internal List<SceneRemoval>? Removals { get; set; }

        /// <summary>Ready の公開の観測（通知と継続）の最中。この間の Remove は撤去を始めず、公開の後に始める。</summary>
        internal bool PublishingReady { get; set; }

        /// <summary>
        /// Ready の後の新しい入口の Remove を、公開の後か、群の根の Ready の後まで遅らせた（撤去の所有はまだ取らない）。
        /// </summary>
        internal bool RemoveAfterReady { get; set; }

        /// <summary>この世代を作った旧い入口の先発の要求。旧い要求の後処理の担い手を選ぶ時に優先する。</summary>
        internal SceneRequest? LegacyCreator { get; set; }

        /// <summary>
        /// この個体の旧い要求の後処理（afterOnLoadedTask・Hide・Ready の後の撤去の Ended・遷移計画）を行う 1 つの旧い要求。
        /// Ready の公開で選ぶ。先発の種類（新旧）に依らず、旧い要求があれば 1 つ選ぶ。
        /// </summary>
        internal SceneRequest? LegacyDriver { get; set; }

        /// <summary>担い手の後処理の完了。他の旧い要求はこれを待ち、担い手の後処理の例外を共有する（今の合流と同じ）。</summary>
        internal UniTaskCompletionSource? LegacyCompletion { get; set; }

        /// <summary>生成の失敗をログした（新しい入口の要求がある時だけ、個体ごとに 1 回）。</summary>
        internal bool FailureLogged { get; set; }

        /// <summary>親を一度だけ結ぶ。受理の時に親が居れば受理の時、居なければ生成の手順が親を解決した時。</summary>
        internal void BindParent(SceneInstance? parent)
        {
            if (_parentBound)
            {
                return;
            }

            _parentBound = true;
            ParentCore = parent;
        }

        internal bool IsParentBound => _parentBound;

        /// <summary>親が分かっている時だけ結ぶ（null は「まだ分からない」で、root の確定ではない）。</summary>
        internal void BindParentIfKnown(SceneInstance? parent)
        {
            if (parent != null)
            {
                BindParent(parent);
            }
        }

        /// <summary>生成の手順が祖先を選んだ・作った時に、需要の閉包へ足す（重複は足さない）。足した時は true。</summary>
        internal bool AddLineage(SceneInstance ancestor)
        {
            var lineage = Lineage ??= new List<SceneInstance>(4);
            if (lineage.Contains(ancestor))
            {
                return false;
            }

            lineage.Add(ancestor);
            return true;
        }

        /// <summary>合流を閉じる（単調）。service の公開も終える。</summary>
        internal void MarkClosing()
        {
            if (IsClosing)
            {
                return;
            }

            IsClosing = true;
            EndService();
        }

        /// <summary>終わりの原因を一度だけ決める。</summary>
        internal void DecideReason(SceneEndReason reason, Exception? failure = null)
        {
            if (DecidedReason.HasValue)
            {
                return;
            }

            DecidedReason = reason;
            if (failure != null)
            {
                Failure = failure;
            }
        }

        /// <summary>Ready を固定する（公開の順の 1）。観測はまだ。</summary>
        internal void FixReady() => HasReachedReady = true;

        /// <summary>固定した Ready を待ち手へ知らせる（公開の順の 5）。</summary>
        internal void PublishReady()
        {
            if (HasReachedReady)
            {
                _ready.TrySetResult(true);
            }
        }

        /// <summary>
        /// 回収・撤去の中で実体の解放が投げた。合流を閉じ、解放の例外を保存する。WhenEnded は完了させない（正常な終わりを偽らない）。
        /// </summary>
        internal void FixReleaseFailure(Exception releaseFailure)
        {
            ReleaseFailure ??= releaseFailure;
            MarkClosing();
        }

        /// <summary>
        /// 撤去の所有を取った後、実際の撤去（hook・状態の遷移）を始める前に撤去が失敗で中断された時、合流を開き直す。
        /// 撤去の決定（原因・撤去の印）を取り消し、Stable なら service を公開し直す。終わった個体には何もしない。
        /// </summary>
        internal void Reopen(SceneBase sceneBase)
        {
            if (_end.HasValue || !IsClosing)
            {
                return;
            }

            IsClosing = false;
            DecidedReason = null;
            // 撤去の予約も残さない（開き直した個体への次の Remove が、所有者の無い予約に合流して待ち続けないように）。
            RemoveAfterReady = false;
            if (_servicePhase == ServicePhase.Over && sceneBase.Lifecycle.State == SceneState.Stable)
            {
                _servicePhase = ServicePhase.NotYet;
                PublishService(sceneBase);
            }
        }

        /// <summary>
        /// 失敗の回収が、回収より前の撤去で解放が投げた個体を 1 回だけやり直す前に呼ぶ（旧い回収の再開と同じ）。
        /// やり直しでも投げれば、<see cref="FixReleaseFailure"/> が改めて保存する。
        /// </summary>
        internal void ClearReleaseFailureForRetry() => ReleaseFailure = null;

        /// <summary>Ready に達しない事が確定した時に WhenReady を false で完了させる（終われない時を含む）。</summary>
        internal void PublishNotReady()
        {
            if (!HasReachedReady)
            {
                _ready.TrySetResult(false);
            }
        }

        /// <summary>
        /// 終わりを一度だけ固定する。理由は先に決めた原因（無ければ経路の既定）、旧い 3 値は経路で決まる。
        /// 2 度目以降は最初の終わりを保つ。
        /// </summary>
        internal void Fix(SceneLifetimeEnd legacy)
        {
            if (_end.HasValue)
            {
                return;
            }

            var reason = legacy == SceneLifetimeEnd.DirectorClosed
                ? SceneEndReason.DirectorClosed
                : DecidedReason ?? (legacy == SceneLifetimeEnd.Removed ? SceneEndReason.Removed : SceneEndReason.Withdrawn);
            _end = new SceneEnd(reason, HasReachedReady, reason == SceneEndReason.Failed ? Failure : null);
            _legacyEnd = legacy;
            MarkClosing();
        }

        /// <summary>固定した終わりを待ち手へ知らせる。未固定なら何もしない。</summary>
        internal void Publish()
        {
            if (!_end.HasValue)
            {
                return;
            }

            _ready.TrySetResult(HasReachedReady);
            _ended.TrySetResult(_end.Value);
            _legacyEnded.TrySetResult(_legacyEnd);
        }

        // ─── service ───

        /// <summary>Stable に着いた時に公開する。合流を閉じた後・終わった後は公開しない。</summary>
        internal void PublishService(SceneBase sceneBase)
        {
            if (IsClosing || _end.HasValue || _servicePhase != ServicePhase.NotYet)
            {
                return;
            }

            _service = sceneBase;
            _servicePhase = ServicePhase.Published;
            var waiters = _serviceWaiters;
            _serviceWaiters = null;
            if (waiters == null)
            {
                return;
            }

            for (var i = 0; i < waiters.Count; i++)
            {
                waiters[i].TrySetResult(sceneBase);
            }
        }

        /// <summary>公開を終え、SceneBase への参照を外す。公開の前なら、待ち手を公開なしで起こす。</summary>
        private void EndService()
        {
            if (_servicePhase == ServicePhase.Over)
            {
                return;
            }

            _servicePhase = ServicePhase.Over;
            _service = null;
            var waiters = _serviceWaiters;
            _serviceWaiters = null;
            if (waiters == null)
            {
                return;
            }

            for (var i = 0; i < waiters.Count; i++)
            {
                waiters[i].TrySetResult(null);
            }
        }

        public bool TryGetService<T>(out T service) where T : class
        {
            if (_servicePhase == ServicePhase.Published && _service is T typed)
            {
                service = typed;
                return true;
            }

            service = null!;
            return false;
        }

        public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class
        {
            if (ct.IsCancellationRequested)
            {
                return UniTask.FromCanceled<T>(ct);
            }

            switch (_servicePhase)
            {
                case ServicePhase.Published:
                    return _service is T typed
                        ? UniTask.FromResult(typed)
                        : UniTask.FromException<T>(MismatchedService<T>(_service));
                case ServicePhase.Over:
                    return UniTask.FromException<T>(new SceneServiceUnavailableException(this));
            }

            var waiter = new UniTaskCompletionSource<SceneBase?>();
            (_serviceWaiters ??= new List<UniTaskCompletionSource<SceneBase?>>()).Add(waiter);
            return WaitServiceCore<T>(waiter, ct);
        }

        private async UniTask<T> WaitServiceCore<T>(UniTaskCompletionSource<SceneBase?> waiter, CancellationToken ct) where T : class
        {
            var published = ct.CanBeCanceled
                ? await waiter.Task.AttachExternalCancellation(ct)
                : await waiter.Task;
            if (published == null)
            {
                throw new SceneServiceUnavailableException(this);
            }

            if (published is T typed)
            {
                return typed;
            }

            throw MismatchedService<T>(published);
        }

        private Exception MismatchedService<T>(SceneBase? published)
            => new InvalidCastException(
                "The service of scene '" + Identity + "' is " + (published?.GetType().Name ?? "null") + ", not " + typeof(T).Name + ".");

        public override string ToString() => "SceneInstance(" + Identity + "#" + Sequence + ")";
    }
}
