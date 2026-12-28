#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 結果や通知を渡している最中からの同期の Add・AddChild・Remove。決着は 1 回ずつで、API が戻った直後に、同期に答える約束の値が
    /// もう新しい。渡している順に見える物（通知の状態、個体の状態、<c>osm.scenes</c>）は、同じ時点を指す。
    /// </summary>
    [TestFixture]
    public sealed class SceneEffectReentryTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        /// <summary>再入を起こす所。通知 4 種、2 つの待ち手の継続、取り下げで決着した要求の継続、hook の取消の callback。</summary>
        public enum Site
        {
            StateChanged,
            Added,
            Ready,
            Removed,
            WhenReady,
            WhenEnded,
            WithdrawnRequest,
            CancelCallback,
        }

        [UnityTest]
        public IEnumerator SynchronousReentry_AnswersAtOnceAndSettlesOnce([Values] Site site) => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("Trigger", null, LoadType.OnDemand),
                ("Parent", null, LoadType.OnDemand), ("Child", "Parent", LoadType.OnDemand), ("Other", "Parent", LoadType.OnDemand),
                ("Free", null, LoadType.OnDemand));
            var parent = (SceneInstance)await Within(Scenes.Add("Parent"));
            var child = (SceneInstance)await Within(Scenes.Add("Child"));

            var settled = new Dictionary<string, int>(StringComparer.Ordinal);
            void Count(string name, UniTask task)
            {
                async UniTaskVoid Wait()
                {
                    try { await task; }
                    catch (Exception) { }
                    settled[name] = settled.TryGetValue(name, out var count) ? count + 1 : 1;
                }

                Wait().Forget();
            }

            SceneRequest? free = null;
            SceneRequest? other = null;
            SceneRemoval? removal = null;
            Exception? failure = null;
            var ran = 0;
            void Reenter()
            {
                if (ran++ > 0)
                {
                    return;
                }

                try
                {
                    // Ready の個体への Add は、その場で Ready になる。
                    var ready = Scenes.Add("Child");
                    Assert.That(ready.Instance, Is.SameAs(child));
                    Assert.That(ready.Status, Is.EqualTo(SceneRequestStatus.Ready), "an Add to a ready instance");

                    free = Scenes.Add("Free");
                    Assert.That(free.Instance, Is.Not.Null, "the instance of a new request is readable");
                    Assert.That(Scenes.Find("Free"), Is.SameAs(free.Instance), "Find returns what was just added");
                    other = Scenes.AddChild(parent, "Other");
                    Assert.That(other.Status, Is.Not.EqualTo(SceneRequestStatus.Rejected));

                    removal = Scenes.Remove("Parent");
                    Assert.That(removal.Scene, Is.SameAs(parent), "the name still means this instance");
                    Assert.That(parent.IsClosing && child.IsClosing && ((SceneInstance)other.Instance!).IsClosing, Is.True, "the subtree is closing at once");
                    Assert.That(parent.IsAvailable || child.IsAvailable, Is.False);
                    Assert.That(Scenes.AddChild(parent, "Other").Rejection,
                        Is.EqualTo(SceneRejectReason.ParentLeaving).Or.EqualTo(SceneRejectReason.ParentEnded), "the leaving parent takes no child");

                    Count("free", free.AsUniTask().AsUniTask());
                    Count("other", other.AsUniTask().AsUniTask());
                    Count("removal", removal.AsUniTask().AsUniTask());
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            }

            OnEvent = sceneEvent =>
            {
                if (sceneEvent.SceneIdentify == "Trigger" && ((site == Site.StateChanged && sceneEvent.Type == SceneEventType.StateChanged)
                    || (site == Site.Added && sceneEvent.Type == SceneEventType.Added)
                    || (site == Site.Ready && sceneEvent.Type == SceneEventType.Ready)
                    || (site == Site.Removed && sceneEvent.Type == SceneEventType.Removed)))
                {
                    Reenter();
                }
            };
            await FireAsync(site, Reenter);

            await WaitAsync("everything settles", () => ran > 0 && (failure != null || settled.Count == 3));
            if (failure != null)
            {
                Assert.Fail(site + ": " + failure);
            }

            await HoldAsync("once each", () => settled.Values.All(count => count == 1));
            Assert.That(free!.Status, Is.EqualTo(SceneRequestStatus.Ready));
            Assert.That(other!.Status, Is.EqualTo(SceneRequestStatus.NotReady));
            Assert.That((await Within(parent.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That((await Within(child.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(Director.OpenRemovalCount, Is.Zero);
        });

        private async UniTask FireAsync(Site site, Action reenter)
        {
            if (site == Site.WithdrawnRequest || site == Site.CancelCallback)
            {
                Factory.OnCreated = scene =>
                {
                    if (scene.SceneResource.Identity == "Trigger")
                    {
                        scene.PreLoadAction = async ct =>
                        {
                            using var registration = ct.Register(() =>
                            {
                                if (site == Site.CancelCallback)
                                {
                                    reenter();
                                }
                            });
                            await UniTask.WaitUntilCanceled(ct);
                        };
                    }
                };
                using var cts = new CancellationTokenSource();
                var request = Scenes.Add("Trigger", ct: cts.Token);
                await WaitAsync("the trigger loads", () => StateIs("Trigger", SceneState.PreLoading));
                async UniTaskVoid Continue()
                {
                    await request.Outcome;
                    if (site == Site.WithdrawnRequest)
                    {
                        reenter();
                    }
                }

                Continue().Forget();
                cts.Cancel();
                Assert.That((await Within(request.Outcome)).Status, Is.EqualTo(SceneRequestStatus.Withdrawn));
                return;
            }

            // 実体のロードで止めてから待ち手を付ける。止めないと Add の中で Ready まで進み、待ち手の継続が効果を渡している最中に走らない。
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Trigger"] = gate;
            var trigger = Scenes.Add("Trigger");
            async UniTaskVoid AfterReady()
            {
                await trigger.Instance!.WhenReady;
                if (site == Site.WhenReady)
                {
                    reenter();
                }
            }

            async UniTaskVoid AfterEnd()
            {
                await trigger.Instance!.WhenEnded;
                if (site == Site.WhenEnded)
                {
                    reenter();
                }
            }

            AfterReady().Forget();
            AfterEnd().Forget();
            gate.TrySetResult();
            var instance = await Within(trigger);
            await Within(Scenes.Remove(instance));
        }

        /// <summary>閉じた印は中核の事実から答える。通知の中で外した個体を行き先・元にした操作は、その場で断られる。</summary>
        [UnityTest]
        public IEnumerator RemoveInStableNotice_ServiceIsNeverPublished() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            SceneRemoval? removal = null;
            var closingAtOnce = false;
            OnEvent = sceneEvent =>
            {
                if (IsState(sceneEvent, SceneState.Stable, "A"))
                {
                    removal = Scenes.Remove(sceneEvent.Instance!);
                    closingAtOnce = sceneEvent.Instance!.IsClosing;
                }
            };
            var request = Scenes.Add("A");
            var waiting = request.Instance!.WaitService<TestSceneBase>().Preserve();
            Assert.That(await CaptureAsync(waiting.AsUniTask()), Is.InstanceOf<SceneServiceUnavailableException>());
            Assert.That(closingAtOnce, Is.True);
            await Within(removal!);
            Assert.That((await NotReadyAsync(request)).End.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(request.Instance!.TryGetService<TestSceneBase>(out _), Is.False);
            Assert.That(CountEvents("Ready:A"), Is.Zero);
        });

        /// <summary>1 つの通知の中で出した、値の違う 2 つの Add の値が混ざらない。</summary>
        [UnityTest]
        public IEnumerator TwoAddsInOneNotice_KeepTheirOwnValues() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Trigger", null, LoadType.OnDemand),
                ("GroupA", null, LoadType.OnDemand), ("A", "GroupA", LoadType.OnDemand),
                ("GroupB", null, LoadType.OnDemand), ("B", "GroupB", LoadType.OnDemand));
            var contexts = new Dictionary<string, SceneContext?>(StringComparer.Ordinal);
            Factory.OnCreated = scene => scene.LoadedAction = _ =>
            {
                contexts[scene.SceneResource.Identity] = scene.ContextForTest;
                return UniTask.CompletedTask;
            };
            var contextA = new SceneContext();
            var contextB = new SceneContext();
            var progressA = new RecordingProgress();
            var progressB = new RecordingProgress();
            SceneRequest? a = null;
            SceneRequest? b = null;
            OnEvent = sceneEvent =>
            {
                if (a == null && sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "Trigger")
                {
                    a = Scenes.Add("A", options: new SceneAddOptions { Context = contextA, Priority = 7, Progress = progressA });
                    b = Scenes.Add("B", options: new SceneAddOptions { Context = contextB, Priority = 9, Progress = progressB });
                }
            };
            await Within(Scenes.Add("Trigger"));
            await Within(a!);
            await Within(b!);
            await WaitAsync("both report the end", () => progressA.Has(SceneLoadPhase.Completed) && progressB.Has(SceneLoadPhase.Completed));

            Assert.That(contexts["A"], Is.SameAs(contextA));
            Assert.That(contexts["B"], Is.SameAs(contextB));
            Assert.That(contexts["GroupA"], Is.Null, "the context is for the requested scene only");
            Assert.That(contexts["GroupB"], Is.Null);
            Assert.That(new[] { Director.LastLoadPriorities["GroupA"], Director.LastLoadPriorities["A"] }, Is.All.EqualTo(7));
            Assert.That(new[] { Director.LastLoadPriorities["GroupB"], Director.LastLoadPriorities["B"] }, Is.All.EqualTo(9));
            Assert.That(progressA.Identities, Is.All.EqualTo("A"));
            Assert.That(progressB.Identities, Is.All.EqualTo("B"));
        });

        /// <summary>通知の中では、通知の状態・個体の状態・照会・snapshot・途中の数が同じ時点を指す。</summary>
        [UnityTest]
        public IEnumerator InsideANotice_EveryReaderShowsTheSameState() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var checkedNotices = 0;
            var problems = new List<string>();
            OnEvent = sceneEvent =>
            {
                checkedNotices++;
                var at = EventName(sceneEvent);
                var row = Director.CaptureDebugSnapshot().Scenes.Where(entry => entry.Id == "A").ToArray();
                if (sceneEvent.Type == SceneEventType.Removed)
                {
                    if (row.Length != 0 || Director.IsSceneStable("A") || Director.HasSceneInTransition)
                    {
                        problems.Add(at + ": the instance is still shown");
                    }

                    return;
                }

                var state = Factory.GetCreated("A").Lifecycle.State;
                var closing = ((SceneInstance)sceneEvent.Instance!).IsClosing;
                var stable = sceneEvent.State == SceneState.Stable && !closing;
                if (row.Length != 1 || row[0].State != sceneEvent.State || state != sceneEvent.State
                    || Director.IsSceneStable("A") != (sceneEvent.State == SceneState.Stable) || Director.HasSceneInTransition == stable)
                {
                    problems.Add(at + ": row " + string.Join(",", row.Select(entry => entry.State.ToString())) + " state " + state
                        + " stable " + Director.IsSceneStable("A") + " in transition " + Director.HasSceneInTransition);
                }
            };
            var a = await Within(Scenes.Add("A"));
            await Within(Scenes.Remove(a));
            Assert.That(problems, Is.Empty);
            Assert.That(CountEvents("Removed:A"), Is.EqualTo(1));
            Assert.That(checkedNotices, Is.GreaterThan(10), "the notices were seen");
        });

        /// <summary>別の thread からの取消は、main thread で 1 回だけ取り下げになる。</summary>
        [UnityTest]
        public IEnumerator CancelFromAnotherThread_WithdrawsOnceOnTheMainThread() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            Factory.OnCreated = scene => scene.PreLoadAction = ct => UniTask.WaitUntilCanceled(ct);
            using var cts = new CancellationTokenSource();
            var request = Scenes.Add("A", ct: cts.Token);
            await WaitAsync("A loads", () => StateIs("A", SceneState.PreLoading));

            var main = Thread.CurrentThread.ManagedThreadId;
            var threads = new List<int>();
            OnEvent = _ => threads.Add(Thread.CurrentThread.ManagedThreadId);
            async UniTaskVoid Wait()
            {
                await request.Outcome;
                threads.Add(Thread.CurrentThread.ManagedThreadId);
            }

            Wait().Forget();
            var canceling = 0;
            await Task.Run(() =>
            {
                canceling = Thread.CurrentThread.ManagedThreadId;
                cts.Cancel();
            });
            Assert.That(canceling, Is.Not.EqualTo(main), "the token was canceled on another thread");
            Assert.That((await Within(request.Outcome)).Status, Is.EqualTo(SceneRequestStatus.Withdrawn));
            Assert.That((await Within(request.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            await UniTask.SwitchToMainThread();
            Assert.That(threads, Is.Not.Empty);
            Assert.That(threads, Is.All.EqualTo(main));
            Assert.That(CountEvents("CancelCleanedUp:A"), Is.EqualTo(1));
        });

        /// <summary>1 回の呼び出しの上限を越える木は、例外を出さず、続きの frame で終わる。Error のログは 1 回。</summary>
        [UnityTest]
        public IEnumerator RemovingAVeryWideTree_ContinuesInLaterFrames() => UniTask.ToCoroutine(async () =>
        {
            const int children = 1200;
            var root = await AddWideTreeAsync(children);
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            LogAssert.Expect(LogType.Error, new Regex("reached its step limit in one call"));

            SceneRemoval? removal = null;
            Assert.DoesNotThrow(() => removal = Scenes.Remove(root));
            Assert.That(removal!.IsSettled, Is.False, "the rest continues later");
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Director.LiveGenerationCount, Is.Zero);
            Assert.That(UnloadCount("Child0") + UnloadCount("Child" + (children - 1)), Is.EqualTo(2));
            Assert.That(Director.HasSceneInTransition, Is.False);
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>256 個体までは、段が同期に終わる時、呼び出しの中で終わる。</summary>
        [UnityTest]
        public IEnumerator Removing256Instances_EndsInsideTheCall() => UniTask.ToCoroutine(async () =>
        {
            var root = await AddWideTreeAsync(255);
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(256));
            var removal = Scenes.Remove(root);
            Assert.That(removal.IsSettled, Is.True);
            Assert.That(Director.LiveGenerationCount, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        });

        private async UniTask<ISceneInstance> AddWideTreeAsync(int children)
        {
            var nodes = new (string Id, string? Parent, LoadType LoadType)[children + 1];
            nodes[0] = ("Root", null, LoadType.OnDemand);
            for (var i = 0; i < children; i++)
            {
                nodes[i + 1] = ("Child" + i, "Root", LoadType.OnDemand);
            }

            BuildTree(nodes);
            var root = await Within(Scenes.Add("Root"));
            for (var i = 0; i < children; i++)
            {
                var child = Scenes.AddChild(root, "Child" + i);
                if (child.Status != SceneRequestStatus.Ready)
                {
                    await Within(child);
                }
            }

            return root;
        }

        private sealed class RecordingProgress : IProgress<SceneLoadProgress>
        {
            private readonly List<SceneLoadProgress> _reports = new();

            public IEnumerable<string> Identities => _reports.Select(report => report.SceneIdentify);

            public bool Has(SceneLoadPhase phase) => _reports.Any(report => report.Phase == phase);

            public void Report(SceneLoadProgress value) => _reports.Add(value);
        }
    }
}
