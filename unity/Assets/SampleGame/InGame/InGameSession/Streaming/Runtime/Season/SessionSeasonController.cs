#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;
using ZLogger;

namespace SampleGame.InGame.Streaming
{
    /// <summary>
    /// 季節枝操作の直列化、active 枝、枝ごとの発行元（距離・companion・major Event）の生成破棄、失敗の伝播。
    /// Session 終了時は受付停止だけで drain しない。具象 SceneDirector は見ない。
    /// </summary>
    /// <remarks>
    /// 枝操作は 1 件だけ。操作中の別 Season は待たせず拒否する。同一 Season だけ no-op。
    /// 季節は Session の個体を親に、源流・距離のセル・major Event は季節の個体を親に、companion はセルの個体を親に出す。
    /// 旧い枝の発行元が遅れて出した要求は、親（旧い季節の個体）が閉じているので Framework が拒否し、次の枝に作用しない。
    /// 旧枝は、発行元を止めた後に季節の個体を 1 回 Remove して手放す（Remove は枝の中の受理済みの要求と子孫が全部終わってから戻る）。
    /// Add の await は Ready で戻る。WorldReady は源流 Cell の Ready 後、距離 Tick の Start より前に完了する。
    /// Director の閉鎖は <see cref="IScenes.Closed"/> で発行の前から観測し、閉鎖を観測した枝は切替に成功しない。
    /// </remarks>
    internal sealed class SessionSeasonController : IDisposable
    {
        private static readonly string[] SeasonIdentities =
        {
            SeasonCellNames.Season("Spring"),
            SeasonCellNames.Season("Summer"),
            SeasonCellNames.Season("Autumn"),
            SeasonCellNames.Season("Winter"),
        };

        private static readonly IReadOnlyList<string> EmptyIdentities = Array.Empty<string>();

        private readonly IScenes _scenes;
        // 季節の親（InGameSession の個体）。test の組み立てで親が無い時は null で、季節は名前の Add で出す。
        private readonly ISceneInstance? _sessionParent;
        private readonly ISceneVolumeQuery _volumes;
        private readonly CellCompanionSet _companionSet;
        private readonly Func<Vector3?> _focusProvider;
        private readonly Microsoft.Extensions.Logging.ILogger _logger;
        private readonly Func<ISceneStreamingBackend, StreamingCandidateSet, SessionWorldStreamingDriver> _streamingDriverFactory;
        private readonly Func<IScenes, ISceneInstance, Func<IReadOnlyList<string>>, SessionCellCompanionLoadDriver> _companionDriverFactory;
        private readonly UniTaskCompletionSource _worldReady = new();
        private readonly CancellationTokenSource _stopCts = new();

        private SessionWorldStreamingDriver? _streamingDriver;
        // 旧枝の終了処理中（発行元は止めたが、季節の個体の Remove がまだ戻っていない）。待機を取り消して抜けた後も残る。
        private bool _branchClosing;
        private SessionCellCompanionLoadDriver? _companionDriver;
        private MajorEventDriver? _majorEventDriver;
        // 今の季節の個体（受理で得た参照。名前の文字列ではない）。撤去の対象で、待ちを取り消した後の再入も同じ個体を Remove する。
        private ISceneInstance? _activeSeasonInstance;
        private string? _activeSeason;
        private string? _inFlightSeason;
        private bool _branchBusy;
        private bool _stopped;
        private bool _disposed;
        private bool _worldReadySucceeded;

