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
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public partial class SceneDirectorFailedLoadCleanupTests
    {
        [UnityTest]
        public IEnumerator Recover_ChildPreUnloadHookFails_RemovesWholeGroup_Continued()
            => Continued.Test(async () =>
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
            var ended = UniTask.WhenAll(
                Continued.Clean(director.GetCurrentInstance("Parent")!.WhenEnded, "Parent", "ChildA", "ChildB"),
                Continued.Clean(director.GetCurrentInstance("ChildA")!.WhenEnded, "ChildA"),
                Continued.Clean(director.GetCurrentInstance("ChildB")!.WhenEnded, "ChildB")).Preserve();
            await director.UnloadScene("ChildA");
            Continued.Replaced("director.HasPendingUnload('ChildA')", director.HasPendingUnload("ChildA"), true, false);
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
                Continued.Seen("G1", "旧い Add が元の例外で決着");
            }

            Assert.That(director.ContainsScene("Parent") || director.ContainsScene("ChildA") || director.ContainsScene("ChildB"), Is.False, "旧い Add が戻った時には外れている");
            await ended;
            Continued.Premise("ChildA の PreUnload が投げた", Factory.GetCreated("ChildA").PreUnLoadCount == 1);
            Continued.Seen("G2 G7", "hook が投げても、Parent・ChildA・ChildB が終わり、片付いている");
            Assert.IsFalse(director.ContainsScene("Parent"));
            Assert.IsFalse(director.ContainsScene("ChildB"));
            Assert.IsFalse(director.ContainsScene("ChildA"), "the child whose PreUnload threw is removed too");
            Assert.IsFalse(director.HasPendingUnload("Parent"));
            Assert.IsFalse(director.HasPendingUnload("ChildA"));
            Assert.IsFalse(director.HasPendingUnload("ChildB"));
            DestroyRoots(roots);
        });

        [UnityTest]
        public IEnumerator Recover_PreUnloadHookFails_RemovesAndLogsHookOnce_Continued()
            => Continued.Test(async () =>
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
            var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();
            var unloadTask = director.UnloadScene("TestScene");
            Continued.Replaced("director.HasPendingUnload('TestScene')", director.HasPendingUnload("TestScene"), true, false);

            // revision 13: 生成の失敗の回収の中の片付けの hook の例外は 1 回ログし、hook を呼び直さずに最後まで外す。
            Continued.ExpectLog(true, false, LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of TestScene .*PreUnload always fails"));

            gate.TrySetResult();

            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("the legacy Add throws the original failure", addFailure?.Message ?? "none", "ViewIn failure", "none");
            Continued.Seen("G1", "旧い Add が決着");

            Assert.That(director.ContainsScene("TestScene"), Is.False, "旧い Add が戻った時には外れている");
            await unloadTask;
            await ended;
            Continued.Premise("PreUnload が投げた", Factory.GetCreated("TestScene").PreUnLoadCount == 1, true, false);
            Continued.Seen("G2", "個体の終わりで片付いている");

            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            Assert.IsFalse(director.ContainsScene("TestScene"), "the scene whose PreUnload threw is removed too");
            DestroyRoots(roots);
        });

        [UnityTest]
        public IEnumerator Recover_PreUnloadHookFails_RemovesAndLogsHookOnce_Substitute()
            => Continued.Test(async () =>
        {
            var director = SetupSingleScene();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            var roots = new List<GameObject>();
            director.RootObjectsFactory = _ => new[] { CreateRootWithViewInErrorAfterGate(roots, viewInEntered, viewInRelease, "ViewIn failure") };

            Factory.OnCreated = scene =>
            {
                scene.PreUnLoadAction = () =>
                    throw new InvalidOperationException("PreUnload always fails");
            };

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();

            // revision 13: 生成の失敗の回収の中の片付けの hook の例外は 1 回ログし、hook を呼び直さずに最後まで外す。
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of TestScene .*PreUnload always fails"));
            var unloadTask = director.UnloadScene("TestScene");
            Continued.ExpectLog(false, true, LogType.Error, new Regex("Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure"));

            viewInRelease.TrySetResult();

            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("the legacy Add throws the original failure", addFailure?.Message ?? "none", "ViewIn failure", "none");
            Continued.Seen("G1", "旧い Add が決着");

            Assert.That(director.ContainsScene("TestScene"), Is.False, "旧い Add が戻った時には外れている");
            await unloadTask;
            await ended;
            Continued.Premise("PreUnload が 1 回投げた", Factory.GetCreated("TestScene").PreUnLoadCount == 1);
            Continued.Seen("G2 G7", "PreUnload が投げても個体が終わり、片付いている");

            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            Assert.IsFalse(director.ContainsScene("TestScene"), "the scene whose PreUnload threw is removed too");
            DestroyRoots(roots);
        });

        [UnityTest]
        public IEnumerator UnloadScene_DuringFailedAdd_DoesNotLeavePending_Continued()
            => Continued.Test(async () =>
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
            var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();
            var unloadTask = director.UnloadScene("TestScene");
            gate.TrySetResult();

            var addFailure = await Continued.Catch(addTask);
            Continued.Premise("OnLoaded が投げた", Factory.GetCreated("TestScene").LoadedCalled, true, false);
            Continued.Replaced("旧い Add の結果", Continued.Kind(addFailure), "InvalidOperationException", "none");
            Continued.Seen("G1", "旧い Add が決着");

            Assert.That(director.ContainsScene("TestScene"), Is.False, "旧い Add が戻った時には外れている");
            await unloadTask;
            await ended;
            Continued.Seen("G2", "個体の終わりで片付いている");

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));
        });

        [UnityTest]
        public IEnumerator Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd_Continued()
            => Continued.Test(async () =>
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
            Continued.ExpectLog(false, true, LogType.Error, new Regex("Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure after unload started"));
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnAfterUnLoadedImpl of TestScene .*AfterUnload failure"));
            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            var ended = director.GetCurrentInstance("TestScene")!.WhenEnded;
            var unloadTask = Continued.Clean(director.UnloadScene("TestScene"), "TestScene").Preserve();
            await afterEntered.Task;
            viewInRelease.TrySetResult();
            afterRelease.TrySetResult();

            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("旧い Add の結果", Continued.Kind(addFailure), "InvalidOperationException", "none");
            Continued.Seen("G1", "旧い Add が決着");

            Assert.That(await Continued.Catch(unloadTask), Is.Null, "Unload は片付けの例外では投げない");
            Continued.Premise("片付けの hook が投げた", !throwAfter);
            Assert.That((await ended).Reason, Is.Not.EqualTo(SceneEndReason.None));
            Continued.AssertClean("G2", "TestScene");
            Continued.Seen("G2 G7", "hook が投げても個体が終わり、片付いている");

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            DestroyRoots(roots);

            Factory.OnCreated = null;
            director.RootObjectsFactory = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
            Continued.Seen("G6", "次の世代が Stable。前の実体は返っている");
        });

        [UnityTest]
        public IEnumerator Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd_Continued()
            => Continued.Test(async () =>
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
            Continued.ExpectLog(false, true, LogType.Error, new Regex("Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure after unload started"));
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of TestScene .*PreUnload failure"));
            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            var ended = director.GetCurrentInstance("TestScene")!.WhenEnded;
            var unloadTask = Continued.Clean(director.UnloadScene("TestScene"), "TestScene").Preserve();
            await preUnloadEntered.Task;
            viewInRelease.TrySetResult();
            preUnloadRelease.TrySetResult();

            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("旧い Add の結果", Continued.Kind(addFailure), "InvalidOperationException", "none");
            Continued.Seen("G1", "旧い Add が決着");

            Assert.That(await Continued.Catch(unloadTask), Is.Null, "Unload は片付けの例外では投げない");
            Continued.Premise("片付けの hook が投げた", !throwPreUnload);
            Assert.That((await ended).Reason, Is.Not.EqualTo(SceneEndReason.None));
            Continued.AssertClean("G2", "TestScene");
            Continued.Seen("G2 G7", "hook が投げても個体が終わり、片付いている");

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.HasPendingUnload("TestScene"));
            DestroyRoots(roots);

            Factory.OnCreated = null;
            director.RootObjectsFactory = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
            Continued.Seen("G6", "次の世代が Stable。前の実体は返っている");
        });

        [UnityTest]
        public IEnumerator Recover_FailedUnityUnload_QuarantinesName_Continued()
            => Continued.Test(async () =>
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
            Continued.ExpectLog(false, true, LogType.Error, new Regex("Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure after unload started"));
            LogAssert.Expect(LogType.Exception, new Regex("Unity unload failure"));
            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await viewInEntered.Task;
            var ended = director.GetCurrentInstance("TestScene")!.WhenEnded;
            var unloadTask = director.UnloadScene("TestScene");
            await unloadEntered.Task;
            viewInRelease.TrySetResult();
            unloadRelease.TrySetResult();

            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("旧い Add の結果", Continued.Kind(addFailure), "InvalidOperationException", "none");
            Continued.Seen("G1", "旧い Add が決着");

            Continued.Replaced("Unload の結果", (await Continued.Catch(unloadTask))?.Message ?? "none", "Unity unload failure", "Unity unload failure");
            Continued.Premise("実体の unload が投げた", !throwUnload);
            await ended;

            Assert.IsTrue(director.ContainsScene("TestScene"), "SS-2 AC6: the quarantined pair stays until the Director closes");
            DestroyRoots(roots);

            director.RootObjectsFactory = null;
            director.UnitySceneUnloadAction = null;
            try
            {
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.Fail("the quarantined name must reject the legacy Add");
            }
            catch (InvalidOperationException ex)
            {
                Assert.That(ex.Message, Is.EqualTo("Unity unload failure"), "隔離の元の例外");
            }

            Assert.That(director.UnloadCallCount, Is.EqualTo(1), "解放は再試行しない");
            Continued.Seen("G1 G7", "解放の失敗が、名前の隔離と元の例外で出る。2 つ目の Add も決着");
        });
    }
}
