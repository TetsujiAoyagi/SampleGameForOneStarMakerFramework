#nullable enable

using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>ガード条件テスト。</summary>
    [TestFixture]
    public class SceneDirectorGuardTests : SceneDirectorTestBase
    {
        [UnityTest]
        public IEnumerator AddScene_DuplicateCall_Skips() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            await director.Add("TestScene");

            // 2 回目の Add → 例外なしでスキップ
            await director.Add("TestScene");

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        [UnityTest]
        public IEnumerator UnloadScene_NonexistentScene_NoOp() => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene();

            // 存在しないシーンをアンロード → 例外なし
            await Director.Remove("NonExistent");
            Assert.Pass();
        });

        /// <summary>個体の無い名前の Remove は何も外さず、後の Add に効かない。</summary>
        [UnityTest]
        public IEnumerator Remove_NameWithoutInstance_DoesNotAffectLaterAdd() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();

            var removal = director.Remove("TestScene");
            Assert.IsNull(removal.Scene);
            Assert.AreEqual(SceneEndReason.None, (await removal).Reason);

            var instance = await director.Add("TestScene");
            Assert.IsTrue(instance.IsAvailable);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        /// <summary>定義の無い名前の Add は、要求を作らずに同期に投げる。</summary>
        [Test]
        public void Add_UndefinedName_ThrowsArgumentException()
        {
            var director = SetupSingleScene();

            Assert.Throws<System.ArgumentException>(() => director.Add("NonExistent"));
            Assert.IsFalse(director.ContainsScene("NonExistent"));
        }

        [UnityTest]
        public IEnumerator UnloadScene_AlreadyUnloading_Skips() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            await director.Add("TestScene");

            var task1 = director.Remove("TestScene");
            var task2 = director.Remove("TestScene");

            await task1;
            await task2;

            Assert.IsFalse(director.ContainsScene("TestScene"));
        });
    }
}
