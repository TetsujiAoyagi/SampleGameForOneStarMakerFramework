#nullable enable

using System.Text.Json;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Export.Writers;
using MessagePack;

namespace DebugStudio.App.Tests;

public sealed class AssetRetentionExportTests
{
    [Fact]
    public void WireStoreAndExportPreserveAllRetentionFields()
    {
        var summary = new DebugTelemetryPayloadV1
        {
            Shape = 8, Stage = "Summary", SnapshotSequence = 23, ObservationRestarted = false,
            RegistryEntries = 4, RefCountMismatches = 0, AppOwnerRefs = 3, ManualOwnerRefs = 2,
            SceneOwnerRefs = 0, BindOwnerRefs = 75, SceneOwnerRows = 0, BindOwnerOmissionReason = "OwnerLimitExceeded",
            CacheState = "Observed", CacheEntries = 0, DirectoryState = "Observed", DirectorySessionState = "Accepting",
            AttachedSessions = 1, RegisteredSessions = 1, LiveTokens = 0, UnreleasedLayers = 2,
            PendingOperations = 0, FailedCleanups = 0, ReservationReturnConfirmed = false,
        };
        using var saved = Save(summary);
        var payload = saved.RootElement.GetProperty("payload");
        const string expected = """
            {"shape":"AssetRetention","stage":"Summary","snapshotSequence":23,"observationRestarted":false,
             "registryEntries":4,"refCountMismatches":0,"appOwnerRefs":3,"manualOwnerRefs":2,"sceneOwnerRefs":0,
             "bindOwnerRefs":75,"sceneOwnerRows":0,"bindOwnerOmissionReason":"OwnerLimitExceeded",
             "cacheState":"Observed","cacheEntries":0,"directoryState":"Observed","directorySessionState":"Accepting",
             "attachedSessions":1,"registeredSessions":1,"liveTokens":0,"unreleasedLayers":2,
             "pendingOperations":0,"failedCleanups":0,"reservationReturnConfirmed":false}
            """;
        using var expectedDoc = JsonDocument.Parse(expected);
        Assert.Equal(expectedDoc.RootElement.EnumerateObject().Count(), payload.EnumerateObject().Count());
        foreach (var field in expectedDoc.RootElement.EnumerateObject())
            Assert.Equal(field.Value.GetRawText(), payload.GetProperty(field.Name).GetRawText());
        Assert.Equal("play-session", saved.RootElement.GetProperty("sessionId").GetString());

        using var unavailable = Save(new DebugTelemetryPayloadV1
        {
            Shape = 8, Stage = "Summary", DirectoryState = "Unavailable", CacheState = "NotConfigured",
            SceneOwnerOmissionReason = "OwnerLimitExceeded", BindOwnerRows = 0,
        });
        var missing = unavailable.RootElement.GetProperty("payload");
        Assert.False(missing.TryGetProperty("liveTokens", out _));
        Assert.False(missing.TryGetProperty("attachedSessions", out _));
        Assert.False(missing.TryGetProperty("cacheEntries", out _));
        Assert.Equal(0, missing.GetProperty("bindOwnerRows").GetInt32());
        Assert.Equal("OwnerLimitExceeded", missing.GetProperty("sceneOwnerOmissionReason").GetString());

        using var owner = Save(new DebugTelemetryPayloadV1 { Shape = 8, Stage = "Scene", TargetIdentity = "Title", OwnerRefs = 1 });
        var detail = owner.RootElement.GetProperty("payload");
        Assert.Equal(1, detail.GetProperty("ownerRefs").GetInt32());
        Assert.Equal("Title", detail.GetProperty("targetIdentity").GetString());
        Assert.False(detail.TryGetProperty("registryEntries", out _));

        using var existing = Save(new DebugTelemetryPayloadV1 { Shape = 7, ExpectedSlots = 120 });
        Assert.Equal("FrameInterval", existing.RootElement.GetProperty("payload").GetProperty("shape").GetString());
        Assert.False(existing.RootElement.GetProperty("payload").TryGetProperty("liveTokens", out _));
    }

    [Fact]
    public void LoadProbeKeepsObservedZeroWhenRetainedAndSaved()
    {
        using var saved = Save(new DebugTelemetryPayloadV1
        {
            Shape = 9, Stage = "Canceled", TargetIdentity = "Title", ObservationMicroseconds = 12,
            ProbeSequence = 1, QueueMicroseconds = 0, NativeStartMicroseconds = 10,
        }, "ContentSceneLoad", "span");
        var payload = saved.RootElement.GetProperty("payload");
        Assert.Equal("LoadProbe", payload.GetProperty("shape").GetString());
        Assert.Equal(1, payload.GetProperty("probeSequence").GetInt64());
        Assert.Equal(0, payload.GetProperty("queueMicroseconds").GetInt64());
        Assert.Equal(12, payload.GetProperty("observationMicroseconds").GetInt64());
        Assert.False(payload.TryGetProperty("nativeMicroseconds", out _));
    }

    private static JsonDocument Save(DebugTelemetryPayloadV1 input, string name = "AssetRetention", string kind = "sample")
    {
        var store = new TelemetryStore(retainedCapacity: 4);
        var wire = new DebugTelemetryEnvelopeV1
        {
            Name = name, Kind = kind, SchemaVersion = 3,
            SessionId = "play-session", ProducerSequence = 1, Payload = input,
        };
        var copy = MessagePackSerializer.Deserialize<DebugTelemetryEnvelopeV1>(MessagePackSerializer.Serialize(wire));
        store.AppendTelemetry(copy);
        copy.Payload!.LiveTokens = 99;
        copy.Payload.QueueMicroseconds = 99;
        var retained = Assert.Single(store.GetTelemetrySnapshot());
        return JsonDocument.Parse(NdjsonTelemetryRecordSerializer.Serialize(TelemetryRecordExportMapper.ToExportRecord(retained)));
    }
}
