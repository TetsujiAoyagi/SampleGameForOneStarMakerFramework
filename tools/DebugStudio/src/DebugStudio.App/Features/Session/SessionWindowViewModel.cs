#nullable enable


using DebugStudio.Wpf.Foundation.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Threading;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.Core.Formatting;
using DebugStudio.App.Core.Formatting;
using DebugStudio.Core.Models;
using DebugStudio.App.Core.Services;
using DebugStudio.Core.Stores;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;

namespace DebugStudio.App.Features.Session;

/// <summary>
/// Session window/panel 専用 ViewModel。
/// 接続制御と capability/session サマリーを shell から切り離して保持する。
/// </summary>
public sealed class SessionWindowViewModel : ObservableObject, IAsyncDisposable
{
    private const int MaxActivityItems = 200;
    private const string CapabilityIdleDetail = "Start listening to negotiate capabilities when Unity connects.";

    private readonly UiNotificationSubscription _connectionDisplay;
    private readonly UiNotificationSubscription _capabilityDisplay;
    private readonly UiNotificationSubscription _activityDisplay;
    private readonly UiNotificationSubscription _operationDisplay;
    private volatile bool _connecting;
    private volatile bool _disconnecting;
    private readonly SessionService _sessionService;
    private readonly CapabilityStateStore _capabilityStateStore;
    private readonly AutoListenService? _autoListen;
    private string _serverUri = DebugSocketClientOptions.DefaultServerUri.ToString();
    private string _connectionState = "Stopped";
    private string _connectionDetail = "Ready to listen for a Unity connection.";
    private string _capabilityStatus = "Idle";
    private string _capabilityDetail = CapabilityIdleDetail;
    private string _negotiatedCapabilitiesText = "Negotiated: None";
    private string _sessionIdentityText = "Unity: Unknown / Session: n/a";
    private string _localCapabilitiesText = "Local: None";
    private string _remoteCapabilitiesText = "Remote: None";

