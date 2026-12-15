#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// SS-1 の A3 凍結の前の実測（research。マージしない）。
    /// docs/handoff/SCENE_SYSTEM_SS1_INSTANCE_CONTRACT.md §5 の後続の検証項目 8（E4）と 9（E3）を、今の機構（base の develop）で観測する。
    /// 製品の code は変えない。待ちは全部 frame の上限つきで、止まった事も結果として記録する。
    /// 結果の行は "SS1M " で始まる（TestContext と Debug.Log の両方）。
    /// </summary>
    [TestFixture]
    public sealed class SS1MeasureSpikeTests : SceneOperationTestBase
    {
        private readonly List<string> _order = new();
        private readonly List<GameObject> _roots = new();

        [TearDown]
        public void DestroyMeasureRoots()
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

        private void Build(params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            Director?.Dispose();
            BuildTree(nodes);
            _order.Clear();
            Director.OnSceneEvent.Subscribe(e => _order.Add(EventName(e)));
        }

        private void Note(string text)
        {
            var line = "SS1M " + TestContext.CurrentContext.Test.Name + " | " + text;
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log(line);
        }

        private string Order() => string.Join(", ", _order);

        private string StateOf(string id)
            => Director.ContainsScene(id) ? Director.GetSceneState(id).ToString() : "absent";

        /// <summary>上限の frame まで条件を待つ。届いたら true、届かなければ false（失敗にしない）。</summary>
        private static async UniTask<bool> WaitFrames(Func<bool> condition, int frames = FrameLimit)
        {
            for (var frame = 0; frame <= frames; frame++)
            {
                if (condition())
                {
                    return true;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            return false;
        }

        /// <summary>task を上限の frame まで待ち、結果を "ok" / 例外の型と message / "pending" の文字列にする。</summary>
        private static async UniTask<string> Outcome(UniTask task, int frames = FrameLimit)
        {
            var preserved = task.Preserve();
            await WaitFrames(() => preserved.Status != UniTaskStatus.Pending, frames);
            if (preserved.Status == UniTaskStatus.Pending)
            {
                // TearDown の閉鎖で失敗に変わる。GC の finalizer の未観測の log を後の test に残さない。
                CaptureAsync(preserved).Forget();
                return "pending after " + frames + " frames";
            }

            var failure = await CaptureAsync(preserved);
            return failure == null ? "ok" : failure.GetType().Name + " \"" + failure.Message + "\"";
        }

        private static async UniTask<string> LifetimeOutcome(UniTask<ISceneLifetime?> target, int frames = FrameLimit)
        {
            var preserved = target.Preserve();
            await WaitFrames(() => preserved.Status != UniTaskStatus.Pending, frames);
            if (preserved.Status == UniTaskStatus.Pending)
            {
                return "target pending";
            }

            var lifetime = await preserved;
            if (lifetime == null)
            {
                return "target null";
            }

            var ended = lifetime.Ended.Preserve();
            await WaitFrames(() => ended.Status != UniTaskStatus.Pending, frames);
            return ended.Status == UniTaskStatus.Pending ? "target not ended" : "target ended " + await ended;
        }

        private GameObject Root<TView>(Action<TView>? setup = null) where TView : UIView
        {
            var go = new GameObject("SS1MeasureRoot");
            var view = go.AddComponent<TView>();
            setup?.Invoke(view);
            _roots.Add(go);
            return go;
        }

        // ─── 項目 8（E4）: 親が Initializing の間に受理された OnDemand の子が、hook の中で親の Stable を待っても止まらないか ───

        /// <summary>
        /// 親 P（OnDemand の root）の ViewIn を gate で止め、P が Initializing の間に OnDemand の子 C を旧い入口で Add する。
        /// C の hook（PreLoad か OnLoaded）は「親の service の公開」の代わりに P の Stable を待つ（frame の上限つき）。
        /// 子が UIView を持つ場合と持たない場合の両方を見る（UICommon の ViewIn の直列化が親の ViewIn と絡むかを見るため）。
        /// 確かめる事: (a) C の受理が P の Initializing で通るか、(b) C の hook に入るか、(c) gate を開けると P が Stable に着き、
        /// C の hook の待ちが解けて C も Stable に着くか（親の Stable が OnDemand の子を待たない事）、(d) 事象の順。
        /// </summary>
        [UnityTest]
        public IEnumerator M8_OnDemandChildAcceptedWhileParentInitializing_WaitsForParentStableInHook()
            => UniTask.ToCoroutine(async () =>
        {
            foreach (var hook in new[] { "PreLoad", "Loaded" })
            {
                foreach (var childHasView in new[] { false, true })
                {
                    var scene = "hook=" + hook + " childView=" + childHasView;
                    Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                    var viewInEntered = new UniTaskCompletionSource();
                    var viewInRelease = new UniTaskCompletionSource();
                    Director.RootObjectsFactory = id => id switch
                    {
                        "P" => new[] { Root<MeasureGatedView>(v => { v.Entered = viewInEntered; v.Release = viewInRelease; }) },
                        "C" when childHasView => new[] { Root<MeasurePlainView>() },
                        _ => Array.Empty<GameObject>(),
                    };

                    var hookEntered = false;
                    var parentStableSeenInHook = false;
                    var parentStateAtHook = "";
                    Factory.OnCreated = created =>
                    {
                        if (created.SceneResource.Identity != "C")
                        {
                            return;
                        }

                        async UniTask WaitParentStable()
                        {
                            hookEntered = true;
                            parentStateAtHook = StateOf("P");
                            parentStableSeenInHook = await WaitFrames(() => Director.IsSceneStable("P"));
                        }

                        if (hook == "PreLoad")
                        {
                            created.PreLoadAction = _ => WaitParentStable();
                        }
                        else
                        {
                            created.LoadedAction = _ => WaitParentStable();
                        }
                    };

                    var addP = Ops.BeginAdd("P");
                    var initializing = await WaitFrames(() => viewInEntered.Task.Status == UniTaskStatus.Succeeded);
                    Assert.That(initializing && StateOf("P") == "Initializing", Is.True, scene + ": P held in Initializing | " + StateOf("P"));

                    var addC = Ops.BeginAdd("C");
                    var reachedHook = await WaitFrames(() => hookEntered, 30);
                    var childStateBeforeRelease = StateOf("C");
                    var addCStatusBeforeRelease = addC.Request.Status;

                    viewInRelease.TrySetResult();
                    var addPOutcome = await Outcome(addP.Request);
                    var addCOutcome = await Outcome(addC.Request);

                    Note(scene
                         + " | C accepted while P Initializing: hookEntered=" + reachedHook
                         + " (P state at hook=" + parentStateAtHook + ", C state before release=" + childStateBeforeRelease
                         + ", C request before release=" + addCStatusBeforeRelease + ")"
                         + " | after release: P request=" + addPOutcome + ", C request=" + addCOutcome
                         + ", C hook saw P Stable=" + parentStableSeenInHook
                         + " | final P=" + StateOf("P") + " C=" + StateOf("C")
                         + " | events=" + Order());

                    // 期待（E4 の推論）: 止まらずに両方 Stable。外れたら規則を書き直す入力になる。
                    Assert.That(reachedHook, Is.True, scene + ": C hook entered while P Initializing");
                    Assert.That(addPOutcome, Is.EqualTo("ok"), scene + ": P request");
                    Assert.That(addCOutcome, Is.EqualTo("ok"), scene + ": C request");
                    Assert.That(parentStableSeenInHook, Is.True, scene + ": C hook observed P Stable");
                    Assert.That(StateOf("P") == "Stable" && StateOf("C") == "Stable", Is.True, scene + ": both Stable");
                    // UIView の GameObject は Director の解体の後に壊す（生きている Scene の UIView を先に壊さない）。
                    Director.Dispose();
                    DestroyMeasureRoots();
                }
            }
        });

        // ─── 項目 9（E3）: 生成の失敗の回収の中で実体の解放が投げた時、旧い入口は何を返し、後続の操作はどうなるか ───

        /// <summary>
        /// 単独の root X の生成を失敗させ（OnLoaded の例外、または ViewIn の例外）、その回収の中の Unity の unload も例外にする。
        /// 記録する事: (a) 旧い Add の結果（元の例外か、解放の例外か、戻らないか）、(b) X の状態と寿命の Ended、
        /// (c) 同じ X への旧い Unload の結果、(d) unload を正常に戻した後の、同じ名前の旧い Add の結果。
        /// 期待を決めていない観測なので、frame の上限の中で終わったかだけを結果として記録し、言明は「test 自体が上限の中で終わる」に留める。
        /// </summary>
        // 1 回目の run（5852abeb）では、回収が出す Debug.LogError で Unity Test Framework が test を途中で失敗にし、
        // TearDown の Director の解体の後も UniTask の続きが走って、後ろの観測（2 回目の Unload、同じ名前の Add、寿命）が
        // 閉鎖の結果に汚れた。2 回目からは、この test の中だけ未処理の error log を許し、出た log を記録に含める。
        // 測る内容（失敗させる箇所・記録する項目）は変えていない。failAt ごとに test を分け、片方の失敗が他方を止めないようにした。

        [UnityTest]
        public IEnumerator M9a_FailedLoadCleanup_OnLoaded_WithReleaseFailure_OldEntryOutcomes()
            => UniTask.ToCoroutine(() => MeasureFailedLoadCleanup("OnLoaded"));

        [UnityTest]
        public IEnumerator M9b_FailedLoadCleanup_ViewIn_WithReleaseFailure_OldEntryOutcomes()
            => UniTask.ToCoroutine(() => MeasureFailedLoadCleanup("ViewIn"));

        /// <summary>
        /// 単独の root X の生成を失敗させ（OnLoaded の例外、または ViewIn の例外）、その回収の中の Unity の unload も例外にする。
        /// 記録する事: (a) 旧い Add の結果（元の例外か、解放の例外か、戻らないか）、(b) X の状態と寿命の Ended、
        /// (c) 同じ X への旧い Unload の結果、(d) unload を正常に戻した後の、同じ名前の旧い Add の結果、(e) Director が出した log、
        /// (f) 観測の終わりで Director が閉じていないか（閉じていれば観測は汚れている）。
        /// 期待を決めていない観測なので、言明は「観測の間に Director が閉じていない」だけにする。
        /// </summary>
        private async UniTask MeasureFailedLoadCleanup(string failAt)
        {
            LogAssert.ignoreFailingMessages = true;
            var logs = new List<string>();
            void Capture(string condition, string stackTrace, LogType type)
            {
                if (type != LogType.Log && !condition.StartsWith("SS1M ", StringComparison.Ordinal))
                {
                    logs.Add(type + ": " + condition.Split('\n')[0]);
                }
            }

            Application.logMessageReceived += Capture;
            try
            {
                var scene = "failAt=" + failAt;
                Build(("X", null, LoadType.OnDemand));
                var unloadCalls = 0;
                Director.UnitySceneUnloadAction = id =>
                {
                    unloadCalls++;
                    return UniTask.FromException(new InvalidOperationException("unity unload failed: " + id));
                };
                if (failAt == "ViewIn")
                {
                    Director.RootObjectsFactory = id => new[] { Root<MeasureThrowingView>() };
                }
                else
                {
                    Factory.OnCreated = created => created.LoadedAction = _ => throw new InvalidOperationException("OnLoaded failure: X");
                }

                var add = Ops.BeginAdd("X");
                var addOutcome = await Outcome(add.Request);
                var lifetimeOutcome = await LifetimeOutcome(add.Target, 30);
                var stateAfterAdd = StateOf("X");
                var unloadCallsAfterAdd = unloadCalls;
                var closedAfterAdd = Ops.Closed.IsCancellationRequested;

                var unload = Ops.BeginUnload("X");
                var unloadOutcome = await Outcome(unload.Request, 60);
                var unloadTarget = await LifetimeOutcome(unload.Target, 5);
                var stateAfterUnload = StateOf("X");

                Director.UnitySceneUnloadAction = null;
                Director.RootObjectsFactory = null;
                Factory.OnCreated = null;
                var again = Ops.BeginAdd("X");
                var againOutcome = await Outcome(again.Request, 60);
                var stateAfterAgain = StateOf("X");
                var closedAtEnd = Ops.Closed.IsCancellationRequested;

                Note(scene
                     + " | first Add=" + addOutcome + " (" + lifetimeOutcome + ", state=" + stateAfterAdd + ", unity unload calls=" + unloadCallsAfterAdd
                     + ", directorClosed=" + closedAfterAdd + ")"
                     + " | Unload while release-failed=" + unloadOutcome + " (" + unloadTarget + ", state=" + stateAfterUnload + ")"
                     + " | same-name Add after restoring unload=" + againOutcome + " (state=" + stateAfterAgain + ")"
                     + " | directorClosedAtEnd=" + closedAtEnd
                     + " | events=" + Order()
                     + " | logs=[" + string.Join(" || ", logs) + "]");

                Assert.That(closedAtEnd, Is.False, scene + ": the Director stayed open during the observation (otherwise the record is contaminated)");
            }
            finally
            {
                Application.logMessageReceived -= Capture;
                Director.Dispose();
                DestroyMeasureRoots();
            }
        }

        // ─── M10（独立設計レビュー 2 回目の N1）: 自分の OnStabled の中で祖先を撤去する形（T22）で、旧い Add は何を返すか ───
        // M10a・M10b は合成の T22 の形（レビューの読みでは正常に戻る）。M10c は SampleGame の Title → Home → InGame の木の形を写し、
        // V3-2 の Player の Error（Unloading → Loading）が合成の木でも出るかを見る（表示は NullLoadingDisplay なので、Player の fade の時間は無い）。

        [UnityTest]
        public IEnumerator M10a_StabledRemovesOwnAncestor_LegacyAddOutcome()
            => UniTask.ToCoroutine(() => MeasureStabledRemovesAncestor(preloadAncestor: true));

        [UnityTest]
        public IEnumerator M10b_StabledRemovesOwnAncestor_AutoCreatedAncestor_LegacyAddOutcome()
            => UniTask.ToCoroutine(() => MeasureStabledRemovesAncestor(preloadAncestor: false));

        private async UniTask MeasureStabledRemovesAncestor(bool preloadAncestor)
        {
            var logs = BeginLogCapture();
            try
            {
                Build(("R", null, LoadType.OnDemand), ("C", "R", LoadType.OnDemand));
                var inner = "not run";
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "C")
                    {
                        created.StabledAction = async () => inner = await Outcome(Director.UnloadScene("R"));
                    }
                };
                if (preloadAncestor)
                {
                    await Director.AddScene("R", null, CancellationToken.None);
                }

                var add = Director.AddScene("C", null, CancellationToken.None);
                var outer = await Outcome(add);
                Note("preloadAncestor=" + preloadAncestor
                     + " | legacy Add(C)=" + outer + " | Unload(R) inside C.OnStabled=" + inner
                     + " | final R=" + StateOf("R") + " C=" + StateOf("C")
                     + " | events=" + Order() + " | logs=[" + string.Join(" || ", logs.Lines) + "]");
                Assert.That(Ops.Closed.IsCancellationRequested, Is.False, "the Director stayed open during the observation");
            }
            finally
            {
                logs.End();
                Director.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator M10c_TitleHomeInGameShape_LegacySwitchOutcomes()
            => UniTask.ToCoroutine(async () =>
        {
            var logs = BeginLogCapture();
            try
            {
                // OutGameScene（NA の root）→ Title・OutGameSession（OnDemand）、OutGameSession → HomeScene（OnDemand）。
                // InGameScene（OnDemand の root）→ InGameSession（NA）。HomeScene の OnStabled が SwitchScene(OutGameScene → InGameSession) を await する。
                Build(("Out", null, LoadType.NecessaryAlways), ("Title", "Out", LoadType.OnDemand), ("Session", "Out", LoadType.OnDemand),
                    ("Home", "Session", LoadType.OnDemand), ("InGame", null, LoadType.OnDemand), ("InSession", "InGame", LoadType.NecessaryAlways));
                var enterInGame = "not run";
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "Home")
                    {
                        created.StabledAction = async () =>
                        {
                            enterInGame = await Outcome(Director.SwitchScene("Out", "InSession", CancellationToken.None), FrameLimit * 2);
                        };
                    }
                };
                await Director.AddScene("Out", null, CancellationToken.None);
                await Director.AddScene("Title", null, CancellationToken.None);

                var titleToHome = await Outcome(Director.SwitchScene("Title", "Home", CancellationToken.None), FrameLimit * 3);
                await WaitFrames(() => enterInGame != "not run", FrameLimit);
                Note("legacy SwitchScene(Title→Home)=" + titleToHome + " | SwitchScene(Out→InSession) inside Home.OnStabled=" + enterInGame
                     + " | final Out=" + StateOf("Out") + " Title=" + StateOf("Title") + " Session=" + StateOf("Session") + " Home=" + StateOf("Home")
                     + " InGame=" + StateOf("InGame") + " InSession=" + StateOf("InSession")
                     + " | events=" + Order() + " | logs=[" + string.Join(" || ", logs.Lines) + "]");
                Assert.That(Ops.Closed.IsCancellationRequested, Is.False, "the Director stayed open during the observation");
            }
            finally
            {
                logs.End();
                Director.Dispose();
            }
        });

        private sealed class LogCapture
        {
            public readonly List<string> Lines = new();
            public Application.LogCallback? Callback;
            public void End()
            {
                if (Callback != null)
                {
                    Application.logMessageReceived -= Callback;
                }
            }
        }

        private static LogCapture BeginLogCapture()
        {
            LogAssert.ignoreFailingMessages = true;
            var capture = new LogCapture();
            capture.Callback = (condition, stackTrace, type) =>
            {
                if (type != LogType.Log && !condition.StartsWith("SS1M ", StringComparison.Ordinal))
                {
                    capture.Lines.Add(type + ": " + condition.Split('\n')[0]);
                }
            };
            Application.logMessageReceived += capture.Callback;
            return capture;
        }

        private sealed class MeasureGatedView : UIView
        {
            public UniTaskCompletionSource? Entered;
            public UniTaskCompletionSource? Release;

            public override async UniTask ViewIn(CancellationToken ct)
            {
                Entered?.TrySetResult();
                if (Release != null)
                {
                    await Release.Task;
                }
            }
        }

        private sealed class MeasurePlainView : UIView
        {
            public override UniTask ViewIn(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class MeasureThrowingView : UIView
        {
            public override UniTask ViewIn(CancellationToken ct)
                => UniTask.FromException(new InvalidOperationException("ViewIn failure: X"));
        }
    }
}
