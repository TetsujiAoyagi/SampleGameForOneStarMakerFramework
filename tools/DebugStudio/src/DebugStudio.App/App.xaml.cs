using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using DebugStudio.App.Core.Composition;
using DebugStudio.App.Features.Shell;

namespace DebugStudio.App;

public partial class App : Application
{
    internal bool SkipAutomaticWindow { get; init; }
    internal string[]? StartupArguments { get; init; }
    internal AppCompositionRoot.Inputs? StartupInputs { get; init; }
    internal Action? StartupExitWaiting { get; init; }
    private AppStartup? _startup;
    private bool _exiting;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (SkipAutomaticWindow || _exiting) return;

        var normalShutdown = ShutdownMode;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var inputs = StartupInputs ?? new AppCompositionRoot.Inputs();
        try
        {
            var window = await new AppCompositionRoot().OpenAsync(
                (StartupArguments ?? e.Args).Contains("--listen", StringComparer.Ordinal), inputs,
                startup => _startup = startup, error => RecordStartupError(error, inputs.StartupErrorPath));
            if (_exiting) return;
            if (window == null) Shutdown(0);
            else ShutdownMode = normalShutdown;
        }
        catch (Exception)
        {
            if (!_exiting) Shutdown(1);
        }
        finally { _startup = null; }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _exiting = true;
        if (_startup is { } startup)
        {
            var recovery = startup.Recover();
            try { StartupExitWaiting?.Invoke(); }
            catch (Exception ex) { Trace.TraceError($"Observing startup exit failed: {ex}"); }
            recovery.GetAwaiter().GetResult();
        }
        base.OnExit(e);
    }

    private static void RecordStartupError(Exception error, string? path)
    {
        try
        {
            path ??= Path.Combine(Path.GetDirectoryName(ShellLayoutPersistenceService.CreateDefaultLayoutFilePath())!,
                "startup-error.log");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, $"{DateTimeOffset.UtcNow:O}{Environment.NewLine}{error}");
        }
        catch (Exception diagnosticError)
        {
            Trace.TraceError($"DebugStudio startup failed: {error}{Environment.NewLine}Writing startup-error.log failed: {diagnosticError}");
        }
    }
}