        /// <summary>
        /// 枝コントローラを構築する。SceneDirector 具象は受け取らず、SceneBase に注入された口だけを見る。
        /// </summary>
        /// <param name="scenes">Scene System の入口。</param>
        /// <param name="sessionParent">季節の親の個体（InGameSession の Self）。null なら季節を名前の Add で出す（test の組み立て）。</param>
        internal SessionSeasonController(
            IScenes scenes,
            ISceneInstance? sessionParent,
            ISceneVolumeQuery volumeQuery,
            CellCompanionSet companionSet,
            Func<Vector3?> focusProvider,
            Microsoft.Extensions.Logging.ILogger logger,
            Func<ISceneStreamingBackend, StreamingCandidateSet, SessionWorldStreamingDriver>? streamingDriverFactory = null,
            Func<IScenes, ISceneInstance, Func<IReadOnlyList<string>>, SessionCellCompanionLoadDriver>? companionDriverFactory = null)
        {
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _sessionParent = sessionParent;
            _volumes = volumeQuery ?? throw new ArgumentNullException(nameof(volumeQuery));
            _companionSet = companionSet;
            _focusProvider = focusProvider ?? throw new ArgumentNullException(nameof(focusProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _streamingDriverFactory = streamingDriverFactory
                ?? ((backend, candidates) => new SessionWorldStreamingDriver(backend, candidates, _focusProvider, _logger));
            _companionDriverFactory = companionDriverFactory
                ?? ((entry, season, residents) =>
                    new SessionCellCompanionLoadDriver(entry, season, residents, _companionSet, _logger));
        }

        /// <summary>初期 Season / 源流 Cell が Ready し、距離 Tick 開始前の準備が終わったか。</summary>
        internal bool IsWorldReady => _worldReadySucceeded;

        /// <summary>距離 Tick が Start 済みか。初期化待ちには使わない。</summary>
        internal bool IsStreamingActive => _streamingDriver is { IsRunning: true };

        /// <summary>今の枝の companion の driver が回っているか（test・診断用）。</summary>
        internal bool IsCompanionRunning => _companionDriver is { IsRunning: true };

        /// <summary>active 候補のうち Focus の XZ が体積に入る identity。HUD はこれを使う。</summary>
        internal string? CurrentCellIdentity => _streamingDriver?.CurrentCellIdentity;

        internal IReadOnlyList<string> GetResidentCellIdentities()
            => _streamingDriver?.GetResidentCellIdentities() ?? EmptyIdentities;

        internal IReadOnlyList<string> GetLoadedCompanionIdentities()
            => _companionDriver?.GetLoadedCompanionIdentities() ?? EmptyIdentities;

        /// <summary>active な Season 枝の major Event を要求する。受理と状態は枝の <see cref="MajorEventDriver"/> が持つ。</summary>
        internal MajorEventRequestResult RequestMajorEvent(string eventIdentity)
        {
            // 停止の後は driver の有無に依らず拒否する（停止の通知の中から再入した枝の確立が driver を作りかけても届かせない）。
            if (_stopped)
            {
                _logger.ZLogWarning($"Major event request rejected after the stop: '{eventIdentity}'");
                return MajorEventRequestResult.Rejected;
            }

            if (_majorEventDriver == null)
            {
                _logger.ZLogWarning($"Major event request rejected without a season branch: '{eventIdentity}'");
                return MajorEventRequestResult.Rejected;
            }

            return _majorEventDriver.Request(eventIdentity, _branchBusy);
        }

        /// <summary>
        /// WorldReady まで待つ。内部は CompletionSource なので、完了後の呼び出しは同じ結果を即返す。
        /// </summary>
        internal UniTask WaitUntilWorldReady(CancellationToken ct)
            => _worldReady.Task.AttachExternalCancellation(ct);

        /// <summary>
        /// 初期 Spring + 源流 Cell_0_4 を fire-and-forget する。lifecycle フックから await しない。
        /// </summary>
        internal void BeginInitialEnsure(CancellationToken sessionCt)
            => EnsureInitialWorldAsync(sessionCt).Forget();

        /// <summary>
        /// 初期枝を載せる。成功したら WorldReady を完了し、その後に距離 Driver.Start する。
        /// 失敗した Add の FW 回収と例外は待つ。枝全体の drain は待たない。
        /// </summary>
        internal async UniTask EnsureInitialWorldAsync(CancellationToken ct)
        {
            try
            {
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stopCts.Token);
                await RequestSeasonAsync("Spring", 0, 4, linked.Token);
                _worldReadySucceeded = true;
                _worldReady.TrySetResult();
                // 距離 Tick は WorldReady より後。Focus 待ちに入るだけで、入力解禁は Player 側。
                // WorldReady の完了の継続から停止に再入しうるので、Start の直前に停止を見る（停止の後に loop を始めない）。
                if (!_stopped)
                {
                    _streamingDriver?.Start();
                }
            }
            catch (OperationCanceledException)
            {
                _worldReady.TrySetCanceled();
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Season branch ensure failed");
                _worldReady.TrySetException(ex);
                throw;
            }
        }

        /// <summary>
        /// 季節枝の排他入口。操作中の別 Season は拒否。同一 Season は no-op。
        /// 次 Season の Add は、旧い季節の個体の Remove が戻ってから（旧枝の部分木が全部終わってから）。
        /// </summary>
        internal async UniTask RequestSeasonAsync(string season, int originX, int originY, CancellationToken ct)
        {
            // 入口の順: Director の閉鎖 → セッション停止 → 旧枝の終了処理中 → 通常の同名判定。
            // 閉鎖は同名 no-op より先に見る。切替を一度も始めていない枝でも、閉鎖後の成功を返さない。
            ThrowIfDirectorClosed();
            if (_stopped)
            {
                throw new InvalidOperationException("Session 終了後の季節操作は拒否します。");
            }

            var seasonIdentity = SeasonCellNames.Season(season);
            if (!_branchClosing
                && string.Equals(_activeSeason, season, StringComparison.Ordinal)
                && _worldReadySucceeded)
            {
                return;
            }

            if (_branchBusy)
            {
                if (string.Equals(_inFlightSeason, season, StringComparison.Ordinal))
                {
                    return;
                }

                throw new InvalidOperationException("枝操作中の別 Season 要求は拒否します。");
            }

            _branchBusy = true;
            _inFlightSeason = season;
            // 受理された季節の個体。枝の確立が取消・失敗で抜けても、必ず外す対象として残す（Ready の後の取り下げは個体を終わらせない）。
            ISceneInstance? acceptedSeason = null;
            try
            {
                await TearDownActiveBranchAsync(ct);

                ThrowIfDirectorClosed();
                ThrowIfStopped(seasonIdentity);
                var seasonRequest = _sessionParent != null
                    ? _scenes.AddChild(_sessionParent, seasonIdentity, ct)
                    : _scenes.Add(seasonIdentity, ct);
                acceptedSeason = seasonRequest.Instance;
                var seasonInstance = await seasonRequest;
                // SceneBase は service の公開の間（Ready の直後を含む）だけ TryGetService で取れる。
                if (!seasonInstance.TryGetService<SceneBase>(out var seasonScene))
                {
                    throw new InvalidOperationException($"Add('{seasonIdentity}') の個体は Ready の直後に撤去が始まりました。");
                }

                AssertSingleAvailableSeason(seasonIdentity);

                var candidates = SeasonCandidateSelection.FromSeasonChildren(
                    seasonScene.SceneResource.Children,
                    _volumes);
                CreateBranchIssuers(seasonInstance, seasonScene.SceneResource, candidates);

                var originIdentity = SeasonCellNames.Cell(season, originX, originY);
                ThrowIfDirectorClosed();
                // 季節の Ready の後・源流の Add の前の停止は、源流を出さず driver も Start しない。
                ThrowIfStopped(originIdentity);
                await _scenes.AddChild(seasonInstance, originIdentity, ct);

                _activeSeasonInstance = seasonInstance;
                _activeSeason = season;
                if (!_stopped)
                {
                    _companionDriver?.Start();
                    // 切替後は既に WorldReady 済みなので距離 Tick を再開する。初回 Ensure は呼び出し側が Start する。
                    // companion の Start から停止へ同期に再入しうるので、距離の Start の直前にもう一度見る（停止の後に loop を始めない）。
                    if (_worldReadySucceeded && !_stopped)
                    {
                        _streamingDriver?.Start();
                    }
                }
            }
            catch (Exception) when (_scenes.Closed.IsCancellationRequested)
            {
                // 閉鎖は取消に変えない。閉鎖を観測した枝の切替は失敗で終える。
                _worldReady.TrySetException(new ObjectDisposedException(nameof(SceneDirector)));
                throw new ObjectDisposedException(nameof(SceneDirector), "季節の切替の間に Director が閉鎖されました。");
            }
            catch (Exception ex) when (_stopped || ct.IsCancellationRequested)
            {
                // 取消は待たずに抜ける。受理された季節は次の要求の TearDown がその Remove を待ってから発行する。
                // 枝の発行元は止める。停止が季節の Ready の通知から同期に再入した時は、停止の後に作った発行元が止まっていない。
                StopBranchIssuers();
                KeepAcceptedSeasonForRemoval(acceptedSeason, season);
                _worldReady.TrySetCanceled();
                throw new OperationCanceledException("Season branch canceled.", ex, ct);
            }
            catch
            {
                // 失敗した Add は FW が回収済み。受理された季節があれば、その部分木（源流を含む）を 1 回の Remove で外してから投げる。
                if (acceptedSeason != null)
                {
                    await RemoveSeasonOnFailureAsync(acceptedSeason, season);
                }

                throw;
            }
            finally
            {
                _inFlightSeason = null;
                _branchBusy = false;
            }
        }

        /// <summary>
        /// 新規 Add / 季節切替を同期的に拒否し、発行を止め、WorldReady を cancel する。drain はしない。
        /// </summary>
        /// <remarks>
        /// 停止の印は同期に立てる。距離の Tick の途中（Add の受理の通知の同期の購読者）からの再入でも、
        /// 同じ Tick の残りの Add は停止ゲートが内側へ渡さない。
        /// </remarks>
        internal void StopWorldOperations()
        {
            if (_stopped)
            {
                return;
            }

            _stopped = true;
            _stopCts.Cancel();
            _majorEventDriver?.Stop();
            _streamingDriver?.Stop();
            _companionDriver?.Stop();
            _worldReady.TrySetCanceled();
        }

        /// <inheritdoc />
        /// <remarks>
        /// driver を外すだけ。発行済みの await はしない。残留は FW のツリー Unload が所有する。
        /// </remarks>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopWorldOperations();
            _companionDriver?.Dispose();
            _companionDriver = null;
            _streamingDriver?.Dispose();
            _streamingDriver = null;
            _stopCts.Dispose();
        }

