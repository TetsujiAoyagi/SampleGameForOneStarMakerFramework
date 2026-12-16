#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using SampleGame.InGame.World;
using UnityEngine;
using ZLogger;

namespace SampleGame.InGame.Streaming
{
    /// <summary>
    /// 季節枝操作の直列化、active 枝、両 driver の生成破棄、発行済み操作の所有、失敗の伝播。
    /// Session 終了時は受付停止だけで drain しない。具象 SceneDirector は見ない。
    /// </summary>
    /// <remarks>
    /// 枝操作は 1 件だけ。操作中の別 Season は待たせず拒否する。同一 Season だけ no-op。
    /// 旧枝は、発行元を止めた後に捕捉した季節の個体を 1 回 Remove して手放す（SS-2: Remove は枝の中の受理済みの要求と子孫が
    /// 全部終わってから戻る）。台帳（registry・tracker・距離）は SS-3 まで残すが、撤去では待たない。
    /// Add 完了 ≠ Stable。WorldReady は源流 Cell の Stable 後、距離 Tick の Start より前に完了する。
    /// 距離の Add / Remove は枝ごとの <see cref="DistanceSceneOperations"/> だけに通し、旧台帳（registry・tracker）には積まない。
    /// Director の閉鎖は発行の前から観測し、閉鎖を観測した枝は切替に成功しない。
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

        private readonly ISceneController _sceneController;
        private readonly ISceneQuery _query;
        private readonly ISceneTerminalEvents _terminalEvents;
        private readonly ISceneVolumeQuery _volumes;
        private readonly IssuedSceneOperationRegistry _registry = new();
        private readonly SceneTerminalTracker _tracker;
        private readonly ITrackedSceneStreamingBackend _streamingBackend;
        private readonly IssuedSceneController _issuedScenes;
        // 季節と源流の Add の本体。await は Ready の個体で戻る（本番は IScenes.Add。Stable の polling を書かない）。
        private readonly Func<string, CancellationToken, UniTask<ISceneInstance>> _addReady;
        // 枝の撤去の本体（本番は IScenes.Remove）。部分木の受理済みの要求と子孫が全部終わってから戻る。
        private readonly Func<ISceneInstance, CancellationToken, UniTask<SceneEnd>> _removeBranch;
        private readonly CellCompanionSet _companionSet;
        private readonly Func<Vector3?> _focusProvider;
        private readonly Microsoft.Extensions.Logging.ILogger _logger;
        private readonly Func<ISceneStreamingBackend, StreamingCandidateSet, SessionWorldStreamingDriver> _streamingDriverFactory;
        private readonly Func<ISceneController, ISceneQuery, Func<IReadOnlyList<string>>, SessionCellCompanionLoadDriver> _companionDriverFactory;
        private readonly UniTaskCompletionSource _worldReady = new();
        private readonly CancellationTokenSource _stopCts = new();

        private SessionWorldStreamingDriver? _streamingDriver;
        // 今の枝の距離の要求と個体。枝を作るたびに作り直し、旧枝の終了処理が空になるまで待ってから手放す。
        private DistanceSceneOperations? _distance;
        // 旧枝の終了処理中（ドライバと距離の発行は止めたが、残件がまだ空でない）。待機を取り消して抜けた後も残る。
        private bool _branchClosing;
        private SessionCellCompanionLoadDriver? _companionDriver;
        private MajorEventDriver? _majorEventDriver;
        private SceneBase? _activeSeasonScene;
        // 今の季節の個体（adder が返した物。名前の文字列ではない）。撤去の対象で、待ちを取り消した後の再入も同じ個体を Remove する。
        private ISceneInstance? _activeSeasonInstance;
        private string? _activeSeason;
        private string? _inFlightSeason;
        private bool _branchBusy;
        private bool _stopped;
        private bool _disposed;
        private bool _worldReadySucceeded;

