#nullable enable

using System;
using System.Collections.Generic;
using MessagePack;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Tests.Foundation
{
    /// <summary>
    /// telemetry envelope の wire roundtrip で field が欠落しないことを検証する。
    ///
    /// <para>
    /// scene 系と camera 系の field は互いに独立しており、
    /// 片方だけを持つ record を通しても他方が勝手に埋まらないことを含む。
    /// </para>
    /// </summary>
    [TestFixture]
    public sealed class TelemetryEnvelopeRoundtripTests
    {
        private const long TraceId = unchecked((long)0x1234567890ABCDEF);
        private const long SpanId = unchecked((long)0xFEDCBA0987654321);
        private const long ParentSpanId = unchecked((long)0x1111222233334444);
        private const long StartTicks = 638_000_000_000_000_000;
        private const long EndTicks = 638_000_000_001_000_000;
        private const double ElapsedMs = 42.75;

        [Test]
        public void StreamingStatsOptionalFieldsRoundtrip()
        {
            var record = new TelemetryRecord(TraceId, SpanId, ParentSpanId, TelemetryStartType.StreamingStats,
                StartTicks, EndTicks, 0, true, null, TelemetryLevel.Verbose, new Metadata(),
                payload: TelemetryPayload.ForStreamingStats("Cell", "AddIssued",
                    new StreamingStatsFields(observationMicroseconds: 0, detailSequence: 1, tick: 1, priority: 0)));
            var framed = DebugSocketProtocol.SerializeMessage(DebugSocketMessageType.Telemetry, DebugTelemetryEnvelopeV1.FromRecord(record));
            Assert.IsTrue(DebugSocketProtocol.TryDeserializeEnvelope(framed, out var decoded));
            Assert.IsTrue(DebugSocketProtocol.TryDeserializePayload(decoded!, out DebugTelemetryEnvelopeV1? result));
            Assert.AreEqual("StreamingStats", result!.Name);
            Assert.AreEqual("event", result.Kind);
            Assert.AreEqual(0, result.Payload!.ObservationMicroseconds);
            Assert.AreEqual(0, result.Payload.Priority);
            Assert.IsNull(result.Payload.DirectorObservationId);
            Assert.IsNull(result.Payload.InstanceSequence);
            Assert.IsNull(result.Payload.AddPending);

            // A positional reader that only knows keys 0–21 must be able to skip the tail.
            var legacy = new MessagePackReader(MessagePackSerializer.Serialize(result.Payload));
            var length = legacy.ReadArrayHeader();
            Assert.Greater(length, 22);
            Assert.AreEqual(6, legacy.ReadByte());
            Assert.AreEqual("Cell", legacy.ReadString());
            Assert.AreEqual("AddIssued", legacy.ReadString());
            for (var key = 3; key < length; key++)
                legacy.Skip();
            Assert.IsTrue(legacy.End);
        }

        [Test]
        public void LoadProbeOptionalFieldsRoundtrip()
        {
            var payload = TelemetryPayload.ForLoadProbe("Cell", "Loading",
                new LoadProbeFields(probeSequence: 0, queueMicroseconds: 0,
                    nativeStartMicroseconds: null, nativeMicroseconds: 0,
                    gateClosedUpdates: 0, activatedCount: null,
                    loadingAfterRemovalMicroseconds: null), observationMicroseconds: 0);
            var wire = DebugTelemetryPayloadV1.FromPayload(payload);
            Assert.NotNull(wire);

            var decoded = MessagePackSerializer.Deserialize<DebugTelemetryPayloadV1>(
                MessagePackSerializer.Serialize(wire));
            Assert.AreEqual((byte)TelemetryPayloadShape.LoadProbe, decoded.Shape);
            Assert.AreEqual("Cell", decoded.TargetIdentity);
            Assert.AreEqual("Loading", decoded.Stage);
            Assert.AreEqual(0, decoded.ObservationMicroseconds);
            Assert.AreEqual(0, decoded.QueueMicroseconds);
            Assert.AreEqual(0, decoded.NativeMicroseconds);
            Assert.AreEqual(0, decoded.GateClosedUpdates);
            Assert.AreEqual(0, decoded.ProbeSequence);
            Assert.IsNull(decoded.NativeStartMicroseconds);
            Assert.IsNull(decoded.ActivatedCount);
            Assert.IsNull(decoded.LoadingAfterRemovalMicroseconds);

            var old = new object?[79];
            old[0] = (byte)TelemetryPayloadShape.LoadProbe;
            old[1] = "Cell";
            old[2] = "Loading";
            old[22] = 0L;
            var legacy = MessagePackSerializer.Deserialize<DebugTelemetryPayloadV1>(
                MessagePackSerializer.Serialize(old));
            Assert.AreEqual(0, legacy.ObservationMicroseconds);
            Assert.IsNull(legacy.ProbeSequence);
            Assert.IsNull(legacy.QueueMicroseconds);
            Assert.IsNull(legacy.NativeStartMicroseconds);
            Assert.IsNull(legacy.NativeMicroseconds);
            Assert.IsNull(legacy.GateClosedUpdates);
            Assert.IsNull(legacy.ActivatedCount);
            Assert.IsNull(legacy.LoadingAfterRemovalMicroseconds);
        }

        [Test]
        public void AssetRetentionOptionalFieldsRoundtrip()
        {
            var observed = new AssetRetentionFields(snapshotSequence: 1, observationRestarted: true,
                directoryState: "Observed", liveTokens: 0, pendingOperations: 0, failedCleanups: 0,
                reservationReturnConfirmed: false);
            var zero = Roundtrip(null, "Summary", observed);
            Assert.AreEqual(0, zero.LiveTokens);
            Assert.AreEqual(0, zero.PendingOperations);
            Assert.AreEqual(0, zero.FailedCleanups);
            Assert.AreEqual(false, zero.ReservationReturnConfirmed);
            Assert.IsNull(zero.OwnerRefs);
            var unavailable = Roundtrip(null, "Summary", new AssetRetentionFields(directoryState: "Unavailable"));
            Assert.AreEqual("Unavailable", unavailable.DirectoryState);
            Assert.IsNull(unavailable.LiveTokens);
            Assert.IsNull(unavailable.PendingOperations);
            Assert.IsNull(unavailable.FailedCleanups);
            Assert.IsNull(unavailable.AttachedSessions);
            var owner = Roundtrip("Title", "Scene", new AssetRetentionFields(ownerRefs: 2));
            Assert.AreEqual("Title", owner.TargetIdentity);
            Assert.AreEqual(2, owner.OwnerRefs);
            Assert.IsNull(owner.SnapshotSequence);
            Assert.IsNull(owner.RegistryEntries);
            Assert.IsNull(owner.DirectoryState);

            static DebugTelemetryPayloadV1 Roundtrip(string? target, string stage, AssetRetentionFields fields)
            {
                var payload = TelemetryPayload.ForAssetRetention(target, stage, fields).WithInstanceSequence(0);
                var record = new TelemetryRecord(TraceId, SpanId, ParentSpanId, TelemetryStartType.AssetRetention,
                    StartTicks, EndTicks, 0, true, null, TelemetryLevel.Verbose, default, payload: payload);
                var wire = DebugTelemetryEnvelopeV1.FromRecord(record);
                var decoded = MessagePackSerializer.Deserialize<DebugTelemetryEnvelopeV1>(MessagePackSerializer.Serialize(wire));
                Assert.AreEqual("AssetRetention", decoded.Name);
                Assert.AreEqual("sample", decoded.Kind);
                Assert.AreEqual(8, decoded.Payload!.Shape);
                Assert.AreEqual(stage, decoded.Payload.Stage);
                Assert.IsNull(decoded.Payload.Priority);
                return decoded.Payload;
            }
        }


        [Test]
        public void Roundtrip_LifecyclePayload_ContainsOnlyIdentityAndStage()
        {
            var record = new TelemetryRecord(
                traceId: TraceId, spanId: SpanId, parentSpanId: -1,
                name: TelemetryStartType.ScenePhase, startTimestampUtcTicks: StartTicks,
                endTimestampUtcTicks: EndTicks, elapsedMs: ElapsedMs, isSuccess: true,
                tags: null, level: TelemetryLevel.Verbose, metadata: new Metadata(),
                payload: TelemetryPayload.ForLifecycle("Cell", "PreLoading"));
            var envelope = DebugTelemetryEnvelopeV1.FromRecord(record);
            var framed = DebugSocketProtocol.SerializeMessage(DebugSocketMessageType.Telemetry, envelope);
            Assert.IsTrue(DebugSocketProtocol.TryDeserializeEnvelope(framed, out var decoded));
            Assert.IsTrue(DebugSocketProtocol.TryDeserializePayload(decoded!, out DebugTelemetryEnvelopeV1? result));
            Assert.AreEqual("ScenePhase", result!.Name);
            Assert.AreEqual("span", result.Kind);
            Assert.AreEqual((byte)TelemetryPayloadShape.Lifecycle, result.Payload!.Shape);
            Assert.AreEqual("Cell", result.Payload.TargetIdentity);
            Assert.AreEqual("PreLoading", result.Payload.Stage);
            Assert.IsNull(result.Payload.ManagedBeforeBytes);
            Assert.IsNull(result.Payload.ManagedDeltaBytes);
            Assert.IsNull(result.Payload.CpuMs);
            Assert.IsNull(result.Payload.UnityFrame);
        }

        [Test]
        public void Roundtrip_AllFields_WithNullTags()
        {
            var record = CreateRecord(tags: null);
            AssertRoundtrip(record, expectedTagBits: null);
        }

        [Test]
        public void Roundtrip_AllFields_WithCombinedTags()
        {
            var tags = TelemetryTagType.ManagedMemoryOver | TelemetryTagType.Bottleneck;
            var record = CreateRecord(tags);
            AssertRoundtrip(record, expectedTagBits: (int)tags);
        }

        [Test]
        public void Roundtrip_SceneRecord_LeavesCameraFieldsUnset()
        {
            var record = CreateRecord(tags: null);
            AssertRoundtrip(record, expectedTagBits: null);
            Assert.AreEqual(-1, record.MetadataValue.CameraTotalViewCount);
            Assert.AreEqual(-1, record.MetadataValue.CameraViewId);
        }

        [Test]
        public void Roundtrip_CameraFields_WithSceneFieldsIndependent()
        {
            var record = new TelemetryRecord(
                traceId: TraceId,
                spanId: SpanId,
                parentSpanId: ParentSpanId,
                name: TelemetryStartType.CameraSystemSnapshot,
                startTimestampUtcTicks: StartTicks,
                endTimestampUtcTicks: EndTicks,
                elapsedMs: ElapsedMs,
                isSuccess: true,
                tags: null,
                level: TelemetryLevel.Verbose,
                metadata: new Metadata(
                    cpuTime: 1.0f,
                    gpuTime: 2.0f,
                    managedMem: 100,
                    nativeMem: 200,
                    sceneFrom: 10,
                    sceneTo: 20,
                    cameraTotalViewCount: 3,
                    cameraAdditionalViewCount: 2,
                    cameraBlendingViewCount: 1,
                    cameraMaxStackDepthTotal: 4,
                    cameraViewId: 5,
                    cameraActiveCameraHash: 6));

            AssertRoundtrip(record, expectedTagBits: null);
        }

        private static TelemetryRecord CreateRecord(TelemetryTagType? tags)
        {
            return new TelemetryRecord(
                traceId: TraceId,
                spanId: SpanId,
                parentSpanId: ParentSpanId,
                name: TelemetryStartType.SceneTransition,
                startTimestampUtcTicks: StartTicks,
                endTimestampUtcTicks: EndTicks,
                elapsedMs: ElapsedMs,
                isSuccess: true,
                tags: tags,
                level: TelemetryLevel.Verbose,
                metadata: new Metadata(
                    cpuTime: 12.5f,
                    gpuTime: 3.25f,
                    managedMem: 1_048_576,
                    nativeMem: 2_097_152,
                    sceneFrom: 10,
                    sceneTo: 20));
        }

        private static void AssertRoundtrip(in TelemetryRecord record, int? expectedTagBits)
        {
            var envelope = DebugTelemetryEnvelopeV1.FromRecord(record);
            var framed = DebugSocketProtocol.SerializeMessage(DebugSocketMessageType.Telemetry, envelope);

            Assert.IsTrue(
                DebugSocketProtocol.TryDeserializeEnvelope(framed, out var decodedEnvelope),
                "framed message の envelope 復号に失敗");
            Assert.NotNull(decodedEnvelope);
            Assert.AreEqual((int)DebugSocketMessageType.Telemetry, decodedEnvelope!.MessageType);

            Assert.IsTrue(
                DebugSocketProtocol.TryDeserializePayload(decodedEnvelope, out DebugTelemetryEnvelopeV1? payload),
                "Telemetry payload の復号に失敗");
            Assert.NotNull(payload);

            Assert.AreEqual(3, payload!.SchemaVersion);
            Assert.AreEqual(record.TraceId, payload.TraceId);
            Assert.AreEqual(record.SpanId, payload.SpanId);
            Assert.AreEqual(record.ParentSpanId, payload.ParentSpanId);
            Assert.AreEqual(record.Name.ToStartTypeString(), payload.Name);
            Assert.AreEqual(record.StartTimestampUtcTicks, payload.StartTimestampUtcTicks);
            Assert.AreEqual(record.EndTimestampUtcTicks, payload.EndTimestampUtcTicks);
            Assert.AreEqual(record.ElapsedMs, payload.ElapsedMs);
            Assert.AreEqual(record.IsSuccess, payload.IsSuccess);
            Assert.AreEqual((int)record.Level, payload.Level);
            Assert.AreEqual(expectedTagBits, payload.TagBits);
            Assert.AreEqual(record.MetadataValue.CpuTime, payload.CpuTime);
            Assert.AreEqual(record.MetadataValue.GpuTime, payload.GpuTime);
            Assert.AreEqual(record.MetadataValue.ManagedMem, payload.ManagedMem);
            Assert.AreEqual(record.MetadataValue.NativeMem, payload.NativeMem);
            Assert.AreEqual(record.MetadataValue.SceneFrom, payload.SceneFrom);
            Assert.AreEqual(record.MetadataValue.SceneTo, payload.SceneTo);
            Assert.AreEqual(record.MetadataValue.CameraTotalViewCount, payload.CameraTotalViewCount);
            Assert.AreEqual(record.MetadataValue.CameraAdditionalViewCount, payload.CameraAdditionalViewCount);
            Assert.AreEqual(record.MetadataValue.CameraBlendingViewCount, payload.CameraBlendingViewCount);
            Assert.AreEqual(record.MetadataValue.CameraMaxStackDepthTotal, payload.CameraMaxStackDepthTotal);
            Assert.AreEqual(record.MetadataValue.CameraViewId, payload.CameraViewId);
            Assert.AreEqual(record.MetadataValue.CameraActiveCameraHash, payload.CameraActiveCameraHash);
            Assert.AreEqual(record.Kind.ToWireString(), payload.Kind);
            if (record.Payload.Shape == TelemetryPayloadShape.None)
            {
                Assert.IsNull(payload.Payload);
            }
            else
            {
                Assert.IsNotNull(payload.Payload);
                Assert.AreEqual((byte)record.Payload.Shape, payload.Payload!.Shape);
            }
        }
    }
}
