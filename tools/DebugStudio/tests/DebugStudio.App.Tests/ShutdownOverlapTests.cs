using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Reflection;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.Core.Models;
using DebugStudio.App.Core.Services;
using DebugStudio.Wpf.Shell;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed partial class ShutdownOverlapTests(DebugStudioStaFixture fixture)
{
    private static readonly TimeSpan Limit = DebugStudioStaHost.Limit;

    [Fact]
    public async Task RepeatedCloseReleasesEveryRegistrationOnce()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host) { HoldReleases = true };
        var released = new ConcurrentDictionary<string, int>();
        var cutoff = 0;
        window.OnCutoff = () => cutoff++;
        await window.OpenAsync(false, host => host.Inputs(new(), registrations: all =>
            all.Append(ToolWindowRegistrationTests.Additional(all)).Select(registration =>
                ToolWindowRegistrationTests.Observe(registration,
                    () => released.AddOrUpdate(registration.Definition.Id, 1, (_, count) => count + 1))).ToArray()));
        await window.CloseAsync();
        await window.CloseAsync();
        await window.SessionReleaseStarted.WaitAsync(Limit);
        Assert.Equal(7, released.Count);
        Assert.All(released.Values, count => Assert.Equal(1, count));
        Assert.False(window.Closed.IsCompleted);
        window.ReleaseHeldCleanup();
        await window.Closed.WaitAsync(Limit);
        Assert.Equal(1, cutoff);
        Assert.Equal(1, window.LayoutSaves);
        Assert.Equal(1, window.WriterCompletions);
        Assert.Equal(1, window.SessionReleases);
        Assert.Equal(1, window.SharedReleases);
        window.AssertReleasedBeforeClosed();
    }

    [Theory]
    [InlineData("log")]
    [InlineData("telemetry")]
    [InlineData("before-admission")]
    [InlineData("before-admission-telemetry")]
    public Task ManualCloseDrainsExactlyTheAcceptedLogAndTelemetry(string paused) =>
        AssertCloseDrainsExactlyTheAcceptedAsync(paused, autoListen: false);

    /// <summary>
    /// The shared AC5 conditions. One record of the kind under test is held at the receive boundary, either accepted
    /// and not yet enqueued, or decoded and not yet admitted. The accepted list never touches the save queue.
    /// </summary>
    private async Task AssertCloseDrainsExactlyTheAcceptedAsync(string paused, bool autoListen)
    {
        var beforeAdmission = paused.StartsWith("before-admission", StringComparison.Ordinal);
        var kind = paused.EndsWith("telemetry", StringComparison.Ordinal) ? "telemetry" : "log";
        var clock = new ShutdownTestClock();
        var stopping = Signal();
        var timedOut = Signal();
        var transportEnded = Signal();
        var decided = Signal();
        var accepted = new ConcurrentQueue<string>();
        var refused = new ConcurrentQueue<string>();
        var observations = new ConcurrentQueue<string>();
        var listens = 0;
        var hellos = 0;
        Task? delivery = null;
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var breakpoint = new TestPause();
        using var lastSave = new TestPause();
        window.HoldReleases = true;
        var saves = 0;
        await window.OpenAsync(autoListen, host => host.Inputs(new()
        {
            Listening = () => { Interlocked.Increment(ref listens); host.Listening.TrySetResult(); },
            WrapSocket = socket => new ObservedSendSocket(socket, (type, _) =>
            {
                if (type == DebugSocketMessageType.CapabilityHello) Interlocked.Increment(ref hellos);
                return Task.CompletedTask;
            }),
            BeforeAdmission = message =>
            {
                if (beforeAdmission && Id(message) == "cutoff-rejected") breakpoint.Hold();
            },
            Accepted = message =>
            {
                if (Record(message) is not { } record) return;
                accepted.Enqueue(record);
                observations.Enqueue($"accepted {record}");
                if (Id(message) == "cutoff-accepted") breakpoint.Hold();
                if (Id(message) == "cutoff-rejected") decided.TrySetResult();
            },
            Rejected = message =>
            {
                if (Record(message) is not { } record) return;
                refused.Enqueue(record);
                observations.Enqueue($"rejected {record}");
                if (Id(message) == "cutoff-rejected") decided.TrySetResult();
            },
            StopWaiting = () => { observations.Enqueue("transport stop wait started"); stopping.TrySetResult(); },
            StopTimedOut = () => { observations.Enqueue("transport stop wait timed out"); timedOut.TrySetResult(); },
            IoEnded = () => { observations.Enqueue("transport I/O ended"); transportEnded.TrySetResult(); },
        }, clock));
        observations.Enqueue($"case {(autoListen ? "--listen" : "manual")} {paused}");
        window.OnCutoff = () => observations.Enqueue("admission closed");
        window.OnWritersDrained = () => observations.Enqueue(
            $"writers drained: accepted delivery returned={delivery?.IsCompleted}, save subscriptions={window.SaveSubscriptions().Length}");
        // The held record is the third of its kind, and the last one its writer has to save.
        window.OnSaved = saved => { if (!beforeAdmission && saved == kind && Interlocked.Increment(ref saves) == 3) lastSave.Hold(); };
        using var unity = await window.AttachAsync(manual: !autoListen);
        using var cli = await window.ConnectServedCliAsync();
        var expected = new List<string>();
        foreach (var record in new[] { "log first-log", "telemetry first-telemetry", "log second-log", "telemetry second-telemetry" })
        {
            await SendRecordAsync(unity, record.Split(' ')[0], record.Split(' ')[1]);
            expected.Add(record);
        }
        await SendRecordAsync(unity, kind, beforeAdmission ? "cutoff-rejected" : "cutoff-accepted");
        if (!beforeAdmission) expected.Add($"{kind} cutoff-accepted");
        await breakpoint.Entered.WaitAsync(Limit);
        Assert.Equal(expected, accepted);
        delivery = window.Session.CaptureAttempt()!.Drained!.Task;

        await window.CloseAsync();
        await window.Cutoff.Task.WaitAsync(Limit);
        await stopping.Task.WaitAsync(Limit);
        await LogAsync(unity, "after-cutoff");
        await TelemetryAsync(unity, "after-cutoff");
        if (!beforeAdmission)
        {
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
            // The listeners may still be closing here. Their release is checked after the window closed.
            await AssertConnectionEndedAsync(cli);
            await window.CommunicationStoppedAsync();
            await window.PumpAsync();
            // Communication has stopped or reached its limit. The delivery, the writers and the window still wait.
            Assert.False(delivery.IsCompleted);
            Assert.Equal(new[] { "log", "telemetry" }, window.SaveSubscriptions());
            Assert.False(window.WritersDrained.Task.IsCompleted);
            Assert.False(window.Closed.IsCompleted);
            Assert.False(transportEnded.Task.IsCompleted);
            observations.Enqueue("delivery, writers and window still pending");
            await window.CloseAsync();
        }

        breakpoint.Release();
        if (beforeAdmission) await decided.Task.WaitAsync(Limit);
        await delivery.WaitAsync(Limit);
        await transportEnded.Task.WaitAsync(Limit);
        if (!beforeAdmission)
        {
            await lastSave.Entered.WaitAsync(Limit);
            await AssertEndedAsync(unity, window.UnityUri);
            await window.PumpAsync();
            // Everything else has ended. Only the last accepted record is still being saved, and the window waits for it.
            Assert.False(window.WritersDrained.Task.IsCompleted);
            Assert.False(window.Closed.IsCompleted);
            observations.Enqueue("window still open while the last record is being saved");
            lastSave.Release();
        }
        await window.AssertWaitsForReleasesAsync(() => CommunicationEndedAsync(window, cli, unity));
        observations.Enqueue("window stayed open until the last release returned");
        await window.Closed.WaitAsync(Limit);
        observations.Enqueue("window closed");
        await AssertEndedAsync(cli, window.CliUri);
        observations.Enqueue("CLI ended");
        await AssertEndedAsync(unity, window.UnityUri);
        observations.Enqueue("Unity connection ended");
        File.WriteAllLines(Path.Combine(window.DirectoryPath, "admission.txt"), observations);
        Assert.True(window.WritersDrained.Task.IsCompletedSuccessfully);
        Assert.True(window.WritersEndedBeforeClosed);
        Assert.Contains("writers drained: accepted delivery returned=True, save subscriptions=0", observations);
        Assert.Equal(1, window.LayoutSaves);
        Assert.Equal(1, window.WriterCompletions);
        Assert.Equal(expected, accepted);
        Assert.DoesNotContain(accepted, record => record.EndsWith("after-cutoff", StringComparison.Ordinal));
        if (beforeAdmission) Assert.Single(refused, $"{kind} cutoff-rejected");
        AssertSavedExactly(window.DirectoryPath, accepted);
        Assert.DoesNotContain(window.Saved("logs", "message").Concat(window.Saved("telemetry", "name")),
            id => id is "cutoff-rejected" or "after-cutoff");
        Assert.Equal(1, listens);
        Assert.Equal(1, hellos);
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
        var commandChanges = 0;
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
        Assert.False(window.Closed.IsCompleted);
        window.CommandStore.Changed += _ => Interlocked.Increment(ref commandChanges);
        pause.Release();
        await window.CloseAsync();
        await window.Closed.WaitAsync(Limit);
        Assert.Equal(race == "failure" ? 1 : 0, sent);
        var entries = window.CommandStore.GetSnapshot().Entries;
        if (race is "failure" or "pending") Assert.Equal(CommandDispatchState.Pending, Assert.Single(entries).State);
        else Assert.Empty(entries);
        await window.OnUiAsync(vm => Assert.DoesNotContain(vm.Commands.History,
            entry => entry.State.Contains("failed", StringComparison.OrdinalIgnoreCase)));
        Assert.Equal(0, commandChanges);
        Assert.Equal(1, window.LayoutSaves);
        Assert.Equal(1, window.WriterCompletions);
        window.AssertReleasedBeforeClosed();
        await AssertEndedAsync(cli, window.CliUri);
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
        var aborted = Signal();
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
            }, aborted: () => aborted.TrySetResult()),
        }, clock, sendEnded: () => callerEnded.TrySetResult()));
        window.Session.CapabilityWelcomeReceived += _ => welcomed.TrySetResult();
        window.Session.HierarchySnapshotReceived += _ => hierarchy.TrySetResult();
        using var unity = await window.AttachAsync(manual: true);
        using var cli = await window.ConnectServedCliAsync();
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

        await LogAsync(unity, "accepted-before-close");
        await window.WaitForFileAsync("logs", "accepted-before-close");

        await window.CloseAsync();
        await cancelled.Task.WaitAsync(Limit);
        await callerEnded.Task.WaitAsync(Limit);
        if (ignoresCancellation)
        {
            await stopWaiting.Task.WaitAsync(Limit);
            await AssertConnectionEndedAsync(cli);
            await window.CommunicationStoppedAsync(transportHeld: true);
            await window.PumpAsync();
            // Before the limit only the held send is left. The shutdown still waits for it, and has not aborted the socket.
            Assert.False(window.WritersDrained.Task.IsCompleted);
            Assert.False(window.Closed.IsCompleted);
            Assert.False(aborted.Task.IsCompleted);
            Assert.False(timedOut.Task.IsCompleted);
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
            await aborted.Task.WaitAsync(Limit);
            await window.Closed.WaitAsync(Limit);
            Assert.True(window.WritersEndedBeforeClosed);
            Assert.Equal(new[] { "accepted-before-close" }, window.Saved("logs", "message"));
            await AssertEndedAsync(unity, window.UnityUri);
            Assert.False(rawEnded.Task.IsCompleted);
        }
        else
        {
            await rawEnded.Task.WaitAsync(Limit);
            await window.Closed.WaitAsync(Limit);
            Assert.False(timedOut.Task.IsCompleted);
            Assert.False(aborted.Task.IsCompleted);
        }
        window.AssertReleasedBeforeClosed();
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

        static string[] Display(HarnessViewModels vm) =>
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
    [InlineData("drain-log")]
    [InlineData("drain-before-admission")]
    [InlineData("drain-before-admission-telemetry")]
    [InlineData("restart")]
    public async Task AutoListenClosePreventsRestartAndDrains(string race)
    {
        if (race.StartsWith("drain", StringComparison.Ordinal))
        {
            await AssertCloseDrainsExactlyTheAcceptedAsync(race == "drain" ? "telemetry" : race["drain-".Length..], autoListen: true);
            return;
        }

        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        window.HoldReleases = true;
        var clock = new ShutdownTestClock();
        var waiting = Signal();
        var timedOut = Signal();
        var ioEnded = Signal();
        var accepted = new ConcurrentQueue<string>();
        var helloCount = 0;
        var listens = 0;
        var listenAttempts = 0;
        var endings = 0;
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
            Accepted = message => { if (Record(message) is { } record) accepted.Enqueue(record); },
            StopWaiting = () => waiting.TrySetResult(),
            StopTimedOut = () => timedOut.TrySetResult(),
            // A restart ends the first connection and then the attempt that never listened.
            IoEnded = () => { if (Interlocked.Increment(ref endings) == (race == "restart" ? 2 : 1)) ioEnded.TrySetResult(); },
        }, clock));
        using var cli = await window.ConnectServedCliAsync();
        using var unity = race == "before-listen" ? null : await window.AttachAsync(manual: false,
            sessionId: race == "restart" ? "auto" : null);
        if (race is "before-receive" or "hello") await pause.Entered.WaitAsync(Limit);
        var expected = Array.Empty<string>();
        if (unity != null)
        {
            await LogAsync(unity, "before-close");
            await TelemetryAsync(unity, "before-close");
            // Only a running receive loop can accept them. Before the loop starts they stay in the socket.
            if (race != "before-receive")
            {
                await Task.WhenAll(window.WaitForFileAsync("logs", "before-close"), window.WaitForFileAsync("telemetry", "before-close"));
                expected = ["log before-close", "telemetry before-close"];
            }
        }
        if (race == "restart")
            await unity!.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "restart", CancellationToken.None);
        await pause.Entered.WaitAsync(Limit);
        await window.CloseAsync();
        await window.Cutoff.Task.WaitAsync(Limit);
        if (race == "hello")
        {
            await waiting.Task.WaitAsync(Limit);
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
        }

        await window.AssertWaitsForReleasesAsync(() => CommunicationEndedAsync(window, cli, unity));
        await window.Closed.WaitAsync(Limit);
        Assert.Equal(race == "before-listen" ? 0 : 1, listens);
        Assert.Equal(race is "hello" or "restart" ? 1 : 0, helloCount);
        // Close stopped auto-listen and the attempt while the raw Hello was still held. Every other race ends by itself.
        if (race == "hello") Assert.False(ioEnded.Task.IsCompleted);
        else await ioEnded.Task.WaitAsync(Limit);
        await AssertEndedAsync(cli, window.CliUri);
        await AssertEndedAsync(unity, window.UnityUri);
        pause.Release();
        await ioEnded.Task.WaitAsync(Limit);
        File.WriteAllLines(Path.Combine(window.DirectoryPath, "admission.txt"),
            accepted.Select(record => "accepted " + record).Prepend("case --listen " + race));

        Assert.True(window.WritersEndedBeforeClosed);
        Assert.Equal(1, window.LayoutSaves);
        Assert.Equal(1, window.WriterCompletions);
        Assert.Equal(expected, accepted);
        AssertSavedExactly(window.DirectoryPath, accepted);
        Assert.Equal(race == "before-listen" ? 0 : 1, listens);
        Assert.Equal(race is "hello" or "restart" ? 1 : 0, helloCount);
    }

    /// <summary>
    /// The attempt goes on after the cutoff with only the start of its listener ahead. The gate returns a completed
    /// task, because a pending one ends the attempt by cancellation before it reaches the product's own check.
    /// </summary>
    [Theory]
    [InlineData("manual")]
    [InlineData("--listen")]
    [InlineData("--listen restart")]
    public async Task CloseRightBeforeTheListenerStartsLeavesItUnstarted(string start)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        var restart = start == "--listen restart";
        var closing = Task.CompletedTask;
        var passed = Signal();
        var ioEnded = Signal();
        var attempts = 0;
        var listens = 0;
        var hellos = 0;
        var endings = 0;
        await window.OpenAsync(start != "manual", host => host.Inputs(new()
        {
            BeforeListen = () =>
            {
                if (Interlocked.Increment(ref attempts) != (restart ? 2 : 1)) return Task.CompletedTask;
                // This holds the attempt's own pool thread. The STA stays free to run the Close.
                closing = host.CloseAsync();
                host.Cutoff.Task.WaitAsync(Limit).GetAwaiter().GetResult();
                passed.TrySetResult();
                return Task.CompletedTask;
            },
            Listening = () => { Interlocked.Increment(ref listens); host.Listening.TrySetResult(); },
            WrapSocket = socket => new ObservedSendSocket(socket, (type, _) =>
            {
                if (type == DebugSocketMessageType.CapabilityHello) Interlocked.Increment(ref hellos);
                return Task.CompletedTask;
            }),
            IoEnded = () => { if (Interlocked.Increment(ref endings) == (restart ? 2 : 1)) ioEnded.TrySetResult(); },
        }));
        var connecting = start == "manual"
            ? Task.Run(() => window.Session.ConnectAsync(new DebugSocketClientOptions { ServerUri = window.UnityUri }))
            : Task.CompletedTask;
        using var unity = restart ? await window.AttachAsync(manual: false) : null;
        if (restart) await unity!.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "restart", CancellationToken.None);

        await passed.Task.WaitAsync(Limit);
        await closing.WaitAsync(Limit);
        await Task.WhenAny(connecting).WaitAsync(Limit);
        await window.Closed.WaitAsync(Limit);
        await ioEnded.Task.WaitAsync(Limit);
        Assert.Equal(restart ? 1 : 0, listens);
        Assert.Equal(restart ? 1 : 0, hellos);
        Assert.Equal(restart ? 2 : 1, attempts);
        window.AssertReleasedBeforeClosed();
        await AssertEndedAsync(unity, window.UnityUri);
    }

    [Fact]
    public async Task LayoutSaveFailureDoesNotSkipCleanup()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        window.HoldReleases = true;
        var ioEnded = Signal();
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            IoEnded = () => ioEnded.TrySetResult(),
        }, beforeSave: () => throw new IOException("injected layout serializer failure")));
        using var unity = await window.AttachAsync(manual: true);
        using var cli = await window.ConnectServedCliAsync();
        await LogAsync(unity, "layout-failure");
        await TelemetryAsync(unity, "layout-failure-telemetry");
        await ObserveLogAsync(window, unity, "after-layout-failure");
        await window.PumpAsync();

        var changed = new ConcurrentQueue<string>();
        await window.OnUiAsync(vm => ObserveDisplay(vm, changed));
        // While the window is open, this update reaches the display of all six view models.
        UpdateEveryDisplaySource(window, 1);
        await window.PumpAsync();
        Assert.Equal(new[] { "Commands", "Hierarchy", "Inspector", "LogViewer", "Session", "Telemetry" }, changed.Distinct().Order());
        // Some displays have no source to change here, such as the result of a button. Queue work on each of them directly.
        var drawn = new ConcurrentQueue<string>();
        PostToEveryDisplay(window.ViewModel, drawn);
        await window.PumpAsync();
        Assert.Equal(new[]
        {
            "Commands._display", "Commands._operationDisplay", "Hierarchy._display", "Inspector._display", "LogViewer._display",
            "Session._activityDisplay", "Session._capabilityDisplay", "Session._connectionDisplay", "Session._operationDisplay",
            "Telemetry._display",
        }, drawn.Order(StringComparer.Ordinal));

        await window.OnWindowAsync(opened =>
        {
            // These updates are queued behind this turn, so Close releases the view models before they can run.
            UpdateEveryDisplaySource(window, 2);
            PostToEveryDisplay(window.ViewModel, drawn);
            changed.Clear();
            drawn.Clear();
            opened.Close();
        });
        await window.AssertWaitsForReleasesAsync(() => CommunicationEndedAsync(window, cli, unity));
        await window.Closed.WaitAsync(Limit);
        UpdateEveryDisplaySource(window, 3);
        PostToEveryDisplay(window.ViewModel, drawn);
        await window.PumpAsync();
        Assert.Empty(changed);
        Assert.Empty(drawn);
        await window.OnUiAsync(vm => Assert.False(vm.Commands.SendCommand.CanExecute(null)));

        await ioEnded.Task.WaitAsync(Limit);
        await AssertEndedAsync(cli, window.CliUri);
        await AssertEndedAsync(unity, window.UnityUri);
        Assert.Equal(1, window.LayoutSaves);
        Assert.False(File.Exists(Path.Combine(window.DirectoryPath, "layout.xml")));
        Assert.Equal(1, window.WriterCompletions);
        Assert.True(window.WritersEndedBeforeClosed);
        Assert.Equal(new[] { "layout-failure", "after-layout-failure" }, window.Saved("logs", "message"));
        Assert.Equal(new[] { "layout-failure-telemetry" }, window.Saved("telemetry", "name"));
    }

    private static void PostToEveryDisplay(HarnessViewModels vm, ConcurrentQueue<string> drawn)
    {
        foreach (var (name, owner) in new (string, object)[]
                 {
                     ("Session", vm.Session), ("LogViewer", vm.LogViewer), ("Telemetry", vm.Telemetry),
                     ("Hierarchy", vm.Hierarchy), ("Inspector", vm.Inspector), ("Commands", vm.Commands),
                 })
        foreach (var field in owner.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
            if (field.GetValue(owner) is UiNotificationSubscription display) display.Post(_ => drawn.Enqueue($"{name}.{field.Name}"));
    }

    private static void ObserveDisplay(HarnessViewModels vm, ConcurrentQueue<string> changed)
    {
        Observe("Session", vm.Session, vm.Session.RecentActivity);
        Observe("LogViewer", vm.LogViewer, vm.LogViewer.VisibleLogs);
        Observe("Telemetry", vm.Telemetry, vm.Telemetry.RecentTelemetry, vm.Telemetry.RecentServiceStatuses);
        Observe("Hierarchy", vm.Hierarchy, vm.Hierarchy.Nodes);
        Observe("Inspector", vm.Inspector, vm.Inspector.Properties);
        Observe("Commands", vm.Commands, vm.Commands.History);

        void Observe(string name, INotifyPropertyChanged display, params INotifyCollectionChanged[] lists)
        {
            display.PropertyChanged += (_, _) => changed.Enqueue(name);
            foreach (var list in lists) list.CollectionChanged += (_, _) => changed.Enqueue(name);
        }
    }

    /// <summary>
    /// Changes every source the view models subscribe to, without the message router and its save subscriptions.
    /// Session also takes events from the service itself. Raising them does nothing once nobody subscribes.
    /// </summary>
    private static void UpdateEveryDisplaySource(DebugStudioWindowHarness window, int round)
    {
        var id = $"display-update-{round}";
        window.LogStore.Append(new LogEnvelopeV1 { Message = id });
        window.TelemetryStore.AppendTelemetry(new DebugTelemetryEnvelopeV1 { Name = id });
        window.CommandStore.AppendResult(new DebugCommandResultEnvelopeV1 { RequestId = id, Message = id });
        window.HierarchyStore.ApplySnapshot(new HierarchySnapshotEnvelopeV1
        {
            Revision = 100 + round, Nodes = [new HierarchyNodeDtoV1 { NodeId = round, Name = id }],
        });
        window.InspectorStore.SetFaulted(round, id, null, id);
        window.CapabilityStore.MarkHandshakeFaulted(id);
        Raise<DebugTelemetryEnvelopeV1>(nameof(SessionService.TelemetryReceived), new() { Name = id });
        Raise<DebugSocketConnectionSnapshot>(nameof(SessionService.ConnectionStateChanged),
            new(DebugSocketConnectionState.Faulted, window.UnityUri, id, DateTimeOffset.Now));

        void Raise<T>(string name, T value) => ((Action<T>?)typeof(SessionService)
            .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(window.Session))?.Invoke(value);
    }

    [Fact]
    public async Task PersistenceFailureIsReportedAndRemainingCleanupRuns()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var trace = new TraceRecorder();
        window.HoldReleases = true;
        var diagnostic = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await window.OpenAsync(false, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            onError: error => diagnostic.TrySetResult(error)));
        var logs = Path.Combine(window.DirectoryPath, "logs");
        Directory.Delete(logs);
        File.WriteAllText(logs, "Block the writer from creating a log file in this directory.");
        using var unity = await window.AttachAsync(manual: true);
        using var cli = await window.ConnectServedCliAsync();
        await LogAsync(unity, "cannot-be-written");
        var error = await diagnostic.Task.WaitAsync(Limit);
        Assert.NotEmpty(error);
        Assert.Contains(error, trace.Lines);
        await TelemetryAsync(unity, "telemetry-still-saved");
        await ObserveLogAsync(window, unity, "still-receiving");
        await window.CloseAsync();
        await window.AssertWaitsForReleasesAsync(() => CommunicationEndedAsync(window, cli, unity));
        await window.Closed.WaitAsync(Limit);
        Assert.Equal(1, window.WriterCompletions);
        Assert.Equal(new[] { "telemetry-still-saved" }, window.Saved("telemetry", "name"));
        Assert.True(File.Exists(Path.Combine(window.DirectoryPath, "layout.xml")));
        await window.OnUiAsync(vm => Assert.False(vm.Commands.SendCommand.CanExecute(null)));
        await AssertEndedAsync(cli, window.CliUri);
        await AssertEndedAsync(unity, window.UnityUri);
    }

    [Fact]
    public async Task ReleaseFailuresDoNotSkipTheRemainingRelease()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var trace = new TraceRecorder();
        await window.OpenAsync(false);
        using var unity = await window.AttachAsync(manual: true);
        using var cli = await window.ConnectServedCliAsync();
        await LogAsync(unity, "before-failures");
        await ObserveLogAsync(window, unity, "last-log");

        // The first display release, the session's release and the last release all fail.
        var commands = window.ViewModel.Commands;
        var display = FieldOf(commands, "_display");
        var commandsDisplay = display.GetValue(commands);
        display.SetValue(commands, null);
        window.FailReleases = true;

        await window.CloseAsync();
        await window.Closed.WaitAsync(Limit);
        try
        {
            // The view model whose own release failed still released everything after the failed step.
            window.AssertReleasedBeforeClosed();
            Assert.Single(trace.Lines, line => line.StartsWith("Stopping tool window display failed", StringComparison.Ordinal));
            Assert.Contains(trace.Lines, line => line.StartsWith("Window cleanup failed", StringComparison.Ordinal));
            Assert.Equal(new[] { "before-failures", "last-log" }, window.Saved("logs", "message"));
            await AssertEndedAsync(cli, window.CliUri);
            await AssertEndedAsync(unity, window.UnityUri);
        }
        finally
        {
            display.SetValue(commands, commandsDisplay);
            await window.OnUiAsync(_ => commands.Dispose());
        }
    }

    [Fact]
    public async Task UnsubscribeFailureStillTriesEveryOtherReleaseOnce()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host) { HoldReleases = true };
        using var trace = new TraceRecorder();
        var registered = new List<string>();
        await window.OpenAsync(true, host => host.Inputs(new() { Listening = () => host.Listening.TrySetResult() },
            registrations: all => all.Select(registration => registration with
            {
                Create = () =>
                {
                    var display = registration.Create();
                    registered.Add(DisplayRelease(display.ViewModel, reset: false));
                    if (display.Reset != null) registered.Add(DisplayRelease(display.ViewModel, reset: true));
                    return display;
                },
            }).ToArray()));
        // Six windows. The session resets its own display, so the other five each add a subscription to release.
        Assert.Equal(11, registered.Count);
        using var unity = await window.AttachAsync(manual: false);
        using var cli = await window.ConnectServedCliAsync();
        await LogAsync(unity, "before-failure");
        await TelemetryAsync(unity, "before-failure");
        await ObserveLogAsync(window, unity, "last-log");
        await window.PumpAsync();
        Assert.Equal(6, window.ResetSubscribers().Length);
        var releases = window.RecordReleases();

        var commands = window.ViewModel.Commands;
        var store = FieldOf(commands, "_commandStore");
        var commandStore = store.GetValue(commands);
        try
        {
            await window.OnWindowAsync(opened =>
            {
                // Unsubscribing throws without the store. It is missing for this turn only, so no redraw can need it.
                store.SetValue(commands, null);
                try { opened.Close(); }
                finally { store.SetValue(commands, commandStore); }
            });
            await window.CloseAsync();
            await window.SessionReleaseStarted.WaitAsync(Limit);
            Assert.False(window.Closed.IsCompleted);
            Assert.Empty(window.ResetSubscribers());
            window.ReleaseHeldCleanup();
            await window.Closed.WaitAsync(Limit);

            // Auto-listen and the shutdown each ask the transport to disconnect. The session releases it afterwards.
            string[] owners = ["cli", "auto-listen", "log", "telemetry", "session", "shared",
                "transport disconnect", "transport disconnect", "transport"];
            Assert.Equal(registered.Concat(owners).Order(), releases.Order());

            var failure = Assert.Single(trace.Lines, line => line.StartsWith("Stopping tool window display failed", StringComparison.Ordinal));
            Assert.Contains(nameof(NullReferenceException), failure);
            Assert.DoesNotContain(trace.Lines, line => line.StartsWith("Window cleanup failed", StringComparison.Ordinal));
            // Only the subscription that failed is left. The same view model released its other one.
            Assert.Equal(new[] { "CommandWindowViewModel on CommandStore.Changed" }, window.UnreleasedAtClosed!);

            Assert.Equal(1, window.WriterCompletions);
            var drawn = new ConcurrentQueue<string>();
            PostToEveryDisplay(window.ViewModel, drawn);
            await window.PumpAsync();
            Assert.Empty(drawn);

            AssertSavedExactly(window.DirectoryPath, ["log before-failure", "telemetry before-failure", "log last-log"]);
            await AssertEndedAsync(cli, window.CliUri);
            await AssertEndedAsync(unity, window.UnityUri);
        }
        finally { await window.OnUiAsync(_ => commands.Dispose()); }
    }

    [Fact]
    public async Task FailedUnsubscriptionLeavesOnlyItselfInEveryWindow()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var trace = new TraceRecorder();
        await window.OpenAsync(true);
        using var unity = await window.AttachAsync(manual: false);
        await ObserveLogAsync(window, unity, "before-failure");
        await window.PumpAsync();

        // The first source that each window unsubscribes from. The other sources come after it.
        var vm = window.ViewModel;
        var missing = new (object Owner, string Field)[]
        {
            (vm.Session, "_sessionService"), (vm.LogViewer, "_logStore"), (vm.Telemetry, "_telemetryStore"),
            (vm.Hierarchy, "_hierarchyStore"), (vm.Inspector, "_inspectorStore"), (vm.Commands, "_commandStore"),
        }.Select(item => (item.Owner, Field: FieldOf(item.Owner, item.Field), Value: Member(item.Owner, item.Field))).ToArray();
        var viewStopped = 0;
        vm.LogViewer.DisplayStopped += () => viewStopped++;
        await window.OnWindowAsync(opened =>
        {
            foreach (var (owner, field, _) in missing) field.SetValue(owner, null);
            try { opened.Close(); }
            finally { foreach (var (owner, field, value) in missing) field.SetValue(owner, value); }
        });
        await window.Closed.WaitAsync(Limit);

        // Releasing the session clears DisplayResetting, so the nine events it forwards are what its window leaves.
        Assert.Equal(new[]
        {
            "CommandWindowViewModel on CommandStore.Changed", "HierarchyViewModel on HierarchyStore.Changed",
            "InspectorViewModel on InspectorStore.Changed", "LogViewerViewModel on LogStore.Changed",
            "SessionWindowViewModel on SessionService.CapabilityWelcomeReceived",
            "SessionWindowViewModel on SessionService.CommandResultReceived",
            "SessionWindowViewModel on SessionService.ConnectionStateChanged",
            "SessionWindowViewModel on SessionService.HierarchyDeltaReceived",
            "SessionWindowViewModel on SessionService.HierarchySnapshotReceived",
            "SessionWindowViewModel on SessionService.InspectorDetailReceived",
            "SessionWindowViewModel on SessionService.LogReceived",
            "SessionWindowViewModel on SessionService.ServiceStatusReceived",
            "SessionWindowViewModel on SessionService.TelemetryReceived",
            "TelemetryWindowViewModel on TelemetryStore.Changed",
        }, window.UnreleasedAtClosed!.Order(StringComparer.Ordinal));
        Assert.Equal(1, viewStopped);
        Assert.Equal(6, trace.Lines.Count(line => line.StartsWith("Stopping tool window display failed", StringComparison.Ordinal)));
        Assert.DoesNotContain(trace.Lines, line => line.StartsWith("Window cleanup failed", StringComparison.Ordinal));
        AssertSavedExactly(window.DirectoryPath, ["log before-failure"]);
        await AssertEndedAsync(unity, window.UnityUri);
    }

    [Fact]
    public async Task FailedConnectionReleaseStillFreesBothListeners()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var trace = new TraceRecorder();
        await window.OpenAsync(false);
        using var unity = await window.AttachAsync(manual: true);
        using var cli = await window.ConnectServedCliAsync();
        window.FailSocketReleases();

        await window.CloseAsync();
        await window.Closed.WaitAsync(Limit);

        // Each listener gives its address back only if it was closed after the connection failed to release.
        await AssertEndedAsync(cli, window.CliUri);
        await AssertEndedAsync(unity, window.UnityUri);
        window.AssertReleasedBeforeClosed();
        foreach (var owner in new[] { "Disposing DebugStudioCliControlService failed", "Disposing the DebugStudio listener failed" })
            Assert.Contains(FailingReleaseSocket.Message, Assert.Single(trace.Lines, line => line.StartsWith(owner, StringComparison.Ordinal)));
    }

    [Fact]
    public async Task FailingDiagnosticsDoNotStopTheRelease()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        await window.OpenAsync(false);
        using var unity = await window.AttachAsync(manual: true);
        using var cli = await window.ConnectServedCliAsync();
        await LogAsync(unity, "before-failures");
        await ObserveLogAsync(window, unity, "last-log");
        window.FailSocketReleases();
        window.FailReleases = true;
        var commands = window.ViewModel.Commands;
        var display = FieldOf(commands, "_display");
        var commandsDisplay = display.GetValue(commands);
        display.SetValue(commands, null);
        try
        {
            using (var diagnostics = new FailingTraceListener())
            {
                await window.CloseAsync();
                await window.Closed.WaitAsync(Limit);
                // The display, both listeners, the session, the last release and the shutdown as a whole each report.
                Assert.True(diagnostics.Attempts >= 6, $"{diagnostics.Attempts} reports");
            }
            window.AssertReleasedBeforeClosed();
            Assert.Equal(new[] { "before-failures", "last-log" }, window.Saved("logs", "message"));
            await AssertEndedAsync(cli, window.CliUri);
            await AssertEndedAsync(unity, window.UnityUri);
        }
        finally
        {
            display.SetValue(commands, commandsDisplay);
            await window.OnUiAsync(_ => commands.Dispose());
        }
    }

    private static async Task CommunicationEndedAsync(DebugStudioWindowHarness window, WebSocket? cli, WebSocket? unity)
    {
        await AssertEndedAsync(cli, window.CliUri);
        await AssertEndedAsync(unity, window.UnityUri);
    }

    private static async Task ObserveLogAsync(DebugStudioWindowHarness window, WebSocket unity, string id)
    {
        var received = Signal();
        void OnLog(LogRecord log) { if (log.Summary.Contains(id)) received.TrySetResult(); }
        window.Session.LogReceived += OnLog;
        try
        {
            await LogAsync(unity, id);
            await received.Task.WaitAsync(Limit);
        }
        finally { window.Session.LogReceived -= OnLog; }
    }

    /// <summary>The peer sees its connection end, and the product has given the address back.</summary>
    private static async Task AssertEndedAsync(WebSocket? peer, Uri address)
    {
        await AssertConnectionEndedAsync(peer);

        // The prefix can be registered only once per machine, so this fails while the product still listens.
        using var next = new HttpListener();
        next.Prefixes.Add(new UriBuilder(address) { Scheme = Uri.UriSchemeHttp }.ToString());
        next.Start();
    }

    /// <summary>The peer sees its connection end. The product may still be closing the listener.</summary>
    private static async Task AssertConnectionEndedAsync(WebSocket? peer)
    {
        using var timeout = new CancellationTokenSource(Limit);
        try
        {
            var buffer = new ArraySegment<byte>(new byte[8192]);
            while (peer?.State is WebSocketState.Open or WebSocketState.CloseSent)
            {
                var result = await peer.ReceiveAsync(buffer, timeout.Token);
                if (result.MessageType == WebSocketMessageType.Close) break;
            }
        }
        catch (WebSocketException) { }
    }
}
