#nullable enable

using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 旧い入口（AddScene・UnloadScene・BeginAdd・BeginUnload）の互換の表（§4.10 の行）を、実 Director の合成の木で見る。
    /// 旧い入口は同じ個体の規則の上で、要求の戻り方だけを今と同じに写す。
    /// </summary>
    [TestFixture]
    public sealed class SceneLegacyCompatTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        private static bool IsScene(TestSceneBase created, string id) => created.SceneResource.Identity == id;

        // ─── 保つ ───

        /// <summary>B2: 受理の後に親が撤去され、取消を見ない PreLoad が戻った後、旧い Add は InvalidOperationException。新しい入口は ParentRemoved。</summary>
        [UnityTest]
        public IEnumerator ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Director.AddScene("P", null, CancellationToken.None);
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "C"))
                {
                    // 取消を見ない PreLoad。
                    created.PreLoadAction = _ => gate.Task;
                }
            };

            var legacy = Director.AddScene("C", null, CancellationToken.None);
            var request = Scenes.Add("C");
            await WaitAsync("B2 child preloading", () => StateIs("C", SceneState.PreLoading));
            var unload = Director.UnloadScene("P");
            await WaitAsync("B2 parent removed", () => !Director.ContainsScene("P"));
            gate.TrySetResult();

            Assert.That(await CaptureAsync(legacy), Is.InstanceOf<InvalidOperationException>(), "B2: legacy Add keeps the old type");
            var failure = await CaptureAsync(request.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), "B2: new request is not ready");
            Assert.That(((SceneNotReadyException)failure!).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            await unload;
            Assert.That(Director.ContainsScene("C"), Is.False, "B2: the child is not left");
        });

        /// <summary>afterOnLoadedTask の例外で要求は失敗するが、個体は残る（要求ごとの後処理は個体を終わらせない）。</summary>
        [UnityTest]
        public IEnumerator AfterOnLoadedTaskFault_RequestFails_InstanceStays()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 after task fault");
            var captured = await CaptureAsync(Director.AddScene("Solo", () => UniTask.FromException(fault), CancellationToken.None));
            Assert.That(captured, Is.SameAs(fault), "the request fails with the task's exception");
            var instance = Director.GetCurrentInstance("Solo");
            Assert.That(instance, Is.Not.Null);
            await HoldAsync("instance stays", () => Director.IsSceneStable("Solo") && instance!.IsAvailable);
            Assert.That(instance!.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Pending));
        });

        /// <summary>遷移計画は旧い入口だけが起動する。新しい入口の Add は CreateTransitionPlan を呼ばない。</summary>
        [UnityTest]
        public IEnumerator NewEntry_DoesNotStartTransitionPlan()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Planner", null, LoadType.OnDemand));
            Director.Dispose();
            var factory = new PlanCountingFactory();
            Director = new TestableSceneDirector(factory, UICommon, Map, AssetManagement);

            var instance = await Scenes.Add("Planner");
            await HoldAsync("new entry ready", () => instance.IsAvailable);
            Assert.That(factory.PlanCalls, Is.EqualTo(0), "the new entry does not start the transition plan");

            await Scenes.Remove(instance);
            await Director.AddScene("Planner", null, CancellationToken.None);
            Assert.That(factory.PlanCalls, Is.EqualTo(1), "the legacy entry interprets the plan once per instance");
        });

        /// <summary>D2 a: 旧い Add の token を締切の後に取り消しても無視され、Add は正常に戻り、個体は残る。</summary>
        [UnityTest]
        public IEnumerator LegacyCancelAfterPoNR_Ignored_InstanceStays()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            using var cts = new CancellationTokenSource();
            var legacy = Director.AddScene("Solo", null, cts.Token);
            await WaitAsync("D2a loading", () => StateIs("Solo", SceneState.Loading));
            cts.Cancel();
            gate.TrySetResult();
            Assert.That(await CaptureAsync(legacy), Is.Null, "D2a: the legacy Add returns normally");
            var instance = Director.GetCurrentInstance("Solo");
            await HoldAsync("D2a instance stays", () => Director.IsSceneStable("Solo") && instance!.IsAvailable);
            Assert.That(CountEvents("Removed:Solo") + CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(0));
        });

        /// <summary>
        /// D2 d: 名前だけの旧い Add が祖先を自動生成する時、子の Unity ロードは祖先の OnStabled の完了の後に始まる（§4.9。今の順を保つ）。
        /// 子の PreLoad は今と同じく祖先の Unity ロードより前に走るので、gate の間に見るのは子の Unity ロードである。
        /// </summary>
        [UnityTest]
        public IEnumerator NameOnlyAdd_ChildStartsAfterAncestorStabled()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var stabledGate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.StabledAction = () => stabledGate.Task;
                }
            };

            var legacy = Director.AddScene("C", null, CancellationToken.None);
            await WaitAsync("D2d ancestor stable", () => CountEvents("Added:P") == 1);
            await HoldAsync(
                "D2d child unity load not started",
                () => !Director.UnitySceneLoadCallCounts.ContainsKey("C") && !StateIs("C", SceneState.Loading));
            stabledGate.TrySetResult();
            await legacy;
            Assert.That(Director.IsSceneStable("C"), Is.True);
            Assert.That(Director.UnitySceneLoadCallCounts["C"], Is.EqualTo(1));
        });

        // ─── 変える ───

        /// <summary>先発の取消で合流者にも OCE を返すのはやめる。旧い合流者は個体の結果に従い、個体は続く。</summary>
        [UnityTest]
        public IEnumerator LeaderCancel_JoinerReturnsNormally()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.PreLoadAction = ct => gate.Task.AttachExternalCancellation(ct);
            using var cts = new CancellationTokenSource();
            var leader = Director.AddScene("Solo", null, cts.Token);
            await WaitAsync("leader preloading", () => StateIs("Solo", SceneState.PreLoading));
            var joiner = Director.AddScene("Solo", null, CancellationToken.None);
            cts.Cancel();
            Assert.That(await CaptureAsync(leader), Is.InstanceOf<OperationCanceledException>(), "the leader is canceled");
            gate.TrySetResult();
            Assert.That(await CaptureAsync(joiner), Is.Null, "the joiner returns normally");
            Assert.That(Director.IsSceneStable("Solo"), Is.True, "the instance continues");
            Assert.That(CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(0));
        });

        /// <summary>
        /// 保留のある個体では、旧い Add の afterOnLoadedTask と Hide は撤去の開始の後に走る（保留の撤去は個体の Ready で始まる）。
        /// 旧い要求が戻るのは今と同じく撤去の Ended の後。
        /// </summary>
        [UnityTest]
        public IEnumerator PendingInstance_AfterTaskAndHideRunAfterRemovalStarts()
            => UniTask.ToCoroutine(async () =>
        {
            var display = new ObservingDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            ISceneInstance? instance = null;
            bool RemovalStarted() => instance!.IsClosing && (Director.HasUnloadClaim("Solo") || !Director.ContainsScene("Solo"));
            bool? startedAtTask = null;
            display.OnHide = () => display.StartedAtHide = RemovalStarted();

            var legacy = Director.AddScene(
                "Solo",
                () =>
                {
                    startedAtTask = RemovalStarted();
                    return UniTask.CompletedTask;
                },
                CancellationToken.None,
                loadingDisplay: LoadingDisplayType.BlackScreen);
            await WaitAsync("pending loading", () => StateIs("Solo", SceneState.Loading));
            instance = Director.GetCurrentInstance("Solo");
            await Director.UnloadScene("Solo");
            Assert.That(Director.HasPendingUnload("Solo"), Is.True, "the Unload is deferred");
            gate.TrySetResult();
            await legacy;

            Assert.That(startedAtTask, Is.True, "afterOnLoadedTask runs after the removal started");
            Assert.That(display.StartedAtHide, Is.True, "Hide runs after the removal started");
            Assert.That(instance!.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "the legacy Add returns after Ended");
            Assert.That(Director.ContainsScene("Solo"), Is.False);
        });

        /// <summary>合流者の token も、締切の前はその合流者の需要の取り下げとして効く。締切の後は無視する。</summary>
        [UnityTest]
        public IEnumerator JoinerToken_WithdrawsBeforePoNR_IgnoredAfter()
            => UniTask.ToCoroutine(async () =>
        {
            // 締切の前: 合流者は取り下げの時点で OCE、先発は続く。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var preLoadGate = new UniTaskCompletionSource();
            Factory.OnCreated = created => created.PreLoadAction = ct => preLoadGate.Task.AttachExternalCancellation(ct);
            var leader = Director.AddScene("Solo", null, CancellationToken.None);
            await WaitAsync("before preloading", () => StateIs("Solo", SceneState.PreLoading));
            using (var cts = new CancellationTokenSource())
            {
                var joiner = Director.AddScene("Solo", null, cts.Token);
                cts.Cancel();
                await WaitAsync("before joiner settled", () => joiner.Status != UniTaskStatus.Pending);
                Assert.That(await CaptureAsync(joiner), Is.InstanceOf<OperationCanceledException>(), "before PoNR: the joiner is withdrawn");
            }

            preLoadGate.TrySetResult();
            await leader;
            Assert.That(Director.IsSceneStable("Solo"), Is.True, "before PoNR: the leader continues");

            // 締切の後: 合流者の取消は無視され、合流者は正常に戻る。
            BuildTree(("Solo", null, LoadType.OnDemand));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var second = Director.AddScene("Solo", null, CancellationToken.None);
            await WaitAsync("after loading", () => StateIs("Solo", SceneState.Loading));
            using (var cts = new CancellationTokenSource())
            {
                var joiner = Director.AddScene("Solo", null, cts.Token);
                cts.Cancel();
                loadGate.TrySetResult();
                Assert.That(await CaptureAsync(joiner), Is.Null, "after PoNR: the joiner's cancel is ignored");
            }

            await second;
            Assert.That(Director.IsSceneStable("Solo"), Is.True);
        });

        /// <summary>SceneOperation の Request・Target は何度でも待てる（Add と Unload、同時の待ちも）。</summary>
        [UnityTest]
        public IEnumerator OperationTasks_AwaitTwice()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var add = Ops.BeginAdd("Solo");
            var firstWait = CaptureAsync(add.Request);
            var secondWait = CaptureAsync(add.Request);
            gate.TrySetResult();
            Assert.That(await firstWait, Is.Null);
            Assert.That(await secondWait, Is.Null);
            await add.Request;
            var target = await add.Target;
            Assert.That(await add.Target, Is.SameAs(target));

            var unload = Ops.BeginUnload("Solo");
            await unload.Request;
            await unload.Request;
            Assert.That(await unload.Target, Is.SameAs(target));
            Assert.That(await unload.Target, Is.SameAs(target));
        });

        /// <summary>
        /// N3: 群の締切の前（NecessaryAlways の子 N の PreLoad の間）に N を旧い Unload しても、群は止めない。
        /// P と N が Ready、N だけが後で Removed、P は残り、旧い Add は正常に戻る。
        /// （N は P の PreLoad の後に登録されるので、P の PreLoad の間には N が居ない。同じ窓の N の PreLoad の gate で見る。）
        /// </summary>
        [UnityTest]
        public IEnumerator UnloadNecessaryChildInWindow_GroupContinues()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "N"))
                {
                    created.PreLoadAction = _ => gate.Task;
                }
            };

            var legacy = Director.AddScene("P", null, CancellationToken.None);
            await WaitAsync("N3 child preloading", () => StateIs("N", SceneState.PreLoading));
            await Director.UnloadScene("N");
            gate.TrySetResult();
            Assert.That(await CaptureAsync(legacy), Is.Null, "N3: the legacy Add returns normally");
            Assert.That(CountEvents("Ready:P"), Is.EqualTo(1), "N3: P is Ready");
            Assert.That(CountEvents("Ready:N"), Is.EqualTo(1), "N3: N is Ready");
            await WaitAsync("N3 child removed", () => !Director.ContainsScene("N"));
            Assert.That(CountEvents("Removed:N"), Is.EqualTo(1), "N3: only N is removed later");
            await HoldAsync("N3 parent stays", () => Director.IsSceneStable("P"));
            Assert.That(CountEvents("CancelCleanedUp:P") + CountEvents("CancelCleanedUp:N"), Is.EqualTo(0));
        });

        /// <summary>
        /// D2 b: 名前だけの旧い Add が祖先を自動生成し、祖先のロード中に対象を旧い Unload すると、窓の中の取消になる（CancelRequested、Added 0）。
        /// 祖先は締切を越えており、需要が全部無くなったので、Ready の後に Framework が外す（§4.6 の α。Withdrawn）。
        /// </summary>
        [UnityTest]
        public IEnumerator UnloadDuringAncestorLoad_CancelsInWindow()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("World", null, LoadType.OnDemand), ("Cell", "World", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["World"] = gate;
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var legacy = Director.AddScene("Cell", null, CancellationToken.None);
                await WaitAsync("D2b ancestor loading", () => StateIs("World", SceneState.Loading) && Director.ContainsScene("Cell"));
                // 祖先は需要が無くなると Ready の後に外れるので、外れる前に個体を捕まえておく。
                var world = Director.GetCurrentInstance("World");
                await Director.UnloadScene("Cell");
                gate.TrySetResult();
                Assert.That(await CaptureAsync(legacy), Is.Null, "D2b: the legacy Add returns normally (canceled in the window)");
                Assert.That(
                    sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "CancelRequested"),
                    Is.True,
                    "D2b: the Unload records CancelRequested");
                Assert.That(CountEvents("Added:Cell"), Is.EqualTo(0), "D2b: the target does not reach Stable");
                Assert.That(CountEvents("CancelCleanedUp:Cell"), Is.EqualTo(1));
                Assert.That(world, Is.Not.Null);
                var worldEnd = await world!.WhenEnded;
                Assert.That(worldEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "D2b: the ancestor without demand is removed after Ready");
                Assert.That(worldEnd.ReachedReady, Is.True);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });

        /// <summary>D2 c: 旧い Add（締切の後）→ 旧い Unload（保留）→ 同じ名前の旧い Add は、次の世代の要求になる。</summary>
        [UnityTest]
        public IEnumerator AddAfterDeferredUnload_GetsNextGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            var first = Director.AddScene("Solo", null, CancellationToken.None);
            await WaitAsync("D2c loading", () => StateIs("Solo", SceneState.Loading));
            var old = Director.GetCurrentInstance("Solo")!;
            await Director.UnloadScene("Solo");
            var third = Director.AddScene("Solo", null, CancellationToken.None);
            Director.SceneLoadGates.Remove("Solo");
            gate.TrySetResult();
            await first;
            await third;

            Assert.That((await old.WhenEnded).Reason, Is.EqualTo(SceneEndReason.Removed), "D2c: the deferred instance is removed");
            var current = Director.GetCurrentInstance("Solo");
            Assert.That(current, Is.Not.Null.And.Not.SameAs(old), "D2c: the third request made the next generation");
            Assert.That(Director.IsSceneStable("Solo"), Is.True);
            Assert.That(Director.UnitySceneLoadCallCounts["Solo"], Is.EqualTo(2));
        });

        /// <summary>
        /// M9: 生成の失敗の回収の中で解放が投げて残った名前への旧い Add は、止まらずに保存した解放の例外で失敗する。
        /// 同じ名前の旧い Unload は今の即座の戻りのまま（LoadCanceled では InvalidOperationException、Unloading では正常）。
        /// </summary>
        [UnityTest]
        public IEnumerator LeftoverAfterReleaseFailure_LegacyAddFails()
            => UniTask.ToCoroutine(async () =>
        {
            // LoadCanceled: Unity ロードの後の OnLoaded の失敗（取消の掃除）で解放が投げる。
            await LeftoverCase(stabledFault: false, SceneState.LoadCanceled);
            // Unloading: OnStabled の失敗（3 相の回収）で解放が投げる。
            await LeftoverCase(stabledFault: true, SceneState.Unloading);
        });

        private async UniTask LeftoverCase(bool stabledFault, SceneState leftState)
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("ss1 leftover fault");
            var releaseFailure = new InvalidOperationException("ss1 leftover release fault");
            Factory.OnCreated = created =>
            {
                if (stabledFault)
                {
                    created.StabledAction = () => UniTask.FromException(fault);
                }
                else
                {
                    created.LoadedAction = _ => UniTask.FromException(fault);
                }
            };
            Director.UnitySceneUnloadAction = _ => UniTask.FromException(releaseFailure);
            // 回収の中の解放の例外は、今と同じく回収の flow が 1 回ログする（旧い Add は元の例外を受ける）。
            LogAssert.Expect(LogType.Exception, new Regex("ss1 leftover release fault"));

            Assert.That(await CaptureAsync(Director.AddScene("Solo", null, CancellationToken.None)), Is.SameAs(fault), leftState + ": the original exception");
            Assert.That(StateIs("Solo", leftState), Is.True, leftState + ": left in the expected state");

            var again = Director.AddScene("Solo", null, CancellationToken.None);
            Assert.That(again.Status, Is.Not.EqualTo(UniTaskStatus.Pending), leftState + ": the legacy Add does not wait");
            Assert.That(await CaptureAsync(again), Is.SameAs(releaseFailure), leftState + ": with the saved release exception");

            var unload = await CaptureAsync(Director.UnloadScene("Solo"));
            if (leftState == SceneState.LoadCanceled)
            {
                Assert.That(unload, Is.InstanceOf<InvalidOperationException>(), "LoadCanceled: the legacy Unload returns at once with the old exception");
            }
            else
            {
                Assert.That(unload, Is.Null, "Unloading: the legacy Unload returns at once");
            }

            Director.Dispose();
        }

        // ─── 偽物 ───

        private sealed class ObservingDisplay : ILoadingDisplay
        {
            public Action? OnHide { get; set; }

            public bool? StartedAtHide { get; set; }

            public UniTask Show(LoadingDisplayType displayType, CancellationToken ct) => UniTask.CompletedTask;

            public UniTask Hide(CancellationToken ct)
            {
                OnHide?.Invoke();
                return UniTask.CompletedTask;
            }
        }

        private sealed class PlanCountingFactory : ISceneFactory
        {
            public int PlanCalls { get; private set; }

            public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery, ISceneController sceneController)
                => new PlanCountingScene(this, sceneResource, sceneQuery, sceneController);

            private sealed class PlanCountingScene : SceneBase
            {
                private readonly PlanCountingFactory _owner;

                public PlanCountingScene(PlanCountingFactory owner, SceneResource sceneResource, ISceneQuery sceneQuery, ISceneController sceneController)
                    : base(sceneResource, sceneQuery, sceneController)
                {
                    _owner = owner;
                }

                public override SceneTransitionPlan? CreateTransitionPlan()
                {
                    _owner.PlanCalls++;
                    return null;
                }
            }
        }
    }
}
