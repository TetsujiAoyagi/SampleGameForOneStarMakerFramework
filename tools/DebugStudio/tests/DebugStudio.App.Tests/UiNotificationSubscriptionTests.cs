using System.Windows.Threading;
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
    public void WorkPostedWhileDrawingIsDrawnBeforeLaterWorkOfOtherSubscriptions()
    {
        var dispatcher = new Queue<Action>();
        using var display = new UiNotificationSubscription(dispatcher.Enqueue);
        using var operation = new UiNotificationSubscription(dispatcher.Enqueue);
        var shown = new List<string>();

        display.Post(_ =>
        {
            shown.Add("pending");
            // A send fails while the pending state is being drawn: the store changes, then the error is reported.
            display.Post(_ => shown.Add("store"));
            operation.Post(_ => shown.Add("error"));
        });

        while (dispatcher.TryDequeue(out var work)) work();
        Assert.Equal(new[] { "pending", "store", "error" }, shown);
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

    [Fact]
    public void ContinuousUpdatesYieldToInputAndStillAdvance()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var display = new UiNotificationSubscription(dispatcher);
        var drawn = 0;
        var drawnBeforeInput = new List<int>();
        void Draw(Func<bool> _)
        {
            // Every redraw finds another message, as it does under a steady stream.
            if (++drawn < 5) display.Post(Draw);
            if (drawn < 3) QueueInput();
        }
        void QueueInput() => dispatcher.BeginInvoke(DispatcherPriority.Input, () => drawnBeforeInput.Add(drawn));

        display.Post(Draw);
        QueueInput();
        DebugStudioStaFixture.PumpDisplay();

        Assert.Equal(new[] { 0, 1, 2 }, drawnBeforeInput);
        Assert.Equal(5, drawn);
    }
}
