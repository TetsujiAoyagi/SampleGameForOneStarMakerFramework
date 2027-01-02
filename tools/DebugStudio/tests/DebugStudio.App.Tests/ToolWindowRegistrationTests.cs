using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using AvalonDock.Layout;
using DebugStudio.App.Core.Composition;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Features.LogViewer;
using DebugStudio.App.Features.Shell;
using DebugStudio.Wpf.Foundation.Docking;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed class ToolWindowRegistrationTests(DebugStudioStaFixture fixture)
{
    internal static ToolWindowRegistration Additional(IReadOnlyList<ToolWindowRegistration> all,
        string id = "additional", ToolWindowPlacement placement = ToolWindowPlacement.Center, int order = -1)
    {
        var source = all.Single(window => window.Definition.Id ==
            (placement == ToolWindowPlacement.Center ? "logviewer" : "telemetry"));
        return source with
        {
            Definition = new ToolWindowDefinition(id, "Additional", "", placement,
                source.Definition.DefaultDockKind, source.Definition.DefaultGroupKey, order),
        };
    }

    [Fact]
    public async Task ProductionAndAdditionalRegistrationUseTheSameWindowComposition()
    {
        await using var production = new DebugStudioWindowHarness(fixture.Host);
        await using var extended = new DebugStudioWindowHarness(fixture.Host);
        var releases = 0;
        await production.OpenAsync(false);
        await extended.OpenAsync(false, host => host.Inputs(new(),
            registrations: all =>
            {
                var extra = Additional(all, order: 1);
                return [.. all, Observe(extra, () => releases++)];
            }));

        // The base was captured after the display settled, too.
        await production.PumpAsync();
        ResourceDictionary? productionTemplates = null;
        await production.OnWindowAsync(window =>
        {
            var shell = ((MainWindowViewModel)window.DataContext).Shell;
            Assert.Equal(new[] { "session", "logviewer", "hierarchy", "inspector", "telemetry", "commands" },
                shell.Inventory.Select(item => item.Id));
            Assert.Equal(new[] { "Session", "LogViewer", "Hierarchy", "Inspector", "Telemetry", "Commands" },
                shell.Inventory.Select(item => item.Title));
            Assert.Equal(new[] { "left-stack", "center-documents", "left-stack", "right-stack", "bottom-stack", "bottom-stack" },
                shell.Inventory.Select(item => item.Definition.DefaultGroupKey));
            Assert.Equal(new[] { 0, 0, 1, 0, 0, 1 }, shell.Inventory.Select(item => item.Definition.DefaultOrder));
            Assert.All(shell.Inventory, item => { Assert.False(item.Definition.CanClose); Assert.False(item.Definition.CanHide); });
            var layout = ShellLayoutObservation.Capture(window.Docking.Layout);
            File.WriteAllText(Path.Combine(production.DirectoryPath, "default-layout.json"), layout);
            Assert.Equal(BaseDefaultLayout(), layout, ignoreLineEndingDifferences: true);
            AppResourceAssertions.Verify(Application.Current.Resources, window.Resources, shell.Inventory);
            Assert.IsType<DebugStudioServerSessionTransport>(Member(production.Session, "_serverTransport"));
            productionTemplates = window.Resources.MergedDictionaries[1];
        });
        await extended.OnWindowAsync(window =>
        {
            var shell = ((MainWindowViewModel)window.DataContext).Shell;
            AppResourceAssertions.Verify(Application.Current.Resources, window.Resources, shell.Inventory);
            Assert.Equal(6, window.Resources.MergedDictionaries.Count);
            Assert.NotSame(productionTemplates, window.Resources.MergedDictionaries[1]);

            var extra = Content(window, "additional");
            Assert.IsType<LayoutDocumentPane>(extra.Parent);
            Assert.Same(shell.Inventory[6].ContentViewModel, extra.Content);
            Assert.NotSame(Content(window, "logviewer").Content, extra.Content);
            extra.IsActive = true;
        });
        await extended.PumpAsync();
        await extended.OnWindowAsync(window =>
        {
            var extra = Content(window, "additional");
            Assert.Contains(Descendants<LogViewerView>(window), view => ReferenceEquals(view.DataContext, extra.Content));
            extra.Float();
        });
        await extended.PumpAsync();
        await extended.OnWindowAsync(window =>
        {
            var extra = Content(window, "additional");
            Assert.NotNull(extra.FindParent<LayoutFloatingWindow>());
            Assert.Same(extra.FindParent<LayoutFloatingWindow>(), Assert.Single(window.Docking.FloatingWindows).Model);
            // AvalonDock shows floating content in its own HwndSource inside the floating Window. VisualTreeHelper
            // stops at that native boundary, so look from the root of every source on this thread.
            var view = Assert.Single(PresentationSource.CurrentSources.Cast<PresentationSource>()
                .Where(source => source.RootVisual != null)
                .SelectMany(source => Descendants<LogViewerView>(source.RootVisual)),
                view => view.IsLoaded && ReferenceEquals(view.DataContext, extra.Content));
            Assert.True(view.IsVisible);
            Assert.DoesNotContain(view, Descendants<LogViewerView>(window));
        });
        await extended.CloseAsync();
        await extended.Closed.WaitAsync(DebugStudioStaHost.Limit);
        Assert.Equal(1, releases);
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("missing")]
    [InlineData("kind")]
    [InlineData("close")]
    [InlineData("group")]
    [InlineData("empty")]
    public async Task InvalidRegistrationNeverInvokesAFactory(string defect)
    {
        await using var harness = new DebugStudioWindowHarness(fixture.Host);
        var factories = 0;
        await Assert.ThrowsAsync<ArgumentException>(() => harness.OpenAsync(false, host => host.Inputs(new(),
            registrations: all =>
            {
                var observed = all.Select(item => item with { Create = () => { factories++; return item.Create(); } }).ToArray();
                var extra = Additional(observed);
                ToolWindowDefinition Definition(string id, ToolWindowDockKind kind, string group, bool close = false) =>
                    new(id, id, "", ToolWindowPlacement.Center, kind, group, canClose: close);
                return defect switch
                {
                    "duplicate" => [.. observed, observed[0]],
                    "missing" => observed.Skip(1).ToArray(),
                    "kind" => [.. observed, extra with { Definition = Definition("kind", ToolWindowDockKind.Anchorable, "center-documents") }],
                    "close" => [.. observed, extra with { Definition = Definition("close", ToolWindowDockKind.Document, "center-documents", true) }],
                    "group" => [.. observed, extra with { Definition = Definition("group", ToolWindowDockKind.Document, "bottom-stack") }],
                    _ => [.. observed, extra with { Definition = Definition(" ", ToolWindowDockKind.Document, "center-documents") }],
                };
            })));
        Assert.Equal(0, factories);
    }

    [Theory]
    [InlineData("factory", 1)]
    [InlineData("dictionary", 2)]
    [InlineData("collision", 2)]
    [InlineData("nested collision", 2)]
    [InlineData("reset", 2)]
    [InlineData("window", 6)]
    public async Task FailedCompositionReleasesAcquiredResourcesWithoutPublishingTheWindow(string fault, int count)
    {
        await using var harness = new DebugStudioWindowHarness(fixture.Host);
        var layoutPath = Path.Combine(harness.DirectoryPath, "layout.xml");
        byte[] original = [1, 2, 3];
        File.WriteAllBytes(layoutPath, original);
        var released = new List<string>();
        var failure = new InvalidOperationException("injected composition failure");
        var exception = await Xunit.Record.ExceptionAsync(() => harness.OpenAsync(false,
            host => host.Inputs(new(), registrations: all => all.Select((item, index) =>
            {
                var observed = Observe(item, () =>
                {
                    released.Add(item.Definition.Id);
                    if (index == 1) throw new InvalidOperationException("injected release failure");
                });
                if (index != 1) return observed;
                return fault switch
                {
                    "factory" => observed with { Create = () => throw failure },
                    "dictionary" => observed with { Templates = new Uri("/DebugStudio.App;component/Missing.xaml", UriKind.Relative) },
                    "collision" => observed with
                    {
                        Templates = new Uri("/DebugStudio.App.Tests;component/ConflictingTemplates.xaml", UriKind.Relative),
                    },
                    "nested collision" => observed with { Templates = NestedTemplates("Conflicting") },
                    _ => observed,
                };
            }).ToArray(), resetSubscribed: () => { if (fault == "reset") throw failure; },
            windowConstructed: _ => { if (fault == "window") throw failure; })));
        Assert.NotNull(exception);
        if (fault.EndsWith("collision", StringComparison.Ordinal))
            Assert.Contains("Conflicting template resource key", exception.Message, StringComparison.Ordinal);
        else if (fault != "dictionary") Assert.Same(failure, exception);
        Assert.Equal(new[] { "session", "logviewer", "hierarchy", "inspector", "telemetry", "commands" }
            .Take(count).Reverse(), released);
        // The writers come after the displays, so only the last fault has them to release.
        Assert.Equal(fault == "window" ? 2 : 0, harness.WriterLoops.Count);
        Assert.All(harness.WriterLoops, loop => Assert.True(loop.IsCompletedSuccessfully));
        Assert.Equal(1, harness.WriterCompletions);
        Assert.Equal(1, harness.SessionReleases);
        Assert.Equal(1, harness.SharedReleases);
        Assert.True(harness.ReleasesEnded);
        Assert.Equal(0, harness.LayoutSaves);
        Assert.Equal(original, File.ReadAllBytes(layoutPath));
    }

    [Theory]
    [InlineData("log", "telemetry")]
    [InlineData("telemetry", "log")]
    public async Task PersistenceInitializationFailureReleasesOnlyTheFailedWriter(string failed, string unaffected)
    {
        await using var harness = new DebugStudioWindowHarness(fixture.Host);
        var errors = new List<string>();
        Action Creating(string kind) => () =>
        {
            if (kind == failed) throw new InvalidOperationException("injected writer acquisition failure");
        };
        await harness.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            onError: errors.Add, logWriterCreated: Creating("log"), telemetryWriterCreated: Creating("telemetry")));
        Assert.Contains("injected writer acquisition failure", Assert.Single(errors), StringComparison.Ordinal);
        // The product creates the log writer first.
        Assert.Equal(new[] { failed == "log", failed == "telemetry" },
            harness.WriterLoops.Select(loop => loop.IsCompletedSuccessfully));
        Assert.Equal(new[] { unaffected }, harness.SaveSubscriptions());
        using var unity = await harness.AttachAsync(manual: true);
        await SendRecordAsync(unity, unaffected, "unaffected");
        await harness.WaitForFileAsync(unaffected == "log" ? "logs" : "telemetry", "unaffected");
        await harness.CloseAsync();
        await harness.Closed.WaitAsync(DebugStudioStaHost.Limit);
        harness.AssertReleasedBeforeClosed();
        AssertSavedExactly(harness.DirectoryPath, [unaffected + " unaffected"]);
    }

    [Fact]
    public async Task OneDictionaryReachedThroughSeveralPathsIsNotAConflict()
    {
        await using var harness = new DebugStudioWindowHarness(fixture.Host);
        await harness.OpenAsync(false, host => host.Inputs(new(), registrations: all =>
        [
            .. all.Select(item => item.Definition.Id == "logviewer" ? item with { Templates = NestedTemplates("Reused") } : item),
            Additional(all, "same-registration", order: 1) with { Templates = NestedTemplates("Reused") },
            Additional(all, "other-registration", order: 2) with { Templates = NestedTemplates("ThroughA") },
        ]));
        await harness.OnWindowAsync(window =>
        {
            Assert.Equal("A", window.FindResource("NestedTitle"));
            Assert.Equal(8, ((MainWindowViewModel)window.DataContext).Shell.Inventory.Count);
            Content(window, "other-registration").IsActive = true;
        });
        await harness.PumpAsync();
        await harness.OnWindowAsync(window => Assert.Contains(Descendants<LogViewerView>(window),
            view => ReferenceEquals(view.DataContext, Content(window, "other-registration").Content)));
    }

    [Fact]
    public async Task EachConnectionResetsEveryRegisteredDisplayOnce()
    {
        await using var harness = new DebugStudioWindowHarness(fixture.Host);
        var resets = new List<string>();
        await harness.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            registrations: all => all.Select(item => item with
            {
                Create = () =>
                {
                    var display = item.Create();
                    return display.Reset is not { } reset ? display
                        : display with { Reset = () => { resets.Add(item.Definition.Id); reset(); } };
                },
            }).ToArray()));
        Assert.Empty(resets);
        using var unity = await harness.AttachAsync(manual: true);
        // The Session panel registers no reset. It subscribes by itself.
        Assert.Equal(new[] { "logviewer", "hierarchy", "inspector", "telemetry", "commands" }, resets);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SessionBarUsesTheRegisteredSessionAndReflectsTheInventory(bool extended)
    {
        await using var harness = new DebugStudioWindowHarness(fixture.Host);
        await harness.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            registrations: all => extended ? [.. all, Additional(all)] : all));
        await harness.PumpAsync();
        await harness.OnWindowAsync(window =>
        {
            var vm = ((MainWindowViewModel)window.DataContext);
            var session = harness.ViewModel.Session;
            Assert.Same(session, vm.HeaderContent);
            Assert.Same(session, vm.StatusContent);
            Assert.Same(session, Content(window, "session").Content);
            var uri = Descendants<TextBox>(window).Single(box => box.Text == harness.UnityUri.ToString()
                && ReferenceEquals(box.DataContext, session) &&
                box.GetBindingExpression(TextBox.TextProperty)?.ParentBinding.Path.Path == "ServerUri"
                && box.MinWidth == 520);
            Assert.Contains(Descendants<Button>(window), button => Equals(button.Content, "Start Listening")
                && ReferenceEquals(button.DataContext, session) && ReferenceEquals(button.Command, session.ConnectCommand));
            uri.Text = harness.UnityUri.ToString().Replace("127.0.0.1", "localhost");
            Assert.Equal(uri.Text, session.ServerUri);
            uri.Text = harness.UnityUri.ToString();
            // The bar moved into a template. Its dividers stay visible, and its host adds no keyboard stop.
            Assert.All(Descendants<Separator>(Descendants<StatusBar>(window).Single()), line => Assert.True(line.ActualWidth > 0));
            Assert.DoesNotContain(Descendants<ContentControl>(window), host => host.Focusable &&
                (host.ContentTemplate == vm.HeaderTemplate || host.ContentTemplate == vm.StatusTemplate));
            Assert.Contains($"Layout: {(extended ? 7 : 6)} tool windows (AvalonDock)", StatusTexts(window));
        });
        using var unity = await harness.AttachAsync(manual: true, "registered-session");
        await harness.PumpAsync();
        await harness.OnWindowAsync(window =>
        {
            Assert.Contains("Listener: Attached", StatusTexts(window));
            Assert.Equal("Attached", harness.ViewModel.Session.ConnectionState);
            Assert.Contains("registered-session", harness.ViewModel.Session.SessionIdentityText, StringComparison.Ordinal);
            Assert.Contains(Shown(harness.ViewModel.Session.SessionIdentityText), StatusTexts(window));
            Assert.Contains(Shown(harness.ViewModel.Session.NegotiatedCapabilitiesText), StatusTexts(window));
            Assert.Contains(Descendants<Button>(window), button => Equals(button.Content, "Stop Listening") &&
                ReferenceEquals(button.Command, harness.ViewModel.Session.DisconnectCommand));
        });
    }

    /// <summary>The default layout of the DS-R4 stage 2 base commit, captured from it with the same observation.</summary>
    private static string BaseDefaultLayout()
    {
        using var reader = new StreamReader(typeof(ToolWindowRegistrationTests).Assembly
            .GetManifestResourceStream("ShellDefaultLayout.json")!);
        return reader.ReadToEnd();
    }

    private static Uri NestedTemplates(string name) =>
        new($"/DebugStudio.App.Tests;component/NestedTemplates/{name}.xaml", UriKind.Relative);

    // XAML line breaks between Run elements are spaces of their own, so compare the words and not their spacing.
    private static string Shown(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string[] StatusTexts(MainWindow window) =>
        Descendants<TextBlock>(Descendants<StatusBar>(window).Single()).Select(text => Shown(text.Text)).ToArray();

    internal static ToolWindowRegistration Observe(ToolWindowRegistration registration, Action released) =>
        registration with
        {
            Create = () =>
            {
                var display = registration.Create();
                return display with { Release = () => { display.Release(); released(); } };
            },
        };

    internal static LayoutContent Content(MainWindow window, string id) =>
        window.Docking.Layout.Descendents().OfType<LayoutContent>().Single(content => content.ContentId == id);

    internal static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match) yield return match;
            foreach (var descendant in Descendants<T>(child)) yield return descendant;
        }
    }
}
