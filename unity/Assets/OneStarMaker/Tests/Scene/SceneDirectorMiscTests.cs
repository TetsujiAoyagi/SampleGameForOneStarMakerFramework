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
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>Progress 通知・Dispose・複合シナリオ テスト。</summary>
    [TestFixture]
    public class SceneDirectorMiscTests : SceneDirectorTestBase
    {
        // ═══════════════════════════════════════════
        //  Progress 通知
        // ═══════════════════════════════════════════

        [UnityTest]
        public IEnumerator AddScene_Progress_ReportsAllPhases() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var reports = new List<SceneLoadProgress>();
            // System.Progress<T> は SynchronizationContext 経由で遅延通知されるため、
            // 同期的に記録できるインライン IProgress 実装を使う
            var progress = new InlineProgress<SceneLoadProgress>(p => reports.Add(p));

            var request = director.Add("TestScene", options: new SceneAddOptions { Progress = progress });
            await request;
            await LoadFlowFinished(request);

            Assert.IsTrue(reports.Count >= 4,
                $"4フェーズ以上の進捗が報告されるべき: actual={reports.Count}");

            Assert.AreEqual(SceneLoadPhase.PreLoadStarted, reports[0].Phase);
            Assert.IsTrue(reports[0].IsCancelable);

            Assert.AreEqual(SceneLoadPhase.PreLoadCompleted, reports[1].Phase);
            Assert.IsTrue(reports[1].IsCancelable);

            Assert.AreEqual(SceneLoadPhase.UnitySceneLoading, reports[2].Phase);
            Assert.IsFalse(reports[2].IsCancelable);

            Assert.AreEqual(SceneLoadPhase.Completed, reports[3].Phase);
            Assert.IsFalse(reports[3].IsCancelable);
            Assert.AreEqual(1, CompletedCount(reports));
        });

        /// <summary>
        /// 定義の持ち物の子（必須と逐次）を持つ対象では、PreLoadCompleted と UnitySceneLoading は、子の PreLoad が終わった後、対象の
        /// 実体のロードが始まる直前に続けて届く。
        /// </summary>
        [UnityTest]
        public IEnumerator Progress_WithOwnedChild_WaitsForItsPreLoad(
            [Values(LoadType.NecessaryAlways, LoadType.IncrementalAlways)] LoadType childLoadType) => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentChild("Parent", "Child", childLoadType);
            var gate = new UniTaskCompletionSource();
            var childEntered = new UniTaskCompletionSource();
            var order = new List<string>();
            Factory.OnCreated = scene =>
            {
                var id = scene.SceneResource.Identity;
                scene.PreLoadAction = async _ =>
                {
                    if (id == "Child")
                    {
                        childEntered.TrySetResult();
                        await gate.Task;
                    }

                    order.Add("PreLoaded:" + id);
                };
            };
            var progress = new InlineProgress<SceneLoadProgress>(p =>
            {
                director.UnitySceneLoadCallCounts.TryGetValue("Parent", out var loads);
                order.Add(p.Phase + ":" + loads);
            });

            var request = director.Add("Parent", options: new SceneAddOptions { Progress = progress });
            await childEntered.Task;
            for (var frame = 0; frame < 3; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.That(order, Is.EqualTo(new[] { "PreLoadStarted:0", "PreLoaded:Parent" }), "the child is still preloading");

            gate.TrySetResult();
            await request;
            await LoadFlowFinished(request);
            Assert.That(order, Is.EqualTo(new[]
            {
                "PreLoadStarted:0", "PreLoaded:Parent", "PreLoaded:Child", "PreLoadCompleted:0", "UnitySceneLoading:0", "Completed:1",
            }));
        });

        /// <summary>
        /// 実体のロードの直前の通知の中で個体を閉じる（Remove か、最後の要求の取り下げ）。実体のロードは始まらず、次の通知も来ず、
        /// 読んでいない実体の unload も呼ばれない。同じ名前の次の Add は Ready になる。
        /// </summary>
        [UnityTest]
        public IEnumerator Progress_ClosedInsideTheReport_StartsNoLoad(
            [Values(SceneLoadPhase.PreLoadCompleted, SceneLoadPhase.UnitySceneLoading)] SceneLoadPhase closeAt,
            [Values(false, true)] bool withdraw) => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            using var cts = new CancellationTokenSource();
            var phases = new List<SceneLoadPhase>();
            SceneRemoval? removal = null;
            var progress = new InlineProgress<SceneLoadProgress>(p =>
            {
                phases.Add(p.Phase);
                if (p.Phase != closeAt)
                {
                    return;
                }

                if (withdraw)
                {
                    cts.Cancel();
                }
                else
                {
                    removal = director.Remove("TestScene");
                }
            });

            var request = director.Add("TestScene", cts.Token, new SceneAddOptions { Progress = progress });
            var end = await request.Instance!.WhenEnded;
            Assert.That(end.Reason, Is.EqualTo(withdraw ? SceneEndReason.Withdrawn : SceneEndReason.Removed));
            Assert.That(request.Status, Is.EqualTo(withdraw ? SceneRequestStatus.Withdrawn : SceneRequestStatus.NotReady));
            if (removal != null)
            {
                Assert.That((await removal).Reason, Is.EqualTo(SceneEndReason.Removed));
            }

            Assert.That(phases, Is.EqualTo(closeAt == SceneLoadPhase.PreLoadCompleted
                ? new[] { SceneLoadPhase.PreLoadStarted, SceneLoadPhase.PreLoadCompleted }
                : new[] { SceneLoadPhase.PreLoadStarted, SceneLoadPhase.PreLoadCompleted, SceneLoadPhase.UnitySceneLoading }));
            Assert.That(director.UnitySceneLoadCallCounts.ContainsKey("TestScene"), Is.False, "the scene load did not start");
            Assert.That(director.UnloadCallCount, Is.Zero, "there is nothing to unload");

            Assert.That((await director.Add("TestScene")).IsAvailable, Is.True);
            Assert.That(director.UnitySceneLoadCallCounts["TestScene"], Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>完了の通知が投げても、要求は Ready のままで、個体は外されない。例外は 1 回だけログする。</summary>
        [UnityTest]
        public IEnumerator Progress_ReportThrows_RequestStaysReady() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var removals = 0;
            using var events = director.OnSceneEvent.Subscribe(sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.Removed
                    || (sceneEvent.Type == SceneEventType.StateChanged && sceneEvent.State >= SceneState.PreUnloading))
                {
                    removals++;
                }
            });
            var completed = 0;
            var progress = new InlineProgress<SceneLoadProgress>(p =>
            {
                if (p.Phase == SceneLoadPhase.Completed)
                {
                    completed++;
                    throw new InvalidOperationException("progress completed fault");
                }
            });
            LogAssert.Expect(LogType.Exception, new Regex("progress completed fault"));

            var request = director.Add("TestScene", options: new SceneAddOptions { Progress = progress });
            var instance = await request;
            await LoadFlowFinished(request);

            Assert.AreEqual(1, completed);
            Assert.AreEqual(SceneRequestStatus.Ready, request.Status);
            Assert.IsTrue(instance.IsAvailable);
            Assert.AreEqual(0, removals);
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>個体を作った要求だけが先に取り下げられたら、合流した要求が Ready になっても、完了はどちらにも届かない。</summary>
        [UnityTest]
        public IEnumerator Progress_CreatorWithdrawn_NoOneReceivesCompleted() => UniTask.ToCoroutine(async () =>
        {
            using var cts = new CancellationTokenSource();
            var (creator, joined) = await AddTwice(cts, withdrawCreator: true);

            Assert.That(creator, Is.Not.Empty, "the creator's Progress is in use until the withdrawal");
            Assert.AreEqual(0, CompletedCount(creator));
            Assert.That(joined, Is.Empty);
        });

        /// <summary>取り下げが無ければ、完了は個体を作った要求にだけ 1 回届く。</summary>
        [UnityTest]
        public IEnumerator Progress_Joined_OnlyCreatorReceivesCompleted() => UniTask.ToCoroutine(async () =>
        {
            using var cts = new CancellationTokenSource();
            var (creator, joined) = await AddTwice(cts, withdrawCreator: false);

            Assert.AreEqual(1, CompletedCount(creator));
            Assert.That(joined, Is.Empty);
        });

        /// <summary>親の手順が裏で始めた子のロードが要求の手順より後に Ready に達しても、完了は Ready の後に 1 回届く。</summary>
        [UnityTest]
        public IEnumerator Progress_ChildLoadStartedByParent_ReceivesCompletedAfterReady() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupParentChild("Parent", "Child", LoadType.IncrementalAlways);
            var gate = new UniTaskCompletionSource();
            var stabledEntered = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "Child")
                {
                    scene.StabledAction = () =>
                    {
                        stabledEntered.TrySetResult();
                        return gate.Task;
                    };
                }
            };
            var reports = new List<SceneLoadProgress>();

            var request = director.Add("Child", options: new SceneAddOptions { Progress = new InlineProgress<SceneLoadProgress>(reports.Add) });
            await stabledEntered.Task;
            Assert.AreEqual(SceneRequestStatus.Pending, request.Status, "the child is loaded but not Ready yet");
            Assert.AreEqual(0, CompletedCount(reports));

            gate.TrySetResult();
            await request;
            Assert.AreEqual(1, CompletedCount(reports));
        });

        /// <summary>Ready で決着しない要求には、失敗がどの hook で起きても完了は届かない。</summary>
        [UnityTest]
        public IEnumerator Progress_NotReadyRequest_DoesNotReceiveCompleted() => UniTask.ToCoroutine(async () =>
        {
            foreach (var hook in new[] { "PreLoad", "OnStabled" })
            {
                var director = SetupSingleScene();
                var fault = new InvalidOperationException("progress load fault in " + hook);
                Factory.OnCreated = scene =>
                {
                    if (hook == "PreLoad")
                    {
                        scene.PreLoadAction = _ => UniTask.FromException(fault);
                    }
                    else
                    {
                        scene.StabledAction = () => UniTask.FromException(fault);
                    }
                };
                var reports = new List<SceneLoadProgress>();
                LogAssert.Expect(LogType.Exception, new Regex(fault.Message));

                var request = director.Add("TestScene", options: new SceneAddOptions { Progress = new InlineProgress<SceneLoadProgress>(reports.Add) });
                var failure = await NotReadyAsync(request);
                await LoadFlowFinished(request);

                Assert.That(failure.End.Failure, Is.SameAs(fault), hook);
                Assert.That(reports, Is.Not.Empty, hook);
                Assert.AreEqual(0, CompletedCount(reports), hook);
                director.Dispose();
            }
        });

        private async UniTask<(List<SceneLoadProgress> Creator, List<SceneLoadProgress> Joined)> AddTwice(
            CancellationTokenSource cts, bool withdrawCreator)
        {
            var director = SetupSingleScene();
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.PreLoadAction = _ => gate.Task;
            var creatorReports = new List<SceneLoadProgress>();
            var joinedReports = new List<SceneLoadProgress>();

            var creator = director.Add("TestScene", cts.Token, new SceneAddOptions { Progress = new InlineProgress<SceneLoadProgress>(creatorReports.Add) });
            var joined = director.Add("TestScene", options: new SceneAddOptions { Progress = new InlineProgress<SceneLoadProgress>(joinedReports.Add) });
            Assert.That(joined.Instance, Is.SameAs(creator.Instance));
            if (withdrawCreator)
            {
                cts.Cancel();
                Assert.That(creator.Status, Is.Not.EqualTo(SceneRequestStatus.Ready));
            }

            gate.TrySetResult();
            await joined;
            await LoadFlowFinished(joined);
            Assert.AreEqual(SceneRequestStatus.Ready, joined.Status);
            Assert.AreEqual(!withdrawCreator, creator.Status == SceneRequestStatus.Ready);
            return (creatorReports, joinedReports);
        }

        private static int CompletedCount(List<SceneLoadProgress> reports)
            => reports.FindAll(report => report.Phase == SceneLoadPhase.Completed).Count;

        /// <summary>コールバックを同期実行する IProgress 実装。</summary>
        private sealed class InlineProgress<T> : IProgress<T>
        {
            private readonly Action<T> _handler;
            public InlineProgress(Action<T> handler) => _handler = handler;
            public void Report(T value) => _handler(value);
        }

        // ═══════════════════════════════════════════
        //  Dispose
        // ═══════════════════════════════════════════

        [UnityTest]
        public IEnumerator Dispose_ReleasesAllScenes() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            await director.Add("TestScene");

            Assert.IsTrue(director.ContainsScene("TestScene"));

            director.Dispose();

            Assert.IsFalse(director.ContainsScene("TestScene"));
        });

        // ═══════════════════════════════════════════
        //  複合シナリオ
        // ═══════════════════════════════════════════

        [UnityTest]
        public IEnumerator AddScene_LoadAndUnloadAndReload_Works() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();

            await director.Add("TestScene");
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));

            await director.Remove("TestScene");
            Assert.IsFalse(director.ContainsScene("TestScene"));

            await director.Add("TestScene");
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        [UnityTest]
        public IEnumerator AddScene_MultipleIndependentScenes_BothLoadable() => UniTask.ToCoroutine(async () =>
        {
            var resA = SceneTestHelper.CreateSceneResource("SceneA");
            var resB = SceneTestHelper.CreateSceneResource("SceneB");
            CreatedSOs.Add(resA);
            CreatedSOs.Add(resB);

            Map = SceneTestHelper.CreateSceneResourceMap(resA, resB);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);

            await Director.Add("SceneA");
            await Director.Add("SceneB");

            Assert.AreEqual(SceneState.Stable, Director.GetSceneState("SceneA"));
            Assert.AreEqual(SceneState.Stable, Director.GetSceneState("SceneB"));

            await Director.Remove("SceneA");
            Assert.IsFalse(Director.ContainsScene("SceneA"));
            Assert.IsTrue(Director.ContainsScene("SceneB"));
        });

        [UnityTest]
        public IEnumerator UnloadScene_ChildOnly_ParentRemains() => UniTask.ToCoroutine(async () =>
        {
            var parentRes = SceneTestHelper.CreateSceneResource("Parent");
            var childRes = SceneTestHelper.CreateSceneResource("Child", LoadType.OnDemand, parentRes);
            SceneTestHelper.AddChild(parentRes, childRes);
            CreatedSOs.Add(parentRes);
            CreatedSOs.Add(childRes);

            Map = SceneTestHelper.CreateSceneResourceMap(parentRes, childRes);
            CreatedSOs.Add(Map);

            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);

            await Director.Add("Parent");
            Assert.IsFalse(Director.ContainsScene("Child"));

            await Director.Add("Child");
            Assert.IsTrue(Director.ContainsScene("Child"));

            await Director.Remove("Child");
            Assert.IsFalse(Director.ContainsScene("Child"));
            Assert.IsTrue(Director.ContainsScene("Parent"),
                "子のアンロードで親は消えてはならない");
        });
    }
}