        private async UniTask TearDownActiveBranchAsync(CancellationToken ct)
        {
            if (_activeSeasonInstance == null)
            {
                return;
            }

            var old = _activeSeasonInstance;
            // 旧枝を終了処理中として保持する。待機を取り消して抜けても、同じ季節の再要求は no-op にせず、同じ個体の Remove を待ち直す。
            _branchClosing = true;
            // 発行元を止める。枝の中に残った要求と子孫は、季節の Remove が閉じる。
            StopBranchIssuers();

            // 待ちは呼び手の取消・セッション停止・Director の閉鎖のどれでも抜ける。閉鎖は失敗として扱う（下の ThrowIfDirectorClosed）。
            // SceneReleaseFailedException はそのまま上へ（切替は失敗。隔離された名前は Director の閉鎖まで残る）。
            using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _stopCts.Token, _scenes.Closed);
            try
            {
                await _scenes.Remove(old, waitCts.Token);
            }
            catch (ObjectDisposedException)
            {
                ThrowIfDirectorClosed();
                throw;
            }
            catch (OperationCanceledException) when (_scenes.Closed.IsCancellationRequested)
            {
                ThrowIfDirectorClosed();
                throw;
            }

            ThrowIfDirectorClosed();
            _activeSeasonInstance = null;
            _activeSeason = null;
            _branchClosing = false;
        }

