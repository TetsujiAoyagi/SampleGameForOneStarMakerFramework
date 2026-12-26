#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using UnityEngine;
using UnityEngine.TestTools;
using AssetManager = OneStarMaker.Runtime.AssetManagement.AssetManagement;

namespace OneStarMaker.Tests.Editor.Build
{
    public sealed partial class ContentDirectorySessionTests
    {
        [UnityTest]
        public IEnumerator DestroyedBindAtContentBackendLeavesAppWaiting() =>
            UniTask.ToCoroutine(() => CheckDestroyedContentBind(bindFirst: true));

        [UnityTest]
        public IEnumerator DestroyedBindAtContentGateLeavesAppOwned() =>
            UniTask.ToCoroutine(() => CheckDestroyedContentBind(bindFirst: false));

        private static async UniTask CheckDestroyedContentBind(bool bindFirst)
        {
            var directory = new LifetimeDirectory();
            var assets = new AssetManager();
            assets.InstallContentDirectory(directory);
            var go = new GameObject("content bind");
            var oldTexture = new Texture2D(1, 1);
            var newTexture = new Texture2D(1, 1);
            try
            {
                var owner = AssetOwner.Bind(go);
                var first = assets.LoadContentAssetAsync<Texture2D>("object", "Full", bindFirst ? owner : AssetOwner.App);
                var second = assets.LoadContentAssetAsync<Texture2D>("object", "Full", bindFirst ? AssetOwner.App : owner);
                Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(directory.Assets, Has.Count.EqualTo(1));
                var old = new FakeAsset(oldTexture);
                var fresh = new FakeAsset(newTexture);
                var returnsAtAppStart = -1;
                if (bindFirst)
                {
                    directory.NextAsset = () =>
                    {
                        returnsAtAppStart = directory.Released.Count;
                        return fresh;
                    };
                }
                UnityEngine.Object.DestroyImmediate(go);
                directory.Assets[0].TrySetResult(old);

                var bind = bindFirst ? first : second;
                var app = bindFirst ? second : first;
                var failure = await LifetimeFailure(bind);
                Assert.That(failure, Is.InstanceOf<OperationCanceledException>());
                var handle = await app;
                if (bindFirst)
                {
                    Assert.That(directory.Assets, Has.Count.EqualTo(2));
                    Assert.That(returnsAtAppStart, Is.EqualTo(1));
                    Assert.That(directory.Released, Is.EqualTo(new[] { old }));
                }
                else
                {
                    Assert.That(directory.Assets, Has.Count.EqualTo(1));
                    Assert.That(directory.Released, Is.Empty);
                }

                var expected = bindFirst ? fresh : old;
                Assert.That(handle.Value, Is.SameAs(expected.Asset));
                Assert.That(assets.GetOwners(directory.GetObjectKey("object", "Full")), Is.EqualTo(new[] { AssetOwner.App }));
                assets.Release(handle);
                Assert.That(directory.Released, Is.EqualTo(bindFirst ? new[] { old, fresh } : new[] { old }));
            }
            finally
            {
                assets.ReleaseAll();
                assets.CompleteContentDirectoryPlayStop();
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(oldTexture);
                UnityEngine.Object.DestroyImmediate(newTexture);
            }
        }

        [UnityTest]
        public IEnumerator ReleaseAllRejectsLateAndQueuedContentScenes() => UniTask.ToCoroutine(async () =>
        {
            var assets = new AssetManager();
            var directory = new LifetimeDirectory();
            assets.InstallContentDirectory(directory);
            var first = assets.LoadContentSceneAsync("held", "Full");
            var second = assets.LoadContentSceneAsync("queued", "Full");
            Assert.That(directory.Scenes, Has.Count.EqualTo(1));
            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
            assets.ReleaseAll();
            assets.CompleteContentDirectoryPlayStop();
            AssertMissing(assets, "held");
            AssertMissing(assets, "queued");

            var token = new FakeScene();
            directory.Scenes[0].TrySetResult(token);
            Assert.That(await LifetimeFailure(first), Is.InstanceOf<ObjectDisposedException>());
            Assert.That(await LifetimeFailure(second), Is.InstanceOf<ObjectDisposedException>());
            Assert.That(directory.Scenes, Has.Count.EqualTo(1));
            Assert.That(directory.PlayStopReturns, Is.EqualTo(new[] { token }));
            Assert.That(directory.ShutdownReturns, Is.Zero);
            Assert.That(directory.Unloads, Is.Zero);
            AssertMissing(assets, "held");
            AssertMissing(assets, "queued");
        });

