#nullable enable

using System;
using System.Collections;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class ScenesDebugCommandHandlerTests
    {
        [UnityTest]
        public IEnumerator Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow_Continued() => Continued.Test(async () =>
        {
            // SceneDirectorCancellationTests.UnloadScene_AfterPNR_RegistersPendingUnload と同じ手順。
            var director = SetupSingleScene();
            var gate = new UniTaskCompletionSource();
            director.UnitySceneLoadGate = gate;
            var handler = ScenesDebugCommand.CreateHandler(() => director);

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await UniTask.Yield();
            await UniTask.Yield();
            var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();
            await director.UnloadScene("TestScene");
            Continued.Replaced("前提: PoNR の後の UnloadScene は待ちに入る", director.HasPendingUnload("TestScene"), true, false);

            var during = handler("{}");
            var rows = ScenesPayloadReader.Parse(during.PayloadJson).scenes;
            Assert.That(during.Success, Is.True);
            Continued.Replaced("pendingUnload の行", string.Join(",", rows.Where(r => r.pendingUnload).Select(r => r.id)), "TestScene", "");
            Assert.That(rows.Single(r => r.id == "TestScene").state, Is.EqualTo(director.GetSceneState("TestScene").ToString()));

            gate.TrySetResult();
            await addTask;
            Assert.That(director.ContainsScene("TestScene"), Is.False, "旧い Add が戻った時には外れている");
            await ended;
            Continued.Seen("G2", "個体の終わりで片付いている");

            var after = handler("{}");
            Assert.That(ScenesPayloadReader.Parse(after.PayloadJson).scenes.Any(r => r.id == "TestScene"), Is.False,
                "unload の完了の後は行が無い");
            Assert.That(director.CaptureDebugSnapshot().PendingUnloads, Is.Empty, "写しの unload の待ちの集合も空");
        });
    }
}
