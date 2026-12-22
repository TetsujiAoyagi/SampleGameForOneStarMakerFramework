#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Operations ───
    // ISceneOperations の実装と、要求・合流・撤去の所有を表す private な保持型。
    //
    // 寿命の分担:
    //   ScenePair.Lifetime … 個体（世代）。受理か登録の時に作り、辞書から外す時（Removed / CancelCleanedUp）か
    //                        Director の解体（DirectorClosed）で一度だけ終える。
    //   SceneRequest       … 1 つの Add の要求。結果は個体の Ready・Ended から写す。合流者も自分の要求を持つ。
    //   UnloadClaim        … 1 つの組の撤去を誰が進めるか。通知・ViewOut より前に取り、取った組だけを処理する。
    //   LoadFlight         … PreLoad / Unity ロードの合流。作業を始めた組と照合してから合流する。

    public partial class SceneDirector : ISceneOperations
    {
        /// <inheritdoc />
        public CancellationToken Closed => _closedToken;

        /// <inheritdoc />
        public SceneOperation BeginAdd(
            string identity,
            int priority = 100,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
        {
            // 同期で投げるのは発行前の引数の誤りだけ。閉鎖は失敗した Request で返す。
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            var target = new UniTaskCompletionSource<ISceneLifetime?>();
            var request = AddSceneRequest(
                identity,
                afterOnLoadedTask: null,
                CancellationToken.None,
                context: null,
                progress: null,
                LoadingDisplayType.None,
                telemetryTags: null,
                priority,
                telemetryLevel,
                target);
            return new SceneOperation(identity, Shareable(request), target.Task);
        }

        /// <inheritdoc />
        public SceneOperation BeginUnload(
            string identity,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            var target = new UniTaskCompletionSource<ISceneLifetime?>();
            var request = UnloadSceneRequest(identity, loadingDisplay, telemetryLevel, expected: null, target);
            return new SceneOperation(identity, Shareable(request), target.Task);
        }

        /// <summary>
        /// Request を何度でも、同時にも待てる形にする（完了だけを source で配る）。
        /// 待たれない失敗が GC の時に未観測の例外として出ないよう、配った source をここで観測しておく。
        /// </summary>
        private static UniTask Shareable(UniTask request)
        {
            var shared = new UniTaskCompletionSource();
            Forward(request, shared).Forget();
            ObserveInFlightException(shared.Task);
            return shared.Task;

            static async UniTaskVoid Forward(UniTask source, UniTaskCompletionSource destination)
            {
                try
                {
                    await source;
                    destination.TrySetResult();
                }
                catch (Exception ex)
                {
                    // 同じ例外の object を返す（OperationCanceledException も取消として配られる）。
                    destination.TrySetException(ex);
                }
            }
        }

        // ─── Internal: Update の活性化の gate が読む口 ───

        /// <summary>
        /// 遷移の途中の個体が 1 つでも在るか。辞書の組のうち、個体が終わっておらず、撤去の所有が在るか、
        /// lifecycle の状態が Stable でない物を数える。UpdateSystemHost の活性化の gate が判定のたびに読む。
        /// </summary>
        /// <remarks>
        /// 終わった個体（解放の失敗で辞書に残る隔離の組）は数えない。終わり方によらず個体は終端に固定されるので、
        /// 終わりの通知を出さない出口を足しても gate は閉じ続けない。
        /// 所有も見るのは、撤去の ViewOut の間（PreUnloading の通知の後）も lifecycle の状態が Stable のままだから。
        /// 状態を足さず読むたびに数える。通知から写しを組み立てると、Director の出口が増えるたびに写しも直す事になる。
        /// </remarks>
        internal bool HasSceneInTransition
        {
            get
            {
                if (_kernelWiring != null)
                {
                    return _kernelWiring.HasSceneInTransition;
                }

                foreach (var pair in _currentScenes.Values)
                {
                    if (pair.Lifetime.IsEnded)
                    {
                        continue;
                    }

                    if (pair.Claim != null || pair.SceneBase.Lifecycle.State != SceneState.Stable)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        // ─── Internal: テストが残数を読む口 ───

        /// <summary>
        /// 合流と実行のために保持している操作の数（世代の生成の手順・需要を数える要求・PreLoad・Unity ロード・撤去の先発）。
        /// 現役の Scene 自体は数えない。片付いた往復の後は 0 に戻る。
        /// </summary>
        internal int InFlightOperationCount
            => !KernelInternalRead(nameof(InFlightOperationCount)) ? 0 : _runningBuilds + _requests.Count + _inFlightSceneBaseLoads.Count + _inFlightUnitySceneLoads.Count + _inFlightUnloads.Count;

        /// <summary>撤去の所有記録の数。</summary>
        internal int UnloadClaimCount
        {
            get
            {
                KernelInternalRead(nameof(UnloadClaimCount));
                var count = 0;
                foreach (var pair in _currentScenes.Values)
                {
                    if (pair.Claim != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>テスト用: 今その名前の組に撤去の所有記録があるか。</summary>
        internal bool HasUnloadClaim(string identity)
            => KernelInternalRead(nameof(HasUnloadClaim)) && _currentScenes.TryGetValue(identity, out var pair) && pair.Claim != null;

        /// <summary>テスト用: 今その名前で辞書にある個体の寿命。無ければ null。</summary>
        internal ISceneLifetime? GetCurrentLifetime(string identity)
            => _currentScenes.TryGetValue(identity, out var pair) ? pair.Lifetime : null;

        // ─── Private: 照合の helper ───

        /// <summary>この組が今もその名前の現役の組か。名前だけで照合すると、同じ名前の次の個体を取り違える。</summary>
        private bool IsCurrent(ScenePair pair)
            => _currentScenes.TryGetValue(pair.Identity, out var current) && ReferenceEquals(current, pair);

        /// <summary>
        /// await の後の再開点での照合。解体は辞書を空にするので、先に閉鎖を確かめる。
        /// 照合の後に閉鎖を見ると、解体された個体を「既に無い」と読んで要求を正常に戻してしまう。
        /// </summary>
        private bool IsCurrentOrThrowIfClosed(ScenePair pair)
        {
            ThrowIfClosed();
            return IsCurrent(pair);
        }

        /// <summary>
        /// 撤去や取消へ進んだ組か。実状態は通知（PreUnloading・ViewOut）より後に変わるので、撤去の所有記録も見る。
        /// </summary>
        private static bool IsLeaving(ScenePair pair)
            => pair.Claim != null
               || pair.SceneBase.Lifecycle.IsUnloadStarted
               || pair.SceneBase.Lifecycle.IsLoadCanceled;

        private void ThrowIfClosed()
        {
            if (_closed)
            {
                throw new ObjectDisposedException(nameof(SceneDirector));
            }
        }

        // ─── Private: 保持型 ───

        /// <summary>
        /// 1 つの組の撤去の所有。同じ組への後発の Unload はこの完了源に合流し、別の先発は処理を重ねない。
        /// Leader は所有を取った撤去（親の撤去が子を取った時は親の所有）。
        /// </summary>
        private sealed class UnloadClaim
        {
            public UnloadClaim(ScenePair pair, UnloadClaim? leader)
            {
                Pair = pair;
                Leader = leader ?? this;
            }

            public ScenePair Pair { get; }

            public UnloadClaim Leader { get; }

            public UniTaskCompletionSource Completion { get; } = new();
        }

        /// <summary>PreLoad / Unity ロードの合流。作業を始めた個体を持ち、別の個体の作業には合流させない。</summary>
        private sealed class LoadFlight
        {
            public LoadFlight(SceneBase? owner)
            {
                Owner = owner;
            }

            public SceneBase? Owner { get; set; }

            public UniTaskCompletionSource Completion { get; } = new();
        }
    }
}
