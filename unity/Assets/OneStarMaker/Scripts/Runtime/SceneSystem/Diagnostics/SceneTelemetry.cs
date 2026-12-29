#nullable enable

using System;
using System.Diagnostics;
using Cysharp.Text;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.Telemetry;

namespace OneStarMaker.Runtime.SceneSystem
{
    internal enum SceneLoadOutcome { Completed, Canceled, Failed }
    internal enum SceneUnloadOutcome { Completed, AlreadyUnloading, AlreadyDeferred, CancelRequested, Deferred, Failed }

    /// <summary>
    /// Scene の観測の組立と送出。観測だけに要る処理（時計・stage の文字列・payload・record・memory の分類）は Build で始まる
    /// method に閉じ込め、呼び手は有効性を確かめた後にだけ <see cref="Builders"/> 越しに呼ぶ。引数には素の値だけを渡す。
    /// </summary>
    internal sealed class SceneTelemetry : IScenePhaseObserver
    {
        /// <summary>点の記録の素材。Payload が null なら record の組立が既定の payload を作る。</summary>
        internal readonly struct Observation
        {
            internal readonly string Stage;
            internal readonly double ElapsedMs;
            internal readonly long StartTicks;
            internal readonly long EndTicks;
            internal readonly TelemetryPayload? Payload;
            internal readonly int? StartFrame;
            internal readonly int? EndFrame;

            internal Observation(string stage, double elapsedMs, long startTicks, long endTicks, TelemetryPayload? payload = null,
                int? startFrame = null, int? endFrame = null)
            {
                Stage = stage;
                ElapsedMs = elapsedMs;
                StartTicks = startTicks;
                EndTicks = endTicks;
                Payload = payload;
                StartFrame = startFrame;
                EndFrame = endFrame;
            }
        }

        internal readonly struct RequestStart
        {
            internal readonly long Microseconds;
            internal readonly long UtcTicks;
            internal readonly int? Frame;

            internal RequestStart(long microseconds, long utcTicks, int? frame)
            {
                Microseconds = microseconds;
                UtcTicks = utcTicks;
                Frame = frame;
            }
        }

        /// <summary>span の終わりに添える値。</summary>
        internal readonly struct SpanObservation
        {
            internal readonly Metadata Metadata;
            internal readonly TelemetryTagType? Tags;
            internal readonly TelemetryPayload Payload;

            internal SpanObservation(in Metadata metadata, TelemetryTagType? tags, in TelemetryPayload payload)
            {
                Metadata = metadata;
                Tags = tags;
                Payload = payload;
            }
        }

        internal delegate Observation PhaseBuilder(string identity, long instanceSequence, long directorObservationId,
            SceneState state, long elapsedTicks, SceneState? nextState);

        internal delegate Observation UnloadRequestBuilder(SceneUnloadOutcome outcome);

        internal delegate Observation RequestBuilder(string identity, long instanceSequence, long? directorObservationId,
            SceneAddOutcome outcome, RequestStart start);

        internal delegate TelemetryRecord RecordBuilder(TelemetryStartType name, string identity, in Observation observation,
            bool success, TelemetryLevel level, long instanceSequence);

        internal delegate SpanObservation LoadSpanBuilder(in RuntimeTelemetryMemorySnapshot before, in RuntimeTelemetryMemorySnapshot after,
            string identity, SceneLoadOutcome outcome, long instanceSequence);

        internal delegate SpanObservation UnloadSpanBuilder(in RuntimeTelemetryMemorySnapshot before, in RuntimeTelemetryMemorySnapshot after,
            string identity, SceneUnloadOutcome outcome, long instanceSequence);

        internal delegate double SpanFinisher(in TelemetrySpan? span, in Metadata metadata, bool isSuccess, TelemetryLevel level,
            TelemetryTagType? tags, in TelemetryPayload payload);

