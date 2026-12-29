#nullable enable

using System;
using Microsoft.Extensions.Logging;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Logging;
using ZLogger;

namespace OneStarMaker.Foundation.Telemetry
{
    /// <summary>
    /// telemetry record を ZLogger へ流す sink。
    ///
    /// <para>
    /// 名前は既存との互換のため残しているが、責務は「手書き JSONL 出力」ではなく
    /// 「telemetry を 1 種類の ZLogger entry として流すこと」になっている。
    /// </para>
    ///
    /// <para>
    /// これにより、
    /// - rolling file 側は人間向け summary / JSON 表示
    /// - realtime stream 側は MessagePack formatter
    /// を同じ entry から分岐できる。
    /// </para>
    ///
    /// <para>
    /// Contract v3: kind / schemaVersion / payload 主要フィールドも structured property として出す。
    /// Filebeat が Unity ログを直接読む経路でも v3 契約が消えないようにする。
    /// </para>
    /// </summary>
    public sealed class JsonFileTelemetrySink : ITelemetrySink
    {
        private readonly ILogger _logger;
        private bool _disposed;

        public JsonFileTelemetrySink(ILoggerFactory loggerFactory)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            _logger = loggerFactory.CreateLogger("Telemetry");
        }

        /// <inheritdoc />
        public void Write(in TelemetryRecord record)
        {
            if (_disposed) return;

            // L0 rolling JSON でも相関値を JSON property として検索できるよう、
            // 文字列連結ではなく MEL の message-template structured logging を使う。
            // AppLoggerFactory の JSON formatter は IncludeProperties.All のため、
            // 各 placeholder は本文だけでなく独立した JSON field として永続化される。
            // telemetry の realtime transport は専用 sink が担うので、この entry 自体は
            // MessagePack formatter 側で抑止し、二重送信しない。
            var name = record.Name.ToStartTypeString();
            var kind = record.Kind.ToWireString();
            var schemaVersion = 3;
            var payloadShape = (int)record.Payload.Shape;
            var payloadTargetIdentity = record.Payload.TargetIdentity ?? string.Empty;
            var payloadStage = record.Payload.Stage ?? string.Empty;
            var payloadManagedDeltaBytes = record.Payload.HasTimingMemory ? record.Payload.ManagedDeltaBytes : 0L;
            var payloadNativeDeltaBytes = record.Payload.HasTimingMemory ? record.Payload.NativeDeltaBytes : 0L;
            var payloadFps = record.Payload.HasFrame ? record.Payload.Fps : 0f;
            var payloadCpuMs = record.Payload.HasFrame ? record.Payload.CpuMs : 0f;
            var payloadGpuAvailable = record.Payload.HasFrame && record.Payload.GpuAvailable;
            var payloadGcGen0Delta = record.Payload.HasEventDetail ? record.Payload.GcGen0Delta : 0;
            // Scene の個体の連番（SceneLoad / SceneUnload / ScenePhase）。個体を持たない記録では 0。
            var payloadInstanceSequence = record.Payload.InstanceSequence;
            int? payloadUnityFrame = record.Payload.HasEventDetail
                ? record.Payload.UnityFrame
                : record.Payload.FrameInterval.UnityFrame;
            var traceId = record.TraceId;
            var spanId = record.SpanId;
            var parentSpanId = record.ParentSpanId;
            var startTimestampUtcTicks = record.StartTimestampUtcTicks;
            var endTimestampUtcTicks = record.EndTimestampUtcTicks;
            // sample の elapsedMs=0 は意味を持たないが、ZLogger template は固定プレースホルダのため
            // 値としては残し、消費者は kind で解釈する（NDJSON export 側ではキー省略）。
            var elapsedMs = record.ElapsedMs;
            var isSuccess = record.IsSuccess;
            var telemetryLevel = (int)record.Level;
            var tagBits = record.Tags.HasValue ? (int)record.Tags.Value : -1;
            var tagNames = record.Tags.HasValue ? record.Tags.Value.ToTagString() : string.Empty;
            var cpuTime = record.MetadataValue.CpuTime;
            var gpuTime = record.MetadataValue.GpuTime;
            var managedMem = record.MetadataValue.ManagedMem;
            var nativeMem = record.MetadataValue.NativeMem;
            var sceneFrom = record.MetadataValue.SceneFrom;
            var sceneTo = record.MetadataValue.SceneTo;
            var cameraTotalViewCount = record.MetadataValue.CameraTotalViewCount;
            var cameraAdditionalViewCount = record.MetadataValue.CameraAdditionalViewCount;
            var cameraBlendingViewCount = record.MetadataValue.CameraBlendingViewCount;
            var cameraMaxStackDepthTotal = record.MetadataValue.CameraMaxStackDepthTotal;
            var cameraViewId = record.MetadataValue.CameraViewId;
            var cameraActiveCameraHash = record.MetadataValue.CameraActiveCameraHash;
            var sessionId = record.SessionId;
            var producerSequence = record.ProducerSequence;
            var unityFrameAtStart = record.UnityFrameAtStart;
            var unityFrameAtEnd = record.UnityFrameAtEnd;

            var logLevel = MapLogLevel(record.Level);
            _logger.Log(
                logLevel,
                TelemetryZLoggerConstants.EventId,
                "[Telemetry] name={Name} kind={Kind} schemaVersion={SchemaVersion} success={IsSuccess} elapsedMs={ElapsedMs} traceId={TraceId} spanId={SpanId} parentSpanId={ParentSpanId} startTimestampUtcTicks={StartTimestampUtcTicks} endTimestampUtcTicks={EndTimestampUtcTicks} telemetryLevel={TelemetryLevel} tagBits={TagBits} tagNames={TagNames} payloadShape={PayloadShape} payloadTargetIdentity={PayloadTargetIdentity} payloadStage={PayloadStage} payloadManagedDeltaBytes={PayloadManagedDeltaBytes} payloadNativeDeltaBytes={PayloadNativeDeltaBytes} payloadFps={PayloadFps} payloadCpuMs={PayloadCpuMs} payloadGpuAvailable={PayloadGpuAvailable} payloadGcGen0Delta={PayloadGcGen0Delta} payloadInstanceSequence={PayloadInstanceSequence} cpuTime={CpuTime} gpuTime={GpuTime} managedMem={ManagedMem} nativeMem={NativeMem} sceneFrom={SceneFrom} sceneTo={SceneTo} cameraTotalViewCount={CameraTotalViewCount} cameraAdditionalViewCount={CameraAdditionalViewCount} cameraBlendingViewCount={CameraBlendingViewCount} cameraMaxStackDepthTotal={CameraMaxStackDepthTotal} cameraViewId={CameraViewId} cameraActiveCameraHash={CameraActiveCameraHash} sessionId={SessionId} producerSequence={ProducerSequence} unityFrameAtStart={UnityFrameAtStart} unityFrameAtEnd={UnityFrameAtEnd} payloadObservationMicroseconds={PayloadObservationMicroseconds} payloadDetailSequence={PayloadDetailSequence} payloadTick={PayloadTick} payloadDirectorObservationId={PayloadDirectorObservationId} payloadCandidateCount={PayloadCandidateCount} payloadFocusCount={PayloadFocusCount} payloadDesiredCount={PayloadDesiredCount} payloadReportedResidentCount={PayloadReportedResidentCount} payloadOutsideRetainResidentCount={PayloadOutsideRetainResidentCount} payloadBacklog={PayloadBacklog} payloadDesired={PayloadDesired} payloadRetain={PayloadRetain} payloadReportedResident={PayloadReportedResident} payloadAddPending={PayloadAddPending} payloadRemovePending={PayloadRemovePending} payloadFullSnapshot={PayloadFullSnapshot} payloadFirstPolicyEvaluation={PayloadFirstPolicyEvaluation} payloadPriority={PayloadPriority} payloadOutcome={PayloadOutcome} payloadUnityFrame={PayloadUnityFrame} payloadFirstFrame={PayloadFirstFrame} payloadLastFrame={PayloadLastFrame} payloadExpectedSlots={PayloadExpectedSlots} payloadValidSlots={PayloadValidSlots} payloadMissingSlots={PayloadMissingSlots} payloadIntervalMicroseconds={PayloadIntervalMicroseconds} payloadMaxIntervalMicroseconds={PayloadMaxIntervalMicroseconds} payloadFramesUnder25000={PayloadFramesUnder25000} payloadFramesUnder41667={PayloadFramesUnder41667} payloadFramesUnder58333={PayloadFramesUnder58333} payloadFramesAtLeast58333={PayloadFramesAtLeast58333} payloadTriggerProducerSequence={PayloadTriggerProducerSequence}" +
                " payloadSnapshotSequence={PayloadSnapshotSequence} payloadObservationRestarted={PayloadObservationRestarted} payloadRegistryEntries={PayloadRegistryEntries} payloadRefCountMismatches={PayloadRefCountMismatches}" +
                " payloadAppOwnerRefs={PayloadAppOwnerRefs} payloadManualOwnerRefs={PayloadManualOwnerRefs} payloadSceneOwnerRefs={PayloadSceneOwnerRefs} payloadBindOwnerRefs={PayloadBindOwnerRefs}" +
                " payloadSceneOwnerRows={PayloadSceneOwnerRows} payloadBindOwnerRows={PayloadBindOwnerRows} payloadSceneOwnerOmissionReason={PayloadSceneOwnerOmissionReason} payloadBindOwnerOmissionReason={PayloadBindOwnerOmissionReason}" +
                " payloadOwnerRefs={PayloadOwnerRefs} payloadCacheState={PayloadCacheState} payloadCacheEntries={PayloadCacheEntries} payloadDirectoryState={PayloadDirectoryState}" +
                " payloadDirectorySessionState={PayloadDirectorySessionState} payloadAttachedSessions={PayloadAttachedSessions} payloadRegisteredSessions={PayloadRegisteredSessions} payloadLiveTokens={PayloadLiveTokens}" +
                " payloadUnreleasedLayers={PayloadUnreleasedLayers} payloadPendingOperations={PayloadPendingOperations} payloadFailedCleanups={PayloadFailedCleanups} payloadReservationReturnConfirmed={PayloadReservationReturnConfirmed}" +
                " payloadFramesAtLeast16667={PayloadFramesAtLeast16667} payloadFramesAtLeast33334={PayloadFramesAtLeast33334} payloadProbeSequence={PayloadProbeSequence} payloadQueueMicroseconds={PayloadQueueMicroseconds} payloadNativeStartMicroseconds={PayloadNativeStartMicroseconds} payloadNativeMicroseconds={PayloadNativeMicroseconds} payloadGateClosedUpdates={PayloadGateClosedUpdates} payloadActivatedCount={PayloadActivatedCount} payloadLoadingAfterRemovalMicroseconds={PayloadLoadingAfterRemovalMicroseconds}",
                name,
                kind,
                schemaVersion,
                isSuccess,
                elapsedMs,
                traceId,
                spanId,
                parentSpanId,
                startTimestampUtcTicks,
                endTimestampUtcTicks,
                telemetryLevel,
                tagBits,
                tagNames,
                payloadShape,
                payloadTargetIdentity,
                payloadStage,
                payloadManagedDeltaBytes,
                payloadNativeDeltaBytes,
                payloadFps,
                payloadCpuMs,
                payloadGpuAvailable,
                payloadGcGen0Delta,
                payloadInstanceSequence,
                cpuTime,
                gpuTime,
                managedMem,
                nativeMem,
                sceneFrom,
                sceneTo,
                cameraTotalViewCount,
                cameraAdditionalViewCount,
                cameraBlendingViewCount,
                cameraMaxStackDepthTotal,
                cameraViewId,
                cameraActiveCameraHash,
                sessionId,
                producerSequence,
                unityFrameAtStart,
                unityFrameAtEnd,
                record.Payload.Shape == TelemetryPayloadShape.FrameInterval
                    ? record.Payload.FrameInterval.ObservationMicroseconds
                    : record.Payload.StreamingStats.ObservationMicroseconds,
                record.Payload.StreamingStats.DetailSequence,
                record.Payload.StreamingStats.Tick,
                record.Payload.StreamingStats.DirectorObservationId,
                record.Payload.StreamingStats.CandidateCount,
                record.Payload.StreamingStats.FocusCount,
                record.Payload.StreamingStats.DesiredCount,
                record.Payload.StreamingStats.ReportedResidentCount,
                record.Payload.StreamingStats.OutsideRetainResidentCount,
                record.Payload.StreamingStats.Backlog,
                record.Payload.StreamingStats.Desired,
                record.Payload.StreamingStats.Retain,
                record.Payload.StreamingStats.ReportedResident,
                record.Payload.StreamingStats.AddPending,
                record.Payload.StreamingStats.RemovePending,
                record.Payload.StreamingStats.FullSnapshot,
                record.Payload.StreamingStats.FirstPolicyEvaluation,
                record.Payload.StreamingStats.Priority,
                record.Payload.StreamingStats.Outcome,
                payloadUnityFrame,
                record.Payload.FrameInterval.FirstFrame,
                record.Payload.FrameInterval.LastFrame,
                record.Payload.FrameInterval.ExpectedSlots,
                record.Payload.FrameInterval.ValidSlots,
                record.Payload.FrameInterval.MissingSlots,
                record.Payload.FrameInterval.IntervalMicroseconds,
                record.Payload.FrameInterval.MaxIntervalMicroseconds,
                record.Payload.FrameInterval.FramesUnder25000,
                record.Payload.FrameInterval.FramesUnder41667,
                record.Payload.FrameInterval.FramesUnder58333,
                record.Payload.FrameInterval.FramesAtLeast58333,
                record.Payload.FrameInterval.TriggerProducerSequence,
                record.Payload.AssetRetention.SnapshotSequence,
                record.Payload.AssetRetention.ObservationRestarted,
                record.Payload.AssetRetention.RegistryEntries,
                record.Payload.AssetRetention.RefCountMismatches,
                record.Payload.AssetRetention.AppOwnerRefs,
                record.Payload.AssetRetention.ManualOwnerRefs,
                record.Payload.AssetRetention.SceneOwnerRefs,
                record.Payload.AssetRetention.BindOwnerRefs,
                record.Payload.AssetRetention.SceneOwnerRows,
                record.Payload.AssetRetention.BindOwnerRows,
                record.Payload.AssetRetention.SceneOwnerOmissionReason,
                record.Payload.AssetRetention.BindOwnerOmissionReason,
                record.Payload.AssetRetention.OwnerRefs,
                record.Payload.AssetRetention.CacheState,
                record.Payload.AssetRetention.CacheEntries,
                record.Payload.AssetRetention.DirectoryState,
                record.Payload.AssetRetention.DirectorySessionState,
                record.Payload.AssetRetention.AttachedSessions,
                record.Payload.AssetRetention.RegisteredSessions,
                record.Payload.AssetRetention.LiveTokens,
                record.Payload.AssetRetention.UnreleasedLayers,
                record.Payload.AssetRetention.PendingOperations,
                record.Payload.AssetRetention.FailedCleanups,
                record.Payload.AssetRetention.ReservationReturnConfirmed,
                record.Payload.FrameInterval.FramesAtLeast16667,
                record.Payload.FrameInterval.FramesAtLeast33334,
                record.Payload.LoadProbe.ProbeSequence,
                record.Payload.LoadProbe.QueueMicroseconds,
                record.Payload.LoadProbe.NativeStartMicroseconds,
                record.Payload.LoadProbe.NativeMicroseconds,
                record.Payload.LoadProbe.GateClosedUpdates,
                record.Payload.LoadProbe.ActivatedCount,
                record.Payload.LoadProbe.LoadingAfterRemovalMicroseconds);
        }

        /// <inheritdoc />
        public void Flush()
        {
            // flush は ZLogger provider 側の責務。
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _disposed = true;
        }

        private static LogLevel MapLogLevel(TelemetryLevel telemetryLevel)
        {
            return telemetryLevel switch
            {
                TelemetryLevel.Summary => LogLevel.Information,
                TelemetryLevel.Verbose => LogLevel.Debug,
                _ => LogLevel.Trace,
            };
        }
    }
}
