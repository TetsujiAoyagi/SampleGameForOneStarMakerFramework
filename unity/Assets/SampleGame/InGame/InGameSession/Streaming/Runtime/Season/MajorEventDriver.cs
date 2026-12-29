#nullable enable

using System;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.InGame.World;
using ZLogger;

namespace SampleGame.InGame.Streaming
{
    /// <summary>major Event の要求の結果。</summary>
    internal enum MajorEventRequestResult
    {
        /// <summary>Add を 1 回発行した。</summary>
        Accepted,

        /// <summary>同じ identity の Event がロード中か生存中。Add しない。</summary>
        AlreadyActive,

        /// <summary>受理しない。Add しない。理由は <see cref="MajorEventRejectReason"/>。</summary>
        Rejected,
    }

    /// <summary>
    /// 拒否の理由。この集合は受け入れ条件で凍結している。増やすときは設計判断として計画へ戻す。
    /// </summary>
    internal enum MajorEventRejectReason
    {
        None,
        Stopped,
        BranchBusy,
        SeasonNotLoaded,
        SeasonReplaced,
        SeasonNotStable,
        NotSeasonChild,
        NotOnDemand,
        StreamByDistance,
        Ending,
        OtherEventActive,
    }

    /// <summary>driver の状態。Idle → Loading（受理）→ Live（Ready を観測）→ Ending（完了・失敗）→ Idle（個体の終わりを観測）。</summary>
    internal enum MajorEventDriverState
    {
        Idle,
        Loading,
        Live,
        Ending,
    }

    /// <summary>
    /// Season 枝 1 本の major Event（Season 直下の独立 Event Scene）の受理・発行・完了・終わりの観測。
    /// 枝ごとに controller が作り、枝の終了と Session の停止で <see cref="Stop"/> する。Season は載せない。
    /// </summary>
    /// <remarks>
    /// <para>
    /// Event は季節の個体を親に <see cref="IScenes.AddChild"/> で出し、完了の通知先（<see cref="MajorEventCompletion"/>）を
    /// <see cref="SceneAddOptions.Context"/> で個体に渡す。季節が閉じ始めた後の要求は Framework が拒否するので、
    /// 旧い枝の要求が次の枝（同じ名前の季節の次の世代を含む）に Event を作らない。完了の撤去は個体の参照で出す（名前で引かない）。
    /// </para>
    /// <para>
    /// 1 枝に同時に生きる Event は最大 1 件。Idle に戻るのは、要求の決着と、受理された個体の終わり（WhenEnded）の両方を
    /// 観測してから。どちらかだけでは戻さない（終わりの前の再要求で、撤去中の個体と新しい個体を同時に生かさない）。
    /// driver はその枝の Event の唯一の発行元で、Idle は前の個体の終わりの後なので、同じ名前の生きた個体への合流は起きない。
    /// </para>
    /// <para>
    /// 受理・状態の記録・Add の発行は <see cref="Request"/> の同期区間で行い、await を挟まない。
    /// 要求は物理の callback や frame の処理から届く前提で、SceneDirector のイベントの同期の購読者からは呼ばない。
    /// </para>
    /// <para>
    /// 停止の後は完了の通知でも撤去を発行しない。生き残った Event は Framework の親子の撤去が回収する。
    /// </para>
    /// </remarks>
    internal sealed class MajorEventDriver
    {
        private readonly IScenes _scenes;
        private readonly ISceneInstance _season;
        private readonly SceneResource _seasonResource;
        private readonly Microsoft.Extensions.Logging.ILogger _logger;

        private MajorEventDriverState _state = MajorEventDriverState.Idle;
        private string? _eventIdentity;
        private ISceneInstance? _instance;
        private int _issueId;
        private bool _requestSettled;
        private bool _endObserved;
        // 完了の通知が AddChild の戻りより前（個体の参照を持つ前）に届いた。参照を得た直後に撤去を出す。
        private bool _completionPending;
        private bool _stopped;

