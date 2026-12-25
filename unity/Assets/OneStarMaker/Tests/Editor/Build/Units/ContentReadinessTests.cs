#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;
using H = OneStarMaker.Tests.Editor.Build.Units.UnitDemandHarness;
using Kind = OneStarMaker.Runtime.ContentResolution.ContentReadiness.FailureKind;
using Status = OneStarMaker.Runtime.ContentResolution.ContentReadiness.Status;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    public sealed class ContentReadinessTests
    {
        private static readonly string[] Bootstrap = { "common", "boot" };
        private static readonly string[] AllUnits = { "common", "boot", "group", "u2", "u1" };
        private const int TimeoutMs = 30000;

        [Test]
        public Task NoUnitSession_IsReadyWithoutSupply() => F.WithAsync(async f =>
        {
            ContentDirectorySession? session = null;
            var readiness = new ContentReadiness(() => session);
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            AssertImmediateReady(readiness, canceled.Token);

            var path = Path.Combine(f.Root, "purpose");
            Directory.CreateDirectory(path);
            var native = new OverlayRegistrationFixture.LayerNative("purpose", f.Log)
            {
                Root = f.NewRoot("purpose", new[] { F.Entry("Plain", BuildContentKind.Object, "b1000000000000000000000000000001") }),
            };
            session = ContentDirectorySession.Register(path, "purpose", F.Target, native);
            try
            {
                Assert.That(session.Supply, Is.Null);
                var before = f.Log.ToArray();
                AssertImmediateReady(readiness, canceled.Token);
                Assert.That(f.Log, Is.EqualTo(before));
            }
            finally { await session.CloseAsync(); }
        });

        [Test, Timeout(TimeoutMs)]
        public Task EnsureAll_RegistersEveryUnitInIndexOrder_AndLaterRequestsStayLocal() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var readiness = Readiness(h);
            AssertReady(await readiness.EnsureAllAsync(default));
            Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(AllUnits));
            Assert.That(h.Supply.Records.SelectMany(x => x.Units), Is.EqualTo(AllUnits.Skip(2)));

            var opens = h.Origin.OpenedSnapshot();
            var queries = h.Origin.Queries.ToArray();
            foreach (var root in h.Session.VerifiedUnits.Index.Units.SelectMany(unit => unit.Roots))
            {
                if (string.Equals(root.kind, "scene", StringComparison.OrdinalIgnoreCase))
                    await h.Loader.LoadSceneAsync(new ContentRequest(root.logicalKey, ContentKind.Scene, root.representation));
                else
                    await h.Loader.LoadAssetAsync<Texture2D>(
                        new ContentRequest(root.logicalKey, ContentKind.Object, root.representation), AssetOwner.App);
            }
            AssertReady(await readiness.EnsureAllAsync(default));
            Assert.That(h.Origin.OpenedSnapshot(), Is.EqualTo(opens));
            Assert.That(h.Origin.Queries, Is.EqualTo(queries));
            Assert.That(h.Supply.Records, Has.Count.EqualTo(3));
        }, Bootstrap);

        [TestCase("Unavailable", Kind.Unreachable)]
        [TestCase("NotFound", Kind.NotFound)]
        [TestCase("WrongManifest", Kind.Integrity)]
        [Timeout(TimeoutMs)]
        public Task EnsureAll_ReturnsFailureKind_AndStopsAtTheFirstFailure(string behavior, Kind expected) => H.WithAsync(async h =>
        {
            StartWithFault(h, behavior);
            H.ExpectRequestFailureLine();
            var result = await Readiness(h).EnsureAllAsync(default);
            await DrainFailureLogAsync(h);

            AssertFailure(result, expected);
            Assert.That(result.Failure, Is.TypeOf<ContentUnitSupplyException>());
            Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(Bootstrap));
            Assert.That(h.Supply.Records.Single().Units, Is.EqualTo(new[] { "group" }));
            Assert.That(h.Origin.Queries, Does.Not.Contain(F.Identity("u2")));
            Assert.That(h.Origin.OpenedSnapshot().Any(ContentOf("u2")), Is.False);
        }, Bootstrap);

        [Test, Timeout(TimeoutMs)]
        public Task EnsureAll_SucceedsAfterTheOriginIsRepaired() => H.WithAsync(async h =>
        {
            var origin = StartWithFault(h, "Unavailable");
            var readiness = Readiness(h);
            H.ExpectRequestFailureLine();
            AssertFailure(await readiness.EnsureAllAsync(default), Kind.Unreachable);
            await DrainFailureLogAsync(h);

            origin.Answers.Clear();
            AssertReady(await readiness.EnsureAllAsync(default));
            Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(AllUnits));
        }, Bootstrap);

        [Test, Timeout(TimeoutMs)]
        public Task EnsureAll_ReturnsOther_WhenBudgetCannotHoldAllUnits() => H.WithAsync(async h =>
        {
            var kept = new[] { "common", "boot", "group" };
            var budget = new[] { "installed", "staging", "tombstone", "indexes" }
                .Select(area => Path.Combine(h.Fixture.CacheRoot, area))
                .Where(Directory.Exists)
                .SelectMany(path => Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                .Sum(path => new FileInfo(path).Length);
            h.Start(kept, budget: budget);
            H.ExpectRequestFailureLine(2);
            var readiness = Readiness(h);

            for (var attempt = 0; attempt < 2; attempt++)
            {
                var result = await readiness.EnsureAllAsync(default);
                AssertFailure(result, Kind.Other);
                Assert.That(result.Failure, Is.TypeOf<ContentUnitSupplyException>());
                Assert.That(result.Failure!.Message, Does.Contain("BudgetUnsatisfied"));
                Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(kept));
            }
            await DrainFailureLogAsync(h);
        }, new[] { "group" });

        [Test, Timeout(TimeoutMs)]
        public Task Cancel_StopsOnlyTheWait_AndTheNextCallContinues() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var readiness = Readiness(h);
            var hold = h.Supply.InstallHoldForTest();
            try
            {
                using var caller = new CancellationTokenSource();
                var pending = readiness.EnsureAllAsync(caller.Token).AsTask();
                await hold.Reached;
                caller.Cancel();
                var canceled = await pending;
                Assert.That(canceled.Status, Is.EqualTo(Status.Canceled));
                Assert.That(canceled.FailureKind, Is.EqualTo(Kind.None));
                Assert.That(canceled.Failure, Is.Null);
                Assert.That(h.Supply.IsStopped, Is.False);
            }
            finally { hold.Release(); }

            await h.Supply.WhenWorkerDoneAsync();
            Assert.That(h.Supply.Records.Single().State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded));
            Assert.That(h.Session.HasUnit("group"), Is.True);
            var groupOpens = h.Origin.OpenedSnapshot().Count(ContentOf("group"));
            Assert.That(groupOpens, Is.Positive);
            AssertReady(await readiness.EnsureAllAsync(default));
            Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(AllUnits));
            Assert.That(h.Origin.OpenedSnapshot().Count(ContentOf("group")), Is.EqualTo(groupOpens));
        }, Bootstrap);

        [Test, Timeout(TimeoutMs)]
        public Task EnsureAll_FetchesAfterThePrefetchHalted() => H.WithAsync(async h =>
        {
            var origin = StartWithFault(h, "Unavailable");
            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();

            var failed = h.Supply.Records.Single();
            Assert.That(failed.Kind, Is.EqualTo(ContentUnitSupplyBatchKind.Prefetch));
            Assert.That(failed.State, Is.EqualTo(ContentUnitSupplyBatchState.Failed));
            Assert.That(failed.RegisterCalls, Is.Zero);
            Assert.That(failed.SectionMs, Is.Null);

            origin.Answers.Clear();
            AssertReady(await Readiness(h).EnsureAllAsync(default));
            Assert.That(h.Supply.Records.Skip(1).Select(x => x.Kind), Is.All.EqualTo(ContentUnitSupplyBatchKind.Request));
            Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(AllUnits));
        }, Bootstrap);

        [Test, Timeout(TimeoutMs)]
        public Task EnsureAll_WaitsBehindARunningPrefetch() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var gate = h.Origin.Gate(ContentOf("group"));
            ContentUnitStartup.StartPrefetch(h.Session);
            await gate.Blocked;

            var pending = Readiness(h).EnsureAllAsync(default).AsTask();
            Assert.That(pending.IsCompleted, Is.False);
            gate.Release();

            AssertReady(await pending);
            var records = h.Supply.Records;
            Assert.That(records[0].Kind, Is.EqualTo(ContentUnitSupplyBatchKind.Prefetch));
            Assert.That(records[0].State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded));
            var request = records.First(x => x.Kind == ContentUnitSupplyBatchKind.Request);
            Assert.That(request.Number, Is.GreaterThan(records[0].Number));
            Assert.That(request.Units, Is.EqualTo(new[] { "group" }));
            Assert.That(request.DeliveredBytes, Is.Zero);
        }, Bootstrap);

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public Task StoppedSupply_IsFailedStopped_NotCanceled(bool allRegistered) => H.WithAsync(h =>
        {
            h.Start(allRegistered ? AllUnits : Bootstrap);
            h.Supply.Stop();
            return AssertStopped(h);
        });

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public Task StopWhileWaiting_ReturnsStopped_UnlessCallerCanceledFirst(bool callerFirst) => H.WithAsync(async h =>
        {
            h.Start(AllUnits.Take(4).ToArray());
            var gate = h.Origin.Gate(ContentOf("u1"));
            using var caller = new CancellationTokenSource();
            var pending = Readiness(h).EnsureAllAsync(caller.Token).AsTask();
            await gate.Blocked;

            if (callerFirst) caller.Cancel();
            h.Supply.Stop();
            var result = await pending;
            if (callerFirst)
            {
                Assert.That(result.Status, Is.EqualTo(Status.Canceled));
                Assert.That(result.FailureKind, Is.EqualTo(Kind.None));
                Assert.That(result.Failure, Is.Null);
            }
            else
            {
                AssertFailure(result, Kind.Stopped);
                Assert.That(result.Failure, Is.InstanceOf<OperationCanceledException>());
            }
        }, new[] { "group", "u2" });

        [Test, Timeout(TimeoutMs)]
        public Task EnsureAll_AddsTheRestAfterTheOverlay() => H.WithAsync(async h =>
        {
            const string overlay = "readiness-overlay";
            var f = h.Fixture;
            var path = Path.Combine(f.Root, "overlay");
            Directory.CreateDirectory(path);
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            try
            {
                root.Initialize(overlay, F.Target,
                    new[] { F.Entry("ReadinessOverlay", BuildContentKind.Object, "c2000000000000000000000000000001") },
                    new BuildContentDeclaration("purpose", "Full", Array.Empty<KeyValuePair<string, string>>()),
                    new BuildContentOverlayBase(F.Set, F.Revision, F.Target, f.IndexSha, "purpose", overlay, F.UnityVersion));
                f.Natives[overlay] = new OverlayRegistrationFixture.LayerNative("overlay", f.Log) { Root = root };
                h.Start(Bootstrap);
                Assert.That(h.Session.AppendOverlayInSection(path, overlay).Failure, Is.Null);

                AssertReady(await Readiness(h).EnsureAllAsync(default));
                var expected = Bootstrap.Select(F.Identity).Append(overlay).Concat(AllUnits.Skip(2).Select(F.Identity));
                Assert.That(h.Session.LedgerSnapshot(), Is.EqualTo(expected));
            }
            finally
            {
                try { await h.CloseAsync(); }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
        }, Bootstrap);

        private static ScriptedUnitOrigin StartWithFault(H h, string behavior)
        {
            var origin = new ScriptedUnitOrigin(h.Origin);
            origin.Answers[F.Identity("group")] = behavior;
            h.Start(Bootstrap, origins: new IContentOrigin[] { origin });
            return origin;
        }

        private static async Task DrainFailureLogAsync(H h)
        {
            // 失敗した要求は、worker が報告を main thread に渡す前に待ち手を完了する。
            await h.Supply.WhenWorkerDoneAsync();
            await H.FlushMainAsync();
        }

        private static ContentReadiness Readiness(H h) => new(() => h.Session);

        private static Func<string, bool> ContentOf(string unit)
            => path => path.StartsWith(F.Identity(unit) + "/content/", StringComparison.Ordinal);

        private static void AssertImmediateReady(ContentReadiness readiness, CancellationToken token)
        {
            var task = readiness.EnsureAllAsync(token);
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            AssertReady(task.GetAwaiter().GetResult());
        }

        private static void AssertReady(ContentReadiness.Result result)
        {
            Assert.That(result.Status, Is.EqualTo(Status.Ready), result.Failure?.ToString());
            Assert.That(result.FailureKind, Is.EqualTo(Kind.None));
            Assert.That(result.Failure, Is.Null);
        }

        private static void AssertFailure(ContentReadiness.Result result, Kind kind)
        {
            Assert.That(result.Status, Is.EqualTo(Status.Failed));
            Assert.That(result.FailureKind, Is.EqualTo(kind));
        }

        private static async Task AssertStopped(H h)
            => AssertFailure(await Readiness(h).EnsureAllAsync(default), Kind.Stopped);
    }
}
