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
using DebugStudio.Core.Stores;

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
    internal CapabilityStateStore CapabilityStore => (CapabilityStateStore)typeof(DebugStudio.App.Features.Session.SessionWindowViewModel)
        .GetField("_capabilityStateStore", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ViewModel.Session)!;
    internal LogStore LogStore => (LogStore)typeof(DebugStudio.App.Features.LogViewer.LogViewerViewModel)
        .GetField("_logStore", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ViewModel.LogViewer)!;
    internal TelemetryStore TelemetryStore => (TelemetryStore)typeof(DebugStudio.App.Features.Telemetry.TelemetryWindowViewModel)
        .GetField("_telemetryStore", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ViewModel.Telemetry)!;
    internal int LayoutSaves;
    internal int WriterCompletions;
    /// <summary>Runs inside the first Close, right after it closed the receive boundary.</summary>
    internal Action? OnCutoff;
    /// <summary>Runs on the product's shutdown path, right after both writers have ended.</summary>
    internal Action? OnWritersDrained;
    /// <summary>Runs on a writer ("log" or "telemetry") after each record reached its file. Holding it keeps that writer busy.</summary>
    internal Action<string>? OnSaved;
    /// <summary>Set when the window closes: whether the writers had already ended at that moment.</summary>
    internal bool WritersEndedBeforeClosed { get; private set; }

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
            _window.Closed += (_, _) =>
            {
                WritersEndedBeforeClosed = WritersDrained.Task.IsCompleted;
                _closed.TrySetResult();
            };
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
            Cutoff = () => { OnCutoff?.Invoke(); Cutoff.TrySetResult(); },
            WritersDrained = () =>
            {
                OnWritersDrained?.Invoke();
                Interlocked.Increment(ref WriterCompletions);
                WritersDrained.TrySetResult();
            },
            ClosedEntering = () => EnteredClosed.TrySetResult(),
            BeforeSaveLayout = () => { Interlocked.Increment(ref LayoutSaves); beforeSave?.Invoke(); },
            Composed = service => Session = service,
            PersistenceError = onError, BeforeCliAdmission = beforeCli, BeforeDispatchFailure = beforeFailure,
            AfterTrackingPending = afterPending,
            RequestSendEnded = sendEnded,
            LogWriterCreated = writer => writer.Flushed = () => { OnFlushed(); OnSaved?.Invoke("log"); },
            TelemetryWriterCreated = writer => writer.Flushed = () => { OnFlushed(); OnSaved?.Invoke("telemetry"); },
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

    /// <summary>Connects the CLI and completes one read, so the product owns this connection when it returns.</summary>
    internal async Task<ClientWebSocket> ConnectServedCliAsync()
    {
        var cli = await ConnectCliAsync();
        try
        {
            await ReadHierarchyAsync(cli);
            return cli;
        }
        catch
        {
            cli.Dispose();
            throw;
        }
    }

    internal static async Task<ControlReadResponseEnvelopeV1> ReadHierarchyAsync(WebSocket cli)
    {
        await SendAsync(cli, DebugSocketMessageType.ControlReadRequest,
            new ControlReadRequestEnvelopeV1 { RequestId = "state", Operation = "hierarchy" }, "state");
        Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlReadResponseEnvelopeV1>(await ReceiveAsync(cli), out var response));
        return response!;
    }

    /// <summary>The kinds whose automatic save is still subscribed to the product's message router.</summary>
    internal string[] SaveSubscriptions()
    {
        var router = typeof(SessionService).GetField("_messageRouter", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Session)!;
        return
        [
            .. Saves<LogPersistenceService>(nameof(SessionMessageRouter.LogReceived), "log"),
            .. Saves<TelemetryPersistenceService>(nameof(SessionMessageRouter.TelemetryReceived), "telemetry"),
        ];

        IEnumerable<string> Saves<T>(string received, string kind) =>
            ((Delegate?)typeof(SessionMessageRouter).GetField(received, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(router))?
                .GetInvocationList().Where(handler => handler.Target is T).Select(_ => kind) ?? [];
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
            BuildVersion = id + "-build", Platform = id + "-platform", DeviceModel = id + "-device",
            OsVersion = id + "-os", EngineVersion = id + "-engine",
            NegotiatedCapabilities = DebugStudioCapability.DebugCommand | DebugStudioCapability.CommandResult |
                DebugStudioCapability.InspectorQuery | DebugStudioCapability.InspectorDetail,
        });

    internal static Task LogAsync(WebSocket socket, string id) => SendAsync(socket, DebugSocketMessageType.Log, new LogEnvelopeV1
    {
        SchemaVersion = 1, Message = id, Category = "r4-test", ApplicationName = "test",
        TimestampUnixTimeMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
    });

    internal static Task TelemetryAsync(WebSocket socket, string id, string sessionId = "") =>
        SendAsync(socket, DebugSocketMessageType.Telemetry, new DebugTelemetryEnvelopeV1
        {
            Name = id, Kind = "sample", SessionId = sessionId, EndTimestampUtcTicks = DateTimeOffset.UtcNow.Ticks,
        });

    internal static Task SendRecordAsync(WebSocket socket, string kind, string id) =>
        kind == "log" ? LogAsync(socket, id) : TelemetryAsync(socket, id);

    internal static string? Id(object message) => message switch
    {
        LogEnvelopeV1 log => log.Message,
        DebugTelemetryEnvelopeV1 telemetry => telemetry.Name,
        _ => null,
    };

    /// <summary>The record as the receive boundary sees it, for a list kept apart from the save queue.</summary>
    internal static string? Record(object message) => message switch
    {
        LogEnvelopeV1 => "log " + Id(message),
        DebugTelemetryEnvelopeV1 => "telemetry " + Id(message),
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

    internal string[] Saved(string subdirectory, string property) => SavedIn(DirectoryPath, subdirectory, property);

    internal static string[] SavedIn(string root, string subdirectory, string property) =>
        ReadRecords(root, subdirectory).Select(record => record.GetProperty(property).GetString()!).ToArray();

    /// <summary>Reads the saved lines back from the files. The writer may still have them open.</summary>
    internal static JsonElement[] ReadRecords(string root, string subdirectory) =>
        Directory.EnumerateFiles(Path.Combine(root, subdirectory), "*.ndjson")
            .OrderBy(path => path, StringComparer.Ordinal).SelectMany(ReadLines).Select(line =>
            {
                using var json = JsonDocument.Parse(line);
                return json.RootElement.Clone();
            }).ToArray();

    /// <summary>Both files against the accepted list: each record once, in the accepted order of its kind, and nothing else.</summary>
    internal static void AssertSavedExactly(string root, IEnumerable<string> accepted)
    {
        var records = accepted.ToArray();
        Assert.Equal(records.Where(record => record.StartsWith("log ", StringComparison.Ordinal)),
            SavedIn(root, "logs", "message").Select(id => "log " + id));
        Assert.Equal(records.Where(record => record.StartsWith("telemetry ", StringComparison.Ordinal)),
            SavedIn(root, "telemetry", "name").Select(id => "telemetry " + id));
    }

    private static string[] ReadLines(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(file);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
