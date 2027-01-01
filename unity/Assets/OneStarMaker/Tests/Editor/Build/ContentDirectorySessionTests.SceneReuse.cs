#nullable enable

using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using UnityEngine.TestTools;
using AssetManager = OneStarMaker.Runtime.AssetManagement.AssetManagement;

namespace OneStarMaker.Tests.Editor.Build
{
    // 読み込み済みの Scene を再利用する条件（今の登録が、要求と同じ表現で読んだ、unload 前の Scene）を見る。
    // 停止と完了の順は Lifetime の側が見る。
    public sealed partial class ContentDirectorySessionTests
    {
        private const string ReuseScene = "S";

        [Test]
        public void SceneLeftByARemovedDirectory_IsNotReusedByTheNext()
        {
            var (assets, next, left) = LeaveSceneOfARemovedDirectory();

            AssertRejected(assets, next, "Full", left);
            Assert.That(next.Scenes, Is.Empty);

            // 拒むのは残った Scene の identity だけで、次の登録の受付は止まらない。
            var other = new FakeScene();
            next.ImmediateScene = other;
            assets.LoadContentSceneAsync("other", "Full").GetAwaiter().GetResult();
            Assert.That(next.Scenes, Has.Count.EqualTo(1));
            Assert.That(assets.FindLoadedSceneForTests("other")!.Backend, Is.SameAs(other));
        }

