#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.Client;
using DebugStudio.Client.Internal;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Server;
using DebugStudio.Core.Services;

namespace DebugStudio.App.Core.Services;

/// <summary>Owns the listener and WebSocket operations of each inbound connection attempt.</summary>
public sealed class DebugStudioServerSessionTransport : ISessionTransport
{
    private static readonly TimeSpan TeardownWaitTimeout = TimeSpan.FromSeconds(3);
    private readonly DebugStudioServerOptions _serverOptions;
    private readonly bool _continueOnIdleTimeout;
    private readonly Func<DebugStudioServerOptions, DebugStudioWebSocketServer> _serverFactory;
    private readonly TimeProvider _clock;
    private readonly Observation? _observation;
    private Connection? _current;
    private DebugSocketConnectionState _state = DebugSocketConnectionState.Disconnected;
    private bool _disposed;

    public DebugStudioServerSessionTransport(DebugStudioServerOptions? serverOptions = null, bool continueOnIdleTimeout = false)
        : this(serverOptions, continueOnIdleTimeout, options => new DebugStudioWebSocketServer(options)) { }

    internal DebugStudioServerSessionTransport(DebugStudioServerOptions? serverOptions, bool continueOnIdleTimeout,
        Func<DebugStudioServerOptions, DebugStudioWebSocketServer> serverFactory, TimeProvider? clock = null,
        Observation? observation = null)
    {
        var template = serverOptions ?? new DebugStudioServerOptions();
        _serverOptions = new DebugStudioServerOptions
        {
            Enabled = template.Enabled,
            AcceptTimeoutSeconds = template.AcceptTimeoutSeconds,
        };
        _continueOnIdleTimeout = continueOnIdleTimeout;
        _serverFactory = serverFactory;
        _clock = clock ?? TimeProvider.System;
        _observation = observation;
    }

    internal SessionReceiveAdmission Admission { get; } = new();
    public DebugSocketConnectionState State { get { lock (Admission.Gate) return _state; } }

    public event Action<DebugSocketConnectionSnapshot>? ConnectionStateChanged;
    public event Action<LogEnvelopeV1>? LogReceived;
    public event Action<DebugTelemetryEnvelopeV1>? TelemetryReceived;
    public event Action<DebugSocketServiceStatusEnvelopeV1>? ServiceStatusReceived;
    public event Action<DebugCommandResultEnvelopeV1>? CommandResultReceived;
    public event Action<CapabilityHandshakeWelcomeEnvelopeV1>? CapabilityWelcomeReceived;
    public event Action<HierarchySnapshotEnvelopeV1>? HierarchySnapshotReceived;
    public event Action<HierarchyDeltaEnvelopeV1>? HierarchyDeltaReceived;
    public event Action<InspectorDetailEnvelopeV1>? InspectorDetailReceived;

