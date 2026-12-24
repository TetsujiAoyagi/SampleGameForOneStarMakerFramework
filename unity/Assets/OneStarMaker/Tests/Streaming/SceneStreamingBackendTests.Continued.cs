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
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.Streaming
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneStreamingBackendTests
    {
        /// <summary>S7: 新しい入口の撤去の span は、対照だけが書く（候補の配線は写さない）。</summary>
        private static UniTask StagesAsync(FakeTelemetrySink sink, string cell, string scene, params (string Stage, TelemetryLevel Level)[] expected)
        {
            string written = string.Join(",", expected.Select(e => e.Stage + ":" + e.Level));
            return Continued.Pick(scene + ": 撤去の span", written, "") == ""
                ? AssertStagesAsync(sink, cell, scene)
                : AssertStagesAsync(sink, cell, scene, expected);
        }

        [UnityTest]
        public IEnumerator RequestAdd_AfterParentClosing_IsRejectedAndObserved_Continued()
            => Continued.Test(async () =>
        {
            var director = SetupWorldWithCellGrid(2, 1, World);
            var scenes = (IScenes)director;
            var unloadGates = UseUnloadGates(director);
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var worldUnload = new UniTaskCompletionSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var w1 = await Within(scenes.Add(World).AsUniTask());
                var bound = new SceneDirectorStreamingBackend(scenes, w1);
                var unbound = new SceneDirectorStreamingBackend(director);

                await Within(bound.RequestAdd("Cell_0_0", 7));
                Assert.That(scenes.Find("Cell_0_0")!.Parent, Is.SameAs(w1), "bound: AddChild under the parent");
                Assert.That(director.LastLoadPriorities["Cell_0_0"], Is.EqualTo(7), "bound: priority");
                await Within(unbound.RequestAdd("Cell_1_0", 3));
                Assert.That(scenes.Find("Cell_1_0")!.Parent, Is.SameAs(w1), "unbound: Add by name under the latest parent");
                Assert.That(director.LastLoadPriorities["Cell_1_0"], Is.EqualTo(3), "unbound: priority");
                var loads = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad
                                                    && (r.Payload.TargetIdentity == "Cell_0_0" || r.Payload.TargetIdentity == "Cell_1_0")).ToArray();
                Continued.Replaced("telemetry: セルの SceneLoad の span が在る", loads.Length > 0, true, false);
                Assert.That(loads.All(r => r.Level == TelemetryLevel.Verbose), Is.True, "cell load spans are Verbose");
                await Within(Continued.Clean(bound.RequestRemove("Cell_0_0"), "Cell_0_0"));
                await Within(bound.RequestRemove("Cell_1_0"));

                // 親が閉じ始めた後。
                unloadGates[World] = worldUnload;
                var removal = scenes.Remove(w1);
                var rejected = await CaptureAsync(bound.RequestAdd("Cell_0_0", 0));
                Assert.That(rejected, Is.InstanceOf<SceneRequestRejectedException>(), "the Add after the parent closing");
                Assert.That(((SceneRequestRejectedException)rejected!).Reason, Is.EqualTo(SceneRejectReason.ParentLeaving).Or.EqualTo(SceneRejectReason.ParentEnded));
                Continued.Seen("G1 G8", "閉じる途中の親の下への Add が、理由つきの拒否で決着");

                var counting = new CountingBackend(bound);
                var candidates = StreamingCandidateFixtures.DenseGrid(2, 1, 100f);
                var controller = new WorldStreamingController(candidates, StreamingCandidateFixtures.Settings(1000f, 2000f, 4), counting);
                var focus = StreamingCandidateFixtures.CellCenter(0, 0, 100f);
                controller.Tick(focus);
                var issued = counting.AddCount;
                Assert.That(issued, Is.GreaterThan(0), "前提: Tick が Add を出した");
                await UniTask.Yield(PlayerLoopTiming.Update);
                controller.Tick(focus);
                Assert.That(counting.AddCount, Is.EqualTo(issued * 2), "the rejected Add was observed and left in-flight");
                Assert.That(scenes.Find("Cell_0_0"), Is.Null, "no cell under the closing parent");
                Continued.Seen("G8", "閉じる途中の親の下に、セルを作らない");
                await UniTask.Yield(PlayerLoopTiming.Update);
                LogAssert.NoUnexpectedReceived();

                worldUnload.TrySetResult();
                await Within(Continued.Clean(removal, World).AsUniTask());
            }
            finally
            {
                worldUnload.TrySetResult();
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        });

        [UnityTest]
        public IEnumerator RequestRemove_WritesVerboseUnloadSpan_Continued()
            => Continued.Test(async () =>
        {
            var director = SetupWorldWithCellGrid(3, 2, World);
            var scenes = (IScenes)director;
            var unloadGates = UseUnloadGates(director);
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var gates = new List<UniTaskCompletionSource>();
            UniTaskCompletionSource Gate()
            {
                var gate = new UniTaskCompletionSource();
                gates.Add(gate);
                return gate;
            }

            IDisposable? subscription = null;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var world = await Within(scenes.Add(World).AsUniTask());
                var backend = new SceneDirectorStreamingBackend(scenes, world);

                // (a) Ready のセル。
                await Within(backend.RequestAdd("Cell_0_0", 0));
                await Within(Continued.Clean(backend.RequestRemove("Cell_0_0"), "Cell_0_0"));
                await StagesAsync(sink, "Cell_0_0", "(a)", ("Completed", TelemetryLevel.Verbose));

                // (b) 締切の前（PreLoad の窓）のロード中のセル。
                var preLoad = Gate();
                Factory.OnCreated = created =>
                {
                    if (created.SceneResource.Identity == "Cell_1_0")
                    {
                        created.PreLoadAction = _ => preLoad.Task;
                    }
                };
                var addB = backend.RequestAdd("Cell_1_0", 0).Preserve();
                await WaitAsync(() => director.ContainsScene("Cell_1_0"));
                var removeB = Continued.Clean(backend.RequestRemove("Cell_1_0"), "Cell_1_0").Preserve();
                preLoad.TrySetResult();
                await Within(removeB);
                await CaptureAsync(addB);
                Factory.OnCreated = null;
                await StagesAsync(sink, "Cell_1_0", "(b)", ("CancelRequested", TelemetryLevel.Verbose));

                // (c)・(e) 締切の後・Ready の前のセル。Deferred の後に options なしの Remove が来る。
                var loadC = Gate();
                director.SceneLoadGates["Cell_2_0"] = loadC;
                var addC = backend.RequestAdd("Cell_2_0", 0).Preserve();
                await WaitAsync(() => director.ContainsScene("Cell_2_0") && director.GetSceneState("Cell_2_0") == SceneState.Loading);
                var removeC = Continued.Clean(backend.RequestRemove("Cell_2_0"), "Cell_2_0").Preserve();
                var plainC = Continued.Clean(scenes.Remove(scenes.Find("Cell_2_0")!), "Cell_2_0").Preserve();
                loadC.TrySetResult();
                await Within(removeC);
                await Within(plainC.AsUniTask());
                await CaptureAsync(addC);
                await StagesAsync(sink, "Cell_2_0", "(c)(e)",
                    ("Deferred", TelemetryLevel.Verbose), ("Deferred", TelemetryLevel.Verbose), ("Completed", TelemetryLevel.Verbose));

                // (d)・(g) Ready の公開の観測の最中の Remove と、その後の合流（AlreadyDeferred）。
                subscription = scenes.Events.Subscribe(sceneEvent =>
                {
                    if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "Cell_0_1")
                    {
                        backend.RequestRemove("Cell_0_1").Forget();
                        scenes.Remove(sceneEvent.Instance!);
                    }
                });
                await CaptureAsync(backend.RequestAdd("Cell_0_1", 0));
                await WaitAsync(() => !director.ContainsScene("Cell_0_1"));
                Continued.AssertClean("(d)", "Cell_0_1");
                subscription.Dispose();
                subscription = null;
                await StagesAsync(sink, "Cell_0_1", "(d)(g)",
                    ("Deferred", TelemetryLevel.Verbose), ("AlreadyDeferred", TelemetryLevel.Verbose), ("Completed", TelemetryLevel.Verbose));

                // (f)・(g) options なしの Remove は Summary。撤去中への合流（AlreadyUnloading）は Verbose。
                await Within(backend.RequestAdd("Cell_1_1", 0));
                var unloadF = Gate();
                unloadGates["Cell_1_1"] = unloadF;
                var plainF = Continued.Clean(scenes.Remove(scenes.Find("Cell_1_1")!), "Cell_1_1").Preserve();
                var joinF = Continued.Clean(backend.RequestRemove("Cell_1_1"), "Cell_1_1").Preserve();
                unloadF.TrySetResult();
                await Within(plainF.AsUniTask());
                await Within(joinF);
                Continued.Seen("G2", "5 つのセルの撤去の決着の時点で片付いている");
                await StagesAsync(sink, "Cell_1_1", "(f)(g)",
                    ("AlreadyUnloading", TelemetryLevel.Verbose), ("Completed", TelemetryLevel.Summary));
            }
            finally
            {
                subscription?.Dispose();
                foreach (var gate in gates)
                {
                    gate.TrySetResult();
                }

                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        });
    }
}
