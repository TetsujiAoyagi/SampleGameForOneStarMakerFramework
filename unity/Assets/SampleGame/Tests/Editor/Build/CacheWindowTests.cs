#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

        [UnityTest]
        public IEnumerator WindowCancellationCancelsWaitingRecordWrite()
        {
            var store = new ContentCacheStore(_cache);
            foreach (var action in new[] { CacheWindowAction.SetBudget, CacheWindowAction.ReleaseOwner })
            foreach (var retire in new[] { "cancel", "close", "reload" })
            {
                Assert.That(store.SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
                Assert.That(store.DeclareSelection("mine", "set", new ContentRetentionRoot("set", "rev", new string('a', 64))),
                    Is.EqualTo(ContentRootWriteStatus.Written));
                var records = new[] { "budget.json", "roots.json" }.Select(Control).ToDictionary(path => path, File.ReadAllBytes);
                using var old = Create();
                old.Start(CacheWindowAction.Refresh);
                yield return AwaitSignal(() => !old.Busy);
                Assert.That(old.Snapshot?.Status, Is.EqualTo(ContentCacheObservationStatus.Available));

                using var waiting = new TransactionSignal();
                old.ConfigureStoreForVerification = cache => cache.Waiting = waiting;
                var blocker = HoldTransaction();
                try
                {
                    old.Start(action, 750);
                    yield return AwaitSignal(() => waiting.Paused.IsSet);
                    Assert.That(old.WorkerForVerification?.IsCompleted, Is.False);
                    switch (retire)
                    {
                        case "cancel": old.Cancel(); break;
                        case "close": old.Dispose(); break;
                        case "reload":
                            Assert.That(CacheWindowController.RetireWorkers(new[] { old }, (task, limit) =>
                            {
                                Assert.That(task.IsCompleted, Is.False);
                                Assert.That(limit, Is.EqualTo(TimeSpan.FromSeconds(5)));
                                return false;
                            }), Is.False);
                            break;
                    }
                }
                finally
                {
                    blocker.Dispose();
                    waiting.Resume.Set();
                }
                yield return AwaitSignal(() => !old.Busy);
                foreach (var (path, bytes) in records) Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes), retire + ": " + path);
                Assert.That(old.Write, Is.Null, retire);
                Assert.That(old.Stale, Is.True, retire);
                if (retire == "cancel")
                {
                    Assert.That(old.OperationMessage, Is.EqualTo("Operation canceled."));
                }
                else
                {
                    Assert.That(old.OperationMessage, Is.Empty, retire);
                    using var next = Create();
                    next.Start(CacheWindowAction.Refresh);
                    yield return AwaitSignal(() => !next.Busy);
                    Assert.That(next.Root, Is.EqualTo(_cache));
                    Assert.That(CacheWindowPanel.OperationRows(next), Is.Empty);
                }
            }
        }

        [UnityTest]
        public IEnumerator ConfirmationRejectsSavedSelectionRoundTrip()
        {
            var store = new ContentCacheStore(_cache);
            Assert.That(store.DeclareSelection("mine", "set", new ContentRetentionRoot("set", "rev", new string('a', 64))),
                Is.EqualTo(ContentRootWriteStatus.Written));
            var bytes = File.ReadAllBytes(Control("roots.json"));
            var other = Path.Combine(_root, "other");
            var calls = 0;
            using var controller = Create(root => { Interlocked.Increment(ref calls); return new ContentCacheStore(root); });
            using var session = new PlayEntryCacheSession(controller);
            session.Refresh();
            yield return AwaitSignal(() => !controller.Busy);
            var before = calls;
            bool RoundTrip()
            {
                SaveSelection(other);
                SaveSelection(_cache);
                return true;
            }
            CacheWindowPanel.RunConfirmed(controller, CacheWindowAction.ReleaseOwner, (_, _, _, _) => RoundTrip());
            Assert.That(controller.OperationMessage, Does.Contain("did not start"));
            Assert.That(calls, Is.EqualTo(before));
            Assert.That(File.ReadAllBytes(Control("roots.json")), Is.EqualTo(bytes));

            session.Refresh();
            yield return AwaitSignal(() => !controller.Busy);
            before = calls;
            Assert.That(session.Start(CacheWindowAction.ReleaseOwner, session.ReadTarget()!, confirm: _ => RoundTrip()).Status,
                Is.EqualTo(PlayEntryCommandStatus.Refused));
            Assert.That(calls, Is.EqualTo(before));
            Assert.That(File.ReadAllBytes(Control("roots.json")), Is.EqualTo(bytes));

            session.Refresh();
            yield return AwaitSignal(() => !controller.Busy);
            Assert.That(session.Start(CacheWindowAction.ReleaseOwner, session.ReadTarget()!, confirm: _ => true).Status,
                Is.EqualTo(PlayEntryCommandStatus.Started));
            yield return AwaitSignal(() => !controller.Busy);
            Assert.That(controller.Write?.Status, Is.EqualTo(ContentRootWriteStatus.Written));
        }

        [UnityTest]
        public IEnumerator StaleConfirmationAndInvalidatedResultCannotCrossCacheGenerations()
        {
            var store = new ContentCacheStore(_cache);
            Assert.That(store.SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.DeclareSelection("mine", "set", new ContentRetentionRoot("set", "rev", new string('a', 64))),
                Is.EqualTo(ContentRootWriteStatus.Written));
            var roots = File.ReadAllBytes(Control("roots.json"));
            var budget = File.ReadAllBytes(Control("budget.json"));
            var other = Path.Combine(_root, "other");
            var storeCalls = 0;
            using var window = Create(root =>
            {
                Interlocked.Increment(ref storeCalls);
                return new ContentCacheStore(root);
            });
            window.Start(CacheWindowAction.Refresh);
            yield return AwaitSignal(() => !window.Busy);
            var callsBefore = storeCalls;

            CacheWindowPanel.RunConfirmed(window, CacheWindowAction.ReleaseOwner, (_, message, _, _) =>
            {
                Assert.That(message, Does.Contain(_cache));
                SaveSelection(other);
                return true;
            });
            SaveSelection(_cache);
            Assert.That(window.Busy, Is.False);
            Assert.That(storeCalls, Is.EqualTo(callsBefore));
            Assert.That(File.ReadAllBytes(Control("roots.json")), Is.EqualTo(roots));
            Assert.That(window.OperationMessage, Does.Contain("did not start"));

            window.Start(CacheWindowAction.Refresh);
            yield return AwaitSignal(() => !window.Busy);
            callsBefore = storeCalls;
            using var entered = new ManualResetEventSlim();
            using var resume = new ManualResetEventSlim();
            window.BeforeTargetCheckForVerification = () => Pause(entered, resume);
            window.Start(CacheWindowAction.SetBudget, 700);
            try
            {
                yield return AwaitSignal(() => entered.IsSet);
                SaveSelection(other);
                SaveSelection(_cache);
            }
            finally { resume.Set(); }
            yield return AwaitSignal(() => !window.Busy);
            window.BeforeTargetCheckForVerification = null;
            Assert.That(storeCalls, Is.EqualTo(callsBefore));
            Assert.That(File.ReadAllBytes(Control("budget.json")), Is.EqualTo(budget));
            Assert.That(window.Write, Is.Null);
            Assert.That(window.OperationMessage, Does.Contain("did not start"));

            window.Start(CacheWindowAction.Refresh);
            yield return AwaitSignal(() => !window.Busy);
            window.Start(CacheWindowAction.SetBudget, 650);
            yield return AwaitSignal(() => !window.Busy);
            Assert.That(window.Write?.Status, Is.EqualTo(ContentRootWriteStatus.Written));
            entered.Reset();
            resume.Reset();
            window.BeforeTargetCheckForVerification = () => Pause(entered, resume);
            window.Start(CacheWindowAction.Refresh);
            try
            {
                yield return AwaitSignal(() => entered.IsSet);
                SaveSelection(other);
            }
            finally { resume.Set(); }
            yield return AwaitSignal(() => !window.Busy);
            window.BeforeTargetCheckForVerification = null;
            Assert.That(window.Write, Is.Null);
            Assert.That(CacheWindowPanel.OperationRows(window), Is.Empty);
            Assert.That(window.ObservationMessage, Does.Contain("changed"));

            window.Start(CacheWindowAction.Refresh);
            yield return AwaitSignal(() => !window.Busy);
            window.Start(CacheWindowAction.Evict, -1);
            Assert.That(window.OperationMessage, Does.Contain("Enter a limit"));
            entered.Reset();
            resume.Reset();
            window.BeforeTargetCheckForVerification = () => Pause(entered, resume);
            window.Start(CacheWindowAction.Refresh);
            try
            {
                yield return AwaitSignal(() => entered.IsSet);
                SaveSelection(_cache);
            }
            finally { resume.Set(); }
            yield return AwaitSignal(() => !window.Busy);
            window.BeforeTargetCheckForVerification = null;
            Assert.That(CacheWindowPanel.OperationRows(window), Is.Empty);

            window.Start(CacheWindowAction.Refresh);
            yield return AwaitSignal(() => !window.Busy);
            entered.Reset();
            resume.Reset();
            window.ConfigureStoreForVerification = cache => cache.BeforeExplicitRecordWrite = _ => Pause(entered, resume);
            var beforeStarted = File.ReadAllBytes(Control("budget.json"));
            window.Start(CacheWindowAction.SetBudget, 720);
            try
            {
                yield return AwaitSignal(() => entered.IsSet);
                SaveSelection(other);
            }
            finally { resume.Set(); }
            yield return AwaitSignal(() => !window.Busy);
            Assert.That(File.ReadAllBytes(Control("budget.json")), Is.Not.EqualTo(beforeStarted));
            Assert.That(store.ReadBudget(), Is.EqualTo(720));
            Assert.That(Directory.Exists(other), Is.False);
            Assert.That(window.Write, Is.Null);
            Assert.That(window.OperationMessage, Does.Contain("started at the previous cache root").And.Contain(_cache));
            Assert.That(CacheWindowPanel.OperationRows(window).Single(), Does.Not.Contain("Written"));
        }

        [UnityTest]
        public IEnumerator ReopenedFailedRefreshMarksSharedObservationStale()
        {
            var store = new ContentCacheStore(_cache);
            Assert.That(store.SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
            var firstTime = new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);
            var time = firstTime;
            var transaction = Control("transaction.lock");
            foreach (var fault in new[] { "busy", "unavailable", "known exception", "unknown target" })
            {
                using (var old = Create())
                {
                    old.ConfigureStoreForVerification = cache => cache.UtcNow = () => time;
                    old.Start(CacheWindowAction.Refresh);
                    yield return AwaitSignal(() => !old.Busy);
                    Assert.That(old.Snapshot?.Utc, Is.EqualTo(time));
                    Assert.That(old.Stale, Is.False);
                }

                var saved = File.ReadAllBytes(_settings);
                IDisposable? blocked = null;
                try
                {
                    if (fault == "busy") blocked = HoldTransaction();
                    if (fault == "unavailable")
                    {
                        File.Delete(transaction);
                        Directory.CreateDirectory(transaction);
                    }
                    if (fault == "unknown target") File.WriteAllText(_settings, "{ broken");
                    using var next = Create(fault == "known exception" ? _ => throw new IOException("Refresh fixture.") : null);
                    next.Start(CacheWindowAction.Refresh);
                    yield return AwaitSignal(() => !next.Busy);
                    Assert.That(CacheWindowPanel.OperationRows(next), Is.Empty);
                    if (fault == "unknown target")
                    {
                        Assert.That(next.Snapshot, Is.Null);
                        Assert.That(Summary().Kind, Is.EqualTo(PlayStateKind.Unconfirmed));
                    }
                    else
                    {
                        Assert.That(next.Snapshot?.Utc, Is.EqualTo(time), fault);
                        Assert.That(next.Stale, Is.True, fault);
                        Assert.That(CacheWindowPanel.ObservationRows(next), Does.Contain(Summary().Text));
                        Assert.That(Summary().Text, Does.Contain("Stale").And.Contain(time.ToString("O")));
                        if (fault == "busy") Assert.That(next.ReadResult?.Status, Is.EqualTo(ContentCacheObservationStatus.Busy));
                        if (fault == "unavailable") Assert.That(next.ReadResult?.Status, Is.EqualTo(ContentCacheObservationStatus.Unavailable));
                        if (fault == "known exception") Assert.That(next.ObservationMessage, Does.Contain("Refresh fixture."));
                    }
                }
                finally
                {
                    blocked?.Dispose();
                    if (Directory.Exists(transaction)) Directory.Delete(transaction);
                    if (fault == "unknown target") File.WriteAllBytes(_settings, saved);
                    if (!File.Exists(transaction)) Assert.That(store.SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
                }
                time = time.AddMinutes(1);
                using var fresh = Create();
                fresh.ConfigureStoreForVerification = cache => cache.UtcNow = () => time;
                fresh.Start(CacheWindowAction.Refresh);
                yield return AwaitSignal(() => !fresh.Busy);
                Assert.That(fresh.Stale, Is.False);
                Assert.That(fresh.Snapshot?.Utc, Is.EqualTo(time));
                Assert.That(Summary().Text, Does.Contain(time.ToString("O")).And.Not.Contain("Stale"));
            }
        }

        [UnityTest]
        public IEnumerator UsageRecordStatesAreShownSeparately()
        {
            Assert.That(new ContentCacheStore(_cache).SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
            var path = Control("usage.json");
            using var window = Create();
            foreach (var (state, json) in new[]
            {
                (ContentCacheRecordState.Missing, (string?)null),
                (ContentCacheRecordState.Corrupt, "{ broken"),
                (ContentCacheRecordState.Foreign, "{\"version\":2,\"next\":1,\"rows\":[]}"),
                (ContentCacheRecordState.Recorded, "{\"version\":1,\"next\":1,\"rows\":[]}"),
                (ContentCacheRecordState.Unreadable, "{\"version\":1,\"next\":1,\"rows\":[]}"),
            })
            {
                if (json == null) File.Delete(path);
                else File.WriteAllText(path, json);
                using var block = state == ContentCacheRecordState.Unreadable
                    ? File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None) : null;
                window.Start(CacheWindowAction.Refresh);
                yield return AwaitSignal(() => !window.Busy);
                Assert.That(CacheWindowPanel.ObservationRows(window), Does.Contain("Usage record: " + state));
            }
        }

        private string Control(string name) => Path.Combine(_cache, "control", name);

        [UnityTest]
        public IEnumerator WorkerRechecksHostBeforeOpeningStore()
        {
            Assert.That(new ContentCacheStore(_cache).SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
            var before = File.ReadAllBytes(Control("budget.json"));
            var host = _host;
            var opens = 0;
            var mainThread = Environment.CurrentManagedThreadId;
            using var controller = Create(root =>
            {
                Interlocked.Increment(ref opens);
                return new ContentCacheStore(root);
            }, () =>
            {
                Assert.That(Environment.CurrentManagedThreadId, Is.EqualTo(mainThread));
                return host;
            });
            using var session = new PlayEntryCacheSession(controller);
            foreach (var changed in new[] { PlayHostRead.NotReady("importing"), PlayHostFixture.Access(PlayHostFixture.Definition(_root)).Read() })
            {
                host = _host;
                Assert.That(session.Refresh().Status, Is.EqualTo(PlayEntryCommandStatus.Started));
                yield return AwaitSignal(() => !controller.Busy);
                var callsBefore = opens;
                using var entered = new ManualResetEventSlim();
                using var resume = new ManualResetEventSlim();
                controller.BeforeTargetCheckForVerification = () => Pause(entered, resume);
                Assert.That(session.Start(CacheWindowAction.SetBudget, session.ReadTarget()!, 800).Status,
                    Is.EqualTo(PlayEntryCommandStatus.Started));
                try
                {
                    yield return AwaitSignal(() => entered.IsSet);
                    host = changed;
                }
                finally { resume.Set(); }
                yield return AwaitSignal(() => !controller.Busy);
                controller.BeforeTargetCheckForVerification = null;
                Assert.That(session.ReadStatus().Status, Is.EqualTo(PlayEntryCommandStatus.Refused));
                Assert.That(session.ReadStatus().Reason, Does.Contain("did not start"));
                Assert.That(opens, Is.EqualTo(callsBefore));
                Assert.That(File.ReadAllBytes(Control("budget.json")), Is.EqualTo(before));
            }
        }

        [UnityTest]
        public IEnumerator PublicCacheStatusPreservesWriteFailureAfterAvailableObservation()
        {
            var store = new ContentCacheStore(_cache);
            var root = new ContentRetentionRoot("set", "rev", new string('a', 64));
            Assert.That(store.DeclareSelection("mine", "set", root), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
            using var controller = Create();
            using var session = new PlayEntryCacheSession(controller);
            session.Refresh();
            yield return AwaitSignal(() => !controller.Busy);
            foreach (var (action, record, foreign) in new[]
            {
                (CacheWindowAction.SetBudget, "budget.json", "{\"version\":999,\"bytes\":500}"),
                (CacheWindowAction.ReleaseOwner, "roots.json", "{\"version\":999,\"owners\":[]}"),
            })
            {
                var path = Control(record);
                var saved = File.ReadAllBytes(path);
                File.WriteAllText(path, foreign);
                var unreadable = File.ReadAllBytes(path);
                session.Start(action, session.ReadTarget()!, 800, _ => true);
                yield return AwaitSignal(() => !controller.Busy);
                Assert.That(session.ReadStatus().Status, Is.EqualTo(PlayEntryCommandStatus.Refused));
                Assert.That(session.ReadObservation()?.Status, Is.EqualTo(ContentCacheObservationStatus.Available));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(unreadable));

                File.WriteAllBytes(path, saved);
                using var held = HoldTransaction();
                controller.ConfigureStoreForVerification = target => target.Waiting = new ExpiredWriteWait(held);
                session.Start(action, session.ReadTarget()!, 800, _ => true);
                yield return AwaitSignal(() => !controller.Busy);
                Assert.That(session.ReadStatus().Status, Is.EqualTo(PlayEntryCommandStatus.Busy));
                Assert.That(session.ReadObservation()?.Status, Is.EqualTo(ContentCacheObservationStatus.Available));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(saved));
            }
        }

        [UnityTest]
        public IEnumerator PublicCacheStatusPreservesCompletedWriteWhenObservationFails()
        {
            var store = new ContentCacheStore(_cache);
            var root = new ContentRetentionRoot("set", "rev", new string('a', 64));
            Assert.That(store.DeclareSelection("mine", "set", root), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.DeclareSelection("other", "set", root), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.SetBudget(500), Is.EqualTo(ContentRootWriteStatus.Written));
            using var controller = Create();
            using var session = new PlayEntryCacheSession(controller);
            session.Refresh();
            yield return AwaitSignal(() => !controller.Busy);

            var transaction = Control("transaction.lock");
            foreach (var (action, record) in new[] { (CacheWindowAction.SetBudget, "budget.json"), (CacheWindowAction.ReleaseOwner, "roots.json") })
            {
                var path = Control(record);
                var saved = File.ReadAllBytes(path);
                using (HoldTransaction())
                {
                    controller.ConfigureStoreForVerification = target => target.Waiting = new ExpiredWriteWait();
                    Assert.That(session.Start(action, session.ReadTarget()!, 800, _ => true).Status,
                        Is.EqualTo(PlayEntryCommandStatus.Started));
                    yield return AwaitSignal(() => !controller.Busy);
                    Assert.That(session.ReadStatus().Status, Is.EqualTo(PlayEntryCommandStatus.Busy));
                    Assert.That(session.ReadObservation()?.Status, Is.EqualTo(ContentCacheObservationStatus.Busy));
                    Assert.That(File.ReadAllBytes(path), Is.EqualTo(saved));
                }
                controller.ConfigureStoreForVerification = null;

                foreach (var fault in new[] { ContentCacheObservationStatus.Busy, ContentCacheObservationStatus.Unavailable })
                {
                    File.WriteAllBytes(path, saved);
                    IDisposable? lockHolder = null;
                    controller.BeforeObservationForVerification = () =>
                    {
                        if (fault == ContentCacheObservationStatus.Busy) lockHolder = HoldTransaction();
                        else
                        {
                            File.Delete(transaction);
                            Directory.CreateDirectory(transaction);
                        }
                    };
                    try
                    {
                        Assert.That(session.Start(action, session.ReadTarget()!, 800, _ => true).Status,
                            Is.EqualTo(PlayEntryCommandStatus.Started));
                        yield return AwaitSignal(() => !controller.Busy);
                        Assert.That(session.ReadStatus().Status, Is.EqualTo(PlayEntryCommandStatus.Completed));
                        Assert.That(session.ReadObservation()?.Status, Is.EqualTo(fault));
                        Assert.That(File.ReadAllBytes(path), Is.Not.EqualTo(saved));
                    }
                    finally
                    {
                        controller.BeforeObservationForVerification = null;
                        lockHolder?.Dispose();
                        if (Directory.Exists(transaction)) Directory.Delete(transaction);
                    }

                    if (action == CacheWindowAction.SetBudget) Assert.That(store.ReadBudget(), Is.EqualTo(800L));
                    else Assert.That(store.Inspect().Roots.Select(x => x.Owner), Is.EqualTo(new[] { "other" }));
                }
            }
        }

        private sealed class ExpiredWriteWait : ContentCacheWaiting
        {
            private readonly IDisposable? _releaseOnTimeout;
            internal ExpiredWriteWait(IDisposable? releaseOnTimeout = null) => _releaseOnTimeout = releaseOnTimeout;
            internal override ContentCacheWaiter Begin(ContentCacheWaitKind kind, bool bounded) => new Waiter(_releaseOnTimeout);

            private sealed class Waiter : ContentCacheWaiter
            {
                private readonly IDisposable? _releaseOnTimeout;
                internal Waiter(IDisposable? releaseOnTimeout) => _releaseOnTimeout = releaseOnTimeout;
                internal override bool Expired => true;
                internal override void Pause(CancellationToken token) => throw new AssertionException("The wait already expired.");
                internal override Task PauseAsync(CancellationToken token) => throw new AssertionException("The wait already expired.");
                public override void Dispose() => _releaseOnTimeout?.Dispose();
            }
        }

        private void SaveSelection(string root) => ContentDeliverySettings.Save(_settings,
            new ContentDeliveryWindow.Settings { cacheRoot = root, budget = 500 }, new ContentRetentionPorts());

        private static readonly TimeSpan SignalDeadline = TimeSpan.FromSeconds(10);

        private static IEnumerator AwaitSignal(Func<bool> ready)
        {
            var deadline = System.Diagnostics.Stopwatch.StartNew();
            yield return new WaitUntil(() => ready() || deadline.Elapsed >= SignalDeadline);
            Assert.That(ready(), Is.True, "The cache operation did not reach the expected signal.");
        }

        private static void Pause(ManualResetEventSlim entered, ManualResetEventSlim resume)
        {
            entered.Set();
            Assert.That(resume.Wait(SignalDeadline), Is.True);
        }

        private sealed class TransactionSignal : ContentCacheWaiting, IDisposable
        {
            internal readonly ManualResetEventSlim Paused = new();
            internal readonly ManualResetEventSlim Resume = new();

            internal override ContentCacheWaiter Begin(ContentCacheWaitKind kind, bool bounded) => new Waiter(this);

            public void Dispose()
            {
                Paused.Dispose();
                Resume.Dispose();
            }

            private sealed class Waiter : ContentCacheWaiter
            {
                private readonly TransactionSignal _signal;
                internal Waiter(TransactionSignal signal) => _signal = signal;
                internal override bool Expired => false;
                internal override void Pause(CancellationToken token)
                {
                    CacheWindowTests.Pause(_signal.Paused, _signal.Resume);
                    token.ThrowIfCancellationRequested();
                }
                internal override Task PauseAsync(CancellationToken token) => throw new InvalidOperationException("Expected a synchronous transaction.");
            }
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
