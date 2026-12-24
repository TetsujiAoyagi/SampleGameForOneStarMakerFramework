#nullable enable

using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public partial class SceneDirectorCancellationTests
    {
        [UnityTest]
        public IEnumerator UnloadScene_AfterPNR_RegistersPendingUnload_Continued()
            => Continued.Test(async () =>
        {
            var director = SetupSingleScene();

            var gate = new UniTaskCompletionSource();
            director.UnitySceneLoadGate = gate;

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);

            await UniTask.Yield();
            await UniTask.Yield();

            var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();
            await director.UnloadScene("TestScene");

            Continued.Replaced("PNR 通過後の UnloadScene はペンディングに登録されるべき", director.HasPendingUnload("TestScene"), true, false);

            gate.TrySetResult();
            await addTask;
            Assert.That(director.ContainsScene("TestScene"), Is.False, "旧い Add が戻った時には外れている");
            await ended;
            Continued.Seen("G2", "個体の終わりで片付いている");

            Assert.IsFalse(director.ContainsScene("TestScene"),
                "ペンディングアンロードは Stable 到達後に自動実行されるべき");
            Assert.IsFalse(director.HasPendingUnload("TestScene"),
                "ペンディングは実行後にクリアされるべき");
        });
    }
}