        /// <param name="scenes">Scene System の入口。</param>
        /// <param name="season">この枝の Season の個体（枝の確立時に受理で得た参照）。Event の親。</param>
        /// <param name="seasonResource">その Season の定義。構造の判定（子・LoadType・StreamByDistance）に使う。</param>
        internal MajorEventDriver(
            IScenes scenes,
            ISceneInstance season,
            SceneResource seasonResource,
            Microsoft.Extensions.Logging.ILogger logger)
        {
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _season = season ?? throw new ArgumentNullException(nameof(season));
            _seasonResource = seasonResource ?? throw new ArgumentNullException(nameof(seasonResource));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        internal MajorEventDriverState State => _state;

        internal string? ActiveEventIdentity => _state == MajorEventDriverState.Idle ? null : _eventIdentity;

        /// <summary>
        /// major Event を要求する。受理なら Add を 1 回発行して <see cref="MajorEventRequestResult.Accepted"/> を返す。
        /// 返る前に状態は Loading（同期に拒否された発行は Idle）。拒否は Warning を 1 回出す。
        /// </summary>
        /// <param name="branchBusy">controller の枝の操作（確立・切替）の最中か。</param>
        internal MajorEventRequestResult Request(string eventIdentity, bool branchBusy)
        {
            var result = Admit(
                eventIdentity,
                _seasonResource,
                seasonEnded: _season.WhenEnded.Status != UniTaskStatus.Pending,
                seasonIsLatest: ReferenceEquals(_scenes.Find(_season.Identity), _season),
                seasonAvailable: _season.IsAvailable,
                branchBusy,
                _stopped,
                _state,
                _eventIdentity,
                out var reason);
            switch (result)
            {
                case MajorEventRequestResult.Rejected:
                    _logger.ZLogWarning($"Major event request rejected: '{eventIdentity}' ({reason})");
                    return result;
                case MajorEventRequestResult.AlreadyActive:
                    return result;
            }

            // driver はこの枝の Event の唯一の発行元なので、Idle の時に同じ名前の生きた（閉じていない）個体は無い。
            // 在れば前提が破れている。合流させると context が入らない（合流した要求の context は捨てられる）ので出さない。
            var existing = _scenes.Find(eventIdentity);
            if (existing != null && !existing.IsClosing)
            {
                _logger.ZLogError($"Major event request found a live instance not issued by this driver: '{eventIdentity}' ({MajorEventRejectReason.OtherEventActive})");
                return MajorEventRequestResult.Rejected;
            }

            Issue(eventIdentity);
            return result;
        }

        /// <summary>
        /// 以後の要求を拒否し、完了の通知を捨てる。Event の回収は呼び出し側の Season の撤去
        /// （枝の切替では季節の個体の Remove、Session の停止では Framework の親子の撤去）が担う。
        /// </summary>
        internal void Stop()
        {
            _stopped = true;
        }

        /// <summary>
        /// 受理の判定（副作用なし）。構造の判定は Season の SceneResource の子で見て、名前の規則は使わない。
        /// </summary>
        /// <remarks>
        /// 判定は「停止 → 枝と Season の生存 → driver の状態 → 構造」の順に見て、最初に当たったもので答える。
        /// 枝と Season の生存を driver の状態より先に見るのは、親が既に Event を生かせない状態（Season の撤去の開始後、
        /// 枝の切替中）なら、消えかけの Event に AlreadyActive（動いている）と答えないため。
        /// 生存の内部の順（枝 → 未ロード → 差し替え → 利用可能でない）も同じ契約の一部で、入れ替えない。
        /// 親の撤去の開始後に届く開始 trigger の要求は拒否の Warning になるが、Add の有無は変わらないので抑制しない。
        /// </remarks>
        /// <param name="seasonResource">枝の確立時に捕捉した Season の定義（無ければ未ロード）。</param>
        /// <param name="seasonEnded">枝の Season の個体が終わったか（WhenEnded の完了）。</param>
        /// <param name="seasonIsLatest">その名前の最新の世代（Find）が枝の Season の個体と同じ参照か。</param>
        /// <param name="seasonAvailable">枝の Season の個体が IsAvailable か。</param>
        /// <param name="activeEventIdentity">driver が Idle でないときの Event の identity。</param>
        internal static MajorEventRequestResult Admit(
            string eventIdentity,
            SceneResource? seasonResource,
            bool seasonEnded,
            bool seasonIsLatest,
            bool seasonAvailable,
            bool branchBusy,
            bool stopped,
            MajorEventDriverState state,
            string? activeEventIdentity,
            out MajorEventRejectReason reason)
        {
            reason = MajorEventRejectReason.None;
            if (stopped)
            {
                return Reject(MajorEventRejectReason.Stopped, out reason);
            }

            if (branchBusy)
            {
                return Reject(MajorEventRejectReason.BranchBusy, out reason);
            }

            if (seasonResource == null || seasonEnded)
            {
                return Reject(MajorEventRejectReason.SeasonNotLoaded, out reason);
            }

            if (!seasonIsLatest)
            {
                return Reject(MajorEventRejectReason.SeasonReplaced, out reason);
            }

            if (!seasonAvailable)
            {
                return Reject(MajorEventRejectReason.SeasonNotStable, out reason);
            }

            if (state != MajorEventDriverState.Idle)
            {
                if (!string.Equals(activeEventIdentity, eventIdentity, StringComparison.Ordinal))
                {
                    return Reject(MajorEventRejectReason.OtherEventActive, out reason);
                }

                // Ending の個体は撤去中か、撤去を待っている。新しい個体を同時に生かさないため、終わりを観測するまで受けない。
                return state == MajorEventDriverState.Ending
                    ? Reject(MajorEventRejectReason.Ending, out reason)
                    : MajorEventRequestResult.AlreadyActive;
            }

            var child = FindChild(seasonResource, eventIdentity);
            if (child == null)
            {
                return Reject(MajorEventRejectReason.NotSeasonChild, out reason);
            }

            if (child.LoadType != LoadType.OnDemand)
            {
                return Reject(MajorEventRejectReason.NotOnDemand, out reason);
            }

            if (child.StreamByDistance)
            {
                return Reject(MajorEventRejectReason.StreamByDistance, out reason);
            }

            return MajorEventRequestResult.Accepted;
        }

        private static MajorEventRequestResult Reject(MajorEventRejectReason value, out MajorEventRejectReason reason)
        {
            reason = value;
            return MajorEventRequestResult.Rejected;
        }

        private static SceneResource? FindChild(SceneResource season, string identity)
        {
            var children = season.Children;
            for (var i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child != null && string.Equals(child.Identity, identity, StringComparison.Ordinal))
                {
                    return child;
                }
            }

            return null;
        }

