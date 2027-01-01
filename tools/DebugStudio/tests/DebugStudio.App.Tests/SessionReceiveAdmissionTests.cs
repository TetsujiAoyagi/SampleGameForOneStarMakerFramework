using DebugStudio.App.Core.Services;

namespace DebugStudio.App.Tests;

public sealed class SessionReceiveAdmissionTests
{
    [Fact]
    public async Task RetiredAttemptCannotEnterAndExistingWorkDrains()
    {
        var admission = new SessionReceiveAdmission();
        var old = admission.BeginAttempt();
        var delivery = Assert.IsAssignableFrom<IDisposable>(admission.TryEnter(old));
        var drained = admission.Retire(old);

        Assert.True(old.Token.IsCancellationRequested);
        Assert.Null(admission.TryEnter(old));
        Assert.False(drained.IsCompleted);
        delivery.Dispose();
        await drained.WaitAsync(TimeSpan.FromSeconds(5));

        var current = admission.BeginAttempt();
        using var accepted = admission.TryEnter(current);
        Assert.NotNull(accepted);
        Assert.Null(admission.TryEnter(old));
        var shutdown = admission.Close();
        Assert.False(shutdown.IsCompleted);
        Assert.Null(admission.TryEnter(current));
        Assert.Throws<ObjectDisposedException>(() => admission.BeginAttempt());
    }
}
