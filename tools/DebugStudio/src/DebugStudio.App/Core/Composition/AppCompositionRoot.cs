using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using DebugStudio.Wpf.Foundation.Docking;
using System.Net.Http;
using System.Windows;
using DebugStudio.Server;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.Core.Services;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Wpf.Foundation.Mvvm;
using DebugStudio.Core.Stores;
using DebugStudio.Export.Models;
using DebugStudio.Export.Writers;
using DebugStudio.Wpf.Shell;
using DebugStudio.App.Features.Session;
using DebugStudio.App.Features.LogViewer;
using DebugStudio.App.Features.Hierarchy;
using DebugStudio.App.Features.Inspector;
using DebugStudio.App.Features.Telemetry;
using DebugStudio.App.Features.Commands;
using DebugStudio.Client;

namespace DebugStudio.App.Core.Composition;

public sealed class AppCompositionRoot
{
    // roaming ではなく local を使うのは、machine 固有の画面構成を前提にするため。
    private static string ProfileDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DebugStudio");

    internal static string CreateDefaultLayoutFilePath() => Path.Combine(ProfileDirectory, "shell-layout.xml");

    internal static string CreateDefaultStartupErrorFilePath() => Path.Combine(ProfileDirectory, "startup-error.log");

    internal async Task<MainWindow?> OpenAsync(bool autoListen, Inputs inputs,
        Action<AppStartup>? starting = null, Action<Exception>? startupFailed = null)
    {
        var displays = new ToolWindowComposition();
        var shutdown = new AppShutdown
        {
            StopDisplay = displays.StopDisplay,
            Cutoff = inputs.Cutoff,
            WritersDrained = inputs.WritersDrained,
        };
        var startup = new AppStartup(shutdown);
        try
        {
            starting?.Invoke(startup);
            inputs.ShutdownCreated?.Invoke(shutdown);
            var composition = CreateShellComposition(autoListen, inputs, shutdown, displays);
            shutdown.Log = TryCreateLogPersistenceService(composition.MessageRouter, inputs.LogDirectory,
                inputs.PersistenceError, inputs.LogWriterCreated);
            shutdown.Telemetry = TryCreateTelemetryPersistenceService(composition.MessageRouter,
                composition.TelemetrySessionAttributesStore, inputs.TelemetryDirectory, inputs.PersistenceError,
                inputs.TelemetryWriterCreated);

            // Hand over the task of Begin itself. A forced close blocks the STA on it inside OnClosed.
            var window = new MainWindow(startup.RequestCancellation, saveLayout => shutdown.Begin(() =>
            {
                inputs.BeforeSaveLayout?.Invoke();
                saveLayout();
            }));
            startup.Attach(window);
            inputs.WindowConstructed?.Invoke(window);
            window.Initialize(composition.ViewModel, displays.Dictionaries,
                inputs.LayoutPath ?? CreateDefaultLayoutFilePath());
            inputs.Composed?.Invoke(composition.SessionService);

            if (startup.CancellationRequested)
            {
                await startup.RecoverAndCloseAsync();
                return null;
            }

            // Restore the complete Window before opening either server, and admit CLI requests first.
            var cli = new DebugStudioCliControlService(composition.SessionService, composition.CommandService,
                options: inputs.ControlUri == null ? null : new DebugStudioCliControlOptions { ControlUri = inputs.ControlUri },
                readService: composition.CliReadService) { BeforeRequestAdmission = inputs.BeforeCliAdmission };
            shutdown.Cli = cli;
            try { cli.StartAsync().GetAwaiter().GetResult(); }
            catch (Exception ex)
            {
                Trace.TraceError($"CLI control plane failed to start: {ex}");
                RecoverUnowned(cli);
                shutdown.Cli = null;
            }

            composition.AutoListenService?.Start(inputs.UnityUri == null ? new DebugSocketClientOptions()
                : new DebugSocketClientOptions { ServerUri = inputs.UnityUri });
            if (inputs.BeforeShow != null) await inputs.BeforeShow(window);
            if (!startup.CancellationRequested)
            {
                window.Show();
                inputs.ShowReturned?.Invoke();
            }
            if (!startup.CancellationRequested)
            {
                window.CompleteStartup();
                startup.Transfer();
                return window;
            }
        }
        catch (Exception ex)
        {
            try { startupFailed?.Invoke(ex); }
            catch (Exception error) { Trace.TraceError($"Reporting DebugStudio startup failure failed: {error}"); }
            await startup.RecoverAndCloseAsync();
            throw;
        }

        await startup.RecoverAndCloseAsync();
        return null;
    }

