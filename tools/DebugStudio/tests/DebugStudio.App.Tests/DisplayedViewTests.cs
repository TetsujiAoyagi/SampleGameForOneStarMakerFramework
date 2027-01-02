using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DebugStudio.App.Features.Commands;
using DebugStudio.App.Features.Hierarchy;
using DebugStudio.App.Features.LogViewer;
using DebugStudio.App.Features.Session;
using DebugStudio.App.Features.Telemetry;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Wpf.Foundation.Mvvm;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

/// <summary>
/// The list controls write their selection back while a display update rebuilds them. That only happens once the
/// product template has created the control, so each test brings the panel to the front first.
/// </summary>
[Collection(DebugStudioStaCollection.Name)]
public sealed class DisplayedViewTests(DebugStudioStaFixture fixture)
{
    private static readonly TimeSpan Limit = DebugStudioStaHost.Limit;

    /// <summary>
    /// A dictionary that loads proves nothing about the window using it, so look at the element shown for each window.
    /// Hierarchy and Inspector have no view type of their own. Their template shows the live list in a ListView.
    /// </summary>
    [Theory]
    [InlineData("session")]
    [InlineData("logviewer")]
    [InlineData("hierarchy")]
    [InlineData("inspector")]
    [InlineData("telemetry")]
    [InlineData("commands")]
    public async Task EachWindowShowsItsViewOnTheLiveViewModel(string id)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        await window.OpenAsync(false);
        await window.PumpAsync();
        await window.OnWindowAsync(shown => ToolWindowRegistrationTests.Content(shown, id).IsActive = true);
        await window.PumpAsync();
        await window.OnWindowAsync(shown =>
        {
            var content = ToolWindowRegistrationTests.Content(shown, id);
            Assert.True(content.IsSelected);
            FrameworkElement view = id switch
            {
                "session" => ViewOf<SessionPanel>(),
                "logviewer" => ViewOf<LogViewerView>(),
                "hierarchy" => ListOf(window.ViewModel.Hierarchy.Nodes),
                "inspector" => ListOf(window.ViewModel.Inspector.Properties),
                "telemetry" => ViewOf<TelemetryPanel>(),
                "commands" => ViewOf<CommandPanel>(),
                _ => throw new ArgumentOutOfRangeException(nameof(id)),
            };
            Assert.Same(window.ViewModel.Shell.Inventory.Single(item => item.Id == id).ContentViewModel, view.DataContext);
            Assert.True(view.IsLoaded);
            Assert.True(view.IsVisible);
            Assert.True(view.ActualWidth > 0);

            T ViewOf<T>() where T : FrameworkElement => Assert.Single(Descendants<T>(shown));
            ListView ListOf(object items) =>
                Assert.Single(Descendants<ListView>(shown), list => ReferenceEquals(list.ItemsSource, items));
        });
    }

    [Fact]
    public async Task HierarchySelectionSettlesAndStaysInTheStore()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        var queries = 0;
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            WrapSocket = socket => new ObservedSendSocket(socket, (type, _) =>
            {
                if (type == DebugSocketMessageType.InspectorQuery) Interlocked.Increment(ref queries);
                return Task.CompletedTask;
            }),
        }));
        using var unity = await window.AttachAsync(manual: true);
        await SendHierarchyAsync(window, unity, revision: 1);
        await window.PumpAsync();
        var list = await ShowAsync<ListView>(window, "hierarchy", vm => vm.Hierarchy.Nodes);
        var rebuilds = 0;
        await window.OnUiAsync(vm => vm.Hierarchy.Nodes.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Reset) rebuilds++;
        });

        foreach (var id in new long[] { 1, 2, 3 })
        {
            rebuilds = 0;
            await window.OnUiAsync(_ => list.SelectedItem = list.Items.Cast<HierarchyNodeItemViewModel>().Single(node => node.NodeId == id));
            await AssertSettledAsync(id);
        }

        rebuilds = 0;
        await SendHierarchyAsync(window, unity, revision: 2);
        await AssertSettledAsync(3);
        Assert.Equal(3, queries);

        async Task AssertSettledAsync(long id)
        {
            // Each turn lets every update queued so far run. A rebuild that causes the next one shows up in the count.
            for (var turn = 0; turn < 10; turn++)
                await window.OnUiAsync(_ => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background));
            Assert.Equal(1, rebuilds);
            Assert.Equal(id, window.HierarchyStore.GetSnapshotState().SelectedNodeId);
            Assert.Equal(id, window.InspectorStore.GetDocument()!.TargetId);
            await window.OnUiAsync(vm =>
            {
                Assert.Equal(id, vm.Hierarchy.SelectedNode!.NodeId);
                Assert.Same(vm.Hierarchy.SelectedNode, list.SelectedItem);
                Assert.Equal(new long[] { 1, 2, 3 }, vm.Hierarchy.Nodes.Select(node => node.NodeId));
            });
        }
    }

    [Fact]
    public async Task ReconnectDoesNotCarryTheOldHierarchySelection()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var display = new TestPause();
        var listeningAgain = Signal();
        var listens = 0;
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listens) == 1) host.Listening.TrySetResult();
                else listeningAgain.TrySetResult();
            },
        }));
        using var old = await window.AttachAsync(manual: true, "old");
        await SendHierarchyAsync(window, old, revision: 1);
        await window.PumpAsync();
        var list = await ShowAsync<ListView>(window, "hierarchy", vm => vm.Hierarchy.Nodes);
        await window.OnUiAsync(_ => list.SelectedIndex = 0);
        await window.Session.DisconnectAsync().WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => Assert.Equal(1, vm.Hierarchy.SelectedNode!.NodeId));

        // The new session reports the same ids before the display can show that the old one was cleared.
        var paused = window.OnUiAsync(_ => display.Hold());
        await display.Entered.WaitAsync(Limit);
        using var current = await window.AttachAsync(manual: true, "current", listeningAgain.Task);
        await SendHierarchyAsync(window, current, revision: 1);
        display.Release();
        await paused;
        await window.PumpAsync();

        Assert.Null(window.HierarchyStore.GetSnapshotState().SelectedNodeId);
        await window.OnUiAsync(vm =>
        {
            Assert.Equal(3, vm.Hierarchy.Nodes.Count);
            Assert.Null(vm.Hierarchy.SelectedNode);
            Assert.Null(list.SelectedItem);
            list.SelectedIndex = 0;
        });
        Assert.Equal(DebugSocketMessageType.InspectorQuery, (DebugSocketMessageType)(await ReceiveAsync(current)).MessageType);
    }

    [Fact]
    public async Task PausedLogSelectionSurvivesAReconnectDuringARebuild()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var rebuild = new TestPause();
        var listeningAgain = Signal();
        var listens = 0;
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listens) == 1) host.Listening.TrySetResult();
                else listeningAgain.TrySetResult();
            },
        }));
        using var old = await window.AttachAsync(manual: true, "old");
        await SendLogsAsync(window, old, 3);
        await window.PumpAsync();
        var list = await ShowAsync<ListBox>(window, "logviewer", vm => vm.LogViewer.VisibleLogs);
        var armed = true;
        await window.OnUiAsync(vm =>
        {
            vm.LogViewer.IsAutoScrollEnabled = false;
            list.SelectedIndex = 0;
            vm.LogViewer.VisibleLogs.CollectionChanged += (_, e) =>
            {
                if (e.Action != NotifyCollectionChangedAction.Add || !armed) return;
                armed = false;
                rebuild.Hold();
            };
        });

        await SendLogsAsync(window, old, 1);
        await rebuild.Entered.WaitAsync(Limit);
        await window.Session.DisconnectAsync().WaitAsync(Limit);
        using var current = await window.AttachAsync(manual: true, "current", listeningAgain.Task);
        rebuild.Release();
        await window.PumpAsync();

        await window.OnUiAsync(vm =>
        {
            Assert.Equal(4, vm.LogViewer.VisibleLogs.Count);
            Assert.Same(vm.LogViewer.VisibleLogs[0], vm.LogViewer.SelectedLog);
            Assert.Same(vm.LogViewer.SelectedLog, list.SelectedItem);
        });
    }

    [Fact]
    public async Task LogRedrawQueuesOneScrollAndEndsAtTheLatestRow()
    {
        const int Rows = 200;
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        await window.OpenAsync(false);
        using var unity = await window.AttachAsync(manual: true);
        await SendLogsAsync(window, unity, Rows);
        await window.PumpAsync();
        var list = await ShowAsync<ListBox>(window, "logviewer", vm => vm.LogViewer.VisibleLogs);

        // Another panel's update is queued right after the rows. Everything queued ahead of it delays it.
        var aheadOfOtherPanels = new List<DispatcherPriority>();
        var drawing = false;
        void OnPosted(object sender, DispatcherHookEventArgs e)
        {
            if (drawing && e.Dispatcher.CheckAccess()) aheadOfOtherPanels.Add(e.Operation.Priority);
        }
        await window.OnUiAsync(vm =>
        {
            Assert.True(vm.LogViewer.IsAutoScrollEnabled);
            Dispatcher.CurrentDispatcher.Hooks.OperationPosted += OnPosted;
            vm.LogViewer.VisibleLogs.CollectionChanged += (_, e) =>
                drawing = e.Action == NotifyCollectionChangedAction.Reset || vm.LogViewer.VisibleLogs.Count <= Rows;
        });
        await SendLogsAsync(window, unity, 1);
        await window.PumpAsync();
        await window.OnUiAsync(_ => Dispatcher.CurrentDispatcher.Hooks.OperationPosted -= OnPosted);
        Assert.Single(aheadOfOtherPanels, priority => priority == DispatcherPriority.Background);
        await AssertLatestRowIsShownAsync(Rows + 1);

        // The target is chosen when the scroll runs: by then the rows can be gone, or following can be off.
        await window.OnUiAsync(vm =>
        {
            vm.LogViewer.IsAutoScrollEnabled = false;
            vm.LogViewer.IsAutoScrollEnabled = true;
            vm.LogViewer.QueryText = "matches nothing";
        });
        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            Assert.Empty(vm.LogViewer.VisibleLogs);
            vm.LogViewer.QueryText = string.Empty;
        });
        await window.PumpAsync();
        await AssertLatestRowIsShownAsync(Rows + 1);

        async Task AssertLatestRowIsShownAsync(int count) => await window.OnUiAsync(vm =>
        {
            Assert.Equal(count, vm.LogViewer.VisibleLogs.Count);
            var row = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromItem(vm.LogViewer.VisibleLogs[^1]));
            var bounds = row.TransformToAncestor(list).TransformBounds(new Rect(row.RenderSize));
            Assert.InRange(bounds.Bottom, 1, list.ActualHeight);
        });
    }

    [Fact]
    public async Task ReplacedLogViewCannotApplyQueuedScroll()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        await window.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            registrations: all => [.. all, ToolWindowRegistrationTests.Additional(all, order: 1)]));
        using var unity = await window.AttachAsync(manual: true);
        await SendLogsAsync(window, unity, 100);
        await window.PumpAsync();
        await ShowAsync<ListBox>(window, "logviewer", vm => vm.LogViewer.VisibleLogs);
        DispatcherOperation? posted = null;
        await window.OnWindowAsync(shown =>
        {
            var log = window.ViewModel.LogViewer;
            var view = Descendants<LogViewerView>(shown).Single(item => ReferenceEquals(item.DataContext, log));
            log.IsAutoScrollEnabled = false;
            log.IsAutoScrollEnabled = true;
            posted = Assert.IsType<DispatcherOperation>(Member(view, "_scroll"));
            view.DataContext = ToolWindowRegistrationTests.Content(shown, "additional").Content;
            Assert.Equal(DispatcherOperationStatus.Aborted, posted.Status);
        });
        await window.PumpAsync();
        Assert.Equal(DispatcherOperationStatus.Aborted, posted!.Status);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LogViewResumesFollowingOnReloadWithoutAnotherMessage(bool selected)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        await window.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            registrations: all => [.. all, ToolWindowRegistrationTests.Additional(all, order: 1)]));
        using var unity = await window.AttachAsync(manual: true);
        await SendLogsAsync(window, unity, 100);
        await window.PumpAsync();
        await ShowAsync<ListBox>(window, "logviewer", vm => vm.LogViewer.VisibleLogs);
        await HideAsync();
        await SendLogsAsync(window, unity, 100);
        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            Assert.True(vm.LogViewer.IsAutoScrollEnabled);
            Assert.Equal(200, vm.LogViewer.VisibleLogs.Count);
            vm.LogViewer.SelectedLog = selected ? vm.LogViewer.VisibleLogs[20] : null;
        });

        var list = await ShowAsync<ListBox>(window, "logviewer", vm => vm.LogViewer.VisibleLogs);
        await window.OnUiAsync(vm =>
        {
            var item = vm.LogViewer.VisibleLogs[selected ? 20 : 199];
            var row = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromItem(item));
            var bounds = row.TransformToAncestor(list).TransformBounds(new Rect(row.RenderSize));
            Assert.InRange(bounds.Bottom, 1, list.ActualHeight);
        });

        // The display alone cannot show a leftover subscription, because the view merges its scroll requests.
        await AssertSubscriptionsAsync(1);
        for (var round = 0; round < 2; round++)
        {
            await HideAsync();
            await ShowAsync<ListBox>(window, "logviewer", vm => vm.LogViewer.VisibleLogs);
            await AssertSubscriptionsAsync(1);
        }

        async Task HideAsync()
        {
            var unloaded = Signal();
            await window.OnWindowAsync(shown =>
            {
                var view = Descendants<LogViewerView>(shown)
                    .Single(item => ReferenceEquals(item.DataContext, window.ViewModel.LogViewer));
                view.Unloaded += (_, _) => unloaded.TrySetResult();
                ToolWindowRegistrationTests.Content(shown, "additional").IsActive = true;
            });
            await unloaded.Task.WaitAsync(Limit);
            await AssertSubscriptionsAsync(0);
        }

        Task AssertSubscriptionsAsync(int expected) => window.OnUiAsync(vm => Assert.Equal((expected, expected),
            (LogViewsOn(vm.LogViewer, typeof(ObservableObject), nameof(ObservableObject.PropertyChanged)),
                LogViewsOn(vm.LogViewer.VisibleLogs, typeof(ObservableCollection<LogViewerListItemViewModel>),
                    nameof(INotifyCollectionChanged.CollectionChanged)))));
    }

    private static int LogViewsOn(object source, Type declaring, string published) =>
        ((Delegate?)declaring.GetField(published, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(source))?
            .GetInvocationList().Count(handler => handler.Target is LogViewerView) ?? 0;

    private static async Task<T> ShowAsync<T>(DebugStudioWindowHarness window, string panel,
        Func<HarnessViewModels, object> items) where T : ItemsControl
    {
        T? list = null;
        await window.OnWindowAsync(shown =>
        {
            ToolWindowRegistrationTests.Content(shown, panel).IsActive = true;
        });
        await window.PumpAsync();
        await window.OnWindowAsync(shown =>
            list = Descendants<T>(shown).Single(control => ReferenceEquals(control.ItemsSource, items(window.ViewModel))));
        return list!;
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var descendant in Descendants<T>(child)) yield return descendant;
        }
    }

    private static async Task SendHierarchyAsync(DebugStudioWindowHarness window, System.Net.WebSockets.WebSocket unity, long revision)
    {
        var received = Signal();
        void OnReceived(HierarchySnapshotEnvelopeV1 _) => received.TrySetResult();
        window.Session.HierarchySnapshotReceived += OnReceived;
        await SendAsync(unity, DebugSocketMessageType.HierarchySnapshot, new HierarchySnapshotEnvelopeV1
        {
            Revision = revision,
            Nodes = Enumerable.Range(1, 3).Select(id => new HierarchyNodeDtoV1 { NodeId = id, Name = $"node {id}" }).ToArray(),
        });
        await received.Task.WaitAsync(Limit);
        window.Session.HierarchySnapshotReceived -= OnReceived;
    }

    private static async Task SendLogsAsync(DebugStudioWindowHarness window, System.Net.WebSockets.WebSocket unity, int count)
    {
        var received = Signal();
        var remaining = count;
        void OnReceived(DebugStudio.App.Core.Models.LogRecord _) { if (Interlocked.Decrement(ref remaining) == 0) received.TrySetResult(); }
        window.Session.LogReceived += OnReceived;
        for (var i = 0; i < count; i++) await LogAsync(unity, $"row {i}");
        await received.Task.WaitAsync(Limit);
        window.Session.LogReceived -= OnReceived;
    }
}
