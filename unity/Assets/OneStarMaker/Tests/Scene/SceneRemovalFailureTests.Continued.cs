#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneRemovalFailureTests
    {
        [UnityTest]
        public IEnumerator CleanupFaults_CancelCleanup_ContinueLoggedOnce_Continued() => Continued.Test(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var entered = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "D"))
                {
                    created.PreLoadAction = ct =>
                    {
                        entered = true;
                        ct.Register(() => throw new InvalidOperationException("d cancel callback fault"));
                        return UniTask.Never(ct);
                    };
                    created.AfterUnLoadAction = () => throw new InvalidOperationException("d AfterUnload fault");
                }
            };

            var addD = Scenes.AddChild(p, "D");
            var d = addD.Instance!;
            await WaitAsync("AC5(b) D in PreLoad", () => entered);
            // 取消の継続（PreLoad の待ちの終わり → 取消の掃除）は Cancel の中で同期に走るので、AfterUnload の記録が先になる。
            Continued.ExpectLog(false, true, LogType.Error, CleanupLog("cancel callback", "D", "d cancel callback fault"));
            LogAssert.Expect(LogType.Error, CleanupLog("OnAfterUnLoadedImpl", "D", "d AfterUnload fault"));
            Continued.ExpectLog(true, false, LogType.Error, CleanupLog("cancel callback", "D", "d cancel callback fault"));

            var end = await Within(Continued.Clean(Scenes.Remove(p), "P", "D"));
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), "AC5(b): Remove(P) returns normally");
            Assert.That(Ended(d), Is.True, "AC5(b): D ended");
            Assert.That((await Within(d.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(NotReady(await CaptureAsync(addD.AsUniTask()), "AC5(b) D").End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Continued.Seen("G1 G2 G7", "2 つの片付けの例外が 1 回ずつ log に出て、D の要求が決着し、Remove(P) の決着で全部片付いている");
            Assert.That(Director.ContainsScene("D"), Is.False, "AC5(b): D is not left closing");
            Assert.That(Director.ContainsScene("P"), Is.False, "AC5(b): P is not left closing");
            Assert.That(ReferenceEquals(await StableRoot("P"), p), Is.False, "AC5(b): Add(P) creates a new generation");
            Continued.AssertNoOverlap();
            Continued.Seen("G6", "次の P が Ready");
            LogAssert.NoUnexpectedReceived();
        });
    }
}
