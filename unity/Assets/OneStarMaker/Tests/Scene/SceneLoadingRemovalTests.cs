#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// Ready の前の個体の撤去。始まった段が戻るのを待ってから外れ、Add は NotReady(Removed)、Remove は成功で、どちらも 1 回だけ決着し、
    /// 途中で Stable・Ready を通らない。待ちはゲートとフレームの上限で行う。
    /// </summary>
    [TestFixture]
    public sealed class SceneLoadingRemovalTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        /// <summary>親と必須の子を読み、ロード中に外し、同じ名前を出し直し、閉じる。出し直した個体は、前の個体が終わってから始まる。</summary>
        [UnityTest]
        public IEnumerator RemoveWhileLoading_ThenAddAgain_ThenClose() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Parent", null, LoadType.OnDemand), ("Child", "Parent", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Parent"] = gate;

            var first = Scenes.Add("Parent");
            await WaitAsync("the parent loads", () => StateIs("Parent", SceneState.Loading));
            var removal = Scenes.Remove(first.Instance!);
            var second = Scenes.Add("Parent");
            Assert.That(second.Instance, Is.Not.SameAs(first.Instance), "a new instance for the new request");
            await HoldAsync("the started load is waited for", () => !removal.IsSettled
                && first.Instance!.IsClosing && second.Status == SceneRequestStatus.Pending
                && Director.UnitySceneLoadCallCounts["Parent"] == 1);

            Director.SceneLoadGates.Remove("Parent");
            gate.TrySetResult();
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That((await NotReadyAsync(first)).End.Reason, Is.EqualTo(SceneEndReason.Removed));
            var again = await Within(second);
            Assert.That(again.IsAvailable, Is.True);
            Assert.That(StateIs("Child", SceneState.Stable), Is.True, "the required child came with it");
            Assert.That(CountEvents("Ready:Parent"), Is.EqualTo(1), "only the second instance became ready");
            Assert.That(CountEvents("Ready:Child"), Is.EqualTo(1));
            Assert.That(UnloadCount("Parent"), Is.EqualTo(1), "the first instance returned what it loaded");

            var parentScene = Factory.GetCreated("Parent");
            var disposed = 0;
            parentScene.DisposeAction = () => disposed++;
            Director.Dispose();
            Assert.That(disposed, Is.EqualTo(1));
            Assert.That(again.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That((await again.WhenEnded).Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
            Assert.That(Director.OpenStageCount + Director.OpenRequestCount + Director.OpenRemovalCount, Is.Zero);
        });

        /// <summary>
        /// AddChild で出したセルを、PreLoad の途中・実体のロードの途中・OnLoaded の途中で外す。止めた段を戻すまで Remove は決着しない。
        /// 要求の行と、実行した撤去の AfterUnloading の行は、その個体の連番で 1 行ずつである。
        /// </summary>
        [UnityTest]
        public IEnumerator CellRemovedBeforeReady_SettlesOnceAfterTheStartedStage(
            [Values("PreLoad", "SceneLoad", "OnLoaded")] string stage) => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("World", null, LoadType.OnDemand), ("Cell", "World", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            var entered = new UniTaskCompletionSource();
            Func<UniTask> hold = () =>
            {
                entered.TrySetResult();
                return gate.Task;
            };
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity != "Cell")
                {
                    return;
                }

                if (stage == "PreLoad")
                {
                    scene.PreLoadAction = _ => hold();
                }
                else if (stage == "OnLoaded")
                {
                    scene.LoadedAction = _ => hold();
                }
            };
            if (stage == "SceneLoad")
            {
                Director.SceneLoadGates["Cell"] = gate;
            }

            var level = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            var world = await Within(Scenes.Add("World"));
            AppTelemetry.AddSink(sink);
            AppTelemetry.Level = TelemetryLevel.Verbose;
            try
            {
                var add = Scenes.AddChild(world, "Cell");
                var cell = (SceneInstance)add.Instance!;
                if (stage == "SceneLoad")
                {
                    await WaitAsync("the scene load started", () => StateIs("Cell", SceneState.Loading));
                }
                else
                {
                    await Within(entered.Task);
                }

                var settledAdds = 0;
                var settledRemovals = 0;
                SceneAddOutcome outcome = default;
                async UniTaskVoid CountAdd()
                {
                    outcome = await add.Outcome;
                    settledAdds++;
                }

                CountAdd().Forget();
                var removal = Scenes.Remove(cell);
                async UniTaskVoid CountRemoval()
                {
                    await removal;
                    settledRemovals++;
                }

                CountRemoval().Forget();
                await HoldAsync("the started stage is waited for", () => settledRemovals == 0 && !cell.IsEnded && cell.IsClosing);

                gate.TrySetResult();
                await Within(removal);
                await WaitAsync("both settle", () => settledAdds > 0 && settledRemovals > 0);
                await HoldAsync("once each", () => settledAdds == 1 && settledRemovals == 1);
                Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady));
                Assert.That(outcome.End!.Value.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(CountEvents("Ready:Cell") + CountEvents("Stable:Cell") + CountEvents("Added:Cell"), Is.Zero);
                Assert.That(cell.HasReachedReady, Is.False);
                Assert.That(world.IsAvailable, Is.True, "the parent stays");
                Assert.That(UnloadCount("Cell"), Is.EqualTo(stage == "PreLoad" ? 0 : 1), "what was loaded is returned once");

                TelemetryRecord[] Rows(TelemetryStartType name) => sink.Records
                    .Where(row => row.Name == name && row.Payload.TargetIdentity == "Cell").ToArray();
                await WaitAsync("the removal rows", () => Rows(TelemetryStartType.SceneUnload).Length > 0);
                var requests = Rows(TelemetryStartType.SceneRequest);
                Assert.That(requests.Select(row => row.Payload.Stage), Is.EqualTo(new[] { "NotReady.Removed" }));
                Assert.That(requests[0].Payload.InstanceSequence, Is.EqualTo(cell.Sequence));
                var exits = Rows(TelemetryStartType.ScenePhase).Where(row => row.Payload.Stage == "AfterUnloading").ToArray();
                Assert.That(exits.Select(row => row.Payload.InstanceSequence),
                    Is.EqualTo(new[] { cell.Sequence }), "one closing phase row, also when the load was canceled");
                Assert.That(Rows(TelemetryStartType.SceneUnload).Select(row => row.Payload.Stage),
                    Is.EqualTo(new[] { stage == "PreLoad" ? "CancelRequested" : "Completed" }));
            }
            finally
            {
                gate.TrySetResult();
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });

        /// <summary>
        /// 3 段の木を根から外す。片付けの hook は葉 → 中間 → 根の順に始まり、上の段は下の個体が終わるまで始まらない。
        /// 葉の OnAfterUnLoaded の中では、祖先が PreLoad で作った物と、祖先が Scene 所有で借りた asset がまだ使える。
        /// </summary>
        [UnityTest]
        public IEnumerator ThreeLevelRemoval_RunsFromTheLeaf([Values(false, true)] bool holdLeaf) => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Root", null, LoadType.OnDemand), ("Mid", "Root", LoadType.OnDemand), ("Leaf", "Mid", LoadType.OnDemand));
            var order = new List<string>();
            var gate = new UniTaskCompletionSource();
            var preLoadResource = new Dictionary<string, bool>(StringComparer.Ordinal);
            var seenByLeaf = false;
            var borrowedSeenByLeaf = new List<string>();
            int Owned(string id) => AssetManagement.GetOwnedAssets(AssetOwner.Scene(id)).Count;
            void SeeBorrowed() => borrowedSeenByLeaf.Add("Mid:" + Owned("Mid") + " Root:" + Owned("Root"));
            Factory.OnCreated = scene =>
            {
                var id = scene.SceneResource.Identity;
                scene.PreLoadAction = async ct =>
                {
                    preLoadResource[id] = true;
                    if (id != "Leaf")
                    {
                        await scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress("Assets/Test/" + id + "Own.asset"), ct);
                    }
                };
                scene.PreUnLoadAction = () =>
                {
                    order.Add("PreUnLoaded:" + id);
                    return UniTask.CompletedTask;
                };
                scene.AfterUnLoadAction = async () =>
                {
                    order.Add("AfterUnLoaded:" + id);
                    if (id == "Leaf")
                    {
                        seenByLeaf = preLoadResource["Mid"] && preLoadResource["Root"];
                        SeeBorrowed();
                        if (holdLeaf)
                        {
                            await gate.Task;
                            seenByLeaf &= preLoadResource["Mid"] && preLoadResource["Root"];
                            SeeBorrowed();
                        }
                    }

                    preLoadResource[id] = false;
                };
            };
            var root = await Within(Scenes.Add("Root"));
            await Within(Scenes.Add("Leaf"));
            Assert.That(Owned("Mid"), Is.EqualTo(1), "the middle scene borrows one asset");
            Assert.That(Owned("Root"), Is.EqualTo(1), "the root borrows one asset");
            var unload = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = id =>
            {
                order.Add("Unload:" + id);
                return unload(id);
            };

            var removal = Scenes.Remove(root);
            if (holdLeaf)
            {
                await WaitAsync("the leaf's last hook", () => order.Contains("AfterUnLoaded:Leaf"));
                await HoldAsync("the ancestors wait", () => !order.Contains("AfterUnLoaded:Mid") && !order.Contains("PreUnLoaded:Root"));
                gate.TrySetResult();
            }

            await Within(removal);
            Assert.That(seenByLeaf, Is.True, "what the ancestors made in PreLoad is alive during the leaf's last hook");
            Assert.That(borrowedSeenByLeaf, Is.EqualTo(Enumerable.Repeat("Mid:1 Root:1", holdLeaf ? 2 : 1)),
                "the ancestors still own what they borrowed during the leaf's last hook");
            Assert.That(Owned("Mid") + Owned("Root"), Is.Zero, "everything is returned at the end");
            Assert.That(order.Where(entry => entry.StartsWith("AfterUnLoaded", StringComparison.Ordinal)),
                Is.EqualTo(new[] { "AfterUnLoaded:Leaf", "AfterUnLoaded:Mid", "AfterUnLoaded:Root" }), string.Join(" ", order));
            Assert.That(order.IndexOf("Unload:Leaf"), Is.GreaterThan(order.IndexOf("PreUnLoaded:Mid")),
                "no physical unload before every PreUnLoaded below the target: " + string.Join(" ", order));
            Assert.That(order.IndexOf("PreUnLoaded:Root"), Is.GreaterThan(order.IndexOf("AfterUnLoaded:Mid")),
                "the target starts after what is below it ended: " + string.Join(" ", order));
        });

        /// <summary>中間の OnPreUnLoaded を止めている間、葉の Unity の Scene の unload は始まらない。</summary>
        [UnityTest]
        public IEnumerator HeldMiddlePreUnload_BlocksEveryPhysicalUnload() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Root", null, LoadType.OnDemand), ("Mid", "Root", LoadType.OnDemand), ("Leaf", "Mid", LoadType.OnDemand));
            var root = await Within(Scenes.Add("Root"));
            await Within(Scenes.Add("Leaf"));
            var gate = new UniTaskCompletionSource();
            Factory.GetCreated("Mid").PreUnLoadAction = () => gate.Task;

            var removal = Scenes.Remove(root);
            await WaitAsync("the middle hook started", () => Factory.GetCreated("Mid").PreUnLoadCalled);
            await HoldAsync("nothing is unloaded", () => UnloadCount("Leaf") + UnloadCount("Mid") + UnloadCount("Root") == 0
                && Factory.GetCreated("Leaf").PreUnLoadCalled && !Factory.GetCreated("Root").PreUnLoadCalled);
            gate.TrySetResult();
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(new[] { UnloadCount("Leaf"), UnloadCount("Mid"), UnloadCount("Root") }, Is.All.EqualTo(1));
        });
    }
}
