#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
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
    /// 単位の base に上書きを重ねる起動（<see cref="ContentUnitStartup.Install(ContentUnitStartupSettings, string, AssetManagement, Func{string, IContentNativeDirectory}, Func{ContentDirectorySession, IReadOnlyList{ContentAcquisitionOrigin}, ContentCacheStore, string, long, ContentUnitSupply}, Action{ContentDirectorySession}?, CancellationToken)"/>）:
    /// bootstrap の組の登録 → onInstalled → 供給で起動の組の残りを足す → 上書きの層、の順と、失敗・停止の後始末。
    /// key は入口が書く形で test が作り、製品の判定（<see cref="ContentUnitStartup.DecideFromValues"/>）で設定にする。
    /// native は fake（登録・解除を共通の log に書く）、AssetManagement は実物、供給は製品の物（取得元は手元の directory）。
    /// </summary>
    public sealed class ContentUnitOverlayStartupTests
    {
        private const string OverlayIdentity = "s44overlay-start";

        // 失敗の型が違う時や失敗が無い時も、cast の例外でなく assert の失敗として赤にする（誤った実装の検出の根拠を assert に置く）。
        private static ContentDirectoryFailureCode CodeOf(Exception? failure)
        {
            Assert.That(failure, Is.InstanceOf<ContentDirectoryException>(), failure?.ToString() ?? "no failure");
            return ((ContentDirectoryException)failure!).Code;
        }

        private static string OverlayPath(F f) => Path.Combine(f.Root, "overlay");

        internal static ContentUnitStartupSettings Settings(F f, string baseUnits)
        {
            var values = new Dictionary<string, string>
            {
                ["content:runtimeMode"] = "directory",
                ["content:buildIdentity"] = F.Revision,
                ["content:representation"] = "Full",
                ["content:unitCacheRoot"] = f.CacheRoot,
                ["content:unitContentSet"] = F.Set,
                ["content:unitRevisionIndexSha256"] = f.IndexSha,
                ["content:unitDiskBudgetBytes"] = "1048576",
                ["content:unitOriginDirectory"] = f.Origin,
                ["editor:contentOverlayPath"] = OverlayPath(f),
                ["editor:contentOverlayIdentity"] = OverlayIdentity,
                ["content:unitOverlayBaseUnits"] = baseUnits,
            };
            var decision = ContentUnitStartup.DecideFromValues(values, true, false);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            Assert.That(decision.Settings!.Overlay, Is.Not.Null);
            return decision.Settings!;
        }

        private static readonly List<UnityEngine.Object> Objects = new();

        internal static N.LayerNative Overlay(F f, BuildContentOverlayBase? record = null)
        {
            Directory.CreateDirectory(OverlayPath(f));
            var root = ScriptableObject.CreateInstance<BuildContentRoot>();
            root.Initialize(OverlayIdentity, F.Target, new[] { N.ObjectEntry("TexU1", "Full", "c2000000000000000000000000000001") },
                new BuildContentDeclaration("purpose", "Full", Array.Empty<KeyValuePair<string, string>>()),
                record ?? new BuildContentOverlayBase(F.Set, F.Revision, F.Target, f.IndexSha, "purpose", "s44overlay", F.UnityVersion));
            Objects.Add(root);
            var native = new N.LayerNative("overlay", f.Log) { Root = root };
            f.Natives[OverlayIdentity] = native;
            return native;
        }

        [TearDown]
        public void DestroyObjects()
        {
            foreach (var value in Objects) if (value != null) UnityEngine.Object.DestroyImmediate(value);
            Objects.Clear();
        }

        internal static ContentUnitSupply Supply(ContentDirectorySession session, IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store,
            string digest, long budget) => new(session, origins, store, digest, budget);

        private static UniTask<ContentDirectorySession> Install(F f, ContentUnitStartupSettings settings, AssetManagement assets,
            Action<ContentDirectorySession>? onInstalled = null,
            Func<ContentDirectorySession, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, string, long, ContentUnitSupply>? createSupply = null)
            => ContentUnitStartup.Install(settings, F.Target, assets, name => f.Natives[name], createSupply ?? Supply, onInstalled, CancellationToken.None);

        internal static async UniTask<Exception> CatchAsync(Func<UniTask> run)
        {
            try { await run(); }
            catch (Exception e) { return e; }
            Assert.Fail("Expected an exception but nothing was thrown.");
            throw new InvalidOperationException("unreachable");
        }

        private static string[] Registers(F f) => f.Log.Where(x => x.EndsWith(" register")).ToArray();

        // ─── AC-R5 (a)(d): 順と配線の行 ───

        [Test]
        public Task Install_RegistersBootstrap_ThenHandsTheSession_ThenAddsTheRestBySupply_ThenTheOverlay() => F.WithAsync(async f =>
        {
            Overlay(f);
            var assets = new AssetManagement();
            ContentDirectorySession? handed = null;

            var session = await Install(f, Settings(f, "common,boot,group,u1"), assets, s => { handed = s; f.Log.Add("onInstalled"); });
            try
            {
                Assert.That(handed, Is.SameAs(session));
                Assert.That(f.Log.Where(x => x.EndsWith(" register") || x == "onInstalled"),
                    Is.EqualTo(new[] { "common register", "boot register", "onInstalled", "group register", "u1 register", "overlay register" }));
                Assert.That(session.LedgerSnapshot(), Is.EqualTo(new[] { "common", "boot", "group", "u1" }.Select(F.Identity).Concat(new[] { OverlayIdentity })));
                Assert.That(session.Supply!.Records.Select(x => string.Join(",", x.Units)), Is.EqualTo(new[] { "group", "u1" }));
                Assert.That(session.OverlayLayer, Is.Not.Null);

                Assert.That(RegisteredDirectoryRoute.TryCreate(session, assets, out var route, out var reason), Is.True, reason);
                string wired = "";
                Assert.DoesNotThrow(() => wired = ContentResolutionWiring.FormatWired(route!), "単位の route で Provider を読まない");
                Assert.That(wired, Does.Contain("provider=registered-content-units"));
                Assert.That(wired, Does.Contain("overlayProvider=registered-content-overlay"));
            }
            finally { await assets.CloseContentDirectoryAsync(); }
            Assert.That(f.NoReservation(), Is.True);
        });

        [Test]
        public Task Install_WithOnlyTheBootstrapSet_AddsTheOverlayRightAfterIt_WithoutOpeningTheOrigin() => F.WithAsync(async f =>
        {
            // 起動の組が bootstrap の組だけの計画（値は空にならない）。取得元を消しておき、開かないことを確かめる。
            Overlay(f);
            Directory.Delete(f.Origin, true);
            var assets = new AssetManagement();
            var session = await Install(f, Settings(f, "common,boot"), assets, _ => { });
            try
            {
                Assert.That(Registers(f), Is.EqualTo(new[] { "common register", "boot register", "overlay register" }));
                Assert.That(session.Supply!.Records, Is.Empty, "bootstrap の組の外の単位を足さない");
                Assert.That(session.OverlayLayer, Is.Not.Null);
            }
            finally { await assets.CloseContentDirectoryAsync(); }
        });

        [Test]
        public Task BootstrapUnitsAnywhereInTheValue_AreNotAddedAgain() => F.WithAsync(async f =>
        {
            // 値の中の bootstrap の組の位置は検査しない。bootstrap の組を除いた単位を値の順に足す。
            Overlay(f);
            var assets = new AssetManagement();
            var session = await Install(f, Settings(f, "group,common,u1,boot"), assets, _ => { });
            try
            {
                Assert.That(Registers(f), Is.EqualTo(new[] { "common register", "boot register", "group register", "u1 register", "overlay register" }));
            }
            finally { await assets.CloseContentDirectoryAsync(); }
        });

        // ─── AC-R5: 起動の失敗（単位だけの Play に入らない） ───

        // 判定の表の Install の行: 形は正しいが、索引に無い単位がある、または bootstrap の組を全ては含まない。
        [TestCase("common,boot,u9", "u9")]
        [TestCase("common,boot,group,u9,u1", "u9")]
        [TestCase("common,group,u1", "boot")]
        [TestCase("group,u1", "common")]
        public Task Row9_BaseUnitsOutsideTheIndexOrWithoutTheBootstrapSet_AreRejectedBeforeRegistration(string value, string named) => F.WithAsync(async f =>
        {
            Overlay(f);
            var assets = new AssetManagement();
            var handed = false;
            var thrown = await CatchAsync(async () => await Install(f, Settings(f, value), assets, _ => handed = true));
            Assert.That(CodeOf(thrown), Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration), thrown.Message);
            Assert.That(thrown.Message, Does.Contain(named));
            Assert.That(Registers(f), Is.Empty, "native の登録の前に拒む");
            Assert.That(handed, Is.False, "onInstalled を呼ばない");
            Assert.That(f.NoReservation(), Is.True);
        });

        [Test]
        public Task OverlayWithoutOnInstalled_IsRejectedBeforeRegistration() => F.WithAsync(async f =>
        {
            // 後始末の所有者を 1 つにするため、上書きの設定がある起動は session を受ける呼び手を必須にする。
            Overlay(f);
            var assets = new AssetManagement();
            var thrown = await CatchAsync(async () => await Install(f, Settings(f, "common,boot,group,u1"), assets));
            Assert.That(CodeOf(thrown), Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration), thrown.Message);
            Assert.That(Registers(f), Is.Empty);
            Assert.That(f.NoReservation(), Is.True);
        });

        [Test]
        public Task SupplyFailure_FailsTheStartup_AndTheOwnerClosesTheSession() => F.WithAsync(async f =>
        {
            Overlay(f);
            UnitDemandHarness.ExpectRequestFailureLine();
            // u1 は cache にも取得元にも無い（供給の取得が失敗する）。
            Directory.Delete(Path.Combine(f.Origin, F.Identity("u1")), true);
            var assets = new AssetManagement();
            ContentDirectorySession? handed = null;

            var thrown = await CatchAsync(async () => await Install(f, Settings(f, "common,boot,group,u1"), assets, s => handed = s));
            await UnitDemandHarness.FlushMainAsync();

            Assert.That(thrown, Is.Not.InstanceOf<AssertionException>(), thrown.ToString());
            Assert.That(f.Log, Has.None.EqualTo("overlay register"), "上書きの層を足さない");
            Assert.That(handed!.IsClosed, Is.False, "後始末は onInstalled を受けた所有者が行う");
            // 所有者の今の起動の失敗の経路（initializer の close）。単位だけの Play に入らない。
            await assets.CloseContentDirectoryAsync();
            Assert.That(handed.IsClosed, Is.True);
            Assert.That(assets.IsInstalledContentDirectory(handed), Is.False);
            Assert.That(f.Log.Count(x => x.EndsWith(" register")), Is.EqualTo(f.Log.Count(x => x.EndsWith(" unregister"))));
            Assert.That(f.NoReservation(), Is.True);
        }, new[] { "boot", "group" });

        [Test]
        public Task OverlayLayerFailure_FailsTheStartup_AndTheOwnerClosesTheSession() => F.WithAsync(async f =>
        {
            Overlay(f, new BuildContentOverlayBase(F.Set, F.Revision, "Other-Target", f.IndexSha, "purpose", "s44overlay", F.UnityVersion));
            var assets = new AssetManagement();
            ContentDirectorySession? handed = null;

            var thrown = await CatchAsync(async () => await Install(f, Settings(f, "common,boot,group,u1"), assets, s => handed = s));

            Assert.That(CodeOf(thrown), Is.EqualTo(ContentDirectoryFailureCode.OverlayBaseMismatch));
            Assert.That(f.Log.Count(x => x == "overlay register"), Is.EqualTo(f.Log.Count(x => x == "overlay unregister")), "上書きの層は区間で巻き戻した");
            await assets.CloseContentDirectoryAsync();
            Assert.That(handed!.IsClosed, Is.True);
            Assert.That(f.Log.Count(x => x.EndsWith(" register")), Is.EqualTo(f.Log.Count(x => x.EndsWith(" unregister"))), "全ての層を解除した");
            Assert.That(f.NoReservation(), Is.True);
        });

        // ─── AC-R6 (d)(e): 待ちの間の Play 停止と、起動の失敗の close の解除の失敗 ───

        [Test]
        public Task PlayStopWhileWaitingForTheRest_UnregistersEverything_AndAddsNoOverlay() => F.WithAsync(async f =>
        {
            Overlay(f);
            var assets = new AssetManagement();
            ContentUnitSupply? supply = null;
            ContentUnitSupplyHold? hold = null;
            ContentDirectorySession? handed = null;

            var install = Install(f, Settings(f, "common,boot,group,u1"), assets, s => handed = s,
                (s, o, st, d, b) => { supply = Supply(s, o, st, d, b); hold = supply.InstallHoldForTest(); return supply; }).AsTask();
            await hold!.Reached;
            Assert.That(handed, Is.Not.Null, "onInstalled は最初の供給の待ちより前");

            assets.CompleteContentDirectoryPlayStop();
            var thrown = await CatchAsync(async () => await install);
            hold.Release();
            await supply!.WhenWorkerDoneAsync();

            Assert.That(thrown, Is.Not.InstanceOf<AssertionException>());
            Assert.That(handed!.IsClosed, Is.True);
            Assert.That(f.Log, Has.None.EqualTo("overlay register"));
            Assert.That(f.Log.Count(x => x.EndsWith(" register")), Is.EqualTo(f.Log.Count(x => x.EndsWith(" unregister"))), "native の一覧は 0 件");
            Assert.That(f.NoReservation(), Is.True, "gate の登録は返る");
            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.False);
        });

        [Test]
        public Task StartupFailureWhoseCloseFailsToUnregister_IsDeferred_AndTheNextRegistrationRetries() => F.WithAsync(async f =>
        {
            Overlay(f, new BuildContentOverlayBase(F.Set, F.Revision, "Other-Target", f.IndexSha, "purpose", "s44overlay", F.UnityVersion));
            var assets = new AssetManagement();
            ContentDirectorySession? handed = null;

            var thrown = await CatchAsync(async () => await Install(f, Settings(f, "common,boot,group,u1"), assets, s => handed = s));
            Assert.That(CodeOf(thrown), Is.EqualTo(ContentDirectoryFailureCode.OverlayBaseMismatch));
            Assert.That(handed!.IsClosed, Is.False, "onInstalled を受けた所有者が後始末する");

            // 所有者の今の起動の失敗の後始末: close（u1 の解除が失敗）→ Play 停止の解除（また失敗）→ 巻き戻しの保留。
            f.Natives["u1"].FailUnregisterCount = 2;
            try { await assets.CloseContentDirectoryAsync(); }
            catch (Exception) { /* close の解除の失敗 */ }
            assets.CompleteContentDirectoryPlayStop();
            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.True);

            var next = f.Register("common");
            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.False, "次の登録は再試行の後に通る");
            await next.CloseAsync();
        });
    }
}