        [UnityTest]
        public IEnumerator ReinstalledDirectoryAcceptsNewSceneAfterPlayStop() => UniTask.ToCoroutine(async () =>
        {
            const string identity = "same";
            var assets = new AssetManager();
            var old = new LifetimeDirectory();
            var newToken = new FakeScene();
            var fresh = new LifetimeDirectory { ImmediateScene = newToken };
            assets.InstallContentDirectory(old);
            var stale = assets.LoadContentSceneAsync(identity, "Old");
            Assert.That(old.Scenes, Has.Count.EqualTo(1));
            assets.ReleaseAll();
            assets.CompleteContentDirectoryPlayStop();
            assets.InstallContentDirectory(fresh);
            var current = assets.LoadContentSceneAsync(identity, "New");
            Assert.That(fresh.Scenes, Is.Empty);
            AssertMissing(assets, identity);

            var oldToken = new FakeScene();
            old.Scenes[0].TrySetResult(oldToken);
            var failure = await LifetimeFailure(stale);
            Assert.That(failure, Is.InstanceOf<ObjectDisposedException>());
            await current;

            Assert.That(fresh.Scenes, Has.Count.EqualTo(1));
            Assert.That(old.PlayStopReturns, Is.EqualTo(new[] { oldToken }));
            Assert.That(old.ShutdownReturns, Is.Zero);
            Assert.That(old.Unloads, Is.Zero);
            Assert.That(fresh.PlayStopReturns, Is.Empty);
            Assert.That(assets.FindLoadedSceneForTests(identity)!.Backend, Is.SameAs(newToken));
            Assert.That(assets.FindContentSceneRepresentationForTests(identity), Is.EqualTo("New"));
        });

        [UnityTest]
        public IEnumerator StaleContentDrainKeepsReinstalledDirectory() => UniTask.ToCoroutine(async () =>
        {
            var assets = new AssetManager();
            var old = new LifetimeDirectory { DrainGate = new UniTaskCompletionSource() };
            assets.InstallContentDirectory(old);
            var close = assets.CloseContentDirectoryAsync();
            Assert.That(old.Drains, Is.EqualTo(1));
            Assert.That(close.Status, Is.EqualTo(UniTaskStatus.Pending));
            assets.ReleaseAll();
            assets.CompleteContentDirectoryPlayStop();
            var token = new FakeScene();
            var fresh = new LifetimeDirectory { ImmediateScene = token };
            assets.InstallContentDirectory(fresh);
            var load = assets.LoadContentSceneAsync("same", "New");
            Assert.That(fresh.Scenes, Is.Empty);
            old.DrainGate.TrySetResult();
            await close;
            await load;

            Assert.That(old.Closes, Is.Zero);
            Assert.That(fresh.Scenes, Has.Count.EqualTo(1));
            AssertReplacement(assets, fresh, "same", token);
        });

        [Test]
        public void StaleContentCloseKeepsReplacementRegistration()
        {
            var assets = new AssetManager();
            var old = new LifetimeDirectory { CloseGate = new UniTaskCompletionSource() };
            assets.InstallContentDirectory(old);
            var close = assets.CloseContentDirectoryAsync();
            Assert.That(old.Closes, Is.EqualTo(1));
            Assert.That(close.Status, Is.EqualTo(UniTaskStatus.Pending));
            assets.ReleaseAll();
            assets.CompleteContentDirectoryPlayStop();
            var fresh = new LifetimeDirectory();
            assets.InstallContentDirectory(fresh);
            var token = RegisterReplacement(assets, fresh, "same");
            old.CloseGate.TrySetResult();
            close.GetAwaiter().GetResult();

            AssertReplacement(assets, fresh, "same", token);
        }

