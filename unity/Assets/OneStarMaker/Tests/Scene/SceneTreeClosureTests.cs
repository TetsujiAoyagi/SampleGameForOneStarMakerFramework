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
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 木の契約（SS-2）: 親の個体の 1 回の Remove が、受理済みの要求とロード中の子孫まで閉じる。
    /// 受理の時点 × LoadType（AC1）、3 階層（AC2）、閉じている部分木への受理（AC3）、同じ名前の次の世代（AC4）、drain の途中の閉鎖（AC7）、
    /// 停止を作らない（AC8）、撤去の所有と合流（AC9）、木の中の保留の消費（AC10）、診断（AC13）。
    /// 実 Director（Unity の I/O だけ差し替え）の合成の木で、既存の gate で時点を止める。待ちは 120 frame の上限つきで、
    /// 到達点で 3 frame 保つ。上限に達した待ちは失敗。
    /// </summary>
    [TestFixture]
    public sealed partial class SceneTreeClosureTests : SceneOperationTestBase
    {
        private readonly Dictionary<string, int> _created = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Action<TestSceneBase>> _onCreate = new(StringComparer.Ordinal);
        private FakeAssetBackend _backend = null!;

        private IScenes Scenes => Director;

        [SetUp]
        public void SetUpBackend()
        {
            // 基底の SetUp の後に差し替える（Director はこのテストの Build で作る）。AC4 が asset の解放の記録を読む。
            _backend = new FakeAssetBackend();
            AssetManagement = new Runtime.AssetManagement.AssetManagement(_backend);
        }

        // ─── helper ───

        private void Build(params (string Id, string? Parent, LoadType LoadType)[] nodes) => Build(null, nodes);

        private void Build(ILoadingDisplay? display, params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            Director?.Dispose();
            BuildTree(display, nodes);
            _created.Clear();
            _onCreate.Clear();
            Factory.OnCreated = scene =>
            {
                var id = scene.SceneResource.Identity;
                _created[id] = Created(id) + 1;
                if (_onCreate.TryGetValue(id, out var action))
                {
                    action(scene);
                }
            };
        }

        private int Created(string id) => _created.TryGetValue(id, out var count) ? count : 0;

        private void OnCreate(string id, Action<TestSceneBase> action) => _onCreate[id] = action;

        private UniTaskCompletionSource Gate(string id)
        {
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates[id] = gate;
            return gate;
        }

        private static bool Ended(ISceneInstance instance) => instance.WhenEnded.Status != UniTaskStatus.Pending;

        /// <summary>完了の順を記録する（完了の source の継続で、同期に記録する）。</summary>
        private static async UniTaskVoid Track(UniTask task, List<string> order, string name)
        {
            try
            {
                await task;
            }
            catch
            {
                // 順だけを見る。
            }

            order.Add(name);
        }

        private static void TrackEnd(ISceneInstance instance, List<string> order, string name)
            => Track(instance.WhenEnded.AsUniTask(), order, name).Forget();

        /// <summary>Remove の完了の時点の、要求と生きた世代の数（完了の source の直接の継続で読む）。</summary>
        private async UniTask<(Exception? Failure, SceneEnd End, int Requests, int Live)> AtCompletion(SceneRemoval removal)
        {
            Exception? failure = null;
            SceneEnd end = default;
            try
            {
                end = await removal;
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            return (failure, end, Director.TrackedRequestCount, Director.LiveGenerationCount);
        }

        private async UniTask<ISceneInstance> StableRoot(string id)
        {
            var instance = await Within(Scenes.Add(id));
            Assert.That(instance.HasReachedReady, Is.True, id + " Ready");
            return instance;
        }

        // ─── AC1: 受理の時点 × LoadType ───

        /// <summary>AC1 (1): 子 C の Factory の中から Remove(P)。C は作られずに終わり、その後に P が終わる。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_AdmittedAtFactory() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            SceneRemoval? removal = null;
            OnCreate("C", _ => removal = Scenes.Remove(p));
            var order = new List<string>();
            var addC = Scenes.AddChild(p, "C");
            Assert.That(removal, Is.Not.Null, "AC1(1): Remove(P) issued inside C's factory");
            var c = addC.Instance!;
            TrackEnd(c, order, "C");
            TrackEnd(p, order, "P");
            var atCompletion = AtCompletion(removal!);

            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null);
            Assert.That(result.End.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(order, Is.EqualTo(new[] { "C", "P" }), "AC1(1): C ends before P");
            Assert.That(result.Requests, Is.EqualTo(0), "AC1(1): no admitted request under P at completion");
            Assert.That(result.Live, Is.EqualTo(0), "AC1(1): no live generation under P at completion");
            var failure = await CaptureAsync(addC.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>());
            Assert.That(((SceneNotReadyException)failure!).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(Director.ContainsScene("C"), Is.False, "AC1(1): C is not registered");
            Assert.That(Created("P"), Is.EqualTo(1), "AC1(1): P is not recreated");
        });

        /// <summary>AC1 (2): 登録の直後の None（PreLoading の通知）で Remove(P)。C の取消の掃除を止めている間、Remove(P) は Pending。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_AdmittedRegisteredNone() => UniTask.ToCoroutine(async () =>
        {
            await RunCanceledChildCase(SceneState.PreLoading, "AC1(2)");
        });

        /// <summary>AC1 (3): PreLoaded の通知の中で Remove(P)（締切の前なので取消）。掃除の hook を止めている間、Remove(P) は Pending。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_AdmittedInPreLoadedEvent() => UniTask.ToCoroutine(async () =>
        {
            await RunCanceledChildCase(SceneState.PreLoaded, "AC1(3)");
        });

        private async UniTask RunCanceledChildCase(SceneState at, string label)
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var cleanupGate = new UniTaskCompletionSource();
            OnCreate("C", scene => scene.AfterUnLoadAction = () => cleanupGate.Task);
            SceneRemoval? removal = null;
            OnEvent = sceneEvent =>
            {
                if (removal == null && IsState(sceneEvent, at, "C"))
                {
                    removal = Scenes.Remove(p);
                }
            };

            var order = new List<string>();
            var addC = Scenes.AddChild(p, "C");
            var c = addC.Instance!;
            TrackEnd(c, order, "C");
            TrackEnd(p, order, "P");
            await WaitAsync(label + " removal issued", () => removal != null);
            var atCompletion = AtCompletion(removal!);
            await WaitAsync(label + " cleanup hook reached", () => Factory.GetCreated("C").AfterUnLoadCalled);
            await HoldAsync(
                label + " held",
                () => !removal!.IsSettled && !Ended(p) && !Ended(c) && Director.ContainsScene("P"));

            cleanupGate.TrySetResult();
            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null, label);
            Assert.That(order, Is.EqualTo(new[] { "C", "P" }), label + ": C ends before P");
            Assert.That(result.Requests, Is.EqualTo(0), label + ": no admitted request at completion");
            Assert.That(result.Live, Is.EqualTo(0), label + ": no live generation at completion");
            var failure = await CaptureAsync(addC.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), label);
            Assert.That(((SceneNotReadyException)failure!).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), label);
            Assert.That(Created("P"), Is.EqualTo(1), label + ": P is not recreated");
            AssertNoDrainReferences(label, c, p);
        }

        /// <summary>
        /// 外部実装レビュー P2: 終わった世代は drain と相互参照を持たない（取消の掃除・回収・撤去のどれで終わっても）。
        /// 終わった個体を利用者が保持しても、完了した drain が旧い枝の個体群を保持しない。
        /// </summary>
        private static void AssertNoDrainReferences(string label, params ISceneInstance[] instances)
        {
            foreach (var instance in instances)
            {
                var generation = (SceneInstance)instance;
                Assert.That(generation.Drain, Is.Null, label + ": no own drain after the end of " + instance.Identity);
                Assert.That(generation.Drains, Is.Null, label + ": not a member of a drain after the end of " + instance.Identity);
            }
        }

        /// <summary>AC1 (4): 締切の後の Unity ロード中の子。止めている間 Remove(P) は Pending。子は Ready に達しない（ParentRemoved）。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_AfterDeadline() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var gate = Gate("C");
            var addC = Scenes.AddChild(p, "C");
            var c = addC.Instance!;
            await WaitAsync("AC1(4) C loading", () => StateIs("C", SceneState.Loading));

            var order = new List<string>();
            TrackEnd(c, order, "C");
            TrackEnd(p, order, "P");
            var removal = Scenes.Remove(p);
            var atCompletion = AtCompletion(removal);
            await HoldAsync("AC1(4) held", () => !removal.IsSettled && !Ended(p) && Director.ContainsScene("P"));

            gate.TrySetResult();
            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null);
            Assert.That(order, Is.EqualTo(new[] { "C", "P" }), "AC1(4): C ends before P");
            Assert.That(result.Requests, Is.EqualTo(0));
            Assert.That(result.Live, Is.EqualTo(0));
            var cEnd = await Within(c.WhenEnded);
            Assert.That(cEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(cEnd.ReachedReady, Is.False, "AC1(4): the child does not reach Ready");
            var failure = await CaptureAsync(addC.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>());
            Assert.That(((SceneNotReadyException)failure!).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            Assert.That(Created("P"), Is.EqualTo(1));
        });

        /// <summary>
        /// AC1 (4) の対（外部実装レビュー P1-1、2 巡目）: 締切の後の子 C が OnLoaded で止まっている間に Remove(P)、その後 C の OnLoaded が例外で終わる。
        /// C は Active に着かないので、C を終端まで外すのは C の失敗の回収。NecessaryAlways の孫 N がある形では、N は C の OnLoaded の前に
        /// Ready（Active）で、同じ群に Active と非 Active が混ざる。どちらの形でも P の撤去と回収が互いを待たず、
        /// 全部の終端・要求の決着・P の完了・各実体の解放 1 回・drain の参照 0。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild() => UniTask.ToCoroutine(async () =>
        {
            foreach (var withNecessary in new[] { false, true })
            {
                var label = withNecessary ? "P1-1 with NA grandchild" : "P1-1";
                if (withNecessary)
                {
                    Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("N", "C", LoadType.NecessaryAlways));
                }
                else
                {
                    Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                }

                var p = await StableRoot("P");
                var loadedGate = new UniTaskCompletionSource();
                var fault = new InvalidOperationException("ss2 p1-1 loaded fault");
                OnCreate("C", scene => scene.LoadedAction = async _ =>
                {
                    await loadedGate.Task;
                    throw fault;
                });
                var addC = Scenes.AddChild(p, "C");
                var c = addC.Instance!;
                await WaitAsync(label + " C in OnLoaded", () => Factory.WasCreated("C") && Factory.GetCreated("C").LoadedCalled);
                ISceneInstance? n = null;
                if (withNecessary)
                {
                    n = Director.GetCurrentInstance("N")!;
                    Assert.That(n.HasReachedReady, Is.True, label + ": N is Ready before C's OnLoaded ends (premise)");
                }

                var order = new List<string>();
                TrackEnd(c, order, "C");
                TrackEnd(p, order, "P");
                var removal = Scenes.Remove(p);
                var atCompletion = AtCompletion(removal);
                await HoldAsync(label + " held", () => !removal.IsSettled && !Ended(c) && Director.ContainsScene("P"));

                loadedGate.TrySetResult();
                var result = await Within(atCompletion);
                Assert.That(result.Failure, Is.Null, label + ": Remove(P) completes normally");
                Assert.That(order, Is.EqualTo(new[] { "C", "P" }), label + ": C ends before P");
                Assert.That(result.Requests, Is.EqualTo(0), label + ": the child's request is settled");
                Assert.That(result.Live, Is.EqualTo(0), label + ": no live generation under P");
                Assert.That(await CaptureAsync(addC.AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), label + ": the child request fails");
                Assert.That(UnloadCount("C"), Is.EqualTo(1), label + ": the child's scene is released once");
                Assert.That(UnloadCount("P"), Is.EqualTo(1), label + ": the parent's scene is released once");
                Assert.That(Director.ContainsScene("C") || Director.ContainsScene("P"), Is.False, label + ": nothing left registered");
                if (n != null)
                {
                    Assert.That(Ended(n), Is.True, label + ": N ends");
                    Assert.That(UnloadCount("N"), Is.EqualTo(1), label + ": N's scene is released once");
                    Assert.That(Director.ContainsScene("N"), Is.False, label + ": N is not registered");
                    AssertNoDrainReferences(label + " (P2)", c, p, n);
                }
                else
                {
                    AssertNoDrainReferences(label + " (P2)", c, p);
                }
            }
        });

        /// <summary>AC1 (5): NecessaryAlways の子 N が締切の後のロード中に、ロード中の P を Remove。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_NecessaryChildLoading() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = Gate("N");
            var addP = Scenes.Add("P");
            var p = addP.Instance!;
            await WaitAsync("AC1(5) N loading", () => StateIs("N", SceneState.Loading));
            var n = Director.GetCurrentInstance("N")!;

            var order = new List<string>();
            TrackEnd(n, order, "N");
            TrackEnd(p, order, "P");
            var removal = Scenes.Remove(p);
            var atCompletion = AtCompletion(removal);
            await HoldAsync("AC1(5) held", () => !removal.IsSettled && !Ended(p) && !Ended(n) && Director.ContainsScene("P"));

            gate.TrySetResult();
            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null);
            Assert.That(order, Is.EqualTo(new[] { "N", "P" }), "AC1(5): N ends before P");
            Assert.That(result.Requests, Is.EqualTo(0));
            Assert.That(result.Live, Is.EqualTo(0));
            Assert.That(Created("P"), Is.EqualTo(1));
        });

        /// <summary>AC1 (6): IncrementalAlways の子 I が Unity ロード中に P を Remove。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_IncrementalChildLoading() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var gate = Gate("I");
            var p = await StableRoot("P");
            await WaitAsync("AC1(6) I loading", () => StateIs("I", SceneState.Loading));
            var i = Director.GetCurrentInstance("I")!;

            var order = new List<string>();
            TrackEnd(i, order, "I");
            TrackEnd(p, order, "P");
            var removal = Scenes.Remove(p);
            var atCompletion = AtCompletion(removal);
            await HoldAsync("AC1(6) held", () => !removal.IsSettled && !Ended(p) && !Ended(i) && Director.ContainsScene("P"));

            gate.TrySetResult();
            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null);
            Assert.That(order, Is.EqualTo(new[] { "I", "P" }), "AC1(6): I ends before P");
            Assert.That(result.Requests, Is.EqualTo(0));
            Assert.That(result.Live, Is.EqualTo(0));
            Assert.That((await Within(i.WhenEnded)).ReachedReady, Is.False, "AC1(6): I does not reach Ready");
            Assert.That(Created("P"), Is.EqualTo(1));
        });

        /// <summary>
        /// AC1 (7): P が Loading の間に表示つきの旧い AddScene("C") を ShowGate で止めて受理させる（ParentCore が無く Lineage だけの受理）。
        /// P が Ready の後の Remove(P) は、その要求を閉じ始めの区間で決着させる。Show を外しても C の Factory・登録・P の作り直しは起きない。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChild_LineageOnlyAdmission() => UniTask.ToCoroutine(async () =>
        {
            var display = new FakeLoadingDisplay();
            Build(display, ("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var pGate = Gate("P");
            var addP = Scenes.Add("P");
            var p = addP.Instance!;
            await WaitAsync("AC1(7) P loading", () => StateIs("P", SceneState.Loading));

            display.ShowGate = new UniTaskCompletionSource();
            var legacyC = Director.AddScene("C", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen).Preserve();
            await WaitAsync("AC1(7) show held", () => display.ShowCallCount == 1);
            var c = Scenes.Find("C");
            Assert.That(c, Is.Not.Null, "AC1(7): the legacy request is admitted");
            Assert.That(c!.Parent, Is.Null, "AC1(7): admitted with Lineage only (no parent bound)");

            pGate.TrySetResult();
            await Within(addP);
            var removal = Scenes.Remove(p);
            Assert.That(Ended(c), Is.True, "AC1(7): the admitted generation ends in the synchronous closing section");
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));

            var showCalls = display.ShowCallCount;
            display.ShowGate.TrySetResult();
            var legacyFailure = await CaptureAsync(legacyC);
            await HoldAsync("AC1(7) nothing recreated", () => !Director.ContainsScene("P") && !Director.ContainsScene("C"));
            Assert.That(legacyFailure, Is.InstanceOf<OperationCanceledException>(),
                "AC1(7): the legacy OnDemand request ends with the legacy type for a parent that left after admission");
            Assert.That(Created("C"), Is.EqualTo(0), "AC1(7): no factory for C");
            Assert.That(Created("P"), Is.EqualTo(1), "AC1(7): P is not recreated");
            Assert.That(display.ShowCallCount, Is.EqualTo(showCalls), "AC1(7): Show count unchanged");
            Assert.That(display.HideCallCount, Is.EqualTo(1), "AC1(7): the legacy request hides once");
        });

        // ─── AC2: 3 階層 ───

        /// <summary>AC2: P > C > G。G を締切の後で止めている間、Remove(P) も C の WhenEnded も Pending。外すと G → C → P。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsGrandchild() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("G", "C", LoadType.OnDemand));
            var p = await StableRoot("P");
            var c = await Within(Scenes.AddChild(p, "C"));
            var gate = Gate("G");
            var addG = Scenes.AddChild(c, "G");
            var g = addG.Instance!;
            await WaitAsync("AC2 G loading", () => StateIs("G", SceneState.Loading));

            var order = new List<string>();
            TrackEnd(g, order, "G");
            TrackEnd(c, order, "C");
            TrackEnd(p, order, "P");
            var removal = Scenes.Remove(p);
            var atCompletion = AtCompletion(removal);
            await HoldAsync("AC2 held", () => !removal.IsSettled && !Ended(c) && !Ended(g));

            gate.TrySetResult();
            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null);
            Assert.That(order, Is.EqualTo(new[] { "G", "C", "P" }), "AC2: G → C → P");
            Assert.That(result.Live, Is.EqualTo(0));
            Assert.That(result.Requests, Is.EqualTo(0));
        });

        // ─── AC3: 閉じている部分木への受理 ───

        /// <summary>AC3 (a)(b): drain の窓の中で、AddChild(P)・名前だけの新しい Add・旧い AddScene を同期に拒む。世代を作らない。</summary>
        [UnityTest]
        public IEnumerator ClosingSubtree_RejectsBoundAndNameOnlyAdds() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var gate = Gate("C");
            Scenes.AddChild(p, "C");
            await WaitAsync("AC3 C loading", () => StateIs("C", SceneState.Loading));
            var removal = Scenes.Remove(p);

            var bound = Scenes.AddChild(p, "D");
            Assert.That(bound.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC3(a)");
            Assert.That(bound.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), "AC3(a)");
            var nameOnly = Scenes.Add("D");
            Assert.That(nameOnly.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC3(b) new entry");
            Assert.That(nameOnly.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), "AC3(b) new entry");
            Assert.That(nameOnly.Instance, Is.Null, "AC3(b): no generation");
            var legacy = await CaptureAsync(Director.AddScene("D", null, CancellationToken.None));
            Assert.That(legacy, Is.InstanceOf<InvalidOperationException>(), "AC3(b) legacy entry: the T13 type");

            gate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Created("D"), Is.EqualTo(0), "AC3: no factory under the closing P");
            Assert.That(Created("P"), Is.EqualTo(1), "AC3: P is not recreated");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
        });

        /// <summary>
        /// AC3 (c): 予約の子 C（締切の後のロード中）の NecessaryAlways の子 N を親にした AddChild(N, "Y") と名前だけの Add("Y") も拒む
        /// （祖先の鎖の判定）。
        /// </summary>
        [UnityTest]
        public IEnumerator ClosingSubtree_RejectsGrandchildOfReservedChild() => UniTask.ToCoroutine(async () =>
        {
            Build(
                ("P", null, LoadType.OnDemand),
                ("C", "P", LoadType.OnDemand),
                ("N", "C", LoadType.NecessaryAlways),
                ("Y", "N", LoadType.OnDemand));
            var p = await StableRoot("P");
            var gate = Gate("C");
            Scenes.AddChild(p, "C");
            await WaitAsync("AC3(c) C loading", () => StateIs("C", SceneState.Loading));
            var n = Director.GetCurrentInstance("N")!;
            var removal = Scenes.Remove(p);

            var bound = Scenes.AddChild(n, "Y");
            Assert.That(bound.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC3(c): AddChild(N, Y) is rejected");
            Assert.That(bound.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving));
            var nameOnly = Scenes.Add("Y");
            Assert.That(nameOnly.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC3(c): Add(Y) is rejected");

            gate.TrySetResult();
            await Within(removal);
            Assert.That(Created("Y"), Is.EqualTo(0), "AC3(c): Y is never created");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
        });

        /// <summary>
        /// AC3 (c) の窓（発見 C の F1）: 締切の後に取り下げた C は需要 0 の予約で Ready に達し、Ready の手順で C だけに閉鎖の印が立つ。
        /// 部分木の印はその後の撤去の開始まで立たないので、C の Ready の通知の中では N に印が無く、祖先の鎖（C）だけが閉じている。
        /// その通知から出した AddChild(N, Y) と名前だけの Add(Y) は拒まれ、Y は作られない（直接の親だけを見る判定では受理される。W5）。
        /// </summary>
        [UnityTest]
        public IEnumerator ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent() => UniTask.ToCoroutine(async () =>
        {
            Build(
                ("C", null, LoadType.OnDemand),
                ("N", "C", LoadType.NecessaryAlways),
                ("Y", "N", LoadType.OnDemand));
            var gate = Gate("C");
            using var cts = new CancellationTokenSource();
            var addC = Scenes.Add("C", cts.Token);
            await WaitAsync("F1 C loading", () => StateIs("C", SceneState.Loading));
            cts.Cancel();
            Assert.That(await CaptureAsync(addC.AsUniTask()), Is.InstanceOf<OperationCanceledException>(), "F1: C is withdrawn after the deadline");

            SceneRequest? bound = null;
            SceneRequest? nameOnly = null;
            var nClosingAtEvent = true;
            OnEvent = sceneEvent =>
            {
                if (bound == null && sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "C")
                {
                    var n = Director.GetCurrentInstance("N")!;
                    nClosingAtEvent = ((SceneInstance)n).IsClosing;
                    bound = Scenes.AddChild(n, "Y");
                    nameOnly = Scenes.Add("Y");
                }
            };

            gate.TrySetResult();
            var c = addC.Instance!;
            await WaitAsync("F1 C ended", () => Ended(c));
            Assert.That(bound, Is.Not.Null, "F1: the requests were issued from C's Ready event");
            Assert.That(nClosingAtEvent, Is.False, "F1: N itself is not marked at C's Ready event (only the ancestor chain is closing)");
            Assert.That(bound!.Status, Is.EqualTo(SceneRequestStatus.Rejected), "F1: AddChild(N, Y) is rejected");
            Assert.That(bound.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), "F1: AddChild(N, Y) rejection");
            Assert.That(nameOnly!.Status, Is.EqualTo(SceneRequestStatus.Rejected), "F1: Add(Y) is rejected");
            Assert.That(nameOnly.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), "F1: Add(Y) rejection");
            await WaitAsync("F1 settled", () => Director.LiveGenerationCount == 0);
            Assert.That(Created("Y"), Is.EqualTo(0), "F1: Y is never created");
            Assert.That((await Within(c.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn), "F1: C ends as withdrawn after Ready");
        });

        /// <summary>
        /// N1 の「祖先の鎖の全部」（C' 1 巡目の R1）: 140 段の NecessaryAlways の鎖 L0〜L139 と、最深の L139 の下でロード中の OnDemand の子 D。
        /// Remove(L0) の drain の間に、最深の L139 への AddChild は Rejected(ParentLeaving)。Remove(L0) は D と全部の段の終端の後に完了する。
        /// 段数は、走査を 64 段で打ち切る誤りが両方の言明で赤になる深さ（根から 64 段より深い世代に印が立たず、最深から 64 段辿っても
        /// 印の無い区間に留まる）。
        /// </summary>
        [UnityTest]
        public IEnumerator DeepChain_ClosesAndRejectsBeyondAnyFixedDepth() => UniTask.ToCoroutine(async () =>
        {
            const int levels = 140;
            var nodes = new List<(string Id, string? Parent, LoadType LoadType)>(levels + 2);
            for (var i = 0; i < levels; i++)
            {
                nodes.Add(("L" + i, i == 0 ? null : "L" + (i - 1), i == 0 ? LoadType.OnDemand : LoadType.NecessaryAlways));
            }

            var deepest = "L" + (levels - 1);
            nodes.Add(("D", deepest, LoadType.OnDemand));
            nodes.Add(("Y", deepest, LoadType.OnDemand));
            Build(nodes.ToArray());

            var root = await StableRoot("L0");
            var bottom = Director.GetCurrentInstance(deepest)!;
            Assert.That(bottom.HasReachedReady, Is.True, "R1: the deepest level is Ready (premise)");
            var gate = Gate("D");
            var addD = Scenes.AddChild(bottom, "D");
            var d = addD.Instance!;
            await WaitAsync("R1 D loading", () => StateIs("D", SceneState.Loading));

            var order = new List<string>();
            TrackEnd(d, order, "D");
            TrackEnd(bottom, order, deepest);
            TrackEnd(root, order, "L0");
            var removal = Scenes.Remove(root);
            var atCompletion = AtCompletion(removal);

            var late = Scenes.AddChild(bottom, "Y");
            Assert.That(late.Status, Is.EqualTo(SceneRequestStatus.Rejected), "R1: AddChild under the deepest level is rejected");
            Assert.That(late.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), "R1: rejection reason");
            await HoldAsync("R1 held", () => !removal.IsSettled && !Ended(d) && !Ended(bottom));

            gate.TrySetResult();
            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null, "R1: Remove(L0) completes normally");
            Assert.That(order, Is.EqualTo(new[] { "D", deepest, "L0" }), "R1: the deepest descendants end before the root");
            Assert.That(result.Requests, Is.EqualTo(0), "R1: no admitted request at completion");
            Assert.That(result.Live, Is.EqualTo(0), "R1: no live generation at completion");
            Assert.That(Created("Y"), Is.EqualTo(0), "R1: Y is never created");
        });

        /// <summary>AC3 (d): P の PreUnloading の通知から同期に出した AddChild(P) も拒む（閉じ始めの印は通知の前に立つ）。</summary>
        [UnityTest]
        public IEnumerator ClosingParent_RejectsFromPreUnloadingEvent() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            SceneRequest? reentrant = null;
            OnEvent = sceneEvent =>
            {
                if (reentrant == null && IsState(sceneEvent, SceneState.PreUnloading, "P"))
                {
                    reentrant = Scenes.AddChild(p, "D");
                }
            };

            await Within(Scenes.Remove(p));
            Assert.That(reentrant, Is.Not.Null);
            Assert.That(reentrant!.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC3(d)");
            Assert.That(reentrant.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving), "AC3(d)");
            Assert.That(Created("D"), Is.EqualTo(0));
        });

        /// <summary>AC3 (e): P の PreLoaded の通知から同期に Remove(P) を出すと、P の IncrementalAlways の子は作られない（Factory 0 回）。</summary>
        [UnityTest]
        public IEnumerator RemoveFromPreLoadedEvent_DoesNotSpawnIncrementalChild() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            SceneRequest? addP = null;
            SceneRemoval? removal = null;
            OnEvent = sceneEvent =>
            {
                if (removal == null && IsState(sceneEvent, SceneState.PreLoaded, "P"))
                {
                    // 通知は Add の呼び出しの中で同期に来る（Add の戻りの前）。名前で引く。
                    removal = Scenes.Remove("P");
                }
            };

            addP = Scenes.Add("P");
            await WaitAsync("AC3(e) removal issued", () => removal != null);
            await Within(removal!);
            await HoldAsync("AC3(e) settled", () => !Director.ContainsScene("P") && !Director.ContainsScene("I"));
            Assert.That(Created("I"), Is.EqualTo(0), "AC3(e): the IncrementalAlways child is not created");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
        });

        /// <summary>
        /// AC3 (f): 旧い P の撤去の間に Add("P") で次の世代 P' を受理した後の Add("D") は、P' に結ばれ（P' の Ready の後に P' の子として作られ）、
        /// 旧い P の下に登録されない。
        /// </summary>
        [UnityTest]
        public IEnumerator NameOnlyAddAfterNextGeneration_BindsToNextGeneration() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var oldP = await StableRoot("P");
            var afterGate = new UniTaskCompletionSource();
            Factory.GetCreated("P").AfterUnLoadAction = () => afterGate.Task;
            var removal = Scenes.Remove(oldP);
            await WaitAsync("AC3(f) old P in AfterUnload", () => Factory.GetCreated("P").AfterUnLoadCalled);

            var addNext = Scenes.Add("P");
            var next = addNext.Instance!;
            Assert.That(next, Is.Not.SameAs(oldP), "AC3(f): the next generation");
            var dCreatedAfterNextReady = false;
            OnCreate("D", _ => dCreatedAfterNextReady = next.HasReachedReady);
            var addD = Scenes.Add("D");
            Assert.That(addD.Status, Is.Not.EqualTo(SceneRequestStatus.Rejected), "AC3(f): admitted under the next generation");
            await HoldAsync("AC3(f) D waits", () => Created("D") == 0);

            afterGate.TrySetResult();
            await Within(removal);
            var d = await Within(addD);
            Assert.That(d.Parent, Is.SameAs(next), "AC3(f): D is bound to P'");
            Assert.That(dCreatedAfterNextReady, Is.True, "AC3(f): D is created after P' is Ready");
            Assert.That(Created("P"), Is.EqualTo(2), "AC3(f): the old P and P'");
            Assert.That(Created("D"), Is.EqualTo(1));
        });

        /// <summary>
        /// AC3 (g): 閉じ始めの区間で決着した要求の継続（OCE の catch）と取消の callback から、同期に子孫への Remove・AddChild・名前だけの Add を出す。
        /// drain は取りこぼさず、二重に減らさず、0 になる前に完了しない。
        /// </summary>
        [UnityTest]
        public IEnumerator ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion() => UniTask.ToCoroutine(async () =>
        {
            Build(
                ("P", null, LoadType.OnDemand),
                ("A", "P", LoadType.OnDemand),
                ("B", "P", LoadType.OnDemand),
                ("C", "P", LoadType.OnDemand),
                ("X", "A", LoadType.OnDemand));
            var p = await StableRoot("P");

            // A: 締切の後のロード中（drain の Loading の member）。
            var aGate = Gate("A");
            var addA = Scenes.AddChild(p, "A");
            var a = addA.Instance!;
            await WaitAsync("AC3(g) A loading", () => StateIs("A", SceneState.Loading));

            // C の旧い世代を撤去の途中で止め、名前だけの Add で次の世代 C'（未登録で通過を待つ）を受理する。
            var oldC = await Within(Scenes.AddChild(p, "C"));
            var cAfter = new UniTaskCompletionSource();
            Factory.GetCreated("C").AfterUnLoadAction = () => cAfter.Task;
            var oldCRemoval = Scenes.Remove(oldC);
            await WaitAsync("AC3(g) old C in AfterUnload", () => Factory.GetCreated("C").AfterUnLoadCalled);
            var nextC = Scenes.Add("C");
            Assert.That(nextC.Instance, Is.Not.SameAs(oldC));

            var reentered = new List<string>();
            void Reenter(string from)
            {
                reentered.Add(from);
                var joined = Scenes.Remove(a);
                reentered.Add(from + ":remove:" + (joined.IsSettled ? "settled" : "pending"));
                reentered.Add(from + ":addChild:" + Scenes.AddChild(a, "X").Status);
                reentered.Add(from + ":add:" + Scenes.Add("X").Status);
            }

            // B: 締切の前の PreLoad で止め、取消の callback から再入する（取消の callback は閉じ始めの区間の後で走る）。
            OnCreate("B", scene => scene.PreLoadAction = ct =>
            {
                ct.Register(() => Reenter("cancel"));
                return UniTask.Never(ct);
            });
            Scenes.AddChild(p, "B");
            await WaitAsync("AC3(g) B preloading", () => StateIs("B", SceneState.PreLoading));

            // 閉じ始めの区間で決着した C' の要求の継続（例外の catch）から再入する。
            ReenterOnFailure(nextC, () => Reenter("continuation")).Forget();

            var removal = Scenes.Remove(p);
            var atCompletion = AtCompletion(removal);
            Assert.That(reentered, Has.Member("cancel"), "AC3(g): re-entered from the cancel callback");
            Assert.That(reentered, Has.Member("continuation"), "AC3(g): re-entered from the settled request's continuation");
            Assert.That(reentered, Has.No.Member("cancel:addChild:Ready"));
            Assert.That(reentered, Has.Member("cancel:addChild:Rejected"));
            Assert.That(reentered, Has.Member("continuation:add:Rejected"));
            await HoldAsync("AC3(g) held while A loads", () => !removal.IsSettled && !Ended(p));

            aGate.TrySetResult();
            await HoldAsync("AC3(g) held while old C is in AfterUnload", () => !removal.IsSettled);
            cAfter.TrySetResult();
            var result = await Within(atCompletion);
            Assert.That(result.Failure, Is.Null);
            Assert.That(Ended(a) && Ended(oldC), Is.True, "AC3(g): the subtree ended before completion");
            Assert.That(result.Live, Is.EqualTo(0), "AC3(g): the subtree is empty at completion");
            Assert.That(result.Requests, Is.EqualTo(0));
            Assert.That(Created("X"), Is.EqualTo(0));
            Assert.That(Created("P"), Is.EqualTo(1));
            await Within(oldCRemoval);
        });

        private static async UniTaskVoid ReenterOnFailure(SceneRequest request, Action reenter)
        {
            try
            {
                await request;
            }
            catch (SceneNotReadyException)
            {
                reenter();
            }
        }

        // ─── AC4: 同じ名前の次の世代 ───

        /// <summary>
        /// AC4: P の AfterUnLoadAction を止めた間に Add("P")。次の世代の Factory は旧い P の asset の解放と Removed:P の後。
        /// Remove(P) は次の世代の Ready を待たない。
        /// </summary>
        [UnityTest]
        public IEnumerator SameNameNextGeneration_AfterRelease_RemoveDoesNotWait() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand));
            OnCreate("P", scene => scene.LoadedAction = async ct =>
            {
                await scene.LoadSceneScopedAssetForTest<GameObject>(AssetKey.FromAddress("ss2/p-asset"), ct);
            });
            var oldP = await StableRoot("P");
            var afterGate = new UniTaskCompletionSource();
            Factory.GetCreated("P").AfterUnLoadAction = () => afterGate.Task;
            var releasedBefore = _backend.ReleasedAssets.Count;
            var removal = Scenes.Remove(oldP);
            await WaitAsync("AC4 old P in AfterUnload", () => Factory.GetCreated("P").AfterUnLoadCalled);

            var releasedAtNextFactory = -1;
            var removedEventsAtNextFactory = -1;
            OnCreate("P", _ =>
            {
                releasedAtNextFactory = _backend.ReleasedAssets.Count - releasedBefore;
                removedEventsAtNextFactory = CountEvents("Removed:P");
            });
            var nextGate = Gate("P");
            var addNext = Scenes.Add("P");
            Assert.That(addNext.Instance, Is.Not.Null.And.Not.SameAs(oldP), "AC4: the next generation reference, synchronously");
            await HoldAsync("AC4 next waits", () => Created("P") == 1);

            afterGate.TrySetResult();
            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(addNext.Status, Is.EqualTo(SceneRequestStatus.Pending), "AC4: Remove(P) does not wait for the next generation");
            nextGate.TrySetResult();
            await Within(addNext);
            Assert.That(releasedAtNextFactory, Is.GreaterThanOrEqualTo(1), "AC4: the old asset is released before the next factory");
            Assert.That(removedEventsAtNextFactory, Is.EqualTo(1), "AC4: Removed:P before the next factory");
        });

        // ─── AC7: drain の途中の閉鎖 ───

        /// <summary>
        /// AC7: drain の間に Director を Dispose すると、Remove(P) は ObjectDisposedException、P・C は DirectorClosed、Removed の通知 0。
        /// 解放の失敗の後の閉鎖でも Remove の await は ObjectDisposedException で、ReleaseFailed で終わった個体の WhenEnded は変わらない。
        /// </summary>
        [UnityTest]
        public IEnumerator DisposeDuringDrain_DirectorClosed() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            Gate("C");
            var c = Scenes.AddChild(p, "C").Instance!;
            await WaitAsync("AC7 C loading", () => StateIs("C", SceneState.Loading));
            var removal = Scenes.Remove(p);
            await HoldAsync("AC7 draining", () => !removal.IsSettled);

            Director.Dispose();
            var failure = await CaptureAsync(removal.AsUniTask());
            Assert.That(failure, Is.InstanceOf<ObjectDisposedException>(), "AC7: Remove fails with closure");
            Assert.That((await Within(p.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
            Assert.That((await Within(c.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
            Assert.That(CountEvents("Removed:P") + CountEvents("Removed:C"), Is.EqualTo(0), "AC7: no Removed event");

            // 解放の失敗の後の閉鎖。
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p2 = await StableRoot("P");
            var c2 = await Within(Scenes.AddChild(p2, "C"));
            var pAfter = new UniTaskCompletionSource();
            Factory.GetCreated("P").AfterUnLoadAction = () => pAfter.Task;
            Director.UnitySceneUnloadAction = id => id == "C" ? UniTask.FromException(new InvalidOperationException("ss2 ac7 release fault")) : UniTask.CompletedTask;
            LogAssert.Expect(LogType.Exception, new Regex("ss2 ac7 release fault"));
            var removal2 = Scenes.Remove(p2);
            await WaitAsync("AC7 P in AfterUnload", () => Factory.GetCreated("P").AfterUnLoadCalled);
            Assert.That((await Within(c2.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed));

            Director.Dispose();
            var failure2 = await CaptureAsync(removal2.AsUniTask());
            Assert.That(failure2, Is.InstanceOf<ObjectDisposedException>(), "AC7: closure wins over the release failure");
            Assert.That((await Within(c2.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "AC7: the ReleaseFailed end stays");
        });

        // ─── AC8: 停止を作らない ───

        /// <summary>
        /// AC8 (b) Result の形: 祖先 R の部分木に締切の後のロード中の子 L があり、Stable の子 H の OnStabled が旧い UnloadScene(R) を await する。
        /// L の止めを外すと全部の個体が終わり、Unload と hook が戻る。
        /// </summary>
        [UnityTest]
        public IEnumerator ResultShape_StabledAwaitsLegacyUnloadOfAncestor_Converges() => UniTask.ToCoroutine(async () =>
        {
            Build(("R", null, LoadType.OnDemand), ("L", "R", LoadType.OnDemand), ("H", "R", LoadType.OnDemand));
            var r = await StableRoot("R");
            var lGate = Gate("L");
            var l = Scenes.AddChild(r, "L").Instance!;
            await WaitAsync("AC8(b) L loading", () => StateIs("L", SceneState.Loading));

            var hookStarted = false;
            var hookReturned = false;
            OnCreate("H", scene => scene.StabledAction = async () =>
            {
                hookStarted = true;
                await Director.UnloadScene("R");
                hookReturned = true;
            });
            var h = Scenes.AddChild(r, "H").Instance!;
            await WaitAsync("AC8(b) hook started", () => hookStarted);
            await HoldAsync("AC8(b) held", () => !hookReturned && !Ended(r));

            lGate.TrySetResult();
            await WaitAsync("AC8(b) converged", () => hookReturned && Ended(r) && Ended(l) && Ended(h));
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
        });

        /// <summary>
        /// AC8 (c): 閉じ始めの後に Active になる子 L の StabledAction が await Remove(P)（別の場合に旧い UnloadScene(P)）をする。
        /// hook が実際に始まって await に入った事を言明してから止めを外す。L は Ready に達しない。
        /// </summary>
        [UnityTest]
        public IEnumerator LateActiveChild_StabledAwaitsParentRemoval_Converges() => UniTask.ToCoroutine(async () =>
        {
            foreach (var legacy in new[] { false, true })
            {
                var label = legacy ? "AC8(c) legacy" : "AC8(c) new";
                Build(("P", null, LoadType.OnDemand), ("L", "P", LoadType.OnDemand));
                var p = await StableRoot("P");
                var pPreUnload = new UniTaskCompletionSource();
                Factory.GetCreated("P").PreUnLoadAction = () => pPreUnload.Task;
                var lGate = Gate("L");
                var hookEntered = false;
                var hookReturned = false;
                OnCreate("L", scene => scene.StabledAction = async () =>
                {
                    hookEntered = true;
                    if (legacy)
                    {
                        await Director.UnloadScene("P");
                    }
                    else
                    {
                        await Scenes.Remove(p);
                    }

                    hookReturned = true;
                });
                var addL = Scenes.AddChild(p, "L");
                var l = addL.Instance!;
                await WaitAsync(label + " L loading", () => StateIs("L", SceneState.Loading));
                var removal = Scenes.Remove(p);

                lGate.TrySetResult();
                await WaitAsync(label + " hook entered", () => hookEntered);
                await HoldAsync(label + " hook awaiting", () => !hookReturned && !removal.IsSettled);

                pPreUnload.TrySetResult();
                await Within(removal);
                await WaitAsync(label + " hook returned", () => hookReturned);
                var lEnd = await Within(l.WhenEnded);
                Assert.That(lEnd.ReachedReady, Is.False, label + ": L does not reach Ready");
                Assert.That(lEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), label);
                Assert.That(Director.LiveGenerationCount, Is.EqualTo(0), label);
            }
        });

        /// <summary>AC8 (d): Remove(P) の待ちの token を drain の途中で取り消すと、待ち手は OCE、drain は続き P と子が終わる。</summary>
        [UnityTest]
        public IEnumerator RemoveWaitCanceled_DrainContinues() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var gate = Gate("C");
            var c = Scenes.AddChild(p, "C").Instance!;
            await WaitAsync("AC8(d) C loading", () => StateIs("C", SceneState.Loading));
            using var cts = new CancellationTokenSource();
            var removal = Scenes.Remove(p, cts.Token);
            cts.Cancel();
            Assert.That(await CaptureAsync(removal.AsUniTask()), Is.InstanceOf<OperationCanceledException>(), "AC8(d)");

            gate.TrySetResult();
            await Within(p.WhenEnded);
            Assert.That(Ended(c), Is.True, "AC8(d): the drain continued");
            Assert.That((await Within(Scenes.Remove(p))).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
        });

        // ─── AC9: 撤去の所有と合流 ───

        /// <summary>AC9 (a): 子 C が自分の Remove(C) で AfterUnLoadAction に止まっている時の Remove(P) は、C の終わりの後に完了する。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_WaitsChildOwnedByOtherRemoval() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var c = await Within(Scenes.AddChild(p, "C"));
            var cAfter = new UniTaskCompletionSource();
            Factory.GetCreated("C").AfterUnLoadAction = () => cAfter.Task;
            var childRemoval = Scenes.Remove(c);
            await WaitAsync("AC9(a) C in AfterUnload", () => Factory.GetCreated("C").AfterUnLoadCalled);

            var order = new List<string>();
            TrackEnd(c, order, "C");
            TrackEnd(p, order, "P");
            var removal = Scenes.Remove(p);
            await HoldAsync("AC9(a) held", () => !removal.IsSettled && !Ended(p));

            cAfter.TrySetResult();
            await Within(removal);
            await Within(childRemoval);
            Assert.That(order, Is.EqualTo(new[] { "C", "P" }));
            Assert.That(UnloadCount("C"), Is.EqualTo(1), "AC9(a): C is unloaded once");
        });

        /// <summary>AC9 (b): 子 C に旧い Unload の保留（締切の後）が立っている時の Remove(P)。C は 1 回だけ外れ、Remove(P) はその後に完了する。</summary>
        [UnityTest]
        public IEnumerator ParentRemove_ConsumesChildPendingUnloadOnce() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var gate = Gate("C");
            var c = Scenes.AddChild(p, "C").Instance!;
            await WaitAsync("AC9(b) C loading", () => StateIs("C", SceneState.Loading));
            await Within(Director.UnloadScene("C"));
            Assert.That(Director.HasPendingUnload("C"), Is.True, "AC9(b): the legacy pending unload is set");

            var order = new List<string>();
            TrackEnd(c, order, "C");
            TrackEnd(p, order, "P");
            var removal = Scenes.Remove(p);
            await HoldAsync("AC9(b) held", () => !removal.IsSettled);

            gate.TrySetResult();
            await Within(removal);
            Assert.That(order, Is.EqualTo(new[] { "C", "P" }));
            Assert.That(UnloadCount("C"), Is.EqualTo(1), "AC9(b): C is unloaded once");
            Assert.That(CountEvents("Removed:C"), Is.EqualTo(1));
        });

        /// <summary>AC9 (c): P の drain の間に子 C へ新しい Remove(C) を出すと、例外なく C の終わりで完了する（P と同じ撤去に合流する）。</summary>
        [UnityTest]
        public IEnumerator ChildRemoveDuringParentDrain_Joins() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var gate = Gate("C");
            var c = Scenes.AddChild(p, "C").Instance!;
            await WaitAsync("AC9(c) C loading", () => StateIs("C", SceneState.Loading));
            var removal = Scenes.Remove(p);
            var childRemoval = Scenes.Remove(c);
            await HoldAsync("AC9(c) held", () => !removal.IsSettled && !childRemoval.IsSettled);

            gate.TrySetResult();
            var childEnd = await Within(childRemoval);
            Assert.That(childEnd.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC9(c): C ends with its parent's removal");
            await Within(removal);
            Assert.That(UnloadCount("C"), Is.EqualTo(1));
        });

        /// <summary>
        /// AC9 (d) 重なる drain: C が自分の Remove(C) で drain 中（孫 G を締切の後で止める）の時に Remove(P)。G の到達と終端は両方の drain に届き、
        /// G の止めを外すと G → C → P の順に完了する。
        /// </summary>
        [UnityTest]
        public IEnumerator OverlappingDrains_ChildAndParent_BothCompleteInOrder() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("G", "C", LoadType.OnDemand));
            var p = await StableRoot("P");
            var c = await Within(Scenes.AddChild(p, "C"));
            var gate = Gate("G");
            var g = Scenes.AddChild(c, "G").Instance!;
            await WaitAsync("AC9(d) G loading", () => StateIs("G", SceneState.Loading));

            var order = new List<string>();
            TrackEnd(g, order, "G");
            var childRemoval = Scenes.Remove(c);
            Track(childRemoval.AsUniTask(), order, "Remove(C)").Forget();
            var removal = Scenes.Remove(p);
            Track(removal.AsUniTask(), order, "Remove(P)").Forget();
            await HoldAsync("AC9(d) held", () => !removal.IsSettled && !childRemoval.IsSettled);

            gate.TrySetResult();
            await Within(removal);
            await Within(childRemoval);
            Assert.That(order.IndexOf("G"), Is.LessThan(order.IndexOf("Remove(C)")), "AC9(d): G before C");
            Assert.That(order.IndexOf("Remove(C)"), Is.LessThan(order.IndexOf("Remove(P)")), "AC9(d): C before P");
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
        });

        // ─── AC10: 木の中の保留の消費 ───

        /// <summary>
        /// AC10: IncrementalAlways の子と、子の Add が祖先として自動生成した個体が、締切の後のロード中に祖先の Remove を受ける。
        /// どちらも 1 回だけ外れ、祖先の Remove はその後に完了する。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentRemove_ConsumesPendingOfIncrementalAndAutoAncestor() => UniTask.ToCoroutine(async () =>
        {
            Build(
                ("R", null, LoadType.OnDemand),
                ("I", "R", LoadType.IncrementalAlways),
                ("M", "R", LoadType.OnDemand),
                ("K", "M", LoadType.OnDemand));
            var iGate = Gate("I");
            var r = await StableRoot("R");
            await WaitAsync("AC10 I loading", () => StateIs("I", SceneState.Loading));
            var mGate = Gate("M");
            var addK = Scenes.Add("K");
            await WaitAsync("AC10 M loading", () => StateIs("M", SceneState.Loading));
            var i = Director.GetCurrentInstance("I")!;
            var m = Director.GetCurrentInstance("M")!;

            var order = new List<string>();
            TrackEnd(i, order, "I");
            TrackEnd(m, order, "M");
            TrackEnd(r, order, "R");
            var removal = Scenes.Remove(r);
            await HoldAsync("AC10 held", () => !removal.IsSettled && !Ended(i) && !Ended(m));

            iGate.TrySetResult();
            mGate.TrySetResult();
            await Within(removal);
            Assert.That(order.IndexOf("R"), Is.EqualTo(2), "AC10: R ends after I and M");
            Assert.That(UnloadCount("I"), Is.EqualTo(1), "AC10: I is removed once");
            Assert.That(UnloadCount("M"), Is.EqualTo(1), "AC10: M is removed once");
            Assert.That(await CaptureAsync(addK.AsUniTask()), Is.InstanceOf<SceneNotReadyException>());
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));
        });

        // ─── AC13: 診断 ───

        /// <summary>
        /// AC13: C の LoadedAction を止めた drain の間の写しに、P の行で閉じ始めと部分木の残り、C の行で回収の予約と段。止めを外すと P・C の行が無い。
        /// 解放の失敗で隔離した名前は行に releaseFailed が出る。
        /// </summary>
        [UnityTest]
        public IEnumerator StuckDrain_SnapshotShowsSubtreeAndReservations() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await StableRoot("P");
            var loadedGate = new UniTaskCompletionSource();
            OnCreate("C", scene => scene.LoadedAction = _ => loadedGate.Task);
            Scenes.AddChild(p, "C");
            await WaitAsync("AC13 C in OnLoaded", () => Factory.WasCreated("C") && Factory.GetCreated("C").LoadedCalled);
            var removal = Scenes.Remove(p);

            var snapshot = Director.CaptureDebugSnapshot();
            var pRow = Row(snapshot, "P");
            var cRow = Row(snapshot, "C");
            Assert.That(pRow.Closing, Is.True, "AC13: P is closing");
            Assert.That(pRow.SubtreeRemaining, Is.GreaterThanOrEqualTo(1), "AC13: P's subtree remaining");
            Assert.That(cRow.ParentReclaim, Is.True, "AC13: C is reserved by the parent removal");
            Assert.That(cRow.Reserved, Is.False, "AC13: C still has demand (not the zero-demand reservation)");
            Assert.That(cRow.State, Is.EqualTo(SceneState.WaitLoadChildScene), "AC13: C's stage");

            loadedGate.TrySetResult();
            await Within(removal);
            var after = Director.CaptureDebugSnapshot();
            Assert.That(HasRow(after, "P") || HasRow(after, "C"), Is.False, "AC13: no rows after the drain");

            // 隔離した名前。
            var p2 = await StableRoot("P");
            var c2 = await Within(Scenes.AddChild(p2, "C"));
            Director.UnitySceneUnloadAction = id => id == "C" ? UniTask.FromException(new InvalidOperationException("ss2 ac13 release fault")) : UniTask.CompletedTask;
            LogAssert.Expect(LogType.Exception, new Regex("ss2 ac13 release fault"));
            await CaptureAsync(Scenes.Remove(p2).AsUniTask());
            Assert.That((await Within(c2.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed));
            var quarantined = Row(Director.CaptureDebugSnapshot(), "C");
            Assert.That(quarantined.ReleaseFailed, Is.True, "AC13: releaseFailed on the quarantined row");
        });

        private static SceneDirectorDebugSnapshot.SceneEntry Row(SceneDirectorDebugSnapshot snapshot, string id)
        {
            foreach (var entry in snapshot.Scenes)
            {
                if (entry.Id == id)
                {
                    return entry;
                }
            }

            Assert.Fail("no row for " + id);
            return default;
        }

        private static bool HasRow(SceneDirectorDebugSnapshot snapshot, string id)
        {
            foreach (var entry in snapshot.Scenes)
            {
                if (entry.Id == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
