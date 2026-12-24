#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>SwitchScene / GoBack と遷移履歴のテスト。</summary>
    [TestFixture]
    public sealed partial class SceneDirectorTransitionTests : SceneOperationTestBase
    {
        /// <summary>撤去が終わるかを見る待ちの上限。終わらない順（base の既知の停止）を、待ちの上限の内に失敗として拾う。</summary>
        private const int SettleFrames = 600;
        [UnityTest]
        public IEnumerator SwitchScene_ReplacesScene_AndRecordsHistory() => UniTask.ToCoroutine(async () =>
        {
            var (director, loadingDisplay) = SetupSiblingScenes();
            await director.AddScene("A", null, CancellationToken.None);

            await director.SwitchScene("A", "B", CancellationToken.None);

            Assert.IsFalse(director.ContainsScene("A"));
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("B"));
            Assert.AreEqual(1, director.SceneHistoryCount);
            Assert.IsTrue(director.CanGoBack);
            Assert.AreEqual(1, loadingDisplay.ShowCallCount);
            Assert.AreEqual(1, loadingDisplay.HideCallCount);
        });

        [UnityTest]
        public IEnumerator GoBack_RestoresPreviousScene_AndConsumesHistory() => UniTask.ToCoroutine(async () =>
        {
            var (director, _) = SetupSiblingScenes();
            await director.AddScene("A", null, CancellationToken.None);
            await director.SwitchScene("A", "B", CancellationToken.None);

            await director.GoBack(CancellationToken.None);

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("A"));
            Assert.IsFalse(director.ContainsScene("B"));
            Assert.AreEqual(0, director.SceneHistoryCount);
            Assert.IsFalse(director.CanGoBack);
        });

        [UnityTest]
        public IEnumerator GoBack_WithEmptyHistory_ThrowsInvalidOperationException() => UniTask.ToCoroutine(async () =>
        {
            var (director, _) = SetupSiblingScenes();

            try
            {
                await director.GoBack(CancellationToken.None);
                Assert.Fail("履歴が空の GoBack は InvalidOperationException を投げるべき");
            }
            catch (InvalidOperationException)
            {
                // 期待どおり
            }
        });

        [UnityTest]
        public IEnumerator SwitchScene_WithoutSource_DoesNotRecordHistory() => UniTask.ToCoroutine(async () =>
        {
            var (director, _) = SetupSiblingScenes();

            await director.SwitchScene(null, "B", CancellationToken.None);

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("B"));
            Assert.AreEqual(0, director.SceneHistoryCount);
            Assert.IsFalse(director.CanGoBack);
        });

        [UnityTest]
        public IEnumerator ClearHistory_MakesGoBackUnavailable() => UniTask.ToCoroutine(async () =>
        {
            var (director, _) = SetupSiblingScenes();
            await director.AddScene("A", null, CancellationToken.None);
            await director.SwitchScene("A", "B", CancellationToken.None);

            director.ClearHistory();

            Assert.AreEqual(0, director.SceneHistoryCount);
            Assert.IsFalse(director.CanGoBack);
        });

        [UnityTest]
        public IEnumerator SwitchScene_CanceledWhileShowing_DoesNotChangeScenesOrHistory()
            => UniTask.ToCoroutine(async () =>
        {
            var (director, loadingDisplay) = SetupSiblingScenes();
            await director.AddScene("A", null, CancellationToken.None);

            var showGate = new UniTaskCompletionSource();
            loadingDisplay.ShowGate = showGate;
            using var cts = new CancellationTokenSource();
            var switchTask = director.SwitchScene("A", "B", cts.Token);

            await UniTask.Yield();
            cts.Cancel();

            try
            {
                await switchTask;
                Assert.Fail("Show 中のキャンセルは OperationCanceledException を投げるべき");
            }
            catch (OperationCanceledException)
            {
                // 期待どおり
            }

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("A"));
            Assert.IsFalse(director.ContainsScene("B"));
            Assert.AreEqual(0, director.SceneHistoryCount);
            // Show を始めた遷移は、取消で終わっても Hide を 1 回試みる（I2）。
            Assert.AreEqual(1, loadingDisplay.HideCallCount);
        });

        [UnityTest]
        public IEnumerator SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition()
            => UniTask.ToCoroutine(async () =>
        {
            var (director, _) = SetupSiblingScenes();
            await director.AddScene("A", null, CancellationToken.None);

            var loadGate = new UniTaskCompletionSource();
            director.SceneLoadGates["B"] = loadGate;
            using var cts = new CancellationTokenSource();
            var switchTask = director.SwitchScene("A", "B", cts.Token);

            await UniTask.WaitUntil(() => director.UnitySceneLoadCallCounts.ContainsKey("B"));
            cts.Cancel();
            loadGate.TrySetResult();

            await switchTask;

            Assert.IsFalse(director.ContainsScene("A"));
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("B"));
            Assert.AreEqual(1, director.SceneHistoryCount);
        });

        [UnityTest]
        public IEnumerator SwitchScene_StreamByDistanceCandidate_RejectsFromAndTo()
            => UniTask.ToCoroutine(async () =>
        {
            var (director, loadingDisplay, _) = SetupSpatialScenes("Valley", streamByDistance: true);

            var toException = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await director.SwitchScene(null, "Valley", CancellationToken.None));
            Assert.That(toException!.Message, Does.Contain("距離政策の候補"));
            Assert.That(toException.Message, Does.Not.Contain("セル identity"));
            Assert.That(toException.Message, Does.Not.Contain("Cell_"));
            Assert.IsFalse(director.ContainsScene("Valley"));
            Assert.AreEqual(0, director.SceneHistoryCount);
            Assert.AreEqual(0, loadingDisplay.ShowCallCount);
            Assert.AreEqual(0, loadingDisplay.HideCallCount);
            Assert.IsFalse(director.UnitySceneLoadCallCounts.ContainsKey("Valley"));

            await director.AddScene("Title", null, CancellationToken.None);
            var titleState = director.GetSceneState("Title");
            var fromException = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await director.SwitchScene("Valley", "Title", CancellationToken.None));

            Assert.That(fromException!.Message, Does.Contain("距離政策の候補"));
            Assert.AreEqual(titleState, director.GetSceneState("Title"));
            Assert.IsFalse(director.ContainsScene("Valley"));
            Assert.AreEqual(0, director.SceneHistoryCount);
            Assert.AreEqual(0, loadingDisplay.ShowCallCount);
            Assert.AreEqual(0, loadingDisplay.HideCallCount);
        });

        [UnityTest]
        public IEnumerator SwitchScene_StreamByDistanceCandidate_RejectsWithEmptyVolume()
            => UniTask.ToCoroutine(async () =>
        {
            var (director, loadingDisplay, valley) = SetupSpatialScenes("ArbitraryIdentity", streamByDistance: true);
            valley.Volume = new Bounds(Vector3.zero, Vector3.zero);

            var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await director.SwitchScene(null, "ArbitraryIdentity", CancellationToken.None));

            Assert.That(exception!.Message, Does.Contain("距離政策の候補"));
            Assert.IsFalse(director.ContainsScene("ArbitraryIdentity"));
            Assert.AreEqual(0, director.SceneHistoryCount);
            Assert.AreEqual(0, loadingDisplay.ShowCallCount);
            Assert.AreEqual(0, loadingDisplay.HideCallCount);
        });

        [UnityTest]
        public IEnumerator SwitchScene_FlagOffResources_AreAllowed()
            => UniTask.ToCoroutine(async () =>
        {
            var title = SceneTestHelper.CreateSceneResource("Title");
            var player = SceneTestHelper.CreateSceneResource("PlayerScene");
            var cell = SceneTestHelper.CreateSceneResource("Cell_0_0");
            CreatedSOs.Add(title);
            CreatedSOs.Add(player);
            CreatedSOs.Add(cell);
            Map = SceneTestHelper.CreateSceneResourceMap(title, player, cell);
            CreatedSOs.Add(Map);
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);

            Assert.IsFalse(title.StreamByDistance);
            Assert.IsFalse(player.StreamByDistance);
            Assert.IsFalse(cell.StreamByDistance);
            await Director.SwitchScene(null, "Title", CancellationToken.None);
            await Director.SwitchScene(null, "PlayerScene", CancellationToken.None);
            await Director.SwitchScene(null, "Cell_0_0", CancellationToken.None);

            Assert.AreEqual(SceneState.Stable, Director.GetSceneState("Title"));
            Assert.AreEqual(SceneState.Stable, Director.GetSceneState("PlayerScene"));
            Assert.AreEqual(SceneState.Stable, Director.GetSceneState("Cell_0_0"));
            Assert.AreEqual(0, Director.SceneHistoryCount);
        });

        [UnityTest]
        public IEnumerator GoBack_StreamByDistanceCandidate_FailsBeforeMutatingHistory()
            => UniTask.ToCoroutine(async () =>
        {
            var (director, loadingDisplay, valley) = SetupSpatialScenes("Valley", streamByDistance: false);
            await director.AddScene("Title", null, CancellationToken.None);
            await director.SwitchScene("Title", "Valley", CancellationToken.None);
            valley.StreamByDistance = true;

            var historyCount = director.SceneHistoryCount;
            var valleyState = director.GetSceneState("Valley");
            var showCount = loadingDisplay.ShowCallCount;
            var hideCount = loadingDisplay.HideCallCount;
            var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await director.GoBack(CancellationToken.None));

            Assert.That(exception!.Message, Does.Contain("距離政策の候補"));
            Assert.AreEqual(historyCount, director.SceneHistoryCount);
            Assert.AreEqual(valleyState, director.GetSceneState("Valley"));
            Assert.IsFalse(director.ContainsScene("Title"));
            Assert.AreEqual(showCount, loadingDisplay.ShowCallCount);
            Assert.AreEqual(hideCount, loadingDisplay.HideCallCount);
        });

        [UnityTest]
        public IEnumerator SwitchScene_UnregisteredIdentity_IsNotRejectedByR3()
            => UniTask.ToCoroutine(async () =>
        {
            var (director, _, _) = SetupSpatialScenes("Unused", streamByDistance: false);

            await director.SwitchScene("Unregistered", "Title", CancellationToken.None);

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Title"));
            // from の名前の個体が無いので from なしの遷移になり、履歴を積まない（存在しない from の履歴は作らない）。
            Assert.AreEqual(0, director.SceneHistoryCount);
        });

        [UnityTest]
        public IEnumerator SwitchScene_DestroyedResource_IsNotRejectedByR3()
            => UniTask.ToCoroutine(async () =>
        {
            var title = SceneTestHelper.CreateSceneResource("Title");
            var destroyed = SceneTestHelper.CreateSceneResource("Destroyed");
            CreatedSOs.Add(title);
            CreatedSOs.Add(destroyed);
            Map = SceneTestHelper.CreateSceneResourceMap(title, destroyed);
            CreatedSOs.Add(Map);
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
            UnityEngine.Object.DestroyImmediate(destroyed);

            await Director.SwitchScene("Destroyed", "Title", CancellationToken.None);

            Assert.AreEqual(SceneState.Stable, Director.GetSceneState("Title"));
            // from の名前の個体が無いので from なしの遷移になり、履歴を積まない（存在しない from の履歴は作らない）。
            Assert.AreEqual(0, Director.SceneHistoryCount);
        });

        /// <summary>
        /// ロード中の P の OnStabled の中から、P を外す旧い SwitchScene を出し（hook は待たない）、その後で同じ OnStabled が投げる。
        /// 木は R（Ready）の下に P、P の NecessaryAlways の子 N・M（子が無いと base でも止まらない）。
        /// 糖衣が戻り、P・N・M が終わり、P を出した元の Add が決着し、Hide が 1 回で、次の SwitchScene が受理される。
        /// base の寿命の調停には、同じ時点の IScenes.Remove が終わらない既知の順がある。旧い Switch を遷移の層へ移しても
        /// 新しい停止が生じない事をこの比較で確かめる。どれも待ちの上限（frame 数）の内に終わる。
        /// </summary>
        [UnityTest]
        public IEnumerator SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var display = new FakeLoadingDisplay();
            BuildHeldTree(display);
            var scenes = (IScenes)Director;
            var gate = new UniTaskCompletionSource();
            UniTask legacySwitch = default;
            var issued = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity != "P")
                {
                    return;
                }

                created.StabledAction = async () =>
                {
                    legacySwitch = Director.SwitchScene("P", "Y", CancellationToken.None).Preserve();
                    issued = true;
                    await gate.Task;
                    throw new InvalidOperationException("AC25: P OnStabled fault");
                };
            };

            await Within(scenes.Add("R"));
            var request = scenes.Add("P");
            var p = request.Instance!;
            await WaitAsync("AC25b: switch issued and P closing", () => issued && p.IsClosing);
            Assert.That(scenes.Find("Y"), Is.Null, "AC25b: the Add of Y has not started");
            var n = Director.GetCurrentInstance("N")!;
            var m = Director.GetCurrentInstance("M")!;

            var returned = false;
            Exception? failure = null;
            async UniTaskVoid Observe()
            {
                try
                {
                    await legacySwitch;
                }
                catch (Exception ex)
                {
                    failure = ex;
                }

                returned = true;
            }

            Observe().Forget();
            gate.TrySetResult();

            static bool Ended(ISceneInstance x) => x.WhenEnded.Status == UniTaskStatus.Succeeded;
            var settled = await SettlesAsync(() =>
                Ended(p) && Ended(n) && Ended(m) && request.Status != SceneRequestStatus.Pending && returned);
            TestContext.WriteLine(DescribeHeld("AC25b", settled, p, n, m, request, display)
                + " switchReturned=" + returned + " switchFailure=" + (failure?.GetType().Name ?? "(none)")
                + " Y=" + (scenes.Find("Y") is { } y ? (y.IsAvailable ? "available" : "not-available") : "(none)"));
            Assert.That(settled, Is.True, "AC25b: did not settle | " + DescribeHeld("AC25b", settled, p, n, m, request, display));
            Assert.That(display.HideCallCount, Is.EqualTo(1), "AC25b: Hide once");

            await Within(Director.SwitchScene(null, "Z", CancellationToken.None));
            Assert.That(scenes.Find("Z")?.IsAvailable, Is.True, "AC25b: the next SwitchScene is accepted");
        });

        // ─── 旧い SwitchScene の戻り方（遷移の層の結果の写し） ───

        /// <summary>遷移先の生成が失敗した（OnLoaded が投げた）。旧い SwitchScene は元の例外を投げ、履歴を積まない。</summary>
        [UnityTest]
        public IEnumerator SwitchScene_AddToFails_ThrowsOriginal() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var (director, loadingDisplay) = SetupSiblingScenes();
            var fault = new InvalidOperationException("B OnLoaded fault");
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "B")
                {
                    created.LoadedAction = _ => throw fault;
                }
            };
            await director.AddScene("A", null, CancellationToken.None);

            var failure = await CaptureAsync(director.SwitchScene("A", "B", CancellationToken.None));

            Assert.That(failure, Is.SameAs(fault), "the original exception");
            Assert.That(director.ContainsScene("A"), Is.False, "A was removed before the Add");
            Assert.That(director.SceneHistoryCount, Is.EqualTo(0), "no history for a failed transition");
            Assert.That(loadingDisplay.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>Add の段で遷移先の hook が取消の例外を投げた。旧い SwitchScene は今の旧い AddScene と同じく正常に戻る（履歴は積まない）。</summary>
        [UnityTest]
        public IEnumerator SwitchScene_AddToHookThrowsOce_ReturnsNormally() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var (director, _) = SetupSiblingScenes();
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "B")
                {
                    created.LoadedAction = _ => throw new OperationCanceledException("B OnLoaded canceled itself");
                }
            };
            await director.AddScene("A", null, CancellationToken.None);

            var failure = await CaptureAsync(director.SwitchScene("A", "B", CancellationToken.None));

            Assert.That(failure, Is.Null, "returns normally");
            Assert.That(director.ContainsScene("B"), Is.False);
            Assert.That(director.SceneHistoryCount, Is.EqualTo(0));
        });

        /// <summary>外す Scene の実体の解放が失敗した。旧い SwitchScene は最初の解放の元の例外を投げ、遷移先を出さない。</summary>
        [UnityTest]
        public IEnumerator SwitchScene_RemoveFromReleaseFails_ThrowsOriginal() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var (director, loadingDisplay) = SetupSiblingScenes();
            var fault = new InvalidOperationException("A release fault");
            director.UnitySceneUnloadAction = id => id == "A" ? UniTask.FromException(fault) : UniTask.CompletedTask;
            await director.AddScene("A", null, CancellationToken.None);

            var failure = await CaptureAsync(director.SwitchScene("A", "B", CancellationToken.None));

            Assert.That(failure, Is.SameAs(fault), "the original release exception");
            Assert.That(Factory.WasCreated("B"), Is.False, "B is not added");
            Assert.That(director.SceneHistoryCount, Is.EqualTo(0));
            Assert.That(loadingDisplay.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>閉鎖の後の旧い SwitchScene は ObjectDisposedException。</summary>
        [UnityTest]
        public IEnumerator SwitchScene_AfterClose_ThrowsObjectDisposed() => UniTask.ToCoroutine(async () =>
        {
            var (director, loadingDisplay) = SetupSiblingScenes();
            director.Dispose();

            var failure = await CaptureAsync(director.SwitchScene(null, "B", CancellationToken.None));

            Assert.That(failure, Is.InstanceOf<ObjectDisposedException>());
            Assert.That(loadingDisplay.ShowCallCount, Is.EqualTo(0));
        });

        /// <summary>
        /// from の撤去の途中（from の OnPreUnLoaded で止める）で Director を閉じる。旧い SwitchScene は ObjectDisposedException を返し、
        /// 遷移先を出さず、Hide は 1 回。
        /// </summary>
        [UnityTest]
        public IEnumerator SwitchScene_DirectorClosedDuringRemove_ThrowsObjectDisposed() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var (director, loadingDisplay) = SetupSiblingScenes();
            var gate = new UniTaskCompletionSource();
            var preUnloadEntered = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "A")
                {
                    created.PreUnLoadAction = () =>
                    {
                        preUnloadEntered = true;
                        return gate.Task;
                    };
                }
            };
            await director.AddScene("A", null, CancellationToken.None);
            var a = ((IScenes)director).Find("A")!;

            var legacy = director.SwitchScene("A", "B", CancellationToken.None).Preserve();
            await WaitAsync("A closing", () => a.IsClosing && preUnloadEntered);
            director.Dispose();
            gate.TrySetResult();

            var failure = await CaptureAsync(legacy);
            Assert.That(failure, Is.InstanceOf<ObjectDisposedException>());
            Assert.That(Factory.WasCreated("B"), Is.False, "B is not added");
            Assert.That(loadingDisplay.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>
        /// 遷移先 N（P の NecessaryAlways の子）が P より先に Ready に達し、その後で P の OnLoaded が投げる。
        /// 旧い SwitchScene は P の元の例外を投げ、履歴を積まない（旧い AddScene の後処理の、祖先の Ready の待ちと同じ）。
        /// </summary>
        [UnityTest]
        public IEnumerator SwitchScene_TargetAncestorFails_ThrowsAncestorFailure() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var display = new FakeLoadingDisplay();
            BuildTree(display, ("A", null, LoadType.OnDemand), ("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            var fault = new InvalidOperationException("P OnLoaded fault");
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "P")
                {
                    created.LoadedAction = async _ =>
                    {
                        await gate.Task;
                        throw fault;
                    };
                }
            };
            var scenes = (IScenes)Director;
            await Within(scenes.Add("A"));

            var legacy = Director.SwitchScene("A", "N", CancellationToken.None).Preserve();
            await WaitAsync("N Ready before P", () =>
                scenes.Find("N") is { HasReachedReady: true } && scenes.Find("P") is { HasReachedReady: false });
            Assert.That(legacy.Status, Is.EqualTo(UniTaskStatus.Pending), "the switch waits for the ancestor");
            gate.TrySetResult();

            var failure = await CaptureAsync(legacy);
            Assert.That(failure, Is.SameAs(fault), "the ancestor's original exception");
            Assert.That(Director.SceneHistoryCount, Is.EqualTo(0));
            Assert.That(display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>AC25 の木: R の下に P、P の NecessaryAlways の子 N・M。遷移先 Y と、次の遷移の確認に使う Z は root。</summary>
        private void BuildHeldTree(ILoadingDisplay display)
        {
            BuildTree(
                display,
                ("R", null, LoadType.OnDemand),
                ("P", "R", LoadType.OnDemand),
                ("N", "P", LoadType.NecessaryAlways),
                ("M", "P", LoadType.NecessaryAlways),
                ("Y", null, LoadType.OnDemand),
                ("Z", null, LoadType.OnDemand));
        }

        private static async UniTask<bool> SettlesAsync(Func<bool> condition)
        {
            for (var frame = 0; frame < SettleFrames; frame++)
            {
                if (condition())
                {
                    return true;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            return condition();
        }

        private string DescribeHeld(
            string label, bool settled, ISceneInstance p, ISceneInstance n, ISceneInstance m, SceneRequest request, FakeLoadingDisplay display)
        {
            static string End(ISceneInstance x)
                => x.WhenEnded.Status == UniTaskStatus.Succeeded ? x.WhenEnded.GetAwaiter().GetResult().ToString() : "(pending)";
            return label + ": settled=" + settled + " P=" + End(p) + " N=" + End(n) + " M=" + End(m)
                   + " request=" + request.Status + " show/hide=" + display.ShowCallCount + "/" + display.HideCallCount
                   + " | " + Describe();
        }

        private (TestableSceneDirector Director, FakeLoadingDisplay LoadingDisplay) SetupSiblingScenes()
        {
            var sceneA = SceneTestHelper.CreateSceneResource("A", LoadType.OnDemand);
            var sceneB = SceneTestHelper.CreateSceneResource("B", LoadType.OnDemand);
            CreatedSOs.Add(sceneA);
            CreatedSOs.Add(sceneB);

            Map = SceneTestHelper.CreateSceneResourceMap(sceneA, sceneB);
            CreatedSOs.Add(Map);

            var loadingDisplay = new FakeLoadingDisplay();
            Director = new TestableSceneDirector(
                Factory,
                UICommon,
                Map,
                AssetManagement,
                loadingDisplay);
            return (Director, loadingDisplay);
        }

        private (TestableSceneDirector Director, FakeLoadingDisplay LoadingDisplay, SceneResource Candidate)
            SetupSpatialScenes(string candidateIdentity, bool streamByDistance)
        {
            var title = SceneTestHelper.CreateSceneResource("Title");
            var candidate = SceneTestHelper.CreateSceneResource(candidateIdentity);
            candidate.StreamByDistance = streamByDistance;
            candidate.Volume = new Bounds(new Vector3(10f, 0f, 10f), new Vector3(2f, 2f, 2f));
            CreatedSOs.Add(title);
            CreatedSOs.Add(candidate);
            Map = SceneTestHelper.CreateSceneResourceMap(title, candidate);
            CreatedSOs.Add(Map);

            var loadingDisplay = new FakeLoadingDisplay();
            Director = new TestableSceneDirector(
                Factory,
                UICommon,
                Map,
                AssetManagement,
                loadingDisplay);
            return (Director, loadingDisplay, candidate);
        }
    }
}
