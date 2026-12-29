#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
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
    /// 季節の枝の発行元は親の個体を指す入口（AddChild・個体の Remove）で出す。観測は個体（Find・WhenEnded）と Director の記録で行う。
    /// 待ちはシグナルと有限のフレーム上限で行い、時間で待たない。
    /// </summary>
    [TestFixture]
    public sealed partial class DistanceSeasonIntegrationTests : DistanceSeasonTestHost
    {
        /// <summary>
        /// 距離 Add の Unity ロード中に保持圏外へ出て Remove し、ロードを解放する。
        /// Remove はセルの寿命の終わりの後に戻る（先に戻らない）。Add は Ready に達せずに終わる。
        /// 旧セルへ再入せずに Summer の源流まで切替が進むこと。
        /// </summary>
        [UnityTest]
        public IEnumerator RemoveWhileLoading_SwitchesWithoutReentry()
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
                    "AC1 closed",
                    () => world.Director.Find(cell) is { IsClosing: true } && world.Backend.RemoveCount == 1);
                await world.HoldAsync(
                    "AC1 closed: the Remove waits for the cell's end",
                    () => world.Backend.RemoveReturned(cell) == 0 && world.Backend.AddReturned(cell) == 0);

                gate.TrySetResult();
                await world.WaitAsync(
                    "AC1 released",
                    () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1 && world.Backend.RemoveReturned(cell) == 1);
                Assert.That(IndexOf(world, "Removed:" + cell), Is.LessThan(IndexOf(world, "RemoveReturned:" + cell)), world.Describe("AC1: the Remove returned before Removed"));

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
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// AC11 (a): 距離 Add がロード中のまま季節を切り替える（遠点を経ない）。季節の Remove はセルが終わるまで Pending で、
        /// Removed:Season_Spring は出ず、Summer は未発行。止めを外すと、セルと Lighting の後に季節が終わり、Remove が戻った直後の枝の名前の
        /// Find は全部 null で、通知で見た枝の個体は全部終わっている。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentExit_WaitsForLoadingCell()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            // 季節とセルは、PreLoad で自分の asset を 1 つずつ借りる。
            world.OnCreated = scene =>
            {
                var id = scene.SceneResource.Identity;
                if (id is DistanceWorld.SpringSeason or DistanceWorld.SpringCell)
                {
                    scene.PreLoadAction = async ct =>
                        await scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress("Assets/Test/" + id + ".asset"), ct);
                }
            };
            int Owned(string id) => AssetManagement.GetOwnedAssets(AssetOwner.Scene(id)).Count;
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync("AC4 loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                Assert.That((Owned(cell), Owned(DistanceWorld.SpringSeason)), Is.EqualTo((1, 1)), "both borrow before the season leaves");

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
                Assert.That((Owned(cell), Owned(DistanceWorld.SpringSeason)), Is.EqualTo((0, 0)), world.Describe("nothing stays borrowed"));
                Assert.That(world.CountEvents("CancelCleanedUp:" + cell), Is.EqualTo(1), world.Describe("AC4: the loading cell ends once without going on to Stable"));
                Assert.That(world.CountEvents("Removed:" + cell) + world.CountEvents("Added:" + cell), Is.Zero, world.Describe("AC4: the cell was never added"));
                var seasonRemoved = IndexOf(world, "Removed:" + DistanceWorld.SpringSeason);
                Assert.That(IndexOf(world, "CancelCleanedUp:" + cell), Is.LessThan(seasonRemoved), world.Describe("AC11(a): the cell ends before the season"));
                Assert.That(IndexOf(world, "Removed:" + DistanceWorld.SpringLighting), Is.LessThan(seasonRemoved), world.Describe("AC11(a): Lighting ends before the season"));
                Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("AC11(a): one Remove"));
                Assert.That(world.AtRemoveReturn!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC11(a): branch at the Remove return"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC4: branch remnants before Summer"));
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
        /// 同じ非源流セルを通常順（Ready の後に Remove）と逆順（ロード中に Remove する）で交互に計 100 往復する。
        /// 各回の終了後に Director の要求・世代・in-flight・撤去の所有が往復前と同じ（残りが積み上がらない）。
        /// ロードを止めたまま保持圏外で 100 Tick しても、Add も Remove も 1 回ずつしか出ない。
        /// </summary>
        [UnityTest]
        public IEnumerator RepeatedVisits_KeepOnlyLiveTargets()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var season = world.Find(DistanceWorld.SpringSeason)!;
            var requestBaseline = world.Director.OpenRequestCount;
            var liveBaseline = world.Director.LiveGenerationCount;

            bool Settled()
                => !world.Director.ContainsScene(cell)
                   && world.Director.OpenStageCount == 0 && world.Director.OpenRequestCount == 0
                   && world.Director.OpenRemovalCount == 0
                   && world.Director.OpenRequestCount == requestBaseline
                   && world.Director.LiveGenerationCount == liveBaseline
                   && world.Backend.AddReturned(cell) == world.Backend.AddCount
                   && world.Backend.RemoveReturned(cell) == world.Backend.RemoveCount;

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
                    world.Director.SceneLoadGates[cell] = gate;
                    world.Tick(DistanceWorld.NearPoint);
                    await world.WaitAsync(scene + " loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                    world.Tick(DistanceWorld.FarPoint);
                    await world.WaitAsync(scene + " closed", () => world.Director.Find(cell) is { IsClosing: true });
                    world.Director.SceneLoadGates.Remove(cell);
                    gate.TrySetResult();
                }

                await world.WaitAsync(scene + " settled", Settled);
            }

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
                Assert.That(world.Director.OpenStageCount, Is.GreaterThan(0), world.Describe("AC5 held: director keeps the in-flight Add"));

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
        });

        /// <summary>
        /// 源流 A を距離で外し、同じ名前を距離 Add で B として戻す。B は A と別の個体で、季節の個体の下に在る。
        /// B の実撤去が終わってから Summer を一度だけ発行する。
        /// </summary>
        [UnityTest]
        public IEnumerator OriginReturnsAsDistanceCell_WaitsForSecondLifetime()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeSpringCell: false);
            await world.EnsureSpringAsync();
            var origin = DistanceWorld.SpringOrigin;
            var season = world.Find(DistanceWorld.SpringSeason)!;
            var lifetimeA = world.Find(origin);
            Assert.That(lifetimeA, Is.Not.Null);

            world.Tick(DistanceWorld.OriginFarPoint);
            await world.WaitAsync(
                "AC5 origin A removed",
                () => !world.Director.ContainsScene(origin) && world.Backend.RemoveReturned(origin) == 1);
            Assert.That(lifetimeA!.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending), world.Describe("AC5: A ended at the Remove return"));
            Assert.That(world.Find(origin), Is.Null, world.Describe("AC5: A not live"));

            world.Tick(DistanceWorld.OriginNearPoint);
            await world.WaitAsync("AC5 origin B ready", () => world.Find(origin) is { IsAvailable: true } && world.Backend.AddReturned(origin) == 1);
            var lifetimeB = world.Find(origin);
            Assert.That(lifetimeB, Is.Not.SameAs(lifetimeA), world.Describe("AC5: B is a new lifetime"));
            Assert.That(lifetimeB!.Parent, Is.SameAs(season), world.Describe("AC5: B is under the branch season"));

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
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC5: remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC5: Summer once"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // ─── AC11 (SS-2): 季節の枝は 1 回の Remove で閉じる ───

        /// <summary>AC11 (a): セルが常駐する枝の切替。季節の Remove は 1 回で、Remove が戻った直後に枝の名前は全部無く、個体は全部終わっている。Summer は 1 回。</summary>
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
            Assert.That(world.AtRemoveReturn!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC11(a): branch at the Remove return"));
            Assert.That(world.CountEvents("Removed:" + cell), Is.EqualTo(1), world.Describe("AC11(a): the cell removed once"));
            Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC11(a): Summer once"));
        });

        /// <summary>
        /// AC11 (b): 同じ枝に companion の Add と major Event の Add が飛んでいる間に切替える。季節の Remove は両方の終わりまで Pending で、
        /// Remove が戻った直後に枝の名前は全部無く、個体は全部終わっている。Summer は 1 回。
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
                // のと同じ、源流の個体を親にした AddChild を test が出す（枝の中に飛んでいる companion の Add）。
                var companionAdd = ((IScenes)world.Director).AddChild(world.Find(DistanceWorld.SpringOrigin)!, DistanceWorld.SpringEnvironment);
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
                Assert.That(world.AtRemoveReturn!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC11(b): branch at the Remove return"));
                Assert.That(world.Director.ContainsScene(DistanceWorld.SpringEnvironment), Is.False, world.Describe("AC11(b): companion closed"));
                Assert.That(companionAdd.Status, Is.Not.EqualTo(SceneRequestStatus.Pending), world.Describe("AC11(b): the companion Add settled"));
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
                    () => world.Director.OpenStageCount == 0 && world.Director.OpenRequestCount == 0 && world.Director.OpenRemovalCount == 0);

                // 直った後の要求は、片付けをやり直して次の季節へ進む。
                world.UnloadFaults.Clear();
                await SwitchToSummerAsync(world);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        private static async UniTask SwitchToSummerAsync(DistanceWorld world)
        {
            var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await world.WaitAsync("Summer", () => switching.Status != UniTaskStatus.Pending);
            await switching;
            Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("Summer once"));
            Assert.That(world.Director.IsSceneStable(DistanceWorld.SummerOrigin), Is.True, world.Describe("Summer origin stable"));
        }

        /// <summary>旧い季節の解放の失敗が 1 回なら、その要求の中のやり直しで片付き、次の季節へ進む。</summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_ReleaseFailsOnce_TheSameRequestReachesTheNextSeason()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var gate = world.UnloadGates[DistanceWorld.SpringLighting] = new UniTaskCompletionSource();
            var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await world.WaitAsync("release started", () => world.UnloadCount(DistanceWorld.SpringLighting) == 1);
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("k3 lighting release fault"));
            world.UnloadGates.Remove(DistanceWorld.SpringLighting);
            gate.TrySetException(new InvalidOperationException("k3 lighting release fault"));

            await world.WaitAsync("Summer", () => switching.Status != UniTaskStatus.Pending);
            await switching;
            Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("one season Remove"));
            Assert.That(world.UnloadCount(DistanceWorld.SpringLighting), Is.EqualTo(2), world.Describe("released by one retry"));
            Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("Summer once"));
        });

        /// <summary>やり直しの途中で待ちを取り消しても、セッションを止めても、要求は抜けて、切替の受付は塞がらない。</summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_LeavingDuringTheRetry_DoesNotBlockLaterRequests([Values(false, true)] bool stop)
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var first = world.UnloadGates[DistanceWorld.SpringLighting] = new UniTaskCompletionSource();
            var retry = new UniTaskCompletionSource();
            try
            {
                using var cts = new CancellationTokenSource();
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, cts.Token);
                await world.WaitAsync("release started", () => world.UnloadCount(DistanceWorld.SpringLighting) == 1);
                LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("k3 lighting release fault"));
                world.UnloadGates[DistanceWorld.SpringLighting] = retry;
                first.TrySetException(new InvalidOperationException("k3 lighting release fault"));
                await world.WaitAsync("retry started", () => world.UnloadCount(DistanceWorld.SpringLighting) == 2);

                if (stop) world.Season.StopWorldOperations();
                else cts.Cancel();
                await world.WaitAsync("the request leaves", () => switching.Status != UniTaskStatus.Pending);
                Assert.That(switching.Status, Is.EqualTo(UniTaskStatus.Canceled), world.Describe("left by the wait"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.Zero, world.Describe("Summer is not issued"));

                retry.TrySetResult();
                if (stop)
                {
                    var refused = await CaptureAsync(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
                    Assert.That(refused, Is.InstanceOf<InvalidOperationException>());
                    Assert.That(refused!.Message, Does.Contain("Session 終了後"), "停止の拒否で、操作中の拒否ではない");
                    await world.HoldAsync("no Summer after the stop", () => world.CreatedCount(DistanceWorld.SummerSeason) == 0);
                }
                else
                {
                    await SwitchToSummerAsync(world);
                }
            }
            finally
            {
                first.TrySetResult();
                retry.TrySetResult();
            }
        });

        /// <summary>
        /// AC11 (e): InGame を出る形。季節の祖先に当たる撤去の途中に、距離の Tick がセルの Add を出しても、
        /// 撤去の後に季節・セルの Factory は呼ばれない（backend の親の季節が閉じているので Add は拒否で終わり、観測される）。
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
                // 季節の撤去（祖先の撤去に当たる）を源流の実撤去で止め、その間に距離の Tick がセルの Add を出す。
                var season = await Within(((IScenes)world.Director).Add(DistanceWorld.SpringSeason).AsUniTask());
                var removal = ((IScenes)world.Director).Remove(season);
                await world.WaitAsync("AC11(e) draining", () => world.Director.ContainsScene(origin) && world.Director.GetSceneState(origin) == SceneState.Unloading);
                world.Tick(DistanceWorld.NearPoint);
                await world.HoldAsync("AC11(e) the late Add does not create the cell", () => world.CreatedCount(cell) == cellCreated);
                Assert.That(world.Backend.AddFailure(cell), Is.InstanceOf<SceneRequestRejectedException>(), world.Describe("AC11(e): the late Add is rejected"));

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
    }
}
