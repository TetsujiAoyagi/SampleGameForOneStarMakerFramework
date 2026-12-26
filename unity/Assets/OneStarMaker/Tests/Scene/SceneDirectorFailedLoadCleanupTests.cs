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
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>通常例外で失敗した Add の回収回帰。</summary>
    [TestFixture]
    public partial class SceneDirectorFailedLoadCleanupTests : SceneDirectorTestBase
    {
        [UnityTest]
        public IEnumerator AddScene_OnLoadedException_RemovesScene_AndAllowsReAdd()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            Factory.OnCreated = scene =>
            {
                scene.LoadedAction = _ => throw new InvalidOperationException("OnLoaded failure");
            };

            try
            {
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));

            Factory.OnCreated = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        [UnityTest]
        public IEnumerator AddScene_StabledException_KeepsStableScene_WithoutPending()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            Factory.OnCreated = scene =>
            {
                scene.StabledAction = () => throw new InvalidOperationException("Stable failure");
            };

            try
            {
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }

            // SS-1（N5・AC7）: OnStabled の例外は個体の失敗。要求は同じ例外を受け、個体は回収される（以前は Stable のまま残った）。
            Assert.IsFalse(director.ContainsScene("TestScene"), "OnStabled が投げた個体は回収する");
            Assert.IsFalse(director.HasPendingUnload("TestScene"));

            Factory.OnCreated = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"), "回収の後に同じ名前を出し直せる");
        });

        [UnityTest]
        public IEnumerator AddScene_ChildPreLoadFails_WaitsSibling_ThenCleansBoth()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentWithTwoNecessaryChildren();
            var siblingStarted = new UniTaskCompletionSource();
            var siblingRelease = new UniTaskCompletionSource();

            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "ChildA")
                {
                    scene.PreLoadAction = async _ =>
                    {
                        await siblingStarted.Task;
                        throw new InvalidOperationException("ChildA PreLoad failure");
                    };
                }
                else if (scene.SceneResource.Identity == "ChildB")
                {
                    scene.PreLoadAction = async _ =>
                    {
                        siblingStarted.TrySetResult();
                        await siblingRelease.Task;
                    };
                }
            };

            var addTask = director.AddScene("Parent", null, CancellationToken.None);
            await siblingStarted.Task;
            siblingRelease.TrySetResult();

            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }

            Assert.IsFalse(director.ContainsScene("Parent"));
            Assert.IsFalse(director.ContainsScene("ChildA"));
            Assert.IsFalse(director.ContainsScene("ChildB"));
            Assert.IsFalse(director.HasPendingUnload("ChildA"));
            Assert.IsFalse(director.HasPendingUnload("ChildB"));
        });

        [UnityTest]
        public IEnumerator IncrementalChild_LoadException_CleansChild_KeepsParent()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentChild("Parent", "Child", LoadType.IncrementalAlways);
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "Child")
                {
                    scene.LoadedAction = _ => throw new InvalidOperationException("Incremental OnLoaded failure");
                }
            };

            LogAssert.Expect(LogType.Error, new Regex("Incremental load failed"));

            await director.AddScene("Parent", null, CancellationToken.None);

            for (var i = 0; i < 64 && director.ContainsScene("Child"); i++)
            {
                await UniTask.Yield();
            }

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Parent"));
            Assert.IsFalse(director.ContainsScene("Child"));
            Assert.IsFalse(director.HasPendingUnload("Child"));

            Factory.OnCreated = null;
            await director.AddScene("Child", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Child"));
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Parent"));
        });

        [UnityTest]
        public IEnumerator UnloadScene_DuringFailedAdd_DoesNotLeavePending()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var gate = new UniTaskCompletionSource();
            director.UnitySceneLoadGate = gate;

            Factory.OnCreated = scene =>
            {
                scene.LoadedAction = _ => throw new InvalidOperationException("OnLoaded failure");
            };

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await UniTask.WaitUntil(() =>
                director.ContainsScene("TestScene")
                && director.GetSceneState("TestScene") == SceneState.Loading);
            var unloadTask = director.UnloadScene("TestScene");
            gate.TrySetResult();

            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }

            await unloadTask;

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));
        });

        [UnityTest]
        public IEnumerator AddScene_ViewInException_RemovesInitializingScene_AndAllowsReAdd()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var roots = new List<GameObject>();
            director.RootObjectsFactory = _ => new[] { CreateRootWithViewInError(roots, "ViewIn failure") };

            try
            {
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                DestroyRoots(roots);
            }

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));

            director.RootObjectsFactory = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        [UnityTest]
        public IEnumerator ViewInFailure_ReopenedSceneOwnsItsView()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var roots = new List<GameObject>();
            var views = new List<CountingModalTestUIView>();
            var failure = new InvalidOperationException("ViewIn failure");
            director.RootObjectsFactory = _ =>
            {
                var go = new GameObject("TestRoot");
                roots.Add(go);
                var view = go.AddComponent<CountingModalTestUIView>();
                view.Failure = views.Count == 0 ? failure : null;
                views.Add(view);
                return new[] { go };
            };

            // 撤去が終わった後は登録がどのみち消えるので、RemoveUIView より前の通知の中で取得する。
            var viewsAtUnload = new List<UIView?>();
            using var subscription = director.OnSceneEvent.Subscribe(sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.StateChanged && sceneEvent.State == SceneState.PreUnloading)
                {
                    viewsAtUnload.Add(UICommon.GetUIView("TestScene"));
                }
            });

            try
            {
                Exception? caught = null;
                try
                {
                    await director.AddScene("TestScene", null, CancellationToken.None);
                }
                catch (InvalidOperationException ex)
                {
                    caught = ex;
                }

                Assert.That(caught, Is.SameAs(failure));
                Assert.IsFalse(director.ContainsScene("TestScene"));
                Assert.AreEqual(1, viewsAtUnload.Count);
                Assert.IsTrue(viewsAtUnload[0] == null, "入場に失敗した登録は撤去が始まる前に外れている");
                Assert.AreEqual(0, views[0].ViewOutCalls);

                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
                Assert.That(UICommon.GetUIView("TestScene"), Is.SameAs(views[1]));

                await director.UnloadScene("TestScene");
                Assert.AreEqual(2, viewsAtUnload.Count);
                Assert.That(viewsAtUnload[1], Is.SameAs(views[1]));
                Assert.AreEqual(0, views[0].ViewOutCalls);
                Assert.AreEqual(1, views[1].ViewOutCalls);
                Assert.IsTrue(UICommon.GetUIView("TestScene") == null);
            }
            finally
            {
                DestroyRoots(roots);
            }
        });

        [UnityTest]
        public IEnumerator UnloadScene_DuringInitializing_RemovesScene_AndAllowsReAdd()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            var roots = new List<GameObject>();
            director.RootObjectsFactory = _ => new[]
            {
                CreateRootWithGatedViewIn(roots, viewInEntered, viewInRelease)
            };

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            Assert.AreEqual(SceneState.Initializing, director.GetSceneState("TestScene"));

            var unloadTask = director.UnloadScene("TestScene");
            viewInRelease.TrySetResult();

            await unloadTask;
            await addTask;

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            DestroyRoots(roots);

            director.RootObjectsFactory = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        [UnityTest]
        public IEnumerator Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            var preUnloadEntered = new UniTaskCompletionSource();
            var preUnloadRelease = new UniTaskCompletionSource();
            var roots = new List<GameObject>();
            var throwPreUnload = true;
            director.RootObjectsFactory = _ => new[]
            {
                CreateRootWithViewInErrorAfterGate(
                    roots, viewInEntered, viewInRelease, "ViewIn failure after unload started")
            };

            Factory.OnCreated = scene =>
            {
                scene.PreUnLoadAction = async () =>
                {
                    preUnloadEntered.TrySetResult();
                    await preUnloadRelease.Task;
                    if (throwPreUnload)
                    {
                        throwPreUnload = false;
                        throw new InvalidOperationException("PreUnload failure");
                    }
                };
            };

            // SS-2 AC5: 片付けの例外は 1 回記録して撤去を続ける（止まった撤去の再開ではなく、最後まで外す）。
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of TestScene .*PreUnload failure"));
            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            var unloadTask = director.UnloadScene("TestScene");
            await preUnloadEntered.Task;
            viewInRelease.TrySetResult();
            preUnloadRelease.TrySetResult();

            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }

            try
            {
                await unloadTask;
            }
            catch (InvalidOperationException)
            {
            }

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            DestroyRoots(roots);

            Factory.OnCreated = null;
            director.RootObjectsFactory = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        [UnityTest]
        public IEnumerator Recover_FailedUnityUnload_QuarantinesName()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            var unloadEntered = new UniTaskCompletionSource();
            var unloadRelease = new UniTaskCompletionSource();
            var roots = new List<GameObject>();
            var throwUnload = true;
            director.RootObjectsFactory = _ => new[]
            {
                CreateRootWithViewInErrorAfterGate(
                    roots, viewInEntered, viewInRelease, "ViewIn failure after unload started")
            };
            director.UnitySceneUnloadAction = async _ =>
            {
                unloadEntered.TrySetResult();
                await unloadRelease.Task;
                if (throwUnload)
                {
                    throwUnload = false;
                    throw new InvalidOperationException("Unity unload failure");
                }
            };

            // SS-2 AC6: 実体の解放の失敗は個体を ReleaseFailed で終えて名前を隔離する（再試行しない。Director の閉鎖まで残る）。
            LogAssert.Expect(LogType.Exception, new Regex("Unity unload failure"));
            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            var unloadTask = director.UnloadScene("TestScene");
            await unloadEntered.Task;
            viewInRelease.TrySetResult();
            unloadRelease.TrySetResult();

            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }

            try
            {
                await unloadTask;
            }
            catch (InvalidOperationException)
            {
            }

            Assert.IsTrue(director.ContainsScene("TestScene"), "SS-2 AC6: the quarantined pair stays until the Director closes");
            DestroyRoots(roots);

            director.RootObjectsFactory = null;
            director.UnitySceneUnloadAction = null;
            try
            {
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.Fail("the quarantined name must reject the legacy Add");
            }
            catch (InvalidOperationException)
            {
            }
        });

        [UnityTest]
        public IEnumerator Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            var afterEntered = new UniTaskCompletionSource();
            var afterRelease = new UniTaskCompletionSource();
            var roots = new List<GameObject>();
            var throwAfter = true;
            director.RootObjectsFactory = _ => new[]
            {
                CreateRootWithViewInErrorAfterGate(
                    roots, viewInEntered, viewInRelease, "ViewIn failure after unload started")
            };

            Factory.OnCreated = scene =>
            {
                scene.AfterUnLoadAction = async () =>
                {
                    afterEntered.TrySetResult();
                    await afterRelease.Task;
                    if (throwAfter)
                    {
                        throwAfter = false;
                        throw new InvalidOperationException("AfterUnload failure");
                    }
                };
            };

            // SS-2 AC5: 片付けの例外は 1 回記録して撤去を続ける。
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnAfterUnLoadedImpl of TestScene .*AfterUnload failure"));
            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            var unloadTask = director.UnloadScene("TestScene");
            await afterEntered.Task;
            viewInRelease.TrySetResult();
            afterRelease.TrySetResult();

            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
            }

            try
            {
                await unloadTask;
            }
            catch (InvalidOperationException)
            {
            }

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            DestroyRoots(roots);

            Factory.OnCreated = null;
            director.RootObjectsFactory = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        [UnityTest]
        public IEnumerator Recover_PreUnloadHookFails_RemovesAndLogsHookOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var gate = new UniTaskCompletionSource();
            var roots = new List<GameObject>();
            director.UnitySceneLoadGate = gate;
            director.RootObjectsFactory = _ => new[] { CreateRootWithViewInError(roots, "ViewIn failure") };

            Factory.OnCreated = scene =>
            {
                scene.PreUnLoadAction = () =>
                    throw new InvalidOperationException("PreUnload always fails");
            };

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await UniTask.WaitUntil(() =>
                director.ContainsScene("TestScene")
                && director.GetSceneState("TestScene") == SceneState.Loading);
            var unloadTask = director.UnloadScene("TestScene");
            Assert.IsTrue(director.HasPendingUnload("TestScene"));

            // revision 13: 生成の失敗の回収の中の片付けの hook の例外は 1 回ログし、hook を呼び直さずに最後まで外す。
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of TestScene .*PreUnload always fails"));

            gate.TrySetResult();

            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException ex)
            {
                Assert.AreEqual("ViewIn failure", ex.Message, "the legacy Add throws the original failure");
            }

            await unloadTask;

            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            Assert.IsFalse(director.ContainsScene("TestScene"), "the scene whose PreUnload threw is removed too");
            DestroyRoots(roots);
        });

        [UnityTest]
        public IEnumerator Recover_ChildPreUnloadHookFails_RemovesWholeGroup()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentWithTwoNecessaryChildren();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            var roots = new List<GameObject>();
            director.RootObjectsFactory = id => id == "Parent"
                ? new[]
                {
                    CreateRootWithViewInErrorAfterGate(
                        roots, viewInEntered, viewInRelease, "ViewIn failure after ChildA unload")
                }
                : Array.Empty<GameObject>();

            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "ChildA")
                {
                    scene.PreUnLoadAction = () =>
                        throw new InvalidOperationException("ChildA PreUnload always fails");
                }
            };

            var addTask = director.AddScene("Parent", null, CancellationToken.None);
            await viewInEntered.Task;

            // SS-1（N3・T26）: 群の根の Ready の前の NecessaryAlways の子への旧い Unload は保留で即時に正常に戻り、撤去を始めない。
            // 根の失敗の回収が子の撤去を始める。子の PreUnload が投げても、その子・兄弟・根の回収は止めない（revision 13。hook は呼び直さない）。
            await director.UnloadScene("ChildA");
            Assert.IsTrue(director.HasPendingUnload("ChildA"));
            Assert.AreNotEqual(SceneState.PreUnloading, director.GetSceneState("ChildA"));

            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of ChildA .*ChildA PreUnload always fails"));

            viewInRelease.TrySetResult();

            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException ex)
            {
                // 取り違え（ChildA の PreUnload の例外）を通さない。旧い Add は ViewIn の元の例外を投げる。
                Assert.AreEqual("ViewIn failure after ChildA unload", ex.Message);
            }

            Assert.IsFalse(director.ContainsScene("Parent"));
            Assert.IsFalse(director.ContainsScene("ChildB"));
            Assert.IsFalse(director.ContainsScene("ChildA"), "the child whose PreUnload threw is removed too");
            Assert.IsFalse(director.HasPendingUnload("Parent"));
            Assert.IsFalse(director.HasPendingUnload("ChildA"));
            Assert.IsFalse(director.HasPendingUnload("ChildB"));
            DestroyRoots(roots);
        });

        private static GameObject CreateRootWithViewInError(List<GameObject> roots, string message)
        {
            var go = new GameObject("TestRoot");
            var view = go.AddComponent<ThrowingTestUIView>();
            view.Message = message;
            roots.Add(go);
            return go;
        }

        private static GameObject CreateRootWithGatedViewIn(
            List<GameObject> roots,
            UniTaskCompletionSource entered,
            UniTaskCompletionSource release)
        {
            var go = new GameObject("TestRoot");
            var view = go.AddComponent<GatedTestUIView>();
            view.Entered = entered;
            view.Release = release;
            roots.Add(go);
            return go;
        }

        private static GameObject CreateRootWithViewInErrorAfterGate(
            List<GameObject> roots,
            UniTaskCompletionSource entered,
            UniTaskCompletionSource release,
            string message)
        {
            var go = new GameObject("TestRoot");
            var view = go.AddComponent<GatedThrowingTestUIView>();
            view.Entered = entered;
            view.Release = release;
            view.Message = message;
            roots.Add(go);
            return go;
        }

        private static void DestroyRoots(List<GameObject> roots)
        {
            for (var i = 0; i < roots.Count; i++)
            {
                if (roots[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(roots[i]);
                }
            }

            roots.Clear();
        }

        private sealed class ThrowingTestUIView : UIView
        {
            public string Message = "ViewIn failure";

            public override UniTask ViewIn(CancellationToken ct)
                => UniTask.FromException(new InvalidOperationException(Message));
        }

        private sealed class CountingModalTestUIView : UIView
        {
            public Exception? Failure;
            public int ViewOutCalls;

            public override UILayer GetUILayer() => UILayer.Modal;

            public override UniTask ViewIn(CancellationToken ct)
                => Failure != null ? UniTask.FromException(Failure) : UniTask.CompletedTask;

            public override UniTask ViewOut()
            {
                ViewOutCalls++;
                return UniTask.CompletedTask;
            }
        }

        private sealed class GatedTestUIView : UIView
        {
            public UniTaskCompletionSource? Entered;
            public UniTaskCompletionSource? Release;

            public override async UniTask ViewIn(CancellationToken ct)
            {
                Entered?.TrySetResult();
                if (Release != null)
                {
                    await Release.Task;
                }
            }
        }

        private sealed class GatedThrowingTestUIView : UIView
        {
            public UniTaskCompletionSource? Entered;
            public UniTaskCompletionSource? Release;
            public string Message = "ViewIn failure";

            public override async UniTask ViewIn(CancellationToken ct)
            {
                Entered?.TrySetResult();
                if (Release != null)
                {
                    await Release.Task;
                }

                throw new InvalidOperationException(Message);
            }
        }

        private TestableSceneDirector SetupParentWithTwoNecessaryChildren()
        {
            var parentRes = SceneTestHelper.CreateSceneResource("Parent");
            var childA = SceneTestHelper.CreateSceneResource("ChildA", LoadType.NecessaryAlways, parentRes);
            var childB = SceneTestHelper.CreateSceneResource("ChildB", LoadType.NecessaryAlways, parentRes);
            SceneTestHelper.AddChild(parentRes, childA);
            SceneTestHelper.AddChild(parentRes, childB);

            CreatedSOs.Add(parentRes);
            CreatedSOs.Add(childA);
            CreatedSOs.Add(childB);

            Map = SceneTestHelper.CreateSceneResourceMap(parentRes, childA, childB);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            return Director;
        }
    }
}
