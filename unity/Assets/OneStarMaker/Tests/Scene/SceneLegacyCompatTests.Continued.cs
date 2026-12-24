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
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneLegacyCompatTests
    {
        [UnityTest]
        public IEnumerator PendingInstance_AfterTaskAndHideRunAfterRemovalStarts_Continued()
            => Continued.Test(async () =>
        {
            var display = new ObservingDisplay();
            BuildTree(display, ("Solo", null, LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["Solo"] = gate;
            ISceneInstance? instance = null;
            bool RemovalStarted() => instance!.IsClosing && (Director.HasUnloadClaim("Solo") || !Director.ContainsScene("Solo"));
            bool? startedAtTask = null;
            display.OnHide = () => display.StartedAtHide = RemovalStarted();

            var legacy = Director.AddScene(
                "Solo",
                () =>
                {
                    startedAtTask = RemovalStarted();
                    return UniTask.CompletedTask;
                },
                CancellationToken.None,
                loadingDisplay: LoadingDisplayType.BlackScreen);
            await WaitAsync("pending loading", () => StateIs("Solo", SceneState.Loading));
            instance = Director.GetCurrentInstance("Solo");
            var ended = Continued.Clean(instance!.WhenEnded, "Solo").Preserve();
            await Within(Director.UnloadScene("Solo"));
            Continued.Replaced("the Unload is deferred", Director.HasPendingUnload("Solo"), true, false);
            gate.TrySetResult();
            await Within(legacy);
            Continued.Seen("G1", "旧い Add が戻る");

            Continued.Replaced("afterOnLoadedTask runs after the removal started", startedAtTask, true, null);
            Assert.That(display.StartedAtHide, Is.True, "Hide runs after the removal started");
            Assert.That(instance!.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "the legacy Add returns after Ended");
            Assert.That(Director.ContainsScene("Solo"), Is.False);
            await ended;
            Continued.Seen("G2", "個体の終わりで片付いている");
        });

        [UnityTest]
        public IEnumerator UnloadDuringAncestorLoad_CancelsInWindow_Continued()
            => Continued.Test(async () =>
        {
            BuildTree(("World", null, LoadType.OnDemand), ("Cell", "World", LoadType.OnDemand));
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates["World"] = gate;
            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                var legacy = Director.AddScene("Cell", null, CancellationToken.None);
                await WaitAsync("D2b ancestor loading", Continued.Or(() => StateIs("World", SceneState.Loading) && Director.ContainsScene("Cell"),
                    () => StateIs("World", SceneState.Loading) && Continued.NotStarted(((IScenes)Director).Find("Cell"))));
                // 祖先は需要が無くなると Ready の後に外れるので、外れる前に個体を捕まえておく。
                var world = Director.GetCurrentInstance("World");
                Continued.Premise("Cell が、World のロード中に始まっている", Director.ContainsScene("Cell"), true, false);
                var worldEnded = Continued.Clean(world!.WhenEnded, "World", "Cell").Preserve();
                var cellEnded = Continued.Clean(((IScenes)Director).Find("Cell")!.WhenEnded, "Cell").Preserve();
                await Within(Director.UnloadScene("Cell"));
                gate.TrySetResult();
                Assert.That(await CaptureAsync(legacy), Is.Null, "D2b: the legacy Add returns normally (canceled in the window)");
                Continued.Seen("G1", "旧い Add が戻る");
                Assert.That(
                    sink.Records.Any(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "CancelRequested"),
                    Is.True,
                    "D2b: the Unload records CancelRequested");
                Assert.That(CountEvents("Added:Cell"), Is.EqualTo(0), "D2b: the target does not reach Stable");
                Continued.Replaced("CountEvents('CancelCleanedUp:Cell')", CountEvents("CancelCleanedUp:Cell"), 1, 0);
                Assert.That(world, Is.Not.Null);
                var worldEnd = await Within(worldEnded);
                Assert.That(worldEnd.Reason, Is.EqualTo(SceneEndReason.Withdrawn), "D2b: the ancestor without demand is removed after Ready");
                await Within(cellEnded);
                Continued.Seen("G2 G4", "Cell と World の終わりで hook の対と実体が片付いている");
                Continued.Replaced("worldEnd.ReachedReady", worldEnd.ReachedReady, true, false);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });
    }
}
