#nullable enable

using System.Text.Json;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Export.Writers;
using MessagePack;

namespace DebugStudio.App.Tests;

public sealed class FrameTelemetryExportTests
{
    [Fact]
    public void RoundTripPreservesMissingValues()
    {
        var store = new TelemetryStore(retainedCapacity: 4);
        var wire = new DebugTelemetryEnvelopeV1
        {
            Name = "FrameIntervalCapture",
            Kind = "sample",
            SchemaVersion = 3,
            EndTimestampUtcTicks = new DateTime(2026, 12, 22).Ticks,
            UnityFrameAtEnd = 1000,
            Payload = new DebugTelemetryPayloadV1
            {
                Shape = 7,
                TargetIdentity = "Cell",
                UnityFrame = 491,
                IntervalMicroseconds = 0,
            },
        };
        var copy = MessagePackSerializer.Deserialize<DebugTelemetryEnvelopeV1>(MessagePackSerializer.Serialize(wire));
        store.AppendTelemetry(copy);
        copy.Payload!.IntervalMicroseconds = null;
        copy.Payload.UnityFrame = null;

        var retained = Assert.Single(store.GetTelemetrySnapshot());
        var export = TelemetryRecordExportMapper.ToExportRecord(retained);
        using var document = JsonDocument.Parse(NdjsonTelemetryRecordSerializer.Serialize(export));
        var root = document.RootElement;
        var payload = root.GetProperty("payload");
        Assert.Equal("FrameInterval", payload.GetProperty("shape").GetString());
        Assert.Equal(1000, root.GetProperty("unityFrameAtEnd").GetInt32());
        Assert.Equal(491, payload.GetProperty("unityFrame").GetInt32());
        Assert.Equal(0, payload.GetProperty("intervalMicroseconds").GetInt64());
        Assert.False(payload.TryGetProperty("missingSlots", out _));
        Assert.False(payload.TryGetProperty("maxIntervalMicroseconds", out _));
        Assert.False(root.TryGetProperty("elapsedMs", out _));

        copy.Name = "FrameIntervalSummary";
        copy.Payload = new DebugTelemetryPayloadV1
        {
            Shape = 7, FirstFrame = 0, LastFrame = 119, ExpectedSlots = 120, ValidSlots = 0, MissingSlots = 120,
            FramesUnder25000 = 0, FramesUnder41667 = 0, FramesUnder58333 = 0, FramesAtLeast58333 = 0,
        };
        var summary = TelemetryRecordExportMapper.ToExportRecord(copy);
        using var summaryDocument = JsonDocument.Parse(NdjsonTelemetryRecordSerializer.Serialize(summary));
        var window = summaryDocument.RootElement.GetProperty("payload");
        Assert.Equal(0, window.GetProperty("firstFrame").GetInt64());
        Assert.Equal(120, window.GetProperty("missingSlots").GetInt32());
        Assert.Equal(0, window.GetProperty("framesAtLeast58333").GetInt32());
        Assert.False(window.TryGetProperty("maxIntervalMicroseconds", out _));
    }
}
