using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Models;
using DebugStudio.Core.Services;
using DebugStudio.Core.Stores;

namespace DebugStudio.App.Tests;

public sealed class SessionNotificationOrderTests
{
    [Theory]
    [InlineData(DebugSocketConnectionState.Disconnected)]
    [InlineData(DebugSocketConnectionState.Faulted)]
    [InlineData(DebugSocketConnectionState.Connecting)]
    public async Task SubscribersObserveCompletedTransition(DebugSocketConnectionState state)
    {
        using var logs = new LogStore(2);
        var hierarchy = new HierarchyStore();
        var inspector = new InspectorStore();
        var telemetry = new TelemetryStore();
        var commands = new CommandStore();
        var handshake = new CapabilityHandshakeService();
        var capabilities = new CapabilityStateStore(handshake.LocalSupportedCapabilities);
        var transport = new Transport();
        await using var session = new SessionService(transport,
            new(logs, hierarchy, inspector, telemetry, commands, capabilities),
            new(logs, hierarchy, inspector, telemetry, commands, capabilities, new TelemetrySessionAttributesStore().ApplyWelcome),
            new(transport, handshake, capabilities));

        capabilities.ApplyWelcome(new() { NegotiatedCapabilities = DebugStudioCapability.CommandResult });
        hierarchy.ApplySnapshot(new() { Revision = 2, Nodes = [new() { NodeId = 7 }] });
        var retained = hierarchy.SetSelectedNodeId(7);
        inspector.BeginQuery(7, "node", null);
        commands.TrackPending(new() { RequestId = "cmd" }, 1);

        void Check(bool active)
        {
            var snapshot = commands.GetSnapshot();
            Assert.Equal(active ? 1 : 0, snapshot.PendingCount);
            var entry = Assert.Single(snapshot.Entries);
            Assert.Equal("cmd", entry.RequestId);
            Assert.Equal(active ? CommandDispatchState.Pending : CommandDispatchState.Disconnected, entry.State);
            Assert.Equal(active ? InspectorDetailState.Pending : InspectorDetailState.Faulted, inspector.GetDocument()!.State);
            Assert.Equal(active ? "Negotiated" : "Disconnected", capabilities.GetSnapshot().HandshakeState);
            Assert.Equal(active ? DebugStudioCapability.CommandResult : DebugStudioCapability.None,
                capabilities.GetSnapshot().NegotiatedCapabilities);
            Assert.Equal(retained, hierarchy.GetSnapshotState());
            Assert.Equal(7, Assert.Single(hierarchy.GetSnapshot()).NodeId);
        }

        Check(true);
        var notification = new DebugSocketConnectionSnapshot(state, null, "state", DateTimeOffset.UnixEpoch);
        var count = 0;
        session.ConnectionStateChanged += value =>
        {
            Assert.Equal(notification, value);
            Check(state == DebugSocketConnectionState.Connecting);
            count++;
        };
        transport.Raise(notification);
        Assert.Equal(1, count);
    }

    private sealed class Transport : ISessionTransport
    {
        public DebugSocketConnectionState State { get; private set; } = DebugSocketConnectionState.Connected;
        public event Action<DebugSocketConnectionSnapshot>? ConnectionStateChanged;
        public void Raise(DebugSocketConnectionSnapshot snapshot)
        {
            State = snapshot.State;
            ConnectionStateChanged?.Invoke(snapshot);
        }

        public Task SendMessageAsync<T>(DebugSocketMessageType messageType, T payload, string? requestId = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task ConnectAsync(DebugSocketClientOptions options, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DisconnectAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SendCommandAsync(DebugCommandEnvelopeV1 command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        public event Action<LogEnvelopeV1>? LogReceived { add { } remove { } }
        public event Action<DebugTelemetryEnvelopeV1>? TelemetryReceived { add { } remove { } }
        public event Action<DebugSocketServiceStatusEnvelopeV1>? ServiceStatusReceived { add { } remove { } }
        public event Action<DebugCommandResultEnvelopeV1>? CommandResultReceived { add { } remove { } }
        public event Action<CapabilityHandshakeWelcomeEnvelopeV1>? CapabilityWelcomeReceived { add { } remove { } }
        public event Action<HierarchySnapshotEnvelopeV1>? HierarchySnapshotReceived { add { } remove { } }
        public event Action<HierarchyDeltaEnvelopeV1>? HierarchyDeltaReceived { add { } remove { } }
        public event Action<InspectorDetailEnvelopeV1>? InspectorDetailReceived { add { } remove { } }
    }
}
