#nullable enable

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace DebugStudio.Wpf.Shell;

/// <summary>
/// The workbench window and its docking layout. The application owns every service behind the displayed content,
/// so the window only asks for two things: to cancel a startup, and to begin the shutdown.
/// </summary>
public partial class MainWindow : Window
{
    private readonly Func<Action, Task> _beginShutdown;
    // Null once the application has handed the shown window over. Until then a close only cancels the startup.
    private Action? _cancelStartup;
    private ShellLayoutCoordinator? _layout;
    private Task? _shutdownTask;
    private bool _cleanupComplete;
    private bool _closed;
    private bool _closingAfterRecovery;

    /// <param name="cancelStartup">Called when the window is closed before <see cref="CompleteStartup"/>.</param>
    /// <param name="beginShutdown">
    /// Runs the given layout save once, in its synchronous part, and returns the completion of the whole shutdown.
    /// A forced close blocks the UI thread on that task, so neither the task nor the synchronous part may need
    /// this Dispatcher. Return the owner's task itself: an async wrapper would resume on the blocked thread.
    /// </param>
    public MainWindow(Action cancelStartup, Func<Action, Task> beginShutdown)
    {
        _cancelStartup = cancelStartup ?? throw new ArgumentNullException(nameof(cancelStartup));
        _beginShutdown = beginShutdown ?? throw new ArgumentNullException(nameof(beginShutdown));
    }

    /// <summary>Applies the already loaded templates and restores the layout. The window is not shown yet.</summary>
    public void Initialize(MainWindowViewModel viewModel, IEnumerable<ResourceDictionary> templates, string layoutFilePath)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(templates);

        InitializeComponent();
        foreach (var template in templates) Resources.MergedDictionaries.Add(template);
        DataContext = viewModel;
        _layout = new ShellLayoutCoordinator(DockingManagerRoot, viewModel.Shell,
            new ShellLayoutPersistenceService(layoutFilePath), new ShellLayoutSerializerService());
        LayoutRestoring?.Invoke(DockingManagerRoot);
        _layout.RestoreLayout();
    }

    internal AvalonDock.DockingManager Docking => DockingManagerRoot;
    /// <summary>Test observation: runs after the window is built and before its layout is restored.</summary>
    internal Action<AvalonDock.DockingManager>? LayoutRestoring { get; set; }
    /// <summary>Test observation: runs in OnClosed, right before it waits for the shutdown.</summary>
    internal Action? ClosedEntering { get; set; }

    /// <summary>The first Show succeeded. From here a close saves the layout and begins the shutdown.</summary>
    public void CompleteStartup() => _cancelStartup = null;

    /// <summary>Closes a window whose startup was abandoned, after its owner has released everything.</summary>
    public void CloseAfterStartupRecovery()
    {
        if (_closed) return;
        _closingAfterRecovery = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_cancelStartup is { } cancelStartup)
        {
            if (!_closingAfterRecovery)
            {
                cancelStartup();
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
        if (_cancelStartup is { } cancelStartup)
        {
            // WPF can override Closing.Cancel. The startup owner (or the application's exit) joins its drain.
            cancelStartup();
        }
        else
        {
            var completion = BeginShutdown();
            try { ClosedEntering?.Invoke(); }
            catch (Exception ex) { Trace.TraceError($"Observing window close failed: {ex}"); }
            finally { completion.GetAwaiter().GetResult(); }
        }
        base.OnClosed(e);
    }

    private Task BeginShutdown()
    {
        if (_shutdownTask != null) return _shutdownTask;
        _shutdownTask = _beginShutdown(() => _layout!.SaveLayout());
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
