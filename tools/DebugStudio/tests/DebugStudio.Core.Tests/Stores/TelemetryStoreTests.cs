#nullable enable

using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Stores;

namespace DebugStudio.Core.Tests.Stores;

public sealed class TelemetryStoreTests
{
    [Fact]
    public void ChangedReportsEveryAppendAndSeparateHistoryAndRetention()
    {
        var store = new TelemetryStore(historyCapacity: 2, retainedCapacity: 3);
        var notifications = new List<TelemetryStoreSnapshot>();
        store.Changed += notifications.Add;

        for (var sequence = 1; sequence <= 4; sequence++)
        {
            var telemetry = store.AppendTelemetry(new DebugTelemetryEnvelopeV1 { ProducerSequence = sequence });
            Assert.Equal(sequence * 2 - 1, notifications.Count);
            AssertSnapshot(telemetry, sequence, sequence - 1);
            AssertSnapshot(notifications[^1], sequence, sequence - 1);

            var status = store.AppendServiceStatus(new DebugSocketServiceStatusEnvelopeV1
            {
                TimestampUnixTimeMilliseconds = sequence,
            });
            Assert.Equal(sequence * 2, notifications.Count);
            AssertSnapshot(status, sequence, sequence);
            AssertSnapshot(notifications[^1], sequence, sequence);
        }

        long[] retainedOrder = [2, 3, 4];
        Assert.Equal(retainedOrder, store.GetTelemetrySnapshot().Select(item => item.ProducerSequence));
        Assert.Equal(retainedOrder, store.GetServiceStatusSnapshot().Select(item => item.TimestampUnixTimeMilliseconds));

        var retained = store.GetRetainedSnapshot();
        Assert.Equal(retainedOrder, retained.Telemetry.Select(item => item.ProducerSequence));
        Assert.Equal(retainedOrder, retained.ServiceStatuses.Select(item => item.TimestampUnixTimeMilliseconds));
    }

    [Fact]
    public void RetainedReadsDoNotShareMutableEnvelopeOrPayload()
    {
        var store = new TelemetryStore();
        var telemetry = new DebugTelemetryEnvelopeV1
        {
            Name = "ProfilerSummary",
            Payload = new DebugTelemetryPayloadV1 { Fps = 60f },
        };
        var status = new DebugSocketServiceStatusEnvelopeV1 { Message = "running" };
        store.AppendTelemetry(telemetry);
        store.AppendServiceStatus(status);

        telemetry.Name = "changed input";
        telemetry.Payload.Fps = 1f;
        status.Message = "changed input";

        var individualTelemetry = Assert.Single(store.GetTelemetrySnapshot());
        var individualStatus = Assert.Single(store.GetServiceStatusSnapshot());
        Assert.Equal("ProfilerSummary", individualTelemetry.Name);
        Assert.Equal(60f, individualTelemetry.Payload!.Fps);
        Assert.Equal("running", individualStatus.Message);
        individualTelemetry.Name = "changed individual result";
        individualTelemetry.Payload.Fps = 2f;
        individualStatus.Message = "changed individual result";

        var retained = store.GetRetainedSnapshot();
        var retainedTelemetry = Assert.Single(retained.Telemetry);
        var retainedStatus = Assert.Single(retained.ServiceStatuses);
        Assert.Equal("ProfilerSummary", retainedTelemetry.Name);
        Assert.Equal(60f, retainedTelemetry.Payload!.Fps);
        Assert.Equal("running", retainedStatus.Message);
        retainedTelemetry.Name = "changed combined result";
        retainedTelemetry.Payload.Fps = 3f;
        retainedStatus.Message = "changed combined result";

        var reread = store.GetRetainedSnapshot();
        var rereadTelemetry = Assert.Single(reread.Telemetry);
        Assert.Equal("ProfilerSummary", rereadTelemetry.Name);
        Assert.Equal(60f, rereadTelemetry.Payload!.Fps);
        Assert.Equal("running", Assert.Single(reread.ServiceStatuses).Message);
    }

    [Fact]
    public void ResetClearsBothKindsAndNotifies()
    {
        var store = new TelemetryStore();
        store.AppendTelemetry(new DebugTelemetryEnvelopeV1 { ProducerSequence = 99 });
        store.AppendServiceStatus(new DebugSocketServiceStatusEnvelopeV1 { TimestampUnixTimeMilliseconds = 99 });
        var notifications = new List<TelemetryStoreSnapshot>();
        store.Changed += notifications.Add;

        var reset = store.Reset();

        AssertSnapshot(reset, 0, 0);
        AssertSnapshot(Assert.Single(notifications), 0, 0);
        AssertSnapshot(store.GetSnapshot(), 0, 0);
        Assert.Empty(store.GetTelemetrySnapshot());
        Assert.Empty(store.GetServiceStatusSnapshot());
        var retained = store.GetRetainedSnapshot();
        Assert.Empty(retained.Telemetry);
        Assert.Empty(retained.ServiceStatuses);

        store.AppendTelemetry(new DebugTelemetryEnvelopeV1 { ProducerSequence = 1 });
        store.AppendServiceStatus(new DebugSocketServiceStatusEnvelopeV1 { TimestampUnixTimeMilliseconds = 1 });
        AssertSnapshot(store.GetSnapshot(), 1, 1);
        retained = store.GetRetainedSnapshot();
        Assert.Equal(1, Assert.Single(retained.Telemetry).ProducerSequence);
        Assert.Equal(1, Assert.Single(retained.ServiceStatuses).TimestampUnixTimeMilliseconds);
    }

    private static void AssertSnapshot(TelemetryStoreSnapshot snapshot, int telemetryCount, int statusCount)
    {
        Assert.Equal(telemetryCount, snapshot.TelemetryCount);
        Assert.Equal(statusCount, snapshot.ServiceStatusCount);
        Assert.Equal(Math.Min(telemetryCount, 3), snapshot.RetainedTelemetryCount);
        Assert.Equal(Math.Min(statusCount, 3), snapshot.RetainedServiceStatusCount);
        Assert.Equal(telemetryCount == 0 ? (long?)null : telemetryCount, snapshot.LatestTelemetry?.ProducerSequence);
        Assert.Equal(statusCount == 0 ? (long?)null : statusCount, snapshot.LatestServiceStatus?.TimestampUnixTimeMilliseconds);
        Assert.Equal(RecentSequences(telemetryCount), snapshot.RecentTelemetry.Select(item => item.ProducerSequence));
        Assert.Equal(RecentSequences(statusCount), snapshot.RecentServiceStatuses.Select(item => item.TimestampUnixTimeMilliseconds));
    }

    private static IEnumerable<long> RecentSequences(int count)
    {
        return Enumerable.Range(0, Math.Min(count, 2)).Select(offset => (long)count - offset);
    }
}
