using System.Collections.Concurrent;
using System.IO;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

public sealed partial class ShutdownOverlapTests
{
    [Fact]
    public Task ApplicationShutdownDrainsManualWindow() =>
        RunApplicationShutdownAsync(nameof(ApplicationShutdownDrainsManualWindow), autoListen: false);

    [Fact]
    public Task ApplicationShutdownDrainsAutoListenWindow() =>
        RunApplicationShutdownAsync(nameof(ApplicationShutdownDrainsAutoListenWindow), autoListen: true);

    private static Task RunApplicationShutdownAsync(string test, bool autoListen)
    {
        var fullName = typeof(ShutdownOverlapTests).FullName + "." + test;
        return DebugStudioChildProcess.RunAsync(fullName, "forced-shutdown",
            output => RunChildCaseAsync(autoListen, output),
            output =>
            {
                var accepted = File.ReadAllLines(Path.Combine(output, "admission.txt"));
                Assert.Equal(new[] { "log forced-log", "telemetry forced-telemetry" }, accepted);
                AssertSavedExactly(output, accepted);
            });
    }

    private static async Task RunChildCaseAsync(bool autoListen, string output)
    {
        var dispatcher = new DebugStudioStaHost(ownsApplicationLoop: true);
        await using var window = new DebugStudioWindowHarness(dispatcher, output);
        using var pause = new TestPause();
        window.HoldReleases = true;
        var clock = new ShutdownTestClock();
        var stopWaiting = Signal();
        var timedOut = Signal();
        var accepted = new ConcurrentQueue<string>();

        await window.OpenAsync(autoListen, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            Accepted = message =>
            {
                if (DebugStudioWindowHarness.Record(message) is not { } record) return;
                // Written at the receive boundary, apart from the save queue, and before this record can be enqueued.
                accepted.Enqueue(record);
                File.AppendAllLines(Path.Combine(output, "admission.txt"), [record]);
                if (Id(message) == "forced-telemetry") pause.Hold();
            },
            StopWaiting = () => stopWaiting.TrySetResult(),
            StopTimedOut = () => timedOut.TrySetResult(),
        }, clock));
        using var unity = await window.AttachAsync(manual: !autoListen);
        using var cli = await window.ConnectServedCliAsync();
        await LogAsync(unity, "forced-log");
        await TelemetryAsync(unity, "forced-telemetry");
        await pause.Entered.WaitAsync(Limit);

        var progress = "delivery accepted";
        using var closeDeadline = new CancellationTokenSource(Limit);
        try
        {
            await window.ShutdownApplicationAsync().WaitAsync(closeDeadline.Token);
            await window.Cutoff.Task.WaitAsync(closeDeadline.Token);
            progress = "admission closed";
            await window.EnteredClosed.Task.WaitAsync(closeDeadline.Token);
            progress = "OnClosed entered";
            await stopWaiting.Task.WaitAsync(closeDeadline.Token);
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(closeDeadline.Token);
            await AssertConnectionEndedAsync(cli);
            await window.CommunicationStoppedAsync();
            progress = "communication stopped at its limit";
            // Only the accepted record is left to wait for. Its save subscription must still be there.
            Assert.Equal(new[] { "log", "telemetry" }, window.SaveSubscriptions());
            Assert.False(window.WritersDrained.Task.IsCompleted);
            Assert.False(window.Closed.IsCompleted);
            Assert.Equal(new[] { "log forced-log", "telemetry forced-telemetry" }, accepted);
            Assert.DoesNotContain("forced-telemetry", window.Saved("telemetry", "name"));
            pause.Release();
            await window.AssertWaitsForReleasesAsync(() => CommunicationEndedAsync(window, cli, unity))
                .WaitAsync(closeDeadline.Token);
            await window.Closed.WaitAsync(closeDeadline.Token);
            progress = "window closed";
            await dispatcher.JoinAsync().WaitAsync(closeDeadline.Token);
        }
        catch (OperationCanceledException) when (closeDeadline.IsCancellationRequested)
        {
            Record("close-timeout.txt", $"AC6 Close timed out after {progress}.");
            throw;
        }
        finally { pause.Release(); }

        Assert.Equal(1, window.LayoutSaves);
        Assert.Equal(1, window.WriterCompletions);
        Assert.True(window.WritersEndedBeforeClosed);
        AssertSavedExactly(output, accepted);
        Assert.Equal(new[] { "forced-log" }, window.Saved("logs", "message"));
        Assert.Equal(new[] { "forced-telemetry" }, window.Saved("telemetry", "name"));
        Record("sta-ended.txt", "AC6 Application.Run returned and STA joined.");

        void Record(string name, string text)
        {
            File.WriteAllText(Path.Combine(output, name), text);
            Console.WriteLine(text);
            Console.Out.Flush();
        }
    }

}
