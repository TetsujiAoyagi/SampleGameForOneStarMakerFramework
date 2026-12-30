#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// cache root に対する host の宣言（S4-3c-3 の AC12 (e)・AC13・AC14）。store・batch mode の判定・SessionState の印は port で差し替え、
    /// 合間の回収の「宣言してから回収する」は実物の store と installer の cache で確かめる。
    /// </summary>
    public sealed class ContentRetentionHostTests
    {
        private const string Owner = "d:/checkouts/osm";
        private const string Set = "spring-full";
        private string _root = "";
        private string _cache = "";
        private string _savedRecord = "";
        private readonly List<string> _logs = new();

        [SetUp]
        public void SetUp()
        {
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False, "前の test の取得が残っている");
            _root = Path.Combine(Path.GetTempPath(), "osm-rh", Guid.NewGuid().ToString("N").Substring(0, 8));
            _cache = Path.Combine(_root, "cache");
            Directory.CreateDirectory(_root);
            _logs.Clear();
            _savedRecord = SessionState.GetString(PlayEntryRecord.SessionKey, string.Empty);
            SessionState.EraseString(PlayEntryRecord.SessionKey);
        }

        [TearDown]
        public void TearDown()
        {
            ContentAcquireLauncher.Cancel();
            ContentAcquireLauncher.ReopenAdmissionForTests();
            if (_savedRecord.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
            else SessionState.SetString(PlayEntryRecord.SessionKey, _savedRecord);
            if (Directory.Exists(_root) && !ContentAcquireLauncher.IsRunning) Directory.Delete(_root, true);
        }

        // ─── 差し替えの store ───

        private sealed class FakeStore : IContentRetentionStore
        {
            internal bool Installed = true;
            internal ContentRootWriteStatus Status = ContentRootWriteStatus.Written;
            internal bool Throws;
            internal long? Budget;
            internal readonly List<(string Owner, string Set, ContentRetentionRoot? Root)> Declared = new();
            internal readonly List<(string Owner, ContentRetentionRoot Root, IReadOnlyList<string> Units)> Launched = new();
            internal readonly List<long> BudgetsSet = new();
            internal readonly List<long> Evicted = new();

            public bool HasInstalled => Installed;

            public ContentRootWriteStatus DeclareSelection(string owner, string contentSet, ContentRetentionRoot? root)
            {
                if (Throws) throw new IOException("fixture store failure");
                Declared.Add((owner, contentSet, root));
                return Status;
            }

            public ContentRootWriteStatus MarkLaunched(string owner, ContentRetentionRoot root, IReadOnlyList<string> units)
            {
                if (Throws) throw new IOException("fixture store failure");
                Launched.Add((owner, root, units));
                return Status;
            }

            public ContentRootWriteStatus SetBudget(long bytes)
            {
                BudgetsSet.Add(bytes);
                Budget = bytes;
                return ContentRootWriteStatus.Written;
            }

            public long? SeedBudgetIfAbsent(long bytes)
            {
                if (Budget == null) SetBudget(bytes);
                return Budget;
            }
            public long? RecordedBudget() => Budget;

            public IReadOnlyList<ContentDeleteResult> Evict(long budgetBytes)
            {
                Evicted.Add(budgetBytes);
                return Array.Empty<ContentDeleteResult>();
            }
        }

        /// <summary>実物の store に委ね、選択の宣言だけを差し替えた状態で返す（宣言が書けなかった時に回収が走らない事を、実の cache で見る）。</summary>
        private sealed class DeclarationFailsStore : IContentRetentionStore
        {
            private readonly ContentCacheStore _store;
            private readonly ContentRootWriteStatus? _status;
            internal int Evicts;
            internal DeclarationFailsStore(string root, ContentRootWriteStatus? status) { _store = new ContentCacheStore(root); _status = status; }
            public bool HasInstalled => true;
            public ContentRootWriteStatus DeclareSelection(string owner, string contentSet, ContentRetentionRoot? root) =>
                _status ?? throw new IOException("fixture store failure");
            public ContentRootWriteStatus MarkLaunched(string owner, ContentRetentionRoot root, IReadOnlyList<string> units) => _store.MarkLaunched(owner, root, units);
            public ContentRootWriteStatus SetBudget(long bytes) => _store.SetBudget(bytes);
            public long? SeedBudgetIfAbsent(long bytes) => _store.SeedBudgetIfAbsent(bytes);
            public long? RecordedBudget() => _store.Inspect().BudgetBytes;
            public IReadOnlyList<ContentDeleteResult> Evict(long budgetBytes) { Evicts++; return _store.Evict(budgetBytes); }
        }

        private ContentRetentionPorts Ports(IContentRetentionStore store, bool batch = false, bool[]? tried = null)
        {
            var mark = tried ?? new bool[1];
            return new ContentRetentionPorts
            {
                OpenStore = _ => store, IsBatchMode = () => batch, IdleReclaimTried = () => mark[0], MarkIdleReclaimTried = () => mark[0] = true,
                Log = line => _logs.Add(line),
            };
        }

        private ContentRetentionPorts RealPorts(bool[]? tried = null)
        {
            var mark = tried ?? new bool[1];
            return new ContentRetentionPorts
            {
                IsBatchMode = () => false, IdleReclaimTried = () => mark[0], MarkIdleReclaimTried = () => mark[0] = true, Log = line => _logs.Add(line),
            };
        }

        private static readonly string DigestA = new('a', 64);
        private static readonly string DigestB = new('b', 64);

        private static ContentPinRead NoPin() => new("pin.json", Set, VerifyPlayLauncher.Target, null, string.Empty);

        private static ContentPinRead Pin(string revision, string digest) =>
            new("pin.json", Set, VerifyPlayLauncher.Target, new ContentPin(revision, digest), string.Empty);

        private static ContentBaseSelectionRead NoSelection() => new(null, string.Empty);

        private static ContentBaseSelectionRead Selected(string revision, string digest) =>
            new(new ContentBaseSelectionEntry { revision = revision, manifestSha256 = digest, contentSet = Set, target = VerifyPlayLauncher.Target }, string.Empty);

        private ContentRetentionHost.Inputs Inputs(ContentPinRead? pin = null, ContentBaseSelectionRead? selection = null, long budget = 1000) =>
            new(_cache, Set, pin ?? NoPin(), selection ?? NoSelection(), budget);

        // ─── AC12 (e) 予算の種と照合、窓の保存 ───

        [Test]
        public void Budget_IsSeededWhenAbsentAndOnlyWarnedWhenDifferent()
        {
            var store = new FakeStore();
            var seeded = ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(budget: 1000));
            Assert.That(seeded.Written, Is.True);
            Assert.That(store.BudgetsSet, Is.EqualTo(new[] { 1000L }), "記録が無い時は設定の値を種にする");
            Assert.That(seeded.Warnings, Is.Empty);

            var same = ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(budget: 1000));
            Assert.That(same.Warnings, Is.Empty);

            store.Budget = 500;
            var differs = ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(budget: 1000));
            Assert.That(differs.Warnings, Has.Count.EqualTo(1));
            Assert.That(differs.Warnings[0], Does.Contain("500").And.Contain("1000"));
            Assert.That(store.BudgetsSet, Is.EqualTo(new[] { 1000L }), "記録が設定と違っても記録は変えない");
            Assert.That(store.Budget, Is.EqualTo(500));
        }

        // S4-3c-4 の AC6: 製品の port の予算の照合は installed を歩かない（Play の押下ごとに走る）。値は Inspect の予算と同じ。
        [Test]
        public void RecordedBudget_ReadsWithoutWalking()
        {
            var entry = Path.Combine(_cache, "installed", Set, "r1", "content");
            Directory.CreateDirectory(entry);
            File.WriteAllBytes(Path.Combine(entry, "payload.bin"), new byte[4096]);
            var store = new ContentCacheStore(_cache);
            Assert.That(store.SetBudget(777), Is.EqualTo(ContentRootWriteStatus.Written));
            var port = new ContentRetentionPorts.CacheStorePort(_cache);
            var walks = 0;
            ContentCacheStore.MeasureObserved = () => walks++;
            try
            {
                var recorded = port.RecordedBudget();
                Assert.That(walks, Is.Zero, "予算の照合で木を歩かない");
                Assert.That(recorded, Is.EqualTo(store.Inspect().BudgetBytes).And.EqualTo(777L));
                Assert.That(walks, Is.GreaterThan(0), "対照: Inspect は歩く");
            }
            finally { ContentCacheStore.MeasureObserved = null; }
        }

        [Test]
        public void WindowSave_SetsTheRootBudget()
        {
            var store = new FakeStore();
            var path = Path.Combine(_root, "UserSettings", "delivery.json");
            var settings = new ContentDeliveryWindow.Settings { cacheRoot = _cache, budget = 4096 };
            ContentDeliveryWindow.Save(path, settings, Ports(store));
            Assert.That(store.BudgetsSet, Is.EqualTo(new[] { 4096L }), "予算の欄を変えた保存（既定値から）は記録を書く");

            settings.sourceRoot = "elsewhere";
            ContentDeliveryWindow.Save(path, settings, Ports(store));
            Assert.That(store.BudgetsSet, Is.EqualTo(new[] { 4096L }), "他の欄だけを変えた保存は記録を書かない");

            settings.budget = 8192;
            ContentDeliveryWindow.Save(path, settings, Ports(store));
            Assert.That(store.BudgetsSet, Is.EqualTo(new[] { 4096L, 8192L }));
        }

        // ─── AC13 選択の根・起動の根・失敗・持ち主の名前・installed の無い cache root ───

        [Test]
        public void SelectionRoot_FollowsPinThenRecordThenNone()
        {
            var store = new FakeStore();
            ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(Pin("rev-pin", DigestA), Selected("rev-sel", DigestB)));
            ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(NoPin(), Selected("rev-sel", DigestB)));
            ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(NoPin(), NoSelection()));
            Assert.That(store.Declared.Select(x => (x.Owner, x.Set, x.Root?.Revision, x.Root?.Digest)), Is.EqualTo(new (string, string, string?, string?)[]
            {
                (Owner, Set, "rev-pin", DigestA), (Owner, Set, "rev-sel", DigestB), (Owner, Set, null, null),
            }));

            var unreadablePin = new ContentPinRead("pin.json", Set, VerifyPlayLauncher.Target, null, "pin.json cannot be read");
            var skipped = ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(unreadablePin, Selected("rev-sel", DigestB)));
            Assert.That(skipped.Status, Is.EqualTo("Skipped"));
            Assert.That(store.Declared, Has.Count.EqualTo(3), "読めない pin の時は前の根を変えない");
        }

        private string _origin => Path.Combine(_root, "transport");
        private string _record => Path.Combine(_root, "selection.json");

        private ContentAcquireSettings AcquireSettings() =>
            new(_cache, 1024 * 1024, Set, _origin, "", ContentOriginSettings.Origins(_origin, ""), _record, Array.Empty<string>());

        private ContentAcquirePorts AcquirePorts(ContentRetentionPorts retention) =>
            new(() => null, AcquireSettings, () => DateTime.UtcNow, entry => ContentBaseSelection.Write(_record, entry),
                (request, origins, store, progress, token) => ContentAcquisition.AcquireHeldAsync(request, origins, store, token, progress),
                declareSelection: inputs => ContentRetentionHost.DeclareSelection(retention, Owner, inputs));

        private string Publish(string revision)
        {
            var published = Path.Combine(_origin, revision);
            Directory.CreateDirectory(Path.Combine(published, "content"));
            var payload = Encoding.UTF8.GetBytes("retention payload " + revision);
            File.WriteAllBytes(Path.Combine(published, "content", "payload.bin"), payload);
            using var sha = SHA256.Create();
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = Set, revision = revision, target = VerifyPlayLauncher.Target,
                unityVersion = Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = BitConverter.ToString(sha.ComputeHash(payload)).Replace("-", "").ToLowerInvariant() } },
                declaration = new ContentManifestDeclaration
                {
                    name = Set, representation = "Full",
                    runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "world:cellCompanionSet", value = "Full" } },
                },
            };
            File.WriteAllText(Path.Combine(published, "transport.json"), JsonUtility.ToJson(manifest));
            return ContentOriginHeadWriter.Write(published).Head.manifestSha256;
        }

        [Test]
        public async Task AcquiredBase_BecomesTheSelectionRoot()
        {
            var digest = Publish("rev-1");
            var store = new FakeStore();
            ContentAcquireLauncher.Start(AcquirePorts(Ports(store)));
            await ContentAcquireLauncher.Running;

            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.state, Is.EqualTo("Acquired"), last.reason);
            Assert.That(last.selectionSaved, Is.True);
            Assert.That(store.Declared, Has.Count.EqualTo(2), "取得の開始と、組を取れて base を保存した後");
            Assert.That(store.Declared[0].Root, Is.Null, "開始の時点では pin も選んだ base も無い");
            Assert.That((store.Declared[1].Root?.Revision, store.Declared[1].Root?.Digest), Is.EqualTo(("rev-1", digest)));
        }

        private static PlayEntryFacts Facts(PlayEntryRoute route, PlayEntryCandidate? candidate) =>
            new() { RunPurpose = Set, Route = route, Candidate = candidate };

        private static readonly string IndexDigest = new('d', 64);

        private static PlayEntryCandidate UnitsCandidate() =>
            PlayEntryCandidate.Units("rev-1", Array.Empty<KeyValuePair<string, string>>(), false, IndexDigest, "fixture", new[] { "boot-a", "boot-b" });

        private static PlayEntryPlan BuiltPlan() =>
            new(PlayEntryAction.Intervene, PlayEntryRule.BuiltRoute, "built", "directory", revision: "rev-1");

        private const string OverlayPath = @"D:\content\overlay-1";

        private static PlayEntryPlan LocalEditsPlan() =>
            new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.LocalEditsRoute, "local edits", "directory", revision: "rev-1")
                .WithOverlay(new PlayEntryOverlayResult(PlayEntryOverlayState.Built, 1, Array.Empty<PlayEntryUnbuildableRoot>(), 0.1, 0.1, 0.1, 1.0,
                    new PlayEntryOverlayArtifact(true, "overlay-1", OverlayPath, "", null)));

        [TestCase("entered")]
        [TestCase("startupFailed")]
        [TestCase("blocked")]
        [TestCase("source")]
        [TestCase("closedTwice")]
        [TestCase("notEntered")]
        [TestCase("startupLineOnly")]
        [TestCase("enteredUnconfirmed")]
        [TestCase("overlayMismatch")]
        public void LaunchedRoot_IsWrittenOnlyWhenObservationEndsEntered(string ending)
        {
            var store = new FakeStore();
            switch (ending)
            {
                case "entered":
                case "closedTwice":
                    PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built, UnitsCandidate()), BuiltPlan());
                    PlayEntryRecord.MarkEnteredPlay(100);
                    Assert.That(PlayEntryRecord.LaunchOf(PlayEntryRecord.Load()), Is.Null, "観測中は返さない（窓の中の失敗がまだ分からない）");
                    break;
                case "startupFailed":
                    PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built, UnitsCandidate()), BuiltPlan());
                    PlayEntryRecord.ObserveLog("content:startup failed", LogType.Exception, 50);
                    PlayEntryRecord.MarkEnteredPlay(100);
                    break;
                case "blocked":
                    PlayEntryRecord.MarkBlocked(Facts(PlayEntryRoute.Built, UnitsCandidate()), BuiltPlan(),
                        PlayRefusal.Create(PlayRefusalCode.NoCompatibleCandidate, "fixture blocked"));
                    break;
                case "source":
                    PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Source, null), new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.SourceRoute,
                        "source", "addressables"));
                    PlayEntryRecord.MarkEnteredPlay(100);
                    break;
                case "notEntered":
                    PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built, UnitsCandidate()), BuiltPlan());
                    break;
                case "startupLineOnly":
                    // 起動の行で入場済みにしたが EnteredPlayMode を観測していない（EnteredPlay で閉じても根は書かない）。
                    PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.Built, UnitsCandidate()), BuiltPlan());
                    PlayEntryRecord.ObserveLog(PlayEntryRecord.ContentResolutionLogMarker + "wired=true", LogType.Log, 50);
                    break;
                case "enteredUnconfirmed":
                case "overlayMismatch":
                    PlayEntryRecord.BeginPlanned(Facts(PlayEntryRoute.BuiltWithLocalEdits, UnitsCandidate()), LocalEditsPlan());
                    PlayEntryRecord.ObserveLog(PlayEntryRecord.OverlayRegisteredLogMarker + "identity=" + (ending == "overlayMismatch" ? "overlay-2" : "overlay-1") +
                                               " baseRevision=rev-1 path=" + OverlayPath, LogType.Log, 50);
                    PlayEntryRecord.MarkEnteredPlay(100);
                    break;
            }
            var launch = PlayEntryRecord.StopObserving();
            if (ending == "enteredUnconfirmed") Assert.That(PlayEntryRecord.Load()!.record.overlayCheck, Is.EqualTo("unconfirmed"));
            if (ending == "overlayMismatch") Assert.That(PlayEntryRecord.Load()!.record.overlayCheck, Is.EqualTo("mismatch"));
            ContentRetentionHost.MarkLaunched(Ports(store), Owner, _cache, launch);
            // 観測を閉じる 2 つの口（EnteredEditMode と idle の閉じ）は、それぞれ閉じた結果を起動の根の口へ渡す。2 度目の閉じは根を書かない。
            if (ending == "closedTwice") ContentRetentionHost.MarkLaunched(Ports(store), Owner, _cache, PlayEntryRecord.StopObserving());

            if (ending == "entered" || ending == "enteredUnconfirmed" || ending == "closedTwice")
            {
                Assert.That(store.Launched, Has.Count.EqualTo(1));
                var written = store.Launched[0];
                Assert.That((written.Owner, written.Root.ContentSet, written.Root.Revision, written.Root.Digest), Is.EqualTo((Owner, Set, "rev-1", IndexDigest)));
                Assert.That(written.Units, Is.EqualTo(new[] { "boot-a", "boot-b" }));
            }
            else
            {
                Assert.That(store.Launched, Is.Empty, ending + " の Play は起動の根を書かない");
            }
        }

        [TestCase("Busy")]
        [TestCase("RecordUnreadable")]
        [TestCase("Throws")]
        public async Task RootWriteFailure_DoesNotChangeTheEntryResult(string failure)
        {
            var store = new FakeStore
            {
                Status = failure == "Busy" ? ContentRootWriteStatus.Busy : ContentRootWriteStatus.RecordUnreadable, Throws = failure == "Throws",
            };
            ContentRetentionDeclaration? declared = null;
            Assert.DoesNotThrow(() => declared = ContentRetentionHost.DeclareSelection(Ports(store), Owner, Inputs(Pin("rev-pin", DigestA))));
            Assert.That(declared!.Written, Is.False);
            Assert.That(declared.Warnings, Is.Empty);
            Assert.That(store.BudgetsSet, Is.Empty, "宣言が書けない時は予算の照合もしない");
            Assert.That(_logs, Has.Some.Contains("selection root not written"));

            ContentRootWriteStatus? launched = ContentRootWriteStatus.Written;
            Assert.DoesNotThrow(() => launched = ContentRetentionHost.MarkLaunched(Ports(store), Owner, _cache,
                new PlayEntryRecord.Launch(Set, "rev-1", IndexDigest, new[] { "boot-a" })));
            Assert.That(launched, Is.Not.EqualTo(ContentRootWriteStatus.Written));

            // 取得（選択の評価）の結果は、宣言が書けなくても今どおり。
            Publish("rev-1");
            ContentAcquireLauncher.Start(AcquirePorts(Ports(store)));
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.state, Is.EqualTo("Acquired"), last.reason);
            Assert.That(last.selectionSaved, Is.True);
            Assert.That(last.warnings, Is.Empty);
            Assert.That(last.playRevision, Is.EqualTo("rev-1"));
        }

        [Test]
        public void OwnerName_IsStablePerCheckout()
        {
            var baseline = ContentRetentionHost.OwnerName(@"D:\Checkouts\OSM");
            Assert.That(ContentRetentionHost.OwnerName(@"d:\checkouts\osm"), Is.EqualTo(baseline), "大小文字");
            Assert.That(ContentRetentionHost.OwnerName("D:/Checkouts/OSM"), Is.EqualTo(baseline), "区切り");
            Assert.That(ContentRetentionHost.OwnerName(@"D:\Checkouts\OSM\"), Is.EqualTo(baseline), "末尾の区切り");
            Assert.That(ContentRetentionHost.OwnerName("D:/Checkouts/OSM/"), Is.EqualTo(baseline));
            Assert.That(baseline, Is.EqualTo("d:/checkouts/osm"));
            Assert.That(ContentRetentionHost.OwnerName(@"D:\Checkouts\OSM2"), Is.Not.EqualTo(baseline), "別の path");
            Assert.That(ContentRetentionHost.OwnerName(@"D:\Other\OSM"), Is.Not.EqualTo(baseline));
            Assert.That(ContentRetentionHost.Owner(), Is.EqualTo(ContentRetentionHost.OwnerName(Path.Combine(Application.dataPath, ".."))));
        }

        [Test]
        public void Declaration_IsSkippedWhileTheCacheRootHasNoInstalled()
        {
            var declared = ContentRetentionHost.DeclareSelection(RealPorts(), Owner, Inputs(Pin("rev-pin", DigestA)));
            Assert.That(declared.Status, Is.EqualTo("Skipped"));
            Assert.That(ContentRetentionHost.MarkLaunched(RealPorts(), Owner, _cache, new PlayEntryRecord.Launch(Set, "rev-1", IndexDigest, new[] { "boot-a" })),
                Is.Null);
            Assert.That(Directory.Exists(_cache), Is.False, "宣言のためだけに cache root を作らない");
        }

        // ─── AC14 合間の回収 ───

        [Test]
        public void IdleReclaimRetriesNotReadyAndRunsOnceWhenReady()
        {
            var ready = false;
            var definition = PlayHostFixture.Definition(_root);
            var host = new PlayHostAccess(() => ready ? PlayHostRegistration.Adopt(definition) : PlayHostRegistration.NotAdopted);
            var tried = new[] { false };
            var store = new FakeStore { Budget = 100 };
            var ports = Ports(store, tried: tried);
            var calls = 0;
            ContentRetentionHost.RunIdleReclaim(ports, Owner, () => { calls++; return Inputs(); },
                new PlayHostAccess(() => null, () => true));
            Assert.That((tried[0], calls), Is.EqualTo((false, 0)));
            ready = true;
            ContentRetentionHost.RunIdleReclaim(ports, Owner, () => { calls++; return Inputs(); }, host);
            ContentRetentionHost.RunIdleReclaim(ports, Owner, () => { calls++; return Inputs(); }, host);
            Assert.That((tried[0], calls), Is.EqualTo((true, 1)));
        }

        [Test]
        public void IdleReclaim_RunsOncePerEditorSession()
        {
            // (a) session で 1 回。(d) 記録が在る時だけその値まで。
            var tried = new bool[1];
            var store = new FakeStore { Budget = 777 };
            ContentRetentionHost.RunIdleReclaim(Ports(store, tried: tried), Owner, () => Inputs());
            ContentRetentionHost.RunIdleReclaim(Ports(store, tried: tried), Owner, () => Inputs());
            Assert.That(store.Evicted, Is.EqualTo(new[] { 777L }), "domain reload の後の 2 回目は何もしない");
            Assert.That(store.Declared, Has.Count.EqualTo(1));

            // (d) 記録が無ければ片付けだけ（目標を持たない Evict）。種は宣言が書くので、ここでは種を書けない store で見る。
            var unbudgeted = new FakeStore();
            var ports = Ports(unbudgeted);
            ports.OpenStore = _ => new NoBudgetStore(unbudgeted);
            ContentRetentionHost.RunIdleReclaim(ports, Owner, () => Inputs());
            Assert.That(unbudgeted.Evicted, Is.EqualTo(new[] { long.MaxValue }));

            // (b) installed の無い cache root は何もせず、作らない。
            _logs.Clear();
            ContentRetentionHost.RunIdleReclaim(RealPorts(), Owner, () => Inputs(Pin("rev-pin", DigestA)));
            Assert.That(Directory.Exists(_cache), Is.False);
            Assert.That(_logs, Has.Some.Contains("idle reclaim skipped"));

            // (c) transaction が取れない（Busy）時は飛ばして投げない。
            var busy = new FakeStore { Status = ContentRootWriteStatus.Busy, Budget = 1 };
            Assert.DoesNotThrow(() => ContentRetentionHost.RunIdleReclaim(Ports(busy), Owner, () => Inputs()));
            Assert.That(busy.Evicted, Is.Empty);
        }

        /// <summary>予算の記録を持たない（種の書き込みが記録に残らない）store。片付けだけの Evict を見るため。</summary>
        private sealed class NoBudgetStore : IContentRetentionStore
        {
            private readonly FakeStore _inner;
            internal NoBudgetStore(FakeStore inner) => _inner = inner;
            public bool HasInstalled => true;
            public ContentRootWriteStatus DeclareSelection(string owner, string contentSet, ContentRetentionRoot? root) => _inner.DeclareSelection(owner, contentSet, root);
            public ContentRootWriteStatus MarkLaunched(string owner, ContentRetentionRoot root, IReadOnlyList<string> units) => _inner.MarkLaunched(owner, root, units);
            public ContentRootWriteStatus SetBudget(long bytes) => ContentRootWriteStatus.RecordUnreadable;
            public long? SeedBudgetIfAbsent(long bytes) => null;
            public long? RecordedBudget() => null;
            public IReadOnlyList<ContentDeleteResult> Evict(long budgetBytes) => _inner.Evict(budgetBytes);
        }

        /// <summary>
        /// 実の cache: 古い順に <c>rev-pin</c>・<c>rev-new</c> を install し、この持ち主の選択の根（<c>rev-pin</c>）を 30 日前に宣言した（期限切れ）。
        /// 予算の記録は 1 つの entry を消せば入る値。宣言しないで回収すると古い <c>rev-pin</c> が先に消える。
        /// </summary>
        private async Task<(InstalledContent Pinned, InstalledContent Newer)> ExpiredPinCacheAsync(long? budget = null)
        {
            var pinned = await PlayEntryCandidatesTests.InstallInto(_root, _cache, "rev-pin");
            var newer = await PlayEntryCandidatesTests.InstallInto(_root, _cache, "rev-new");
            var past = new ContentCacheStore(_cache) { UtcNow = () => DateTime.UtcNow.AddDays(-30) };
            Assert.That(past.DeclareSelection(Owner, Set, new ContentRetentionRoot(Set, pinned.Revision, pinned.ManifestSha256)), Is.EqualTo(ContentRootWriteStatus.Written));
            var snapshot = new ContentCacheStore(_cache).Inspect();
            Assert.That(snapshot.Roots.Single().IsActive, Is.False, "fixture の根は期限切れ");
            Assert.That(new ContentCacheStore(_cache).SetBudget(budget ?? snapshot.UsedBytes - 1), Is.EqualTo(ContentRootWriteStatus.Written));
            return (pinned, newer);
        }

        private ContentRetentionHost.Inputs PinInputs(InstalledContent pinned) => Inputs(Pin(pinned.Revision, pinned.ManifestSha256));

        [Test]
        public async Task IdleReclaim_SkipsBatchMode_DeclaresFirst_AndNeverThrows()
        {
            // (e) batch mode では何もしない（印も立てない）。
            var tried = new bool[1];
            var store = new FakeStore { Budget = 1 };
            ContentRetentionHost.RunIdleReclaim(Ports(store, batch: true, tried: tried), Owner, () => Inputs());
            Assert.That((store.Declared.Count, store.Evicted.Count, tried[0]), Is.EqualTo((0, 0, false)));

            // (f) 回収の前に宣言する: 期限の切れたこの checkout の pin の revision が残り、新しい方が消える。
            var (pinned, newer) = await ExpiredPinCacheAsync();
            ContentRetentionHost.RunIdleReclaim(RealPorts(), Owner, () => PinInputs(pinned));
            Assert.That(Directory.Exists(pinned.RevisionRoot), Is.True, "宣言で根の期限が延び、pin の revision は残る");
            Assert.That(Directory.Exists(newer.RevisionRoot), Is.False, "予算まで回収した");
            Assert.That(_logs, Has.Some.Contains("idle reclaim ran: outcome=ok"));

            // (g) 根だけで予算を超える cache: Evict が BudgetUnsatisfied で終わっても投げない。
            Assert.That(new ContentCacheStore(_cache).SetBudget(1), Is.EqualTo(ContentRootWriteStatus.Written));
            _logs.Clear();
            Assert.DoesNotThrow(() => ContentRetentionHost.RunIdleReclaim(RealPorts(), Owner, () => PinInputs(pinned)));
            Assert.That(_logs, Has.Some.Contains("outcome=BudgetUnsatisfied"));
            Assert.That(Directory.Exists(pinned.RevisionRoot), Is.True);
        }

        [TestCase(ContentRootWriteStatus.Busy)]
        [TestCase(ContentRootWriteStatus.RecordUnreadable)]
        [TestCase(null)]
        public async Task IdleReclaim_IsSkippedUnlessTheDeclarationWasWritten(ContentRootWriteStatus? status)
        {
            // (h) 宣言が書けない（Busy・RecordUnreadable・投げる）→ Evict を呼ばない。store は Evict を受け付ける状態。
            var (pinned, _) = await ExpiredPinCacheAsync();
            var tried = new bool[1];
            var store = new DeclarationFailsStore(_cache, status);
            ContentRetentionHost.RunIdleReclaim(Ports(store, tried: tried), Owner, () => PinInputs(pinned));
            Assert.That(store.Evicts, Is.EqualTo(0));
            Assert.That(Directory.Exists(pinned.RevisionRoot), Is.True, "期限の切れた pin の revision は残る");
            Assert.That(_logs, Has.Some.Contains("idle reclaim skipped"));

            // (i) 1 回は試行の 1 回: 見送った session は domain reload の後にもう一度試さない。
            _logs.Clear();
            ContentRetentionHost.RunIdleReclaim(Ports(new FakeStore { Budget = 1 }, tried: tried), Owner, () => PinInputs(pinned));
            Assert.That(_logs, Is.Empty);
            Assert.That(tried[0], Is.True);
        }
    }
}
