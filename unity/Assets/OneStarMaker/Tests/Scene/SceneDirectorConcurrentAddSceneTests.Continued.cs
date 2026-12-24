#nullable enable

using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public partial class SceneDirectorConcurrentAddSceneTests
    {
        [UnityTest]
        public IEnumerator Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges_Continued()
            => Continued.Test(async () =>
        {
            var director = SetupWorldWithTwoCells();

            var worldGate = new UniTaskCompletionSource();
            director.SceneLoadGates[World] = worldGate;

            var taskA = director.AddScene(CellA, null, CancellationToken.None);
            var taskB = director.AddScene(CellB, null, CancellationToken.None);

            // CellB は自分の群の締切（CellB の Unity ロードの開始）の前なので、窓の中の Unload として取り消される（SS-1 の D2 b）
            var ended = Continued.Clean(((IScenes)director).Find(CellB)!.WhenEnded, CellB).Preserve();
            await director.UnloadScene(CellB);

            worldGate.TrySetResult();
            await UniTask.WhenAll(taskA, taskB);
            Assert.That((await ended).Reason, Is.EqualTo(SceneEndReason.Removed), "CellB は Unload で終わる");
            Continued.Seen("G1 G2", "2 つの Add が決着し、CellB の終わりの時点で片付いている");

            Assert.AreEqual(SceneState.Stable, director.GetSceneState(CellA),
                "アンロード対象でない CellA は Stable へ到達すべき");
            Assert.IsFalse(director.ContainsScene(CellB),
                "ロード中に要求された CellB のアンロードは Stable 到達後に収束すべき");
            Assert.IsFalse(director.HasPendingUnload(CellB),
                "保留アンロードは実行後にクリアされるべき");
            Assert.AreEqual(SceneState.Stable, director.GetSceneState(World),
                "子セルのアンロードで共有親 World は消えてはならない");
        });
    }
}
