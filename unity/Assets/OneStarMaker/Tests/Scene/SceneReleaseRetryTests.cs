#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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
    /// 解放に失敗した Scene のやり直し（<see cref="IScenes.RetryRelease"/>）が、生きている物を壊さず、同じ物を 2 回片付けず、
    /// 途中で Director が閉じても固まらないかを見る。本物の Director と、偽の Unity の I/O。
    /// </summary>
    public sealed class SceneReleaseRetryTests : SceneOperationTestBase
    {
        private readonly Dictionary<string, string> _unloadFaults = new(StringComparer.Ordinal);
        private readonly List<string> _steps = new();
        private ScriptedReleaseAssets _assets = null!;

        private IScenes Scenes => Director;

        [SetUp]
        public void SetUpAssets()
        {
            _assets = new ScriptedReleaseAssets(AssetManagement, id => _steps.Add("return:" + id));
            DirectorAssets = _assets;
        }

        [TearDown]
        public void RestoreLog() => LogAssert.ignoreFailingMessages = false;

        // ─── AC5: 生きている物を壊さない ───

        [UnityTest]
        public IEnumerator Retry_HoldsTheNameUntilEverythingIsReleased() => UniTask.ToCoroutine(async () =>
        {
            Build(("A", null, LoadType.OnDemand));
            var a = await Within(Scenes.Add("A"));
            var scene = Factory.GetCreated("A");
            var refusedInside = new List<bool>();
            _assets.OnRelease = _ => refusedInside.Add(IsRefused("A"));
            scene.DisposeAction = () =>
            {
                _steps.Add("dispose:A");
                refusedInside.Add(IsRefused("A"));
            };
            await FailRemove(a, "A");
            _steps.Clear();

            _unloadFaults.Clear();
            var gate = UnloadGates["A"] = new UniTaskCompletionSource();
            var unloads = UnloadCount("A");
            var retry = Scenes.RetryRelease(a).Preserve();
            Assert.That(UnloadCount("A"), Is.EqualTo(unloads), "やり直しは次の frame から始まる");
            await WaitAsync("やり直しの unload が始まる", () => UnloadCount("A") == unloads + 1);
            await HoldAsync("unload の間", () => IsRefused("A") && retry.Status == UniTaskStatus.Pending && _steps.Count == 1);
            gate.TrySetResult();

            var released = await Within(retry);
            var seen = (Director.ContainsScene("A"), Director.GetContentLoadRecord("A") != null,
                Director.CaptureDebugSnapshot().Scenes.Any(s => s.Id == "A"));
            Assert.That(released, Is.True);
            Assert.That(seen, Is.EqualTo((false, false, false)), "空いた直後の診断に、旧い個体が無い");
            Assert.That(_steps, Is.EqualTo(new[] { "unload:A", "return:A", "dispose:A" }));
            Assert.That(refusedInside, Is.EqualTo(new[] { true, true }), "返却と破棄の中でも、名前は空いていない");
            Assert.That(scene.AfterUnLoadCalled, Is.False, "OnAfterUnLoaded は呼ばない");
            Assert.That((await Within(a.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "終わった個体の結果は変わらない");
            Assert.That(await CaptureAsync(Scenes.Remove(a).AsUniTask()), Is.InstanceOf<SceneReleaseFailedException>(), "旧い撤去の結果も変わらない");

            var next = await Within(Scenes.Add("A"));
            Assert.That(next, Is.Not.SameAs(a));
            Assert.That(await Within(Scenes.RetryRelease(a)), Is.True, "片付いた個体は、もう対象が無い");
            Assert.That(Scenes.Find("A"), Is.SameAs(next), "次の世代に触れない");
            Assert.That(_steps.Count(s => s == "return:A"), Is.EqualTo(1));
        });

        [UnityTest]
        public IEnumerator Retry_OfAnOldChild_DoesNotTouchTheNextGenerationOfItsParent() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await Within(Scenes.Add("P"));
            var c = await Within(Scenes.AddChild(p, "C"));
            await FailRemove(p, "C");
            var nextP = await Within(Scenes.Add("P"));
            var nextScene = Factory.GetCreated("P");
            var disposed = false;
            nextScene.DisposeAction = () => disposed = true;
            _steps.Clear();
            _unloadFaults.Clear();

            Assert.That(await Within(Scenes.RetryRelease(p)), Is.True, "終わった親を渡すと、その子孫をやり直す");
            Assert.That(_steps, Is.EqualTo(new[] { "unload:C", "return:C" }), "親の次の世代の物には触れない");
            Assert.That(disposed, Is.False);
            Assert.That(Scenes.Find("P"), Is.SameAs(nextP));
            Assert.That(nextP.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Pending));
            var nextC = await Within(Scenes.AddChild(nextP, "C"));
            Assert.That(nextC, Is.Not.SameAs(c));
            Assert.That((await Within(Scenes.Remove(nextP))).Reason, Is.EqualTo(SceneEndReason.Removed));
        });

        [UnityTest]
        public IEnumerator LivingParent_EndsNormallyAfterTheRetry() => UniTask.ToCoroutine(async () =>
        {
            Build(("G", null, LoadType.OnDemand), ("P", "G", LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var g = await Within(Scenes.Add("G"));
            var p = await Within(Scenes.AddChild(g, "P"));
            var c = await Within(Scenes.AddChild(p, "C"));
            await FailRemove(c, "C");
            _unloadFaults.Clear();

            Assert.That(await Within(Scenes.RetryRelease(g)), Is.True, "生きている祖先を渡しても、残っている子孫をやり直す");
            Assert.That((await Within(Scenes.Remove(p))).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That((await Within(Scenes.Remove(g))).Reason, Is.EqualTo(SceneEndReason.Removed));
        });

        [UnityTest]
        public IEnumerator QuarantineTime_IsNotRecordedAsAStage() => UniTask.ToCoroutine(async () =>
        {
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                Build(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));
                var b = await Within(Scenes.Add("B"));
                await Within(Scenes.Remove(b));
                Assert.That(LastStageRows(sink), Is.EqualTo(1), "前提: 普通の撤去は、最後の段の行を書く");

                var a = await Within(Scenes.Add("A"));
                _assets.Faults["A"] = "injected return fault";
                Assert.That(await CaptureAsync(Scenes.Remove(a).AsUniTask()), Is.InstanceOf<SceneReleaseFailedException>());
                var rows = LastStageRows(sink);
                _assets.Faults.Clear();
                Assert.That(await Within(Scenes.RetryRelease(a)), Is.True);
                Assert.That(LastStageRows(sink), Is.EqualTo(rows), "隔離の間の時間を、段の所要として書かない");
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });

        // ─── AC6: 同じ物を 2 回片付けない ───

        [UnityTest]
        public IEnumerator Retry_ResumesFromTheStageThatFailedLast() => UniTask.ToCoroutine(async () =>
        {
            Build(("A", null, LoadType.OnDemand));
            var a = await Within(Scenes.Add("A"));
            await FailRemove(a, "A");
            _steps.Clear();

            Assert.That(await Within(Scenes.RetryRelease(a)), Is.False, "まだ unload できない");
            Assert.That(_steps, Is.EqualTo(new[] { "unload:A" }));
            _unloadFaults.Clear();
            _assets.Faults["A"] = "injected return fault";
            Assert.That(await Within(Scenes.RetryRelease(a)), Is.False, "返却で失敗する");
            Assert.That(_steps, Is.EqualTo(new[] { "unload:A", "unload:A", "return:A" }));
            Assert.That(IsRefused("A"), Is.True);
            var refusal = (SceneRequestRejectedException)(await CaptureAsync(Scenes.Add("A").AsUniTask()))!;
            Assert.That(refusal.Outcome.CleanupFailure?.Message, Is.EqualTo("injected return fault"), "最後の失敗を見せる");

            _assets.Faults.Clear();
            Assert.That(await Within(Scenes.RetryRelease(a)), Is.True);
            Assert.That(_steps, Is.EqualTo(new[] { "unload:A", "unload:A", "return:A", "return:A" }), "済んだ unload を繰り返さない");
        });

        [UnityTest]
        public IEnumerator ConcurrentRetries_ShareOneRun() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var p = await Within(Scenes.Add("P"));
            var c = await Within(Scenes.AddChild(p, "C"));
            _unloadFaults["P"] = "injected unload fault: P";
            await FailRemove(p, "C");
            _unloadFaults.Clear();
            _steps.Clear();
            var gate = UnloadGates["C"] = new UniTaskCompletionSource();

            using var cancel = new CancellationTokenSource();
            var canceled = Scenes.RetryRelease(c, cancel.Token).Preserve();
            var parent = Scenes.RetryRelease(p).Preserve();
            await WaitAsync("C の unload が始まる", () => _steps.Contains("unload:C"));
            var child = Scenes.RetryRelease(c).Preserve();
            cancel.Cancel();
            await WaitAsync("片方の待ちだけが抜ける", () => canceled.Status == UniTaskStatus.Canceled);
            Assert.That(parent.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(child.Status, Is.EqualTo(UniTaskStatus.Pending));
            gate.TrySetResult();

            Assert.That(await Within(child), Is.True);
            Assert.That(await Within(parent), Is.True);
            foreach (var step in new[] { "unload:C", "return:C", "unload:P", "return:P" })
            {
                Assert.That(_steps.Count(s => s == step), Is.EqualTo(1), step + " は 1 回だけ");
            }
        });

        [UnityTest]
        public IEnumerator FailuresInOneSubtree_AreAllTried() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            var p = await Within(Scenes.Add("P"));
            await Within(Scenes.AddChild(p, "C"));
            await Within(Scenes.AddChild(p, "D"));
            _unloadFaults["P"] = "injected unload fault: P";
            _unloadFaults["D"] = "injected unload fault: D";
            await FailRemove(p, "C");
            _unloadFaults.Remove("D");
            _unloadFaults.Remove("P");
            _steps.Clear();

            Assert.That(await Within(Scenes.RetryRelease(p)), Is.False, "C がまだ残っている");
            Assert.That(_steps[_steps.Count - 1], Is.EqualTo("return:P"), "親は子の後");
            Assert.That(IsRefused("C"), Is.True);
            Assert.That(IsRefused("P"), Is.False, "途中の失敗で止めず、残りを片付ける");
            Assert.That(IsRefused("D"), Is.False);
        });

        [UnityTest]
        public IEnumerator Retry_WaitsForTheChildrenOfTheFailedScene() => UniTask.ToCoroutine(async () =>
        {
            Build(("G", null, LoadType.OnDemand), ("P", "G", LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var (p, childGate, removal) = await FailParentWhileChildIsLeaving();
            _unloadFaults.Clear();
            var unloads = UnloadCount("P");

            var retry = Scenes.RetryRelease(p).Preserve();
            await HoldAsync("子が終わるまで始めない", () => UnloadCount("P") == unloads && retry.Status == UniTaskStatus.Pending);
            childGate.TrySetResult();
            Assert.That(await Within(retry), Is.True);
            Assert.That(UnloadCount("P"), Is.EqualTo(unloads + 1));
            Assert.That(await CaptureAsync(removal), Is.InstanceOf<SceneReleaseFailedException>());
        });

        // ─── AC8: 途中で Director が閉じる ───

        [UnityTest]
        public IEnumerator ClosingDuringTheUnload_SettlesTheWaiters_AndStartsNothingLater() => UniTask.ToCoroutine(async () =>
        {
            Build(("A", null, LoadType.OnDemand));
            var a = await Within(Scenes.Add("A"));
            var disposals = CountDisposals("A");
            await FailRemove(a, "A");
            _unloadFaults.Clear();
            var gate = UnloadGates["A"] = new UniTaskCompletionSource();
            _steps.Clear();
            var retry = Scenes.RetryRelease(a).Preserve();
            await WaitAsync("unload が始まる", () => _steps.Count == 1);

            Director.Dispose();
            Assert.That(retry.Status, Is.EqualTo(UniTaskStatus.Succeeded), "待ち手は Dispose が戻る前に決着する");
            Assert.That(await retry, Is.False);
            Assert.That(disposals(), Is.EqualTo(1));
            gate.TrySetResult();
            await HoldAsync("後から戻っても、新しい段を始めない", () => _steps.Count == 1 && disposals() == 1);
            Assert.That(await Within(Scenes.RetryRelease(a)), Is.False, "閉じた後は偽");
        });

        [UnityTest]
        public IEnumerator UnloadFinishingInsideTheClosedNotice_StartsNothing() => UniTask.ToCoroutine(async () =>
        {
            Build(("A", null, LoadType.OnDemand));
            var a = await Within(Scenes.Add("A"));
            var disposals = CountDisposals("A");
            await FailRemove(a, "A");
            _unloadFaults.Clear();
            var gate = UnloadGates["A"] = new UniTaskCompletionSource();
            _steps.Clear();
            var retry = Scenes.RetryRelease(a).Preserve();
            await WaitAsync("unload が始まる", () => _steps.Count == 1);
            UniTask<bool>? asked = null;
            using var notice = Scenes.Closed.Register(() =>
            {
                gate.TrySetResult();
                asked = Scenes.RetryRelease(a).Preserve();
            });

            Director.Dispose();
            Assert.That(_steps, Is.EqualTo(new[] { "unload:A" }), "閉鎖の通知の中で unload が戻っても、返却へ進まない");
            Assert.That(retry.Status, Is.EqualTo(UniTaskStatus.Succeeded), "待ち手は Dispose が戻る前に決着する");
            Assert.That(await retry, Is.False);
            Assert.That(await asked!.Value, Is.False, "通知の中から頼んでも偽");
            await HoldAsync("後からも始めない", () => _steps.Count == 1 && disposals() == 1);
        });

        [UnityTest]
        public IEnumerator ClosingWhileWaitingForTheChildren_SettlesTheWaiters() => UniTask.ToCoroutine(async () =>
        {
            Build(("G", null, LoadType.OnDemand), ("P", "G", LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var disposals = CountDisposals("P");
            var (p, childGate, removal) = await FailParentWhileChildIsLeaving();
            _unloadFaults.Clear();
            var unloads = UnloadCount("P");
            var retry = Scenes.RetryRelease(p).Preserve();
            await HoldAsync("子を待っている", () => retry.Status == UniTaskStatus.Pending);

            Director.Dispose();
            Assert.That(retry.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(await retry, Is.False);
            childGate.TrySetResult();
            await HoldAsync("後から始めない", () => UnloadCount("P") == unloads);
            Assert.That(disposals(), Is.EqualTo(1));
            await CaptureAsync(removal);
        });

        [UnityTest]
        public IEnumerator ClosingInsideTheReturn_DisposesTheSceneOnce() => UniTask.ToCoroutine(async () =>
        {
            Build(("A", null, LoadType.OnDemand));
            var a = await Within(Scenes.Add("A"));
            var disposals = CountDisposals("A");
            await FailRemove(a, "A");
            _unloadFaults.Clear();
            _assets.OnRelease = _ => Director.Dispose();

            Assert.That(await Within(Scenes.RetryRelease(a)), Is.False);
            await HoldAsync("破棄は 1 回", () => disposals() == 1);
        });

        [UnityTest]
        public IEnumerator ClosingInsideTheDisposal_DisposesTheSceneOnce() => UniTask.ToCoroutine(async () =>
        {
            Build(("A", null, LoadType.OnDemand));
            var a = await Within(Scenes.Add("A"));
            var disposals = 0;
            Factory.GetCreated("A").DisposeAction = () =>
            {
                disposals++;
                Director.Dispose();
            };
            await FailRemove(a, "A");
            _unloadFaults.Clear();

            Assert.That(await Within(Scenes.RetryRelease(a)), Is.False);
            await HoldAsync("破棄は 1 回", () => disposals == 1);
        });

        [Test]
        public void WrongArguments_ThrowAtTheCall()
        {
            Build(("A", null, LoadType.OnDemand));
            Assert.Throws<ArgumentNullException>(() => Scenes.RetryRelease(null!));
        }

        // ─── 組み立て ───

        private void Build(params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            // 解放の失敗の log は、この class の問いではない（回数は StreamingReleaseRetryTests が見る）。SetUp で立てても test の本体には効かない。
            LogAssert.ignoreFailingMessages = true;
            BuildTree(nodes);
            _unloadFaults.Clear();
            _steps.Clear();
            var counting = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = id =>
            {
                _steps.Add("unload:" + id);
                var task = counting(id);
                return _unloadFaults.TryGetValue(id, out var fault) ? UniTask.FromException(new InvalidOperationException(fault)) : task;
            };
        }

        /// <summary>faulty の unload を失敗させて、scene の部分木を外す。</summary>
        private async UniTask FailRemove(ISceneInstance scene, string faulty)
        {
            _unloadFaults[faulty] = "injected unload fault: " + faulty;
            var failure = await CaptureAsync(Scenes.Remove(scene).AsUniTask());
            Assert.That(failure, Is.InstanceOf<SceneReleaseFailedException>(), "前提: 解放が失敗する: " + failure);
            Assert.That(IsRefused(faulty), Is.True, "前提: 名前は隔離されている");
        }

        /// <summary>
        /// P の unload は失敗したが、子 C がまだ OnAfterUnLoaded に居るので、P が終わっていない状態にする。
        /// 外す個体そのものは子の終わりを待ってから unload するので、その上の G を外す。
        /// </summary>
        private async UniTask<(ISceneInstance P, UniTaskCompletionSource ChildGate, UniTask Removal)> FailParentWhileChildIsLeaving()
        {
            var g = await Within(Scenes.Add("G"));
            var p = await Within(Scenes.AddChild(g, "P"));
            var c = await Within(Scenes.AddChild(p, "C"));
            var gate = new UniTaskCompletionSource();
            Factory.GetCreated("C").AfterUnLoadAction = () => gate.Task;
            _unloadFaults["P"] = "injected unload fault: P";
            var removal = Scenes.Remove(g).AsUniTask().AsUniTask().Preserve();
            await WaitAsync("前提: P の unload が失敗する", () => UnloadCount("P") == 1 && Factory.GetCreated("C").AfterUnLoadCalled);
            await HoldAsync("前提: P も C も終わっていない",
                () => p.WhenEnded.Status == UniTaskStatus.Pending && c.WhenEnded.Status == UniTaskStatus.Pending);
            return (p, gate, removal);
        }

        private bool IsRefused(string id)
        {
            using var withdraw = new CancellationTokenSource();
            var request = Scenes.Add(id, withdraw.Token);
            if (request.Status == SceneRequestStatus.Rejected && request.Rejection == SceneRejectReason.ReleaseFailed) return true;
            withdraw.Cancel();
            return false;
        }

        private Func<int> CountDisposals(string id)
        {
            var count = 0;
            if (Factory.WasCreated(id)) Factory.GetCreated(id).DisposeAction = () => count++;
            else Factory.OnCreated = created => { if (created.SceneResource.Identity == id) created.DisposeAction = () => count++; };
            return () => count;
        }

        private static int LastStageRows(FakeTelemetrySink sink)
            => sink.Records.Count(r => r.Name == TelemetryStartType.ScenePhase && r.Payload.Stage == "AfterUnloading");

        /// <summary>ReleaseScene の失敗と、その中での割り込みを差し込む包み。他は中身へ渡す。</summary>
        private sealed class ScriptedReleaseAssets : IAssetManagement
        {
            private readonly IAssetManagement _inner;
            private readonly Action<string> _record;

            public ScriptedReleaseAssets(IAssetManagement inner, Action<string> record) => (_inner, _record) = (inner, record);

            public Dictionary<string, string> Faults { get; } = new(StringComparer.Ordinal);

            public Action<string>? OnRelease { get; set; }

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
                _record(sceneIdentity);
                OnRelease?.Invoke(sceneIdentity);
                if (Faults.TryGetValue(sceneIdentity, out var fault)) throw new InvalidOperationException(fault);
                _inner.ReleaseScene(sceneIdentity);
            }

            public void ReleaseAll() => _inner.ReleaseAll();
        }
    }
}
