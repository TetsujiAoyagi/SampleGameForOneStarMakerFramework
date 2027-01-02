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

    private static Task RunAsync(string method, bool externalShutdown, bool closeDuringShow) =>
        DebugStudioChildProcess.RunAsync(typeof(AppStartupFailureTests).FullName + "." + method, "startup-recovery",
            output => RunChildAsync(output, externalShutdown, closeDuringShow),
            output => VerifyOutput(output, externalShutdown, closeDuringShow));

    private static async Task RunChildAsync(string output, bool externalShutdown, bool closeDuringShow)
    {
        var inputs = new TaskCompletionSource<AppCompositionRoot.Inputs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var exitWaiting = Signal();
        var readyToShow = Signal();
        var admitted = Signal();
        using var showGate = new TestPause();
        var showReturned = false;
        var sta = new DebugStudioStaHost(true, () => new App
        {
            SkipAutomaticWindow = false,
            StartupArguments = ["--listen"],
            StartupInputs = inputs.Task.GetAwaiter().GetResult(),
            StartupExitWaiting = () =>
            {
                File.WriteAllText(Path.Combine(output, "on-exit.txt"), "OnExit joined startup recovery.");
                exitWaiting.TrySetResult();
            },
        });
        await using var harness = new DebugStudioWindowHarness(sta, output) { HoldReleases = true };
        File.WriteAllBytes(Path.Combine(output, "layout.xml"), OriginalLayout);

        inputs.SetResult(harness.Inputs(new()
        {
            Listening = () => harness.Listening.TrySetResult(),
            Accepted = payload =>
            {
                if (Id(payload) != Accepted) return;
                File.WriteAllText(Path.Combine(output, "admission.txt"), "log " + Accepted);
                admitted.TrySetResult();
            },
        }, beforeShow: async _ =>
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
            await harness.SessionReleaseStarted.WaitAsync(Limit);
            await harness.CommunicationStoppedAsync();
            Assert.True(harness.Cutoff.Task.IsCompleted);
            Assert.True(harness.WritersDrained.Task.IsCompleted);
            Assert.Equal(closeDuringShow, showReturned);
            Assert.False(sta.Ended);

            if (externalShutdown)
            {
                await harness.ShutdownApplicationAsync();
                await exitWaiting.Task.WaitAsync(Limit);
                Assert.False(sta.Ended);
            }
            else
            {
                await sta.QueueAsync(_ =>
                    File.WriteAllText(Path.Combine(output, "dispatcher-during-recovery.txt"), "Dispatcher ran while recovery was held."));
                Assert.False(sta.Ended);
            }
        }
        finally
        {
            showGate.Release();
            harness.ReleaseHeldCleanup();
        }

        await sta.JoinAsync();
        Assert.Equal(1, harness.SessionReleases);
        Assert.Equal(1, harness.SharedReleases);
        Assert.Equal(1, harness.WriterCompletions);
        Assert.Equal(0, harness.LayoutSaves);
        File.WriteAllText(Path.Combine(output, "application-exit.txt"),
            $"Run={sta.ExitCodes.Run}; Environment={sta.ExitCodes.Environment}; ShowReturned={showReturned}");
        File.WriteAllText(Path.Combine(output, "sta-ended.txt"), "Application.Run returned and the startup STA joined.");
        VerifyOutput(output, externalShutdown, closeDuringShow);
    }

    private static void VerifyOutput(string output, bool externalShutdown, bool closeDuringShow)
    {
        Assert.Equal(OriginalLayout, File.ReadAllBytes(Path.Combine(output, "layout.xml")));
        Assert.Equal("log " + Accepted, File.ReadAllText(Path.Combine(output, "admission.txt")));
        AssertSavedExactly(output, ["log " + Accepted]);
        var diagnostic = Path.Combine(output, "startup-error.log");
        if (closeDuringShow) Assert.False(File.Exists(diagnostic));
        else Assert.Contains(Failure, File.ReadAllText(diagnostic), StringComparison.Ordinal);
        var expectedExit = closeDuringShow || externalShutdown ? 0 : 1;
        Assert.Equal($"Run={expectedExit}; Environment={expectedExit}; ShowReturned={closeDuringShow}",
            File.ReadAllText(Path.Combine(output, "application-exit.txt")));
        Assert.True(File.Exists(Path.Combine(output, externalShutdown
            ? "on-exit.txt" : "dispatcher-during-recovery.txt")));
    }
}