    private static AppShellComposition CreateShellComposition(bool autoListen, Inputs inputs, AppShutdown shutdown,
        ToolWindowComposition displays)
    {
        // WPF の UI スレッド dispatcher は viewmodel 側の ObservableCollection 更新で必要になる。
        // 先に取得しておくことで、下流の VM が Application.Current を直接参照しなくて済む。
        var dispatcher = Application.Current.Dispatcher;

        // retain / query / state の基盤となる store 群。
        // ここは画面ごとではなく、アプリ全体の shared app state として 1 セッション単位で束ねる。
        var logStore = new LogStore(capacity: 2048);
        var hierarchyStore = new HierarchyStore();
        var inspectorStore = new InspectorStore();
        var telemetryStore = new TelemetryStore();
        var commandStore = new CommandStore();

        // pure service は副作用の少ない順に先に組み立てる。
        // export は query service と writer を組み合わせた app service として構成する。
        var logQueryService = new LogQueryService();
        var logExportService = new LogExportService(
            logStore,
            logQueryService,
            new ILogExportWriter[]
            {
                new NdjsonLogExportWriter(),
                new CsvLogExportWriter(),
                new ElasticBulkLogExportWriter(),
            });
        var telemetrySessionAttributesStore = new TelemetrySessionAttributesStore();
        var telemetryExportService = new TelemetryExportService(
            telemetryStore,
            new ITelemetryExportWriter[]
            {
                new NdjsonTelemetryExportWriter(),
                new ElasticBulkTelemetryExportWriter(),
            },
            telemetrySessionAttributesStore);
        var elasticHttpClient = new HttpClient();
        var elasticHttpClientLifetime = new HttpClientAsyncDisposable(elasticHttpClient);
        shutdown.SharedLifetime = elasticHttpClientLifetime;
        if (inputs.ObserveSharedLifetime != null)
            shutdown.SharedLifetime = inputs.ObserveSharedLifetime(elasticHttpClient, elasticHttpClientLifetime);
        var elasticTelemetryPushService = new ElasticTelemetryPushService(
            telemetryStore,
            telemetrySessionAttributesStore,
            new ProcessElasticEnvironmentReader(),
            elasticHttpClient);
        var hierarchyExportService = new HierarchyExportService(
            hierarchyStore,
            new NdjsonHierarchyExportWriter());
        var inspectorExportService = new InspectorExportService(
            inspectorStore,
            new NdjsonInspectorExportWriter());
        var capabilityHandshakeService = new CapabilityHandshakeService();
        var capabilityStateStore = new CapabilityStateStore(capabilityHandshakeService.LocalSupportedCapabilities);

        // transport session と、それに付随する orchestration collaborator を構築する。
        // rf2 以降は SessionService に全部を詰めず、reset / routing / capability hello を分離している。
        // 現在の WPF shell は Unity へ outbound 接続せず、server transport で着信待受を開始する。
        var session = new DebugStudioServerSessionTransport(null, autoListen,
            options => new DebugStudioWebSocketServer(options), inputs.Clock, inputs.Transport);
        shutdown.SessionLifetime = session;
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
            telemetrySessionAttributesStore.ApplyWelcome);
        var capabilityCoordinator = new SessionCapabilityCoordinator(
            session,
            capabilityHandshakeService,
            capabilityStateStore);

        var sessionService = new SessionService(
            session,
            resetPolicy,
            messageRouter,
            capabilityCoordinator);

        shutdown.Session = sessionService;
        shutdown.SessionLifetime = sessionService;
        if (inputs.ObserveSessionLifetime != null)
            shutdown.SessionLifetime = inputs.ObserveSessionLifetime(sessionService);
        var autoListenService = autoListen ? new AutoListenService(sessionService) : null;
        shutdown.AutoListen = autoListenService;

        var inspectorQueryService = new InspectorQueryService(sessionService, capabilityStateStore, inspectorStore)
        {
            SendEnded = inputs.RequestSendEnded,
        };
        var cliReadService = new CliReadService(sessionService, hierarchyStore, capabilityStateStore);
        var commandService = new CommandService(new TransportCommandSender(sessionService, capabilityStateStore, commandStore)
        {
            BeforeDispatchFailure = inputs.BeforeDispatchFailure,
            AfterTrackingPending = inputs.AfterTrackingPending,
            SendEnded = inputs.RequestSendEnded,
        });

