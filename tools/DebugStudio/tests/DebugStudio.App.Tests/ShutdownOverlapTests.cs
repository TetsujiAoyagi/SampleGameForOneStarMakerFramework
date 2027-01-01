using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using DebugStudio.App.Core.Models;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Features.Shell;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed partial class ShutdownOverlapTests(DebugStudioStaFixture fixture)
{
    private static readonly TimeSpan Limit = DebugStudioStaHost.Limit;

    [Theory]
    [InlineData("log")]
    [InlineData("telemetry")]
    [InlineData("before-admission")]
    [InlineData("before-admission-telemetry")]
    public async Task ManualCloseDrainsExactlyTheAcceptedLogAndTelemetry(string paused)
    {
        var beforeAdmission = paused.StartsWith("before-admission", StringComparison.Ordinal);
        var clock = new ShutdownTestClock();
        var stopping = Signal();
        var timedOut = Signal();
        var transportEnded = Signal();
        var rejected = Signal();
        var accepted = new ConcurrentQueue<string>();
        var observations = new ConcurrentQueue<string>();
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var breakpoint = new TestPause();
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            BeforeAdmission = message =>
            {
                if (beforeAdmission && Id(message) == "cutoff-rejected") breakpoint.Hold();
            },
            Accepted = message =>
            {
                if (Id(message) is not { } id) return;
                accepted.Enqueue(id);
                observations.Enqueue($"accepted {id}");
                if (id == "cutoff-accepted") breakpoint.Hold();
            },
            Rejected = message =>
            {
                if (Id(message) != "cutoff-rejected") return;
                observations.Enqueue("rejected cutoff-rejected");
                rejected.TrySetResult();
            },
            StopWaiting = () => { observations.Enqueue("transport stop wait started"); stopping.TrySetResult(); },
            StopTimedOut = () => { observations.Enqueue("transport stop wait timed out"); timedOut.TrySetResult(); },
            IoEnded = () => { observations.Enqueue("transport I/O ended"); transportEnded.TrySetResult(); },
        }, clock));
        using var unity = await window.AttachAsync(manual: true);
        await LogAsync(unity, "first-log");
        await TelemetryAsync(unity, "first-telemetry");
        if (paused == "log") await LogAsync(unity, "cutoff-accepted");
        else if (paused == "telemetry") await TelemetryAsync(unity, "cutoff-accepted");
        else if (paused == "before-admission") await LogAsync(unity, "cutoff-rejected");
        else await TelemetryAsync(unity, "cutoff-rejected");
        await breakpoint.Entered.WaitAsync(Limit);

        await window.CloseAsync();
        await window.Cutoff.Task.WaitAsync(Limit);
        await stopping.Task.WaitAsync(Limit);
        if (!beforeAdmission)
        {
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
            Assert.False(window.WritersDrained.Task.IsCompleted);
            Assert.False(window.Closed.IsCompleted);
            Assert.False(transportEnded.Task.IsCompleted);
            observations.Enqueue("writers and window still pending");
            await window.CloseAsync();
        }

        breakpoint.Release();
        if (beforeAdmission) await rejected.Task.WaitAsync(Limit);
        await transportEnded.Task.WaitAsync(Limit);
        await window.Closed.WaitAsync(Limit);
        observations.Enqueue("writers and window completed");
        File.WriteAllLines(Path.Combine(window.DirectoryPath, "admission.txt"), observations);
        Assert.True(window.WritersDrained.Task.IsCompletedSuccessfully);
        Assert.Equal(1, window.LayoutSaves);
        Assert.Equal(1, window.WriterCompletions);
        Assert.Equal(accepted.Where(id => id == "first-log" || paused == "log" && id == "cutoff-accepted"),
            window.Saved("logs", "message"));
        Assert.Equal(accepted.Where(id => id == "first-telemetry" || paused == "telemetry" && id == "cutoff-accepted"),
            window.Saved("telemetry", "name"));
        Assert.Contains("first-log", accepted);
        Assert.Contains("first-telemetry", accepted);
        if (beforeAdmission) Assert.DoesNotContain("cutoff-rejected", accepted);
        else Assert.Contains("cutoff-accepted", accepted);
    }

    [Theory]
    [InlineData("pending")]
    [InlineData("failure")]
    [InlineData("decode-command")]
    [InlineData("decode-inspect")]
    public async Task ManualCloseCompletesWithCliInFlight(string race)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        var welcomed = Signal();
        var sendCancelled = Signal();
        var rawSend = Signal();
        var sent = 0;

        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            WrapSocket = socket => new ObservedSendSocket(socket, async (type, token) =>
            {
                if (type is not (DebugSocketMessageType.DebugCommand or DebugSocketMessageType.InspectorQuery)) return;
                Interlocked.Increment(ref sent);
                rawSend.TrySetResult();
                if (race != "failure") return;
                using var registration = token.Register(() => sendCancelled.TrySetResult());
                await sendCancelled.Task.WaitAsync(Limit);
                token.ThrowIfCancellationRequested();
            }),
        }, beforeCli: race.StartsWith("decode", StringComparison.Ordinal) ? pause.Hold : null,
            beforeFailure: race == "failure" ? pause.Hold : null,
            afterPending: race == "pending" ? pause.Hold : null));
        window.Session.CapabilityWelcomeReceived += _ => welcomed.TrySetResult();
        using var unity = await window.AttachAsync(manual: true);
        await welcomed.Task.WaitAsync(Limit);
        using var cli = await window.ConnectCliAsync();
        if (race == "decode-inspect")
            await SendAsync(cli, DebugSocketMessageType.ControlReadRequest,
                new ControlReadRequestEnvelopeV1 { RequestId = "closing", Operation = "inspect", NodeId = 1 }, "closing");
        else
            await SendAsync(cli, DebugSocketMessageType.ControlCommandRequest,
                new ControlCommandRequestEnvelopeV1 { RequestId = "closing", CommandType = "ping" }, "closing");

        if (race == "failure") await rawSend.Task.WaitAsync(Limit);
        else await pause.Entered.WaitAsync(Limit);
        await window.CloseAsync();
        await window.Cutoff.Task.WaitAsync(Limit);
        await pause.Entered.WaitAsync(Limit);
        pause.Release();
        await window.CloseAsync();
        await window.Closed.WaitAsync(Limit);
        Assert.Equal(race == "failure" ? 1 : 0, sent);
        var entries = window.CommandStore.GetSnapshot().Entries;
        if (race is "failure" or "pending") Assert.Equal(CommandDispatchState.Pending, Assert.Single(entries).State);
        else Assert.Empty(entries);
        await window.OnUiAsync(vm => Assert.DoesNotContain(vm.Commands.History,
            entry => entry.State.Contains("failed", StringComparison.OrdinalIgnoreCase)));
        await AssertCliEndedAsync(cli);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ManualCloseStopsWithGuiSendInFlight(bool inspector, bool ignoresCancellation)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        var clock = new ShutdownTestClock();
        var stopWaiting = Signal();
        var cancelled = Signal();
        var timedOut = Signal();
        var rawEnded = Signal();
        var callerEnded = Signal();
        var welcomed = Signal();
        var hierarchy = Signal();
        var releases = 0;
        var target = inspector ? DebugSocketMessageType.InspectorQuery : DebugSocketMessageType.DebugCommand;

        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            StopWaiting = () => stopWaiting.TrySetResult(),
            StopTimedOut = () => timedOut.TrySetResult(),
            IoEnded = () => { Interlocked.Increment(ref releases); rawEnded.TrySetResult(); },
            WrapSocket = socket => new ObservedSendSocket(socket, async (type, token) =>
            {
                if (type != target) return;
                using var registration = token.Register(() => cancelled.TrySetResult());
                var paused = pause.HoldAsync();
                if (ignoresCancellation)
                {
                    await paused;
                    return;
                }
                // Waiting with the token itself would resume inside the cancellation callbacks and dispose
                // the registration above before it runs. Let the observation end the responsive send.
                await Task.WhenAny(paused, cancelled.Task);
                token.ThrowIfCancellationRequested();
            }),
        }, clock, sendEnded: () => callerEnded.TrySetResult()));
        window.Session.CapabilityWelcomeReceived += _ => welcomed.TrySetResult();
        window.Session.HierarchySnapshotReceived += _ => hierarchy.TrySetResult();
        using var unity = await window.AttachAsync(manual: true);
        await welcomed.Task.WaitAsync(Limit);
        if (inspector)
        {
            await SendAsync(unity, DebugSocketMessageType.HierarchySnapshot, new HierarchySnapshotEnvelopeV1
            {
                Revision = 1, Nodes = new[] { new HierarchyNodeDtoV1 { NodeId = 42, Name = "node" } },
            });
            await hierarchy.Task.WaitAsync(Limit);
        }

        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            if (inspector) vm.Hierarchy.SelectedNode = Assert.Single(vm.Hierarchy.Nodes);
            else vm.Commands.SendCommand.Execute(null);
        });
        await pause.Entered.WaitAsync(Limit);
        await window.PumpAsync();
        var inspectorStore = window.InspectorStore;
        var commandStore = window.CommandStore;
        var document = inspectorStore.GetDocument();
        var entries = commandStore.GetSnapshot().Entries.ToArray();
        if (inspector) Assert.Equal(InspectorDetailState.Pending, document!.State);
        else Assert.Equal(CommandDispatchState.Pending, Assert.Single(entries).State);
        var storeChanges = 0;
        inspectorStore.Changed += _ => Interlocked.Increment(ref storeChanges);
        commandStore.Changed += _ => Interlocked.Increment(ref storeChanges);
        var shown = Array.Empty<string>();
        await window.OnUiAsync(vm => shown = Display(vm));

        await window.CloseAsync();
        await cancelled.Task.WaitAsync(Limit);
        await callerEnded.Task.WaitAsync(Limit);
        if (ignoresCancellation)
        {
            await stopWaiting.Task.WaitAsync(Limit);
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
            await window.Closed.WaitAsync(Limit);
            Assert.False(rawEnded.Task.IsCompleted);
        }
        else
        {
            await rawEnded.Task.WaitAsync(Limit);
            await window.Closed.WaitAsync(Limit);
            Assert.False(timedOut.Task.IsCompleted);
        }
        pause.Release();
        await rawEnded.Task.WaitAsync(Limit);
        await window.PumpAsync();
        Assert.Equal(1, window.WriterCompletions);
        // The cutoff fixes the request where it was. Neither its cancellation nor its late completion is applied.
        Assert.Same(document, inspectorStore.GetDocument());
        Assert.Equal(entries, commandStore.GetSnapshot().Entries);
        Assert.Equal(0, storeChanges);
        await window.OnUiAsync(vm => Assert.Equal(shown, Display(vm)));
        Assert.Equal(1, releases);

        static string[] Display(MainWindowViewModel vm) =>
        [
            vm.Inspector.TargetTitle, vm.Inspector.Summary, vm.Inspector.StatusMessage,
            vm.Commands.LatestResult, vm.Commands.DispatchStatus, vm.Commands.TransportSummary, vm.Commands.LastRequestId,
            .. vm.Commands.History.Select(entry => $"{entry.RequestId} {entry.State} {entry.Summary}"),
        ];
    }

    [Theory]
    [InlineData("before-listen")]
    [InlineData("before-receive")]
    [InlineData("hello")]
    [InlineData("drain")]
    [InlineData("restart")]
    public async Task AutoListenClosePreventsRestartAndDrains(string race)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        var clock = new ShutdownTestClock();
        var waiting = Signal();
        var timedOut = Signal();
        var helloCount = 0;
        var listens = 0;
        var listenAttempts = 0;
        await window.OpenAsync(true, host => host.Inputs(new()
        {
            Listening = () => { Interlocked.Increment(ref listens); host.Listening.TrySetResult(); },
            BeforeListen = () => race == "before-listen" ||
                race == "restart" && Interlocked.Increment(ref listenAttempts) == 2
                    ? pause.HoldAsync() : Task.CompletedTask,
            BeforeReceiveLoop = race == "before-receive" ? pause.HoldAsync : null,
            WrapSocket = socket => new ObservedSendSocket(socket, (type, _) =>
            {
                if (type != DebugSocketMessageType.CapabilityHello) return Task.CompletedTask;
                Interlocked.Increment(ref helloCount);
                return race == "hello" ? pause.HoldAsync() : Task.CompletedTask;
            }),
            Accepted = message => { if (race == "drain" && Id(message) == "auto-drain") pause.Hold(); },
            StopWaiting = () => waiting.TrySetResult(),
            StopTimedOut = () => timedOut.TrySetResult(),
        }, clock));
        using var unity = race == "before-listen" ? null : await window.AttachAsync(manual: false,
            sessionId: race is "drain" or "restart" ? "auto" : null);
        if (race == "restart")
            await unity!.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "restart", CancellationToken.None);
        if (race == "drain")
        {
            await LogAsync(unity!, "first-log");
            await TelemetryAsync(unity!, "auto-drain");
        }
        await pause.Entered.WaitAsync(Limit);
        await window.CloseAsync();
        await window.Cutoff.Task.WaitAsync(Limit);
        if (race is "hello" or "drain")
        {
            await waiting.Task.WaitAsync(Limit);
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
        }
        if (race == "drain")
        {
            Assert.False(window.Closed.IsCompleted);
            Assert.False(window.WritersDrained.Task.IsCompleted);
            pause.Release();
        }

        await window.Closed.WaitAsync(Limit);
        Assert.Equal(race == "before-listen" ? 0 : 1, listens);
        Assert.Equal(race is "hello" or "drain" or "restart" ? 1 : 0, helloCount);
        pause.Release();
        if (race == "drain")
        {
            Assert.Equal(new[] { "first-log" }, window.Saved("logs", "message"));
            Assert.Equal(new[] { "auto-drain" }, window.Saved("telemetry", "name"));
        }
    }

    [Fact]
    public async Task LayoutSaveFailureDoesNotSkipCleanup()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        await window.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            beforeSave: () => throw new IOException("injected layout serializer failure")));
        using var unity = await window.AttachAsync(manual: true);
        await LogAsync(unity, "layout-failure");
        await ObserveLogAsync(window, unity, "after-layout-failure");
        await window.CloseAsync();
        await window.Closed.WaitAsync(Limit);
        Assert.Equal(1, window.LayoutSaves);
        Assert.Equal(1, window.WriterCompletions);
        Assert.Equal(new[] { "layout-failure", "after-layout-failure" }, window.Saved("logs", "message"));
        await window.OnUiAsync(vm => Assert.False(vm.Commands.SendCommand.CanExecute(null)));
    }

    [Fact]
    public async Task PersistenceFailureIsReportedAndRemainingCleanupRuns()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        var diagnostic = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await window.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            onError: error => diagnostic.TrySetResult(error)));
        var logs = Path.Combine(window.DirectoryPath, "logs");
        Directory.Delete(logs);
        File.WriteAllText(logs, "Block the writer from creating a log file in this directory.");
        using var unity = await window.AttachAsync(manual: true);
        await LogAsync(unity, "cannot-be-written");
        Assert.NotEmpty(await diagnostic.Task.WaitAsync(Limit));
        await TelemetryAsync(unity, "telemetry-still-saved");
        await ObserveLogAsync(window, unity, "still-receiving");
        await window.CloseAsync();
        await window.Closed.WaitAsync(Limit);
        Assert.Equal(1, window.WriterCompletions);
        Assert.Equal(new[] { "telemetry-still-saved" }, window.Saved("telemetry", "name"));
    }

    private static async Task ObserveLogAsync(DebugStudioWindowHarness window, WebSocket unity, string id)
    {
        var received = Signal();
        void OnLog(DebugStudio.App.Core.Models.LogRecord log) { if (log.Summary.Contains(id)) received.TrySetResult(); }
        window.Session.LogReceived += OnLog;
        try
        {
            await LogAsync(unity, id);
            await received.Task.WaitAsync(Limit);
        }
        finally { window.Session.LogReceived -= OnLog; }
    }

    private static async Task AssertCliEndedAsync(WebSocket cli)
    {
        using var timeout = new CancellationTokenSource(Limit);
        try
        {
            var buffer = new ArraySegment<byte>(new byte[8192]);
            while (cli.State == WebSocketState.Open)
            {
                var result = await cli.ReceiveAsync(buffer, timeout.Token);
                if (result.MessageType == WebSocketMessageType.Close) return;
            }
        }
        catch (WebSocketException) { }
    }
}
