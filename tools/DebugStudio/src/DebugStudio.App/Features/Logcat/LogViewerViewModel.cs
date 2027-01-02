#nullable enable


using DebugStudio.Wpf.Foundation.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.Core.Services;
using DebugStudio.App.Core.Services;
using DebugStudio.Core.Stores;
using DebugStudio.Contracts.Schema;
using DebugStudio.Export.Models;

namespace DebugStudio.App.Features.LogViewer;

/// <summary>
/// log 表示専用の ViewModel。
///
/// <para>
/// MainWindowViewModel から log の保持・検索・export を切り離し、
/// shell 側は「接続と画面全体の調停」に集中させる。
/// ここは store/query/export を束ねる表示境界であり、socket event 自体は直接扱わない。
/// </para>
/// </summary>
public sealed class LogViewerViewModel : ObservableObject, IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly UiNotificationSubscription _display;
    private readonly LogStore _logStore;
    private readonly LogQueryService _queryService;
    private readonly LogExportService _logExportService;
    private readonly LogFilterState _filterState;
    private readonly LogSelectionState _selectionState;
    private readonly LogExportState _exportState;
    private readonly LogTailState _tailState;
    private string _latestSummary = "No log frames yet.";
    private string _filterSummary = "0 retained / 0 total";
    private string _validationError = string.Empty;
    private int _retainedCount;
    private long _totalReceived;
    private long _queryElapsedMilliseconds;
    private bool _isCompactDensityEnabled = true;
    private bool _isDetailPaneVisible = true;
    private long? _interruptedSelection;

    public LogViewerViewModel(
        Dispatcher dispatcher,
        LogStore logStore,
        LogQueryService queryService,
        LogExportService logExportService)
    {
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _display = new UiNotificationSubscription(dispatcher);
        _logStore = logStore ?? throw new ArgumentNullException(nameof(logStore));
        _queryService = queryService ?? throw new ArgumentNullException(nameof(queryService));
        _logExportService = logExportService ?? throw new ArgumentNullException(nameof(logExportService));

        _filterState = new LogFilterState();
        _selectionState = new LogSelectionState();
        _exportState = new LogExportState();
        _tailState = new LogTailState();

        VisibleLogs = new ObservableCollection<LogViewerListItemViewModel>();
        ExportCommand = new AsyncRelayCommand(ExportAsync, CanExport);
        ClearQueryCommand = new RelayCommand(() => _filterState.ClearQuery(), () => _filterState.CanClearQuery());
        ToggleAutoScrollCommand = new RelayCommand(() => _tailState.ToggleAutoScroll());
        ToggleDetailPaneCommand = new RelayCommand(() => IsDetailPaneVisible = !IsDetailPaneVisible);

        // 分割した state 群は ViewModel の property をそのまま同名で公開しているため、
        // PropertyChanged はそのまま素通しでよい。ここを繋がないと詳細ペインや
        // フィルタ UI が state 側の変更を受け取れない。
        _filterState.PropertyChanged += ForwardStatePropertyChanged;
        _filterState.FilterChanged += OnFilterChanged;
        _selectionState.PropertyChanged += ForwardStatePropertyChanged;
        _exportState.ExportPathChanged += OnExportPathChanged;
        _exportState.ExportFormatChanged += OnExportFormatChanged;
        _tailState.PropertyChanged += ForwardStatePropertyChanged;
        _tailState.AutoScrollChanged += OnAutoScrollChanged;

        _logStore.Changed += OnLogStoreChanged;
        RefreshFromStore();
    }

    public ObservableCollection<LogViewerListItemViewModel> VisibleLogs { get; }

    public ObservableCollection<LogDetailFieldViewModel> DetailFields => _selectionState.DetailFields;

    public ObservableCollection<LogDetailFieldViewModel> StructuredFields => _selectionState.StructuredFields;

    public AsyncRelayCommand ExportCommand { get; }

    public RelayCommand ClearQueryCommand { get; }

    public RelayCommand ToggleAutoScrollCommand { get; }

    public RelayCommand ToggleDetailPaneCommand { get; }

    public IReadOnlyList<LogKindFilterOption> KindFilters => _filterState.KindFilters;

    public ObservableCollection<LogCategoryFilterOption> CategoryFilters => _filterState.CategoryFilters;

    public IReadOnlyList<LogExportFormatOption> ExportFormats => _exportState.ExportFormats;

    public string QueryText
    {
        get => _filterState.QueryText;
        set => _filterState.QueryText = value;
    }

    public LogKindFilterOption SelectedKindFilter
    {
        get => _filterState.SelectedKindFilter;
        set => _filterState.SelectedKindFilter = value;
    }

    public LogCategoryFilterOption SelectedCategoryFilter
    {
        get => _filterState.SelectedCategoryFilter;
        set => _filterState.SelectedCategoryFilter = value;
    }

    public bool UseRegex
    {
        get => _filterState.UseRegex;
        set => _filterState.UseRegex = value;
    }

    public string ExportPath
    {
        get => _exportState.ExportPath;
        set => _exportState.ExportPath = value;
    }

    public LogExportFormatOption SelectedExportFormat
    {
        get => _exportState.SelectedExportFormat;
        set
        {
            _exportState.SelectedExportFormat = value;
            OnPropertyChanged(nameof(SelectedExportFormat));
            OnPropertyChanged(nameof(ExportButtonText));
        }
    }

    public string ExportStatus
    {
        get => _exportState.ExportStatus;
        private set
        {
            _exportState.ExportStatus = value;
            OnPropertyChanged(nameof(ExportStatus));
        }
    }

    public string LatestSummary
    {
        get => _latestSummary;
        private set => SetProperty(ref _latestSummary, value);
    }

    public string FilterSummary
    {
        get => _filterSummary;
        private set => SetProperty(ref _filterSummary, value);
    }

    public string ValidationError
    {
        get => _validationError;
        private set
        {
            if (SetProperty(ref _validationError, value))
            {
                OnPropertyChanged(nameof(HasValidationError));
                OnPropertyChanged(nameof(EmptyStateText));
            }
        }
    }

    public bool HasValidationError => !string.IsNullOrWhiteSpace(ValidationError);

    public string TailStateText => _tailState.TailStateText;

    public string TailToggleButtonText => _tailState.TailToggleButtonText;

    public int RetainedCount
    {
        get => _retainedCount;
        private set => SetProperty(ref _retainedCount, value);
    }

    public long TotalReceived
    {
        get => _totalReceived;
        private set => SetProperty(ref _totalReceived, value);
    }

    public long QueryElapsedMilliseconds
    {
        get => _queryElapsedMilliseconds;
        private set => SetProperty(ref _queryElapsedMilliseconds, value);
    }

    public bool IsAutoScrollEnabled
    {
        get => _tailState.IsAutoScrollEnabled;
        set => _tailState.IsAutoScrollEnabled = value;
    }

    public bool IsCompactDensityEnabled
    {
        get => _isCompactDensityEnabled;
        set => SetProperty(ref _isCompactDensityEnabled, value);
    }

    public bool IsDetailPaneVisible
    {
        get => _isDetailPaneVisible;
        set
        {
            if (SetProperty(ref _isDetailPaneVisible, value))
            {
                OnPropertyChanged(nameof(DetailToggleButtonText));
                OnPropertyChanged(nameof(DetailPaneColumnWidth));
                OnPropertyChanged(nameof(DetailSplitterColumnWidth));
                OnPropertyChanged(nameof(DetailPaneMinWidth));
            }
        }
    }

    public string DetailToggleButtonText => IsDetailPaneVisible ? "Hide Detail" : "Show Detail";

    public GridLength DetailPaneColumnWidth => IsDetailPaneVisible
        ? new GridLength(320)
        : new GridLength(0);

    public GridLength DetailSplitterColumnWidth => IsDetailPaneVisible
        ? new GridLength(5)
        : new GridLength(0);

    public double DetailPaneMinWidth => IsDetailPaneVisible ? 240 : 0;

    public LogViewerListItemViewModel? SelectedLog
    {
        get => _selectionState.SelectedLog;
        set => _selectionState.SelectedLog = value;
    }

    public string SelectedLogTitle => _selectionState.SelectedLogTitle;

    public string SelectedLogSummary => _selectionState.SelectedLogSummary;

    public string SelectedLogMessage => _selectionState.SelectedLogMessage;

    public string SelectedLogException => _selectionState.SelectedLogException;

    public bool HasSelectedLogException => _selectionState.HasSelectedLogException;

    public string DetailEmptyState => _selectionState.DetailEmptyState;

    public string StructuredPayloadStatus => _selectionState.StructuredPayloadStatus;

    public bool HasStructuredFields => _selectionState.HasStructuredFields;

    public bool HasVisibleLogs => VisibleLogs.Count > 0;

    public string ExportButtonText => SelectedExportFormat.Format switch
    {
        LogExportFormat.Csv => "Export CSV",
        LogExportFormat.ElasticBulk => "Export Elastic Bulk",
        _ => "Export NDJSON",
    };

    public string EmptyStateText
    {
        get
        {
            if (HasValidationError)
            {
                return ValidationError;
            }

            if (RetainedCount == 0)
            {
                return "No log frames yet.";
            }

            return HasVisibleLogs ? string.Empty : "No logs matched the current filter.";
        }
    }

    internal void ResetDisplay()
    {
        _display.Reset();
        _display.Post(RefreshFromStore);
    }

    internal bool IsDisplayStopped { get; private set; }
    internal event Action? DisplayStopped;

    public void Dispose()
    {
        if (IsDisplayStopped) return;
        IsDisplayStopped = true;
        ReleaseSteps.RunAll(
            () => _display.Dispose(),
            () => _logStore.Changed -= OnLogStoreChanged,
            () => _filterState.PropertyChanged -= ForwardStatePropertyChanged,
            () => _filterState.FilterChanged -= OnFilterChanged,
            () => _selectionState.PropertyChanged -= ForwardStatePropertyChanged,
            () => _exportState.ExportPathChanged -= OnExportPathChanged,
            () => _exportState.ExportFormatChanged -= OnExportFormatChanged,
            () => _tailState.PropertyChanged -= ForwardStatePropertyChanged,
            () => _tailState.AutoScrollChanged -= OnAutoScrollChanged,
            () => DisplayStopped?.Invoke());
    }

    private void OnFilterChanged(object? sender, EventArgs e)
    {
        ClearQueryCommand.RaiseCanExecuteChanged();
        RefreshFromStore();
        ExportCommand.RaiseCanExecuteChanged();
    }

    private void ForwardStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName))
        {
            return;
        }

        OnPropertyChanged(e.PropertyName);
    }

    private void OnExportPathChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(ExportPath));
        ExportCommand.RaiseCanExecuteChanged();
    }

    private void OnExportFormatChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(SelectedExportFormat));
        OnPropertyChanged(nameof(ExportStatus));
        OnPropertyChanged(nameof(ExportButtonText));
    }

    private void OnAutoScrollChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsAutoScrollEnabled));
        if (_tailState.IsAutoScrollEnabled)
        {
            SnapSelectionToLatest();
        }
    }

    private async Task ExportAsync()
    {
        try
        {
            await _logExportService.ExportAsync(
                ExportPath,
                _filterState.CreateFilterCriteria(),
                SelectedExportFormat.Format).ConfigureAwait(false);
            UpdateOnUiThread(() =>
            {
                ExportStatus = $"Exported {SelectedExportFormat.Label} to {ExportPath}";
            });
        }
        catch (Exception ex)
        {
            UpdateOnUiThread(() =>
            {
                ExportStatus = ex.Message;
            });
        }
    }

    private bool CanExport()
    {
        return _exportState.CanExport() && !HasValidationError && VisibleLogs.Count > 0;
    }

    private void OnLogStoreChanged(LogStoreSnapshot _) => _display.Post(RefreshFromStore);

    private void RefreshFromStore(Func<bool>? isCurrent = null)
    {
        var snapshot = _logStore.GetSnapshotState();
        RefreshFromStore(snapshot, isCurrent);
    }

    /// <summary>
    /// store snapshot を UI 表示用 collection へ写す。
    /// ここで ObservableCollection を更新するため allocation は発生するが、
    /// それは WPF 境界でのみ許容し、raw retention 自体は ring buffer で抑える。
    /// 表示順は store と同じ時系列（古い→新しい）とし、末尾が最新行になる。
    /// </summary>
    private void RefreshFromStore(LogStoreSnapshot snapshot, Func<bool>? isCurrent)
    {
        var categories = _logStore.GetAvailableCategories();
        var selectedSequenceNumber = SelectedLog?.SequenceNumber ?? _interruptedSelection;

        // category dropdown を先に同期してから query する。
        // SetAvailableCategories は FilterChanged を上げないため再入しない。
        // ただし retention から消えた category は黙って All へ戻るので、
        // FilterChanged 経由では拾えない Clear ボタンの活性はここで更新する。
        _filterState.SetAvailableCategories(categories);
        if (isCurrent?.Invoke() == false) return;
        ClearQueryCommand.RaiseCanExecuteChanged();

        try
        {
            var searchResult = _logStore.QueryLogs(_filterState.CreateFilterCriteria());
            var nextVisibleLogs = new List<LogViewerListItemViewModel>(searchResult.MatchCount);
            for (var index = 0; index < searchResult.MatchCount; index++)
            {
                nextVisibleLogs.Add(new LogViewerListItemViewModel(searchResult.Matches[index]));
            }

            if (isCurrent?.Invoke() == false) return;

            TotalReceived = snapshot.TotalReceived;
            if (isCurrent?.Invoke() == false) return;
            RetainedCount = snapshot.RetainedCount;
            if (isCurrent?.Invoke() == false) return;
            QueryElapsedMilliseconds = searchResult.ElapsedMilliseconds;
            if (isCurrent?.Invoke() == false) return;
            ValidationError = string.Empty;
            if (isCurrent?.Invoke() == false) return;
            LatestSummary = snapshot.LatestRecord?.Summary ?? "No log frames yet.";
            if (isCurrent?.Invoke() == false) return;
            FilterSummary = $"{searchResult.MatchCount} visible / {snapshot.RetainedCount} retained / {snapshot.TotalReceived} total / {searchResult.ElapsedMilliseconds} ms";

            if (isCurrent?.Invoke() == false) return;

            // 一覧を空にすると ListBox が SelectedLog に null を書き戻す。再接続が作り直しを途中で
            // 打ち切っても、次の作り直しが利用者の選択へ戻れるように残す。
            _interruptedSelection = selectedSequenceNumber;
            VisibleLogs.Clear();
            LogViewerListItemViewModel? matchedSelection = null;
            foreach (var record in nextVisibleLogs)
            {
                if (isCurrent?.Invoke() == false) return;
                VisibleLogs.Add(record);
                if (selectedSequenceNumber.HasValue && record.SequenceNumber == selectedSequenceNumber.Value)
                {
                    matchedSelection = record;
                }
            }

            if (isCurrent?.Invoke() == false) return;

            SelectedLog = ResolveSelection(matchedSelection);
            _interruptedSelection = null;
            if (isCurrent?.Invoke() == false) return;
            OnPropertyChanged(nameof(HasVisibleLogs));
            if (isCurrent?.Invoke() == false) return;
            OnPropertyChanged(nameof(EmptyStateText));
            if (isCurrent?.Invoke() == false) return;
            ExportCommand.RaiseCanExecuteChanged();
        }
        catch (ArgumentException ex)
        {
            if (isCurrent?.Invoke() == false) return;
            TotalReceived = snapshot.TotalReceived;
            if (isCurrent?.Invoke() == false) return;
            RetainedCount = snapshot.RetainedCount;
            if (isCurrent?.Invoke() == false) return;
            QueryElapsedMilliseconds = 0;
            if (isCurrent?.Invoke() == false) return;
            LatestSummary = snapshot.LatestRecord?.Summary ?? "No log frames yet.";
            if (isCurrent?.Invoke() == false) return;
            FilterSummary = $"Filter error / {snapshot.RetainedCount} retained / {snapshot.TotalReceived} total";
            if (isCurrent?.Invoke() == false) return;
            ValidationError = ex.Message;
            if (isCurrent?.Invoke() == false) return;
            OnPropertyChanged(nameof(HasVisibleLogs));
            if (isCurrent?.Invoke() == false) return;
            OnPropertyChanged(nameof(EmptyStateText));
            if (isCurrent?.Invoke() == false) return;
            ExportCommand.RaiseCanExecuteChanged();
        }
    }

    private LogViewerListItemViewModel? ResolveSelection(LogViewerListItemViewModel? matchedSelection)
    {
        if (VisibleLogs.Count == 0)
        {
            return null;
        }

        if (IsAutoScrollEnabled)
        {
            return VisibleLogs[VisibleLogs.Count - 1];
        }

        return matchedSelection ?? VisibleLogs[VisibleLogs.Count - 1];
    }

    private void SnapSelectionToLatest()
    {
        if (VisibleLogs.Count == 0)
        {
            return;
        }

        SelectedLog = VisibleLogs[VisibleLogs.Count - 1];
    }

    private void UpdateOnUiThread(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
            return;
        }

        _dispatcher.Invoke(action);
    }
}
