using System;
using System.Collections.Generic;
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
    private readonly AppShutdown _shutdown;
    private readonly Action? _beforeSaveLayout;
    private readonly Action? _closedEntering;
    private AppStartup? _startup;
    private ShellLayoutCoordinator? _layout;
    private bool _cleanupComplete;
    private bool _closed;
    private bool _closingAfterRecovery;

    internal MainWindow(AppStartup startup, AppShutdown shutdown, Action? beforeSaveLayout, Action? closedEntering)
    {
        _startup = startup;
        _shutdown = shutdown;
        _beforeSaveLayout = beforeSaveLayout;
        _closedEntering = closedEntering;
    }

    internal void Initialize(MainWindowViewModel viewModel, IEnumerable<ResourceDictionary> templates,
        ShellLayoutPersistenceService persistence, Action<AvalonDock.DockingManager>? dockingInitializing)
    {
        InitializeComponent();
        foreach (var template in templates) Resources.MergedDictionaries.Add(template);
        DataContext = viewModel;
        _layout = new ShellLayoutCoordinator(DockingManagerRoot, viewModel.Shell, persistence,
            new ShellLayoutSerializerService());
        dockingInitializing?.Invoke(DockingManagerRoot);
        _layout.RestoreLayout();
    }

    internal AvalonDock.DockingManager Docking => DockingManagerRoot;
    internal AppShutdown Shutdown => _shutdown;

    internal void CompleteStartup() => _startup = null;

    internal void CloseAfterStartupRecovery()
    {
        if (_closed) return;
        _closingAfterRecovery = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_startup is { } startup)
        {
            if (!_closingAfterRecovery)
            {
                startup.RequestCancellation();
                e.Cancel = true;
            }
            base.OnClosing(e);
            e.Cancel = !_closingAfterRecovery;
            return;
        }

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
        if (_startup != null)
        {
            // WPF can override Closing.Cancel. The startup owner (or App.OnExit) joins its drain.
            _startup.RequestCancellation();
        }
        else
        {
            var completion = BeginShutdown();
            try { _closedEntering?.Invoke(); }
            catch (Exception ex) { Trace.TraceError($"Observing window close failed: {ex}"); }
            completion.GetAwaiter().GetResult();
        }
        base.OnClosed(e);
    }

    private Task? _shutdownTask;

    private Task BeginShutdown()
    {
        if (_shutdownTask != null) return _shutdownTask;
        _shutdownTask = _shutdown.Begin(() =>
        {
            _beforeSaveLayout?.Invoke();
            _layout!.SaveLayout();
        });
        if (!_closed)
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(CloseAfterCleanup));
        return _shutdownTask;
    }

    private async void CloseAfterCleanup()
    {
        if (_closed) return;
        await _shutdownTask!;
        if (_closed) return;
        _cleanupComplete = true;
        Close();
    }
}
