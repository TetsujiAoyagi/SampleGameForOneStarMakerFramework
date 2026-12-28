#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class CacheWindowTests
    {
        private string _root = "";
        private string _cache = "";
        private string _settings = "";
        private PlayHostRead _host = null!;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-cache-window-" + Guid.NewGuid().ToString("N"));
            _cache = Path.Combine(_root, "cache");
            _settings = Path.Combine(_root, "delivery.json");
            Directory.CreateDirectory(_cache);
            _host = PlayHostFixture.Access(PlayHostFixture.Definition(_root)).Read();
            Assert.That(_host.IsReady, Is.True);
            Save(_cache);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [UnityTest]
        public IEnumerator UnknownAndBusyAreSeparateFromZeroAndFromOperationResult()
        {
            using var window = Create();
            Assert.That(window.Snapshot, Is.Null);
            window.Start(CacheWindowAction.Refresh);
            yield return Drain(window);
            var first = window.Snapshot!;
            Assert.That(first.Snapshot!.UsedBytes, Is.Zero);
            window.Start(CacheWindowAction.SetBudget, 400);
            yield return Drain(window);
            var observation = window.Snapshot;
            var write = window.Write;
            Assert.That(write?.Status, Is.EqualTo(ContentRootWriteStatus.Written));
            using (HoldTransaction())
            {
                window.Start(CacheWindowAction.Refresh);
                yield return Drain(window);
                Assert.That(window.ReadResult?.Status, Is.EqualTo(ContentCacheObservationStatus.Busy));
                Assert.That(window.Snapshot, Is.SameAs(observation));
                Assert.That(window.Write, Is.EqualTo(write));
                Assert.That(CacheWindowPanel.ObservationRows(window).Any(x => x.Contains("Stale")), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator BudgetAndReleaseAreScopedAndDoNotReclaim()
        {
            var junk = StageJunk();
            var store = new ContentCacheStore(_cache);
            var root = new ContentRetentionRoot("set", "rev", new string('a', 64));
            Assert.That(store.DeclareSelection("mine", "set", root), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.DeclareSelection("other", "set", root), Is.EqualTo(ContentRootWriteStatus.Written));
            using var window = Create();
            window.Start(CacheWindowAction.Refresh);
            yield return Drain(window);
            window.Start(CacheWindowAction.SetBudget, 1);
            yield return Drain(window);
            Assert.That(window.Write, Is.EqualTo((CacheWindowAction.SetBudget, ContentRootWriteStatus.Written)));
            Assert.That(window.CheckoutBudget, Is.EqualTo(500L));
            Assert.That(store.ReadBudget(), Is.EqualTo(1L));
            window.Start(CacheWindowAction.ReleaseOwner);
            yield return Drain(window);
            Assert.That(window.Write, Is.EqualTo((CacheWindowAction.ReleaseOwner, ContentRootWriteStatus.Written)));
            Assert.That(store.Inspect().Roots.Select(x => x.Owner), Is.EqualTo(new[] { "other" }));
            Assert.That(File.Exists(junk), Is.True);
        }

        [Test]
        public void HostRefusalDoesNotCallStore()
        {
            var calls = 0;
            using var window = Create(_ => { calls++; throw new AssertionException("No store should be opened."); },
                () => PlayHostRead.NotReady("test"));
            window.Start(CacheWindowAction.Refresh);
            window.Start(CacheWindowAction.Clear);
            Assert.That(calls, Is.Zero);
            Assert.That(window.ObservationMessage, Does.Contain("test"));
            Assert.That(window.OperationMessage, Does.Contain("test"));
        }

        [UnityTest]
        public IEnumerator ReclaimResultDoesNotLogRuntimeDeletionAgain()
        {
            StageJunk();
            var lines = new List<string>();
            var sink = ContentCacheLog.Sink;
            ContentCacheLog.Sink = lines.Add;
            try
            {
                using var window = Create();
                window.Start(CacheWindowAction.Refresh);
                yield return Drain(window);
                window.Start(CacheWindowAction.Evict, 0);
                yield return Drain(window);
                Assert.That(window.Operation!.Deletions.Single().Status, Is.EqualTo(ContentDeleteStatus.Deleted));
                Assert.That(CacheWindowPanel.OperationRows(window).Count(x => x.Contains("Deleted")), Is.EqualTo(1));
                _ = CacheWindowPanel.OperationRows(window).ToArray();
                Assert.That(lines, Has.Count.EqualTo(1));
            }
            finally { ContentCacheLog.Sink = sink; }
        }

        [UnityTest]
        public IEnumerator ProductActionsAndRefreshOwnSeparateResults()
        {
            StageJunk();
            using var window = Create();
            window.Start(CacheWindowAction.Refresh);
            yield return Drain(window);
            window.Start(CacheWindowAction.Clear);
            yield return Drain(window);
            var result = window.Operation;
            Assert.That(result!.Deletions.Single().Status, Is.EqualTo(ContentDeleteStatus.Deleted));
            var before = window.Snapshot;
            window.Start(CacheWindowAction.Refresh);
            yield return Drain(window);
            Assert.That(window.Snapshot, Is.Not.SameAs(before));
            Assert.That(window.Operation, Is.SameAs(result));
            var changedRoot = Path.Combine(_root, "changed");
            Save(changedRoot);
            window.Start(CacheWindowAction.SetBudget, 123);
            yield return Drain(window);
            Assert.That(window.Write, Is.Null);
            Assert.That(window.OperationMessage, Does.Contain("changed"));
            Assert.That(Directory.Exists(changedRoot), Is.False);
        }

        [UnityTest]
        public IEnumerator CancelAfterPartialCleanupKeepsThePreviousObservationStale()
        {
            var first = StageJunk();
            var second = Path.Combine(Path.GetDirectoryName(first)!, "another");
            File.WriteAllText(second, "junk");
            using var window = Create();
            window.Start(CacheWindowAction.Refresh);
            yield return Drain(window);
            var before = window.Snapshot;
            Assert.That(Summary().Text, Does.Not.Contain("Stale"));

            using var entered = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            window.ConfigureStoreForVerification = store =>
                store.MaintenanceEntryProcessed = _ => { entered.Set(); release.Wait(); };
            window.Start(CacheWindowAction.Clear);
            try
            {
                yield return new WaitUntil(() => entered.IsSet || !window.Busy);
                Assert.That(entered.IsSet, Is.True);
                Assert.That(Summary().Text, Does.Contain("Stale"));
                window.Cancel();
                release.Set();
                yield return Drain(window);
                Assert.That(window.Operation?.Status, Is.EqualTo(ContentCacheOperationStatus.Canceled));
                Assert.That(window.Operation!.Deletions.Single().Status, Is.EqualTo(ContentDeleteStatus.Deleted));
                Assert.That(window.Snapshot, Is.SameAs(before));
                Assert.That(window.Stale, Is.True);
                Assert.That(Summary().Text, Does.Contain("Stale"));
                Assert.That(new[] { first, second }.Count(File.Exists), Is.EqualTo(1));
            }
            finally { release.Set(); }
        }

        [UnityTest]
        public IEnumerator SavingPreparedContentKeepsAnInFlightCacheResult()
        {
            StageJunk();
            using var window = Create();
            window.Start(CacheWindowAction.Refresh);
            yield return Drain(window);
            var before = window.Snapshot;
            var version = ContentDeliverySettings.CacheVersion(_settings);

            using var entered = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            window.ConfigureStoreForVerification = store => store.OperationItemsCaptured = () => { entered.Set(); release.Wait(); };
            window.Start(CacheWindowAction.Clear);
            try
            {
                yield return new WaitUntil(() => entered.IsSet || !window.Busy);
                Assert.That(entered.IsSet, Is.True);
                var sameTarget = new ContentDeliveryWindow.Settings
                    { cacheRoot = Path.Combine(_cache, "."), budget = 500, preparedRoot = "prepared by another action" };
                ContentDeliverySettings.Save(_settings, sameTarget, new ContentRetentionPorts());
                Assert.That(ContentDeliverySettings.CacheVersion(_settings), Is.EqualTo(version));

                release.Set();
                yield return Drain(window);
                Assert.That(window.Operation!.Deletions.Single().Status, Is.EqualTo(ContentDeleteStatus.Deleted));
                Assert.That(window.Snapshot, Is.Not.SameAs(before));
                Assert.That(window.Stale, Is.False);
                Assert.That(Summary().Kind, Is.EqualTo(PlayStateKind.Known));
            }
            finally { release.Set(); }
        }

        [UnityTest]
        public IEnumerator ClosedWindowCannotPublishIntoSameOrChangedRoot()
        {
            foreach (var changeRoot in new[] { false, true })
            {
                Save(_cache);
                using var old = Create();
                old.Start(CacheWindowAction.Refresh);
                yield return Drain(old);
                using var entered = new ManualResetEventSlim();
                using var release = new ManualResetEventSlim();
                old.ConfigureStoreForVerification = store => store.OperationItemsCaptured = () => { entered.Set(); release.Wait(); };
                old.Start(CacheWindowAction.Clear);
                try
                {
                    yield return new WaitUntil(() => entered.IsSet || !old.Busy);
                    Assert.That(entered.IsSet, Is.True);
                    old.Dispose();
                    Assert.That(Summary().Text, Does.Contain("Stale"));
                    if (changeRoot) Save(Path.Combine(_root, "other-cache"));
                    using var next = Create();
                    next.Start(CacheWindowAction.Refresh);
                    yield return Drain(next);
                    release.Set();
                    yield return Drain(old);
                    Assert.That(old.Operation, Is.Null);
                    Assert.That(next.Operation, Is.Null);
                    Assert.That(next.Root, Is.EqualTo(changeRoot ? Path.Combine(_root, "other-cache") : _cache));
                }
                finally { release.Set(); }
            }
        }

        [UnityTest]
        public IEnumerator ReloadWaitsOnlyForWorkerAndRetiresCompletion()
        {
            using var window = Create();
            using var entered = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            window.ConfigureStoreForVerification = _ => { entered.Set(); release.Wait(); };
            window.Start(CacheWindowAction.Refresh);
            try
            {
                yield return new WaitUntil(() => entered.IsSet || !window.Busy);
                Assert.That(entered.IsSet, Is.True);
                var waits = 0;
                Assert.That(CacheWindowController.RetireWorkers(new[] { window }, (task, limit) =>
                {
                    waits++;
                    Assert.That(task.IsCompleted, Is.False);
                    Assert.That(limit, Is.EqualTo(TimeSpan.FromSeconds(5)));
                    return false;
                }), Is.False);
                Assert.That(waits, Is.EqualTo(1));
                release.Set();
                yield return Drain(window);
                Assert.That(window.Snapshot, Is.Null);
                window.Start(CacheWindowAction.Refresh);
                Assert.That(window.Busy, Is.False);
            }
            finally { release.Set(); }
        }

        private PlayStateValue Summary() => CacheWindowController.Summary(_host, _cache, 500, _settings);

        private CacheWindowController Create(Func<string, ContentCacheStore>? store = null, Func<PlayHostRead>? host = null)
            => new(() => { }, host ?? (() => _host), _settings, _cache, "mine", store);

        private static IEnumerator Drain(CacheWindowController window)
        {
            yield return new WaitUntil(() => !window.Busy);
        }

        private FileStream HoldTransaction() => new(Path.Combine(_cache, "control", "transaction.lock"),
            FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        private void Save(string root) => File.WriteAllText(_settings,
            JsonUtility.ToJson(new ContentDeliveryWindow.Settings { cacheRoot = root, budget = 500 }));

        private string StageJunk()
        {
            var directory = Path.Combine(_cache, "staging");
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, "unused");
            File.WriteAllText(file, "junk");
            return file;
        }
    }
}
