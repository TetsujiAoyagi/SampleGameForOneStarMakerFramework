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
using OneStarMaker.Tests.SceneSystem.KernelWiring;
using OneStarMaker.Tests.SceneSystem.TestDoubles;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneFailureReclaimTests
    {
        [UnityTest]
        public IEnumerator AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady_Continued()
            => Continued.Test(async () =>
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

            var a = Scenes.Add("Cell_A");
            await WaitAsync("AC16 cell preloading", () => StateIs("Cell_A", SceneState.PreLoading));
            var seasonRequest = Scenes.Add("Season");
            Assert.That(seasonRequest.Instance, Is.SameAs(Scenes.Find("Season")), "AC16: the direct Add joins the auto-created Season");
            Continued.Replaced("AC16: Season waits for Cell_A's flow", StateIs("Season", SceneState.PreLoaded), true, false);

            var aEnded = Continued.Clean(a.Instance!.WhenEnded, "Cell_A").Preserve();
            cellGate.TrySetException(fault);
            var failure = NotReady(await CaptureAsync(a.AsUniTask()), "AC16: Cell_A");
            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Continued.Premise("Cell_A の PreLoad が投げた", ReferenceEquals(failure.End.Failure, fault));

            var season = await Within(seasonRequest);
            Assert.That(season.HasReachedReady, Is.True, "AC16: Season reaches Ready without another request");
            Continued.Seen("G1", "A は Failed、Season の要求は Ready で決着");
            await HoldAsync("AC16 Season stays", () => season.IsAvailable && season.WhenEnded.Status == UniTaskStatus.Pending);
            Assert.That(Director.ContainsScene("Cell_A"), Is.False, "AC16: Cell_A is reclaimed");
            await Within(aEnded);
            Continued.Seen("G2", "Cell_A の終わりで片付いている");
        });

        [UnityTest]
        public IEnumerator RecreatedNecessaryChildFault_KeepsReadyParent_Continued()
            => Continued.Test(async () =>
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
            Continued.Replaced("P's group is {P, N}", Director.GroupMemberCount("P"), 2, 0);

            // 成功する往復を 2 回。P の群は育たない。
            for (var round = 0; round < 2; round++)
            {
                var n = Scenes.Find("N")!;
                Assert.That((await Within(Continued.CleanOf(Scenes.Remove(n), n))).Reason, Is.EqualTo(SceneEndReason.Removed));
                Continued.Replaced("the ended N leaves P's group (round " + round + ")", Director.GroupMemberCount("P"), 1, 0);
                Assert.That(parent.IsAvailable, Is.True, "P は N の撤去で変わらない");
                var renewed = await Within(Scenes.Add("N"));
                Assert.That(renewed.Parent, Is.SameAs(parent), "the recreated N is under the same P");
                Continued.Replaced("the recreated N does not join the finished P's group", Director.GroupMemberCount("P"), 1, 0);
                Assert.That(parent.IsAvailable && renewed.IsAvailable, Is.True, "P と作り直した N が使える");
            }

            // 作り直した N の失敗は N だけを回収する。
            Continued.AssertNoOverlap();
            Continued.Seen("G2 G6", "N の往復 2 回: 決着の時点で片付き、重ならない");
            var last = Scenes.Find("N")!;
            Assert.That((await Within(Continued.CleanOf(Scenes.Remove(last), last))).Reason, Is.EqualTo(SceneEndReason.Removed));
            failNext = true;
            LogAssert.Expect(LogType.Exception, new Regex("ss1 recreated n stabled fault"));
            var failed = NotReady(await CaptureAsync(Scenes.Add("N").AsUniTask()), "recreated N");
            Assert.That(failed.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Continued.Premise("作り直した N の OnStabled が投げた", ReferenceEquals(failed.End.Failure, fault));
            Continued.Seen("G1", "作り直した N の要求が Failed で決着");
            await HoldAsync("P stays after the recreated N failed",
                () => parent.IsAvailable && parent.WhenEnded.Status == UniTaskStatus.Pending && !Director.ContainsScene("N"));
            Continued.Replaced("Director.GroupMemberCount('P')", Director.GroupMemberCount("P"), 1, 0);
            Continued.AssertClean("N の全部の世代", "N");
            Continued.Seen("G2", "失敗した N が片付き、P は残る");
        });

        [UnityTest]
        public IEnumerator DeferredRemoveReleaseFailure_FirstRemoveFails_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = loadGate;
            var request = Scenes.Add("Solo");
            await WaitAsync("AC15 loading", () => StateIs("Solo", SceneState.Loading));
            var removal = Scenes.Remove(request.Instance!);

            var releaseFailure = new InvalidOperationException("ss1 deferred removal release fault");
            var releaseThrew = 0;
            Director.UnitySceneUnloadAction = _ =>
            {
                releaseThrew++;
                return UniTask.FromException(releaseFailure);
            };
            LogAssert.Expect(LogType.Exception, new Regex("ss1 deferred removal release fault"));
            loadGate.TrySetResult();

            var instance = request.Instance!;
            Continued.Replaced("T9: the request", Continued.Kind(await CaptureAsync(request.AsUniTask())), "none", "NotReady:Removed");
            Continued.Seen("G1", "要求が決着");
            Continued.Replaced("T9: the request is Ready", instance.HasReachedReady, true, false);
            Assert.That(ReleaseFailedInner(await CaptureAsync(removal.AsUniTask())), Is.SameAs(releaseFailure), "AC15: the first Remove fails with the release exception");
            Assert.That((await Within(instance.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "SS-2 AC6: ends ReleaseFailed");
            Assert.That(CountEvents("Removed:Solo") + CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(0), "解放に失敗した個体は、撤去の終わりを通知しない");
            Assert.That(ReleaseFailedInner(await CaptureAsync(Scenes.Remove(instance).AsUniTask())), Is.SameAs(releaseFailure), "AC15: the second Remove fails fast");
            Assert.That(SceneLedger.LoadedCount("Solo"), Is.EqualTo(1), "前提: 実体がロードされていた");
            Continued.Premise("解放が 1 回投げた", releaseThrew == 1);
            Continued.Seen("G1 G7", "解放の失敗が、2 回の Remove の例外と ReleaseFailed の終わりで出る");
        });

        [UnityTest]
        public IEnumerator NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes_Continued()
            => Continued.Test(async () =>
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

            var legacy = Director.AddScene("P", null, CancellationToken.None);
            await WaitAsync("M OnLoaded entered", () => loadedEntered);
            var root = Director.GetCurrentInstance("P")!;
            var m = Director.GetCurrentInstance("M")!;
            var a = Director.GetCurrentInstance("A")!;
            var b = Director.GetCurrentInstance("B")!;
            Assert.That(a.HasReachedReady && b.HasReachedReady, Is.True, "A and B are Ready before M's OnLoaded");
            var ended = Continued.Clean(root.WhenEnded, "P", "M", "A", "B").Preserve();
            loadedGate.TrySetResult();

            Assert.That(await CaptureAsync(legacy), Is.SameAs(loadedFault), "the legacy Add throws the original exception");
            Continued.Seen("G1", "旧い Add が元の例外で決着");
            Assert.That((await Within(root.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "P ends Failed");
            Continued.Replaced("M ends", (await Within(m.WhenEnded)).Reason, SceneEndReason.ParentRemoved, SceneEndReason.Failed);
            Assert.That((await Within(a.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "A ends");
            Assert.That((await Within(b.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "B ends");
            Assert.That(childPreUnloads, Is.EqualTo(1), "A's PreUnload is called once and not called again (revision 13)");
            Assert.That(bUnloads, Is.EqualTo(1), "B's Unity scene is released once");
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("M") || Director.ContainsScene("A") || Director.ContainsScene("B"),
                Is.False, "nothing is left");

            await Within(ended);
            Continued.Seen("G2 G4 G7", "子の PreUnload が投げても、根の終わりの時点で、全部の個体の hook の対と実体が片付いている");
            var again = await Within(Scenes.Add("P"));
            Assert.That(again.HasReachedReady, Is.True, "the same name is issued again and reaches Ready");
            Continued.AssertNoOverlap();
            Continued.Seen("G6", "同じ名前の次の世代が、返却の後に Ready");
        });

        [UnityTest]
        public IEnumerator NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes_Continued()
            => Continued.Test(async () =>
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

            var legacy = Director.AddScene("P", null, CancellationToken.None);
            await WaitAsync("M OnLoaded entered", () => loadedEntered);
            var instances = new[] { "P", "X", "M", "A", "B" }.Select(id => Director.GetCurrentInstance(id)!).ToArray();
            Assert.That(instances[1].HasReachedReady && instances[3].HasReachedReady && instances[4].HasReachedReady, Is.True,
                "X, A and B are Ready before M's OnLoaded");
            var ended = Continued.Clean(instances[0].WhenEnded, "P", "X", "M", "A", "B").Preserve();
            loadedGate.TrySetResult();

            Assert.That(await CaptureAsync(legacy), Is.SameAs(loadedFault), "the legacy Add throws the original exception");
            Continued.Seen("G1", "旧い Add が元の例外で決着");
            Assert.That((await Within(instances[0].WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "P ends Failed");
            for (var i = 1; i < instances.Length; i++)
            {
                Continued.Replaced("every child ends", (await Within(instances[i].WhenEnded)).Reason, SceneEndReason.ParentRemoved, instances[i].Identity == "M" ? SceneEndReason.Failed : SceneEndReason.ParentRemoved);
            }

            Assert.That(xPreUnloads, Is.EqualTo(1), "X's PreUnload is called once (revision 13)");
            Assert.That(aPreUnloads, Is.EqualTo(1), "A's PreUnload is called once (revision 13)");
            Assert.That(bUnloads, Is.EqualTo(1), "B's Unity scene is released once");
            Assert.That(new[] { "P", "X", "M", "A", "B" }.Any(Director.ContainsScene), Is.False, "nothing is left");

            await Within(ended);
            Continued.Seen("G2 G4 G7", "子の PreUnload が投げても、根の終わりの時点で、全部の個体の hook の対と実体が片付いている");
            var again = await Within(Scenes.Add("P"));
            Assert.That(again.HasReachedReady, Is.True, "the same name is issued again and reaches Ready");
            Continued.AssertNoOverlap();
            Continued.Seen("G6", "同じ名前の次の世代が、返却の後に Ready");
        });

        [UnityTest]
        public IEnumerator RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes_Continued()
            => Continued.Test(async () =>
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

            var legacy = Director.AddScene("P", null, CancellationToken.None);
            await WaitAsync("P OnLoaded entered", () => loadedEntered);
            var root = Director.GetCurrentInstance("P")!;
            var a = Director.GetCurrentInstance("A")!;
            var b = Director.GetCurrentInstance("B")!;
            Assert.That(a.HasReachedReady && b.HasReachedReady, Is.True, "A and B are Ready before P's OnLoaded");
            await Within(Director.UnloadScene("A"));
            var ended = Continued.Clean(root.WhenEnded, "P", "A", "B").Preserve();
            loadedGate.TrySetResult();

            Assert.That(await CaptureAsync(legacy), Is.SameAs(loadedFault), "the legacy Add throws the original exception");
            Continued.Seen("G1", "旧い Add が元の例外で決着");
            Assert.That((await Within(root.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Failed), "P ends Failed");
            Continued.Replaced("A ends (the held legacy Unload decided Removed first)", (await Within(a.WhenEnded)).Reason, SceneEndReason.Removed, SceneEndReason.ParentRemoved);
            Assert.That((await Within(b.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "B ends");
            Assert.That(childPreUnloads, Is.EqualTo(1), "A's PreUnload is called once and not called again (revision 13)");
            Assert.That(Director.ContainsScene("P") || Director.ContainsScene("A") || Director.ContainsScene("B"), Is.False, "nothing is left");

            await Within(ended);
            Continued.Seen("G2 G4 G7", "子の PreUnload が投げても、根の終わりの時点で、全部の個体の hook の対と実体が片付いている");
            var again = await Within(Scenes.Add("P"));
            Assert.That(again.HasReachedReady, Is.True, "the same name is issued again and reaches Ready");
            Continued.AssertNoOverlap();
            Continued.Seen("G6", "同じ名前の次の世代が、返却の後に Ready");
        });

        [UnityTest]
        public IEnumerator RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var loadedFault = new InvalidOperationException("ss1 root OnLoaded fault before IA child PreUnload fault");
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var childGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["I"] = childGate;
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
            Continued.ExpectLog(true, false, LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of I .*ss1 IA child PreUnload always fails"));

            var legacy = Director.AddScene("P", null, CancellationToken.None);
            await WaitAsync("P OnLoaded entered and I loading", () => loadedEntered && StateIs("I", SceneState.Loading));
            var child = Director.GetCurrentInstance("I")!;
            var ended = Continued.Clean(child.WhenEnded, "I").Preserve();
            loadedGate.TrySetResult();
            childGate.TrySetResult();

            Assert.That(await CaptureAsync(legacy), Is.SameAs(loadedFault), "the legacy Add throws the original exception");
            Continued.Seen("G1", "旧い Add が元の例外で決着");
            Assert.That((await Within(child.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "I ends ParentRemoved");
            Continued.Replaced("I's PreUnload is called once", childPreUnloads, 1, 0);
            Assert.That(childUnloads, Is.EqualTo(1), "I's Unity scene is released once");
            await Within(ended);
            Continued.Premise("I の PreUnload が投げた", childPreUnloads == 1, true, false);
            await WaitAsync("nothing left", () => !Director.ContainsScene("P") && !Director.ContainsScene("I"));
            Continued.AssertClean("最後", "P", "I");
            Continued.Seen("G2 G4", "I と P の hook の対と実体が片付いている");
        });

        [UnityTest]
        public IEnumerator RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce_Substitute()
            => Continued.Test(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var loadedFault = new InvalidOperationException("ss1 root OnLoaded fault before IA child PreUnload fault");
            var loadedGate = new UniTaskCompletionSource();
            var loadedEntered = false;
            var childGate = new UniTaskCompletionSource();
            var childLoadedEntered = false;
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
                    created.LoadedAction = _ =>
                    {
                        childLoadedEntered = true;
                        return childGate.Task;
                    };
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
            LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: OnPreUnLoadedImpl of I .*ss1 IA child PreUnload always fails"));

            var legacy = Director.AddScene("P", null, CancellationToken.None);
            await WaitAsync("P OnLoaded entered and I loading", () => loadedEntered && childLoadedEntered);
            var child = Director.GetCurrentInstance("I")!;
            var ended = Continued.Clean(child.WhenEnded, "I").Preserve();
            loadedGate.TrySetResult();
            childGate.TrySetResult();

            Assert.That(await CaptureAsync(legacy), Is.SameAs(loadedFault), "the legacy Add throws the original exception");
            Continued.Seen("G1", "旧い Add が元の例外で決着");
            Assert.That((await Within(child.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "I ends ParentRemoved");
            Assert.That(childPreUnloads, Is.EqualTo(1), "I's PreUnload is called once");
            Assert.That(childUnloads, Is.EqualTo(1), "I's Unity scene is released once");
            await Within(ended);
            Continued.Premise("I の PreUnload が投げた", childPreUnloads == 1);
            await WaitAsync("nothing left", () => !Director.ContainsScene("P") && !Director.ContainsScene("I"));
            Continued.AssertClean("最後", "P", "I");
            Continued.Seen("G2 G4 G7", "PreUnload が投げても、I と P の hook の対と実体が片付いている");
        });

        private async UniTask<(string Outcome, int PreUnloads, int AfterUnloads, UniTaskStatus Ended, int CleanupLogs)>
            RunUserRemoveOfIncrementalChild_Continued(string parentId, string childId, bool failParent)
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
                var legacy = Director.AddScene(parentId, null, CancellationToken.None);
                await WaitAsync(childId + " Ready while " + parentId + " OnLoaded is held",
                    () => loadedEntered && Scenes.Find(childId)?.HasReachedReady == true);
                var child = Scenes.Find(childId)!;
                var removal = Continued.Clean(Scenes.Remove(child), childId).Preserve();
                await WaitAsync(childId + " PreUnloading", () => StateIs(childId, SceneState.PreUnloading));

                loadedGate.TrySetResult();
                Assert.That(removal.Status, Is.EqualTo(UniTaskStatus.Pending), "親の OnLoaded の終わりの時点で、子の Remove は進行中");
                Continued.Premise(childId + " が PreUnloading の間に、親の OnLoaded が終わる", StateIs(childId, SceneState.PreUnloading));
                preUnloadGate.TrySetResult();
                var legacyResult = await CaptureAsync(legacy);
                if (failParent)
                {
                    Assert.That(legacyResult, Is.SameAs(parentFault), "the legacy Add throws the parent's exception");
                    await WaitAsync(parentId + " reclaimed", () => !Director.ContainsScene(parentId));
                }
                else
                {
                    Assert.That(legacyResult, Is.Null, "the legacy Add succeeds");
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

        [UnityTest]
        public IEnumerator UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(
                ("P", null, LoadType.OnDemand),
                ("I", "P", LoadType.IncrementalAlways),
                ("Q", null, LoadType.OnDemand),
                ("J", "Q", LoadType.IncrementalAlways));

            // 通常の Remove の AfterUnload の例外の記録は、P の失敗の有無で比べる対象なので、件数は下で数える。
            LogAssert.ignoreFailingMessages = true;
            var succeeded = await RunUserRemoveOfIncrementalChild_Continued("Q", "J", failParent: false);
            var failed = await RunUserRemoveOfIncrementalChild_Continued("P", "I", failParent: true);

            Assert.That(failed.Outcome, Is.EqualTo(succeeded.Outcome), "the Remove settles the same way whether or not the parent failed");
            Assert.That(failed.PreUnloads, Is.EqualTo(succeeded.PreUnloads), "PreUnload call count is the same");
            Assert.That(failed.AfterUnloads, Is.EqualTo(succeeded.AfterUnloads), "AfterUnload call count is the same");
            Assert.That(failed.Ended, Is.EqualTo(succeeded.Ended), "the child's end is the same");
            // 回収と通常の撤去は同じ「Cleanup failure」の記録を使う。子の AfterUnload の例外の記録が、P の失敗の有無で同じ 1 回
            // （回収の規則に切り替わって記録が増える・消える誤りを拒む）。
            Assert.That(succeeded.CleanupLogs, Is.EqualTo(1), "the AfterUnload exception is logged once by the normal Remove");
            Assert.That(failed.CleanupLogs, Is.EqualTo(succeeded.CleanupLogs), "the user's Remove is not taken over by the failed-load recovery rule");
            Assert.That(succeeded.Outcome, Is.EqualTo("succeeded"), "SS-2 AC5: the normal Remove logs the AfterUnload exception and returns normally");
            Assert.That(succeeded.PreUnloads, Is.EqualTo(1), "PreUnload は 1 回");
            Assert.That(succeeded.AfterUnloads, Is.EqualTo(1), "AfterUnload は 1 回");
            Continued.AssertClean("失敗した親と、2 つの子", "P", "I", "J");
            Continued.Seen("G2 G4 G7", "AfterUnload が投げても、子の Remove の決着の時点で片付いている。親の失敗の有無で同じ");
        });
    }
}