        IReadOnlyList<ToolWindowRegistration> registrations = new ToolWindowRegistration[]
        {
            ToolWindowRegistration.For(
                new ToolWindowDefinition("session", "Session",
                    "接続状態 / capability / recent activity をまとめる session tool window。",
                    ToolWindowPlacement.Left, ToolWindowDockKind.Anchorable, "left-stack", defaultOrder: 0), "Session",
                () => new SessionWindowViewModel(dispatcher, sessionService, capabilityStateStore, autoListenService),
                vm => vm.StopDisplay()),
            ToolWindowRegistration.For(
                new ToolWindowDefinition("logviewer", "LogViewer",
                    "受信ログを検索・tail・detail 調査する中央の作業面。",
                    ToolWindowPlacement.Center, ToolWindowDockKind.Document, "center-documents", defaultOrder: 0), "Logcat",
                () => new LogViewerViewModel(dispatcher, logStore, logQueryService, logExportService),
                vm => vm.Dispose(), vm => vm.ResetDisplay()),
            ToolWindowRegistration.For(
                new ToolWindowDefinition("hierarchy", "Hierarchy",
                    "Unity hierarchy snapshot を扱う navigation rail。",
                    ToolWindowPlacement.Left, ToolWindowDockKind.Anchorable, "left-stack", defaultOrder: 1), "Hierarchy",
                () => new HierarchyViewModel(dispatcher, hierarchyStore, capabilityStateStore,
                    inspectorQueryService, hierarchyExportService, new HierarchyExportPathPolicy()),
                vm => vm.Dispose(), vm => vm.ResetDisplay()),
            ToolWindowRegistration.For(
                new ToolWindowDefinition("inspector", "Inspector",
                    "選択 node の detail を読む inspector rail。",
                    ToolWindowPlacement.Right, ToolWindowDockKind.Anchorable, "right-stack", defaultOrder: 0), "Inspector",
                () => new InspectorViewModel(dispatcher, inspectorStore, capabilityStateStore,
                    inspectorExportService, new InspectorExportPathPolicy()),
                vm => vm.Dispose(), vm => vm.ResetDisplay()),
            ToolWindowRegistration.For(
                new ToolWindowDefinition("telemetry", "Telemetry",
                    "telemetry / service status の現在地を表示する support window。",
                    ToolWindowPlacement.Bottom, ToolWindowDockKind.Anchorable, "bottom-stack", defaultOrder: 0), "Telemetry",
                () => new TelemetryWindowViewModel(dispatcher, telemetryStore, capabilityStateStore,
                    telemetryExportService, new TelemetryExportPathPolicy(), elasticTelemetryPushService,
                    new WpfElasticPushConfirmation()),
                vm => vm.Dispose(), vm => vm.ResetDisplay()),
            ToolWindowRegistration.For(
                new ToolWindowDefinition("commands", "Commands",
                    "command dispatch foundation と result history を育てる support window。",
                    ToolWindowPlacement.Bottom, ToolWindowDockKind.Anchorable, "bottom-stack", defaultOrder: 1), "Commands",
                () => new CommandWindowViewModel(dispatcher, commandStore, capabilityStateStore, commandService),
                vm => vm.Dispose(), vm => vm.ResetDisplay()),
        };

        var shell = displays.Create(inputs.ConfigureRegistrations?.Invoke(registrations) ?? registrations,
            sessionService, inputs.ResetSubscribed);
        shell.TryGetWindow("session", out var sessionWindow);
        var sessionViewModel = (SessionWindowViewModel)sessionWindow!.ContentViewModel;
        if (inputs.UnityUri != null) sessionViewModel.ServerUri = inputs.UnityUri.ToString();

