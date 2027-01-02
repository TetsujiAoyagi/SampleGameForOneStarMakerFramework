#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;
using N = OneStarMaker.Tests.Editor.Build.OverlayRegistrationFixture;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位の列の session に上書きの層を足す区間（<see cref="ContentDirectorySession.AppendOverlayInSection"/>）と、その後の解決・route・追加・解除。
    /// native は fake（登録・解除・load を共通の log に書く）。上書きの native は単位と同じ backendFor に上書きの identity で作られる。
    /// 木は common {ProbeState} → boot {Boot} → {group {GroupData} → u1 {SceneU1, TexU1}, u2 {SceneU2, TexU2}}。
    /// </summary>
    public sealed class ContentUnitOverlaySessionTests
    {
        private const string OverlayIdentity = "s44overlay-build";
        private const string OverlaySet = "s44overlay";
        private const string GuidTexU1 = "a1000000000000000000000000000005";
        private const string GuidProbe = "a1000000000000000000000000000001";
        private const string GuidSceneU2 = "a1000000000000000000000000000006";
        private const string GuidNew = "c1000000000000000000000000000001";
        private static readonly string[] StartSet = { "common", "boot", "group", "u1" };

        /// <summary>単位の session と上書きの native・directory・root を組む。route は上書きを足した後に作る。</summary>
        private sealed class World
        {
            private readonly List<UnityEngine.Object> _objects = new();

            internal World(F fixture)
            {
                Fixture = fixture;
                OverlayPath = Path.Combine(fixture.Root, "overlay");
                Directory.CreateDirectory(OverlayPath);
                OverlayNative = new N.LayerNative("overlay", fixture.Log);
                fixture.Natives[OverlayIdentity] = OverlayNative;
                foreach (var native in fixture.Natives.Values)
                    native.TextureFactory = () => { var texture = new Texture2D(1, 1); _objects.Add(texture); return texture; };
            }

            internal F Fixture { get; }
            internal string OverlayPath { get; }
            internal N.LayerNative OverlayNative { get; }
            internal ContentDirectorySession Session { get; private set; } = null!;
            internal AssetManagement Assets { get; private set; } = null!;
            internal ContentUnitSupply Supply { get; private set; } = null!;
            internal List<string> Log => Fixture.Log;

            internal BuildContentOverlayBase Record(string? contentSet = null, string? revision = null, string? target = null, string? digest = null,
                string? declaration = "purpose")
                => new(contentSet ?? F.Set, revision ?? F.Revision, target ?? F.Target, digest ?? Fixture.IndexSha, declaration, OverlaySet, F.UnityVersion);

            internal void SetOverlayRoot(IReadOnlyList<BuildContentEntry> entries, BuildContentOverlayBase? record)
            {
                var root = ScriptableObject.CreateInstance<BuildContentRoot>();
                root.Initialize(OverlayIdentity, F.Target, entries, new BuildContentDeclaration("purpose", "Full", Array.Empty<KeyValuePair<string, string>>()), record);
                _objects.Add(root);
                OverlayNative.Root = root;
            }

            /// <summary>組を登録して AssetManagement に install し、供給を付ける（route はまだ作らない）。</summary>
            internal void Start(params string[] units)
            {
                Session = ContentDirectorySession.RegisterVerifiedUnits(Fixture.Verify(units.Length == 0 ? StartSet : units), name => Fixture.Natives[name]);
                Assets = new AssetManagement();
                Assets.InstallContentDirectory(Session);
                Supply = new ContentUnitSupply(Session,
                    new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("o", Fixture.Origin), ContentOriginTrust.AcceptDeclared) },
                    Fixture.Store, Fixture.IndexSha, 1024 * 1024);
                Session.AttachUnitSupply(Supply);
            }

            internal AppendResult AddOverlay() => Session.AppendOverlayInSection(OverlayPath, OverlayIdentity);

            internal RegisteredDirectoryRoute Route()
            {
                Assert.That(RegisteredDirectoryRoute.TryCreate(Session, Assets, out var route, out var reason), Is.True, reason);
                return route!;
            }

            internal bool CanDelete(string identity, string path)
            {
                if (!ContentRevisionGate.TryAcquireDelete(identity, F.Target, path, out var lease, out _)) return false;
                lease!.Dispose();
                return true;
            }

            internal bool CanDeleteOverlay() => CanDelete(OverlayIdentity, OverlayPath);
            internal bool CanDeleteUnit(string unit) => CanDelete(F.Identity(unit), Path.Combine(Fixture.UnitRoot(unit), "content"));

            internal async Task CloseAsync()
            {
                try
                {
                    if (Assets != null && Session != null && Assets.IsInstalledContentDirectory(Session)) await Assets.CloseContentDirectoryAsync();
                }
                catch (Exception) { /* 失敗の経路の test は自分で後始末の結果を確かめる。 */ }
                if (Session != null && !Session.IsClosed) Session.CompletePlayStop();
                foreach (var value in _objects) if (value != null) UnityEngine.Object.DestroyImmediate(value);
            }
        }

        // 失敗の型が違う時や失敗が無い時も、cast の例外でなく assert の失敗として赤にする（誤った実装の検出の根拠を assert に置く）。
        private static ContentDirectoryFailureCode CodeOf(Exception? failure)
        {
            Assert.That(failure, Is.InstanceOf<ContentDirectoryException>(), failure?.ToString() ?? "no failure");
            return ((ContentDirectoryException)failure!).Code;
        }

        private static Task With(Func<World, Task> body) => F.WithAsync(async fixture =>
        {
            var world = new World(fixture);
            try { await body(world); }
            finally { await world.CloseAsync(); }
        });

        private static BuildContentEntry Obj(string key, string guid) => N.ObjectEntry(key, "Full", guid);
        private static ContentRequest Asset(string key, string representation = "Full") => new(key, ContentKind.Object, representation);

        // ─── AC-R1: 照合と区間の条件 ───

        [Test]
        public Task MatchingRecord_PublishesTheOverlayLayerAtTheEndOfTheLedger() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, w.Record());
            w.Start();

            var result = w.AddOverlay();

            Assert.That(result.Failure, Is.Null, result.Failure?.ToString());
            Assert.That(w.Session.OverlayLayer, Is.Not.Null);
            Assert.That(w.Session.LedgerSnapshot(), Is.EqualTo(StartSet.Select(F.Identity).Concat(new[] { OverlayIdentity })));
            Assert.That(w.Log.Last(), Is.EqualTo("overlay register"));
            Assert.That(w.CanDeleteOverlay(), Is.False, "登録中は上書きの path の削除の許可を拒む");
            Assert.That(w.CanDeleteUnit("u1"), Is.False, "登録中は単位の path の削除の許可を拒む");
            await Task.CompletedTask;
        });

        private static IEnumerable<TestCaseData> MismatchCases()
        {
            yield return new TestCaseData("contentSet", null).SetName("OverlayRecord_ContentSetDiffers_IsMismatch");
            yield return new TestCaseData("revision", null).SetName("OverlayRecord_RevisionDiffers_IsMismatch");
            yield return new TestCaseData("target", null).SetName("OverlayRecord_TargetDiffers_IsMismatch");
            yield return new TestCaseData("manifestSha256", null).SetName("OverlayRecord_DigestIsTheBootstrapUnitManifest_IsMismatch");
            yield return new TestCaseData("declarationName", null).SetName("OverlayRecord_DeclarationDiffers_IsMismatch");
            yield return new TestCaseData("manifestSha256", "unit").SetName("OverlayRecord_RevisionIsAUnitIdentity_IsMismatch");
        }

        [TestCaseSource(nameof(MismatchCases))]
        public Task MismatchedRecord_IsRolledBack_AndTheSessionStaysAUnitSession(string field, string? variant) => With(async w =>
        {
            w.Start();
            var bootManifest = w.Session.VerifiedUnits!.Units[1].ManifestSha256;
            var record = field switch
            {
                "contentSet" => w.Record(contentSet: "other-set"),
                "revision" => w.Record(revision: "20261204T000000000Z-ffffffffffffffffffffffffffffffff"),
                "target" => w.Record(target: "Other-Target"),
                "declarationName" => w.Record(declaration: "another"),
                _ when variant == "unit" => w.Record(revision: F.Identity("boot"), digest: bootManifest),
                _ => w.Record(digest: bootManifest),
            };
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, record);
            var mark = w.Log.Count;

            var result = w.AddOverlay();

            Assert.That(result.Failure, Is.InstanceOf<ContentDirectoryException>());
            Assert.That(result.Failure, Is.InstanceOf<ContentDirectoryException>(), result.Failure?.ToString() ?? "no failure");
            var error = (ContentDirectoryException)result.Failure!;
            Assert.That(error.Code, Is.EqualTo(ContentDirectoryFailureCode.OverlayBaseMismatch), error.Message);
            StringAssert.Contains(variant == "unit" ? "revision" : field, error.Message);
            Assert.That(result.Retained, Is.False);
            Assert.That(w.Log.Skip(mark), Is.EqualTo(new[] { "overlay register", "overlay unregister" }), "native の登録を巻き戻す");
            Assert.That(w.Session.OverlayLayer, Is.Null);
            Assert.That(w.Session.LedgerSnapshot(), Is.EqualTo(StartSet.Select(F.Identity)));
            Assert.That(w.CanDeleteOverlay(), Is.True, "延長を返す");
            Assert.That(w.Session.IsAccepting, Is.True);
            Assert.That(w.Session.ResolveEntry("TexU1", BuildContentKind.Object, "Full").Layer!.UnitName, Is.EqualTo("u1"), "単位の session として使える");
            await Task.CompletedTask;
        });

        [Test]
        public Task OverlayWithoutRecord_IsMissing_AndRolledBack() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, null);
            w.Start();
            var mark = w.Log.Count;

            var result = w.AddOverlay();

            Assert.That(CodeOf(result.Failure), Is.EqualTo(ContentDirectoryFailureCode.OverlayBaseMissing));
            Assert.That(w.Log.Skip(mark), Is.EqualTo(new[] { "overlay register", "overlay unregister" }));
            Assert.That(w.CanDeleteOverlay(), Is.True);
            Assert.That(w.Session.OverlayLayer, Is.Null);
            await Task.CompletedTask;
        });

        [Test]
        public Task SecondOverlay_StoppedSession_LiveToken_AndUnitIdentity_AreInvalidConfiguration() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, w.Record());
            w.Start();

            // 生きている token（最初の load の後）。
            var handle = await w.Session.LoadAssetAsync<Texture2D>("ProbeState", "Full", CancellationToken.None);
            var mark = w.Log.Count;
            Assert.That(Assert.Throws<ContentDirectoryException>(() => w.AddOverlay())!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            w.Session.Release(handle);
            // 単位の形の identity。
            Assert.That(Assert.Throws<ContentDirectoryException>(() => w.Session.AppendOverlayInSection(w.OverlayPath, F.Identity("u2")))!.Code,
                Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            Assert.That(w.Log.Skip(mark).Where(x => x.Contains("register")), Is.Empty, "何も登録しない");

            Assert.That(w.AddOverlay().Failure, Is.Null);
            // 2 回目。
            Assert.That(Assert.Throws<ContentDirectoryException>(() => w.AddOverlay())!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            // 止めた session。
            w.Session.BeginStop();
            Assert.That(Assert.Throws<ContentDirectoryException>(() => w.AddOverlay())!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
        });

        [Test]
        public Task NonUnitSession_RefusesTheOverlayAppend() => F.WithAsync(async f =>
        {
            var path = Path.Combine(f.Root, "plain");
            Directory.CreateDirectory(path);
            var native = new N.LayerNative("plain", f.Log) { Root = f.NewRoot("plain", new[] { F.Entry("Plain", BuildContentKind.Object, "b1000000000000000000000000000001") }) };
            var plain = ContentDirectorySession.Register(path, "plain", F.Target, native);
            try
            {
                Assert.That(Assert.Throws<ContentDirectoryException>(() => plain.AppendOverlayInSection(path, OverlayIdentity))!.Code,
                    Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            }
            finally { await plain.CloseAsync(); }
        });

        [Test]
        public Task OverlayNative_IsMadeByTheUnitBackendFactory() => With(async w =>
        {
            var asked = new List<string>();
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, w.Record());
            var session = ContentDirectorySession.RegisterVerifiedUnits(w.Fixture.Verify(StartSet), name => { asked.Add(name); return w.Fixture.Natives[name]; });
            try
            {
                Assert.That(session.AppendOverlayInSection(w.OverlayPath, OverlayIdentity).Failure, Is.Null);
                Assert.That(asked.Last(), Is.EqualTo(OverlayIdentity), "上書きの native も単位の作り方で、上書きの identity を渡して作る");
                Assert.That(w.Log, Does.Contain("overlay register"), "fake の native の登録の一覧に上書きの層が入る");
            }
            finally { await session.CloseAsync(); }
        });

        // ─── AC-R2: 影 ───

        [Test]
        public Task UnitEntryWithTheOverlayRootNativeId_IsShadowed_InANonCommonUnit_AndInCommon() => With(async w =>
        {
            // 上書きにだけある root 2 つが、u1 の TexU1 と common の ProbeState と同じ native の id を持つ。
            w.SetOverlayRoot(new[] { Obj("OverlayOnlyA", GuidTexU1), Obj("OverlayOnlyB", GuidProbe) }, w.Record());
            w.Start();
            Assert.That(w.AddOverlay().Failure, Is.Null);

            foreach (var key in new[] { "TexU1", "ProbeState" })
            {
                var resolution = w.Session.ResolveEntry(key, BuildContentKind.Object, "Full");
                Assert.That(resolution.Entry, Is.Null, key + " の単位の entry を読まない");
                Assert.That(resolution.BaseShadowedAtRequested, Is.True, key);
                var error = Assert.Throws<ContentDirectoryException>(() => new ContentDirectoryAssetBackend(w.Session).GetObjectKey(key, "Full"));
                Assert.That(error!.Code, Is.EqualTo(ContentDirectoryFailureCode.EntryMissing), key + ": content 入口も読まない");
            }
            var u1Loads = w.Fixture.Natives["u1"].LoadCount;
            var route = w.Route();
            var found = await route.UnitsProvider!.FindAsync(Asset("TexU1"), CancellationToken.None);
            Assert.That(found.Status, Is.EqualTo(ContentAvailabilityStatus.NotFound), "loader の候補にもならない");
            Assert.That(w.Fixture.Natives["u1"].LoadCount, Is.EqualTo(u1Loads));
        });

        // ─── AC-R3: 上書きの後の単位の追加 ───

        [Test]
        public Task UnitAddedAfterTheOverlay_WithTheOverlayRootNativeId_IsRolledBackAsAmbiguous_AndTheOverlayStays() => With(async w =>
        {
            // u2 の SceneU2 を上書きの root（新しい Scene）と同じ native の id にする。
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew), N.SceneEntry("OverlayScene", "Full", GuidSceneU2) }, w.Record());
            w.Start();
            Assert.That(w.AddOverlay().Failure, Is.Null);
            var appended = InstalledRevisionUnits.VerifyAppendInsideLease(w.Session.VerifiedUnits!, new[] { "u2" });
            var mark = w.Log.Count;

            var result = w.Session.AppendUnitsInSection(appended);

            Assert.That(CodeOf(result.Failure), Is.EqualTo(ContentDirectoryFailureCode.EntryAmbiguous));
            Assert.That(w.Log.Skip(mark), Is.EqualTo(new[] { "u2 register", "u2 unregister" }));
            Assert.That(w.CanDeleteUnit("u2"), Is.True);
            Assert.That(w.Session.OverlayLayer, Is.Not.Null, "上書きの層はそのまま");
            Assert.That(w.Session.ResolveEntry("TexU1", BuildContentKind.Object, "Full").Layer!.IsOverlay, Is.True);
            Assert.That(w.Session.LedgerSnapshot(), Is.EqualTo(StartSet.Select(F.Identity).Concat(new[] { OverlayIdentity })));
            await Task.CompletedTask;
        });

        [Test]
        public Task UnitAddedAfterTheOverlay_WithoutOverlap_Passes_AndKeepsTheOverlayShadowAndIds() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew), Obj("OverlayOnly", GuidProbe) }, w.Record());
            w.Start();
            Assert.That(w.AddOverlay().Failure, Is.Null);
            var appended = InstalledRevisionUnits.VerifyAppendInsideLease(w.Session.VerifiedUnits!, new[] { "u2" });

            var result = w.Session.AppendUnitsInSection(appended);

            Assert.That(result.Failure, Is.Null, result.Failure?.ToString());
            Assert.That(w.Session.LedgerSnapshot(), Is.EqualTo(StartSet.Select(F.Identity).Concat(new[] { OverlayIdentity, F.Identity("u2") })));
            Assert.That(w.Session.ResolveEntry("TexU1", BuildContentKind.Object, "Full").Layer!.IsOverlay, Is.True, "上書きの層は差し替えで落ちない");
            Assert.That(w.Session.ResolveEntry("ProbeState", BuildContentKind.Object, "Full").BaseShadowedAtRequested, Is.True, "影も落ちない");
            Assert.That(w.Session.ResolveEntry("SceneU2", BuildContentKind.Scene, "Full").Layer!.UnitName, Is.EqualTo("u2"));
            await Task.CompletedTask;
        });

        // ─── AC-R4: 解決の順と route ───

        [Test]
        public Task Resolution_OverlayFirst_ThenTheKeyUnit_AndOverlayOnlyRoots() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew), Obj("TexU2", "c1000000000000000000000000000002"), Obj("TexNew", "c1000000000000000000000000000003") },
                w.Record());
            w.Start();
            Assert.That(w.AddOverlay().Failure, Is.Null);
            var route = w.Route();
            var u2Queries = w.Supply.Records.Count;

            // (a) 上書きにある key は上書きから（key の単位 u2 が未登録でも供給を呼ばない）。
            Assert.That(w.Session.ResolveEntry("TexU2", BuildContentKind.Object, "Full").Layer!.IsOverlay, Is.True);
            Assert.That(w.Session.ResolveEntry("TexU1", BuildContentKind.Object, "Full").Layer!.IsOverlay, Is.True);
            // (b) 上書きに無い key は key の単位の層から。
            Assert.That(w.Session.ResolveEntry("SceneU1", BuildContentKind.Scene, "Full").Layer!.UnitName, Is.EqualTo("u1"));
            // (c) 上書きにだけある root は上書きから。
            Assert.That(w.Session.ResolveEntry("TexNew", BuildContentKind.Object, "Full").Layer!.IsOverlay, Is.True);
            // 上書きに無く key の単位が未登録の key は未登録の単位の結果。
            Assert.That(w.Session.ResolveEntry("SceneU2", BuildContentKind.Scene, "Full").UnregisteredUnit, Is.EqualTo("u2"));

            var overlayCandidate = await route.OverlayProvider!.FindAsync(Asset("TexU2"), CancellationToken.None);
            Assert.That(overlayCandidate.Status, Is.EqualTo(ContentAvailabilityStatus.Available), overlayCandidate.Reason);
            var candidate = overlayCandidate.Candidate!;
            Assert.That(candidate.SourceKind, Is.EqualTo(ContentSourceKind.ContentOverlay));
            Assert.That(candidate.AcceptanceBasis, Is.EqualTo(ContentAcceptanceBasis.RecordedBaseMatch));
            Assert.That(candidate.Identity, Is.EqualTo(new ContentIdentity(OverlaySet, OverlayIdentity, F.Target, string.Empty)));
            Assert.That(candidate.Facts[ContentCompatibilityFactKeys.OverlayBaseContentSet], Is.EqualTo(F.Set));
            Assert.That(candidate.Facts[ContentCompatibilityFactKeys.OverlayBaseRevision], Is.EqualTo(F.Revision));
            Assert.That(candidate.Facts[ContentCompatibilityFactKeys.OverlayBaseTarget], Is.EqualTo(F.Target));
            Assert.That(candidate.Facts[ContentCompatibilityFactKeys.OverlayBaseManifestSha256], Is.EqualTo(w.Fixture.IndexSha));
            Assert.That((await route.UnitsProvider!.FindAsync(Asset("TexU2"), CancellationToken.None)).Status, Is.EqualTo(ContentAvailabilityStatus.NotFound),
                "単位の供給元は上書きを選んだ要求に候補を返さない");
            Assert.That((await route.OverlayProvider.FindAsync(new ContentRequest("SceneU1", ContentKind.Scene, "Full"), CancellationToken.None)).Status,
                Is.EqualTo(ContentAvailabilityStatus.NotFound));

            // loader を通して読む: 上書きの候補が resolver に捨てられず、上書きの native が load を受ける。
            var outcome = await route.Loader.LoadAssetAsync<Texture2D>(Asset("TexU2"), AssetOwner.Manual);
            Assert.That(outcome.Record.Candidate.ProviderId, Is.EqualTo(RegisteredDirectoryProvider.OverlayId));
            Assert.That(w.OverlayNative.LastEntry!.LogicalKey, Is.EqualTo("TexU2"));
            w.Assets.Release(outcome.Handle);
            Assert.That(w.Supply.Records.Count, Is.EqualTo(u2Queries), "上書きで答えた要求は供給を呼ばない");
            Assert.That(w.Session.HasUnit("u2"), Is.False);

            var unitOutcome = await route.Loader.LoadSceneAsync(new ContentRequest("SceneU1", ContentKind.Scene, "Full"));
            Assert.That(unitOutcome.Record.Candidate.ProviderId, Is.EqualTo(RegisteredUnitsProvider.UnitsId));
            Assert.That(unitOutcome.Record.Candidate.Identity.Revision, Is.EqualTo(F.Identity("u1")));
        });

        [Test]
        public Task Resolution_RequestedRepresentationOnlyInTheUnregisteredUnit_WaitsForIt_AndAnswersTheSameAfterAdding() => F.WithAsync(async f =>
        {
            // 索引は u2 の TexU2 に Whitebox を示す。上書きは TexU2 と TexU1 の Full だけを持つ。
            var w = new World(f);
            try
            {
                w.SetOverlayRoot(new[] { Obj("TexU2", GuidNew), Obj("TexU1", "c1000000000000000000000000000004") }, w.Record());
                w.Start();
                Assert.That(w.AddOverlay().Failure, Is.Null);

                // (e) 上書きに要求の表現が無く、索引が未登録の単位に要求の表現を示す: 上書きの Full へ落とさず、未登録の単位の結果。
                var before = w.Session.ResolveEntry("TexU2", BuildContentKind.Object, "Whitebox");
                Assert.That(before.Entry, Is.Null);
                Assert.That(before.UnregisteredUnit, Is.EqualTo("u2"));
                // (f) 索引が要求の表現を示さない key（TexU1 の Whitebox）は上書きの Full。
                var fallback = w.Session.ResolveEntry("TexU1", BuildContentKind.Object, "Whitebox");
                Assert.That(fallback.Layer!.IsOverlay, Is.True);
                Assert.That(fallback.Entry!.Representation, Is.EqualTo("Full"));
                // 要求の表現 Full は上書きから（未登録でも）。
                Assert.That(w.Session.ResolveEntry("TexU2", BuildContentKind.Object, "Full").Layer!.IsOverlay, Is.True);

                Assert.That(w.Session.AppendUnitsInSection(InstalledRevisionUnits.VerifyAppendInsideLease(w.Session.VerifiedUnits!, new[] { "u2" })).Failure,
                    Is.Null);

                // (d) 足した後: 単位の層の要求の表現から（Full へ落とさない）。登録の前後で、上書きの Full を返すことは無い。
                var after = w.Session.ResolveEntry("TexU2", BuildContentKind.Object, "Whitebox");
                Assert.That(after.Layer!.UnitName, Is.EqualTo("u2"));
                Assert.That(after.Entry!.Representation, Is.EqualTo("Whitebox"));
                Assert.That(w.Session.ResolveEntry("TexU2", BuildContentKind.Object, "Full").Layer!.IsOverlay, Is.True);
            }
            finally { await w.CloseAsync(); }
        }, null, new[] { new F.ExtraRoot("u2", "TexU2", BuildContentKind.Object, "Whitebox", "d1000000000000000000000000000001") });

        // ─── AC-E4: 経路 Built + open scenes の単位の route（上書きなし） ───

        /// <summary>開いている Scene の複製の供給元の代わり。宣言した key にだけ、複製の由来と受け入れ根拠の候補を返す。</summary>
        private sealed class SnapshotLikeProvider : IContentProvider
        {
            private readonly string _key;
            internal SnapshotLikeProvider(string key) => _key = key;
            internal int Finds;
            public string Id => "test-snapshot";
            public ContentSourceKind SourceKind => ContentSourceKind.EditorSnapshot;

            public ValueTask<ContentAvailability> FindAsync(ContentRequest request, CancellationToken cancellationToken)
            {
                Finds++;
                if (request.Kind != ContentKind.Scene || request.LogicalKey != _key)
                    return new ValueTask<ContentAvailability>(new ContentAvailability(ContentAvailabilityStatus.NotFound));
                return new ValueTask<ContentAvailability>(new ContentAvailability(ContentAvailabilityStatus.Available, new ContentCandidate(Id, SourceKind,
                    request.LogicalKey, request.Kind, request.Representation, default, null, ContentAcceptanceBasis.OpenSceneSnapshot,
                    ContentLoadPath.AlreadyLoadedScene)));
            }
        }

        [Test]
        public Task UnitRouteWithASnapshotProvider_PutsItFirst_OpenSceneKeysComeFromIt_OtherKeysFromTheUnits() => With(async w =>
        {
            w.Start("common", "boot");
            var snapshot = new SnapshotLikeProvider("SceneU2");
            Assert.That(RegisteredDirectoryRoute.TryCreate(w.Session, w.Assets, snapshot, out var route, out var reason), Is.True, reason);
            Assert.That(route!.Policy.Providers.Select(x => x.Id), Is.EqualTo(new[] { "test-snapshot", RegisteredUnitsProvider.UnitsId }));

            // 開いている Scene の key は複製から（u2 は未登録のまま、供給を呼ばない）。
            var scene = await new ContentResolver().ResolveAsync(new ContentRequest("SceneU2", ContentKind.Scene, "Full"), route.Policy, CancellationToken.None);
            Assert.That(scene.Candidate?.ProviderId, Is.EqualTo("test-snapshot"));
            Assert.That(w.Supply.Records, Is.Empty);
            Assert.That(w.Session.HasUnit("u2"), Is.False);

            // 他の key は単位の供給元から（未登録の単位は供給が足す）。
            var outcome = await route.Loader.LoadAssetAsync<Texture2D>(Asset("TexU2"), AssetOwner.Manual);
            Assert.That(outcome.Record.Candidate.ProviderId, Is.EqualTo(RegisteredUnitsProvider.UnitsId));
            Assert.That(w.Session.HasUnit("u2"), Is.True);
            Assert.That(snapshot.Finds, Is.GreaterThanOrEqualTo(2), "複製の供給元は先頭で毎回 probe される");
            w.Assets.Release(outcome.Handle);
        });

        // ─── AC-R6: 解除の順と巻き戻し ───

        [Test]
        public Task Close_UnregistersAddedUnitsThenTheOverlayThenTheStartUnits() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, w.Record());
            w.Start();
            Assert.That(w.AddOverlay().Failure, Is.Null);
            Assert.That(w.Session.AppendUnitsInSection(InstalledRevisionUnits.VerifyAppendInsideLease(w.Session.VerifiedUnits!, new[] { "u2" })).Failure, Is.Null);
            var mark = w.Log.Count;

            await w.Assets.CloseContentDirectoryAsync();

            Assert.That(w.Log.Skip(mark).Where(x => x.EndsWith(" unregister")),
                Is.EqualTo(new[] { "u2 unregister", "overlay unregister", "u1 unregister", "group unregister", "boot unregister", "common unregister" }));
            Assert.That(w.CanDeleteOverlay() && w.CanDeleteUnit("common") && w.CanDeleteUnit("u2"), Is.True);
        });

        [Test]
        public Task PlayStop_UsesTheSameReverseOrder() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, w.Record());
            w.Start();
            Assert.That(w.AddOverlay().Failure, Is.Null);
            var mark = w.Log.Count;

            w.Session.CompletePlayStop();

            Assert.That(w.Log.Skip(mark).Where(x => x.EndsWith(" unregister")),
                Is.EqualTo(new[] { "overlay unregister", "u1 unregister", "group unregister", "boot unregister", "common unregister" }));
            await Task.CompletedTask;
        });

        [Test]
        public Task OverlayUnregisterFailure_KeepsTheStartUnits_AndDefersTheRollback() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, w.Record());
            w.Start();
            Assert.That(w.AddOverlay().Failure, Is.Null);
            // close の解除と Play 停止の解除の両方を失敗させる（今の経路: close の失敗 → Play 停止の解除 → 巻き戻しの保留）。
            w.OverlayNative.FailUnregisterCount = 2;
            var mark = w.Log.Count;

            try { await w.Assets.CloseContentDirectoryAsync(); }
            catch (Exception) { /* close の解除の失敗 */ }
            Assert.That(w.Log.Skip(mark).Where(x => x.Contains("unregister")), Is.EqualTo(new[] { "overlay unregister-failed" }), "上書きを外せないので単位を外さない");
            w.Assets.CompleteContentDirectoryPlayStop();

            Assert.That(w.Log.Skip(mark).Where(x => x.Contains("unregister")), Is.EqualTo(new[] { "overlay unregister-failed", "overlay unregister-failed" }),
                "Play 停止の解除でも上書きの後ろの単位を外さない");
            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.True);
            // 次の登録は再試行の後に通る。
            var next = w.Fixture.Register("common");
            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.False);
            Assert.That(w.Log.Skip(mark).Where(x => x.EndsWith(" unregister")).Take(5),
                Is.EqualTo(new[] { "overlay unregister", "u1 unregister", "group unregister", "boot unregister", "common unregister" }));
            await next.CloseAsync();
        });

        [Test]
        public Task OverlayRollbackFailure_StopsTheSession_AndTheLedgerKeepsTheOverlay() => With(async w =>
        {
            w.SetOverlayRoot(new[] { Obj("TexU1", GuidNew) }, w.Record(target: "Other-Target"));
            w.Start();
            w.OverlayNative.FailUnregisterCount = 1;

            var result = w.AddOverlay();

            Assert.That(result.Failure, Is.Not.Null);
            Assert.That(result.Retained, Is.True);
            Assert.That(w.Session.IsFaulted, Is.True, "止めた状態");
            Assert.That(w.Supply.IsStopped, Is.True);
            Assert.That(w.Session.OverlayLayer, Is.Null, "公開しない");
            Assert.That(w.Session.LedgerSnapshot().Last(), Is.EqualTo(OverlayIdentity), "台帳にだけ入れ、終わりの解除で解除し直す");
            var mark = w.Log.Count;
            await w.Assets.CloseContentDirectoryAsync();
            Assert.That(w.Log.Skip(mark).First(x => x.Contains("unregister")), Is.EqualTo("overlay unregister"));
        });
    }
}
