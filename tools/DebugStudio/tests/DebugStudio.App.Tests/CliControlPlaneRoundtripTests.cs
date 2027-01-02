#nullable enable

using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using DebugStudio.Core.Models;
using DebugStudio.Core.Services;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Stores;
using DebugStudio.Server;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

[Collection("DebugStudioHttpListener")]
public sealed class CliControlPlaneRoundtripTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Cli_control_planeはUnity本線を維持したままCommandResultを返す()
    {
        var unityPort = AllocateFreePort();
        var controlPort = AllocateFreePort();
        var unityServerUri = new Uri($"ws://127.0.0.1:{unityPort}/debugsocket/");
        var controlUri = new Uri($"ws://127.0.0.1:{controlPort}/cli-control/");

        await using var harness = CreateHarness(controlUri);
        using var unitySocket = new ClientWebSocket();
        using var cliSocket = new ClientWebSocket();
        var ready = Signal();
        harness.SessionService.CapabilityWelcomeReceived += _ => ready.TrySetResult();

        var connectTask = harness.SessionService.ConnectAsync(new DebugSocketClientOptions
        {
            ServerUri = unityServerUri,
        });

        await unitySocket.ConnectAsync(unityServerUri, CancellationToken.None);
        await connectTask;

        var helloEnvelope = await ReceiveEnvelopeAsync(unitySocket);
        Assert.Equal(DebugSocketMessageType.CapabilityHello, (DebugSocketMessageType)helloEnvelope.MessageType);

        await SendMessageAsync(unitySocket, DebugSocketMessageType.CapabilityWelcome, new CapabilityHandshakeWelcomeEnvelopeV1
        {
            SessionId = "unity-session-cli-control",
            ServerName = "Unity Editor",
            SelectedSchemaVersion = 1,
            ServerCapabilities =
                DebugStudioCapability.CapabilityNegotiation |
                DebugStudioCapability.DebugCommand |
                DebugStudioCapability.CommandResult,
            NegotiatedCapabilities =
                DebugStudioCapability.DebugCommand |
                DebugStudioCapability.CommandResult,
            SupportedMessageTypes = new[]
            {
                (int)DebugSocketMessageType.CapabilityHello,
                (int)DebugSocketMessageType.CapabilityWelcome,
                (int)DebugSocketMessageType.DebugCommand,
                (int)DebugSocketMessageType.CommandResult,
            },
            TimestampUnixTimeMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            StatusMessage = "CLI control plane ready.",
        });
        // A command that overtakes the welcome is refused, and nothing reaches the Unity side.
        await ready.Task.WaitAsync(TestTimeout);

        await cliSocket.ConnectAsync(controlUri, CancellationToken.None);
        await SendMessageAsync(cliSocket, DebugSocketMessageType.ControlCommandRequest, new ControlCommandRequestEnvelopeV1
        {
            RequestId = "cli-control-req-1",
            CommandType = "debugsocket.runtime-diagnostics",
            PayloadJson = "{\"scope\":\"cli-control\"}",
            TimeoutMilliseconds = 5000,
        }, "cli-control-req-1");

        var forwardedCommandEnvelope = await ReceiveEnvelopeAsync(unitySocket);
        Assert.Equal(DebugSocketMessageType.DebugCommand, (DebugSocketMessageType)forwardedCommandEnvelope.MessageType);
        Assert.True(DebugSocketProtocol.TryDeserializePayload<DebugCommandEnvelopeV1>(forwardedCommandEnvelope, out var forwardedCommand));
        Assert.NotNull(forwardedCommand);
        Assert.Equal("cli-control-req-1", forwardedCommand!.RequestId);
        Assert.Equal("debugsocket.runtime-diagnostics", forwardedCommand.CommandType);
        Assert.Equal("{\"scope\":\"cli-control\"}", forwardedCommand.PayloadJson);
        Assert.Equal(WebSocketState.Open, unitySocket.State);

        await SendMessageAsync(unitySocket, DebugSocketMessageType.CommandResult, new DebugCommandResultEnvelopeV1
        {
            RequestId = forwardedCommand.RequestId,
            Success = true,
            Message = "Runtime diagnostics captured.",
            PayloadJson = "{\"pendingQueueLength\":0}",
        }, forwardedCommand.RequestId);

        var cliResponseEnvelope = await ReceiveEnvelopeAsync(cliSocket);
        Assert.Equal(DebugSocketMessageType.ControlCommandResponse, (DebugSocketMessageType)cliResponseEnvelope.MessageType);
        Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlCommandResponseEnvelopeV1>(cliResponseEnvelope, out var cliResponse));
        Assert.NotNull(cliResponse);
        Assert.Equal(ControlCommandRoundtripStatus.Completed, cliResponse!.Status);
        Assert.NotNull(cliResponse.CommandResult);
        Assert.Equal("cli-control-req-1", cliResponse.CommandResult!.RequestId);
        Assert.Equal("{\"pendingQueueLength\":0}", cliResponse.CommandResult.PayloadJson);
        Assert.Equal(WebSocketState.Open, unitySocket.State);
    }

    [Fact]
    public async Task Cli_read_routes_retained_empty_hierarchy_and_accepts_next_connection()
    {
        var uri = new Uri($"ws://127.0.0.1:{AllocateFreePort()}/cli-control/");
        await using var harness = CreateHarness(uri);
        using (var first = new ClientWebSocket())
        {
            await first.ConnectAsync(uri, CancellationToken.None);
            await SendMessageAsync(first, DebugSocketMessageType.ControlReadRequest,
                new ControlReadRequestEnvelopeV1 { RequestId = "initial", Operation = "hierarchy" }, "initial");
            var envelope = await ReceiveEnvelopeAsync(first);
            Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlReadResponseEnvelopeV1>(envelope, out var response));
            Assert.Equal("error", response!.Status);
            Assert.False(response.Hierarchy!.HasSnapshot);
        }

        harness.Hierarchy.ApplySnapshot(new HierarchySnapshotEnvelopeV1
        {
            Revision = 7, CapturedAtUnixTimeMilliseconds = 1234,
        });
        using var second = new ClientWebSocket();
        await second.ConnectAsync(uri, CancellationToken.None);
        await SendMessageAsync(second, DebugSocketMessageType.ControlReadRequest,
            new ControlReadRequestEnvelopeV1 { RequestId = "retained", Operation = "hierarchy" }, "retained");
        var nextEnvelope = await ReceiveEnvelopeAsync(second);
        Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlReadResponseEnvelopeV1>(nextEnvelope, out var next));
        Assert.Equal("ok", next!.Status);
        Assert.True(next.Hierarchy!.HasSnapshot);
        Assert.Equal(7, next.Hierarchy.Revision);
        Assert.Empty(next.Hierarchy.Nodes);
        Assert.Equal("Disconnected", next.Hierarchy.ConnectionState);
    }

    [Fact]
    public async Task TheControlListenerWrapsTheAcceptedSocketAndStillCompletesTheCloseHandshake()
    {
        var uri = AllocateUri("cli-control");
        await using var harness = CreateHarness(uri);
        WebSocket? accepted = null;
        harness.ControlService.ConnectionAccepted = socket => accepted = socket;
        using var cli = new ClientWebSocket();
        await cli.ConnectAsync(uri, CancellationToken.None).WaitAsync(TestTimeout);

        await cli.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).WaitAsync(TestTimeout);

        Assert.IsType<AbortOnCancelWebSocket>(accepted);
        Assert.Equal(WebSocketState.Closed, cli.State);
        Assert.Equal("control-session-complete", cli.CloseStatusDescription);
    }

    [Theory]
    [InlineData(false, "stop")]
    [InlineData(true, "stop")]
    [InlineData(false, "reconnect")]
    [InlineData(true, "reconnect")]
    [InlineData(false, "deadline")]
    [InlineData(true, "deadline")]
    [InlineData(false, "control")]
    [InlineData(true, "control")]
    public async Task AttemptCancellationReportsDisconnectWhileSending(bool inspect, string ending)
    {
        var clock = new ShutdownTestClock();
        var entered = Signal();
        var closed = Signal();
        var waiting = Signal();
        using var pause = new TestPause();
        using var decision = new TestPause();
        var controlUri = AllocateUri("cli-control");
        var unityUri = AllocateUri("debugsocket");
        var wrapped = new DebugStudioServerSessionTransport(new DebugStudioServerOptions { AcceptTimeoutSeconds = 10 },
            false, options => new DebugStudioWebSocketServer(options), clock, new()
            {
                StopWaiting = () => waiting.TrySetResult(),
                IoEnded = () => closed.TrySetResult(),
                WrapSocket = socket => new ObservedSendSocket(socket, async (type, _) =>
                {
                    if (type is not (DebugSocketMessageType.InspectorQuery or DebugSocketMessageType.DebugCommand)) return;
                    entered.TrySetResult();
                    await pause.HoldAsync();
                }),
            });
        await using var harness = CreateHarness(controlUri, wrapped);
        using var unity = new ClientWebSocket();
        using var cli = new ClientWebSocket();
        var ready = Signal();
        harness.SessionService.CapabilityWelcomeReceived += _ => ready.TrySetResult();
        var connecting = harness.SessionService.ConnectAsync(new DebugSocketClientOptions { ServerUri = unityUri });
        try
        {
            await unity.ConnectAsync(unityUri, CancellationToken.None).WaitAsync(TestTimeout);
            await connecting.WaitAsync(TestTimeout);
            Assert.Equal(DebugSocketMessageType.CapabilityHello, (DebugSocketMessageType)(await ReceiveEnvelopeAsync(unity)).MessageType);
            await WelcomeAsync(unity, "original");
            await ready.Task.WaitAsync(TestTimeout);
            await cli.ConnectAsync(controlUri, CancellationToken.None).WaitAsync(TestTimeout);
            var milliseconds = ending == "deadline" ? 1500 : 8000;
            var request = inspect
                ? DebugSocketProtocol.SerializeMessage(DebugSocketMessageType.ControlReadRequest, new ControlReadRequestEnvelopeV1
                { RequestId = "inspect", Operation = "inspect", NodeId = 42, TimeoutMilliseconds = milliseconds })
                : DebugSocketProtocol.SerializeMessage(DebugSocketMessageType.ControlCommandRequest, new ControlCommandRequestEnvelopeV1
                { RequestId = "command", CommandType = "ping", TimeoutMilliseconds = milliseconds });

            if (ending == "control")
            {
                // The control service can end while the Unity attempt is alive. Its own socket cannot carry the
                // determined response any more, so a scripted socket records it.
                using var control = new CliControlLifetimeTests.ScriptedSocket();
                using var shutdown = new CancellationTokenSource();
                control.Frames.Enqueue((request, true, WebSocketMessageType.Binary));
                var handling = harness.ControlService.HandleControlConnectionAsync(control, shutdown.Token);
                await entered.Task.WaitAsync(TestTimeout);
                shutdown.Cancel();
                await handling.WaitAsync(TestTimeout);
                Assert.Equal(DebugSocketConnectionState.Connected, harness.SessionService.State);
                Assert.True(DebugSocketProtocol.TryDeserializeEnvelope(Assert.Single(control.Sent), out var cancelled));
                if (inspect)
                {
                    Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlReadResponseEnvelopeV1>(cancelled!, out var read));
                    Assert.Equal("cancelled", read!.Reason);
                }
                else
                {
                    Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlCommandResponseEnvelopeV1>(cancelled!, out var command));
                    Assert.Equal(ControlCommandRoundtripStatus.Failed, command!.Status);
                    Assert.Contains("canceled", command.Detail, StringComparison.OrdinalIgnoreCase);
                    Assert.Equal(CommandDispatchState.DispatchFailed, Assert.Single(harness.Commands.GetSnapshot().Entries).State);
                }
                return;
            }

            await cli.SendAsync(new ArraySegment<byte>(request), WebSocketMessageType.Binary, true, CancellationToken.None);
            await entered.Task.WaitAsync(TestTimeout);
            var notifyDisconnected = ending == "deadline" ? null : DetachConnectionNotifications(harness.SessionService);
            // Cancellation callbacks run most recent first, so this one keeps the request from deciding its
            // outcome until the replacement is connected. The session's current state then says Connected.
            if (ending == "reconnect") harness.SessionService.CaptureAttempt()!.Token.Register(decision.Hold);
            var stopping = ending == "deadline" ? Task.CompletedTask : harness.SessionService.DisconnectAsync();
            using var replacement = new ClientWebSocket();
            if (ending == "reconnect")
            {
                await waiting.Task.WaitAsync(TestTimeout);
                await decision.Entered.WaitAsync(TestTimeout);
                clock.ReachDeadline();
                await stopping.WaitAsync(TestTimeout);
                var reconnecting = harness.SessionService.ConnectAsync(new DebugSocketClientOptions { ServerUri = unityUri });
                await replacement.ConnectAsync(unityUri, CancellationToken.None).WaitAsync(TestTimeout);
                await reconnecting.WaitAsync(TestTimeout);
                Assert.Equal(DebugSocketMessageType.CapabilityHello,
                    (DebugSocketMessageType)(await ReceiveEnvelopeAsync(replacement)).MessageType);
                Assert.Equal(DebugSocketConnectionState.Connected, harness.SessionService.State);
                decision.Release();
            }

            var reply = await ReceiveEnvelopeAsync(cli);
            if (inspect)
            {
                Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlReadResponseEnvelopeV1>(reply, out var response));
                Assert.Equal(ending == "deadline" ? "timeout" : "disconnected", response!.Reason);
            }
            else
            {
                Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlCommandResponseEnvelopeV1>(reply, out var response));
                Assert.Equal(ending == "deadline" ? ControlCommandRoundtripStatus.TimedOut : ControlCommandRoundtripStatus.Failed,
                    response!.Status);
                if (ending != "deadline") Assert.Contains("disconnected", response.Detail, StringComparison.OrdinalIgnoreCase);
            }

            if (ending != "deadline")
                Assert.DoesNotContain(harness.Commands.GetSnapshot().Entries, entry => entry.State == CommandDispatchState.TimedOut);
            // The disconnect notice reaches the request only after it has its outcome.
            notifyDisconnected?.Invoke(new DebugSocketConnectionSnapshot(DebugSocketConnectionState.Disconnected, unityUri,
                "late notice", DateTimeOffset.Now));
            pause.Release();
            await stopping.WaitAsync(TestTimeout);
        }
        finally
        {
            decision.Release();
            pause.Release();
        }
    }

    private static Action<DebugSocketConnectionSnapshot> DetachConnectionNotifications(SessionService session)
    {
        var field = typeof(SessionService).GetField(nameof(SessionService.ConnectionStateChanged),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
        var handlers = Assert.IsType<Action<DebugSocketConnectionSnapshot>>(field.GetValue(session));
        field.SetValue(session, null);
        return handlers;
    }

    private static CliControlHarness CreateHarness(Uri controlUri, DebugStudioServerSessionTransport? transportOverride = null)
    {
        var logStore = new LogStore(128);
        var hierarchyStore = new HierarchyStore();
        var inspectorStore = new InspectorStore();
        var telemetryStore = new TelemetryStore();
        var commandStore = new CommandStore();
        var capabilityHandshakeService = new CapabilityHandshakeService();
        var capabilityStateStore = new CapabilityStateStore(capabilityHandshakeService.LocalSupportedCapabilities);
        var transport = transportOverride ?? new DebugStudioServerSessionTransport(new DebugStudioServerOptions
        {
            AcceptTimeoutSeconds = 10,
        });

        var resetPolicy = new SessionResetPolicy(
            logStore,
            hierarchyStore,
            inspectorStore,
            telemetryStore,
            commandStore,
            capabilityStateStore);
        var messageRouter = new SessionMessageRouter(
            logStore,
            hierarchyStore,
            inspectorStore,
            telemetryStore,
            commandStore,
            capabilityStateStore,
            new TelemetrySessionAttributesStore().ApplyWelcome);
        var capabilityCoordinator = new SessionCapabilityCoordinator(
            transport,
            capabilityHandshakeService,
            capabilityStateStore);
        var sessionService = new SessionService(
            transport,
            resetPolicy,
            messageRouter,
            capabilityCoordinator);
        var commandService = new CommandService(sessionService, capabilityStateStore, commandStore);
        var controlService = new DebugStudioCliControlService(
            sessionService,
            commandService,
            new DebugStudioCliControlOptions
            {
                ControlUri = controlUri,
                AcceptTimeoutSeconds = 5,
            }, new CliReadService(sessionService, hierarchyStore, capabilityStateStore));

        controlService.StartAsync().GetAwaiter().GetResult();
        return new CliControlHarness(sessionService, controlService, hierarchyStore, commandStore);
    }

    private static async Task SendMessageAsync<TPayload>(
        ClientWebSocket socket,
        DebugSocketMessageType messageType,
        TPayload payload,
        string? requestId = null)
    {
        var frame = DebugSocketProtocol.SerializeMessage(messageType, payload, requestId);
        await socket.SendAsync(
            new ArraySegment<byte>(frame),
            WebSocketMessageType.Binary,
            true,
            CancellationToken.None);
    }

    private static async Task<DebugSocketEnvelopeV1> ReceiveEnvelopeAsync(ClientWebSocket socket)
    {
        var buffer = new byte[8192];
        using var memoryStream = new MemoryStream();
        using var timeoutCts = new CancellationTokenSource(TestTimeout);

        while (true)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), timeoutCts.Token);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new InvalidOperationException("The socket closed before a binary message was received.");
            }

            memoryStream.Write(buffer, 0, result.Count);
            if (!result.EndOfMessage)
            {
                continue;
            }

            var frame = memoryStream.ToArray();
            Assert.True(DebugSocketProtocol.TryDeserializeEnvelope(frame, out var envelope));
            Assert.NotNull(envelope);
            return envelope!;
        }
    }

    private static int AllocateFreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private sealed class CliControlHarness : IAsyncDisposable
    {
        public CliControlHarness(SessionService sessionService, DebugStudioCliControlService controlService, HierarchyStore hierarchy,
            CommandStore commands)
        {
            SessionService = sessionService;
            ControlService = controlService;
            Hierarchy = hierarchy;
            Commands = commands;
        }

        public CommandStore Commands { get; }

        public HierarchyStore Hierarchy { get; }

        public SessionService SessionService { get; }

        public DebugStudioCliControlService ControlService { get; }

        public async ValueTask DisposeAsync()
        {
            await ControlService.DisposeAsync().ConfigureAwait(false);
            await SessionService.DisposeAsync().ConfigureAwait(false);
        }
    }
}
