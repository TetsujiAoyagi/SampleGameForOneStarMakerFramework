using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Xml.Linq;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

public sealed partial class ShutdownOverlapTests
{
    private const string ChildCaseVariable = "DEBUGSTUDIO_R4_SHUTDOWN_CASE";
    private const string ChildOutputVariable = "DEBUGSTUDIO_R4_SHUTDOWN_OUTPUT";

    [Fact]
    public Task ApplicationShutdownDrainsManualWindow() =>
        RunApplicationShutdownAsync(nameof(ApplicationShutdownDrainsManualWindow), autoListen: false);

    [Fact]
    public Task ApplicationShutdownDrainsAutoListenWindow() =>
        RunApplicationShutdownAsync(nameof(ApplicationShutdownDrainsAutoListenWindow), autoListen: true);

    private static Task RunApplicationShutdownAsync(string test, bool autoListen)
    {
        var fullName = typeof(ShutdownOverlapTests).FullName + "." + test;
        return Environment.GetEnvironmentVariable(ChildCaseVariable) == fullName
            ? RunChildCaseAsync(autoListen, Environment.GetEnvironmentVariable(ChildOutputVariable)!)
            : RunChildProcessAsync(fullName);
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

    private static async Task RunChildProcessAsync(string fullName)
    {
        var evidence = Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_EVIDENCE") ??
            Path.Combine(Path.GetTempPath(), "DebugStudioR4");
        var output = Path.Combine(evidence, "forced-shutdown", fullName + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(output);

        var launch = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in new[]
        {
            "vstest", typeof(ShutdownOverlapTests).Assembly.Location,
            $"--TestCaseFilter:FullyQualifiedName={fullName}", "--Logger:trx;LogFileName=child.trx",
            "--Logger:console;verbosity=normal", $"--ResultsDirectory:{output}",
            "--Blame:CollectHangDump;TestTimeout=45s;HangDumpType=None",
        }) launch.ArgumentList.Add(arg);

        launch.Environment[ChildCaseVariable] = fullName;
        launch.Environment[ChildOutputVariable] = output;
        launch.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        File.WriteAllLines(Path.Combine(output, "invocation.txt"),
            launch.ArgumentList.Prepend("DOTNET_CLI_UI_LANGUAGE=en").Prepend(launch.FileName));
        using var child = Process.Start(launch) ?? throw new InvalidOperationException("Unable to launch the AC6 child testhost.");
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(100));
        var watchdogExpired = false;
        try { await child.WaitForExitAsync(watchdog.Token); }
        catch (OperationCanceledException) when (watchdog.IsCancellationRequested)
        {
            watchdogExpired = true;
            if (!child.HasExited) child.Kill(entireProcessTree: true);
            await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }

        var outputText = await stdout;
        var errorText = await stderr;
        File.WriteAllText(Path.Combine(output, "stdout.txt"), outputText);
        File.WriteAllText(Path.Combine(output, "stderr.txt"), errorText);
        File.WriteAllText(Path.Combine(output, "exit.txt"), $"{child.ExitCode}; watchdogExpired={watchdogExpired}");
        var timeoutPath = Path.Combine(output, "close-timeout.txt");
        Assert.False(File.Exists(timeoutPath), File.Exists(timeoutPath) ? File.ReadAllText(timeoutPath) : "");
        Assert.False(watchdogExpired, $"AC6 child watchdog expired. See raw evidence in {output}.");

        var trxPath = Path.Combine(output, "child.trx");
        Assert.True(File.Exists(trxPath), $"AC6 child TRX is missing. See {output}.");
        var result = Assert.Single(XDocument.Load(trxPath).Descendants().Where(node => node.Name.LocalName == "UnitTestResult"));
        Assert.Contains(fullName.Split('.').Last(), (string?)result.Attribute("testName"));
        Assert.Equal("Passed", (string?)result.Attribute("outcome"));
        Assert.True(File.Exists(Path.Combine(output, "sta-ended.txt")));
        var accepted = File.ReadAllLines(Path.Combine(output, "admission.txt"));
        Assert.Equal(new[] { "log forced-log", "telemetry forced-telemetry" }, accepted);
        AssertSavedExactly(output, accepted);
        if (child.ExitCode != 0)
        {
            var log = outputText + "\n" + errorText;
            Assert.Contains(log.Split('\n'), line => line.Contains("specified inactivity time", StringComparison.OrdinalIgnoreCase)
                && (line.Contains("45 seconds", StringComparison.OrdinalIgnoreCase) || line.Contains("00:00:45", StringComparison.Ordinal)));
            Assert.Contains("All tests finished running", log, StringComparison.Ordinal);
        }
    }
}
