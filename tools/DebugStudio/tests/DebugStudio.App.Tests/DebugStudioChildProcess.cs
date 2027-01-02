using System.Diagnostics;
using System.IO;
using System.Xml.Linq;

namespace DebugStudio.App.Tests;

internal static class DebugStudioChildProcess
{
    private const string ChildCaseVariable = "DEBUGSTUDIO_R4_SHUTDOWN_CASE";
    private const string ChildOutputVariable = "DEBUGSTUDIO_R4_SHUTDOWN_OUTPUT";

    internal static Task RunAsync(string fullName, string category, Func<string, Task> child, Action<string> verify) =>
        Environment.GetEnvironmentVariable(ChildCaseVariable) == fullName
            ? child(Environment.GetEnvironmentVariable(ChildOutputVariable)!)
            : LaunchAsync(fullName, category, verify);

    private static async Task LaunchAsync(string fullName, string category, Action<string> verify)
    {
        var evidence = Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_EVIDENCE") ??
            Path.Combine(Path.GetTempPath(), "DebugStudioR4");
        var output = Path.Combine(evidence, category, fullName + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(output);

        var launch = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in new[]
        {
            "vstest", typeof(DebugStudioChildProcess).Assembly.Location,
            $"--TestCaseFilter:FullyQualifiedName={fullName}", "--Logger:trx;LogFileName=child.trx",
            "--Logger:console;verbosity=normal", $"--ResultsDirectory:{output}",
            "--Blame:CollectHangDump;TestTimeout=45s;HangDumpType=None",
        }) launch.ArgumentList.Add(arg);

        launch.Environment[ChildCaseVariable] = fullName;
        launch.Environment[ChildOutputVariable] = output;
        launch.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        File.WriteAllLines(Path.Combine(output, "invocation.txt"),
            launch.ArgumentList.Prepend("DOTNET_CLI_UI_LANGUAGE=en").Prepend(launch.FileName));
        using var child = Process.Start(launch) ?? throw new InvalidOperationException("Unable to launch the DebugStudio child testhost.");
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
        Assert.False(watchdogExpired, $"DebugStudio child watchdog expired. See raw evidence in {output}.");

        var trxPath = Path.Combine(output, "child.trx");
        Assert.True(File.Exists(trxPath), $"DebugStudio child TRX is missing. See {output}.");
        var result = Assert.Single(XDocument.Load(trxPath).Descendants().Where(node => node.Name.LocalName == "UnitTestResult"));
        Assert.Contains(fullName.Split('.').Last(), (string?)result.Attribute("testName"));
        Assert.Equal("Passed", (string?)result.Attribute("outcome"));
        Assert.True(File.Exists(Path.Combine(output, "sta-ended.txt")));
        verify(output);
        if (child.ExitCode != 0)
        {
            var log = outputText + "\n" + errorText;
            Assert.Contains(log.Split('\n'), line => line.Contains("specified inactivity time", StringComparison.OrdinalIgnoreCase)
                && (line.Contains("45 seconds", StringComparison.OrdinalIgnoreCase) || line.Contains("00:00:45", StringComparison.Ordinal)));
            Assert.Contains("All tests finished running", log, StringComparison.Ordinal);
        }
    }
}
