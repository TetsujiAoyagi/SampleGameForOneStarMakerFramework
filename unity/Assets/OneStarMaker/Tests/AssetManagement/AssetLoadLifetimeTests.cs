#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.AssetManagement
{
    public sealed class AssetLoadLifetimeTests
    {
        private const string SceneId = "LateScene";
        private static readonly AssetKey Key = AssetKey.FromAddress("lifetime-asset");
        private readonly List<Object> _objects = new();
        private LifetimeBackend _backend = null!;
        private Runtime.AssetManagement.AssetManagement _assets = null!;

        [SetUp]
        public void SetUp()
        {
            _backend = new LifetimeBackend();
            _assets = new Runtime.AssetManagement.AssetManagement(_backend);
        }

        [TearDown]
        public void TearDown()
        {
            _backend.OnRelease = null;
            _assets.ReleaseAll();
            foreach (var obj in _objects)
                if (obj != null) Object.DestroyImmediate(obj);
            _objects.Clear();
        }

        [Test]
        public void DestroyedBindDoesNotConsumeSharedAddressableLoad()
        {
            var go = Track(new GameObject("bind"));
            var owner = AssetOwner.Bind(go);
            var bind = Load(owner);
            var app = Load(AssetOwner.App);
            AssertPending(bind, app);
            Object.DestroyImmediate(go);
            var token = NewToken("shared");
            _backend.AssetLoads[0].TrySetResult(token);

            Assert.Throws<OperationCanceledException>(() => Result(bind));
            var handle = Result(app);
            Assert.That(handle.Value, Is.SameAs(token.Asset));
            Assert.That(_assets.GetOwners(Key), Is.EqualTo(new[] { AssetOwner.App }));
            Assert.That(_assets.GetOwnedAssets(owner), Is.Empty);
            Assert.That(_backend.Released, Is.Empty);
            _assets.Release(handle);
            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
        }

        [Test]
        public void ReturnsAbandonedAddressableTokenOnce()
        {
            var go = Track(new GameObject("abandoned"));
            var other = Track(new GameObject("also abandoned"));
            UniTask<IAssetHandle<TextAsset>>? retry = null;
            async UniTask RetryOnCancellation()
            {
                try { await Load(AssetOwner.Bind(go)); }
                catch (OperationCanceledException)
                {
                    Assert.That(_assets.LoadedAssetCountForTests, Is.Zero);
                    Assert.That(_assets.GetOwners(Key), Is.Empty);
                    retry = Load(AssetOwner.App);
                }
            }

            var first = RetryOnCancellation();
            var second = Load(AssetOwner.Bind(other));
            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(_backend.AssetLoads, Has.Count.EqualTo(1));
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(other);
            var old = NewToken("old");
            _backend.AssetLoads[0].TrySetResult(old);
            Assert.Throws<OperationCanceledException>(() => Result(second));
            first.GetAwaiter().GetResult();
            Assert.That(_backend.Released, Is.EqualTo(new[] { old }));
            Assert.That(_backend.AssetLoads, Has.Count.EqualTo(2));
            var fresh = NewToken("retry");
            _backend.AssetLoads[1].TrySetResult(fresh);
            var handle = Result(retry!.Value);
            Assert.That(handle.Value, Is.SameAs(fresh.Asset));
            _assets.Release(handle);
            Assert.That(_backend.Released, Is.EqualTo(new[] { old, fresh }));
        }

        [Test]
        public void DestroyedBindDoesNotChangeExistingOwnership()
        {
            var go = Track(new GameObject("stale"));
            var owner = AssetOwner.Bind(go);
            var token = NewToken("already loaded");
            _backend.SyncLoad = () => token;
            var app = _assets.LoadAppAssetSync<TextAsset>(Key);
            Object.DestroyImmediate(go);

            Assert.Throws<OperationCanceledException>(() => Result(Load(owner)));
            Assert.That(_assets.GetOwners(Key), Is.EqualTo(new[] { AssetOwner.App }));
            Assert.That(_backend.AssetLoads, Is.Empty);
            Assert.That(_backend.Released, Is.Empty);
            _assets.Release(app);
            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
        }

        [Test]
        public void SharedAcquisitionsPrecedeCallerContinuations()
        {
            async UniTask ReleaseImmediately()
            {
                var handle = await Load(AssetOwner.Manual);
                _assets.Release(handle);
            }

            var first = ReleaseImmediately();
            var app = Load(AssetOwner.App);
            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(app.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(_backend.AssetLoads, Has.Count.EqualTo(1));
            var token = NewToken("shared");
            _backend.AssetLoads[0].TrySetResult(token);

            first.GetAwaiter().GetResult();
            var handle = Result(app);
            Assert.That(_backend.Released, Is.Empty);
            Assert.That(handle.Value, Is.SameAs(token.Asset));
            _assets.Release(handle);
            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CancelingOneRequest_LeavesTheSharedLoadToTheOther(bool cancelFirst)
        {
            using var first = new CancellationTokenSource();
            using var second = new CancellationTokenSource();
            var early = Load(AssetOwner.Manual, first.Token);
            var late = Load(AssetOwner.App, second.Token);
            AssertPending(early, late);
            var (canceled, kept) = cancelFirst ? (early, late) : (late, early);
            var source = cancelFirst ? first : second;

            source.Cancel();

            AssertCanceledBy(canceled, source.Token);
            Assert.That(kept.Status, Is.EqualTo(UniTaskStatus.Pending));
            var token = NewToken("shared");
            Assert.That(_backend.AssetLoads[0].TrySetResult(token), Is.True, "共有のロードは止まっていない");
            var handle = Result(kept);
            Assert.That(_assets.GetOwners(Key), Is.EqualTo(new[] { cancelFirst ? AssetOwner.App : AssetOwner.Manual }));
            Assert.That(_backend.AssetLoads, Has.Count.EqualTo(1));
            _assets.Release(handle);
            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
        }

        [Test]
        public void CancelingEveryRequest_ReturnsTheLoadedTokenOnce()
        {
            using var first = new CancellationTokenSource();
            using var second = new CancellationTokenSource();
            var early = Load(AssetOwner.Manual, first.Token);
            var late = Load(AssetOwner.App, second.Token);
            first.Cancel();
            second.Cancel();
            AssertCanceledBy(early, first.Token);
            AssertCanceledBy(late, second.Token);

            var token = NewToken("unwanted");
            _backend.AssetLoads[0].TrySetResult(token);

            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
            Assert.That(_assets.GetOwners(Key), Is.Empty);
            Assert.That(_assets.LoadedAssetCountForTests, Is.Zero);
        }

        /// <summary>backend が、呼び出しの中で先頭の要求を取り消してから、読み終えて返す。取消が先なので、先頭は取得しない。</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void CancelingInsideTheBackendCall_PrecedesItsSynchronousCompletion(bool joined)
        {
            using var source = new CancellationTokenSource();
            var token = NewToken("completed in the call");
            UniTask<IAssetHandle<TextAsset>>? other = null;
            _backend.OnAssetLoad = load =>
            {
                if (joined) other = Load(AssetOwner.App);
                source.Cancel();
                load.TrySetResult(token);
            };

            AssertCanceledBy(Load(AssetOwner.Manual, source.Token), source.Token);

            Assert.That(_backend.AssetLoads, Has.Count.EqualTo(1));
            Assert.That(_assets.GetOwners(Key), Is.EqualTo(joined ? new[] { AssetOwner.App } : Array.Empty<AssetOwner>()));
            if (joined)
            {
                Assert.That(_backend.Released, Is.Empty);
                _assets.Release(Result(other!.Value));
            }

            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
        }

        [Test]
        public void CancelingAfterTheAcquisition_StillDeliversTheHandle()
        {
            using var second = new CancellationTokenSource();
            async UniTask CancelTheOther()
            {
                _assets.Release(await Load(AssetOwner.Manual));
                second.Cancel();
            }

            var early = CancelTheOther();
            var late = Load(AssetOwner.App, second.Token);
            var token = NewToken("shared");
            _backend.AssetLoads[0].TrySetResult(token);

            early.GetAwaiter().GetResult();
            Assert.That(second.IsCancellationRequested, Is.True);
            var handle = Result(late);
            Assert.That(_assets.GetOwners(Key), Is.EqualTo(new[] { AssetOwner.App }));
            _assets.Release(handle);
            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
        }

        [Test]
        public void LoadFailure_ReachesEveryRequestThatIsStillWaiting()
        {
            using var second = new CancellationTokenSource();
            var early = Load(AssetOwner.Manual);
            var late = Load(AssetOwner.App, second.Token);
            var gone = Load(AssetOwner.App, second.Token);
            var waiting = Load(AssetOwner.App);
            second.Cancel();
            var failure = new InvalidOperationException("load failed");
            _backend.AssetLoads[0].TrySetException(failure);

            Assert.That(ObserveFailure(early), Is.SameAs(failure));
            Assert.That(ObserveFailure(waiting), Is.SameAs(failure));
            AssertCanceledBy(late, second.Token);
            AssertCanceledBy(gone, second.Token);
        }

        [UnityTest]
        public IEnumerator CancelingFromAnotherThread_ResumesOnTheMainThread() => UniTask.ToCoroutine(async () =>
        {
            using var source = new CancellationTokenSource();
            var main = Thread.CurrentThread.ManagedThreadId;
            var resumedOn = 0;
            async UniTask Wait()
            {
                try { await Load(AssetOwner.Manual, source.Token); }
                catch (OperationCanceledException) { resumedOn = Thread.CurrentThread.ManagedThreadId; }
            }

            var wait = Wait();
            await Task.Run(source.Cancel);
            await wait;

            Assert.That(resumedOn, Is.EqualTo(main));
            var token = NewToken("unwanted");
            _backend.AssetLoads[0].TrySetResult(token);
            Assert.That(_backend.Released, Is.EqualTo(new[] { token }));
        });

        [TestCase(true)]
        [TestCase(false)]
        public void CanceledToken_IsRefusedWhetherOrNotTheAssetIsLoaded(bool loaded)
        {
            var token = NewToken("already loaded");
            _backend.SyncLoad = () => token;
            if (loaded) _assets.LoadAppAssetSync<TextAsset>(Key);
            using var source = new CancellationTokenSource();
            source.Cancel();

            AssertCanceledBy(Load(AssetOwner.Manual, source.Token), source.Token);

            Assert.That(_assets.GetOwners(Key), Is.EqualTo(loaded ? new[] { AssetOwner.App } : Array.Empty<AssetOwner>()));
            Assert.That(_backend.AssetLoads, Is.Empty);
            Assert.That(_backend.Released, Is.Empty);
        }

        [Test]
        public void SyncWinnerKeepsItsToken() => VerifyCompetingTokens(syncWins: true, releaseThrows: false);

        [Test]
        public void AsyncWinnerKeepsItsTokenDuringSyncLoad() => VerifyCompetingTokens(syncWins: false, releaseThrows: false);

        [Test]
        public void LosingTokenReleaseFailureKeepsAcquisitions() => VerifyCompetingTokens(syncWins: true, releaseThrows: true);

        private void VerifyCompetingTokens(bool syncWins, bool releaseThrows)
        {
            var asyncToken = NewToken("async");
            var syncToken = NewToken("sync");
            var winner = syncWins ? syncToken : asyncToken;
            var loser = syncWins ? asyncToken : syncToken;
            var first = Load(AssetOwner.Manual);
            var second = Load(AssetOwner.App);
            AssertPending(first, second);
            if (releaseThrows)
            {
                LogAssert.Expect(LogType.Exception, new Regex("losing token release"));
                _backend.OnRelease = token =>
                {
                    if (token == loser) throw new InvalidOperationException("losing token release");
                };
            }
            _backend.SyncLoad = () =>
            {
                if (!syncWins) _backend.AssetLoads[0].TrySetResult(asyncToken);
                return syncToken;
            };
            var sync = _assets.LoadAppAssetSync<TextAsset>(Key);
            if (syncWins) _backend.AssetLoads[0].TrySetResult(asyncToken);

            Assert.That(_backend.Released, Is.EqualTo(new[] { loser }));
            var manual = Result(first);
            var app = Result(second);
            foreach (var handle in new[] { manual, app, sync })
            {
                Assert.That(handle.Value, Is.SameAs(winner.Asset));
                _assets.Release(handle);
            }
            Assert.That(_backend.Released, Is.EqualTo(new[] { loser, winner }));
        }

        [Test]
        public void ReleaseAllPreservesNewAddressableSceneLoad()
        {
            var old = LoadScene();
            Assert.That(old.Status, Is.EqualTo(UniTaskStatus.Pending));
            _assets.ReleaseAll();
            Assert.That(_assets.FindLoadedSceneForTests(SceneId), Is.Null);
            var fresh = LoadScene();
            var newToken = new LifetimeScene("new");
            _backend.SceneLoads[1].TrySetResult(newToken);
            var handle = Result(fresh);
            var row = _assets.FindLoadedSceneForTests(SceneId);
            _backend.SceneLoads[0].TrySetResult(new LifetimeScene("old"));

            var failure = ObserveFailure(old);
            Assert.That(_assets.FindLoadedSceneForTests(SceneId), Is.SameAs(row));
            Assert.That(failure, Is.InstanceOf<ObjectDisposedException>());
            Assert.That(row!.Backend, Is.SameAs(newToken));
            Assert.That(handle.Name, Is.EqualTo("new"));
            Assert.That(_backend.Unloaded, Is.Empty);
        }

        [Test]
        public void StaleAddressableUnloadKeepsReplacementScene()
        {
            var old = LoadScene();
            var oldToken = new LifetimeScene("old");
            _backend.SceneLoads[0].TrySetResult(oldToken);
            Result(old);
            var gate = new UniTaskCompletionSource();
            _backend.Unload = token => token == oldToken ? gate.Task : UniTask.CompletedTask;
            var unload = _assets.UnloadSceneAsync(SceneId);
            Assert.That(unload.Status, Is.EqualTo(UniTaskStatus.Pending));
            _assets.ReleaseAll();
            var fresh = LoadScene();
            var newToken = new LifetimeScene("new");
            _backend.SceneLoads[1].TrySetResult(newToken);
            Result(fresh);
            var row = _assets.FindLoadedSceneForTests(SceneId);
            gate.TrySetResult();
            unload.GetAwaiter().GetResult();

            Assert.That(_assets.FindLoadedSceneForTests(SceneId), Is.SameAs(row));
            Assert.That(row!.IsUnloaded, Is.False);
            Assert.That(_backend.Unloaded, Is.EqualTo(new[] { oldToken }));
            Assert.Throws<InvalidOperationException>(() => _assets.ReleaseScene(SceneId));
            _assets.UnloadSceneAsync(SceneId).GetAwaiter().GetResult();
            Assert.That(_backend.Unloaded, Is.EqualTo(new[] { oldToken, newToken }));
            _assets.ReleaseScene(SceneId);
        }

        [Test]
        public void NestedReleaseAllKeepsOuterSceneGuard()
        {
            _backend.SyncLoad = () => NewToken("callback asset");
            _assets.LoadAppAssetSync<TextAsset>(Key);
            UniTask<ISceneHandle>? during = null;
            _backend.ImmediateScene = new LifetimeScene("fresh");
            _backend.OnRelease = _ =>
            {
                _assets.ReleaseAll();
                during = LoadScene();
            };

            _assets.ReleaseAll();

            Assert.That(during, Is.Not.Null);
            Assert.That(_backend.SceneLoads, Is.Empty);
            Assert.That(ObserveFailure(during!.Value), Is.InstanceOf<ObjectDisposedException>());
            Assert.That(_assets.FindLoadedSceneForTests(SceneId), Is.Null);
            Assert.That(Result(LoadScene()).Name, Is.EqualTo("fresh"));
            Assert.That(_backend.SceneLoads, Has.Count.EqualTo(1));
        }

        private UniTask<ISceneHandle> LoadScene()
        {
            var description = new SceneAssetDescription();
            description.AddPayload("", new AssetReference("00000000000000000000000000000d12"));
            return _assets.LoadSceneAsync(SceneId, description);
        }

        private static Exception? ObserveFailure<T>(UniTask<T> task)
        {
            try { Result(task); }
            catch (Exception ex) { return ex; }
            return null;
        }

        private UniTask<IAssetHandle<TextAsset>> Load(AssetOwner owner, CancellationToken ct = default)
            => _assets.LoadAssetAsync<TextAsset>(Key, owner, ct);

        private static void AssertCanceledBy(UniTask<IAssetHandle<TextAsset>> load, CancellationToken token)
        {
            Assert.That(load.Status, Is.EqualTo(UniTaskStatus.Canceled));
            var canceled = Assert.Catch<OperationCanceledException>(() => Result(load));
            Assert.That(canceled!.CancellationToken, Is.EqualTo(token));
        }

        private void AssertPending(UniTask<IAssetHandle<TextAsset>> first, UniTask<IAssetHandle<TextAsset>> second)
        {
            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(_backend.AssetLoads, Has.Count.EqualTo(1));
            Assert.That(_assets.GetOwners(Key), Is.Empty);
        }

        private static T Result<T>(UniTask<T> task) => task.GetAwaiter().GetResult();
        private LifetimeAsset NewToken(string text) => new(Track(new TextAsset(text)));

        private T Track<T>(T obj) where T : Object
        {
            _objects.Add(obj);
            return obj;
        }
    }
}
