#nullable enable

using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Cache;
using OneStarMaker.Runtime.AssetManagement.Internal;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Manager = OneStarMaker.Runtime.AssetManagement.AssetManagement;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.AssetManagement
{
    public sealed class AssetReleaseTests
    {
        private static readonly AssetKey Key = AssetKey.FromAddress("Shared.txt");
        private static readonly AssetOwner Title = AssetOwner.Scene("Title");
        private FakeAssetBackend _backend = null!;
        private Manager _assets = null!;

        [SetUp]
        public void SetUp()
        {
            _backend = new FakeAssetBackend();
            _assets = new Manager(_backend);
        }

        [TearDown]
        public void TearDown()
        {
            _assets.ReleaseAll();
            foreach (var item in _backend.ReleasedAssets)
                if (item.Asset != null) Object.DestroyImmediate(item.Asset);
        }

        private void Check(int releases, params AssetOwner[] live)
        {
            Assert.That(_assets.GetOwners(Key), Is.EquivalentTo(live));
            foreach (var owner in new[] { AssetOwner.App, AssetOwner.Manual, Title }.Concat(live).Distinct())
                Assert.That(_assets.GetOwnedAssets(owner), Is.EqualTo(live.Contains(owner) ? new[] { Key } : Array.Empty<AssetKey>()));
            var registry = _assets.CaptureRetention().Registry;
            Assert.That(registry.RefCountMismatches, Is.Zero);
            Assert.That(registry.Entries, Is.EqualTo(live.Length == 0 ? 0 : 1));
            Assert.That((registry.App, registry.Manual, registry.Scene.Total, registry.Bind.Total),
                Is.EqualTo((live.Count(x => x == AssetOwner.App), live.Count(x => x == AssetOwner.Manual),
                    live.Count(x => x == Title), live.Count(x => x.Kind == AssetOwnerKind.GameObject))));
            Assert.That(_backend.ReleasedAssets.Count, Is.EqualTo(releases));
        }

        private static void Visible(TextAsset? value, params IAssetHandle<TextAsset>[] handles)
        {
            Assert.That(value != null, Is.True);
            foreach (var handle in handles)
            {
                Assert.That(handle.IsValid, Is.True);
                Assert.That(handle.Value, Is.SameAs(value));
            }
        }

        private static void Expired(params IAssetHandle<TextAsset>[] handles)
        {
            foreach (var handle in handles)
            {
                Assert.That(handle.IsValid, Is.False);
                Assert.That(handle.Value, Is.Null);
            }
        }

        [Test]
        public async Task SceneEndKeepsAppAndLaterScene()
        {
            var app = _assets.LoadAppAssetSync<TextAsset>(Key);
            var value = app.Value;
            var early = await _assets.LoadAssetAsync<TextAsset>(Key, Title);
            Check(0, AssetOwner.App, Title);
            _assets.Release(early);
            Check(0, AssetOwner.App);
            Visible(value, early, app);
            _assets.ReleaseScene("Title");
            Check(0, AssetOwner.App);
            Visible(value, app);
            _assets.Release(app);
            Check(1);
            Expired(app, early);

            var desc = new SceneAssetDescription { SceneIdentity = "Title" };
            desc.AddPayload(string.Empty, new AssetReference("Assets/Scenes/Title.unity"));
            await _assets.LoadSceneAsync("Title", desc);
            app = _assets.LoadAppAssetSync<TextAsset>(Key);
            value = app.Value;
            var old = await _assets.LoadAssetAsync<TextAsset>(Key, Title);
            Assert.Throws<InvalidOperationException>(() => _assets.ReleaseScene("Title"));
            Check(1, AssetOwner.App, Title);
            Visible(value, old, app);
            await _assets.UnloadSceneAsync("Title");
            _assets.ReleaseScene("Title");
            Check(1, AssetOwner.App);
            Visible(value, old, app);
            var later = await _assets.LoadAssetAsync<TextAsset>(Key, Title);
            _assets.Release(old);
            Check(1, AssetOwner.App, Title);
            Visible(value, app, later);
            _assets.ReleaseScene("Title");
            Check(1, AssetOwner.App);
            _assets.Release(app);
            Check(2);
            Expired(app, old, later);
        }

        [Test]
        public async Task ReplayKeepsSameOwner()
        {
            var first = await _assets.LoadAssetAsync<TextAsset>(Key, AssetOwner.Manual);
            var second = await _assets.LoadAssetAsync<TextAsset>(Key, AssetOwner.Manual);
            var value = first.Value;
            Check(0, AssetOwner.Manual, AssetOwner.Manual);
            _assets.Release(first);
            Check(0, AssetOwner.Manual);
            _assets.Release(first);
            Check(0, AssetOwner.Manual);
            Visible(value, first, second);
            _assets.Release(second);
            Check(1);
            Expired(first, second);
            var next = await _assets.LoadAssetAsync<TextAsset>(Key, AssetOwner.Manual);
            value = next.Value;
            _assets.Release(first);
            Check(1, AssetOwner.Manual);
            Visible(value, next);
            _assets.Release(next);
            Check(2);

            var app = _assets.LoadAppAssetSync<TextAsset>(Key);
            value = app.Value;
            var asyncApp = await _assets.LoadAssetAsync<TextAsset>(Key, AssetOwner.App);
            _assets.Release(app);
            Check(2, AssetOwner.App);
            _assets.Release(app);
            Check(2, AssetOwner.App);
            Visible(value, asyncApp);
            _assets.Release(asyncApp);
            Check(3);
        }

        [Test]
        public void ForeignAndInvalidHandles()
        {
            var other = new Manager(_backend);
            try
            {
                var local = _assets.LoadAppAssetSync<TextAsset>(Key);
                var foreign = other.LoadAppAssetSync<TextAsset>(Key);
                var a = local.Value;
                var b = foreign.Value;
                Assert.Throws<ArgumentNullException>(() => _assets.Release(null!));
                Assert.Throws<ArgumentException>(() => _assets.Release(new ExternalHandle()));
                _assets.Release(foreign);
                Check(0, AssetOwner.App);
                Assert.That(other.GetOwners(Key), Is.EqualTo(new[] { AssetOwner.App }));
                Visible(a, local);
                Visible(b, foreign);
                other.Release(foreign);
                Check(1, AssetOwner.App);
                Expired(foreign);
                _assets.Release(local);
                Check(2);
            }
            finally { other.ReleaseAll(); }
        }

        [Test]
        public async Task BindEndKeepsOtherAcquisitions()
        {
            var go = new GameObject("Bound");
            var bind = AssetOwner.Bind(go);
            try
            {
                var early = await _assets.LoadAssetAsync<TextAsset>(Key, bind);
                Check(0, bind);
                _assets.Release(early);
                Check(1);
                var manual = await _assets.LoadAssetAsync<TextAsset>(Key, AssetOwner.Manual);
                var value = manual.Value;
                _assets.NotifyGameObjectDestroyed(bind.GameObjectId);
                Check(1, AssetOwner.Manual);
                Visible(value, manual);
                _assets.Release(manual);
                Check(2);
            }
            finally { Object.DestroyImmediate(go); }

            go = new GameObject("Shared");
            bind = AssetOwner.Bind(go);
            try
            {
                var app = _assets.LoadAppAssetSync<TextAsset>(Key);
                var value = app.Value;
                var first = await _assets.LoadAssetAsync<TextAsset>(Key, bind);
                var second = await _assets.LoadAssetAsync<TextAsset>(Key, bind);
                Check(2, AssetOwner.App, bind, bind);
                Assert.That(((AssetAcquisition)second).Position, Is.EqualTo(1));
                Assert.That(_assets.GetAcquisitionForTests(bind, 1), Is.SameAs(second));
                _assets.Release(first);
                Check(2, AssetOwner.App, bind);
                _assets.NotifyGameObjectDestroyed(bind.GameObjectId);
                Check(2, AssetOwner.App);
                Assert.That(_assets.GetOwnedAssets(bind), Is.Empty);
                _assets.NotifyGameObjectDestroyed(bind.GameObjectId);
                Check(2, AssetOwner.App);
                _assets.Release(second);
                Check(2, AssetOwner.App);
                Visible(value, app);
                _assets.Release(app);
                Check(3);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public async Task ReleaseAllAndCacheReuse()
        {
            var cache = new AssetResidentCache(new Budget(), 300f, _backend.Release, _ => 1L, () => 0d);
            _assets = new Manager(_backend, cache);
            // FakeAssetBackend が無効化しない token でも、古い項目自体が無効にならなければならない。
            var token = new PersistentAsset();
            cache.Store(Key.Canonical, Key.Type, token);
            var first = _assets.LoadAppAssetSync<TextAsset>(Key);
            var second = await _assets.LoadAssetAsync<TextAsset>(Key, Title);
            var old = ((AssetAcquisition)first).Asset!;
            Check(0, AssetOwner.App, Title);
            Visible(token.Asset, first, second);
            _assets.ReleaseAll();
            Check(1);
            Assert.That(old.RefCount, Is.Zero);
            Assert.That(old.Owners, Is.Empty);
            Assert.That(token.IsValid, Is.True);
            Expired(first, second);
            _assets.ReleaseAll();
            Check(1);

            var next = _assets.LoadAppAssetSync<TextAsset>(Key);
            var value = next.Value;
            _assets.Release(first);
            Check(1, AssetOwner.App);
            Visible(value, next);
            var shared = await _assets.LoadAssetAsync<TextAsset>(Key, Title);
            _assets.Release(next);
            Assert.That(_assets.CaptureRetention().CacheEntries, Is.Zero);
            Check(1, Title);
            Visible(value, next, shared);
            _assets.ReleaseScene("Title");
            Check(1);
            Assert.That(_assets.CaptureRetention().CacheEntries, Is.EqualTo(1));
            Expired(next, shared);
            var again = await _assets.LoadAssetAsync<TextAsset>(Key, Title);
            _assets.Release(shared);
            Check(1, Title);
            Assert.That(_assets.CaptureRetention().CacheEntries, Is.Zero);
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(1));
            Expired(next, shared);
            Visible(value, again);
            _assets.Release(again);
            Check(1);
            Assert.That(_assets.CaptureRetention().CacheEntries, Is.EqualTo(1));
            _assets.ReleaseAll();
            Check(2);
            Assert.That(_assets.CaptureRetention().CacheEntries, Is.Zero);
        }

        [Test]
        public void ReentrantReleaseAllReturnsEachCachedAssetOnce()
        {
            bool reentered = false;
            long? entriesAtRelease = null;
            var cache = new AssetResidentCache(new Budget(), 300f, asset =>
            {
                if (!reentered)
                {
                    reentered = true;
                    entriesAtRelease = _assets.CaptureRetention().CacheEntries;
                    _assets.ReleaseAll();
                }
                _backend.Release(asset);
            }, _ => 1L, () => 0d);
            _assets = new Manager(_backend, cache);
            var first = _assets.LoadAppAssetSync<TextAsset>(Key);
            var second = _assets.LoadAppAssetSync<TextAsset>(AssetKey.FromAddress("Other.txt"));
            var a = ((AssetAcquisition)first).Asset!.Backend;
            var b = ((AssetAcquisition)second).Asset!.Backend;
            _assets.Release(first);
            _assets.Release(second);
            Assert.That(_assets.CaptureRetention().CacheEntries, Is.EqualTo(2));
            Assert.That(_backend.ReleasedAssets, Is.Empty);

            try { _assets.ReleaseAll(); }
            finally
            {
                // 二重返却後に列挙が例外で止まっても、各項目の返却数を残す。
                TestContext.Out.WriteLine($"entries at first callback={entriesAtRelease}, " +
                    $"releases A={_backend.ReleasedAssets.Count(x => x == a)}, B={_backend.ReleasedAssets.Count(x => x == b)}");
            }
            Assert.That(entriesAtRelease, Is.Zero);
            Assert.That(_backend.ReleasedAssets, Is.EqualTo(new[] { a, b }));
            Assert.That(cache.GetSnapshot().ResidentBytes, Is.Empty);
            _assets.ReleaseAll();
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(2));
        }

        [Test]
        public async Task InstanceNotificationBypassesCache()
        {
            var cache = new AssetResidentCache(new Budget(), 300f, _backend.Release, _ => 1L, () => 0d);
            _assets = new Manager(_backend, cache);
            var prefab = AssetKey.FromAddress("Test.prefab");
            var instance = await _assets.InstantiateAsync(prefab);
            try
            {
                var owner = AssetOwner.Bind(instance);
                Assert.That(_assets.GetOwnedAssets(owner), Is.EqualTo(new[] { prefab }));
                _assets.NotifyGameObjectDestroyed(owner.GameObjectId);
                Assert.That(_assets.GetOwnedAssets(owner), Is.Empty);
                Assert.That(_assets.CaptureRetention().CacheEntries, Is.Zero);
                Assert.That(_backend.ReleaseCallCount, Is.EqualTo(1));
                _assets.NotifyGameObjectDestroyed(owner.GameObjectId);
                Assert.That(_backend.ReleaseCallCount, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        private sealed class PersistentAsset : IBackendAsset
        {
            internal TextAsset Asset { get; } = new("persistent");
            Object IBackendAsset.Asset => Asset;
            public bool IsValid => true;
        }

        private sealed class Budget : IBudgetProvider
        {
            public long GetBudgetBytes(AssetType type) => 1024;
        }

        private sealed class ExternalHandle : IAssetHandle
        {
            public string Key => AssetReleaseTests.Key.Canonical;
            public bool IsValid => true;
        }
    }
}
