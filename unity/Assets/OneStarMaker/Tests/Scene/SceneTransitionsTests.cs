#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>遷移の層（<see cref="SceneTransitions"/>）の test。どれも実の Director（TestableSceneDirector）の木を通す。</summary>
    [TestFixture]
    public sealed class SceneTransitionsTests : SceneOperationTestBase
    {
        /// <summary>撤去が終わるかを見る待ちの上限。終わらない順を、待ちの上限の内に失敗として拾う。</summary>
        private const int SettleFrames = 600;

        private IScenes Scenes => Director;

        // ─── 結果を段ごとに分ける（AC2〜AC7・AC21） ───

        /// <summary>成功の Switch: Completed、旧い個体は撤去で終わり、新しい要求は Ready、履歴は Pushed、Show・Hide 各 1 回。</summary>
        [UnityTest]
        public IEnumerator Switch_Completes_WithSeparatedResult() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));

            var transition = Transitions.Switch(a, "B");
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(transition.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.None));
            Assert.That(result.Rejection, Is.EqualTo(SceneTransitionRejectReason.None));
            Assert.That(result.From, Is.SameAs(a));
            Assert.That(a.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "the old instance ended");
            Assert.That((await a.WhenEnded).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(result.FromEnd?.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(result.ToRequest, Is.Not.Null);
            Assert.That(result.ToRequest!.Status, Is.EqualTo(SceneRequestStatus.Ready));
            Assert.That(result.ToOutcome?.Status, Is.EqualTo(SceneRequestStatus.Ready));
            Assert.That(result.ToOutcome?.Instance?.IsAvailable, Is.True);
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Pushed));
            Assert.That(History(), Is.EqualTo(new[] { ("A", "B") }));
            Assert.That(result.DisplayFailure, Is.Null);
            Assert.That(result.ClosedByDirector, Is.False);
            Assert.That(Display.ShowCallCount, Is.EqualTo(1));
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
            Assert.That(Transitions.IsBusy, Is.False);
        });

        /// <summary>Show の取消: Canceled、旧い個体は IsAvailable、新しい名前の個体は無く、履歴は同じ、Hide は 1 回。
        /// 取消で投げる表示と、取消を受けて投げずに戻る表示の両方で同じ。</summary>
        [UnityTest]
        public IEnumerator Switch_CanceledWhileShowing_ChangesNothing_AndHides() => UniTask.ToCoroutine(async () =>
        {
            foreach (var returnsOnCancel in new[] { false, true })
            {
                var label = returnsOnCancel ? "display returns on cancel" : "display throws on cancel";
                BuildSiblings();
                var a = await Within(Scenes.Add("A"));
                Display.ShowGate = new UniTaskCompletionSource();
                Display.ShowReturnsOnCancel = returnsOnCancel;
                using var cts = new CancellationTokenSource();

                var transition = Transitions.Switch(a, "B", cts.Token);
                Assert.That(transition.Status, Is.EqualTo(SceneTransitionStatus.Pending), label);
                cts.Cancel();
                var result = await Within(transition.Result);

                Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Canceled), label);
                Assert.That(a.IsAvailable, Is.True, label);
                Assert.That(Scenes.Find("B"), Is.Null, label);
                Assert.That(History(), Is.Empty, label);
                Assert.That(result.FromRemoval, Is.Null, label);
                Assert.That(result.ToRequest, Is.Null, label);
                Assert.That(Display.HideCallCount, Is.EqualTo(1), label);
                Assert.That(Transitions.IsBusy, Is.False, label);
            }
        });

        /// <summary>Show の失敗: Failed・段 Show、何も変えず、Hide は 1 回、失敗の例外を結果が持つ。</summary>
        [UnityTest]
        public IEnumerator Switch_ShowFails_ChangesNothing_AndHides() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var fault = new InvalidOperationException("show failure");
            Display.ShowFailure = fault;

            var result = await Within(Transitions.Switch(a, "B").Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.Show));
            Assert.That(result.Failure, Is.SameAs(fault));
            Assert.That(a.IsAvailable, Is.True);
            Assert.That(Scenes.Find("B"), Is.Null);
            Assert.That(History(), Is.Empty);
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>新しい個体の生成の失敗: Failed・段 AddTo、旧い個体は終わり、新しい要求は NotReady、履歴は変わらず、Hide は 1 回。</summary>
        [UnityTest]
        public IEnumerator Switch_AddToFails_KeepsHistory_AndHides() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var fault = FailOnLoaded("B");
            var a = await Within(Scenes.Add("A"));

            var result = await Within(Transitions.Switch(a, "B").Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.AddTo));
            Assert.That(result.Failure, Is.SameAs(fault));
            Assert.That(a.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "the old instance ended");
            Assert.That(result.ToOutcome?.Status, Is.EqualTo(SceneRequestStatus.NotReady));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.None));
            Assert.That(History(), Is.Empty);
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>旧い個体の解放の失敗: Failed・段 RemoveFrom、撤去の結果は SceneReleaseFailedException、新しい要求を出さず、履歴は変わらず。</summary>
        [UnityTest]
        public IEnumerator Switch_RemoveFromFails_DoesNotAdd_AndHides() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            Director.UnitySceneUnloadAction = id => id == "A"
                ? UniTask.FromException(new InvalidOperationException("A release fault"))
                : UniTask.CompletedTask;
            var a = await Within(Scenes.Add("A"));

            var result = await Within(Transitions.Switch(a, "B").Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.RemoveFrom));
            Assert.That(result.Failure, Is.InstanceOf<SceneReleaseFailedException>());
            Assert.That(result.FromRemoval, Is.Not.Null);
            Assert.That(result.ToRequest, Is.Null, "no Add after the removal failed");
            Assert.That(Scenes.Find("B"), Is.Null);
            Assert.That(History(), Is.Empty);
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>Hide の失敗: 新しい個体 Ready・旧い個体の終わり・履歴 Pushed のまま、Failed・段 Hide、表示の失敗の例外を持つ。</summary>
        [UnityTest]
        public IEnumerator Switch_HideFails_ReportsDisplayFailure() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var fault = new InvalidOperationException("hide failure");
            Display.HideFailure = fault;

            var result = await Within(Transitions.Switch(a, "B").Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.Hide));
            Assert.That(result.DisplayFailure, Is.SameAs(fault));
            Assert.That(result.Failure, Is.SameAs(fault));
            Assert.That(result.ToOutcome?.Status, Is.EqualTo(SceneRequestStatus.Ready));
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
            Assert.That(a.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Pushed));
            Assert.That(History(), Is.EqualTo(new[] { ("A", "B") }));
        });

        /// <summary>GoBack の Hide の失敗: Failed・段 Hide で、Pop は保つ（Popped、履歴は空）。</summary>
        [UnityTest]
        public IEnumerator GoBack_HideFails_KeepsPop() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            await Within(Transitions.Switch(a, "B").Result);
            Display.HideFailure = new InvalidOperationException("hide failure");

            var result = await Within(Transitions.GoBack().Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.Hide));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Popped));
            Assert.That(History(), Is.Empty);
            Assert.That(Scenes.Find("A")?.IsAvailable, Is.True);
            Assert.That(Scenes.Find("B"), Is.Null);
        });

        /// <summary>複合の失敗: (a) AddTo と Hide → 段 AddTo で表示の失敗あり。(b) Show の取消と Hide → Canceled で表示の失敗あり。</summary>
        [UnityTest]
        public IEnumerator Result_CompoundFailures_KeepFirstStage() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var fault = FailOnLoaded("B");
            var a = await Within(Scenes.Add("A"));
            Display.HideFailure = new InvalidOperationException("hide failure");

            var addFailed = await Within(Transitions.Switch(a, "B").Result);
            Assert.That(addFailed.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(addFailed.FailedStage, Is.EqualTo(SceneTransitionStage.AddTo), "(a) the first failed stage");
            Assert.That(addFailed.Failure, Is.SameAs(fault));
            Assert.That(addFailed.DisplayFailure, Is.Not.Null, "(a) the display failure");

            Display.ShowGate = new UniTaskCompletionSource();
            using var cts = new CancellationTokenSource();
            var canceled = Transitions.Switch(null, "C", cts.Token);
            cts.Cancel();
            var canceledResult = await Within(canceled.Result);
            Assert.That(canceledResult.Status, Is.EqualTo(SceneTransitionStatus.Canceled), "(b) the cancel is kept");
            Assert.That(canceledResult.FailedStage, Is.EqualTo(SceneTransitionStage.None));
            Assert.That(canceledResult.DisplayFailure, Is.Not.Null, "(b) the display failure");
        });

        // ─── 重なりと進行の印（AC8・AC9・AC10・AC26） ───

        /// <summary>
        /// 進行中（Show を止めた）に 2 回目の Switch・GoBack: 2 回目は同期に Rejected(Busy)、Show は 1 回のまま。1 回目を進めると Completed で、2 回目が無い時と同じ。完了の後の 3 回目は受理される。
        /// </summary>
        [UnityTest]
        public IEnumerator Overlapping_IsRejected_AndDoesNotAffectInFlight() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var gate = new UniTaskCompletionSource();
            Display.ShowGate = gate;

            var first = Transitions.Switch(a, "B");
            var second = Transitions.Switch(a, "C");
            var back = Transitions.GoBack();

            Assert.That(second.Status, Is.EqualTo(SceneTransitionStatus.Rejected));
            Assert.That(second.Result.Status, Is.EqualTo(UniTaskStatus.Succeeded), "rejected synchronously");
            Assert.That(second.Result.GetAwaiter().GetResult().Rejection, Is.EqualTo(SceneTransitionRejectReason.Busy));
            Assert.That(back.Status, Is.EqualTo(SceneTransitionStatus.Rejected));
            Assert.That(back.Result.GetAwaiter().GetResult().Rejection, Is.EqualTo(SceneTransitionRejectReason.Busy));
            Assert.That(Display.ShowCallCount, Is.EqualTo(1));
            Assert.That(Transitions.Current, Is.SameAs(first));

            gate.TrySetResult();
            var result = await Within(first.Result);
            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Pushed));
            Assert.That(History(), Is.EqualTo(new[] { ("A", "B") }));
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
            Assert.That(Scenes.Find("C"), Is.Null);
            Assert.That(Display.ShowCallCount, Is.EqualTo(1));
            Assert.That(Display.HideCallCount, Is.EqualTo(1));

            Display.ShowGate = null;
            var third = Transitions.Switch(Scenes.Find("B"), "C");
            Assert.That(third.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected));
            Assert.That((await Within(third.Result)).Status, Is.EqualTo(SceneTransitionStatus.Completed));
        });

        /// <summary>進行の印は失敗・取消の後に下りる: Show の取消・Show の失敗・Add の段の失敗の後の次の Switch が受理される。</summary>
        [UnityTest]
        public IEnumerator Busy_IsReleased_AfterFailureAndCancel() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));

            Display.ShowGate = new UniTaskCompletionSource();
            using (var cts = new CancellationTokenSource())
            {
                var canceled = Transitions.Switch(a, "B", cts.Token);
                cts.Cancel();
                Assert.That((await Within(canceled.Result)).Status, Is.EqualTo(SceneTransitionStatus.Canceled));
            }

            Display.ShowGate = null;
            Assert.That(Transitions.IsBusy, Is.False, "after the cancel");
            Display.ShowFailure = new InvalidOperationException("show failure");
            var showFailed = Transitions.Switch(a, "B");
            Assert.That(showFailed.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected), "accepted after the cancel");
            Assert.That((await Within(showFailed.Result)).FailedStage, Is.EqualTo(SceneTransitionStage.Show));

            Display.ShowFailure = null;
            Assert.That(Transitions.IsBusy, Is.False, "after the Show failure");
            FailOnLoaded("B");
            var addFailed = Transitions.Switch(a, "B");
            Assert.That(addFailed.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected), "accepted after the Show failure");
            Assert.That((await Within(addFailed.Result)).FailedStage, Is.EqualTo(SceneTransitionStage.AddTo));

            Assert.That(Transitions.IsBusy, Is.False, "after the Add failure");
            var next = Transitions.Switch(null, "C");
            Assert.That(next.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected), "accepted after the Add failure");
            Assert.That((await Within(next.Result)).Status, Is.EqualTo(SceneTransitionStatus.Completed));
        });

        /// <summary>外す個体が閉じ始めている・終わっている時: 同期に Rejected(FromLeaving)、Show は 0 回。</summary>
        [UnityTest]
        public IEnumerator Switch_FromLeaving_IsRejected() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var gate = new UniTaskCompletionSource();
            UnloadGates["A"] = gate;
            var removal = Scenes.Remove(a);
            Assert.That(a.IsClosing, Is.True);

            var closing = Transitions.Switch(a, "B");
            Assert.That(closing.Status, Is.EqualTo(SceneTransitionStatus.Rejected));
            Assert.That(closing.Result.GetAwaiter().GetResult().Rejection, Is.EqualTo(SceneTransitionRejectReason.FromLeaving));

            gate.TrySetResult();
            await Within(removal);
            var ended = Transitions.Switch(a, "B");
            Assert.That(ended.Status, Is.EqualTo(SceneTransitionStatus.Rejected));
            Assert.That(ended.Result.GetAwaiter().GetResult().Rejection, Is.EqualTo(SceneTransitionRejectReason.FromLeaving));
            Assert.That(Display.ShowCallCount, Is.EqualTo(0));
            Assert.That(Scenes.Find("B"), Is.Null);
        });

        /// <summary>
        /// Current は進行の印が立っている間だけ非 null。同じ Result を 2 人が await し、完了の後にもう 1 回 await しても、例外を投げず同じ値を返す。
        /// Failed の結果でも同じ。
        /// </summary>
        [UnityTest]
        public IEnumerator Result_MultipleAwaiters_GetSameFixedValue() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            Assert.That(Transitions.Current, Is.Null);
            var gate = new UniTaskCompletionSource();
            Display.ShowGate = gate;

            var transition = Transitions.Switch(a, "B");
            Assert.That(Transitions.Current, Is.SameAs(transition));
            var first = AwaitResult(transition);
            var second = AwaitResult(transition);
            gate.TrySetResult();
            var r1 = await Within(first);
            var r2 = await Within(second);
            Assert.That(Transitions.Current, Is.Null);
            var r3 = await Within(transition.Result);
            Assert.That(r1.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            AssertSameResult(r1, r2);
            AssertSameResult(r1, r3);

            Display.ShowGate = null;
            Display.ShowFailure = new InvalidOperationException("show failure");
            var failed = Transitions.Switch(Scenes.Find("B"), "C");
            var f1 = await Within(failed.Result);
            var f2 = await Within(failed.Result);
            var f3 = await Within(AwaitResult(failed));
            Assert.That(f1.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            AssertSameResult(f1, f2);
            AssertSameResult(f1, f3);
        });

        // ─── GoBack（AC11） ───

        /// <summary>GoBack は成功した時だけ Pop する。戻り先の生成が失敗しても履歴は変わらず、次の GoBack が成功すると Popped で戻り先が Ready。</summary>
        [UnityTest]
        public IEnumerator GoBack_PopsOnlyOnCompletion() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            await Within(Transitions.Switch(a, "B").Result);
            Assert.That(History(), Is.EqualTo(new[] { ("A", "B") }));

            FailOnLoaded("A");
            var failed = await Within(Transitions.GoBack().Result);
            Assert.That(failed.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(failed.FailedStage, Is.EqualTo(SceneTransitionStage.AddTo));
            Assert.That(failed.HistoryChange, Is.EqualTo(SceneHistoryChange.None));
            Assert.That(History(), Is.EqualTo(new[] { ("A", "B") }), "a failed GoBack does not pop");

            Factory.OnCreated = null;
            var back = await Within(Transitions.GoBack().Result);
            Assert.That(back.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(back.HistoryChange, Is.EqualTo(SceneHistoryChange.Popped));
            Assert.That(History(), Is.Empty);
            Assert.That(Scenes.Find("A")?.IsAvailable, Is.True, "the destination is Ready");
        });

        /// <summary>空の履歴の GoBack は同期に Rejected(HistoryEmpty)、Show 0 回。</summary>
        [UnityTest]
        public IEnumerator GoBack_EmptyHistory_IsRejected() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();

            var back = Transitions.GoBack();
            Assert.That(back.Status, Is.EqualTo(SceneTransitionStatus.Rejected));
            Assert.That(back.Result.GetAwaiter().GetResult().Rejection, Is.EqualTo(SceneTransitionRejectReason.HistoryEmpty));
            Assert.That(Display.ShowCallCount, Is.EqualTo(0));
        });

        /// <summary>遷移の外の ClearHistory の後、GoBack は Rejected(HistoryEmpty)。</summary>
        [UnityTest]
        public IEnumerator ClearHistory_MakesGoBackUnavailable() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            await Within(Transitions.Switch(a, "B").Result);
            Assert.That(Transitions.CanGoBack, Is.True);

            Transitions.ClearHistory();

            Assert.That(Transitions.CanGoBack, Is.False);
            Assert.That(History(), Is.Empty);
            Assert.That((await Within(Transitions.GoBack().Result)).Rejection, Is.EqualTo(SceneTransitionRejectReason.HistoryEmpty));
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
        });

        // ─── 遷移先のロードと取消 ───

        /// <summary>旧い個体を外した後（遷移先のロード中）の取消は無視され、遷移は Completed になる。</summary>
        [UnityTest]
        public IEnumerator SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["B"] = gate;
            using var cts = new CancellationTokenSource();

            var transition = Transitions.Switch(a, "B", cts.Token);
            await WaitAsync("B loading", () => Director.UnitySceneLoadCallCounts.ContainsKey("B"));
            cts.Cancel();
            gate.TrySetResult();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Pushed));
            Assert.That(Scenes.Find("A"), Is.Null);
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
        });

        /// <summary>遷移先の hook が自分で投げた取消の例外は、取消ではなく段 AddTo の失敗になる。</summary>
        [UnityTest]
        public IEnumerator SwitchScene_AddToHookThrowsOce_FailsAtAddTo() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "B")
                {
                    created.LoadedAction = _ => throw new OperationCanceledException("B OnLoaded canceled itself");
                }
            };
            var a = await Within(Scenes.Add("A"));

            var result = await Within(Transitions.Switch(a, "B").Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.AddTo));
            Assert.That(result.Failure, Is.InstanceOf<OperationCanceledException>());
            Assert.That(Scenes.Find("B"), Is.Null);
            Assert.That(History(), Is.Empty);
        });

        /// <summary>距離政策の印が無ければ、セルの形の名前でも遷移できる。</summary>
        [UnityTest]
        public IEnumerator SwitchScene_FlagOffResources_AreAllowed() => UniTask.ToCoroutine(async () =>
        {
            var names = new[] { "Title", "PlayerScene", "Cell_0_0" };
            BuildTree(names.Select(name => (name, (string?)null, LoadType.OnDemand)).ToArray());

            foreach (var name in names)
            {
                var result = await Within(Transitions.Switch(null, name).Result);
                Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed), name);
                Assert.That(Scenes.Find(name)?.IsAvailable, Is.True, name);
            }

            Assert.That(History(), Is.Empty);
        });

        // ─── Director の閉鎖（AC12・AC18・AC19） ───

        /// <summary>
        /// from の撤去の途中（from の OnPreUnLoaded で止める）で Director を閉じる: Failed・段 RemoveFrom・例外は ObjectDisposedException、
        /// ClosedByDirector、to の Add なし、Hide 1 回、進行の印が下りる。
        /// </summary>
        [UnityTest]
        public IEnumerator Switch_DirectorClosedDuringRemove_FailsAtRemoveFrom() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var gate = new UniTaskCompletionSource();
            var entered = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "A")
                {
                    created.PreUnLoadAction = () =>
                    {
                        entered = true;
                        return gate.Task;
                    };
                }
            };
            var a = await Within(Scenes.Add("A"));

            var transition = Transitions.Switch(a, "B");
            await WaitAsync("A closing", () => a.IsClosing && entered);
            Director.Dispose();
            gate.TrySetResult();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.RemoveFrom));
            Assert.That(result.Failure, Is.InstanceOf<ObjectDisposedException>());
            Assert.That(result.ClosedByDirector, Is.True);
            Assert.That(result.ToRequest, Is.Null, "no Add");
            Assert.That(Factory.WasCreated("B"), Is.False);
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
            Assert.That(Transitions.IsBusy, Is.False);
        });

        /// <summary>Show を止めている間に Director を閉じる: Failed・ClosedByDirector、Remove・Add なし、Hide 1 回。閉鎖の後の Switch は Rejected(Closed)。
        /// 閉鎖の後に呼び手も取り消した場合も同じ（閉鎖が勝つ）。</summary>
        [UnityTest]
        public IEnumerator Switch_DirectorClosedDuringShow_FailsAndHides() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            Display.ShowGate = new UniTaskCompletionSource();

            var transition = Transitions.Switch(a, "B");
            Director.Dispose();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.Show));
            Assert.That(result.ClosedByDirector, Is.True);
            Assert.That(result.FromRemoval, Is.Null, "no Remove");
            Assert.That(result.ToRequest, Is.Null, "no Add");
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
            Assert.That(Transitions.IsBusy, Is.False);

            var after = Transitions.Switch(null, "B");
            Assert.That(after.Status, Is.EqualTo(SceneTransitionStatus.Rejected));
            Assert.That(after.Result.GetAwaiter().GetResult().Rejection, Is.EqualTo(SceneTransitionRejectReason.Closed));

            // 表示が取消を受けて投げずに Show から戻る実装でも、閉鎖の後は Remove も Add も呼ばない（from あり・なしの両方）。
            foreach (var withFrom in new[] { true, false })
            {
                var label = withFrom ? "with from" : "without from";
                BuildSiblings();
                var from = withFrom ? await Within(Scenes.Add("A")) : null;
                Display.ShowGate = new UniTaskCompletionSource();
                Display.ShowReturnsOnCancel = true;

                var quiet = Transitions.Switch(from, "B");
                Director.Dispose();
                var quietResult = await Within(quiet.Result);

                Assert.That(quietResult.Status, Is.EqualTo(SceneTransitionStatus.Failed), label);
                Assert.That(quietResult.FailedStage, Is.EqualTo(SceneTransitionStage.Show), label);
                Assert.That(quietResult.ClosedByDirector, Is.True, label);
                Assert.That(quietResult.FromRemoval, Is.Null, label + ": no Remove");
                Assert.That(quietResult.ToRequest, Is.Null, label + ": no Add");
                Assert.That(Display.HideCallCount, Is.EqualTo(1), label);
                Assert.That(Transitions.IsBusy, Is.False, label);
            }

            // 閉鎖の後に呼び手も取り消し、その後で Show の継続が走る（閉鎖と呼び手の取消が両方立つ）。閉鎖が勝ち、Canceled にしない。
            // 取消で投げる表示と、投げずに戻る表示の両方で同じ。
            foreach (var returnsOnCancel in new[] { false, true })
            {
                var label = "closed then caller canceled, " + (returnsOnCancel ? "display returns on cancel" : "display throws on cancel");
                BuildSiblings();
                var from = await Within(Scenes.Add("A"));
                var gate = new UniTaskCompletionSource();
                Display.ShowGate = gate;
                Display.ShowObservesCancelAfterGate = true;
                Display.ShowReturnsOnCancel = returnsOnCancel;
                using var cts = new CancellationTokenSource();

                var both = Transitions.Switch(from, "B", cts.Token);
                Director.Dispose();
                cts.Cancel();
                gate.TrySetResult();
                var bothResult = await Within(both.Result);

                Assert.That(bothResult.Status, Is.EqualTo(SceneTransitionStatus.Failed), label);
                Assert.That(bothResult.FailedStage, Is.EqualTo(SceneTransitionStage.Show), label);
                Assert.That(bothResult.ClosedByDirector, Is.True, label);
                Assert.That(bothResult.FromRemoval, Is.Null, label + ": no Remove");
                Assert.That(bothResult.ToRequest, Is.Null, label + ": no Add");
                Assert.That(Display.HideCallCount, Is.EqualTo(1), label);
                Assert.That(Transitions.IsBusy, Is.False, label);
            }
        });

        /// <summary>新しい個体の OnLoaded を止めている間に Director を閉じる: Failed・段 AddTo・ClosedByDirector、Hide 1 回、履歴は変わらず、Result が完了する。</summary>
        [UnityTest]
        public IEnumerator Switch_DirectorClosedAfterPointOfNoReturn_ResultIsTerminal() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var gate = new UniTaskCompletionSource();
            var entered = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "B")
                {
                    created.LoadedAction = async _ =>
                    {
                        entered = true;
                        await gate.Task;
                    };
                }
            };
            var a = await Within(Scenes.Add("A"));

            var transition = Transitions.Switch(a, "B");
            await WaitAsync("B loading", () => entered);
            Director.Dispose();
            gate.TrySetResult();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.AddTo));
            Assert.That(result.ClosedByDirector, Is.True);
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.None));
            Assert.That(History(), Is.Empty);
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
        });

        // ─── 外す個体は受けた参照（AC20） ───

        /// <summary>
        /// Show を止めている間に外部が A（1 世代目）を Remove し、Add("A") で 2 世代目を Ready にする。Show を進めると遷移は 1 世代目の撤去の
        /// 終わりを待ち、2 世代目は IsAvailable のまま残る。
        /// </summary>
        [UnityTest]
        public IEnumerator Switch_FromReplacedDuringShow_RemovesOnlyCapturedInstance() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var first = await Within(Scenes.Add("A"));
            var gate = new UniTaskCompletionSource();
            Display.ShowGate = gate;

            var transition = Transitions.Switch(first, "B");
            await Within(Scenes.Remove(first));
            var second = await Within(Scenes.Add("A"));
            Assert.That(second, Is.Not.SameAs(first));
            gate.TrySetResult();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.From, Is.SameAs(first));
            Assert.That(second.IsAvailable, Is.True, "the second generation stays");
            Assert.That(Scenes.Find("A"), Is.SameAs(second));
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
        });

        // ─── 観測（AC16） ───

        /// <summary>span SceneTransition: 成功で success、寿命の段の失敗と Hide だけの失敗で failure、target は遷移先の名前。Hide だけの失敗では entry は確定している。</summary>
        [UnityTest]
        public IEnumerator Switch_EmitsTransitionSpan() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var a = await Within(Scenes.Add("A"));
                await Within(Transitions.Switch(a, "B").Result);
                FailOnLoaded("C");
                await Within(Transitions.Switch(Scenes.Find("B"), "C").Result);
                Factory.OnCreated = null;
                Display.HideFailure = new InvalidOperationException("hide failure");
                var hideFailed = await Within(Transitions.Switch(null, "A").Result);

                var spans = sink.Records.Where(r => r.Name == TelemetryStartType.SceneTransition).ToArray();
                Assert.That(spans.Length, Is.EqualTo(3));
                Assert.That(spans[0].IsSuccess, Is.True);
                Assert.That(spans[0].Payload.TargetIdentity, Is.EqualTo("B"));
                Assert.That(spans[1].IsSuccess, Is.False);
                Assert.That(spans[1].Payload.TargetIdentity, Is.EqualTo("C"));
                Assert.That(spans[2].IsSuccess, Is.False, "Hide-only failure");
                Assert.That(spans[2].Payload.TargetIdentity, Is.EqualTo("A"));
                Assert.That(hideFailed.FailedStage, Is.EqualTo(SceneTransitionStage.Hide));
                Assert.That(History(), Is.EqualTo(new[] { ("A", "B") }), "the failed lifetime stage adds no entry; a null from adds none");
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });

        [UnityTest]
        public IEnumerator Switch_OffDuringSpan_SuppressesObservationAndCompletes() => UniTask.ToCoroutine(async () =>
        {
            var savedLevel = AppTelemetry.Level;
            var savedThresholds = AppTelemetry.Thresholds;
            var sink = new FakeTelemetrySink();
            int transitionMemoryAlerts = 0;
            void CountMemoryAlert(string message)
            {
                if (message.Contains("after SwitchScene", StringComparison.Ordinal))
                    transitionMemoryAlerts++;
            }

            AppTelemetry.AddSink(sink);
            AppTelemetry.AlertStream.AlertRaised += CountMemoryAlert;
            try
            {
                AppTelemetry.Thresholds = new TelemetryThresholds(new AppConfig(new IConfigProvider[] { new TransitionMemoryAlertConfig() }));
                foreach (var finishingLevel in new[] { TelemetryLevel.Verbose, TelemetryLevel.Off })
                {
                    BuildSiblings();
                    AppTelemetry.Level = TelemetryLevel.Verbose;
                    var oldScene = await Within(Scenes.Add("A"));
                    sink.ClearRecords();
                    transitionMemoryAlerts = 0;
                    var gate = new UniTaskCompletionSource();
                    Display.ShowGate = gate;
                    try
                    {
                        var transition = Transitions.Switch(oldScene, "B");
                        Assert.That(transition.Status, Is.EqualTo(SceneTransitionStatus.Pending));
                        Assert.That(Display.ShowCallCount, Is.EqualTo(1));
                        AppTelemetry.Level = finishingLevel;
                        gate.TrySetResult();
                        var result = await Within(transition.Result);

                        Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
                        Assert.That(result.FromEnd?.Reason, Is.EqualTo(SceneEndReason.Removed));
                        Assert.That(result.ToOutcome?.Instance?.IsAvailable, Is.True);
                        Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Pushed));
                        Assert.That(Display.HideCallCount, Is.EqualTo(1));
                        Assert.That(Transitions.IsBusy, Is.False);
                        int expected = finishingLevel == TelemetryLevel.Off ? 0 : 1;
                        Assert.That(sink.Records.Count(r => r.Name == TelemetryStartType.SceneTransition), Is.EqualTo(expected));
                        Assert.That(transitionMemoryAlerts, Is.EqualTo(expected));
                    }
                    finally { gate.TrySetResult(); }
                }
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.AlertStream.AlertRaised -= CountMemoryAlert;
                AppTelemetry.Thresholds = savedThresholds;
                AppTelemetry.Level = savedLevel;
            }
        });

        /// <summary>
        /// 遷移の観測を実の入口で数える。Off は取得と組立が 0、Verbose は前後の取得と組立が各経路で動く。Verbose で始めて Show の待機中に
        /// Off にした span は、開始時と終端の直前に current である事と、直後に解放される事を同じ文脈で確かめる。
        /// </summary>
        [UnityTest]
        public IEnumerator TransitionSkipsAssemblyAndClosesSpan() => UniTask.ToCoroutine(async () =>
        {
            var savedLevel = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                foreach (var (starting, finishing) in new[]
                {
                    (TelemetryLevel.Off, TelemetryLevel.Off),
                    (TelemetryLevel.Verbose, TelemetryLevel.Verbose),
                    (TelemetryLevel.Verbose, TelemetryLevel.Off),
                })
                {
                    var label = starting + " -> " + finishing;
                    BuildSiblings();
                    var transitions = (SceneTransitions)Director.Transitions;
                    var starts = new List<long?>();
                    var closings = new List<(long? Target, long? Before, long? After)>();
                    var built = 0;
                    var capture = transitions.CaptureTelemetryMemory;
                    transitions.CaptureTelemetryMemory = () =>
                    {
                        starts.Add(AppTelemetry.CurrentSpanId);
                        return capture();
                    };
                    var build = transitions.BuildSpanTelemetry;
                    transitions.BuildSpanTelemetry = (in Runtime.RuntimeTelemetryMemorySnapshot before,
                        in Runtime.RuntimeTelemetryMemorySnapshot after, string from, string to) =>
                    {
                        built++;
                        return build(before, after, from, to);
                    };
                    var finish = transitions.FinishTelemetrySpan;
                    transitions.FinishTelemetrySpan = (in TelemetrySpan? span, in Metadata metadata, bool success, TelemetryLevel level,
                        TelemetryTagType? tags, in TelemetryPayload payload) =>
                    {
                        var before = AppTelemetry.CurrentSpanId;
                        var elapsed = finish(span, metadata, success, level, tags, payload);
                        closings.Add((span?.SpanId, before, AppTelemetry.CurrentSpanId));
                        return elapsed;
                    };

                    var gate = new UniTaskCompletionSource();
                    Display.ShowGate = gate;
                    AppTelemetry.Level = starting;
                    sink.ClearRecords();
                    try
                    {
                        // from を持たせない。撤去の span が始まらず、Off の後の Add も span を始めないので、遷移の span が current のまま残る。
                        var transition = Transitions.Switch(null, "B");
                        Assert.That(transition.Status, Is.EqualTo(SceneTransitionStatus.Pending), label);
                        Assert.That(starts, Has.Count.EqualTo(starting == TelemetryLevel.Off ? 0 : 1), label + ": before memory");

                        AppTelemetry.Level = finishing;
                        gate.TrySetResult();
                        var result = await Within(transition.Result);

                        Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed), label);
                        Assert.That(result.ToOutcome?.Instance?.IsAvailable, Is.True, label);
                        Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.None), label);
                        Assert.That(Display.HideCallCount, Is.EqualTo(1), label);
                        Assert.That(Transitions.IsBusy, Is.False, label);

                        var observed = finishing != TelemetryLevel.Off;
                        Assert.That(built, Is.EqualTo(observed ? 1 : 0), label + ": span values");
                        Assert.That(sink.Records.Count(r => r.Name == TelemetryStartType.SceneTransition), Is.EqualTo(observed ? 1 : 0), label);
                        if (starting == TelemetryLevel.Off)
                        {
                            Assert.That(starts, Is.Empty, label);
                            Assert.That(closings, Is.Empty, label);
                            Assert.That(sink.Records, Is.Empty, label);
                            continue;
                        }

                        Assert.That(starts, Has.Count.EqualTo(observed ? 2 : 1), label + ": memory");
                        Assert.That(closings, Has.Count.EqualTo(1), label);
                        Assert.That(starts[0], Is.Not.Null, label);
                        Assert.That(closings[0].Target, Is.EqualTo(starts[0]), label + ": the finished span is the started one");
                        if (!observed)
                        {
                            Assert.That(sink.Records, Is.Empty, label);
                            Assert.That(closings[0].Before, Is.EqualTo(starts[0]), label + ": it is current just before the finish");
                            Assert.That(closings[0].After, Is.Null, label + ": it is released just after the finish");
                        }
                    }
                    finally
                    {
                        gate.TrySetResult();
                        Director.Dispose();
                    }
                }
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = savedLevel;
            }
        });

        private sealed class TransitionMemoryAlertConfig : IConfigProvider
        {
            public void Load(Dictionary<string, string> values)
                => values["telemetry:thresholds:memoryDeltaMb"] = "-1000000";
        }

        // ─── 履歴の版（AC23） ───

        /// <summary>GoBack の Show を止めている間に ClearHistory: GoBack は Discarded、History は空のまま（entry を戻さない）。</summary>
        [UnityTest]
        public IEnumerator History_ClearDuringGoBack_IsDiscarded() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            await Within(Transitions.Switch(a, "B").Result);
            var gate = new UniTaskCompletionSource();
            Display.ShowGate = gate;

            var back = Transitions.GoBack();
            Transitions.ClearHistory();
            gate.TrySetResult();
            var result = await Within(back.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Discarded));
            Assert.That(History(), Is.Empty);
        });

        /// <summary>Switch の途中の ClearHistory: Discarded、History は空。</summary>
        [UnityTest]
        public IEnumerator History_ClearDuringSwitch_IsDiscarded() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var gate = new UniTaskCompletionSource();
            Display.ShowGate = gate;

            var transition = Transitions.Switch(a, "B");
            Transitions.ClearHistory();
            gate.TrySetResult();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Discarded));
            Assert.That(History(), Is.Empty);
        });

        /// <summary>
        /// 新しい個体の Ready の通知の中で Director を閉じる: Completed・ClosedByDirector、History は空。履歴の変化は閉鎖が確定より前なら
        /// Discarded、後なら Pushed で、どちらになるかは契約に無いので「どちらか」と「どちらでも History が空」を言明する。
        /// </summary>
        [UnityTest]
        public IEnumerator History_CloseAfterReady_ResultTerminal_HistoryEmpty() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            using var subscription = Scenes.Events.Subscribe(e =>
            {
                if (e.Type == SceneEventType.Ready && e.SceneIdentify == "B")
                {
                    Director.Dispose();
                }
            });

            var result = await Within(Transitions.Switch(a, "B").Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.ClosedByDirector, Is.True);
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Pushed).Or.EqualTo(SceneHistoryChange.Discarded));
            Assert.That(History(), Is.Empty);
        });

        /// <summary>Hide を止めている間に Director を閉じ、Hide を進める: Completed・Pushed・ClosedByDirector、History は空。</summary>
        [UnityTest]
        public IEnumerator History_CloseDuringHide_ResultTerminal_HistoryEmpty() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var gate = new UniTaskCompletionSource();
            Display.HideGate = gate;

            var transition = Transitions.Switch(a, "B");
            await WaitAsync("hiding", () => Display.HideCallCount == 1);
            Director.Dispose();
            gate.TrySetResult();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.Pushed));
            Assert.That(result.ClosedByDirector, Is.True);
            Assert.That(History(), Is.Empty);
        });

        // ─── R-3（AC24） ───

        /// <summary>Switch の from が距離政策の候補: 同期の InvalidOperationException、Show 0 回、履歴と進行の印は変わらない。</summary>
        [UnityTest]
        public IEnumerator Switch_StreamByDistanceFrom_Throws() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var v = await Within(Scenes.Add("V"));
            Map.GetSceneResource("V")!.StreamByDistance = true;

            Assert.Throws<InvalidOperationException>(() => Transitions.Switch(v, "B"));
            Assert.That(Display.ShowCallCount, Is.EqualTo(0));
            Assert.That(History(), Is.Empty);
            Assert.That(Transitions.IsBusy, Is.False);
            Assert.That(v.IsAvailable, Is.True);
        });

        /// <summary>Switch の to が距離政策の候補: 同期の InvalidOperationException、Show 0 回、進行の印は変わらない。</summary>
        [UnityTest]
        public IEnumerator Switch_StreamByDistanceTo_Throws() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            Map.GetSceneResource("V")!.StreamByDistance = true;
            await UniTask.Yield();

            Assert.Throws<InvalidOperationException>(() => Transitions.Switch(null, "V"));
            Assert.That(Display.ShowCallCount, Is.EqualTo(0));
            Assert.That(Transitions.IsBusy, Is.False);
            Assert.That(Scenes.Find("V"), Is.Null);
        });

        /// <summary>GoBack の先頭の entry が距離政策の候補: 同期の InvalidOperationException、Show の回数・履歴・進行の印は変わらない。</summary>
        [UnityTest]
        public IEnumerator GoBack_StreamByDistance_ThrowsBeforeAnyChange() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            await Within(Transitions.Switch(a, "V").Result);
            Map.GetSceneResource("V")!.StreamByDistance = true;
            var shows = Display.ShowCallCount;

            Assert.Throws<InvalidOperationException>(() => Transitions.GoBack());
            Assert.That(Display.ShowCallCount, Is.EqualTo(shows));
            Assert.That(History(), Is.EqualTo(new[] { ("A", "V") }));
            Assert.That(Transitions.IsBusy, Is.False);
            Assert.That(Scenes.Find("V")?.IsAvailable, Is.True);
        });

        // ─── 到着は祖先の Ready を含む（AC27） ───

        /// <summary>
        /// 木 P → N（N は P の NecessaryAlways の子）と Ready の A。P の OnLoaded を止めて Switch(A, "N")。N が P より先に Ready に達した間、
        /// 遷移は終わらず履歴は変わらない。P の OnLoaded が投げると Failed・段 AddTo、例外は P の元の例外、履歴は変わらず、Hide 1 回。
        /// </summary>
        [UnityTest]
        public IEnumerator Switch_TargetAncestorFailsAfterTargetReady_FailsAtAddTo() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            Display = new FakeLoadingDisplay();
            BuildTree(Display, ("A", null, LoadType.OnDemand), ("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            var fault = new InvalidOperationException("P OnLoaded fault");
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "P")
                {
                    created.LoadedAction = async _ =>
                    {
                        await gate.Task;
                        throw fault;
                    };
                }
            };
            var a = await Within(Scenes.Add("A"));

            var transition = Transitions.Switch(a, "N");
            await WaitAsync("N Ready before P", () =>
                Scenes.Find("N") is { HasReachedReady: true } && Scenes.Find("P") is { HasReachedReady: false });
            Assert.That(transition.Result.Status, Is.EqualTo(UniTaskStatus.Pending), "the transition waits for the ancestor");
            Assert.That(History(), Is.Empty);
            gate.TrySetResult();
            var result = await Within(transition.Result);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.AddTo));
            Assert.That(result.Failure, Is.SameAs(fault));
            Assert.That(History(), Is.Empty);
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>
        /// 遷移の途中で行き先を外す。遷移は Failed・段 AddTo で終わる。誰かの失敗ではないので例外は無い。行き先に着いていないので、
        /// 履歴も CanGoBack も変わらない。
        /// </summary>
        [UnityTest]
        public IEnumerator Switch_TargetRemovedOnTheWay_FailsAtAddToWithoutException() => UniTask.ToCoroutine(async () =>
        {
            BuildSiblings();
            var a = await Within(Scenes.Add("A"));
            var load = new UniTaskCompletionSource();
            Director.SceneLoadGates["B"] = load;

            var transition = Transitions.Switch(a, "B");
            await WaitAsync("B loads", () => StateIs("B", SceneState.Loading));
            var removal = Scenes.Remove("B");
            Assert.That(transition.Result.Status, Is.EqualTo(UniTaskStatus.Pending), "the started load is waited for");
            load.TrySetResult();
            var result = await Within(transition.Result);
            await Within(removal);

            Assert.That(result.Status, Is.EqualTo(SceneTransitionStatus.Failed));
            Assert.That(result.FailedStage, Is.EqualTo(SceneTransitionStage.AddTo));
            Assert.That(result.Failure, Is.Null);
            Assert.That(result.ToOutcome?.End?.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(result.HistoryChange, Is.EqualTo(SceneHistoryChange.None));
            Assert.That(History(), Is.Empty);
            Assert.That(Transitions.CanGoBack, Is.False);
            Assert.That(Display.HideCallCount, Is.EqualTo(1));
            Assert.That(Transitions.IsBusy, Is.False);
        });

        // ─── 遷移の連鎖は Game が持つ（AC22） ───

        /// <summary>
        /// Title・Home の形: 木 Root → Out → {Title, Home}・Root → In。Ready の Title に外から Switch(Title, Home)、Home の OnStabled が
        /// 手順（Ready と捕まえた遷移の結果の後に出す。OnStabled は await しない）で Switch(Out, In) を出す。両方 Completed、Rejected 0。
        /// </summary>
        [UnityTest]
        public IEnumerator TransitionChain_TitleHomeShape_BothComplete() => UniTask.ToCoroutine(async () =>
        {
            BuildChainTree();
            SceneTransition? second = null;
            var procedureDone = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "Home")
                {
                    created.StabledAction = () =>
                    {
                        SwitchAfterArrival(Scenes.Find("Home")!, "Out", "In", t => second = t, () => procedureDone = true).Forget();
                        return UniTask.CompletedTask;
                    };
                }
            };
            var title = await Within(Scenes.Add("Title"));
            var outScene = Scenes.Find("Out")!;

            var first = Transitions.Switch(title, "Home");
            var firstResult = await Within(first.Result);
            await WaitAsync("the chain issued the second", () => procedureDone);
            Assert.That(second, Is.Not.Null);
            var secondResult = await Within(second!.Result);

            Assert.That(firstResult.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(secondResult.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            var home = firstResult.ToOutcome!.Value.Instance!;
            Assert.That(Scenes.Find("In")?.IsAvailable, Is.True);
            Assert.That(outScene.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(title.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(home.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
        });

        /// <summary>
        /// Result の形: 木 Root → In → Result・Root → Out → Title。遷移でない Add で出した Result の OnStabled が同期の印を立ててから
        /// 手順で Switch(In, Title) を出す。Completed、印は Switch の受理より前、Result は Ready に達してから終わる。
        /// </summary>
        [UnityTest]
        public IEnumerator TransitionChain_ResultShape_ExitsAfterReady() => UniTask.ToCoroutine(async () =>
        {
            Display = new FakeLoadingDisplay();
            BuildTree(
                Display,
                ("Root", null, LoadType.OnDemand),
                ("In", "Root", LoadType.OnDemand),
                ("Result", "In", LoadType.OnDemand),
                ("Out", "Root", LoadType.OnDemand),
                ("Title", "Out", LoadType.OnDemand));
            var order = new System.Collections.Generic.List<string>();
            SceneTransition? exit = null;
            var procedureDone = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "Result")
                {
                    created.StabledAction = () =>
                    {
                        order.Add("stop-world");
                        SwitchAfterArrival(Scenes.Find("Result")!, "In", "Title", t =>
                        {
                            order.Add("switch:" + t.Status);
                            exit = t;
                        }, () => procedureDone = true).Forget();
                        return UniTask.CompletedTask;
                    };
                }
            };

            var request = Scenes.Add("Result");
            var result = request.Instance!;
            var inScene = result.Parent!; // 遷移と In の撤去まで Add の呼び出しの中で終わりうるので、名前では引かない。
            await WaitAsync("the exit issued", () => procedureDone);
            Assert.That(exit, Is.Not.Null);
            var exitResult = await Within(exit!.Result);

            Assert.That(exitResult.Status, Is.EqualTo(SceneTransitionStatus.Completed));
            Assert.That(order, Is.EqualTo(new[] { "stop-world", "switch:Pending" }), "the synchronous mark comes before the switch is accepted");
            Assert.That(result.HasReachedReady, Is.True, "Result reached Ready before it ended");
            Assert.That(result.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(inScene.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(Scenes.Find("Title")?.IsAvailable, Is.True);
        });

        /// <summary>Home の Ready の後、外側の Hide を止めている間に Home だけを外す: Home の継続は遷移を出さず、Out は IsAvailable のまま。</summary>
        [UnityTest]
        public IEnumerator TransitionChain_IssuerRemovedWhileWaiting_DoesNotSwitch() => UniTask.ToCoroutine(async () =>
        {
            BuildChainTree();
            SceneTransition? second = null;
            var procedureDone = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "Home")
                {
                    created.StabledAction = () =>
                    {
                        SwitchAfterArrival(Scenes.Find("Home")!, "Out", "In", t => second = t, () => procedureDone = true).Forget();
                        return UniTask.CompletedTask;
                    };
                }
            };
            var title = await Within(Scenes.Add("Title"));
            var outScene = Scenes.Find("Out")!;
            var hideGate = new UniTaskCompletionSource();
            Display.HideGate = hideGate;

            var first = Transitions.Switch(title, "Home");
            await WaitAsync("Home Ready and hiding", () => Scenes.Find("Home") is { HasReachedReady: true } && Display.HideCallCount == 1);
            var home = Scenes.Find("Home")!;
            await Within(Scenes.Remove(home));
            hideGate.TrySetResult();
            await Within(first.Result);
            await WaitAsync("the continuation finished", () => procedureDone);

            Assert.That(second, Is.Null, "the removed issuer does not switch");
            Assert.That(outScene.IsAvailable, Is.True);
        });

        /// <summary>
        /// Game の発行元の手順（SampleGame の SceneFlow.SwitchAfterArrival と同じ順）: 始めた時の Current を捕まえ、自分の Ready を待ち、
        /// 捕まえた遷移の Result を待ち、自分が IsAvailable なら祖先を from にして Switch を出す。
        /// </summary>
        private async UniTaskVoid SwitchAfterArrival(
            ISceneInstance self, string ancestor, string to, Action<SceneTransition> issued, Action done)
        {
            try
            {
                var captured = Transitions.Current;
                if (!await self.WhenReady)
                {
                    return;
                }

                if (captured != null)
                {
                    await captured.Result;
                }

                if (!self.IsAvailable)
                {
                    return;
                }

                var from = self.Parent;
                while (from != null && from.Identity != ancestor)
                {
                    from = from.Parent;
                }

                issued(Transitions.Switch(from, to));
            }
            finally
            {
                done();
            }
        }

        private void BuildChainTree()
        {
            Display = new FakeLoadingDisplay();
            BuildTree(
                Display,
                ("Root", null, LoadType.OnDemand),
                ("Out", "Root", LoadType.OnDemand),
                ("Title", "Out", LoadType.OnDemand),
                ("Home", "Out", LoadType.OnDemand),
                ("In", "Root", LoadType.OnDemand));
        }

        // ─── helper ───

        private FakeLoadingDisplay Display { get; set; } = null!;

        private ISceneTransitions Transitions => Director.Transitions;

        /// <summary>兄弟 A・B・C と、R-3 の確認に使う V（どれも root）。</summary>
        private void BuildSiblings()
        {
            Display = new FakeLoadingDisplay();
            BuildTree(
                Display,
                ("A", null, LoadType.OnDemand),
                ("B", null, LoadType.OnDemand),
                ("C", null, LoadType.OnDemand),
                ("V", null, LoadType.OnDemand));
        }

        /// <summary>その名前の次の生成で OnLoaded が投げる。投げる例外を返す。</summary>
        private Exception FailOnLoaded(string identity)
        {
            var fault = new InvalidOperationException(identity + " OnLoaded fault");
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == identity)
                {
                    created.LoadedAction = _ => throw fault;
                }
            };
            return fault;
        }

        private (string From, string To)[] History()
            => Transitions.History.Select(e => (e.From, e.To)).ToArray();

        private static async UniTask<SceneTransitionResult> AwaitResult(SceneTransition transition) => await transition;

        private static void AssertSameResult(SceneTransitionResult expected, SceneTransitionResult actual)
        {
            Assert.That(actual.Status, Is.EqualTo(expected.Status));
            Assert.That(actual.FailedStage, Is.EqualTo(expected.FailedStage));
            Assert.That(actual.HistoryChange, Is.EqualTo(expected.HistoryChange));
            Assert.That(actual.Failure, Is.SameAs(expected.Failure));
            Assert.That(actual.ToRequest, Is.SameAs(expected.ToRequest));
        }

        /// <summary>
        /// ロード中の P の OnStabled の中から P を外す遷移を出し（hook は待たない）、その後で同じ OnStabled が投げる。
        /// 木は R（Ready）の下に P、P の NecessaryAlways の子 N・M。P・N・M が終わり、P を出した元の Add が決着し、Result が終端で、
        /// Hide が 1 回、進行の印が下り、次の Switch が受理される。どれも待ちの上限（frame 数）の内に終わる。
        /// base の寿命の調停には、同じ時点の IScenes.Remove が終わらない既知の順がある。それが遷移の停止と進行の印の固着になるかを確かめる。
        /// </summary>
        [UnityTest]
        public IEnumerator Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            Display = new FakeLoadingDisplay();
            var display = Display;
            BuildHeldTree(display);
            var gate = new UniTaskCompletionSource();
            SceneTransition? transition = null;
            (ISceneInstance N, ISceneInstance M)? children = null; // P の撤去は遷移の受理の中で終わりうるので、その前に控える。
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity != "P")
                {
                    return;
                }

                created.StabledAction = async () =>
                {
                    // fake の load は待ちが無いと Add の中で同期に OnStabled まで進むので、外の変数でなく hook の中で個体を引く。
                    children = (Scenes.Find("N")!, Scenes.Find("M")!);
                    transition = Transitions.Switch(Scenes.Find("P"), "Y");
                    await gate.Task;
                    throw new InvalidOperationException("AC25: P OnStabled fault");
                };
            };

            await Within(Scenes.Add("R"));
            var request = Scenes.Add("P");
            var p = request.Instance!;
            await WaitAsync("AC25a: transition issued and P closing", () => transition != null && (p.IsClosing || p.WhenEnded.Status == UniTaskStatus.Succeeded));
            var issued = transition!;
            Assert.That(issued.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected), "AC25a: accepted");
            var n = children!.Value.N;
            var m = children.Value.M;
            await WaitAsync("AC25a: P leaves without waiting for its OnStabled", () => p.WhenEnded.Status == UniTaskStatus.Succeeded);
            Assert.That(p.HasReachedReady, Is.False);

            gate.TrySetResult();

            static bool Ended(ISceneInstance x) => x.WhenEnded.Status == UniTaskStatus.Succeeded;
            var settled = await SettlesAsync(() =>
                Ended(p) && Ended(n) && Ended(m) && request.Status != SceneRequestStatus.Pending
                && issued.Status != SceneTransitionStatus.Pending);
            TestContext.WriteLine(DescribeHeld("AC25a", settled, p, n, m, request, display)
                + " transition=" + issued + " busy=" + Transitions.IsBusy
                + (issued.Status != SceneTransitionStatus.Pending ? " result=" + issued.Result.GetAwaiter().GetResult() : ""));
            Assert.That(settled, Is.True, "AC25a: did not settle | " + DescribeHeld("AC25a", settled, p, n, m, request, display) + " transition=" + issued);
            Assert.That(display.HideCallCount, Is.EqualTo(1), "AC25a: Hide once");
            Assert.That(Transitions.IsBusy, Is.False, "AC25a: busy released");

            var next = Transitions.Switch(null, "Z");
            Assert.That(next.Status, Is.Not.EqualTo(SceneTransitionStatus.Rejected), "AC25a: the next Switch is accepted");
            var nextResult = await Within(next.Result);
            Assert.That(nextResult.Status, Is.EqualTo(SceneTransitionStatus.Completed), "AC25a: the next Switch completes");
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
    }
}
