using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Models;
using DebugStudio.Core.Services;
using DebugStudio.Core.Stores;

namespace DebugStudio.Core.Tests;

public sealed class SessionTransitionTests
{
    private static readonly Uri Endpoint = new("ws://localhost/");
    private readonly CapabilityStateStore _state = new(DebugStudioCapability.CommandResult);
    private readonly Transport _transport = new();
    private SessionCapabilityCoordinator Coordinator => new(_transport, new(), _state);

    [Theory]
    [InlineData(1, true)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(2, false)]
    public async Task ServerWelcomeWinsOverLateHello(int schema, bool success)
    {
        // ID の無い Welcome では、交渉状態だけが遅い Hello を止める。ID の判定に隠れないよう両方を見る。
        foreach (var sessionId in new[] { "", "session" })
        {
            var state = new CapabilityStateStore(DebugStudioCapability.CommandResult);
            var sent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            state.ResetForConnect(Endpoint);
            var send = new SessionCapabilityCoordinator(_transport, new(), state)
                .SendCapabilityHelloAsync((_, _) => sent.Task, apply => apply(), default);
            state.ApplyWelcome(new() { SelectedSchemaVersion = schema, SessionId = sessionId,
                NegotiatedCapabilities = DebugStudioCapability.CommandResult });
            var before = state.GetSnapshot();
            Assert.Equal(sessionId == "" ? null : sessionId, before.SessionId);
            Assert.Equal(schema == 1 ? "Negotiated" : "NegotiationFaulted", before.HandshakeState);
            Assert.Equal(schema == 1, state.Supports(DebugStudioCapability.CommandResult));
            var changes = 0;
            state.Changed += _ => changes++;
            if (success) sent.SetResult();
            else sent.SetException(new IOException("late"));
            await send;
            Assert.Equal(before, state.GetSnapshot());
            Assert.Equal(0, changes);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RetiredAttemptCannotCompleteNewNegotiation(bool success)
    {
        _state.ResetForConnect(Endpoint);
        var current = true;
        var rejected = 0;
        var send = Coordinator.SendCapabilityHelloAsync((_, _) => _transport.Sent.Task, apply =>
        {
            if (current) apply();
            else rejected++;
        }, default);
        current = false;
        _state.ResetForConnect(new("ws://localhost/new"));
        var before = _state.GetSnapshot();
        var changes = 0;
        _state.Changed += _ => changes++;
        if (success) _transport.Sent.SetResult();
        else _transport.Sent.SetException(new IOException("retired"));
        await send;
        Assert.Equal(1, rejected);
        Assert.Equal(0, changes);
        Assert.Equal(before, _state.GetSnapshot());
    }

    [Fact]
    public async Task ServerFailureBeforeWelcomeFaultsInsideAttemptButRequestedCancellationEscapes()
    {
        _state.ResetForConnect(Endpoint);
        var inside = false;
        var appliedInside = false;
        _state.Changed += _ => appliedInside = inside;
        await Coordinator.SendCapabilityHelloAsync((_, _) => throw new IOException("failed"), apply =>
        {
            inside = true;
            apply();
            inside = false;
        }, default);
        Assert.True(appliedInside);
        Assert.Equal("NegotiationFaulted", _state.GetSnapshot().HandshakeState);
        Assert.Equal("failed", _state.GetSnapshot().Detail);

        _state.ResetForConnect(Endpoint);
        var before = _state.GetSnapshot();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Coordinator.SendCapabilityHelloAsync((_, token) => Task.FromCanceled(token), apply => apply(), cancellation.Token));
        Assert.Equal(before, _state.GetSnapshot());
    }

    [Theory]
    [InlineData("success", "Negotiating")]
    [InlineData("failed", "NegotiationFaulted")]
    [InlineData("cancelled", "NegotiationFaulted")]
    public async Task LegacyHelloCompletionStillUpdatesAfterWelcome(string outcome, string expected)
    {
        _state.ResetForConnect(Endpoint);
        using var cancellation = new CancellationTokenSource();
        var send = Coordinator.SendCapabilityHelloAsync(cancellation.Token);
        _state.ApplyWelcome(new() { SessionId = "legacy" });
        Assert.Equal("Negotiated", _state.GetSnapshot().HandshakeState);
        if (outcome == "success") _transport.Sent.SetResult();
        else if (outcome == "failed") _transport.Sent.SetException(new IOException());
        else
        {
            cancellation.Cancel();
            _transport.Sent.SetCanceled(cancellation.Token);
        }
        await send;
        Assert.Equal(expected, _state.GetSnapshot().HandshakeState);
    }

    [Theory]
    [InlineData(DebugSocketConnectionState.Disconnected)]
    [InlineData(DebugSocketConnectionState.Faulted)]
    [InlineData(DebugSocketConnectionState.Connecting)]
    public void ConnectionTransitionAndResetPreserveLogs(DebugSocketConnectionState state)
    {
        using var logs = new LogStore(2);
        var hierarchy = new HierarchyStore();
        var inspector = new InspectorStore();
        var telemetry = new TelemetryStore();
        var commands = new CommandStore();
        var policy = new SessionResetPolicy(logs, hierarchy, inspector, telemetry, commands, _state);
        logs.Append(new() { Message = "keep" });
        hierarchy.ApplySnapshot(new() { Nodes = [new() { NodeId = 7 }] });
        inspector.BeginQuery(7, "node", null);
        telemetry.AppendTelemetry(new() { Name = "sample" });
        commands.TrackPending(new() { RequestId = "pending" }, 1);
        _state.ApplyWelcome(new() { NegotiatedCapabilities = DebugStudioCapability.CommandResult });
        policy.ApplyConnectionState(new(state, Endpoint, "state", DateTimeOffset.UnixEpoch));
        var connecting = state == DebugSocketConnectionState.Connecting;
        Assert.Equal(connecting ? 1 : 0, commands.GetSnapshot().PendingCount);
        Assert.Equal(connecting ? CommandDispatchState.Pending : CommandDispatchState.Disconnected,
            Assert.Single(commands.GetSnapshot().Entries).State);
        Assert.Equal(connecting ? InspectorDetailState.Pending : InspectorDetailState.Faulted, inspector.GetDocument()!.State);
        Assert.Equal(connecting ? "Negotiated" : "Disconnected", _state.GetSnapshot().HandshakeState);
        Assert.Equal(connecting, _state.Supports(DebugStudioCapability.CommandResult));
        Assert.Equal(7, Assert.Single(hierarchy.GetSnapshot()).NodeId);

        var order = new List<string>();
        hierarchy.Changed += _ => order.Add("hierarchy");
        inspector.Changed += _ => order.Add("inspector");
        telemetry.Changed += _ => order.Add("telemetry");
        commands.Changed += _ => order.Add("commands");
        _state.Changed += snapshot => order.Add(snapshot.HandshakeState);
        policy.ResetForConnect(Endpoint);
        Assert.Equal(new[] { "hierarchy", "inspector", "telemetry", "commands", "Negotiating" }, order);
        Assert.Empty(hierarchy.GetSnapshot());
        Assert.Null(inspector.GetDocument());
        Assert.Empty(telemetry.GetTelemetrySnapshot());
        Assert.Empty(commands.GetSnapshot().Entries);
        Assert.Equal("keep", Assert.Single(logs.GetSnapshot()).Message);
    }

    private sealed class Transport : ISessionTransport
    {
        public readonly TaskCompletionSource Sent = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public DebugSocketConnectionState State => DebugSocketConnectionState.Connected;
        public Task SendMessageAsync<T>(DebugSocketMessageType messageType, T payload, string? requestId = null,
            CancellationToken cancellationToken = default) => Sent.Task;
        public Task ConnectAsync(DebugSocketClientOptions options, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DisconnectAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SendCommandAsync(DebugCommandEnvelopeV1 command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        public event Action<DebugSocketConnectionSnapshot>? ConnectionStateChanged { add { } remove { } }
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
