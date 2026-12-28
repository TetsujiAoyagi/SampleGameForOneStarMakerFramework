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

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 実の Director の入口を Off と Verbose で同じ入力で動かし、観測の組立・memory の取得・送出を分けて数える。
    /// 差し替えは既定の処理へ委譲して値を採るだけで、判定は要求が終わってから行う（観測の中の例外は本体が捕まえるため）。
    /// </summary>
    public sealed class SceneTelemetryOffTests : SceneDirectorTestBase
    {
        private const string Identity = "TestScene";

        private static readonly TelemetryLevel[] Levels = { TelemetryLevel.Off, TelemetryLevel.Verbose };

        [UnityTest]
        public IEnumerator OffSkipsObservationAcrossOutcomes()
            => UniTask.ToCoroutine(async () =>
        {
            var level = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                foreach (var current in Levels)
                {
                    await CheckNormalCancelAndFailure(current, sink);
                    await CheckAlreadyActive(current, sink);
                    await CheckJoined(current, sink);
                    await CheckNotManaged(current, sink);
                    await CheckRemoveWhileLoading(current, sink);
                    await CheckImmediateRemove(current, sink);
                    await CheckDeferredRemove(current, sink);
                }

                await ReleaseNormalSpanWhileOff(sink);
                await ReleaseCanceledSpanWhileOff(sink);
                await ReleaseFailedSpanWhileOff(sink);
                await KeepOtherCurrentWhileOff(sink);
                await PreserveDeferredRemoveLevel(sink);
                MeasurePhaseAdapter(sink);
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });

        // ─── 経路ごとの対照 ───

        private async UniTask CheckNormalCancelAndFailure(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            var failure = new InvalidOperationException("fake scene body failed");
            var gate = new UniTaskCompletionSource();
            var entered = new UniTaskCompletionSource();
            AppTelemetry.Level = level;
            spy.Reset();
            try
            {
                // 要求と撤去は観測の終端より先に決着しうるので、手順の終わりと終端の委譲が戻った合図の後に採る。
                var add = director.Add(Identity);
                await add;
                await LoadFlowFinished(add);
                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                await director.Remove(Identity);
                await spy.RemoveFinished;
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.Check(level, "normal", memory: 4, loadSpans: 1, unloadSpans: 1, phases: true);
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Completed");
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "Completed");

                spy.Reset();
                Factory.OnCreated = scene => scene.PreLoadAction = async ct =>
                {
                    entered.TrySetResult();
                    await gate.Task;
                    ct.ThrowIfCancellationRequested();
                };
                var canceled = director.Add(Identity);
                await entered.Task;
                var removal = director.Remove(Identity);
                gate.TrySetResult();
                Assert.That((await NotReadyAsync(canceled)).End.Reason, Is.EqualTo(SceneEndReason.Removed));
                await removal;
                await LoadFlowFinished(canceled);
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.Check(level, "cancel", memory: 2, loadSpans: 1, unloadRequests: 1, phases: true);
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Canceled");
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "CancelRequested");

                spy.Reset();
                Factory.OnCreated = scene => scene.LoadedAction = _ => UniTask.FromException(failure);
                LogAssert.Expect(LogType.Exception, new Regex("fake scene body failed"));
                var failed = director.Add(Identity);
                Assert.That((await NotReadyAsync(failed)).End.Failure, Is.SameAs(failure));
                await LoadFlowFinished(failed);
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.Check(level, "exception", memory: 2, loadSpans: 1, phases: true);
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Failed");
            }
            finally
            {
                gate.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask CheckAlreadyActive(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            AppTelemetry.Level = level;
            try
            {
                var first = director.Add(Identity);
                await first;
                await LoadFlowFinished(first);
                spy.Reset();

                var again = director.Add(Identity);
                Assert.That(again.Status, Is.EqualTo(SceneRequestStatus.Ready), "an active scene is not awaited");
                await again;

                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                spy.Check(level, "already active");
            }
            finally { director.Dispose(); }
        }

        private async UniTask CheckJoined(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            var gate = new UniTaskCompletionSource();
            director.SceneLoadGates[Identity] = gate;
            AppTelemetry.Level = level;
            spy.Reset();
            try
            {
                var first = director.Add(Identity);
                Assert.That(director.UnitySceneLoadCallCounts[Identity], Is.EqualTo(1));
                var joined = director.Add(Identity);
                gate.TrySetResult();
                await first;
                await joined;
                await LoadFlowFinished(first);

                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                Assert.That(director.UnitySceneLoadCallCounts[Identity], Is.EqualTo(1));
                spy.Check(level, "joined", memory: 2, loadSpans: 1, phases: true);
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Completed");
            }
            finally
            {
                gate.TrySetResult();
                director.Dispose();
            }
        }

        private async UniTask CheckNotManaged(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            AppTelemetry.Level = level;
            spy.Reset();
            try
            {
                await director.Remove("Unregistered");

                spy.Check(level, "not managed");
            }
            finally { director.Dispose(); }
        }

        private async UniTask CheckRemoveWhileLoading(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            var gate = new UniTaskCompletionSource();
            director.SceneLoadGates[Identity] = gate;
            AppTelemetry.Level = level;
            try
            {
                var add = director.Add(Identity);
                Assert.That(director.UnitySceneLoadCallCounts[Identity], Is.EqualTo(1));

                spy.Reset();
                var first = director.Remove(Identity);
                Assert.That(director.Find(Identity) is { IsClosing: true }, Is.True);
                spy.Check(level, "remove while loading", memory: 1); // 撤去の span の始まり。行は終わりに書く。

                spy.Reset();
                var second = director.Remove(Identity);
                spy.Check(level, "joined", unloadRequests: 1);
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "AlreadyUnloading");

                gate.TrySetResult();
                await NotReadyAsync(add);
                await first;
                await second;
                await LoadFlowFinished(add);
                await spy.RemoveFinished;
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "Completed");
                Assert.That(director.ContainsScene(Identity), Is.False);
            }
            finally
            {
                gate.TrySetResult();
                director.Dispose();
            }
        }

        private async UniTask CheckImmediateRemove(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var scenes = (IScenes)director;
            var spy = new Spy(director, sink);
            AppTelemetry.Level = level;
            spy.Reset();
            try
            {
                var instance = await scenes.Add(Identity);
                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                // SceneLoad の span は、要求の決着より先に終わる。
                spy.Check(level, "new entry add", memory: 2, loadSpans: 1, phases: true);
                spy.CheckRow(level, TelemetryStartType.SceneLoad, "Completed", instance.Sequence);

                spy.Reset();
                var removal = scenes.Remove(instance);
                // Ended は観測の終端より先に決着しうるので、終端の委譲が戻った合図の後に採る。
                var finished = await spy.RemoveFinished;
                var end = await removal;

                Assert.That(finished, Is.SameAs(instance));
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(director.ContainsScene(Identity), Is.False);
                Assert.That(spy.RemoveCalls, Is.EqualTo(1));
                spy.Check(level, "immediate remove", memory: 2, unloadSpans: 1, phases: true);
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "Completed", instance.Sequence);
            }
            finally { director.Dispose(); }
        }

        /// <summary>
        /// 保留した Remove を、受理から撤去の終端まで同じ水準で通す。Off のまま撤去が始まる時に memory を先に読まない事を見る。
        /// 受理の時に Off で、撤去の前に有効へ戻す経路は <see cref="PreserveDeferredRemoveLevel"/> が見る。
        /// </summary>
        private async UniTask CheckDeferredRemove(TelemetryLevel level, FakeTelemetrySink sink)
        {
            var director = SetupParentChild(); // 遅れるのは、親の Ready を待つ必須の子への Remove だけ。
            var scenes = (IScenes)director;
            var spy = new Spy(director, sink);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "Parent")
                {
                    scene.StabledAction = () =>
                    {
                        entered.TrySetResult();
                        return release.Task;
                    };
                }
            };
            try
            {
                // Add は常に Off で始める。ロードの span が無いので、撤去と重なって終わるロードの観測が数に混ざらない。
                AppTelemetry.Level = TelemetryLevel.Off;
                scenes.Add("Parent");
                await entered.Task;
                var instance = scenes.Find("Child")!;
                Assert.That(instance.HasReachedReady, Is.True);

                AppTelemetry.Level = level;
                spy.Reset();
                var removal = scenes.Remove(instance, options: new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose });
                Assert.That(((SceneInstance)instance).RemoveTelemetryLevel, Is.EqualTo(TelemetryLevel.Verbose));
                Assert.That(spy.RemoveCalls, Is.Zero, "the removal waits for the parent's Ready");
                spy.Check(level, "deferred remove accepted", unloadRequests: 1);
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "Deferred", instance.Sequence);

                spy.Reset();
                release.TrySetResult();
                var finished = await spy.RemoveFinished;
                var end = await removal;

                Assert.That(finished, Is.SameAs(instance));
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(end.ReachedReady, Is.True);
                Assert.That(director.ContainsScene("Child"), Is.False);
                Assert.That(spy.RemoveCalls, Is.EqualTo(1));
                spy.Check(level, "deferred remove", memory: 2, unloadSpans: 1, phases: true);
                spy.CheckRow(level, TelemetryStartType.SceneUnload, "Completed", instance.Sequence);
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask PreserveDeferredRemoveLevel(FakeTelemetrySink sink)
        {
            var director = SetupParentChild(); // 遅れるのは、親の Ready を待つ必須の子への Remove だけ。
            var scenes = (IScenes)director;
            var spy = new Spy(director, sink);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "Parent")
                {
                    scene.StabledAction = () =>
                    {
                        entered.TrySetResult();
                        return release.Task;
                    };
                }
            };
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                scenes.Add("Parent");
                await entered.Task;
                var instance = scenes.Find("Child")!;
                Assert.That(instance.HasReachedReady, Is.True);

                spy.Reset();
                AppTelemetry.Level = TelemetryLevel.Off;
                var removal = scenes.Remove(instance, options: new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose });
                spy.Check(TelemetryLevel.Off, "deferred remove while off");
                var deferred = (SceneInstance)instance;
                Assert.That(deferred.RemoveTelemetryLevel, Is.EqualTo(TelemetryLevel.Verbose));

                AppTelemetry.Level = TelemetryLevel.Verbose;
                release.TrySetResult();
                var finished = await spy.RemoveFinished;
                var end = await removal;
                Assert.That(finished, Is.SameAs(instance));
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
                Assert.That(end.ReachedReady, Is.True);
                Assert.That(director.ContainsScene("Child"), Is.False);
                Assert.That(spy.RemoveCalls, Is.EqualTo(1));
                Assert.That(spy.UnloadSpans, Is.EqualTo(1));
                var row = sink.Records.Single(record => record.Name == TelemetryStartType.SceneUnload &&
                    record.Payload.Stage == "Completed");
                Assert.That(row.Payload.InstanceSequence, Is.EqualTo(instance.Sequence));
                Assert.That(row.Level, Is.EqualTo(TelemetryLevel.Verbose));
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        // ─── 開始済みの span を Off で閉じる ───

        private async UniTask ReleaseNormalSpanWhileOff(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.LoadedAction = _ =>
            {
                entered.TrySetResult();
                return release.Task;
            };
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                spy.Reset();
                var add = director.Add(Identity);
                await entered.Task;
                var started = spy.TakeStarted("normal");

                AppTelemetry.Level = TelemetryLevel.Off;
                release.TrySetResult();
                await add;
                await LoadFlowFinished(add);

                Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));
                spy.CheckReleased("normal", started, success: true);
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask ReleaseCanceledSpanWhileOff(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.PreLoadAction = async ct =>
            {
                entered.TrySetResult();
                await release.Task;
                ct.ThrowIfCancellationRequested();
            };
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                spy.Reset();
                var add = director.Add(Identity);
                await entered.Task;
                var started = spy.TakeStarted("cancel");

                AppTelemetry.Level = TelemetryLevel.Off;
                var removal = director.Remove(Identity);
                release.TrySetResult();
                Assert.That((await NotReadyAsync(add)).End.Reason, Is.EqualTo(SceneEndReason.Removed));
                await removal;
                await LoadFlowFinished(add);

                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.CheckReleased("cancel", started, success: false);
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private async UniTask ReleaseFailedSpanWhileOff(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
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
                var started = spy.TakeStarted("exception");

                LogAssert.Expect(LogType.Exception, new Regex("s94c in-flight body fault"));
                AppTelemetry.Level = TelemetryLevel.Off;
                release.TrySetResult();
                // 要求は手順の finally より先に決着しうるので、終端の委譲が戻った合図も待つ。
                await spy.SpanFinished;
                var outcome = await request.Outcome;

                Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady));
                Assert.That(outcome.End?.Reason, Is.EqualTo(SceneEndReason.Failed));
                Assert.That(outcome.End?.Failure, Is.SameAs(failure));
                Assert.That(director.ContainsScene(Identity), Is.False);
                spy.CheckReleased("exception", started, success: false);
            }
            finally
            {
                release.TrySetResult();
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        /// <summary>対象でない span が current の時は、対象を閉じても current を消さない。</summary>
        private async UniTask KeepOtherCurrentWhileOff(FakeTelemetrySink sink)
        {
            var director = SetupSingleScene();
            var spy = new Spy(director, sink);
            var entered = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            TelemetrySpan? other = null;
            Factory.OnCreated = scene => scene.LoadedAction = _ =>
            {
                entered.TrySetResult();
                return release.Task;
            };
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                spy.Reset();
                var add = director.Add(Identity);
                await entered.Task;
                var started = spy.TakeStarted("other current");
                other = AppTelemetry.StartSpan(TelemetryStartType.AppStartup, null);

                AppTelemetry.Level = TelemetryLevel.Off;
                release.TrySetResult();
                await add;
                await LoadFlowFinished(add);

                var closing = spy.Closings.Single();
                Assert.That(closing.Target, Is.EqualTo(started));
                Assert.That(closing.Before, Is.EqualTo(other!.Value.SpanId));
                Assert.That(closing.After, Is.EqualTo(other.Value.SpanId), "another current span is not cleared");
                spy.CheckNothingObserved("other current");
            }
            finally
            {
                release.TrySetResult();
                AppTelemetry.FinishSpan(other, default);
                Factory.OnCreated = null;
                director.Dispose();
            }
        }

        private static void MeasurePhaseAdapter(FakeTelemetrySink sink)
        {
            var observer = new SceneTelemetry(new SceneTelemetry.Builders(), Identity, 1, 1);
            var elapsed = new long[3, 5];
            string[] labels = { "control", "Off", "Verbose" };
            int phaseTransitions = 0;
            void Run(int mode)
            {
                AppTelemetry.Level = mode == 2 ? TelemetryLevel.Verbose : TelemetryLevel.Off;
                for (int i = 0; i < 240; i++)
                {
                    phaseTransitions++;
                    if (mode != 0) observer.OnPhaseEnded(SceneState.Initializing, 1, SceneState.Stable);
                }
            }

            for (int mode = 0; mode < 3; mode++) Run(mode);
            for (int repeat = 0; repeat < 5; repeat++)
            for (int offset = 0; offset < 3; offset++)
            {
                int mode = (repeat + offset) % 3;
                long start = Stopwatch.GetTimestamp();
                Run(mode);
                elapsed[mode, repeat] = Stopwatch.GetTimestamp() - start;
            }

            for (int mode = 0; mode < labels.Length; mode++)
            {
                sink.ClearRecords();
                Run(mode);
                var ticks = Enumerable.Range(0, 5).Select(repeat => elapsed[mode, repeat]).ToArray();
                TestContext.WriteLine($"Scene phase adapter {labels[mode]}: ticks [{string.Join(", ", ticks)}], " +
                    $"median {ticks.OrderBy(value => value).ElementAt(2)}, records {sink.Records.Count}; frequency {Stopwatch.Frequency} Hz; Mono bytes unavailable.");
            }
            Assert.That(phaseTransitions, Is.EqualTo(240 * (3 + 15 + 3)));
        }

        /// <summary>span の終端で採った値。Before と After は、実の FinishSpan の直前と直後に同じ文脈で読んだ current。</summary>
        private readonly struct Closing
        {
            public readonly long? Target;
            public readonly bool Success;
            public readonly long? Before;
            public readonly long? After;

            public Closing(long? target, bool success, long? before, long? after)
            {
                Target = target;
                Success = success;
                Before = before;
                After = after;
            }
        }

        /// <summary>Director の差し替え口を、既定の処理へ委譲して数える物に替える。ここでは判定しない。</summary>
        private sealed class Spy
        {
            private readonly FakeTelemetrySink _sink;
            private readonly List<long?> _memoryCurrents = new();
            private int _memory;
            private int _phases;
            private int _unloadRequests;
            private int _sceneRequests;
            private int _records;
            private int _loadSpans;
            private UniTaskCompletionSource<ISceneInstance> _removeFinished = new();
            private UniTaskCompletionSource _spanFinished = new();

            public Spy(SceneDirector director, FakeTelemetrySink sink)
            {
                _sink = sink;
                var builders = director.TelemetryBuilders;
                var memory = director.CaptureTelemetryMemory;
                director.CaptureTelemetryMemory = () =>
                {
                    _memory++;
                    _memoryCurrents.Add(AppTelemetry.CurrentSpanId);
                    return memory();
                };
                var phase = builders.Phase;
                builders.Phase = (identity, sequence, directorId, state, ticks, next) =>
                {
                    _phases++;
                    return phase(identity, sequence, directorId, state, ticks, next);
                };
                var unloadRequest = builders.UnloadRequest;
                builders.UnloadRequest = outcome =>
                {
                    _unloadRequests++;
                    return unloadRequest(outcome);
                };
                var request = builders.Request;
                builders.Request = (identity, sequence, directorId, outcome, start) =>
                {
                    _sceneRequests++;
                    return request(identity, sequence, directorId, outcome, start);
                };
                var record = builders.Record;
                builders.Record = (TelemetryStartType name, string identity, in SceneTelemetry.Observation observation,
                    bool success, TelemetryLevel level, long sequence) =>
                {
                    _records++;
                    return record(name, identity, observation, success, level, sequence);
                };
                var loadSpan = builders.LoadSpan;
                builders.LoadSpan = (in Runtime.RuntimeTelemetryMemorySnapshot before, in Runtime.RuntimeTelemetryMemorySnapshot after,
                    string identity, SceneLoadOutcome outcome, long sequence) =>
                {
                    _loadSpans++;
                    return loadSpan(before, after, identity, outcome, sequence);
                };
                var unloadSpan = builders.UnloadSpan;
                builders.UnloadSpan = (in Runtime.RuntimeTelemetryMemorySnapshot before, in Runtime.RuntimeTelemetryMemorySnapshot after,
                    string identity, SceneUnloadOutcome outcome, long sequence) =>
                {
                    UnloadSpans++;
                    return unloadSpan(before, after, identity, outcome, sequence);
                };
                var finish = builders.FinishSpan;
                builders.FinishSpan = (in TelemetrySpan? span, in Metadata metadata, bool success, TelemetryLevel level,
                    TelemetryTagType? tags, in TelemetryPayload payload) =>
                {
                    var before = AppTelemetry.CurrentSpanId;
                    var elapsed = finish(span, metadata, success, level, tags, payload);
                    Closings.Add(new Closing(span?.SpanId, success, before, AppTelemetry.CurrentSpanId));
                    _spanFinished.TrySetResult();
                    return elapsed;
                };
                var finishRemove = director.FinishRemoveTelemetry;
                director.FinishRemoveTelemetry = (span, before, instance, success) =>
                {
                    finishRemove(span, before, instance, success);
                    RemoveCalls++;
                    _removeFinished.TrySetResult(instance);
                };
            }

            public List<Closing> Closings { get; } = new();

            public int UnloadSpans { get; private set; }

            public int RemoveCalls { get; private set; }

            public UniTask<ISceneInstance> RemoveFinished => _removeFinished.Task;

            public UniTask SpanFinished => _spanFinished.Task;

            public void Reset()
            {
                _memory = _phases = _unloadRequests = _sceneRequests = _records = _loadSpans = 0;
                UnloadSpans = RemoveCalls = 0;
                _memoryCurrents.Clear();
                Closings.Clear();
                _removeFinished = new UniTaskCompletionSource<ISceneInstance>();
                _spanFinished = new UniTaskCompletionSource();
                _sink.ClearRecords();
            }

            /// <summary>Off なら観測の処理が全部 0、Verbose なら経路の回数どおりで、数えた組立と送出が一致する。</summary>
            public void Check(TelemetryLevel level, string path, int memory = 0, int loadSpans = 0, int unloadSpans = 0,
                int unloadRequests = 0, bool phases = false)
            {
                if (level == TelemetryLevel.Off)
                {
                    CheckNothingObserved(path);
                    Assert.That(Closings, Is.Empty, path + ": no span started");
                    return;
                }

                Assert.That(_memory, Is.EqualTo(memory), path + ": memory");
                Assert.That(_loadSpans, Is.EqualTo(loadSpans), path + ": load span values");
                Assert.That(UnloadSpans, Is.EqualTo(unloadSpans), path + ": unload span values");
                Assert.That(_unloadRequests, Is.EqualTo(unloadRequests), path + ": unload request values");
                Assert.That(_phases, phases ? Is.GreaterThan(0) : (NUnit.Framework.Constraints.IResolveConstraint)Is.Zero, path + ": phases");
                Assert.That(_records, Is.EqualTo(_phases + unloadRequests + _sceneRequests), path + ": records");
                Assert.That(_sink.Records.Count(row => row.Name == TelemetryStartType.SceneRequest),
                    Is.EqualTo(_sceneRequests), path + ": scene request rows");
                Assert.That(Closings, Has.Count.EqualTo(loadSpans + unloadSpans), path + ": finished spans");
                var loadPeriods = _sink.Records.Count(row => row.Name == TelemetryStartType.SceneLoadPeriod);
                Assert.That(_sink.Records.Count, Is.EqualTo(_records + Closings.Count + loadPeriods), path + ": sent rows including SceneLoadPeriod");
                Assert.That(_sink.Records.Count(row => row.Name == TelemetryStartType.ScenePhase), Is.EqualTo(_phases), path + ": phase rows");
            }

            public void CheckNothingObserved(string path)
            {
                Assert.That(_memory, Is.Zero, path + ": memory");
                Assert.That(_phases, Is.Zero, path + ": phases");
                Assert.That(_unloadRequests + _sceneRequests, Is.Zero, path + ": request values");
                Assert.That(_records, Is.Zero, path + ": records");
                Assert.That(_loadSpans + UnloadSpans, Is.Zero, path + ": span values");
                Assert.That(_sink.Records, Is.Empty, path + ": sent rows");
            }

            public void CheckRow(TelemetryLevel level, TelemetryStartType name, string stage, long? sequence = null)
            {
                if (level == TelemetryLevel.Off)
                {
                    return;
                }

                var row = _sink.Records.Single(record => record.Name == name && record.Payload.Stage == stage);
                if (sequence.HasValue)
                {
                    Assert.That(row.Payload.InstanceSequence, Is.EqualTo(sequence.Value), stage + ": instance");
                }
            }

            /// <summary>開始直後の memory の取得（before）が 1 回だけである事を確かめ、その時の current を返して数え直す。</summary>
            public long TakeStarted(string path)
            {
                Assert.That(_memory, Is.EqualTo(1), path + ": before memory");
                Assert.That(_memoryCurrents[0], Is.Not.Null, path + ": the started span is current");
                Assert.That(Closings, Is.Empty, path + ": still in flight");
                var started = _memoryCurrents[0]!.Value;
                Reset();
                return started;
            }

            /// <summary>開始時・終端の直前・閉じた対象が同じ ID で、直後に current が無く、Off の間に何も組み立てていない。</summary>
            public void CheckReleased(string path, long started, bool success)
            {
                Assert.That(Closings, Has.Count.EqualTo(1), path + ": the span is finished once");
                Assert.That(Closings[0].Target, Is.EqualTo(started), path + ": the finished span is the started one");
                Assert.That(Closings[0].Before, Is.EqualTo(started), path + ": it is current just before the finish");
                Assert.That(Closings[0].After, Is.Null, path + ": it is released just after the finish");
                Assert.That(Closings[0].Success, Is.EqualTo(success), path + ": the original result");
                CheckNothingObserved(path);
            }
        }
    }
}
