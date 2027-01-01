using System.Windows;
using System;
using System.Linq;
using DebugStudio.App.Core.Composition;

namespace DebugStudio.App;

public partial class App : Application
{
    internal bool SkipAutomaticWindow { get; init; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (SkipAutomaticWindow) return;

        var compositionRoot = new AppCompositionRoot();
        var mainWindow = compositionRoot.CreateMainWindow(
            autoListen: e.Args.Contains("--listen", StringComparer.Ordinal));
        mainWindow.Show();
    }
}
