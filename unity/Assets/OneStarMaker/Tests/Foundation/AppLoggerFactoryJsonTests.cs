#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Logging;
using OneStarMaker.Foundation.Telemetry;
using UnityEngine;

namespace OneStarMaker.Tests.Foundation
{
    [TestFixture]
    public sealed class AppLoggerFactoryJsonTests
    {
        private string _root = null!;

        [SetUp]
        public void SetUp() => _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "osm-json-" + Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void TearDown() => Directory.Delete(_root, true);

        [Test]
        public void BothProviders_PreserveVectorPrimitiveExceptionAndFollowingLines()
        {
            var realtime = Path.Combine(_root, "realtime.jsonl");
            using (var factory = new AppLoggerFactory(_root, File.Create(realtime), rollingSizeKb: 16384, realtimeLogFormat: RealtimeLogFormat.Json))
            {
                var logger = factory.CreateLogger("VectorCategory");
                logger.LogWarning(new EventId(17, "vector"), new InvalidOperationException("normal exception"),
                    "{Id} {Position} {Count} {Text}", "A", new Vector3(-1.25f, 0, 3.5f), 42, "日本語\"<>");
                // メッセージと先頭 property の双方が大きく、変換が途中確定した後に失敗する入力。
                logger.LogInformation("{Id} {Large} {Cycle}", "B", new string('x', 70000), new Cycle());
                logger.LogInformation("{Id} {Position}", "N", new Vector3(float.NaN, 1, 2));
                logger.LogInformation("{Id} {Position}", "I", new Vector3(1, float.PositiveInfinity, 2));
                logger.LogInformation("{Id} {Position}", "M", new Vector3(1, 2, float.NegativeInfinity));
                logger.LogInformation("{Id} {Position}", "C", Vector3.zero);
            }

            foreach (var path in DataFiles(realtime))
            {
                var rows = ParseLines(path);
                try
                {
                    CollectionAssert.AreEqual(new[] { "A", "C" }, rows.Select(d => d.RootElement.GetProperty("Id").GetString()).ToArray());
                    var first = rows[0].RootElement;
                    var vector = first.GetProperty("Position");
                    Assert.AreEqual(3, vector.EnumerateObject().Count());
                    Assert.AreEqual(JsonValueKind.Number, vector.GetProperty("x").ValueKind);
                    Assert.AreEqual(-1.25f, vector.GetProperty("x").GetSingle());
                    Assert.AreEqual(0f, vector.GetProperty("y").GetSingle());
                    Assert.AreEqual(3.5f, vector.GetProperty("z").GetSingle());
                    Assert.AreEqual(42, first.GetProperty("Count").GetInt32());
                    Assert.AreEqual("日本語\"<>", first.GetProperty("Text").GetString());
                    Assert.AreEqual("VectorCategory", first.GetProperty("Category").GetString());
                    Assert.AreEqual("Warning", first.GetProperty("LogLevel").GetString());
                    Assert.AreEqual(17, first.GetProperty("EventId").GetInt32());
                    StringAssert.Contains("normal exception", first.GetProperty("Exception").GetProperty("Message").GetString());
                    StringAssert.StartsWith("A ", first.GetProperty("Message").GetString());
                    Assert.AreEqual(0f, rows[1].RootElement.GetProperty("Position").GetProperty("z").GetSingle());
                }
                finally { foreach (var row in rows) row.Dispose(); }
            }
            var notices = Directory.GetFiles(_root, "logging-errors_*.txt").SelectMany(File.ReadAllLines).ToArray();
            Assert.AreEqual(8, notices.Length, "四つの失敗 × 二つの実 JSON provider。Dispose 後に全通知を観測する。");
            Assert.AreEqual(4, notices.Count(l => l.Contains("|rolling-json|provider-write-error|")));
            Assert.AreEqual(4, notices.Count(l => l.Contains("|realtime-json|provider-write-error|")));
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void BothProviders_EntryBoundariesAndNoticesAreExact(bool failing, bool surroundingSuccess)
        {
            // SetUp が run ごとに独立した directory を用意する。通知は通常出力と分ける。
            var saved = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "osm-json-boundary-evidence-" + Guid.NewGuid().ToString("N"))).FullName;
            TestContext.Progress.WriteLine("Entry boundary evidence: " + saved);
            try
            {
                var realtime = Path.Combine(_root, "realtime.jsonl");
                using (var factory = new AppLoggerFactory(_root, File.Create(realtime), rollingSizeKb: 16384, realtimeLogFormat: RealtimeLogFormat.Json))
                {
                    var logger = factory.CreateLogger("EntryBoundary");
                    if (surroundingSuccess) logger.LogInformation("{Id} {Probe}", "A", new BoundaryProbe(false));
                    if (failing) logger.LogInformation("{Id} {Probe}", "B", new BoundaryProbe(true));
                    if (surroundingSuccess) logger.LogInformation("{Id} {Probe}", "C", new BoundaryProbe(false));
                }
                var rolling = Directory.GetFiles(_root, "*.log");
                Assert.LessOrEqual(rolling.Length, 1);
                var expected = surroundingSuccess ? new[] { "A", "C" } : Array.Empty<string>();
                AppLoggerTailFailureTests.AssertRows(rolling.Length == 0 ? Array.Empty<byte>() : File.ReadAllBytes(rolling[0]), expected);
                AppLoggerTailFailureTests.AssertRows(File.ReadAllBytes(realtime), expected);
                var notices = Directory.GetFiles(_root, "logging-errors_*.txt").SelectMany(File.ReadAllBytes).ToArray();
                if (failing) AppLoggerTailFailureTests.AssertFailureNotices(notices);
                else Assert.AreEqual(0, notices.Length);
            }
            finally
            {
                foreach (var file in Directory.GetFiles(_root)) File.Copy(file, Path.Combine(saved, Path.GetFileName(file)));
            }
        }

