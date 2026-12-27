#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace OneStarMaker.Runtime.SceneSystem
{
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
    /// 合流を閉じた時（<see cref="IsClosing"/>）に参照を外すので、公開の間の外では SceneBase に届かない。
    /// Ended の後も参照を持ち続けてよい。
    /// </para>
    /// </remarks>
    internal sealed class SceneInstance : ISceneInstance
    {
        private readonly UniTaskCompletionSource<bool> _ready = new();
        private readonly UniTaskCompletionSource<SceneEnd> _ended = new();
        private List<UniTaskCompletionSource<SceneBase?>>? _serviceWaiters;
        private SceneBase? _service;
        private ServicePhase _servicePhase;
        private SceneEnd? _end;
        private bool _parentBound;
        internal IScenePhaseObserver? PhaseObserver { get; set; }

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

        /// <summary>K2b の仮配線: 中核の個体の事実（読むだけ）。今のままの時は null。</summary>
        internal Kernel.KernelInstance? KernelFacts { get; set; }

        private bool _reachedReady;
        private bool _isClosing;

        // 中核の時は、効果の配達を待たずに今の事実を読む。Ready は終わりで中核から消えるので、効果で控えた値と合わせる。
        public bool HasReachedReady
        {
            get => _reachedReady || KernelFacts is { Ready: true };
            private set => _reachedReady = value;
        }

        public bool IsClosing
        {
            get => _isClosing || (KernelFacts != null && (KernelFacts.IsEnded || Kernel.KernelRequests.IsLeaving(KernelFacts)));
            private set => _isClosing = value;
        }

        public bool IsAvailable => HasReachedReady && !IsClosing && !_end.HasValue;

        public bool IsServicePublished => _servicePhase == ServicePhase.Published && !(KernelFacts != null && IsClosing);

        public UniTask<bool> WhenReady => _ready.Task;

        public UniTask<SceneEnd> WhenEnded => _ended.Task;

        // ─── Director が使う印（状態の持ち主は Director） ───

        /// <summary>終わりの理由が固定済みか（観測の前を含む）。</summary>
        internal bool IsEnded => _end.HasValue;

        /// <summary>固定した終わり。未固定なら null。</summary>
        internal SceneEnd? End => _end;

        /// <summary>
        /// 終わりの原因として先に決めた理由（取消の決定・撤去の印・失敗の時点で決まり、掃除の経路の終わりで使う）。最初の決定を保つ。
        /// </summary>
        internal SceneEndReason? DecidedReason { get; private set; }

        /// <summary>Failed の時の元の例外。</summary>
        internal Exception? Failure { get; private set; }

        /// <summary>
        /// 実体の解放（Unity の Scene の unload、<c>IAssetManagement.ReleaseScene</c>）が投げて ReleaseFailed で終わった時の解放の例外。
        /// 立っている個体は隔離されている: 組は Director の閉鎖まで辞書に残り、同じ名前の新しい要求は世代を作らずに拒まれ、
        /// この個体と祖先への Remove は部分木の結果として <see cref="SceneReleaseFailedException"/> を受ける。消し手は無い（再試行しない）。
        /// </summary>
        internal Exception? ReleaseFailure { get; private set; }

        /// <summary>
        /// 閉じ始めた祖先の部分木に入った（祖先の閉じ始めの同期の区間で立つ。一方向）。この個体は Ready に達せず、
        /// 自分の撤去・保留・予約の executor を持たない。祖先の撤去の flow が Active に着いた時点で外すか、取消の掃除が外す。
        /// </summary>
        internal bool ClosedByAncestor { get; private set; }

        /// <summary>この個体を部分木の member に持つ drain（閉じている祖先ごとに 1 つ）。状態の遷移を全部へ届ける。</summary>
        internal List<SubtreeDrain>? Drains { get; set; }

        /// <summary>
        /// この個体が閉じ始めた時に作った、自分の部分木の drain。撤去の flow が待ち、診断が残りを読む。flow の終わりで外す。
        /// </summary>
        internal SubtreeDrain? Drain { get; set; }

        /// <summary>閉じ始めの同期の区間（部分木の確定と印）を済ませた。閉じ始めの処理を 2 回走らせない。</summary>
        internal bool SubtreeCloseStarted { get; set; }

        /// <summary>この個体を外す executor の相が走っている数。0 になるまで、この個体を含む部分木の結果は確定しない。</summary>
        internal int PhaseHolds { get; set; }

        /// <summary>締切の後の撤去の印（Remove・親の撤去）。Ready の後に撤去する。</summary>
        internal bool RemovalMarked { get; set; }

        /// <summary>締切の後に需要が 0 になった世代の回収の予約。新しい需要で解ける（公開の順の 2 まで）。</summary>
        internal bool Reserved { get; set; }

        /// <summary>この世代が属する NecessaryAlways の群。登録の時に決まる。</summary>
        internal SceneGroup? Group { get; set; }

        /// <summary>
        /// この世代の生成の手順が選んだ・作った祖先（root から順）。親の参照が結ばれる前でも需要の閉包を数えられるようにする。
        /// </summary>
        internal List<SceneInstance>? Lineage { get; set; }

        /// <summary>組（ScenePair）に結んだ。</summary>
        internal bool IsRegistered { get; set; }

        /// <summary>受理の時に作った世代の生成の手順の完了。手順の無い世代（祖先・子として作った物）では null。</summary>
        internal UniTaskCompletionSource? Build { get; set; }

        /// <summary>
        /// この個体の部分木の結果を待つ Remove。部分木の結果の確定（終端と executor の相の終わりの後）か閉鎖で一度だけ完了させる。
        /// </summary>
        internal List<SceneRemoval>? Removals { get; set; }

        /// <summary>Ready の公開の観測（通知と継続）の最中。この間の Remove は撤去を始めず、公開の後に始める。</summary>
        internal bool PublishingReady { get; set; }

        /// <summary>
        /// Ready の後の Remove を、公開の後か、群の根の Ready の後まで遅らせた（撤去の所有はまだ取らない）。
        /// </summary>
        internal bool RemoveAfterReady { get; set; }

        /// <summary>
        /// 撤去の権限を最初に取った Remove の span の水準（<see cref="SceneRemoveOptions.TelemetryLevel"/>）。
        /// 取っていなければ null。その Remove が書く stage と、その Remove が印を立てた撤去の Completed / Failed がこの値で書く。
        /// </summary>
        internal Foundation.Telemetry.TelemetryLevel? RemoveTelemetryLevel { get; set; }

        /// <summary>生成の失敗をログした（要求がある時だけ、個体ごとに 1 回）。</summary>
        internal bool FailureLogged { get; set; }

        /// <summary>要求が一度でもこの個体を求めた（決着の後も保つ。Director が作った祖先・子は false のまま）。祖先の失敗を報告する所の有無を決める。</summary>
        internal bool HasNewRequest { get; set; }

        /// <summary>
        /// この個体自身の生成の段（PreLoad・OnLoaded・ViewIn・OnStabled）が投げた最初の例外。生成の失敗が祖先の段として報告されても、
        /// その例外がこの個体の物なら、この個体を Failed（その例外）で終える（NecessaryAlways の子への直接の要求。T7・N5）。
        /// </summary>
        internal Exception? OwnFault { get; set; }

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

        /// <summary>合流を閉じる（単調）。service の公開も終える（公開の待ち手の継続が走る）。</summary>
        internal void MarkClosing()
        {
            MarkClosingForObservation();
            EndService();
        }

        /// <summary>
        /// 閉じ始めの同期の区間（外部の code を呼ばない区間）で合流だけを閉じる。service の待ち手は起こさない。
        /// 区間の後で <see cref="MarkClosing"/> を呼んで公開を終える。
        /// </summary>
        internal void MarkClosingQuietly() => MarkClosingForObservation();

        /// <summary>閉じ始めた祖先の部分木に入った印を立てる（一方向）。合流も閉じる（待ち手は起こさない）。</summary>
        internal void MarkClosedByAncestor()
        {
            ClosedByAncestor = true;
            MarkClosingForObservation();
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
        /// 実体の解放が投げた。ReleaseFailed の終わりを一度だけ固定する（ReachedReady は保ち、Failure は解放の例外）。
        /// 既に終わりが固定されていれば何もしない。
        /// </summary>
        internal void FixReleaseFailed(Exception releaseFailure)
        {
            if (_end.HasValue)
            {
                return;
            }

            ReleaseFailure = releaseFailure;
            _end = new SceneEnd(SceneEndReason.ReleaseFailed, HasReachedReady, releaseFailure);
            MarkClosingForObservation();
        }

        /// <summary>Ready に達しない事が確定した時に WhenReady を false で完了させる（終われない時を含む）。</summary>
        internal void PublishNotReady()
        {
            if (!HasReachedReady)
            {
                _ready.TrySetResult(false);
            }
        }

        /// <summary>
        /// 終わりを一度だけ固定する。理由は先に決めた原因で、無ければ経路の既定の理由（route）。閉鎖だけは、先に決めた原因にも勝つ。
        /// 2 度目以降は最初の終わりを保つ。
        /// </summary>
        internal void Fix(SceneEndReason route)
        {
            if (_end.HasValue)
            {
                return;
            }

            var reason = route == SceneEndReason.DirectorClosed ? route : DecidedReason ?? route;
            _end = new SceneEnd(reason, HasReachedReady, reason == SceneEndReason.Failed ? Failure : null);

            // 固定は外部の code を呼ばない区間で行う。service の公開の終わり（待ち手の継続）は観測の Publish で行う。
            MarkClosingForObservation();
        }

        /// <summary>固定した終わりを待ち手へ知らせる。未固定なら何もしない。</summary>
        internal void Publish()
        {
            if (!_end.HasValue)
            {
                return;
            }

            EndService();
            try { PhaseObserver?.OnLoadEnded(_end.Value.Reason == SceneEndReason.DirectorClosed); }
            catch { }
            _ready.TrySetResult(HasReachedReady);
            _ended.TrySetResult(_end.Value);
        }

        private void MarkClosingForObservation()
        {
            // 中核の時、公開の IsClosing は効果の配達より先に真になる。観測は、ここへ初めて来た時に 1 回だけ出す。
            var first = !_isClosing;
            IsClosing = true;
            if (!first || _end?.Reason == SceneEndReason.DirectorClosed) return;
            try { PhaseObserver?.OnLoadClosing(IsFailureCleanup()); }
            catch { }
        }

        private bool IsFailureCleanup()
        {
            for (SceneInstance? current = this; current != null; current = current.ParentCore)
            {
                if (current.Group?.Failure != null || current.Failure != null
                    || current.DecidedReason == SceneEndReason.Failed || current.ReleaseFailure != null)
                    return true;
            }
            return false;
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
            if (IsServicePublished && _service is T typed)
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

            switch (KernelFacts != null && IsClosing ? ServicePhase.Over : _servicePhase)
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
