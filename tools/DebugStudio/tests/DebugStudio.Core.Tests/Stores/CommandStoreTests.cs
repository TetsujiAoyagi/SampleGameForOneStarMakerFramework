using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Models;
using DebugStudio.Core.Stores;

namespace DebugStudio.Core.Tests.Stores;

public sealed class CommandStoreTests
{
    [Fact]
    public void CommandStore_送信開始でPendingを追跡する()
    {
        var store = new CommandStore();
        var command = new DebugCommandEnvelopeV1
        {
            RequestId = "req-1",
            CommandType = "ping",
            PayloadJson = "{}",
        };

        var snapshot = store.TrackPending(command, 1000);

        Assert.Equal(1, snapshot.DispatchCount);
        Assert.Equal(1, snapshot.PendingCount);
        Assert.Single(snapshot.Entries);
        Assert.Equal(CommandDispatchState.Pending, snapshot.Entries[0].State);
    }

    [Fact]
    public void CommandStore_対応するresult到着でPendingが成功完了へ変わる()
    {
        var store = new CommandStore();
        store.TrackPending(new DebugCommandEnvelopeV1
        {
            RequestId = "req-1",
            CommandType = "ping",
            PayloadJson = "{}",
        }, 1000);

        var snapshot = store.AppendResult(new DebugCommandResultEnvelopeV1
        {
            RequestId = "req-1",
            Success = true,
            Message = "ok",
            PayloadJson = "{\"pong\":true}",
        });

        Assert.Equal(0, snapshot.PendingCount);
        Assert.Equal(1, snapshot.ResultCount);
        Assert.Equal(CommandDispatchState.Succeeded, snapshot.Entries[0].State);
        Assert.Contains("ok", snapshot.Entries[0].StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CommandStore_未知requestIdのresultはOrphanedとして残す()
    {
        var store = new CommandStore();

        var snapshot = store.AppendResult(new DebugCommandResultEnvelopeV1
        {
            RequestId = "orphan-result",
            Success = false,
            Message = "no matching request",
            PayloadJson = "{}",
        });

        Assert.Single(snapshot.Entries);
        Assert.Equal(CommandDispatchState.Orphaned, snapshot.Entries[0].State);
        Assert.Equal("orphan-result", snapshot.Entries[0].RequestId);
    }

    [Fact]
    public void CommandStore_timeoutでPendingをTimedOutへ遷移させる()
    {
        var store = new CommandStore();
        store.TrackPending(new DebugCommandEnvelopeV1
        {
            RequestId = "timeout-1",
            CommandType = "slow-command",
            PayloadJson = "{}",
        }, 1000);

        var snapshot = store.ExpirePending(nowUnixTimeMilliseconds: 3000, timeoutMilliseconds: 1000);

        Assert.Equal(0, snapshot.PendingCount);
        Assert.Equal(CommandDispatchState.TimedOut, snapshot.Entries[0].State);
    }

    [Fact]
    public void CommandStore_disconnectでPendingをDisconnectedへ遷移させる()
    {
        var store = new CommandStore();
        store.TrackPending(new DebugCommandEnvelopeV1
        {
            RequestId = "req-1",
            CommandType = "ping",
            PayloadJson = "{}",
        }, 1000);

        var snapshot = store.MarkDisconnected("socket closed", 2000);

        Assert.Equal(0, snapshot.PendingCount);
        Assert.Equal(CommandDispatchState.Disconnected, snapshot.Entries[0].State);
        Assert.Contains("socket closed", snapshot.Entries[0].StatusMessage, StringComparison.OrdinalIgnoreCase);
    }
}
