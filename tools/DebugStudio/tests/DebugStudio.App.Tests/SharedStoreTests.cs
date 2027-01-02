using System.IO;
using System.Net.WebSockets;
using System.Text.Json;
using DebugStudio.App.Core.Services;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Models;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

[Collection(DebugStudioStaCollection.Name)]
public sealed class SharedStoreTests(DebugStudioStaFixture fixture)
{
    private static readonly TimeSpan Limit = DebugStudioStaHost.Limit;

    [Fact]
    public async Task ReconnectSharesReceivedStateAcrossDisplayCliExportAndPersistence()
    {
        await using var window = new DebugStudioWindowHarness(fixture.Host);
        var nextListener = Signal();
        var listeners = 0;
        await window.OpenAsync(true, host => host.Inputs(new()
        {
            Listening = () =>
            {
                if (Interlocked.Increment(ref listeners) == 1) host.Listening.TrySetResult();
                else nextListener.TrySetResult();
            },
        }));
        using var old = await AttachNamedAsync(window, "old", window.Listening.Task);
        await window.PumpAsync();
        using var display = new TestPause();
        var paused = window.OnUiAsync(_ => display.Hold());
        await display.Entered.WaitAsync(Limit);
        try
        {
            await SendPairAsync(window, old, "old", 1);
            await old.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "reconnect", CancellationToken.None);
            using var current = await AttachNamedAsync(window, "current", nextListener.Task);
            await SendPairAsync(window, current, "current", 2);
            await SendSampleAsync(current, "late-sample", "old", 3);
            var received = Signal();
            void OnHierarchy(HierarchySnapshotEnvelopeV1 value)
            {
                if (value.Revision == 7) received.TrySetResult();
            }
            window.Session.HierarchySnapshotReceived += OnHierarchy;
            try
            {
                await SendAsync(current, DebugSocketMessageType.HierarchySnapshot, new HierarchySnapshotEnvelopeV1
                {
                    Revision = 7,
                    Nodes =
                    [
                        new() { NodeId = 42, TraversalIndex = 0, Name = "Root", TypeName = "GameObject" },
                        new() { NodeId = 11, TraversalIndex = 1, Name = "First", TypeName = "GameObject" },
                        new() { NodeId = 55, TraversalIndex = 2, Name = "Second", TypeName = "GameObject" },
                    ],
                });
                await received.Task.WaitAsync(Limit);
            }
            finally { window.Session.HierarchySnapshotReceived -= OnHierarchy; }
            Assert.False(paused.IsCompleted);
            Assert.Equal(new[] { "current", "old" }, window.TelemetryStore.GetTelemetrySnapshot().Select(x => x.SessionId));
            Assert.Equal(new[] { "old-log", "current-log" }, window.LogStore.GetSnapshot().Select(x => x.Message));
            display.Release();
            await paused;
            await window.PumpAsync();
            await window.OnUiAsync(vm =>
            {
                Assert.Equal("Unity: current-unity / Session: current", vm.Session.SessionIdentityText);
                Assert.Equal(new[] { "old-log", "current-log" }, vm.LogViewer.VisibleLogs.Select(x => x.Message));
                Assert.Collection(vm.Telemetry.RecentTelemetry,
                    row => Assert.Contains("late-sample", row), row => Assert.Contains("current-sample", row));
                Assert.Equal(new[] { 42L, 11L, 55L }, vm.Hierarchy.Nodes.Select(x => x.NodeId));
                // 先頭でも末尾でもないノードを選び、CLI の読取りが選択を動かす誤りと選択で応答を絞る誤りを見分ける。
                vm.Hierarchy.SelectedNode = vm.Hierarchy.Nodes[1];
            });
            Assert.Equal(11, window.HierarchyStore.GetSnapshotState().SelectedNodeId);
            using (var cli = await window.ConnectCliAsync())
            {
                var response = await ReadHierarchyAsync(cli);
                Assert.Equal("ok", response.Status);
                Assert.Equal(7, response.Hierarchy!.Revision);
                Assert.Equal(new[] { 42L, 11L, 55L }, response.Hierarchy.Nodes.Select(x => x.NodeId));
                await cli.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
            }
            await window.PumpAsync();
            await window.OnUiAsync(vm => Assert.Equal(11, vm.Hierarchy.SelectedNode!.NodeId));
            Assert.Equal(11, window.HierarchyStore.GetSnapshotState().SelectedNodeId);
            await CheckExportsAsync(window);
            await window.CloseAsync();
            await window.Closed.WaitAsync(Limit);
            await window.WritersDrained.Task.WaitAsync(Limit);
            AssertSavedExactly(window.DirectoryPath, ["log old-log", "telemetry old-sample", "log current-log",
                "telemetry current-sample", "telemetry late-sample"]);
            Assert.Collection(ReadRecords(window.DirectoryPath, "telemetry"),
                row => CheckSample(row, "old-sample", "old"),
                row => CheckSample(row, "current-sample", "current"),
                row => CheckSample(row, "late-sample", "old"));
        }
        finally { display.Release(); }
    }

    /// <summary>接続先の名前と SessionId に別の値を送り、表示の取り違えを見分けられるようにする。</summary>
    private static async Task<WebSocket> AttachNamedAsync(DebugStudioWindowHarness window, string id, Task listening)
    {
        var socket = await window.AttachAsync(false, sessionId: null, listening);
        var welcomed = Signal();
        void OnWelcome(CapabilityHandshakeWelcomeEnvelopeV1 message)
        {
            if (message.SessionId == id) welcomed.TrySetResult();
        }
        window.Session.CapabilityWelcomeReceived += OnWelcome;
        try
        {
            var hello = await ReceiveAsync(socket);
            Assert.Equal(DebugSocketMessageType.CapabilityHello, (DebugSocketMessageType)hello.MessageType);
            await SendAsync(socket, DebugSocketMessageType.CapabilityWelcome, new CapabilityHandshakeWelcomeEnvelopeV1
            {
                SessionId = id, ServerName = id + "-unity", SelectedSchemaVersion = 1,
                BuildVersion = id + "-build", Platform = id + "-platform", DeviceModel = id + "-device",
                OsVersion = id + "-os", EngineVersion = id + "-engine",
                NegotiatedCapabilities = DebugStudioCapability.DebugCommand | DebugStudioCapability.CommandResult |
                    DebugStudioCapability.InspectorQuery | DebugStudioCapability.InspectorDetail,
            });
            await welcomed.Task.WaitAsync(Limit);
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
        finally { window.Session.CapabilityWelcomeReceived -= OnWelcome; }
    }

    private static async Task SendPairAsync(DebugStudioWindowHarness window, WebSocket socket, string id, int time)
    {
        await SendAsync(socket, DebugSocketMessageType.Log, new LogEnvelopeV1
        {
            SchemaVersion = 1, Message = id + "-log", Category = "shared", LogLevel = 2,
            TimestampUnixTimeMilliseconds = 1700000000000L + time,
        });
        await SendSampleAsync(socket, id + "-sample", id, time);
        await Task.WhenAll(window.WaitForFileAsync("logs", id + "-log"),
            window.WaitForFileAsync("telemetry", id + "-sample"));
    }

    private static Task SendSampleAsync(WebSocket socket, string name, string id, int time) =>
        SendAsync(socket, DebugSocketMessageType.Telemetry, new DebugTelemetryEnvelopeV1
        {
            Name = name, Kind = "sample", SessionId = id,
            EndTimestampUtcTicks = DateTimeOffset.FromUnixTimeMilliseconds(1700000000000L + time).UtcTicks,
        });

    private static async Task CheckExportsAsync(DebugStudioWindowHarness window)
    {
        var logs = Assert.IsType<LogExportService>(Member(window.ViewModel.LogViewer, "_logExportService"));
        var telemetry = Assert.IsType<TelemetryExportService>(Member(window.ViewModel.Telemetry, "_telemetryExportService"));
        var root = window.DirectoryPath;
        await logs.ExportAsync(Path.Combine(root, "explicit-logs", "logs.ndjson"), new LogFilterCriteria());
        Assert.Equal(new[] { "old-log", "current-log" }, window.Saved("explicit-logs", "message"));

        await telemetry.ExportAsync(Path.Combine(root, "explicit-samples", "samples.ndjson"));
        Assert.Collection(ReadRecords(root, "explicit-samples"),
            row => CheckSample(row, "current-sample", "current"),
            row => CheckSample(row, "late-sample", "old"));
    }

    private static void CheckSample(JsonElement row, string name, string id)
    {
        Assert.Equal(name, row.GetProperty("name").GetString());
        Assert.Equal(id, row.GetProperty("sessionId").GetString());
        Assert.Equal(id + "-build", row.GetProperty("buildVersion").GetString());
    }
}
