#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 撤去の中の失敗（SS-2）: 片付けの code の例外は記録して進む（AC5）、実体の解放の失敗は個体を ReleaseFailed で終えて隔離し、
    /// 部分木の撤去の結果は世代に結ぶ（AC6）、失敗の記録の単位（AC12）。
    /// 実 Director（Unity の I/O だけ差し替え）の合成の木。待ちは 120 frame の上限つき。
    /// </summary>
    [TestFixture]
    public sealed partial class SceneRemovalFailureTests : SceneOperationTestBase
    {
        private readonly List<GameObject> _roots = new();
        private readonly Dictionary<string, Exception> _unloadFaults = new(StringComparer.Ordinal);
        private FailingReleaseAssets _assets = null!;

        private IScenes Scenes => Director;

        [SetUp]
        public void SetUpAssets()
        {
            // 基底の SetUp の後に包む（Director はこのテストの Build で作る）。ReleaseScene の失敗を名前ごとに差し込む。
            _assets = new FailingReleaseAssets(AssetManagement);
            DirectorAssets = _assets;
        }

        [TearDown]
        public void DestroyRoots()
        {
            for (var i = 0; i < _roots.Count; i++)
            {
                if (_roots[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_roots[i]);
                }
            }

            _roots.Clear();
        }

        // ─── helper ───

        private void Build(params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            Director?.Dispose();
            BuildTree(nodes);
            _unloadFaults.Clear();
            _assets.Faults.Clear();
            var counting = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = id =>
            {
                var task = counting(id);
                return _unloadFaults.TryGetValue(id, out var fault) ? UniTask.FromException(fault) : task;
            };
        }

        private static bool IsScene(TestSceneBase created, string id) => created.SceneResource.Identity == id;

        private static bool Ended(ISceneInstance instance) => instance.WhenEnded.Status != UniTaskStatus.Pending;

        private static SceneReleaseFailedException ReleaseFailed(Exception? captured, string scene)
        {
            Assert.That(captured, Is.InstanceOf<SceneReleaseFailedException>(), scene + ": " + captured);
            return (SceneReleaseFailedException)captured!;
        }

        private static SceneNotReadyException NotReady(Exception? captured, string scene)
        {
            Assert.That(captured, Is.InstanceOf<SceneNotReadyException>(), scene + ": " + captured);
            return (SceneNotReadyException)captured!;
        }

        private async UniTask<ISceneInstance> StableRoot(string id)
        {
            var instance = await Within(Scenes.Add(id));
            Assert.That(instance.HasReachedReady, Is.True, id + " Ready");
            return instance;
        }

        private async UniTask<ISceneInstance> StableChild(ISceneInstance parent, string id)
        {
            var instance = await Within(Scenes.AddChild(parent, id));
            Assert.That(instance.HasReachedReady, Is.True, id + " Ready");
            return instance;
        }

        private static void AssertFailedSet(SceneReleaseFailedException failure, string scene, params ISceneInstance[] expected)
        {
            Assert.That(failure.Failed.Count, Is.EqualTo(expected.Length), scene + ": the Failed count");
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.That(ContainsReference(failure.Failed, expected[i]), Is.True, scene + ": Failed holds " + expected[i]);
            }
        }

        private static bool ContainsReference(IReadOnlyList<ISceneInstance> list, ISceneInstance instance)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], instance))
                {
                    return true;
                }
            }

            return false;
        }

        private static Regex CleanupLog(string cleanup, string id, string message)
            => new("Cleanup failure: " + Regex.Escape(cleanup) + " of " + Regex.Escape(id) + " .*" + Regex.Escape(message));

        // ─── AC5: 片付けの code の例外 ───

        /// <summary>
        /// P の下に C1〜C4。C1 の PreUnLoad、C2 の AfterUnLoad、C3 の UIView の ViewOut、C4 の Dispose が投げる。
        /// 全部の個体が終わり、撤去は正常に戻り、ログは例外ごとに 1 回。
        /// </summary>
        private async UniTask<(ISceneInstance P, ISceneInstance[] Children)> BuildCleanupFaultTree()
        {
            Build(
                ("P", null, LoadType.OnDemand),
                ("C1", "P", LoadType.OnDemand),
                ("C2", "P", LoadType.OnDemand),
                ("C3", "P", LoadType.OnDemand),
                ("C4", "P", LoadType.OnDemand));
            Director.RootObjectsFactory = id => id == "C3" ? new[] { CreateRootWithThrowingViewOut("c3 ViewOut fault") } : Array.Empty<GameObject>();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "C1"))
                {
                    created.PreUnLoadAction = () => throw new InvalidOperationException("c1 PreUnload fault");
                }
                else if (IsScene(created, "C2"))
                {
                    created.AfterUnLoadAction = () => throw new InvalidOperationException("c2 AfterUnload fault");
                }
                else if (IsScene(created, "C4"))
                {
                    created.DisposeAction = () => throw new InvalidOperationException("c4 Dispose fault");
                }
            };

            var p = await StableRoot("P");
            var children = new[]
            {
                await StableChild(p, "C1"),
                await StableChild(p, "C2"),
                await StableChild(p, "C3"),
                await StableChild(p, "C4"),
            };
            Director.RootObjectsFactory = null;
            return (p, children);
        }

        private static void ExpectCleanupFaultLogs()
        {
            LogAssert.Expect(LogType.Error, CleanupLog("OnPreUnLoadedImpl", "C1", "c1 PreUnload fault"));
            LogAssert.Expect(LogType.Error, CleanupLog("ViewOut", "C3", "c3 ViewOut fault"));
            LogAssert.Expect(LogType.Error, CleanupLog("OnAfterUnLoadedImpl", "C2", "c2 AfterUnload fault"));
            LogAssert.Expect(LogType.Error, CleanupLog("Dispose", "C4", "c4 Dispose fault"));
        }

        private async UniTask AssertCleanupFaultTreeEnded(ISceneInstance p, ISceneInstance[] children, string label)
        {
            for (var i = 0; i < children.Length; i++)
            {
                Assert.That(Ended(children[i]), Is.True, label + ": " + children[i] + " ended");
                var end = await Within(children[i].WhenEnded);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), label + ": " + children[i]);
            }

            Assert.That(Ended(p), Is.True, label + ": P ended");
            Assert.That((await Within(p.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), label + ": P");
            Assert.That(Director.ContainsScene("P"), Is.False, label + ": P is not left closing");

            var next = await StableRoot("P");
            Assert.That(ReferenceEquals(next, p), Is.False, label + ": Add(P) creates a new generation");
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>AC5 (a): 通常の撤去の片付けの例外は記録して進み、Remove(P) は正常に戻る。</summary>
        [UnityTest]
        public IEnumerator CleanupFaults_NormalRemoval_ContinueLoggedOnce() => UniTask.ToCoroutine(async () =>
        {
            var (p, children) = await BuildCleanupFaultTree();
            ExpectCleanupFaultLogs();

            var end = await Within(Scenes.Remove(p));
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), "AC5(a): Remove(P) returns normally");
            await AssertCleanupFaultTreeEnded(p, children, "AC5(a)");
        });

        /// <summary>AC5 (d): 旧い UnloadScene("P") でも同じ形。旧い Unload は正常に戻る。</summary>
        [UnityTest]
        public IEnumerator CleanupFaults_LegacyUnload_ReturnsNormally() => UniTask.ToCoroutine(async () =>
        {
            var (p, children) = await BuildCleanupFaultTree();
            ExpectCleanupFaultLogs();

            Assert.That(await CaptureAsync(Director.UnloadScene("P")), Is.Null, "AC5(d): the legacy unload returns normally");
            await AssertCleanupFaultTreeEnded(p, children, "AC5(d)");
        });

        /// <summary>
        /// AC5 (b): 締切の前の子 D の取消の callback（PreLoad に渡った token の登録）と D の AfterUnLoad が投げる。
        /// D は終わり、Remove(P) は正常に戻り、ログは例外ごとに 1 回。
        /// </summary>
        [UnityTest]
        public IEnumerator CleanupFaults_CancelCleanup_ContinueLoggedOnce() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var entered = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "D"))
                {
                    created.PreLoadAction = ct =>
                    {
                        entered = true;
                        ct.Register(() => throw new InvalidOperationException("d cancel callback fault"));
                        return UniTask.Never(ct);
                    };
                    created.AfterUnLoadAction = () => throw new InvalidOperationException("d AfterUnload fault");
                }
            };

            var addD = Scenes.AddChild(p, "D");
            var d = addD.Instance!;
            await WaitAsync("AC5(b) D in PreLoad", () => entered);
            // 取消の継続（PreLoad の待ちの終わり → 取消の掃除）は Cancel の中で同期に走るので、AfterUnload の記録が先になる。
            LogAssert.Expect(LogType.Error, CleanupLog("OnAfterUnLoadedImpl", "D", "d AfterUnload fault"));
            LogAssert.Expect(LogType.Error, CleanupLog("cancel callback", "D", "d cancel callback fault"));

            var end = await Within(Scenes.Remove(p));
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), "AC5(b): Remove(P) returns normally");
            Assert.That(Ended(d), Is.True, "AC5(b): D ended");
            Assert.That((await Within(d.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(NotReady(await CaptureAsync(addD.AsUniTask()), "AC5(b) D").End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(Director.ContainsScene("D"), Is.False, "AC5(b): D is not left closing");
            Assert.That(Director.ContainsScene("P"), Is.False, "AC5(b): P is not left closing");
            Assert.That(ReferenceEquals(await StableRoot("P"), p), Is.False, "AC5(b): Add(P) creates a new generation");
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// AC5 (c): 子 E の OnStabled の失敗の回収で、E の PreUnLoad が投げる。E は Failed で終わり（元の例外は 1 回）、
        /// PreUnLoad の例外も 1 回。その後の Remove(P) は正常に戻る。
        /// </summary>
        [UnityTest]
        public IEnumerator CleanupFaults_FailureReclaim_ContinueLoggedOnce() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("E", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var fault = new InvalidOperationException("e stabled fault");
            var preUnloads = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "E"))
                {
                    created.StabledAction = () => UniTask.FromException(fault);
                    created.PreUnLoadAction = () =>
                    {
                        preUnloads++;
                        throw new InvalidOperationException("e PreUnload fault");
                    };
                }
            };
            LogAssert.Expect(LogType.Error, CleanupLog("OnPreUnLoadedImpl", "E", "e PreUnload fault"));
            LogAssert.Expect(LogType.Exception, new Regex("e stabled fault"));

            var addE = Scenes.AddChild(p, "E");
            var e = addE.Instance!;
            var failure = NotReady(await CaptureAsync(addE.AsUniTask()), "AC5(c) E");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(failure.End.Failure, Is.SameAs(fault));
            await WaitAsync("AC5(c) E reclaimed", () => Ended(e) && !Director.ContainsScene("E"));
            Assert.That((await Within(e.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(preUnloads, Is.EqualTo(1), "AC5(c): the reclaim runs E's PreUnload once");

            var end = await Within(Scenes.Remove(p));
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), "AC5(c): Remove(P) returns normally");
            Assert.That(Director.ContainsScene("P"), Is.False);
            LogAssert.NoUnexpectedReceived();
        });

        // ─── AC6: 実体の解放の失敗 ───

        /// <summary>
        /// AC6 (a): Remove(P) の中で子 C の Unity の unload が投げる。兄弟 S と P は終わりまで進み、Remove(P) は
        /// SceneReleaseFailedException（Failed は C だけ）。C は ReleaseFailed で終わり、名前は隔離され、P' の撤去は正常。
        /// </summary>
        [UnityTest]
        public IEnumerator ChildReleaseFailure_ParentEnds_ChildQuarantined() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("S", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var c = await StableChild(p, "C");
            var s = await StableChild(p, "S");
            var releaseFault = new InvalidOperationException("c unity unload fault");
            _unloadFaults["C"] = releaseFault;
            LogAssert.Expect(LogType.Exception, new Regex("c unity unload fault"));

            var failure = ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(a) Remove(P)");
            AssertFailedSet(failure, "AC6(a)", c);
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Removed), "AC6(a): the target's end");
            Assert.That(failure.InnerException, Is.SameAs(releaseFault), "AC6(a): InnerException is the original");

            var cEnd = await Within(c.WhenEnded);
            Assert.That(cEnd.Reason, Is.EqualTo(SceneEndReason.ReleaseFailed));
            Assert.That(cEnd.ReachedReady, Is.True);
            Assert.That(cEnd.Failure, Is.SameAs(releaseFault));
            Assert.That((await Within(s.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That((await Within(p.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(CountEvents("Removed:P"), Is.EqualTo(1), "AC6(a): Removed:P once");
            Assert.That(CountEvents("Removed:C"), Is.EqualTo(0), "AC6(a): C is not reported Removed");

            var addC = Scenes.Add("C");
            Assert.That(addC.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC6(a): Add(C) is rejected");
            Assert.That(addC.Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed));
            var removeC = Scenes.Remove(c);
            Assert.That(removeC.IsSettled, Is.True, "AC6(a): Remove(C) fails at once");
            Assert.That(await CaptureAsync(removeC.AsUniTask()), Is.InstanceOf<SceneReleaseFailedException>());

            var next = await StableRoot("P");
            Assert.That(ReferenceEquals(next, p), Is.False, "AC6(a): Add(P) creates P'");
            var nextEnd = await Within(Scenes.Remove(next));
            Assert.That(nextEnd.Reason, Is.EqualTo(SceneEndReason.Removed), "AC6(a): Remove(P') returns normally");
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>AC6 (b): P 自身の unload が投げる。P は ReleaseFailed で終わり、Remove(P) は同じ例外型（End.Reason == ReleaseFailed）。</summary>
        [UnityTest]
        public IEnumerator TargetReleaseFailure_EndsReleaseFailed() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var c = await StableChild(p, "C");
            var releaseFault = new InvalidOperationException("p unity unload fault");
            _unloadFaults["P"] = releaseFault;
            LogAssert.Expect(LogType.Exception, new Regex("p unity unload fault"));

            var failure = ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(b) Remove(P)");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "AC6(b): the target's end");
            AssertFailedSet(failure, "AC6(b)", p);
            var pEnd = await Within(p.WhenEnded);
            Assert.That(pEnd.Reason, Is.EqualTo(SceneEndReason.ReleaseFailed));
            Assert.That(pEnd.ReachedReady, Is.True);
            Assert.That(pEnd.Failure, Is.SameAs(releaseFault));
            Assert.That((await Within(c.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(CountEvents("Removed:P"), Is.EqualTo(0), "AC6(b): P is not reported Removed");
            Assert.That(Scenes.Add("P").Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed), "AC6(b): P is quarantined");
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>AC6 (c): ReleaseScene が投げる場合も (a) と同じ。</summary>
        [UnityTest]
        public IEnumerator ReleaseSceneFailure_Quarantined() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("S", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var c = await StableChild(p, "C");
            var s = await StableChild(p, "S");
            var releaseFault = new InvalidOperationException("c ReleaseScene fault");
            _assets.Faults["C"] = releaseFault;
            LogAssert.Expect(LogType.Exception, new Regex("c ReleaseScene fault"));

            var failure = ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(c) Remove(P)");
            AssertFailedSet(failure, "AC6(c)", c);
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(failure.InnerException, Is.SameAs(releaseFault));
            var cEnd = await Within(c.WhenEnded);
            Assert.That(cEnd.Reason, Is.EqualTo(SceneEndReason.ReleaseFailed));
            Assert.That(cEnd.Failure, Is.SameAs(releaseFault));
            Assert.That((await Within(s.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(CountEvents("Removed:C"), Is.EqualTo(0));
            Assert.That(Scenes.Add("C").Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed));
            var next = await StableRoot("P");
            Assert.That((await Within(Scenes.Remove(next))).Reason, Is.EqualTo(SceneEndReason.Removed), "AC6(c): Remove(P') returns normally");
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// AC6 (d): X &gt; P &gt; C（C は P の NecessaryAlways の子）。P が OnStabled の途中に Remove(X) を出し、C の unload が投げ、
        /// その後 P の OnStabled が投げる。回収は終端した C の解放をやり直さず、C は ReleaseFailed のまま（Removed:C の通知 0）。
        /// </summary>
        [UnityTest]
        public IEnumerator ReclaimAfterReleaseFailure_DoesNotRetry() => UniTask.ToCoroutine(async () =>
        {
            Build(("X", null, LoadType.OnDemand), ("P", "X", LoadType.OnDemand), ("C", "P", LoadType.NecessaryAlways));
            var x = await StableRoot("X");
            var releaseFault = new InvalidOperationException("c unity unload fault under a reclaim");
            var stabledFault = new InvalidOperationException("p stabled fault after the child release failure");
            _unloadFaults["C"] = releaseFault;
            SceneRemoval? removal = null;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.StabledAction = async () =>
                    {
                        removal = Scenes.Remove(x);
                        await UniTask.WaitUntil(() => UnloadCount("C") > 0);
                        await UniTask.Yield(PlayerLoopTiming.Update);
                        throw stabledFault;
                    };
                }
            };
            LogAssert.ignoreFailingMessages = true;

            var addP = Scenes.AddChild(x, "P");
            await WaitAsync("AC6(d) Remove(X) issued", () => removal != null);
            var removalFailure = ReleaseFailed(await CaptureAsync(removal!.AsUniTask()), "AC6(d) Remove(X)");
            Assert.That(removalFailure.Failed.Count, Is.EqualTo(1), "AC6(d): Failed holds C only");
            Assert.That(removalFailure.InnerException, Is.SameAs(releaseFault));
            Assert.That(await CaptureAsync(addP.AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), "AC6(d): P never reaches Ready");
            await WaitAsync("AC6(d) all ended", () => !Director.ContainsScene("X") && !Director.ContainsScene("P"));
            await HoldAsync(
                "AC6(d) C stays ReleaseFailed",
                () => UnloadCount("C") == 1 && CountEvents("Removed:C") == 0 && Ended(removalFailure.Failed[0]));
            Assert.That((await Within(removalFailure.Failed[0].WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "AC6(d): C");
            Assert.That(Scenes.Add("C").Rejection, Is.EqualTo(SceneRejectReason.ReleaseFailed), "AC6(d): C stays quarantined");
        });

        /// <summary>
        /// AC6 (e): 部分木の撤去の結果は世代に結ぶ。(a) の後に Remove(P) をもう一度 await しても、合流者が await しても、同じ Failed。
        /// X &gt; P &gt; C で C が失敗する時、Remove(X) も、その後の Remove(P) も Failed に C を持ち、P' の Remove には伝わらない。
        /// </summary>
        [UnityTest]
        public IEnumerator SubtreeReleaseResult_StableOnReawaitAndAncestor() => UniTask.ToCoroutine(async () =>
        {
            Build(("X", null, LoadType.OnDemand), ("P", "X", LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("S", "P", LoadType.OnDemand));
            _unloadFaults["C"] = new InvalidOperationException("c unity unload fault, retrieved again");
            LogAssert.Expect(LogType.Exception, new Regex("c unity unload fault, retrieved again"));

            // 同じ Remove の再 await と合流者。
            var x = await StableRoot("X");
            var p = await StableChild(x, "P");
            var c = await StableChild(p, "C");
            await StableChild(p, "S");
            var removal = Scenes.Remove(p);
            var joiner = Scenes.Remove(p);
            AssertFailedSet(ReleaseFailed(await CaptureAsync(removal.AsUniTask()), "AC6(e) first await"), "AC6(e) first", c);
            AssertFailedSet(ReleaseFailed(await CaptureAsync(removal.AsUniTask()), "AC6(e) second await"), "AC6(e) second", c);
            AssertFailedSet(ReleaseFailed(await CaptureAsync(joiner.AsUniTask()), "AC6(e) joiner"), "AC6(e) joiner", c);
            AssertFailedSet(ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(e) later"), "AC6(e) later", c);

            // P が Removed で終わった後の祖先の Remove(X) も、その後の Remove(P) も C を持つ。
            var afterP = ReleaseFailed(await CaptureAsync(Scenes.Remove(x).AsUniTask()), "AC6(e) Remove(X) after P");
            AssertFailedSet(afterP, "AC6(e) Remove(X) after P", c);
            Assert.That(afterP.End.Reason, Is.EqualTo(SceneEndReason.Removed));
            AssertFailedSet(ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(e) P after X"), "AC6(e) P after X", c);

            // 祖先の撤去が C の失敗を出す順。
            Build(("X", null, LoadType.OnDemand), ("P", "X", LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            _unloadFaults["C"] = new InvalidOperationException("c unity unload fault under an ancestor removal");
            LogAssert.Expect(LogType.Exception, new Regex("c unity unload fault under an ancestor removal"));
            x = await StableRoot("X");
            p = await StableChild(x, "P");
            c = await StableChild(p, "C");
            var ancestor = ReleaseFailed(await CaptureAsync(Scenes.Remove(x).AsUniTask()), "AC6(e) Remove(X)");
            AssertFailedSet(ancestor, "AC6(e) Remove(X)", c);
            Assert.That(ancestor.End.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That((await Within(p.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            AssertFailedSet(ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(e) Remove(P) after X"), "AC6(e) P after X", c);

            // P' には伝わらない。
            var x2 = await StableRoot("X");
            var p2 = await StableChild(x2, "P");
            Assert.That((await Within(Scenes.Remove(p2))).Reason, Is.EqualTo(SceneEndReason.Removed), "AC6(e): Remove(P') returns normally");
            Assert.That((await Within(Scenes.Remove(x2))).Reason, Is.EqualTo(SceneEndReason.Removed));
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// AC6 (e) 相をまたぐ失敗: X &gt; P &gt; C で、C の Unity の unload は成功し、P の Unity の unload が失敗し（P は ReleaseFailed で終端）、
        /// 次の相で C の ReleaseScene が失敗する。P の WhenEnded の継続から出した Remove(P) は結果の確定まで Pending で、Failed が {P, C}。
        /// Remove(X) の Failed も {P, C}。
        /// </summary>
        [UnityTest]
        public IEnumerator SubtreeReleaseResult_CrossPhaseFailure_SettledBeforeReturn() => UniTask.ToCoroutine(async () =>
        {
            Build(("X", null, LoadType.OnDemand), ("P", "X", LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var x = await StableRoot("X");
            var p = await StableChild(x, "P");
            var c = await StableChild(p, "C");
            _unloadFaults["P"] = new InvalidOperationException("p unity unload fault across phases");
            _assets.Faults["C"] = new InvalidOperationException("c ReleaseScene fault across phases");
            LogAssert.Expect(LogType.Exception, new Regex("p unity unload fault across phases"));
            LogAssert.Expect(LogType.Exception, new Regex("c ReleaseScene fault across phases"));

            SceneRemoval? fromTerminal = null;
            var settledAtIssue = true;
            ObserveTerminal(p, () =>
            {
                fromTerminal = Scenes.Remove(p);
                settledAtIssue = fromTerminal.IsSettled;
            }).Forget();

            var ancestor = ReleaseFailed(await CaptureAsync(Scenes.Remove(x).AsUniTask()), "AC6(e') Remove(X)");
            AssertFailedSet(ancestor, "AC6(e') Remove(X)", p, c);
            Assert.That(fromTerminal, Is.Not.Null, "AC6(e'): Remove(P) issued from P's terminal continuation");
            Assert.That(settledAtIssue, Is.False, "AC6(e'): Remove(P) from P's terminal is pending until the result settles");
            AssertFailedSet(ReleaseFailed(await CaptureAsync(fromTerminal!.AsUniTask()), "AC6(e') from terminal"), "AC6(e') from terminal", p, c);
            AssertFailedSet(ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(e') later"), "AC6(e') later", p, c);
            LogAssert.NoUnexpectedReceived();
        });

        private static async UniTaskVoid ObserveTerminal(ISceneInstance instance, Action onEnded)
        {
            await instance.WhenEnded;
            onEnded();
        }

        /// <summary>AC6 (f): C が自分の Remove(C) で既に隔離された後に Remove(P) を出すと、P は終わり、Remove(P) は Failed に C を持つ。</summary>
        [UnityTest]
        public IEnumerator AlreadyQuarantinedChild_ParentRemoveReportsIt() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var c = await StableChild(p, "C");
            _unloadFaults["C"] = new InvalidOperationException("c unity unload fault before the parent");
            LogAssert.Expect(LogType.Exception, new Regex("c unity unload fault before the parent"));

            AssertFailedSet(ReleaseFailed(await CaptureAsync(Scenes.Remove(c).AsUniTask()), "AC6(f) Remove(C)"), "AC6(f) Remove(C)", c);
            var failure = ReleaseFailed(await CaptureAsync(Scenes.Remove(p).AsUniTask()), "AC6(f) Remove(P)");
            AssertFailedSet(failure, "AC6(f) Remove(P)", c);
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That((await Within(p.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), "AC6(f): P ends");
            Assert.That(Director.ContainsScene("P"), Is.False);
            LogAssert.NoUnexpectedReceived();
        });

        // ─── AC12: 失敗の記録の単位 ───

        /// <summary>AC12 (a): NecessaryAlways の子 N だけを Add し、N の Ready の後に親 P の OnLoaded が投げる。元の例外が 1 回ログされる。</summary>
        [UnityTest]
        public IEnumerator NecessaryChildOnly_ParentLoadedFault_LoggedOnce() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("p OnLoaded fault after the NA child is Ready");
            SceneRequest? requestN = null;
            bool? nReadyAtFault = null;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    // NecessaryAlways の子の Unity ロード（Ready まで）は親の OnLoaded の前に済む（WaitLoadChildScene）。
                    created.LoadedAction = _ =>
                    {
                        nReadyAtFault = requestN?.Instance?.HasReachedReady;
                        return UniTask.FromException(fault);
                    };
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("p OnLoaded fault after the NA child is Ready"));

            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["P"] = loadGate;
            requestN = Scenes.Add("N");
            loadGate.TrySetResult();

            var n = await Within(requestN);
            Assert.That(nReadyAtFault, Is.True, "AC12(a): N is Ready when P's OnLoaded throws");
            Assert.That(n.HasReachedReady, Is.True, "AC12(a): N reaches Ready");
            var nEnd = await Within(n.WhenEnded);
            Assert.That(nEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC12(a): N leaves with its parent");
            await WaitAsync("AC12(a) reclaimed", () => !Director.ContainsScene("P") && !Director.ContainsScene("N"));
            await HoldAsync("AC12(a) settled", () => !Director.ContainsScene("P"));
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// AC12 (c): 合流した NecessaryAlways の子 N1 が、兄弟 N2 の PreLoad の失敗で ParentRemoved で終わる。
        /// N1 自身の要求は SceneNotReadyException(ParentRemoved)。元の例外は 1 回ログされる。
        /// </summary>
        [UnityTest]
        public IEnumerator JoinedNecessaryChild_SiblingFault_EndsParentRemoved() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("N1", "P", LoadType.NecessaryAlways), ("N2", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("n2 PreLoad fault under a joined NA sibling");
            var gate = new UniTaskCompletionSource();
            var entered = false;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N2"))
                {
                    created.PreLoadAction = async _ =>
                    {
                        entered = true;
                        await gate.Task;
                        throw fault;
                    };
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("n2 PreLoad fault under a joined NA sibling"));

            var requestP = Scenes.Add("P");
            await WaitAsync("AC12(c) N2 in PreLoad", () => entered);
            var requestN1 = Scenes.Add("N1");
            gate.TrySetResult();

            var n1Failure = NotReady(await CaptureAsync(requestN1.AsUniTask()), "AC12(c) N1");
            Assert.That(n1Failure.End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC12(c): the joined N1 ends ParentRemoved");
            Assert.That(n1Failure.End.Failure, Is.Null);
            var pFailure = NotReady(await CaptureAsync(requestP.AsUniTask()), "AC12(c) P");
            Assert.That(pFailure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(pFailure.End.Failure, Is.SameAs(fault));
            await WaitAsync("AC12(c) reclaimed", () => !Director.ContainsScene("P") && !Director.ContainsScene("N1") && !Director.ContainsScene("N2"));
            LogAssert.NoUnexpectedReceived();
        });

        // ─── test double ───

        private GameObject CreateRootWithThrowingViewOut(string message)
        {
            var go = new GameObject("RemovalFailureRoot");
            var view = go.AddComponent<ThrowingViewOutUIView>();
            view.Message = message;
            _roots.Add(go);
            return go;
        }

        private sealed class ThrowingViewOutUIView : UIView
        {
            public string Message = "ViewOut failure";

            public override UniTask ViewOut() => UniTask.FromException(new InvalidOperationException(Message));
        }

        /// <summary>ReleaseScene の失敗を名前ごとに差し込む包み。他は中身へ渡す。</summary>
        private sealed class FailingReleaseAssets : IAssetManagement
        {
            private readonly IAssetManagement _inner;

            public FailingReleaseAssets(IAssetManagement inner) => _inner = inner;

            public Dictionary<string, Exception> Faults { get; } = new(StringComparer.Ordinal);

            public UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default)
                where T : UnityEngine.Object
                => _inner.LoadAssetAsync<T>(key, owner, ct);

            public UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner, CancellationToken ct = default)
                where T : UnityEngine.Object
                => _inner.LoadContentAssetAsync<T>(logicalKey, representation, owner, ct);

            public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default, CancellationToken ct = default)
                => _inner.LoadContentSceneAsync(sceneIdentity, representation, options, ct);

            public UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null, bool worldSpace = false, CancellationToken ct = default)
                => _inner.InstantiateContentAsync(logicalKey, representation, parent, worldSpace, ct);

            public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key)
                where T : UnityEngine.Object
                => _inner.LoadAppAssetSync<T>(key);

            public UniTask<ISceneHandle> LoadSceneAsync(string sceneIdentity, SceneAssetDescription desc, string variant = "", SceneLoadOptions options = default, CancellationToken ct = default)
                => _inner.LoadSceneAsync(sceneIdentity, desc, variant, options, ct);

            public UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default)
                => _inner.UnloadSceneAsync(sceneIdentity, ct);

            public UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false, CancellationToken ct = default)
                => _inner.InstantiateAsync(key, parent, worldSpace, ct);

            public void Release(IAssetHandle handle) => _inner.Release(handle);

            public void ReleaseScene(string sceneIdentity)
            {
                if (Faults.TryGetValue(sceneIdentity, out var fault))
                {
                    throw fault;
                }

                _inner.ReleaseScene(sceneIdentity);
            }

            public void ReleaseAll() => _inner.ReleaseAll();
        }
    }
}