        /// <summary>
        /// 組立と span の終端の差し替え口。Director が 1 つ持ち、その Director が作る全部の観測が使う（寿命は Director と同じ）。
        /// 既定は下の Build と <see cref="AppTelemetry.FinishSpan"/>。
        /// </summary>
        internal sealed class Builders
        {
            internal PhaseBuilder Phase { get; set; } = BuildPhase;
            internal UnloadRequestBuilder UnloadRequest { get; set; } = BuildUnloadRequest;
            internal RequestBuilder Request { get; set; } = BuildRequest;
            internal RecordBuilder Record { get; set; } = BuildRecord;
            internal LoadSpanBuilder LoadSpan { get; set; } = BuildLoadSpan;
            internal UnloadSpanBuilder UnloadSpan { get; set; } = BuildUnloadSpan;
            internal SpanFinisher FinishSpan { get; set; } = AppTelemetry.FinishSpan;
            internal Func<LoadProbeTelemetry.Point> LoadProbeCapture { get; set; } = LoadProbeTelemetry.Capture;
            internal Func<long> LoadProbeClosingClock { get; set; } = LoadProbeTelemetry.ObservationMicroseconds;
        }

        private static readonly Builders s_defaultBuilders = new();

        private readonly Builders _builders;
        private readonly string _identity;
        private readonly long _instanceSequence;
        private readonly long _directorObservationId;
        private SceneLoadPeriodProbe? _loadPeriodProbe;
        private bool? _loadClosedBeforeStartForFailure;
        internal bool HasLoadPeriodStarted => _loadPeriodProbe != null && _loadPeriodProbe.HasStarted;

        internal SceneTelemetry(Builders builders, string identity, long instanceSequence, long directorObservationId)
        {
            _builders = builders;
            _identity = identity;
            _instanceSequence = instanceSequence;
            _directorObservationId = directorObservationId;
        }

        public void OnLoadStarted()
        {
            if (!AppTelemetry.IsEnabled) return;
            _loadPeriodProbe ??= new SceneLoadPeriodProbe(_identity, _instanceSequence, _directorObservationId);
            var start = _builders.LoadProbeCapture();
            _loadPeriodProbe.Start(start);
            if (_loadClosedBeforeStartForFailure is bool failureCleanup)
                _loadPeriodProbe.Closing(failureCleanup, start.Microseconds);
        }

        public void OnLoadClosing(bool failureCleanup)
        {
            if (_loadPeriodProbe == null)
            {
                _loadClosedBeforeStartForFailure = failureCleanup;
                return;
            }

            // Closing can run during a synchronized subtree change. Only sample the monotonic clock here.
            if (AppTelemetry.IsEnabled)
                _loadPeriodProbe.Closing(failureCleanup, _builders.LoadProbeClosingClock());
            else
                _loadPeriodProbe = null;
        }

        public void OnLoadEnded(bool directorClosed)
        {
            if (directorClosed)
                _loadPeriodProbe = null;
            else
                CompleteLoadPeriod(false);
        }

        private void CompleteLoadPeriod(bool stable)
        {
            var probe = _loadPeriodProbe;
            _loadPeriodProbe = null;
            if (probe != null && AppTelemetry.IsEnabled)
                probe.Complete(stable, _builders.LoadProbeCapture());
        }

        public void OnPhaseEnded(SceneState state, long elapsedTicks, SceneState? nextState)
        {
            if (nextState == SceneState.Stable)
                CompleteLoadPeriod(true);
            else if (nextState is SceneState.LoadCanceled or SceneState.PreUnloading)
                CompleteLoadPeriod(false);
            if (AppTelemetry.Level != TelemetryLevel.Verbose)
                return;

            Write(_builders, TelemetryStartType.ScenePhase, _identity,
                _builders.Phase(_identity, _instanceSequence, _directorObservationId, state, elapsedTicks, nextState),
                true, TelemetryLevel.Verbose, _instanceSequence);
        }

