#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using R3;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 中核の効果を、公開の事実へ写す: 個体・要求・撤去の結果、通知（SceneEvent）、SceneState、途中の数。
    /// 効果は中核が出した順に 1 つずつ来る。ここは写すだけで、何を進めるか・誰を閉じるかを決めない。
    /// </summary>
    /// <remarks>
    /// 効果を渡している最中の API は、中核の事実だけを書いて戻る。だから、同期に答える約束の値（IsClosing、要求の Status など）は
    /// ここでなく SceneInstance・SceneRequest が中核を直接読み、ここが書くのは「順に見える物」だけである。
    /// </remarks>
    internal sealed class SceneProjection
    {
        private readonly Subject<SceneEvent> _events;
        private readonly SceneLifetimeTelemetry _telemetry;

        /// <summary>
        /// SceneBase を持つ個体（名前ごとに 1 つ）。scope の生成で入り、名前の枠を空けた時に外れる。解放に失敗した個体は、閉鎖まで残る。
        /// </summary>
        private readonly Dictionary<string, SceneNode> _scopes = new(StringComparer.Ordinal);

        /// <summary>隔離した名前の、解放の例外。</summary>
        private readonly Dictionary<int, Exception> _quarantined = new();

        /// <summary>ログした生成の失敗（例外ごとに 1 回）。例外を保持しない。</summary>
        private readonly ConditionalWeakTable<Exception, string> _loggedFailures = new();

        private bool _closed;

        internal SceneProjection(Subject<SceneEvent> events, SceneLifetimeTelemetry telemetry)
        {
            _events = events;
            _telemetry = telemetry;
        }

        /// <summary>終わっていない個体の数。</summary>
        internal int LiveInstanceCount { get; private set; }

        /// <summary>決着していない要求の数。</summary>
        internal int OpenRequestCount { get; private set; }

        /// <summary>決着していない撤去の数。</summary>
        internal int OpenRemovalCount { get; private set; }

        /// <summary>scope の生成を終え、終わっておらず、閉じているか Stable でない個体の数。</summary>
        internal int InTransitionCount { get; private set; }

        internal IReadOnlyDictionary<string, SceneNode> Scopes => _scopes;

        internal SceneNode? FindScope(string identity) => _scopes.TryGetValue(identity, out SceneNode? node) ? node : null;

        internal Exception? QuarantineOf(int name) => _quarantined.TryGetValue(name, out Exception? failure) ? failure : null;

        /// <summary>以後、通知と失敗のログを出さない。決着は渡し切る。</summary>
        internal void BeginClose() => _closed = true;

        /// <summary>閉鎖で SceneBase を全部破棄した後に、名前の写しを空にする（決着の継続が、破棄した個体を見つけないように）。</summary>
        internal void ForgetScopes()
        {
            _scopes.Clear();
            _quarantined.Clear();
        }

        internal void InstanceCreated() => LiveInstanceCount++;

        /// <summary>SceneBase が個体に付いた。</summary>
        internal void ScopeOpened(SceneNode node)
        {
            if (_closed || node.Lifecycle == null)
            {
                return;
            }

            SceneTelemetry observer = _telemetry.ObserverFor(node.Instance);
            node.Lifecycle.PhaseObserver = observer;
            node.Instance.PhaseObserver = observer;
            _scopes[node.Instance.Identity] = node;
            UpdateTransition(node);
        }

        internal void Apply(in KernelEffect e, SceneNode node)
        {
            switch (e.Kind)
            {
                case KernelEffectKind.StateChanged:
                    ApplyState(node, e.State);
                    break;
                case KernelEffectKind.Added:
                    if (node.Scene != null)
                    {
                        node.Instance.PublishService(node.Scene);
                        Notify(SceneEventType.Added, node, SceneState.Stable, node.Lifecycle!.LastPhaseElapsedMs);
                    }

                    break;
                case KernelEffectKind.InstanceReady:
                    node.Instance.FixReady();
                    Notify(SceneEventType.Ready, node, SceneState.Stable, 0);
                    FinishLoadSpan(node, SceneLoadOutcome.Completed);
                    node.Instance.PublishReady();
                    break;
                case KernelEffectKind.InstanceClosed:
                    ApplyClosed(node, e);
                    break;
                case KernelEffectKind.NameQuarantined:
                    ApplyQuarantined(node);
                    break;
                case KernelEffectKind.SlotReleased:
                    if (ReferenceEquals(FindScope(node.Instance.Identity), node))
                    {
                        _scopes.Remove(node.Instance.Identity);
                    }

                    break;
                case KernelEffectKind.InstanceEnded:
                    ApplyEnded(node, e.EndReason);
                    break;
                case KernelEffectKind.LateFailureRecorded:
                    ApplyLateFailure(node, e.Stage);
                    break;
                case KernelEffectKind.CleanupFailureRecorded:
                    if (!_closed && node.FailureOf(e.Stage) is { } cleanup)
                    {
                        SceneStageRunner.LogCleanupFailure(node.Instance, StageName(e.Stage), cleanup);
                    }

                    break;
            }
        }

        private void ApplyState(SceneNode node, SceneState state)
        {
            if (state == SceneState.PreUnloading)
            {
                node.LeftThroughLogic = true;
            }

            if (node.Lifecycle == null)
            {
                return; // factory が失敗した個体。状態を持つ SceneBase が無い。
            }

            node.Lifecycle.TransitionTo(state);
            UpdateTransition(node);
            Notify(SceneEventType.StateChanged, node, state, node.Lifecycle.LastPhaseElapsedMs);
        }

        // ── 閉じる・終わる ──

        private void ApplyClosed(SceneNode node, in KernelEffect e)
        {
            SceneInstance instance = node.Instance;
            node.ShownClosed = true;
            UpdateTransition(node);
            if (e.CloseReason == KernelCloseReason.Failed)
            {
                var origin = (SceneNode)e.FailureOrigin!.External!;
                if (e.Stage == KernelStage.None)
                {
                    // 段の失敗でない: 隔離された名前の後ろで待っていた。失敗でなく、解放の例外を持つ。
                    instance.BlockedBy = QuarantineOf(e.FailureOrigin.Name);
                }
                else
                {
                    instance.Failure = origin.FailureOf(e.Stage);
                    ReportFailure(node, instance.Failure);
                }
            }
            else if (e.CloseReason == KernelCloseReason.Removed && node.ShownRemoveDeferred && node.UnloadSpan == null && !_closed)
            {
                // 遅らせた Remove が、ここで効いた。
                node.UnloadSpan = _telemetry.Start(TelemetryStartType.SceneUnload);
            }

            instance.EndPublication(e.ClosureRoot!.Closed == KernelCloseReason.Failed);
        }

        /// <summary>
        /// 定義の持ち物の逐次の子は誰も待たないので、失敗をここでログする。要求された個体と、子孫への要求が作った祖先の失敗は、
        /// 片付けが終わった時に 1 回ログする。
        /// </summary>
        private void ReportFailure(SceneNode node, Exception? failure)
        {
            if (failure == null || _closed)
            {
                return;
            }

            if (node.Add == null && node.Resource.LoadType == LoadType.IncrementalAlways)
            {
                _loggedFailures.GetValue(failure, static _ => string.Empty);
                Debug.LogError($"[SceneDirector] Incremental load failed: {node.Instance.Identity}: {failure}");
            }
        }

        private void ApplyQuarantined(SceneNode node)
        {
            Exception failure = node.FailureOf(KernelStage.PhysicalUnload) ?? node.FailureOf(KernelStage.ScopeRelease)
                ?? new InvalidOperationException("Releasing scene '" + node.Instance.Identity + "' failed.");
            _quarantined.TryAdd(node.Facts.Name, failure);
            node.Instance.ReleaseFailure = failure;
            for (SceneInstance? above = node.Instance; above != null; above = above.ParentCore)
            {
                above.AddReleaseFailure(node.Instance);
            }

            if (!_closed)
            {
                Debug.LogException(failure);
            }
        }

        private void ApplyEnded(SceneNode node, KernelEndReason reason)
        {
            SceneInstance instance = node.Instance;
            node.ShownEnded = true;
            LiveInstanceCount--;
            UpdateTransition(node);
            instance.FixEnd(EndReasonOf(reason));
            if (reason != KernelEndReason.ReleaseFailed && reason != KernelEndReason.Disposed && node.Lifecycle != null)
            {
                Notify(node.LeftThroughLogic ? SceneEventType.Removed : SceneEventType.CancelCleanedUp, node,
                    node.LeftThroughLogic ? SceneState.AfterUnloading : SceneState.LoadCanceled, node.Lifecycle.LastPhaseElapsedMs);
            }

            if (node.OpenRequests > 0 || node.RequestedBelow)
            {
                LogFailureOnce(instance.Failure); // 計測の受け手の例外より先に、元の失敗を出す。
            }

            FinishLoadSpan(node, instance.Failure != null || instance.BlockedBy != null ? SceneLoadOutcome.Failed : SceneLoadOutcome.Canceled);
            if (node.UnloadSpan is { } unload)
            {
                node.UnloadSpan = null;
                _telemetry.EndRemove(unload, instance, reason != KernelEndReason.Disposed && instance.ReleaseFailures.Count == 0);
            }

            instance.PublishEnd();
        }

        private void ApplyLateFailure(SceneNode node, KernelStage stage)
        {
            // 閉じた後に取消で戻るのは、正しい hook の終わり方である。ほかの失敗も、もうどの結果も変えないので警告に留める。
            if (_closed || node.FailureOf(stage) is not { } late || late is OperationCanceledException)
            {
                return;
            }

            Debug.LogWarning(
                $"[SceneDirector] Late failure: {StageName(stage)} of {node.Instance.Identity} (instance {node.Instance.Sequence}) threw "
                + $"after the instance was closed; the results do not change: {late}");
        }

        private static string StageName(KernelStage stage) => stage switch
        {
            KernelStage.ScopeCreate => "the scene factory",
            KernelStage.PreLoad => "OnPreLoadedImpl",
            KernelStage.PhysicalLoad => "the scene load",
            KernelStage.Logic => "OnLoadedImpl",
            KernelStage.ViewIn => "ViewIn",
            KernelStage.Stabled => "OnStabledImpl",
            KernelStage.ViewOut => "ViewOut",
            KernelStage.LogicExit => "OnPreUnLoadedImpl",
            KernelStage.PreLoadExit => "OnAfterUnLoadedImpl",
            _ => "a stage",
        };

        private void FinishLoadSpan(SceneNode node, SceneLoadOutcome outcome)
        {
            if (node.LoadSpan is { } span)
            {
                node.LoadSpan = null;
                _telemetry.FinishLoad(span, node.Instance, outcome, node.CreatedBy!.TelemetryLevel);
            }
        }

        // ── 要求 ──

        /// <summary>要求の参照を作った。取り下げの token は、呼び手（Host）がこの後で登録する。</summary>
        internal void RequestAccepted(SceneNode node, KernelRequest facts)
        {
            OpenRequestCount++;
            node.OpenRequests++;
            for (SceneNode? above = node.Parent; above != null; above = above.Parent)
            {
                above.OpenRequests++;
                above.RequestedBelow = true;
            }

            if (ReferenceEquals(node.CreatedBy, facts.Tag))
            {
                node.LoadSpan = _telemetry.Start(TelemetryStartType.SceneLoad);
            }
        }

        internal void RequestSettled(SceneNode node, KernelRequest facts)
        {
            var request = (SceneRequest)facts.External!;
            OpenRequestCount--;
            for (SceneNode? at = node; at != null; at = at.Parent)
            {
                at.OpenRequests--;
            }

            SceneAddOutcome outcome = OutcomeOf(node, facts.Outcome);
            request.Fix(outcome);
            request.Registration.Dispose();
            if (outcome.End is { Reason: SceneEndReason.Failed } end)
            {
                LogFailureOnce(end.Failure);
            }

            request.Publish();
        }

        private static SceneAddOutcome OutcomeOf(SceneNode node, in KernelRequestOutcome outcome)
        {
            SceneInstance instance = node.Instance;
            switch (outcome.Kind)
            {
                case KernelRequestOutcomeKind.Ready:
                    return SceneAddOutcome.Ready(instance);
                case KernelRequestOutcomeKind.Withdrawn:
                    return SceneAddOutcome.Withdrawn(instance);
                case KernelRequestOutcomeKind.Disposed:
                    return SceneAddOutcome.NotReady(instance, new SceneEnd(SceneEndReason.DirectorClosed, false, null), null);
                default:
                    bool failed = outcome.Reason == KernelCloseReason.Failed;
                    return SceneAddOutcome.NotReady(instance,
                        new SceneEnd(CloseReasonOf(outcome.Reason), false, failed ? instance.Failure : null),
                        outcome.ReleaseFailed ? instance.ReleaseFailure : failed ? instance.BlockedBy : null);
            }
        }

        // ── 撤去 ──

        internal void RemovalAccepted(SceneNode node, KernelRemoveHandling handling)
        {
            OpenRemovalCount++;
            SceneInstance instance = node.Instance;
            // SceneBase の無い個体の撤去は行を書かない（始まった仕事が無い）。
            bool observed = !_closed && node.Lifecycle != null;
            switch (handling)
            {
                case KernelRemoveHandling.Closed:
                    if (observed)
                    {
                        node.UnloadSpan = _telemetry.Start(TelemetryStartType.SceneUnload);
                    }

                    break;
                case KernelRemoveHandling.ClosedDuringPreLoad:
                    WriteOutcome(SceneUnloadOutcome.CancelRequested, OwnLevel());
                    break;
                case KernelRemoveHandling.Deferred:
                    node.ShownRemoveDeferred = true;
                    EndPublicationBelow(node);
                    WriteOutcome(SceneUnloadOutcome.Deferred, OwnLevel());
                    break;
                case KernelRemoveHandling.AlreadyDeferred:
                    WriteOutcome(SceneUnloadOutcome.AlreadyDeferred, TelemetryLevel.Verbose);
                    break;
                case KernelRemoveHandling.AlreadyClosed:
                    WriteOutcome(SceneUnloadOutcome.AlreadyUnloading, TelemetryLevel.Verbose);
                    break;
            }

            TelemetryLevel OwnLevel() => instance.RemoveTelemetryLevel ?? TelemetryLevel.Summary;

            void WriteOutcome(SceneUnloadOutcome outcome, TelemetryLevel at)
            {
                if (observed)
                {
                    _telemetry.WriteRemoveOutcome(instance, outcome, at);
                }
            }
        }

        /// <summary>遅らせた Remove は、受理した時に、部分木の全部の合流と service の公開を終える（閉じる効果は後で来る）。</summary>
        private static void EndPublicationBelow(SceneNode node)
        {
            node.Instance.EndPublication(false);
            foreach (KernelInstance child in node.Facts.Children)
            {
                if (child.External is SceneNode below)
                {
                    EndPublicationBelow(below);
                }
            }
        }

        internal void RemovalSettled(SceneNode node, KernelRemoval facts)
        {
            OpenRemovalCount--;
            var removal = (SceneRemoval)facts.External!;
            if (facts.Outcome.Abandoned)
            {
                // 実体と資源がまだ残りうる。撤去の成功に見せない。
                removal.Fail(new InvalidOperationException(
                    "The removal of scene '" + node.Instance.Identity + "' was abandoned before the instance ended."));
                return;
            }

            CompleteRemoval(node.Instance, removal);
        }

        /// <summary>終わった個体が持つ値から、撤去の結果を作る。</summary>
        internal static void CompleteRemoval(SceneInstance instance, SceneRemoval removal)
        {
            SceneEnd end = instance.End!.Value;
            if (end.Reason == SceneEndReason.DirectorClosed)
            {
                removal.CompleteClosed();
            }
            else if (instance.ReleaseFailures.Count == 0)
            {
                removal.Complete(end);
            }
            else
            {
                removal.Fail(new SceneReleaseFailedException(
                    end, instance.ReleaseFailures, ((SceneInstance)instance.ReleaseFailures[0]).ReleaseFailure));
            }
        }

        private static SceneEndReason CloseReasonOf(KernelCloseReason reason) => reason switch
        {
            KernelCloseReason.Removed => SceneEndReason.Removed,
            KernelCloseReason.ParentClosed => SceneEndReason.ParentRemoved,
            KernelCloseReason.Withdrawn => SceneEndReason.Withdrawn,
            KernelCloseReason.Failed => SceneEndReason.Failed,
            _ => SceneEndReason.None,
        };

        private static SceneEndReason EndReasonOf(KernelEndReason reason) => reason switch
        {
            KernelEndReason.Removed => SceneEndReason.Removed,
            KernelEndReason.ParentClosed => SceneEndReason.ParentRemoved,
            KernelEndReason.Withdrawn => SceneEndReason.Withdrawn,
            KernelEndReason.Failed => SceneEndReason.Failed,
            KernelEndReason.ReleaseFailed => SceneEndReason.ReleaseFailed,
            KernelEndReason.Disposed => SceneEndReason.DirectorClosed,
            _ => SceneEndReason.None,
        };

        /// <summary>途中の数を増減する唯一の所。</summary>
        private void UpdateTransition(SceneNode node)
        {
            bool now = node.Lifecycle != null && !node.ShownEnded
                && (node.ShownClosed || node.Lifecycle.State != SceneState.Stable);
            if (now != node.CountedInTransition)
            {
                node.CountedInTransition = now;
                InTransitionCount += now ? 1 : -1;
            }
        }

        /// <summary>必須の子の失敗は親の失敗でもある。同じ例外を複数の個体の失敗として報告しても、ログは 1 回。</summary>
        private void LogFailureOnce(Exception? failure)
        {
            if (failure != null && !_closed && !_loggedFailures.TryGetValue(failure, out _))
            {
                _loggedFailures.Add(failure, string.Empty);
                Debug.LogException(failure);
            }
        }

        /// <summary>通知の受け手の例外で、個体の終わりと決着を止めない。</summary>
        private void Notify(SceneEventType type, SceneNode node, SceneState state, long elapsedMs)
        {
            if (_closed)
            {
                return;
            }

            try
            {
                _events.OnNext(new SceneEvent(type, node.Instance.Identity, state, elapsedMs, node.Instance));
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }
}
