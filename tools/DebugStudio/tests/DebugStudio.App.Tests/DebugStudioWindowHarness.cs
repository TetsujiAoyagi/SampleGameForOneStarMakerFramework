using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Text.Json;
using DebugStudio.App.Core.Composition;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.App.Features.Shell;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;

namespace DebugStudio.App.Tests;

internal sealed class DebugStudioWindowHarness : IAsyncDisposable
{
    private readonly DebugStudioStaHost _sta;
    private readonly TaskCompletionSource _closed = Signal();
    private MainWindow? _window;
    private TaskCompletionSource _flushed = Signal();
    internal readonly TaskCompletionSource Listening = Signal();
    internal readonly TaskCompletionSource Cutoff = Signal();
    internal readonly TaskCompletionSource WritersDrained = Signal();
    internal readonly TaskCompletionSource EnteredClosed = Signal();
    internal readonly string DirectoryPath;
    internal readonly Uri UnityUri = AllocateUri("debugsocket");
    internal readonly Uri CliUri = AllocateUri("cli-control");
    internal SessionService Session { get; private set; } = null!;
    internal Task Closed => _closed.Task;
    // Window.DataContext belongs to the STA. Tests may hold the view model, and read display state through OnUiAsync.
    internal MainWindowViewModel ViewModel { get; private set; } = null!;
    internal InspectorStore InspectorStore => (InspectorStore)typeof(DebugStudio.App.Features.Inspector.InspectorViewModel)
        .GetField("_inspectorStore", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ViewModel.Inspector)!;
    internal HierarchyStore HierarchyStore => (HierarchyStore)typeof(DebugStudio.App.Features.Hierarchy.HierarchyViewModel)
        .GetField("_hierarchyStore", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ViewModel.Hierarchy)!;
    internal CommandStore CommandStore => (CommandStore)typeof(DebugStudio.App.Features.Commands.CommandWindowViewModel)
        .GetField("_commandStore", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ViewModel.Commands)!;
    internal int LayoutSaves;
    internal int WriterCompletions;

    internal DebugStudioWindowHarness(DebugStudioStaHost sta, string? output = null)
    {
        _sta = sta;
        var root = Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_EVIDENCE") ??
            Path.Combine(Path.GetTempPath(), "DebugStudioR4");
        DirectoryPath = output ?? Path.Combine(root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DirectoryPath);
    }

    internal async Task OpenAsync(bool autoListen, Func<DebugStudioWindowHarness, AppCompositionRoot.Inputs>? configure = null)
    {
        var configuration = configure?.Invoke(this) ?? Inputs(new() { Listening = () => Listening.TrySetResult() });
        await _sta.QueueAsync(_ =>
        {
            _window = new AppCompositionRoot().CreateMainWindow(autoListen, configuration);
            ViewModel = (MainWindowViewModel)_window.DataContext;
            _window.Closed += (_, _) => _closed.TrySetResult();
            _window.Show();
        });
    }

    internal AppCompositionRoot.Inputs Inputs(DebugStudioServerSessionTransport.Observation observation,
        TimeProvider? clock = null, Action? beforeSave = null, Action<string>? onError = null,
        Action? beforeCli = null, Action? beforeFailure = null, Action? afterPending = null,
        Action? sendEnded = null)
    {
        return new AppCompositionRoot.Inputs
        {
            UnityUri = UnityUri, ControlUri = CliUri,
            LayoutPath = Path.Combine(DirectoryPath, "layout.xml"),
            LogDirectory = Path.Combine(DirectoryPath, "logs"),
            TelemetryDirectory = Path.Combine(DirectoryPath, "telemetry"),
            Clock = clock, Transport = observation,
            Cutoff = () => Cutoff.TrySetResult(),
            WritersDrained = () => { Interlocked.Increment(ref WriterCompletions); WritersDrained.TrySetResult(); },
            ClosedEntering = () => EnteredClosed.TrySetResult(),
            BeforeSaveLayout = () => { Interlocked.Increment(ref LayoutSaves); beforeSave?.Invoke(); },
            Composed = service => Session = service,
            PersistenceError = onError, BeforeCliAdmission = beforeCli, BeforeDispatchFailure = beforeFailure,
            AfterTrackingPending = afterPending,
            RequestSendEnded = sendEnded,
            LogWriterCreated = writer => writer.Flushed = OnFlushed,
            TelemetryWriterCreated = writer => writer.Flushed = OnFlushed,
        };
    }

