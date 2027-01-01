using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DebugStudio.App.Core.Composition;
using DebugStudio.App.Features.Shell;

namespace DebugStudio.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly ShellLayoutCoordinator _shellLayoutCoordinator;
    private readonly AppShutdown _shutdown;
    private readonly Action? _beforeSaveLayout;
    private readonly Action? _closedEntering;
    private Task? _shutdownTask;
    private bool _cleanupComplete;
    private bool _closed;

    public MainWindow(
        MainWindowViewModel viewModel,
        ShellLayoutPersistenceService shellLayoutPersistenceService,
        ShellLayoutSerializerService shellLayoutSerializerService,
        IAsyncDisposable? lifetime = null,
        bool asynchronousShutdown = false)
        : this(viewModel, shellLayoutPersistenceService, shellLayoutSerializerService,
            new AppShutdown(null, null, null, null, null, lifetime ?? viewModel), null, null)
    {
    }

    internal MainWindow(MainWindowViewModel viewModel,
        ShellLayoutPersistenceService shellLayoutPersistenceService,
        ShellLayoutSerializerService shellLayoutSerializerService,
        AppShutdown shutdown, Action? beforeSaveLayout, Action? closedEntering)
    {
        InitializeComponent();
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _shutdown = shutdown;
        _beforeSaveLayout = beforeSaveLayout;
        _closedEntering = closedEntering;
        DataContext = _viewModel;

        // DockingManager 実体は view 側にしか存在しないため、
        // control 依存のある layout restore/save orchestration はここで束ねる。
        _shellLayoutCoordinator = new ShellLayoutCoordinator(
            DockingManagerRoot,
            _viewModel.Shell,
            shellLayoutPersistenceService ?? throw new ArgumentNullException(nameof(shellLayoutPersistenceService)),
            shellLayoutSerializerService ?? throw new ArgumentNullException(nameof(shellLayoutSerializerService)));

        _shellLayoutCoordinator.RestoreLayout();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_cleanupComplete)
        {
            e.Cancel = true;
            BeginShutdown();
        }
        base.OnClosing(e);
        if (!_cleanupComplete) e.Cancel = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        BeginShutdown();
        _closedEntering?.Invoke();
        // Application.Shutdown can ignore Closing.Cancel. All STA preparation has already
        // happened, so Windows can wait here without pumping a closing Dispatcher.
        _shutdownTask!.GetAwaiter().GetResult();
        base.OnClosed(e);
    }

    private void BeginShutdown()
    {
        if (_shutdownTask != null) return;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _shutdownTask = completion.Task;
        _shutdown.CloseAdmission();
        try
        {
            _beforeSaveLayout?.Invoke();
            _shellLayoutCoordinator.SaveLayout();
        }
        catch (Exception ex) { Trace.TraceError($"Saving window layout failed: {ex}"); }
        _viewModel.StopDisplay();

        _ = Task.Run(async () =>
        {
            try { await _shutdown.CompleteAsync().ConfigureAwait(false); }
            catch (Exception ex) { Trace.TraceError($"Window cleanup failed: {ex}"); }
            finally { completion.TrySetResult(); }
        });
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() => CloseAfterCleanup(completion.Task)));
    }

    private async void CloseAfterCleanup(Task completion)
    {
        if (_closed) return;
        await completion;
        if (_closed) return;
        _cleanupComplete = true;
        Close();
    }
}