    public SessionWindowViewModel(
        Dispatcher dispatcher,
        SessionService sessionService,
        CapabilityStateStore capabilityStateStore,
        AutoListenService? autoListen = null)
    {
        _connectionDisplay = new UiNotificationSubscription(dispatcher);
        _capabilityDisplay = new UiNotificationSubscription(dispatcher);
        _activityDisplay = new UiNotificationSubscription(dispatcher, MaxActivityItems);
        _operationDisplay = new UiNotificationSubscription(dispatcher, capacity: 2);
        _sessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));
        _capabilityStateStore = capabilityStateStore ?? throw new ArgumentNullException(nameof(capabilityStateStore));
        _autoListen = autoListen;

        RecentActivity = new ObservableCollection<string>();
        ConnectCommand = new AsyncRelayCommand(StartConnect, CanConnect);
        DisconnectCommand = new AsyncRelayCommand(StartDisconnect, CanDisconnect);

        _sessionService.DisplayResetting += ResetDisplay;
        _sessionService.ConnectionStateChanged += OnConnectionStateChanged;
        _sessionService.LogReceived += OnLogReceived;
        _sessionService.TelemetryReceived += OnTelemetryReceived;
        _sessionService.ServiceStatusReceived += OnServiceStatusReceived;
        _sessionService.CommandResultReceived += OnCommandResultReceived;
        _sessionService.CapabilityWelcomeReceived += OnCapabilityWelcomeReceived;
        _sessionService.HierarchySnapshotReceived += OnHierarchySnapshotReceived;
        _sessionService.HierarchyDeltaReceived += OnHierarchyDeltaReceived;
        _sessionService.InspectorDetailReceived += OnInspectorDetailReceived;
        _capabilityStateStore.Changed += OnCapabilityStateChanged;
        if (_autoListen != null) _autoListen.Changed += OnAutoListenChanged;

        RefreshCapability(static () => true);
    }

    public string ServerUri
    {
        get => _serverUri;
        set => SetProperty(ref _serverUri, value);
    }

    public string ConnectionState
    {
        get => _connectionState;
        private set => SetProperty(ref _connectionState, value);
    }

    public string ConnectionDetail
    {
        get => _connectionDetail;
        private set => SetProperty(ref _connectionDetail, value);
    }

    public string CapabilityStatus
    {
        get => _capabilityStatus;
        private set => SetProperty(ref _capabilityStatus, value);
    }

    public string CapabilityDetail
    {
        get => _capabilityDetail;
        private set => SetProperty(ref _capabilityDetail, value);
    }

    public string NegotiatedCapabilitiesText
    {
        get => _negotiatedCapabilitiesText;
        private set => SetProperty(ref _negotiatedCapabilitiesText, value);
    }

    public string SessionIdentityText
    {
        get => _sessionIdentityText;
        private set => SetProperty(ref _sessionIdentityText, value);
    }

    public string LocalCapabilitiesText
    {
        get => _localCapabilitiesText;
        private set => SetProperty(ref _localCapabilitiesText, value);
    }

    public string RemoteCapabilitiesText
    {
        get => _remoteCapabilitiesText;
        private set => SetProperty(ref _remoteCapabilitiesText, value);
    }

    public ObservableCollection<string> RecentActivity { get; }

    public AsyncRelayCommand ConnectCommand { get; }

    public AsyncRelayCommand DisconnectCommand { get; }

    public async ValueTask DisposeAsync()
    {
        try { StopDisplay(); }
        finally { await _sessionService.DisposeAsync().ConfigureAwait(false); }
    }

    internal void StopDisplay()
    {
        ReleaseSteps.RunAll(
            () => _connectionDisplay.Dispose(),
            () => _capabilityDisplay.Dispose(),
            () => _activityDisplay.Dispose(),
            () => _operationDisplay.Dispose(),
            () => _sessionService.DisplayResetting -= ResetDisplay,
            () => { if (_autoListen != null) _autoListen.Changed -= OnAutoListenChanged; },
            () => _sessionService.ConnectionStateChanged -= OnConnectionStateChanged,
            () => _sessionService.LogReceived -= OnLogReceived,
            () => _sessionService.TelemetryReceived -= OnTelemetryReceived,
            () => _sessionService.ServiceStatusReceived -= OnServiceStatusReceived,
            () => _sessionService.CommandResultReceived -= OnCommandResultReceived,
            () => _sessionService.CapabilityWelcomeReceived -= OnCapabilityWelcomeReceived,
            () => _sessionService.HierarchySnapshotReceived -= OnHierarchySnapshotReceived,
            () => _sessionService.HierarchyDeltaReceived -= OnHierarchyDeltaReceived,
            () => _sessionService.InspectorDetailReceived -= OnInspectorDetailReceived,
            () => _capabilityStateStore.Changed -= OnCapabilityStateChanged);

    }

    private bool CanConnect()
    {
        if (_connecting || _sessionService.IsClosing) return false;
        if (_autoListen != null) return _autoListen.CanStart;
        return _sessionService.State is DebugSocketConnectionState.Disconnected or DebugSocketConnectionState.Faulted;
    }

    private bool CanDisconnect()
    {
        if (_disconnecting || _sessionService.IsClosing) return false;
        // AutoListen は retry/backoff 中も停止可能にする。
        // transport state だけを見ると Disconnected に見える故障待機中に Stop が隠れてしまう。
        if (_autoListen != null) return _autoListen.CanStop;
        return _sessionService.State is DebugSocketConnectionState.Connected or
            DebugSocketConnectionState.Connecting or
            DebugSocketConnectionState.Disconnecting;
    }

    private Task StartConnect()
    {
        _connecting = true;
        _ = RunConnectAsync(ServerUri);
        return Task.CompletedTask;
    }

    private async Task RunConnectAsync(string address)
    {
        // 試行を始める前の入力エラーは、押した時点の試行（終わった前回の試行か null）に結び付ける。
        // 表示までに次の試行が始まっていれば、現試行の表示を優先する。
        var attempt = _sessionService.CaptureAttempt();
        string? error = null;
        var inputError = false;
        try
        {
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeWs && uri.Scheme != Uri.UriSchemeWss))
            {
                error = "Enter a valid ws:// or wss:// listen URI.";
                inputError = true;
                QueueActivity(static () => "[local] invalid listen URI");
                return;
            }

            var options = new DebugSocketClientOptions { ServerUri = uri };
            if (_autoListen != null) _autoListen.Start(options);
            else
            {
                var operation = _sessionService.ConnectAsync(options);
                attempt = _sessionService.CaptureAttempt();
                try { await operation.ConfigureAwait(false); }
                catch (Exception ex) { error = DebugSocketConnectionErrorFormatter.Format(uri, ex); }
            }
        }
        catch (Exception ex) { error = ex.Message; }
        finally
        {
            _connecting = false;
            _operationDisplay.Post(valid =>
            {
                if (error != null && ReferenceEquals(attempt, _sessionService.CaptureAttempt()))
                {
                    ConnectionDetail = error;
                    if (valid() && !inputError) QueueActivity(() => $"[connect-error] {error}");
                }
                if (valid()) ConnectCommand.RaiseCanExecuteChanged();
            });
        }
    }

    private Task StartDisconnect()
    {
        _disconnecting = true;
        _ = RunDisconnectAsync(_sessionService.CaptureAttempt());
        return Task.CompletedTask;
    }

    private async Task RunDisconnectAsync(SessionReceiveAdmission.Attempt? attempt)
    {
        string? error = null;
        try
        {
            if (_autoListen != null) await _autoListen.StopAsync().ConfigureAwait(false);
            else await _sessionService.DisconnectAsync().ConfigureAwait(false);
        }
        catch (Exception ex) { error = ex.Message; }

        _disconnecting = false;
        _operationDisplay.Post(valid =>
        {
            if (error != null && ReferenceEquals(attempt, _sessionService.CaptureAttempt()))
            {
                ConnectionDetail = error;
                if (valid()) QueueActivity(() => $"[disconnect-error] {error}");
            }
            if (valid()) DisconnectCommand.RaiseCanExecuteChanged();
        });
    }

    private void ResetDisplay()
    {
        _connectionDisplay.Reset();
        _capabilityDisplay.Reset();
    }

    private void OnConnectionStateChanged(DebugSocketConnectionSnapshot snapshot)
    {
        var detail = BuildConnectionDetail(snapshot);
        QueueActivity(() => $"[{snapshot.Timestamp:HH:mm:ss}] [listener] {detail}");
        _connectionDisplay.Post(valid =>
        {
            ConnectionState = BuildConnectionState(snapshot);
            if (valid()) ConnectionDetail = detail;
            if (valid()) ConnectCommand.RaiseCanExecuteChanged();
            if (valid()) DisconnectCommand.RaiseCanExecuteChanged();
        });
    }

    private void OnAutoListenChanged() => _operationDisplay.Post(valid =>
    {
        ConnectCommand.RaiseCanExecuteChanged();
        if (valid()) DisconnectCommand.RaiseCanExecuteChanged();
    });

    private void OnLogReceived(LogRecord log)
    {
        QueueActivity(() => log.Summary);
    }

    private void OnTelemetryReceived(DebugTelemetryEnvelopeV1 telemetry)
    {
        QueueActivity(() => DebugStudioTextFormatter.FormatTelemetry(telemetry));
    }

    private void OnServiceStatusReceived(DebugSocketServiceStatusEnvelopeV1 status)
    {
        QueueActivity(() => DebugStudioTextFormatter.FormatServiceStatus(status));
    }

    private void OnCommandResultReceived(DebugCommandResultEnvelopeV1 result)
    {
        QueueActivity(() => DebugStudioTextFormatter.FormatCommandResult(result));
    }

    private void OnCapabilityWelcomeReceived(CapabilityHandshakeWelcomeEnvelopeV1 welcome)
    {
        QueueActivity(() => DebugStudioTextFormatter.FormatCapabilityWelcome(welcome));
    }

    private void OnHierarchySnapshotReceived(HierarchySnapshotEnvelopeV1 snapshot)
    {
        QueueActivity(() => DebugStudioTextFormatter.FormatHierarchySnapshot(snapshot));
    }

    private void OnHierarchyDeltaReceived(HierarchyDeltaEnvelopeV1 delta)
    {
        QueueActivity(() => DebugStudioTextFormatter.FormatHierarchyDelta(delta));
    }

    private void OnInspectorDetailReceived(InspectorDetailEnvelopeV1 detail)
    {
        QueueActivity(() => DebugStudioTextFormatter.FormatInspectorDetail(detail));
    }

    private void OnCapabilityStateChanged(CapabilityStateSnapshot _) => _capabilityDisplay.Post(RefreshCapability);

    private void RefreshCapability(Func<bool> valid)
    {
        var snapshot = _capabilityStateStore.GetSnapshot();
        if (valid()) CapabilityStatus = snapshot.HandshakeState;
        if (valid()) CapabilityDetail = BuildCapabilityDetail(snapshot);
        if (valid()) NegotiatedCapabilitiesText =
            $"Negotiated: {DebugStudioTextFormatter.FormatCapabilities(snapshot.NegotiatedCapabilities)}";
        if (valid()) SessionIdentityText = $"Unity: {snapshot.RemoteName} / Session: {snapshot.SessionId ?? "n/a"}";
        if (valid()) LocalCapabilitiesText =
            $"Local: {DebugStudioTextFormatter.FormatCapabilities(snapshot.LocalSupportedCapabilities)}";
        if (valid()) RemoteCapabilitiesText =
            $"Remote: {DebugStudioTextFormatter.FormatCapabilities(snapshot.RemoteSupportedCapabilities)}";
    }

    private static string BuildConnectionState(DebugSocketConnectionSnapshot snapshot)
    {
        // transport の内部 state 名は client/server 共通の抽象名のまま維持しつつ、
        // WPF 上では「Unity からの着信待ち」であることが伝わる表現へ寄せる。
        return snapshot.State switch
        {
            DebugSocketConnectionState.Disconnected => "Stopped",
            DebugSocketConnectionState.Connecting => "Listening",
            DebugSocketConnectionState.Connected => "Attached",
            DebugSocketConnectionState.Disconnecting => "Stopping",
            DebugSocketConnectionState.Faulted => "Faulted",
            _ => snapshot.State.ToString(),
        };
    }

    private static string BuildConnectionDetail(DebugSocketConnectionSnapshot snapshot)
    {
        return snapshot.State switch
        {
            DebugSocketConnectionState.Disconnected when string.IsNullOrWhiteSpace(snapshot.Detail) ||
                                                        string.Equals(snapshot.Detail, "Ready.", StringComparison.Ordinal) =>
                "Listening is stopped.",
            DebugSocketConnectionState.Connecting when snapshot.ServerUri is not null =>
                $"Listening for an inbound Unity WebSocket on {snapshot.ServerUri}.",
            DebugSocketConnectionState.Connected when snapshot.ServerUri is not null =>
                $"Unity is connected on {snapshot.ServerUri}.",
            DebugSocketConnectionState.Disconnecting => "Stopping the Unity listener...",
            _ => snapshot.Detail,
        };
    }

    private static string BuildCapabilityDetail(CapabilityStateSnapshot snapshot)
    {
        return snapshot.HandshakeState switch
        {
            "Idle" => CapabilityIdleDetail,
            "Negotiating" when snapshot.SessionId is null =>
                "Negotiating capabilities with the connected Unity session.",
            _ => snapshot.Detail,
        };
    }

    private void QueueActivity(Func<string> capture)
    {
        try
        {
            var line = capture();
            _activityDisplay.Post(valid =>
            {
                RecentActivity.Insert(0, line);
                while (valid() && RecentActivity.Count > MaxActivityItems)
                    RecentActivity.RemoveAt(RecentActivity.Count - 1);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError($"Capturing DebugStudio session activity failed: {ex}");
        }
    }
}
