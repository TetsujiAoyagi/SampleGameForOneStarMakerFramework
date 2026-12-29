#nullable enable

using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.Rendering.Vfx;
using SampleGame.InGame.Streaming;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 旧い枝の発行元が遅れて出した要求が次の枝（同じ名前の季節の次の世代を含む）に作用しない事と、停止・失敗・取消の後の
    /// 枝の扱いを、実 Director の上で確かめる。旧い枝の参照（backend・companion の driver）は controller の factory から受け取り、
    /// 直接呼んで最悪の時点を作る（Tick は同期なので、実経路では「停止の前に出た要求が後で届く」が起きないため）。
    /// </summary>
    public sealed partial class DistanceSeasonIntegrationTests
    {
        /// <summary>
        /// AC1: 季節 S1 の枝の backend の Add は、S1 の Remove の後も、同じ名前の次の世代 S2 が Ready になった後も拒否で終わり、
        /// どの季節の下にもセルを作らない。S2 の枝の backend の Add は S2 の下に作る。
        /// </summary>
        [UnityTest]
        public IEnumerator OldBranchDistanceAdd_AfterSameSeasonReentry_IsRejected()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var s1 = world.Find(DistanceWorld.SpringSeason)!;
            var oldBackend = world.BranchBackends[0];

            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            var afterRemove = await CaptureAsync(oldBackend.RequestAdd(cell, 0));
            Assert.That(afterRemove, Is.InstanceOf<SceneRequestRejectedException>(), world.Describe("AC1: the old Add after S1's Remove"));
            Assert.That(world.CreatedCount(cell), Is.Zero, world.Describe("AC1: no cell after S1's Remove"));
            Assert.That(world.CreatedCount(DistanceWorld.SpringSeason), Is.EqualTo(1), world.Describe("AC1: the old Add recreated the season"));

            await Within(world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None));
            var s2 = world.Find(DistanceWorld.SpringSeason)!;
            Assert.That(s2, Is.Not.SameAs(s1), "前提: S2 は同じ名前の次の世代");
            Assert.That(s2.IsAvailable, Is.True, "前提: S2 は Ready");

            var afterReentry = await CaptureAsync(oldBackend.RequestAdd(cell, 0));
            Assert.That(afterReentry, Is.InstanceOf<SceneRequestRejectedException>(), world.Describe("AC1: the old Add after S2 Ready"));
            await world.HoldAsync("AC1: no cell under S2 from the old backend", () => world.Find(cell) == null && world.CreatedCount(cell) == 0);

            var current = world.BranchBackends[world.BranchBackends.Count - 1];
            await Within(current.RequestAdd(cell, 0));
            var created = world.Find(cell);
            Assert.That(created, Is.Not.Null, world.Describe("AC1: the S2 backend creates the cell"));
            Assert.That(created!.Parent, Is.SameAs(s2), world.Describe("AC1: the cell is under S2"));
        });

        /// <summary>
        /// AC2: S1 の枝の backend の Remove は、S2 の下の同じ名前のセルを外さない（ロード中でも Ready でも）。task は正常に完了する。
        /// S2 の枝の backend の Remove は外す。
        /// </summary>
        [UnityTest]
        public IEnumerator OldBranchDistanceRemove_DoesNotRemoveNextBranchCell()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var oldBackend = world.BranchBackends[0];
            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            await Within(world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None));
            var s2 = world.Find(DistanceWorld.SpringSeason)!;
            var current = world.BranchBackends[world.BranchBackends.Count - 1];

            // ロード中（Ready の前）の S2 のセル。
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            UniTask add;
            try
            {
                add = current.RequestAdd(cell, 0).Preserve();
                await world.WaitAsync("AC2 loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                var loading = world.Find(cell)!;
                Assert.That(loading.Parent, Is.SameAs(s2), "前提: ロード中のセルは S2 の下");

                await Within(oldBackend.RequestRemove(cell));
                Assert.That(loading.IsClosing, Is.False, world.Describe("AC2: the old Remove closed the loading cell"));

                world.Director.SceneLoadGates.Remove(cell);
                gate.TrySetResult();
                await Within(add);
                Assert.That(loading.IsAvailable, Is.True, world.Describe("AC2: the loading cell reaches Ready"));
            }
            finally
            {
                gate.TrySetResult();
            }

            // Ready の S2 のセル。
            var ready = world.Find(cell)!;
            await Within(oldBackend.RequestRemove(cell));
            Assert.That(ready.IsAvailable, Is.True, world.Describe("AC2: the old Remove removed the ready cell"));
            await world.HoldAsync("AC2: the cell stays", () => ready.IsAvailable && ready.WhenEnded.Status == UniTaskStatus.Pending);

            await Within(current.RequestRemove(cell));
            Assert.That(ready.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending), world.Describe("AC2: the S2 backend removes the cell"));
            Assert.That(world.Find(cell), Is.Null, world.Describe("AC2: no cell after the S2 Remove"));
        });

        /// <summary>
        /// AC5: 照合がセルの個体 C1 を引いた後、C1 が外され、同じ名前の次の世代 C1' が Ready になってから C1 を親に出た companion の Add は
        /// 拒否で終わり（警告しない）、C1' の下に companion を作らない。
        /// </summary>
        [UnityTest]
        public IEnumerator CompanionAdd_AfterCellReentry_IsRejected()
            => UniTask.ToCoroutine(async () =>
        {
            var logger = new FakeVfxLogger();
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true, cellScenes: true, logger: logger);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var companion = DistanceWorld.SpringCellEnvironment;
            var driver = world.CompanionDrivers[0];
            // 実時間の loop が C1' に companion を出すのを止め、照合の 1 歩だけを test が進める。
            driver.Stop();

            world.Tick(DistanceWorld.NearPoint);
            await world.WaitAsync("AC5 C1 ready", () => world.Find(cell) is { IsAvailable: true });
            var c1 = world.Find(cell)!;
            world.Tick(DistanceWorld.FarPoint);
            await world.WaitAsync("AC5 C1 removed", () => c1.WhenEnded.Status != UniTaskStatus.Pending && world.Backend.RemoveReturned(cell) == 1);
            world.Tick(DistanceWorld.NearPoint);
            await world.WaitAsync("AC5 C1' ready", () => world.Find(cell) is { IsAvailable: true });
            var c1Next = world.Find(cell)!;
            Assert.That(c1Next, Is.Not.SameAs(c1), "前提: C1' は次の世代");
            var warnings = logger.WarningCount;

            await Within(driver.TryAddAsync(c1, companion, CancellationToken.None));

            await world.HoldAsync("AC5: no companion under C1'", () => world.Find(companion) == null && world.CreatedCount(companion) == 0);
            Assert.That(logger.WarningCount, Is.EqualTo(warnings), world.Describe("AC5: the rejection after the cell left is not a warning"));
        });

        /// <summary>
        /// AC5: companion の driver は枝の生成の時の季節の個体と距離の driver を固定して持つ。切替の後に旧い枝の driver の照合を
        /// 直接呼んでも、次の枝のセルに companion を出さない。
        /// </summary>
        [UnityTest]
        public IEnumerator CompanionDriver_OldBranch_DoesNotIssueToNextBranch()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true, cellScenes: true);
            await world.EnsureSpringAsync();
            var oldDriver = world.CompanionDrivers[0];

            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            await Within(world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None));
            var currentDriver = world.CompanionDrivers[world.CompanionDrivers.Count - 1];
            // 今の枝の driver の実時間の loop は止め、旧い枝の driver の照合だけを見る。
            currentDriver.Stop();
            world.Tick(DistanceWorld.NearPoint);
            await world.WaitAsync("AC5 next branch cell ready", () => world.Find(DistanceWorld.SpringCell) is { IsAvailable: true });
            Assert.That(world.Season.GetResidentCellIdentities(), Does.Contain(DistanceWorld.SpringCell), "前提: 次の枝のセルが resident");
            var addsBefore = world.Scenes.CountAdds(DistanceWorld.SpringCellEnvironment);

            await Within(oldDriver.ReconcileOnceAsync(CancellationToken.None));

            await world.HoldAsync(
                "AC5: the old driver issues nothing to the next branch",
                () => world.Scenes.CountAdds(DistanceWorld.SpringCellEnvironment) == addsBefore
                      && world.Find(DistanceWorld.SpringCellEnvironment) == null);
        });

        /// <summary>
        /// AC8: 源流の Add が失敗したら、季節の個体の Remove を 1 回 await して枝（季節と源流）を外し、元の失敗を投げる。
        /// </summary>
        [UnityTest]
        public IEnumerator OriginFailure_RemovesSeasonSubtreeOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            world.OnCreated = created =>
            {
                if (created.SceneResource.Identity == DistanceWorld.SpringOrigin)
                {
                    created.StabledAction = () => UniTask.FromException(new InvalidOperationException("ss3 origin stabled fault"));
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss3 origin stabled fault"));

            var failure = await CaptureAsync(world.Season.EnsureInitialWorldAsync(CancellationToken.None));

            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), world.Describe("AC8: the original origin failure"));
            Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("AC8: one season Remove"));
            Assert.That(world.Find(DistanceWorld.SpringSeason), Is.Null, world.Describe("AC8: the season was removed before the failure returned"));
            Assert.That(world.Find(DistanceWorld.SpringOrigin), Is.Null, world.Describe("AC8: the origin was removed"));
            Assert.That(world.Season.IsWorldReady, Is.False);
            Assert.That(world.Season.IsStreamingActive, Is.False);
            // WorldReady も同じ失敗で終わる（観測しておく。観測しない失敗は後の test の未観測例外のログになる）。
            var ready = await CaptureAsync(world.Season.WaitUntilWorldReady(CancellationToken.None));
            Assert.That(ready, Is.SameAs(failure), world.Describe("AC8: WorldReady carries the failure"));
        });

        /// <summary>
        /// AC10（再入）: 1 回の Tick で 2 つのセルの Add が出る配置で、1 つ目のセルの PreLoading の通知の中から同期に停止すると、
        /// 同じ Tick の 2 つ目のセルの Add は内側（IScenes）へ届かず、その個体は作られない。
        /// </summary>
        [UnityTest]
        public IEnumerator StopReenteredDuringTick_BlocksRemainingCellAdds()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeSecondCell: true);
            await world.EnsureSpringAsync();
            var stopped = false;
            world.OnEvent = sceneEvent =>
            {
                if (!stopped
                    && sceneEvent.Type == SceneEventType.StateChanged
                    && sceneEvent.State == SceneState.PreLoading
                    && sceneEvent.SceneIdentify == DistanceWorld.SpringCell)
                {
                    stopped = true;
                    world.Season.StopWorldOperations();
                }
            };

            world.Tick(DistanceWorld.NearPoint);

            Assert.That(stopped, Is.True, "前提: 1 つ目のセルの PreLoading の中で停止した");
            Assert.That(world.Backend.AddCount, Is.EqualTo(2), world.Describe("前提: 同じ Tick で 2 つの Add を出した"));
            Assert.That(world.Scenes.CountAdds(DistanceWorld.SpringSecondCell), Is.Zero, world.Describe("AC10: the second Add reached IScenes"));
            await world.HoldAsync(
                "AC10: the second cell is not created",
                () => world.Find(DistanceWorld.SpringSecondCell) == null && world.CreatedCount(DistanceWorld.SpringSecondCell) == 0);
            Assert.That(world.Backend.AddFailure(DistanceWorld.SpringSecondCell), Is.InstanceOf<InvalidOperationException>(), world.Describe("AC10: the gated Add fails"));
        });

        /// <summary>
        /// AC10: 季節の Ready の後・源流の Add の前に停止すると、源流の Add は出ず、driver は Start しない。
        /// </summary>
        [UnityTest]
        public IEnumerator StopAfterSeasonReady_DoesNotIssueOriginOrStartDrivers()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            world.OnEvent = sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == DistanceWorld.SpringSeason)
                {
                    world.Season.StopWorldOperations();
                }
            };

            var ensure = await CaptureAsync(world.Season.EnsureInitialWorldAsync(CancellationToken.None));

            Assert.That(ensure, Is.Null, world.Describe("前提: Ensure は取消を WorldReady の取消として扱って戻る"));
            Assert.That(world.Scenes.CountAdds(DistanceWorld.SpringOrigin), Is.Zero, world.Describe("AC10: the origin Add was issued after the stop"));
            await world.HoldAsync("AC10: no origin", () => world.Find(DistanceWorld.SpringOrigin) == null && world.CreatedCount(DistanceWorld.SpringOrigin) == 0);
            Assert.That(world.Season.IsStreamingActive, Is.False, world.Describe("AC10: the distance driver started"));
            Assert.That(world.Season.IsCompanionRunning, Is.False, world.Describe("AC10: the companion driver started"));
            Assert.That(world.Season.IsWorldReady, Is.False);
        });

        /// <summary>
        /// AC10: 初回の Ensure で源流が Ready になった後、WorldReady の完了の継続から同期に停止すると、復帰した後に距離の driver も
        /// companion の driver も Start せず、その後に Add は出ない。
        /// </summary>
        [UnityTest]
        public IEnumerator StopInWorldReadyContinuation_DoesNotStartDrivers()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            StopOnWorldReadyAsync(world).Forget();

            await Within(world.Season.EnsureInitialWorldAsync(CancellationToken.None));

            Assert.That(world.Season.IsWorldReady, Is.True, "前提: WorldReady は完了した");
            Assert.That(world.Season.IsStreamingActive, Is.False, world.Describe("AC10: the distance driver started after the stop"));
            Assert.That(world.Season.IsCompanionRunning, Is.False, world.Describe("AC10: the companion driver runs after the stop"));
            var adds = world.Scenes.AddIssued.Count;
            world.Tick(DistanceWorld.NearPoint);
            await world.HoldAsync("AC10: no Add after the stop", () => world.Scenes.AddIssued.Count == adds && world.Find(DistanceWorld.SpringCell) == null);
        });

        private static async UniTaskVoid StopOnWorldReadyAsync(DistanceWorld world)
        {
            try
            {
                await world.Season.WaitUntilWorldReady(CancellationToken.None);
            }
            catch (Exception)
            {
                return;
            }

            world.Season.StopWorldOperations();
        }

        /// <summary>
        /// AC11: controller は枝ごとに別の backend を作り、親をその枝の季節の個体の参照で持つ。Spring → Summer → Spring の後に
        /// 1 本目の枝の backend を直接呼ぶと、Add は拒否で終わって 2 本目の Season_Spring の下にセルを作らず、Remove はそのセルを外さない。
        /// </summary>
        [UnityTest]
        public IEnumerator SameSeasonReentry_OldBranchBackend_DoesNotReachNextSeason()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            await Within(world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None));
            Assert.That(world.BranchBackends, Has.Count.EqualTo(3), "前提: 枝ごとに backend を作った");
            var first = world.BranchBackends[0];
            var third = world.BranchBackends[2];
            Assert.That(first, Is.Not.SameAs(third), world.Describe("AC11: the branch backends are separate"));
            var s2 = world.Find(DistanceWorld.SpringSeason)!;

            var lateAdd = await CaptureAsync(first.RequestAdd(cell, 0));
            Assert.That(lateAdd, Is.InstanceOf<SceneRequestRejectedException>(), world.Describe("AC11: the first branch Add"));
            Assert.That(world.Find(cell), Is.Null, world.Describe("AC11: the first branch Add created a cell"));

            await Within(third.RequestAdd(cell, 0));
            var live = world.Find(cell)!;
            Assert.That(live.Parent, Is.SameAs(s2), "前提: 3 本目の枝のセルは S2 の下");

            var joinAdd = await CaptureAsync(first.RequestAdd(cell, 0));
            Assert.That(joinAdd, Is.InstanceOf<SceneRequestRejectedException>(), world.Describe("AC11: the first branch Add joined the S2 cell"));
            await Within(first.RequestRemove(cell));
            await world.HoldAsync("AC11: the first branch Remove keeps the S2 cell", () => live.IsAvailable && world.Find(cell) == live);
        });

        /// <summary>
        /// AC16: 季節 S が Ready の後、源流の Ready の前に切替の ct を取り消すと、切替は OperationCanceledException で終わり、
        /// 次の別の季節の要求は S の Remove が戻った後に発行される（S が残ったまま次の季節が Ready にならない）。
        /// </summary>
        [UnityTest]
        public IEnumerator CanceledAfterSeasonReady_NextRequestRemovesSeasonFirst()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[DistanceWorld.SpringOrigin] = gate;
            try
            {
                using var cts = new CancellationTokenSource();
                var first = world.Season.RequestSeasonAsync("Spring", 0, 4, cts.Token);
                await world.WaitAsync(
                    "AC16 origin loading",
                    () => world.Find(DistanceWorld.SpringSeason) is { IsAvailable: true }
                          && world.Director.ContainsScene(DistanceWorld.SpringOrigin)
                          && world.Director.GetSceneState(DistanceWorld.SpringOrigin) == SceneState.Loading);
                var season = world.Find(DistanceWorld.SpringSeason)!;
                cts.Cancel();
                var canceled = await CaptureAsync(first);
                Assert.That(canceled, Is.InstanceOf<OperationCanceledException>(), world.Describe("AC16: the canceled switch"));

                world.Director.SceneLoadGates.Remove(DistanceWorld.SpringOrigin);
                gate.TrySetResult();
                await world.HoldAsync("AC16: the season stays after the cancel", () => season.IsAvailable);

                await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
                Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("AC16: the next request removed S"));
                Assert.That(season.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending), world.Describe("AC16: S ended"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new Remnants(0, 0).ToString()), world.Describe("AC16: S's branch before Summer"));
                Assert.That(world.Find(DistanceWorld.SummerSeason) is { IsAvailable: true }, Is.True, world.Describe("AC16: Summer ready"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // ─── 差し戻し（外部実装レビュー EX-1・EX-2）で足した物 ───

        /// <summary>
        /// AC10（EX-1）: 切替で次の季節の Ready の通知の中から同期に停止すると、その後に作られかけた枝の発行元も止まっていて、
        /// 停止の後の major Event の要求は Rejected で、Event の Add は IScenes へ届かない。
        /// </summary>
        [UnityTest]
        public IEnumerator StopInSeasonReady_RejectsMajorEventAfterStop()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this, includeCompanionAndEvent: true);
            await world.EnsureSpringAsync();
            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            var springReady = 0;
            world.OnEvent = sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == DistanceWorld.SpringSeason)
                {
                    springReady++;
                    world.Season.StopWorldOperations();
                }
            };

            // 切替の ct は停止と結ばれていない（季節の Add は停止で取り下げられず、Ready の後に枝の確立へ進む）。
            var switching = await CaptureAsync(world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None));
            Assert.That(springReady, Is.EqualTo(1), "前提: 次の Season_Spring の Ready の中で停止した");
            Assert.That(switching, Is.InstanceOf<OperationCanceledException>(), world.Describe("前提: 停止で切替は取消で終わる"));

            var eventAdds = world.Scenes.CountAdds(DistanceWorld.SpringEvent);
            Assert.That(world.Season.RequestMajorEvent(DistanceWorld.SpringEvent), Is.EqualTo(MajorEventRequestResult.Rejected), world.Describe("EX-1: the event request after the stop"));
            Assert.That(world.Scenes.CountAdds(DistanceWorld.SpringEvent), Is.EqualTo(eventAdds), world.Describe("EX-1: the event Add reached IScenes after the stop"));
            await world.HoldAsync("EX-1: no event after the stop", () => world.Find(DistanceWorld.SpringEvent) == null && world.CreatedCount(DistanceWorld.SpringEvent) == 0);
            Assert.That(world.Season.IsStreamingActive, Is.False, world.Describe("EX-1: the distance driver started"));
            Assert.That(world.Season.IsCompanionRunning, Is.False, world.Describe("EX-1: the companion driver started"));
        });

        /// <summary>
        /// AC10（EX-1 の近接）: 切替の終わりに companion の driver の Start の中から同期に停止すると、その後に距離の driver を Start しない
        /// （停止を巻き戻さない）。
        /// </summary>
        [UnityTest]
        public IEnumerator StopInCompanionStart_DoesNotStartDistanceDriver()
            => UniTask.ToCoroutine(async () =>
        {
            DistanceWorld? world = null;
            var armed = false;
            var stops = 0;
            var logger = new CallbackLogger(message =>
            {
                if (armed && message.Contains("SessionCellCompanionLoadDriver loop started"))
                {
                    armed = false;
                    stops++;
                    world!.Season.StopWorldOperations();
                }
            });
            world = DistanceWorld.Build(this, logger: logger);
            await world.EnsureSpringAsync();
            Assert.That(world.Season.IsStreamingActive, Is.True, "前提: 初回の枝で距離の driver は回っている");

            armed = true;
            await Within(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));

            Assert.That(stops, Is.EqualTo(1), "前提: Summer の companion の driver の Start の中で停止した");
            Assert.That(world.Season.IsStreamingActive, Is.False, world.Describe("EX-1: the distance driver started after the stop"));
            Assert.That(world.Season.IsCompanionRunning, Is.False, world.Describe("EX-1: the companion driver runs after the stop"));
        });

        /// <summary>
        /// AC8・AC9（EX-2）: 源流の Add が失敗し、回収の季節の Remove が部分木の解放の失敗で終わると、その季節は外し終えていない物として残る。
        /// 次の別の季節の要求は、片付けを 1 回やり直し、まだ残っていれば <see cref="SceneReleaseFailedException"/> で失敗して次の季節を発行しない。
        /// 片付くようになった後の要求は、次の季節へ進む。
        /// </summary>
        [UnityTest]
        public IEnumerator OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            world.OnCreated = created =>
            {
                if (created.SceneResource.Identity == DistanceWorld.SpringOrigin)
                {
                    created.StabledAction = () => UniTask.FromException(new InvalidOperationException("ss3 ex2 origin stabled fault"));
                }
            };
            world.UnloadFaults[DistanceWorld.SpringLighting] = new InvalidOperationException("ss3 ex2 lighting release fault");
            LogAssert.Expect(LogType.Exception, new Regex("ss3 ex2 origin stabled fault"));
            LogAssert.Expect(LogType.Exception, new Regex("ss3 ex2 lighting release fault"));

            var failure = await CaptureAsync(world.Season.EnsureInitialWorldAsync(CancellationToken.None));
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), world.Describe("前提: 源流の失敗"));
            // WorldReady も同じ失敗で終わる（観測しない失敗は後の test の未観測例外のログになる）。
            await CaptureAsync(world.Season.WaitUntilWorldReady(CancellationToken.None));
            Assert.That(world.RemoveCalls, Is.EqualTo(1), world.Describe("前提: 回収の季節の Remove を 1 回出した"));

            var next = await CaptureAsync(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            Assert.That(next, Is.InstanceOf<SceneReleaseFailedException>(), world.Describe("EX-2: the next season request"));
            Assert.That(world.Scenes.CountAdds(DistanceWorld.SummerSeason), Is.Zero, world.Describe("EX-2: the next season Add reached IScenes"));
            await world.HoldAsync("EX-2: Summer is not created", () => world.CreatedCount(DistanceWorld.SummerSeason) == 0);
            await world.WaitAsync(
                "EX-2 flows settled",
                () => world.Director.OpenStageCount == 0 && world.Director.OpenRequestCount == 0 && world.Director.OpenRemovalCount == 0);
            world.UnloadFaults.Clear();
            await SwitchToSummerAsync(world);
        });

        /// <summary>整形したメッセージを同期に渡す logger（driver の処理の中の決まった時点から再入する test 用）。</summary>
        private sealed class CallbackLogger : Microsoft.Extensions.Logging.ILogger
        {
            private readonly Action<string> _onMessage;

            internal CallbackLogger(Action<string> onMessage)
            {
                _onMessage = onMessage;
            }

            public void Log<TState>(
                Microsoft.Extensions.Logging.LogLevel logLevel,
                Microsoft.Extensions.Logging.EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
                => _onMessage(formatter(state, exception));

            public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        }
    }
}
