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
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>
    /// 飛行の集計が読む行（SceneRequest・ScenePhase/AfterUnloading・SceneLoadPeriod）が、両方の側で出る事を見る（W1 の対照）。
    /// Δ で値が変わる言明は、側ごとの期待値を <see cref="Side"/> に書く。期待値は K2b の Δ1（締切の後の Remove は Ready に達しない）と
    /// Δ5（親の撤去の下の子は今の段の後で外れる）から書いた物で、観測に合わせた物ではない。
    /// </summary>
    public sealed class KernelWiringTelemetryTests : SceneDirectorTestBase
    {
        private const string One = "TestScene";
        private const string Child = "ChildScene";
        private FakeTelemetrySink _sink = null!;
        private TelemetryLevel _level;

        private static string Side(string current, string candidate) => KernelWiringSwitch.UseKernel() ? candidate : current;

        private void Begin()
        {
            _sink = new FakeTelemetrySink();
            _level = AppTelemetry.Level;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(_sink);
        }

        private void End()
        {
            Factory.OnCreated = null;
            AppTelemetry.RemoveSink(_sink);
            AppTelemetry.Level = _level;
        }

        private string[] Requests(string identity) => _sink.Records
            .Where(r => r.Name == TelemetryStartType.SceneRequest && r.Payload.TargetIdentity == identity).Select(r => r.Payload.Stage!).ToArray();

        private string[] Periods(string identity) => _sink.Records
            .Where(r => r.Name == TelemetryStartType.SceneLoadPeriod && r.Payload.TargetIdentity == identity).Select(r => r.Payload.Stage!).ToArray();

        private int Closed(long sequence) => _sink.Records.Count(r => r.Name == TelemetryStartType.ScenePhase &&
            r.Payload.Stage == "AfterUnloading" && r.Payload.InstanceSequence == sequence);

        private static async UniTask Settle(UniTask task, string what)
        {
            int index = await UniTask.WhenAny(task, UniTask.DelayFrame(240, PlayerLoopTiming.Update));
            Assert.That(index, Is.EqualTo(0), what + " が終わらない");
        }

        [UnityTest]
        public IEnumerator ReadyAndJoin_WriteOneRowPerRequest() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            try
            {
                var director = SetupSingleScene();
                var gate = new UniTaskCompletionSource();
                director.SceneLoadGates[One] = gate;
                var first = director.Add(One);
                var joined = director.Add(One);
                Assert.That(joined.Instance, Is.SameAs(first.Instance));
                gate.TrySetResult();
                await Settle(UniTask.WhenAll(first.Outcome.AsUniTask(), joined.Outcome.AsUniTask()), "Add");
                Assert.That(Requests(One), Is.EqualTo(new[] { "Ready", "Ready" }));
                Assert.That(_sink.Records.Where(r => r.Name == TelemetryStartType.SceneRequest).Select(r => r.Payload.InstanceSequence),
                    Is.All.EqualTo(first.Instance!.Sequence));
                Assert.That(Periods(One), Is.EqualTo(new[] { "Stable" }));
                await Settle(director.Remove(One).AsUniTask(), "Remove");
                Assert.That(Closed(first.Instance.Sequence), Is.EqualTo(1));
                Assert.That(Periods(One), Is.EqualTo(new[] { "Stable" }));
            }
            finally { End(); }
        });

        [UnityTest]
        public IEnumerator RemoveDuringPreLoad_WritesRemoved() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var release = new UniTaskCompletionSource();
            try
            {
                var director = SetupSingleScene();
                var entered = new UniTaskCompletionSource();
                Factory.OnCreated = scene => scene.PreLoadAction = async _ => { entered.TrySetResult(); await release.Task; };
                var request = director.Add(One);
                await entered.Task;
                long sequence = request.Instance!.Sequence;
                var removal = director.Remove(request.Instance);
                release.TrySetResult();
                await Settle(removal.AsUniTask(), "Remove");
                await Settle(request.Outcome.AsUniTask(), "Add");
                Assert.That(Requests(One), Is.EqualTo(new[] { "NotReady.Removed" }));
                Assert.That(Periods(One), Is.EqualTo(new[] { "RemovedStopped" }));
                Assert.That(Closed(sequence), Is.EqualTo(1));
            }
            finally { release.TrySetResult(); End(); }
        });

        [UnityTest]
        public IEnumerator RemoveDuringLoad_FollowsTheSide() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var gate = new UniTaskCompletionSource();
            try
            {
                var director = SetupSingleScene();
                director.SceneLoadGates[One] = gate;
                var request = director.Add(One);
                await Settle(UniTask.WaitUntil(() => director.GetSceneState(One) == SceneState.Loading), "Loading");
                long sequence = request.Instance!.Sequence;
                var removal = director.Remove(request.Instance);
                gate.TrySetResult();
                await Settle(removal.AsUniTask(), "Remove");
                await Settle(request.Outcome.AsUniTask(), "Add");
                Assert.That(Requests(One), Is.EqualTo(new[] { Side("Ready", "NotReady.Removed") }), "Δ1");
                Assert.That(Periods(One), Is.EqualTo(new[] { Side("RemovedStable", "RemovedStopped") }), "Δ1");
                Assert.That(Closed(sequence), Is.EqualTo(1));
            }
            finally { gate.TrySetResult(); End(); }
        });

        [UnityTest]
        public IEnumerator RequestUnderClosingParent_IsRejectedWithARow() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var unload = new UniTaskCompletionSource();
            try
            {
                var director = SetupParentChild("Parent", Child, LoadType.OnDemand);
                var parent = await director.Add("Parent");
                var entered = new UniTaskCompletionSource();
                director.UnitySceneUnloadAction = async _ => { entered.TrySetResult(); await unload.Task; };
                var removal = director.Remove(parent);
                await Settle(entered.Task, "unload の開始");
                var late = director.AddChild(parent, Child);
                await Settle(late.Outcome.AsUniTask(), "閉じ始めた親の下の要求");
                Assert.That(Requests(Child), Is.EqualTo(new[] { "Rejected.ParentLeaving" }));
                Assert.That(Periods(Child), Is.Empty);
                unload.TrySetResult();
                await Settle(removal.AsUniTask(), "Remove");
                Assert.That(Closed(parent.Sequence), Is.EqualTo(1));
            }
            finally { unload.TrySetResult(); End(); }
        });

        [UnityTest]
        public IEnumerator ParentRemovedDuringChildPreLoad_ClosesTheChildOnce() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var release = new UniTaskCompletionSource();
            try
            {
                var director = SetupParentChild("Parent", Child, LoadType.OnDemand);
                var parent = await director.Add("Parent");
                var entered = new UniTaskCompletionSource();
                Factory.OnCreated = scene => scene.PreLoadAction = async _ => { entered.TrySetResult(); await release.Task; };
                var child = director.AddChild(parent, Child);
                await entered.Task;
                long sequence = child.Instance!.Sequence;
                var removal = director.Remove(parent);
                release.TrySetResult();
                await Settle(removal.AsUniTask(), "Remove");
                await Settle(child.Outcome.AsUniTask(), "AddChild");
                Assert.That(Requests(Child), Is.EqualTo(new[] { "NotReady.ParentRemoved" }));
                Assert.That(Periods(Child), Is.EqualTo(new[] { "RemovedStopped" }));
                Assert.That((Closed(sequence), Closed(parent.Sequence)), Is.EqualTo((1, 1)));
            }
            finally { release.TrySetResult(); End(); }
        });

        [UnityTest]
        public IEnumerator ParentRemovedDuringChildLoad_FollowsTheSide() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var gate = new UniTaskCompletionSource();
            try
            {
                var director = SetupParentChild("Parent", Child, LoadType.OnDemand);
                var parent = await director.Add("Parent");
                director.SceneLoadGates[Child] = gate;
                var child = director.AddChild(parent, Child);
                await Settle(UniTask.WaitUntil(() => director.GetSceneState(Child) == SceneState.Loading), "Loading");
                long sequence = child.Instance!.Sequence;
                var removal = director.Remove(parent);
                gate.TrySetResult();
                await Settle(removal.AsUniTask(), "Remove");
                await Settle(child.Outcome.AsUniTask(), "AddChild");
                Assert.That(Periods(Child), Is.EqualTo(new[] { Side("RemovedStable", "RemovedStopped") }), "Δ5");
                Assert.That(Requests(Child).Length, Is.EqualTo(1));
                if (KernelWiringSwitch.UseKernel()) Assert.That(Requests(Child)[0], Is.EqualTo("NotReady.ParentRemoved"), "Δ5");
                Assert.That((Closed(sequence), Closed(parent.Sequence)), Is.EqualTo((1, 1)));
            }
            finally { gate.TrySetResult(); End(); }
        });

        [UnityTest]
        public IEnumerator ParentRemovedWhileChildViewIsHeld_StopsThePeriod() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var release = new UniTaskCompletionSource();
            GameObject? root = null;
            try
            {
                var director = SetupParentChild("Parent", Child, LoadType.OnDemand);
                var parent = await director.Add("Parent");
                var entered = new UniTaskCompletionSource();
                director.RootObjectsFactory = _ =>
                {
                    root = new GameObject("KernelWiringTelemetryView");
                    var view = root.AddComponent<HeldView>();
                    view.Entered = entered;
                    view.Release = release;
                    return new[] { root };
                };
                var child = director.AddChild(parent, Child);
                await Settle(entered.Task, "ViewIn");
                long sequence = child.Instance!.Sequence;
                var removal = director.Remove(parent);
                // 今は ViewIn の戻りを待たずに外し、候補は戻りを待つ（K2b の N13）。握ったまま待つと候補は進まない。
                if (KernelWiringSwitch.UseKernel()) release.TrySetResult();
                await Settle(removal.AsUniTask(), "Remove");
                release.TrySetResult();
                await Settle(child.Outcome.AsUniTask(), "AddChild");
                Assert.That(Periods(Child), Is.EqualTo(new[] { "RemovedStopped" }));
                Assert.That(Requests(Child), Is.EqualTo(new[] { "NotReady.ParentRemoved" }));
                Assert.That(Closed(sequence), Is.EqualTo(1));
            }
            finally
            {
                release.TrySetResult();
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                End();
            }
        });

        [UnityTest]
        public IEnumerator LoadFailure_WritesFailed() => UniTask.ToCoroutine(async () =>
        {
            foreach (bool preLoad in new[] { true, false })
            {
                Begin();
                try
                {
                    Director?.Dispose();
                    var director = SetupSingleScene();
                    var fault = new InvalidOperationException(preLoad ? "PreLoad fault" : "native fault");
                    if (preLoad) Factory.OnCreated = scene => scene.PreLoadAction = _ => UniTask.FromException(fault);
                    else director.RootObjectsFactory = _ => throw fault;
                    LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
                    var request = director.Add(One);
                    long sequence = request.Instance!.Sequence;
                    await Settle(request.Outcome.AsUniTask(), "Add");
                    await Settle(request.Instance.WhenEnded.AsUniTask(), "個体の終わり");
                    Assert.That(Requests(One), Is.EqualTo(new[] { "NotReady.Failed" }));
                    Assert.That(Periods(One), Is.EqualTo(new[] { "Failed" }));
                    Assert.That(Closed(sequence), Is.EqualTo(1));
                }
                finally { End(); }
            }
        });

        /// <summary>祖先の失敗で終わる子孫。親の定義が持つ子なので、どちらの側でも親のロードと並んで PreLoad が始まり、Δ7（名前だけの Add の子）は当たらない。</summary>
        [UnityTest]
        public IEnumerator AncestorFailure_WritesFailedForTheChild() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var gate = new UniTaskCompletionSource();
            try
            {
                var director = SetupParentChild("Parent", Child, LoadType.IncrementalAlways);
                var fault = new InvalidOperationException("ancestor fault");
                director.SceneLoadGates["Parent"] = gate;
                director.RootObjectsFactory = id => id == "Parent" ? throw fault : Array.Empty<GameObject>();
                var parent = director.Add("Parent");
                await Settle(UniTask.WaitUntil(() => director.GetSceneState("Parent") == SceneState.Loading), "Loading");
                TestContext.WriteLine("child state while the parent loads: " + director.GetSceneState(Child));
                var child = director.Add(Child);
                Assert.That(child.Status, Is.EqualTo(SceneRequestStatus.Pending));
                LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
                gate.TrySetResult();
                await Settle(parent.Outcome.AsUniTask(), "親の Add");
                await Settle(child.Outcome.AsUniTask(), "子の Add");
                Assert.That(Requests("Parent"), Is.EqualTo(new[] { "NotReady.Failed" }));
                Assert.That(Periods("Parent"), Is.EqualTo(new[] { "Failed" }));
                Assert.That(Requests(Child), Is.EqualTo(new[] { "NotReady.ParentRemoved" }));
                Assert.That(Periods(Child), Is.EqualTo(new[] { "Failed" }));
            }
            finally { gate.TrySetResult(); End(); }
        });

        [UnityTest]
        public IEnumerator FailureAfterRemoval_StopsThePeriodOnce() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var release = new UniTaskCompletionSource();
            try
            {
                var director = SetupSingleScene();
                var entered = new UniTaskCompletionSource();
                var fault = new InvalidOperationException("fault after removal");
                Factory.OnCreated = scene => scene.LoadedAction = async _ => { entered.TrySetResult(); await release.Task; throw fault; };
                var request = director.Add(One);
                await entered.Task;
                long sequence = request.Instance!.Sequence;
                var removal = director.Remove(request.Instance);
                // 今は生成の失敗として、候補は「閉じた後に戻った失敗」として出す（K2b の Δ1・Δ5 の差）。
                if (KernelWiringSwitch.UseKernel()) LogAssert.Expect(LogType.Error, new Regex("a stage that returned after the close.*" + fault.Message));
                else LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
                release.TrySetResult();
                await Settle(removal.AsUniTask(), "Remove");
                await Settle(request.Outcome.AsUniTask(), "Add");
                Assert.That(Periods(One), Is.EqualTo(new[] { "RemovedStopped" }));
                Assert.That(Requests(One).Length, Is.EqualTo(1));
                Assert.That(Closed(sequence), Is.EqualTo(1));
            }
            finally { release.TrySetResult(); End(); }
        });

        [UnityTest]
        public IEnumerator ClosedDuringLoad_WritesNoPeriod() => UniTask.ToCoroutine(async () =>
        {
            Begin();
            var gate = new UniTaskCompletionSource();
            try
            {
                var director = SetupSingleScene();
                director.SceneLoadGates[One] = gate;
                var request = director.Add(One);
                await Settle(UniTask.WaitUntil(() => director.GetSceneState(One) == SceneState.Loading), "Loading");
                director.Dispose();
                gate.TrySetResult();
                await Settle(request.Outcome.AsUniTask(), "Add");
                Assert.That(Requests(One), Is.EqualTo(new[] { "NotReady.DirectorClosed" }));
                Assert.That(Periods(One), Is.Empty);
            }
            finally { gate.TrySetResult(); End(); }
        });

        private sealed class HeldView : UIView
        {
            internal UniTaskCompletionSource Entered = null!;
            internal UniTaskCompletionSource Release = null!;

            public override UniTask ViewIn(CancellationToken ct)
            {
                Entered.TrySetResult();
                return Release.Task;
            }
        }
    }
}
