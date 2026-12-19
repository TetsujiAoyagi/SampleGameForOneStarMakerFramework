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
    public sealed class SceneDirectorTransitionTests : SceneOperationTestBase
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
            Assert.AreEqual(0, loadingDisplay.HideCallCount);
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
        public IEnumerator ExecuteTransitionPlan_StreamByDistanceCandidate_UsesCommonGuard()
            => UniTask.ToCoroutine(async () =>
        {
            var planner = SceneTestHelper.CreateSceneResource("Planner");
            var valley = SceneTestHelper.CreateSceneResource("Valley");
            valley.StreamByDistance = true;
            CreatedSOs.Add(planner);
            CreatedSOs.Add(valley);
            Map = SceneTestHelper.CreateSceneResourceMap(planner, valley);
            CreatedSOs.Add(Map);
            var factory = new PlanSceneFactory();
            Director = new TestableSceneDirector(factory, UICommon, Map, AssetManagement);

            var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await Director.AddScene("Planner", null, CancellationToken.None));

            Assert.That(exception!.Message, Does.Contain("距離政策の候補"));
            Assert.AreEqual(SceneState.Stable, Director.GetSceneState("Planner"));
            Assert.IsFalse(Director.ContainsScene("Valley"));
            Assert.AreEqual(0, Director.SceneHistoryCount);
        });

        [UnityTest]
        public IEnumerator SwitchScene_UnregisteredIdentity_IsNotRejectedByR3()
            => UniTask.ToCoroutine(async () =>
        {
            var (director, _, _) = SetupSpatialScenes("Unused", streamByDistance: false);

            await director.SwitchScene("Unregistered", "Title", CancellationToken.None);

            Assert.AreEqual(SceneState.Stable, director.GetSceneState("Title"));
            Assert.AreEqual(1, director.SceneHistoryCount);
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
            Assert.AreEqual(1, Director.SceneHistoryCount);
        });

        /// <summary>
        /// Add が起動した表示ありの遷移計画の Show の間に、計画を出した Planner が同じ名前の別の個体へ交代する。
        /// 遷移先を作らず、履歴を変えず、表示を閉じ、後発の個体は生き続け、元の Add の対象は元の個体のまま。
        /// 別の木では Show の間に Director を解体し、履歴と遷移先を作らない。
        /// </summary>
        [UnityTest]
        public IEnumerator PlanDisplayWait_DoesNotSwitchReplacement()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var dispose in new[] { false, true })
            {
                var planner = SceneTestHelper.CreateSceneResource("Planner");
                var next = SceneTestHelper.CreateSceneResource("Next");
                CreatedSOs.Add(planner);
                CreatedSOs.Add(next);
                Map = SceneTestHelper.CreateSceneResourceMap(planner, next);
                CreatedSOs.Add(Map);
                var factory = new FirstPlanSceneFactory();
                var display = new FakeLoadingDisplay();
                var showGate = new UniTaskCompletionSource();
                display.ShowGate = showGate;
                Director = new TestableSceneDirector(factory, UICommon, Map, AssetManagement, display);
                var operations = (ISceneOperations)Director;

                var origin = operations.BeginAdd("Planner");
                for (var frame = 0; frame < 120 && display.ShowCallCount == 0; frame++)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                Assert.That(display.ShowCallCount, Is.EqualTo(1), "AC8: plan display shown");
                var originLifetime = Director.GetCurrentLifetime("Planner");
                display.ShowGate = null;

                if (dispose)
                {
                    Director.Dispose();
                    showGate.TrySetResult();
                    Exception? failure = null;
                    try
                    {
                        await origin.Request;
                    }
                    catch (Exception ex)
                    {
                        failure = ex;
                    }

                    Assert.That(failure, Is.InstanceOf<ObjectDisposedException>(), "AC8: plan after disposal");
                    Assert.That(factory.Created("Next"), Is.EqualTo(0), "AC8: no destination after disposal");
                    Assert.That(Director.SceneHistoryCount, Is.EqualTo(0), "AC8: no history after disposal");
                    continue;
                }

                await operations.BeginUnload("Planner").Request;
                var replacement = operations.BeginAdd("Planner");
                await replacement.Request;
                var replacementLifetime = await replacement.Target;
                Assert.That(replacementLifetime, Is.Not.Null.And.Not.SameAs(originLifetime), "AC8: replaced while showing");

                showGate.TrySetResult();
                await origin.Request;
                Assert.That(await origin.Target, Is.SameAs(originLifetime), "AC8: original Add keeps its target");
                Assert.That(factory.Created("Next"), Is.EqualTo(0), "AC8: destination not created");
                Assert.That(Director.SceneHistoryCount, Is.EqualTo(0), "AC8: history unchanged");
                Assert.That(display.HideCallCount, Is.EqualTo(1), "AC8: display closed once");
                Assert.That(display.IsShowing, Is.False, "AC8: display closed");
                Assert.That(Director.IsSceneStable("Planner"), Is.True, "AC8: replacement alive");
                Assert.That(Director.GetCurrentLifetime("Planner"), Is.SameAs(replacementLifetime), "AC8: replacement is current");
                Director.Dispose();
            }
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

        /// <summary>最初の Planner だけが表示ありの計画（次は Next）を返す。生成回数を名前ごとに数える。</summary>
        private sealed class FirstPlanSceneFactory : ISceneFactory
        {
            private readonly Dictionary<string, int> _created = new(StringComparer.Ordinal);

            public int Created(string identity) => _created.TryGetValue(identity, out var count) ? count : 0;

            public SceneBase? CreateSceneClass(
                SceneResource sceneResource,
                ISceneQuery sceneQuery,
                ISceneController sceneController)
            {
                var identity = sceneResource.Identity;
                _created.TryGetValue(identity, out var count);
                _created[identity] = count + 1;
                if (identity == "Planner" && count == 0)
                {
                    return new DisplayPlanSceneBase(sceneResource, sceneQuery, sceneController);
                }

                return new TestSceneBase(sceneResource, sceneQuery, sceneController);
            }
        }

        private sealed class DisplayPlanSceneBase : SceneBase
        {
            public DisplayPlanSceneBase(
                SceneResource sceneResource,
                ISceneQuery sceneQuery,
                ISceneController sceneController)
                : base(sceneResource, sceneQuery, sceneController)
            {
            }

            public override SceneTransitionPlan CreateTransitionPlan()
                => new() { NextSceneId = "Next", LoadingDisplay = LoadingDisplayType.BlackScreen };
        }

        private sealed class PlanSceneFactory : ISceneFactory
        {
            public SceneBase? CreateSceneClass(
                SceneResource sceneResource,
                ISceneQuery sceneQuery,
                ISceneController sceneController)
            {
                if (sceneResource.Identity == "Planner")
                {
                    return new PlanSceneBase(sceneResource, sceneQuery, sceneController);
                }

                return new TestSceneBase(sceneResource, sceneQuery, sceneController);
            }
        }

        private sealed class PlanSceneBase : SceneBase
        {
            public PlanSceneBase(
                SceneResource sceneResource,
                ISceneQuery sceneQuery,
                ISceneController sceneController)
                : base(sceneResource, sceneQuery, sceneController)
            {
            }

            public override SceneTransitionPlan CreateTransitionPlan()
                => new() { NextSceneId = "Valley" };
        }
    }
}
