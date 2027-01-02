#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Core.Stores;
using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Services;
using DebugStudio.Core.Stores;
using DebugStudio.Export.Writers;
using static DebugStudio.App.Tests.DebugStudioWindowHarness;

namespace DebugStudio.App.Tests;

/// <summary>One failed unsubscription must not keep the rest of the same owner's release from running.</summary>
public sealed class ReleaseFailureTests
{
    [Fact]
    public void EveryStepRunsOnceAndFailuresAreReportedTogether()
    {
        var ran = new List<int>();
        var first = new InvalidOperationException("first");
        var third = new InvalidOperationException("third");
        var error = Assert.Throws<AggregateException>(() => ReleaseSteps.RunAll(
            () => { ran.Add(1); throw first; }, () => ran.Add(2), () => { ran.Add(3); throw third; }, () => ran.Add(4)));
        Assert.Equal(new[] { 1, 2, 3, 4 }, ran);
        Assert.Equal(new Exception[] { first, third }, error.InnerExceptions);
    }

    [Fact]
    public async Task TheLastReleaseIsAwaitedAndItsFailureJoinsTheOthers()
    {
        var first = new InvalidOperationException("first");
        var last = new InvalidOperationException("last");
        var started = 0;
        var end = new TaskCompletionSource();
        var release = ReleaseSteps.RunAllAsync(() => { started++; return new ValueTask(end.Task); }, () => throw first).AsTask();
        Assert.Equal(1, started);
        Assert.False(release.IsCompleted);
        end.SetException(last);
        var error = await Assert.ThrowsAsync<AggregateException>(() => release);
        Assert.Equal(new Exception[] { first, last }, error.InnerExceptions);
    }

    [Fact]
    public async Task SessionReleasesTheTransportAndEveryOtherSubscription()
    {
        var calls = new List<string>();
        var transport = DispatchProxy.Create<ISessionTransport, FailingTransport>();
        ((FailingTransport)transport).Calls = calls;
        var router = CreateRouter(out var stores, out var capabilities);
        var session = new SessionService(transport,
            new(stores.Logs, stores.Hierarchy, stores.Inspector, stores.Telemetry, stores.Commands, capabilities),
            router, new(transport, new CapabilityHandshakeService(), capabilities));
        var subscribed = calls.Where(name => name.StartsWith("add_", StringComparison.Ordinal)).ToArray();
        Assert.Equal(9, subscribed.Length);
        string[] forwarded = [nameof(router.LogReceived), nameof(router.TelemetryReceived), nameof(router.ServiceStatusReceived),
            nameof(router.CommandResultReceived), nameof(router.CapabilityWelcomeReceived), nameof(router.HierarchySnapshotReceived),
            nameof(router.HierarchyDeltaReceived), nameof(router.InspectorDetailReceived)];
        Assert.All(forwarded, name => Assert.NotNull(Member(router, name)));
        calls.Clear();

        var error = await Assert.ThrowsAsync<AggregateException>(async () => await session.DisposeAsync());

        Assert.Equal(FailingTransport.Message, Assert.Single(error.InnerExceptions).Message);
        Assert.Equal(nameof(IAsyncDisposable.DisposeAsync), calls[^1]);
        Assert.Equal(subscribed.Select(name => "remove_" + name["add_".Length..]).Order(), calls.SkipLast(1).Order());
        Assert.All(forwarded, name => Assert.Null(Member(router, name)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PersistenceFlushesAcceptedRecords(bool telemetry)
    {
        var directory = Directory.CreateTempSubdirectory("debugstudio-release-").FullName;
        try
        {
            var router = CreateRouter(out _, out _);
            IAsyncDisposable persistence = telemetry
                ? new TelemetryPersistenceService(router, new RollingTelemetryFileWriter(directory, maxFileSizeBytes: 4096), new())
                : new LogPersistenceService(router, new RollingLogFileWriter(directory, maxFileSizeBytes: 4096));
            if (telemetry) router.RouteTelemetryMessage(new() { Name = "accepted" });
            else router.RouteLogMessage(new() { Message = "accepted" });
            FieldOf(persistence, "_messageRouter").SetValue(persistence, null);

            var error = await Assert.ThrowsAsync<AggregateException>(async () => await persistence.DisposeAsync());
            Assert.IsType<NullReferenceException>(Assert.Single(error.InnerExceptions));

            var line = Assert.Single(Directory.GetFiles(directory).SelectMany(File.ReadAllLines));
            Assert.Contains("accepted", line, StringComparison.Ordinal);
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    private sealed record Stores(LogStore Logs, HierarchyStore Hierarchy, InspectorStore Inspector, TelemetryStore Telemetry,
        CommandStore Commands);

    private static SessionMessageRouter CreateRouter(out Stores stores, out CapabilityStateStore capabilities)
    {
        stores = new(new LogStore(2), new(), new(), new(), new());
        capabilities = new(new CapabilityHandshakeService().LocalSupportedCapabilities);
        return new(stores.Logs, stores.Hierarchy, stores.Inspector, stores.Telemetry, stores.Commands, capabilities,
            new TelemetrySessionAttributesStore().ApplyWelcome);
    }

    private class FailingTransport : DispatchProxy
    {
        internal const string Message = "unsubscribe failed";
        internal List<string> Calls = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            Calls.Add(method!.Name);
            // The first subscription that the session releases.
            if (method.Name == "remove_" + nameof(ISessionTransport.ConnectionStateChanged)) throw new InvalidOperationException(Message);
            return method.ReturnType == typeof(ValueTask) ? ValueTask.CompletedTask : null;
        }
    }
}
