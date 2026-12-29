#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 生成の段ごとの失敗。その個体を待つ要求の全員が元の例外を受け、確保した物は 1 回ずつ返り、ログは 1 回で、兄弟と、ほかの要求が残る
    /// 祖先は残る。解放の失敗は隔離になる。
    /// </summary>
    [TestFixture]
    public sealed class SceneFailureStageTests : SceneOperationTestBase
    {
        private readonly List<GameObject> _roots = new();

        private IScenes Scenes => Director;

        [TearDown]
        public void DestroyRoots()
        {
            foreach (var root in _roots)
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            _roots.Clear();
        }

        public enum FailAt
        {
            Factory,
            PreLoad,
            SceneLoad,
            AfterSceneLoad,
            Initialize,
            OnLoaded,
            ViewIn,
            OnStabled,
            RequiredChild,
        }

        [UnityTest]
        public IEnumerator EveryStageFailure_ReachesAllWaitersAndReturnsWhatWasTaken(
            [Values] FailAt at, [Values(false, true)] bool cleanupHookFails) => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("Sibling", "P", LoadType.OnDemand),
                ("T", "P", LoadType.OnDemand), ("N", "T", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("stage fault at " + at);
            var fail = true;
            var disposed = 0;
            var hold = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                var id = scene.SceneResource.Identity;
                if (id == "N" && at == FailAt.RequiredChild && fail)
                {
                    scene.PreLoadAction = async _ =>
                    {
                        await hold.Task;
                        throw fault;
                    };
                }

                if (id != "T")
                {
                    return;
                }

                if (at == FailAt.Factory && fail)
                {
                    throw fault;
                }

                scene.DisposeAction = () => disposed++;
                scene.PreLoadAction = async _ =>
                {
                    await hold.Task;
                    if (at == FailAt.PreLoad && fail)
                    {
                        throw fault;
                    }
                };
                if (!fail)
                {
                    return;
                }

                if (at == FailAt.Initialize)
                {
                    scene.InitializeAction = () => throw fault;
                }
                else if (at == FailAt.OnLoaded)
                {
                    scene.LoadedAction = _ => UniTask.FromException(fault);
                }
                else if (at == FailAt.OnStabled)
                {
                    scene.StabledAction = () => UniTask.FromException(fault);
                }

                if (cleanupHookFails)
                {
                    scene.AfterUnLoadAction = () => UniTask.FromException(new InvalidOperationException("cleanup hook fault"));
                }
            };
            Director.RootObjectsFactory = id =>
            {
                if (id != "T" || !fail)
                {
                    return Array.Empty<GameObject>();
                }

                return at switch
                {
                    FailAt.SceneLoad => throw fault,
                    FailAt.ViewIn => new[] { CreateFailingView(fault) },
                    _ => Array.Empty<GameObject>(),
                };
            };
            Director.RootsFailure = id => id == "T" && fail && at == FailAt.AfterSceneLoad ? fault : null;

            var parent = await Within(Scenes.Add("P"));
            var sibling = await Within(Scenes.Add("Sibling"));
            if (cleanupHookFails && at != FailAt.Factory)
            {
                LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnAfterUnLoadedImpl of T .*cleanup hook fault", RegexOptions.Singleline));
            }

            LogAssert.Expect(LogType.Exception, new Regex(fault.Message)); // 要求の失敗は、片付けが終わった時に出る。

            var requests = new[] { Scenes.Add("T"), Scenes.AddChild(parent, "T"), Scenes.Add("T") };
            hold.TrySetResult();
            foreach (var request in requests)
            {
                var failure = await NotReadyAsync(request);
                Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
                Assert.That(failure.End.Failure, Is.SameAs(fault), "the original exception");
            }

            await Within(requests[0].Instance!.WhenEnded);
            var taken = at is FailAt.AfterSceneLoad or FailAt.Initialize or FailAt.OnLoaded or FailAt.ViewIn or FailAt.OnStabled;
            Assert.That(UnloadCount("T"), Is.EqualTo(taken ? 1 : 0), "the loaded scene is returned once");
            Assert.That(disposed, Is.EqualTo(at == FailAt.Factory ? 0 : 1), "the scene object is disposed once");
            Assert.That(sibling.IsAvailable && parent.IsAvailable, Is.True, "the sibling and the parent stay");
            Assert.That(Director.ContainsScene("T") || Director.ContainsScene("N"), Is.False);
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(2));

            fail = false;
            var next = await Within(Scenes.Add("T"));
            Assert.That(next.IsAvailable, Is.True, "the same name works again");
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>factory が null を返した時も、失敗として同じに扱う。</summary>
        [UnityTest]
        public IEnumerator FactoryReturningNull_FailsTheRequest() => UniTask.ToCoroutine(async () =>
        {
            SetupSingleScene("Solo");
            Director.Dispose();
            Director = new TestableSceneDirector(new NullFactory(), UICommon, Map, AssetManagement);
            LogAssert.Expect(LogType.Exception, new Regex("SceneFactory returned null for: Solo"));
            var failure = await NotReadyAsync(Scenes.Add("Solo"));
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(failure.End.Failure, Is.InstanceOf<InvalidOperationException>());
            Assert.That(Director.LiveGenerationCount, Is.Zero);
        });

        /// <summary>失敗の後の片付けでも別の例外が出る。要求が受けるのは、最初の失敗である。</summary>
        [UnityTest]
        public IEnumerator FailureThenReleaseFailure_RequestKeepsTheFirst() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("the first fault");
            var release = new InvalidOperationException("the release fault");
            Factory.OnCreated = scene => scene.LoadedAction = _ => UniTask.FromException(fault);
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(release);
            LogAssert.Expect(LogType.Exception, new Regex(release.Message));
            LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
            var failure = await NotReadyAsync(Scenes.Add("Solo"));
            Assert.That(failure.End.Failure, Is.SameAs(fault));
            Assert.That(failure.CleanupFailure, Is.SameAs(release));
            var next = Scenes.Add("Solo");
            Assert.That(next.Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed), "the name is quarantined");
            await CaptureAsync(next.AsUniTask());
        });

        /// <summary>
        /// 解放が複数の個体で失敗した撤去の結果には、失敗した個体が全部出る。
        /// </summary>
        [UnityTest]
        public IEnumerator SeveralReleaseFailures_AreAllInTheRemovalResult() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("A", "P", LoadType.OnDemand), ("B", "P", LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var parent = await Within(Scenes.Add("P"));
            var a = await Within(Scenes.Add("A"));
            var b = await Within(Scenes.Add("B"));
            await Within(Scenes.Add("C"));
            Director.UnitySceneUnloadAction = id => id == "C"
                ? UniTask.CompletedTask
                : UniTask.FromException(new InvalidOperationException("release fault of " + id));
            foreach (var id in new[] { "A", "B", "P" })
            {
                LogAssert.Expect(LogType.Exception, new Regex("release fault of " + id));
            }

            var failure = await CaptureAsync(Scenes.Remove(parent).AsUniTask()) as SceneReleaseFailedException;
            Assert.That(failure, Is.Not.Null);
            Assert.That(failure!.Failed, Is.EquivalentTo(new[] { a, b, parent }));
        });

        private GameObject CreateFailingView(Exception fault)
        {
            var root = new GameObject("failing view");
            _roots.Add(root);
            root.AddComponent<FailingViewInUIView>().Fault = fault;
            return root;
        }

        private sealed class FailingViewInUIView : UIView
        {
            public Exception? Fault;

            public override UniTask ViewIn(CancellationToken ct) => UniTask.FromException(Fault!);
        }

        private sealed class NullFactory : ISceneFactory
        {
            public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery) => null;
        }
    }
}
