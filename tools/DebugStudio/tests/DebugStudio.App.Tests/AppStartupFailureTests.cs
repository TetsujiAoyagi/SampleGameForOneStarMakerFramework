using System.IO;
using System.Net.WebSockets;
using DebugStudio.App.Core.Composition;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;
using static DebugStudio.App.Tests.DebugStudioStaHost;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed class AppStartupFailureTests
{
    private const string Failure = "injected first Show failure";
    private const string Accepted = "accepted-before-first-show";
    private static readonly byte[] OriginalLayout = "<LayoutRoot />"u8.ToArray();

    [Fact]
    public Task InitialShowFailureDrainsAndExits() =>
        RunAsync(nameof(InitialShowFailureDrainsAndExits), externalShutdown: false, closeDuringShow: false);

    [Fact]
    public Task ApplicationShutdownDuringStartupRecoveryDrains() =>
        RunAsync(nameof(ApplicationShutdownDuringStartupRecoveryDrains), externalShutdown: true, closeDuringShow: false);

    [Fact]
    public Task CloseDuringInitialShowCancelsStartupWithoutSaving() =>
        RunAsync(nameof(CloseDuringInitialShowCancelsStartupWithoutSaving), externalShutdown: false, closeDuringShow: true);

    [Fact]
    public Task FailingDiagnosticsDoNotStopStartupRecovery() =>
        RunAsync(nameof(FailingDiagnosticsDoNotStopStartupRecovery), externalShutdown: false, closeDuringShow: false, diagnosticsFail: true);

    private static Task RunAsync(string method, bool externalShutdown, bool closeDuringShow, bool diagnosticsFail = false) =>
        DebugStudioChildProcess.RunAsync(typeof(AppStartupFailureTests).FullName + "." + method, "startup-recovery",
            output => RunChildAsync(output, externalShutdown, closeDuringShow, diagnosticsFail),
            output => VerifyOutput(output, externalShutdown, closeDuringShow, diagnosticsFail));

    private static async Task RunChildAsync(string output, bool externalShutdown, bool closeDuringShow, bool diagnosticsFail)
    {
        var inputs = new TaskCompletionSource<AppCompositionRoot.Inputs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var onExitWaiting = Signal();
        var readyToShow = Signal();
        var admitted = Signal();
        using var showGate = new TestPause();
        // Only for the external shutdown: the log is accepted, but not yet handed to its writer.
        using var delivery = new TestPause();
        var showReturned = false;
        var sta = new DebugStudioStaHost(true, () => new App
        {
            SkipAutomaticWindow = false,
            StartupArguments = ["--listen"],
            StartupInputs = inputs.Task.GetAwaiter().GetResult(),
            StartupExitWaiting = () => OnExitWaitContext.Install(() => onExitWaiting.TrySetResult()),
        });
        await using var harness = new DebugStudioWindowHarness(sta, output) { HoldReleases = true };
        File.WriteAllBytes(Path.Combine(output, "layout.xml"), OriginalLayout);
        // A directory in place of the file makes the startup log fail, and the trace it falls back to fails as well.
        if (diagnosticsFail) Directory.CreateDirectory(Path.Combine(output, "startup-error.log"));
        using var diagnostics = diagnosticsFail ? new FailingTraceListener() : null;
        // The STA itself records what had ended when Run returned. Another thread could look too late.
        sta.RunReturned = () => File.WriteAllText(Path.Combine(output, "run-returned.txt"),
            RunReturned(harness.WritersDrained.Task.IsCompleted, harness.WriterLoops.Count(loop => loop.IsCompleted),
                harness.ReleasesEnded, harness.Saved("logs", "message")));

        inputs.SetResult(harness.Inputs(new()
        {
            Listening = () => harness.Listening.TrySetResult(),
            Accepted = payload =>
            {
                if (Id(payload) != Accepted) return;
                File.WriteAllText(Path.Combine(output, "admission.txt"), "log " + Accepted);
                admitted.TrySetResult();
                if (externalShutdown) delivery.Hold();
            },
        }, new ShutdownTestClock(), beforeShow: async _ =>
        {
            readyToShow.TrySetResult();
            await showGate.HoldAsync();
        }, windowConstructed: window => window.SourceInitialized += (_, _) =>
        {
            // Window.Close is re-entrant here, before the startup owner transfers ownership.
            if (closeDuringShow) window.Close();
            else throw new InvalidOperationException(Failure);
        }, showReturned: () => showReturned = true));

        try
        {
            await readyToShow.Task.WaitAsync(Limit);
            using var cli = await harness.ConnectServedCliAsync();
            using var unity = await harness.AttachAsync(manual: false);
            await LogAsync(unity, Accepted);
            await admitted.Task.WaitAsync(Limit);

            showGate.Release();
            if (externalShutdown)
            {
                await harness.Cutoff.Task.WaitAsync(Limit);
                await harness.ShutdownApplicationAsync();
                await Task.WhenAny(onExitWaiting.Task, sta.Ending).WaitAsync(Limit);
                Assert.True(onExitWaiting.Task.IsCompleted, "The application exited without waiting for startup recovery.");
                // OnExit blocks the STA while the accepted log is still unwritten.
                Assert.False(sta.Ended);
                Assert.False(harness.WritersDrained.Task.IsCompleted);
                Assert.Empty(harness.Saved("logs", "message"));
                File.WriteAllText(Path.Combine(output, "on-exit.txt"), "OnExit waited while the accepted log was unwritten.");
                delivery.Release();
            }
            await harness.SessionReleaseStarted.WaitAsync(Limit);
            await harness.CommunicationStoppedAsync();
            Assert.True(harness.Cutoff.Task.IsCompleted);
            Assert.True(harness.WritersDrained.Task.IsCompleted);
            Assert.Equal(closeDuringShow, showReturned);
            Assert.False(sta.Ended);

            if (!externalShutdown)
            {
                await sta.QueueAsync(_ =>
                    File.WriteAllText(Path.Combine(output, "dispatcher-during-recovery.txt"), "Dispatcher ran while recovery was held."));
                Assert.False(sta.Ended);
            }
            await harness.AssertRecoveryWaitsForReleasesAsync();
            Assert.False(sta.Ended);
        }
        finally
        {
            showGate.Release();
            delivery.Release();
            harness.ReleaseHeldCleanup();
        }

        await sta.JoinAsync();
        Assert.Equal(1, harness.SessionReleases);
        Assert.Equal(1, harness.SharedReleases);
        Assert.Equal(1, harness.WriterCompletions);
        Assert.Equal(0, harness.LayoutSaves);
        if (diagnostics != null) Assert.True(diagnostics.Attempts > 0, "The startup failure never reached the diagnostics.");
        File.WriteAllText(Path.Combine(output, "application-exit.txt"),
            $"Run={sta.ExitCodes.Run}; Environment={sta.ExitCodes.Environment}; ShowReturned={showReturned}");
        File.WriteAllText(Path.Combine(output, "sta-ended.txt"), "Application.Run returned and the startup STA joined.");
        VerifyOutput(output, externalShutdown, closeDuringShow, diagnosticsFail);
    }

    private static void VerifyOutput(string output, bool externalShutdown, bool closeDuringShow, bool diagnosticsFail)
    {
        Assert.Equal(OriginalLayout, File.ReadAllBytes(Path.Combine(output, "layout.xml")));
        Assert.Equal("log " + Accepted, File.ReadAllText(Path.Combine(output, "admission.txt")));
        AssertSavedExactly(output, ["log " + Accepted]);
        Assert.Equal(RunReturned(writersDrained: true, endedWriters: 2, releasesEnded: true, [Accepted]),
            File.ReadAllText(Path.Combine(output, "run-returned.txt")));
        var diagnostic = Path.Combine(output, "startup-error.log");
        if (closeDuringShow || diagnosticsFail) Assert.False(File.Exists(diagnostic));
        else Assert.Contains(Failure, File.ReadAllText(diagnostic), StringComparison.Ordinal);
        var expectedExit = closeDuringShow || externalShutdown ? 0 : 1;
        Assert.Equal($"Run={expectedExit}; Environment={expectedExit}; ShowReturned={closeDuringShow}",
            File.ReadAllText(Path.Combine(output, "application-exit.txt")));
        Assert.True(File.Exists(Path.Combine(output, externalShutdown
            ? "on-exit.txt" : "dispatcher-during-recovery.txt")));
    }

    private static string RunReturned(bool writersDrained, int endedWriters, bool releasesEnded, string[] savedLogs) =>
        $"WritersDrained={writersDrained}; EndedWriters={endedWriters}; ReleasesEnded={releasesEnded}; Logs={string.Join(", ", savedLogs)}";
}
