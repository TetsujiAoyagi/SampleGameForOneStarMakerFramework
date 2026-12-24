#nullable enable

using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using SampleGame.InGame.Streaming;
using UnityEngine;
using UnityEngine.TestTools;
using DistanceWorld = OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.DistanceWorld;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 季節の枝の controller: 枝操作の直列化、Ensure と WorldReady、停止の後の新規発行 0、切替の順（発行元を止めてから
    /// 季節の個体を 1 回 Remove し、その完了の後に次の季節を出す）。実 Director の木（DistanceWorld）で組み、
    /// 待ちはロード・撤去のゲートとフレームの上限で行う。具象 SceneDirector の旧い入口は使わない。
    /// </summary>
    [TestFixture]
    public sealed class SessionSeasonControllerTests : DistanceSeasonTestHost
    {
        private const string MajorEventId = DistanceWorld.SpringEvent;

        /// <summary>AC15: 初回の Ensure は呼び手を待たせない。WorldReady は源流の Ready の後で、その後に距離の Tick が Start する。</summary>
        [UnityTest]
        public IEnumerator Ensure_DoesNotBlockCaller_UntilStable()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[DistanceWorld.SpringOrigin] = gate;
            try
            {
                var ensure = world.Season.EnsureInitialWorldAsync(CancellationToken.None);
                Assert.That(world.Season.IsWorldReady, Is.False);
                Assert.That(ensure.Status, Is.EqualTo(UniTaskStatus.Pending));
                await world.WaitAsync("AC15 origin loading", () => world.Director.ContainsScene(DistanceWorld.SpringOrigin));
                await world.HoldAsync(
                    "AC15 world not ready before the origin",
                    () => !world.Season.IsWorldReady && !world.Season.IsStreamingActive && ensure.Status == UniTaskStatus.Pending);

                gate.TrySetResult();
                await Within(ensure);
                Assert.That(world.Find(DistanceWorld.SpringOrigin) is { IsAvailable: true }, Is.True, "AC15: WorldReady after the origin Ready");
                Assert.That(world.Season.IsWorldReady, Is.True);
                Assert.That(world.Season.IsStreamingActive, Is.True);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>AC15: 枝の操作中の別の季節の要求は待たせず拒否する。</summary>
        [UnityTest]
        public IEnumerator RequestSeason_WhileBusy_RejectsOtherSeason()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[DistanceWorld.SpringSeason] = gate;
            try
            {
                var first = world.Season.EnsureInitialWorldAsync(CancellationToken.None);
                var other = await CaptureAsync(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
                Assert.That(other, Is.InstanceOf<InvalidOperationException>(), world.Describe("AC15: the other season while busy"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.Zero);

                world.Season.StopWorldOperations();
                gate.TrySetResult();
                await Within(first);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>AC9・AC15: 次の季節の Add は、旧い季節の個体の Remove が戻った後。Remove は切替ごとに 1 回。</summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_IssuesNextSeasonOnlyAfterRemover()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var gate = new UniTaskCompletionSource();
            world.UnloadGates[DistanceWorld.SpringSeason] = gate;
            try
            {
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await AssertHeldOnRemoveAsync(world, switching, DistanceWorld.SpringSeason);

                gate.TrySetResult();
                await Within(switching);
                Assert.That(world.RemoveCalls, Is.EqualTo(1), "Remove は切替ごとに 1 回");
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new DistanceSeasonIntegrationTests.Remnants(0, 0).ToString()), world.Describe("Spring の枝は Summer の前に全部終わる"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>companion と距離の Remove が在る枝の切替。距離の Tick は Remove の前に止め、季節の Remove は 1 回。</summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_WithEnvironmentCompanionAndDistanceRemove_RemovesBranchOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true, cellScenes: true);
            await world.EnsureSpringAsync();
            await world.WaitAsync("companion ready", () => world.Find(DistanceWorld.SpringEnvironment) is { IsAvailable: true });
            Assert.That(world.Find(DistanceWorld.SpringEnvironment)!.Parent, Is.SameAs(world.Find(DistanceWorld.SpringOrigin)), "companion は源流の個体の下");

            world.Tick(DistanceWorld.OriginFarPoint + new Vector3(0f, 0f, 10000f));
            Assert.That(world.Backend.RemoveCount, Is.GreaterThanOrEqualTo(1), "前提: 距離の Remove を出した");

            var gate = new UniTaskCompletionSource();
            world.UnloadGates[DistanceWorld.SpringSeason] = gate;
            try
            {
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await AssertHeldOnRemoveAsync(world, switching, DistanceWorld.SpringSeason);
                Assert.That(world.Season.IsStreamingActive, Is.False, "発行元（距離 Tick）は Remove の前に止める");

                gate.TrySetResult();
                await Within(switching);
                Assert.That(world.RemoveCalls, Is.EqualTo(1));
                Assert.That(world.Find(DistanceWorld.SpringEnvironment), Is.Null, "companion は枝と一緒に閉じる");
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>同じ季節の再入（Spring → Summer → Spring）は、季節の個体ごとに Remove を 1 回ずつ出す。</summary>
        [UnityTest]
        public IEnumerator SameSeasonReentry_RemovesEachSeasonInstanceOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var spring = world.Find(DistanceWorld.SpringSeason)!;

            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            var summer = world.Find(DistanceWorld.SummerSeason)!;
            var gate = new UniTaskCompletionSource();
            world.UnloadGates[DistanceWorld.SummerSeason] = gate;
            try
            {
                var toSpring = world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None);
                await world.WaitAsync("second remove issued", () => world.RemoveCalls == 2);
                Assert.That(world.CountEvents("SeasonRemove:" + DistanceWorld.SummerSeason), Is.EqualTo(1));
                Assert.That(toSpring.Status, Is.EqualTo(UniTaskStatus.Pending));
                gate.TrySetResult();
                await Within(toSpring);
            }
            finally
            {
                gate.TrySetResult();
            }

            Assert.That(world.CountEvents("SeasonRemove:" + DistanceWorld.SpringSeason), Is.EqualTo(1));
            Assert.That(spring.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending));
            Assert.That(summer.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending));
            Assert.That(world.Find(DistanceWorld.SpringSeason), Is.Not.SameAs(spring), "2 本目の Spring は次の世代");
        });

        /// <summary>
        /// Season 直下の Atmosphere VFX は Lighting と同じ NecessaryAlways の子。その終わりは季節の Remove が待ち、Game は季節だけを Remove する。
        /// </summary>
        [UnityTest]
        public IEnumerator SpringAtmosphereVfx_SwitchRemovesSeasonOnly()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeSpringAtmosphere: true);
            await world.EnsureSpringAsync();
            var atmosphere = world.Find(DistanceWorld.SpringAtmosphere);
            Assert.That(atmosphere is { IsAvailable: true }, Is.True, "前提: Season の Add が NecessaryAlways の Atmosphere を載せている");

            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            Assert.That(world.RemoveCalls, Is.EqualTo(1), "Atmosphere を個別に Remove しない");
            Assert.That(atmosphere!.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending), "Atmosphere は季節の Remove で終わる");
            Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new DistanceSeasonIntegrationTests.Remnants(0, 0).ToString()), world.Describe("Spring の枝は Summer の前に全部終わる"));
        });

        /// <summary>
        /// AC10: StopWorldOperations の後: 季節の要求は InvalidOperationException、距離の driver と companion の driver は止まり、
        /// major Event の要求は Rejected で Add を出さず、停止の後に出た Add の要求は 0。停止は drain を await しない
        /// （ロード中のセルは停止と破棄の後も残り、Framework の撤去が回収する）。
        /// </summary>
        [UnityTest]
        public IEnumerator StopWorldOperations_RejectsNewIssues_DoesNotDrain()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync("AC10 cell loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                Assert.That(world.Season.IsStreamingActive, Is.True, "前提: 距離の driver が回っている");
                Assert.That(world.Season.IsCompanionRunning, Is.True, "前提: companion の driver が回っている");
                var adds = world.Scenes.AddIssued.Count;

                world.Season.StopWorldOperations();
                Assert.That(world.Season.IsStreamingActive, Is.False, world.Describe("AC10: the distance driver"));
                Assert.That(world.Season.IsCompanionRunning, Is.False, world.Describe("AC10: the companion driver"));

                var season = await CaptureAsync(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
                Assert.That(season, Is.InstanceOf<InvalidOperationException>(), world.Describe("AC10: the season request after the stop"));
                Assert.That(world.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Rejected), world.Describe("AC10: the major event after the stop"));
                world.Tick(DistanceWorld.FarPoint);
                world.Tick(DistanceWorld.NearPoint + new Vector3(0f, 0f, 250f));
                Assert.That(world.Scenes.AddIssued.Count, Is.EqualTo(adds), world.Describe("AC10: Adds after the stop"));

                // 破棄（OnPreUnLoaded の処理）は同期に戻り、ロード中のセルを待たない。
                world.Season.Dispose();
                Assert.That(world.Director.ContainsScene(cell), Is.True, world.Describe("AC10: the stop drained the loading cell"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>AC15: Ensure の失敗は WorldReady を同じ失敗にする。</summary>
        [UnityTest]
        public IEnumerator EnsureFailure_SetsWorldReadyException()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            world.OnCreated = created =>
            {
                if (created.SceneResource.Identity == DistanceWorld.SpringSeason)
                {
                    created.StabledAction = () => UniTask.FromException(new InvalidOperationException("ss3 season stabled fault"));
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss3 season stabled fault"));

            var ensure = await CaptureAsync(world.Season.EnsureInitialWorldAsync(CancellationToken.None));
            Assert.That(ensure, Is.InstanceOf<SceneAddException>(), world.Describe("AC15: the ensure failure"));
            var ready = await CaptureAsync(world.Season.WaitUntilWorldReady(CancellationToken.None));
            Assert.That(ready, Is.SameAs(ensure), world.Describe("AC15: WorldReady carries the ensure failure"));
            Assert.That(world.Season.IsWorldReady, Is.False);
        });

        /// <summary>
        /// Event が Live の間の切替は、Event の発行元を止めてから季節を Remove し、その完了の後に次の Season を Add する。
        /// Remove の間の Event の要求は拒否する。
        /// </summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_WithLiveMajorEvent_StopsEventBeforeRemover()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true);
            await world.EnsureSpringAsync();
            Assert.That(world.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Accepted));
            await world.WaitAsync("event ready", () => world.Find(MajorEventId) is { IsAvailable: true });
            var majorEvent = world.Find(MajorEventId)!;

            var gate = new UniTaskCompletionSource();
            world.UnloadGates[DistanceWorld.SpringSeason] = gate;
            try
            {
                var toSummer = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await AssertHeldOnRemoveAsync(world, toSummer, DistanceWorld.SpringSeason);
                Assert.That(world.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Rejected));

                gate.TrySetResult();
                await Within(toSummer);
                Assert.That(majorEvent.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending), "Event は季節の Remove で閉じる");
                Assert.That(world.RemoveCalls, Is.EqualTo(1));
                Assert.That(world.Scenes.CountAdds(MajorEventId), Is.EqualTo(1));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// Event の Add がロード中（PreLoad の窓・Unity のロード・OnLoaded）の間に切替を始める。季節の Remove はロード中の Event を
        /// 閉じ、その終わりまで戻らない。次の Season の Add は Remove の完了の後で、Event の個体は残らない。
        /// </summary>
        [UnityTest]
        public IEnumerator SeasonSwitch_DuringMajorEventAdd_WaitsForEventTerminal(
            [Values(EventAddPhase.CancelWindow, EventAddPhase.OutsideWindow, EventAddPhase.Initializing)] EventAddPhase phase)
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true);
            await world.EnsureSpringAsync();
            var gate = new UniTaskCompletionSource();
            switch (phase)
            {
                case EventAddPhase.CancelWindow:
                    world.OnCreated = created =>
                    {
                        if (created.SceneResource.Identity == MajorEventId)
                        {
                            created.PreLoadAction = _ => gate.Task;
                        }
                    };
                    break;
                case EventAddPhase.OutsideWindow:
                    world.Director.SceneLoadGates[MajorEventId] = gate;
                    break;
                case EventAddPhase.Initializing:
                    world.OnCreated = created =>
                    {
                        if (created.SceneResource.Identity == MajorEventId)
                        {
                            created.LoadedAction = _ => gate.Task;
                        }
                    };
                    break;
            }

            try
            {
                Assert.That(world.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Accepted));
                await world.WaitAsync("event loading", () => world.Director.ContainsScene(MajorEventId) && world.CreatedCount(MajorEventId) == 1);
                var majorEvent = world.Find(MajorEventId)!;

                var toSummer = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await AssertHeldOnRemoveAsync(world, toSummer, DistanceWorld.SpringSeason);

                gate.TrySetResult();
                await Within(toSummer);
                Assert.That(majorEvent.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending), world.Describe("the loading event ended"));
                Assert.That(world.Find(MajorEventId), Is.Null);
                Assert.That(world.RemoveCalls, Is.EqualTo(1));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new DistanceSeasonIntegrationTests.Remnants(0, 0).ToString()), world.Describe("Spring の枝は Summer の前に全部終わる"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        public enum EventAddPhase
        {
            CancelWindow,
            OutsideWindow,
            Initializing,
        }

        /// <summary>切替が季節の Remove で止まっている事（Pending、Remove は対象の季節に 1 回、次の季節は未発行）を 3 frame 保って確かめる。</summary>
        private static async UniTask AssertHeldOnRemoveAsync(DistanceWorld world, UniTask switching, string season)
        {
            await world.WaitAsync("remove issued", () => world.RemoveCalls >= 1);
            await world.HoldAsync(
                "held on the season Remove",
                () => switching.Status == UniTaskStatus.Pending
                      && world.CountEvents("SeasonRemove:" + season) == 1
                      && world.CreatedCount(DistanceWorld.SummerSeason) == 0);
        }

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
    }
}