        /// <summary>今の枝の発行元を止めて手放す。companion は Stop だけの再 Start ができない（CTS が残る）ので破棄して作り直す。</summary>
        private void StopBranchIssuers()
        {
            _majorEventDriver?.Stop();
            _majorEventDriver = null;
            _streamingDriver?.Dispose();
            _streamingDriver = null;
            _companionDriver?.Dispose();
            _companionDriver = null;
        }

        /// <summary>
        /// 取消で抜けた枝の季節を、次の要求の TearDown が外す対象として残す。
        /// 旧い季節を外し終える前の取消（受理が無い）なら、旧い季節がそのまま残っている。
        /// </summary>
        private void KeepAcceptedSeasonForRemoval(ISceneInstance? acceptedSeason, string season)
        {
            if (acceptedSeason == null || _activeSeasonInstance != null)
            {
                return;
            }

            _activeSeasonInstance = acceptedSeason;
            _activeSeason = season;
            _branchClosing = true;
        }

        /// <remarks>
        /// Remove が戻らずに抜けた時（解放の失敗、停止・閉鎖で待ちをやめた時）は、季節を外し終えていない物として残す。
        /// 次の要求の TearDown が同じ個体の Remove をもう一度 await する（同じ世代は同じ部分木の結果を返すので、
        /// 解放の失敗なら次の要求も失敗し、次の季節を発行しない）。
        /// </remarks>
        private async UniTask RemoveSeasonOnFailureAsync(ISceneInstance acceptedSeason, string season)
        {
            StopBranchIssuers();
            try
            {
                // 停止・閉鎖は呼び手の待ちだけを抜ける（撤去は止まらない）。
                using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(_stopCts.Token, _scenes.Closed);
                await _scenes.Remove(acceptedSeason, waitCts.Token);
            }
            catch (Exception ex)
            {
                _logger.ZLogWarning(ex, $"Failed season remove during ensure recovery");
                KeepAcceptedSeasonForRemoval(acceptedSeason, season);
            }
        }

