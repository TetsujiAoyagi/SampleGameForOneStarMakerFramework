#nullable enable

using DebugStudio.Export.Models;
using DebugStudio.Export.Elastic;
using System.Text;
using System.Text.Json;

namespace DebugStudio.Export.Tests.Elastic;

/// <summary>
/// 既存 export record を壊さずに ECS-lite へ寄せるための変換を先に固定する。
/// ここでは additive migration だけを狙い、元の field 互換性は残す。
/// </summary>
public sealed class ElasticTelemetryDocumentFactoryTests
{
    [Fact]
    public void StreamingStatsUsesTypedFields()
    {
        var record = new TelemetryExportRecord
        {
            TimestampUtc = "2026-01-01T00:00:00Z", TimestampUnixTimeMilliseconds = 1,
            Stream = "telemetry", Name = "StreamingStats", Kind = "sample", ElapsedMs = 0,
            Payload = new TelemetryExportPayload { Shape = "StreamingStats", Tick = 42, Backlog = 0 },
        };

        var lines = Encoding.UTF8.GetString(ElasticBulkTelemetryNdjsonBuilder.BuildBulkPayload([record])).Split('\n');
        using var document = JsonDocument.Parse(lines[1]);
        var payload = document.RootElement.GetProperty("payload");
        Assert.Equal(42, payload.GetProperty("tick").GetInt64());
        Assert.Equal(0, payload.GetProperty("backlog").GetInt32());
        Assert.False(payload.TryGetProperty("priority", out _));
        Assert.False(document.RootElement.TryGetProperty("elapsedMs", out _));
    }

    [Fact]
    public void TelemetryRecordをEcsLite互換documentへ変換できる()
    {
        var record = new TelemetryExportRecord
        {
            TimestampUtc = "2026-04-29T01:00:02.0000000Z",
            TimestampUnixTimeMilliseconds = 1745888402000,
            Stream = "telemetry",
            Source = "debugstudio",
            Name = "load-scene",
            IsSuccess = true,
            TraceId = 10,
            SpanId = 11,
            ParentSpanId = 9,
            Tags = new[] { "CpuTimeOver", "AllocSpike" },
        };

        var document = ElasticTelemetryDocumentFactory.Create(record);

        Assert.Equal(record.TimestampUtc, document.TimestampUtc);
        Assert.Equal("telemetry", document.Stream);
        Assert.Equal("load-scene", document.Name);
        Assert.Equal("debugstudio", document.Service.Name);
        Assert.Equal("telemetry", document.Event.Category);
        Assert.Equal("load-scene", document.Event.Action);
        Assert.Equal("10", document.Trace.Id);
        Assert.Equal("11", document.Span.Id);
        Assert.Equal("9", document.Span.ParentId);
        Assert.Equal(record.Tags, document.Tags);
    }
}
