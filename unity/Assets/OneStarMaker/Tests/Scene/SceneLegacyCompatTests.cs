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
    public sealed partial class SceneLegacyCompatTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        private static bool IsScene(TestSceneBase created, string id) => created.SceneResource.Identity == id;

        // ─── 保つ ───

        /// <summary>
        /// B2: 受理の後に親が撤去され、取消を見ない PreLoad が戻る。新しい入口は ParentRemoved。
        /// SS-2: 親は子の決着の後に外れる（PreLoad の間は親の Unload が Pending）。PreLoad が戻った時に親は辞書に残っているので、
        /// 旧い Add は SS-1 の「親が管理外」の InvalidOperationException ではなく、窓の中の取消として正常に戻る（AC9 と同じ規則）。
        /// </summary>
        [UnityTest]
        public IEnumerator ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            await Within(Director.AddScene("P", null, CancellationToken.None));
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
            var unload = Director.UnloadScene("P").Preserve();
            await HoldAsync(
                "B2 parent waits for the child",
                () => Director.ContainsScene("P") && unload.Status == UniTaskStatus.Pending);
            gate.TrySetResult();

            Assert.That(await CaptureAsync(legacy), Is.Null, "B2 (SS-2): the legacy Add returns normally as a cancel in the window");
            var failure = await CaptureAsync(request.AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>(), "B2: new request is not ready");
            Assert.That(((SceneNotReadyException)failure!).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
            await Within(unload);
            Assert.That(Director.ContainsScene("C"), Is.False, "B2: the child is not left");
            Assert.That(Director.ContainsScene("P"), Is.False, "B2: the parent leaves after the child");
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
            await Within(legacy);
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
            await Within(Director.UnloadScene("Solo"));
            Assert.That(Director.HasPendingUnload("Solo"), Is.True, "the Unload is deferred");
            gate.TrySetResult();
            await Within(legacy);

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
            await Within(leader);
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

            await Within(second);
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
            Assert.That(await Within(firstWait), Is.Null);
            Assert.That(await Within(secondWait), Is.Null);
            await Within(add.Request);
            var target = await Within(add.Target);
            Assert.That(await Within(add.Target), Is.SameAs(target));

            var unload = Ops.BeginUnload("Solo");
            await Within(unload.Request);
            await Within(unload.Request);
            Assert.That(await Within(unload.Target), Is.SameAs(target));
            Assert.That(await Within(unload.Target), Is.SameAs(target));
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
            await Within(Director.UnloadScene("N"));
            gate.TrySetResult();
            Assert.That(await CaptureAsync(legacy), Is.Null, "N3: the legacy Add returns normally");
            Assert.That(CountEvents("Ready:P"), Is.EqualTo(1), "N3: P is Ready");
            Assert.That(CountEvents("Ready:N"), Is.EqualTo(1), "N3: N is Ready");
            await WaitAsync("N3 child removed", () => !Director.ContainsScene("N"));
            Assert.That(CountEvents("Removed:N"), Is.EqualTo(1), "N3: only N is removed later");
            Assert.That(IndexOfEvent("Ready:P"), Is.LessThan(IndexOfEvent("Removed:N")), "N3: N is removed after P's Ready");
            await HoldAsync("N3 parent stays", () => Director.IsSceneStable("P"));
            Assert.That(CountEvents("CancelCleanedUp:P") + CountEvents("CancelCleanedUp:N"), Is.EqualTo(0));
        });

        /// <summary>
        /// N3・T26 の旧い入口: NecessaryAlways の子 N が Ready に達した後・群の根 P の Ready の前に N を旧い Unload しても
        /// （N の Ready の通知の中、または P の OnLoaded の gate の中）、旧い Unload は保留で即時に正常に戻り、N は P の OnLoaded の時に居て、
        /// Ready:P の後に外れる。
        /// </summary>
        [UnityTest]
        public IEnumerator LegacyUnloadNecessaryChildBeforeRootReady_WaitsForRoot()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var fromNotification in new[] { true, false })
            {
                var label = fromNotification ? "legacy Unload from N's Ready notification" : "legacy Unload inside P's OnLoaded";
                BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                var loadedGate = new UniTaskCompletionSource();
                var loadedEntered = false;
                var nPresentAtLoaded = false;
                var preUnloadingAtLoaded = -1;
                UniTask? unload = null;
                ISceneInstance? child = null;
                Factory.OnCreated = created =>
                {
                    if (!IsScene(created, "P"))
                    {
                        return;
                    }

                    created.LoadedAction = async _ =>
                    {
                        loadedEntered = true;
                        if (!fromNotification)
                        {
                            await loadedGate.Task;
                        }

                        nPresentAtLoaded = Director.ContainsScene("N");
                        preUnloadingAtLoaded = CountEvents("PreUnloading:N");
                    };
                };
                OnEvent = sceneEvent =>
                {
                    if (fromNotification && sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "N")
                    {
                        child = sceneEvent.Instance;
                        unload = Director.UnloadScene("N");
                    }
                };

                var request = Scenes.Add("P");
                if (!fromNotification)
                {
                    await WaitAsync(label + " P OnLoaded entered", () => loadedEntered);
                    child = Scenes.Find("N");
                    Assert.That(child?.HasReachedReady, Is.True, label + ": N is Ready before P's OnLoaded");
                    await Within(Director.UnloadScene("N"));
                    await HoldAsync(label + " N stays while P is in OnLoaded", () => CountEvents("PreUnloading:N") == 0 && Director.ContainsScene("N"));
                    loadedGate.TrySetResult();
                }
                else
                {
                    Assert.That(unload, Is.Not.Null, label);
                }

                var parent = await Within(request);
                if (unload is { } pending)
                {
                    Assert.That(await CaptureAsync(pending), Is.Null, label + ": the legacy Unload returns normally");
                }

                Assert.That(child, Is.Not.Null, label);
                var end = await Within(child!.WhenEnded);
                Assert.That(nPresentAtLoaded, Is.True, label + ": N exists when P's OnLoaded runs");
                Assert.That(preUnloadingAtLoaded, Is.EqualTo(0), label + ": N's removal has not started at P's OnLoaded");
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed), label);
                Assert.That(end.ReachedReady, Is.True, label);
                Assert.That(IndexOfEvent("Ready:P"), Is.GreaterThanOrEqualTo(0), label);
                Assert.That(IndexOfEvent("Ready:P"), Is.LessThan(IndexOfEvent("PreUnloading:N")), label + ": N leaves after P's Ready");
                Assert.That(parent.IsAvailable, Is.True, label + ": P stays");
                Director.Dispose();
            }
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
                await Within(Director.UnloadScene("Cell"));
                gate.TrySetResult();
                Assert.That(await CaptureAsync(legacy), Is.Null, "D2b: the legacy Add returns normally (canceled in the window)");
                Assert.That(
                    sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "CancelRequested"),
                    Is.True,
                    "D2b: the Unload records CancelRequested");
                Assert.That(CountEvents("Added:Cell"), Is.EqualTo(0), "D2b: the target does not reach Stable");
                Assert.That(CountEvents("CancelCleanedUp:Cell"), Is.EqualTo(1));
                Assert.That(world, Is.Not.Null);
                var worldEnd = await Within(world!.WhenEnded);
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
            await Within(Director.UnloadScene("Solo"));
            var third = Director.AddScene("Solo", null, CancellationToken.None);
            Director.SceneLoadGates.Remove("Solo");
            gate.TrySetResult();
            await Within(first);
            await Within(third);

            Assert.That((await Within(old.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), "D2c: the deferred instance is removed");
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

            // SS-2 §4.6: 隔離した名前への旧い Unload は、撤去中と同じく即時に戻る（正常な終わりの報告ではない）。
            var unload = Director.UnloadScene("Solo");
            Assert.That(unload.Status, Is.Not.EqualTo(UniTaskStatus.Pending), leftState + ": the legacy Unload returns at once");
            Assert.That(await CaptureAsync(unload), Is.Null, leftState + ": the legacy Unload returns at once");

            Director.Dispose();
        }

        // ─── 旧い要求の後処理を先発の種類から切り離す（§4.10 の「保つ」行。今は先発の完了を合流者が共有する） ───

        /// <summary>
        /// 旧い Add の先発の表示（Show）を呼び手の取消で止めても、それは先発の需要の取り下げで、合流した新しい入口の要求は同じ世代で Ready を受ける。
        /// </summary>
        [UnityTest]
        public IEnumerator LegacyLeaderShowCanceled_JoinedNewRequestContinues()
            => UniTask.ToCoroutine(async () =>
        {
            var display = new GatedDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            using var cts = new CancellationTokenSource();
            var legacy = Director.AddScene("Solo", null, cts.Token, loadingDisplay: LoadingDisplayType.BlackScreen);
            Assert.That(display.Shown, Is.True, "the leader is showing");
            var joined = Scenes.Add("Solo");
            Assert.That(joined.Instance, Is.Not.Null);

            cts.Cancel();
            Assert.That(await CaptureAsync(legacy), Is.InstanceOf<OperationCanceledException>(), "the leader gets OCE as before");
            var instance = await Within(joined);
            Assert.That(instance, Is.SameAs(joined.Instance), "the joined request is Ready on the same generation");
            Assert.That(instance.HasReachedReady, Is.True);
            Assert.That(CountEvents("Added:Solo"), Is.EqualTo(1));
            Assert.That(CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(0), "the generation is not stopped by the leader's cancel");
        });

        /// <summary>
        /// 旧い Add 同士の合流: 後発は先発の後処理（afterOnLoadedTask）が済むまで戻らず、先発の後処理の例外を同じに受ける。
        /// </summary>
        [UnityTest]
        public IEnumerator LegacyJoiner_SharesLeaderPostProcess()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var afterGate = new UniTaskCompletionSource();
            var afterEntered = false;
            var leader = Director.AddScene("Solo", () =>
            {
                afterEntered = true;
                return afterGate.Task;
            }, CancellationToken.None);
            await WaitAsync("legacy loading", () => StateIs("Solo", SceneState.Loading));
            var joiner = Director.AddScene("Solo", null, CancellationToken.None);
            loadGate.TrySetResult();

            await WaitAsync("leader's after task entered", () => afterEntered);
            await HoldAsync("the joiner waits for the leader's post-processing",
                () => joiner.Status == UniTaskStatus.Pending && leader.Status == UniTaskStatus.Pending);

            var fault = new InvalidOperationException("ss1 shared after task fault");
            afterGate.TrySetException(fault);
            Assert.That(await CaptureAsync(leader), Is.SameAs(fault), "the leader fails with its after task");
            Assert.That(await CaptureAsync(joiner), Is.SameAs(fault), "the joiner shares the leader's post-processing result");
            await HoldAsync("the instance stays", () => Director.IsSceneStable("Solo"));
        });

        // ─── 旧い入口の表示: Show を始めたら Hide を 1 回試みる ───

        /// <summary>旧い UnloadScene の撤去が解放の失敗で投げても、Hide を 1 回呼ぶ（元の解放の例外を投げる）。</summary>
        [UnityTest]
        public IEnumerator LegacyUnload_ReleaseFailure_HidesDisplay()
            => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var display = new FakeLoadingDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("Solo release fault");
            Director.UnitySceneUnloadAction = id => id == "Solo" ? UniTask.FromException(fault) : UniTask.CompletedTask;
            await Within(Scenes.Add("Solo"));

            var failure = await CaptureAsync(Director.UnloadScene("Solo", LoadingDisplayType.BlackScreen));

            Assert.That(failure, Is.SameAs(fault), "the original release exception");
            Assert.That(display.ShowCallCount, Is.EqualTo(1));
            Assert.That(display.HideCallCount, Is.EqualTo(1), "Hide once after the release failure");
        });

        /// <summary>旧い UnloadScene の Show が投げても、Hide を 1 回呼ぶ（Show の例外を投げる）。</summary>
        [UnityTest]
        public IEnumerator LegacyUnload_ShowFails_HidesOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var display = new FakeLoadingDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            await Within(Scenes.Add("Solo"));
            var fault = new InvalidOperationException("show failure");
            display.ShowFailure = fault;

            var failure = await CaptureAsync(Director.UnloadScene("Solo", LoadingDisplayType.BlackScreen));

            Assert.That(failure, Is.SameAs(fault));
            Assert.That(display.HideCallCount, Is.EqualTo(1), "Hide once after the Show failure");
        });

        /// <summary>
        /// 旧い AddScene の Show が投げても（失敗・呼び手の取消）、Hide を 1 回呼ぶ。先発の戻り方は今と同じ（失敗は Show の例外、取消は OCE）。
        /// </summary>
        [UnityTest]
        public IEnumerator LegacyAdd_ShowFails_HidesOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var display = new FakeLoadingDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("show failure");
            display.ShowFailure = fault;

            var failure = await CaptureAsync(Director.AddScene("Solo", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen));

            Assert.That(failure, Is.SameAs(fault), "the Show failure");
            Assert.That(display.ShowCallCount, Is.EqualTo(1));
            Assert.That(display.HideCallCount, Is.EqualTo(1), "Hide once after the Show failure");

            display.ShowFailure = null;
            display.ShowGate = new UniTaskCompletionSource();
            using var cts = new CancellationTokenSource();
            var canceled = Director.AddScene("Solo", null, cts.Token, loadingDisplay: LoadingDisplayType.BlackScreen);
            cts.Cancel();

            Assert.That(await CaptureAsync(canceled), Is.InstanceOf<OperationCanceledException>(), "the caller's cancel");
            Assert.That(display.ShowCallCount, Is.EqualTo(2));
            Assert.That(display.HideCallCount, Is.EqualTo(2), "Hide once after the canceled Show");
        });

        /// <summary>旧い UnloadScene で解放の失敗と Hide の失敗が重なると、元の解放の例外を投げ、Hide の例外を 1 回ログする。</summary>
        [UnityTest]
        public IEnumerator LegacyUnload_ReleaseAndHideFail_ThrowsOriginal()
            => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            var display = new FakeLoadingDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("Solo release fault");
            Director.UnitySceneUnloadAction = id => id == "Solo" ? UniTask.FromException(fault) : UniTask.CompletedTask;
            await Within(Scenes.Add("Solo"));
            display.HideFailure = new InvalidOperationException("hide failure");
            var hideLogs = 0;
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (condition.Contains("hide failure"))
                {
                    hideLogs++;
                }
            }

            Application.logMessageReceived += OnLog;
            try
            {
                var failure = await CaptureAsync(Director.UnloadScene("Solo", LoadingDisplayType.BlackScreen));

                Assert.That(failure, Is.SameAs(fault), "the original release exception, not the Hide failure");
                Assert.That(display.HideCallCount, Is.EqualTo(1));
                Assert.That(hideLogs, Is.EqualTo(1), "the Hide failure is logged once");
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        });

        /// <summary>旧い AddScene で本体が成功し Hide だけが投げると、Hide は 1 回だけ呼ばれ（finally で呼び直さない）、Hide の例外を投げる。</summary>
        [UnityTest]
        public IEnumerator LegacyAdd_HideFails_HidesOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var display = new FakeLoadingDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            var hideFailure = new InvalidOperationException("hide failure");
            display.HideFailure = hideFailure;

            var failure = await CaptureAsync(Director.AddScene("Solo", null, CancellationToken.None, loadingDisplay: LoadingDisplayType.BlackScreen));

            Assert.That(failure, Is.SameAs(hideFailure), "the Hide failure as before");
            Assert.That(display.HideCallCount, Is.EqualTo(1), "Hide is not called again in finally");
            Assert.That(Director.IsSceneStable("Solo"), Is.True, "the instance stays");
        });

        // ─── 偽物 ───

        /// <summary>Show を gate で止め、呼び手の取消で OCE を投げる表示。</summary>
        private sealed class GatedDisplay : ILoadingDisplay
        {
            private readonly UniTaskCompletionSource _gate = new();

            public bool Shown { get; private set; }

            public UniTask Show(LoadingDisplayType displayType, CancellationToken ct)
            {
                Shown = true;
                return _gate.Task.AttachExternalCancellation(ct);
            }

            public UniTask Hide(CancellationToken ct) => UniTask.CompletedTask;
        }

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
    }
}
