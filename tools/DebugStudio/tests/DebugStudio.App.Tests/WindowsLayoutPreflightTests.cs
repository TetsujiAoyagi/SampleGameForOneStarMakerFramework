#nullable enable

using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using AvalonDock;
using AvalonDock.Layout;
using Xunit.Abstractions;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed class WindowsLayoutPreflightTests(DebugStudioStaFixture fixture, ITestOutputHelper output)
{
    [Fact]
    public async Task BaseLayoutRoundTripsThroughSeparateWindows()
    {
        var deadline = TimeSpan.FromSeconds(30);
        byte[] original;
        XDocument saved;
        await using (var initial = new DebugStudioWindowHarness(fixture.Host))
        {
            await initial.OpenAsync(autoListen: false);
            await initial.OnWindowAsync(window =>
            {
                var manager = Assert.IsType<DockingManager>(window.FindName("DockingManagerRoot"));
                var content = manager.Layout.Descendents().OfType<LayoutContent>().ToArray();
                var log = Assert.Single(content, item => item.ContentId == "logviewer");
                var telemetry = Assert.IsType<LayoutAnchorable>(Assert.Single(content, item => item.ContentId == "telemetry"));
                var documentPane = Assert.IsType<LayoutDocumentPane>(log.Parent);
                var originalPane = Assert.IsType<LayoutAnchorablePane>(telemetry.Parent);
                originalPane.Children.Remove(telemetry);
                documentPane.Children.Add(telemetry);
                telemetry.IsSelected = true;
            });
            await initial.CloseAsync();
            await initial.Closed.WaitAsync(deadline);
            Assert.Equal(1, initial.LayoutSaves);
            var file = Path.Combine(initial.DirectoryPath, "layout.xml");
            original = await File.ReadAllBytesAsync(file);
            saved = XDocument.Parse(await File.ReadAllTextAsync(file, Encoding.UTF8));
        }

        var savedTelemetry = Assert.Single(saved.Descendants(), element => (string?)element.Attribute("ContentId") == "telemetry");
        Assert.Equal("LayoutDocumentPane", savedTelemetry.Parent?.Name.LocalName);

        await using var reopened = new DebugStudioWindowHarness(fixture.Host);
        var copy = Path.Combine(reopened.DirectoryPath, "layout.xml");
        await File.WriteAllBytesAsync(copy, original);
        await reopened.OpenAsync(autoListen: false);
        await reopened.PumpAsync();
        await reopened.OnWindowAsync(window =>
        {
            var manager = Assert.IsType<DockingManager>(window.FindName("DockingManagerRoot"));
            var content = manager.Layout.Descendents().OfType<LayoutContent>().ToArray();
            Assert.Equal(6, content.Length);
            var restored = Assert.Single(content, item => item.ContentId == "telemetry");
            var pane = Assert.IsType<LayoutDocumentPane>(restored.Parent);
            Assert.Contains(pane.Children, item => item.ContentId == "logviewer");
            foreach (var item in content)
            {
                Assert.True(reopened.ViewModel.Shell.TryGetWindow(item.ContentId, out var descriptor));
                Assert.Same(descriptor!.ContentViewModel, item.Content);
            }
        });
        Assert.Equal(original, await File.ReadAllBytesAsync(copy));
        await reopened.CloseAsync();
        await reopened.Closed.WaitAsync(deadline);
        Assert.Equal(1, reopened.LayoutSaves);
        output.WriteLine($"WPF baseline: six live VMs rebound; telemetry reloaded beside logviewer; XML bytes={original.Length}; sha256={Convert.ToHexString(SHA256.HashData(original))}");
    }
}
