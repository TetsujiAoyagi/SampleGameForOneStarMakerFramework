#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// スパイク（マージしない）: 「ロードを始めた群は Ready まで外さない」規則をやめた時に、外す操作 × 外す時点 × 失敗の全部の組で
    /// 撤去が終わるかを見る。<see cref="EveryRemoval_Converges"/> はどちらの規則でも成り立つべき事だけを言明する。
    /// Rule_ で始まる test は新しい規則の言明で、今の規則では落ちる。
    /// </summary>
    [TestFixture]
    public sealed class SceneNoReadyHoldTests : SceneOperationTestBase
    {
        private const int SettleFrames = 600;

        private static readonly string[] Operations = { "Remove", "Legacy", "Withdraw", "RemoveThenRoot" };

        // 手順が通る順。失敗を入れる hook は、外す時点と同じか後ろの物だけを組にする。
        private static readonly string[] Points = { "PLoad", "NLoad", "NLoaded", "NStabled", "PLoaded", "PStabled" };
        private static readonly string[] HookFaults = { "NLoaded", "NStabled", "PLoaded", "PStabled" };
        private static readonly string[] CleanupFaults = { "None", "NPreUnload", "NRelease", "PRelease" };

        private IScenes Scenes => Director;

        private readonly List<string> _trace = new();
        private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

        private static IEnumerable<string> Cases()
        {
            foreach (var operation in Operations)
            {
                for (var point = 0; point < Points.Length; point++)
                {
                    foreach (var fault in CleanupFaults)
                    {
                        yield return operation + "/" + Points[point] + "/" + fault;
                    }

                    foreach (var fault in HookFaults)
                    {
                        if (Array.IndexOf(Points, fault) >= point)
                        {
                            yield return operation + "/" + Points[point] + "/" + fault;
                        }
                    }
                }
            }
        }

        private int Count(string key) => _counts.TryGetValue(key, out var count) ? count : 0;

        private void Mark(string key)
        {
            _counts[key] = Count(key) + 1;
            _trace.Add(key);
        }

        /// <summary>R（Ready）の下に P、P の NecessaryAlways の子 N・M。point で止め、fault の所で投げる。</summary>
        private UniTaskCompletionSource BuildHeldTree(string point, string fault)
        {
            LogAssert.ignoreFailingMessages = true;
            _trace.Clear();
            _counts.Clear();
            BuildTree(
                ("R", null, LoadType.OnDemand),
                ("P", "R", LoadType.OnDemand),
                ("N", "P", LoadType.NecessaryAlways),
                ("M", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            if (point is "PLoad" or "NLoad")
            {
                Director.SceneLoadGates[point.Substring(0, 1)] = gate;
            }

            async UniTask Hook(string key)
            {
                Mark("begin:" + key);
                if (key == point)
                {
                    await gate.Task;
                }

                if (key == fault)
                {
                    throw new InvalidOperationException("spike fault " + key);
                }

                Mark("end:" + key);
            }

            Factory.OnCreated = created => Configure(created, Hook);
            Director.UnitySceneUnloadAction = id =>
            {
                Mark("release:" + id);
                return fault == id + "Release"
                    ? UniTask.FromException(new InvalidOperationException("spike fault release " + id))
                    : UniTask.CompletedTask;
            };
            return gate;
        }

        private static void Configure(TestSceneBase created, Func<string, UniTask> hook)
        {
            var id = created.SceneResource.Identity;
            created.LoadedAction = _ => hook(id + "Loaded");
            created.StabledAction = () => hook(id + "Stabled");
            created.PreUnLoadAction = () => hook(id + "PreUnload");
        }

        private bool IsHeldAt(string point)
            => point is "PLoad" or "NLoad"
                ? StateIs(point.Substring(0, 1), SceneState.Loading)
                : Count("begin:" + point) == 1;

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

        private string Snapshot(string label)
        {
            string State(string id) => Director.ContainsScene(id) ? Director.GetSceneState(id).ToString() : "(gone)";
            return label + ": P=" + State("P") + " N=" + State("N") + " M=" + State("M") + " | " + string.Join(" ", _trace) + " | " + Describe();
        }

        /// <summary>全部の組で、P と子が終わり、要求と Remove が決着し、終いの hook の対と順が保たれ、残りが 0。</summary>
        [UnityTest]
        public IEnumerator EveryRemoval_Converges([ValueSource(nameof(Cases))] string scenario)
            => UniTask.ToCoroutine(async () =>
        {
            var parts = scenario.Split('/');
            var (operation, point, fault) = (parts[0], parts[1], parts[2]);
            var gate = BuildHeldTree(point, fault);
            var root = await Within(Scenes.Add("R"));
            using var cts = new CancellationTokenSource();
            var request = Scenes.AddChild(root, "P", cts.Token);
            var p = request.Instance!;
            await WaitAsync(scenario + " held", () => IsHeldAt(point));
            var n = Director.GetCurrentInstance("N")!;
            var m = Director.GetCurrentInstance("M")!;

            SceneRemoval? removal = null;
            SceneRemoval? rootRemoval = null;
            var legacyReturned = operation != "Legacy";
            async UniTaskVoid RunLegacy()
            {
                try
                {
                    await Director.UnloadScene("P");
                }
                catch (Exception)
                {
                    // 解放の失敗は元の例外で返る。ここでは戻る事だけを見る。
                }

                legacyReturned = true;
            }

            switch (operation)
            {
                case "Remove":
                    removal = Scenes.Remove(p);
                    break;
                case "Legacy":
                    RunLegacy().Forget();
                    break;
                case "Withdraw":
                    cts.Cancel();
                    break;
                case "RemoveThenRoot":
                    removal = Scenes.Remove(p);
                    rootRemoval = Scenes.Remove(root);
                    break;
            }

            await UniTask.Yield(PlayerLoopTiming.Update);
            await UniTask.Yield(PlayerLoopTiming.Update);
            gate.TrySetResult();

            static bool Ended(ISceneInstance x) => x.WhenEnded.Status == UniTaskStatus.Succeeded;
            var settled = await SettlesAsync(() =>
                Ended(p) && Ended(n) && Ended(m)
                && request.Status != SceneRequestStatus.Pending
                && legacyReturned
                && (removal == null || removal.IsSettled)
                && (rootRemoval == null || (rootRemoval.IsSettled && Ended(root))));
            TestContext.WriteLine(Snapshot(scenario + " settled=" + settled + " ready=" + p.HasReachedReady));
            Assert.That(settled, Is.True, Snapshot(scenario + " did not settle"));

            foreach (var id in new[] { "P", "N", "M" })
            {
                // OnLoaded を正常に終えた世代は、OnPreUnLoaded がちょうど 1 回。
                Assert.That(Count("begin:" + id + "PreUnload"), Is.LessThanOrEqualTo(1), Snapshot(scenario + " PreUnload twice: " + id));
                if (Count("end:" + id + "Loaded") == 1)
                {
                    Assert.That(Count("begin:" + id + "PreUnload"), Is.EqualTo(1), Snapshot(scenario + " OnLoaded without OnPreUnLoaded: " + id));
                }

                Assert.That(Count("release:" + id), Is.LessThanOrEqualTo(1), Snapshot(scenario + " released twice: " + id));
            }

            var firstChildRelease = FirstOf("release:N", "release:M");
            foreach (var id in new[] { "N", "M" })
            {
                var preUnload = _trace.IndexOf("begin:" + id + "PreUnload");
                if (preUnload >= 0 && firstChildRelease >= 0)
                {
                    Assert.That(preUnload, Is.LessThan(firstChildRelease), Snapshot(scenario + " a sibling was released before PreUnload of " + id));
                }
            }

            // P だけを外す時、P の終いは子孫の解放の後。R も外す時は、R の撤去が P・N・M を 1 回の 3 相で引き取る事があり、
            // その時の P の OnPreUnLoaded は最初の解放より前。どちらでも、子の解放の途中には入らない。
            var ownPreUnload = _trace.IndexOf("begin:PPreUnload");
            var lastChildRelease = Math.Max(_trace.IndexOf("release:N"), _trace.IndexOf("release:M"));
            if (ownPreUnload >= 0)
            {
                var withChildren = operation == "RemoveThenRoot" && ownPreUnload < firstChildRelease;
                Assert.That(withChildren || ownPreUnload > lastChildRelease, Is.True, Snapshot(scenario + " P out of order"));
            }

            if (operation == "RemoveThenRoot")
            {
                Assert.That(_trace.IndexOf("begin:RPreUnload"), Is.GreaterThan(Math.Max(lastChildRelease, _trace.IndexOf("release:P"))), Snapshot(scenario + " R before its subtree"));
            }

            await WaitAsync(scenario + " nothing in flight", () => Director.InFlightOperationCount == 0 && Director.UnloadClaimCount == 0);
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(operation == "RemoveThenRoot" ? 0 : 1), Snapshot(scenario + " live generations"));

            if (operation != "RemoveThenRoot" && !fault.EndsWith("Release", StringComparison.Ordinal))
            {
                // 同じ名前をもう一度作れる（残りが無い）。
                Factory.OnCreated = null;
                Director.SceneLoadGates.Clear();
                var next = await Within(Scenes.AddChild(root, "P"));
                Assert.That(next, Is.Not.SameAs(p), scenario + ": next generation");
                Assert.That(next.HasReachedReady, Is.True, scenario + ": next generation is Ready");
            }
        });

        private int FirstOf(string a, string b)
        {
            var x = _trace.IndexOf(a);
            var y = _trace.IndexOf(b);
            return x < 0 ? y : y < 0 ? x : Math.Min(x, y);
        }

        // ─── 新しい規則の言明 ───

        /// <summary>Unity のロード中に外すと、ロードの完了の後、OnLoaded を呼ばずに終える。</summary>
        [UnityTest]
        public IEnumerator Rule_RemovedWhileLoading_SkipsLoaded([Values("Remove", "Legacy", "Withdraw")] string operation)
            => UniTask.ToCoroutine(async () =>
        {
            var (p, gate) = await HoldAndRemoveAsync("PLoad", operation);
            gate.TrySetResult();
            var end = await Within(p.WhenEnded);
            Assert.That(end.ReachedReady, Is.False, Snapshot(operation));
            Assert.That(Count("begin:PLoaded") + Count("begin:PStabled"), Is.EqualTo(0), Snapshot(operation));
            Assert.That(Count("release:P"), Is.EqualTo(1), Snapshot(operation));
        });

        /// <summary>OnLoaded の実行中に外すと、その完了を待ち、OnStabled を呼ばずに、OnPreUnLoaded を対で呼んで終える。</summary>
        [UnityTest]
        public IEnumerator Rule_RemovedInLoaded_SkipsStabled_PairsPreUnload([Values("Remove", "Legacy", "Withdraw")] string operation)
            => UniTask.ToCoroutine(async () =>
        {
            var (p, gate) = await HoldAndRemoveAsync("PLoaded", operation);
            await HoldAsync(operation + " waits the running hook", () => p.WhenEnded.Status == UniTaskStatus.Pending && Count("release:P") == 0);
            gate.TrySetResult();
            var end = await Within(p.WhenEnded);
            Assert.That(end.ReachedReady, Is.False, Snapshot(operation));
            Assert.That(Count("begin:PStabled"), Is.EqualTo(0), Snapshot(operation));
            Assert.That(Count("begin:PPreUnload"), Is.EqualTo(1), Snapshot(operation));
        });

        /// <summary>OnStabled の実行中に外すと、その戻りを待たずに終える（親の撤去と同じ扱い）。</summary>
        [UnityTest]
        public IEnumerator Rule_RemovedInStabled_DoesNotWaitForIt([Values("Remove", "Legacy", "Withdraw")] string operation)
            => UniTask.ToCoroutine(async () =>
        {
            var (p, gate) = await HoldAndRemoveAsync("PStabled", operation);
            var end = await Within(p.WhenEnded);
            Assert.That(end.ReachedReady, Is.False, Snapshot(operation));
            Assert.That(Count("begin:PPreUnload"), Is.EqualTo(1), Snapshot(operation));
            gate.TrySetResult();
            await WaitAsync(operation + " nothing in flight", () => Director.InFlightOperationCount == 0);
        });

        /// <summary>ロード中に取り下げた直後の Add は、次の世代になって Ready に達する（前の世代は生き返らない）。</summary>
        [UnityTest]
        public IEnumerator Rule_AddAfterWithdrawWhileLoading_GetsNextGeneration()
            => UniTask.ToCoroutine(async () =>
        {
            var (p, gate) = await HoldAndRemoveAsync("PLoad", "Withdraw");
            var renewed = Scenes.Add("P");
            Assert.That(renewed.Instance, Is.Not.SameAs(p), "the next generation");
            Director.SceneLoadGates.Clear();
            gate.TrySetResult();
            var next = await Within(renewed);
            Assert.That(next.HasReachedReady, Is.True);
            Assert.That((await Within(p.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn));
            Assert.That(Director.UnitySceneLoadCallCounts["P"], Is.EqualTo(2), "loaded again");
        });

        /// <summary>変えない規則: NecessaryAlways の子への直接の Remove は、親の Ready の後まで遅らせる。</summary>
        [UnityTest]
        public IEnumerator Kept_NecessaryChildRemove_WaitsForParentReady()
            => UniTask.ToCoroutine(async () =>
        {
            var gate = BuildHeldTree("PLoaded", "None");
            var root = await Within(Scenes.Add("R"));
            var request = Scenes.AddChild(root, "P");
            await WaitAsync("held", () => IsHeldAt("PLoaded"));
            var n = Director.GetCurrentInstance("N")!;
            var removal = Scenes.Remove(n);
            await HoldAsync("N stays while P is in OnLoaded", () => !removal.IsSettled && Count("begin:NPreUnload") == 0);
            gate.TrySetResult();
            var p = await Within(request);
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(p.IsAvailable, Is.True, "P stays");
        });

        /// <summary>
        /// 外した後に OnLoaded が投げた例外が、ログか世代の終わりのどちらかに出る。今の規則は「Ready の前の失敗は Failed が勝つ」で残す。
        /// </summary>
        [UnityTest]
        public IEnumerator Added_FaultAfterRemovalInLoaded_IsNotLost([Values("Remove", "Legacy", "Withdraw")] string operation)
            => UniTask.ToCoroutine(async () =>
        {
            var logged = 0;
            void OnLog(string condition, string stackTrace, UnityEngine.LogType type)
            {
                if (condition.Contains("spike fault PLoaded", StringComparison.Ordinal))
                {
                    logged++;
                }
            }

            UnityEngine.Application.logMessageReceived += OnLog;
            try
            {
                var (p, gate) = await HoldAndRemoveAsync("PLoaded", operation, "PLoaded");
                gate.TrySetResult();
                var end = await Within(p.WhenEnded);
                await WaitAsync(operation + " nothing in flight", () => Director.InFlightOperationCount == 0);
                TestContext.WriteLine(operation + " reason=" + end.Reason + " failure=" + (end.Failure?.Message ?? "(null)") + " logged=" + logged);
                Assert.That(end.Failure != null || logged > 0, Is.True, operation + ": the fault is lost, reason=" + end.Reason);
            }
            finally
            {
                UnityEngine.Application.logMessageReceived -= OnLog;
            }
        });

        /// <summary>変えない規則: Ready の通知の中の Remove は、要求の公開の後に撤去を始める（ReadyNotification_Reentry の (c) と同じ）。</summary>
        [UnityTest]
        public IEnumerator Kept_RemoveInReadyNotification_StartsAfterPublication()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("C", null, LoadType.OnDemand));
            SceneRemoval? removal = null;
            var preUnloadingInNotification = -1;
            OnEvent = sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "C")
                {
                    removal = Scenes.Remove("C");
                    preUnloadingInNotification = CountEvents("PreUnloading:C");
                }
            };
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["C"] = gate;
            var request = Scenes.Add("C");
            await WaitAsync("loading", () => StateIs("C", SceneState.Loading));
            gate.TrySetResult();
            await Within(request);
            Assert.That(request.Status, Is.EqualTo(SceneRequestStatus.Ready));
            Assert.That(preUnloadingInNotification, Is.EqualTo(0), "no PreUnloading inside the notification");
            var end = await Within(removal!);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(end.ReachedReady, Is.True);
        });

        private async UniTaskVoid UnloadQuietly()
        {
            try
            {
                await Director.UnloadScene("P");
            }
            catch (Exception)
            {
                // 終わり方は世代の終端で見る。
            }
        }

        private async UniTask<(ISceneInstance P, UniTaskCompletionSource Gate)> HoldAndRemoveAsync(string point, string operation, string fault = "None")
        {
            var gate = BuildHeldTree(point, fault);
            var root = await Within(Scenes.Add("R"));
            var cts = new CancellationTokenSource();
            var request = Scenes.AddChild(root, "P", cts.Token);
            await WaitAsync(operation + " held", () => IsHeldAt(point));
            switch (operation)
            {
                case "Remove":
                    Scenes.Remove(request.Instance!);
                    break;
                case "Legacy":
                    UnloadQuietly().Forget();
                    break;
                case "Withdraw":
                    cts.Cancel();
                    break;
            }

            return (request.Instance!, gate);
        }
    }
}