        [TestCase(300000)]
        [TestCase(1200000)]
        public void BothProviders_LargeNormalEntriesSurviveColdAndWarmBuffers(int characters)
        {
            var payload = new string('a', characters);
            var realtime = Path.Combine(_root, "realtime.jsonl");
            using (var factory = new AppLoggerFactory(_root, File.Create(realtime), rollingSizeKb: 16384, realtimeLogFormat: RealtimeLogFormat.Json))
            {
                var logger = factory.CreateLogger("Large");
                logger.LogInformation("{Id} {Large}", "cold", payload);
                logger.LogInformation("{Id}", "warmup");
                logger.LogInformation("{Id} {Large}", "warm", payload);
                logger.LogInformation("{Id}", "after");
            }
            foreach (var path in DataFiles(realtime))
            {
                var rows = ParseLines(path);
                try
                {
                    Assert.AreEqual(4, rows.Length);
                    Assert.AreEqual(payload, rows[0].RootElement.GetProperty("Large").GetString());
                    Assert.AreEqual(payload, rows[2].RootElement.GetProperty("Large").GetString());
                    Assert.AreEqual("cold " + payload, rows[0].RootElement.GetProperty("Message").GetString());
                    Assert.AreEqual("warm " + payload, rows[2].RootElement.GetProperty("Message").GetString());
                }
                finally { foreach (var row in rows) row.Dispose(); }
            }
            Assert.IsEmpty(Directory.GetFiles(_root, "logging-errors_*.txt"));
        }