        var sessionTemplates = displays.Dictionaries.Single(dictionary => dictionary.Contains("SessionHeader"));
        return new AppShellComposition(
            new MainWindowViewModel(shell, sessionViewModel, (DataTemplate)sessionTemplates["SessionHeader"],
                sessionViewModel, (DataTemplate)sessionTemplates["SessionStatus"]),
            sessionService, commandService, messageRouter, telemetrySessionAttributesStore,
            autoListenService, cliReadService);
    }

    private static LogPersistenceService? TryCreateLogPersistenceService(SessionMessageRouter messageRouter,
        string? directory, Action<string>? onError, Action<RollingLogFileWriter>? created)
    {
        RollingLogFileWriter? writer = null;
        try
        {
            directory ??= new LogPersistencePathPolicy().Directory;
            writer = new RollingLogFileWriter(directory, onError: error => ReportPersistenceError(error, onError));
            created?.Invoke(writer);
            return new LogPersistenceService(messageRouter, writer);
        }
        catch (Exception ex)
        {
            RecoverUnowned(writer);
            // persistence 初期化失敗で shell 起動自体を止めない。
            ReportPersistenceError($"Log persistence failed to initialize: {ex}", onError);
            return null;
        }
    }

    private static TelemetryPersistenceService? TryCreateTelemetryPersistenceService(
        SessionMessageRouter messageRouter,
        TelemetrySessionAttributesStore sessionAttributesStore, string? directory, Action<string>? onError,
        Action<RollingTelemetryFileWriter>? created)
    {
        RollingTelemetryFileWriter? writer = null;
        try
        {
            directory ??= new TelemetryPersistencePathPolicy().Directory;
            writer = new RollingTelemetryFileWriter(directory, onError: error => ReportPersistenceError(error, onError));
            created?.Invoke(writer);
            return new TelemetryPersistenceService(messageRouter, writer, sessionAttributesStore);
        }
        catch (Exception ex)
        {
            RecoverUnowned(writer);
            // 観測追加が DebugStudio 起動を阻害してはいけないため、telemetry 永続化だけ degrade する。
            ReportPersistenceError($"Telemetry persistence failed to initialize: {ex}", onError);
            return null;
        }
    }

    private static void ReportPersistenceError(string error, Action<string>? observe)
    {
        Trace.TraceError(error);
        try { observe?.Invoke(error); }
        catch (Exception ex) { Trace.TraceError($"Reporting persistence error failed: {ex}"); }
    }

    private static void RecoverUnowned(IAsyncDisposable? value)
    {
        if (value == null) return;
        try { value.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        catch (Exception ex) { ReleaseSteps.ReportError($"Recovering a failed acquisition failed: {ex}"); }
    }

    internal sealed class Inputs
    {
        internal Func<IReadOnlyList<ToolWindowRegistration>, IReadOnlyList<ToolWindowRegistration>>? ConfigureRegistrations { get; init; }
        internal Action? ResetSubscribed { get; init; }
        internal Action<AppShutdown>? ShutdownCreated { get; init; }
        internal Action<MainWindow>? WindowConstructed { get; init; }
        internal Func<MainWindow, Task>? BeforeShow { get; init; }
        internal Action? ShowReturned { get; init; }
        internal string? StartupErrorPath { get; init; }
        internal Func<HttpClient, IAsyncDisposable, IAsyncDisposable>? ObserveSharedLifetime { get; init; }
        internal Func<SessionService, IAsyncDisposable>? ObserveSessionLifetime { get; init; }
        internal Uri? UnityUri { get; init; }
        internal Uri? ControlUri { get; init; }
        internal string? LayoutPath { get; init; }
        internal string? LogDirectory { get; init; }
        internal string? TelemetryDirectory { get; init; }
        internal TimeProvider? Clock { get; init; }
        internal DebugStudioServerSessionTransport.Observation? Transport { get; init; }
        internal Action? Cutoff { get; init; }
        internal Action? WritersDrained { get; init; }
        internal Action? BeforeSaveLayout { get; init; }
        internal Action? BeforeCliAdmission { get; init; }
        internal Action? BeforeDispatchFailure { get; init; }
        internal Action? AfterTrackingPending { get; init; }
        internal Action? RequestSendEnded { get; init; }
        internal Action<string>? PersistenceError { get; init; }
        internal Action<RollingLogFileWriter>? LogWriterCreated { get; init; }
        internal Action<RollingTelemetryFileWriter>? TelemetryWriterCreated { get; init; }
        internal Action<SessionService>? Composed { get; init; }
    }

    private sealed record AppShellComposition(
        MainWindowViewModel ViewModel,
        SessionService SessionService,
        CommandService CommandService,
        SessionMessageRouter MessageRouter,
        TelemetrySessionAttributesStore TelemetrySessionAttributesStore,
        AutoListenService? AutoListenService,
        CliReadService CliReadService);
}
