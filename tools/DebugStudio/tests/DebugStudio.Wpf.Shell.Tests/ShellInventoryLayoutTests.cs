#nullable enable

using System.IO;
using System.Xml.Linq;
using AvalonDock.Layout;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.Wpf.Shell.Tests;

/// <summary>
/// The Shell with a few made-up windows, and nothing from the application. "left" and "bottom" start in different
/// panes. The saved layout moves them together, because a restore that gave up would otherwise look the same.
/// </summary>
[Collection(ShellStaCollection.Name)]
public sealed class ShellInventoryLayoutTests(ShellStaFixture sta) : IDisposable
{
    private readonly string _directory = Directory.CreateDirectory(Path.Combine(
        Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_EVIDENCE") ?? Path.Combine(Path.GetTempPath(), "DebugStudioShell"),
        Guid.NewGuid().ToString("N"))).FullName;

    private static readonly ToolWindowDefinition Left = Define("left", ToolWindowPlacement.Left, "left-stack");
    private static readonly ToolWindowDefinition Bottom = Define("bottom", ToolWindowPlacement.Bottom, "bottom-stack");
    private static readonly ToolWindowDefinition Added = Define("added", ToolWindowPlacement.Bottom, "bottom-stack", order: 1);

    public void Dispose()
    {
        // The evidence of a run stays. Only the default temporary location is cleaned.
        if (Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_EVIDENCE") == null) Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task AddedWindowJoinsTheMovedWindowsAndStaysAfterARestart()
    {
        var (saved, moved) = await SaveMovedPairAsync();

        // Sharing a pane is not enough: a restore could carry the whole pane to another side and add the window there.
        // Both openings are compared with the place before the first save, because the second file is written by the
        // restored window and would repeat its mistake.
        void CheckPlaces(Opened opened)
        {
            Assert.Same(opened.Pane("left"), opened.Pane("bottom"));
            Assert.Same(opened.Pane("bottom"), opened.Pane("added"));
            Assert.Equal(moved.Left, opened.Place("left"));
            Assert.Equal(moved.Bottom, opened.Place("bottom"));
        }

        var restored = await OpenAsync(saved, [Left, Bottom, Added], CheckPlaces);
        Assert.Equal(saved, restored.Input);
        await OpenAsync(restored.Saved, [Left, Bottom, Added], CheckPlaces);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("unknown")]
    public async Task LayoutWithoutARequiredWindowFallsBackAsAWhole(string defect)
    {
        var document = XDocument.Parse((await SaveMovedPairAsync()).Saved);
        var left = document.Descendants("LayoutAnchorable").Single(window => (string?)window.Attribute("ContentId") == "left");
        if (defect == "missing") left.Remove();
        else left.SetAttributeValue("ContentId", "LEFT"); // IDs are ordinal.

        // The panes alone cannot tell a fallback from a layout that was kept and only given its missing window:
        // both leave "left" by itself. The place of every window can.
        string[] places = [];
        await OpenAsync(null, [Left, Bottom, Added], fresh => places = fresh.Places);
        var opened = await OpenAsync(document.ToString(), [Left, Bottom, Added], opened =>
        {
            Assert.NotSame(opened.Pane("left"), opened.Pane("bottom"));
            Assert.Same(opened.Pane("bottom"), opened.Pane("added"));
            Assert.Equal(places, opened.Places);
        });
        Assert.Equal(document.ToString(), opened.Input);
    }

    [Theory]
    [InlineData("kind")]
    [InlineData("placement")]
    [InlineData("group")]
    [InlineData("close")]
    [InlineData("duplicate")]
    public void WindowThatTheDefaultLayoutCannotShowIsRejected(string defect)
    {
        var definition = defect switch
        {
            "kind" => new ToolWindowDefinition("extra", "extra", "", ToolWindowPlacement.Left, ToolWindowDockKind.Document, "left-stack"),
            "placement" => Define("extra", ToolWindowPlacement.Right, "left-stack"),
            "group" => Define("extra", ToolWindowPlacement.Left, "another-stack"),
            "close" => new ToolWindowDefinition("extra", "extra", "", ToolWindowPlacement.Left, defaultGroupKey: "left-stack", canClose: true),
            _ => Left,
        };
        Assert.Throws<ArgumentException>(() => ShellLayoutViewModel.ValidateDefinitions([Left, definition], ["left"]));
        Assert.Throws<ArgumentException>(() => new ShellLayoutViewModel(["left"], Describe(Left), Describe(definition)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("left")]
    [InlineData("LEFT")]
    [InlineData("other")]
    public void RequiredIdMustNameOneRegisteredWindowOnce(string second)
    {
        Assert.Throws<ArgumentException>(() => ShellLayoutViewModel.ValidateDefinitions([Left, Bottom], ["left", second]));
        Assert.Throws<ArgumentException>(() => new ShellLayoutViewModel(["left", second], Describe(Left), Describe(Bottom)));
    }

    [Fact]
    public void RequiredIdsAreCopied()
    {
        string[] source = ["left"];
        var shell = new ShellLayoutViewModel(source, Describe(Left), Describe(Bottom));
        source[0] = "bottom";
        Assert.Equal(new[] { "left" }, shell.RequiredIds);
    }

    /// <summary>Returns the saved file, and where "left" and "bottom" were right after the move.</summary>
    private async Task<(string Saved, (string Left, string Bottom) Moved)> SaveMovedPairAsync()
    {
        var moved = (Left: "", Bottom: "");
        var closed = await OpenAsync(null, [Left, Bottom], opened =>
        {
            var left = (LayoutAnchorablePane)opened.Pane("left");
            Assert.NotSame(left, opened.Pane("bottom"));
            left.Children.Add((LayoutAnchorable)opened.Content("bottom"));
            Assert.Same(left, opened.Pane("bottom"));
            moved = (opened.Place("left"), opened.Place("bottom"));
        });
        return (closed.Saved, moved);
    }

    /// <summary>
    /// Opens the real window, checks that every registered window is there once on its own view model, and closes it.
    /// Returns the file as it was while the window was open, and as the close saved it.
    /// </summary>
    private async Task<(string? Input, string Saved)> OpenAsync(string? xml, ToolWindowDefinition[] definitions, Action<Opened> check)
    {
        var path = Path.Combine(_directory, Guid.NewGuid().ToString("N") + ".xml");
        if (xml != null) File.WriteAllText(path, xml);
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var saves = 0;
        var descriptors = definitions.Select(Describe).ToArray();
        var window = await sta.OnStaAsync(() =>
        {
            var created = new MainWindow(() => Assert.Fail("The startup was not cancelled."), save =>
            {
                saves++;
                save();
                return Task.CompletedTask;
            });
            created.Closed += (_, _) => closed.TrySetResult();
            created.Initialize(new MainWindowViewModel(new ShellLayoutViewModel(["left", "bottom"], descriptors), null, null, null, null),
                [], path);
            created.Show();
            created.CompleteStartup();
            return created;
        });
        string? input;
        try
        {
            await sta.PumpAsync();
            input = File.Exists(path) ? File.ReadAllText(path) : null;
            await sta.OnStaAsync(() =>
            {
                var opened = new Opened(window.Docking.Layout);
                Assert.Equal(descriptors.Select(item => item.Id).Order(StringComparer.Ordinal), opened.Ids);
                foreach (var item in descriptors) Assert.Same(item.ContentViewModel, opened.Content(item.Id).Content);
                check(opened);
            });
            await sta.PumpAsync();
        }
        finally
        {
            await sta.OnStaAsync(window.Close);
            await closed.Task.WaitAsync(ShellStaFixture.Limit);
        }
        Assert.Equal(1, saves);
        return (input, File.ReadAllText(path));
    }

    private static ToolWindowDefinition Define(string id, ToolWindowPlacement placement, string group, int order = 0) =>
        new(id, id, "", placement, ToolWindowDockKind.Anchorable, group, order);

    private static ToolWindowDescriptorViewModel Describe(ToolWindowDefinition definition) => new(definition, new object());

    private sealed class Opened(LayoutRoot root)
    {
        private readonly LayoutContent[] _contents = root.Descendents().OfType<LayoutContent>().ToArray();
        internal IEnumerable<string> Ids => _contents.Select(content => content.ContentId).Order(StringComparer.Ordinal);
        internal LayoutContent Content(string id) => _contents.Single(content => content.ContentId == id);
        internal ILayoutContainer Pane(string id) => Content(id).Parent;

        internal string[] Places => Ids.Select(Place).ToArray();

        /// <summary>
        /// The position of a window in every container up to the layout root. The orientation is part of it: the first
        /// child of a panel is the left edge or the top edge depending on it.
        /// </summary>
        internal string Place(string id) => id + ": " + string.Join(" < ", PathOf(Content(id)));

        private static IEnumerable<string> PathOf(ILayoutElement element)
        {
            for (var child = element; child.Parent is { } parent; child = parent)
            {
                var orientation = parent is ILayoutOrientableGroup group ? $"({group.Orientation})" : "";
                yield return $"{parent.GetType().Name}{orientation}[{parent.Children.ToList().IndexOf(child)}]";
            }
        }
    }
}
