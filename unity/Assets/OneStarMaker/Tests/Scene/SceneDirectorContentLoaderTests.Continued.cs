#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.ContentResolution;
using OneStarMaker.Tests.SceneSystem.Helpers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneDirectorContentLoaderTests
    {
        [UnityTest]
        public IEnumerator DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly_Continued()
            => Continued.Test(async () =>
        {
            var snapshot = Snapshot();
            var unrequested = snapshot.Io.AddLoaded("Snap", SnapCopy);
            var director = CreateRecordingDirector(snapshot, Resource("Snap"));
            using var cts = new CancellationTokenSource();
            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    cts.Cancel();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };

            var canceled = false;
            try { await director.AddScene("Snap", null, cts.Token); }
            catch (OperationCanceledException) { canceled = true; }

            Assert.That(canceled, Is.True);
            Continued.Seen("G1", "取消した Add が OCE で決着");
            Continued.Replaced("名前の unload に落とさず、台帳経由（台帳に無いので何もしない）", string.Join(",", director.Unloads), "(Snap, True)", "");
            Assert.That(unrequested.IsLoaded, Is.True, "load 済みのまま lifecycle の外に居る複製を離さない");
            Assert.That(snapshot.Io.Unloads + snapshot.Io.Loads, Is.Zero);
            Assert.That(director.ContainsScene("Snap"), Is.False);
            Continued.AssertClean("G2", "Snap");
            Continued.Seen("G2", "Add の戻りの時点で Snap が片付いている");
        });
    }
}