        /// <summary>
        /// 純な枝コントローラを構築する。購読は最初の Add/Unload より前（生成時）に始める。
        /// SceneDirector 具象は受け取らず、adapter / backend / query だけを見る。
        /// </summary>
        internal SessionSeasonController(
            ISceneController sceneController,
            ISceneQuery sceneQuery,
            ISceneVolumeQuery volumeQuery,
            ITrackedSceneStreamingBackend streamingBackend,
            ISceneTerminalEvents terminalEvents,
            CellCompanionSet companionSet,
            Func<Vector3?> focusProvider,
            Microsoft.Extensions.Logging.ILogger logger,
            Func<string, CancellationToken, UniTask<ISceneInstance>> addReady,
            Func<ISceneInstance, CancellationToken, UniTask<SceneEnd>> removeBranch,
            Func<ISceneStreamingBackend, StreamingCandidateSet, SessionWorldStreamingDriver>? streamingDriverFactory = null,
            Func<ISceneController, ISceneQuery, Func<IReadOnlyList<string>>, SessionCellCompanionLoadDriver>? companionDriverFactory = null)
        {
            _sceneController = sceneController ?? throw new ArgumentNullException(nameof(sceneController));
            _query = sceneQuery ?? throw new ArgumentNullException(nameof(sceneQuery));
            _terminalEvents = terminalEvents ?? throw new ArgumentNullException(nameof(terminalEvents));
            _volumes = volumeQuery ?? throw new ArgumentNullException(nameof(volumeQuery));
            _companionSet = companionSet;
            _focusProvider = focusProvider ?? throw new ArgumentNullException(nameof(focusProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            // 終端購読は Add より前。購読開始前のイベントは replay しない。
            _tracker = new SceneTerminalTracker(terminalEvents, _registry.CompleteInstance);
            _streamingBackend = streamingBackend ?? throw new ArgumentNullException(nameof(streamingBackend));
            _issuedScenes = new IssuedSceneController(this, sceneController);
            _addReady = addReady ?? throw new ArgumentNullException(nameof(addReady));
            _removeBranch = removeBranch ?? throw new ArgumentNullException(nameof(removeBranch));
            _streamingDriverFactory = streamingDriverFactory
                ?? ((backend, candidates) => new SessionWorldStreamingDriver(backend, candidates, _focusProvider, _logger));
            _companionDriverFactory = companionDriverFactory
                ?? ((controller, query, residents) =>
                    new SessionCellCompanionLoadDriver(controller, query, residents, _companionSet, _logger));
        }

        /// <summary>初期 Season / 源流 Cell が Stable し、距離 Tick 開始前の準備が終わったか。</summary>
        internal bool IsWorldReady => _worldReadySucceeded;

        /// <summary>距離 Tick が Start 済みか。初期化待ちには使わない。</summary>
        internal bool IsStreamingActive => _streamingDriver is { IsRunning: true };

        /// <summary>active 候補のうち Focus の XZ が体積に入る identity。HUD はこれを使う。</summary>
        internal string? CurrentCellIdentity => _streamingDriver?.CurrentCellIdentity;

        internal IReadOnlyList<string> GetResidentCellIdentities()
            => _streamingDriver?.GetResidentCellIdentities() ?? EmptyIdentities;

        internal IReadOnlyList<string> GetLoadedCompanionIdentities()
            => _companionDriver?.GetLoadedCompanionIdentities() ?? EmptyIdentities;

        /// <summary>active な Season 枝の major Event を要求する。受理と状態は枝の <see cref="MajorEventDriver"/> が持つ。</summary>
        internal MajorEventRequestResult RequestMajorEvent(string eventIdentity)
        {
            if (_majorEventDriver == null)
            {
                _logger.ZLogWarning($"Major event request rejected without a season branch: '{eventIdentity}'");
                return MajorEventRequestResult.Rejected;
            }

            return _majorEventDriver.Request(eventIdentity, _branchBusy);
        }

        /// <summary>テストが発行済み所有を観測する口。本番の子シーンは見ない。</summary>
        internal IssuedSceneOperationRegistry Registry => _registry;

        /// <summary>テストが観測個体の表を読む口。</summary>
        internal SceneTerminalTracker Tracker => _tracker;

        /// <summary>テストが今の枝（終了処理中の旧枝を含む）の距離の残件を読む口。</summary>
        internal DistanceSceneOperations? Distance => _distance;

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
        /// 失敗した Add の FW 回収と例外は待つ。枝全体の issued drain は待たない。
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
                _streamingDriver?.Start();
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
        /// 次 Season の Add は、旧枝の発行済み操作と捕捉個体の終端が揃ってから。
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
            SceneBase? capturedSeason = null;
            SceneBase? capturedOrigin = null;
            try
            {
                await TearDownActiveBranchAsync(ct);

                ThrowIfDirectorClosed();
                ISceneInstance seasonInstance;
                (seasonInstance, capturedSeason) = await AddAndCaptureStableAsync(seasonIdentity, ct);
                AssertSingleStableSeason(seasonIdentity);
                // Lighting は親 Add が載せる NecessaryAlways。Game 側で観測個体として登録する。
                RegisterNecessaryAlwaysChildren(capturedSeason);

                var candidates = SeasonCandidateSelection.FromSeasonChildren(
                    capturedSeason.SceneResource.Children,
                    _volumes);
                CreateDrivers(capturedSeason, candidates);

                var originIdentity = SeasonCellNames.Cell(season, originX, originY);
                ThrowIfDirectorClosed();
                (_, capturedOrigin) = await AddAndCaptureStableAsync(originIdentity, ct);

                _companionDriver?.Start();
                _activeSeasonScene = capturedSeason;
                _activeSeasonInstance = seasonInstance;
                _activeSeason = season;
                // 切替後は既に WorldReady 済みなので距離 Tick を再開する。初回 Ensure は呼び出し側が Start する。
                if (_worldReadySucceeded)
                {
                    _streamingDriver?.Start();
                }
            }
            catch (Exception) when (_streamingBackend.Closed.IsCancellationRequested)
            {
                // 閉鎖は取消に変えない。閉鎖を観測した枝の切替は失敗で終える。
                _worldReady.TrySetException(new ObjectDisposedException(nameof(SceneDirector)));
                throw new ObjectDisposedException(nameof(SceneDirector), "季節の切替の間に Director が閉鎖されました。");
            }
            catch (Exception ex) when (_stopped || ct.IsCancellationRequested)
            {
                _worldReady.TrySetCanceled();
                throw new OperationCanceledException("Season branch canceled.", ex, ct);
            }
            catch
            {
                // 失敗した Add は FW が回収済み。ここでは捕捉できた Season / 源流だけを手放す。
                if (!_stopped)
                {
                    await ReleaseCapturedOnFailureAsync(capturedSeason, capturedOrigin, ct);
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
            _distance?.Stop();
            _companionDriver?.Stop();
            _registry.StopNewIssues();
            _worldReady.TrySetCanceled();
        }

        /// <inheritdoc />
        /// <remarks>
        /// driver と購読を外すだけ。発行済みの await はしない。残留は FW のツリー Unload が所有する。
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
            _distance?.Dispose();
            _distance = null;
            _tracker.Dispose();
            _registry.Dispose();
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
            // 発行元を止める（今と同じ）。枝の中に残った要求と子孫は、季節の Remove が閉じる。
            _majorEventDriver?.Stop();
            _majorEventDriver = null;
            // companion は Stop だけの再 Start ができない（CTS が残る）ので破棄して作り直す。
            _streamingDriver?.Dispose();
            _streamingDriver = null;
            _distance?.Stop();
            _companionDriver?.Dispose();
            _companionDriver = null;

            // 待ちは呼び手の取消・セッション停止・Director の閉鎖のどれでも抜ける。閉鎖は失敗として扱う（下の ThrowIfDirectorClosed）。
            // SceneReleaseFailedException はそのまま上へ（切替は失敗。隔離された名前は Director の閉鎖まで残る）。
            using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _stopCts.Token, _streamingBackend.Closed);
            try
            {
                await _removeBranch(old, waitCts.Token);
            }
            catch (ObjectDisposedException)
            {
                ThrowIfDirectorClosed();
                throw;
            }
            catch (OperationCanceledException) when (_streamingBackend.Closed.IsCancellationRequested)
            {
                ThrowIfDirectorClosed();
                throw;
            }

            ThrowIfDirectorClosed();
            _distance?.Dispose();
            _distance = null;
            _activeSeasonScene = null;
            _activeSeasonInstance = null;
            _activeSeason = null;
            _branchClosing = false;
        }

        private void ThrowIfDirectorClosed()
        {
            if (_streamingBackend.Closed.IsCancellationRequested || (_distance != null && _distance.HasObservedClose))
            {
                throw new ObjectDisposedException(nameof(SceneDirector), "Director の閉鎖後の季節操作は拒否します。");
            }
        }

        /// <summary>
        /// 新しい入口（<see cref="IScenes.Add"/>）で Ready の個体を返す <see cref="_addReady"/> を作る。
        /// await は個体の Ready で戻るので、Stable の polling と、名前で個体を引き直す照合が要らない。
        /// </summary>
        internal static Func<string, CancellationToken, UniTask<ISceneInstance>> ReadyAdder(IScenes scenes)
        {
            if (scenes == null)
            {
                throw new ArgumentNullException(nameof(scenes));
            }

            return (identity, ct) => scenes.Add(identity, ct).AsUniTask();
        }

        /// <summary>新しい入口（<see cref="IScenes.Remove(ISceneInstance, CancellationToken)"/>）で枝を撤去する <see cref="_removeBranch"/> を作る。</summary>
        internal static Func<ISceneInstance, CancellationToken, UniTask<SceneEnd>> BranchRemover(IScenes scenes)
        {
            if (scenes == null)
            {
                throw new ArgumentNullException(nameof(scenes));
            }

            return (instance, ct) => scenes.Remove(instance, ct).AsUniTask();
        }

        private async UniTask<(ISceneInstance Instance, SceneBase Scene)> AddAndCaptureStableAsync(string identity, CancellationToken ct)
        {
            // 発行の記録（停止後の拒否と、枝の終了処理の待ち）は今と同じく Add の前に取る。
            ThrowIfCannotIssueAdd(identity);
            if (!_registry.TryRegisterAdd(identity, out var opId))
            {
                throw new InvalidOperationException($"発行停止後の AddScene は拒否します: '{identity}'。");
            }

            ISceneInstance instance;
            SceneBase captured;
            try
            {
                // await は Ready の個体で戻る（Add の戻りの後に Stable を待つ polling は要らない）。
                // SceneBase は service の公開の間（Ready の直後を含む）だけ TryGetService で取れる。
                instance = await _addReady(identity, ct);
                if (!instance.TryGetService<SceneBase>(out captured))
                {
                    throw new InvalidOperationException($"Add('{identity}') の個体は Ready の直後に撤去が始まりました。");
                }

                _registry.RememberAddOp(identity, opId);
            }
            catch
            {
                _registry.CompleteOp(opId);
                throw;
            }

            var gen = _tracker.RegisterObservedInstance(captured);
            _registry.BindInstance(opId, gen);
            _registry.BindIncompleteForIdentity(identity, gen);
            BindCapturedInstance(identity, captured);
            return (instance, captured);
        }

        private async UniTask UnloadCapturedAsync(SceneBase captured, CancellationToken ct)
        {
            var identity = captured.SceneResource.Identity;
            // Game の登録履歴に未終端個体も未完了 Add も無ければ no-op。FW 辞書は覗かない。
            if (!_tracker.HasLiveInstance(identity) && !_registry.HasIncompleteAdd(identity))
            {
                return;
            }

            // 親の要求自体も Director の閉鎖で待ちを抜ける（閉鎖の失敗は呼び手が判定する）。元の要求は内部で最後まで観測される。
            await _issuedScenes.UnloadScene(identity).AttachExternalCancellation(_streamingBackend.Closed);
            // UnloadScene はロード中だと pending して即 return する。寿命終端はイベントで待つ。
            await _tracker.WaitForInstance(captured, ct);
        }

        private async UniTask ReleaseCapturedOnFailureAsync(
            SceneBase? capturedSeason,
            SceneBase? capturedOrigin,
            CancellationToken ct)
        {
            if (capturedOrigin != null && _tracker.HasLiveInstance(capturedOrigin.SceneResource.Identity))
            {
                try
                {
                    await UnloadCapturedAsync(capturedOrigin, ct);
                }
                catch (Exception ex)
                {
                    _logger.ZLogWarning(ex, $"Failed origin unload during ensure recovery");
                }
            }

            if (capturedSeason != null && _tracker.HasLiveInstance(capturedSeason.SceneResource.Identity))
            {
                try
                {
                    await UnloadCapturedAsync(capturedSeason, ct);
                }
                catch (Exception ex)
                {
                    _logger.ZLogWarning(ex, $"Failed season unload during ensure recovery");
                }
            }
        }

        private void RegisterNecessaryAlwaysChildren(SceneBase seasonScene)
        {
            var children = seasonScene.SceneResource.Children;
            for (var i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child.LoadType != LoadType.NecessaryAlways || !_query.IsSceneStable(child.Identity))
                {
                    continue;
                }

                var instance = _query.GetLoadedScene(child.Identity);
                if (instance == null)
                {
                    continue;
                }

                BindCapturedInstance(child.Identity, instance);
            }
        }