        /// <summary>span に観測の値を組み立てて良いか。開始済みで Off なら、値を作らずに span だけを閉じて false を返す。</summary>
        internal static bool CanBuildSpan(Builders builders, TelemetrySpan? span, bool success)
        {
            if (!span.HasValue)
                return false;
            if (AppTelemetry.IsEnabled)
                return true;

            // FinishSpan clears the current context before filtering the record. No observation
            // metadata is needed to close a span that was started before telemetry was switched off.
            builders.FinishSpan(span, default, success, TelemetryLevel.Verbose, null, default);
            return false;
        }

        internal static void Write(Builders builders, TelemetryStartType name, string identity, in Observation observation,
            bool success, TelemetryLevel level, long instanceSequence = 0)
        {
            if (!AppTelemetry.IsEnabled)
                return;

            AppTelemetry.WriteRecord(builders.Record(name, identity, observation, success, level, instanceSequence));
        }

        internal static void WriteRequest(string identity, SceneInstance? instance, SceneAddOutcome outcome, RequestStart start)
        {
            var director = instance?.Owner as SceneDirector;
            var builders = director?.TelemetryBuilders ?? s_defaultBuilders;
            var sequence = instance?.Sequence ?? 0;
            var observation = builders.Request(identity, sequence, director?.DirectorObservationId, outcome, start);
            Write(builders, TelemetryStartType.SceneRequest, identity, observation,
                outcome.Status == SceneRequestStatus.Ready, TelemetryLevel.Verbose, sequence);
        }

        internal static long ObservationMicroseconds()
            => LoadProbeTelemetry.ObservationMicroseconds();

        // ─── 組立の既定。観測の primitive はここだけに置く（位置と回数は SceneTelemetryAssemblyBoundaryTests が固定する） ───

        private static Observation BuildPhase(string identity, long instanceSequence, long directorObservationId,
            SceneState state, long elapsedTicks, SceneState? nextState)
        {
            var stableAt = state == SceneState.Initializing && nextState == SceneState.Stable
                ? ObservationMicroseconds() : (long?)null;
            var elapsedMs = elapsedTicks * 1000.0 / Stopwatch.Frequency;
            var end = DateTime.UtcNow.Ticks;
            return new Observation(state.ToString(), elapsedMs, end - (long)(elapsedMs * TimeSpan.TicksPerMillisecond), end,
                stableAt.HasValue
                    ? TelemetryPayload.ForStableBoundary(identity, instanceSequence, directorObservationId, stableAt.Value)
                    : (TelemetryPayload?)null);
        }

        /// <summary>撤去を始めなかった Remove は呼び出しの中で決着するので、elapsed は 0 とし、同じ時刻を両端に使う。</summary>
        private static Observation BuildUnloadRequest(SceneUnloadOutcome outcome)
        {
            var end = DateTime.UtcNow.Ticks;
            return new Observation(outcome.ToString(), 0, end, end);
        }

        internal static RequestStart BuildRequestStart()
            => new(ObservationMicroseconds(), DateTime.UtcNow.Ticks, UnityPlayerLoopFrameObservation.TryGetCurrentFrame());

        private static Observation BuildRequest(string identity, long instanceSequence, long? directorObservationId,
            SceneAddOutcome outcome, RequestStart start)
        {
            var endMicroseconds = ObservationMicroseconds();
            var elapsedMs = (endMicroseconds - start.Microseconds) / 1000.0;
            var end = DateTime.UtcNow.Ticks;
            var endFrame = UnityPlayerLoopFrameObservation.TryGetCurrentFrame();
            var stage = outcome.Status switch
            {
                SceneRequestStatus.Ready => "Ready",
                SceneRequestStatus.Withdrawn => "Withdrawn",
                SceneRequestStatus.Rejected => outcome.Rejection switch
                {
                    SceneRejectReason.ParentLeaving => "Rejected.ParentLeaving",
                    SceneRejectReason.ParentEnded => "Rejected.ParentEnded",
                    SceneRejectReason.DirectorClosed => "Rejected.DirectorClosed",
                    SceneRejectReason.ReleaseFailed => "Rejected.ReleaseFailed",
                    _ => "Rejected.Unknown",
                },
                _ => outcome.End?.Reason switch
                {
                    SceneEndReason.Removed => "NotReady.Removed",
                    SceneEndReason.ParentRemoved => "NotReady.ParentRemoved",
                    SceneEndReason.Withdrawn => "NotReady.Withdrawn",
                    SceneEndReason.Failed => "NotReady.Failed",
                    SceneEndReason.DirectorClosed => "NotReady.DirectorClosed",
                    SceneEndReason.ReleaseFailed => "NotReady.ReleaseFailed",
                    _ => "NotReady.Unknown",
                },
            };

            return new Observation(stage, elapsedMs, start.UtcTicks, end,
                TelemetryPayload.ForSceneRequest(identity, stage, instanceSequence, directorObservationId, endMicroseconds),
                start.Frame, endFrame);
        }

