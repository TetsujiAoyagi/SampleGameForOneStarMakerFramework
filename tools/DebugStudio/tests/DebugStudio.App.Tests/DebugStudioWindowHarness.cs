using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Text.Json;
using DebugStudio.App.Core.Composition;
using DebugStudio.Core.Services;
using DebugStudio.App.Core.Services;
using DebugStudio.Wpf.Foundation.Mvvm;
using DebugStudio.Wpf.Shell;
using System.Windows.Threading;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Stores;

namespace DebugStudio.App.Tests;

internal sealed class DebugStudioWindowHarness : IAsyncDisposable
{
    private readonly DebugStudioStaHost _sta;
    private readonly TaskCompletionSource _closed = Signal();
    private MainWindow? _window;
    private AppShutdown? _shutdown;
    private TaskCompletionSource _flushed = Signal();
    private ObservedRelease _sessionRelease = null!;
    private ObservedRelease _lastRelease = null!;
    private HttpClient _http = null!;
    private object? _connectionAtCutoff;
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
    internal HarnessViewModels ViewModel { get; private set; } = null!;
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
    /// <summary>Set when the window closes: everything the product still had not released at that moment.</summary>
    internal string[]? UnreleasedAtClosed { get; private set; }
    /// <summary>
    /// After the writers the view model releases its session, then the lifetime it owns. Both end at once in practice,
    /// so a test holds them to see that the window waits for each.
    /// </summary>
    internal bool HoldReleases;
    /// <summary>Lets both releases run to their end and then fail.</summary>
    internal bool FailReleases;
    private bool _releasing;
    internal int SessionReleases => _sessionRelease.Count;
    internal int SharedReleases => _lastRelease.Count;
    internal bool ReleasesEnded => _sessionRelease.Ended.Task.IsCompleted && _lastRelease.Ended.Task.IsCompleted;
    /// <summary>The read loop of every writer that the product created. It ends once the writer has closed its file.</summary>
    internal readonly List<Task> WriterLoops = new();
    internal Task SessionReleaseStarted => _sessionRelease.Started.Task;
    internal void ReleaseHeldCleanup()
    {
        _releasing = true;
        _sessionRelease?.Pause.Release();
        _lastRelease?.Pause.Release();
    }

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
        var opening = await _sta.QueueAsync(_ => new AppCompositionRoot().OpenAsync(autoListen, configuration));
        await opening.WaitAsync(DebugStudioStaHost.Limit);
    }

    private void ObserveWindow(MainWindow window)
    {
        _window = window;
        // Loaded is delivered by the Dispatcher after Show returns, so a test could read the view model before it.
        window.DataContextChanged += (_, e) => ViewModel = new HarnessViewModels((MainWindowViewModel)e.NewValue);
        window.Closed += (_, _) =>
        {
            WritersEndedBeforeClosed = WritersDrained.Task.IsCompleted;
            try { UnreleasedAtClosed = Unreleased().ToArray(); }
            catch (Exception ex) { UnreleasedAtClosed = [ex.ToString()]; }
            _closed.TrySetResult();
        };
    }

    internal AppCompositionRoot.Inputs Inputs(DebugStudioServerSessionTransport.Observation observation,
        TimeProvider? clock = null, Action? beforeSave = null, Action<string>? onError = null,
        Action? beforeCli = null, Action? beforeFailure = null, Action? afterPending = null,
        Action? sendEnded = null,
        Func<IReadOnlyList<ToolWindowRegistration>, IReadOnlyList<ToolWindowRegistration>>? registrations = null,
        Action<MainWindow>? windowConstructed = null,
        Action? resetSubscribed = null, Func<MainWindow, Task>? beforeShow = null,
        Action? showReturned = null, Action<AvalonDock.DockingManager>? dockingInitializing = null,
        Action? logWriterCreated = null, Action? telemetryWriterCreated = null)
    {
        return new AppCompositionRoot.Inputs
        {
            UnityUri = UnityUri, ControlUri = CliUri,
            StartupErrorPath = Path.Combine(DirectoryPath, "startup-error.log"),
            ConfigureRegistrations = registrations,
            ResetSubscribed = resetSubscribed,
            BeforeShow = beforeShow,
            ShowReturned = showReturned,
            ShutdownCreated = shutdown => _shutdown = shutdown,
            WindowConstructed = window =>
            {
                ObserveWindow(window);
                window.LayoutRestoring = dockingInitializing;
                window.ClosedEntering = () => EnteredClosed.TrySetResult();
                windowConstructed?.Invoke(window);
            },
            ObserveSessionLifetime = service => _sessionRelease = new ObservedRelease(this, service),
            ObserveSharedLifetime = (http, lifetime) =>
            {
                _http = http;
                return _lastRelease = new ObservedRelease(this, lifetime);
            },
            LayoutPath = Path.Combine(DirectoryPath, "layout.xml"),
            LogDirectory = Path.Combine(DirectoryPath, "logs"),
            TelemetryDirectory = Path.Combine(DirectoryPath, "telemetry"),
            Clock = clock, Transport = observation,
            Cutoff = () =>
            {
                _connectionAtCutoff = Member(Transport, "_current");
                OnCutoff?.Invoke();
                Cutoff.TrySetResult();
            },
            WritersDrained = () =>
            {
                OnWritersDrained?.Invoke();
                Interlocked.Increment(ref WriterCompletions);
                WritersDrained.TrySetResult();
            },
            BeforeSaveLayout = () => { Interlocked.Increment(ref LayoutSaves); beforeSave?.Invoke(); },
            Composed = service => Session = service,
            PersistenceError = onError, BeforeCliAdmission = beforeCli, BeforeDispatchFailure = beforeFailure,
            AfterTrackingPending = afterPending,
            RequestSendEnded = sendEnded,
            LogWriterCreated = writer =>
            {
                WriterLoops.Add((Task)Member(writer, "_readerTask")!);
                writer.Flushed = () => { OnFlushed(); OnSaved?.Invoke("log"); };
                logWriterCreated?.Invoke();
            },
            TelemetryWriterCreated = writer =>
            {
                WriterLoops.Add((Task)Member(writer, "_readerTask")!);
                writer.Flushed = () => { OnFlushed(); OnSaved?.Invoke("telemetry"); };
                telemetryWriterCreated?.Invoke();
            },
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

    private object Transport => Member(Session, "_serverTransport")!;

    /// <summary>
    /// Ends when the product's own stop of the CLI, auto-listen and, unless it is still held, the Unity connection has
    /// returned. Call it after the CLI saw its connection end and the transport wait began, so the stops have begun.
    /// </summary>
    internal async Task CommunicationStoppedAsync(bool transportHeld = false)
    {
        var producersStop = _shutdown!.ProducerCompletion;
        var transportStop = (Task?)_connectionAtCutoff!.GetType()
            .GetProperty("Stop", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(_connectionAtCutoff);
        Assert.NotNull(producersStop);
        Assert.NotNull(transportStop);
        if (transportHeld) Assert.False(transportStop.IsCompleted);
        await (transportHeld ? producersStop : Task.WhenAll(producersStop, transportStop)).WaitAsync(DebugStudioStaHost.Limit);
    }

    /// <summary>
    /// With HoldReleases. Each release is held after everything before it has ended, so a shutdown that does not
    /// wait for it goes on here. Then the window closes with nothing left unreleased.
    /// </summary>
    internal async Task AssertWaitsForReleasesAsync(Func<Task> everythingElseEnded)
    {
        await StartedBeforeClosedAsync(_sessionRelease);
        Assert.True(WritersDrained.Task.IsCompleted);
        await everythingElseEnded();
        await SettleAsync();
        Assert.False(_lastRelease.Started.Task.IsCompleted);
        Assert.False(Closed.IsCompleted);

        _sessionRelease.Pause.Release();
        await StartedBeforeClosedAsync(_lastRelease);
        await everythingElseEnded();
        await SettleAsync();
        Assert.False(Closed.IsCompleted);

        _lastRelease.Pause.Release();
        await Closed.WaitAsync(DebugStudioStaHost.Limit);
        AssertReleasedBeforeClosed();

        async Task StartedBeforeClosedAsync(ObservedRelease release)
        {
            await Task.WhenAny(release.Started.Task, Closed).WaitAsync(DebugStudioStaHost.Limit);
            Assert.True(release.Started.Task.IsCompleted, "The window closed without a release.");
        }

        // A forced close keeps the STA inside OnClosed, so nothing can be queued to it.
        Task SettleAsync() => EnteredClosed.Task.IsCompleted ? Task.CompletedTask : PumpAsync();
    }

    /// <summary>
    /// With HoldReleases. The startup owner and App.OnExit wait for this one task, so it must not end before either release.
    /// Leaves the last release held.
    /// </summary>
    internal async Task AssertRecoveryWaitsForReleasesAsync()
    {
        var recovery = (Task)Member(_shutdown!, "_completion")!;
        await _sessionRelease.Started.Task.WaitAsync(DebugStudioStaHost.Limit);
        Assert.False(recovery.IsCompleted);
        _sessionRelease.Pause.Release();
        await _lastRelease.Started.Task.WaitAsync(DebugStudioStaHost.Limit);
        Assert.False(recovery.IsCompleted);
    }

    internal void AssertReleasedBeforeClosed()
    {
        Assert.NotNull(UnreleasedAtClosed);
        Assert.Empty(UnreleasedAtClosed);
    }

    private IEnumerable<string> Unreleased()
    {
        if (!_sessionRelease.Ended.Task.IsCompleted) yield return "the session release has not returned";
        if (!_lastRelease.Ended.Task.IsCompleted) yield return "the last release has not returned";
        if (IsUsable(_http)) yield return "HttpClient";
        if (!(bool)Member(Transport, "_disposed")!) yield return "transport";
        if (Member(Transport, "_current") != null) yield return "transport connection";
        if (!((Task)Member(Session, "_connecting")!).IsCompleted) yield return "connection attempt";
        if (Owned(_shutdown!.Cli) is { } cli && !((Task)Member(cli, "_acceptLoopTask")!).IsCompleted) yield return "CLI loop";
        if (Owned(_shutdown.AutoListen) is { } auto && !((Task)Member(auto, "_loop")!).IsCompleted) yield return "auto-listen loop";
        if (((DispatcherTimer)Member(ViewModel.Commands, "_timeoutTimer")!).IsEnabled) yield return "CommandWindowViewModel timer";

        var sources = new List<object>
        {
            Transport, Session, Member(Session, "_messageRouter")!,
            LogStore, TelemetryStore, CommandStore, HierarchyStore, InspectorStore, CapabilityStore,
        };
        if (Member(ViewModel.Session, "_autoListen") is { } autoListen) sources.Add(autoListen);
        foreach (var source in sources)
        foreach (var published in source.GetType().GetEvents(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        foreach (var handler in ((Delegate?)Member(source, published.Name))?.GetInvocationList() ?? [])
            // Tests subscribe too. Only the product's own subscriptions count.
            if (handler.Method.DeclaringType!.Assembly == typeof(AppCompositionRoot).Assembly)
                yield return $"{handler.Method.DeclaringType.Name} on {source.GetType().Name}.{published.Name}";

        static bool IsUsable(HttpClient http)
        {
            try { http.CancelPendingRequests(); return true; }
            catch (ObjectDisposedException) { return false; }
        }

        static IAsyncDisposable? Owned(IAsyncDisposable? owner) => owner is CountedRelease counted ? counted.Inner : owner;
    }

    /// <summary>
    /// Records each attempt of every release that the shutdown tries on its own, by name, and passes it on.
    /// Call it with auto-listen on, after the window opened and before it closes.
    /// </summary>
    internal ConcurrentQueue<string> RecordReleases()
    {
        var attempts = new ConcurrentQueue<string>();
        var displays = (List<Action>)Member(_shutdown!.StopDisplay!.Target!, "_release")!;
        for (var index = 0; index < displays.Count; index++)
        {
            var item = displays[index];
            // Only the composition itself wraps an event. The other items are the release of the registration as it is.
            var name = DisplayRelease(ViewModelOf(item)!,
                reset: item.Method.DeclaringType!.DeclaringType == typeof(ToolWindowComposition));
            displays[index] = () => { attempts.Enqueue(name); item(); };
        }
        _shutdown.Cli = Count("cli", _shutdown.Cli);
        _shutdown.AutoListen = Count("auto-listen", _shutdown.AutoListen);
        _shutdown.Log = Count("log", _shutdown.Log);
        _shutdown.Telemetry = Count("telemetry", _shutdown.Telemetry);
        _shutdown.SessionLifetime = Count("session", _shutdown.SessionLifetime);
        _shutdown.SharedLifetime = Count("shared", _shutdown.SharedLifetime);

        // The shutdown stops the connection through the session itself, which has no owner to replace.
        var transport = FieldOf(Session, "_session");
        var counted = DispatchProxy.Create<ISessionTransport, CountedTransport>();
        ((CountedTransport)counted).Inner = (ISessionTransport)transport.GetValue(Session)!;
        ((CountedTransport)counted).Attempted = attempts.Enqueue;
        transport.SetValue(Session, counted);
        return attempts;

        CountedRelease Count(string name, IAsyncDisposable? owner)
        {
            Assert.NotNull(owner);
            return new CountedRelease(owner, () => attempts.Enqueue(name));
        }
    }

    internal const string SocketReleaseFailure = "socket release failed";

    /// <summary>Makes both listeners, for Unity and for the CLI, fail while they release their connection.</summary>
    internal void FailSocketReleases()
    {
        var connection = Member(Transport, "_current")!;
        foreach (var server in new[]
                 {
                     connection.GetType().GetProperty("Server", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(connection)!,
                     Member(_shutdown!.Cli!, "_server")!,
                 })
        {
            var socket = FieldOf(server, "_currentWebSocket");
            var connected = (WebSocket)socket.GetValue(server)!;
            socket.SetValue(server, new ReleaseSocket(() =>
            {
                connected.Dispose();
                throw new InvalidOperationException(SocketReleaseFailure);
            }));
        }
    }

    internal static string DisplayRelease(object viewModel, bool reset) =>
        $"{viewModel.GetType().Name} {(reset ? "reset subscription" : "display")}";

    /// <summary>Who still redraws on a reset. The session's own release clears the event, so hold that release to read it.</summary>
    internal string[] ResetSubscribers() => ((Delegate?)Member(Session, "DisplayResetting"))?.GetInvocationList()
        .Select(handler => DisplayRelease(ViewModelOf(handler)!, reset: true)).ToArray() ?? [];

    /// <summary>The view model behind a delegate, which may hold it directly or in the closures it was built from.</summary>
    private static object? ViewModelOf(Delegate item) => item.Target is ObservableObject viewModel ? viewModel
        : item.Target?.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Select(field => field.GetValue(item.Target))
            .Select(value => value as ObservableObject ?? (value is Delegate inner ? ViewModelOf(inner) : null))
            .FirstOrDefault(found => found != null);

    private sealed class CountedRelease(IAsyncDisposable inner, Action attempted) : IAsyncDisposable
    {
        internal IAsyncDisposable Inner => inner;

        public ValueTask DisposeAsync()
        {
            attempted();
            return inner.DisposeAsync();
        }
    }

    private class CountedTransport : DispatchProxy
    {
        internal ISessionTransport Inner = null!;
        internal Action<string> Attempted = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (method!.Name == nameof(ISessionTransport.DisconnectAsync)) Attempted("transport disconnect");
            if (method.Name == nameof(IAsyncDisposable.DisposeAsync)) Attempted("transport");
            return method.Invoke(Inner, BindingFlags.DoNotWrapExceptions, null, args, null);
        }
    }
    internal static FieldInfo FieldOf(object owner, string name) =>
        owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) ??
        throw new MissingFieldException(owner.GetType().Name, name);

    internal static object? Member(object owner, string name) => FieldOf(owner, name).GetValue(owner);

    private sealed class ObservedRelease(DebugStudioWindowHarness window, IAsyncDisposable inner) : IAsyncDisposable
    {
        internal readonly TaskCompletionSource Started = Signal();
        internal readonly TaskCompletionSource Ended = Signal();
        internal readonly TestPause Pause = new();
        internal int Count;

        public async ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref Count);
            Started.TrySetResult();
            if (window.HoldReleases && !window._releasing) await Pause.HoldAsync();
            await inner.DisposeAsync();
            Ended.TrySetResult();
            if (window.FailReleases) throw new InvalidOperationException("injected release failure");
        }
    }

    internal Task CloseAsync() => _sta.QueueAsync(_ => _window!.Close());
    internal Task OnUiAsync(Action<HarnessViewModels> action) => _sta.QueueAsync(_ => action(ViewModel));
    internal Task OnWindowAsync(Action<MainWindow> action) => _sta.QueueAsync(_ => action(_window!));
    internal Task ShutdownApplicationAsync() => _sta.QueueAsync(app => app.Shutdown());
    internal Task PumpAsync() => _sta.QueueAsync(_ => DebugStudioStaFixture.PumpDisplay());

    public async ValueTask DisposeAsync()
    {
        _releasing = true;
        _sessionRelease?.Pause.Release();
        _lastRelease?.Pause.Release();
        if (_window == null || EnteredClosed.Task.IsCompleted || Closed.IsCompleted) return;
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