        private void BindCapturedInstance(string identity, SceneBase instance)
        {
            var gen = _tracker.RegisterObservedInstance(instance);
            _registry.BindLatestAdd(identity, gen);
            _registry.BindIncompleteForIdentity(identity, gen);
        }

        private void TryCaptureAndBind(string identity, int opId)
        {
            var captured = _query.GetLoadedScene(identity);
            if (captured == null)
            {
                return;
            }

            var gen = _tracker.RegisterObservedInstance(captured);
            _registry.BindInstance(opId, gen);
            _registry.BindIncompleteForIdentity(identity, gen);
        }

        /// <summary>
        /// major Event の Add。親が Stable なら個体は Add の最初の await より前に辞書に入るので、<b>await より前に</b>観測登録する。
        /// <see cref="IssuedSceneController.AddScene"/> の await 後の bind では、await 中に終端した個体の op が切替の待ちを塞ぎうる
        /// （既存の経路は変えない）。token は渡さない。Session の停止で残った Event は Framework の親子の unload が回収する。
        /// </summary>
        private (SceneBase? Captured, UniTask Add) IssueMajorEventAdd(string identity)
        {
            if (_stopped || !_registry.TryRegisterAdd(identity, out var opId))
            {
                return (null, UniTask.FromException(new InvalidOperationException($"発行停止後の major Event の Add は拒否します: '{identity}'。")));
            }

            var add = _sceneController.AddScene(identity, afterOnLoadedTask: null, CancellationToken.None);
            var captured = _query.GetLoadedScene(identity);
            if (captured != null)
            {
                var gen = _tracker.RegisterObservedInstance(captured);
                _registry.BindInstance(opId, gen);
                _registry.BindIncompleteForIdentity(identity, gen);
            }

            return (captured, CompleteMajorEventAddAsync(identity, opId, add, bound: captured != null));
        }

