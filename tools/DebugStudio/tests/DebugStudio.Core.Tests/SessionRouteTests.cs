using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Models;
using DebugStudio.Core.Services;
using DebugStudio.Core.Stores;

namespace DebugStudio.Core.Tests;

public sealed class SessionRouteTests
{
    [Fact]
    public void WelcomeCommitsNegotiationThenAttributesBeforePublishingAndEnablesResults()
    {
        using var logs = new LogStore(2);
        var commands = new CommandStore();
        var capabilities = new CapabilityStateStore(DebugStudioCapability.CommandResult);
        var welcome = new CapabilityHandshakeWelcomeEnvelopeV1 { SessionId = "first" };
        var steps = new List<string>();
        capabilities.Changed += _ => steps.Add("negotiated");
        var router = new SessionMessageRouter(logs, new(), new(), new(), commands, capabilities, value =>
        {
            Assert.Same(welcome, value);
            Assert.Equal(value.SessionId, capabilities.GetSnapshot().SessionId);
            Assert.Equal(value.NegotiatedCapabilities, capabilities.GetSnapshot().NegotiatedCapabilities);
            steps.Add("attributes");
        });
        router.CapabilityWelcomeReceived += value =>
        {
            Assert.Same(welcome, value);
            Assert.Equal(new[] { "negotiated", "attributes" }, steps);
            steps.Add("published");
        };
        commands.TrackPending(new() { RequestId = "cmd" }, 1);
        var changes = 0;
        var results = 0;
        commands.Changed += _ => changes++;
        var result = new DebugCommandResultEnvelopeV1 { RequestId = "cmd", Success = true };
        router.CommandResultReceived += value =>
        {
            Assert.Same(result, value);
            Assert.Equal(1, changes);
            Assert.Equal(CommandDispatchState.Succeeded, Assert.Single(commands.GetSnapshot().Entries).State);
            results++;
        };

        router.RouteCommandResultMessage(result);
        router.RouteCapabilityWelcomeMessage(welcome);
        Assert.Equal(new[] { "negotiated", "attributes", "published" }, steps);
        router.RouteCommandResultMessage(result);
        Assert.Equal(0, changes);
        Assert.Equal(0, results);
        Assert.Equal(CommandDispatchState.Pending, Assert.Single(commands.GetSnapshot().Entries).State);
        steps.Clear();
        welcome = new() { SessionId = "second", NegotiatedCapabilities = DebugStudioCapability.CommandResult };
        router.RouteCapabilityWelcomeMessage(welcome);
        Assert.Equal(new[] { "negotiated", "attributes", "published" }, steps);
        router.RouteCommandResultMessage(result);
        Assert.Equal(1, results);
        Assert.Equal(1, changes);
        Assert.Equal(0, commands.GetSnapshot().PendingCount);
    }

    [Fact]
    public void AttributeFailureStopsPublicationWithoutRollingBackNegotiation()
    {
        using var logs = new LogStore(2);
        var capabilities = new CapabilityStateStore(DebugStudioCapability.CommandResult);
        Assert.Throws<ArgumentNullException>(() => new SessionMessageRouter(logs, new(), new(), new(), new(), capabilities, null!));
        var failure = new InvalidOperationException();
        var router = new SessionMessageRouter(logs, new(), new(), new(), new(), capabilities, _ =>
        {
            Assert.Equal("Negotiated", capabilities.GetSnapshot().HandshakeState);
            throw failure;
        });
        var notifications = 0;
        router.CapabilityWelcomeReceived += _ => notifications++;
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => router.RouteCapabilityWelcomeMessage(new())));
        Assert.Equal("Negotiated", capabilities.GetSnapshot().HandshakeState);
        Assert.Equal(0, notifications);
    }

    [Fact]
    public void TelemetryAndStatusAreRetainedBeforeNotificationAndIsolatedFromExport()
    {
        using var logs = new LogStore(2);
        var store = new TelemetryStore();
        var router = new SessionMessageRouter(logs, new(), new(), store, new(), new(DebugStudioCapability.None), _ => { });
        var events = new List<string>();
        router.TelemetryReceived += value =>
        {
            Assert.Equal(value.Name, Assert.Single(store.GetTelemetrySnapshot()).Name);
            events.Add(value.Name);
        };
        router.ServiceStatusReceived += value =>
        {
            Assert.Equal(value.Status, Assert.Single(store.GetServiceStatusSnapshot()).Status);
            events.Add(value.Status);
        };
        router.RouteTelemetryMessage(new() { Name = "sample" });
        router.RouteServiceStatusMessage(new() { Status = "running" });
        Assert.Equal(new[] { "sample", "running" }, events);
        var retained = store.GetRetainedSnapshot();
        Assert.Single(retained.Telemetry).Name = "changed";
        Assert.Single(retained.ServiceStatuses).Status = "changed";
        Assert.Equal("sample", Assert.Single(store.GetTelemetrySnapshot()).Name);
        Assert.Equal("running", Assert.Single(store.GetServiceStatusSnapshot()).Status);
    }
}
