#nullable enable

using System;
using System.Collections;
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

        private static SceneNotReadyException NotReady(Exception? captured, string scene)
        {
            Assert.That(captured, Is.InstanceOf<SceneNotReadyException>(), scene);
            return (SceneNotReadyException)captured!;
        }

        // ─── AC7 ───

        /// <summary>AC7-a: OnStabled が投げる個体。新旧の全部の要求が同じ例外を受け、個体は Failed で回収され、旧い Ended は Removed。</summary>
        [UnityTest]
        public IEnumerator StabledFault_AllRequestsFail_InstanceReclaimed()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 stabled fault");
            Factory.OnCreated = created => created.StabledAction = () => UniTask.FromException(fault);
            LogAssert.Expect(LogType.Exception, new Regex("ss1 stabled fault"));

            // 3 つの要求が同じ個体に合流するよう、Unity ロードの gate で止めてから出す（偽物のロードは同期に進みうる）。
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var first = Scenes.Add("Solo");
            var second = Scenes.Add("Solo");
            var legacy = Director.AddScene("Solo", null, CancellationToken.None);
            Assert.That(second.Instance, Is.SameAs(first.Instance), "AC7: one instance");
            loadGate.TrySetResult();

            var firstFailure = NotReady(await CaptureAsync(first.AsUniTask()), "AC7: first request");
            var secondFailure = NotReady(await CaptureAsync(second.AsUniTask()), "AC7: second request");
            Assert.That(firstFailure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(firstFailure.End.Failure, Is.SameAs(fault), "AC7: the original exception");
            Assert.That(secondFailure.End.Failure, Is.SameAs(fault), "AC7: the same exception");
            Assert.That(await CaptureAsync(legacy), Is.SameAs(fault), "AC7: legacy request gets the same exception");

            var instance = first.Instance!;
            var end = await instance.WhenEnded;
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(end.ReachedReady, Is.False, "AC7: not Ready");
            Assert.That(await instance.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), "AC7: legacy Ended of the three-phase reclaim");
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

            var n1End = await n1!.WhenEnded;
            Assert.That(n1End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC7: N1 ends with ParentRemoved");
            Assert.That(n1End.ReachedReady, Is.True, "AC7: N1 had reached Ready");
            Assert.That((await request.Instance!.WhenEnded).Reason, Is.EqualTo(SceneEndReason.Failed));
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
            var parent = await request;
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
            Assert.That(await request.Instance!.WhenReady, Is.False, "AC7-d: WhenReady completes with false");

            var instance = request.Instance!;
            await HoldAsync("AC7-d WhenEnded stays pending", () => instance.WhenEnded.Status == UniTaskStatus.Pending);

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
            var instance = await Scenes.Add("Solo");
            var releaseFailure = new InvalidOperationException("ss1 removal release fault");
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(releaseFailure);
            LogAssert.Expect(LogType.Exception, new Regex("ss1 removal release fault"));

            var removal = Scenes.Remove(instance);
            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.SameAs(releaseFailure), "AC15: Remove fails with the release exception");
            await HoldAsync("AC15 not ended", () => instance.WhenEnded.Status == UniTaskStatus.Pending);
            Assert.That(CountEvents("Removed:Solo"), Is.EqualTo(0), "AC15: no Removed notification");

            var second = Scenes.Remove(instance).AsUniTask();
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Faulted), "AC15: the second Remove fails in the same frame");
            Assert.That(await CaptureAsync(second), Is.SameAs(releaseFailure), "AC15: with the same exception");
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

            var cellB = await b;
            Assert.That(cellB.IsAvailable, Is.True, "AC16: Cell_B is Ready");
            Assert.That(Director.IsSceneStable("Season"), Is.True, "AC16: Season is Ready");
            Assert.That(CountEvents("CancelCleanedUp:Season") + CountEvents("Removed:Season"), Is.EqualTo(0), "AC16: Season is not canceled");
            Assert.That(Director.ContainsScene("Cell_A"), Is.False, "AC16: Cell_A is reclaimed");
        });
    }
}