        private async UniTask CompleteMajorEventAddAsync(string identity, int opId, UniTask add, bool bound)
        {
            try
            {
                await add;
                _registry.RememberAddOp(identity, opId);
                if (!bound)
                {
                    TryCaptureAndBind(identity, opId);
                }
            }
            catch
            {
                _registry.CompleteOp(opId);
                throw;
            }
        }

        private static void AttachMajorEventCompletion(SceneBase scene, Action onCompleted)
            => (scene as SeasonMajorEventScene)?.SetCompletionHandler(onCompleted);

        private void CreateDrivers(SceneBase season, StreamingCandidateSet candidates)
        {
            _streamingDriver?.Dispose();
            _companionDriver?.Dispose();
            _majorEventDriver?.Stop();
            _majorEventDriver = new MajorEventDriver(
                season,
                _query,
                _terminalEvents,
                IssueMajorEventAdd,
                identity => _issuedScenes.UnloadScene(identity),
                AttachMajorEventCompletion,
                _logger);
            _distance?.Dispose();
            _distance = new DistanceSceneOperations(_streamingBackend);
            _streamingDriver = _streamingDriverFactory(_distance, candidates);
            _companionDriver = _companionDriverFactory(
                _issuedScenes,
                _query,
                () => _streamingDriver?.GetResidentCellIdentities() ?? EmptyIdentities);
        }

