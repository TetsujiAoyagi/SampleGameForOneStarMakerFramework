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
    public partial class SceneDirectorCancellationTests : SceneDirectorTestBase
    {
        [UnityTest]
        public IEnumerator UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest()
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
                var first = director.AddScene("TestScene", null, CancellationToken.None);
                await started.Task;
                var joined = director.AddScene("TestScene", null, CancellationToken.None);
                await director.UnloadScene("TestScene");
                await UniTask.WhenAll(first, joined);
                var records = sink.Records;
                Assert.AreEqual(1, records.Count(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.Stage == "Canceled" && !r.IsSuccess));
                Assert.AreEqual(1, records.Count(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.Stage == "Joined" && !r.IsSuccess));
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
                var add = director.AddScene("TestScene", null, CancellationToken.None);
                await started.Task;
                // SS-2 AC5: 取消の callback の例外は片付けの例外。1 回記録して進み、Unload は正常に戻る（PreLoad の決着の後）。
                LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: cancel callback of TestScene .*callback failure"));
                var unload = director.UnloadScene("TestScene").Preserve();
                release.TrySetResult();
                await unload;
                await add;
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

            try
            {
                await director.AddScene("TestScene", null, cts.Token);
                Assert.Fail("OperationCanceledException が throw されるべき");
            }
            catch (OperationCanceledException)
            {
                // 期待通り
            }

            Assert.IsFalse(director.ContainsScene("TestScene"));
            cts.Dispose();
        });

        [UnityTest]
        public IEnumerator AddScene_CancelDuringPreLoad_NoThrowIfUnloadSceneCanceled()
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
            var addTask = director.AddScene("TestScene", null, externalCts.Token);

            await preLoadStarted.Task;

            // UnloadScene → LoadCts.Cancel()
            await director.UnloadScene("TestScene");

            // 外部 ct はキャンセルされていないので例外は飲み込まれる
            await addTask;

            Assert.IsFalse(director.ContainsScene("TestScene"));
            externalCts.Dispose();
        });

        // ═══════════════════════════════════════════
        //  UnloadScene during loading (LoadCts / pending)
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

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);
            await preLoadStarted.Task;

            await director.UnloadScene("TestScene");
            await addTask;

            Assert.IsFalse(director.ContainsScene("TestScene"));
        });

        [UnityTest]
        public IEnumerator UnloadScene_AfterPNR_RegistersPendingUnload()
            => UniTask.ToCoroutine(async () =>
        {
            var director = SetupSingleScene();

            var gate = new UniTaskCompletionSource();
            director.UnitySceneLoadGate = gate;

            var addTask = director.AddScene("TestScene", null, CancellationToken.None);

            await UniTask.Yield();
            await UniTask.Yield();

            await director.UnloadScene("TestScene");

            Assert.IsTrue(director.HasPendingUnload("TestScene"),
                "PNR 通過後の UnloadScene はペンディングに登録されるべき");

            gate.TrySetResult();
            await addTask;

            Assert.IsFalse(director.ContainsScene("TestScene"),
                "ペンディングアンロードは Stable 到達後に自動実行されるべき");
            Assert.IsFalse(director.HasPendingUnload("TestScene"),
                "ペンディングは実行後にクリアされるべき");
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

            var addTask = director.AddScene("TestScene", null, cts.Token);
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

            Assert.IsFalse(director.HasPendingUnload("TestScene"));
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

            try
            {
                await director.AddScene("TestScene", null, CancellationToken.None);
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException)
            {
                // 期待通り
            }

            // 非 OCE 例外後は失敗回収が辞書から除去する。
            // UnloadScene は no-op で、同一 identity の再 Add が可能。
            await director.UnloadScene("TestScene");

            Assert.IsFalse(director.ContainsScene("TestScene"),
                "通常例外後の失敗回収で Scene は辞書から除かれるべき");
            Assert.IsFalse(director.HasPendingUnload("TestScene"),
                "失敗回収後に保留アンロードが残ってはならない");

            Factory.OnCreated = null;
            await director.AddScene("TestScene", null, CancellationToken.None);
            Assert.AreEqual(SceneState.Stable, director.GetSceneState("TestScene"));
        });

        // ═══════════════════════════════════════════
        //  CleanupCanceledScene が AfterUnLoad を呼ぶことの検証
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

            try
            {
                await director.AddScene("TestScene", null, cts.Token);
                Assert.Fail("OperationCanceledException が throw されるべき");
            }
            catch (OperationCanceledException)
            {
                // 期待通り
            }

            // PreLoad で確保したリソースを解放するため、AfterUnLoad が呼ばれることを検証
            var scene = Factory.GetCreated("TestScene");
            Assert.IsTrue(scene.AfterUnLoadCalled,
                "CleanupCanceledScene は PreLoad で確保したリソースを解放するため AfterUnLoad を呼ぶべき");
            Assert.IsFalse(director.ContainsScene("TestScene"));
            cts.Dispose();
        });
    }
}
