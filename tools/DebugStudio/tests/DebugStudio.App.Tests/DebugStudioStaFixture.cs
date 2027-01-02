using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DebugStudio.App.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class DebugStudioStaCollection : ICollectionFixture<DebugStudioStaFixture>
{
    public const string Name = "DebugStudio application and Dispatcher";
}

public sealed class DebugStudioStaFixture : IAsyncLifetime
{
    private DebugStudioStaHost? _host;

    // Child tests create their own Application.Run host. The parent fixture is lazy so the
    // single-test child does not instantiate a second Application in its AppDomain.
    internal DebugStudioStaHost Host => _host ??= new DebugStudioStaHost(ownsApplicationLoop: false);
    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (_host is not { } host) return;

        await host.QueueAsync(app => { app.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Background); });
        await host.JoinAsync();
        Console.WriteLine("DebugStudio shared fixture Dispatcher ended.");
        var evidenceRoot = Environment.GetEnvironmentVariable("DEBUGSTUDIO_R4_EVIDENCE");
        if (!string.IsNullOrWhiteSpace(evidenceRoot))
        {
            Directory.CreateDirectory(evidenceRoot);
            File.WriteAllText(Path.Combine(evidenceRoot, "shared-dispatcher-ended.txt"),
                $"Dispatcher.Run returned and STA joined at {DateTimeOffset.UtcNow:O}.");
        }
    }

    internal static void PumpDisplay()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
}

internal sealed class DebugStudioStaHost
{
    internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);
    private readonly TaskCompletionSource<App> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Thread _sta;
    internal (int Run, int Environment) ExitCodes { get; private set; }
    internal bool Ended => Ending.IsCompleted;
    internal Task Ending => _ended.Task;
    /// <summary>Runs on the STA as soon as Application.Run has returned. Set it before the App is created.</summary>
    internal Action? RunReturned { get; set; }

    internal DebugStudioStaHost(bool ownsApplicationLoop, Func<App>? create = null)
    {
        _sta = new Thread(() =>
        {
            try
            {
                var app = create?.Invoke() ?? new App { SkipAutomaticWindow = true, ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.InitializeComponent();
                _ready.SetResult(app);
                if (ownsApplicationLoop)
                {
                    var run = app.Run();
                    RunReturned?.Invoke();
                    ExitCodes = (run, Environment.ExitCode);
                }
                else Dispatcher.Run();
                _ended.SetResult();
            }
            catch (Exception ex)
            {
                _ready.TrySetException(ex);
                _ended.TrySetException(ex);
            }
        }) { IsBackground = true, Name = "DebugStudio test STA" };
        _sta.SetApartmentState(ApartmentState.STA);
        _sta.Start();
    }

    internal async Task<T> QueueAsync<T>(Func<App, T> action)
    {
        var app = await _ready.Task.WaitAsync(Limit);
        return await app.Dispatcher.InvokeAsync(() => action(app)).Task.WaitAsync(Limit);
    }

    internal Task QueueAsync(Action<App> action) => QueueAsync(app => { action(app); return true; });

    internal async Task JoinAsync()
    {
        await _ended.Task.WaitAsync(Limit);
        Assert.True(_sta.Join(Limit));
    }
}
