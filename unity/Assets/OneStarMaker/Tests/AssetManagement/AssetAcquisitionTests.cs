#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using Unity.Profiling;
using UnityEngine;

namespace OneStarMaker.Tests.AssetManagement
{
    public sealed class AssetAcquisitionTests
    {
        private static readonly AssetOwner Scene = AssetOwner.Scene("Title");
        private static readonly AssetOwner Bind = AssetOwner.FromGameObjectId(42);
        private static readonly DummyBackend Backend = new();

        private static AssetAcquisition Add(AssetRegistry registry, string key, AssetOwner owner)
        {
            var acquisition = new AssetAcquisition(owner);
            var source = AssetKey.FromAddress(key);
            registry.Acquire(key, source, Backend, acquisition, source.Type, false);
            return acquisition;
        }

        [Test]
        public void RejectsRebindingAndMissingOwnerWithoutDecrement()
        {
            var registry = new AssetRegistry();
            var key = AssetKey.FromAddress("a");
            var item = new AssetAcquisition(AssetOwner.App);
            Assert.That(registry.Release(item), Is.Null);
            var row = registry.Acquire("a", key, Backend, item, key.Type, false);
            Assert.Throws<InvalidOperationException>(() => registry.Acquire("a", key, Backend, item, key.Type, false));
            Assert.That(row.RefCount, Is.EqualTo(1));
            Assert.That(row.Owners, Is.EqualTo(new[] { AssetOwner.App }));
            row.Owners.Clear();
            Assert.Throws<InvalidOperationException>(() => registry.Release(item));
            Assert.That(row.RefCount, Is.EqualTo(1));
            Assert.That(registry.CaptureRetention().RefCountMismatches, Is.EqualTo(1));
            row.Owners.Add(AssetOwner.App);
            Assert.That(registry.Release(item), Is.SameAs(row));
            Assert.Throws<InvalidOperationException>(() => registry.Acquire("b", key, Backend, item, key.Type, false));
            Assert.That(registry.AssetCount, Is.Zero);
        }

        private static AssetAcquisition[] Compact(AssetRegistry registry, AssetOwner owner)
        {
            // 中間・先頭の重複を返す。最後の一回で 7 枠中 3 件になり、詰め直しが起きる。
            var all = new[] { "c", "a", "b", "c", "a", "b", "c" }
                .Select(key => Add(registry, key, owner)).ToArray();
            foreach (var i in new[] { 3, 0, 2, 4 })
                Assert.That(registry.Release(all[i]), Is.Null);
            return new[] { all[1], all[5], all[6] };
        }

        [Test]
        public void MixedKeysCloseInOrder()
        {
            foreach (var owner in new[] { Scene, Bind })
            {
                var registry = new AssetRegistry();
                var live = Compact(registry, owner);
                var released = owner == Scene
                    ? registry.ReleaseSceneOwned(Scene.Id)
                    : registry.ReleaseGameObjectOwned(Bind.GameObjectId);
                Assert.That(released, Is.EqualTo(live.Select(x => x.Asset)));
                Assert.That(released.Select(x => x.Key), Is.EqualTo(new[] { "a", "b", "c" }));
                Assert.That(live.All(x => x.IsClosed && x.Position == -1), Is.True);
                Assert.That(registry.GetScope(owner), Is.Null);
                Assert.That(registry.AssetCount, Is.Zero);
            }
        }

        [Test]
        public void ScopeStorageTracksLiveCount()
        {
            var registry = new AssetRegistry();
            foreach (var owner in new[] { Scene, Bind })
            {
                var live = Compact(registry, owner);
                var scope = registry.GetScope(owner)!;
                Assert.That((scope.Count, scope.LiveCount), Is.EqualTo((3, 3)));
                for (int i = 0; i < live.Length; i++)
                {
                    Assert.That(live[i].Position, Is.EqualTo(i));
                    Assert.That(scope[i], Is.SameAs(live[i]));
                }
                foreach (var item in live)
                    Assert.That(registry.Release(item), Is.SameAs(item.Asset));
                Assert.That((scope.Count, scope.LiveCount), Is.EqualTo((0, 0)));

                var held = Add(registry, "x", owner);
                for (int i = 0; i < 10000; i++)
                {
                    var transient = Add(registry, "x", owner);
                    registry.Release(transient);
                    if (scope.Count > 2 || scope.LiveCount != 1 || scope[0] != held ||
                        (scope.Count == 2 && scope[1] != null) || transient.Position != -1)
                        Assert.Fail($"{owner}, iteration {i}: released acquisition retained");
                }
                Assert.That(registry.GetScope(owner), Is.SameAs(scope));
                Assert.That(held.Position, Is.Zero);
            }
            var retention = registry.CaptureRetention();
            Assert.That((retention.Scene.Total, retention.Bind.Total, retention.RefCountMismatches), Is.EqualTo((1, 1, 0)));
        }

