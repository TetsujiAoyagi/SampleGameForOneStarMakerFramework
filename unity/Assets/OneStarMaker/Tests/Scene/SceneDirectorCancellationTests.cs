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
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>キャンセル・LoadCts・ペンディングアンロード テスト。</summary>
    [TestFixture]
    public class SceneDirectorCancellationTests : SceneDirectorTestBase
    {
        [UnityTest]
        public IEnumerator RemoveInWindow_CancelsLoadAndEndsEveryRequest()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var started = new UniTaskCompletionSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                Factory.OnCreated = scene => scene.PreLoadAction = async ct =>
                {
                    started.TrySetResult();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
                var first = director.Add("TestScene");
                await started.Task;
                var joined = director.Add("TestScene");
                await director.Remove("TestScene");
                Assert.AreEqual(SceneEndReason.Removed, (await NotReadyAsync(first)).End.Reason);
                Assert.AreEqual(SceneEndReason.Removed, (await NotReadyAsync(joined)).End.Reason);
                await LoadFlowFinished(first);
                var records = sink.Records;
                Assert.AreEqual(1, records.Count(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.Stage == "Canceled" && !r.IsSuccess));
                Assert.AreEqual(1, records.Count(r => r.Name == TelemetryStartType.SceneLoad));
                Assert.AreEqual(1, records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "CancelRequested"));
                var phases = records.Where(r => r.Name == TelemetryStartType.ScenePhase).Select(r => r.Payload.Stage).ToArray();
                CollectionAssert.Contains(phases, "LoadCanceled");
                Assert.AreEqual("AfterUnloading", phases[phases.Length - 1]);
            }
            finally { AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });

        [UnityTest]
        public IEnumerator CancelCallbackFailure_LoggedOnce_UnloadCompletes()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var sink = new FakeTelemetrySink();
            var original = AppTelemetry.Level;
            var started = new UniTaskCompletionSource();
            var release = new UniTaskCompletionSource();
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);
                Factory.OnCreated = scene => scene.PreLoadAction = async ct =>
                {
                    using var registration = ct.Register(() => throw new InvalidOperationException("callback failure"));
                    started.TrySetResult();
                    await release.Task;
                    ct.ThrowIfCancellationRequested();
                };
                var add = director.Add("TestScene");
                await started.Task;
                // SS-2 AC5: 取消の callback の例外は片付けの例外。1 回記録して進み、Remove は正常に戻る（PreLoad の決着の後）。
                LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: cancel callback of TestScene .*callback failure"));
                var unload = director.Remove("TestScene");
                release.TrySetResult();
                await unload;
                Assert.AreEqual(SceneEndReason.Removed, (await NotReadyAsync(add)).End.Reason);
                Assert.AreEqual(0, sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.Stage == "Failed" && !r.IsSuccess));
                Assert.IsFalse(director.ContainsScene("TestScene"));
            }
            finally { release.TrySetResult(); AppTelemetry.RemoveSink(sink); AppTelemetry.Level = original; }
        });
        // ═══════════════════════════════════════════
        //  外部 ct キャンセル
        // ═══════════════════════════════════════════

        [UnityTest]
        public IEnumerator AddScene_CancelDuringPreLoad_CleansUp() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var cts = new CancellationTokenSource();

            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    cts.Cancel();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };

            var add = director.Add("TestScene", cts.Token);
            try
            {
                await add;
                Assert.Fail("OperationCanceledException が throw されるべき");
            }
            catch (OperationCanceledException)
            {
                // 期待通り
            }

            // 取り下げた要求は片付けを待たずに決着する。
            await add.Instance!.WhenEnded;

            Assert.IsFalse(director.ContainsScene("TestScene"));
            cts.Dispose();
        });

        [UnityTest]
        public IEnumerator AddScene_RemovedDuringPreLoad_IsNotReadyInsteadOfCanceled()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var preLoadStarted = new UniTaskCompletionSource();

            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    preLoadStarted.TrySetResult();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };

            var externalCts = new CancellationTokenSource();
            var addTask = director.Add("TestScene", externalCts.Token);

            await preLoadStarted.Task;

            await director.Remove("TestScene");

            // 要求の token は取り消されていないので、取り下げではなく撤去で終わる。
            Assert.AreEqual(SceneEndReason.Removed, (await NotReadyAsync(addTask)).End.Reason);

            Assert.IsFalse(director.ContainsScene("TestScene"));
            externalCts.Dispose();
        });

        // ═══════════════════════════════════════════
        //  ロード中の Remove（PreLoad の取消と、今の段の戻りを待つ物）
        // ═══════════════════════════════════════════

        [UnityTest]
        public IEnumerator UnloadScene_DuringPreLoadWindow_CancelsViaLoadCts()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var preLoadStarted = new UniTaskCompletionSource();

            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    preLoadStarted.TrySetResult();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };

            var addTask = director.Add("TestScene");
            await preLoadStarted.Task;

            await director.Remove("TestScene");
            Assert.AreEqual(SceneEndReason.Removed, (await NotReadyAsync(addTask)).End.Reason);

            Assert.IsFalse(director.ContainsScene("TestScene"));
        });

        [UnityTest]
        public IEnumerator Remove_WhileUnitySceneLoads_EndsAfterTheRunningStage()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();

            var gate = new UniTaskCompletionSource();
            director.UnitySceneLoadGate = gate;

            var addTask = director.Add("TestScene");

            await UniTask.Yield();
            await UniTask.Yield();

            var removal = director.Remove("TestScene");

            Assert.IsTrue(director.Find("TestScene") is { IsClosing: true }, "Remove した個体はその時に閉じる");
            Assert.IsFalse(removal.IsSettled, "今の段が戻るまで終わらない");

            gate.TrySetResult();
            Assert.AreEqual(SceneEndReason.Removed, (await NotReadyAsync(addTask)).End.Reason);
            Assert.IsFalse((await removal).ReachedReady, "Ready へは進めない");

            Assert.IsFalse(director.ContainsScene("TestScene"));
            Assert.IsFalse(director.Find("TestScene") is { IsClosing: true });
        });

        [UnityTest]
        public IEnumerator PendingUnload_ClearedOnCancelCleanup()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var preLoadStarted = new UniTaskCompletionSource();
            var cts = new CancellationTokenSource();

            var gate = new UniTaskCompletionSource();
            director.UnitySceneLoadGate = gate;

            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    preLoadStarted.TrySetResult();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };

            var addTask = director.Add("TestScene", cts.Token);
            await preLoadStarted.Task;

            cts.Cancel();

            try
            {
                await addTask;
                Assert.Fail("OperationCanceledException が throw されるべき");
            }
            catch (OperationCanceledException)
            {
                // 期待通り
            }

            await addTask.Instance!.WhenEnded;

            Assert.IsFalse(director.Find("TestScene") is { IsClosing: true });
            Assert.IsFalse(director.ContainsScene("TestScene"));
            cts.Dispose();
        });

        [UnityTest]
        public IEnumerator UnloadScene_AfterPreLoadNonCancellationException_DoesNotThrow()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();

            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = _ => throw new InvalidOperationException("PreLoad failure");
            };

            LogAssert.Expect(LogType.Exception, new Regex("PreLoad failure"));
            Assert.AreEqual("PreLoad failure", (await NotReadyAsync(director.Add("TestScene"))).End.Failure?.Message);

            // 非 OCE 例外後は失敗回収が辞書から除去する。
            // Remove は no-op で、同一 identity の再 Add が可能。
            await director.Remove("TestScene");

            Assert.IsFalse(director.ContainsScene("TestScene"),
                "通常例外後の失敗回収で Scene は辞書から除かれるべき");
            Assert.IsFalse(director.Find("TestScene") is { IsClosing: true },
                "失敗の回収の後に撤去が残ってはならない");

            Factory.OnCreated = null;
            await director.Add("TestScene");
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        // ═══════════════════════════════════════════
        //  取り消した PreLoad の片付けが AfterUnLoad を呼ぶことの検証
        // ═══════════════════════════════════════════

        [UnityTest]
        public IEnumerator CleanupCanceledScene_CallsAfterUnLoad() => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();
            var cts = new CancellationTokenSource();

            Factory.OnCreated = scene =>
            {
                scene.PreLoadAction = async ct =>
                {
                    cts.Cancel();
                    await UniTask.WaitUntilCanceled(ct);
                    ct.ThrowIfCancellationRequested();
                };
            };

            var add = director.Add("TestScene", cts.Token);
            try
            {
                await add;
                Assert.Fail("OperationCanceledException が throw されるべき");
            }
            catch (OperationCanceledException)
            {
                // 期待通り
            }

            // 取り下げた要求は片付けを待たずに決着する。
            await add.Instance!.WhenEnded;

            // PreLoad で確保したリソースを解放するため、AfterUnLoad が呼ばれることを検証
            var scene = Factory.GetCreated("TestScene");
            Assert.IsTrue(scene.AfterUnLoadCalled,
                "取り消した個体の片付けは、PreLoad で確保したリソースを解放するため AfterUnLoad を呼ぶべき");
            Assert.IsFalse(director.ContainsScene("TestScene"));
            cts.Dispose();
        });
    }
}
