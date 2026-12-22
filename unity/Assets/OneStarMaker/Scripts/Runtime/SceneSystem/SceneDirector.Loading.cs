#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Loading ───
    // 旧い入口の AddScene（要求の戻り方の写し）、世代の生成の手順（RunGeneration）、LoadSceneBase、LoadUnityScene、
    // IncrementalLoadAsync、PerformUnitySceneLoad
    //
    // 生成の実行者は世代である。新しい世代の手順（祖先・対象・NecessaryAlways / IncrementalAlways の子の PreLoad から Ready まで）は、
    // 受理の時に Director が世代ごとに起動する flow で行い、要求はその結果を待つだけにする。
    // 取消の source は NecessaryAlways の群（SceneGroup）が持ち、要求の token は需要を外すだけである。群の取消は需要が 0 になった時か
    // 撤去の印が締切の前に立った時に Director が決める。締切は群の根の Unity ロードの開始で、誰の手順が始めたかに依らない。

    public partial class SceneDirector
    {
        /// <summary>
        /// シーンを追加する。必要に応じて親シーンも再帰的にロードする。
        /// キャンセルは、対象の群の締切（その Unity Scene ロードの開始）までは要求の取り下げとして効く。
        /// 締切の後の取消は無視され、Add は個体の結果に従う（ポイント・オブ・ノーリターン）。
        /// </summary>
        /// <param name="sceneIdentify">シーンの一意識別子。</param>
        /// <param name="afterOnLoadedTask">ロード後に追加実行するタスク。</param>
        /// <param name="ct">キャンセルトークン（対象の群の締切まで有効）。</param>
        /// <param name="context">遷移先シーンに渡す型付きコンテキスト（Shared Context）。</param>
        /// <param name="progress">進捗通知。IsCancelable で窓の状態を確認可能。</param>
        /// <param name="loadingDisplay">ローディング表示モード。</param>
        /// <param name="telemetryTags">テレメトリスパンに付与する追加タグ。</param>
        /// <param name="priority">Unity Scene ロードの優先度。同一 identity で in-flight に合流した後発呼び出しの priority は無視される（I-5 と同じ意味論）。</param>
        /// <param name="telemetryLevel">AddScene スパンのテレメトリ出力レベル。</param>
        /// <remarks>新しいコードは <see cref="IScenes.Add"/> を使う。この入口は同じ個体の上の互換である。</remarks>
        public UniTask AddScene(
            string sceneIdentify,
            Func<UniTask>? afterOnLoadedTask,
            CancellationToken ct,
            SceneContext? context = null,
            IProgress<SceneLoadProgress>? progress = null,
            LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
            IReadOnlyDictionary<string, string>? telemetryTags = null,
            int priority = 100,
            TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
            => AddSceneRequest(
                sceneIdentify,
                afterOnLoadedTask,
                ct,
                context,
                progress,
                loadingDisplay,
                telemetryTags,
                priority,
                telemetryLevel,
                target: null);

        /// <summary>
        /// 通常の AddScene と追跡付きの BeginAdd が共有する旧い入口。同じ個体の規則（世代の手順）の上で、要求の戻り方だけを今と同じに写す。
        /// 戻る時点は今と同じ（Ready の後の afterOnLoadedTask・Hide・保留の撤去の Ended の後）。
        /// target は要求を返す段階で、この要求が作用した登録済みの個体（未成立なら null）で必ず完了させる。
        /// </summary>
        private async UniTask AddSceneRequest(
            string sceneIdentify,
            Func<UniTask>? afterOnLoadedTask,
            CancellationToken ct,
            SceneContext? context,
            IProgress<SceneLoadProgress>? progress,
            LoadingDisplayType loadingDisplay,
            IReadOnlyDictionary<string, string>? telemetryTags,
            int priority,
            TelemetryLevel telemetryLevel,
            UniTaskCompletionSource<ISceneLifetime?>? target)
        {
            SceneInstance? acted = null;
            try
            {
                ThrowIfClosed();

                var latest = FindLatest(sceneIdentify);
                var joinable = latest != null && !latest.IsClosing && latest.ReleaseFailure == null ? latest : null;

                // 進行中の Add が無く、個体が既に Active なら、今と同じく待たずに戻る（AlreadyActive）。
                if (joinable != null
                    && (_kernelWiring != null
                        ? _kernelWiring.IsAlreadyActive(joinable)
                        : _currentScenes.TryGetValue(sceneIdentify, out var activePair)
                          && ReferenceEquals(activePair.Lifetime, joinable)
                          && activePair.SceneBase.Lifecycle.IsActive
                          && !HasUnsettledRequest(joinable)
                          && !(joinable.LegacyCompletion is { } legacyCompletion && legacyCompletion.Task.Status == UniTaskStatus.Pending)))
                {
                    acted = joinable;
                    var skipMemory = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
                    var skipSpan = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneLoad, null);
                    var (skipMetadata, skipPayload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                        skipMemory,
                        skipMemory,
                        targetIdentity: sceneIdentify, stage: SceneLoadOutcome.AlreadyActive.ToString());
                    skipPayload = skipPayload.WithInstanceSequence(joinable.Sequence);
                    AppTelemetry.FinishSpan(skipSpan, skipMetadata, true, TelemetryLevel.Verbose, null, skipPayload);
                    return;
                }

                if (joinable != null)
                {
                    // 合流者: 個体の結果に従う。表示は出さず、条件（priority・context など）は先発の物を使う。
                    var startTicks = DateTime.UtcNow.Ticks;
                    var timer = System.Diagnostics.Stopwatch.StartNew();
                    var joinedSuccess = false;
                    try
                    {
                        var joined = Admit(sceneIdentify, null, legacy: true, ct, new BuildOptions());
                        acted = joined.InstanceCore;
                        // 合流者の afterOnLoadedTask は今と同じく走らせない（先発の後処理だけが走る）。
                        joinedSuccess = await CompleteLegacyAdd(joined, afterOnLoadedTask: null, creator: false, progress: null);
                    }
                    finally
                    {
                        SceneTelemetry.Write(Foundation.Core.TelemetryStartType.SceneLoad, sceneIdentify, SceneLoadOutcome.Joined.ToString(),
                            timer.Elapsed.TotalMilliseconds, startTicks, DateTime.UtcNow.Ticks, joinedSuccess, telemetryLevel, acted?.Sequence ?? 0);
                    }

                    return;
                }

                // 先発: 今と同じく、span は同期に始め、表示（Show）・後処理・Hide の後に終える。
                // 表示の失敗は span を終えずに伝え、Hide が投げれば span を終えない。telemetry の例外は呼び手へ伝える。
                var span = AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneLoad, null);
                var memBefore = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
                var success = false;
                var stage = SceneLoadOutcome.Failed;
                var showedLoading = loadingDisplay != LoadingDisplayType.None;

                // 表示の間に来た合流者も同じ世代へ合流させるため、受理を先に行い、生成の手順は表示が済むまで始めない。
                var showGate = showedLoading ? new UniTaskCompletionSource<Exception?>() : null;
                ThrowIfClosed();
                var request = Admit(sceneIdentify, null, legacy: true, ct, new BuildOptions
                {
                    Context = context,
                    Progress = progress,
                    Priority = priority,
                    TelemetryLevel = telemetryLevel,
                    LegacyOwnsTelemetry = true,
                    BeforeBody = showGate?.Task,
                });
                acted = request.InstanceCore;
                var creator = _kernelWiring != null ? _kernelWiring.IsCreator(request) : request.InstanceCore != null && request.InstanceCore.Build != null && !HasOtherRequestBefore(request);
                if (creator)
                {
                    request.InstanceCore!.LegacyCreator = request;
                }

                if (showGate != null)
                {
                    try
                    {
                        await _loadingDisplay.Show(loadingDisplay, ct);
                        showGate.TrySetResult(null);
                    }
                    catch (Exception showFailure)
                    {
                        // 呼び手の取消で表示が止まった時は、先発の需要の取り下げ（受理の時の登録が取り下げ済み）であって世代の失敗ではない。
                        // 合流者の需要が残れば世代は続き、残らなければ取り下げで閉じた世代を手順が終える。先発は今と同じく OCE を投げる。
                        // それ以外の表示の失敗は、世代をその例外で終え、合流者は同じ例外を受ける。先発は手順の決着の後に同じ例外を投げる（記録しない）。
                        var withdrawnByCaller = showFailure is OperationCanceledException && ct.IsCancellationRequested;
                        showGate.TrySetResult(withdrawnByCaller ? null : showFailure);
                        if (request.InstanceCore != null && (!withdrawnByCaller || request.InstanceCore.IsClosing))
                        {
                            await AwaitSettledGeneration(request.InstanceCore);
                        }

                        // Show を始めたら、Show の成否に依らず Hide を 1 回試みる（Hide は Show が呼ばれていなければ何もしない契約）。
                        // Hide も投げたら Show の元の例外を隠さず、Hide の例外は 1 回ログする。
                        await TryHideAfterBodyFailure();
                        throw;
                    }
                }

                var bodyCompleted = false;
                var hideThrew = false;
                try
                {
                    // 表示の印は Hide を呼ぶ前に下ろす。Hide が投げても finally で呼び直さない（Hide は 1 回だけ試みる）。
                    // 本体が成功して Hide だけが投げた時は、今と同じく Hide の例外を投げ、span を終えない。
                    var completed = await CompleteLegacyAdd(request, afterOnLoadedTask, creator, progress, async () =>
                    {
                        if (!showedLoading)
                        {
                            return;
                        }

                        showedLoading = false;
                        try
                        {
                            await _loadingDisplay.Hide(CancellationToken.None);
                        }
                        catch
                        {
                            hideThrew = true;
                            throw;
                        }
                    });
                    success = completed;
                    stage = completed ? SceneLoadOutcome.Completed : SceneLoadOutcome.Canceled;
                    bodyCompleted = true;
                }
                catch (OperationCanceledException) when (!_closed)
                {
                    stage = SceneLoadOutcome.Canceled;
                    throw;
                }
                finally
                {
                    var hideFailed = false;
                    if (showedLoading)
                    {
                        showedLoading = false;
                        if (bodyCompleted)
                        {
                            await _loadingDisplay.Hide(CancellationToken.None);
                        }
                        else
                        {
                            // 本体（生成・後処理）が投げた。本体の元の例外を隠さず、Hide の例外は 1 回ログして span を終えない。
                            hideFailed = !await TryHideAfterBodyFailure();
                        }
                    }

                    if (!hideFailed && !hideThrew)
                    {
                        FinishLoadSpan(span, memBefore, sceneIdentify, stage, success, telemetryLevel, acted?.Sequence ?? 0);
                    }
                }
            }
            finally
            {
                target?.TrySetResult(acted is { IsRegistered: true } ? acted : null);
            }
        }

        /// <summary>
        /// 旧い入口の本体（Show・撤去・生成）が投げた後の Hide。Hide の例外は投げずに 1 回ログする（本体の元の例外を隠さない）。
        /// </summary>
        /// <returns>Hide が成功したか。</returns>
        private async UniTask<bool> TryHideAfterBodyFailure()
        {
            try
            {
                await _loadingDisplay.Hide(CancellationToken.None);
                return true;
            }
            catch (Exception hideFailure)
            {
                Debug.LogException(hideFailure);
                return false;
            }
        }

        /// <summary>
        /// 旧い入口の要求の結果を今の戻り方へ写す。Ready なら後処理（afterOnLoadedTask・Hide・保留の撤去の Ended）を行って戻る。
        /// 呼び手の取消は OperationCanceledException、窓の中の Unload・親の撤去で Ready に達しなかったロードは正常に戻り、
        /// 生成の失敗は元の例外を投げる。戻る時点は今と同じく、掃除・回収・生成の手順が終わった後である。
        /// </summary>
        /// <returns>個体が Ready に達して後処理まで済んだか（合流者の telemetry の成否）。</returns>
        private async UniTask<bool> CompleteLegacyAdd(
            SceneRequest request,
            Func<UniTask>? afterOnLoadedTask,
            bool creator,
            IProgress<SceneLoadProgress>? progress,
            Func<UniTask>? hide = null)
        {
            var outcome = await request.Outcome;
            var instance = request.InstanceCore;
            switch (outcome.Status)
            {
                case SceneRequestStatus.Ready:
                    break;
                case SceneRequestStatus.Withdrawn:
                    // 個体が取り消されるなら、今と同じく掃除の後に OCE を返す。他の需要で続くなら待たない。
                    if (instance != null && instance.IsClosing)
                    {
                        await AwaitSettledGeneration(instance);
                    }

                    throw new OperationCanceledException(request.Token);
                case SceneRequestStatus.Rejected:
                    if (outcome.Rejection == SceneRejectReason.ReleaseFailed && outcome.CleanupFailure != null)
                    {
                        ExceptionDispatchInfo.Capture(outcome.CleanupFailure).Throw();
                    }

                    if (outcome.Rejection is SceneRejectReason.ParentLeaving or SceneRejectReason.ParentEnded)
                    {
                        // 閉じ始めた祖先の下への名前だけの Add（T13 と同じ型。世代は作っていない）。
                        throw new InvalidOperationException($"The parent of '{request.Identity}' is leaving.");
                    }

                    throw new ObjectDisposedException(nameof(SceneDirector));
                default:
                    if (instance != null)
                    {
                        await AwaitSettledGeneration(instance);
                    }

                    ThrowLegacyNotReady(instance, outcome);
                    return false;
            }

            var ready = instance!;

            // 旧い要求の後処理は、Ready の公開で選んだ 1 つの旧い要求（担い手）が行う。他の旧い要求は担い手の後処理の完了を待ち、
            // その例外を共有する（今の合流者が先発の完了を共有するのと同じ戻る時点）。先発が新しい入口でも、先発の取消で
            // 担い手が抜けても、旧い要求が残れば後処理は 1 回走る。
            if (ready.LegacyDriver != null && !ReferenceEquals(ready.LegacyDriver, request))
            {
                if (ready.LegacyCompletion is { } shared)
                {
                    await shared.Task;
                }

                // 担い手が祖先の取消の失敗で後処理へ進まずに戻った時は、同じく完了として数えない。
                return !HasAncestorFailedBeforeReady(ready);
            }

            bool postProcessed;
            try
            {
                postProcessed = await RunLegacyPostProcess(request, ready, afterOnLoadedTask, creator, progress, hide);
            }
            catch (Exception ex)
            {
                if (ready.LegacyCompletion is { } failed && failed.TrySetException(ex))
                {
                    ObserveInFlightException(failed.Task);
                }

                throw;
            }

            ready.LegacyCompletion?.TrySetResult();
            return postProcessed;
        }

        /// <summary>祖先のどれかが、Ready に達せず失敗で終わったか。</summary>
        private static bool HasAncestorFailedBeforeReady(SceneInstance ready)
        {
            for (var ancestor = ready.ParentCore; ancestor != null; ancestor = ancestor.ParentCore)
            {
                if (!ancestor.HasReachedReady && (ready.LegacyFailure ?? ancestor.Failure) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 旧い要求の担い手の後処理（今の先発の後処理と同じ順）。
        /// </summary>
        /// <returns>後処理まで進んだか。祖先が OperationCanceledException の失敗で Ready に達しなかった時は、回収の後に後処理へ進まず false を返す。</returns>
        private async UniTask<bool> RunLegacyPostProcess(
            SceneRequest request,
            SceneInstance ready,
            Func<UniTask>? afterOnLoadedTask,
            bool creator,
            IProgress<SceneLoadProgress>? progress,
            Func<UniTask>? hide)
        {
            // 今と同じく、祖先の Unity ロードの完了（祖先の Ready）まで待つ（NecessaryAlways の子を名前で出した時）。
            for (var ancestor = ready.ParentCore; ancestor != null; ancestor = ancestor.ParentCore)
            {
                if (!ancestor.HasReachedReady && !ancestor.IsEnded)
                {
                    await ancestor.WhenReady;
                }

                // 祖先が生成の失敗で Ready に達しなかった。今の旧い Add と同じく、回収の後にその失敗を投げる（後処理へ進まない）。
                // 失敗が OperationCanceledException なら（呼び手の取消でも群の取消でもない hook 自身の取消）、今の旧い Add と同じく
                // 投げずに戻る。afterOnLoadedTask・Hide へは進まない（Hide は呼び手の finally が行う）。
                if (!ancestor.HasReachedReady && (ready.LegacyFailure ?? ancestor.Failure) is { } ancestorFailure)
                {
                    await AwaitSettledGeneration(ancestor);
                    await AwaitSettledGeneration(ready);
                    ThrowIfClosed();
                    if (ancestorFailure is OperationCanceledException)
                    {
                        return false;
                    }

                    ExceptionDispatchInfo.Capture(ancestorFailure).Throw();
                }
            }

            ThrowIfClosed();

            // 保留で撤去を決めた個体は、撤去の開始の後に後処理を走らせる（撤去は Ready の公開の順の 6 で始まる）。
            if (ready.IsClosing && ready.ReadyRemoval == null && !ready.IsEnded)
            {
                await UniTask.Yield();
            }

            if (afterOnLoadedTask != null)
            {
                ThrowIfClosed();
                await afterOnLoadedTask();
            }

            if (creator)
            {
                progress?.Report(new SceneLoadProgress(SceneLoadPhase.Completed, false, request.Identity));
            }

            if (hide != null)
            {
                await hide();
            }

            ThrowIfClosed();

            // Ready の後に Director が始めた撤去（保留の消費・回収の予約）は、その Ended まで待ってから戻る。
            if (ready.ReadyRemoval is { } removal)
            {
                await removal;

                // 撤去の部分木で実体の解放が失敗した。今の旧い Add と同じく、元の解放の例外で失敗する。
                if (ready.IsEnded && FirstSubtreeFailure(ready) is { } removalFailure)
                {
                    ExceptionDispatchInfo.Capture(removalFailure).Throw();
                }
            }

            return true;
        }

        /// <summary>
        /// 旧い入口が Ready に達しなかった要求から戻る前に、今と同じ時点（掃除・回収・生成の手順の後）まで待つ。
        /// 実体の解放の失敗で個体が終われない時は、生成の手順の終わりで抜ける。
        /// </summary>
        private async UniTask AwaitSettledGeneration(SceneInstance instance)
        {
            if (instance.Build is { } build)
            {
                await build.Task;
            }

            // 掃除・回収は群ごとに 1 つの flow が行う。個体が終われない時（解放の失敗、hook が投げ続ける）も、その flow の終わりで抜ける。
            if (instance.Group is { } group)
            {
                if (group.Cleanup is { } cleanup)
                {
                    await cleanup.Task;
                }

                if (group.Reclaim is { } reclaim)
                {
                    await reclaim.Task;
                }
            }
        }

        /// <summary>Ready に達しなかった旧い要求を今の型で終える。正常に戻す場合は何もしない。</summary>
        private void ThrowLegacyNotReady(SceneInstance? instance, SceneAddOutcome outcome)
        {
            var end = outcome.End ?? default;
            if (end.Reason == SceneEndReason.DirectorClosed || _closed)
            {
                throw new ObjectDisposedException(nameof(SceneDirector));
            }

            // 締切の後の hook が投げた取消の例外は個体には失敗だが、旧い入口は今と同じく掃除の後に正常に戻る
            // （今の旧い Add は呼び手の取消・親の離脱でない OCE を、窓の中の取消と同じ経路で扱う）。
            if (end.Reason == SceneEndReason.Failed
                && (instance?.LegacyFailure ?? end.Failure ?? instance?.Failure) is OperationCanceledException)
            {
                return;
            }

            if (instance?.LegacyFailure is { } legacyFailure)
            {
                ExceptionDispatchInfo.Capture(legacyFailure).Throw();
            }

            if (end.Reason == SceneEndReason.Failed)
            {
                var failure = end.Failure ?? instance?.Failure ?? outcome.CleanupFailure;
                if (failure != null)
                {
                    ExceptionDispatchInfo.Capture(failure).Throw();
                }
            }

            // 窓の中の Unload・親の撤去で取り消したロードは、今と同じく正常に戻る。
        }

        private bool HasUnsettledRequest(SceneInstance instance)
        {
            for (var i = 0; i < _requests.Count; i++)
            {
                if (!_requests[i].IsSettled && ReferenceEquals(_requests[i].InstanceCore, instance))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasUnsettledNewRequest(SceneInstance instance)
        {
            for (var i = 0; i < _requests.Count; i++)
            {
                var request = _requests[i];
                if (!request.IsSettled && !request.Legacy && ReferenceEquals(request.InstanceCore, instance))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasOtherRequestBefore(SceneRequest request)
        {
            for (var i = 0; i < _requests.Count; i++)
            {
                var other = _requests[i];
                if (ReferenceEquals(other, request))
                {
                    return false;
                }

                if (ReferenceEquals(other.InstanceCore, request.InstanceCore))
                {
                    return true;
                }
            }

            return false;
        }

        // ─── 世代の生成の手順 ───

        /// <summary>生成の手順を止める理由（取り下げ・親の撤去・前の世代の解放の失敗）。</summary>
        private sealed class GenerationStop : Exception
        {
            public GenerationStop(SceneEndReason reason, Exception? legacyFailure, Exception? cleanupFailure = null)
            {
                Reason = reason;
                LegacyFailure = legacyFailure;
                CleanupFailure = cleanupFailure;
            }

            public SceneEndReason Reason { get; }

            public Exception? LegacyFailure { get; }

            public Exception? CleanupFailure { get; }
        }

        /// <summary>受理の時に作った世代の生成の手順を、要求から切り離して実行する。結果は世代の印と完了の source で返す。</summary>
        private async UniTaskVoid RunGeneration(SceneInstance generation, BuildOptions options)
        {
            _kernelWiring?.OldPath(nameof(RunGeneration));
            _runningBuilds++;
            try
            {
                await RunGenerationCore(generation, options);
            }
            catch (Exception ex) when (!_closed)
            {
                LogUnlessClosed(ex);
            }
            catch
            {
                // Director の解体の後に止まった手順。要求は解体が閉鎖で決着させ、後始末は解体の後の ReleaseAll が持つ。
            }
            finally
            {
                _runningBuilds--;
                if (!_closed && !generation.IsEnded && !generation.IsRegistered)
                {
                    EndUnregistered(generation, generation.DecidedReason ?? SceneEndReason.Withdrawn);
                }

                generation.Build?.TrySetResult();
            }
        }

        private async UniTask RunGenerationCore(SceneInstance generation, BuildOptions options)
        {
            var sceneIdentify = generation.Identity;
            // 追加の文字列 tag はここでは組み立てない。
            // Contract v3 では StartType / Payload / TagBits が本命。ヒープ文字列を増やさない。
            // 旧い入口の先発が作った世代は、span をその先発が持つ（表示・後処理・Hide を含めて今と同じ範囲を測る）。
            var ownsTelemetry = !options.LegacyOwnsTelemetry;
            var span = ownsTelemetry ? AppTelemetry.StartSpan(Foundation.Core.TelemetryStartType.SceneLoad, null) : null;
            var success = false;
            var stage = SceneLoadOutcome.Failed;
            var memBefore = ownsTelemetry ? RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot() : default;
            var progress = options.Progress;

            // この手順が解決した祖先と対象の組（root から順）と、登録した組（NecessaryAlways / IncrementalAlways の子を含む）。
            var touched = new List<ScenePair>(4);
            var created = new List<ScenePair>(4);
            // 失敗した時に、どの群の手順で投げたかを決めるための今の段の名前。
            var step = sceneIdentify;

            try
            {
                // 旧い入口の先発の表示が済むまで始めない。表示の失敗はこの世代の失敗（取消なら取り下げ）として合流者へ同じ例外を返す。
                if (options.BeforeBody is { } beforeBody)
                {
                    var showFailure = await beforeBody;
                    if (showFailure is OperationCanceledException)
                    {
                        throw new GenerationStop(SceneEndReason.Withdrawn, showFailure);
                    }

                    if (showFailure != null)
                    {
                        ExceptionDispatchInfo.Capture(showFailure).Throw();
                    }
                }

                // 同じ名前の旧い世代の通過を、その終端の通知で待つ（N3。frame の照合で待たない）。旧い世代が正常に終わって辞書から
                // 外れていれば登録へ進む。解放の失敗で終わって隔離されていれば、この世代を Failed（CleanupFailure 付き）で止める。
                // 閉鎖なら閉鎖で終える。旧い世代の撤去は次の世代を待たない（次の世代はこの手順の中で待つだけで、旧い drain に数えない）。
                // 旧い世代は合流を閉じている（IsClosing は一方向で、閉じた世代を開き直す経路は無い）。
                while (true)
                {
                    ThrowIfClosed();
                    if (generation.IsClosing)
                    {
                        throw new GenerationStop(generation.DecidedReason ?? SceneEndReason.Withdrawn, null);
                    }

                    if (!_currentScenes.TryGetValue(sceneIdentify, out var existing) || ReferenceEquals(existing.Lifetime, generation))
                    {
                        break;
                    }

                    var previous = existing.Lifetime;
                    if (previous.ReleaseFailure != null)
                    {
                        // 前の世代が実体の解放の失敗で隔離された。この世代を失敗で終える。
                        throw new GenerationStop(SceneEndReason.Failed, previous.ReleaseFailure, previous.ReleaseFailure);
                    }

                    if (!previous.IsClosing && !IsLeaving(existing))
                    {
                        throw new InvalidOperationException($"Scene '{sceneIdentify}' is registered by another generation.");
                    }

                    await AwaitTerminal(previous);
                }

                // 親を指した要求で、親が受理の時に Active でなければ、親の OnStabled が戻るまで子の生成を始めない（親子のロード順を変えない）。
                var boundParent = options.BoundParent;
                if (boundParent != null && !IsActiveRegistered(boundParent))
                {
                    await boundParent.WhenReady;
                    ThrowIfClosed();
                }

                ThrowIfParentGone(generation);

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.PreLoadStarted, true, sceneIdentify));

                var targetSceneResource = _sceneResourceMap.GetSceneResource(sceneIdentify)
                    ?? throw new InvalidOperationException($"SceneResource not found: {sceneIdentify}");

                var parentList = new List<SceneResource>(4);
                if (targetSceneResource.Parent != null)
                {
                    CollectNecessaryScenes(targetSceneResource.Parent, parentList);
                }

                // 祖先も isLoadChildren: true で LoadType に従い再帰する。
                // PreLoad は NecessaryAlways も IncrementalAlways も await し、OnDemand は触らない（IncrementalAlways の Forget は Unity Scene ロードだけ）。
                // 受理時の親が去った後は祖先を作り直さない。撤去・取消へ進んだ祖先の下には作らない。
                ScenePair? lastAncestor = null;
                for (var index = 0; index < parentList.Count; index++)
                {
                    ThrowIfParentGone(generation);
                    step = parentList[index].Identity;
                    var ancestor = await LoadSceneBase(step, isLoadChildren: true, created, bind: null, lineageOwner: generation);
                    ThrowIfClosed();
                    if (!IsCurrent(ancestor) || ancestor.Lifetime.IsClosing || IsLeaving(ancestor))
                    {
                        throw new GenerationStop(
                            SceneEndReason.ParentRemoved,
                            new InvalidOperationException($"Parent scene is leaving: {ancestor.Identity}"));
                    }

                    touched.Add(ancestor);
                    lastAncestor = ancestor;
                }

                generation.BindParent(lastAncestor?.Lifetime);
                ThrowIfParentGone(generation);
                if (generation.IsClosing)
                {
                    throw new GenerationStop(generation.DecidedReason ?? SceneEndReason.Withdrawn, null);
                }

                step = sceneIdentify;
                var targetPair = await LoadSceneBase(sceneIdentify, isLoadChildren: true, created, bind: generation, lineageOwner: null);
                ThrowIfClosed();
                touched.Add(targetPair);

                // 共有 context はターゲットシーンだけに入れる。
                // 親シーンへ流すと既存状態を不用意に汚すため、明示的に対象を絞る。
                if (options.Context != null && IsCurrent(targetPair))
                {
                    targetPair.SceneBase.SetContext(options.Context);
                }

                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.PreLoadCompleted, true, sceneIdentify));
                progress?.Report(new SceneLoadProgress(
                    SceneLoadPhase.UnitySceneLoading, false, sceneIdentify));

                // 祖先の Unity Scene ロードも isLoadChildScene: true で子へ同じ再帰規則を適用する。
                // 締切は群ごと（その群の根の Unity ロードの開始）で、この手順全体の締切ではない。
                for (var index = 0; index < touched.Count - 1; index++)
                {
                    ThrowIfClosed();
                    var parentPair = touched[index];
                    if (!IsCurrent(parentPair))
                    {
                        throw new GenerationStop(
                            SceneEndReason.ParentRemoved,
                            new InvalidOperationException($"Parent scene is no longer managed: {parentPair.Identity}"));
                    }

                    step = parentPair.Identity;
                    await LoadUnityScene(parentPair, CancellationToken.None, isLoadChildScene: true, options.Priority);
                }

                ThrowIfClosed();
                if (!IsCurrent(targetPair))
                {
                    throw new GenerationStop(generation.DecidedReason ?? SceneEndReason.Removed, null);
                }

                step = sceneIdentify;
                await LoadUnityScene(targetPair, CancellationToken.None, isLoadChildScene: true, options.Priority);

                success = true;
                stage = SceneLoadOutcome.Completed;
            }
            catch (GenerationStop stop) when (!_closed)
            {
                stage = SceneLoadOutcome.Canceled;
                await StopGenerationAsync(generation, stop, touched, created);
                HandOverSurvivingAncestors(generation, touched, options.Priority);
            }
            catch (OperationCanceledException) when (!_closed && IsCancellation(generation, touched, created))
            {
                stage = SceneLoadOutcome.Canceled;
                await StopGenerationAsync(
                    generation,
                    new GenerationStop(generation.DecidedReason ?? SceneEndReason.ParentRemoved, null),
                    touched,
                    created);
                HandOverSurvivingAncestors(generation, touched, options.Priority);
            }
            catch (Exception ex) when (!_closed)
            {
                stage = SceneLoadOutcome.Failed;
                await FailGenerationAsync(generation, ex, step, touched, created);
                HandOverSurvivingAncestors(generation, touched, options.Priority);
            }
            finally
            {
                if (ownsTelemetry)
                {
                    FinishLoadSpan(span, memBefore, sceneIdentify, stage, success, options.TelemetryLevel, generation.Sequence);
                }
            }
        }

        /// <summary>
        /// 止まった手順（取り下げ・取消・失敗）が進めていた祖先のうち、他の需要で残り Ready の前の物を、別の生成の flow へ引き継ぐ。
        /// 手順が作った祖先（Director が作った世代）を進める実行者は、作った手順だけである。手順が抜けると、祖先へ合流した要求が
        /// 追加の発行なしでは進まない。最も深い祖先を引き継げば、その flow が root からの連鎖を進める（済んだ段には合流するだけ）。
        /// 自分の生成の flow が動いている祖先（受理で作った世代）は、その flow に任せる。
        /// </summary>
        private void HandOverSurvivingAncestors(SceneInstance generation, List<ScenePair> touched, int priority)
        {
            _kernelWiring?.OldPath(nameof(HandOverSurvivingAncestors));
            if (_closed)
            {
                return;
            }

            for (var i = touched.Count - 1; i >= 0; i--)
            {
                var pair = touched[i];
                var ancestor = pair.Lifetime;
                if (ReferenceEquals(ancestor, generation)
                    || !IsCurrent(pair)
                    || ancestor.IsClosing
                    || ancestor.IsEnded
                    || ancestor.HasReachedReady)
                {
                    continue;
                }

                if (ancestor.Build is { } build && build.Task.Status == UniTaskStatus.Pending)
                {
                    return;
                }

                // span は作らない（要求の span は要求の側が持つ。祖先の手順の引継ぎは新しい要求ではない）。
                RunGeneration(ancestor, new BuildOptions { Priority = priority, LegacyOwnsTelemetry = true }).Forget();
                return;
            }
        }

        /// <summary>SceneLoad の span を終える（メモリの差分の警告を含む）。警告・記録の例外は呼び手へ伝わる。</summary>
        private static void FinishLoadSpan(
            TelemetrySpan? span,
            RuntimeTelemetryMemorySnapshot memBefore,
            string sceneIdentify,
            SceneLoadOutcome stage,
            bool success,
            TelemetryLevel telemetryLevel,
            long instanceSequence)
        {
            var memAfter = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot();
            var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(memBefore, memAfter, AppTelemetry.Thresholds);
            if (tags.HasValue) AppTelemetry.NotifyBottleneck(
                    ZString.Format(
                        "[⚠ Scene] AddScene memory managed={0:F1}MB native={1:F1}MB {2}",
                        RuntimeTelemetryMetadataFactory.GetManagedDeltaMb(memBefore, memAfter),
                        RuntimeTelemetryMetadataFactory.GetNativeDeltaMb(memBefore, memAfter),
                        sceneIdentify));

            // Contract v3: payload に before/after/delta と targetIdentity を載せる。
            // 旧 flat ManagedMem/NativeMem は after 絶対値を併記（段階移行）。
            var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                memBefore,
                memAfter,
                targetIdentity: sceneIdentify, stage: stage.ToString());

            AppTelemetry.FinishSpan(span, metadata, success, telemetryLevel, tags, payload.WithInstanceSequence(instanceSequence));
        }

        /// <summary>
        /// 手順が受けた OperationCanceledException が群の取消（取り下げ・撤去・親の撤去）による物か。取消の token が実際に立っている
        /// （世代が閉じた、触れた群・需要の閉包の祖先の群のどれかが取り消された）時だけ取消とする。合流した祖先の PreLoad の取消は、
        /// 祖先が touched に入る前に届くので、需要の閉包（Lineage）でも見る。それ以外（hook が自分で投げた取消の例外）は、
        /// 締切の前でも後でも生成の失敗として扱う（T7・N5）。
        /// </summary>
        private static bool IsCancellation(SceneInstance generation, List<ScenePair> touched, List<ScenePair> created)
        {
            if (generation.IsClosing || IsGroupCanceled(generation.Group))
            {
                return true;
            }

            for (var i = 0; i < touched.Count; i++)
            {
                if (IsGroupCanceled(touched[i].Lifetime.Group))
                {
                    return true;
                }
            }

            for (var i = 0; i < created.Count; i++)
            {
                if (IsGroupCanceled(created[i].Lifetime.Group))
                {
                    return true;
                }
            }

            if (generation.Lineage is { } lineage)
            {
                for (var i = 0; i < lineage.Count; i++)
                {
                    if (IsGroupCanceled(lineage[i].Group))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsGroupCanceled(SceneGroup? group)
            => group != null && (group.Canceled || group.Token.IsCancellationRequested);

        /// <summary>個体自身の生成の段を待ち、投げたらその例外を個体に記録して投げ直す。</summary>
        private static async UniTask RecordOwnFault(SceneInstance instance, UniTask step)
        {
            try
            {
                await step;
            }
            catch (Exception ex)
            {
                instance.OwnFault ??= ex;
                throw;
            }
        }

        private bool IsActiveRegistered(SceneInstance instance)
            => instance.IsRegistered
               && _currentScenes.TryGetValue(instance.Identity, out var pair)
               && ReferenceEquals(pair.Lifetime, instance)
               && pair.SceneBase.Lifecycle.IsActive;

        /// <summary>
        /// 受理の時に結んだ親が撤去・取消へ進んだか終わっていれば、この世代を作らずに ParentRemoved で止める。
        /// 旧い入口は、OnDemand の子は今と同じく取消（OperationCanceledException）、それ以外は InvalidOperationException を受ける。
        /// </summary>
        private void ThrowIfParentGone(SceneInstance generation)
        {
            var parent = generation.ParentCore;
            if (parent == null || CanAttachUnder(parent, out _))
            {
                return;
            }

            throw new GenerationStop(SceneEndReason.ParentRemoved, LegacyParentGoneFailure(generation));
        }

        private Exception LegacyParentGoneFailure(SceneInstance generation)
        {
            var resource = _sceneResourceMap.GetSceneResource(generation.Identity);
            if (resource != null && resource.LoadType == LoadType.OnDemand)
            {
                return new OperationCanceledException($"The parent of '{generation.Identity}' started unloading before the child was registered.");
            }

            return new InvalidOperationException($"The parent of '{generation.Identity}' is leaving.");
        }

        /// <summary>
        /// 生成の手順を止める（取り下げ・撤去・親の撤去・前の世代の解放の失敗）。世代の原因を確定し、登録した群が締切の前なら取り消し、
        /// 掃除が終わるまで待つ。未登録の世代はここで終える。需要が 0 になった祖先の群は取り消され、その掃除も待つ。
        /// </summary>
        private async UniTask StopGenerationAsync(SceneInstance generation, GenerationStop stop, List<ScenePair> touched, List<ScenePair> created)
        {
            generation.DecideReason(stop.Reason, stop.Reason == SceneEndReason.Failed ? stop.LegacyFailure : null);
            if (stop.LegacyFailure != null && stop.CleanupFailure == null)
            {
                generation.LegacyFailure ??= stop.LegacyFailure;
            }

            // 親の撤去で止まった時、親が既に辞書から外れていれば、旧い入口は今と同じ型で失敗する（SS-0 の B2。§4.10 の保つ行）。
            // 親がまだ居る（撤去の途中）なら、今と同じく窓の中の取消として正常に戻る。
            if ((generation.DecidedReason ?? stop.Reason) == SceneEndReason.ParentRemoved
                && generation.LegacyFailure == null
                && generation.ParentCore is { } parent
                && !(_currentScenes.TryGetValue(parent.Identity, out var parentPair) && ReferenceEquals(parentPair.Lifetime, parent)))
            {
                generation.LegacyFailure = new InvalidOperationException($"Parent scene is no longer managed: {parent.Identity}");
            }

            generation.MarkClosing();

            if (stop.CleanupFailure != null && !generation.IsRegistered)
            {
                // 前の世代の解放の失敗: この世代は Failure なし・CleanupFailure 付きで終わる。旧い入口は保存した解放の例外を投げる。
                generation.LegacyFailure ??= stop.CleanupFailure;
                var settled = SettleNotReady(generation, new SceneEnd(SceneEndReason.Failed, false, null), stop.CleanupFailure);
                EndUnregistered(generation, SceneEndReason.Failed);
                for (var i = 0; i < settled.Count; i++)
                {
                    settled[i].Publish();
                }

                return;
            }

            if (!generation.IsRegistered)
            {
                EndUnregistered(generation, generation.DecidedReason ?? stop.Reason);
            }
            else if (generation.Group is { } group && !group.DeadlinePassed && !group.Canceled)
            {
                CancelGroup(group, generation.DecidedReason ?? stop.Reason);
            }

            await AwaitCanceledGroupsAsync(touched, created);
        }

        /// <summary>この手順が触れた組のうち、取消が決まった群の掃除を待つ（掃除は群ごとに 1 回で、ここは合流するだけ）。</summary>
        private async UniTask AwaitCanceledGroupsAsync(List<ScenePair> touched, List<ScenePair> created)
        {
            // 子から親へ。掃除が新しい取消（需要 0 になった祖先）を生むので、取消の無い群だけが残るまで繰り返す。
            for (var round = 0; round < 4; round++)
            {
                var awaited = false;
                for (var i = created.Count - 1; i >= 0; i--)
                {
                    var group = created[i].Lifetime.Group;
                    if (group is { Canceled: true } && group.Cleanup?.Task.Status != UniTaskStatus.Succeeded)
                    {
                        awaited = true;
                        await CleanupCanceledGroupAsync(group);
                    }
                }

                for (var i = touched.Count - 1; i >= 0; i--)
                {
                    var group = touched[i].Lifetime.Group;
                    if (group is { Canceled: true } && group.Cleanup?.Task.Status != UniTaskStatus.Succeeded)
                    {
                        awaited = true;
                        await CleanupCanceledGroupAsync(group);
                    }
                }

                if (!awaited)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// 生成の手順が例外で失敗した。失敗した群（その段の群）を回収し、対象の世代を Failed（祖先の失敗なら Failed、NecessaryAlways の子なら
        /// ParentRemoved）で終える。他の需要が残る祖先と、Ready に達した祖先は残す。要求の結果は回収の試みが終わった後に固定する。
        /// </summary>
        private async UniTask FailGenerationAsync(SceneInstance generation, Exception failure, string step, List<ScenePair> touched, List<ScenePair> created)
        {
            ScenePair? failedPair = null;
            var reportRootFailure = false;
            if (_currentScenes.TryGetValue(step, out var stepPair) && !stepPair.Lifetime.IsEnded
                && (created.Contains(stepPair) || touched.Contains(stepPair)))
            {
                failedPair = stepPair;
            }

            if (failedPair == null)
            {
                // 登録の前の失敗（Factory・SceneResource の欠け）。この世代を失敗で終える。
                generation.DecideReason(SceneEndReason.Failed, failure);
                generation.MarkClosing();
                if (!generation.IsRegistered)
                {
                    EndUnregistered(generation, SceneEndReason.Failed);
                }
                else if (generation.Group is { } ownGroup)
                {
                    await ReclaimFailedGroupAsync(ownGroup, failure);
                }
            }
            else
            {
                var failedGroup = failedPair.Group;

                // 群の根への新しい要求が無く、この手順の新しい要求が ParentRemoved で決着する時、元の例外を報告する所が無い。
                // 回収の後に根の失敗として 1 回ログする（根の要求が報告するなら、その 1 回に合わせる）。
                // この世代を求めた新しい入口の要求が既に Ready で決着していても（NecessaryAlways の子の Ready の後の祖先の失敗）報告する。
                reportRootFailure = !ReferenceEquals(failedGroup.Root, generation)
                    && generation.HasNewRequest
                    && !HasUnsettledNewRequest(failedGroup.Root);
                if (!failedGroup.Members.Contains(generation))
                {
                    // 祖先の群の失敗で、この世代も作れなかった。
                    generation.DecideReason(SceneEndReason.Failed, failure);
                    generation.MarkClosing();
                }
                else if (ReferenceEquals(generation.OwnFault, failure))
                {
                    // この要求が名前で直接求めた NecessaryAlways の子が、自分の段で投げた（段の名前は祖先の物）。この個体を求めた
                    // 要求には元の失敗を返す（T7・N5）。群の他の子は今までどおり ParentRemoved。
                    generation.DecideReason(SceneEndReason.Failed, failure);
                }

                await ReclaimFailedGroupAsync(failedGroup, failure);

                if (!generation.IsRegistered)
                {
                    EndUnregistered(generation, SceneEndReason.Failed);
                }
                else if (!generation.IsEnded && generation.Group is { } ownGroup && !ReferenceEquals(ownGroup, failedGroup))
                {
                    await ReclaimFailedGroupAsync(ownGroup, failure);
                }
            }

            // 回収の中で実体の解放が投げた世代は ReleaseFailed で終わり、要求はその終端で CleanupFailure 付きで決着している。

            if (reportRootFailure && failedPair != null)
            {
                LogFailureOnce(failedPair.Group.Root, failure);
            }

            await AwaitCanceledGroupsAsync(touched, created);
        }

        // ─── Private: Scene loading ───

        /// <summary>
        /// SceneBase のインスタンスを生成し、PreLoad を実行する。選んだか作った組を返す。
        /// bind はこの名前の世代（受理の時に作った対象の世代）で、登録の時に組へ結ぶ。lineageOwner は祖先を需要の閉包へ足す世代。
        /// 取消は組の群の token で行い、要求の token は渡さない。
        /// </summary>
        private async UniTask<ScenePair> LoadSceneBase(
            string sceneIdentify,
            bool isLoadChildren,
            List<ScenePair> created,
            SceneInstance? bind,
            SceneInstance? lineageOwner)
        {
            _kernelWiring?.OldPath(nameof(LoadSceneBase));
            // 合流は、作業中の組が今も現役で撤去に進んでいない時だけ。PreLoad 合流では先発が選んだ組を共有する。
            if (_inFlightSceneBaseLoads.TryGetValue(sceneIdentify, out var inFlight)
                && (inFlight.Owner == null || IsCurrentInstance(sceneIdentify, inFlight.Owner)))
            {
                if (_currentScenes.TryGetValue(sceneIdentify, out var joinedPair))
                {
                    ExtendLineage(lineageOwner, joinedPair.Lifetime);
                }

                await inFlight.Completion.Task;
                return CurrentOrCanceled(sceneIdentify, bind);
            }

            if (_currentScenes.TryGetValue(sceneIdentify, out var quarantined) && quarantined.Lifetime.ReleaseFailure is { } releaseFailure)
            {
                // 名前が実体の解放の失敗で隔離されている。この名前の世代は作らない（祖先・子として作る手順も、決まった失敗で止まる）。
                throw new InvalidOperationException(
                    $"Scene '{sceneIdentify}' is quarantined after a release failure.", releaseFailure);
            }

            if (_currentScenes.TryGetValue(sceneIdentify, out var existing)
                && !existing.SceneBase.Lifecycle.IsNone)
            {
                ExtendLineage(lineageOwner, existing.Lifetime);
                return CurrentOrCanceled(sceneIdentify, bind);
            }

            var completion = new LoadFlight(existing?.SceneBase);
            _inFlightSceneBaseLoads[sceneIdentify] = completion;

            try
            {
                await LoadSceneBaseCore(
                    sceneIdentify,
                    isLoadChildren,
                    created,
                    bind,
                    lineageOwner,
                    completion);
                completion.Completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.Completion.TrySetException(ex);
                ObserveInFlightException(completion.Completion.Task);
                throw;
            }
            finally
            {
                if (_inFlightSceneBaseLoads.TryGetValue(sceneIdentify, out var current) && ReferenceEquals(current, completion))
                {
                    _inFlightSceneBaseLoads.Remove(sceneIdentify);
                }
            }

            return CurrentOrCanceled(sceneIdentify, bind);
        }

        /// <summary>今その名前の組。取消の掃除で外れていれば取消として扱う。bind の世代を相手にした呼び手は、別の世代を受け取らない。</summary>
        private ScenePair CurrentOrCanceled(string sceneIdentify, SceneInstance? bind)
        {
            ThrowIfClosed();
            if (!_currentScenes.TryGetValue(sceneIdentify, out var pair))
            {
                throw new OperationCanceledException($"Scene '{sceneIdentify}' was removed while it was being prepared.");
            }

            if (bind != null && !ReferenceEquals(pair.Lifetime, bind))
            {
                if (bind.IsClosing)
                {
                    throw new OperationCanceledException($"Scene '{sceneIdentify}' was withdrawn before it was registered.");
                }

                throw new InvalidOperationException($"Scene '{sceneIdentify}' is registered by another generation.");
            }

            return pair;
        }

        private bool IsCurrentInstance(string sceneIdentify, SceneBase instance)
            => _currentScenes.TryGetValue(sceneIdentify, out var pair)
               && ReferenceEquals(pair.SceneBase, instance)
               && !IsLeaving(pair);

        /// <summary>未登録の世代のうち、その名前で受理済みの物（登録の時に組へ結ぶ）。</summary>
        private SceneInstance? TakePendingGeneration(string sceneIdentify)
            => _latest.TryGetValue(sceneIdentify, out var pending)
               && !pending.IsRegistered
               && !pending.IsClosing
               && !pending.IsEnded
                ? pending
                : null;

        private async UniTask LoadSceneBaseCore(
            string sceneIdentify,
            bool isLoadChildren,
            List<ScenePair> created,
            SceneInstance? bind,
            SceneInstance? lineageOwner,
            LoadFlight loadFlight)
        {
            if (!_currentScenes.ContainsKey(sceneIdentify))
            {
                var sceneResource = _sceneResourceMap.GetSceneResource(sceneIdentify)
                    ?? throw new InvalidOperationException($"SceneResource not found: {sceneIdentify}");

                ThrowIfClosed();
                ThrowIfBoundGenerationLeft(bind);

                // 結ぶ前の判定（N1）: 内部の生成（NecessaryAlways / IncrementalAlways の子、祖先の自動生成）も、閉じ始めた世代か隔離した
                // 世代を祖先の鎖に持つ親の下には作らない。Factory を呼ぶ前に、群の取消と同じ取消として止める。
                if (sceneResource.Parent != null
                    && _currentScenes.TryGetValue(sceneResource.Parent.Identity, out var attachParent)
                    && !CanAttachUnder(attachParent.Lifetime, out _))
                {
                    if (bind != null || lineageOwner != null)
                    {
                        // 世代の手順が祖先・対象を作る所: 受理の後に祖先が閉じ始めた。作らずに ParentRemoved で止める。
                        throw new GenerationStop(
                            SceneEndReason.ParentRemoved,
                            new InvalidOperationException($"Parent scene is leaving: {sceneResource.Parent.Identity}"));
                    }

                    throw new OperationCanceledException($"The parent of '{sceneIdentify}' is closing.");
                }

                var newInstance = _sceneFactory.CreateSceneClass(sceneResource, this, this)
                    ?? throw new InvalidOperationException($"SceneFactory returned null for: {sceneIdentify}");

                // Factory の中で閉鎖や親の撤去が同期で始まりうる。未登録のまま返る個体は、ここで一度だけ破棄して登録しない。
                if (_closed || (bind != null && (bind.IsClosing || IsParentGone(bind))) || _currentScenes.ContainsKey(sceneIdentify))
                {
                    newInstance.Dispose();
                    ThrowIfClosed();
                    ThrowIfBoundGenerationLeft(bind);
                    throw new InvalidOperationException($"Scene was registered while its factory was running: {sceneIdentify}");
                }

                // 世代: 受理の時に作った世代か、同じ名前で受理済みの未登録の世代か、Director が作る祖先・子の新しい世代。
                var instance = bind ?? TakePendingGeneration(sceneIdentify);
                if (instance == null)
                {
                    instance = new SceneInstance(this, sceneIdentify, ++_sequence);
                    _live.Add(instance);
                }

                newInstance.Lifecycle.PhaseObserver = new SceneTelemetry(sceneIdentify, instance.Sequence, DirectorObservationId);
                _currentScenes.TryGetValue(sceneResource.Parent != null ? sceneResource.Parent.Identity : string.Empty, out var parentPair);
                if (sceneResource.Parent == null)
                {
                    instance.BindParent(null);
                }
                else if (parentPair != null)
                {
                    instance.BindParent(parentPair.Lifetime);
                }

                // NecessaryAlways の子は、生成の途中の親（Ready の前）の群に入る。それ以外（root・OnDemand・IncrementalAlways）と、
                // 既に Ready に達した親の下に作り直す NecessaryAlways の子は、自分が群の根になる（生成を終えた親へ失敗と取消を広げない）。
                SceneGroup group;
                if (sceneResource.LoadType == LoadType.NecessaryAlways
                    && parentPair != null
                    && parentPair.Lifetime.Group != null
                    && !parentPair.Lifetime.HasReachedReady)
                {
                    group = parentPair.Lifetime.Group;
                    group.Members.Add(instance);
                }
                else
                {
                    group = new SceneGroup(instance);
                }

                instance.Group = group;
                instance.IsRegistered = true;
                _latest[sceneIdentify] = instance;

                var pair = new ScenePair(sceneIdentify, newInstance, instance);
#if UNITY_EDITOR
                // Editor の Play の複製（snapshot）が宣言する identity は、組を作る時点で「台帳経由で unload する」と印す。
                // PerformUnitySceneLoad に入る前の後始末（AddScene の取消の窓、PreLoad の失敗・取消）も、この印で
                // UnloadSceneAsync(identity) だけを呼び、台帳に無ければ何もしない。名前の unload に落とすと、load 済みのまま
                // lifecycle の外に居る未要求の複製を離してしまう。予約により、この identity の台帳の entry は預かった複製だけである。
                if (_contentLoader != null && _contentLoader.DeclaresAlreadyLoadedScene(sceneIdentify))
                    pair.BackendSceneLoaded = true;
#endif
                // 登録はユーザーコードやイベントより前。ここで組を記録すると、以後の通知から再入した要求もこの組を相手にできる。
                _currentScenes.Add(sceneIdentify, pair);
                loadFlight.Owner = newInstance;
                created.Add(pair);
                ExtendLineage(lineageOwner, instance);
                // OnPreLoadedImpl 以降で Assets.LoadAsync(ref, sceneId) と付随 asset の読み口が使えるよう注入。
                // 読み口は起動時の mode と Variant、自分と祖先の付随 asset の宣言だけ（Map 全体は渡さない）。
                newInstance.BindAssets(_assetManagement,
                    SceneContentBinding.FromResource(sceneResource, _useContentDirectory, _sceneVariant));
                newInstance.BindDirectorClosed(_closedToken);
                newInstance.BindInstance(this, instance, this, this, _transitions);

                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.StateChanged, sceneIdentify, SceneState.PreLoading, 0, instance));
                ThrowIfClosed();
                await RecordOwnFault(instance, newInstance.ExecutePreLoad(group.Token));
                ThrowIfClosed();
                _sceneEventSubject.OnNext(new SceneEvent(
                    SceneEventType.StateChanged, sceneIdentify, SceneState.PreLoaded,
                    newInstance.Lifecycle.LastPhaseElapsedMs, instance));
                ThrowIfClosed();

                if (isLoadChildren)
                {
                    // Children.Count で確保。OnDemand 分の未使用スロットは default(UniTask)=即完了で無害
                    var tasks = new UniTask[sceneResource.Children.Count];
                    var taskCount = 0;
                    foreach (var child in sceneResource.Children)
                    {
                        if (child.LoadType == LoadType.NecessaryAlways)
                        {
                            tasks[taskCount++] = LoadSceneBase(
                                child.Identity,
                                isLoadChildren,
                                created,
                                bind: null,
                                lineageOwner: null).AsUniTask();
                        }
                        else if (child.LoadType == LoadType.IncrementalAlways)
                        {
                            // IncrementalAlways の子の PreLoad の失敗は、その子の群だけを回収する（Unity ロード以降と同じく親に作用しない）。
                            tasks[taskCount++] = PreLoadIncrementalChild(child.Identity, isLoadChildren, created);
                        }
                    }
                    await AwaitAllSettled(tasks, taskCount);
                }
            }
            else
            {
                var pair = _currentScenes[sceneIdentify];
                loadFlight.Owner = pair.SceneBase;
                ExtendLineage(lineageOwner, pair.Lifetime);
                if (pair.SceneBase.Lifecycle.IsNone)
                {
                    await RecordOwnFault(pair.Lifetime, pair.SceneBase.ExecutePreLoad(pair.Group.Token));
                }
            }
        }

        /// <summary>
        /// IncrementalAlways の子の PreLoad。失敗したら、その子の群だけを回収して親の手順へは伝えない（親は Ready へ進む）。
        /// 群の取消（親の取消・撤去に伴う取消）は今と同じく親の手順へ伝える。
        /// </summary>
        private async UniTask PreLoadIncrementalChild(string identity, bool isLoadChildren, List<ScenePair> created)
        {
            try
            {
                await LoadSceneBase(identity, isLoadChildren, created, bind: null, lineageOwner: null);
            }
            catch (Exception ex) when (!_closed && !IsChildCancellation(identity, ex))
            {
                Debug.LogError($"[SceneDirector] Incremental load failed: {identity}: {ex}");
                if (!_currentScenes.TryGetValue(identity, out var childPair) || childPair.Lifetime.IsEnded)
                {
                    return;
                }

                await ReclaimFailedGroupAsync(childPair.Group, ex);
            }
        }

        /// <summary>子の PreLoad が受けた取消が、子の群の取消（親の取消・撤去・子の取り下げ）による物か。</summary>
        private bool IsChildCancellation(string identity, Exception ex)
            => ex is OperationCanceledException
               && (!_currentScenes.TryGetValue(identity, out var childPair)
                   || childPair.Group.Canceled
                   || childPair.Lifetime.IsClosing);

        private static bool IsParentGone(SceneInstance generation)
            => generation.ParentCore is { } parent && (parent.IsClosing || parent.IsEnded);

        /// <summary>登録の前に、受理の時の親が去ったか、この世代が取り下げられていれば、作らずに取り消す。</summary>
        private void ThrowIfBoundGenerationLeft(SceneInstance? bind)
        {
            if (bind == null)
            {
                return;
            }

            if (IsParentGone(bind))
            {
                bind.DecideReason(SceneEndReason.ParentRemoved);
                bind.LegacyFailure ??= LegacyParentGoneFailure(bind);
                bind.MarkClosing();
            }

            if (bind.IsClosing)
            {
                throw new OperationCanceledException($"Scene '{bind.Identity}' was withdrawn before it was registered.");
            }
        }

        /// <summary>
        /// Unity Scene を Addressables でロードし、SceneBase を初期化する。
        /// 群の締切（根の Unity ロードの開始）の後に呼ばれるため、取消は発生しない。
        /// </summary>
        private async UniTask LoadUnityScene(
            ScenePair pair,
            CancellationToken ct,
            bool isLoadChildScene,
            int priority = 100)
        {
            _kernelWiring?.OldPath(nameof(LoadUnityScene));
            var sceneIdentify = pair.Identity;
            var sceneBase = pair.SceneBase;

            // 既に Stable に到達済みの親シーンはスキップ
            if (sceneBase.Lifecycle.IsActive)
            {
                return;
            }

            // 合流は同じ個体のロードにだけ。別の個体のロードを待つと、交代後の個体の完了を自分の完了と取り違える。
            if (_inFlightUnitySceneLoads.TryGetValue(sceneIdentify, out var inFlight)
                && ReferenceEquals(inFlight.Owner, sceneBase))
            {
                await inFlight.Completion.Task;
                return;
            }

            var completion = new LoadFlight(sceneBase);
            _inFlightUnitySceneLoads[sceneIdentify] = completion;

            try
            {
                await LoadUnitySceneCore(pair, ct, isLoadChildScene, priority);
                completion.Completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.Completion.TrySetException(ex);
                ObserveInFlightException(completion.Completion.Task);
                throw;
            }
            finally
            {
                if (_inFlightUnitySceneLoads.TryGetValue(sceneIdentify, out var current) && ReferenceEquals(current, completion))
                {
                    _inFlightUnitySceneLoads.Remove(sceneIdentify);
                }
            }
        }

        private async UniTask LoadUnitySceneCore(
            ScenePair pair,
            CancellationToken ct,
            bool isLoadChildScene,
            int priority)
        {
            var sceneIdentify = pair.Identity;
            var sceneBase = pair.SceneBase;
            if (sceneBase.Lifecycle.IsActive)
            {
                return;
            }

            // ★ 群の締切 ★ 群の根の Unity ロードの開始で、群の全部が締切を越える。以後、群は取り消さない。
            var group = pair.Group;
            var isGroupRoot = ReferenceEquals(group.Root, pair.Lifetime);
            if (isGroupRoot)
            {
                if (group.Canceled)
                {
                    throw new OperationCanceledException(group.Token);
                }

                group.DeadlinePassed = true;
            }

            // PreLoaded → Loading: Addressable ロード開始
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Loading);
            if (isGroupRoot)
            {
                // 締切の時点で需要が 0 なら、Ready の後の回収を予約する（表の 6）。
                EvaluateDemand(group.Root);
            }

            var (backendSceneLoaded, rootObjects) = await PerformUnitySceneLoad(sceneIdentify, sceneBase.SceneResource, priority);
            ThrowIfClosed();
            // Phase 2/3 で AssetManagement 経由の Unload/Release が必要かどうかを記録
            pair.BackendSceneLoaded = backendSceneLoaded;

            // Loading → Loaded → WaitLoadChildScene
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Loaded);
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.WaitLoadChildScene);

            // 子シーンのロード
            if (isLoadChildScene && sceneBase.SceneResource.Children.Count > 0)
            {
                // Children.Count で確保。OnDemand/Incremental 分の未使用スロットは default(UniTask)=即完了で無害
                var necessaryTasks = new UniTask[sceneBase.SceneResource.Children.Count];
                var taskCount = 0;

                foreach (var child in sceneBase.SceneResource.Children)
                {
                    if (child.LoadType == LoadType.OnDemand)
                    {
                        continue;
                    }

                    if (!_currentScenes.TryGetValue(child.Identity, out var childPair))
                    {
                        if (child.LoadType == LoadType.IncrementalAlways)
                        {
                            // IncrementalAlways の子は PreLoad の失敗で自分の群だけを回収済み。親は子なしで進む。
                            continue;
                        }

                        // 取消・回収で子の組が外れた（親の群の取消と同じ時に起きる）。親の手順は取消として止める。
                        throw new OperationCanceledException($"Child scene is no longer managed: {child.Identity}");
                    }

                    if (child.LoadType == LoadType.NecessaryAlways)
                    {
                        necessaryTasks[taskCount++] =
                            LoadUnityScene(childPair, ct, isLoadChildScene);
                    }
                    else if (!childPair.Lifetime.IsClosing) // IncrementalAlways（回収・取消へ進んだ子は起動しない）
                    {
                        IncrementalLoadAsync(childPair, ct, isLoadChildScene).Forget();
                    }
                }

                await AwaitAllSettled(necessaryTasks, taskCount);
                ThrowIfClosed();
            }

            // RootObjects を取得して SceneBase を初期化
            sceneBase.Initialize(rootObjects);
            // OnInitialize（利用者コード）の中で同期に解体された時は、次のフックを呼ばない。
            ThrowIfClosed();

            // ロード後処理（OnLoadedImpl を呼ぶ。状態遷移はここでは行わない）
            await RecordOwnFault(pair.Lifetime, sceneBase.ExecuteLoaded(ct));
            ThrowIfClosed();

            // WaitLoadChildScene → Initializing: UIView の ViewIn
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Initializing);
            if (sceneBase.UIView != null)
            {
                await RecordOwnFault(pair.Lifetime, _uiCommon.AddUIView(sceneIdentify, sceneBase.UIView, ct));
            }

            ThrowIfClosed();

            // Initializing 中に UnloadScene が PreUnloading へ進めた場合、
            // ここで Stable へ進むと不正遷移になる。個体が辞書から消えていれば Unload が勝った。
            if (!IsCurrent(pair) || sceneBase.Lifecycle.IsUnloadStarted)
            {
                return;
            }

            // Initializing → Stable。service の公開は Stable から撤去の開始まで（Added の時点で公開済み）。
            TransitionSceneState(sceneIdentify, sceneBase, SceneState.Stable);
            pair.Lifetime.PublishService(sceneBase);
            _sceneEventSubject.OnNext(new SceneEvent(
                SceneEventType.Added, sceneIdentify, SceneState.Stable,
                sceneBase.Lifecycle.LastPhaseElapsedMs, pair.Lifetime));

            ThrowIfClosed();
            await RecordOwnFault(pair.Lifetime, sceneBase.ExecuteStabled());

            // Ready の成立点: OnStabled が例外なく戻り、その時点で撤去の所有が無く、辞書のその名前の組で、閉鎖されていない。
            CompleteReady(pair);
        }

        /// <summary>
        /// IncrementalAlways シーンの非同期ロード。失敗はログし、その子の群だけを回収する（親に作用しない）。
        /// </summary>
        private async UniTaskVoid IncrementalLoadAsync(
            ScenePair childPair,
            CancellationToken ct,
            bool isLoadChildScene)
        {
            _kernelWiring?.OldPath(nameof(IncrementalLoadAsync));
            try
            {
                await LoadUnityScene(childPair, ct, isLoadChildScene);
            }
            catch (OperationCanceledException) when (childPair.Lifetime.Group is { Canceled: true } || childPair.Lifetime.IsClosing)
            {
                // 親の取消・撤去。掃除は群の掃除が持つ。
            }
            catch (ObjectDisposedException) when (_closed)
            {
                // Director の解体。後始末は解体が持つ。
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SceneDirector] Incremental load failed: {childPair.Identity}: {ex}");
                await ReclaimFailedGroupAsync(childPair.Group, ex);
            }
        }

        /// <summary>
        /// in-flight 完了通知に設定した例外を観測済みにする。
        /// 合流者がいない場合、UniTaskCompletionSource に設定した非 OCE 例外は誰にも await されず、
        /// GC 時に ExceptionHolder のファイナライザが UnobservedTaskException として
        /// Debug.LogException を発行し、無関係なテストや実行環境を汚染する。
        /// 先発呼び出し元へは throw で別途伝搬するため、通知側の複製はここで観測して破棄してよい。
        /// </summary>
        private static void ObserveInFlightException(UniTask task)
        {
            static async UniTaskVoid Core(UniTask t)
            {
                try
                {
                    await t;
                }
                catch
                {
                    // 観測のみ。例外は先発呼び出し元と合流者へそれぞれ伝搬済み
                }
            }

            Core(task).Forget();
        }

        // ─── Protected: Unity Scene Load（テスト時にオーバーライド可能） ───

        /// <summary>
        /// Unity Scene をロードし、RootGameObjects を返す。
        /// テスト時にオーバーライドして Addressables / SceneManager 依存を排除する。
        ///
        /// <para>戻り値の BackendSceneLoaded:</para>
        /// <list type="bullet">
        ///   <item>true — 本メソッド内で LoadSceneAsync した。Phase 2/3 で AssetManagement 経由の Unload/Release が必要。</item>
        ///   <item>false — Editor 等で既に SceneManager にロード済み。SceneManager.UnloadSceneAsync でアンロード。</item>
        /// </list>
        /// </summary>
        protected virtual async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)>
            PerformUnitySceneLoad(string sceneIdentify, SceneResource sceneResource, int priority)
        {
#if UNITY_EDITOR
            // 複製が宣言する identity は、load 済みの同名の Scene を名前で再利用する前に loader で読む（由来を確かめずに採ると、
            // record が無く、再要求が directory から読まれる）。宣言に無い identity の順は下のまま変えない。
            if (_contentLoader != null && _contentLoader.DeclaresAlreadyLoadedScene(sceneIdentify))
            {
                var declaredDescription = sceneResource.SceneAssetDescription
                    ?? throw new InvalidOperationException($"Scene reference not found: {sceneIdentify}");
                // payload の無い論理 node の判定は今と同じ順で先に置く。組は台帳経由の unload の印のまま返す（台帳に無いので unload は何もしない）。
                if (declaredDescription.Payloads.Count == 0)
                {
                    return (true, Array.Empty<GameObject>());
                }

                return await LoadThroughContentLoaderAsync(
                    sceneIdentify, new SceneLoadOptions(LoadSceneMode.Additive, activateOnLoad: true, priority: priority));
            }

#endif
            var unityScene = SceneManager.GetSceneByName(sceneIdentify);
            if (!unityScene.IsValid() || !unityScene.isLoaded)
            {
                var sceneAssetDescription = sceneResource.SceneAssetDescription;
                if (sceneAssetDescription == null)
                {
                    throw new InvalidOperationException($"Scene reference not found: {sceneIdentify}");
                }

                // Payload を持たない SceneResource は Unity シーン実体を持たない論理ノード
                // （子シーンをまとめる親グループ等）。SceneGraphValidator が空 Payload を Info 扱いで
                // 許容している（R-8）ため、ここでは Addressables ロードを行わず、SceneBase の
                // ライフサイクルだけを進める器として扱う。RootObjects は空を返す。
                if (sceneAssetDescription.Payloads.Count == 0)
                {
                    return (false, Array.Empty<GameObject>());
                }

                // sceneIdentity は呼び出し側（メソッド引数）を正とし、variant には混ぜない。
                var options = new SceneLoadOptions(LoadSceneMode.Additive, activateOnLoad: true, priority: priority);
                if (_contentLoader != null)
                {
                    return await LoadThroughContentLoaderAsync(sceneIdentify, options);
                }

                var sceneHandle = _useContentDirectory
                    ? await _assetManagement.LoadContentSceneAsync(sceneIdentify, _sceneVariant, options, CancellationToken.None)
                    : await _assetManagement.LoadSceneAsync(sceneIdentify, sceneAssetDescription, _sceneVariant, options, CancellationToken.None);
                return (true, sceneHandle.GetRootGameObjects());
            }

            return (false, unityScene.GetRootGameObjects());
        }

        /// <summary>
        /// 要求時解決の loader で Scene を読み、記録をその Scene の組に入れる。loader が拒んだ時（照合の偽、候補なし）は
        /// 例外をそのまま出し、content 入口を直接呼んで読み直さない（別の経路へ逃げない）。後始末は既存の load の失敗と同じ。
        /// </summary>
        private async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)> LoadThroughContentLoaderAsync(
            string sceneIdentify, SceneLoadOptions options)
        {
            // 記録はこの load を始めた組に入れる。await の間に組が外されても（取消・失敗の後始末）、外された組に入るだけで
            // 今の組には付かない。
            _currentScenes.TryGetValue(sceneIdentify, out var pair);

            // 起動時の表現は全 Scene に同じ値で、その表現を持たない Scene がある。directory が代わりに返す表現（Full）を
            // fallback に明示する。起動時の表現が空（指定なし）か fallback と同じ時は付けない（要求の constructor が拒む組になる）。
            var fallback = _sceneVariant.Length != 0
                           && _contentFallbackRepresentation.Length != 0
                           && !string.Equals(_sceneVariant, _contentFallbackRepresentation, StringComparison.Ordinal)
                ? _contentFallbackRepresentation
                : null;
            var request = new ContentRequest(sceneIdentify, ContentKind.Scene, _sceneVariant, fallbackRepresentation: fallback);

            // 取消は今までと同じく Unity の Scene の load に渡さない（遷移の commit の後は取り消さない設計）。
            var outcome = await _contentLoader!.LoadSceneAsync(request, options, CancellationToken.None);
            if (pair != null)
            {
                pair.ContentRecord = outcome.Record;
            }

            return (true, outcome.Handle.GetRootGameObjects());
        }

        /// <summary>
        /// 兄弟 PreLoad / UnityLoad をすべて settle してから、最初の例外だけを投げる。
        /// WhenAll だと一人が失敗した時点で他の兄弟を待たずに抜ける。
        /// </summary>
        private static async UniTask AwaitAllSettled(UniTask[] tasks, int taskCount)
        {
            Exception? first = null;
            for (var i = 0; i < taskCount; i++)
            {
                try
                {
                    await tasks[i];
                }
                catch (Exception ex)
                {
                    first ??= ex;
                }
            }

            if (first != null)
            {
                ExceptionDispatchInfo.Capture(first).Throw();
            }
        }
    }
}