        [Test]
        public void ReentrantPlayStopKeepsReplacementRegistration()
        {
            var assets = new AssetManager();
            var old = new LifetimeDirectory();
            var fresh = new LifetimeDirectory();
            FakeScene? token = null;
            assets.InstallContentDirectory(old);
            old.OnPlayStop = () =>
            {
                assets.CompleteContentDirectoryPlayStop();
                assets.InstallContentDirectory(fresh);
                token = RegisterReplacement(assets, fresh, "same");
            };

            assets.CompleteContentDirectoryPlayStop();

            Assert.That(token, Is.Not.Null);
            AssertReplacement(assets, fresh, "same", token!);
        }

        [Test]
        public void ReleaseAllWithoutPlayStopAllowsExplicitClose()
        {
            var assets = new AssetManager();
            var old = new LifetimeDirectory { DrainGate = new UniTaskCompletionSource() };
            assets.InstallContentDirectory(old);
            RegisterReplacement(assets, old, "same");
            var close = assets.CloseContentDirectoryAsync();
            Assert.That(old.Drains, Is.EqualTo(1));
            Assert.That(close.Status, Is.EqualTo(UniTaskStatus.Pending));
            assets.ReleaseAll();
            old.DrainGate.TrySetResult();
            close.GetAwaiter().GetResult();

            Assert.That(old.Closes, Is.EqualTo(1));
            Assert.That(old.Unloads, Is.Zero);
            Assert.That(assets.IsInstalledContentDirectory(old), Is.False);
            AssertMissing(assets, "same");
            var fresh = new LifetimeDirectory();
            assets.InstallContentDirectory(fresh);
            Assert.That(assets.IsInstalledContentDirectory(fresh), Is.True);
        }

        [Test]
        public void StaleContentUnloadKeepsReplacementScene()
        {
            using var fixture = new AsyncNativeFixture();
            var old = fixture.Register();
            var assets = new AssetManager();
            assets.InstallContentDirectory(old);
            var load = assets.LoadContentSceneAsync("scene", "Full");
            fixture.Native.SceneSource.TrySetResult(new FakeScene());
            load.GetAwaiter().GetResult();
            Assert.That(Retention(old).LiveTokens, Is.EqualTo(1));

            var unload = new UniTaskCompletionSource();
            fixture.Native.PendingUnload = unload;
            var close = assets.CloseContentDirectoryAsync();
            Assert.That(fixture.Native.UnloadCount, Is.EqualTo(1));
            Assert.That(close.Status, Is.EqualTo(UniTaskStatus.Pending));
            assets.ReleaseAll();
            Assert.That(Retention(old).LiveTokens, Is.Zero);
            assets.CompleteContentDirectoryPlayStop();
            var fresh = new LifetimeDirectory();
            assets.InstallContentDirectory(fresh);
            var token = RegisterReplacement(assets, fresh, "scene");
            unload.TrySetResult();
            close.GetAwaiter().GetResult();

            Assert.That(Retention(old).LiveTokens, Is.Zero);
            Assert.That(Retention(old).PendingOperations, Is.Zero);
            Assert.That(fixture.Native.UnloadCount, Is.EqualTo(1));
            AssertReplacement(assets, fresh, "scene", token);
        }

