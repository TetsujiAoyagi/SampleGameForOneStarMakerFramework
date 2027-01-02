#nullable enable

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Threading;
using DebugStudio.App.Core.Infrastructure;

namespace DebugStudio.App.Features.LogViewer;

public partial class LogViewerView : UserControl
{
    private LogViewerViewModel? _viewModel;
    private DispatcherOperation? _scroll;

    public LogViewerView()
    {
        InitializeComponent();
        Loaded += (_, _) => Connect();
        Unloaded += (_, _) => Disconnect();
        DataContextChanged += (_, _) => Connect();
    }

    private void Connect()
    {
        var next = IsLoaded ? DataContext as LogViewerViewModel : null;
        if (next?.IsDisplayStopped == true) next = null;
        if (ReferenceEquals(next, _viewModel)) return;

        Disconnect();
        if (next == null) return;
        _viewModel = next;
        next.DisplayStopped += Disconnect;
        next.PropertyChanged += OnViewModelPropertyChanged;
        next.VisibleLogs.CollectionChanged += OnVisibleLogsChanged;
        ScrollToLatestIfNeeded();
    }

    private void Disconnect()
    {
        // An operation posted for a different DataContext or visual attachment must not
        // select or scroll a row when the same template is later loaded again.
        _scroll?.Abort();
        _scroll = null;
        if (_viewModel is not { } previous) return;
        _viewModel = null;
        ReleaseSteps.RunAll(
            () => previous.DisplayStopped -= Disconnect,
            () => previous.PropertyChanged -= OnViewModelPropertyChanged,
            () => previous.VisibleLogs.CollectionChanged -= OnVisibleLogsChanged);
    }

    private void OnVisibleLogsChanged(object? sender, NotifyCollectionChangedEventArgs e) => ScrollToLatestIfNeeded();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LogViewerViewModel.IsAutoScrollEnabled) or nameof(LogViewerViewModel.SelectedLog))
            ScrollToLatestIfNeeded();
    }

    private void ScrollToLatestIfNeeded()
    {
        // Collection rebuilds notify row by row. Queue one scroll for the completed display.
        if (_scroll == null && CanScrollToLatest())
            _scroll = Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ScrollToLatest));
    }

    private bool CanScrollToLatest() =>
        _viewModel is { IsAutoScrollEnabled: true, IsDisplayStopped: false } vm && vm.VisibleLogs.Count > 0;

    private void ScrollToLatest()
    {
        _scroll = null;
        if (!CanScrollToLatest()) return;

        var logs = _viewModel!.VisibleLogs;
        var selected = _viewModel.SelectedLog;
        LogEntriesList.ScrollIntoView(selected != null && logs.Contains(selected) ? selected : logs[^1]);
    }
}
