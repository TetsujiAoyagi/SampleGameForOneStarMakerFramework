#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem;
using R3;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.Rendering.Vfx
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class VfxSystemSceneDirectorTests
    {
        [UnityTest]
        public IEnumerator CancelDuringPreLoad_DestroysAtLoadCanceled_Continued() => Continued.Test(async () =>
        {
            SetupSingleScene("TestScene");
            BindAndCaptureUnitySceneUnload();
            int? destroyAtLoadCanceled = null;
            int? destroyAtCancelCleanedUp = null;
            using var observer = Director.OnSceneEvent.Subscribe(e =>
            {
                if (e.SceneIdentify != "TestScene")
                {
                    return;
                }

                if (e.Type == SceneEventType.StateChanged && e.State == SceneState.LoadCanceled)
                {
                    destroyAtLoadCanceled ??= _backend.DestroyCount;
                }
                else if (e.Type == SceneEventType.CancelCleanedUp)
                {
                    destroyAtCancelCleanedUp ??= _backend.DestroyCount;
                }
            });

            var cts = new CancellationTokenSource();
            IVfxHandle? handle = null;
            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    handle = _system.Spawn(Request(), AssetOwner.Scene("TestScene"));
                    cts.Cancel();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };

            try
            {
                await Director.AddScene("TestScene", null, cts.Token);
                Assert.Fail("OperationCanceledException が throw されるべき");
            }
            catch (OperationCanceledException)
            {
            }

            cts.Dispose();
            Assert.That(handle, Is.Not.Null);
            Assert.That(_backend.CreateCount, Is.EqualTo(1), "PreLoading 中の自 Scene 所有は受理する");
            Assert.That(destroyAtLoadCanceled, Is.EqualTo(1));
            Continued.Replaced("unload に入った時の VFX の破棄の数（-1 は unload なし）", _destroyCountAtUnitySceneUnload.TryGetValue("TestScene", out var atUnload) ? atUnload : -1, 1, -1);
            Assert.That(destroyAtCancelCleanedUp, Is.EqualTo(1));
            Assert.That(_backend.DestroyCount, Is.EqualTo(1));
            Assert.That(handle!.IsActive, Is.False);
            Continued.AssertClean("TestScene", "TestScene");
            Continued.Seen("G9", "Scene の終わりの通知より先に、所有する VFX が破棄されている");
        });
    }
}
