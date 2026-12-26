#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Runtime.UpdateSystem.Api;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// Update の活性化の gate（UpdateSystemHost）が、SceneDirector の今の事実
    /// （HasSceneInTransition）を読む事の契約。解放の失敗で終わった Scene は gate を閉じない。ロードの間と撤去の間
    /// （ViewOut の間を含む）は閉じる。閉鎖した Director は未接続と同じに閉じる。接続し直すと新しい Director に従う。
    /// </summary>
    /// <remarks>
    /// UpdaterDriver.Update は Editor の test では毎 frame 走らないので、同じ順（gate が開けば ActivatePendingRegistrations、
    /// 続けて RunUpdate）を <see cref="RunDriverFrame"/> で 1 回ずつ流す。false を期待する読み取りの直前には必ず
    /// RequestActivation を呼ぶ（要求の印が無いだけで false になる空振りを防ぐ）。
    /// </remarks>
    [TestFixture]
    public sealed class SceneUpdateActivationGateTests : SceneOperationTestBase
    {
        private const string Layer = "Gameplay";

        private readonly List<GameObject> _roots = new();

        private IScenes Scenes => Director;

        [TearDown]
        public void DestroyRoots()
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

        // ─── AC1・AC1b: 解放の失敗で終わった Scene は gate を閉じない ───

        /// <summary>AC1: 撤去の中で A の Unity の unload が投げ、A は ReleaseFailed で終わる。他の Scene の新しい Element は動き始める。</summary>
        [UnityTest]
        public IEnumerator ReleaseFailed_OnRemoval_DoesNotBlockOtherScenesActivation() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            var fault = new InvalidOperationException("gate test: A unity unload fault");
            FailUnityUnload("A", fault);

            var a = await Within(Scenes.Add("A"));
            await Within(Scenes.Add("B"));
            var running = new CountingElement();
            Assert.That(UpdateSystemRuntime.RegisterElement(Layer, running), Is.True);
            Assert.That(RunDriverFrame(host), Is.True, "AC1: the gate is open while A and B are stable");
            Assert.That(running.Updates, Is.EqualTo(1), "AC1: B's element runs");

            LogAssert.Expect(LogType.Exception, new Regex("gate test: A unity unload fault"));
            await CaptureAsync(Scenes.Remove(a).AsUniTask().AsUniTask());
            Assert.That((await Within(a.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "AC1: A ends ReleaseFailed");
            Assert.That(Director.Closed.IsCancellationRequested, Is.False, "AC1: the director is not closed");
            Assert.That(CountEvents("PreUnloading:A"), Is.EqualTo(1), "AC1: A went through the removal");

            AssertFreshElementStarts(host, running, "AC1");
        });

        /// <summary>
        /// AC1b: 締切の前（PreLoad の間）に Remove して取消の掃除へ入り、その中で A の Unity の unload が投げる。
        /// A は ReleaseFailed で終わり、他の Scene の新しい Element は動き始める。
        /// </summary>
        [UnityTest]
        public IEnumerator ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            var fault = new InvalidOperationException("gate test: A cancel cleanup unload fault");
            FailUnityUnload("A", fault);

            await Within(Scenes.Add("B"));
            var running = new CountingElement();
            Assert.That(UpdateSystemRuntime.RegisterElement(Layer, running), Is.True);
            Assert.That(RunDriverFrame(host), Is.True, "AC1b: the gate is open while B is stable");

            var preLoading = false;
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "A")
                {
                    created.PreLoadAction = ct =>
                    {
                        preLoading = true;
                        return UniTask.Never(ct);
                    };
                }
            };
            var addA = Scenes.Add("A");
            await WaitAsync("AC1b A in PreLoad", () => preLoading);
            var a = addA.Instance!;

            LogAssert.Expect(LogType.Exception, new Regex("gate test: A cancel cleanup unload fault"));
            await CaptureAsync(Scenes.Remove(a).AsUniTask().AsUniTask());
            await CaptureAsync(addA.AsUniTask().AsUniTask());
            Assert.That((await Within(a.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.ReleaseFailed), "AC1b: A ends ReleaseFailed");
            Assert.That(Director.Closed.IsCancellationRequested, Is.False, "AC1b: the director is not closed");
            Assert.That(CountEvents("LoadCanceled:A"), Is.GreaterThan(0), "AC1b: A went through the cancel cleanup");
            Assert.That(CountEvents("PreUnloading:A"), Is.Zero, "AC1b: A did not go through the removal");

            AssertFreshElementStarts(host, running, "AC1b");
        });

        // ─── AC3: ロードの間と撤去の間は閉じ、終わると開く（今の振る舞い） ───

        /// <summary>AC3: Unity のロードを止めた Scene が在る間は閉じ、Ready になると開く。</summary>
        [UnityTest]
        public IEnumerator Loading_ClosesGate_UntilReady() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["A"] = gate;

            var addA = Scenes.Add("A");
            await WaitAsync("AC3 A loading", () => StateIs("A", SceneState.Loading));
            AssertGateClosed(host, "AC3 while A is loading");

            gate.TrySetResult();
            await Within(addA);
            Assert.That(StateIs("A", SceneState.Stable), Is.True, "AC3: A is stable");
            AssertGateOpen(host, "AC3 after A is ready");
        });

        /// <summary>AC3: OnPreUnLoaded を止めた撤去の間は閉じ、撤去が終わると開く。</summary>
        [UnityTest]
        public IEnumerator Removal_ClosesGate_UntilEnded() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            var a = await Within(Scenes.Add("A"));
            AssertGateOpen(host, "AC3 before the removal");

            var preUnloading = false;
            var gate = new UniTaskCompletionSource();
            Factory.GetCreated("A").PreUnLoadAction = () =>
            {
                preUnloading = true;
                return gate.Task;
            };
            var removal = Scenes.Remove(a);
            await WaitAsync("AC3 A in OnPreUnLoaded", () => preUnloading);
            AssertGateClosed(host, "AC3 while OnPreUnLoaded of A runs");

            gate.TrySetResult();
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed), "AC3: A is removed");

            // 閉じている間の読み取りは要求の印を消さない。撤去は Added を出さないので、印が消えると
            // 撤去の間に登録した Element は次の登録か次の Added まで待たされる。ここでは要求し直さずに読む。
            Assert.That(Director.HasSceneInTransition, Is.False, "AC3 after the removal: HasSceneInTransition | " + Describe());
            Assert.That(host.TryConsumeActivationRequest(), Is.True, "AC3: the request kept while closed opens the gate after the removal");
            Assert.That(host.TryConsumeActivationRequest(), Is.False, "AC3: the request is consumed once");
        });

        /// <summary>
        /// AC3: ViewOut を止めた撤去の間も閉じる。PreUnloading の通知の後、ViewOut の間は lifecycle の状態が Stable のままなので、
        /// 読み口は撤去の所有で閉じる。
        /// </summary>
        [UnityTest]
        public IEnumerator Removal_ViewOutInProgress_KeepsGateClosed() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var view = CreateGatedViewOut();
            Director.RootObjectsFactory = id => id == "A" ? new[] { view.gameObject } : Array.Empty<GameObject>();
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            var a = await Within(Scenes.Add("A"));
            AssertGateOpen(host, "AC3 before the removal");

            var removal = Scenes.Remove(a);
            await WaitAsync("AC3 A in ViewOut", () => view.Entered);
            Assert.That(CountEvents("PreUnloading:A"), Is.EqualTo(1), "AC3: the PreUnloading notification is out");
            Assert.That(StateIs("A", SceneState.Stable), Is.True, "AC3: the lifecycle state is still Stable during ViewOut");
            AssertGateClosed(host, "AC3 while ViewOut of A runs");

            view.Release.TrySetResult();
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed), "AC3: A is removed");
            AssertGateOpen(host, "AC3 after the removal");
        });

        /// <summary>
        /// 実装制約: Coordinator へ直接登録した Element は要求の印を立てないので、次の Added の通知が立てる印で活性化される。
        /// この test は印を要求し直さずに読む（Added の枝を消すと、Element は次の登録まで動き始めない）。
        /// </summary>
        [UnityTest]
        public IEnumerator Added_RequestsActivation_ForDirectCoordinatorRegistration() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            Assert.That(host.TryConsumeActivationRequest(), Is.True, "the request from the binding opens the gate");
            Assert.That(host.TryConsumeActivationRequest(), Is.False, "the request is consumed once");

            var direct = new CountingElement();
            Assert.That(host.Coordinator.RegisterElement(Layer, direct), Is.True);
            Assert.That(RunDriverFrame(host), Is.False, "a direct registration does not request the activation");
            Assert.That(direct.Starts, Is.Zero, "the direct element waits");

            await Within(Scenes.Add("A"));
            Assert.That(CountEvents("Added:A"), Is.EqualTo(1), "the Added notification is out");
            Assert.That(Director.HasSceneInTransition, Is.False, "A is stable | " + Describe());
            Assert.That(RunDriverFrame(host), Is.True, "the Added notification requested the activation");
            Assert.That(direct.Starts, Is.EqualTo(1), "the direct element starts");
        });

        // ─── AC4・AC5: 閉鎖と接続し直し ───

        /// <summary>AC4: 接続した Director を Dispose した後は、未接続と同じに閉じる。</summary>
        [UnityTest]
        public IEnumerator ClosedDirector_KeepsGateClosed() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            await Within(Scenes.Add("A"));
            AssertGateOpen(host, "AC4 before the closure");

            Director.Dispose();
            Assert.That(Director.HasSceneInTransition, Is.False, "AC4: the closed director holds no scene");
            host.RequestActivation();
            Assert.That(host.TryConsumeActivationRequest(), Is.False, "AC4: the gate is closed after the closure");
        });

        /// <summary>AC5: ロードの途中の Scene を持つ Director X の後に、何も載せていない Director Y を接続し直すと、Y に従って開く。</summary>
        [UnityTest]
        public IEnumerator Rebind_FollowsTheNewDirector() => UniTask.ToCoroutine(async () =>
        {
            var x = BuildTree(("A", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            x.SceneLoadGates["A"] = gate;
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(x);
            var addA = ((IScenes)x).Add("A");
            try
            {
                await WaitAsync("AC5 A loading in X", () => StateIs("A", SceneState.Loading));
                AssertGateClosed(host, "AC5 bound to X");

                var y = BuildTree(("Unused", null, LoadType.OnDemand));
                host.BindSceneDirector(y);
                Assert.That(x.HasSceneInTransition, Is.True, "AC5: X still has A in transition");
                AssertGateOpen(host, "AC5 rebound to Y");
            }
            finally
            {
                // X は BuildTree の欄から外れたので、ここで片付ける（基底の TearDown は Y だけを破棄する）。
                gate.TrySetResult();
                await CaptureAsync(addA.AsUniTask().AsUniTask());
                x.Dispose();
            }
        });

        // ─── AC2: 今の規則の写しとの突き合わせが空振りでない ───

        /// <summary>
        /// AC2: ロードと撤去を 1 回ずつ流し、写しの集合が空でない時に読み口と突き合わせた回数が 0 より大きい事を確かめる。
        /// 違反が無い事は基底の TearDown が言明する。
        /// </summary>
        [UnityTest]
        public IEnumerator Oracle_ComparesWhileScenesAreInTransition() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            Assert.That(UpdateActivationGateOracle.ComparisonCount, Is.Zero, "AC2: nothing compared before the load");

            var a = await Within(Scenes.Add("A"));
            var afterLoad = UpdateActivationGateOracle.ComparisonCount;
            Assert.That(afterLoad, Is.GreaterThan(0), "AC2: compared during the load");

            Assert.That((await Within(Scenes.Remove(a))).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(UpdateActivationGateOracle.ComparisonCount, Is.GreaterThan(afterLoad), "AC2: compared during the removal");
            Assert.That(UpdateActivationGateOracle.Violations, Is.Empty, "AC2: no violation");
        });

        [UnityTest]
        public IEnumerator GateProbeMeasuresFromFirstRequest() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["A"] = loadGate;
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                var session = UnitySessionCorrelationContext.SessionId;
                const long utc = 638000000000000000;
                var firstRequest = new LoadProbeTelemetry.Point(session, 1000, utc + 10000, 11);
                var opened = new LoadProbeTelemetry.Point(session, 7000, utc + 90000, 19);
                var point = firstRequest;
                using var host = new UpdateSystemHost(() => point);
                host.BindSceneDirector(Director);

                var add = Scenes.Add("A");
                await WaitAsync("gate probe A loading", () => StateIs("A", SceneState.Loading));
                var first = new CountingElement();
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, first), Is.True);
                Assert.That(RunDriverFrame(host), Is.False);
                Assert.That(RunDriverFrame(host), Is.False);
                Assert.That(first.Starts, Is.Zero);
                Assert.That(sink.Records.Any(record => record.Name == TelemetryStartType.UpdateActivationGate), Is.False);

                point = new LoadProbeTelemetry.Point(session, 3000, utc + 30000, 13);
                var second = new CountingElement();
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, second), Is.True);

                loadGate.TrySetResult();
                await Within(add);
                point = opened;
                Assert.That(RunDriverFrame(host), Is.True);
                var row = sink.Records.Single(record => record.Name == TelemetryStartType.UpdateActivationGate);
                Assert.That(row.Payload.Stage, Is.EqualTo("ElementRegistered"));
                Assert.That(row.Payload.LoadProbe.GateClosedUpdates, Is.EqualTo(2));
                Assert.That(row.Payload.LoadProbe.ActivatedCount, Is.EqualTo(2));
                Assert.That(first.Starts, Is.EqualTo(1));
                Assert.That(second.Starts, Is.EqualTo(1));
                Assert.That(row.StartTimestampUtcTicks, Is.EqualTo(firstRequest.UtcTicks));
                Assert.That(row.EndTimestampUtcTicks, Is.EqualTo(opened.UtcTicks));
                Assert.That(row.UnityFrameAtStart, Is.EqualTo(firstRequest.Frame));
                Assert.That(row.UnityFrameAtEnd, Is.EqualTo(opened.Frame));
                Assert.That(row.ElapsedMs, Is.EqualTo(6));

                sink.ClearRecords();
                point = new LoadProbeTelemetry.Point(session, 8000, utc + 110000, null);
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, new CountingElement()), Is.True);
                point = new LoadProbeTelemetry.Point(session, 9000, utc + 120000, 22);
                const int frameAtWrite = 23;
                UnityPlayerLoopFrameObservation.Register(() => frameAtWrite);
                try
                {
                    Assert.That(RunDriverFrame(host), Is.True);
                }
                finally
                {
                    UnityPlayerLoopFrameObservation.ResetForTests();
                }

                row = sink.Records.Single(record => record.Name == TelemetryStartType.UpdateActivationGate);
                Assert.That(row.UnityFrameAtStart, Is.Null, "WriteRecord must preserve the missing start frame");
                Assert.That(row.UnityFrameAtEnd, Is.EqualTo(22));

                sink.ClearRecords();
                UnityPlayerLoopFrameObservation.Register(() => throw new InvalidOperationException("frame unavailable"));
                try
                {
                    AppTelemetry.WriteRecord(row);
                    Assert.That(sink.Records.Single().UnityFrameAtStart, Is.Null);
                }
                finally
                {
                    UnityPlayerLoopFrameObservation.ResetForTests();
                }
            }
            finally
            {
                loadGate.TrySetResult();
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        });

        [UnityTest]
        public IEnumerator GateProbeReportsAddedWithoutElements() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                using var host = new UpdateSystemHost();
                host.BindSceneDirector(Director);
                await Within(Scenes.Add("A"));
                Assert.That(RunDriverFrame(host), Is.True);
                var row = sink.Records.Single(record => record.Name == TelemetryStartType.UpdateActivationGate);
                Assert.That(row.Payload.Stage, Is.EqualTo("SceneAdded"));
                Assert.That(row.Payload.LoadProbe.ActivatedCount, Is.Zero);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        });

        [UnityTest]
        public IEnumerator GateProbeIgnoresBindAndSurvivesActivationFailure() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates["A"] = loadGate;
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                using var host = new UpdateSystemHost();
                var beforeBind = new CountingElement();
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, beforeBind), Is.True);
                Assert.That(RunDriverFrame(host), Is.False);
                host.BindSceneDirector(Director);
                Assert.That(RunDriverFrame(host), Is.True);
                Assert.That(beforeBind.Starts, Is.EqualTo(1));
                Assert.That(sink.Records.Any(record => record.Name == TelemetryStartType.UpdateActivationGate), Is.False);

                var add = Scenes.Add("A");
                await WaitAsync("gate probe A loading", () => StateIs("A", SceneState.Loading));
                var startsBeforeFault = new CountingElement();
                var fault = new InvalidOperationException("activation probe test");
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, startsBeforeFault, executionOrder: -1), Is.True);
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, new ThrowingStartElement(fault)), Is.True);
                Assert.That(RunDriverFrame(host), Is.False);
                loadGate.TrySetResult();
                await Within(add);

                Assert.That(Assert.Throws<InvalidOperationException>(() => RunDriverFrame(host)), Is.SameAs(fault));
                Assert.That(startsBeforeFault.Starts, Is.EqualTo(1));
                var row = sink.Records.Single(record => record.Name == TelemetryStartType.UpdateActivationGate);
                Assert.That(row.Payload.Stage, Is.EqualTo("ElementRegistered"));
                Assert.That(row.Payload.LoadProbe.GateClosedUpdates, Is.EqualTo(1));
                Assert.That(row.Payload.LoadProbe.ActivatedCount, Is.Null);
                Assert.That(row.IsSuccess, Is.False);

                sink.ClearRecords();
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, new CountingElement()), Is.True);
                Assert.That(RunDriverFrame(host), Is.True);
                row = sink.Records.Single(record => record.Name == TelemetryStartType.UpdateActivationGate);
                Assert.That(row.Payload.LoadProbe.GateClosedUpdates, Is.Zero);
                Assert.That(row.Payload.LoadProbe.ActivatedCount, Is.EqualTo(1));
                Assert.That(row.IsSuccess, Is.True);
            }
            finally
            {
                loadGate.TrySetResult();
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        });

        [Test]
        public void GateProbeOffIsSilentAndSummaryNeedsNoVerbose()
        {
            BuildTree(("Unused", null, LoadType.OnDemand));
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                var clockReads = 0;
                var point = new LoadProbeTelemetry.Point(UnitySessionCorrelationContext.SessionId, 1000, 638000000000000000, null);
                using var host = new UpdateSystemHost(() =>
                {
                    clockReads++;
                    return point;
                });
                AppTelemetry.Level = TelemetryLevel.Off;
                host.BindSceneDirector(Director);
                var offElement = new CountingElement();
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, offElement), Is.True);
                Assert.That(RunDriverFrame(host), Is.True);
                Assert.That(offElement.Starts, Is.EqualTo(1));
                Assert.That(clockReads, Is.Zero);
                Assert.That(sink.Records, Is.Empty);

                host.RequestActivation();
                AppTelemetry.Level = TelemetryLevel.Summary;
                host.RequestActivation();
                Assert.That(RunDriverFrame(host), Is.True);
                Assert.That(clockReads, Is.Zero, "A wait that began at Off has no start observation");

                var pending = new CountingElement();
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, pending), Is.True);
                Assert.That(clockReads, Is.EqualTo(1));
                AppTelemetry.Level = TelemetryLevel.Off;
                Assert.That(RunDriverFrame(host), Is.True);
                Assert.That(pending.Starts, Is.EqualTo(1));
                Assert.That(clockReads, Is.EqualTo(1), "Closing a previously observed wait at Off must skip the clock");
                Assert.That(sink.Records, Is.Empty);

                AppTelemetry.Level = TelemetryLevel.Summary;
                Assert.That(UpdateSystemRuntime.RegisterElement(Layer, new CountingElement()), Is.True);
                Assert.That(RunDriverFrame(host), Is.True);
                Assert.That(clockReads, Is.EqualTo(3));
                Assert.That(sink.Records, Has.Count.EqualTo(1));
                Assert.That(sink.Records[0].Name, Is.EqualTo(TelemetryStartType.UpdateActivationGate));
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        }

        /// <summary>UpdaterDriver.Update と同じ host 境界を 1 回流す。</summary>
        private static bool RunDriverFrame(UpdateSystemHost host)
        {
            var opened = host.ActivatePendingRegistrations();
            host.Coordinator.RunUpdate(0.016f, 0.016f);
            return opened;
        }

        /// <summary>新しい Element を登録して 1 frame 流し、動き始める事と、既に動いている Element が動き続ける事を確かめる。</summary>
        private static void AssertFreshElementStarts(UpdateSystemHost host, CountingElement running, string scene)
        {
            var runningUpdates = running.Updates;
            var fresh = new CountingElement();
            Assert.That(UpdateSystemRuntime.RegisterElement(Layer, fresh), Is.True, scene + ": the fresh element is registered");
            Assert.That(RunDriverFrame(host), Is.True, scene + ": TryConsumeActivationRequest opens");
            Assert.That(fresh.Starts, Is.EqualTo(1), scene + ": OnElementStart once");
            Assert.That(fresh.Updates, Is.EqualTo(1), scene + ": OnElementUpdate once");
            Assert.That(running.Updates, Is.EqualTo(runningUpdates + 1), scene + ": the running element keeps running");
        }

        private void AssertGateClosed(UpdateSystemHost host, string scene)
        {
            Assert.That(Director.HasSceneInTransition, Is.True, scene + ": HasSceneInTransition | " + Describe());
            host.RequestActivation();
            Assert.That(host.TryConsumeActivationRequest(), Is.False, scene + ": the gate is closed | " + Describe());
        }

        private void AssertGateOpen(UpdateSystemHost host, string scene)
        {
            Assert.That(Director.HasSceneInTransition, Is.False, scene + ": HasSceneInTransition | " + Describe());
            host.RequestActivation();
            Assert.That(host.TryConsumeActivationRequest(), Is.True, scene + ": the gate is open | " + Describe());
        }

        /// <summary>BuildTree の数える unload の差し込みを保ったまま、その名前の Unity の unload を失敗させる。</summary>
        private void FailUnityUnload(string identity, Exception fault)
        {
            var counting = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = id =>
            {
                var task = counting(id);
                return id == identity ? UniTask.FromException(fault) : task;
            };
        }

        private GatedViewOutUIView CreateGatedViewOut()
        {
            var go = new GameObject("GateTestRoot");
            _roots.Add(go);
            return go.AddComponent<GatedViewOutUIView>();
        }

        private sealed class GatedViewOutUIView : UIView
        {
            public bool Entered { get; private set; }

            public UniTaskCompletionSource Release { get; } = new();

            public override async UniTask ViewOut()
            {
                Entered = true;
                await Release.Task;
            }
        }

        private sealed class CountingElement : IUpdateElement
        {
            public int Starts { get; private set; }

            public int Updates { get; private set; }

            public void OnElementStart() => Starts++;

            public void OnElementUpdate(in UpdateFrameContext context) => Updates++;

            public void OnElementLateUpdate(in UpdateFrameContext context)
            {
            }
        }

        private sealed class ThrowingStartElement : IUpdateElement
        {
            private readonly InvalidOperationException _fault;

            public ThrowingStartElement(InvalidOperationException fault) => _fault = fault;

            public void OnElementStart() => throw _fault;
            public void OnElementUpdate(in UpdateFrameContext context) { }
            public void OnElementLateUpdate(in UpdateFrameContext context) { }
        }
    }
}
