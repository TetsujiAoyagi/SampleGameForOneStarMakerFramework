using DebugStudio.App.Core.Infrastructure;

namespace DebugStudio.App.Tests;

public sealed class UiNotificationSubscriptionTests
{
    [Fact]
    public void ThrowingDisplayDoesNotPreventLaterWork()
    {
        var dispatcher = new Queue<Action>();
        using var display = new UiNotificationSubscription(dispatcher.Enqueue, capacity: 2);
        using var otherDisplay = new UiNotificationSubscription(dispatcher.Enqueue);
        var shown = new List<string>();

        display.Post(_ => throw new InvalidOperationException("display failed"));
        otherDisplay.Post(_ => shown.Add("other"));
        display.Post(_ => shown.Add("next"));

        Assert.Empty(shown);
        while (dispatcher.TryDequeue(out var work)) work();
        Assert.Equal(new[] { "other", "next" }, shown);
    }

    [Fact]
    public void ResetAndDisposeInvalidateQueuedWork()
    {
        var dispatcher = new Queue<Action>();
        using var display = new UiNotificationSubscription(dispatcher.Enqueue);
        var shown = new List<string>();
        display.Post(_ => shown.Add("old"));
        display.Reset();
        dispatcher.Dequeue()();
        display.Post(valid =>
        {
            shown.Add("current");
            display.Reset();
            Assert.False(valid());
        });
        dispatcher.Dequeue()();
        display.Post(_ => shown.Add("disposed"));
        display.Dispose();
        dispatcher.Dequeue()();
        Assert.Equal(new[] { "current" }, shown);
    }
}
