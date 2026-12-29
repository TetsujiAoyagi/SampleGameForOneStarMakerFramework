#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// SceneDirector が世代ごとに 1 つだけ作る個体の参照（<see cref="ISceneInstance"/> の実装）。求められた個体、その祖先、
    /// NecessaryAlways / IncrementalAlways の子のどれも、中核が個体を作った時に作る。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 判断はしない。同期に答える約束の値（<see cref="IsClosing"/> と、それに依る物）は、終わりを写すまで中核の個体を直接読む。
    /// 順に見える値（Ready、終わり、service の公開の始まり）は、写し（SceneProjection）が書く。
    /// 結果は「固定（Fix）」と「観測（Publish）」に分ける。観測の継続から同期に再入した操作は、固定済みの結果を変えない。
    /// </para>
    /// <para>
    /// service の公開の間（Stable に着いてから撤去・取消が始まるまで）だけ、SceneBase へ <see cref="TryGetService{T}"/> で辿れる。
    /// 終わりを写す時に中核の個体への参照を切るので、終わった後も参照を持ち続けてよい（祖先の中核の個体を留めない）。
    /// </para>
    /// </remarks>
    internal sealed class SceneInstance : ISceneInstance
    {
        private static readonly IReadOnlyList<ISceneInstance> s_none = Array.Empty<ISceneInstance>();

        private readonly UniTaskCompletionSource<bool> _ready = new();
        private readonly UniTaskCompletionSource<SceneEnd> _ended = new();
        private List<UniTaskCompletionSource<SceneBase?>>? _serviceWaiters;
        private List<ISceneInstance>? _releaseFailures;
        private SceneBase? _service;
        private ServicePhase _servicePhase;
        private SceneEnd? _end;

        private enum ServicePhase
        {
            NotYet,
            Published,
            Over,
        }

        /// <param name="facts">中核の個体。中核に結ばない個体（値だけの test）では null。</param>
        internal SceneInstance(object owner, string identity, long sequence, SceneInstance? parent = null, KernelInstance? facts = null)
        {
            Owner = owner;
            Identity = identity;
            Sequence = sequence;
            ParentCore = parent;
            Facts = facts;
        }

        /// <summary>この個体を作った Director。別の Director の個体を引数に受けた時の照合に使う。</summary>
        internal object Owner { get; }

        /// <summary>中核の個体。終わりを写したら null。</summary>
        internal KernelInstance? Facts { get; private set; }

        internal IScenePhaseObserver? PhaseObserver { get; set; }

        public string Identity { get; }

        public ISceneInstance? Parent => ParentCore;

        internal SceneInstance? ParentCore { get; }

        public long Sequence { get; }

        public bool HasReachedReady { get; private set; }

        public bool IsClosing
        {
            get
            {
                if (_end.HasValue || _servicePhase == ServicePhase.Over)
                {
                    return true;
                }

                // 自分か祖先が閉じたか、Remove を遅らせている。閉じた祖先の子孫は中核が同時に閉じるが、遅らせた Remove は祖先にだけ在る。
                for (KernelInstance? m = Facts; m != null; m = m.Parent)
                {
                    if (m.IsEnded || KernelRequests.IsLeaving(m))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool IsAvailable => HasReachedReady && !IsClosing;

        public bool IsServicePublished => _servicePhase == ServicePhase.Published && !IsClosing;

        public UniTask<bool> WhenReady => _ready.Task;

        public UniTask<SceneEnd> WhenEnded => _ended.Task;

        // ─── 写しが書く値 ───

        /// <summary>終わりが固定済みか（観測の前を含む）。</summary>
        internal bool IsEnded => _end.HasValue;

        /// <summary>固定した終わり。未固定なら null。</summary>
        internal SceneEnd? End => _end;

        /// <summary>失敗で閉じた時の、元の例外（必須の子の失敗で閉じた親では、その子の段の例外）。</summary>
        internal Exception? Failure { get; set; }

        /// <summary>隔離された名前の後ろで待っていて、段を始めずに失敗した時の、隔離の元の解放の例外。</summary>
        internal Exception? BlockedBy { get; set; }

        /// <summary>
        /// 実体の解放（Unity の Scene の unload、<c>IAssetManagement.ReleaseScene</c>）が投げた時の、最初の例外。名前は隔離され、
        /// 同じ名前の新しい要求は、<see cref="IScenes.RetryRelease"/> が成功するまで拒まれる。成功した後も、この個体の結果は変わらない。
        /// </summary>
        internal Exception? ReleaseFailure { get; set; }

        /// <summary>自分と子孫のうち、解放に失敗した個体（隔離した順）。終わった後の Remove も同じ結果を返すために持つ。</summary>
        internal IReadOnlyList<ISceneInstance> ReleaseFailures => _releaseFailures ?? s_none;

        /// <summary>
        /// 撤去の権限を最初に取った Remove の span の水準（<see cref="SceneRemoveOptions.TelemetryLevel"/>）。取っていなければ null。
        /// </summary>
        internal Foundation.Telemetry.TelemetryLevel? RemoveTelemetryLevel { get; set; }

        internal void AddReleaseFailure(SceneInstance failed)
            => (_releaseFailures ??= new List<ISceneInstance>(1)).Add(failed);

        /// <summary>
        /// やり直しで片付いた子孫を外す。まだ終わっていない個体だけ（この後の撤去は正常に終わる）。終わった個体の結果は変えない。
        /// </summary>
        internal void ForgetReleaseFailure(SceneInstance released)
        {
            if (!IsEnded)
            {
                _releaseFailures?.Remove(released);
            }
        }

        /// <summary>Ready を固定する。観測はまだ。</summary>
        internal void FixReady() => HasReachedReady = true;

        /// <summary>固定した Ready を待ち手へ知らせる。</summary>
        internal void PublishReady() => _ready.TrySetResult(true);

        /// <summary>
        /// 閉じた（か、Remove を遅らせた）ので、service の公開を終える。公開の前なら、待ち手を公開なしで起こす。2 度目以降は何もしない。
        /// </summary>
        /// <param name="failureCleanup">自分か祖先の失敗で閉じた（観測の分類に使う）。</param>
        internal void EndPublication(bool failureCleanup)
        {
            if (_servicePhase == ServicePhase.Over)
            {
                return;
            }

            try { PhaseObserver?.OnLoadClosing(failureCleanup); }
            catch { }
            EndService();
        }

        /// <summary>終わりを一度だけ固定し、中核の個体を手放す。</summary>
        internal void FixEnd(SceneEndReason reason)
        {
            if (_end.HasValue)
            {
                return;
            }

            _end = new SceneEnd(reason, HasReachedReady, reason switch
            {
                SceneEndReason.Failed => Failure ?? BlockedBy,
                SceneEndReason.ReleaseFailed => ReleaseFailure,
                _ => null,
            });
            Facts = null;
        }

        /// <summary>固定した終わりを待ち手へ知らせる。</summary>
        internal void PublishEnd()
        {
            SceneEnd end = _end!.Value;
            EndService();
            try { PhaseObserver?.OnLoadEnded(end.Reason == SceneEndReason.DirectorClosed); }
            catch { }
            _ready.TrySetResult(HasReachedReady);
            _ended.TrySetResult(end);
        }

        // ─── service ───

        /// <summary>Stable に着いた時に公開する。閉じた後は公開しない。</summary>
        internal void PublishService(SceneBase sceneBase)
        {
            if (_servicePhase != ServicePhase.NotYet || IsClosing)
            {
                return;
            }

            _service = sceneBase;
            _servicePhase = ServicePhase.Published;
            WakeServiceWaiters(sceneBase);
        }

        private void EndService()
        {
            if (_servicePhase == ServicePhase.Over)
            {
                return;
            }

            _servicePhase = ServicePhase.Over;
            _service = null;
            WakeServiceWaiters(null);
        }

        private void WakeServiceWaiters(SceneBase? published)
        {
            var waiters = _serviceWaiters;
            _serviceWaiters = null;
            if (waiters == null)
            {
                return;
            }

            for (var i = 0; i < waiters.Count; i++)
            {
                waiters[i].TrySetResult(published);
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

            if (IsClosing)
            {
                return UniTask.FromException<T>(new SceneServiceUnavailableException(this));
            }

            if (_servicePhase == ServicePhase.Published)
            {
                return _service is T typed
                    ? UniTask.FromResult(typed)
                    : UniTask.FromException<T>(MismatchedService<T>(_service));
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
