#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneDirectorDebugSnapshotTests
    {
        [UnityTest]
        public IEnumerator Capture_DuringCancelCleanup_ShowsLoadCanceled_Continued() => Continued.Test(async () =>
        {
            // SceneDirectorCancellationTests.AddScene_CancelDuringPreLoad_CleansUp と同じ手順で取消し、
            // 後始末が LoadCanceled に遷移した後の Unity Scene の unload の中で写す。
            var director = SetupSingleScene();
            var cts = new CancellationTokenSource();
            SceneDirectorDebugSnapshot? duringCleanup = null;

            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    cts.Cancel();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };
            director.UnitySceneUnloadAction = _ =>
            {
                duringCleanup = director.CaptureDebugSnapshot();
                return UniTask.CompletedTask;
            };

            try
            {
                await director.AddScene("TestScene", null, cts.Token);
                Assert.Fail("OperationCanceledException が throw されるべき");
            }
            catch (OperationCanceledException)
            {
                // 期待通り
            }
            finally
            {
                cts.Dispose();
            }

            Continued.AssertClean("G2", "TestScene");
            Continued.Seen("G2", "Add の戻りの時点で片付いている");
            Continued.Premise("取消の片付けの unload の中で写せた", duringCleanup != null, true, false);
            var state = duringCleanup == null ? "none" : duringCleanup.Scenes.Single(s => s.Id == "TestScene").State.ToString();
            Continued.Replaced("途中の状態をそのまま写す", state, "LoadCanceled", "none");
            Assert.That(director.ContainsScene("TestScene"), Is.False, "写しの後も後始末が完了する");
            Assert.That(director.CaptureDebugSnapshot().Scenes, Is.Empty);
        });
    }
}