        private void ThrowIfDirectorClosed()
        {
            if (_scenes.Closed.IsCancellationRequested)
            {
                throw new ObjectDisposedException(nameof(SceneDirector), "Director の閉鎖後の季節操作は拒否します。");
            }
        }

        private void ThrowIfStopped(string identity)
        {
            if (_stopped)
            {
                throw new InvalidOperationException($"発行停止後の Add は拒否します: '{identity}'。");
            }
        }

        private void CreateBranchIssuers(ISceneInstance season, SceneResource seasonResource, StreamingCandidateSet candidates)
        {
            StopBranchIssuers();
            _majorEventDriver = new MajorEventDriver(_scenes, season, seasonResource, _logger);
            // backend は枝ごとに作り、親（この枝の季節の個体）を差し替えない。停止ゲートは controller の停止の印だけを読む。
            var backend = new StopGatedBackend(this, new SceneDirectorStreamingBackend(_scenes, season));
            var streamingDriver = _streamingDriverFactory(backend, candidates);
            _streamingDriver = streamingDriver;
            // companion の driver は、この枝の季節の個体と距離の driver を固定して持つ（controller の可変な field を読まない）。
            _companionDriver = _companionDriverFactory(
                _scenes,
                season,
                () => streamingDriver.GetResidentCellIdentities());
        }

        private void AssertSingleAvailableSeason(string expectedIdentity)
        {
            for (var i = 0; i < SeasonIdentities.Length; i++)
            {
                var identity = SeasonIdentities[i];
                if (string.Equals(identity, expectedIdentity, StringComparison.Ordinal))
                {
                    continue;
                }

                var other = _scenes.Find(identity);
                if (other != null && other.IsAvailable)
                {
                    throw new InvalidOperationException(
                        $"Ready な Season が複数あります: '{identity}' と '{expectedIdentity}'。");
                }
            }
        }

        /// <summary>
        /// 距離の backend の停止ゲート。controller の停止の後の Add を内側へ渡さず、失敗したタスクで返す
        /// （Tick の同期の stack へ投げない。WorldStreamingController が観測する）。Remove と IsLoaded はそのまま通す。
        /// 要求も個体も数えない。
        /// </summary>
        private sealed class StopGatedBackend : ISceneStreamingBackend
        {
            private readonly SessionSeasonController _owner;
            private readonly ISceneStreamingBackend _inner;

            internal StopGatedBackend(SessionSeasonController owner, ISceneStreamingBackend inner)
            {
                _owner = owner;
                _inner = inner;
            }

            public UniTask RequestAdd(string cellId, int priority)
            {
                if (_owner._stopped)
                {
                    return UniTask.FromException(new InvalidOperationException($"発行停止後の距離 Add は拒否します: '{cellId}'。"));
                }

                return _inner.RequestAdd(cellId, priority);
            }

            public UniTask RequestRemove(string cellId) => _inner.RequestRemove(cellId);

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);
        }
    }
}
