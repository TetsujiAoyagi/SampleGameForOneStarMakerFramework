#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using UnityEditor;
using Unity.Loading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Tests.Editor.Build
{
    // session の取消の経路を、製品の backend と同じ形の native の task（async UniTask の method が返す task。continuation を
    // 1 つしか持てない）で見る。既存の fake は複数の await を許す UniTaskCompletionSource の Task を返すので、
    // 同じ task を 2 回 await する欠陥を通らない。
    public sealed partial class ContentDirectorySessionTests
    {
        private const int AsyncNativeFrameLimit = 600;

        [Test]
        public async Task CancelledObjectLoad_AsyncNativeCompletion_ReleasesLateTokenAndCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            var load = session.LoadAssetAsync<Texture2D>("object", "Full", cts.Token).AsTask();
            cts.Cancel();
            await ExpectCanceled(load, "AC6a");

            var close = session.CloseAsync().AsTask();
            Assert.That(close.IsCompleted, Is.False, "[AC6a] native の終端より前に close が終わった");
            Assert.That(native.UnregisterCount, Is.Zero, "[AC6a] native の終端より前に unregister した");

            native.ObjectSource.TrySetResult(new FakeAsset(fixture.Texture));
            await WaitWithinFrameLimit(close, "AC6a", "取消の後の close");
            await close;
            Assert.That(native.ReleaseCount, Is.EqualTo(1), "[AC6a] 遅れて届いた token の解放の回数");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6a] unregister の回数");
            Assert.That(native.ObjectLoads, Is.EqualTo(1), "[AC6a] native の load の呼出しの回数");
        }

        [Test]
        public async Task CancelledSceneLoad_AsyncNativeCompletion_UnloadsLateSceneAndCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            var load = session.LoadSceneAsync("scene", "Full", default, cts.Token).AsTask();
            cts.Cancel();
            await ExpectCanceled(load, "AC6b");

            var close = session.CloseAsync().AsTask();
            Assert.That(close.IsCompleted, Is.False, "[AC6b] native の終端より前に close が終わった");
            Assert.That(native.UnregisterCount, Is.Zero, "[AC6b] native の終端より前に unregister した");

            native.SceneSource.TrySetResult(new FakeScene());
            await WaitWithinFrameLimit(close, "AC6b", "取消の後の close");
            await close;
            Assert.That(native.UnloadCount, Is.EqualTo(1), "[AC6b] 遅れて届いた Scene の unload の回数");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6b] unregister の回数");
            Assert.That(native.SceneLoads, Is.EqualTo(1), "[AC6b] native の load の呼出しの回数");
        }

        [Test]
        public async Task CancelledInstantiate_AsyncNativeCompletion_DestroysLateInstanceAndCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            var instance = fixture.TrackInstance(new FakeInstance());
            using var cts = new CancellationTokenSource();
            var load = session.InstantiateAsync("object", "Full", null, false, cts.Token).AsTask();
            cts.Cancel();
            await ExpectCanceled(load, "AC6c");

            var close = session.CloseAsync().AsTask();
            Assert.That(close.IsCompleted, Is.False, "[AC6c] native の終端より前に close が終わった");
            Assert.That(native.UnregisterCount, Is.Zero, "[AC6c] native の終端より前に unregister した");

            native.InstanceSource.TrySetResult(instance);
            await WaitWithinFrameLimit(close, "AC6c", "取消の後の close");
            await close;
            Assert.That(instance.Instance == null, Is.True, "[AC6c] 遅れて届いた instance の GameObject が残った");
            Assert.That(native.ReleaseCount, Is.EqualTo(1), "[AC6c] 遅れて届いた instance の解放の回数");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6c] unregister の回数");
            Assert.That(native.InstanceLoads, Is.EqualTo(1), "[AC6c] native の load の呼出しの回数");
        }

        [Test]
        public async Task AsyncNativeLoadFailure_IsForwardedAndSessionCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            var load = session.LoadAssetAsync<Texture2D>("object", "Full", CancellationToken.None).AsTask();

            var failure = new InvalidOperationException("fake async native load failure");
            native.ObjectSource.TrySetException(failure);
            await WaitWithinFrameLimit(load, "AC6d", "native の失敗を受けた呼出側の待ち");
            ContentDirectoryException? error = null;
            try { await load; }
            catch (ContentDirectoryException ex) { error = ex; }
            Assert.That(error, Is.Not.Null, "[AC6d] native の失敗が ContentDirectoryException で届かない");
            Assert.That(error!.Code, Is.EqualTo(ContentDirectoryFailureCode.OperationFailed), "[AC6d] 失敗の code");
            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>(), "[AC6d] 内側の例外の型");
            Assert.That(error.InnerException!.Message, Is.EqualTo(failure.Message), "[AC6d] 内側の例外");

            var close = session.CloseAsync().AsTask();
            await WaitWithinFrameLimit(close, "AC6d", "native の失敗の後の close");
            await close;
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6d] unregister の回数");
            Assert.That(native.ReleaseCount, Is.Zero, "[AC6d] 発行されていない token を解放した");
            Assert.That(native.ObjectLoads, Is.EqualTo(1), "[AC6d] native の load の呼出しの回数");
        }

        [Test]
        public async Task CancelledObjectLoad_LateNativeFailure_ReleasesNothingAndCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            var load = session.LoadAssetAsync<Texture2D>("object", "Full", cts.Token).AsTask();
            cts.Cancel();
            await ExpectCanceled(load, "AC6e");

            var close = session.CloseAsync().AsTask();
            Assert.That(close.IsCompleted, Is.False, "[AC6e] native の終端より前に close が終わった");

            native.ObjectSource.TrySetException(new InvalidOperationException("fake late native load failure"));
            await WaitWithinFrameLimit(close, "AC6e", "取消の後の native の失敗の後の close");
            await close;
            Assert.That(native.ReleaseCount, Is.Zero, "[AC6e] 発行されていない token を解放した");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6e] unregister の回数");
            Assert.That(native.ObjectLoads, Is.EqualTo(1), "[AC6e] native の load の呼出しの回数");
        }

        [Test]
        public async Task AsyncNativeLoadSuccess_CallerOwnsTokenUntilRelease()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            var load = session.LoadAssetAsync<Texture2D>("object", "Full", CancellationToken.None).AsTask();

            native.ObjectSource.TrySetResult(new FakeAsset(fixture.Texture));
            await WaitWithinFrameLimit(load, "AC6f", "成功した load の呼出側の待ち");
            var token = await load;
            Assert.That(token, Is.Not.Null, "[AC6f] 呼出側が token を受け取らない");
            Assert.That(native.ReleaseCount, Is.Zero, "[AC6f] 呼出側の token を session が解放した");

            ContentDirectoryException? inUse = null;
            try { await session.CloseAsync(); }
            catch (ContentDirectoryException ex) { inUse = ex; }
            Assert.That(inUse, Is.Not.Null, "[AC6f] 生きている token があるのに close が通った");
            Assert.That(inUse!.Code, Is.EqualTo(ContentDirectoryFailureCode.ResourcesInUse), "[AC6f] close の拒否の code");
            Assert.That(native.ReleaseCount, Is.Zero, "[AC6f] close の拒否が呼出側の token を解放した");

            session.Release(token);
            Assert.That(native.ReleaseCount, Is.EqualTo(1), "[AC6f] token の解放の回数");
            var close = session.CloseAsync().AsTask();
            await WaitWithinFrameLimit(close, "AC6f", "token の解放の後の close");
            await close;
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6f] unregister の回数");
            Assert.That(native.ObjectLoads, Is.EqualTo(1), "[AC6f] native の load の呼出しの回数");
        }

        [Test]
        public async Task SceneCancelledAfterNativeCompletion_CleansUpOnceAndCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            using var cts = new CancellationTokenSource();
            native.CancelOnLoad = cts;
            native.SceneSource.TrySetResult(new FakeScene());
            var load = session.LoadSceneAsync("scene", "Full", default, cts.Token).AsTask();
            await ExpectCanceled(load, "AC6g");
            Assert.That(native.UnloadCount, Is.EqualTo(1), "[AC6g] 結果を受けた後の取消の後始末の回数（Scene）");

            var close = session.CloseAsync().AsTask();
            await WaitWithinFrameLimit(close, "AC6g", "結果を受けた後の取消の後の close（Scene）");
            await close;
            Assert.That(native.UnloadCount, Is.EqualTo(1), "[AC6g] 後始末が 2 回走った（Scene）");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6g] unregister の回数（Scene）");
            Assert.That(native.SceneLoads, Is.EqualTo(1), "[AC6g] native の load の呼出しの回数（Scene）");
        }

        [Test]
        public async Task InstantiateCancelledAfterNativeCompletion_CleansUpOnceAndCloses()
        {
            using var fixture = new AsyncNativeFixture();
            var session = fixture.Register();
            var native = fixture.Native;
            var instance = fixture.TrackInstance(new FakeInstance());
            using var cts = new CancellationTokenSource();
            native.CancelOnLoad = cts;
            native.InstanceSource.TrySetResult(instance);
            var load = session.InstantiateAsync("object", "Full", null, false, cts.Token).AsTask();
            await ExpectCanceled(load, "AC6g");
            Assert.That(instance.Instance == null, Is.True, "[AC6g] 結果を受けた後の取消で GameObject が残った（Instantiate）");
            Assert.That(native.ReleaseCount, Is.EqualTo(1), "[AC6g] 結果を受けた後の取消の後始末の回数（Instantiate）");

            var close = session.CloseAsync().AsTask();
            await WaitWithinFrameLimit(close, "AC6g", "結果を受けた後の取消の後の close（Instantiate）");
            await close;
            Assert.That(native.ReleaseCount, Is.EqualTo(1), "[AC6g] 後始末が 2 回走った（Instantiate）");
            Assert.That(native.UnregisterCount, Is.EqualTo(1), "[AC6g] unregister の回数（Instantiate）");
            Assert.That(native.InstanceLoads, Is.EqualTo(1), "[AC6g] native の load の呼出しの回数（Instantiate）");
        }

        // 1 frame ずつ進め、上限に達したら失敗にする（時間の経過では待たない）。
        private static async Task WaitWithinFrameLimit(Task task, string acceptanceId, string what)
        {
            for (var frame = 0; !task.IsCompleted; frame++)
            {
                if (frame >= AsyncNativeFrameLimit)
                    Assert.Fail("[" + acceptanceId + "] " + what + "が " + AsyncNativeFrameLimit + " frame の内に終わらない");
                await UniTask.Yield();
            }
        }

        private static async Task ExpectCanceled(Task load, string acceptanceId)
        {
            await WaitWithinFrameLimit(load, acceptanceId, "取消した呼出側の待ち");
            try
            {
                await load;
                Assert.Fail("[" + acceptanceId + "] 取消した呼出側の待ちが成功した");
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) when (ex is not AssertionException)
            {
                Assert.Fail("[" + acceptanceId + "] 取消した呼出側の待ちが OperationCanceledException でなく " + ex.GetType().Name + " で終わった: " + ex.Message);
            }
        }

        // 一時 directory、Object と Scene の entry を持つ root、async の fake の native、fake の asset の texture、作った fake の instance を持ち、
        // Dispose で片付ける。session は test が close する。登録は process に 1 件なので、close の前に落ちた test の登録が残ると、
        // 後の test が自分の検査に届かず RevisionBusy で落ちる。Dispose は、その時だけ登録を外す。
        private sealed class AsyncNativeFixture : IDisposable
        {
            private readonly string _path;
            private readonly BuildContentRoot _root;
            private FakeInstance? _instance;
            private ContentDirectorySession? _session;

            internal AsyncNativeFixture()
            {
                _path = Path.Combine(Path.GetTempPath(), "osm-content-session-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_path);
                var asset = AssetDatabase.LoadMainAssetAtPath("Assets/TutorialInfo/Icons/URP.png");
                Assert.That(asset, Is.Not.Null);
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var guid, out long localId), Is.True);
                _root = ScriptableObject.CreateInstance<BuildContentRoot>();
                _root.Initialize("build", "StandaloneWindows64", new[] {
                    new BuildContentEntry("scene", "scene-stable", "Full", LoadableSceneIdEditorUtility.CreateLoadableSceneId(ScenePath)),
                    new BuildContentEntry("object", "object-stable", "Full",
                        new Loadable<UnityEngine.Object>(LoadableObjectIdEditorUtility.CreateLoadableObjectId(asset)), guid, localId)
                });
                Native = new AsyncNativeDirectory(_root);
                Texture = new Texture2D(1, 1);
            }

            internal AsyncNativeDirectory Native { get; }
            internal Texture2D Texture { get; }

            internal ContentDirectorySession Register() => _session = ContentDirectorySession.Register(_path, "build", "StandaloneWindows64", Native);

            internal FakeInstance TrackInstance(FakeInstance instance) { _instance = instance; return instance; }

            public void Dispose()
            {
                // 落ちた test は生存数・処理・失敗した後始末を残しうるので、それらを待たずに外す Play 停止の口を使う（close は待つか拒む）。
                if (_session != null && !_session.IsClosed) _session.CompletePlayStop();
                if (_instance != null && _instance.Instance != null) UnityEngine.Object.DestroyImmediate(_instance.Instance);
                if (Texture != null) UnityEngine.Object.DestroyImmediate(Texture);
                UnityEngine.Object.DestroyImmediate(_root);
                Directory.Delete(_path);
            }
        }

        // 3 つの load の method は async UniTask の method で、test が持つ source を 1 回だけ await して返す。返る task の source は
        // async の method の builder の物で、製品の backend と同じく continuation を 1 つしか持てない。
        private sealed class AsyncNativeDirectory : IContentNativeDirectory
        {
            private readonly BuildContentRoot _root;
            internal AsyncNativeDirectory(BuildContentRoot root) => _root = root;
            internal readonly UniTaskCompletionSource<IContentAssetToken> ObjectSource = new();
            internal readonly UniTaskCompletionSource<IContentSceneToken> SceneSource = new();
            internal readonly UniTaskCompletionSource<IContentInstanceToken> InstanceSource = new();
            // 設定すると、load の method の中で同期に取消してから結果を待つ（結果を受けた後に取消が立っている経路）。
            internal CancellationTokenSource? CancelOnLoad;
            internal Action? OnSceneLoad;
            internal UniTaskCompletionSource? PendingUnload;
            internal bool FailUnload;
            internal bool FailRelease;
            internal Action? OnUnload;
            // Release と unload が受けた物を、失敗を投げる前に呼ばれた順で残す。
            internal readonly List<object> CleanupTargets = new();
            internal int ObjectLoads;
            internal int SceneLoads;
            internal int InstanceLoads;
            internal int ReleaseCount;
            internal int UnloadCount;
            internal int UnregisterCount;

            public bool Register(string path) => true;
            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() => UnregisterCount++;

            public async UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object
            {
                ObjectLoads++;
                CancelOnLoad?.Cancel();
                return await ObjectSource.Task;
            }

            public async UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
            {
                SceneLoads++;
                OnSceneLoad?.Invoke();
                CancelOnLoad?.Cancel();
                return await SceneSource.Task;
            }

            public async UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace)
            {
                InstanceLoads++;
                CancelOnLoad?.Cancel();
                return await InstanceSource.Task;
            }

            public void Release(IContentAssetToken asset)
            {
                ReleaseCount++;
                CleanupTargets.Add(asset);
                if (FailRelease) throw new InvalidOperationException("release fails");
            }

            public UniTask UnloadSceneAsync(IContentSceneToken scene)
            {
                UnloadCount++;
                CleanupTargets.Add(scene);
                OnUnload?.Invoke();
                if (FailUnload) throw new InvalidOperationException("late cancellation unload fails");
                return PendingUnload?.Task ?? UniTask.CompletedTask;
            }
        }
    }
}
