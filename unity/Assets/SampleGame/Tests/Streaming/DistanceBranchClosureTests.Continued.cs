#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine.TestTools;
using DistanceWorld = OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.DistanceWorld;
using OneStarMaker.Tests.SceneSystem.KernelWiring;
using System.Linq;

namespace OneStarMaker.Tests.Streaming
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class DistanceBranchClosureTests
    {
        private async UniTask ReclaimFromEventAsync_Continued(SceneState trigger, Exception? fault, string scene)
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
                await world.HoldAsync(
                    scene + " parent held by sibling",
                    () => world.Director.ContainsScene(DistanceWorld.SpringSeason)
                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0);
                sibling.TrySetResult();
                await world.WaitAsync(scene + " child reclaimed", () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1);
                Assert.That(world.CountEvents("Removed:" + cell) + world.CountEvents("CancelCleanedUp:" + cell), Is.EqualTo(1), world.Describe(scene + ": child ended once"));
                // SS-1（T11）: 子は自分の群の締切（Unity ロードの開始）の前なので、親の撤去は子を取り消す。
                // 以前は取消が無視されて Stable に到達し、回収の予約で外していた（Added 1・実撤去 1）。
                Assert.That(world.CountEvents("CancelCleanedUp:" + cell), Is.EqualTo(1), world.Describe(scene + ": canceled in the window"));
                Assert.That(world.CountEvents("Added:" + cell), Is.EqualTo(0), world.Describe(scene + ": the cancel stops the child before its Unity load"));
                // 取消の掃除も Unity の unload の呼び出しを 1 回行う（実ロード 0 とは別に数える。revision 12 で 1 のまま見ると決めた）。
                Continued.Replaced(scene + ": the cancel cleanup calls the unload once", world.UnloadCount(cell), 1, 0);
                // Stable 後のフックの設定（fault）は、子が hook に届かないので効かない。セルの要求は親の撤去で Ready に達せずに終わり、
                // backend の Add は例外で終わる（WorldStreamingController が観測し、G-6 の再照合が拾う）。
                Assert.That(world.Backend.AddFailure(cell), Is.InstanceOf<SceneAddException>(), world.Describe(scene + ": the canceled Add ends as not ready"));
                Continued.Seen("G1", scene + ": セルの Add が、Ready に達しない理由で決着");

                await world.WaitAsync(scene + " switched", () => switching!.Value.Status != UniTaskStatus.Pending);
                await switching!.Value;
                var cellEnd = world.Events.ToList().IndexOf("CancelCleanedUp:" + cell);
                var seasonEnd = world.Events.ToList().IndexOf("Removed:" + DistanceWorld.SpringSeason);
                Assert.That(cellEnd, Is.GreaterThanOrEqualTo(0), world.Describe(scene + ": セルの終わりの記録"));
                Assert.That(cellEnd, Is.LessThan(seasonEnd), world.Describe(scene + ": G5: セルの終わりが季節より先"));
                Continued.AssertClean(scene, DistanceWorld.SpringSeason, DistanceWorld.SpringLighting, DistanceWorld.SpringOrigin, cell);
                Continued.Seen("G2 G5", scene + ": セルが 1 回だけ、季節より先に終わり、旧い枝が片付いている");
                Assert.That(world.CreatedCount(DistanceWorld.SpringSeason), Is.EqualTo(1), world.Describe(scene + ": old parent recreated"));
                Assert.That(world.BeforeSummer!.ToString(), Is.EqualTo(new DistanceSeasonIntegrationTests.Remnants(0, 0).ToString()), world.Describe(scene + ": remnants before Summer"));
                Assert.That(world.CreatedCount(DistanceWorld.SummerSeason), Is.EqualTo(1), world.Describe(scene + ": Summer once"));
            }
            finally
            {
                sibling.TrySetResult();
            }
        }

        [UnityTest]
        public IEnumerator CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild_Continued()
            => Continued.Test(async () =>
        {
            await ReclaimFromEventAsync_Continued(SceneState.PreLoading, null, "AC9 preloading");
            DisposeCurrentDirector();
            await ReclaimFromEventAsync_Continued(SceneState.PreLoading, new InvalidOperationException("stabled hook failed"), "AC9 preloading stabled-fault");
        });

        [UnityTest]
        public IEnumerator CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel_Continued()
            => Continued.Test(async () =>
        {
            await ReclaimFromEventAsync_Continued(SceneState.PreLoaded, null, "AC9 preloaded");
        });

        [UnityTest]
        public IEnumerator CloseAtPreLoaded_StabledCancel_ReclaimsChild_Continued()
            => Continued.Test(async () =>
        {
            await ReclaimFromEventAsync_Continued(SceneState.PreLoaded, new OperationCanceledException("stabled hook canceled"), "AC9 preloaded stabled-cancel");
        });
    }
}