        private void Issue(string eventIdentity)
        {
            // 状態は AddChild の前に立てる。AddChild の中で生成が同期に進み、OnStabled と完了の通知まで届きうる。
            var issueId = ++_issueId;
            _state = MajorEventDriverState.Loading;
            _eventIdentity = eventIdentity;
            _instance = null;
            _requestSettled = false;
            _endObserved = false;
            _completionPending = false;

            var context = new SceneContext();
            context.Set(new MajorEventCompletion(() => OnCompletionNotified(issueId)));
            SceneRequest request;
            try
            {
                request = _scenes.AddChild(_season, eventIdentity, default, new SceneAddOptions { Context = context });
            }
            catch (Exception ex)
            {
                // 引数の誤り（定義の不整合）。発行は無かったので Idle へ戻す。
                _logger.ZLogError(ex, $"Major event add failed: '{eventIdentity}'");
                _state = MajorEventDriverState.Idle;
                return;
            }

            var instance = request.Instance;
            if (instance == null)
            {
                // 同期の拒否（季節が閉じ始めた等）。Add の失敗と同じに扱い、追う個体が無いので Idle へ戻す。
                _logger.ZLogError($"Major event add failed: '{eventIdentity}' (Rejected: {request.Rejection})");
                _state = MajorEventDriverState.Idle;
                return;
            }

            _instance = instance;
            if (_completionPending)
            {
                // AddChild の戻りより前に完了が届いていた。参照を得た今、撤去を 1 回出す。
                _completionPending = false;
                RemoveAsync(instance).Forget();
            }

            ObserveRequestAsync(issueId, request).Forget();
            ObserveEndAsync(issueId, instance).Forget();
        }

        private async UniTaskVoid ObserveRequestAsync(int issueId, SceneRequest request)
        {
            // Outcome は例外を投げない（拒否・NotReady・取り下げも値で返る）。
            var outcome = await request.Outcome;
            if (issueId != _issueId)
            {
                return;
            }

            _requestSettled = true;
            if (outcome.Status == SceneRequestStatus.Ready)
            {
                // Ready の継続は Ending を Live に戻さない（Loading の時だけ Live）。要求と完了の扱いは Loading と Live で同じ。
                if (_state == MajorEventDriverState.Loading)
                {
                    _state = MajorEventDriverState.Live;
                }
            }
            else
            {
                // Ready に達しなかった個体は Framework が回収して終わる。ここでは閉じるだけ。
                _state = MajorEventDriverState.Ending;
                if (outcome.End is not { Reason: SceneEndReason.Removed or SceneEndReason.ParentRemoved })
                {
                    _logger.ZLogError($"Major event add failed: '{_eventIdentity}' ({outcome.Status})");
                }

                // ロードの途中で、完了の撤去か季節の撤去が個体を外した時は、正常な終わりである。
            }

            TryReturnToIdle();
        }

        private async UniTaskVoid ObserveEndAsync(int issueId, ISceneInstance instance)
        {
            await instance.WhenEnded;
            if (issueId != _issueId)
            {
                return;
            }

            _endObserved = true;
            TryReturnToIdle();
        }

        private void OnCompletionNotified(int issueId)
        {
            if (_stopped || issueId != _issueId)
            {
                return;
            }

            // Ready の前（Loading）に届いても取りこぼさない。撤去中・遅らせた撤去の位相は SceneDirector が扱う。
            if (_state != MajorEventDriverState.Loading && _state != MajorEventDriverState.Live)
            {
                return;
            }

            _state = MajorEventDriverState.Ending;
            if (_instance != null)
            {
                RemoveAsync(_instance).Forget();
            }
            else
            {
                _completionPending = true;
            }
        }

        private async UniTaskVoid RemoveAsync(ISceneInstance instance)
        {
            try
            {
                await _scenes.Remove(instance);
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Major event unload failed: '{instance.Identity}'");
            }
        }

        private void TryReturnToIdle()
        {
            if (_state == MajorEventDriverState.Idle || !_requestSettled || !_endObserved)
            {
                return;
            }

            _state = MajorEventDriverState.Idle;
            _instance = null;
        }
    }
}
