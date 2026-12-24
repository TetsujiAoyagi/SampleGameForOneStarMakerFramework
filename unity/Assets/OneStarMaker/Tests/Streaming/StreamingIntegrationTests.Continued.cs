#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.Streaming
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public partial class StreamingIntegrationTests
    {
        [UnityTest]
        [Timeout(10000)]
        public IEnumerator PendingUnload_CellStabilizes_ThenAutoUnloads_Continued()
            => Continued.Test(async () =>
        {
            const string targetCell = "Cell_0_0";
            const float loadRadius = 60f;
            const float unloadRadius = 120f;

            var (director, controller, backend, candidates, settings) = CreateHarness(
                2, 1, loadRadius, unloadRadius, maxInFlight: 4);

            var nearFocus = CellCenter(0, 0);
            var farFocus = CellCenter(1, 0) + new Vector3(200f, 0f, 0f);

            var loadGate = new UniTaskCompletionSource();
            director.SceneLoadGates[targetCell] = loadGate;

            await PumpAsync(controller, nearFocus, ticks: 2);
            await WaitForSceneStateAsync(director, targetCell, SceneState.Loading);

            Assert.IsFalse(
                backend.IsLoaded(targetCell),
                "Stable 未到達（Loading 中）のセルは IsLoaded で false を返すべき。");

            await PumpAsync(controller, farFocus, ticks: 2);

            Continued.Replaced("PoNR 通過後に desired から外れたセルは保留アンロードへ登録されるべき。", director.HasPendingUnload(targetCell), true, false);

            var ended = Continued.Clean(director.GetCurrentInstance(targetCell)!.WhenEnded, targetCell).Preserve();
            loadGate.TrySetResult();
            await WaitForConvergenceAsync(controller, backend, candidates, settings, farFocus);

            await WaitForSceneRemovedAsync(director, targetCell);

            Assert.IsFalse(
                director.ContainsScene(targetCell),
                "Stable 到達後、保留アンロードは自動実行されるべき。");
            Assert.IsFalse(
                director.HasPendingUnload(targetCell),
                "保留アンロード実行後、ペンディングはクリアされるべき。");
            Assert.IsFalse(
                backend.IsLoaded(targetCell),
                "アンロード完了後、IsLoaded は false であるべき。");
            Continued.Replaced("対象のセルの終わり", (await ended).ReachedReady, true, false);
            Continued.Seen("G2", "対象のセルの終わりの時点で片付いている");
        });

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry_Continued()
            => Continued.Test(async () =>
        {
            const string cellNear = "Cell_0_0";
            const string cellFar = "Cell_1_0";
            // focus=Cell_0_0 中心: 距離 0 / 100 → desired 2 セル（loadRadius >= 100）
            const float loadRadius = 120f;
            const float unloadRadius = 200f;

            var (director, controller, backend, candidates, settings) = CreateHarness(
                2, 1, loadRadius, unloadRadius, maxInFlight: 4);

            var nearFocus = CellCenter(0, 0);
            var farFocus = nearFocus + new Vector3(500f, 0f, 0f);

            var sink = new FakeTelemetrySink();
            var originalLevel = AppTelemetry.Level;

            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);

                await WaitForConvergenceAsync(controller, backend, candidates, settings, nearFocus);

                Assert.AreEqual(
                    0, director.LastLoadPriorities[cellNear],
                    "距離が近いセルは priority 0 であるべき");
                Assert.AreEqual(
                    1, director.LastLoadPriorities[cellFar],
                    "距離が遠いセルは priority 1 であるべき");

                var loadRecord = FindRecord(sink.Records, TelemetryStartType.SceneLoad);
                Continued.Replaced("telemetry: SceneLoad の span が在る", loadRecord != null, true, false);

                foreach (var record in sink.Records)
                {
                    if (record.Name == TelemetryStartType.SceneLoad)
                    {
                        Assert.AreEqual(
                            TelemetryLevel.Verbose, record.Level,
                            "SceneLoad スパンは Verbose で出力されるべき");
                    }
                }

                var nearEnded = Continued.Clean(director.GetCurrentInstance(cellNear)!.WhenEnded, cellNear).Preserve();
                var farEnded = Continued.Clean(director.GetCurrentInstance(cellFar)!.WhenEnded, cellFar).Preserve();
                await WaitForConvergenceAsync(controller, backend, candidates, settings, farFocus);

                await WaitForSceneRemovedAsync(director, cellNear);
                await WaitForSceneRemovedAsync(director, cellFar);

                Assert.IsFalse(director.ContainsScene(cellNear));
                Assert.IsFalse(director.ContainsScene(cellFar));
                await nearEnded;
                await farEnded;
                Continued.Seen("G2", "2 つのセルの終わりの時点で片付いている");

                var unloadRecord = FindRecord(sink.Records, TelemetryStartType.SceneUnload);
                Continued.Replaced("telemetry: SceneUnload の span", unloadRecord == null ? "none" : unloadRecord.Value.Level.ToString(), "Verbose", "none");

                foreach (var record in sink.Records)
                {
                    if (record.Name == TelemetryStartType.SceneUnload)
                    {
                        Assert.AreEqual(
                            TelemetryLevel.Verbose, record.Level,
                            "SceneUnload スパンは Verbose で出力されるべき");
                    }
                }
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = originalLevel;
            }
        });
    }
}
