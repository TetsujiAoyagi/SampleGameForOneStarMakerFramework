#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem.Api;
using SampleGame.InGame.Streaming;
using SampleGame.InGame.World;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.VFX;
using Object = UnityEngine.Object;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace SampleGame.Tests.Rendering.Vfx
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SeasonMajorEventPlayTests
    {
        [UnityTest]
        public IEnumerator SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected_Continued()
            => Continued.Test(async () =>
            {
                WriteGraphicsFacts();
                AssumeGraphicsSupported();
                UsePcQuality();
                await WithSessionAsync(CreateHost(RealFacts), async scenes =>
                {
                    var baseline = AllEffects();
                    var session = scenes.Session;
                    Assert.That(scenes.RequestEvent(), Is.EqualTo(MajorEventRequestResult.Accepted));

                    // キャンセル窓（PreLoading）を出て、Stable より前（Unity Scene のロード中）に Session を unload する。
                    // 本番の退出と同じく controller の待ちを通さない。
                    await WaitFramesUntilAsync(
                        () => scenes.EventState is SceneState.Loading or SceneState.Loaded or SceneState.WaitLoadChildScene,
                        "Event が窓の外のロードに入らない");
                    var stateAtUnload = scenes.EventState;
                    Assert.That(scenes.Director.IsSceneStable(EventIdentity), Is.False, "前提: Session の unload の時点で Event は Stable でない");

                    // 親が健全な間（Season は Event の Add 中も Stable）のロード中の同じ identity は AlreadyActive で、Add しない。
                    Assert.That(session.RequestMajorEvent(EventIdentity), Is.EqualTo(MajorEventRequestResult.AlreadyActive), "Session の unload の前のロード中の要求");
                    Assert.That(scenes.EventPreLoadingCount, Is.EqualTo(1), "ロード中の要求で Event の Add が発行された");

                    var eventInstance = ((IScenes)scenes.Director).Find(EventIdentity)!;
                    var unload = scenes.Director.UnloadScene(SessionIdentity, LoadingDisplayType.None);

                    // 同じフレームの中（frame を進めない）: Event はまだロード中で、Season の unload は drain の後なので始まっていない。
                    Assert.That(scenes.EventRemovedCount, Is.Zero, "前提: 要求の前に Event が終端した");
                    Assert.That(Continued.IsEnded(eventInstance), Is.False, "前提: 要求の前に Event が終わった");
                    Assert.That(scenes.Director.GetLoadedScene(SeasonIdentity) != null, Is.True, "Session の unload の開始の直後に Season の unload が始まった（drain の前）");
                    Assert.That(session.RequestMajorEvent(EventIdentity), Is.EqualTo(MajorEventRequestResult.Rejected), "Session の unload の開始の後の要求は Add しない");
                    Continued.Seen("G8", "閉じる途中の Session の下の要求は拒む");
                    await unload;
                Assert.That(Continued.IsEnded(eventInstance), Is.True, "Session の unload が、Event の終わりの前に戻った");

                    // 旧い Unload は部分木の drain の後に戻る: Event は戻る前に終端する。Season の unload（3 相の最初の PreUnloading）は、
                    // ロード中の Event が Active に着くか終端した後（drain の後）に始まり、Event は同じ 3 相の cohort で外れる。
                    Continued.Replaced("Session の unload が Event の終端の前に戻った", scenes.EventRemovedCount, 1, 0);
                    Assert.That(scenes.SeasonUnloadObserved, Is.True, "Season の PreUnloading を観測しない");
                    Assert.That(
                        scenes.EventStateAtSeasonUnload,
                        Is.Not.EqualTo(SceneState.Loading).And.Not.EqualTo(SceneState.Loaded).And.Not.EqualTo(SceneState.WaitLoadChildScene),
                        "Event のロード中に Season の unload が始まった（drain の前）");
                    Assert.That(scenes.SeasonRemovedCount, Is.EqualTo(1), "Session の unload の後に Season が残る");
                    await UniTask.NextFrame();
                    TestContext.Out.WriteLine($"stateAtUnload={stateAtUnload}\n" + string.Join("\n", scenes.Timeline));
                    Assert.That(scenes.Director.IsSceneLoaded(EventIdentity), Is.False, "Removed の次のフレームに Event の個体が残る");
                    Assert.That(StartedEffects(baseline).Count, Is.Zero, "Removed の次のフレームに Event の VisualEffect が残る");
                    Assert.That(scenes.EventSourceOwners(), Has.No.Member(AssetOwner.Scene(EventIdentity)), "Event の所有者が残る");
                    Continued.Seen("G2", "Session の unload の戻りの時点で Event が終わり、実体・VFX・所有者が残らない");
                    Assert.That(scenes.EventPreLoadingCount, Is.EqualTo(1), "Session の unload の後に Event の Add が発行された");
                });
            });
    }
}