        [Test]
        public void Factory_TwoBackgroundProducersDrainAndRotateNotices()
        {
            var realtime = Path.Combine(_root, "realtime.jsonl");
            using (var factory = new AppLoggerFactory(_root, File.Create(realtime), rollingSizeKb: 1, realtimeLogFormat: RealtimeLogFormat.Json))
            {
                var logger = factory.CreateLogger("Background");
                using var start = new ManualResetEventSlim();
                var producers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
                {
                    start.Wait();
                    for (var i = 0; i < 40; i++) logger.LogInformation("{Cycle}", new Cycle());
                    logger.LogInformation("{Id}", "done");
                })).ToArray();
                start.Set();
                Task.WhenAll(producers).GetAwaiter().GetResult();
            }
            var files = Directory.GetFiles(_root, "logging-errors_*.txt");
            Assert.Greater(files.Length, 2);
            var lines = files.SelectMany(File.ReadAllLines).ToArray();
            Assert.AreEqual(80, lines.Count(l => l.Contains("|rolling-json|")));
            Assert.AreEqual(80, lines.Count(l => l.Contains("|realtime-json|")));
            foreach (var path in DataFiles(realtime))
            {
                var rows = ParseLines(path);
                try { Assert.AreEqual(2, rows.Length); }
                finally { foreach (var row in rows) row.Dispose(); }
            }
        }

        [Test]
        public void RollingNormalFiles_KeepSizeRotationAndEarlierGenerations()
        {
            using (var factory = new AppLoggerFactory(_root, rollingSizeKb: 1))
            {
                var logger = factory.CreateLogger("Rolling");
                for (var i = 0; i < 30; i++) logger.LogInformation("{Index} {Large}", i, new string('a', 20000));
            }
            var files = Directory.GetFiles(_root, "*.log");
            Assert.Greater(files.Length, 2);
            var indexes = files.SelectMany(path =>
            {
                var rows = ParseLines(path);
                try { return rows.Select(d => d.RootElement.GetProperty("Index").GetInt32()).ToArray(); }
                finally { foreach (var row in rows) row.Dispose(); }
            }).OrderBy(i => i).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(0, 30).ToArray(), indexes);
        }

        [Test]
        public void DefaultMessagePack_PreservesWireAndSuppressesTelemetryWhileRollingJsonKeepsFields()
        {
            var realtime = Path.Combine(_root, "realtime.bin");
            using (var factory = new AppLoggerFactory(_root, File.Create(realtime)))
            {
                using var telemetry = new JsonFileTelemetrySink(factory);
                telemetry.Write(new TelemetryRecord(
                    traceId: 100, spanId: 200, parentSpanId: -1,
                    name: TelemetryStartType.SceneLoad,
                    startTimestampUtcTicks: 1000, endTimestampUtcTicks: 2000,
                    elapsedMs: 1.25, isSuccess: true, tags: null,
                    level: TelemetryLevel.Verbose, metadata: default,
                    sessionId: "factory-session", producerSequence: 12,
                    unityFrameAtStart: 90, unityFrameAtEnd: 93));
                factory.CreateLogger("Companion").LogInformation("wire companion");
            }
            var bytes = File.ReadAllBytes(realtime);
            Assert.Greater(bytes.Length, 4);
            Assert.AreEqual(bytes.Length, BitConverter.ToInt32(bytes, 0) + 4, "通常ログ1 frame以外の余分なbytesを認めない。");
            Assert.IsTrue(DebugSocketProtocol.TryDeserializeEnvelope(bytes, out var envelope));
            Assert.NotNull(envelope);
            Assert.AreEqual((int)DebugSocketMessageType.Log, envelope!.MessageType);
            Assert.IsTrue(DebugSocketProtocol.TryDeserializePayload(envelope, out LogEnvelopeV1? log));
            Assert.AreEqual("wire companion", log!.Message);
            var rows = ParseLines(Directory.GetFiles(_root, "*.log").Single());
            try
            {
                var row = rows.Single(r => r.RootElement.GetProperty("Category").GetString() == "Telemetry").RootElement;
                Assert.AreEqual("factory-session", row.GetProperty("SessionId").GetString());
                Assert.AreEqual(12, row.GetProperty("ProducerSequence").GetInt64());
                Assert.AreEqual(90, row.GetProperty("UnityFrameAtStart").GetInt32());
                Assert.AreEqual(93, row.GetProperty("UnityFrameAtEnd").GetInt32());
                Assert.AreEqual(1.25, row.GetProperty("ElapsedMs").GetDouble());
                Assert.IsTrue(row.GetProperty("IsSuccess").GetBoolean());
            }
            finally { foreach (var row in rows) row.Dispose(); }
        }

        [Test]
        public void StreamingStatsFixedColumnsPreserveNullAndZero()
        {
            using (var factory = new AppLoggerFactory(_root))
            {
                using var telemetry = new JsonFileTelemetrySink(factory);
                var payload = TelemetryPayload.ForStreamingStats("Cell", "AddIssued",
                    new StreamingStatsFields(priority: 0, observationMicroseconds: 0, detailSequence: 1, tick: 1));
                telemetry.Write(new TelemetryRecord(100, 200, -1, TelemetryStartType.StreamingStats,
                    1000, 1000, 0, true, null, TelemetryLevel.Verbose, default, payload: payload));
            }

            var rows = ParseLines(Directory.GetFiles(_root, "*.log").Single());
            try
            {
                var row = rows.Single(r => r.RootElement.GetProperty("Category").GetString() == "Telemetry").RootElement;
                Assert.AreEqual(0, row.GetProperty("PayloadObservationMicroseconds").GetInt64());
                Assert.AreEqual(0, row.GetProperty("PayloadPriority").GetInt32());
                Assert.AreEqual(JsonValueKind.Null, row.GetProperty("PayloadDirectorObservationId").ValueKind);
                Assert.AreEqual(JsonValueKind.Null, row.GetProperty("PayloadDesired").ValueKind);
                Assert.AreEqual(0, row.GetProperty("ElapsedMs").GetDouble());
            }
            finally { foreach (var row in rows) row.Dispose(); }
        }

        [Test]
        public void LoadProbeFixedColumnsPreserveNullAndZero()
        {
            using (var factory = new AppLoggerFactory(_root))
            using (var telemetry = new JsonFileTelemetrySink(factory))
            {
                Write("Observed", new LoadProbeFields(probeSequence: 0, queueMicroseconds: 0,
                    nativeStartMicroseconds: 0, nativeMicroseconds: 0, gateClosedUpdates: 0,
                    activatedCount: 0, loadingAfterRemovalMicroseconds: 0));
                Write("Unavailable", new LoadProbeFields());

                void Write(string stage, LoadProbeFields fields)
                {
                    telemetry.Write(new TelemetryRecord(100, 200, -1, TelemetryStartType.ContentSceneLoad,
                        1000, 1000, 0, true, null, TelemetryLevel.Verbose, default,
                        payload: TelemetryPayload.ForLoadProbe("Cell", stage, fields, observationMicroseconds: 0)));
                }
            }

            var rows = ParseLines(Directory.GetFiles(_root, "*.log").Single());
            try
            {
                var samples = rows.Select(r => r.RootElement).Where(row =>
                    row.GetProperty("Category").GetString() == "Telemetry").ToArray();
                var observed = samples.Single(r => r.GetProperty("PayloadStage").GetString() == "Observed");
                var unavailable = samples.Single(r => r.GetProperty("PayloadStage").GetString() == "Unavailable");
                foreach (string field in new[]
                {
                    "PayloadProbeSequence", "PayloadQueueMicroseconds", "PayloadNativeStartMicroseconds",
                    "PayloadNativeMicroseconds", "PayloadGateClosedUpdates", "PayloadActivatedCount",
                    "PayloadLoadingAfterRemovalMicroseconds"
                })
                {
                    Assert.AreEqual(0, observed.GetProperty(field).GetInt64());
                    Assert.AreEqual(JsonValueKind.Null, unavailable.GetProperty(field).ValueKind);
                }
            }
            finally { foreach (var row in rows) row.Dispose(); }
        }

        [Test]
        public void AssetRetentionFixedColumnsPreserveNullAndZero()
        {
            using (var factory = new AppLoggerFactory(_root))
            using (var telemetry = new JsonFileTelemetrySink(factory))
            {
                Write(null, "Summary", new AssetRetentionFields(snapshotSequence: 1, directoryState: "Observed",
                    liveTokens: 0, pendingOperations: 0, failedCleanups: 0, reservationReturnConfirmed: false));
                Write(null, "Summary", new AssetRetentionFields(snapshotSequence: 2, directoryState: "Unavailable"));
                Write("Title", "Scene", new AssetRetentionFields(ownerRefs: 1));

                void Write(string? target, string stage, AssetRetentionFields fields)
                {
                    telemetry.Write(new TelemetryRecord(100, 200, -1, TelemetryStartType.AssetRetention,
                        1000, 1000, 0, true, null, TelemetryLevel.Verbose, default,
                        payload: TelemetryPayload.ForAssetRetention(target, stage, fields)));
                }
            }

            var rows = ParseLines(Directory.GetFiles(_root, "*.log").Single());
            try
            {
                var samples = rows.Select(r => r.RootElement).Where(row =>
                    row.GetProperty("Category").GetString() == "Telemetry").ToArray();
                var observed = samples.Single(r => r.GetProperty("PayloadDirectoryState").GetString() == "Observed");
                var unavailable = samples.Single(r => r.GetProperty("PayloadDirectoryState").GetString() == "Unavailable");
                foreach (string field in new[] { "PayloadLiveTokens", "PayloadPendingOperations", "PayloadFailedCleanups" })
                {
                    Assert.AreEqual(0, observed.GetProperty(field).GetInt32());
                    Assert.AreEqual(JsonValueKind.Null, unavailable.GetProperty(field).ValueKind);
                }
                Assert.IsFalse(observed.GetProperty("PayloadReservationReturnConfirmed").GetBoolean());
                Assert.AreEqual(JsonValueKind.Null, observed.GetProperty("PayloadOwnerRefs").ValueKind);
                var owner = samples.Single(r => r.GetProperty("PayloadStage").GetString() == "Scene");
                Assert.AreEqual("Title", owner.GetProperty("PayloadTargetIdentity").GetString());
                Assert.AreEqual(1, owner.GetProperty("PayloadOwnerRefs").GetInt32());
                Assert.AreEqual(JsonValueKind.Null, owner.GetProperty("PayloadRegistryEntries").ValueKind);
            }
            finally { foreach (var row in rows) row.Dispose(); }
        }

        [Test]
        public void RollingTelemetryPayloadFrameMatchesWire()
        {
            var cases = new[]
            {
                (Name: TelemetryStartType.GcSpike, Payload: TelemetryPayload.ForEventDetail(2, 0), Frame: (int?)0),
                (Name: TelemetryStartType.UiCost, Payload: TelemetryPayload.ForEventDetail(0, 17), Frame: (int?)17),
                (Name: TelemetryStartType.FrameIntervalCapture,
                    Payload: TelemetryPayload.ForFrameInterval("Cell", null, new FrameIntervalFields(unityFrame: 4, intervalMicroseconds: 100)),
                    Frame: (int?)4),
                (Name: TelemetryStartType.FrameIntervalSummary,
                    Payload: TelemetryPayload.ForFrameInterval(null, null, new FrameIntervalFields(firstFrame: 0, lastFrame: 119)),
                    Frame: (int?)null),
            };

            using (var factory = new AppLoggerFactory(_root))
            using (var telemetry = new JsonFileTelemetrySink(factory))
            {
                foreach (var item in cases)
                {
                    telemetry.Write(new TelemetryRecord(100, 200, -1, item.Name, 1000, 1000, 0, true, null,
                        TelemetryLevel.Summary, default, unityFrameAtEnd: 50, payload: item.Payload));
                }
            }

            var rows = ParseLines(Directory.GetFiles(_root, "*.log").Single());
            try
            {
                foreach (var item in cases)
                {
                    var row = rows.Single(r => r.RootElement.GetProperty("Name").GetString() == item.Name.ToString()).RootElement;
                    var saved = row.GetProperty("PayloadUnityFrame");
                    int? frame = saved.ValueKind == JsonValueKind.Null ? null : saved.GetInt32();
                    Assert.That(frame, Is.EqualTo(item.Frame), item.Name.ToString());
                    Assert.That(frame, Is.EqualTo(DebugTelemetryPayloadV1.FromPayload(item.Payload)!.UnityFrame), item.Name.ToString());
                    Assert.That(row.GetProperty("UnityFrameAtEnd").GetInt32(), Is.EqualTo(50));
                }
            }
            finally { foreach (var row in rows) row.Dispose(); }
        }

        [Test]
        public void RealtimeIoFailure_IsNotReportedAsSerializationFailure()
        {
            using (var factory = new AppLoggerFactory(_root, new FailingStream(), realtimeLogFormat: RealtimeLogFormat.Json))
                factory.CreateLogger("IoFailure").LogInformation("normal input");
            var notices = Directory.GetFiles(_root, "logging-errors_*.txt").SelectMany(File.ReadAllLines).ToArray();
            Assert.IsTrue(notices.Any(l => l.Contains("|realtime-json|provider-write-error|System.IO.IOException")));
            Assert.IsFalse(notices.Any(l => l.Contains("serialization")));
        }

        [Test]
        public void Factory_CleansExpiredManagedFilesBeforeLoggingStarts()
        {
            var stale = Path.Combine(_root, "2000-01-01_1000.log");
            File.WriteAllText(stale, "expired");
            File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddDays(-10));
            using var factory = new AppLoggerFactory(_root);
            Assert.IsFalse(File.Exists(stale));
            // 起動後に古くした file は定期清掃しない。終了時の一括削除も行わない。
            File.WriteAllText(stale, "created while running");
            File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddDays(-10));
            factory.CreateLogger("Retention").LogInformation("normal");
            factory.Dispose();
            Assert.AreEqual("created while running", File.ReadAllText(stale));
        }

        private string[] DataFiles(string realtime)
            => Directory.GetFiles(_root, "*.log").Concat(new[] { realtime }).ToArray();

        private static JsonDocument[] ParseLines(string path)
            => File.ReadAllLines(path, Encoding.UTF8).Where(l => l.Length > 0).Select(l => JsonDocument.Parse(l)).ToArray();

        private sealed class Cycle
        {
            public Cycle Self => this;
            public override string ToString() => "cycle";
        }

        private sealed class BoundaryProbe
        {
            private readonly bool _fail;
            internal BoundaryProbe(bool fail) => _fail = fail;
            public int Value => _fail ? throw new InvalidOperationException("probe failure") : 17;
            public override string ToString() => "probe";
        }

        private sealed class FailingStream : MemoryStream
        {
            public override void Write(byte[] buffer, int offset, int count) => throw new IOException("secret I/O details");
            public override void Write(ReadOnlySpan<byte> buffer) => throw new IOException("secret I/O details");
        }
    }
}