        [Test]
        public void GeneratedSequencesMatchLiveAcquisitions()
        {
            var random = new System.Random(20261223);
            var keys = new[] { "a", "b" };
            var owners = new[] { AssetOwner.App, AssetOwner.Manual, Scene, Bind };
            for (int sequence = 0; sequence < 256; sequence++)
            {
                var registry = new AssetRegistry();
                var history = new List<string>();
                var handles = new List<AssetAcquisition>();
                // 通し番号は一覧の添字。実装の Position や IsClosed を期待値には使わない。
                var model = new List<(string key, AssetOwner owner, bool live)>();
                for (int step = 0; step < 32; step++)
                {
                    var before = registry.GetAllLoadedAssets();
                    IReadOnlyList<AssetRegistry.LoadedAsset> released;
                    int op = random.Next(8);
                    if (op < 3 || handles.Count == 0)
                    {
                        var key = keys[random.Next(keys.Length)];
                        var owner = owners[random.Next(owners.Length)];
                        history.Add($"+{model.Count} {key} {owner}");
                        model.Add((key, owner, true));
                        handles.Add(Add(registry, key, owner));
                        released = Array.Empty<AssetRegistry.LoadedAsset>();
                    }
                    else if (op < 5)
                    {
                        int id = random.Next(handles.Count);
                        history.Add($"-{id}");
                        model[id] = (model[id].key, model[id].owner, false);
                        var last = registry.Release(handles[id]);
                        released = last == null ? Array.Empty<AssetRegistry.LoadedAsset>() : new[] { last };
                    }
                    else
                    {
                        history.Add(op == 7 ? "all" : op == 6 ? "bind" : "scene");
                        for (int id = 0; id < model.Count; id++)
                        {
                            var entry = model[id];
                            if (op == 7 || entry.owner == (op == 6 ? Bind : Scene))
                                model[id] = (entry.key, entry.owner, false);
                        }
                        released = op == 7 ? registry.ReleaseAllAssets() :
                            op == 6 ? registry.ReleaseGameObjectOwned(Bind.GameObjectId) : registry.ReleaseSceneOwned(Scene.Id);
                    }

                    string trace = $"sequence={sequence}, step={step}: {string.Join(", ", history)}";
                    var live = model.Where(entry => entry.live).ToArray();
                    Assert.That(released, Is.EquivalentTo(before.Where(row => !live.Any(x => x.key == row.Key))), trace);
                    Assert.That(registry.AssetCount, Is.EqualTo(live.Select(x => x.key).Distinct().Count()), trace);
                    foreach (var key in keys)
                    {
                        var expected = live.Where(x => x.key == key).Select(x => x.owner).ToArray();
                        Assert.That(registry.TryGetAsset(key, out var row), Is.EqualTo(expected.Length > 0), trace);
                        if (expected.Length == 0) continue;
                        Assert.That(row.RefCount, Is.EqualTo(expected.Length), trace);
                        Assert.That(row.Owners, Is.EquivalentTo(expected), trace);
                    }
                }
            }
        }

        [Test]
        public void SyncHitAllocatesOneHandle()
        {
            const int iterations = 1024;
            var assets = new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend());
            var key = AssetKey.FromAddress("Alloc.txt");
            var held = assets.LoadAppAssetSync<TextAsset>(key);
            var value = held.Value;
            try
            {
                Assert.That(held, Is.InstanceOf<AssetAcquisition>());
                for (int i = 0; i < 128; i++)
                    assets.Release(assets.LoadAppAssetSync<TextAsset>(key));

                const ProfilerRecorderOptions options = ProfilerRecorderOptions.SumAllSamplesInFrame |
                    ProfilerRecorderOptions.CollectOnlyOnCurrentThread;
                using var recorder = new ProfilerRecorder(ProfilerCategory.Internal, "GC.Alloc", 1, options);
                Assert.That(recorder.Valid, Is.True);
                long Measure(Action body)
                {
                    recorder.Start();
                    try { for (int i = 0; i < iterations; i++) body(); }
                    finally { recorder.Stop(); }
                    long count = recorder.Count == 0 ? 0L : recorder.GetSample(0).Count;
                    recorder.Reset();
                    return count;
                }

                int acquisitions = 0, releases = 0;
                long empty = Measure(() => { });
                long single = Measure(() => GC.KeepAlive(new byte[4096]));
                long doubleAllocation = Measure(() =>
                {
                    GC.KeepAlive(new byte[4096]);
                    GC.KeepAlive(new byte[4096]);
                });
                long hit = Measure(() =>
                {
                    var handle = assets.LoadAppAssetSync<TextAsset>(key);
                    acquisitions++;
                    assets.Release(handle);
                    releases++;
                });
                TestContext.Out.WriteLine($"GC.Alloc events: empty={empty} one={single} two={doubleAllocation} " +
                    $"sync={hit} acquisitions={acquisitions} releases={releases}");
                Assert.That((empty, single, doubleAllocation), Is.EqualTo((0L, 1024L, 2048L)));
                Assert.That((acquisitions, releases), Is.EqualTo((iterations, iterations)));
                Assert.That(hit, Is.EqualTo(iterations));
                Assert.That(held.Value, Is.SameAs(value));
                Assert.That(assets.GetOwners(key), Is.EqualTo(new[] { AssetOwner.App }));
            }
            finally
            {
                assets.ReleaseAll();
                UnityEngine.Object.DestroyImmediate(value);
            }
        }

        private sealed class DummyBackend : IBackendAsset
        {
            public UnityEngine.Object? Asset => null;
            public bool IsValid => true;
        }
    }
}
