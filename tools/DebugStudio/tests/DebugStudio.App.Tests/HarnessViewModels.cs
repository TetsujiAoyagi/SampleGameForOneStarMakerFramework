using DebugStudio.App.Features.Commands;
using DebugStudio.App.Features.Hierarchy;
using DebugStudio.App.Features.Inspector;
using DebugStudio.App.Features.LogViewer;
using DebugStudio.App.Features.Session;
using DebugStudio.App.Features.Shell;
using DebugStudio.App.Features.Telemetry;

namespace DebugStudio.App.Tests;

/// <summary>Typed access for tests that observe the production six through the shell inventory.</summary>
internal sealed class HarnessViewModels(MainWindowViewModel window)
{
    internal ShellLayoutViewModel Shell => window.Shell;
    internal SessionWindowViewModel Session => Get<SessionWindowViewModel>("session");
    internal LogViewerViewModel LogViewer => Get<LogViewerViewModel>("logviewer");
    internal HierarchyViewModel Hierarchy => Get<HierarchyViewModel>("hierarchy");
    internal InspectorViewModel Inspector => Get<InspectorViewModel>("inspector");
    internal TelemetryWindowViewModel Telemetry => Get<TelemetryWindowViewModel>("telemetry");
    internal CommandWindowViewModel Commands => Get<CommandWindowViewModel>("commands");

    private T Get<T>(string id) =>
        Shell.TryGetWindow(id, out var window) ? Assert.IsType<T>(window!.ContentViewModel) :
            throw new InvalidOperationException($"Missing test window: {id}");
}