        private static TelemetryRecord BuildRecord(TelemetryStartType name, string identity, in Observation observation,
            bool success, TelemetryLevel level, long instanceSequence)
        {
            // 要求は別々の境界で観測済み。現在 frame で欠測を埋める通常の補完を通さない。
            var preserveObservedFrames = name == TelemetryStartType.SceneRequest;
            return new TelemetryRecord(
                AppTelemetry.GenerateId(), AppTelemetry.GenerateId(), -1, name,
                observation.StartTicks, observation.EndTicks, observation.ElapsedMs, success, null, level,
                new Metadata(sceneFrom: -1, sceneTo: -1),
                sessionId: preserveObservedFrames ? UnitySessionCorrelationContext.SessionId : string.Empty,
                producerSequence: preserveObservedFrames ? UnitySessionCorrelationContext.NextProducerSequence() : 0,
                unityFrameAtStart: observation.StartFrame,
                unityFrameAtEnd: observation.EndFrame,
                payload: observation.Payload
                    ?? TelemetryPayload.ForLifecycle(identity, observation.Stage).WithInstanceSequence(instanceSequence));
        }

        private static SpanObservation BuildLoadSpan(in RuntimeTelemetryMemorySnapshot before, in RuntimeTelemetryMemorySnapshot after,
            string identity, SceneLoadOutcome outcome, long instanceSequence)
        {
            var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(before, after, AppTelemetry.Thresholds);
            if (tags.HasValue) AppTelemetry.NotifyBottleneck(
                    ZString.Format(
                        "[⚠ Scene] Add memory managed={0:F1}MB native={1:F1}MB {2}",
                        RuntimeTelemetryMetadataFactory.GetManagedDeltaMb(before, after),
                        RuntimeTelemetryMetadataFactory.GetNativeDeltaMb(before, after),
                        identity));

            // Contract v3: payload に before/after/delta と targetIdentity を載せる。
            // 旧 flat ManagedMem/NativeMem は after 絶対値を併記（段階移行）。
            var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                before, after, targetIdentity: identity, stage: outcome.ToString());
            return new SpanObservation(metadata, tags, payload.WithInstanceSequence(instanceSequence));
        }

