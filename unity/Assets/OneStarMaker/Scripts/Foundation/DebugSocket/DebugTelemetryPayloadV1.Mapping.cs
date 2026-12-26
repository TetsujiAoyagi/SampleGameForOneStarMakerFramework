#nullable enable

using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Foundation.DebugSocket
{
    /// <summary>
    /// 内部 TelemetryPayload → wire DTO の写像（手書き partial）。
    /// </summary>
    public sealed partial class DebugTelemetryPayloadV1
    {
        /// <summary>
        /// 内部 payload から wire DTO を構築する。Shape=None なら null（キー省略相当）。
        /// </summary>
        public static DebugTelemetryPayloadV1? FromPayload(in TelemetryPayload payload)
        {
            switch (payload.Shape)
            {
                case TelemetryPayloadShape.LoadProbe:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.LoadProbe,
                        TargetIdentity = payload.TargetIdentity,
                        Stage = payload.Stage,
                        InstanceSequence = payload.InstanceSequence == 0 ? null : payload.InstanceSequence,
                        ObservationMicroseconds = payload.StreamingStats.ObservationMicroseconds,
                        DirectorObservationId = payload.StreamingStats.DirectorObservationId,
                        ProbeSequence = payload.LoadProbe.ProbeSequence,
                        QueueMicroseconds = payload.LoadProbe.QueueMicroseconds,
                        NativeStartMicroseconds = payload.LoadProbe.NativeStartMicroseconds,
                        NativeMicroseconds = payload.LoadProbe.NativeMicroseconds,
                        GateClosedUpdates = payload.LoadProbe.GateClosedUpdates,
                        ActivatedCount = payload.LoadProbe.ActivatedCount,
                        LoadingAfterRemovalMicroseconds = payload.LoadProbe.LoadingAfterRemovalMicroseconds,
                    };
                case TelemetryPayloadShape.Lifecycle:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.Lifecycle,
                        TargetIdentity = payload.TargetIdentity,
                        Stage = payload.Stage,
                        // Scene の個体の連番。個体を持たない記録（0）ではキーを省略する。
                        InstanceSequence = payload.InstanceSequence > 0 ? payload.InstanceSequence : null,
                        DirectorObservationId = payload.StreamingStats.DirectorObservationId,
                        ObservationMicroseconds = payload.StreamingStats.ObservationMicroseconds,
                    };

                case TelemetryPayloadShape.AssetRetention:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.AssetRetention,
                        TargetIdentity = payload.TargetIdentity,
                        Stage = payload.Stage,
                        SnapshotSequence = payload.AssetRetention.SnapshotSequence,
                        ObservationRestarted = payload.AssetRetention.ObservationRestarted,
                        RegistryEntries = payload.AssetRetention.RegistryEntries,
                        RefCountMismatches = payload.AssetRetention.RefCountMismatches,
                        AppOwnerRefs = payload.AssetRetention.AppOwnerRefs,
                        ManualOwnerRefs = payload.AssetRetention.ManualOwnerRefs,
                        SceneOwnerRefs = payload.AssetRetention.SceneOwnerRefs,
                        BindOwnerRefs = payload.AssetRetention.BindOwnerRefs,
                        SceneOwnerRows = payload.AssetRetention.SceneOwnerRows,
                        BindOwnerRows = payload.AssetRetention.BindOwnerRows,
                        SceneOwnerOmissionReason = payload.AssetRetention.SceneOwnerOmissionReason,
                        BindOwnerOmissionReason = payload.AssetRetention.BindOwnerOmissionReason,
                        OwnerRefs = payload.AssetRetention.OwnerRefs,
                        CacheState = payload.AssetRetention.CacheState,
                        CacheEntries = payload.AssetRetention.CacheEntries,
                        DirectoryState = payload.AssetRetention.DirectoryState,
                        DirectorySessionState = payload.AssetRetention.DirectorySessionState,
                        AttachedSessions = payload.AssetRetention.AttachedSessions,
                        RegisteredSessions = payload.AssetRetention.RegisteredSessions,
                        LiveTokens = payload.AssetRetention.LiveTokens,
                        UnreleasedLayers = payload.AssetRetention.UnreleasedLayers,
                        PendingOperations = payload.AssetRetention.PendingOperations,
                        FailedCleanups = payload.AssetRetention.FailedCleanups,
                        ReservationReturnConfirmed = payload.AssetRetention.ReservationReturnConfirmed,
                    };
                case TelemetryPayloadShape.FrameInterval:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.FrameInterval,
                        TargetIdentity = payload.TargetIdentity,
                        Stage = payload.Stage,
                        UnityFrame = payload.FrameInterval.UnityFrame,
                        FirstFrame = payload.FrameInterval.FirstFrame,
                        LastFrame = payload.FrameInterval.LastFrame,
                        ExpectedSlots = payload.FrameInterval.ExpectedSlots,
                        ValidSlots = payload.FrameInterval.ValidSlots,
                        MissingSlots = payload.FrameInterval.MissingSlots,
                        IntervalMicroseconds = payload.FrameInterval.IntervalMicroseconds,
                        MaxIntervalMicroseconds = payload.FrameInterval.MaxIntervalMicroseconds,
                        FramesUnder25000 = payload.FrameInterval.FramesUnder25000,
                        FramesUnder41667 = payload.FrameInterval.FramesUnder41667,
                        FramesUnder58333 = payload.FrameInterval.FramesUnder58333,
                        FramesAtLeast58333 = payload.FrameInterval.FramesAtLeast58333,
                        FramesAtLeast16667 = payload.FrameInterval.FramesAtLeast16667,
                        FramesAtLeast33334 = payload.FrameInterval.FramesAtLeast33334,
                        ObservationMicroseconds = payload.FrameInterval.ObservationMicroseconds,
                        TriggerProducerSequence = payload.FrameInterval.TriggerProducerSequence,
                    };
                case TelemetryPayloadShape.StreamingStats:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.StreamingStats,
                        TargetIdentity = payload.TargetIdentity,
                        Stage = payload.Stage,
                        InstanceSequence = payload.InstanceSequence > 0 ? payload.InstanceSequence : null,
                        ObservationMicroseconds = payload.StreamingStats.ObservationMicroseconds,
                        DetailSequence = payload.StreamingStats.DetailSequence,
                        Tick = payload.StreamingStats.Tick,
                        DirectorObservationId = payload.StreamingStats.DirectorObservationId,
                        CandidateCount = payload.StreamingStats.CandidateCount,
                        FocusCount = payload.StreamingStats.FocusCount,
                        DesiredCount = payload.StreamingStats.DesiredCount,
                        ReportedResidentCount = payload.StreamingStats.ReportedResidentCount,
                        OutsideRetainResidentCount = payload.StreamingStats.OutsideRetainResidentCount,
                        Backlog = payload.StreamingStats.Backlog,
                        Desired = payload.StreamingStats.Desired,
                        Retain = payload.StreamingStats.Retain,
                        ReportedResident = payload.StreamingStats.ReportedResident,
                        AddPending = payload.StreamingStats.AddPending,
                        RemovePending = payload.StreamingStats.RemovePending,
                        FullSnapshot = payload.StreamingStats.FullSnapshot,
                        FirstPolicyEvaluation = payload.StreamingStats.FirstPolicyEvaluation,
                        Priority = payload.StreamingStats.Priority,
                        Outcome = payload.StreamingStats.Outcome,
                    };

                case TelemetryPayloadShape.TimingMemory:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.TimingMemory,
                        TargetIdentity = payload.TargetIdentity,
                        Stage = payload.Stage,
                        ManagedBeforeBytes = payload.ManagedBeforeBytes,
                        NativeBeforeBytes = payload.NativeBeforeBytes,
                        ManagedAfterBytes = payload.ManagedAfterBytes,
                        NativeAfterBytes = payload.NativeAfterBytes,
                        ManagedDeltaBytes = payload.ManagedDeltaBytes,
                        NativeDeltaBytes = payload.NativeDeltaBytes,
                        InstanceSequence = payload.InstanceSequence > 0 ? payload.InstanceSequence : null,
                    };

                case TelemetryPayloadShape.Frame:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.Frame,
                        Fps = payload.Fps,
                        CpuMs = payload.CpuMs,
                        // GPU 非対応時はキーごと省略（0 埋め禁止）
                        GpuMs = payload.GpuAvailable ? payload.GpuMs : null,
                        GpuAvailable = payload.GpuAvailable,
                        ManagedBytes = payload.ManagedBytes,
                        NativeBytes = payload.NativeBytes,
                    };

                case TelemetryPayloadShape.EventDetail:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.EventDetail,
                        // UiCost 等で Gc 差分が無いときはキー省略（0 を根拠値と誤読させない）
                        GcGen0Delta = payload.GcGen0Delta > 0 ? payload.GcGen0Delta : null,
                        UnityFrame = payload.UnityFrame,
                    };

                case TelemetryPayloadShape.CameraCounters:
                    return new DebugTelemetryPayloadV1
                    {
                        Shape = (byte)TelemetryPayloadShape.CameraCounters,
                        CameraTotalViewCount = payload.CameraTotalViewCount,
                        CameraAdditionalViewCount = payload.CameraAdditionalViewCount,
                        CameraBlendingViewCount = payload.CameraBlendingViewCount,
                        CameraMaxStackDepthTotal = payload.CameraMaxStackDepthTotal,
                    };

                default:
                    return null;
            }
        }
    }
}
