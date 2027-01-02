#nullable enable

using DebugStudio.Core.Services;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Stores;

namespace DebugStudio.App.Tests;

public sealed class TelemetrySessionIntegrationTests
{
    [Fact]
    public async Task ConnectResetsBeforeTransportCanDeliverNewData()
    {
        var store = CreateStoreWithOldData();
        var transport = new TestSessionTransport(currentTransport =>
        {
            AssertStoreEmpty(store);
            currentTransport.ReceiveNewData();
            return Task.CompletedTask;
        });
        await using var session = CreateSession(store, transport);

        await session.ConnectAsync(new DebugSocketClientOptions());

        AssertOnlyNewData(store);
    }

    [Fact]
    public async Task FailedConnectLeavesBothKindsReset()
    {
        var store = CreateStoreWithOldData();
        var failure = new InvalidOperationException("test connect failure");
        var transport = new TestSessionTransport(_ =>
        {
            AssertStoreEmpty(store);
            return Task.FromException(failure);
        });
        await using var session = CreateSession(store, transport);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => session.ConnectAsync(new DebugSocketClientOptions()));

        Assert.Same(failure, thrown);
        AssertStoreEmpty(store);
        transport.ReceiveNewData();
        AssertOnlyNewData(store);
    }

    private static TelemetryStore CreateStoreWithOldData()
    {
        var store = new TelemetryStore();
        store.AppendTelemetry(new DebugTelemetryEnvelopeV1 { Name = "old telemetry" });
        store.AppendServiceStatus(new DebugSocketServiceStatusEnvelopeV1 { Message = "old status" });
        return store;
    }

    private static SessionService CreateSession(TelemetryStore store, ISessionTransport transport)
    {
        var logs = new LogStore(128);
        var hierarchy = new HierarchyStore();
        var inspector = new InspectorStore();
        var commands = new CommandStore();
        var handshake = new CapabilityHandshakeService();
        var capability = new CapabilityStateStore(handshake.LocalSupportedCapabilities);
        var reset = new SessionResetPolicy(logs, hierarchy, inspector, store, commands, capability);
        var router = new SessionMessageRouter(
            logs, hierarchy, inspector, store, commands, capability, new TelemetrySessionAttributesStore().ApplyWelcome);
        var coordinator = new SessionCapabilityCoordinator(transport, handshake, capability);
        return new SessionService(transport, reset, router, coordinator);
    }

    private static void AssertStoreEmpty(TelemetryStore store)
    {
        var snapshot = store.GetSnapshot();
        Assert.Equal(0, snapshot.TelemetryCount);
        Assert.Equal(0, snapshot.ServiceStatusCount);
        Assert.Null(snapshot.LatestTelemetry);
        Assert.Null(snapshot.LatestServiceStatus);
        Assert.Empty(snapshot.RecentTelemetry);
        Assert.Empty(snapshot.RecentServiceStatuses);
        var retained = store.GetRetainedSnapshot();
        Assert.Empty(retained.Telemetry);
        Assert.Empty(retained.ServiceStatuses);
    }

    private static void AssertOnlyNewData(TelemetryStore store)
    {
        var snapshot = store.GetSnapshot();
        Assert.Equal(1, snapshot.TelemetryCount);
        Assert.Equal(1, snapshot.ServiceStatusCount);
        var retained = store.GetRetainedSnapshot();
        Assert.Equal("new telemetry", Assert.Single(retained.Telemetry).Name);
        Assert.Equal("new status", Assert.Single(retained.ServiceStatuses).Message);
    }

    private sealed class TestSessionTransport(Func<TestSessionTransport, Task> onConnect) : ISessionTransport
    {
        public DebugSocketConnectionState State { get; private set; } = DebugSocketConnectionState.Disconnected;

        public event Action<DebugTelemetryEnvelopeV1>? TelemetryReceived;
        public event Action<DebugSocketServiceStatusEnvelopeV1>? ServiceStatusReceived;

#pragma warning disable CS0067 // These transport events are outside the test's receive path.
        public event Action<DebugSocketConnectionSnapshot>? ConnectionStateChanged;
        public event Action<LogEnvelopeV1>? LogReceived;
        public event Action<DebugCommandResultEnvelopeV1>? CommandResultReceived;
        public event Action<CapabilityHandshakeWelcomeEnvelopeV1>? CapabilityWelcomeReceived;
        public event Action<HierarchySnapshotEnvelopeV1>? HierarchySnapshotReceived;
        public event Action<HierarchyDeltaEnvelopeV1>? HierarchyDeltaReceived;
        public event Action<InspectorDetailEnvelopeV1>? InspectorDetailReceived;
#pragma warning restore CS0067

        public async Task ConnectAsync(DebugSocketClientOptions options, CancellationToken cancellationToken = default)
        {
            await onConnect(this);
            State = DebugSocketConnectionState.Connected;
        }

        public void ReceiveNewData()
        {
            TelemetryReceived?.Invoke(new DebugTelemetryEnvelopeV1 { Name = "new telemetry" });
            ServiceStatusReceived?.Invoke(new DebugSocketServiceStatusEnvelopeV1 { Message = "new status" });
        }

        public Task DisconnectAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendCommandAsync(DebugCommandEnvelopeV1 command, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendMessageAsync<TPayload>(
            DebugSocketMessageType messageType,
            TPayload payload,
            string? requestId = null,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
