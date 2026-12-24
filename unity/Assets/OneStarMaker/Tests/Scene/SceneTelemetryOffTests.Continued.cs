#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneTelemetryOffTests
    {
        /// <summary>その stage の記録の数。Off の時は両側とも 0。</summary>
        private static void ReplacedRows(TelemetryLevel level, FakeTelemetrySink sink, TelemetryStartType name, string stage, int control, int candidate)
            => Continued.Replaced("telemetry " + level + ": " + name + "/" + stage,
                sink.Records.Count(record => record.Name == name && record.Payload.Stage == stage),
                level == TelemetryLevel.Off ? 0 : control, level == TelemetryLevel.Off ? 0 : candidate);

        /// <summary>撤去の span の終端を待つ。候補では来ないので、続けて 10 frame 待って来なければ進む。</summary>
        private static async UniTask WaitRemoveSpanAsync(Spy spy, ISceneInstance instance)
        {
            var arrived = Continued.Or(() => spy.RemoveCalls > 0, () => Continued.IsEnded(instance));
            while (!arrived())
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Continued.Replaced("telemetry: 撤去の span の終端の数", spy.RemoveCalls, 1, 0);
        }

        private async UniTask CheckNormalCancelAndFailure_Continued(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            Continued.NextCase();
            var spy = new Spy(director, sink);
            var failure = new InvalidOperationException("fake scene body failed");
            var gate = new UniTaskCompletionSource();
            var entered = new UniTaskCompletionSource();
            AppTelemetry.Level = level;
            spy.Reset();
            try
            {
                await director.AddScene(Identity, null, CancellationToken.None);
                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                await Continued.Clean(director.UnloadScene(Identity), Identity);
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.Check(level, "normal", memory: 4, loadSpans: 1, unloadSpans: 1, phases: Continued.Pick("telemetry: ScenePhase", true, false));
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Completed");
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "Completed");

                spy.Reset();
                Factory.OnCreated = scene => scene.PreLoadAction = async ct =>
                {
                    entered.TrySetResult();
                    await gate.Task;
                    ct.ThrowIfCancellationRequested();
                };
                var canceled = director.AddScene(Identity, null, CancellationToken.None);
                await entered.Task;
                await director.UnloadScene(Identity);
                gate.TrySetResult();
                await canceled;
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.Check(level, "cancel", memory: 2, loadSpans: 1, unloadRequests: 1, phases: Continued.Pick("telemetry: ScenePhase", true, false));
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Canceled");
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "CancelRequested");

                spy.Reset();
                Factory.OnCreated = scene => scene.LoadedAction = _ => UniTask.FromException(failure);
                Exception? actual = null;
                try { await director.AddScene(Identity, null, CancellationToken.None); }
                catch (Exception ex) { actual = ex; }
                Assert.That(actual, Is.SameAs(failure));
                Continued.AssertClean("失敗", Identity);
                Continued.Seen("G1 G2", level + ": 通常・取消・失敗の Add と Unload が決着し、片付いている");
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.Check(level, "exception", memory: 2, loadSpans: 1, phases: Continued.Pick("telemetry: ScenePhase", true, false));
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Failed");
            }
            finally
            {
                gate.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask CheckJoined_Continued(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            Continued.NextCase();
            var spy = new Spy(director, sink);
            var gate = new UniTaskCompletionSource();
            director.SceneLoadGates[Identity] = gate;
            AppTelemetry.Level = level;
            spy.Reset();
            try
            {
                var first = director.AddScene(Identity, null, CancellationToken.None);
                Assert.That(director.UnitySceneLoadCallCounts[Identity], Is.EqualTo(1));
                var joined = director.AddScene(Identity, null, CancellationToken.None);
                gate.TrySetResult();
                await first;
                await joined;

                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                Continued.Seen("G1", level + ": 合流した Add が両方決着");
                Assert.That(director.UnitySceneLoadCallCounts[Identity], Is.EqualTo(1));
                spy.Check(level, "joined", memory: 2, loadSpans: 1, loadRequests: 1, phases: Continued.Pick("telemetry: ScenePhase", true, false));
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Completed");
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Joined");
            }
            finally
            {
                gate.TrySetResult();
                director.Dispose();
            }
        }

        private async UniTask CheckDeferredUnload_Continued(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            Continued.NextCase();
            var spy = new Spy(director, sink);
            var gate = new UniTaskCompletionSource();
            director.SceneLoadGates[Identity] = gate;
            AppTelemetry.Level = level;
            try
            {
                var add = director.AddScene(Identity, null, CancellationToken.None);
                var ended = Continued.Clean(director.GetCurrentInstance(Identity)!.WhenEnded, Identity).Preserve();
                Assert.That(director.UnitySceneLoadCallCounts[Identity], Is.EqualTo(1));

                spy.Reset();
                await director.UnloadScene(Identity);
                Continued.Replaced("director.HasPendingUnload(Identity)", director.HasPendingUnload(Identity), true, false);
                spy.Check(level, "deferred", unloadRequests: 1);
                spy.CheckRow(level, TelemetryStartType.SceneUnload, Continued.Pick("telemetry: 1 回目の Unload の stage", "Deferred", "CancelRequested"));

                spy.Reset();
                await director.UnloadScene(Identity);
                spy.Check(level, "already deferred", unloadRequests: 1);
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "AlreadyDeferred");

                gate.TrySetResult();
                await add;
                Assert.That(director.ContainsScene(Identity), Is.False, "旧い Add が戻った時には外れている");
                await ended;
                Continued.Seen("G1 G2", level + ": ロード中の Unload の後、Add が決着し、個体の終わりの時点で片付いている");
                Assert.That(director.ContainsScene(Identity), Is.False);
            }
            finally
            {
                gate.TrySetResult();
                director.Dispose();
            }
        }

        private async UniTask CheckImmediateRemove_Continued(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            Continued.NextCase();
            var scenes = (IScenes)director;
            var spy = new Spy(director, sink);
            AppTelemetry.Level = level;
            spy.Reset();
            try
            {
                var instance = await scenes.Add(Identity);
                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                // 要求は生成の手順の finally より先に決着しうる。手順の終わりの合図は Off でも出るので、それを待って Add の分を採る。
                var build = ((SceneInstance)instance).Build!.Task;
                var built = Continued.Or(() => build.Status != UniTaskStatus.Pending, () => instance.HasReachedReady);
                while (!built())
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                spy.Check(level, "new entry add", memory: Continued.Pick("telemetry: 新しい Add の memory", 2, 0), loadSpans: Continued.Pick("telemetry: 新しい Add の span", 1, 0), phases: Continued.Pick("telemetry: ScenePhase", true, false));
                ReplacedRows(level, sink, TelemetryStartType.SceneLoad, "Completed", 1, 0);

                spy.Reset();
                var removal = Continued.Clean(scenes.Remove(instance), Identity).Preserve();
                var end = await removal;
                await WaitRemoveSpanAsync(spy, instance);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(director.ContainsScene(Identity), Is.False);
                Continued.Seen("G1 G2", level + ": 新しい Add と Remove が決着し、片付いている");
                spy.Check(level, "immediate remove", memory: Continued.Pick("telemetry: 新しい Remove の memory", 2, 0), unloadSpans: Continued.Pick("telemetry: 新しい Remove の span", 1, 0), phases: Continued.Pick("telemetry: ScenePhase", true, false));
                ReplacedRows(level, sink, TelemetryStartType.SceneUnload, "Completed", 1, 0);
            }
            finally { director.Dispose(); }
        }

        private async UniTask CheckDeferredRemove_Continued(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            Continued.NextCase();
            var scenes = (IScenes)director;
            var spy = new Spy(director, sink);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.StabledAction = () =>
            {
                entered.TrySetResult();
                return release.Task;
            };
            try
            {
                // Add は常に Off で始める。ロードの span が無いので、撤去と重なって終わるロードの観測が数に混ざらない。
                AppTelemetry.Level = TelemetryLevel.Off;
                var add = scenes.Add(Identity);
                await entered.Task;
                var instance = add.Instance!;
                Assert.That(instance.HasReachedReady, Is.False);

                AppTelemetry.Level = level;
                spy.Reset();
                var removal = Continued.Clean(scenes.Remove(instance, options: new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose }), Identity).Preserve();
                Continued.Replaced("((SceneInstance)instance).RemoveTelemetryLevel", ((SceneInstance)instance).RemoveTelemetryLevel, TelemetryLevel.Verbose, null);
                Assert.That(spy.RemoveCalls, Is.Zero, "the removal waits for Ready");
                spy.Check(level, "deferred remove accepted", unloadRequests: Continued.Pick("telemetry: 新しい Remove の受理の記録", 1, 0));
                ReplacedRows(level, sink, TelemetryStartType.SceneUnload, "Deferred", 1, 0);

                spy.Reset();
                release.TrySetResult();
                var end = await removal;
                await WaitRemoveSpanAsync(spy, instance);
                Continued.Replaced("Add の結果", Continued.Kind((await Continued.Catch(add.AsUniTask())).Failure), "none", "NotReady:Removed");
                Continued.Seen("G1 G2", "OnStabled の途中の Remove が決着し、片付いている");

                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Continued.Replaced("end.ReachedReady", end.ReachedReady, true, false);
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.Check(level, "deferred remove", memory: Continued.Pick("telemetry: 遅らせた Remove の memory", 2, 0), unloadSpans: Continued.Pick("telemetry: 遅らせた Remove の span", 1, 0), phases: Continued.Pick("telemetry: ScenePhase", true, false));
                ReplacedRows(level, sink, TelemetryStartType.SceneUnload, "Completed", 1, 0);
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask PreserveDeferredRemoveLevel_Continued(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            Continued.NextCase();
            var scenes = (IScenes)director;
            var spy = new Spy(director, sink);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.StabledAction = () =>
            {
                entered.TrySetResult();
                return release.Task;
            };
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                var add = scenes.Add(Identity);
                await entered.Task;
                var instance = add.Instance!;
                Assert.That(instance.HasReachedReady, Is.False);

                spy.Reset();
                AppTelemetry.Level = TelemetryLevel.Off;
                var removal = Continued.Clean(scenes.Remove(instance, options: new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose }), Identity).Preserve();
                spy.Check(TelemetryLevel.Off, "deferred remove while off");
                var deferred = (SceneInstance)instance;
                Continued.Replaced("deferred.RemoveTelemetryLevel", deferred.RemoveTelemetryLevel, TelemetryLevel.Verbose, null);

                AppTelemetry.Level = TelemetryLevel.Verbose;
                release.TrySetResult();
                var end = await removal;
                await WaitRemoveSpanAsync(spy, instance);
                Continued.Replaced("Add の結果", Continued.Kind((await Continued.Catch(add.AsUniTask())).Failure), "none", "NotReady:Removed");
                Continued.Seen("G1 G2", "OnStabled の途中の Remove が決着し、片付いている");
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Continued.Replaced("end.ReachedReady", end.ReachedReady, true, false);
                Assert.That(director.ContainsScene(Identity), Is.False);
                Continued.Replaced("spy.UnloadSpans", spy.UnloadSpans, 1, 0);
                Continued.Replaced("telemetry: 撤去の span の行", string.Join(",", sink.Records.Where(record => record.Name == TelemetryStartType.SceneUnload
                    && record.Payload.Stage == "Completed").Select(row => (row.Payload.InstanceSequence == instance.Sequence) + "/" + row.Level)), "True/Verbose", "");
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask ReleaseFailedSpanWhileOff_Continued(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            Continued.NextCase();
            var scenes = (IScenes)director;
            var spy = new Spy(director, sink);
            var failure = new InvalidOperationException("s94c in-flight body fault");
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.LoadedAction = async _ =>
            {
                entered.TrySetResult();
                await release.Task;
                throw failure;
            };
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                spy.Reset();
                var request = scenes.Add(Identity);
                await entered.Task;
                var before = spy.Closings.Count;

                LogAssert.Expect(LogType.Exception, new Regex("s94c in-flight body fault"));
                AppTelemetry.Level = TelemetryLevel.Off;
                release.TrySetResult();
                // 要求は手順の finally より先に決着しうるので、終端の委譲が戻った合図も待つ。
                var arrived = Continued.Or(() => spy.Closings.Count > before, () => Continued.IsEnded(request.Instance));
                while (!arrived())
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                var outcome = await request.Outcome;

                Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady));
                Assert.That(outcome.End?.Reason, Is.EqualTo(SceneEndReason.Failed));
                Assert.That(outcome.End?.Failure, Is.SameAs(failure));
                Assert.That(director.ContainsScene(Identity), Is.False);
                Continued.Replaced("telemetry: 閉じた span", string.Join(",", spy.Closings.Select(c => c.Success + "/" + (c.After == null))), "False/True", "");
                Continued.AssertClean("失敗", Identity);
                Continued.Seen("G1 G2", "失敗した Add が決着し、片付いている");
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator OffSkipsObservationAcrossOutcomes_Continued()
            => Continued.Test(async () =>
        {
            var level = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                foreach (var current in Levels)
                {
                    await CheckNormalCancelAndFailure_Continued(current, sink);
                    await CheckAlreadyActive(current, sink);
                    await CheckJoined_Continued(current, sink);
                    await CheckNotManaged(current, sink);
                    await CheckDeferredUnload_Continued(current, sink);
                    await CheckImmediateRemove_Continued(current, sink);
                    await CheckDeferredRemove_Continued(current, sink);
                }

                await ReleaseNormalSpanWhileOff(sink);
                await ReleaseCanceledSpanWhileOff(sink);
                await ReleaseFailedSpanWhileOff_Continued(sink);
                await KeepOtherCurrentWhileOff(sink);
                await PreserveDeferredRemoveLevel_Continued(sink);
                MeasurePhaseAdapter(sink);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });
    }
}
