#nullable enable

using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DebugStudio.Wpf.Shell.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ShellStaCollection : ICollectionFixture<ShellStaFixture>
{
    public const string Name = "Shell Dispatcher";
}

/// <summary>
/// One plain WPF Application on its own STA. The host of App.Tests creates the product App, and this project
/// must show that the Shell works without it.
/// </summary>
public sealed class ShellStaFixture : IAsyncLifetime
{
    internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Thread _sta;

    public ShellStaFixture()
    {
        _sta = new Thread(() =>
        {
            try
            {
                _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                _ready.SetResult(Dispatcher.CurrentDispatcher);
                Dispatcher.Run();
                _ended.SetResult();
            }
            catch (Exception ex)
            {
                _ready.TrySetException(ex);
                _ended.TrySetException(ex);
            }
        }) { IsBackground = true, Name = "Shell test STA" };
        _sta.SetApartmentState(ApartmentState.STA);
        _sta.Start();
    }

    public Task InitializeAsync() => _ready.Task.WaitAsync(Limit);

    internal async Task<T> OnStaAsync<T>(Func<T> action) =>
        await (await _ready.Task.WaitAsync(Limit)).InvokeAsync(action).Task.WaitAsync(Limit);

    internal Task OnStaAsync(Action action) => OnStaAsync(() => { action(); return true; });

    /// <summary>Lets layout, binding and the docking control finish everything queued so far.</summary>
    internal Task PumpAsync() => OnStaAsync(() =>
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    });

    public async Task DisposeAsync()
    {
        await OnStaAsync(() => Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Background));
        await _ended.Task.WaitAsync(Limit);
        Assert.True(_sta.Join(Limit));
        Console.WriteLine("Shell fixture Dispatcher ended.");
        var evidenceRoot = Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_EVIDENCE");
        if (string.IsNullOrWhiteSpace(evidenceRoot)) return;
        Directory.CreateDirectory(evidenceRoot);
        File.WriteAllText(Path.Combine(evidenceRoot, "shell-dispatcher-ended.txt"),
            $"Dispatcher.Run returned and STA joined at {DateTimeOffset.UtcNow:O}.");
    }
}