        [Test]
        public async System.Threading.Tasks.Task PlayStopDoesNotStartUnloadForCanceledNativeScene()
        {
            foreach (var cancelFirst in new[] { true, false })
            {
                using var fixture = new AsyncNativeFixture();
                using var cts = new CancellationTokenSource();
                var session = fixture.Register();
                var load = session.LoadSceneAsync("scene", "Full", default, cts.Token);
                Assert.That(fixture.Native.SceneLoads, Is.EqualTo(1));
                Assert.That(load.Status, Is.EqualTo(UniTaskStatus.Pending));
                if (cancelFirst) cts.Cancel();
                session.CompletePlayStop();
                if (!cancelFirst) cts.Cancel();
                Assert.That(await LifetimeFailure(load), Is.InstanceOf<OperationCanceledException>());
                fixture.Native.SceneSource.TrySetResult(new FakeScene());
                await session.StopAndDrainAsync();
                AssertNativeStop(session, fixture.Native, expectedUnloads: 0);
            }

            // 停止と取消が native 呼び出しの中で起き、受け渡しの source は同期成功する順序。
            using var synchronous = new AsyncNativeFixture();
            using var synchronousCts = new CancellationTokenSource();
            var synchronousSession = synchronous.Register();
            synchronous.Native.OnSceneLoad = () =>
            {
                synchronousSession.CompletePlayStop();
                synchronousCts.Cancel();
                synchronous.Native.SceneSource.TrySetResult(new FakeScene());
            };
            var rejected = synchronousSession.LoadSceneAsync("scene", "Full", default, synchronousCts.Token);
            Assert.That(await LifetimeFailure(rejected), Is.InstanceOf<OperationCanceledException>());
            await synchronousSession.StopAndDrainAsync();
            AssertNativeStop(synchronousSession, synchronous.Native, expectedUnloads: 0);
        }

        [Test]
        public async System.Threading.Tasks.Task PlayStopDoesNotRetryCanceledSceneUnload()
        {
            using var fixture = new AsyncNativeFixture();
            using var cts = new CancellationTokenSource();
            var session = fixture.Register();
            fixture.Native.FailUnload = true;
            var pendingObject = session.LoadAssetAsync<Texture2D>("object", "Full", default);
            var load = session.LoadSceneAsync("scene", "Full", default, cts.Token);
            cts.Cancel();
            Assert.That(await LifetimeFailure(load), Is.InstanceOf<OperationCanceledException>());
            fixture.Native.SceneSource.TrySetResult(new FakeScene());
            Assert.That(fixture.Native.UnloadCount, Is.EqualTo(1));
            Assert.That(Retention(session).FailedCleanups, Is.EqualTo(1));
            Assert.That(Retention(session).PendingOperations, Is.GreaterThan(0));
            var close = session.CloseAsync();
            Assert.That(close.Status, Is.EqualTo(UniTaskStatus.Pending));
            session.CompletePlayStop();
            fixture.Native.FailUnload = false;
            fixture.Native.ObjectSource.TrySetException(new InvalidOperationException("unblock explicit drain"));
            Assert.That(await LifetimeFailure(pendingObject), Is.InstanceOf<ContentDirectoryException>());
            await close;

            AssertNativeStop(session, fixture.Native, expectedUnloads: 1);
        }

        private static DirectoryRetention Retention(ContentDirectorySession session)
            => ((IContentDirectoryBackend)session).CaptureRetention()!.Value;

        private static void AssertNativeStop(ContentDirectorySession session, AsyncNativeDirectory native, int expectedUnloads)
        {
            var retention = Retention(session);
            Assert.That(retention.LiveTokens, Is.Zero);
            Assert.That(retention.PendingOperations, Is.Zero);
            Assert.That(retention.FailedCleanups, Is.Zero);
            Assert.That(native.UnloadCount, Is.EqualTo(expectedUnloads));
            Assert.That(native.UnregisterCount, Is.EqualTo(1));
        }

        private static FakeScene RegisterReplacement(AssetManager assets, LifetimeDirectory directory, string identity)
        {
            var load = assets.LoadContentSceneAsync(identity, "New");
            var token = new FakeScene();
            directory.Scenes[0].TrySetResult(token);
            load.GetAwaiter().GetResult();
            return token;
        }