        private static SpanObservation BuildUnloadSpan(in RuntimeTelemetryMemorySnapshot before, in RuntimeTelemetryMemorySnapshot after,
            string identity, SceneUnloadOutcome outcome, long instanceSequence)
        {
            var tags = RuntimeTelemetryMetadataFactory.ClassifyMemoryDelta(before, after, AppTelemetry.Thresholds);
            // Contract v3: Unload も SceneLoad と同じ TimingMemory payload 形に揃える。
            var (metadata, payload) = RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry(
                before, after, targetIdentity: identity, stage: outcome.ToString());
            return new SpanObservation(metadata, tags, payload.WithInstanceSequence(instanceSequence));
        }
    }

    /// <summary>始めた寿命の span（SceneLoad・SceneUnload）と、始めた時の memory。水準が Off の間に始めれば Value は null。</summary>
    internal readonly struct SceneSpan
    {
        internal readonly TelemetrySpan? Value;
        internal readonly RuntimeTelemetryMemorySnapshot Before;

        internal SceneSpan(TelemetrySpan? value, in RuntimeTelemetryMemorySnapshot before)
        {
            Value = value;
            Before = before;
        }
    }

    internal delegate void RemoveSpanFinisher(
        TelemetrySpan? span, RuntimeTelemetryMemorySnapshot memBefore, SceneInstance instance, bool success);

    /// <summary>
    /// Director 1 つの、個体の寿命の観測（SceneLoad・SceneUnload の span と、撤去を始めなかった Remove の点の行）。寿命は Director と同じ。
    /// 観測の失敗は、個体の遷移と結果を変えない（記録だけする）。
    /// </summary>
    internal sealed class SceneLifetimeTelemetry
    {
        internal SceneLifetimeTelemetry(long directorObservationId)
        {
            DirectorObservationId = directorObservationId;
            FinishRemove = FinishRemoveSpan;
        }

        internal long DirectorObservationId { get; }

        /// <summary>この Director が作る全部の Scene の観測が使う組立と span の終端。</summary>
        internal SceneTelemetry.Builders Builders { get; } = new();

        /// <summary>span の前後の memory の取得。</summary>
        internal Func<RuntimeTelemetryMemorySnapshot> CaptureMemory { get; set; }
            = RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot;

        /// <summary>撤去の観測の終端。span が無い時も、撤去ごとに 1 回呼ぶ。既定は <see cref="FinishRemoveSpan"/>。</summary>
        internal RemoveSpanFinisher FinishRemove { get; set; }

        internal SceneTelemetry ObserverFor(SceneInstance instance)
            => new(Builders, instance.Identity, instance.Sequence, DirectorObservationId);

        internal SceneSpan Start(TelemetryStartType name)
        {
            var span = AppTelemetry.StartSpan(name, null);
            return new SceneSpan(span, span.HasValue ? CaptureMemory() : default);
        }

        /// <summary>撤去の観測を終える。</summary>
        internal void EndRemove(in SceneSpan span, SceneInstance instance, bool success)
        {
            try
            {
                FinishRemove(span.Value, span.Before, instance, success);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogException(ex);
            }
        }

        internal void FinishLoad(in SceneSpan span, SceneInstance instance, SceneLoadOutcome outcome, TelemetryLevel level)
        {
            try
            {
                var success = outcome == SceneLoadOutcome.Completed;
                if (!SceneTelemetry.CanBuildSpan(Builders, span.Value, success))
                    return;

                var built = Builders.LoadSpan(span.Before, CaptureMemory(), instance.Identity, outcome, instance.Sequence);
                Builders.FinishSpan(span.Value, built.Metadata, success, level, built.Tags, built.Payload);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogException(ex);
            }
        }

        /// <summary>撤去の span を閉じる。水準は、撤去の権限を最初に取った Remove の値。</summary>
        private void FinishRemoveSpan(TelemetrySpan? span, RuntimeTelemetryMemorySnapshot memBefore, SceneInstance instance, bool success)
        {
            try
            {
                if (!SceneTelemetry.CanBuildSpan(Builders, span, success))
                    return;

                var built = Builders.UnloadSpan(memBefore, CaptureMemory(), instance.Identity,
                    success ? SceneUnloadOutcome.Completed : SceneUnloadOutcome.Failed, instance.Sequence);
                Builders.FinishSpan(span, built.Metadata, success, instance.RemoveTelemetryLevel ?? TelemetryLevel.Summary,
                    built.Tags, built.Payload);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogException(ex);
            }
        }

        /// <summary>撤去を始めなかった Remove の結果を記録する（elapsed は呼び出しの中なので 0）。</summary>
        internal void WriteRemoveOutcome(SceneInstance instance, SceneUnloadOutcome outcome, TelemetryLevel level)
        {
            if (!AppTelemetry.IsEnabled)
                return;

            SceneTelemetry.Write(Builders, TelemetryStartType.SceneUnload, instance.Identity,
                Builders.UnloadRequest(outcome), true, level, instance.Sequence);
        }
    }
}
