#nullable enable

using DebugStudio.Export.Models;

namespace DebugStudio.Cli.Offline;

internal sealed record FrameCaptureSample(int Frame, long IntervalMicroseconds);
internal sealed record FrameCaptureComparison(string Status, int? Before = null, int? Overlapping = null,
    int? After = null, int? LoadStartFrame = null, int? LoadEndFrame = null);
internal sealed record FrameCaptureReport(string SessionId, long CaptureId, string Status, string? Reason = null,
    string? TargetIdentity = null, long? FirstFrame = null, long? LastFrame = null, int? ExpectedSlots = null,
    int? AcquisitionMissingSlots = null, int? SavedMissingSlots = null, long? ExactDuplicateInputRows = null,
    FrameCaptureComparison? Comparison = null, FrameCaptureSample[]? Samples = null);

internal static class FrameCaptureReader
{
    private const int CaptureSlots = 600;

    internal static FrameCaptureReport Read(TelemetryInput input, string sessionId, long captureId)
    {
        var session = input.SelectedRows.Where(row => row.Record.SessionId == sessionId);
        var samples = new SortedDictionary<int, long>();
        TelemetryExportPayload? start = null, end = null;
        string? target = null;

        FrameCaptureReport Invalid(string reason) => new(sessionId, captureId, "invalid", reason);
        foreach (var row in session)
        {
            var record = row.Record;
            if (record.TraceId != captureId)
                continue;
            if (record.Name != "FrameIntervalCapture")
                return Invalid("Unexpected telemetry name for the capture trace.");

            var payload = record.Payload;
            if (payload?.Shape != "FrameInterval" || string.IsNullOrWhiteSpace(payload.TargetIdentity) ||
                record.ProducerSequence is not > 0 || record.IsSuccess != true)
                return Invalid("Capture row has no valid payload, target or producer identity.");
            target ??= payload.TargetIdentity;
            if (target != payload.TargetIdentity)
                return Invalid("Capture targets disagree.");

            if (record.Kind == "sample" && payload.Stage == null)
            {
                if (payload.UnityFrame is not int frame || frame < 0 ||
                    payload.IntervalMicroseconds is not long elapsed || elapsed < 0 ||
                    payload.FirstFrame.HasValue || payload.LastFrame.HasValue || payload.ExpectedSlots.HasValue ||
                    payload.ValidSlots.HasValue || payload.MissingSlots.HasValue || payload.TriggerProducerSequence.HasValue)
                    return Invalid("Invalid interval sample.");
                if (!samples.TryAdd(frame, elapsed))
                    return Invalid("Multiple producer rows describe the same frame slot.");
                continue;
            }

            if (record.Kind != "event" || !ValidBoundary(payload))
                return Invalid("Invalid capture boundary.");
            if (payload.Stage == "Start")
            {
                if (start != null || captureId != record.SpanId || payload.TriggerProducerSequence is not > 0 ||
                    payload.ValidSlots.HasValue || payload.MissingSlots.HasValue)
                    return Invalid("Invalid or repeated start boundary.");
                start = payload;
            }
            else if (payload.Stage == "End")
            {
                if (end != null || payload.TriggerProducerSequence.HasValue ||
                    payload.ValidSlots is not (>= 0 and <= CaptureSlots) ||
                    payload.MissingSlots != CaptureSlots - payload.ValidSlots)
                    return Invalid("Invalid or repeated end boundary.");
                end = payload;
            }
            else
                return Invalid("Unknown capture boundary stage.");
        }

        if (start != null && end != null && (start.FirstFrame != end.FirstFrame || start.LastFrame != end.LastFrame))
            return Invalid("Capture boundaries disagree on the frame range.");

        var range = start ?? end;
        if (range != null && samples.Keys.Any(frame => frame < range.FirstFrame || frame > range.LastFrame))
            return Invalid("Sample outside the planned range.");
        if (samples.Count > CaptureSlots || (end != null && samples.Count > end.ValidSlots))
            return Invalid("More saved frame slots than acquired or planned.");

        var saved = samples.Select(pair => new FrameCaptureSample(pair.Key, pair.Value)).ToArray();
        if (start == null || end == null)
            return new(sessionId, captureId, "unknown", "Capture start or end is missing.",
                TargetIdentity: target, ExactDuplicateInputRows: input.Counts.ExactDuplicateRows,
                Comparison: new("unknown"), Samples: saved);

        int? savedMissing = end.ValidSlots - saved.Length;
        string status = end.MissingSlots == 0 && savedMissing == 0 ? "complete" : "incomplete";
        var trigger = session.FirstOrDefault(row => row.Record.ProducerSequence == start.TriggerProducerSequence)?.Record;
        return new(sessionId, captureId, status, TargetIdentity: target, FirstFrame: start.FirstFrame,
            LastFrame: start.LastFrame, ExpectedSlots: CaptureSlots, AcquisitionMissingSlots: end.MissingSlots,
            SavedMissingSlots: savedMissing, ExactDuplicateInputRows: input.Counts.ExactDuplicateRows,
            Comparison: Compare(start, trigger, saved), Samples: saved);
    }

    private static bool ValidBoundary(TelemetryExportPayload boundary) =>
        boundary.FirstFrame is >= -479 and <= int.MaxValue - 479L &&
        boundary.LastFrame == boundary.FirstFrame + CaptureSlots - 1 &&
        boundary.ExpectedSlots == CaptureSlots &&
        !boundary.IntervalMicroseconds.HasValue && !boundary.UnityFrame.HasValue;

    private static FrameCaptureComparison Compare(TelemetryExportPayload boundary, TelemetryExportRecord? trigger,
        FrameCaptureSample[] samples)
    {
        if (trigger?.Name != "SceneLoad" || trigger.Kind != "span" || trigger.IsSuccess != true ||
            trigger.Payload?.Stage != "Completed" || trigger.Payload.TargetIdentity != boundary.TargetIdentity ||
            trigger.UnityFrameAtStart is not int start || trigger.UnityFrameAtEnd is not int end ||
            start < 0 || start > end || boundary.FirstFrame != (long)end - 479 || boundary.LastFrame != (long)end + 120)
            return new("unknown");

        int before = samples.Count(sample => sample.Frame < start);
        int after = samples.Count(sample => sample.Frame > (long)end + 1);
        string status = (before > 0, after > 0) switch
        {
            (true, true) => "comparable",
            (false, true) => "no-before",
            (true, false) => "no-after",
            _ => "no-before-or-after",
        };
        return new(status, before, samples.Length - before - after, after, start, end);
    }
}