        private void AssertSingleStableSeason(string expectedIdentity)
        {
            for (var i = 0; i < SeasonIdentities.Length; i++)
            {
                var identity = SeasonIdentities[i];
                if (string.Equals(identity, expectedIdentity, StringComparison.Ordinal))
                {
                    continue;
                }

                if (_query.IsSceneStable(identity))
                {
                    throw new InvalidOperationException(
                        $"Stable な Season が複数あります: '{identity}' と '{expectedIdentity}'。");
                }
            }
        }

        private void ThrowIfCannotIssueAdd(string identity)
        {
            if (_stopped)
            {
                throw new InvalidOperationException($"発行停止後の Add は拒否します: '{identity}'。");
            }
        }

        /// <summary>
        /// Ensure / companion 向け decorator。登録してから Add/Unload する。
        /// 既に発行した Add に属する回収 Unload は Stop 後も許可する。
        /// </summary>
        private sealed class IssuedSceneController : ISceneController
        {
            private readonly SessionSeasonController _owner;
            private readonly ISceneController _inner;

            internal IssuedSceneController(SessionSeasonController owner, ISceneController inner)
            {
                _owner = owner;
                _inner = inner;
            }

            public async UniTask AddScene(
                string sceneIdentify,
                Func<UniTask>? afterOnLoadedTask,
                CancellationToken ct,
                SceneContext? context = null,
                IProgress<SceneLoadProgress>? progress = null,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
                IReadOnlyDictionary<string, string>? telemetryTags = null,
                int priority = 100,
                OneStarMaker.Foundation.Telemetry.TelemetryLevel telemetryLevel = OneStarMaker.Foundation.Telemetry.TelemetryLevel.Summary)
            {
                _owner.ThrowIfCannotIssueAdd(sceneIdentify);
                if (!_owner._registry.TryRegisterAdd(sceneIdentify, out var opId))
                {
                    throw new InvalidOperationException($"発行停止後の AddScene は拒否します: '{sceneIdentify}'。");
                }

                try
                {
                    await _inner.AddScene(
                        sceneIdentify,
                        afterOnLoadedTask,
                        ct,
                        context,
                        progress,
                        loadingDisplay,
                        telemetryTags,
                        priority,
                        telemetryLevel);
                    _owner._registry.RememberAddOp(sceneIdentify, opId);
                    _owner.TryCaptureAndBind(sceneIdentify, opId);
                }
                catch
                {
                    _owner._registry.CompleteOp(opId);
                    throw;
                }
            }

