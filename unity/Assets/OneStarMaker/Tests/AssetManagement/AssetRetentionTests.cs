#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Cache;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.AssetTelemetry;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Tests.SceneSystem;
using UnityEngine;

namespace OneStarMaker.Tests.AssetManagement
{
    public sealed class AssetRetentionTests : SceneDirectorTestBase
    {
        [Test]
        public async Task SnapshotCountsSharedAndReleasedOwners()
        {
            var backend = new FakeAssetBackend();
            var cache = new AssetResidentCache(new FixedBudget(), 300f, backend.Release, _ => 1L, () => 0d);
            var assets = new Runtime.AssetManagement.AssetManagement(backend, cache);
            Assert.That(AssetManagement.CaptureRetention().CacheConfigured, Is.False);
            Assert.That(AssetManagement.CaptureRetention().CacheEntries, Is.Null);
            Assert.That(assets.CaptureRetention().CacheEntries, Is.Zero);
            var key = AssetKey.FromAddress("Retention.txt");
            var app = await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.App);
            var value = app.Value;
            var gameObject = new GameObject("Retention owner");
            var bound = AssetOwner.Bind(gameObject);
            try
            {
                var manual = await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.Manual);
                await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.Scene("Title"));
                await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.Scene("Title"));
                await assets.LoadAssetAsync<TextAsset>(key, bound);
                var shared = assets.CaptureRetention().Registry;
                Assert.That(shared.Entries, Is.EqualTo(1));
                Assert.That(shared.RefCountMismatches, Is.Zero);
                Assert.That((shared.App, shared.Manual, shared.Scene.Total, shared.Bind.Total), Is.EqualTo((1, 1, 2, 1)));
                Assert.That(shared.Scene.Owners!["Title"], Is.EqualTo(2));
                Assert.That(shared.Bind.Owners![bound.GameObjectId.ToString(CultureInfo.InvariantCulture)], Is.EqualTo(1));
                assets.ReleaseScene("Title");
                assets.NotifyGameObjectDestroyed(bound.GameObjectId);
                assets.Release(manual);
                var after = assets.CaptureRetention();
                Assert.That((after.Registry.App, after.Registry.Manual, after.Registry.Scene.Total, after.Registry.Bind.Total),
                    Is.EqualTo((1, 0, 0, 0)));
                Assert.That(after.Registry.Scene.Owners, Is.Empty);
                Assert.That(after.Registry.Entries, Is.EqualTo(1));
                Assert.That(after.CacheEntries, Is.Zero);
                assets.Release(app);
                var stored = assets.CaptureRetention();
                Assert.That(stored.Registry.Entries, Is.Zero);
                Assert.That(stored.CacheEntries, Is.EqualTo(1));

                for (int i = 1; i <= 65; i++)
                {
                    await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.Scene("Scene" + i));
                    if (i <= 64)
                        await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.FromGameObjectId((ulong)i));
                    if (i == 64)
                    {
                        var atLimit = assets.CaptureRetention();
                        Assert.That(atLimit.CacheEntries, Is.Zero);
                        Assert.That(atLimit.Registry.Scene.Owners!.Count, Is.EqualTo(64));
                        Assert.That(atLimit.Registry.Bind.Owners!.Count, Is.EqualTo(64));
                    }
                }

                var overflow = assets.CaptureRetention().Registry;
                Assert.That(overflow.Scene.Total, Is.EqualTo(65));
                Assert.That(overflow.Scene.Owners, Is.Null);
                Assert.That(overflow.Bind.Owners!.Count, Is.EqualTo(64));
                await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.FromGameObjectId(65));
                var bindOverflow = assets.CaptureRetention().Registry;
                Assert.That(bindOverflow.Bind.Total, Is.EqualTo(65));
                Assert.That(bindOverflow.Bind.Owners, Is.Null);
                Assert.That(backend.LoadAssetCallCount, Is.EqualTo(1));

                var registry = new AssetRegistry();
                var backendAsset = await backend.LoadAssetAsync<TextAsset>("Isolated", default);
                try
                {
                    var a = registry.Acquire("a", key, backendAsset, AssetOwner.App, key.Type, false);
                    var b = registry.Acquire("b", key, backendAsset, AssetOwner.Manual, key.Type, false);
                    a.RefCount++;
                    b.RefCount--;
                    Assert.That(registry.CaptureRetention().RefCountMismatches, Is.EqualTo(2));
                }
                finally { UnityEngine.Object.DestroyImmediate(backendAsset.Asset); }
            }
            finally
            {
                assets.ReleaseAll();
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(value);
            }
            Assert.That(assets.CaptureRetention().Registry.Entries, Is.Zero);
            Assert.That(assets.CaptureRetention().CacheEntries, Is.Zero);
        }

        [Test]
        public void SamplerSkipsOffAndStopsOnDispose()
        {
            double now = 0;
            int clockReads = 0, captures = 0;
            var level = TelemetryLevel.Off;
            var registry = new AssetRegistry();
            var key = AssetKey.FromAddress("Retention.txt");
            var backend = new FakeAssetBackend();
            var asset = backend.LoadAssetSync<TextAsset>("Retention");
            var emitted = new List<(long, bool)>();
            var sampledScenes = new List<KeyValuePair<string, int>[]>();
            using var sampler = new AssetRetentionSampler(() => level, () => { clockReads++; return now; },
                () =>
                {
                    captures++;
                    var retained = registry.CaptureRetention();
                    sampledScenes.Add(new List<KeyValuePair<string, int>>(retained.Scene.Owners!).ToArray());
                    return new AssetRetentionSnapshot(retained, false, null, false, null);
                },
                (_, sequence, restarted, _) => emitted.Add((sequence, restarted)));
            void Tick(uint frame) => sampler.OnElementLateUpdate(new UpdateFrameContext(frame, 0, 0, 0, false));
            try
            {
                var a = new AssetAcquisition(AssetOwner.Scene("A"));
                var b = new AssetAcquisition(AssetOwner.Scene("B"));
                registry.Acquire("a", key, asset, a, key.Type, false);
                registry.Acquire("b", key, asset, b, key.Type, false);
                sampler.OnElementStart();
                Tick(1);
                Assert.That((clockReads, captures, emitted.Count), Is.EqualTo((0, 0, 0)));
                level = TelemetryLevel.Summary;
                Tick(2);
                now = 1;
                Tick(2);
                Assert.That(captures, Is.EqualTo(1), "one sample per frame");
                registry.Release(b);
                registry.Release(a);
                registry.Acquire("b", key, asset, AssetOwner.Scene("B"), key.Type, false);
                registry.Acquire("a", key, asset, AssetOwner.Scene("A"), key.Type, false);
                Tick(3);
                var sceneA = new KeyValuePair<string, int>("A", 1);
                var sceneB = new KeyValuePair<string, int>("B", 1);
                Assert.That(sampledScenes, Is.EqualTo(new[] { new[] { sceneA, sceneB }, new[] { sceneB, sceneA } }),
                    "the sampled order changed while the owner counts stayed equal");
                Assert.That(emitted, Is.EqualTo(new[] { (1L, true) }));
                now = 2;
                registry.Acquire("a", key, asset, AssetOwner.Scene("A"), key.Type, false);
                Tick(4);
                level = TelemetryLevel.Off;
                now = 2.2;
                Tick(5);
                Assert.That(clockReads, Is.EqualTo(4));
                level = TelemetryLevel.Verbose;
                Tick(6);
                Assert.That(captures, Is.EqualTo(3));
                now = 3;
                Tick(7);
                now = 12;
                Tick(8);
                now = 13;
                Tick(9);
                Assert.That(emitted, Is.EqualTo(new[] { (1L, true), (2L, false), (3L, true), (4L, false) }));
                sampler.Dispose();
                now = 30;
                Tick(10);
                Assert.That(captures, Is.EqualTo(6));
            }
            finally { UnityEngine.Object.DestroyImmediate(asset.Asset); }
        }

        [Test]
        public async Task RegisteredSamplerStartsWithStableActivationAndStopsBeforeAppRelease()
        {
            var director = SetupSingleScene();
            using var host = new UpdateSystemHost();
            var sink = new RecordingSink();
            var faulty = new FailingSink();
            var previous = AppTelemetry.Level;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(faulty);
            AppTelemetry.AddSink(sink);
            try
            {
                var observed = await Run(true);
                var unobserved = await Run(false);
                Assert.That(observed, Is.EqualTo(unobserved));
                Assert.That(observed, Is.EqualTo((1, 1)));
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.RemoveSink(faulty);
                AppTelemetry.Level = previous;
            }

            async Task<(int loads, int releases)> Run(bool enabled)
            {
                var backend = new FakeAssetBackend();
                var assets = new Runtime.AssetManagement.AssetManagement(backend);
                var key = AssetKey.FromAddress("Retention.txt");
                var app = await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.App);
                var value = app.Value;
                await assets.LoadAssetAsync<TextAsset>(key, AssetOwner.Scene("Title"));
                double now = 0;
                using var sampler = new AssetRetentionSampler(() => enabled ? TelemetryLevel.Verbose : TelemetryLevel.Off,
                    () => now, assets.CaptureRetention, AssetRetentionTelemetry.Publish);
                try
                {
                    if (enabled)
                    {
                        Assert.That(sampler.Register(), Is.True);
                        Assert.That(host.TryConsumeActivationRequest(), Is.False);
                        Tick();
                        Assert.That(sink.Records, Is.Empty);
                        host.BindSceneDirector(director);
                        Assert.That(host.TryConsumeActivationRequest(), Is.True);
                        host.Coordinator.ActivatePendingRegistrations();
                        Tick();
                        Assert.That(sink.Records.Count, Is.EqualTo(2));
                        Assert.That(sink.Records[0].TraceId, Is.EqualTo(sink.Records[1].TraceId));
                        Assert.That(sink.Records[0].SessionId, Is.EqualTo(sink.Records[1].SessionId).And.Not.Empty);
                        Assert.That(sink.Records[0].UnityFrameAtEnd, Is.EqualTo(sink.Records[1].UnityFrameAtEnd));
                        Assert.That(sink.Records[0].ProducerSequence, Is.LessThan(sink.Records[1].ProducerSequence));
                        host.Coordinator.GetOrCreateLayer("Gameplay").IsPaused = true;
                    }
                    assets.ReleaseScene("Title");
                    now = 1;
                    Tick();
                    if (enabled)
                    {
                        Assert.That(sink.Records.Count, Is.EqualTo(3));
                        Assert.That(sink.Records[2].Payload.AssetRetention.SceneOwnerRefs, Is.Zero);
                        Assert.That(sink.Records[2].Payload.AssetRetention.AppOwnerRefs, Is.EqualTo(1));
                    }
                    sampler.Dispose();
                    // A callback already queued for this frame must stop before teardown releases the app owner.
                    sampler.OnElementLateUpdate(new UpdateFrameContext(100, 0, 0, 0, false));
                    assets.ReleaseAll();
                    now = 2;
                    Tick();
                    Assert.That(sink.Records.Count, Is.EqualTo(3));
                    return (backend.LoadAssetCallCount, backend.ReleaseCallCount);
                }
                finally
                {
                    assets.ReleaseAll();
                    UnityEngine.Object.DestroyImmediate(value);
                }
            }

            void Tick()
            {
                host.Coordinator.RunUpdate(1, 1);
                host.Coordinator.RunLateUpdate(1, 1);
                host.Coordinator.ApplyMainThreadChanges();
                host.Coordinator.ApplyStructuralChanges();
            }
        }

        private sealed class FixedBudget : IBudgetProvider
        {
            public long GetBudgetBytes(AssetType type) => 1024;
        }

        private sealed class RecordingSink : ITelemetrySink
        {
            internal readonly List<TelemetryRecord> Records = new();
            public void Write(in TelemetryRecord record)
            {
                if (record.Name == TelemetryStartType.AssetRetention)
                    Records.Add(record);
            }
            public void Flush() { }
            public void Dispose() { }
        }

        private sealed class FailingSink : ITelemetrySink
        {
            public void Write(in TelemetryRecord record) => throw new InvalidOperationException("fixture sink failure");
            public void Flush() { }
            public void Dispose() { }
        }
    }
}
