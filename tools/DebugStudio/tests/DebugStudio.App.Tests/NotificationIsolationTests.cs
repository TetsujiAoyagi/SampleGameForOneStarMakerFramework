using System.Collections.Concurrent;
using System.Net.WebSockets;
using DebugStudio.App.Core.Services;
using DebugStudio.Client;
using DebugStudio.Contracts.Protocol;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed class NotificationIsolationTests(DebugStudioStaFixture fixture)
{
    private static readonly TimeSpan Limit = DebugStudioStaHost.Limit;

    [Fact]
    public async Task PausedDisplayDoesNotBlockReceiveSaveCliOrReconnect()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var display = new TestPause();
        var nextListener = Signal();
        var listenCount = 0;
        await window.OpenAsync(true, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listenCount) == 1) host.Listening.TrySetResult();
                else nextListener.TrySetResult();
            },
        }));
        using var old = await window.AttachAsync(manual: false, "old");
        await window.PumpAsync();
        var paused = window.OnUiAsync(_ => display.Hold());
        await display.Entered.WaitAsync(Limit);
        try
        {
            await LogAsync(old, "paused-log");
            await TelemetryAsync(old, "paused-telemetry");
            await Task.WhenAll(window.WaitForFileAsync("logs", "paused-log"),
                window.WaitForFileAsync("telemetry", "paused-telemetry"));
            await CompleteCommandAsync(window, old, "paused-command");
            await old.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "old disconnected", CancellationToken.None);
            using var current = await window.AttachAsync(manual: false, "current", nextListener.Task);
            await LogAsync(current, "current-log");
            await TelemetryAsync(current, "current-telemetry", "current");
            await Task.WhenAll(window.WaitForFileAsync("logs", "current-log"),
                window.WaitForFileAsync("telemetry", "current-telemetry"));
            // The saved record carries the attributes of the new connection's Welcome, applied while the display waits.
            var saved = ReadRecords(window.DirectoryPath, "telemetry")
                .Single(record => record.GetProperty("name").GetString() == "current-telemetry");
            Assert.Equal(new[] { "current-build", "current-platform", "current-device", "current-os", "current-engine" },
                new[] { "buildVersion", "platform", "deviceModel", "osVersion", "engineVersion" }
                    .Select(name => saved.TryGetProperty(name, out var value) ? value.GetString() : null));
            await CompleteCommandAsync(window, current, "current-command");
            Assert.False(paused.IsCompleted);
            display.Release();
            await paused;
            await window.PumpAsync();
            await window.OnUiAsync(vm =>
            {
                Assert.Contains("current", vm.Session.SessionIdentityText);
                Assert.Contains("current-telemetry", vm.Telemetry.LatestTelemetry);
                Assert.Contains(vm.LogViewer.VisibleLogs, row => row.Message.Contains("paused-log", StringComparison.Ordinal));
            });
        }
        finally { display.Release(); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisplayFailureDoesNotStopOtherSubscribersOrPersistence(bool sessionDisplay)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        var failed = Signal();
        var retried = Signal();
        var attempts = 0;
        var nextListening = Signal();
        var listens = 0;
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listens) == 1) host.Listening.TrySetResult();
                else nextListening.TrySetResult();
            },
        }));
        await window.OnUiAsync(vm =>
        {
            void MayThrow(object? _, System.ComponentModel.PropertyChangedEventArgs e)
            {
                var property = sessionDisplay ? nameof(vm.Session.ConnectionState) : nameof(vm.Telemetry.TelemetryCount);
                if (e.PropertyName != property) return;
                if (Interlocked.Increment(ref attempts) != 1)
                {
                    retried.TrySetResult();
                    return;
                }
                failed.TrySetResult();
                throw new InvalidOperationException("Injected display subscriber exception.");
            }
            if (sessionDisplay) vm.Session.PropertyChanged += MayThrow;
            else vm.Telemetry.PropertyChanged += MayThrow;
        });

        using var unity = await window.AttachAsync(manual: true, "first");
        await LogAsync(unity, "first-log");
        await TelemetryAsync(unity, "first-telemetry");
        await failed.Task.WaitAsync(Limit);
        await Task.WhenAll(window.WaitForFileAsync("logs", "first-log"),
            window.WaitForFileAsync("telemetry", "first-telemetry"));
        if (!sessionDisplay)
        {
            // Display updates coalesce, so a reconnect can go from count 1 to count 1 without a change.
            // Within one session the count only grows, so this update must reach the failed display.
            await TelemetryAsync(unity, "next-telemetry");
            await retried.Task.WaitAsync(Limit);
        }
        await CompleteCommandAsync(window, unity, "after-failure");
        await window.Session.DisconnectAsync().WaitAsync(Limit);
        // The failed display held Listening or Attached. Observe its next update before a new attempt
        // can discard the pending Stopped state.
        if (sessionDisplay) await retried.Task.WaitAsync(Limit);
        using var current = await window.AttachAsync(manual: true, "second", nextListening.Task);
        await TelemetryAsync(current, "after-display-error");
        await LogAsync(current, "log-after-display-error");
        await Task.WhenAll(window.WaitForFileAsync("telemetry", "after-display-error"),
            window.WaitForFileAsync("logs", "log-after-display-error"));
        await CompleteCommandAsync(window, current, "after-reconnect");
        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            Assert.Equal("Attached", vm.Session.ConnectionState);
            Assert.Contains("after-display-error", vm.Telemetry.LatestTelemetry);
            Assert.Equal(new[] { "first-log", "log-after-display-error" }, vm.LogViewer.VisibleLogs.Select(row => row.Message));
            Assert.Equal(new[] { "after-reconnect" }, vm.Commands.History.Select(entry => entry.RequestId));
            Assert.Contains(vm.Session.RecentActivity, line => line.Contains("log-after-display-error", StringComparison.Ordinal));
            Assert.True(attempts >= 2);
        });
    }

    [Fact]
    public async Task ReconnectPreservesCurrentHistoryAndIgnoresOldWork()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var rejectedInput = new TestPause();
        using var display = new TestPause();
        var nextListening = Signal();
        var timedOut = Signal();
        var stopWaiting = Signal();
        var rejected = Signal();
        var oldIoEnded = Signal();
        var states = new ConcurrentQueue<DebugSocketConnectionState>();
        var clock = new ShutdownTestClock();
        var listens = 0;
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listens) == 1) host.Listening.TrySetResult();
                else nextListening.TrySetResult();
            },
            BeforeAdmission = message => { if (Id(message) == "stale-frame") rejectedInput.Hold(); },
            Rejected = message => { if (Id(message) == "stale-frame") rejected.TrySetResult(); },
            StopWaiting = () => stopWaiting.TrySetResult(),
            StopTimedOut = () => timedOut.TrySetResult(),
            IoEnded = () => oldIoEnded.TrySetResult(),
        }, clock));
        window.Session.ConnectionStateChanged += snapshot => states.Enqueue(snapshot.State);
        using var old = await window.AttachAsync(manual: true, "old");
        var paused = window.OnUiAsync(_ => display.Hold());
        await display.Entered.WaitAsync(Limit);

        try
        {
            await LogAsync(old, "retained-first");
            await LogAsync(old, "retained-second");
            await TelemetryAsync(old, "old-telemetry");
            await CompleteCommandAsync(window, old, "old-result");
            await LogAsync(old, "stale-frame");
            await rejectedInput.Entered.WaitAsync(Limit);
            var stopping = window.Session.DisconnectAsync();
            await stopWaiting.Task.WaitAsync(Limit);
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
            await stopping.WaitAsync(Limit);

            using var current = await window.AttachAsync(manual: true, "new", nextListening.Task);
            var statesBeforeRelease = states.ToArray();
            rejectedInput.Release();
            await rejected.Task.WaitAsync(Limit);
            await oldIoEnded.Task.WaitAsync(Limit);
            Assert.Equal(DebugSocketConnectionState.Connected, statesBeforeRelease.Last());
            Assert.Equal(statesBeforeRelease, states);
            await TelemetryAsync(current, "new-first");
            await TelemetryAsync(current, "new-second");
            await window.WaitForFileAsync("telemetry", "new-second");
            await CompleteCommandAsync(window, current, "new-first-result");
            await CompleteCommandAsync(window, current, "new-second-result");
            Assert.False(paused.IsCompleted);

            display.Release();
            await paused;
            await window.PumpAsync();
            await window.OnUiAsync(vm =>
            {
                Assert.Contains("new", vm.Session.SessionIdentityText);
                Assert.Equal("Attached", vm.Session.ConnectionState);
                Assert.Equal("Negotiated", vm.Session.CapabilityStatus);
                Assert.Equal(2, vm.Telemetry.TelemetryCount);
                Assert.Equal(2, vm.Telemetry.RecentTelemetry.Count);
                Assert.Contains("new-second", vm.Telemetry.RecentTelemetry[0]);
                Assert.Contains("new-first", vm.Telemetry.RecentTelemetry[1]);
                Assert.Equal(2, vm.Commands.ResultCount);
                // Commands show the newest first. Logs keep the received order, and no new log was sent.
                Assert.Equal(new[] { "new-second-result", "new-first-result" }, vm.Commands.History.Select(entry => entry.RequestId));
                Assert.Equal(new[] { "retained-first", "retained-second" }, vm.LogViewer.VisibleLogs.Select(row => row.Message));
                Assert.DoesNotContain(vm.Session.RecentActivity, line => line.Contains("stale-frame", StringComparison.Ordinal));
            });

            await window.CloseAsync();
            await window.Closed.WaitAsync(Limit);
            Assert.Equal(new[] { "retained-first", "retained-second" }, window.Saved("logs", "message"));
            Assert.Equal(new[] { "old-telemetry", "new-first", "new-second" }, window.Saved("telemetry", "name"));
        }
        finally
        {
            rejectedInput.Release();
            display.Release();
        }
    }

    [Theory]
    [InlineData("late-connected")]
    [InlineData("late-connected-while-stopped")]
    [InlineData("late-hello")]
    [InlineData("late-hello-while-stopped")]
    [InlineData("welcome-first")]
    public async Task OldTerminalAndLateHelloCannotRollBackCurrentSession(string ordering)
    {
        var lateConnected = ordering.StartsWith("late-connected", StringComparison.Ordinal);
        var whileStopped = ordering.EndsWith("while-stopped", StringComparison.Ordinal);
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        var clock = new ShutdownTestClock();
        var listeningAgain = Signal();
        var welcome = Signal();
        var stopWaiting = Signal();
        var terminal = Signal();
        var firstConnectedNotificationEnded = Signal();
        var connectedNotificationEnded = Signal();
        var oldIoEnded = Signal();
        var nextAttempt = 0;
        var notifications = 0;
        var states = new ConcurrentQueue<DebugSocketConnectionState>();
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref nextAttempt) == 1) host.Listening.TrySetResult();
                else listeningAgain.TrySetResult();
            },
            BeforeConnected = () => lateConnected && Volatile.Read(ref nextAttempt) == 1
                ? pause.HoldAsync() : Task.CompletedTask,
            ConnectedNotificationEnded = () =>
            {
                if (Interlocked.Increment(ref notifications) == 1) firstConnectedNotificationEnded.TrySetResult();
                else connectedNotificationEnded.TrySetResult();
            },
            StopWaiting = () => stopWaiting.TrySetResult(),
            IoEnded = () => oldIoEnded.TrySetResult(),
            WrapSocket = socket => new ObservedSendSocket(socket, (kind, _) =>
                !lateConnected && Volatile.Read(ref nextAttempt) == 1 && kind == DebugSocketMessageType.CapabilityHello
                    ? pause.HoldAsync() : Task.CompletedTask, forwardFirst: true),
        }, clock));
        window.Session.ConnectionStateChanged += state =>
        {
            states.Enqueue(state.State);
            if (state.State == DebugSocketConnectionState.Disconnected) terminal.TrySetResult();
        };
        window.Session.CapabilityWelcomeReceived += _ => welcome.TrySetResult();
        var oldConnect = window.Session.ConnectAsync(new DebugSocketClientOptions { ServerUri = window.UnityUri });
        await window.Listening.Task.WaitAsync(Limit);
        using var old = new ClientWebSocket();
        await old.ConnectAsync(window.UnityUri, CancellationToken.None).WaitAsync(Limit);
        await pause.Entered.WaitAsync(Limit);
        try
        {
            if (!lateConnected)
            {
                Assert.Equal(DebugSocketMessageType.CapabilityHello,
                    (DebugSocketMessageType)(await ReceiveAsync(old)).MessageType);
                await WelcomeAsync(old, "old-welcome");
                await welcome.Task.WaitAsync(Limit);
                await window.PumpAsync();
                await window.OnUiAsync(vm => Assert.Equal("Negotiated", vm.Session.CapabilityStatus));
                if (ordering == "welcome-first")
                {
                    pause.Release();
                    await oldConnect.WaitAsync(Limit);
                    await window.PumpAsync();
                    await window.OnUiAsync(vm =>
                    {
                        Assert.Equal("Negotiated", vm.Session.CapabilityStatus);
                        Assert.Contains("old-welcome", vm.Session.SessionIdentityText);
                    });
                    return;
                }
            }

            await old.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "end old", CancellationToken.None);
            await stopWaiting.Task.WaitAsync(Limit);
            if (!lateConnected) clock.ReachDeadline();
            await terminal.Task.WaitAsync(Limit);
            await oldConnect.WaitAsync(Limit);
            if (lateConnected) Assert.DoesNotContain(DebugSocketConnectionState.Connected, states);
            if (whileStopped)
            {
                // No new attempt covers the late completion here. The ended attempt is still the latest one.
                var statesBeforeRelease = states.ToArray();
                pause.Release();
                await (lateConnected ? firstConnectedNotificationEnded : oldIoEnded).Task.WaitAsync(Limit);
                await window.PumpAsync();
                Assert.Equal(DebugSocketConnectionState.Disconnected, window.Session.State);
                Assert.Equal(statesBeforeRelease, states);
                await window.OnUiAsync(vm =>
                {
                    Assert.Equal("Stopped", vm.Session.ConnectionState);
                    Assert.Equal("Disconnected", vm.Session.CapabilityStatus);
                    Assert.True(vm.Session.ConnectCommand.CanExecute(null));
                });
            }

            using var current = await window.AttachAsync(manual: true, "new-welcome", listeningAgain.Task);
            pause.Release();
            if (lateConnected)
            {
                await connectedNotificationEnded.Task.WaitAsync(Limit);
                Assert.Single(states.Where(x => x == DebugSocketConnectionState.Connected));
            }
            else await oldIoEnded.Task.WaitAsync(Limit);
            Assert.Equal(DebugSocketConnectionState.Connected, states.Last());
            await CompleteCommandAsync(window, current, "still-current");
            await window.PumpAsync();
            await window.OnUiAsync(vm =>
            {
                Assert.Equal("Attached", vm.Session.ConnectionState);
                Assert.Equal("Negotiated", vm.Session.CapabilityStatus);
                Assert.Contains("new-welcome", vm.Session.SessionIdentityText);
            });
        }
        finally { pause.Release(); }
    }

    [Fact]
    public async Task AutoListenPreservesQueuedActivityAcrossReconnect()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var display = new TestPause();
        var next = Signal();
        var listens = 0;
        await window.OpenAsync(true, host => host.Inputs(new()
        {
            Listening = () => { if (Interlocked.Increment(ref listens) == 1) host.Listening.TrySetResult(); else next.TrySetResult(); },
        }));
        using var old = await window.AttachAsync(manual: false, "old");
        var paused = window.OnUiAsync(_ => display.Hold());
        await display.Entered.WaitAsync(Limit);
        try
        {
            for (var i = 0; i < 205; i++) await LogAsync(old, $"history-item-{i:000}");
            await window.WaitForFileAsync("logs", "history-item-204");
            await old.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "old-session-ended", CancellationToken.None);
            using var current = await window.AttachAsync(manual: false, "replacement", next.Task);
            await LogAsync(current, "after-restart");
            await window.WaitForFileAsync("logs", "after-restart");

            display.Release();
            await paused;
            await window.PumpAsync();
            await window.OnUiAsync(vm =>
            {
                var activity = vm.Session.RecentActivity.ToArray();
                Assert.Equal(200, activity.Length);
                Assert.Contains("after-restart", activity[0]);
                var terminal = Array.FindIndex(activity, line => line.Contains("old-session-ended", StringComparison.Ordinal));
                var lastOld = Array.FindIndex(activity, line => line.Contains("history-item-204", StringComparison.Ordinal));
                Assert.True(terminal > 0 && lastOld > terminal);
                Assert.DoesNotContain(activity, line => line.Contains("history-item-000", StringComparison.Ordinal));
                // Every row of the new attempt comes before the old terminal row, and the old rows keep their order.
                Assert.Contains(activity[..terminal], line => line.Contains("replacement", StringComparison.Ordinal));
                Assert.DoesNotContain(activity[..terminal], line => line.Contains("history-item-", StringComparison.Ordinal));
                var oldRows = activity[(terminal + 1)..];
                Assert.All(oldRows.Select((line, index) => (line, index)), row => Assert.Contains($"history-item-{204 - row.index:000}", row.line));
                Assert.Contains("replacement", vm.Session.SessionIdentityText);
                Assert.Equal("Attached", vm.Session.ConnectionState);
            });
        }
        finally { display.Release(); }
    }

    [Fact]
    public async Task StopEndsPendingInspectorWithoutApplyingLateCompletion()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        var clock = new ShutdownTestClock();
        var waiting = Signal();
        var terminal = Signal();
        var hierarchy = Signal();
        var ended = Signal();
        var listeningAgain = Signal();
        var detail = Signal();
        var callersEnded = Signal();
        var listens = 0;
        var queries = 0;
        var callers = 0;
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listens) == 1) host.Listening.TrySetResult();
                else listeningAgain.TrySetResult();
            },
            StopWaiting = () => waiting.TrySetResult(),
            IoEnded = () => ended.TrySetResult(),
            WrapSocket = socket => new ObservedSendSocket(socket, (type, _) =>
                type == DebugSocketMessageType.InspectorQuery && Interlocked.Increment(ref queries) == 1
                    ? pause.HoldAsync() : Task.CompletedTask),
        }, clock, sendEnded: () => { if (Interlocked.Increment(ref callers) == 2) callersEnded.TrySetResult(); }));
        window.Session.HierarchySnapshotReceived += _ => hierarchy.TrySetResult();
        window.Session.ConnectionStateChanged += snapshot =>
        {
            if (snapshot.State == DebugSocketConnectionState.Disconnected) terminal.TrySetResult();
        };

        using var unity = await window.AttachAsync(manual: true);
        await SendAsync(unity, DebugSocketMessageType.HierarchySnapshot,
            new HierarchySnapshotEnvelopeV1 { Revision = 1, Nodes = new[] { new HierarchyNodeDtoV1 { NodeId = 42, Name = "node" } } });
        await hierarchy.Task.WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => vm.Hierarchy.SelectedNode = Assert.Single(vm.Hierarchy.Nodes));
        await pause.Entered.WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => Assert.Contains("Pending", vm.Inspector.Summary));
        await window.OnUiAsync(vm => vm.Session.DisconnectCommand.Execute(null));
        await waiting.Task.WaitAsync(Limit);
        clock.ReachDeadline();
        await terminal.Task.WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => Assert.Contains("Faulted", vm.Inspector.Summary));

        using var current = await window.AttachAsync(manual: true, "current", listeningAgain.Task);
        var replaced = Signal();
        window.Session.HierarchySnapshotReceived += _ => replaced.TrySetResult();
        window.Session.InspectorDetailReceived += _ => detail.TrySetResult();
        await SendAsync(current, DebugSocketMessageType.HierarchySnapshot,
            new HierarchySnapshotEnvelopeV1 { Revision = 1, Nodes = new[] { new HierarchyNodeDtoV1 { NodeId = 43, Name = "other" } } });
        await replaced.Task.WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => vm.Hierarchy.SelectedNode = Assert.Single(vm.Hierarchy.Nodes));
        Assert.Equal(DebugSocketMessageType.InspectorQuery, (DebugSocketMessageType)(await ReceiveAsync(current)).MessageType);
        await SendAsync(current, DebugSocketMessageType.InspectorDetail,
            new InspectorDetailEnvelopeV1 { TargetId = 43, TargetName = "other", Revision = 1, State = InspectorDetailState.Ready });
        await detail.Task.WaitAsync(Limit);
        await window.PumpAsync();
        var document = window.InspectorStore.GetDocument();
        Assert.Equal(InspectorDetailState.Ready, document!.State);

        Assert.False(ended.Task.IsCompleted);
        pause.Release();
        await ended.Task.WaitAsync(Limit);
        await callersEnded.Task.WaitAsync(Limit);
        await window.PumpAsync();
        Assert.Same(document, window.InspectorStore.GetDocument());
        await window.OnUiAsync(vm =>
        {
            Assert.Equal(43, vm.Hierarchy.SelectedNode!.NodeId);
            Assert.Contains("other", vm.Inspector.TargetTitle);
            Assert.Contains("Ready", vm.Inspector.Summary);
        });
    }

    [Fact]
    public async Task SelectionAfterStopShowsUnsupportedWithoutSending()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        var hierarchy = Signal();
        var detail = Signal();
        var queries = 0;
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            WrapSocket = socket => new ObservedSendSocket(socket, (type, _) =>
            {
                if (type == DebugSocketMessageType.InspectorQuery) Interlocked.Increment(ref queries);
                return Task.CompletedTask;
            }),
        }));
        window.Session.HierarchySnapshotReceived += _ => hierarchy.TrySetResult();
        window.Session.InspectorDetailReceived += _ => detail.TrySetResult();
        using var unity = await window.AttachAsync(manual: true);
        await SendAsync(unity, DebugSocketMessageType.HierarchySnapshot, new HierarchySnapshotEnvelopeV1
        {
            Revision = 1,
            Nodes = new[] { new HierarchyNodeDtoV1 { NodeId = 1, Name = "first" }, new HierarchyNodeDtoV1 { NodeId = 2, Name = "second" } },
        });
        await hierarchy.Task.WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => vm.Hierarchy.SelectedNode = vm.Hierarchy.Nodes.Single(node => node.NodeId == 1));
        await ReceiveAsync(unity);
        await SendAsync(unity, DebugSocketMessageType.InspectorDetail,
            new InspectorDetailEnvelopeV1 { TargetId = 1, TargetName = "first", Revision = 1, State = InspectorDetailState.Ready });
        await detail.Task.WaitAsync(Limit);
        await window.Session.DisconnectAsync().WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => Assert.Contains("Ready", vm.Inspector.Summary));

        var states = new ConcurrentQueue<InspectorDetailState>();
        window.InspectorStore.Changed += snapshot => states.Enqueue(snapshot.DetailState);
        await window.OnUiAsync(vm => vm.Hierarchy.SelectedNode = vm.Hierarchy.Nodes.Single(node => node.NodeId == 2));
        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            Assert.Contains("second", vm.Inspector.TargetTitle);
            Assert.Contains("Unsupported", vm.Inspector.Summary);
            Assert.Contains("not negotiated", vm.Inspector.StatusMessage);
        });
        Assert.Equal(new[] { InspectorDetailState.Unsupported }, states);
        Assert.Equal(1, queries);

        await window.CloseAsync();
        await window.Closed.WaitAsync(Limit);
        var document = window.InspectorStore.GetDocument();
        await window.OnUiAsync(vm => vm.Hierarchy.SelectedNode = vm.Hierarchy.Nodes.Single(node => node.NodeId == 1));
        Assert.Same(document, window.InspectorStore.GetDocument());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidListenAddressIsReportedAfterAnAttempt(bool autoListen)
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        await window.OpenAsync(autoListen);
        using var unity = await window.AttachAsync(manual: !autoListen);
        await window.PumpAsync();
        var canConnect = Signal();
        await window.OnUiAsync(vm =>
        {
            vm.Session.ConnectCommand.CanExecuteChanged += (_, _) =>
            {
                if (vm.Session.ConnectCommand.CanExecute(null)) canConnect.TrySetResult();
            };
            vm.Session.DisconnectCommand.Execute(null);
        });
        await canConnect.Task.WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            vm.Session.ServerUri = "http://not-a-websocket";
            vm.Session.ConnectCommand.Execute(null);
        });
        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            Assert.Equal("Enter a valid ws:// or wss:// listen URI.", vm.Session.ConnectionDetail);
            Assert.Equal("[local] invalid listen URI", vm.Session.RecentActivity[0]);
            Assert.Equal("Stopped", vm.Session.ConnectionState);
            Assert.True(vm.Session.ConnectCommand.CanExecute(null));
        });
    }

    [Fact]
    public async Task StopKeepsTheAttemptUntilTheAcceptedDeliveryDrains()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        var clock = new ShutdownTestClock();
        var timedOut = Signal();
        var waiting = Signal();
        var listeningAgain = Signal();
        var listens = 0;
        var order = new ConcurrentQueue<string>();
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listens) == 1) host.Listening.TrySetResult();
                else listeningAgain.TrySetResult();
            },
            Accepted = message => { if (Id(message) == "held") pause.Hold(); },
            StopWaiting = () => waiting.TrySetResult(),
            StopTimedOut = () => timedOut.TrySetResult(),
        }, clock));
        using var unity = await window.AttachAsync(manual: true, "old");
        window.Session.TelemetryReceived += message => order.Enqueue("delivered " + message.Name);
        window.Session.ConnectionStateChanged += snapshot => order.Enqueue(snapshot.State.ToString());
        window.Session.DisplayResetting += () => order.Enqueue("reset");
        await TelemetryAsync(unity, "held");
        await pause.Entered.WaitAsync(Limit);
        var stopping = window.Session.DisconnectAsync();
        await waiting.Task.WaitAsync(Limit);
        clock.ReachDeadline();
        await timedOut.Task.WaitAsync(Limit);

        // Nothing signals "still waiting". Work that crosses the process boundary several times stands in
        // for elapsed progress: a stop that ignored the delivery would publish its terminal state meanwhile.
        for (var i = 0; i < 20; i++) Assert.Equal("Disconnecting", await ReadConnectionStateAsync(window));
        Assert.False(stopping.IsCompleted);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            window.Session.ConnectAsync(new DebugSocketClientOptions { ServerUri = window.UnityUri }));
        Assert.Equal(new[] { "Disconnecting" }, order);

        pause.Release();
        await stopping.WaitAsync(Limit);
        using var current = await window.AttachAsync(manual: true, "new", listeningAgain.Task);
        Assert.Equal(new[] { "Disconnecting", "delivered held", "Disconnected", "reset", "Connecting", "Connected" }, order);
        await TelemetryAsync(current, "new-first");
        await window.WaitForFileAsync("telemetry", "new-first");
        await window.PumpAsync();
        await window.OnUiAsync(vm => Assert.Equal(1, vm.Telemetry.TelemetryCount));
    }

    private static async Task<string> ReadConnectionStateAsync(DebugStudioWindowHarness window)
    {
        using var cli = await window.ConnectCliAsync();
        var response = await ReadHierarchyAsync(cli);
        await cli.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "read complete", CancellationToken.None);
        return response.Hierarchy!.ConnectionState;
    }

    private static async Task CompleteCommandAsync(DebugStudioWindowHarness window, WebSocket unity, string id)
    {
        using var cli = await window.ConnectCliAsync();
        await SendAsync(cli, DebugSocketMessageType.ControlCommandRequest,
            new ControlCommandRequestEnvelopeV1 { RequestId = id, CommandType = "ping", TimeoutMilliseconds = 10000 }, id);
        var request = await ReceiveAsync(unity);
        Assert.Equal(DebugSocketMessageType.DebugCommand, (DebugSocketMessageType)request.MessageType);
        await SendAsync(unity, DebugSocketMessageType.CommandResult,
            new DebugCommandResultEnvelopeV1 { RequestId = id, Success = true, Message = id }, id);
        var reply = await ReceiveAsync(cli);
        Assert.True(DebugSocketProtocol.TryDeserializePayload<ControlCommandResponseEnvelopeV1>(reply, out var response));
        Assert.Equal(ControlCommandRoundtripStatus.Completed, response!.Status);
        Assert.Equal(id, response.CommandResult!.RequestId);
        await cli.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "command complete", CancellationToken.None);
    }
}
