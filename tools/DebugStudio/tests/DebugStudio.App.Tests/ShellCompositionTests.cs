#nullable enable

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using DebugStudio.Core.Services;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Wpf.Shell;
using DebugStudio.App.Features.Session;
using DebugStudio.App.Features.LogViewer;
using DebugStudio.App.Features.Hierarchy;
using DebugStudio.App.Features.Inspector;
using DebugStudio.App.Features.Telemetry;
using DebugStudio.App.Features.Commands;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Stores;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.App.Tests;

/// <summary>
/// shell composition の不変条件と組み立て安全性を検証する。
/// AvalonDock drag/drop や pixel layout に依存せず、
/// ViewModelレベルでの契約を守っているかを確認。
/// </summary>
[Collection(DebugStudioStaCollection.Name)]
public sealed class ShellCompositionTests
{
    #region ToolWindowDefinition Tests

    [Fact]
    public void ToolWindowDefinition_正常なパラメータで構築できる()
    {
        // Arrange
        var id = "test-window";
        var title = "Test Window";
        var description = "Test description";
        var placement = ToolWindowPlacement.Left;

        // Act
        var definition = new ToolWindowDefinition(id, title, description, placement);

        // Assert
        Assert.Equal(id, definition.Id);
        Assert.Equal(title, definition.Title);
        Assert.Equal(description, definition.Description);
        Assert.Equal(placement, definition.DefaultPlacement);
        Assert.Equal(ToolWindowDockKind.Anchorable, definition.DefaultDockKind);
        Assert.Equal("left", definition.DefaultGroupKey);
        Assert.Equal(0, definition.DefaultOrder);
        Assert.False(definition.CanClose);
        Assert.False(definition.CanHide);
    }

