#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.Rendering.Vfx;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using SampleGame.InGame.Streaming;
using SampleGame.InGame.World;
using UnityEngine;
using UnityEngine.TestTools;
using DistanceWorld = OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.DistanceWorld;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.Streaming
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class MajorEventDriverTests
    {
        [UnityTest]
        public IEnumerator CompletionDuringLoading_EndsAndUnloadsOnce_Continued()
            => Continued.Test(async () =>
        {
            var f = await CreateFixtureAsync();
            var load = new UniTaskCompletionSource();
            var unload = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = load;
            f.UnloadGates[EventId] = unload;
            try
            {
                f.Driver.Request(EventId, false);
                await WaitAsync(() => f.Director.ContainsScene(EventId) && f.Director.GetSceneState(EventId) == SceneState.Loading);
                var instance = f.Scenes.Find(EventId)!;
                var ended = Continued.Clean(instance.WhenEnded, EventId).Preserve();

                Notify(f, EventId);
                Notify(f, EventId);
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Ending));
                Assert.That(f.Scenes.RemovedInstances, Is.EqualTo(new[] { instance }));

                load.TrySetResult();
                await WaitAsync(Continued.Or(() => instance.HasReachedReady, () => SceneLedger.UnloadStartedCount(EventId) == 1));
                Continued.Replaced("Event が Ready に達した", instance.HasReachedReady, true, false);
                await HoldAsync(() => f.Driver.State == MajorEventDriverState.Ending);

                unload.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
                await Within(ended);
                Continued.AssertClean("Idle", EventId);
                Assert.That(f.Scenes.RemovedInstances, Has.Count.EqualTo(1));
                Continued.Seen("G2 G4", "Event の終わりの時点で、hook の対と実体が 1 回ずつ片付いている");
            }
            finally
            {
                load.TrySetResult();
                unload.TrySetResult();
            }
        });

        [UnityTest]
        public IEnumerator TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds_Continued()
            => Continued.Test(async () =>
        {
            var f = await CreateFixtureAsync();
            var load = new UniTaskCompletionSource();
            var unload = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = load;
            f.UnloadGates[EventId] = unload;
            try
            {
                f.Driver.Request(EventId, false);
                await WaitAsync(() => f.Director.ContainsScene(EventId) && f.Director.GetSceneState(EventId) == SceneState.Loading);
                var instance = f.Scenes.Find(EventId)!;
                var ended = Continued.Clean(instance.WhenEnded, EventId).Preserve();
                // ロード中の個体を外から外す（Ready の後に外れる）。
                var removal = Continued.Clean(f.Scenes.Remove(instance), EventId).Preserve();
                Assert.That(f.Driver.State, Is.Not.EqualTo(MajorEventDriverState.Idle));
                Assert.That(f.Driver.Request(EventId, false), Is.Not.EqualTo(MajorEventRequestResult.Accepted));

                load.TrySetResult();
                await WaitAsync(Continued.Or(() => instance.HasReachedReady, () => SceneLedger.UnloadStartedCount(EventId) == 1));
                Continued.Replaced("Event が Ready に達した", instance.HasReachedReady, true, false);
                await HoldAsync(() => f.Driver.State != MajorEventDriverState.Idle && instance.WhenEnded.Status == UniTaskStatus.Pending);
                Assert.That(f.Driver.Request(EventId, false), Is.Not.EqualTo(MajorEventRequestResult.Accepted));

                unload.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
                await Within(ended);
                Continued.AssertClean("Idle", EventId);
                await Within(removal);
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(2));
                Continued.AssertNoOverlap();
                Continued.Seen("G2 G6", "Event が片付いた後に、次の要求が受理される");
            }
            finally
            {
                load.TrySetResult();
                unload.TrySetResult();
            }
        });
    }
}
