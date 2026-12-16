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

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 実 SceneDirector の状態機械と Game の季節切替を、同じイベント列で照合する。
    /// Unity Scene の I/O だけを TestableSceneDirector で差し替え、辞書・状態遷移・合流・通知は本番の経路を通す。
    /// 待ちはシグナルと有限のフレーム上限で行い、時間で待たない。
    /// </summary>
    [TestFixture]
    public sealed class DistanceSeasonIntegrationTests : DistanceSeasonTestHost
    {
        /// <summary>
        /// 距離 Add の Unity ロード中に保持圏外へ出て Remove を保留させ、解放する。
        /// Remove は先に戻り、セルは Add の復帰より前に Removed で終わる。
        /// 旧セルへ再入せずに Summer の源流まで切替が進むこと。
        /// </summary>
        [UnityTest]
        public IEnumerator DeferredRemove_SwitchesWithoutReentry()
            => UniTask.ToCoroutine(async () =>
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
                    () => world.Director.HasPendingUnload(cell) && world.Backend.RemoveReturned(cell) == 1);
                Assert.That(world.Backend.AddReturned(cell), Is.EqualTo(0), world.Describe("AC1 deferred: Add returned early"));

                gate.TrySetResult();
                await world.WaitAsync(
                    "AC1 released",
                    () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1);
                Assert.That(world.RemovedBeforeAddReturned(cell), Is.True, world.Describe("AC1: Removed did not precede Add return"));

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
                Assert.That(world.BeforeSummer!.RegistryIncomplete, Is.EqualTo(0), world.Describe("AC1: old registry incomplete before Summer"));
                Assert.That(world.BeforeSummer.TrackerLive, Is.EqualTo(0), world.Describe("AC1: old observed instances before Summer"));
                Assert.That(world.BeforeSummer.DistancePending + world.BeforeSummer.DistanceLive, Is.EqualTo(0), world.Describe("AC1: old distance remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC1: Summer season issued once"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerOrigin), Is.EqualTo(summerCreatedBefore + 1), world.Describe("AC1: Summer origin"));
                Assert.That(world.Director.IsSceneStable(DistanceWorld.SummerOrigin), Is.True, world.Describe("AC1: Summer origin stable"));
                Assert.That(world.CreatedCount(cell), Is.EqualTo(cellCreatedBefore), world.Describe("AC1: re-entered old cell"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// AC11 (a): 距離 Add がロード中のまま季節を切り替える（遠点を経ない）。季節の Remove はセルが終わるまで Pending で、
        /// Removed:Season_Spring は出ず、Summer は未発行。止めを外すと、セルと Lighting の後に季節が終わり、Remove が戻った直後の台帳は 0。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentExit_WaitsForLoadingCell()
            => UniTask.ToCoroutine(async () =>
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

                gate.TrySetResult();
                await world.WaitAsync("AC4 switched", () => switching.Status != UniTaskStatus.Pending);
                await switching;
                Assert.That(world.CountEvents("Removed:" + cell), Is.EqualTo(1), world.Describe("AC4: cell removed once"));
                var seasonRemoved = IndexOf(world, "Removed:" + DistanceWorld.SpringSeason);
                Assert.That(IndexOf(world, "Removed:" + cell), Is.LessThan(seasonRemoved), world.Describe("AC11(a): the cell ends before the season"));
                Assert.That(IndexOf(world, "Removed:" + DistanceWorld.SpringLighting), Is.LessThan(seasonRemoved), world.Describe("AC11(a): Lighting ends before the season"));
                Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("AC11(a): one Remove"));
                Assert.That(world.AtRemoveReturn!.ToString(), Is.EqualTo(new Remnants(0, 0, 0, 0, 0).ToString()), world.Describe("AC11(a): ledgers at the Remove return"));
                Assert.That(world.BeforeSummer!.DistancePending + world.BeforeSummer.DistanceLive, Is.EqualTo(0), world.Describe("AC4: distance remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC4: Summer once"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// 親が外れ距離の子が未終了のまま Summer への待ちを取り消す。旧季節の Spring を再要求しても no-op にせず、
        /// 子の終了を待ってから新しい Spring を作る。
        /// </summary>
        [UnityTest]
        public IEnumerator CanceledSwitch_ReentryWaitsForOldBranch()
            => UniTask.ToCoroutine(async () =>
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

                using var cts = new CancellationTokenSource();
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, cts.Token);
                // AC11 (c): 取消は撤去の開始の後（季節の Remove が cell を待っている間）。
                await world.WaitAsync("AC11(c) remove issued", () => world.RemoveCalls == 1);
                cts.Cancel();
                await world.WaitAsync("AC4 canceled", () => switching.Status != UniTaskStatus.Pending);
                Assert.That(switching.Status, Is.EqualTo(UniTaskStatus.Canceled), world.Describe("AC4: original wait canceled"));

                var springCreated = world.CreatedCount(DistanceWorld.SpringSeason);
                var reentry = world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None);
                await world.HoldAsync(
                    "AC4 reentry waits",
                    () => reentry.Status == UniTaskStatus.Pending
                          && world.RemoveCalls == 2
                          && world.CreatedCount(DistanceWorld.SpringSeason) == springCreated
                          && world.Director.ContainsScene(cell));

                gate.TrySetResult();
                await world.WaitAsync("AC4 reentered", () => reentry.Status != UniTaskStatus.Pending);
                await reentry;
                Assert.That(world.CreatedCount(DistanceWorld.SpringSeason), Is.EqualTo(springCreated + 1), world.Describe("AC4: new Spring"));
                Assert.That(world.Director.IsSceneStable(DistanceWorld.SpringOrigin), Is.True, world.Describe("AC4: new Spring origin"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(0), world.Describe("AC4: Summer not issued"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// 同じ非源流セルを通常順（Add 復帰の後に Remove）と逆順（Removed が Add 復帰に先行）で交互に計 100 往復する。
        /// 各回の終了後に距離の残件・終端待ちと Director の保持が 0、共有の旧台帳と個体表が往復前と同じ。
        /// ロードを止めたまま保持圏外で 100 Tick しても、同じ個体への待ちは 1 つだけ。
        /// </summary>
        [UnityTest]
        public IEnumerator RepeatedVisits_KeepOnlyLiveTargets()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var distance = world.Season.Distance!;
            var registryTotal = world.Season.Registry.TotalCount;
            var trackerObserved = world.Season.Tracker.ObservedCount;

            bool Settled()
                => !world.Director.ContainsScene(cell)
                   && distance.PendingRequestCount == 0
                   && distance.LiveTargetCount == 0
                   && distance.EndWaitCount == 0
                   && world.Director.InFlightOperationCount == 0
                   && world.Director.UnloadClaimCount == 0;

            for (var visit = 0; visit < 100; visit++)
            {
                var scene = "AC5 visit " + visit;
                if (visit % 2 == 0)
                {
                    world.Tick(DistanceWorld.NearPoint);
                    await world.WaitAsync(scene + " stable", () => world.Director.IsSceneStable(cell) && distance.PendingRequestCount == 0);
                    Assert.That(distance.LiveTargetCount, Is.EqualTo(1), world.Describe(scene + ": live target while resident"));
                    Assert.That(distance.EndWaitCount, Is.EqualTo(1), world.Describe(scene + ": one end wait while resident"));
                    world.Tick(DistanceWorld.FarPoint);
                }
                else
                {
                    var gate = new UniTaskCompletionSource();
                    world.Director.SceneLoadGates[cell] = gate;
                    world.Tick(DistanceWorld.NearPoint);
                    await world.WaitAsync(scene + " loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                    world.Tick(DistanceWorld.FarPoint);
                    await world.WaitAsync(scene + " deferred", () => world.Director.HasPendingUnload(cell));
                    world.Director.SceneLoadGates.Remove(cell);
                    gate.TrySetResult();
                }

                await world.WaitAsync(scene + " settled", Settled);
                Assert.That(world.Season.Registry.TotalCount, Is.EqualTo(registryTotal), world.Describe(scene + ": shared registry grew"));
                Assert.That(world.Season.Tracker.ObservedCount, Is.EqualTo(trackerObserved), world.Describe(scene + ": shared instance table grew"));
            }

            var held = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = held;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync("AC5 held loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                for (var tick = 0; tick < 100; tick++)
                {
                    world.Tick(DistanceWorld.FarPoint);
                    await UniTask.Yield(PlayerLoopTiming.Update);
                    Assert.That(distance.EndWaitCount, Is.LessThanOrEqualTo(1), world.Describe("AC5 held tick " + tick + ": end waits"));
                }

                Assert.That(distance.PendingRequestCount, Is.EqualTo(1), world.Describe("AC5 held: unreturned Add"));
                Assert.That(distance.LiveTargetCount, Is.EqualTo(1), world.Describe("AC5 held: target"));
                Assert.That(distance.EndWaitCount, Is.EqualTo(1), world.Describe("AC5 held: end waits"));
                Assert.That(world.Director.InFlightOperationCount, Is.GreaterThan(0), world.Describe("AC5 held: director keeps the in-flight Add"));

                world.Director.SceneLoadGates.Remove(cell);
                held.TrySetResult();
                await world.WaitAsync("AC5 held released", Settled);
            }
            finally
            {
                held.TrySetResult();
            }

            // 再入した個体の生存中は、その個体の待ちが残る。
            world.Tick(DistanceWorld.NearPoint);
            await world.WaitAsync("AC5 reentered", () => world.Director.IsSceneStable(cell) && distance.PendingRequestCount == 0);
            await world.HoldAsync("AC5 reentered alive", () => distance.LiveTargetCount == 1 && distance.EndWaitCount == 1);
            world.Tick(DistanceWorld.FarPoint);
            await world.WaitAsync("AC5 reentered settled", Settled);
        });

        /// <summary>
        /// 源流 A を距離で外し、同じ名前を距離 Add で B として戻す。A の旧記録を B に結ばず、
        /// B の実撤去が終わってから Summer を一度だけ発行する。
        /// </summary>
        [UnityTest]
        public IEnumerator OriginReturnsAsDistanceCell_WaitsForSecondLifetime()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeSpringCell: false);
            await world.EnsureSpringAsync();
            var origin = DistanceWorld.SpringOrigin;
            var distance = world.Season.Distance!;
            var lifetimeA = world.Director.GetCurrentLifetime(origin);
            Assert.That(lifetimeA, Is.Not.Null);

            world.Tick(DistanceWorld.OriginFarPoint);
            await world.WaitAsync(
                "AC5 origin A removed",
                () => !world.Director.ContainsScene(origin) && world.Backend.RemoveReturned(origin) == 1 && distance.PendingRequestCount == 0 && distance.LiveTargetCount == 0);
            Assert.That(world.Season.Registry.HasIncompleteAdd(origin), Is.False, world.Describe("AC5: A's old Add completed"));
            Assert.That(world.Season.Tracker.HasLiveInstance(origin), Is.False, world.Describe("AC5: A not live"));

            world.Tick(DistanceWorld.OriginNearPoint);
            await world.WaitAsync("AC5 origin B stable", () => world.Director.IsSceneStable(origin) && distance.PendingRequestCount == 0);
            var lifetimeB = world.Director.GetCurrentLifetime(origin);
            Assert.That(lifetimeB, Is.Not.SameAs(lifetimeA), world.Describe("AC5: B is a new lifetime"));
            Assert.That(world.Season.Registry.HasIncompleteAdd(origin), Is.False, world.Describe("AC5: no old origin Add bound to B"));
            Assert.That(distance.LiveTargetCount, Is.EqualTo(1), world.Describe("AC5: B tracked by distance"));
            Assert.That(distance.EndWaitCount, Is.EqualTo(1), world.Describe("AC5: one end wait for B"));

            var gate = new UniTaskCompletionSource();
            world.UnloadGates[origin] = gate;
            try
            {
                world.Tick(DistanceWorld.OriginFarPoint);
                await world.WaitAsync("AC5 B unloading", () => world.Director.ContainsScene(origin) && world.Director.GetSceneState(origin) == SceneState.Unloading);
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await world.WaitAsync("AC5 remove issued", () => world.RemoveCalls == 1);
                await world.HoldAsync(
                    "AC5 waiting for B",
                    () => switching.Status == UniTaskStatus.Pending
                          && world.CountEvents("Removed:" + DistanceWorld.SpringSeason) == 0
                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0);

                gate.TrySetResult();
                await world.WaitAsync("AC5 switched", () => switching.Status != UniTaskStatus.Pending);
                await switching;
                Assert.That(
                    LastIndexOf(world, "Removed:" + origin),
                    Is.LessThan(IndexOf(world, "Removed:" + DistanceWorld.SpringSeason)),
                    world.Describe("SS-2: the parent's Removed comes after B's"));
                Assert.That(world.Backend.RemoveReturned(origin), Is.EqualTo(2), world.Describe("AC5: B's Remove returned"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new Remnants(0, 0, 0, 0, 0).ToString()), world.Describe("AC5: remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC5: Summer once"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // ─── AC11 (SS-2): 季節の枝は 1 回の Remove で閉じる ───

        /// <summary>AC11 (a): セルが常駐する枝の切替。remover は 1 回で、Remove が戻った直後の台帳は全部 0。Summer は 1 回。</summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_SingleRemove_DrainsBranch()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            world.Tick(DistanceWorld.NearPoint);
            await world.WaitAsync("AC11(a) cell stable", () => world.Director.IsSceneStable(cell));

            var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await world.WaitAsync("AC11(a) switched", () => switching.Status != UniTaskStatus.Pending);
            await switching;
            Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("AC11(a): one Remove for the branch"));
            Assert.That(world.AtRemoveReturn!.ToString(), Is.EqualTo(new Remnants(0, 0, 0, 0, 0).ToString()), world.Describe("AC11(a): ledgers at the Remove return"));
            Assert.That(world.CountEvents("Removed:" + cell), Is.EqualTo(1), world.Describe("AC11(a): the cell removed once"));
            Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC11(a): Summer once"));
        });

        /// <summary>
        /// AC11 (b): 同じ枝に companion の Add と major Event の Add が飛んでいる間に切替える。季節の Remove は両方の終わりまで Pending で、
        /// Remove が戻った直後の台帳は全部 0。Summer は 1 回。
        /// </summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_WithCompanionAndEvent_DrainsBranch()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true);
            var environmentGate = new UniTaskCompletionSource();
            var eventGate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[DistanceWorld.SpringEnvironment] = environmentGate;
            world.Director.SceneLoadGates[DistanceWorld.SpringEvent] = eventGate;
            try
            {
                await world.EnsureSpringAsync();
                // companion の driver は CellScene の親と実時間の tick で動くので、この木（TestSceneBase）では driver が発行する
                // のと同じ旧い名前だけの AddScene を test が出す（枝の中に飛んでいる companion の Add）。
                var companionAdd = world.Director.AddScene(DistanceWorld.SpringEnvironment, null, CancellationToken.None).Preserve();
                await world.WaitAsync(
                    "AC11(b) companion loading",
                    () => world.Director.ContainsScene(DistanceWorld.SpringEnvironment)
                          && world.Director.GetSceneState(DistanceWorld.SpringEnvironment) == SceneState.Loading);
                Assert.That(world.Season.RequestMajorEvent(DistanceWorld.SpringEvent), Is.EqualTo(MajorEventRequestResult.Accepted));
                await world.WaitAsync(
                    "AC11(b) event loading",
                    () => world.Director.ContainsScene(DistanceWorld.SpringEvent)
                          && world.Director.GetSceneState(DistanceWorld.SpringEvent) == SceneState.Loading);

                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await world.WaitAsync("AC11(b) remove issued", () => world.RemoveCalls == 1);
                await world.HoldAsync(
                    "AC11(b) the season Remove waits for the companion and the event",
                    () => switching.Status == UniTaskStatus.Pending
                          && world.CountEvents("Removed:" + DistanceWorld.SpringSeason) == 0
                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0);

                environmentGate.TrySetResult();
                eventGate.TrySetResult();
                await world.WaitAsync("AC11(b) switched", () => switching.Status != UniTaskStatus.Pending);
                await switching;
                Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("AC11(b): one Remove"));
                Assert.That(world.AtRemoveReturn!.ToString(), Is.EqualTo(new Remnants(0, 0, 0, 0, 0).ToString()), world.Describe("AC11(b): ledgers at the Remove return"));
                Assert.That(world.Director.ContainsScene(DistanceWorld.SpringEnvironment), Is.False, world.Describe("AC11(b): companion closed"));
                Assert.That(companionAdd.Status, Is.Not.EqualTo(UniTaskStatus.Pending), world.Describe("AC11(b): the companion Add settled"));
                Assert.That(world.Director.ContainsScene(DistanceWorld.SpringEvent), Is.False, world.Describe("AC11(b): event closed"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC11(b): Summer once"));
            }
            finally
            {
                environmentGate.TrySetResult();
                eventGate.TrySetResult();
            }
        });

        /// <summary>
        /// AC11 (c): 待ちを取り消した後にセルの解放が失敗する。再要求は旧い季節の個体の Remove をもう一度 await し、
        /// SceneReleaseFailedException で失敗し、次の季節を発行しない（旧い季節の WhenEnded が Removed でも成功と扱わない）。
        /// </summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync("AC11(c) loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                world.UnloadFaults[cell] = new InvalidOperationException("ss2 cell release fault after a canceled wait");
                LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("ss2 cell release fault after a canceled wait"));

                using var cts = new CancellationTokenSource();
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, cts.Token);
                await world.WaitAsync("AC11(c) remove issued", () => world.RemoveCalls == 1);
                cts.Cancel();
                await world.WaitAsync("AC11(c) canceled", () => switching.Status != UniTaskStatus.Pending);
                Assert.That(switching.Status, Is.EqualTo(UniTaskStatus.Canceled), world.Describe("AC11(c): the first wait is canceled"));

                var again = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await world.WaitAsync("AC11(c) remover awaited again", () => world.RemoveCalls == 2);
                gate.TrySetResult();
                var failure = await CaptureAsync(again);
                Assert.That(failure, Is.InstanceOf<SceneReleaseFailedException>(), world.Describe("AC11(c): the re-request fails"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(0), world.Describe("AC11(c): Summer is not issued"));
                // 撤去の flow の最後の段（部分木の結果の確定の後）が済むまで待ってから test を終える（解体で flow を中断しない）。
                await world.WaitAsync(
                    "AC11(c) flows settled",
                    () => world.Director.InFlightOperationCount == 0 && world.Director.UnloadClaimCount == 0);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// AC11 (e): InGame を出る形。季節の祖先に当たる撤去の drain の間に、距離の Tick がセルの名前だけの Add を出しても、
        /// 撤去の後に季節・セルの Factory は呼ばれない（Add は拒否で終わる）。
        /// </summary>
        [UnityTest]
        public IEnumerator SessionExit_LateCellAdd_DoesNotRecreateBranch()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var origin = DistanceWorld.SpringOrigin;
            var cell = DistanceWorld.SpringCell;
            var springCreated = world.CreatedCount(DistanceWorld.SpringSeason);
            var cellCreated = world.CreatedCount(cell);
            var gate = new UniTaskCompletionSource();
            world.UnloadGates[origin] = gate;
            try
            {
                // 季節の撤去（祖先の撤去の drain に当たる）を源流の実撤去で止め、その間に距離の Tick がセルの Add を出す。
                var season = await Within(((IScenes)world.Director).Add(DistanceWorld.SpringSeason).AsUniTask());
                var removal = ((IScenes)world.Director).Remove(season);
                await world.WaitAsync("AC11(e) draining", () => world.Director.ContainsScene(origin) && world.Director.GetSceneState(origin) == SceneState.Unloading);
                world.Tick(DistanceWorld.NearPoint);
                await world.HoldAsync("AC11(e) the late Add does not create the cell", () => world.CreatedCount(cell) == cellCreated);

                gate.TrySetResult();
                await Within(removal.AsUniTask());
                await world.HoldAsync(
                    "AC11(e) not recreated",
                    () => world.CreatedCount(DistanceWorld.SpringSeason) == springCreated
                          && world.CreatedCount(cell) == cellCreated
                          && !world.Director.ContainsScene(DistanceWorld.SpringSeason));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        private static async UniTask<Exception?> CaptureAsync(UniTask task)
        {
            try
            {
                await Within(task);
                return null;
            }
            catch (AssertionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        private static async UniTask Within(UniTask task)
        {
            task = task.Preserve();
            var winner = await UniTask.WhenAny(task, UniTask.DelayFrame(DistanceWorld.FrameLimit, PlayerLoopTiming.Update));
            Assert.That(winner, Is.EqualTo(0), "not completed within " + DistanceWorld.FrameLimit + " frames");
            await task;
        }

        private static async UniTask<T> Within<T>(UniTask<T> task)
        {
            var (completed, result) = await UniTask.WhenAny(task, UniTask.DelayFrame(DistanceWorld.FrameLimit, PlayerLoopTiming.Update));
            Assert.That(completed, Is.True, "not completed within " + DistanceWorld.FrameLimit + " frames");
            return result;
        }

        private static int IndexOf(DistanceWorld world, string entry)
        {
            for (var i = 0; i < world.Events.Count; i++)
            {
                if (world.Events[i] == entry)
                {
                    return i;
                }
            }

            return -1;
        }

        private static int LastIndexOf(DistanceWorld world, string entry)
        {
            for (var i = world.Events.Count - 1; i >= 0; i--)
            {
                if (world.Events[i] == entry)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// 季節・源流・非源流の距離セルを持つ木と、実 Director・実 backend・実 controller の組立。
        /// DistanceBranchClosureTests と共有する。
        /// </summary>
        internal sealed class DistanceWorld
        {
            internal const string SpringSeason = "Season_Spring";
            internal const string SpringLighting = "Spring_Lighting";
            internal const string SpringOrigin = "Spring_Cell_0_4";
            internal const string SpringCell = "Spring_Cell_1_4";
            internal const string SummerSeason = "Season_Summer";
            internal const string SummerLighting = "Summer_Lighting";
            internal const string SummerOrigin = "Summer_Cell_0_4";
            internal const string SpringEnvironment = "Spring_Environment_0_4";
            internal const string SpringEvent = "Spring_Event_MultiCellProof";

            /// <summary>失敗とみなすフレーム上限（§5 の 120 フレーム）。</summary>
            internal const int FrameLimit = 120;

            // 源流を原点とした XZ。対象と近点は X=+250、遠点は X=-350。
            // 源流まで 350（保持圏 550 内）、対象まで 600（保持圏外）なので、源流を保ったまま対象だけを出し入れできる。
            private static readonly Vector3 OriginCenter = new(125f, 48f, 1125f);
            private static readonly Vector3 CellSize = new(250f, 96f, 250f);
            internal static readonly Vector3 NearPoint = OriginCenter + new Vector3(250f, 0f, 0f);
            internal static readonly Vector3 FarPoint = OriginCenter + new Vector3(-350f, 0f, 0f);
            // 源流だけを候補にする木で、源流を保持圏外（550 超）へ出す点。
            internal static readonly Vector3 OriginFarPoint = OriginCenter + new Vector3(-600f, 0f, 0f);
            internal static readonly Vector3 OriginNearPoint = OriginCenter;

            private readonly List<string> _events = new();
            private readonly Dictionary<string, int> _created = new(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _unloads = new(StringComparer.Ordinal);
            private SessionWorldStreamingDriver? _driver;

            private DistanceWorld(
                TestableSceneDirector director,
                FakeSceneFactory factory,
                SessionSeasonController season,
                RecordingBackend backend,
                SceneDirectorTerminalEvents terminals)
            {
                Director = director;
                Factory = factory;
                Season = season;
                Backend = backend;
                Terminals = terminals;
            }

            internal TestableSceneDirector Director { get; }
            internal FakeSceneFactory Factory { get; }
            internal SessionSeasonController Season { get; }
            internal RecordingBackend Backend { get; }
            internal SceneDirectorTerminalEvents Terminals { get; }
            internal IReadOnlyList<string> Events => _events;

            private static readonly string[] AllIdentities = { SpringSeason, SpringLighting, SpringOrigin, SpringCell, SummerSeason, SummerLighting, SummerOrigin };

            internal SessionWorldStreamingDriver Driver
                => _driver ?? throw new InvalidOperationException("streaming driver is not created yet");

            internal static DistanceWorld Build(
                DistanceSeasonTestHost host,
                bool includeSpringCell = true,
                Func<ITrackedSceneStreamingBackend, ITrackedSceneStreamingBackend>? wrapBackend = null,
                bool includeCompanionAndEvent = false)
            {
                var spring = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringSeason));
                var springLight = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringLighting, LoadType.NecessaryAlways, spring));
                SceneTestHelper.AddChild(spring, springLight);
                var springOrigin = host.TrackResource(SceneTestHelper.CreateSceneResource(
                    SpringOrigin, parent: spring, streamByDistance: true, volume: new Bounds(OriginCenter, CellSize)));
                SceneTestHelper.AddChild(spring, springOrigin);
                SceneResource? springCell = null;
                if (includeSpringCell)
                {
                    springCell = host.TrackResource(SceneTestHelper.CreateSceneResource(
                        SpringCell, parent: spring, streamByDistance: true, volume: new Bounds(NearPoint, CellSize)));
                    SceneTestHelper.AddChild(spring, springCell);
                }

                var summer = host.TrackResource(SceneTestHelper.CreateSceneResource(SummerSeason));
                var summerLight = host.TrackResource(SceneTestHelper.CreateSceneResource(SummerLighting, LoadType.NecessaryAlways, summer));
                SceneTestHelper.AddChild(summer, summerLight);
                var summerOrigin = host.TrackResource(SceneTestHelper.CreateSceneResource(
                    SummerOrigin, parent: summer, streamByDistance: true, volume: new Bounds(OriginCenter, CellSize)));
                SceneTestHelper.AddChild(summer, summerOrigin);

                var resources = new List<SceneResource> { spring, springLight, springOrigin, summer, summerLight, summerOrigin };
                if (includeCompanionAndEvent)
                {
                    // 源流の Environment companion と、季節の直下の major Event（SessionSeasonControllerTests の木と同じ名前と親）。
                    var environment = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringEnvironment, parent: springOrigin));
                    SceneTestHelper.AddChild(springOrigin, environment);
                    var springEvent = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringEvent, parent: spring));
                    SceneTestHelper.AddChild(spring, springEvent);
                    resources.Add(environment);
                    resources.Add(springEvent);
                }

                if (springCell != null)
                {
                    resources.Add(springCell);
                }

                var map = host.TrackResource(SceneTestHelper.CreateSceneResourceMap(resources.ToArray()));
                var director = host.CreateDirector(map);
                var terminals = new SceneDirectorTerminalEvents(director.OnSceneEvent);
                var backend = new RecordingBackend(new SceneDirectorStreamingBackend(director));
                ITrackedSceneStreamingBackend seasonBackend = wrapBackend != null ? wrapBackend(backend) : backend;
                DistanceWorld? world = null;
                var season = new SessionSeasonController(
                    director,
                    director,
                    director,
                    seasonBackend,
                    terminals,
                    CellCompanionSet.Full,
                    () => null,
                    NullLogger.Instance,
                    SessionSeasonController.ReadyAdder(director),
                    async (instance, ct) =>
                    {
                        // 撤去の回数と、Remove が戻った直後の台帳（Framework の契約を Game の外から確かめる独立の観測。AC11）。
                        world!.RemoveCalls++;
                        var end = await SessionSeasonController.BranchRemover(director)(instance, ct);
                        world.AtRemoveReturn ??= world.SnapshotRemnants();
                        return end;
                    },
                    streamingDriverFactory: (issued, candidates) =>
                    {
                        // focus は null のまま。ループは Focus 待ちで止まり、Tick はテストが直接進める。
                        var driver = new SessionWorldStreamingDriver(issued, candidates, () => null, NullLogger.Instance);
                        world!._driver = driver;
                        return driver;
                    });
                world = new DistanceWorld(director, host.SceneFactory, season, backend, terminals);
                backend.Owner = world;
                host.Register(world);
                director.OnSceneEvent.Subscribe(sceneEvent => world.OnSceneEvent(sceneEvent));
                director.UnitySceneUnloadAction = id =>
                {
                    world._unloads.TryGetValue(id, out var unloads);
                    world._unloads[id] = unloads + 1;
                    if (world.UnloadFaults.TryGetValue(id, out var fault))
                    {
                        return UniTask.FromException(fault);
                    }

                    return world.UnloadGates.TryGetValue(id, out var unloadGate) ? unloadGate.Task : UniTask.CompletedTask;
                };
                host.SceneFactory.OnCreated = created =>
                {
                    var id = created.SceneResource.Identity;
                    if (id == SummerSeason && world.BeforeSummer == null)
                    {
                        // Summer の Add 自身は登録済みなので除く。旧枝の残件だけを見る。
                        world.BeforeSummer = world.SnapshotRemnants(excludeIdentity: SummerSeason);
                    }

                    world._created.TryGetValue(id, out var count);
                    world._created[id] = count + 1;
                    world.OnCreated?.Invoke(created);
                };
                return world;
            }

            /// <summary>Summer の季節が最初に生成される直前の旧枝の残件。</summary>
            internal Remnants? BeforeSummer { get; private set; }

            /// <summary>季節の枝の remover を呼んだ回数。</summary>
            internal int RemoveCalls { get; private set; }

            /// <summary>最初の枝の Remove が正常に戻った直後の残件。</summary>
            internal Remnants? AtRemoveReturn { get; private set; }

            /// <summary>名前ごとの Unity の unload の失敗（解放の失敗の差し込み）。</summary>
            internal Dictionary<string, Exception> UnloadFaults { get; } = new(StringComparer.Ordinal);

            internal Remnants SnapshotRemnants(string? excludeIdentity = null)
                => new(
                    Season.Registry.IncompleteCountExcluding(excludeIdentity),
                    Season.Tracker.LiveCount,
                    Season.Distance?.PendingRequestCount ?? 0,
                    Season.Distance?.LiveTargetCount ?? 0,
                    Season.Distance?.EndWaitCount ?? 0);

            /// <summary>Factory の生成直後に呼ぶ追加のフック（AC9 の切替開始点など）。</summary>
            internal Action<TestSceneBase>? OnCreated { get; set; }

            internal int CreatedCount(string identity) => _created.TryGetValue(identity, out var count) ? count : 0;

            /// <summary>Unity Scene の実撤去（PerformUnitySceneUnload）の回数。</summary>
            internal int UnloadCount(string identity) => _unloads.TryGetValue(identity, out var count) ? count : 0;

            /// <summary>名前ごとの実撤去のゲート。登録した名前の Unity Scene 撤去だけを止める。</summary>
            internal Dictionary<string, UniTaskCompletionSource> UnloadGates { get; } = new(StringComparer.Ordinal);

            /// <summary>Scene の通知を受けた直後に呼ぶ追加のフック（通知からの同期再入の場面）。</summary>
            internal Action<SceneEvent>? OnEvent { get; set; }

            internal int CountEvents(string entry)
            {
                var count = 0;
                foreach (var recorded in _events)
                {
                    if (recorded == entry)
                    {
                        count++;
                    }
                }

                return count;
            }

            internal async UniTask EnsureSpringAsync()
            {
                await Season.EnsureInitialWorldAsync(CancellationToken.None);
                Assert.That(Director.IsSceneStable(SpringOrigin), Is.True, "Spring origin must be stable after ensure");
            }

            internal void Tick(Vector3 focus) => Driver.Controller.Tick(focus);

            internal void Record(string entry) => _events.Add(entry);

            /// <summary>Removed（終端）が Add の復帰より先に記録されたか。</summary>
            internal bool RemovedBeforeAddReturned(string identity)
            {
                var removed = _events.IndexOf("Removed:" + identity);
                var added = _events.IndexOf("AddReturned:" + identity);
                return removed >= 0 && added >= 0 && removed < added;
            }

            /// <summary>
            /// 条件が成り立つまで Update を 1 フレームずつ進める。上限を越えたら場面と現在の状態を添えて失敗させる。
            /// </summary>
            internal async UniTask WaitAsync(string scene, Func<bool> condition, int frameLimit = FrameLimit)
            {
                for (var frame = 0; frame <= frameLimit; frame++)
                {
                    if (condition())
                    {
                        return;
                    }

                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                Assert.Fail(Describe(scene + ": not reached within " + frameLimit + " frames"));
            }

            /// <summary>到達点から Update を 3 フレーム進め、各回で条件が保たれることを確かめる。</summary>
            internal async UniTask HoldAsync(string scene, Func<bool> condition)
            {
                Assert.That(condition(), Is.True, Describe(scene + ": at arrival"));
                await UniTask.Yield(PlayerLoopTiming.Update);
                for (var frame = 1; frame <= 3; frame++)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                    Assert.That(condition(), Is.True, Describe(scene + ": frame " + frame));
                }
            }

            internal string Describe(string scene)
            {
                var states = new List<string>();
                foreach (var id in AllIdentities)
                {
                    states.Add(id + "=" + (Director.ContainsScene(id) ? Director.GetSceneState(id).ToString() : "-"));
                }

                var lastEvent = _events.Count > 0 ? _events[_events.Count - 1] : "(none)";
                return scene
                       + " | states: " + string.Join(", ", states)
                       + " | lastEvent: " + lastEvent
                       + " | remnants: " + SnapshotRemnants()
                       + " | director ops/claims: " + Director.InFlightOperationCount + "/" + Director.UnloadClaimCount
                       + " | summerCreated: " + CreatedCount(SummerSeason)
                       + " | adds: " + Backend.AddCount + " removes: " + Backend.RemoveCount;
            }

            private void OnSceneEvent(SceneEvent sceneEvent)
            {
                switch (sceneEvent.Type)
                {
                    case SceneEventType.Removed:
                        _events.Add("Removed:" + sceneEvent.SceneIdentify);
                        break;
                    case SceneEventType.CancelCleanedUp:
                        _events.Add("CancelCleanedUp:" + sceneEvent.SceneIdentify);
                        break;
                    case SceneEventType.Added:
                        _events.Add("Added:" + sceneEvent.SceneIdentify);
                        break;
                    case SceneEventType.StateChanged when sceneEvent.State is SceneState.PreLoading or SceneState.PreLoaded or SceneState.PreUnloading:
                        _events.Add(sceneEvent.State + ":" + sceneEvent.SceneIdentify);
                        break;
                }

                OnEvent?.Invoke(sceneEvent);
            }

            internal void Dispose()
            {
                Season.Dispose();
                Terminals.Dispose();
            }
        }

        /// <summary>旧台帳（未完了操作・観測中の生存個体）と距離の残件（要求・対象・実際の終端待ち）。</summary>
        internal sealed class Remnants
        {
            internal Remnants(int registryIncomplete, int trackerLive, int distancePending, int distanceLive, int distanceEndWaits)
            {
                RegistryIncomplete = registryIncomplete;
                TrackerLive = trackerLive;
                DistancePending = distancePending;
                DistanceLive = distanceLive;
                DistanceEndWaits = distanceEndWaits;
            }

            internal int RegistryIncomplete { get; }
            internal int TrackerLive { get; }
            internal int DistancePending { get; }
            internal int DistanceLive { get; }
            internal int DistanceEndWaits { get; }

            public override string ToString()
                => "registry=" + RegistryIncomplete + " tracker=" + TrackerLive + " distReq=" + DistancePending + " distLive=" + DistanceLive + " distWaits=" + DistanceEndWaits;
        }

        /// <summary>
        /// 実 backend の前に置く記録用の転送。要求の発行と復帰の時点と回数だけを数え、結果・対象・閉鎖はそのまま渡す。
        /// </summary>
        internal sealed class RecordingBackend : ITrackedSceneStreamingBackend
        {
            private readonly ITrackedSceneStreamingBackend _inner;
            private readonly Dictionary<string, int> _addReturned = new(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _removeReturned = new(StringComparer.Ordinal);
            private readonly Dictionary<string, Exception> _addFailures = new(StringComparer.Ordinal);

            internal RecordingBackend(ITrackedSceneStreamingBackend inner)
            {
                _inner = inner;
            }

            internal DistanceWorld? Owner { get; set; }
            internal int AddCount { get; private set; }
            internal int RemoveCount { get; private set; }

            /// <summary>発行の直前に呼ぶ追加のフック（同期で切替を始める場面など）。</summary>
            internal Action<string>? BeforeAdd { get; set; }

            internal int AddReturned(string id) => _addReturned.TryGetValue(id, out var count) ? count : 0;

            /// <summary>その名前の Add が最後に失敗した例外。成功・未復帰なら null。</summary>
            internal Exception? AddFailure(string id) => _addFailures.TryGetValue(id, out var failure) ? failure : null;
            internal int RemoveReturned(string id) => _removeReturned.TryGetValue(id, out var count) ? count : 0;

            public CancellationToken Closed => _inner.Closed;

            public SceneOperation BeginAdd(string cellId, int priority)
            {
                AddCount++;
                Owner?.Record("AddIssued:" + cellId);
                BeforeAdd?.Invoke(cellId);
                var operation = _inner.BeginAdd(cellId, priority);
                return new SceneOperation(cellId, Observe(operation.Request, cellId, _addReturned, "AddReturned:", _addFailures), operation.Target);
            }

            public SceneOperation BeginRemove(string cellId)
            {
                RemoveCount++;
                Owner?.Record("RemoveIssued:" + cellId);
                var operation = _inner.BeginRemove(cellId);
                return new SceneOperation(cellId, Observe(operation.Request, cellId, _removeReturned, "RemoveReturned:", null), operation.Target);
            }

            public UniTask RequestAdd(string cellId, int priority) => BeginAdd(cellId, priority).Request;

            public UniTask RequestRemove(string cellId) => BeginRemove(cellId).Request;

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);

            private async UniTask Observe(UniTask request, string cellId, Dictionary<string, int> returned, string label, Dictionary<string, Exception>? failures)
            {
                try
                {
                    await request;
                }
                catch (Exception ex)
                {
                    if (failures != null)
                    {
                        failures[cellId] = ex;
                    }

                    throw;
                }
                finally
                {
                    returned.TryGetValue(cellId, out var count);
                    returned[cellId] = count + 1;
                    Owner?.Record(label + cellId);
                }
            }
        }
    }

    /// <summary>
    /// 距離セルの統合テストの共通基底。SceneDirectorTestBase の Factory・AssetManagement・後片付けをそのまま使い、
    /// 組み立てた DistanceWorld を Director より先に破棄する（NUnit は派生の TearDown を基底より先に呼ぶ）。
    /// </summary>
    public abstract class DistanceSeasonTestHost : SceneDirectorTestBase
    {
        private readonly List<DistanceSeasonIntegrationTests.DistanceWorld> _worlds = new();

        [TearDown]
        public void TearDownWorlds()
        {
            foreach (var world in _worlds)
            {
                world.Dispose();
            }

            _worlds.Clear();
        }

        internal FakeSceneFactory SceneFactory => Factory;

        internal T TrackResource<T>(T asset)
            where T : ScriptableObject
        {
            CreatedSOs.Add(asset);
            return asset;
        }

        internal TestableSceneDirector CreateDirector(SceneResourceMap map)
        {
            Map = map;
            Director = new TestableSceneDirector(Factory, UICommon, map, AssetManagement);
            return Director;
        }

        internal void Register(DistanceSeasonIntegrationTests.DistanceWorld world) => _worlds.Add(world);

        /// <summary>同じテストの中で別の木を組む前に、今の木と Director を破棄する。</summary>
        internal void DisposeCurrentDirector()
        {
            TearDownWorlds();
            Director?.Dispose();
        }
    }
}
