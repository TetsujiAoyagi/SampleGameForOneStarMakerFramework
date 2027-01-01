using System.Collections.Concurrent;
using System.IO;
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
            await Task.WhenAll(WaitForFileAsync(window, "logs", "paused-log"),
                WaitForFileAsync(window, "telemetry", "paused-telemetry"));
            await CompleteCommandAsync(window, old, "paused-command");
            await old.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "old disconnected", CancellationToken.None);
            using var current = await window.AttachAsync(manual: false, "current", nextListener.Task);
            await TelemetryAsync(current, "current-telemetry");
            await WaitForFileAsync(window, "telemetry", "current-telemetry");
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
        var thrown = 0;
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
                if (e.PropertyName != property || Interlocked.Increment(ref thrown) != 1) return;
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
        await Task.WhenAll(WaitForFileAsync(window, "logs", "first-log"),
            WaitForFileAsync(window, "telemetry", "first-telemetry"));
        await CompleteCommandAsync(window, unity, "after-failure");
        await window.Session.DisconnectAsync().WaitAsync(Limit);
        using var current = await window.AttachAsync(manual: true, "second", nextListening.Task);
        await TelemetryAsync(current, "after-display-error");
        await WaitForFileAsync(window, "telemetry", "after-display-error");
        await CompleteCommandAsync(window, current, "after-reconnect");
        await window.PumpAsync();
        await window.OnUiAsync(vm =>
        {
            Assert.Equal("Attached", vm.Session.ConnectionState);
            Assert.Contains("after-display-error", vm.Telemetry.LatestTelemetry);
            Assert.True(thrown >= 2);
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
        }, clock));
        using var old = await window.AttachAsync(manual: true, "old");
        var paused = window.OnUiAsync(_ => display.Hold());
        await display.Entered.WaitAsync(Limit);

        try
        {
            await LogAsync(old, "retained-log");
            await TelemetryAsync(old, "old-telemetry");
            await LogAsync(old, "stale-frame");
            await rejectedInput.Entered.WaitAsync(Limit);
            var stopping = window.Session.DisconnectAsync();
            await stopWaiting.Task.WaitAsync(Limit);
            clock.ReachDeadline();
            await timedOut.Task.WaitAsync(Limit);
            await stopping.WaitAsync(Limit);

            using var current = await window.AttachAsync(manual: true, "new", nextListening.Task);
            rejectedInput.Release();
            await rejected.Task.WaitAsync(Limit);
            await TelemetryAsync(current, "new-first");
            await TelemetryAsync(current, "new-second");
            await WaitForFileAsync(window, "telemetry", "new-second");
            await CompleteCommandAsync(window, current, "new-result");

            display.Release();
            await paused;
            await window.PumpAsync();
            await window.OnUiAsync(vm =>
            {
                Assert.Contains("new", vm.Session.SessionIdentityText);
                Assert.Equal(2, vm.Telemetry.TelemetryCount);
                Assert.Contains("new-second", vm.Telemetry.RecentTelemetry[0]);
                Assert.Contains("new-first", vm.Telemetry.RecentTelemetry[1]);
                Assert.Equal(1, vm.Commands.ResultCount);
                Assert.Contains(vm.LogViewer.VisibleLogs, row => row.Message.Contains("retained-log", StringComparison.Ordinal));
                Assert.DoesNotContain(vm.Session.RecentActivity, line => line.Contains("stale-frame", StringComparison.Ordinal));
            });

            await window.CloseAsync();
            await window.Closed.WaitAsync(Limit);
            Assert.Equal(new[] { "retained-log" }, window.Saved("logs", "message"));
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
    [InlineData("late-hello")]
    [InlineData("welcome-first")]
    public async Task OldTerminalAndLateHelloCannotRollBackCurrentSession(string ordering)
    {
        var lateConnected = ordering == "late-connected";
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        using var pause = new TestPause();
        var clock = new ShutdownTestClock();
        var listeningAgain = Signal();
        var welcome = Signal();
        var stopWaiting = Signal();
        var terminal = Signal();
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
                if (Interlocked.Increment(ref notifications) == 2) connectedNotificationEnded.TrySetResult();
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

            using var current = await window.AttachAsync(manual: true, "new-welcome", listeningAgain.Task);
            pause.Release();
            if (lateConnected)
            {
                await connectedNotificationEnded.Task.WaitAsync(Limit);
                Assert.Single(states.Where(x => x == DebugSocketConnectionState.Connected));
            }
            else await oldIoEnded.Task.WaitAsync(Limit);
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
            await WaitForFileAsync(window, "logs", "history-item-204");
            await old.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "old-session-ended", CancellationToken.None);
            using var current = await window.AttachAsync(manual: false, "replacement", next.Task);
            await LogAsync(current, "after-restart");
            await WaitForFileAsync(window, "logs", "after-restart");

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
                Assert.Contains("replacement", vm.Session.SessionIdentityText);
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
        await window.OpenAsync(false, host => host.Inputs(new()
        {
            Listening = () => host.Listening.TrySetResult(),
            StopWaiting = () => waiting.TrySetResult(),
            IoEnded = () => ended.TrySetResult(),
            WrapSocket = socket => new ObservedSendSocket(socket, (type, _) =>
                type == DebugSocketMessageType.InspectorQuery ? pause.HoldAsync() : Task.CompletedTask),
        }, clock));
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
        pause.Release();
        await ended.Task.WaitAsync(Limit);
        await window.PumpAsync();
        await window.OnUiAsync(vm => Assert.Contains("Faulted", vm.Inspector.Summary));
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

    private static async Task WaitForFileAsync(DebugStudioWindowHarness window, string subdirectory, string id)
    {
        var directory = Path.Combine(window.DirectoryPath, subdirectory);
        using var changed = new SemaphoreSlim(initialCount: 0);
        using var watcher = new FileSystemWatcher(directory, "*.ndjson")
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
        };
        watcher.Changed += (_, _) => changed.Release();
        watcher.Created += (_, _) => changed.Release();
        watcher.EnableRaisingEvents = true;
        using var timeout = new CancellationTokenSource(Limit);
        while (!Directory.EnumerateFiles(directory, "*.ndjson").Any(ContainsId))
            await changed.WaitAsync(timeout.Token);

        bool ContainsId(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(file);
            return reader.ReadToEnd().Contains(id, StringComparison.Ordinal);
        }
    }
}