    internal async Task<ClientWebSocket> AttachAsync(bool manual, string? sessionId = "test-session", Task? listening = null)
    {
        var socket = new ClientWebSocket();
        var connecting = manual ? Session.ConnectAsync(new DebugSocketClientOptions { ServerUri = UnityUri }) : Task.CompletedTask;
        try
        {
            await (listening ?? Listening.Task).WaitAsync(DebugStudioStaHost.Limit);
            using var timeout = new CancellationTokenSource(DebugStudioStaHost.Limit);
            await socket.ConnectAsync(UnityUri, timeout.Token);
            if (sessionId != null)
            {
                var hello = await ReceiveAsync(socket, timeout.Token);
                Assert.Equal(DebugSocketMessageType.CapabilityHello, (DebugSocketMessageType)hello.MessageType);
                var welcomed = Signal();
                void OnWelcome(CapabilityHandshakeWelcomeEnvelopeV1 message)
                {
                    if (message.SessionId == sessionId) welcomed.TrySetResult();
                }
                Session.CapabilityWelcomeReceived += OnWelcome;
                try
                {
                    await WelcomeAsync(socket, sessionId);
                    await welcomed.Task.WaitAsync(DebugStudioStaHost.Limit);
                }
                finally { Session.CapabilityWelcomeReceived -= OnWelcome; }
                await connecting.WaitAsync(DebugStudioStaHost.Limit);
            }
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    internal async Task<ClientWebSocket> ConnectCliAsync()
    {
        var socket = new ClientWebSocket();
        try
        {
            using var timeout = new CancellationTokenSource(DebugStudioStaHost.Limit);
            await socket.ConnectAsync(CliUri, timeout.Token);
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    internal Task CloseAsync() => _sta.QueueAsync(_ => _window!.Close());
    internal Task OnUiAsync(Action<MainWindowViewModel> action) => _sta.QueueAsync(_ => action(ViewModel));
    internal Task OnWindowAsync(Action<MainWindow> action) => _sta.QueueAsync(_ => action(_window!));
    internal Task ShutdownApplicationAsync() => _sta.QueueAsync(app => app.Shutdown());
    internal Task PumpAsync() => _sta.QueueAsync(_ => DebugStudioStaFixture.PumpDisplay());

    public async ValueTask DisposeAsync()
    {
        if (_window == null || EnteredClosed.Task.IsCompleted) return;
        await CloseAsync();
        await Closed.WaitAsync(DebugStudioStaHost.Limit);
    }

    internal static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal static Uri AllocateUri(string route)
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return new Uri($"ws://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}/{route}/");
    }

    internal static Task SendAsync<T>(WebSocket socket, DebugSocketMessageType type, T item, string? requestId = null) =>
        socket.SendAsync(new ArraySegment<byte>(DebugSocketProtocol.SerializeMessage(type, item, requestId)),
            WebSocketMessageType.Binary, true, CancellationToken.None).WaitAsync(DebugStudioStaHost.Limit);

    internal static async Task<DebugSocketEnvelopeV1> ReceiveAsync(WebSocket socket, CancellationToken token = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(DebugStudioStaHost.Limit);
        using var message = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), limit.Token);
            Assert.Equal(WebSocketMessageType.Binary, result.MessageType);
            message.Write(buffer, 0, result.Count);
            if (!result.EndOfMessage) continue;
            Assert.True(DebugSocketProtocol.TryDeserializeEnvelope(message.ToArray(), out var envelope));
            return Assert.IsType<DebugSocketEnvelopeV1>(envelope);
        }
    }

    internal static async Task WelcomeAsync(WebSocket socket, string id) =>
        await SendAsync(socket, DebugSocketMessageType.CapabilityWelcome, new CapabilityHandshakeWelcomeEnvelopeV1
        {
            SessionId = id, ServerName = id, SelectedSchemaVersion = 1,
            NegotiatedCapabilities = DebugStudioCapability.DebugCommand | DebugStudioCapability.CommandResult |
                DebugStudioCapability.InspectorQuery | DebugStudioCapability.InspectorDetail,
        });

    internal static Task LogAsync(WebSocket socket, string id) => SendAsync(socket, DebugSocketMessageType.Log, new LogEnvelopeV1
    {
        SchemaVersion = 1, Message = id, Category = "r4-test", ApplicationName = "test",
        TimestampUnixTimeMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
    });

    internal static Task TelemetryAsync(WebSocket socket, string id) => SendAsync(socket, DebugSocketMessageType.Telemetry,
        new DebugTelemetryEnvelopeV1 { Name = id, Kind = "sample", EndTimestampUtcTicks = DateTimeOffset.UtcNow.Ticks });

    internal static string? Id(object message) => message switch
    {
        LogEnvelopeV1 log => log.Message,
        DebugTelemetryEnvelopeV1 telemetry => telemetry.Name,
        _ => null,
    };

    private void OnFlushed() => Interlocked.Exchange(ref _flushed, Signal()).TrySetResult();

    /// <summary>Waits until the product writer has flushed the item, and reads it back from the file itself.</summary>
    internal async Task WaitForFileAsync(string subdirectory, string id)
    {
        using var timeout = new CancellationTokenSource(DebugStudioStaHost.Limit);
        while (true)
        {
            // Take the signal before reading, so a flush between the read and the wait is not lost.
            var flushed = Volatile.Read(ref _flushed).Task;
            if (Directory.EnumerateFiles(Path.Combine(DirectoryPath, subdirectory), "*.ndjson").Any(ContainsId)) return;
            await flushed.WaitAsync(timeout.Token);
        }

        bool ContainsId(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(file);
            return reader.ReadToEnd().Contains(id, StringComparison.Ordinal);
        }
    }

    internal string[] Saved(string subdirectory, string property) =>
        Directory.EnumerateFiles(Path.Combine(DirectoryPath, subdirectory), "*.ndjson")
            .OrderBy(path => path, StringComparer.Ordinal).SelectMany(File.ReadLines).Select(line =>
            {
                using var json = JsonDocument.Parse(line);
                return json.RootElement.GetProperty(property).GetString()!;
            }).ToArray();
}
