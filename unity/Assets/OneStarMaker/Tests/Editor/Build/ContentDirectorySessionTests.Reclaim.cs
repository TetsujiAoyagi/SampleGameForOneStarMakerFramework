#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    // session が結果を受け渡した後、呼び手が受け取る前に取消された時の回収を見る。native の結果を先に作っておき、
    // native の呼び出しの中で取消すと、受け渡しは成功し、その直後の検査で取消が見つかる。
    public sealed partial class ContentDirectorySessionTests
    {
        public enum LoadKind { Object, Scene, Instance }

        [Test]
        public async Task ObjectCancelledAfterNativeCompletion_CleansUpOnceAndCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            native.CancelOnLoad = cts;
            var issued = CompleteNative(fixture, LoadKind.Object);
            await ExpectCanceled(StartLoad(session, LoadKind.Object, cts.Token), "AC1");
            AssertCleanups(native, issued, 1, "AC1", "取消の後");

            await CloseWithinFrameLimit(session, "AC1");
            AssertCleanups(native, issued, 1, "AC1", "close の後");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC1] unregister の回数");
            Assert.That(native.ObjectLoads, Is.EqualTo(1), "[AC1] native の load の呼出しの回数");
        }

        [TestCase(LoadKind.Object)]
        [TestCase(LoadKind.Scene)]
        [TestCase(LoadKind.Instance)]
        public async Task CleanupFailureAfterHandoff_IsRetriedByClose(LoadKind kind)
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            native.CancelOnLoad = cts;
            native.FailRelease = true;
            // Scene の 1 回目だけは、待った後に失敗させる。ほかの失敗は、回収が始まる時に出る。
            var unload = kind == LoadKind.Scene ? new UniTaskCompletionSource() : null;
            native.PendingUnload = unload;
            var issued = CompleteNative(fixture, kind);
            var load = StartLoad(session, kind, cts.Token);
            if (unload != null)
            {
                Assert.That(load.IsCompleted, Is.False, "[AC2] unload の終わりより前に呼び手の待ちが終わった");
                unload.TrySetException(new InvalidOperationException("unload fails after waiting"));
            }
            await ExpectCanceled(load, "AC2");
            AssertRetained(session, live: 0, pending: 0, failed: 1, "AC2", "取消の後");
            AssertCleanups(native, issued, 1, "AC2", "取消の後");

            native.PendingUnload = null;
            native.FailUnload = true;
            ContentDirectoryException? failure = null;
            try { await CloseWithinFrameLimit(session, "AC2"); }
            catch (ContentDirectoryException ex) { failure = ex; }
            Assert.That(failure, Is.Not.Null, "[AC2] 回収が失敗したのに close が通った");
            Assert.That(failure!.Code, Is.EqualTo(ContentDirectoryFailureCode.OperationFailed), "[AC2] close の失敗の code");
            AssertRetained(session, live: 0, pending: 0, failed: 1, "AC2", "失敗した close の後");
            AssertCleanups(native, issued, 2, "AC2", "失敗した close の後");
            Assert.That(native.UnregisterCount, Is.Zero, "[AC2] 回収が失敗したまま unregister した");

            native.FailRelease = false;
            native.FailUnload = false;
            await CloseWithinFrameLimit(session, "AC2");
            AssertRetained(session, live: 0, pending: 0, failed: 0, "AC2", "成功した close の後");
            AssertCleanups(native, issued, 3, "AC2", "成功した close の後");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC2] unregister の回数");
        }

        [Test]
        public async Task PendingUnloadAfterHandoff_HoldsTheCallerAndTheClose()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            native.CancelOnLoad = cts;
            var unload = new UniTaskCompletionSource();
            native.PendingUnload = unload;
            var issued = CompleteNative(fixture, LoadKind.Scene);
            var load = StartLoad(session, LoadKind.Scene, cts.Token);
            Assert.That(load.IsCompleted, Is.False, "[AC3] unload の終わりより前に呼び手の待ちが終わった（close の前）");
            AssertRetained(session, live: 1, pending: 1, failed: 0, "AC3", "unload の途中");

            var close = session.CloseAsync().AsTask();
            Assert.That(close.IsCompleted, Is.False, "[AC3] unload の終わりより前に close が終わった");
            Assert.That(load.IsCompleted, Is.False, "[AC3] unload の終わりより前に呼び手の待ちが終わった（close の後）");
            AssertRetained(session, live: 1, pending: 1, failed: 0, "AC3", "close を呼んだ後の unload の途中");
            Assert.That(native.UnregisterCount, Is.Zero, "[AC3] unload の終わりより前に unregister した");

            unload.TrySetResult();
            await ExpectCanceled(load, "AC3");
            await WaitWithinFrameLimit(close, "AC3", "unload の後の close");
            await close;
            AssertRetained(session, live: 0, pending: 0, failed: 0, "AC3", "close の後");
            AssertCleanups(native, issued, 1, "AC3", "close の後");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC3] unregister の回数");
        }

        [Test]
        public async Task PlayStopDoesNotRetryUnloadThatFailedAfterHandoff()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            native.CancelOnLoad = cts;
            native.FailUnload = true;
            CompleteNative(fixture, LoadKind.Scene);
            await ExpectCanceled(StartLoad(session, LoadKind.Scene, cts.Token), "AC4");
            AssertRetained(session, live: 0, pending: 0, failed: 1, "AC4", "取消の後");
            Assert.That(native.UnloadCount, Is.EqualTo(1), "[AC4] 停止の前の unload の回数");

            session.CompletePlayStop();
            // 停止の後に unload を始める実装が、close の失敗ではなく回数の検査で落ちるように、ここで成功へ戻す。
            native.FailUnload = false;
            await CloseWithinFrameLimit(session, "AC4");
            Assert.That(native.UnloadCount, Is.EqualTo(1), "[AC4] 停止の後に unload を始めた");
            AssertRetained(session, live: 0, pending: 0, failed: 0, "AC4", "close の後");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC4] unregister の回数");
        }

        [TestCase(LoadKind.Object)]
        [TestCase(LoadKind.Scene)]
        [TestCase(LoadKind.Instance)]
        public async Task CancelAfterDelivery_LeavesTheResultToTheCaller(LoadKind kind)
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            var issued = CompleteNative(fixture, kind);
            var load = StartLoad(session, kind, cts.Token);
            await WaitWithinFrameLimit(load, "AC5", "成功した load の呼出側の待ち");
            await load;

            cts.Cancel();
            // 実体の回収は破棄の後に frame を待つので、取消の直後だけでなく 1 frame 進めた後も見る。
            for (var frame = 0; frame < 2; frame++)
            {
                AssertCleanups(native, issued, 0, "AC5", "受け取った後の取消の後");
                AssertRetained(session, live: 1, pending: 0, failed: 0, "AC5", "受け取った後の取消の後");
                // GameObject だけを壊して token を残す誤りは、回収の回数にも生存数にも出ない。
                if (issued is FakeInstance delivered)
                    Assert.That(delivered.Instance != null, Is.True, "[AC5] 呼び手が受け取った GameObject が破棄された");
                await UniTask.Yield();
            }

            switch (load)
            {
                case Task<IContentAssetToken> asset: session.Release(asset.Result); break;
                case Task<IContentSceneToken> scene: await session.UnloadSceneAsync(scene.Result); break;
                case Task<IContentInstanceToken> instance: session.Release(instance.Result); break;
            }
            await CloseWithinFrameLimit(session, "AC5");
            AssertCleanups(native, issued, 1, "AC5", "呼び手が返した後");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC5] unregister の回数");
        }

        [Test]
        public async Task SceneCancelledAfterHandoff_ReportsNativeEndBeforeUnload()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            native.CancelOnLoad = cts;
            var events = new List<string>();
            native.OnUnload = () => events.Add("Unload");
            CompleteNative(fixture, LoadKind.Scene);
            var load = new ContentDirectoryAssetBackend(session).LoadSceneAsync("scene", "Full", default, cts.Token, new RecordingObservation(events)).AsTask();
            await ExpectCanceled(load, "AC7");
            await CloseWithinFrameLimit(session, "AC7");
            Assert.That(events, Is.EqualTo(new[] { "NativeStarted", "NativeEnded", "Unload" }), "[AC7] 通知と unload の順と回数");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC7] unregister の回数");
        }

        /// <summary>native の結果を先に完了させ、native が渡す物そのものを返す。</summary>
        private static object CompleteNative(AsyncNativeFixture fixture, LoadKind kind)
        {
            switch (kind)
            {
                case LoadKind.Object:
                    var asset = new FakeAsset(fixture.Texture);
                    fixture.Native.ObjectSource.TrySetResult(asset);
                    return asset;
                case LoadKind.Scene:
                    var scene = new FakeScene();
                    fixture.Native.SceneSource.TrySetResult(scene);
                    return scene;
                default:
                    var instance = fixture.TrackInstance(new FakeInstance());
                    fixture.Native.InstanceSource.TrySetResult(instance);
                    return instance;
            }
        }

        private static Task StartLoad(ContentDirectorySession session, LoadKind kind, CancellationToken ct)
        {
            switch (kind)
            {
                case LoadKind.Object: return session.LoadAssetAsync<Texture2D>("object", "Full", ct).AsTask();
                case LoadKind.Scene: return session.LoadSceneAsync("scene", "Full", default, ct).AsTask();
                default: return session.InstantiateAsync("object", "Full", null, false, ct).AsTask();
            }
        }

        private static async Task CloseWithinFrameLimit(ContentDirectorySession session, string acceptanceId)
        {
            var close = session.CloseAsync().AsTask();
            await WaitWithinFrameLimit(close, acceptanceId, "close");
            await close;
        }

        private static void AssertRetained(ContentDirectorySession session, int live, int pending, int failed, string acceptanceId, string when)
        {
            var retention = Retention(session);
            Assert.That(retention.LiveTokens, Is.EqualTo(live), "[" + acceptanceId + "] " + when + "の生存数");
            Assert.That(retention.PendingOperations, Is.EqualTo(pending), "[" + acceptanceId + "] " + when + "の処理の数");
            Assert.That(retention.FailedCleanups, Is.EqualTo(failed), "[" + acceptanceId + "] " + when + "の失敗した後始末の数");
        }

        // 回数だけでなく対象も見る。再試行が別の物を返しても、回数は合うので。
        private static void AssertCleanups(AsyncNativeDirectory native, object issued, int count, string acceptanceId, string when)
        {
            Assert.That(native.CleanupTargets, Has.Count.EqualTo(count), "[" + acceptanceId + "] " + when + "の回収の累計");
            Assert.That(native.CleanupTargets, Has.All.SameAs(issued), "[" + acceptanceId + "] " + when + "の回収の対象");
        }

        private sealed class RecordingObservation : IContentSceneLoadObservation
        {
            private readonly List<string> _events;
            internal RecordingObservation(List<string> events) => _events = events;
            public void GateAcquired() => _events.Add("GateAcquired");
            public void NativeStarted() => _events.Add("NativeStarted");
            public void NativeEnded() => _events.Add("NativeEnded");
            public void Ended() => _events.Add("Ended");
            public void Completed(string sceneIdentity, ContentSceneLoadOutcome outcome) => _events.Add("Completed");
        }
    }
}
