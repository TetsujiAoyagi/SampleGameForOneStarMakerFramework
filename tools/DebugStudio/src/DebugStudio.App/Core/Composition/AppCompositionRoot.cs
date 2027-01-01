using System.Diagnostics;
using System.Net.Http;
using System.Windows;
using DebugStudio.Server;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Wpf.Foundation.Mvvm;
using DebugStudio.Core.Stores;
using DebugStudio.Export.Models;
using DebugStudio.Export.Writers;
using DebugStudio.App.Features.Shell;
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
    /// <summary>
    /// MainWindow が必要とする shell persistence service 群をまとめて構築する。
    /// UI control を持たない純 service だけをここで組み立て、DockingManager との接続は view 側へ残す。
    /// </summary>
    public MainWindow CreateMainWindow(bool autoListen = false) => CreateMainWindow(autoListen, new Inputs());

    internal MainWindow CreateMainWindow(bool autoListen, Inputs inputs)
    {
        var composition = CreateShellComposition(autoListen, inputs);
        var viewModel = composition.ViewModel;
        var layout = new ShellLayoutPersistenceService(inputs.LayoutPath ??
            ShellLayoutPersistenceService.CreateDefaultLayoutFilePath());
        var log = TryCreateLogPersistenceService(composition.MessageRouter, inputs.LogDirectory, inputs.PersistenceError,
            inputs.LogWriterCreated);
        var telemetry = TryCreateTelemetryPersistenceService(composition.MessageRouter,
            composition.TelemetrySessionAttributesStore, inputs.TelemetryDirectory, inputs.PersistenceError,
            inputs.TelemetryWriterCreated);

        DebugStudioCliControlService? cli = new(composition.SessionService, composition.CommandService,
            options: inputs.ControlUri == null ? null : new DebugStudioCliControlOptions { ControlUri = inputs.ControlUri },
            readService: composition.CliReadService) { BeforeRequestAdmission = inputs.BeforeCliAdmission };
        try
        {
            // The CLI must be able to receive requests before --listen starts accepting Unity.
            cli.StartAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Trace.TraceError($"CLI control plane failed to start: {ex}");
            cli.DisposeAsync().AsTask().GetAwaiter().GetResult();
            cli = null;
        }

        var shutdown = new AppShutdown(composition.SessionService, composition.AutoListenService, cli, log, telemetry,
            viewModel, inputs.Cutoff, inputs.WritersDrained);
        var window = new MainWindow(viewModel, layout, new ShellLayoutSerializerService(), shutdown,
            inputs.BeforeSaveLayout, inputs.ClosedEntering);
        if (inputs.UnityUri != null) viewModel.Session.ServerUri = inputs.UnityUri.ToString();
        composition.AutoListenService?.Start(inputs.UnityUri == null ? new DebugSocketClientOptions()
            : new DebugSocketClientOptions { ServerUri = inputs.UnityUri });
        inputs.Composed?.Invoke(composition.SessionService);
        return window;
    }

    /// <summary>
    /// アプリ起動時の object graph を 1 箇所で組み立てる。
    ///
    /// <para>
    /// ここでは「どの store/service/viewmodel がどれに依存するか」を明示し、
    /// MainWindow 自体は純粋な view として保つ。
    /// </para>
    /// <para>
    /// 将来 DI container を導入する場合も、このメソッドが現在の手組み composition の正本になる。
    /// </para>
    /// </summary>
    public MainWindowViewModel CreateMainWindowViewModel()
    {
        return CreateShellComposition().ViewModel;
    }

    private AppShellComposition CreateShellComposition(bool autoListen = false, Inputs? inputs = null)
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
            options => new DebugStudioWebSocketServer(options), inputs?.Clock, inputs?.Transport);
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
            telemetrySessionAttributesStore);
        var capabilityCoordinator = new SessionCapabilityCoordinator(
            session,
            capabilityHandshakeService,
            capabilityStateStore);

        var sessionService = new SessionService(
            session,
            resetPolicy,
            messageRouter,
            capabilityCoordinator);

        // feature 別の VM は shared core を受け取りながら、UI 境界の責務だけを持つよう組み立てる。
        var inspectorQueryService = new InspectorQueryService(sessionService, capabilityStateStore, inspectorStore)
        {
            SendEnded = inputs?.RequestSendEnded,
        };
        var logViewer = new LogViewerViewModel(dispatcher, logStore, logQueryService, logExportService);
        var hierarchyViewModel = new HierarchyViewModel(
            dispatcher,
            hierarchyStore,
            capabilityStateStore,
            inspectorQueryService,
            hierarchyExportService,
            new HierarchyExportPathPolicy());
        var inspectorViewModel = new InspectorViewModel(
            dispatcher,
            inspectorStore,
            capabilityStateStore,
            inspectorExportService,
            new InspectorExportPathPolicy());
        var autoListenService = autoListen ? new AutoListenService(sessionService) : null;
        var cliReadService = new CliReadService(sessionService, hierarchyStore, capabilityStateStore);
        var sessionViewModel = new SessionWindowViewModel(dispatcher, sessionService, capabilityStateStore, autoListenService);
        var telemetryViewModel = new TelemetryWindowViewModel(
            dispatcher,
            telemetryStore,
            capabilityStateStore,
            telemetryExportService,
            new TelemetryExportPathPolicy(),
            elasticTelemetryPushService,
            new WpfElasticPushConfirmation());
        var commandService = new CommandService(new TransportCommandSender(sessionService, capabilityStateStore, commandStore)
        {
            BeforeDispatchFailure = inputs?.BeforeDispatchFailure,
            AfterTrackingPending = inputs?.AfterTrackingPending,
            SendEnded = inputs?.RequestSendEnded,
        });
        var commandViewModel = new CommandWindowViewModel(dispatcher, commandStore, capabilityStateStore, commandService);

        sessionService.DisplayResetting += logViewer.ResetDisplay;
        sessionService.DisplayResetting += telemetryViewModel.ResetDisplay;
        sessionService.DisplayResetting += commandViewModel.ResetDisplay;
        sessionService.DisplayResetting += hierarchyViewModel.ResetDisplay;
        sessionService.DisplayResetting += inspectorViewModel.ResetDisplay;

        // 最後に shell composition へ集約し、Window 側はこの完成済み VM を受け取るだけにする。
        return new AppShellComposition(
            new MainWindowViewModel(
                sessionViewModel,
                telemetryViewModel,
                commandViewModel,
                logViewer,
                hierarchyViewModel,
                inspectorViewModel,
                elasticHttpClientLifetime),
            sessionService,
            commandService,
            messageRouter,
            telemetrySessionAttributesStore,
            autoListenService,
            cliReadService);
    }

    private static LogPersistenceService? TryCreateLogPersistenceService(SessionMessageRouter messageRouter,
        string? directory, Action<string>? onError, Action<RollingLogFileWriter>? created)
    {
        try
        {
            directory ??= new LogPersistencePathPolicy().Directory;
            var writer = new RollingLogFileWriter(directory, onError: error => ReportPersistenceError(error, onError));
            created?.Invoke(writer);
            return new LogPersistenceService(messageRouter, writer);
        }
        catch (Exception ex)
        {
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
        try
        {
            directory ??= new TelemetryPersistencePathPolicy().Directory;
            var writer = new RollingTelemetryFileWriter(directory, onError: error => ReportPersistenceError(error, onError));
            created?.Invoke(writer);
            return new TelemetryPersistenceService(messageRouter, writer, sessionAttributesStore);
        }
        catch (Exception ex)
        {
            // 観測追加が DebugStudio 起動を阻害してはいけないため、telemetry 永続化だけ degrade する。
            ReportPersistenceError($"Telemetry persistence failed to initialize: {ex}", onError);
            return null;
        }
    }

    private static void ReportPersistenceError(string error, Action<string>? observe)
    {
        Trace.TraceError(error);
        observe?.Invoke(error);
    }

    internal sealed class Inputs
    {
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
        internal Action? ClosedEntering { get; init; }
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