    [Fact]
    public void ToolWindowDefinition_空文字列のIdで例外を投げる()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new ToolWindowDefinition("", "Title", "Description", ToolWindowPlacement.Center));

        Assert.Contains("id", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToolWindowDefinition_ホワイトスペースのIdで例外を投げる()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new ToolWindowDefinition("   ", "Title", "Description", ToolWindowPlacement.Center));

        Assert.Contains("id", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToolWindowDefinition_空文字列のTitleで例外を投げる()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new ToolWindowDefinition("test-id", "", "Description", ToolWindowPlacement.Center));

        Assert.Contains("title", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToolWindowDefinition_ホワイトスペースのTitleで例外を投げる()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new ToolWindowDefinition("test-id", "  \t  ", "Description", ToolWindowPlacement.Center));

        Assert.Contains("title", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToolWindowDefinition_nullのDescriptionを空文字列に正規化する()
    {
        // Act
        var definition = new ToolWindowDefinition("test-id", "Title", null!, ToolWindowPlacement.Right);

        // Assert
        Assert.Equal(string.Empty, definition.Description);
    }

    [Theory]
    [InlineData(ToolWindowPlacement.Left)]
    [InlineData(ToolWindowPlacement.Center)]
    [InlineData(ToolWindowPlacement.Right)]
    [InlineData(ToolWindowPlacement.Bottom)]
    public void ToolWindowDefinition_すべてのPlacement値をサポートする(ToolWindowPlacement placement)
    {
        // Act
        var definition = new ToolWindowDefinition("test-id", "Title", "Description", placement);

        // Assert
        Assert.Equal(placement, definition.DefaultPlacement);
    }

    #endregion

    #region ToolWindowDescriptorViewModel Tests

    [Fact]
    public void ToolWindowDescriptor_定義とContentで構築できる()
    {
        // Arrange
        var definition = new ToolWindowDefinition("test-id", "Test Window", "Description", ToolWindowPlacement.Left);
        var contentViewModel = new object();

        // Act
        var descriptor = new ToolWindowDescriptorViewModel(definition, contentViewModel);

        // Assert
        Assert.Same(definition, descriptor.Definition);
        Assert.Same(contentViewModel, descriptor.ContentViewModel);
        Assert.Equal(definition.Id, descriptor.Id);
        Assert.Equal(definition.Title, descriptor.Title);
        Assert.Equal(definition.Description, descriptor.Description);
        Assert.Equal(definition.DefaultPlacement, descriptor.Placement);
    }

    [Fact]
    public void ToolWindowDescriptor_nullの定義で例外を投げる()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ToolWindowDescriptorViewModel(null!, new object()));

        Assert.Contains("definition", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToolWindowDescriptor_nullのContentViewModelで例外を投げる()
    {
        // Act & Assert
        var definition = new ToolWindowDefinition("test-id", "Title", "Description", ToolWindowPlacement.Left);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ToolWindowDescriptorViewModel(definition, null!));

        Assert.Contains("contentViewModel", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    [Fact]
    public void ShellInventoryPreservesOrderAndLooksUpOrdinalIds()
    {
        var first = CreateDescriptor("first", ToolWindowPlacement.Left);
        var second = CreateDescriptor("second", ToolWindowPlacement.Center);
        ToolWindowDescriptorViewModel[] source = [second, first];
        var shell = new ShellLayoutViewModel(["first"], source);

        source[0] = first;
        Assert.Equal(new[] { second, first }, shell.Inventory);
        Assert.True(shell.TryGetWindow("second", out var found));
        Assert.Same(second, found);
        Assert.False(shell.TryGetWindow("SECOND", out _));
        Assert.False(shell.TryGetWindow("", out _));
        Assert.Throws<ArgumentException>(() => new ShellLayoutViewModel(["first"], first, first));
    }

    #region Session Listener UI Tests

    [Fact]
    public async Task SessionWindowViewModel_初期表示が待受UI向けになる()
    {
        var (_, _, _, _, _, _, session) = CreateSessionHarness();

        await using var viewModel = session;

        Assert.Equal("Stopped", viewModel.ConnectionState);
        Assert.Equal("Ready to listen for a Unity connection.", viewModel.ConnectionDetail);
        Assert.Equal("Idle", viewModel.CapabilityStatus);
        Assert.Equal("Start listening to negotiate capabilities when Unity connects.", viewModel.CapabilityDetail);
        Assert.Equal("Unity: Unknown / Session: n/a", viewModel.SessionIdentityText);
    }

    [Fact]
    public async Task SessionWindowViewModel_接続状態を待受UI表現へ変換する()
    {
        var (transport, _, _, _, _, _, session) = CreateSessionHarness();
        var listenUri = new Uri("ws://127.0.0.1:5011/debugsocket/");

        await using var viewModel = session;

        transport.RaiseConnectionStateChanged(new DebugSocketConnectionSnapshot(
            DebugSocketConnectionState.Connecting,
            listenUri,
            "Connecting...",
            DateTimeOffset.UtcNow));
        DebugStudioStaFixture.PumpDisplay();

        Assert.Equal("Listening", viewModel.ConnectionState);
        Assert.Equal($"Listening for an inbound Unity WebSocket on {listenUri}.", viewModel.ConnectionDetail);

        transport.RaiseConnectionStateChanged(new DebugSocketConnectionSnapshot(
            DebugSocketConnectionState.Connected,
            listenUri,
            "Connected.",
            DateTimeOffset.UtcNow));
        DebugStudioStaFixture.PumpDisplay();

        Assert.Equal("Attached", viewModel.ConnectionState);
        Assert.Equal($"Unity is connected on {listenUri}.", viewModel.ConnectionDetail);
        Assert.Contains("[listener] Unity is connected", viewModel.RecentActivity[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task SessionWindowViewModel_能力交渉詳細を待受UI向けへ変換する()
    {
        var (_, capabilityStateStore, _, _, _, _, session) = CreateSessionHarness();

        await using var viewModel = session;

        capabilityStateStore.ResetForConnect(new Uri("ws://127.0.0.1:5011/debugsocket/"));
        DebugStudioStaFixture.PumpDisplay();

        Assert.Equal("Negotiating", viewModel.CapabilityStatus);
        Assert.Equal("Negotiating capabilities with the connected Unity session.", viewModel.CapabilityDetail);
    }

    #endregion

    #region Helper Methods

    private static ToolWindowDescriptorViewModel CreateDescriptor(string id, ToolWindowPlacement placement)
    {
        var (kind, group) = placement switch
        {
            ToolWindowPlacement.Left => (ToolWindowDockKind.Anchorable, "left-stack"),
            ToolWindowPlacement.Center => (ToolWindowDockKind.Document, "center-documents"),
            _ => throw new ArgumentOutOfRangeException(nameof(placement)),
        };
        var definition = new ToolWindowDefinition(
            id,
            $"Title-{id}",
            $"Description for {id}",
            placement, kind, group);
        return new ToolWindowDescriptorViewModel(definition, new object());
    }

    private static (FakeSessionTransport Transport, CapabilityStateStore CapabilityStateStore, CommandStore CommandStore,
        TelemetryWindowViewModel Telemetry, CommandWindowViewModel Commands, LogViewerViewModel LogViewer, SessionWindowViewModel Session)
        CreateSessionHarness()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var logStore = new LogStore(capacity: 256);
        var hierarchyStore = new HierarchyStore();
        var inspectorStore = new InspectorStore();
        var telemetryStore = new TelemetryStore();
        var commandStore = new CommandStore();
        var capabilityHandshakeService = new CapabilityHandshakeService();
        var capabilityStateStore = new CapabilityStateStore(capabilityHandshakeService.LocalSupportedCapabilities);
        var transport = new FakeSessionTransport();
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
        var logQueryService = new LogQueryService();
        var logExportService = new LogExportService(
            logStore,
            logQueryService,
            new DebugStudio.Export.Writers.ILogExportWriter[]
            {
                new DebugStudio.Export.Writers.NdjsonLogExportWriter(),
                new DebugStudio.Export.Writers.CsvLogExportWriter(),
                new DebugStudio.Export.Writers.ElasticBulkLogExportWriter(),
            });

        return (
            transport,
            capabilityStateStore,
            commandStore,
            new TelemetryWindowViewModel(dispatcher, telemetryStore, capabilityStateStore),
            new CommandWindowViewModel(dispatcher, commandStore, capabilityStateStore, commandService),
            new LogViewerViewModel(dispatcher, logStore, logQueryService, logExportService),
            new SessionWindowViewModel(dispatcher, sessionService, capabilityStateStore));
    }

#pragma warning disable CS0067
    private sealed class FakeSessionTransport : ISessionTransport
    {
        public DebugSocketConnectionState State { get; private set; } = DebugSocketConnectionState.Disconnected;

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
            State = DebugSocketConnectionState.Connecting;
            return Task.CompletedTask;
        }

        public Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            State = DebugSocketConnectionState.Disconnected;
            return Task.CompletedTask;
        }

        public Task SendCommandAsync(DebugCommandEnvelopeV1 command, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendMessageAsync<TPayload>(
            DebugSocketMessageType messageType,
            TPayload payload,
            string? requestId = null,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public void RaiseConnectionStateChanged(DebugSocketConnectionSnapshot snapshot)
        {
            State = snapshot.State;
            ConnectionStateChanged?.Invoke(snapshot);
        }
    }
#pragma warning restore CS0067

    #endregion
}
