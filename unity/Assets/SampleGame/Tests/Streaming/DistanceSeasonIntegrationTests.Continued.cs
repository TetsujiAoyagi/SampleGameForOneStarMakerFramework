#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using SampleGame.InGame.Streaming;
using SampleGame.InGame.World;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.Streaming
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class DistanceSeasonIntegrationTests
    {
        /// <summary>個体の終わりの通知の位置（Removed か CancelCleanedUp。無ければ -1）。</summary>
        private static int EndIndexOf(DistanceWorld world, string identity)
            => Math.Max(IndexOf(world, "Removed:" + identity), IndexOf(world, "CancelCleanedUp:" + identity));

        private static int CountEnds(DistanceWorld world, string identity)
            => world.CountEvents("Removed:" + identity) + world.CountEvents("CancelCleanedUp:" + identity);

        [UnityTest]
        public IEnumerator DeferredRemove_SwitchesWithoutReentry_Continued()
            => Continued.Test(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();

            var cell = DistanceWorld.SpringCell;
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync(
                    "AC1 near",
                    () => world.Director.ContainsScene(cell)
                          && world.Director.GetSceneState(cell) == SceneState.Loading);

                world.Tick(DistanceWorld.FarPoint);
                await world.WaitAsync(
                    "AC1 deferred",
                    Continued.Or(
                        () => world.Director.HasPendingUnload(cell) && world.Backend.RemoveCount == 1,
                        () => world.Backend.RemoveCount == 1 && world.Find(cell) is { IsClosing: true }));
                Continued.Replaced("AC1: 保留の Unload", world.Director.HasPendingUnload(cell), true, false);
                var ended = Continued.Clean(world.Find(cell)!.WhenEnded, cell).Preserve();
                await world.HoldAsync(
                    "AC1 deferred: the Remove waits for the cell's end",
                    () => world.Backend.RemoveReturned(cell) == 0 && world.Backend.AddReturned(cell) == 0);

                gate.TrySetResult();
                await world.WaitAsync(
                    "AC1 released",
                    () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1 && world.Backend.RemoveReturned(cell) == 1);
                await ended;
                Continued.Seen("G2", "セルの終わりの時点で片付いている");
                Continued.Replaced("AC1: Removed の数", world.CountEvents("Removed:" + cell), 1, 0);
                Assert.That(CountEnds(world, cell), Is.EqualTo(1), world.Describe("AC1: the cell ends once"));
                Assert.That(EndIndexOf(world, cell), Is.LessThan(IndexOf(world, "RemoveReturned:" + cell)), world.Describe("AC1: the Remove returned before Removed"));

                Assert.That(world.Director.LastLoadPriorities[cell], Is.EqualTo(0), world.Describe("AC1: distance priority"));

                var summerCreatedBefore = world.CreatedCount(DistanceWorld.SummerOrigin);
                var cellCreatedBefore = world.CreatedCount(cell);
                using var cts = new CancellationTokenSource();
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, cts.Token);
                await world.WaitAsync(
                    "AC1 switch",
                    () => switching.Status != UniTaskStatus.Pending);
                await switching;

                // 旧枝の残件は Summer の最初の生成の直前に記録した値で見る（新しい季節の件数と混ぜない）。
                Assert.That(world.BeforeSummer, Is.Not.Null, world.Describe("AC1: Summer was not created"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC1: old branch remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC1: Summer season issued once"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerOrigin), Is.EqualTo(summerCreatedBefore + 1), world.Describe("AC1: Summer origin"));
                Assert.That(world.Director.IsSceneStable(DistanceWorld.SummerOrigin), Is.True, world.Describe("AC1: Summer origin stable"));
                Assert.That(world.CreatedCount(cell), Is.EqualTo(cellCreatedBefore), world.Describe("AC1: re-entered old cell"));
                Continued.AssertNoOverlap();
                Continued.Seen("G2 G6", "旧い枝の残りが 0 の後に Summer が 1 回始まり、旧いセルを作り直さない");
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        [UnityTest]
        public IEnumerator RepeatedVisits_KeepOnlyLiveTargets_Continued()
            => Continued.Test(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var season = world.Find(DistanceWorld.SpringSeason)!;
            var requestBaseline = world.Director.TrackedRequestCount;
            var liveBaseline = world.Director.LiveGenerationCount;

            bool Settled()
                => !world.Director.ContainsScene(cell)
                   && world.Director.InFlightOperationCount == 0
                   && world.Director.UnloadClaimCount == 0
                   && world.Director.TrackedRequestCount == requestBaseline
                   && world.Director.LiveGenerationCount == liveBaseline
                   && world.Backend.AddReturned(cell) == world.Backend.AddCount
                   && world.Backend.RemoveReturned(cell) == world.Backend.RemoveCount;

            var pendingSeen = 0;
            for (var visit = 0; visit < 100; visit++)
            {
                var scene = "AC5 visit " + visit;
                if (visit % 2 == 0)
                {
                    world.Tick(DistanceWorld.NearPoint);
                    await world.WaitAsync(scene + " ready", () => world.Find(cell) is { IsAvailable: true } && world.Backend.AddReturned(cell) == world.Backend.AddCount);
                    Assert.That(world.Find(cell)!.Parent, Is.SameAs(season), world.Describe(scene + ": the cell is under the branch season"));
                    Assert.That(world.Driver.Controller.Backend.IsLoaded(cell), Is.True, world.Describe(scene + ": loaded while resident"));
                    world.Tick(DistanceWorld.FarPoint);
                }
                else
                {
                    var gate = new UniTaskCompletionSource();
                    var removes = world.Backend.RemoveCount;
                    world.Director.SceneLoadGates[cell] = gate;
                    world.Tick(DistanceWorld.NearPoint);
                    await world.WaitAsync(scene + " loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                    world.Tick(DistanceWorld.FarPoint);
                    await world.WaitAsync(scene + " deferred", Continued.Or(
                        () => world.Director.HasPendingUnload(cell),
                        () => world.Backend.RemoveCount == removes + 1 && world.Find(cell) is { IsClosing: true }));
                    pendingSeen += world.Director.HasPendingUnload(cell) ? 1 : 0;
                    world.Director.SceneLoadGates.Remove(cell);
                    gate.TrySetResult();
                }

                await world.WaitAsync(scene + " settled", Settled);
            }

            Continued.Replaced("AC5: 保留の Unload の回数", pendingSeen, 50, 0);
            Continued.AssertClean("100 回の訪問の後", cell);
            Continued.AssertNoOverlap();
            Continued.Seen("G1 G2", "100 回の Add と Remove が全部決着し、セルが片付いている");
            var held = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = held;
            try
            {
                var addsBefore = world.Backend.AddCount;
                var removesBefore = world.Backend.RemoveCount;
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync("AC5 held loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                for (var tick = 0; tick < 100; tick++)
                {
                    world.Tick(DistanceWorld.FarPoint);
                    await UniTask.Yield(PlayerLoopTiming.Update);
                    Assert.That(world.Backend.RemoveCount - removesBefore, Is.LessThanOrEqualTo(1), world.Describe("AC5 held tick " + tick + ": removes"));
                }

                Assert.That(world.Backend.AddCount - addsBefore, Is.EqualTo(1), world.Describe("AC5 held: one Add"));
                Assert.That(world.Backend.RemoveCount - removesBefore, Is.EqualTo(1), world.Describe("AC5 held: one Remove"));
                Assert.That(world.Backend.AddReturned(cell), Is.EqualTo(addsBefore), world.Describe("AC5 held: unreturned Add"));
                Continued.Replaced("AC5 held: director keeps the in-flight Add", world.Director.InFlightOperationCount > 0, true, false);

                world.Director.SceneLoadGates.Remove(cell);
                held.TrySetResult();
                await world.WaitAsync("AC5 held released", Settled);
            }
            finally
            {
                held.TrySetResult();
            }

            // 再入した個体の生存中は、その個体が backend の親の下で読める。
            world.Tick(DistanceWorld.NearPoint);
            await world.WaitAsync("AC5 reentered", () => world.Find(cell) is { IsAvailable: true });
            await world.HoldAsync("AC5 reentered alive", () => world.Driver.Controller.Backend.IsLoaded(cell));
            world.Tick(DistanceWorld.FarPoint);
            await world.WaitAsync("AC5 reentered settled", Settled);
            Continued.AssertClean("最後", cell);
            Continued.Seen("G1 G2", "止めたロードの間の Remove と、再入の後の Remove も決着し、片付いている");
        });

        [UnityTest]
        public IEnumerator ParentExit_WaitsForLoadingCell_Continued()
            => Continued.Test(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync("AC4 loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);

                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await world.WaitAsync("AC11(a) remove issued", () => world.RemoveCalls == 1);
                await world.HoldAsync(
                    "AC11(a) the season Remove waits for the cell",
                    () => switching.Status == UniTaskStatus.Pending
                          && world.CountEvents("Removed:" + DistanceWorld.SpringSeason) == 0
                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0
                          && world.Director.ContainsScene(cell));

                var seasonEnded = Continued.Clean(world.Find(DistanceWorld.SpringSeason)!.WhenEnded, DistanceWorld.SpringSeason, DistanceWorld.SpringLighting, DistanceWorld.SpringOrigin, cell).Preserve();
                gate.TrySetResult();
                await world.WaitAsync("AC4 switched", () => switching.Status != UniTaskStatus.Pending);
                await switching;
                Continued.Replaced("AC4: cell removed once", world.CountEvents("Removed:" + cell), 1, 0);
                Assert.That(CountEnds(world, cell), Is.EqualTo(1), world.Describe("AC4: the cell ends once"));
                Assert.That(EndIndexOf(world, cell), Is.GreaterThanOrEqualTo(0));
                Assert.That(EndIndexOf(world, DistanceWorld.SpringLighting), Is.GreaterThanOrEqualTo(0));
                var seasonRemoved = IndexOf(world, "Removed:" + DistanceWorld.SpringSeason);
                Assert.That(EndIndexOf(world, cell), Is.LessThan(seasonRemoved), world.Describe("AC11(a): the cell ends before the season"));
                Assert.That(IndexOf(world, "Removed:" + DistanceWorld.SpringLighting), Is.LessThan(seasonRemoved), world.Describe("AC11(a): Lighting ends before the season"));
                Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("AC11(a): one Remove"));
                Assert.That(world.AtRemoveReturn!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC11(a): branch at the Remove return"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC4: branch remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC4: Summer once"));
                await seasonEnded;
                Continued.Seen("G2 G5", "セルと Lighting が季節より先に終わり、季節の終わりの時点で枝が片付いている");
            }
            finally
            {
                gate.TrySetResult();
            }
        });
    }
}