        [UnityTest]
        public IEnumerator SceneFinishedAfterItsDirectoryIsRemoved_IsNotReusedByTheNext() => UniTask.ToCoroutine(async () =>
        {
            var assets = new AssetManager();
            var removed = new LifetimeDirectory();
            assets.InstallContentDirectory(removed);
            var first = assets.LoadContentSceneAsync(ReuseScene, "Full");
            Assert.That(removed.Scenes, Has.Count.EqualTo(1));

            // ReleaseAll を挟まないので Scene の世代は進まず、前の登録のロードは成功として終わる。
            assets.CompleteContentDirectoryPlayStop();
            // 誤って読みに行った時に待ち続けず、回数の検査で落ちるように、すぐ完了する Scene を置く。
            var next = new LifetimeDirectory { ImmediateScene = new FakeScene() };
            assets.InstallContentDirectory(next);
            var waiting = assets.LoadContentSceneAsync(ReuseScene, "Full");
            Assert.That(waiting.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(next.Scenes, Is.Empty);

            var late = new FakeScene();
            removed.Scenes[0].TrySetResult(late);
            var handle = await first;
            Assert.That(handle.IsLoaded, Is.True);

            var failure = await LifetimeFailure(waiting);
            Assert.That(next.Scenes, Is.Empty);
            AssertEntryAmbiguous(failure);
            Assert.That(assets.FindLoadedSceneForTests(ReuseScene)!.Backend, Is.SameAs(late));

            // gate で待っていた要求だけでなく、後から来た要求も拒む。
            AssertRejected(assets, next, "Full", late);
            Assert.That(next.Scenes, Is.Empty);
        });

        [Test]
        public void SceneRepresentation_IsComparedCaseSensitively()
        {
            var assets = new AssetManager();
            var directory = new LifetimeDirectory();
            assets.InstallContentDirectory(directory);
            var token = ReadScene(assets, directory, "Full");

            AssertRejected(assets, directory, "full", token);
            AssertReused(assets, directory, ReuseScene, "Full", token);
        }

        [Test]
        public void UnloadedScene_IsReadAgain_AndReusedByItsNewSource()
        {
            CheckSameRepresentationAfterUnload();
            CheckAnotherRepresentationAfterUnload(releaseScene: false);
            CheckAnotherRepresentationAfterUnload(releaseScene: true);
            CheckNextDirectoryAfterCleanup();
        }

        private static void CheckSameRepresentationAfterUnload()
        {
            var assets = new AssetManager();
            var directory = new LifetimeDirectory();
            assets.InstallContentDirectory(directory);
            ReadScene(assets, directory, "Full");
            assets.UnloadSceneAsync(ReuseScene).GetAwaiter().GetResult();

            // 行は unload 済みのまま残っている。登録も表現も一致するが、読み直す。
            var second = ReadScene(assets, directory, "Full");
            Assert.That(directory.Scenes, Has.Count.EqualTo(2));
            AssertReused(assets, directory, ReuseScene, "Full", second);
        }

        private static void CheckAnotherRepresentationAfterUnload(bool releaseScene)
        {
            var assets = new AssetManager();
            var directory = new LifetimeDirectory();
            assets.InstallContentDirectory(directory);
            ReadScene(assets, directory, "Full");
            assets.UnloadSceneAsync(ReuseScene).GetAwaiter().GetResult();
            if (releaseScene) assets.ReleaseScene(ReuseScene);

            var whitebox = ReadScene(assets, directory, "Whitebox");
            AssertReused(assets, directory, ReuseScene, "Whitebox", whitebox);
            AssertRejected(assets, directory, "Full", whitebox);
        }

        private static void CheckNextDirectoryAfterCleanup()
        {
            var (assets, next, left) = LeaveSceneOfARemovedDirectory();
            AssertRejected(assets, next, "Full", left);
            assets.UnloadSceneAsync(ReuseScene).GetAwaiter().GetResult();
            assets.ReleaseScene(ReuseScene);

            var fresh = ReadScene(assets, next, "Full");
            AssertReused(assets, next, ReuseScene, "Full", fresh);
        }

        /// <summary>前の登録で S/Full を読み、ReleaseAll を挟まずに登録だけを外して、次の登録を据える。</summary>
        private static (AssetManager Assets, LifetimeDirectory Next, FakeScene Left) LeaveSceneOfARemovedDirectory()
        {
            var assets = new AssetManager();
            var removed = new LifetimeDirectory();
            assets.InstallContentDirectory(removed);
            var left = ReadScene(assets, removed, "Full");
            assets.CompleteContentDirectoryPlayStop();
            var next = new LifetimeDirectory();
            assets.InstallContentDirectory(next);
            return (assets, next, left);
        }

        /// <summary>directory から新しく読む事を確かめ、読んだ Scene を返す。</summary>
        private static FakeScene ReadScene(AssetManager assets, LifetimeDirectory directory, string representation)
        {
            var token = new FakeScene();
            int loads = directory.Scenes.Count;
            directory.ImmediateScene = token;
            assets.LoadContentSceneAsync(ReuseScene, representation).GetAwaiter().GetResult();
            Assert.That(directory.Scenes, Has.Count.EqualTo(loads + 1));
            Assert.That(assets.FindLoadedSceneForTests(ReuseScene)!.Backend, Is.SameAs(token));
            return token;
        }

        // 読み直しても同じ token が返る directory があるので、行の Scene だけでなくロードの回数も見る。
        private static void AssertReused(
            AssetManager assets, LifetimeDirectory directory, string identity, string representation, FakeScene token)
        {
            int loads = directory.Scenes.Count;
            var load = assets.LoadContentSceneAsync(identity, representation);
            Assert.That(directory.Scenes, Has.Count.EqualTo(loads));
            load.GetAwaiter().GetResult();
            Assert.That(assets.FindLoadedSceneForTests(identity)!.Backend, Is.SameAs(token));
        }

        private static void AssertRejected(
            AssetManager assets, LifetimeDirectory directory, string representation, FakeScene remaining)
        {
            int loads = directory.Scenes.Count;
            var load = assets.LoadContentSceneAsync(ReuseScene, representation);
            Assert.That(directory.Scenes, Has.Count.EqualTo(loads));
            AssertEntryAmbiguous(LifetimeFailure(load).GetAwaiter().GetResult());
            Assert.That(assets.FindLoadedSceneForTests(ReuseScene)!.Backend, Is.SameAs(remaining));
        }

        private static void AssertEntryAmbiguous(Exception? failure)
        {
            Assert.That(failure, Is.InstanceOf<ContentDirectoryException>(), "要求を拒む");
            Assert.That(((ContentDirectoryException)failure!).Code, Is.EqualTo(ContentDirectoryFailureCode.EntryAmbiguous));
        }
    }
}
