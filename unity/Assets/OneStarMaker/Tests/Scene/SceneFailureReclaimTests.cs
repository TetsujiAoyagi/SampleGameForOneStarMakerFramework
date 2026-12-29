#nullable enable

using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 生成の失敗の回収（AC7・AC16）と、実体の解放の失敗（AC7-d・AC15）を、実 Director の合成の木で見る。
    /// 失敗した群（失敗した世代と、その NecessaryAlways の子）だけを回収し、他の需要が残る祖先と Ready に達した祖先は残す。
    /// </summary>
    [TestFixture]
    public sealed class SceneFailureReclaimTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        private static bool IsScene(TestDoubles.TestSceneBase created, string id) => created.SceneResource.Identity == id;

        /// <summary>SS-2: 解放の失敗の Remove は SceneReleaseFailedException。元の例外は InnerException。</summary>
        private static Exception? ReleaseFailedInner(Exception? captured)
        {
            Assert.That(captured, Is.InstanceOf<SceneReleaseFailedException>(), "SS-2: " + captured);
            return captured!.InnerException;
        }

        private static SceneNotReadyException NotReady(Exception? captured, string scene)
        {
            Assert.That(captured, Is.InstanceOf<SceneNotReadyException>(), scene);
            return (SceneNotReadyException)captured!;
        }

        // ─── AC7 ───

        /// <summary>AC7-a: OnStabled が投げる個体。全部の要求が同じ例外を受け、個体は Failed で回収される。</summary>
        [UnityTest]
        public IEnumerator StabledFault_AllRequestsFail_InstanceReclaimed()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 stabled fault");
            Factory.OnCreated = created => created.StabledAction = () => UniTask.FromException(fault);
            LogAssert.Expect(LogType.Exception, new Regex("ss1 stabled fault"));

            // 2 つの要求が同じ個体に合流するよう、Unity ロードの gate で止めてから出す（偽物のロードは同期に進みうる）。
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var first = Scenes.Add("Solo");
            var second = Scenes.Add("Solo");
            Assert.That(second.Instance, Is.SameAs(first.Instance), "AC7: one instance");
            loadGate.TrySetResult();

            var firstFailure = NotReady(await CaptureAsync(first.AsUniTask()), "AC7: first request");
            var secondFailure = NotReady(await CaptureAsync(second.AsUniTask()), "AC7: second request");
            Assert.That(firstFailure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(firstFailure.End.Failure, Is.SameAs(fault), "AC7: the original exception");
            Assert.That(secondFailure.End.Failure, Is.SameAs(fault), "AC7: the same exception");

            var instance = first.Instance!;
            var end = await Within(instance.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(end.ReachedReady, Is.False, "AC7: not Ready");
            Assert.That(Director.ContainsScene("Solo"), Is.False, "AC7: not left in the dictionary");
            Assert.That(CountEvents("Ready:Solo"), Is.EqualTo(0), "AC7: no Ready notification");
        });

        /// <summary>AC7-b: NecessaryAlways の子 N1 が Ready、兄弟 N2 の OnStabled が投げると、親は Failed、N1 は ParentRemoved（ReachedReady）で終わる。</summary>
        [UnityTest]
        public IEnumerator NecessaryChildFault_FailsParent_SiblingParentRemoved()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("N1", "P", LoadType.NecessaryAlways),
                ("N2", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("ss1 n2 stabled fault");
            var n1Ready = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N2"))
                {
                    // N1 の Ready の後に投げる（N1 が Ready に達した事を、N2 の hook の中で確かめてから）。
                    created.StabledAction = async () =>
                    {
                        await n1Ready.Task;
                        throw fault;
                    };
                }
            };

            ISceneInstance? n1 = null;
            OnEvent = sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "N1")
                {
                    n1 = Director.GetCurrentInstance("N1");
                    n1Ready.TrySetResult();
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss1 n2 stabled fault"));

            var request = Scenes.Add("P");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "AC7: request to P");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed), "AC7: P failed");
            Assert.That(failure.End.Failure, Is.SameAs(fault), "AC7: the child's exception is the parent's failure");
            Assert.That(n1, Is.Not.Null, "AC7: N1 reached Ready");

            var n1End = await Within(n1!.WhenEnded);
            Assert.That(n1End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC7: N1 ends with ParentRemoved");
            Assert.That(n1End.ReachedReady, Is.True, "AC7: N1 had reached Ready");
            Assert.That((await Within(request.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("N1") || Director.ContainsScene("N2"), Is.False, "AC7: the group is reclaimed");
        });

        /// <summary>AC7-c: IncrementalAlways の子の OnLoaded が投げても、親は Ready のまま残る。</summary>
        [UnityTest]
        public IEnumerator IncrementalChildFault_DoesNotFailParent()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("I", "P", LoadType.IncrementalAlways));
            var fault = new InvalidOperationException("ss1 incremental fault");
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "I"))
                {
                    created.LoadedAction = _ => throw fault;
                }
            };
            // IA の子の失敗は親に作用しない。今と同じく Director のエラーログに 1 回出る。
            LogAssert.Expect(LogType.Error, new Regex("Incremental load failed: I: .*ss1 incremental fault"));

            var request = Scenes.Add("P");
            var parent = await Within(request);
            await WaitAsync("AC7 incremental child reclaimed", () => !Director.ContainsScene("I"));
            await HoldAsync("AC7 parent stays", () => Director.IsSceneStable("P") && parent.IsAvailable);
            Assert.That(parent.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Pending), "AC7: the parent does not end");
        });

        /// <summary>
        /// AC7-d: 生成の失敗の回収の中で実体の解放が投げる（実測 M9 の形）。要求は CleanupFailure 付きの SceneNotReadyException、
        /// WhenEnded は完了せず、同じ名前の後続の Add は世代を作らずに ReleaseFailed で拒まれる。
        /// </summary>
        [UnityTest]
        public IEnumerator ReclaimReleaseFailure_RequestsSettleWithCleanupFailure()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 loaded fault");
            var releaseFailure = new InvalidOperationException("ss1 release fault");
            var created = 0;
            Factory.OnCreated = scene =>
            {
                created++;
                scene.LoadedAction = _ => throw fault;
            };
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(releaseFailure);
            // 解放の例外は回収の flow が投げた所で、元の例外は要求の決着で、それぞれ 1 回ログされる（この順）。
            LogAssert.Expect(LogType.Exception, new Regex("ss1 release fault"));
            LogAssert.Expect(LogType.Exception, new Regex("ss1 loaded fault"));

            var request = Scenes.Add("Solo");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "AC7-d: request");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(failure.End.Failure, Is.SameAs(fault), "AC7-d: Failure is the original exception");
            Assert.That(failure.CleanupFailure, Is.SameAs(releaseFailure), "AC7-d: CleanupFailure is the release exception");
            Assert.That(await Within(request.Instance!.WhenReady), Is.False, "AC7-d: WhenReady completes with false");

            var instance = request.Instance!;
            var end = await Within(instance.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "SS-2 AC6: the instance ends ReleaseFailed");
            Assert.That(end.Failure, Is.SameAs(releaseFailure));

            var next = Scenes.Add("Solo");
            Assert.That(next.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC7-d: the next Add is rejected at once");
            Assert.That(next.Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed));
            Assert.That(next.Instance, Is.Null, "AC7-d: no generation is created");
            Assert.That(await CaptureAsync(next.AsUniTask()), Is.InstanceOf<SceneRequestRejectedException>());
            Assert.That(created, Is.EqualTo(1), "AC7-d: the factory ran once");
        });

        // ─── AC15 ───

        /// <summary>
        /// AC15: 撤去の中で実体の解放が投げる。Remove はその例外で失敗し、Ended は来ず、Removed の通知も出ない。
        /// 同じ個体への 2 回目の Remove は待たずに同じ例外で失敗する。
        /// </summary>
        [UnityTest]
        public IEnumerator RemovalReleaseFailure_NotReportedRemoved_SecondRemoveFailsFast()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var instance = await Within(Scenes.Add("Solo"));
            var releaseFailure = new InvalidOperationException("ss1 removal release fault");
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(releaseFailure);
            LogAssert.Expect(LogType.Exception, new Regex("ss1 removal release fault"));

            var removal = Scenes.Remove(instance);
            Assert.That(ReleaseFailedInner(await CaptureAsync(removal.AsUniTask())), Is.SameAs(releaseFailure), "AC15: Remove fails with the release exception");
            Assert.That((await Within(instance.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "SS-2 AC6: ends ReleaseFailed");
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(0), "AC15: no Removed notification");

            var second = Scenes.Remove(instance).AsUniTask();
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Faulted), "AC15: the second Remove fails in the same frame");
            Assert.That(ReleaseFailedInner(await CaptureAsync(second)), Is.SameAs(releaseFailure), "AC15: with the same exception");
        });

        // ─── AC16 ───

        /// <summary>AC16: 共有の祖先 Season の下で Cell_A の PreLoad が投げる。A は Failed、Season と Cell_B は Ready、Season の取消 0。</summary>
        [UnityTest]
        public IEnumerator SharedAncestor_SiblingPreLoadFault_KeepsAncestor()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("Season", null, LoadType.OnDemand),
                ("Cell_A", "Season", LoadType.OnDemand),
                ("Cell_B", "Season", LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 cell a preload fault");
            var seasonGate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "Season"))
                {
                    // 両方の要求が Season に合流してから進める（偽物のロードは同期に進みうる）。
                    created.PreLoadAction = _ => seasonGate.Task;
                }
                else if (IsScene(created, "Cell_A"))
                {
                    created.PreLoadAction = _ => UniTask.FromException(fault);
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss1 cell a preload fault"));

            var a = Scenes.Add("Cell_A");
            var b = Scenes.Add("Cell_B");
            await WaitAsync("AC16 season preloading", () => StateIs("Season", SceneState.PreLoading));
            seasonGate.TrySetResult();
            var failure = NotReady(await CaptureAsync(a.AsUniTask()), "AC16: Cell_A");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(failure.End.Failure, Is.SameAs(fault));

            var cellB = await Within(b);
            Assert.That(cellB.IsAvailable, Is.True, "AC16: Cell_B is Ready");
            var season = cellB.Parent!;
            Assert.That(season.Identity, Is.EqualTo("Season"));
            Assert.That(season.HasReachedReady, Is.True, "AC16: Season reached Ready (not only Stable)");
            Assert.That(season.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Pending), "AC16: Season does not end");
            Assert.That(CountEvents("CancelCleanedUp:Season") + CountEvents("Removed:Season"), Is.EqualTo(0), "AC16: Season is not canceled");
            Assert.That(Director.ContainsScene("Cell_A"), Is.False, "AC16: Cell_A is reclaimed");
        });

        /// <summary>
        /// AC16（相手が祖先自身）: Cell_A の Add が Season を自動生成し、Season の実体のロードの間に Season を直接 Add する（合流するだけ）。
        /// Season は Cell_A を待たずに Ready に達し、その後に始まった Cell_A の PreLoad が投げても残る。
        /// </summary>
        [UnityTest]
        public IEnumerator AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("Season", null, LoadType.OnDemand),
                ("Cell_A", "Season", LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 cell a preload fault (ancestor joiner)");
            var cellGate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "Cell_A"))
                {
                    created.PreLoadAction = _ => cellGate.Task;
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss1 cell a preload fault \\(ancestor joiner\\)"));
            var seasonGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Season"] = seasonGate;

            var a = Scenes.Add("Cell_A");
            await WaitAsync("AC16 season loading", () => StateIs("Season", SceneState.Loading));
            var seasonRequest = Scenes.Add("Season");
            Assert.That(seasonRequest.Instance, Is.SameAs(a.Instance!.Parent), "AC16: the direct Add joins the auto-created Season");
            seasonGate.TrySetResult();
            await WaitAsync("AC16 cell preloading", () => StateIs("Cell_A", SceneState.PreLoading));
            Assert.That((await Within(seasonRequest)).HasReachedReady, Is.True, "AC16: Season does not wait for Cell_A");
            Assert.That(a.Status, Is.EqualTo(SceneRequestStatus.Pending));

            cellGate.TrySetException(fault);
            var failure = NotReady(await CaptureAsync(a.AsUniTask()), "AC16: Cell_A");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));

            var season = await Within(seasonRequest);
            Assert.That(season.HasReachedReady, Is.True, "AC16: Season reaches Ready without another request");
            await HoldAsync("AC16 Season stays", () => season.IsAvailable && season.WhenEnded.Status == UniTaskStatus.Pending);
            Assert.That(Director.ContainsScene("Cell_A"), Is.False, "AC16: Cell_A is reclaimed");
        });

        // ─── IncrementalAlways の PreLoad・作り直した NecessaryAlways の子 ───

        /// <summary>AC7-c: IncrementalAlways の子の PreLoad が投げても、親は失敗せず Ready に達し、子だけが回収される。</summary>
        [UnityTest]
        public IEnumerator IncrementalChildPreLoadFault_DoesNotFailParent()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("I", "P", LoadType.IncrementalAlways));
            var fault = new InvalidOperationException("ss1 incremental preload fault");
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "I"))
                {
                    created.PreLoadAction = _ => UniTask.FromException(fault);
                }
            };
            LogAssert.Expect(LogType.Error, new Regex("Incremental load failed: I: .*ss1 incremental preload fault"));

            var request = Scenes.Add("P");
            var parent = await Within(request);
            Assert.That(parent.HasReachedReady, Is.True, "AC7-c: P reaches Ready");
            await WaitAsync("AC7-c incremental child reclaimed", () => !Director.ContainsScene("I"));
            await HoldAsync("AC7-c parent stays", () => parent.IsAvailable && parent.WhenEnded.Status == UniTaskStatus.Pending);
            Assert.That(CountEvents("Ready:P"), Is.EqualTo(1));
        });

        /// <summary>
        /// AC7・N3: Ready の P の NecessaryAlways の子 N を外して作り直し、作り直した N の OnStabled が投げても、生成を終えた P は残る。
        /// 往復で個体の数が増えない（終わった子を持ち続けない）。
        /// </summary>
        [UnityTest]
        public IEnumerator RecreatedNecessaryChildFault_KeepsReadyParent()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("ss1 recreated n stabled fault");
            var failNext = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N") && failNext)
                {
                    created.StabledAction = () => UniTask.FromException(fault);
                }
            };

            var parent = await Within(Scenes.Add("P"));
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(2), "P and N");

            // 成功する往復を 2 回。終わった子は残らず、P は変わらない。
            for (var round = 0; round < 2; round++)
            {
                var n = Scenes.Find("N")!;
                Assert.That((await Within(Scenes.Remove(n))).Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(Director.LiveGenerationCount, Is.EqualTo(1), "the ended N is not kept (round " + round + ")");
                var renewed = await Within(Scenes.Add("N"));
                Assert.That(renewed.Parent, Is.SameAs(parent), "the recreated N is under the same P");
                Assert.That(parent.IsAvailable, Is.True, "P stays ready");
            }

            // 作り直した N の失敗は N だけを回収する。
            Assert.That((await Within(Scenes.Remove(Scenes.Find("N")!))).Reason, Is.EqualTo(SceneEndReason.Removed));
            failNext = true;
            LogAssert.Expect(LogType.Exception, new Regex("ss1 recreated n stabled fault"));
            var failed = NotReady(await CaptureAsync(Scenes.Add("N").AsUniTask()), "recreated N");
            Assert.That(failed.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            await HoldAsync("P stays after the recreated N failed",
                () => parent.IsAvailable && parent.WhenEnded.Status == UniTaskStatus.Pending && !Director.ContainsScene("N"));
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(1), "only P is left");
        });

        // ─── Remove の失敗の決着（AC10・AC15 を Solo の直接の撤去の外へ） ───

        /// <summary>
        /// AC15・T9: Unity ロードの間に Remove した個体が、段の戻りの後の撤去で解放に失敗する。最初の Remove もその例外で決着し、
        /// 要求は NotReady（Removed）で解放の例外を添える。個体は Removed を通知しない。
        /// </summary>
        [UnityTest]
        public IEnumerator RemoveWhileLoading_ReleaseFailure_FirstRemoveFails()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var request = Scenes.Add("Solo");
            await WaitAsync("AC15 loading", () => StateIs("Solo", SceneState.Loading));
            var removal = Scenes.Remove(request.Instance!);

            var releaseFailure = new InvalidOperationException("ss1 deferred removal release fault");
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(releaseFailure);
            LogAssert.Expect(LogType.Exception, new Regex("ss1 deferred removal release fault"));
            loadGate.TrySetResult();

            var instance = request.Instance!;
            var notReady = NotReady(await CaptureAsync(request.AsUniTask()), "T9: the request");
            Assert.That(notReady.End.Reason, Is.EqualTo(SceneEndReason.Removed), "T9: the request ends with the removal");
            Assert.That(notReady.CleanupFailure, Is.SameAs(releaseFailure), "T9: the request carries the release exception");
            Assert.That(instance.HasReachedReady, Is.False);
            Assert.That(ReleaseFailedInner(await CaptureAsync(removal.AsUniTask())), Is.SameAs(releaseFailure), "AC15: the first Remove fails with the release exception");
            Assert.That((await Within(instance.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "SS-2 AC6: ends ReleaseFailed");
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(0));
            Assert.That(ReleaseFailedInner(await CaptureAsync(Scenes.Remove(instance).AsUniTask())), Is.SameAs(releaseFailure), "AC15: the second Remove fails fast");
        });

        /// <summary>
        /// N8・AC10・AC15・SS-2 AC6: Ready の通知の中の Remove(P) は Ready の後に撤去を始める。子 C の解放が投げると、C は ReleaseFailed で
        /// 終わって隔離され、P は先へ進んで終わる。最初の Remove は SceneReleaseFailedException（Failed は C）で決着し、次の Remove は
        /// 待たずに同じ結果で決着する（結果は世代に結ぶ）。C の名前は拒まれる。
        /// </summary>
        [UnityTest]
        public IEnumerator DeferredRemoveChildReleaseFailure_ParentEnds_NextRemoveFailsFast()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.NecessaryAlways));
            var releaseFailure = new InvalidOperationException("ss1 deferred child release fault");
            Director.UnitySceneUnloadAction = id => id == "C" ? UniTask.FromException(releaseFailure) : UniTask.CompletedTask;
            LogAssert.Expect(LogType.Exception, new Regex("ss1 deferred child release fault"));
            SceneRemoval? first = null;
            OnEvent = sceneEvent =>
            {
                if (first == null && sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "P")
                {
                    first = Scenes.Remove("P");
                }
            };

            var parent = await Within(Scenes.Add("P"));
            Assert.That(first, Is.Not.Null, "the Remove is issued from Ready:P");
            Assert.That(ReleaseFailedInner(await CaptureAsync(first!.AsUniTask())), Is.SameAs(releaseFailure), "AC15: the first Remove fails with the child's release exception");
            Assert.That(parent.IsAvailable, Is.False, "P is not available again");
            Assert.That((await Within(parent.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), "SS-2 AC6: P ends");

            var next = Scenes.Remove(parent).AsUniTask();
            Assert.That(next.Status, Is.EqualTo(UniTaskStatus.Faulted), "AC15: the next Remove fails in the same frame");
            Assert.That(ReleaseFailedInner(await CaptureAsync(next)), Is.SameAs(releaseFailure), "AC15: with the same result");

            var again = Scenes.Add("C");
            Assert.That(again.Status, Is.EqualTo(SceneRequestStatus.Rejected), "E3: the quarantined name is rejected at once");
            Assert.That(again.Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed));
        });

        /// <summary>
        /// N5・AC7・§4.4: 根 P の OnLoaded が投げる（P は WaitLoadChildScene で Active でない）。回収の取消の掃除が NA の子 A・B の撤去を始め、
        /// A の PreUnload が投げても（revision 13: 例外はログし、hook は呼び直さない）、回収は A・B を外して P の掃除まで進む。
        /// 要求は元の例外、P は Failed、A と B は ParentRemoved（A への遅らせた Remove は効く前で、A は親に連れられて終わる）で終わり、
        /// 同じ名前の再発行は上限の frame の中で Ready になる。
        /// </summary>
        [UnityTest]
        public IEnumerator RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("A", "P", LoadType.NecessaryAlways), ("B", "P", LoadType.NecessaryAlways));
            var loadedFault = new InvalidOperationException("ss1 root OnLoaded fault");
            var childFault = new InvalidOperationException("ss1 child PreUnload fault once");
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var rootLoads = 0;
            var childPreUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P") && ++rootLoads == 1)
                {
                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        await loadedGate.Task;
                        throw loadedFault;
                    };
                }
                else if (IsScene(created, "A"))
                {
                    created.PreUnLoadAction = () => ++childPreUnloads == 1 ? UniTask.FromException(childFault) : UniTask.CompletedTask;
                }
            };
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of A .*ss1 child PreUnload fault once"));
            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(loadedFault.Message)));

            var request = Scenes.Add("P");
            await WaitAsync("P OnLoaded entered", () => loadedEntered);
            var root = Director.GetCurrentInstance("P")!;
            var a = Director.GetCurrentInstance("A")!;
            var b = Director.GetCurrentInstance("B")!;
            Assert.That(a.HasReachedReady && b.HasReachedReady, Is.True, "A and B are Ready before P's OnLoaded");
            var removal = Scenes.Remove("A");
            loadedGate.TrySetResult();

            Assert.That(NotReady(await CaptureAsync(request.AsUniTask()), "request to P").End.Failure, Is.SameAs(loadedFault), "the request fails with the original exception");
            Assert.That((await Within(root.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "P ends Failed");
            Assert.That((await Within(a.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "A ends with P");
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "the deferred Remove settles with the same end");
            Assert.That((await Within(b.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "B ends");
            Assert.That(childPreUnloads, Is.EqualTo(1), "A's PreUnload is called once and not called again (revision 13)");
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("A") || Director.ContainsScene("B"), Is.False, "nothing is left");

            var again = await Within(Scenes.Add("P"));
            Assert.That(again.HasReachedReady, Is.True, "the same name is issued again and reaches Ready");
        });

        /// <summary>
        /// N5・AC7・§4.4: 3 階層（P → M → A・B、全部 NecessaryAlways の群）。M の OnLoaded が投げ、取消の掃除が P から M へ再帰した先で
        /// A の PreUnload が投げる。回収は止まらず（revision 13）、A・B・M・P を外す。失敗した M と、M を必須とする P は Failed で終わる。
        /// </summary>
        [UnityTest]
        public IEnumerator NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("M", "P", LoadType.NecessaryAlways),
                ("A", "M", LoadType.NecessaryAlways),
                ("B", "M", LoadType.NecessaryAlways));
            var loadedFault = new InvalidOperationException("ss1 middle OnLoaded fault");
            var childFault = new InvalidOperationException("ss1 nested child PreUnload fault once");
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var middleLoads = 0;
            var childPreUnloads = 0;
            var bUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "M") && ++middleLoads == 1)
                {
                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        await loadedGate.Task;
                        throw loadedFault;
                    };
                }
                else if (IsScene(created, "A"))
                {
                    created.PreUnLoadAction = () => ++childPreUnloads == 1 ? UniTask.FromException(childFault) : UniTask.CompletedTask;
                }
            };
            Director.UnitySceneUnloadAction = id =>
            {
                if (id == "B")
                {
                    bUnloads++;
                }

                return UniTask.CompletedTask;
            };
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of A .*ss1 nested child PreUnload fault once"));
            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(loadedFault.Message)));

            var request = Scenes.Add("P");
            await WaitAsync("M OnLoaded entered", () => loadedEntered);
            var root = Director.GetCurrentInstance("P")!;
            var m = Director.GetCurrentInstance("M")!;
            var a = Director.GetCurrentInstance("A")!;
            var b = Director.GetCurrentInstance("B")!;
            Assert.That(a.HasReachedReady && b.HasReachedReady, Is.True, "A and B are Ready before M's OnLoaded");
            loadedGate.TrySetResult();

            Assert.That(NotReady(await CaptureAsync(request.AsUniTask()), "request to P").End.Failure, Is.SameAs(loadedFault), "the request fails with the original exception");
            Assert.That((await Within(root.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "P ends Failed");
            var middleEnd = await Within(m.WhenEnded);
            Assert.That(middleEnd.Reason, Is.EqualTo(SceneEndReason.Failed), "M ends with its own failure");
            Assert.That(middleEnd.Failure, Is.SameAs(loadedFault));
            Assert.That((await Within(a.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "A ends");
            Assert.That((await Within(b.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "B ends");
            Assert.That(childPreUnloads, Is.EqualTo(1), "A's PreUnload is called once and not called again (revision 13)");
            Assert.That(bUnloads, Is.EqualTo(1), "B's Unity scene is released once");
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("M") || Director.ContainsScene("A") || Director.ContainsScene("B"),
                Is.False, "nothing is left");

            var again = await Within(Scenes.Add("P"));
            Assert.That(again.HasReachedReady, Is.True, "the same name is issued again and reaches Ready");
        });

        /// <summary>
        /// N5・§4.4・T7: P → {X, M}、M → {A, B}（全部 NecessaryAlways の群）。M の OnLoaded が投げ、X と A の PreUnload がそれぞれ 1 回だけ投げる。
        /// 2 つの階層の hook の例外でも回収は止まらず（revision 13）、どの hook も 1 回だけ呼ばれて全員を外す。
        /// </summary>
        [UnityTest]
        public IEnumerator NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("X", "P", LoadType.NecessaryAlways),
                ("M", "P", LoadType.NecessaryAlways),
                ("A", "M", LoadType.NecessaryAlways),
                ("B", "M", LoadType.NecessaryAlways));
            var loadedFault = new InvalidOperationException("ss1 two-level OnLoaded fault");
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var middleLoads = 0;
            var xPreUnloads = 0;
            var aPreUnloads = 0;
            var bUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "M") && ++middleLoads == 1)
                {
                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        await loadedGate.Task;
                        throw loadedFault;
                    };
                }
                else if (IsScene(created, "X"))
                {
                    created.PreUnLoadAction = () => ++xPreUnloads == 1
                        ? UniTask.FromException(new InvalidOperationException("ss1 X PreUnload fault once"))
                        : UniTask.CompletedTask;
                }
                else if (IsScene(created, "A"))
                {
                    created.PreUnLoadAction = () => ++aPreUnloads == 1
                        ? UniTask.FromException(new InvalidOperationException("ss1 A PreUnload fault once"))
                        : UniTask.CompletedTask;
                }
            };
            Director.UnitySceneUnloadAction = id =>
            {
                if (id == "B")
                {
                    bUnloads++;
                }

                return UniTask.CompletedTask;
            };
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of X .*ss1 X PreUnload fault once"));
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of A .*ss1 A PreUnload fault once"));
            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(loadedFault.Message)));

            var request = Scenes.Add("P");
            await WaitAsync("M OnLoaded entered", () => loadedEntered);
            var instances = new[] { "P", "X", "M", "A", "B" }.Select(id => Director.GetCurrentInstance(id)!).ToArray();
            Assert.That(instances[1].HasReachedReady && instances[3].HasReachedReady && instances[4].HasReachedReady, Is.True,
                "X, A and B are Ready before M's OnLoaded");
            loadedGate.TrySetResult();

            Assert.That(NotReady(await CaptureAsync(request.AsUniTask()), "request to P").End.Failure, Is.SameAs(loadedFault), "the request fails with the original exception");
            Assert.That((await Within(instances[0].WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "P ends Failed");
            for (var i = 1; i < instances.Length; i++)
            {
                Assert.That((await Within(instances[i].WhenEnded)).Reason,
                    Is.EqualTo(i == 2 ? SceneEndReason.Failed : SceneEndReason.ParentRemoved), "M ends with its own failure and every other child follows");
            }

            Assert.That(xPreUnloads, Is.EqualTo(1), "X's PreUnload is called once (revision 13)");
            Assert.That(aPreUnloads, Is.EqualTo(1), "A's PreUnload is called once (revision 13)");
            Assert.That(bUnloads, Is.EqualTo(1), "B's Unity scene is released once");
            Assert.That(new[] { "P", "X", "M", "A", "B" }.Any(Director.ContainsScene), Is.False, "nothing is left");

            var again = await Within(Scenes.Add("P"));
            Assert.That(again.HasReachedReady, Is.True, "the same name is issued again and reaches Ready");
        });

        /// <summary>
        /// N3・N5・§4.4: 根 P の OnLoaded が投げた時、Unity ロード中の IncrementalAlways の子 I は、ロードの決着を待ってから回収する。
        /// ロードの gate を開く前は I は終わらず実体の解放も呼ばれず、開いた後に解放 1 回・ParentRemoved・残留なし（解放はロードの完了の後）。
        /// </summary>
        [UnityTest]
        public IEnumerator RootLoadedFault_LoadingIncrementalChild_ReclaimedAfterItsLoad()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var loadedFault = new InvalidOperationException("ss1 root OnLoaded fault with loading IA child");
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var childGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["I"] = childGate;
            var childGateOpened = false;
            var childUnloads = 0;
            var childUnloadedBeforeLoad = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        await loadedGate.Task;
                        throw loadedFault;
                    };
                }
            };
            Director.UnitySceneUnloadAction = id =>
            {
                if (id == "I")
                {
                    childUnloads++;
                    childUnloadedBeforeLoad |= !childGateOpened;
                }

                return UniTask.CompletedTask;
            };

            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(loadedFault.Message)));

            var request = Scenes.Add("P");
            await WaitAsync("P OnLoaded entered and I loading", () => loadedEntered && StateIs("I", SceneState.Loading));
            var child = Director.GetCurrentInstance("I")!;
            loadedGate.TrySetResult();

            await HoldAsync("I is not reclaimed while its Unity load is in flight",
                () => child.WhenEnded.Status == UniTaskStatus.Pending && childUnloads == 0);
            childGateOpened = true;
            childGate.TrySetResult();

            Assert.That(NotReady(await CaptureAsync(request.AsUniTask()), "request to P").End.Failure, Is.SameAs(loadedFault), "the request fails with the original exception");
            Assert.That((await Within(child.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "I ends ParentRemoved");
            Assert.That(childUnloads, Is.EqualTo(1), "I's Unity scene is released once");
            Assert.That(childUnloadedBeforeLoad, Is.False, "I's release comes after its load completed");
            await WaitAsync("nothing left", () => !Director.ContainsScene("P") && !Director.ContainsScene("I"));
        });

        /// <summary>
        /// revision 13（設計レビューの境界 2）: 根 P の OnLoaded が投げた時、ロード中の IncrementalAlways の子 I は、今の段の戻りの後で外れる。
        /// I が OnInitialize を済ませていれば、OnLoaded の途中でも OnPreUnLoaded が 1 回だけ呼ばれ、それが投げても片付けは進む。
        /// 実体のロードの途中（Game の hook がまだ始まっていない）なら OnPreUnLoaded は呼ばれない。どちらも、実体の解放 1 回・ParentRemoved まで進み、
        /// 要求は元の例外を持つ。
        /// </summary>
        [UnityTest]
        public IEnumerator RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce([Values(false, true)] bool hooksStarted)
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var loadedFault = new InvalidOperationException("ss1 root OnLoaded fault before IA child PreUnload fault");
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var childGate = new UniTaskCompletionSource();
            var childLoadedEntered = false;
            if (!hooksStarted)
            {
                Director.SceneLoadGates["I"] = childGate;
            }

            var childPreUnloads = 0;
            var childUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        await loadedGate.Task;
                        throw loadedFault;
                    };
                }
                else if (IsScene(created, "I"))
                {
                    if (hooksStarted)
                    {
                        created.LoadedAction = _ =>
                        {
                            childLoadedEntered = true;
                            return childGate.Task;
                        };
                    }

                    created.PreUnLoadAction = () =>
                    {
                        childPreUnloads++;
                        return UniTask.FromException(new InvalidOperationException("ss1 IA child PreUnload always fails"));
                    };
                }
            };
            Director.UnitySceneUnloadAction = id =>
            {
                if (id == "I")
                {
                    childUnloads++;
                }

                return UniTask.CompletedTask;
            };
            if (hooksStarted)
            {
                LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of I .*ss1 IA child PreUnload always fails"));
            }

            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(loadedFault.Message)));

            var request = Scenes.Add("P");
            await WaitAsync("P OnLoaded entered and I loading", () => loadedEntered && (hooksStarted ? childLoadedEntered : StateIs("I", SceneState.Loading)));
            var child = Director.GetCurrentInstance("I")!;
            loadedGate.TrySetResult();
            childGate.TrySetResult();

            Assert.That(NotReady(await CaptureAsync(request.AsUniTask()), "request to P").End.Failure, Is.SameAs(loadedFault), "the request fails with the original exception");
            Assert.That((await Within(child.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "I ends ParentRemoved");
            Assert.That(childPreUnloads, Is.EqualTo(hooksStarted ? 1 : 0), "I's PreUnload is called once if its hooks had started");
            Assert.That(childUnloads, Is.EqualTo(1), "I's Unity scene is released once");
            await WaitAsync("nothing left", () => !Director.ContainsScene("P") && !Director.ContainsScene("I"));
        });

        /// <summary>
        /// N3・N5・§4.4・I4: 根 P の OnStabled が投げる（P は Active）。P の撤去は NA の子 A と IncrementalAlways の子 B を所有して PreUnload を始め、
        /// A の PreUnload が投げても撤去は止まらず（revision 13）、別の群の B も同じ撤去で終わる（実体の解放は 1 回）。
        /// </summary>
        [UnityTest]
        public IEnumerator RootStabledFault_IncrementalSiblingOfFaultedChild_IsReclaimed()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("A", "P", LoadType.NecessaryAlways), ("B", "P", LoadType.IncrementalAlways));
            var stabledFault = new InvalidOperationException("ss1 root OnStabled fault");
            var childFault = new InvalidOperationException("ss1 NA child PreUnload fault once");
            var stabledGate = new UniTaskCompletionSource();
            var stabledEntered = false;
            var childPreUnloads = 0;
            var incrementalUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.StabledAction = async () =>
                    {
                        stabledEntered = true;
                        await stabledGate.Task;
                        throw stabledFault;
                    };
                }
                else if (IsScene(created, "A"))
                {
                    created.PreUnLoadAction = () => ++childPreUnloads == 1 ? UniTask.FromException(childFault) : UniTask.CompletedTask;
                }
            };
            Director.UnitySceneUnloadAction = id =>
            {
                if (id == "B")
                {
                    incrementalUnloads++;
                }

                return UniTask.CompletedTask;
            };
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of A .*ss1 NA child PreUnload fault once"));
            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(stabledFault.Message)));

            var request = Scenes.Add("P");
            await WaitAsync("P OnStabled entered and B Ready", () => stabledEntered && Scenes.Find("B")?.HasReachedReady == true);
            var b = Scenes.Find("B")!;
            stabledGate.TrySetResult();

            Assert.That(NotReady(await CaptureAsync(request.AsUniTask()), "request to P").End.Failure, Is.SameAs(stabledFault), "the request fails with the original exception");
            var bEnd = await Within(b.WhenEnded);
            Assert.That(bEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "B ends ParentRemoved");
            Assert.That(incrementalUnloads, Is.EqualTo(1), "B's Unity scene is released once");
            await WaitAsync("nothing left", () => !Director.ContainsScene("P") && !Director.ContainsScene("A") && !Director.ContainsScene("B"));
            Assert.That(childPreUnloads, Is.EqualTo(1), "A's PreUnload is called once and not called again (revision 13)");
        });

        /// <summary>
        /// revision 13: P → {A: NecessaryAlways, I: IncrementalAlways}、I → {G: IncrementalAlways}。A の PreLoad が投げ、
        /// G の AfterUnload も投げる。回収が取り消す I の群の先にある G の群の取消にも回収の印が届き、G の AfterUnload は 1 回だけ呼ばれて
        /// ログされ、G は ParentRemoved で終わる。要求は A の例外を持って決着し、同じ名前を出し直せる。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChildPreLoadFault_CanceledGrandchildGroupAfterUnloadFails_Reclaimed()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("A", "P", LoadType.NecessaryAlways),
                ("I", "P", LoadType.IncrementalAlways),
                ("G", "I", LoadType.IncrementalAlways));
            var preLoadFault = new InvalidOperationException("ss1 NA child PreLoad fault with a canceled grandchild group");
            var preLoadGate = new UniTaskCompletionSource();
            var preLoadEntered = false;
            var childPreLoads = 0;
            var grandchildAfterUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "A"))
                {
                    created.PreLoadAction = async _ =>
                    {
                        if (++childPreLoads == 1)
                        {
                            preLoadEntered = true;
                            await preLoadGate.Task;
                            throw preLoadFault;
                        }
                    };
                }
                else if (IsScene(created, "G"))
                {
                    // 最初の個体の AfterUnload は投げる。呼び直されれば回数で分かる。
                    created.AfterUnLoadAction = () => ++grandchildAfterUnloads == 1
                        ? UniTask.FromException(new InvalidOperationException("ss1 grandchild AfterUnload fails"))
                        : UniTask.CompletedTask;
                }
            };
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnAfterUnLoadedImpl of G .*ss1 grandchild AfterUnload fails"));
            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(preLoadFault.Message)));

            var request = Scenes.Add("P");
            await WaitAsync("A PreLoad entered and G registered", () => preLoadEntered && Director.GetCurrentInstance("G") != null);
            var grandchild = Director.GetCurrentInstance("G")!;
            preLoadGate.TrySetResult();

            Assert.That(NotReady(await CaptureAsync(request.AsUniTask()), "request to P").End.Failure, Is.SameAs(preLoadFault), "the request fails with A's exception");
            Assert.That((await Within(grandchild.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "G ends ParentRemoved");
            Assert.That(grandchildAfterUnloads, Is.EqualTo(1), "G's AfterUnload is called once and not called again");
            await WaitAsync("nothing left", () => !Director.ContainsScene("P") && !Director.ContainsScene("A")
                && !Director.ContainsScene("I") && !Director.ContainsScene("G"));

            var again = await Within(Scenes.Add("P"));
            Assert.That(again.HasReachedReady, Is.True, "the same name is issued again and reaches Ready");
        });

        /// <summary>
        /// revision 13: 利用者の通常の Remove が先に持つ IncrementalAlways の子 I の撤去は、途中で親 P の
        /// 生成が失敗しても、回収の規則に切り替わらない。P の OnLoaded を止めている間に Ready の I を Remove し、I の PreUnload を止める。
        /// AfterUnload は毎回投げる。P を失敗させた場合と成功させた場合で、Remove の結果・hook の回数・I の終わり・回収のログが同じ。
        /// </summary>
        [UnityTest]
        public IEnumerator UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("I", "P", LoadType.IncrementalAlways),
                ("Q", null, LoadType.OnDemand),
                ("J", "Q", LoadType.IncrementalAlways));

            // 通常の Remove の AfterUnload の例外の記録は、P の失敗の有無で比べる対象なので、件数は下で数える。
            LogAssert.ignoreFailingMessages = true;
            var succeeded = await RunUserRemoveOfIncrementalChild("Q", "J", failParent: false);
            var failed = await RunUserRemoveOfIncrementalChild("P", "I", failParent: true);

            Assert.That(failed.Outcome, Is.EqualTo(succeeded.Outcome), "the Remove settles the same way whether or not the parent failed");
            Assert.That(failed.PreUnloads, Is.EqualTo(succeeded.PreUnloads), "PreUnload call count is the same");
            Assert.That(failed.AfterUnloads, Is.EqualTo(succeeded.AfterUnloads), "AfterUnload call count is the same");
            Assert.That(failed.Ended, Is.EqualTo(succeeded.Ended), "the child's end is the same");
            // 回収と通常の撤去は同じ「Cleanup failure」の記録を使う。子の AfterUnload の例外の記録が、P の失敗の有無で同じ 1 回
            // （回収の規則に切り替わって記録が増える・消える誤りを拒む）。
            Assert.That(succeeded.CleanupLogs, Is.EqualTo(1), "the AfterUnload exception is logged once by the normal Remove");
            Assert.That(failed.CleanupLogs, Is.EqualTo(succeeded.CleanupLogs), "the user's Remove is not taken over by the failed-load recovery rule");
            Assert.That(succeeded.Outcome, Is.EqualTo("succeeded"), "SS-2 AC5: the normal Remove logs the AfterUnload exception and returns normally");
        });

        private async UniTask<(string Outcome, int PreUnloads, int AfterUnloads, UniTaskStatus Ended, int CleanupLogs)>
            RunUserRemoveOfIncrementalChild(string parentId, string childId, bool failParent)
        {
            var parentFault = new InvalidOperationException("ss1 parent OnLoaded fault during the user's Remove of " + childId);
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var preUnloadGate = new UniTaskCompletionSource();
            var preUnloads = 0;
            var afterUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, parentId))
                {
                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        await loadedGate.Task;
                        if (failParent)
                        {
                            throw parentFault;
                        }
                    };
                }
                else if (IsScene(created, childId))
                {
                    created.PreUnLoadAction = () =>
                    {
                        preUnloads++;
                        return preUnloadGate.Task;
                    };
                    created.AfterUnLoadAction = () =>
                    {
                        afterUnloads++;
                        return UniTask.FromException(new InvalidOperationException("ss1 user-removed IA child AfterUnload always fails"));
                    };
                }
            };

            var cleanupLogs = 0;
            void CountCleanupLog(string message, string stackTrace, LogType type)
            {
                if (message.Contains("Cleanup failure") && message.Contains(" of " + childId + " (instance"))
                {
                    cleanupLogs++;
                }
            }

            Application.logMessageReceived += CountCleanupLog;
            try
            {
                var request = Scenes.Add(parentId);
                await WaitAsync(childId + " Ready while " + parentId + " OnLoaded is held",
                    () => loadedEntered && Scenes.Find(childId)?.HasReachedReady == true);
                var child = Scenes.Find(childId)!;
                var removal = Scenes.Remove(child).AsUniTask();
                await WaitAsync(childId + " PreUnloading", () => StateIs(childId, SceneState.PreUnloading));

                loadedGate.TrySetResult();
                if (failParent)
                {
                    // 失敗した親は、先に外し始めた子の終わりを待つ。
                    await HoldAsync(parentId + " waits for " + childId, () => request.Status == SceneRequestStatus.Pending && Director.ContainsScene(parentId));
                    preUnloadGate.TrySetResult();
                    var result = await CaptureAsync(request.AsUniTask());
                    Assert.That(NotReady(result, "request to " + parentId).End.Failure, Is.SameAs(parentFault), "the request fails with the parent's exception");
                    await WaitAsync(parentId + " reclaimed", () => !Director.ContainsScene(parentId));
                }
                else
                {
                    Assert.That(await CaptureAsync(request.AsUniTask()), Is.Null, "the request reaches Ready");
                    preUnloadGate.TrySetResult();
                }

                var removeResult = await CaptureAsync(removal);
                var outcome = removeResult == null
                    ? "succeeded"
                    : removeResult.GetType().Name
                        + (removeResult.Message.Contains("AfterUnload always fails") ? " (the AfterUnload exception)" : " (other: " + removeResult.Message + ")");
                return (outcome, preUnloads, afterUnloads, child.WhenEnded.Status, cleanupLogs);
            }
            finally
            {
                Application.logMessageReceived -= CountCleanupLog;
            }
        }

        // ─── 名前で求めた子の失敗・止まった撤去と掃除・hook 自身の取消の例外 ───

        /// <summary>
        /// T7・N5・S4・N6: 親 P の NecessaryAlways の子 N へ名前で直接 Add し、N 自身の OnLoaded が投げる。要求は ParentRemoved でなく
        /// Failed（元の例外）で決着し、その失敗は 1 回ログされる。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChildDirectAdd_OwnLoadedFault_RequestFailsWithOriginal()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("ss1 directly requested NA child OnLoaded fault");
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N"))
                {
                    created.LoadedAction = _ => UniTask.FromException(fault);
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss1 directly requested NA child OnLoaded fault"));

            var request = Scenes.Add("N");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to N");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed), "T7: N's own failure is Failed, not ParentRemoved");
            Assert.That(failure.End.Failure, Is.SameAs(fault), "T7: Failure is the original exception");
            await WaitAsync("reclaimed", () => !Director.ContainsScene("P") && !Director.ContainsScene("N"));
        });

        /// <summary>
        /// T17・S1・SS-2 AC5: Ready の P を Remove し、その間に同じ名前の Add を出す。子 C の PreUnload が投げても撤去は止まらず
        /// （例外は 1 回ログ）、Remove は正常に戻り、撤去の間に受けた Add は P の終わりの後に次の世代で Ready になる。
        /// </summary>
        [UnityTest]
        public IEnumerator RemoveChildHookFault_AddDuringRemoval_NextGenerationReady()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.NecessaryAlways));
            var hookFault = new InvalidOperationException("ss1 child PreUnload fault during Remove(P)");
            var preUnloadGate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "C"))
                {
                    created.PreUnLoadAction = async () =>
                    {
                        await preUnloadGate.Task;
                        throw hookFault;
                    };
                }
            };

            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of C .*ss1 child PreUnload fault during Remove\\(P\\)"));
            var parent = await Within(Scenes.Add("P"));
            var removal = Scenes.Remove(parent);
            await WaitAsync("C PreUnloading", () => StateIs("C", SceneState.PreUnloading));
            var during = Scenes.Add("P");
            preUnloadGate.TrySetResult();

            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed), "SS-2 AC5: the Remove returns normally");
            Assert.That((await Within(parent.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), "P ends");
            var next = await Within(during);
            Assert.That(next, Is.Not.SameAs(parent), "S1: the Add accepted during the removal is served by the next generation");
            Assert.That(next.HasReachedReady, Is.True);
            Assert.That(Scenes.Find("P"), Is.SameAs(next));
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// T23・SS-2 AC6 (d): 根 P の OnStabled が投げ、回収の中で Active な子 C の実体の解放が投げる。C は ReleaseFailed で終わって隔離され、
        /// 回収は終端した C の解放をやり直さない（unload 1 回、Removed:C 0）。P は Failed で終わり、service は公開し直されない。
        /// </summary>
        [UnityTest]
        public IEnumerator RootStabledFault_ChildReleaseFails_ChildQuarantinedNotRetried()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.NecessaryAlways));
            var stabledFault = new InvalidOperationException("ss1 root OnStabled fault before child release fault");
            var releaseFailure = new InvalidOperationException("ss1 child release fault in reclaim");
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.StabledAction = () => UniTask.FromException(stabledFault);
                }
            };
            var cUnloads = 0;
            Director.UnitySceneUnloadAction = id =>
            {
                if (id != "C")
                {
                    return UniTask.CompletedTask;
                }

                cUnloads++;
                return UniTask.FromException(releaseFailure);
            };
            LogAssert.ignoreFailingMessages = true;

            var request = Scenes.Add("P");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to P");
            var parent = request.Instance!;
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(failure.End.Failure, Is.SameAs(stabledFault), "T7: Failure is the original exception");
            Assert.That(parent.IsClosing, Is.True, "§4.2: the failed P is not reopened");
            Assert.That(parent.TryGetService<TestDoubles.TestSceneBase>(out _), Is.False, "the failed P's service is not published again");
            Assert.That((await Within(parent.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "SS-2: P ends Failed");

            await HoldAsync("SS-2 AC6(d): the reclaim does not retry C", () => cUnloads == 1 && CountEvents("Removed:C") == 0);
            var next = Scenes.Add("C");
            Assert.That(next.Status, Is.EqualTo(SceneRequestStatus.Rejected), "E3: C's name is rejected at once");
            Assert.That(next.Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed));
        });

        /// <summary>
        /// N6・S3・T8: PreLoad の間に Remove して必須の子ごと取り消し、取消の掃除で AfterUnload の hook が投げる（生成の失敗の回収の外）。
        /// 合流した 2 つの要求と Remove は待ち続けずに決着し、片付けの例外を解放の失敗として運ばない。同じ名前は隔離されない。
        /// </summary>
        [UnityTest]
        public IEnumerator WindowRemove_CleanupAfterUnloadFault_RequestsAndRemoveSettle()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("X", null, LoadType.OnDemand));
            var hookFault = new InvalidOperationException("ss1 canceled cleanup AfterUnload fault");
            var preLoadGate = new UniTaskCompletionSource();
            var preLoadEntered = false;
            Factory.OnCreated = created =>
            {
                created.PreLoadAction = async _ =>
                {
                    preLoadEntered = true;
                    await preLoadGate.Task;
                };
                created.AfterUnLoadAction = () => UniTask.FromException(hookFault);
            };
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnAfterUnLoadedImpl of X .*ss1 canceled cleanup AfterUnload fault"));

            var request = Scenes.Add("X");
            var joined = Scenes.Add("X");
            await WaitAsync("X PreLoad entered", () => preLoadEntered);
            var removal = Scenes.Remove(request.Instance!);
            preLoadGate.TrySetResult();

            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.Null, "SS-2 AC5: the Remove returns normally");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to X");
            Assert.That(failure.CleanupFailure, Is.Null, "SS-2 AC5: a cleanup exception is not a release failure");
            var joinedFailure = NotReady(await CaptureAsync(joined.AsUniTask()), "joined request to X");
            Assert.That(joinedFailure.End.Failure, Is.Null, "the joined request does not carry the cleanup exception");
            Assert.That(joinedFailure.CleanupFailure, Is.Null);
            Assert.That(Scenes.Add("X").Status, Is.Not.EqualTo(SceneRequestStatus.Rejected), "SS-2 AC5: the same name is not quarantined");
        });

        /// <summary>
        /// T7・N5・S1: 親の無い R の OnPreLoaded が、頼まれていない OperationCanceledException を投げる。
        /// 取消の token は立っていないので取消として扱わず、要求は Failed（その例外）で決着し、1 回ログされる。
        /// </summary>
        [UnityTest]
        public IEnumerator RootPreLoadOwnCancellationException_FailsNotParentRemoved()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("R", null, LoadType.OnDemand));
            Factory.OnCreated = created =>
            {
                created.PreLoadAction = async _ =>
                {
                    await UniTask.Yield();
                    throw new OperationCanceledException("ss1 hook's own timeout");
                };
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss1 hook's own timeout"));

            var request = Scenes.Add("R");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to R");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed), "T7: not ParentRemoved");
            Assert.That(failure.End.Failure, Is.InstanceOf<OperationCanceledException>(), "T7: Failure is the hook's exception");
            Assert.That(failure.End.Failure!.Message, Does.Contain("ss1 hook's own timeout"));
            await WaitAsync("R reclaimed", () => !Director.ContainsScene("R"));
        });

        /// <summary>
        /// 祖先 P を作った要求 D を取り下げた後、P の hook が、頼まれていない取消の例外を自分で投げる。P を求めている要求は、その例外で
        /// 決着し、P は残らず、同じ名前をまた出せる。
        /// </summary>
        [UnityTest]
        public IEnumerator AncestorOwnCancellation_AfterItsCreatorWithdrew_FailsTheRemainingRequest()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            var fault = new OperationCanceledException("the ancestor's own timeout");
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "P")
                {
                    created.PreLoadAction = async _ =>
                    {
                        await gate.Task;
                        throw fault;
                    };
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
            using var withdraw = new CancellationTokenSource();
            var creator = Scenes.Add("D", withdraw.Token);
            await WaitAsync("P preloads", () => StateIs("P", SceneState.PreLoading));
            var remaining = Scenes.Add("P");
            withdraw.Cancel();
            Assert.That((await creator.Outcome).Status, Is.EqualTo(SceneRequestStatus.Withdrawn));
            Assert.That(remaining.Status, Is.EqualTo(SceneRequestStatus.Pending));
            gate.TrySetResult();

            var failure = await NotReadyAsync(remaining);
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(failure.End.Failure, Is.SameAs(fault), "the exception the hook threw");
            await Within(remaining.Instance!.WhenEnded);
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("D"), Is.False);
            Factory.OnCreated = null;
            Assert.That((await Within(Scenes.Add("P"))).IsAvailable, Is.True, "the same name works again");
        });

        // ─── 合流した子・名前で求めた NecessaryAlways の子・取消の掃除の途中の停止 ───

        /// <summary>
        /// S1・T11・T13: OnDemand の子 D の Add が、PreLoad の間の親 P の手順へ合流する（P はまだ Active でない）。P を Remove すると、D の
        /// 手順が受ける取消の例外は親の撤去による物で、D の要求は Failed でなく ParentRemoved（Failure なし）で決着し、例外はログされない。
        /// </summary>
        [UnityTest]
        public IEnumerator JoinedChild_ParentRemovedDuringPreLoad_EndsParentRemoved()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var parentEntered = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.PreLoadAction = async ct =>
                    {
                        parentEntered = true;
                        await UniTask.WaitUntilCanceled(ct);
                        ct.ThrowIfCancellationRequested();
                    };
                }
            };

            var parentRequest = Scenes.Add("P");
            await WaitAsync("P PreLoad entered", () => parentEntered);
            var child = Scenes.Add("D");
            await UniTask.Yield(PlayerLoopTiming.Update);
            await UniTask.Yield(PlayerLoopTiming.Update);
            var removal = Scenes.Remove(parentRequest.Instance!);

            var failure = NotReady(await CaptureAsync(child.AsUniTask()), "joined child D");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "S1: a plain removal of the parent is not a failure of D");
            Assert.That(failure.End.Failure, Is.Null, "S1: no Failure");
            await CaptureAsync(removal.AsUniTask());
            await WaitAsync("nothing left", () => !Director.ContainsScene("P") && !Director.ContainsScene("D"));
        });

        /// <summary>
        /// T7・N5・N6: P を先に Add し、P の Unity ロードの間に NecessaryAlways の子 N を名前で 2 回 Add する。N 自身の OnLoaded が投げると、
        /// 段が P の手順の物でも、N への 2 つの要求は Failed（元の例外）で決着する。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChildRequestedAfterParent_OwnLoadedFault_RequestsFailWithOriginal()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("ss1 NA child OnLoaded fault in the parent's flow");
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N"))
                {
                    created.LoadedAction = _ => UniTask.FromException(fault);
                }
            };

            // SS-2 AC12 (b): P と N の要求は同じ例外を報告するが、ログは例外ごとに 1 回。
            LogAssert.Expect(LogType.Exception, new Regex("ss1 NA child OnLoaded fault in the parent's flow"));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = loadGate;
            var parentRequest = Scenes.Add("P");
            await WaitAsync("N PreLoaded", () => StateIs("N", SceneState.PreLoaded));
            var request = Scenes.Add("N");
            var joined = Scenes.Add("N");
            loadGate.TrySetResult();

            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to N");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed), "T7: N's own failure is Failed, whichever flow ran the step");
            Assert.That(failure.End.Failure, Is.SameAs(fault), "T7: Failure is the original exception");
            Assert.That(NotReady(await CaptureAsync(joined.AsUniTask()), "joined request to N").End.Failure, Is.SameAs(fault), "the joined request gets the same exception");
            var parentFailure = NotReady(await CaptureAsync(parentRequest.AsUniTask()), "request to P");
            Assert.That(parentFailure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            await WaitAsync("reclaimed", () => !Director.ContainsScene("P") && !Director.ContainsScene("N"));
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// N6・T7: P の NecessaryAlways の子 N1 だけを求め、兄弟 N2 の PreLoad が投げる（P への要求は無い）。N1 は ParentRemoved
        /// （Failure なし）で決着し、元の例外は 1 回ログされる。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChildRequestedAlone_SiblingPreLoadFault_LoggedOnce()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("N1", "P", LoadType.NecessaryAlways),
                ("N2", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("ss1 NA sibling PreLoad fault with no request to the parent");
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N2"))
                {
                    created.PreLoadAction = _ => UniTask.FromException(fault);
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss1 NA sibling PreLoad fault with no request to the parent"));

            var request = Scenes.Add("N1");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to N1");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "N1 ends with its parent");
            Assert.That(failure.End.Failure, Is.Null);
            await WaitAsync("reclaimed", () => !Director.ContainsScene("P") && !Director.ContainsScene("N1") && !Director.ContainsScene("N2"));
        });

        /// <summary>
        /// N6・S3・T8・E3: P → {N, S: NecessaryAlways}。S の PreLoad の間に P を Remove して群を取り消し、取消の掃除で N の AfterUnload が投げる。
        /// 群の根でない N への 2 つの要求と Remove は待ち続けずに決着し、兄弟 S の名前への Add も待ち続けない。
        /// </summary>
        [UnityTest]
        public IEnumerator WindowRemove_ChildCleanupAfterUnloadFault_MemberRequestsSettle()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("N", "P", LoadType.NecessaryAlways),
                ("S", "P", LoadType.NecessaryAlways));
            var hookFault = new InvalidOperationException("ss1 member AfterUnload fault in canceled cleanup");
            var siblingGate = new UniTaskCompletionSource();
            var siblingEntered = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N"))
                {
                    created.AfterUnLoadAction = () => UniTask.FromException(hookFault);
                }
                else if (IsScene(created, "S"))
                {
                    created.PreLoadAction = async _ =>
                    {
                        siblingEntered = true;
                        await siblingGate.Task;
                    };
                }
            };
            LogAssert.ignoreFailingMessages = true;

            var request = Scenes.Add("N");
            var joined = Scenes.Add("N");
            await WaitAsync("S PreLoad entered", () => siblingEntered);
            var removal = Scenes.Remove(Scenes.Find("P")!);
            siblingGate.TrySetResult();

            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.Null, "SS-2 AC5: the Remove returns normally");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to N");
            Assert.That(failure.CleanupFailure, Is.Null, "SS-2 AC5: a cleanup exception is not a release failure");
            var joinedFailure = NotReady(await CaptureAsync(joined.AsUniTask()), "joined request to N");
            Assert.That(joinedFailure.End.Failure, Is.Null, "the joined request does not carry the cleanup exception");
            Assert.That(joinedFailure.CleanupFailure, Is.Null);
            // E3: 兄弟の名前への Add は待ち続けない（上限の frame の中で決着する。SS-2 では掃除が止まらないので次の世代で Ready になりうる）。
            var sibling = Scenes.Add("S");
            await CaptureAsync(sibling.AsUniTask());
        });

        /// <summary>
        /// AC15・SS-2 AC6: Ready の P を Remove し、子 C の解放だけが投げる（親の撤去が始めた子の解放の失敗）。P は終わり、Remove(P) は
        /// SceneReleaseFailedException（InnerException がその例外）で決着する。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentRemoveChildReleaseFailure_RemoveFails()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.NecessaryAlways));
            var parent = await Within(Scenes.Add("P"));
            var releaseFailure = new InvalidOperationException("ss1 child release fault");
            Director.UnitySceneUnloadAction = id => id == "C" ? UniTask.FromException(releaseFailure) : UniTask.CompletedTask;
            LogAssert.Expect(LogType.Exception, new Regex("ss1 child release fault"));

            var removal = Scenes.Remove(parent);
            Assert.That(ReleaseFailedInner(await CaptureAsync(removal.AsUniTask())), Is.SameAs(releaseFailure), "AC15: Remove(P) fails with the child's release exception");
            Assert.That((await Within(parent.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), "SS-2 AC6: P ends");
            Assert.That(CountEvents("Removed:P"), Is.EqualTo(1));
            Assert.That(CountEvents("Removed:C"), Is.EqualTo(0));
        });

        /// <summary>
        /// AC15: 名前で出した Remove が撤去を始めた後に、個体を指した Remove が合流し、撤去が解放で失敗する。どちらも同じ例外で決着する。
        /// </summary>
        [UnityTest]
        public IEnumerator RemoveReleaseFailure_JoinedRemoveFails()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var preUnloadGate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.PreUnLoadAction = () => preUnloadGate.Task;
            var instance = await Within(Scenes.Add("Solo"));
            var releaseFailure = new InvalidOperationException("ss1 removal release fault");
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(releaseFailure);
            LogAssert.Expect(LogType.Exception, new Regex("ss1 removal release fault"));

            var first = Scenes.Remove("Solo");
            await WaitAsync("AC15 removal started", () => StateIs("Solo", SceneState.PreUnloading));
            var joined = Scenes.Remove(instance);
            preUnloadGate.TrySetResult();

            Assert.That(ReleaseFailedInner(await CaptureAsync(first.AsUniTask())), Is.SameAs(releaseFailure), "the first Remove fails");
            Assert.That(ReleaseFailedInner(await CaptureAsync(joined.AsUniTask())), Is.SameAs(releaseFailure), "AC15: the joined Remove fails with the same exception");
            Assert.That((await Within(instance.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed));
        });

        /// <summary>
        /// OnStabled が投げた個体の回収で、自分の実体の解放も投げる。要求は CleanupFailure（解放の例外）付きで決着し、
        /// 名前は隔離されて次の Add は Rejected(ReleaseFailed) になる。
        /// </summary>
        [UnityTest]
        public IEnumerator StabledFault_OwnReleaseFails_NextAddRejected()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var stabledFault = new InvalidOperationException("solo OnStabled fault before its own release fault");
            var releaseFailure = new InvalidOperationException("solo release fault in reclaim");
            Factory.OnCreated = created => created.StabledAction = () => UniTask.FromException(stabledFault);
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(releaseFailure);
            LogAssert.ignoreFailingMessages = true;

            var request = Scenes.Add("Solo");
            var failure = NotReady(await CaptureAsync(request.AsUniTask()), "request to Solo");
            Assert.That(failure.CleanupFailure, Is.SameAs(releaseFailure), "the release exception is reported");
            Assert.That(Director.ContainsScene("Solo"), Is.True, "the quarantined pair stays");

            var next = Scenes.Add("Solo");
            Assert.That(next.Status, Is.EqualTo(SceneRequestStatus.Rejected));
            Assert.That(next.Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed));
        });

        /// <summary>
        /// 撤去の途中に受けた次の世代は、前の世代が解放の失敗で終わると作られずに終わる。その WhenEnded.Failure は前の世代の
        /// 解放の例外の object で、要求は CleanupFailure で同じ object を受ける。
        /// </summary>
        [UnityTest]
        public IEnumerator PreviousReleaseFailure_NextGenerationEndsWithSameException()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var releaseFailure = new InvalidOperationException("previous generation release fault");
            var unloadGate = new UniTaskCompletionSource();
            var first = await Within(Scenes.Add("Solo"));
            Director.UnitySceneUnloadAction = async _ =>
            {
                await unloadGate.Task;
                throw releaseFailure;
            };
            LogAssert.ignoreFailingMessages = true;

            var removal = Scenes.Remove(first);
            var next = Scenes.Add("Solo");
            var generation = next.Instance!;
            Assert.That(generation, Is.Not.SameAs(first), "the next generation is admitted during the removal");
            unloadGate.TrySetResult();

            Assert.That(ReleaseFailedInner(await CaptureAsync(removal.AsUniTask())), Is.SameAs(releaseFailure));
            var end = await Within(generation.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(end.Failure, Is.SameAs(releaseFailure), "the next generation ends with the same exception");
            Assert.That(NotReady(await CaptureAsync(next.AsUniTask()), "next request").CleanupFailure, Is.SameAs(releaseFailure));
        });
    }
}
