using System.IO;
using System.Windows;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using AvalonDock.Layout;
using DebugStudio.Wpf.Shell;
using DebugStudio.Wpf.Foundation.Docking;
using static DebugStudio.App.Tests.ToolWindowRegistrationTests;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed class ShellLayoutRestoreTests(DebugStudioStaFixture fixture)
{
    private static readonly TimeSpan Limit = DebugStudioStaHost.Limit;

    [Fact]
    public async Task BaselineLayoutRebindsExistingWindowsWithoutLosingPlacement()
    {
        await using var reader = new DebugStudioWindowHarness(fixture.Host);
        var supplied = Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_BASELINE_LAYOUT");
        byte[] original;
        if (string.IsNullOrWhiteSpace(supplied))
        {
            var xml = await SaveSixAsync(window =>
            {
                MoveTelemetryToCenter(window);
                Content(window, "inspector").Float();
            });
            original = WriteInput(reader, xml);
        }
        else
        {
            original = File.ReadAllBytes(supplied);
            File.WriteAllBytes(LayoutPath(reader), original);
        }
        var sides = AutoHideSides(File.ReadAllText(LayoutPath(reader)));
        await reader.OpenAsync(false);
        await reader.PumpAsync();
        await reader.OnWindowAsync(window =>
        {
            RequireLiveInventory(window);
            var snapshot = ObserveLayout(window.Docking.Layout);
            SaveSnapshot(reader, "candidate-six.json", snapshot);
            Assert.Equal(sides, AutoHideSides(window.Docking.Layout));
            if (string.IsNullOrWhiteSpace(supplied))
            {
                Assert.IsType<LayoutDocumentPane>(Content(window, "telemetry").Parent);
                Assert.True(Content(window, "inspector").IsFloating);
                Assert.NotSame(Content(window, "telemetry").Parent, Content(window, "logviewer").Parent);
            }
            else
            {
                var observation = Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_BASELINE_OBSERVATION");
                Assert.False(string.IsNullOrWhiteSpace(observation));
                Assert.Equal(File.ReadAllText(observation!), snapshot);
            }
            Assert.Equal(original, File.ReadAllBytes(LayoutPath(reader)));
        });
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("unknown")]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("wrong kind")]
    [InlineData("empty")]
    [InlineData("deserialize")]
    [InlineData("apply")]
    public async Task IncompatibleOrFailedRestoreFallsBackAsAWhole(string defect)
    {
        // Corrupt a real layout that differs from the default in every saved length, a place and a selection,
        // so that keeping any valid part of it is observable.
        var xml = await SaveSixAsync(window =>
        {
            PaneGroup(window, "session").DockWidth = new GridLength(411);
            PaneGroup(window, "inspector").DockWidth = new GridLength(287);
            PaneGroup(window, "commands").DockHeight = new GridLength(333);
            MoveTelemetryToCenter(window);
            Content(window, "hierarchy").IsActive = true;
        });
        var fresh = await ObserveSixAsync(null);
        var intact = await ObserveSixAsync(xml);
        Assert.NotEqual(fresh, intact);
        foreach (var length in new[] { "411", "287", "333" }) Assert.Contains($"\"{length}\"", intact, StringComparison.Ordinal);

        var document = XDocument.Parse(xml);
        var content = document.Descendants().Single(node => (string?)node.Attribute("ContentId") == "inspector");
        switch (defect)
        {
            case "unknown": content.SetAttributeValue("ContentId", "unknown"); break;
            case "missing": content.Remove(); break;
            case "duplicate": content.AddAfterSelf(new XElement(content)); break;
            case "wrong kind": content.Name = "LayoutDocument"; break;
            case "empty": content.SetAttributeValue("ContentId", ""); break;
            case "deserialize": content.SetAttributeValue("CanClose", "invalid-boolean"); break;
        }
        var input = document.ToString();
        if (defect == "malformed")
        {
            // Only the last tag is lost. Everything before it is still the changed layout, so a restore that keeps
            // the readable part shows it.
            const string end = "</LayoutRoot>";
            Assert.EndsWith(end, input, StringComparison.Ordinal);
            input = input[..^end.Length];
            Assert.Throws<XmlException>(() => XDocument.Parse(input));
            Assert.True(XNode.DeepEquals(XDocument.Parse(xml).Root, XDocument.Parse(input + end).Root));
        }
        await using var reader = new DebugStudioWindowHarness(fixture.Host);
        var original = WriteInput(reader, input);
        // The close overwrites layout.xml, so the evidence needs its own copy of the input.
        SaveSnapshot(reader, $"fallback-input.{defect}.xml", input);
        var attempted = 0;
        await reader.OpenAsync(false, host => host.Inputs(new(), dockingInitializing: docking =>
        {
            if (defect != "apply") return;
            docking.LayoutChanged += (_, _) =>
            {
                if (++attempted == 1) throw new InvalidOperationException("injected initial layout application failure");
            };
        }));
        await reader.PumpAsync();
        await reader.OnWindowAsync(window =>
        {
            RequireLiveInventory(window);
            Assert.Same(Content(window, "telemetry").Parent, Content(window, "commands").Parent);
            var snapshot = ObserveLayout(window.Docking.Layout);
            SaveSnapshot(reader, "fallback.json", snapshot);
            Assert.Equal(fresh, snapshot);
            Assert.Equal(original, File.ReadAllBytes(LayoutPath(reader)));
            if (defect == "apply") Assert.Equal(2, attempted);
        });

        static LayoutAnchorablePaneGroup PaneGroup(MainWindow window, string id) =>
            (LayoutAnchorablePaneGroup)Content(window, id).Parent.Parent;

        async Task<string> ObserveSixAsync(string? input)
        {
            await using var harness = new DebugStudioWindowHarness(fixture.Host);
            if (input != null) WriteInput(harness, input);
            await harness.OpenAsync(false);
            await harness.PumpAsync();
            var observed = "";
            await harness.OnWindowAsync(window => observed = ObserveLayout(window.Docking.Layout));
            return observed;
        }
    }

    [Theory]
    [InlineData("central anchorable")]
    [InlineData("multiple panes")]
    [InlineData("floating")]
    [InlineData("hidden")]
    [InlineData("auto-hide")]
    [InlineData("document")]
    [InlineData("floating document")]
    public async Task AdditionalWindowRestoresAndRoundTripsWithoutChangingOldPlacement(string arrangement)
    {
        var placement = arrangement.Contains("document", StringComparison.Ordinal)
            ? ToolWindowPlacement.Center : ToolWindowPlacement.Bottom;
        var baseline = arrangement == "central anchorable"
            ? Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_BASELINE_LAYOUT")
            : null;
        var xml = !string.IsNullOrWhiteSpace(baseline) ? File.ReadAllText(baseline) : await SaveSixAsync(window =>
        {
            switch (arrangement)
            {
                case "central anchorable": MoveTelemetryToCenter(window); break;
                case "multiple panes":
                    var telemetry = (LayoutAnchorable)Content(window, "telemetry");
                    var group = (LayoutAnchorablePaneGroup)telemetry.Parent.Parent;
                    var newPane = new LayoutAnchorablePane();
                    group.Children.Add(newPane);
                    newPane.Children.Add(telemetry);
                    break;
                case "floating":
                    Content(window, "telemetry").Float();
                    Content(window, "commands").Float();
                    break;
                case "hidden":
                    ((LayoutAnchorable)Content(window, "telemetry")).Hide();
                    ((LayoutAnchorable)Content(window, "commands")).Hide();
                    break;
                case "auto-hide":
                    ((LayoutAnchorable)Content(window, "telemetry")).ToggleAutoHide();
                    break;
                case "floating document": Content(window, "logviewer").Float(); break;
            }
        });

        // Every window below is compared with this first input. The layout that the candidate saves could
        // carry the same mistake as the window restored from it.
        var sides = AutoHideSides(xml);
        string? six = null;
        await using (var comparison = new DebugStudioWindowHarness(fixture.Host))
        {
            WriteInput(comparison, xml);
            await comparison.OpenAsync(false);
            await comparison.PumpAsync();
            await comparison.OnWindowAsync(window =>
            {
                six = ObserveLayout(window.Docking.Layout);
                SaveSnapshot(comparison, "six-reread.json", six);
                Assert.Equal(sides, AutoHideSides(window.Docking.Layout));
            });
        }

        string? seven = null;
        string saved;
        await using (var supplement = new DebugStudioWindowHarness(fixture.Host))
        {
            var original = WriteInput(supplement, xml);
            await OpenSevenAsync(supplement);
            await supplement.PumpAsync();
            await supplement.OnWindowAsync(window =>
            {
                RequireLiveInventory(window);
                var extra = Content(window, "additional");
                switch (arrangement)
                {
                    case "central anchorable":
                        Assert.IsType<LayoutDocumentPane>(Content(window, "telemetry").Parent);
                        Assert.Same(Content(window, "commands").Parent, extra.Parent);
                        break;
                    case "multiple panes": Assert.Same(Content(window, "telemetry").Parent, extra.Parent); break;
                    case "document": Assert.Same(Content(window, "logviewer").Parent, extra.Parent); break;
                    case "floating document":
                        Assert.True(Content(window, "logviewer").IsFloating);
                        Assert.Same(Assert.Single(window.Docking.Layout.RootPanel.Descendents().OfType<LayoutDocumentPane>()),
                            extra.Parent);
                        Assert.True(extra.IsSelected);
                        break;
                    default:
                        Assert.NotSame(Content(window, "telemetry").Parent, extra.Parent);
                        Assert.NotSame(Content(window, "commands").Parent, extra.Parent);
                        Assert.IsType<LayoutAnchorablePane>(extra.Parent);
                        Assert.Equal("additional", Assert.Single(((LayoutAnchorablePane)extra.Parent).Children).ContentId);
                        break;
                }

                Assert.False(extra.IsFloating);
                Assert.Same(extra, ((ILayoutContainer)extra.Parent).Children.Last());
                Assert.Equal(six, ObserveLayout(window.Docking.Layout, excludeAdditional: true));
                seven = ObserveLayout(window.Docking.Layout);
                SaveSnapshot(supplement, "seven-restored.json", seven);
                Assert.Equal(sides, AutoHideSides(window.Docking.Layout));
                Assert.Equal(original, File.ReadAllBytes(LayoutPath(supplement)));
            });
            await supplement.CloseAsync();
            await supplement.Closed.WaitAsync(Limit);
            saved = File.ReadAllText(LayoutPath(supplement));
        }

        await using var restarted = new DebugStudioWindowHarness(fixture.Host);
        WriteInput(restarted, saved);
        await OpenSevenAsync(restarted);
        await restarted.PumpAsync();
        await restarted.OnWindowAsync(window =>
        {
            RequireLiveInventory(window);
            var snapshot = ObserveLayout(window.Docking.Layout);
            SaveSnapshot(restarted, "seven-restarted.json", snapshot);
            Assert.Equal(sides, AutoHideSides(window.Docking.Layout));
            Assert.Equal(seven, snapshot);
        });

        Task OpenSevenAsync(DebugStudioWindowHarness harness) => harness.OpenAsync(false, host => host.Inputs(new(),
            registrations: all => [.. all, Additional(all, placement: placement)]));
    }

    // The comparisons above rest on the observation, so a window that returns to another pane must change it.
    [Theory]
    [InlineData("exchanged pane IDs")]
    [InlineData("auto-hidden group")]
    [InlineData("missing pane")]
    public async Task ObservationTellsWhichPaneAWindowReturnsTo(string change)
    {
        var window = change == "auto-hidden group" ? "session" : "hierarchy";
        var document = XDocument.Parse(await SaveSixAsync(shown =>
        {
            // With both windows away the left pane is empty. Otherwise Session stays in it.
            ((LayoutAnchorable)Content(shown, "hierarchy")).Hide();
            if (window == "session") ((LayoutAnchorable)Content(shown, "session")).ToggleAutoHide();
        }));
        var left = document.Descendants("LayoutAnchorablePane").First();
        var right = ById("inspector").Parent!;
        var id = (string)left.Attribute("Id")!;
        string[] remaining = window == "session" ? [] : ["session"];
        Assert.Equal((id, true, string.Join(",", remaining)), await ReadReturnPaneAsync());

        switch (change)
        {
            case "exchanged pane IDs":
                left.SetAttributeValue("Id", "other");
                right.SetAttributeValue("Id", id);
                Assert.Equal((id, true, "inspector"), await ReadReturnPaneAsync());
                break;
            case "auto-hidden group":
                right.SetAttributeValue("Id", "other");
                ById("session").Parent!.SetAttributeValue("PreviousContainerId", "other");
                Assert.Equal(("other", true, "inspector"), await ReadReturnPaneAsync());
                break;
            case "missing pane":
                // AvalonDock drops a reference to a pane that the layout does not have.
                ById("hierarchy").SetAttributeValue("PreviousContainerId", "missing");
                Assert.Null(await ReadReturnPaneAsync());
                break;
        }

        XElement ById(string contentId) =>
            document.Descendants().Single(node => (string?)node.Attribute("ContentId") == contentId);

        async Task<(string? Id, bool InLayout, string Windows)?> ReadReturnPaneAsync()
        {
            await using var reader = new DebugStudioWindowHarness(fixture.Host);
            WriteInput(reader, document.ToString());
            await reader.OpenAsync(false);
            await reader.PumpAsync();
            var snapshot = "";
            await reader.OnWindowAsync(shown => snapshot = ObserveLayout(shown.Docking.Layout));
            SaveSnapshot(reader, "return-pane.json", snapshot);
            using var observation = JsonDocument.Parse(snapshot);
            var pane = observation.RootElement.GetProperty("Windows").EnumerateArray()
                .Single(item => item.GetProperty("Id").GetString() == window).GetProperty("PreviousContainer");
            if (pane.ValueKind == JsonValueKind.Null) return null;
            return (pane.GetProperty("Id").GetString(), pane.GetProperty("InLayout").GetBoolean(),
                string.Join(",", pane.GetProperty("Windows").EnumerateArray().Select(item => item.GetString())));
        }
    }

    private async Task<string> SaveSixAsync(Action<MainWindow> arrange)
    {
        await using var source = new DebugStudioWindowHarness(fixture.Host);
        await source.OpenAsync(false);
        await source.OnWindowAsync(arrange);
        await source.PumpAsync();
        await source.CloseAsync();
        await source.Closed.WaitAsync(Limit);
        return File.ReadAllText(LayoutPath(source));
    }

    private static void MoveTelemetryToCenter(MainWindow window)
    {
        var log = (LayoutDocumentPane)Content(window, "logviewer").Parent;
        var group = (LayoutDocumentPaneGroup)log.Parent;
        var second = new LayoutDocumentPane();
        group.Children.Add(second);
        second.Children.Add(Content(window, "telemetry"));
        Content(window, "telemetry").IsActive = true;
    }

    private static void RequireLiveInventory(MainWindow window)
    {
        var inventory = ((MainWindowViewModel)window.DataContext).Shell.Inventory;
        Assert.Equal(inventory.Count, window.Docking.Layout.Descendents().OfType<LayoutContent>().Count());
        foreach (var item in inventory) Assert.Same(item.ContentViewModel, Content(window, item.Id).Content);
    }

    // The shared observation records only the type of a side, so it cannot tell left from right.
    private static SortedDictionary<string, string> AutoHideSides(string xml) => new(
        XDocument.Parse(xml).Root!.Elements()
            .Where(side => side.Name.LocalName is "LeftSide" or "RightSide" or "TopSide" or "BottomSide")
            .SelectMany(side => side.Descendants("LayoutAnchorable")
                .Select(window => ((string)window.Attribute("ContentId")!, side.Name.LocalName)))
            .ToDictionary(item => item.Item1, item => item.LocalName), StringComparer.Ordinal);

    private static SortedDictionary<string, string> AutoHideSides(LayoutRoot root) => new(
        new[]
        {
            (Side: root.LeftSide, Name: "LeftSide"), (Side: root.RightSide, Name: "RightSide"),
            (Side: root.TopSide, Name: "TopSide"), (Side: root.BottomSide, Name: "BottomSide"),
        }.SelectMany(side => side.Side.Descendents().OfType<LayoutAnchorable>()
            .Select(window => (window.ContentId, side.Name)))
        .ToDictionary(item => item.ContentId, item => item.Name), StringComparer.Ordinal);

    private static string ObserveLayout(LayoutRoot root, bool excludeAdditional = false) =>
        ShellLayoutObservation.Capture(root, excludeAdditional ? "additional" : null);

    private static void SaveSnapshot(DebugStudioWindowHarness harness, string name, string snapshot) =>
        File.WriteAllText(Path.Combine(harness.DirectoryPath, name), snapshot);

    private static string LayoutPath(DebugStudioWindowHarness harness) => Path.Combine(harness.DirectoryPath, "layout.xml");

    private static byte[] WriteInput(DebugStudioWindowHarness harness, string xml)
    {
        File.WriteAllText(LayoutPath(harness), xml);
        return File.ReadAllBytes(LayoutPath(harness));
    }
}
