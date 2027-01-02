using System.IO;
using System.Xml.Linq;
using AvalonDock.Layout;
using DebugStudio.App.Features.Shell;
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
        await reader.OpenAsync(false);
        await reader.PumpAsync();
        await reader.OnWindowAsync(window =>
        {
            RequireLiveInventory(window);
            var snapshot = ObserveLayout(window.Docking.Layout);
            SaveSnapshot(reader, "candidate-six.json", snapshot);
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
        // Corrupt a real non-default layout so partial reuse is observable.
        var xml = await SaveSixAsync(MoveTelemetryToCenter);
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
        await using var reader = new DebugStudioWindowHarness(fixture.Host);
        var original = WriteInput(reader, defect == "malformed" ? "<LayoutRoot" : document.ToString());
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
            Assert.Equal(original, File.ReadAllBytes(LayoutPath(reader)));
            if (defect == "apply") Assert.Equal(2, attempted);
        });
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
            Assert.Equal(seven, snapshot);
        });

        Task OpenSevenAsync(DebugStudioWindowHarness harness) => harness.OpenAsync(false, host => host.Inputs(new(),
            registrations: all => [.. all, Additional(all, placement: placement)]));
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
