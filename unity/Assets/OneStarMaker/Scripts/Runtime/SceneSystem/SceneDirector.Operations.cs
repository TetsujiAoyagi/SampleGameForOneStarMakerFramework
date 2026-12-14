#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Operations ───
    // ISceneOperations の実装と、要求・合流・撤去の所有を表す private な保持型。
    //
    // 寿命の分担:
    //   ScenePair.Lifetime … 個体の寿命。組を作る時に 1 つ作り、辞書から外す時（Removed / CancelCleanedUp）か
    //                        Director の解体（DirectorClosed）で一度だけ終える。
    //   AddFlight          … 1 つの Add の先発。後発の合流者は完了源と選んだ組を共有する。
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
            return new SceneOperation(identity, request, target.Task);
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
            return new SceneOperation(identity, request, target.Task);
        }

        // ─── Internal: テストが残数を読む口 ───

        /// <summary>合流と実行のために保持している操作の数（Add・PreLoad・Unity ロード・撤去の先発）。現役の Scene 自体は数えない。</summary>
        internal int InFlightOperationCount
            => _inFlightAddScenes.Count + _inFlightSceneBaseLoads.Count + _inFlightUnitySceneLoads.Count + _inFlightUnloads.Count;

        /// <summary>撤去の所有記録の数。</summary>
        internal int UnloadClaimCount
        {
            get
            {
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
            => _currentScenes.TryGetValue(identity, out var pair) && pair.Claim != null;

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
        /// 1 つの Add の先発。完了源と、この Add が作用した組（一度だけ決まる）を後発と共有する。
        /// </summary>
        private sealed class AddFlight
        {
            public AddFlight(string identity, ScenePair? admittedParent)
            {
                Identity = identity;
                AdmittedParent = admittedParent;
            }

            public string Identity { get; }

            public UniTaskCompletionSource<bool> Completion { get; } = new();

            /// <summary>この Add が作用した組。最初に選んだ組を保ち、例外・取消で終わっても消さない。</summary>
            public ScenePair? Selected { get; private set; }

            /// <summary>OnDemand 子の受理時に稼働していた直接の親。受理時に親が無ければ null（祖先の自動ロードを維持する）。</summary>
            public ScenePair? AdmittedParent { get; }

            /// <summary>受理時の親が撤去・交代したため、この Add を取り消した。</summary>
            public bool ParentLeft { get; set; }

            /// <summary>SS-0 spike（P2）: この Add が結んだ祖先の個体の列。列の個体が閉じ始めたら取り消す。</summary>
            public List<ScenePair> SpikeChain { get; } = new();

            /// <summary>SS-0 spike（P6）: 親を指す Add。</summary>
            public bool SpikeBound { get; set; }

            public void Select(ScenePair pair)
            {
                Selected ??= pair;
            }
        }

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
