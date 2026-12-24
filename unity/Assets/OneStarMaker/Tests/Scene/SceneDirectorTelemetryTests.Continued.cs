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
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using OneStarMaker.Tests.Foundation;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public partial class SceneDirectorTelemetryTests
    {
        [UnityTest]
        public IEnumerator DeferredUnloadAndRepeat_AreSeparateRequests_Continued()
            => Continued.Test(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var gate = new UniTaskCompletionSource();
                director.SceneLoadGates["TestScene"] = gate;
                var add = director.AddScene("TestScene", null, CancellationToken.None);
                var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();
                await director.UnloadScene("TestScene");
                await director.UnloadScene("TestScene");
                gate.TrySetResult();
                await add;
                Assert.That(director.ContainsScene("TestScene"), Is.False, "旧い Add が戻った時には外れている");
                await ended;
                Continued.Seen("G2", "個体の終わりで片付いている");
                Continued.Replaced("Unload の span: Deferred", sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Deferred"), 1, 0);
                Continued.Replaced("Unload の span: AlreadyDeferred", sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "AlreadyDeferred"), 1, 1);
                Assert.IsFalse(director.ContainsScene("TestScene"));
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator StableMarkerBindsExactInstanceBeforeReady_Continued() => Continued.Test(async () =>
        {
            const string identity = "TestScene";
            var director = SetupParentChild("Parent", identity, LoadType.OnDemand);
            var scenes = (IScenes)director;
            var parent = await scenes.Add("Parent");
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var onLoaded = new UniTaskCompletionSource();
            var onStabled = new UniTaskCompletionSource();
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            GameObject? viewRoot = null;
            Factory.OnCreated = scene =>
            {
                scene.LoadedAction = _ => onLoaded.Task;
                scene.StabledAction = () => onStabled.Task;
            };
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(sink);
            try
            {
                var request = scenes.AddChild(parent, identity);
                Assert.That(request.Instance, Is.Not.Null);
                Assert.That(sink.Records.Any(r => r.Payload.StreamingStats.DirectorObservationId.HasValue), Is.False);
                onLoaded.TrySetResult();
                for (var i = 0; i < 120 && !director.IsSceneStable(identity); i++)
                    await UniTask.Yield(PlayerLoopTiming.Update);
                Assert.That(director.IsSceneStable(identity), Is.True);
                Assert.That(request.Instance!.HasReachedReady, Is.False);
                var stable = string.Join(",", sink.Records.Where(r => r.Payload.StreamingStats.DirectorObservationId.HasValue).Select(r =>
                    r.Name + "/" + r.Payload.Stage + "/" + (r.Payload.InstanceSequence == request.Instance.Sequence)
                    + "/" + (r.Payload.StreamingStats.DirectorObservationId == director.DirectorObservationId)
                    + "/" + r.Payload.StreamingStats.ObservationMicroseconds.HasValue));
                Continued.Replaced("telemetry: Stable の印", stable, TelemetryStartType.ScenePhase + "/Initializing/True/True/True", "");
                var joined = scenes.AddChild(parent, identity);
                Assert.That(joined.Instance, Is.SameAs(request.Instance), "Stable before Ready still admits a join");
                onStabled.TrySetResult();
                await request;
                await joined;
                Continued.Replaced("telemetry: Stable の印の数", sink.Records.Count(r => r.Payload.StreamingStats.DirectorObservationId.HasValue), 1, 0);

                await Continued.Clean(scenes.Remove(request.Instance!), identity);
                Factory.OnCreated = null;
                director.RootObjectsFactory = _ =>
                {
                    viewRoot = new GameObject("InitializingView");
                    var view = viewRoot.AddComponent<InitializingGateView>();
                    view.Entered = viewInEntered;
                    view.Release = viewInRelease;
                    return new[] { viewRoot };
                };
                var removed = scenes.AddChild(parent, identity);
                var entered = await UniTask.WhenAny(viewInEntered.Task, UniTask.DelayFrame(120, PlayerLoopTiming.Update));
                Assert.That(entered, Is.EqualTo(0));
                Assert.That(director.GetSceneState(identity), Is.EqualTo(SceneState.Initializing));
                var parentRemoval = Continued.Clean(scenes.Remove(parent), "Parent", identity);
                var (parentEnded, _) = await UniTask.WhenAny(parentRemoval, UniTask.DelayFrame(120, PlayerLoopTiming.Update));
                Assert.That(parentEnded, Is.True, "Parent removal must finish while the child's ViewIn is held.");
                Continued.Seen("G2", "子と親の Remove の決着で、対象と部分木が片付いている");
                viewInRelease.TrySetResult();
                var (settled, outcome) = await UniTask.WhenAny(removed.Outcome, UniTask.DelayFrame(120, PlayerLoopTiming.Update));
                Assert.That(settled, Is.True, "The Initializing child must settle during parent removal.");
                Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady));
                Assert.That(outcome.End?.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));
                Continued.Seen("G1", "Ready の要求と、親の撤去で Ready に達しない要求が決着");
                Assert.That(removed.Instance!.Sequence, Is.Not.EqualTo(request.Instance.Sequence));
                var phases = sink.Records.Where(row => row.Name == TelemetryStartType.ScenePhase &&
                    row.Payload.InstanceSequence == removed.Instance.Sequence).ToArray();
                Continued.Replaced("telemetry: PreUnloading の span", phases.Any(row => row.Payload.Stage == "PreUnloading"), true, false);
                var initializing = string.Join(",", phases.Where(row => row.Payload.Stage == "Initializing").Select(row =>
                    row.Payload.StreamingStats.DirectorObservationId.HasValue + "/" + row.Payload.StreamingStats.ObservationMicroseconds.HasValue));
                Continued.Replaced("telemetry: Initializing の span に印が無い", initializing, "False/False", "");
            }
            finally
            {
                onLoaded.TrySetResult();
                onStabled.TrySetResult();
                viewInRelease.TrySetResult();
                director.RootObjectsFactory = null;
                if (viewRoot != null) UnityEngine.Object.DestroyImmediate(viewRoot);
                Factory.OnCreated = null;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = original;
            }
        });
    }
}