            public async UniTask UnloadScene(
                string sceneIdentify,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
                IReadOnlyDictionary<string, string>? telemetryTags = null,
                OneStarMaker.Foundation.Telemetry.TelemetryLevel telemetryLevel = OneStarMaker.Foundation.Telemetry.TelemetryLevel.Summary)
            {
                if (!_owner._registry.TryRegisterUnload(sceneIdentify, out var opId))
                {
                    throw new InvalidOperationException($"発行停止後の UnloadScene は拒否します: '{sceneIdentify}'。");
                }

                if (_owner._tracker.TryGetLiveGeneration(sceneIdentify, out var gen))
                {
                    _owner._registry.BindInstance(opId, gen);
                }

                await _inner.UnloadScene(sceneIdentify, loadingDisplay, telemetryTags, telemetryLevel);
            }

            public UniTask SwitchScene(
                string? fromSceneIdentify,
                string toSceneIdentify,
                CancellationToken ct,
                SceneContext? context = null,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
                IReadOnlyDictionary<string, string>? telemetryTags = null)
                => _inner.SwitchScene(fromSceneIdentify, toSceneIdentify, ct, context, loadingDisplay, telemetryTags);

            public UniTask GoBack(
                CancellationToken ct,
                SceneContext? context = null,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
                IReadOnlyDictionary<string, string>? telemetryTags = null)
                => _inner.GoBack(ct, context, loadingDisplay, telemetryTags);

            public void ClearHistory() => _inner.ClearHistory();
        }
    }
}
