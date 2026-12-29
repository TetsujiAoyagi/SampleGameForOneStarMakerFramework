#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Cache;
using OneStarMaker.Runtime.AssetManagement.Internal;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.AssetManagement
{
    /// <summary>
    /// 常駐キャッシュを挟んだときの asset 寿命契約を検証する。
    ///
    /// <para>
    /// キャッシュの有無で「backend へ release が届くタイミング」が変わるのが本質。
    /// hit した再ロードは backend を叩き直さず、キャッシュ無効時は release が即座に貫通する。
    /// Scene owner の解放はキャッシュへの退避であって backend release ではない。
    /// </para>
    /// </summary>
    [TestFixture]
    public class AssetManagementCacheTests
    {
        private FakeAssetBackend _backend = null!;
        private Runtime.AssetManagement.AssetManagement _assetManagement = null!;
        private Dictionary<AssetType, long> _budgets = null!;
        private double _clock;

        [SetUp]
        public void SetUp()
        {
            _clock = 0.0;
            _backend = new FakeAssetBackend();
            _budgets = new Dictionary<AssetType, long>
            {
                [AssetType.Prefab] = 1024 * 1024,
                [AssetType.Texture] = 1024 * 1024,
            };
            _assetManagement = CreateAssetManagementWithCache();
        }

        [UnityTest]
        public IEnumerator Cache_CanceledToken_LeavesTheCachedAssetInPlace() => UniTask.ToCoroutine(async () =>
        {
            var key = AssetKey.FromAddress("Assets/Prefabs/CanceledHit.prefab");
            _assetManagement.Release(await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Manual));
            using var source = new CancellationTokenSource();
            source.Cancel();

            System.OperationCanceledException? canceled = null;
            try { await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Manual, source.Token); }
            catch (System.OperationCanceledException ex) { canceled = ex; }

            Assert.That(canceled, Is.Not.Null);
            Assert.That(canceled!.CancellationToken, Is.EqualTo(source.Token));
            Assert.That(_assetManagement.GetOwners(key), Is.Empty);
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(0));
            await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Manual);
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(1), "cache から取れる");
        });

        [UnityTest]
        public IEnumerator Cache_LoadReleaseLoad_ReusesBackendWithoutRelease() => UniTask.ToCoroutine(async () =>
        {
            var key = AssetKey.FromAddress("Assets/Prefabs/Cached.prefab");

            var first = await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Manual);
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(1));

            _assetManagement.Release(first);
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(0));

            var second = await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Manual);
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(1));
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(0));
            Assert.That(second.IsValid, Is.True);
        });

        [UnityTest]
        public IEnumerator NoCache_ReleaseImmediatelyCallsBackend() => UniTask.ToCoroutine(async () =>
        {
            _assetManagement = new Runtime.AssetManagement.AssetManagement(_backend, cache: null);

            var key = AssetKey.FromAddress("Assets/Prefabs/Uncached.prefab");
            var handle = await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Manual);

            _assetManagement.Release(handle);

            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(1));
        });

        [UnityTest]
        public IEnumerator InstantiateAsync_ReleasesImmediatelyWithoutCaching() => UniTask.ToCoroutine(async () =>
        {
            var go = await _assetManagement.InstantiateAsync(
                AssetKey.FromAddress("Assets/Prefabs/Enemy.prefab"));

            // batchmode(-nographics)では OnDestroy 経由の破棄通知が発火しないため、
            // 破棄通知を直接呼んで「インスタンスは Store されず即 backend.Release される」ことを決定論的に検証する。
            var instanceId = EntityId.ToULong(go.GetEntityId());
            _assetManagement.NotifyGameObjectDestroyed(instanceId);

            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(1));

            Object.DestroyImmediate(go);
        });

        [UnityTest]
        public IEnumerator SceneOwnedAsset_StoredOnReleaseScene_AndReusedOnNextLoad() => UniTask.ToCoroutine(async () =>
        {
            var key = AssetKey.FromAddress("Assets/Prefabs/SceneShared.prefab");

            await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Scene("Battle"));
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(1));

            _assetManagement.ReleaseScene("Battle");
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(0));

            await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Scene("Next"));
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(1));
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(0));
        });

        [UnityTest]
        public IEnumerator ReleaseAll_ReleasesCachedAssetsViaClear() => UniTask.ToCoroutine(async () =>
        {
            var key = AssetKey.FromAddress("Assets/Prefabs/AppA.prefab");
            var handle = await _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Manual);

            _assetManagement.Release(handle);
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(0));

            _assetManagement.ReleaseAll();
            Assert.That(_backend.ReleaseCallCount, Is.EqualTo(1));
        });

        [UnityTest]
        public IEnumerator Cache_OverBudget_EvictsToBackendReleasedAssets() => UniTask.ToCoroutine(async () =>
        {
            _budgets[AssetType.Texture] = 100;
            _assetManagement = CreateAssetManagementWithCache(fixedBytes: 60);

            var keyA = AssetKey.FromAddress("Assets/Textures/A.png");
            var keyB = AssetKey.FromAddress("Assets/Textures/B.png");

            var handleA = await _assetManagement.LoadAssetAsync<Texture2D>(keyA, AssetOwner.Manual);
            var handleB = await _assetManagement.LoadAssetAsync<Texture2D>(keyB, AssetOwner.Manual);
            Assert.That(_backend.LoadAssetCallCount, Is.EqualTo(2));

            _assetManagement.Release(handleA);
            _assetManagement.Release(handleB);

            Assert.That(_backend.ReleasedAssets, Has.Count.EqualTo(1));
        });

        /// <summary>Scene の返却で cache があふれ、追い出した asset が返せなくても、その asset は次の返却で 1 回だけ返る。</summary>
        [UnityTest]
        public IEnumerator EvictionThatCannotReturn_IsReturnedByTheNextSceneRelease() => UniTask.ToCoroutine(async () =>
        {
            _budgets[AssetType.Prefab] = 60; // 1 件（50）だけ入る。
            var first = await _assetManagement.LoadAssetAsync<GameObject>(AssetKey.FromAddress("Assets/Prefabs/First.prefab"), AssetOwner.Scene("Title"));
            var firstBackend = ((AssetAcquisition)first).Asset!.Backend;
            _assetManagement.ReleaseScene("Title");
            await _assetManagement.LoadAssetAsync<GameObject>(AssetKey.FromAddress("Assets/Prefabs/Second.prefab"), AssetOwner.Scene("Title"));
            await FailOnceAndReturn(firstBackend);
        });

        /// <summary>同じ key の asset が後から cache に入り、入れ替えた旧い asset が返せない時も同じ。</summary>
        [UnityTest]
        public IEnumerator ReplacementThatCannotReturn_IsReturnedByTheNextSceneRelease() => UniTask.ToCoroutine(async () =>
        {
            var key = AssetKey.FromAddress("Assets/Prefabs/Same.prefab");
            var gate = _backend.AssetLoadGate = new UniTaskCompletionSource();
            var pending = _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Scene("Title"));
            var early = _assetManagement.LoadAppAssetSync<GameObject>(key);
            var earlyBackend = ((AssetAcquisition)early).Asset!.Backend;
            _assetManagement.Release(early);
            gate.TrySetResult();
            await pending;
            await FailOnceAndReturn(earlyBackend);
        });

        /// <summary>入れ替えた旧い asset の返却の中で全部の返却が走ったら、新しい asset も、同じ Scene の残りも、cache に残さず返す。</summary>
        [UnityTest]
        public IEnumerator ReleaseAllInsideTheReplacement_LeavesNothingInTheCache([Values] bool fails) => UniTask.ToCoroutine(async () =>
        {
            var key = AssetKey.FromAddress("Assets/Prefabs/Same.prefab");
            var gate = _backend.AssetLoadGate = new UniTaskCompletionSource();
            var pending = _assetManagement.LoadAssetAsync<GameObject>(key, AssetOwner.Scene("Title"));
            var early = _assetManagement.LoadAppAssetSync<GameObject>(key);
            var earlyBackend = ((AssetAcquisition)early).Asset!.Backend;
            _assetManagement.Release(early);
            gate.TrySetResult();
            var same = ((AssetAcquisition)await pending).Asset!.Backend;
            var other = ((AssetAcquisition)await _assetManagement.LoadAssetAsync<GameObject>(
                AssetKey.FromAddress("Assets/Prefabs/Other.prefab"), AssetOwner.Scene("Title"))).Asset!.Backend;
            var entered = false;
            _backend.BeforeRelease = asset =>
            {
                if (asset != earlyBackend || entered) return;
                entered = true;
                _assetManagement.ReleaseAll();
                if (fails) throw new System.InvalidOperationException("return fault");
            };

            if (fails) Assert.Throws<System.InvalidOperationException>(() => _assetManagement.ReleaseScene("Title"));
            else _assetManagement.ReleaseScene("Title");

            Assert.That(entered, Is.True);
            Assert.That(_assetManagement.CaptureRetention().CacheEntries, Is.Zero, "終わった後の cache に何も残らない");
            Assert.That(_backend.ReleasedAssets, Is.EquivalentTo(fails ? new[] { same, other } : new[] { earlyBackend, same, other }), "1 回ずつ返る");
        });

        private UniTask FailOnceAndReturn(IBackendAsset stuck)
        {
            _backend.BeforeRelease = asset => { if (asset == stuck) throw new System.InvalidOperationException("return fault"); };
            Assert.Throws<System.InvalidOperationException>(() => _assetManagement.ReleaseScene("Title"));
            Assert.That(_backend.ReleasedAssets, Is.Empty);
            Assert.That(_assetManagement.CaptureRetention().CacheEntries, Is.EqualTo(1), "新しい asset は cache に入っている");
            _backend.BeforeRelease = null;
            _assetManagement.ReleaseScene("Title");
            Assert.That(_backend.ReleasedAssets, Is.EqualTo(new[] { stuck }));
            _assetManagement.ReleaseAll();
            Assert.That(_backend.ReleasedAssets, Has.Count.EqualTo(2));
            return UniTask.CompletedTask;
        }

        private Runtime.AssetManagement.AssetManagement CreateAssetManagementWithCache(long fixedBytes = 50)
        {
            var cache = new AssetResidentCache(
                new FakeBudgetProvider(_budgets),
                halfLifeSeconds: 300f,
                _backend.Release,
                _ => fixedBytes,
                () => _clock);

            return new Runtime.AssetManagement.AssetManagement(_backend, cache);
        }

        private sealed class FakeBudgetProvider : IBudgetProvider
        {
            private readonly Dictionary<AssetType, long> _budgets;

            public FakeBudgetProvider(Dictionary<AssetType, long> budgets)
            {
                _budgets = budgets;
            }

            public long GetBudgetBytes(AssetType type)
            {
                return _budgets.TryGetValue(type, out var bytes) ? bytes : 0;
            }
        }
    }
}
