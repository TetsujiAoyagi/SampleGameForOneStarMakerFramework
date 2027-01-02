using DebugStudio.Contracts.Protocol;
using DebugStudio.Contracts.Schema;
using DebugStudio.Core.Models;
using DebugStudio.Core.Services;
using DebugStudio.Core.Stores;

namespace DebugStudio.Core.Tests;

public sealed class LogRouteTests
{
    [Fact]
    public void WrapPreservesNotificationIdentityAndBothQueryOrders()
    {
        using var logs = new LogStore(2);
        var router = new SessionMessageRouter(logs, new(), new(), new(), new(), new(DebugStudioCapability.None), _ => { });
        var query = new LogQueryService();
        var filter = new LogQueryOptions { Kind = LogEntryKind.Warning, SearchText = " bEtA " };
        var changed = new List<LogStoreSnapshot>();
        var delivered = new List<LogRecord>();
        logs.Changed += snapshot =>
        {
            Assert.Equal(delivered.Count, changed.Count);
            changed.Add(snapshot);
        };
        router.LogReceived += record =>
        {
            Assert.Equal(delivered.Count + 1, changed.Count);
            Assert.Same(changed[^1].LatestRecord, record);
            delivered.Add(record);
        };

        void Send(int level, string message, int count)
        {
            router.RouteLogMessage(new() { LogLevel = level, Message = message, Category = "test" });
            Assert.Equal(count, delivered.Count);
            Assert.Equal(count, changed.Count);
            Assert.Equal(count, changed[^1].TotalReceived);
            Assert.Equal(message, delivered[^1].Message);
        }

        Send(2, "Beta", 1);
        Send(3, "Beta", 2);
        var b = delivered[1];
        Assert.Same(b, Assert.Single(query.Query(logs, filter)));
        Assert.Contains("Warning test: Beta", b.Summary);
        Send(3, "Gamma", 3);
        var c = delivered[2];
        Assert.Equal(new[] { b, c }, logs.GetSnapshot());
        Assert.Equal(new[] { b, c }, logs.QueryLogs(new()).Matches);
        Assert.Equal(new[] { c, b }, query.Query(logs));
        Assert.Same(b, Assert.Single(query.Query(logs, filter)));
        Assert.Empty(query.Query(logs, new() { SearchText = "absent" }));
        Assert.Empty(logs.QueryLogs(new() { TextSearchPattern = " bEtA " }).Matches);
    }
}
