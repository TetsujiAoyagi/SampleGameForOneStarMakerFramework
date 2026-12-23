#nullable enable

namespace DebugStudio.Export.Models;

/// <summary>
/// Contract v3 の用途固有 payload（export / NDJSON / Elastic 向け）。
/// 未設定フィールドは null のまま JSON 省略される想定。
/// </summary>
public sealed class TelemetryExportPayload
{
    /// <summary>TimingMemory / Frame / EventDetail 等の shape 名。</summary>
    public string? Shape { get; init; }

    public string? TargetIdentity { get; init; }

    public string? Stage { get; init; }

    public long? ManagedBeforeBytes { get; init; }

    public long? NativeBeforeBytes { get; init; }

    public long? ManagedAfterBytes { get; init; }

    public long? NativeAfterBytes { get; init; }

    public long? ManagedDeltaBytes { get; init; }

    public long? NativeDeltaBytes { get; init; }

    public float? Fps { get; init; }

    public float? CpuMs { get; init; }

    public float? GpuMs { get; init; }

    public bool? GpuAvailable { get; init; }

    public long? ManagedBytes { get; init; }

    public long? NativeBytes { get; init; }

    public int? GcGen0Delta { get; init; }

    public int? UnityFrame { get; init; }

    public int? CameraTotalViewCount { get; init; }

    public int? CameraAdditionalViewCount { get; init; }

    public int? CameraBlendingViewCount { get; init; }

    public int? CameraMaxStackDepthTotal { get; init; }

    public long? InstanceSequence { get; init; }

    public long? ObservationMicroseconds { get; init; }

    public long? FirstFrame { get; init; }
    public long? LastFrame { get; init; }
    public int? ExpectedSlots { get; init; }
    public int? ValidSlots { get; init; }
    public int? MissingSlots { get; init; }
    public long? IntervalMicroseconds { get; init; }
    public long? MaxIntervalMicroseconds { get; init; }
    public int? FramesUnder25000 { get; init; }
    public int? FramesUnder41667 { get; init; }
    public int? FramesUnder58333 { get; init; }
    public int? FramesAtLeast58333 { get; init; }
    public long? TriggerProducerSequence { get; init; }

    public long? DetailSequence { get; init; }

    public long? Tick { get; init; }

    public long? DirectorObservationId { get; init; }

    public int? CandidateCount { get; init; }

    public int? FocusCount { get; init; }

    public int? DesiredCount { get; init; }

    public int? ReportedResidentCount { get; init; }

    public int? OutsideRetainResidentCount { get; init; }

    public int? Backlog { get; init; }

    public bool? Desired { get; init; }

    public bool? Retain { get; init; }

    public bool? ReportedResident { get; init; }

    public bool? AddPending { get; init; }

    public bool? RemovePending { get; init; }

    public bool? FullSnapshot { get; init; }

    public bool? FirstPolicyEvaluation { get; init; }

    public int? Priority { get; init; }

    public string? Outcome { get; init; }
}
