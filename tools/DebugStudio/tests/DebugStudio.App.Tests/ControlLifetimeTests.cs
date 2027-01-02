#nullable enable

using DebugStudio.App.Core.Composition;
using DebugStudio.App.Core.Infrastructure;

namespace DebugStudio.App.Tests;

public sealed class ControlLifetimeTests
{
    [Fact]
    public async Task Ordered_cleanup_attempts_every_member_once_and_shares_failure()
    {
        var order = new List<string>();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = new OrderedAsyncDisposable(
            new Cleanup(async () => { order.Add("auto-listen"); await release.Task; }),
            new Cleanup(() => { order.Add("control"); throw new InvalidOperationException("control cleanup"); }),
            new Cleanup(() => { order.Add("persistence"); return Task.CompletedTask; }),
            new Cleanup(() => { order.Add("vm"); return Task.CompletedTask; }));
        var first = lifetime.DisposeAsync().AsTask();
        var second = lifetime.DisposeAsync().AsTask();
        Assert.Same(first, second);
        release.SetResult();
        await Assert.ThrowsAsync<AggregateException>(() => first);
        await Assert.ThrowsAsync<AggregateException>(() => lifetime.DisposeAsync().AsTask());
        Assert.Equal(new[] { "auto-listen", "control", "persistence", "vm" }, order);
    }

    [Theory]
    [InlineData("cli")]
    [InlineData("auto-listen")]
    [InlineData("log")]
    [InlineData("telemetry")]
    public async Task Shutdown_continues_to_the_last_release_when_one_step_fails(string failing)
    {
        var order = new List<string>();
        var drained = false;
        var shutdown = new AppShutdown(null, Step("auto-listen"), Step("cli"), Step("log"), Step("telemetry"),
            Step("view-model"), drained: () => drained = true);

        var completion = shutdown.CompleteAsync();
        var savesFailed = failing is "log" or "telemetry";
        // MainWindow reports the failure of a writer and still closes. Communication failures end inside the shutdown.
        if (savesFailed) await Assert.ThrowsAsync<AggregateException>(() => completion);
        else await completion;
        Assert.Equal(new[] { "cli", "auto-listen", "log", "telemetry", "view-model" }, order);
        Assert.Equal(!savesFailed, drained);

        Cleanup Step(string name) => new(() =>
        {
            order.Add(name);
            return name == failing ? Task.FromException(new InvalidOperationException(name)) : Task.CompletedTask;
        });
    }

    [Fact]
    public async Task Shutdown_starts_each_step_after_the_previous_one_has_ended()
    {
        string[] names = ["cli", "auto-listen", "log", "telemetry", "view-model"];
        var order = new List<string>();
        var started = names.ToDictionary(name => name, _ => NewSignal());
        var release = names.ToDictionary(name => name, _ => NewSignal());
        var shutdown = new AppShutdown(null, Step("auto-listen"), Step("cli"), Step("log"), Step("telemetry"), Step("view-model"));

        var completion = shutdown.CompleteAsync();
        for (var index = 0; index < names.Length; index++)
        {
            await started[names[index]].Task.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(names[..(index + 1)], order);
            Assert.False(completion.IsCompleted);
            release[names[index]].SetResult();
        }
        await completion;

        Cleanup Step(string name) => new(() =>
        {
            order.Add(name);
            started[name].SetResult();
            return release[name].Task;
        });

        static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    [Fact]
    public async Task Failures_that_cannot_be_printed_do_not_stop_the_release()
    {
        var order = new List<string>();
        var shutdown = new AppShutdown
        {
            StopDisplay = () => order.Add("display"),
            Log = new Cleanup(() => { order.Add("log"); throw new UnprintableException(); }),
            Telemetry = new Cleanup(() => { order.Add("telemetry"); return Task.CompletedTask; }),
            SharedLifetime = new Cleanup(() => { order.Add("shared"); return Task.CompletedTask; }),
        };
        await shutdown.Begin(() => throw new UnprintableException()).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(new[] { "display", "log", "telemetry", "shared" }, order);
    }

    private sealed class UnprintableException : Exception
    {
        public override string ToString() => throw new InvalidOperationException("cannot be printed");
    }

    private sealed class Cleanup(Func<Task> cleanup) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => new(cleanup());
    }
}
