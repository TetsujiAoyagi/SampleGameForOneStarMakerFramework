#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine.TestTools;
using DistanceWorld = OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.DistanceWorld;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 実 Director で、発行済みの距離 Add と親の回収の順、Director の解体と季節切替を照合する。
    /// 木と組立は DistanceSeasonIntegrationTests の DistanceWorld を使う。
    /// </summary>
    [TestFixture]
    public sealed class DistanceBranchClosureTests : DistanceSeasonTestHost
    {
        /// <summary>
        /// 距離 Add を対象選択後・要求復帰前（Unity ロード中）に止め、切替で親を外してから Director を解体する。
        /// 閉鎖の観測と切替の失敗は Add の復帰より早く、同じ行き先の再要求も失敗する。解放後は全要求が決着し、残件 0。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeBeforeRequestReturns_FailsSwitch()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var distance = world.Season.Distance!;
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync("AC7 loading", () => world.Director.ContainsScene(cell) && world.Director.GetSceneState(cell) == SceneState.Loading);
                var cellCreated = world.CreatedCount(cell);

                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await world.WaitAsync("AC7 parent removed", () => world.CountEvents("Removed:" + DistanceWorld.SpringSeason) == 1);
                Assert.That(switching.Status, Is.EqualTo(UniTaskStatus.Pending), world.Describe("AC7: switch waits for the cell"));

                world.Director.Dispose();
                Assert.That(world.Director.Closed.IsCancellationRequested, Is.True, "AC7: Closed is observable immediately");
                await world.WaitAsync("AC7 switch failed", () => switching.Status != UniTaskStatus.Pending);
                Assert.That(world.Backend.AddReturned(cell), Is.EqualTo(0), world.Describe("AC7: switch must fail before the Add returns"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(0), world.Describe("AC7: Summer issued"));
                var failure = await CaptureAsync(switching);
                Assert.That(failure, Is.InstanceOf<ObjectDisposedException>(), world.Describe("AC7: switch failure type"));

                var again = await CaptureAsync(world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
                Assert.That(again, Is.InstanceOf<ObjectDisposedException>(), world.Describe("AC7: re-request after close"));

                gate.TrySetResult();
                await world.WaitAsync(
                    "AC7 settled",
                    () => world.Backend.AddReturned(cell) == 1
                          && world.Director.InFlightOperationCount == 0
                          && distance.PendingRequestCount == 0
                          && distance.LiveTargetCount == 0);
                Assert.That(world.CreatedCount(cell), Is.EqualTo(cellCreated), world.Describe("AC7: no extra creation"));
                Assert.That(world.Director.ContainsScene(cell), Is.False, world.Describe("AC7: no re-registration"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// 距離 Add の Factory の中から切替を同期で始める。親は子の登録より先に列挙を終える（兄弟の実撤去で止める）。
        /// 未登録の子は登録されずに対象なし・取消で終わり、旧親を作り直さず、残件 0 の後に Summer が一度だけ始まる。
        /// </summary>
        [UnityTest]
        public IEnumerator CloseDuringFactory_RejectsLateRegistration()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var sibling = new UniTaskCompletionSource();
            world.UnloadGates[DistanceWorld.SpringLighting] = sibling;
            UniTask? switching = null;
            world.OnCreated = created =>
            {
                if (created.SceneResource.Identity == cell && switching == null)
                {
                    switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                }
            };
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                Assert.That(switching, Is.Not.Null, "AC9: switch started from the factory");
                await world.WaitAsync("AC9 sibling gate", () => world.UnloadCount(DistanceWorld.SpringLighting) == 1);
                await world.HoldAsync(
                    "AC9 factory",
                    () => world.CountEvents("PreLoading:" + cell) == 0
                          && !world.Director.ContainsScene(cell)
                          && world.Director.ContainsScene(DistanceWorld.SpringSeason)
                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0);
                Assert.That(world.Backend.AddReturned(cell), Is.EqualTo(1), world.Describe("AC9: the Add ended"));

                sibling.TrySetResult();
                await world.WaitAsync("AC9 switched", () => switching!.Value.Status != UniTaskStatus.Pending);
                await switching!.Value;
                Assert.That(world.CreatedCount(cell), Is.EqualTo(1), world.Describe("AC9: cell factory calls"));
                Assert.That(world.CountEvents("PreLoading:" + cell), Is.EqualTo(0), world.Describe("AC9: late registration"));
                Assert.That(world.CreatedCount(DistanceWorld.SpringSeason), Is.EqualTo(1), world.Describe("AC9: old parent recreated"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new DistanceSeasonIntegrationTests.Remnants(0, 0, 0, 0, 0).ToString()), world.Describe("AC9: remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe("AC9: Summer once"));
            }
            finally
            {
                sibling.TrySetResult();
            }
        });

        /// <summary>
        /// 登録直後（状態 None）の子の最初の PreLoading 通知から切替を始める。親の列挙はその子に回収を予約し、
        /// 取消が効かなくても Stable 到達時に一度だけ撤去する。Stable 後のフックが投げる場合も（別の木）、予約した子だけを回収し元例外を伝える。
        /// </summary>
        [UnityTest]
        public IEnumerator CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild()
            => UniTask.ToCoroutine(async () =>
        {
            await ReclaimFromEventAsync(SceneState.PreLoading, null, "AC9 preloading");
            DisposeCurrentDirector();
            await ReclaimFromEventAsync(SceneState.PreLoading, new InvalidOperationException("stabled hook failed"), "AC9 preloading stabled-fault");
        });

        /// <summary>
        /// PreLoaded の通知内から切替を始める。取消の要求だけでは子は止まらず Stable へ進むが、
        /// 親の回収予約により対象は終わり、実撤去は 1 回。
        /// </summary>
        [UnityTest]
        public IEnumerator CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel()
            => UniTask.ToCoroutine(async () =>
        {
            await ReclaimFromEventAsync(SceneState.PreLoaded, null, "AC9 preloaded");
        });

        /// <summary>
        /// 凍結した必須表の外の追加テスト（外部実装レビュー P1-2）。PreLoaded の通知内から切替を始め、子の Stable 後のフックが
        /// OperationCanceledException で終わる。親の回収予約を持つその子だけを回収し、旧枝は空になって Summer が一度だけ始まる。
        /// 元の要求は既存の取消の分類（呼び手の取消でも親の離脱でもない取消は正常復帰）のとおり正常に戻る。
        /// </summary>
        [UnityTest]
        public IEnumerator CloseAtPreLoaded_StabledCancel_ReclaimsChild()
            => UniTask.ToCoroutine(async () =>
        {
            await ReclaimFromEventAsync(SceneState.PreLoaded, new OperationCanceledException("stabled hook canceled"), "P1-2 preloaded stabled-cancel");
        });

        /// <summary>
        /// 切替を一度も始めていない枝で、同じ季節の要求は no-op として成功し生成は増えない。Director だけを解体した後は
        /// 同じ季節の要求も ObjectDisposedException で失敗する。別の木では、切替中の Closed 通知から同じ行き先を要求しても失敗する。
        /// </summary>
        [UnityTest]
        public IEnumerator Closed_RejectsSameSeasonBeforeNoOp()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            await world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None);
            Assert.That(world.CreatedCount(DistanceWorld.SpringSeason), Is.EqualTo(1), world.Describe("AC7: same season is a no-op"));

            world.Director.Dispose();
            var closed = await CaptureAsync(world.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None));
            Assert.That(closed, Is.InstanceOf<ObjectDisposedException>(), world.Describe("AC7: same season after close"));
            Assert.That(world.CreatedCount(DistanceWorld.SpringSeason), Is.EqualTo(1), world.Describe("AC7: no creation after close"));

            DisposeCurrentDirector();
            var second = DistanceWorld.Build(this);
            await second.EnsureSpringAsync();
            var summerGate = new UniTaskCompletionSource();
            second.Director.SceneLoadGates[DistanceWorld.SummerSeason] = summerGate;
            UniTask? fromClosed = null;
            using var registration = second.Director.Closed.Register(
                () => fromClosed = second.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            try
            {
                var switching = second.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                await second.WaitAsync(
                    "AC7 summer loading",
                    () => second.Director.ContainsScene(DistanceWorld.SummerSeason)
                          && second.Director.GetSceneState(DistanceWorld.SummerSeason) == SceneState.Loading);
                second.Director.Dispose();
                Assert.That(fromClosed, Is.Not.Null, "AC7: re-request issued from Closed");
                var reRequest = await CaptureAsync(fromClosed!.Value);
                Assert.That(reRequest, Is.InstanceOf<ObjectDisposedException>(), second.Describe("AC7: re-request from Closed during switch"));

                summerGate.TrySetResult();
                await second.WaitAsync("AC7 switch ended", () => switching.Status != UniTaskStatus.Pending);
                var switchFailure = await CaptureAsync(switching);
                Assert.That(switchFailure, Is.InstanceOf<ObjectDisposedException>(), second.Describe("AC7: switch after close"));
            }
            finally
            {
                summerGate.TrySetResult();
            }
        });

        private async UniTask ReclaimFromEventAsync(SceneState trigger, Exception? fault, string scene)
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();
            var cell = DistanceWorld.SpringCell;
            var sibling = new UniTaskCompletionSource();
            world.UnloadGates[DistanceWorld.SpringLighting] = sibling;
            if (fault != null)
            {
                world.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == cell)
                    {
                        created.StabledAction = () => UniTask.FromException(fault);
                    }
                };
            }

            UniTask? switching = null;
            world.OnEvent = sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.StateChanged
                    && sceneEvent.State == trigger
                    && sceneEvent.SceneIdentify == cell
                    && switching == null)
                {
                    switching = world.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
                }
            };
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                Assert.That(switching, Is.Not.Null, scene + ": switch started from the notification");
                await world.WaitAsync(scene + " sibling gate", () => world.UnloadCount(DistanceWorld.SpringLighting) == 1);
                await world.WaitAsync(scene + " child reclaimed", () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1);
                await world.HoldAsync(
                    scene + " parent held by sibling",
                    () => world.Director.ContainsScene(DistanceWorld.SpringSeason)
                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0
                          && !world.Director.ContainsScene(cell));
                Assert.That(world.CountEvents("Removed:" + cell) + world.CountEvents("CancelCleanedUp:" + cell), Is.EqualTo(1), world.Describe(scene + ": child ended once"));
                // 取消は子を止めなかった（Stable に到達した）ことを対照にし、回収予約による実撤去が 1 回であることを見る。
                Assert.That(world.CountEvents("Added:" + cell), Is.EqualTo(1), world.Describe(scene + ": cancel alone did not stop the child"));
                Assert.That(world.UnloadCount(cell), Is.EqualTo(1), world.Describe(scene + ": child unloaded once"));
                if (fault is OperationCanceledException)
                {
                    Assert.That(world.Backend.AddFailure(cell), Is.Null, world.Describe(scene + ": cancel becomes a normal return"));
                }
                else if (fault != null)
                {
                    Assert.That(world.Backend.AddFailure(cell), Is.SameAs(fault), world.Describe(scene + ": original exception"));
                }

                sibling.TrySetResult();
                await world.WaitAsync(scene + " switched", () => switching!.Value.Status != UniTaskStatus.Pending);
                await switching!.Value;
                Assert.That(world.CreatedCount(DistanceWorld.SpringSeason), Is.EqualTo(1), world.Describe(scene + ": old parent recreated"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new DistanceSeasonIntegrationTests.Remnants(0, 0, 0, 0, 0).ToString()), world.Describe(scene + ": remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe(scene + ": Summer once"));
            }
            finally
            {
                sibling.TrySetResult();
            }
        }

        private static async UniTask<Exception?> CaptureAsync(UniTask task)
        {
            try
            {
                await task;
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }
    }
}