        private static void AssertReplacement(AssetManager assets, LifetimeDirectory fresh, string identity, FakeScene token)
        {
            Assert.That(assets.IsInstalledContentDirectory(fresh), Is.True);
            var row = assets.FindLoadedSceneForTests(identity);
            Assert.That(row?.Backend, Is.SameAs(token));
            Assert.That(row!.IsUnloaded, Is.False);
            Assert.That(assets.FindContentSceneRepresentationForTests(identity), Is.EqualTo("New"));
        }

        private static void AssertMissing(AssetManager assets, string identity)
        {
            Assert.That(assets.FindLoadedSceneForTests(identity), Is.Null);
            Assert.That(assets.FindContentSceneRepresentationForTests(identity), Is.Null);
        }

        private static async UniTask<Exception?> LifetimeFailure<T>(UniTask<T> task)
        {
            try { await task; }
            catch (Exception ex) { return ex; }
            return null;
        }

        private sealed class LifetimeDirectory : IContentDirectoryBackend
        {
            internal readonly List<UniTaskCompletionSource<IBackendAsset>> Assets = new();
            internal readonly List<UniTaskCompletionSource<IBackendScene>> Scenes = new();
            internal readonly List<IBackendAsset> Released = new();
            internal readonly List<IBackendScene> PlayStopReturns = new();
            internal int ShutdownReturns;
            internal int Unloads;
            internal int Closes;
            internal int Drains;
            internal UniTaskCompletionSource? DrainGate;
            internal UniTaskCompletionSource? CloseGate;
            internal Action? OnPlayStop;
            internal Func<IBackendAsset>? NextAsset;
            internal IBackendScene? ImmediateScene;
            private bool _accepting = true;

            public string BuildIdentity => "lifetime";
            public string Target => "StandaloneWindows64";
            public string CachePrefix => "directory:lifetime:";
            public AssetKey GetObjectKey(string logicalKey, string representation)
                => AssetKey.FromContentDirectory(CachePrefix + logicalKey + ":" + representation, AssetType.Other);

            public UniTask<IBackendAsset> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct) where T : UnityEngine.Object
            {
                var load = new UniTaskCompletionSource<IBackendAsset>();
                Assets.Add(load);
                var next = NextAsset;
                NextAsset = null;
                if (next != null) load.TrySetResult(next());
                return load.Task;
            }

            public UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct)
            {
                var load = new UniTaskCompletionSource<IBackendScene>();
                Scenes.Add(load);
                if (ImmediateScene != null) load.TrySetResult(ImmediateScene);
                return load.Task;
            }

            public void EnsureAccepting()
            {
                if (!_accepting) throw new ContentDirectoryException(ContentDirectoryFailureCode.DirectoryNotRegistered, "Stopped.");
            }

            public UniTask<IBackendInstance> InstantiateAsync(string key, string representation, Transform? parent, bool worldSpace, CancellationToken ct)
                => throw new NotSupportedException();

            public UniTask UnloadSceneAsync(IBackendScene scene) { Unloads++; return UniTask.CompletedTask; }
            public void ReleaseSceneAfterUnityShutdown(IBackendScene scene) => ShutdownReturns++;
            public void ReleaseSceneTokenAfterPlayStop(IBackendScene scene) => PlayStopReturns.Add(scene);
            public void Release(IBackendAsset asset) => Released.Add(asset);
            public void ConfigureCacheEviction(Action evictRevisionEntries) { }
            public void BeginStop() => _accepting = false;
            public UniTask StopAndDrainAsync() { Drains++; return DrainGate?.Task ?? UniTask.CompletedTask; }
            public UniTask CloseAsync() { Closes++; return CloseGate?.Task ?? UniTask.CompletedTask; }
            public void CompletePlayStop()
            {
                _accepting = false;
                var callback = OnPlayStop;
                OnPlayStop = null;
                callback?.Invoke();
            }

            public void BeginSynchronousShutdown() { }
        }
    }
}