    public Task ConnectAsync(DebugSocketClientOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();
        Connection connection;
        lock (Admission.Gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_current != null) throw new InvalidOperationException("DebugStudio session transport is already active.");
            var server = _serverFactory(CreateServerOptions(options.ServerUri));
            connection = _current = new Connection(Admission.BeginAttempt(), server, options.ServerUri);
        }
        return ConnectAsync(connection, cancellationToken);
    }

    internal Task ConnectAsync(SessionReceiveAdmission.Attempt attempt, DebugSocketClientOptions options, CancellationToken token)
    {
        Connection connection;
        lock (Admission.Gate)
        {
            if (!Admission.Allows(attempt)) return Task.FromException(new SessionDisconnectedException());
            if (_current != null) throw new InvalidOperationException("DebugStudio session transport is already active.");
            var server = _serverFactory(CreateServerOptions(options.ServerUri));
            connection = _current = new Connection(attempt, server, options.ServerUri);
        }
        return ConnectAsync(connection, token);
    }

    private async Task ConnectAsync(Connection connection, CancellationToken token)
    {
        try
        {
            try { await ListenAsync(connection, token).ConfigureAwait(false); }
            finally { connection.ListenEnded.TrySetResult(); }
            var connected = PublishConnectedAsync(connection);
            try { await connected.WaitAsync(connection.Attempt.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (connection.Attempt.IsRetired) { _ = ObserveAsync(connected); }
        }
        catch
        {
            Task? stop;
            lock (Admission.Gate) stop = connection.Stop;
            if (stop != null) await stop.ConfigureAwait(false);
            throw;
        }
    }

    private async Task PublishConnectedAsync(Connection connection)
    {
        if (_observation?.BeforeConnected is { } beforeConnected)
            await beforeConnected().ConfigureAwait(false);
        lock (Admission.Gate)
        {
            if (Admission.Allows(connection.Attempt))
                Publish(connection, DebugSocketConnectionState.Connected,
                    $"Accepted an inbound DebugStudio.Server WebSocket on {connection.Uri}.");
        }
        _observation?.ConnectedNotificationEnded?.Invoke();
    }

    private async Task ListenAsync(Connection connection, CancellationToken callerToken)
    {
        using var accept = CancellationTokenSource.CreateLinkedTokenSource(callerToken, connection.Attempt.Token);
        try
        {
            if (_observation?.BeforeListen is { } beforeListen)
                await beforeListen().WaitAsync(accept.Token).ConfigureAwait(false);
            lock (Admission.Gate)
            {
                CheckStarting(connection, accept.Token);
                Publish(connection, DebugSocketConnectionState.Connecting,
                    $"Waiting for an inbound DebugStudio.Server WebSocket on {connection.Uri}...");
            }

            // The listener start was admitted under the gate. Its I/O is tracked by Connect, outside the gate.
            connection.Server.StartListening();
            _observation?.Listening?.Invoke();
            var context = await connection.Server.AcceptWebSocketAsync(accept.Token, _continueOnIdleTimeout).ConfigureAwait(false);
            WebSocket accepted = new AbortOnCancelWebSocket(context.WebSocket);
            var socket = _observation?.WrapSocket?.Invoke(accepted) ?? accepted;
            lock (Admission.Gate) connection.Socket = socket;

            if (_observation?.BeforeReceiveLoop is { } beforeReceive)
                await beforeReceive().WaitAsync(accept.Token).ConfigureAwait(false);

            lock (Admission.Gate)
            {
                CheckStarting(connection, accept.Token);
                connection.Receive = Task.Run(() => ReceiveAsync(connection, socket));
            }

        }
        catch (Exception ex)
        {
            lock (Admission.Gate)
            {
                if (connection.Stop == null)
                {
                    var cancelled = ex is OperationCanceledException && accept.IsCancellationRequested;
                    BeginStop(connection, cancelled ? DebugSocketConnectionState.Disconnected : DebugSocketConnectionState.Faulted,
                        cancelled ? "Disconnected." : ex.Message);
                }
            }
            throw;
        }
    }

    private void CheckStarting(Connection connection, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Admission.Allows(connection.Attempt)) throw new SessionDisconnectedException();
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        Task? stop;
        lock (Admission.Gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            stop = _current is { } connection
                ? BeginStop(connection, DebugSocketConnectionState.Disconnected, "Disconnected.", locallyRequested: true)
                : null;
        }
        if (stop != null) await stop.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task SendCommandAsync(DebugCommandEnvelopeV1 command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return SendMessageAsync(DebugSocketMessageType.DebugCommand, command, command.RequestId, cancellationToken);
    }

    public Task SendMessageAsync<TPayload>(DebugSocketMessageType messageType, TPayload payload,
        string? requestId = null, CancellationToken cancellationToken = default)
    {
        lock (Admission.Gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_current is not { } connection)
                return Task.FromException(new InvalidOperationException("DebugStudio session is not connected."));
            return SendMessageAsync(connection.Attempt, messageType, payload, requestId, cancellationToken);
        }
    }

    internal async Task SendMessageAsync<TPayload>(SessionReceiveAdmission.Attempt attempt, DebugSocketMessageType type,
        TPayload payload, string? requestId, CancellationToken callerToken)
    {
        callerToken.ThrowIfCancellationRequested();
        using var callerWait = CancellationTokenSource.CreateLinkedTokenSource(callerToken, attempt.Token);
        Task rawSend;
        lock (Admission.Gate)
        {
            if (!Admission.Allows(attempt)) throw new SessionDisconnectedException();
            if (_current is not { Socket: { } socket } connection || !ReferenceEquals(connection.Attempt, attempt))
                throw new InvalidOperationException("DebugStudio session is not connected.");

            // Register the raw operation before Close can capture the attempt's outstanding work.
            // A separate linked source belongs to the raw send until it actually returns.
            var io = CancellationTokenSource.CreateLinkedTokenSource(callerToken, attempt.Token);
            rawSend = Task.Run(() => SendCoreAsync(connection, socket, type, payload, requestId, io));
            connection.Sends.RemoveWhere(static task => task.IsCompleted);
            connection.Sends.Add(rawSend);
        }

        try { await rawSend.WaitAsync(callerWait.Token).ConfigureAwait(false); }
        catch (Exception) when (!callerToken.IsCancellationRequested && attempt.IsRetired)
        {
            _ = ObserveAsync(rawSend);
            throw new SessionDisconnectedException();
        }
        catch (OperationCanceledException)
        {
            _ = ObserveAsync(rawSend);
            throw;
        }
    }

    private static async Task SendCoreAsync<TPayload>(Connection connection, WebSocket socket, DebugSocketMessageType type,
        TPayload payload, string? requestId, CancellationTokenSource io)
    {
        using (io)
        {
            await connection.SendGate.WaitAsync(io.Token).ConfigureAwait(false);
            try
            {
                io.Token.ThrowIfCancellationRequested();
                await DebugSocketSendOperations.SendMessageAsync(socket, type, payload, requestId, io.Token)
                    .ConfigureAwait(false);
            }
            finally { connection.SendGate.Release(); }
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task? stop;
        lock (Admission.Gate)
        {
            if (_disposed) return;
            _disposed = true;
            _ = Admission.Close();
            stop = _current is { } connection
                ? BeginStop(connection, DebugSocketConnectionState.Disconnected, "Disconnected.")
                : null;
        }
        if (stop != null) await stop.ConfigureAwait(false);
    }

    private async Task ReceiveAsync(Connection connection, WebSocket socket)
    {
        // The router and all callbacks belong to the loop that decoded the message.
        // Reading _current from a late callback would assign the frame to the next connection.
        var router = new DebugSocketInboundRouter();
        var attempt = connection.Attempt;
        router.LogReceived += message => Deliver(attempt, message, LogReceived);
        router.TelemetryReceived += message => Deliver(attempt, message, TelemetryReceived);
        router.ServiceStatusReceived += message => Deliver(attempt, message, ServiceStatusReceived);
        router.CommandResultReceived += message => Deliver(attempt, message, CommandResultReceived);
        router.CapabilityWelcomeReceived += message => Deliver(attempt, message, CapabilityWelcomeReceived);
        router.HierarchySnapshotReceived += message => Deliver(attempt, message, HierarchySnapshotReceived);
        router.HierarchyDeltaReceived += message => Deliver(attempt, message, HierarchyDeltaReceived);
        router.InspectorDetailReceived += message => Deliver(attempt, message, InspectorDetailReceived);

        var result = await new DebugSocketReceiveLoop(router).RunAsync(socket, attempt.Token).ConfigureAwait(false);
        lock (Admission.Gate)
            BeginStop(connection, result.FatalError == null ? DebugSocketConnectionState.Disconnected
                : DebugSocketConnectionState.Faulted, result.Detail);
    }

    private void Deliver<T>(SessionReceiveAdmission.Attempt attempt, T message, Action<T>? handler)
    {
        _observation?.BeforeAdmission?.Invoke(message!);
        using var delivery = Admission.TryEnter(attempt);
        if (delivery == null)
        {
            _observation?.Rejected?.Invoke(message!);
            return;
        }
        _observation?.Accepted?.Invoke(message!);
        handler?.Invoke(message);
    }

    private Task BeginStop(Connection connection, DebugSocketConnectionState terminal, string detail, bool locallyRequested = false)
    {
        if (connection.Stop != null) return connection.Stop;
        var drained = Admission.Retire(connection.Attempt);
        var sends = Task.WhenAll(connection.Sends.ToArray());
        var raw = Task.WhenAll(connection.ListenEnded.Task, connection.Receive, sends, connection.Attempt.CancellationCallbacks);
        connection.Stop = Task.Run(() => StopAsync(connection, raw, sends, drained, terminal, detail));
        if (locallyRequested) Publish(connection, DebugSocketConnectionState.Disconnecting, "Disconnecting...");
        return connection.Stop;
    }

    private async Task StopAsync(Connection connection, Task raw, Task sends, Task drained,
        DebugSocketConnectionState terminal, string detail)
    {
        using var deadline = new CancellationTokenSource(TeardownWaitTimeout, _clock);
        _observation?.StopWaiting?.Invoke();
        var io = StopIoAsync(connection, sends, raw, deadline.Token);
        try { await io.WaitAsync(deadline.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            ReleaseSteps.ReportWarning($"DebugStudio session I/O did not stop within {TeardownWaitTimeout.TotalSeconds} seconds.");
            try { connection.Socket?.Abort(); }
            catch (Exception ex) { ReleaseSteps.ReportWarning($"Aborting the DebugStudio socket failed: {ex}"); }
            _observation?.StopTimedOut?.Invoke();
        }
        finally
        {
            // Dispose the listener even after the deadline so a replacement can bind the same URI.
            // The server owns the accepted socket. The detached operations still own their local resources.
            // A failed stop leaves the listener open. Dispose is tried after it and closes the listener then.
            try { ReleaseSteps.RunAll(() => connection.Server.Stop(), () => connection.Server.Dispose()); }
            catch (Exception ex) { ReleaseSteps.ReportWarning($"Disposing the DebugStudio listener failed: {ex}"); }
            _ = ReleaseIoAsync(connection, io);
        }

        if (!Admission.IsClosed) await drained.ConfigureAwait(false);
        lock (Admission.Gate)
        {
            if (ReferenceEquals(_current, connection))
            {
                _current = null;
                Publish(connection, terminal, detail);
            }
        }
    }

    private static async Task StopIoAsync(Connection connection, Task sends, Task raw, CancellationToken deadline)
    {
        await ObserveAsync(sends).ConfigureAwait(false);
        try
        {
            if (!deadline.IsCancellationRequested && connection.Socket is
                { State: WebSocketState.Open or WebSocketState.CloseReceived } socket)
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "server-disconnect", deadline)
                    .ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { ReleaseSteps.ReportWarning($"Closing the DebugStudio socket failed: {ex}"); }
        await ObserveAsync(raw).ConfigureAwait(false);
    }

    private async Task ReleaseIoAsync(Connection connection, Task io)
    {
        await ObserveAsync(io).ConfigureAwait(false);
        connection.SendGate.Dispose();
        connection.Attempt.Stop.Dispose();
        _observation?.IoEnded?.Invoke();
    }

    private static async Task ObserveAsync(Task work)
    {
        try { await work.ConfigureAwait(false); }
        catch (OperationCanceledException) { }
        catch (Exception ex) { ReleaseSteps.ReportWarning($"DebugStudio session I/O ended with an error: {ex}"); }
    }

    private void Publish(Connection connection, DebugSocketConnectionState state, string detail)
    {
        if (!ReferenceEquals(Admission.Current, connection.Attempt) || Admission.IsClosed) return;
        _state = state;
        ConnectionStateChanged?.Invoke(new DebugSocketConnectionSnapshot(state, connection.Uri, detail, DateTimeOffset.Now));
    }

    private DebugStudioServerOptions CreateServerOptions(Uri uri)
    {
        if (!_serverOptions.Enabled) throw new InvalidOperationException("DebugStudio server transport is disabled.");
        if (!string.Equals(uri.Scheme, Uri.UriSchemeWs, StringComparison.OrdinalIgnoreCase))
            throw new NotSupportedException("DebugStudio server transport currently supports only ws:// endpoints.");

        return new DebugStudioServerOptions
        {
            Host = uri.Host,
            Port = uri.Port,
            WebSocketPath = string.IsNullOrWhiteSpace(uri.AbsolutePath) ? "/" : uri.AbsolutePath,
            Enabled = true,
            AcceptTimeoutSeconds = _serverOptions.AcceptTimeoutSeconds,
        };
    }

    private sealed class Connection(SessionReceiveAdmission.Attempt attempt, DebugStudioWebSocketServer server, Uri uri)
    {
        internal SessionReceiveAdmission.Attempt Attempt { get; } = attempt;
        internal DebugStudioWebSocketServer Server { get; } = server;
        internal Uri Uri { get; } = uri;
        internal SemaphoreSlim SendGate { get; } = new(1, 1);
        internal HashSet<Task> Sends { get; } = new();
        internal WebSocket? Socket { get; set; }
        internal TaskCompletionSource ListenEnded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Task Receive { get; set; } = Task.CompletedTask;
        internal Task? Stop { get; set; }
    }

    internal sealed class Observation
    {
        internal Func<Task>? BeforeListen { get; init; }
        internal Action? Listening { get; init; }
        internal Func<Task>? BeforeReceiveLoop { get; init; }
        internal Func<Task>? BeforeConnected { get; init; }
        internal Action? ConnectedNotificationEnded { get; init; }
        internal Func<WebSocket, WebSocket>? WrapSocket { get; init; }
        internal Action<object>? BeforeAdmission { get; init; }
        internal Action<object>? Accepted { get; init; }
        internal Action<object>? Rejected { get; init; }
        internal Action? StopWaiting { get; init; }
        internal Action? StopTimedOut { get; init; }
        internal Action? IoEnded { get; init; }
    }
}
