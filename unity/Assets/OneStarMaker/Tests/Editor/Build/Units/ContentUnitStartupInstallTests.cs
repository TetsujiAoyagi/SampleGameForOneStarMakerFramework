#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位の起動の登録（AC-B2〜B4）: key から読んだ設定で bootstrap の組を検証・登録し、install し、供給を付ける。native は fake
    /// （登録・解除を log に書く）、AssetManagement は実物、供給の作り方は記録の包み。
    /// </summary>
    public sealed class ContentUnitStartupInstallTests
    {
        private const string HttpOrigin = "http://192.168.0.2:8080/content/";

        // 入口が書く形の key を test が作り、製品の Decide（Foundation を参照しない assembly の口 DecideFromValues）で設定にする。
        private static ContentUnitStartupSettings Settings(UnitRegistrationFixture fixture, string? indexSha = null, string? contentSet = null,
            string? revision = null, long budget = 4096)
        {
            var values = new Dictionary<string, string>
            {
                ["content:runtimeMode"] = "directory",
                ["content:buildIdentity"] = revision ?? UnitRegistrationFixture.Revision,
                ["content:representation"] = "Full",
                ["content:unitCacheRoot"] = fixture.CacheRoot,
                ["content:unitContentSet"] = contentSet ?? UnitRegistrationFixture.Set,
                ["content:unitRevisionIndexSha256"] = indexSha ?? fixture.IndexSha,
                ["content:unitDiskBudgetBytes"] = budget.ToString(),
                ["content:unitOriginDirectory"] = fixture.Origin,
                ["content:unitOriginHttp"] = HttpOrigin,
            };
            var decision = ContentUnitStartup.DecideFromValues(values, true, false);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            return decision.Settings!;
        }

        private sealed class SupplyCalls
        {
            internal int Count;
            internal ContentDirectorySession? Session;
            internal IReadOnlyList<ContentAcquisitionOrigin>? Origins;
            internal ContentCacheStore? Store;
            internal string? Digest;
            internal long Budget;
            internal ContentUnitSupply? Created;
            internal Func<ContentDirectorySession, ContentUnitSupply, ContentUnitSupply>? Then;
            internal Exception? Throw;

            internal ContentUnitSupply Create(ContentDirectorySession session, IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store,
                string digest, long budget)
            {
                Count++;
                Session = session;
                Origins = origins; Store = store; Digest = digest; Budget = budget;
                if (Throw != null) throw Throw;
                Created = new ContentUnitSupply(session, origins, store, digest, budget, action => action());
                return Then == null ? Created : Then(session, Created);
            }
        }

        /// <summary>この test の session とは別の directory の port（process の登録を持たない）。</summary>
        private sealed class OtherPort : IContentDirectoryBackend
        {
            public string BuildIdentity => "other-revision";
            public string Target => UnitRegistrationFixture.Target;
            public string CachePrefix => "directory:s44b3-other:";
            public AssetKey GetObjectKey(string logicalKey, string representation) => throw new NotSupportedException();
            public UniTask<IBackendAsset> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IBackendScene> LoadSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options, CancellationToken ct) => throw new NotSupportedException();
            public UniTask<IBackendInstance> InstantiateAsync(string logicalKey, string representation, Transform? parent, bool worldSpace, CancellationToken ct) => throw new NotSupportedException();
            public UniTask UnloadSceneAsync(IBackendScene scene) => UniTask.CompletedTask;
            public void ReleaseSceneAfterUnityShutdown(IBackendScene scene) { }
            public void ReleaseSceneTokenAfterPlayStop(IBackendScene scene) { }
            public void Release(IBackendAsset asset) { }
            public void ConfigureCacheEviction(Action evictRevisionEntries) { }
            public UniTask StopAndDrainAsync() => UniTask.CompletedTask;
            public void EnsureAccepting() { }
            public UniTask CloseAsync() => UniTask.CompletedTask;
            public void CompletePlayStop() { }
            public void BeginSynchronousShutdown() { }
        }

        private static UniTask<ContentDirectorySession> Install(UnitRegistrationFixture fixture, ContentUnitStartupSettings settings, AssetManagement assets,
            SupplyCalls calls, string target = UnitRegistrationFixture.Target)
            => ContentUnitStartup.Install(settings, target, assets, name => fixture.Natives[name], calls.Create);

        private static string[] Registers(UnitRegistrationFixture fixture) => fixture.Log.Where(x => x.EndsWith(" register")).ToArray();

        // AssetManagement に directory が install されていない（content の load が DirectoryNotRegistered で拒まれる）。
        // 待たずに読む: directory が無ければ load はその場で失敗して返る。保留なら directory が残っている（false）。
        private static bool NoDirectory(AssetManagement assets)
        {
            var load = assets.LoadContentAssetAsync<Texture2D>("ProbeState", "Full", AssetOwner.Manual);
            if (load.Status != UniTaskStatus.Faulted) return false;
            try { load.GetAwaiter().GetResult(); }
            catch (ContentDirectoryException e) { return e.Code == ContentDirectoryFailureCode.DirectoryNotRegistered; }
            return false;
        }

        // async の test の中で UniTask を同期で待たない（main thread へ戻る継続が詰まる）。await して例外を受け取る。
        private static async UniTask<T> CatchAsync<T>(Func<UniTask> run) where T : Exception
        {
            try { await run(); }
            catch (T e) { return e; }
            Assert.Fail("Expected " + typeof(T).Name + " but nothing was thrown.");
            throw new InvalidOperationException("unreachable");
        }

        private static void CopyIndex(UnitRegistrationFixture fixture, string set, string revision)
        {
            var from = Path.Combine(fixture.CacheRoot, "indexes", UnitRegistrationFixture.Set, UnitRegistrationFixture.Revision + ".json");
            var to = Path.Combine(fixture.CacheRoot, "indexes", set, revision + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(from, to, true);
        }

        // ─── AC-B2: native の登録の前に止まる拒否 ───

        [TestCase("copy digest differs")]
        [TestCase("index content set differs")]
        [TestCase("index revision differs from buildIdentity")]
        [TestCase("index target differs")]
        [TestCase("bootstrap unit missing")]
        public Task RejectionBeforeRegistration_HasNoSideEffect(string shape) => UnitRegistrationFixture.WithAsync(async fixture =>
        {
            var settings = Settings(fixture);
            var target = UnitRegistrationFixture.Target;
            switch (shape)
            {
                case "copy digest differs": settings = Settings(fixture, indexSha: new string('e', 64)); break;
                case "index content set differs":
                    CopyIndex(fixture, "otherset", UnitRegistrationFixture.Revision);
                    settings = Settings(fixture, contentSet: "otherset");
                    break;
                case "index revision differs from buildIdentity":
                    const string other = "20261205T000000000Z-ffffffffffffffffffffffffffffffff";
                    CopyIndex(fixture, UnitRegistrationFixture.Set, other);
                    settings = Settings(fixture, revision: other);
                    break;
                case "index target differs": target = "Android-Player"; break;
                default: Directory.Delete(fixture.UnitRoot("boot"), true); break;
            }
            var assets = new AssetManagement();
            var calls = new SupplyCalls();
            var thrown = await CatchAsync<ContentDirectoryException>(async () => await Install(fixture, settings, assets, calls, target));
            Assert.That(thrown!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration), shape);
            Assert.That(Registers(fixture), Is.Empty, shape + ": native の register 0");
            Assert.That(NoDirectory(assets), Is.True, shape + ": InstallContentDirectory 0");
            Assert.That(calls.Count, Is.Zero, shape + ": 供給の作成 0");
            Assert.That(fixture.NoReservation(), Is.True, shape + ": gate の予約が残らない");
        }, new[] { "boot" });

        // ─── AC-B3: 有効な組 ───

        [TestCase(false)]
        [TestCase(true)]
        public Task ValidSet_RegistersOnlyTheBootstrapSetAndAttachesTheSupply(bool wholeCache) => UnitRegistrationFixture.WithAsync(async fixture =>
        {
            var settings = Settings(fixture, budget: 8192);
            var assets = new AssetManagement();
            var calls = new SupplyCalls();
            var session = await Install(fixture, settings, assets, calls);
            try
            {
                Assert.That(Registers(fixture), Is.EqualTo(new[] { "common register", "boot register" }));
                Assert.That(session.VerifiedUnits!.UnitNames, Is.EqualTo(new[] { "common", "boot" }));
                Assert.That(assets.IsInstalledContentDirectory(session), Is.True);
                Assert.That(calls.Count, Is.EqualTo(1));
                Assert.That(session.Supply, Is.SameAs(calls.Created));
                Assert.That(session.Supply!.Records, Is.Empty, "供給の組の記録 0");
                Assert.That(calls.Digest, Is.EqualTo(fixture.IndexSha));
                Assert.That(calls.Budget, Is.EqualTo(8192L));
                Assert.That(Path.GetFullPath(calls.Store!.RootPath).TrimEnd('\\'), Is.EqualTo(Path.GetFullPath(fixture.CacheRoot).TrimEnd('\\')));
                await AssertOriginsAsync(fixture, calls.Origins!);

                Assert.That(RegisteredDirectoryRoute.TryCreate(session, assets, out var route, out var reason), Is.True, reason);
                Assert.That(route!.UnitsProvider, Is.Not.Null);
                string wired = "";
                Assert.DoesNotThrow(() => wired = ContentResolutionWiring.FormatWired(route));
                Assert.That(wired, Does.Contain("provider=registered-content-units"));
                Assert.That(wired, Does.Contain("revision=" + UnitRegistrationFixture.Revision));
                Assert.That(wired, Does.Contain("manifestSha256=" + fixture.IndexSha));
                Assert.That(ContentUnitStartup.FormatRegistered(session), Does.EndWith("from=units bootstrap=common,boot"));
            }
            finally { await assets.CloseContentDirectoryAsync(); }
            Assert.That(session.IsClosed, Is.True);
            Assert.That(fixture.NoReservation(), Is.True, "正常の close の後に予約が残らない");
        }, wholeCache ? null : new[] { "boot" });

        // 取得元の列: 手元 → HTTP、どちらも AcceptDeclared、id は起動の固定の名前、root と URI は key の値。
        private static async Task AssertOriginsAsync(UnitRegistrationFixture fixture, IReadOnlyList<ContentAcquisitionOrigin> origins)
        {
            Assert.That(origins.Count, Is.EqualTo(2));
            Assert.That(origins.Select(x => x.Trust), Is.All.EqualTo(ContentOriginTrust.AcceptDeclared));
            Assert.That(origins.Select(x => x.Origin.Id), Is.EqualTo(new[] { "content-units-directory", "content-units-http" }));
            var unit = UnitRegistrationFixture.Identity("u2");
            var found = await origins[0].Origin.FindAsync(new ContentOriginQuery(UnitRegistrationFixture.Set, UnitRegistrationFixture.Target, unit), CancellationToken.None);
            Assert.That(found.Kind, Is.EqualTo(ContentOriginAnswerKind.Found), "手元の取得元の root が key の directory: " + found.Reason);
            using (var source = origins[0].Origin.OpenArtifacts(found.Entry!))
            using (var stream = await source.OpenReadAsync("transport.json", CancellationToken.None))
                Assert.That(stream.CanRead, Is.True);
            using var http = (HttpContentArtifactSource)origins[1].Origin.OpenArtifacts(new ContentOriginEntry(UnitRegistrationFixture.Set,
                UnitRegistrationFixture.Target, unit, null, unit));
            Assert.That(http.BaseUri.AbsoluteUri, Is.EqualTo(HttpOrigin + unit + "/"));
        }

        // ─── AC-B4: 登録の後の失敗 ───

        [Test]
        public Task InstallFailure_ClosesTheSessionAndLeavesNoReservation() => UnitRegistrationFixture.WithAsync(async fixture =>
        {
            var assets = new AssetManagement();
            // process の登録（ContentDirectorySession.Register）を使わない別の port。AssetManagement の install だけが失敗する。
            var other = new OtherPort();
            assets.InstallContentDirectory(other);
            try
            {
                var calls = new SupplyCalls();
                var thrown = await CatchAsync<Exception>(async () => await Install(fixture, Settings(fixture), assets, calls));
                Assert.That(thrown.Message, Does.Contain("already installed"), "install の失敗をそのまま投げる");
                Assert.That(Registers(fixture), Does.Contain("common register").And.Contain("boot register"));
                Assert.That(calls.Count, Is.Zero);
                Assert.That(assets.IsInstalledContentDirectory(other), Is.True, "先に install した port は残る");
                Assert.That(fixture.NoReservation(), Is.True, "session を閉じて予約を残さない");
            }
            finally { await assets.CloseContentDirectoryAsync(); }
        }, new[] { "boot" });

        [TestCase("create throws")]
        [TestCase("attach fails")]
        public Task FailureAfterInstall_ClosesTheAssetManagementDirectory(string shape) => UnitRegistrationFixture.WithAsync(async fixture =>
        {
            var assets = new AssetManagement();
            var calls = new SupplyCalls();
            if (shape == "create throws") calls.Throw = new InvalidOperationException("fixture supply failure");
            // 2 回目の attach になる supply を返す（作る時に自分で付ける）。
            else calls.Then = (session, supply) => { session.AttachUnitSupply(supply); return supply; };
            var thrown = await CatchAsync<Exception>(async () => await Install(fixture, Settings(fixture), assets, calls));
            Assert.That(thrown, Is.Not.Null, shape);
            var session = calls.Session!;
            Assert.That(assets.IsInstalledContentDirectory(session), Is.False, shape + ": AssetManagement が閉じた session を握らない");
            Assert.That(NoDirectory(assets), Is.True, shape + ": content の load が DirectoryNotRegistered");
            Assert.That(session.IsClosed, Is.True, shape);
            Assert.That(fixture.Log.Count(x => x.EndsWith(" unregister")), Is.EqualTo(2), shape + ": 登録した 2 単位を解除した");
            Assert.That(fixture.NoReservation(), Is.True, shape + ": gate の予約が残らない");
        }, new[] { "boot" });

        // ─── 後始末の close も失敗した時に元の失敗を保つ ───
        // close の失敗は native の unregister の失敗で作る（登録は再試行のために残り、次の登録の前の巻き戻しの再試行が解除し直す）。

        [Test]
        public Task InstallFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose() => UnitRegistrationFixture.WithAsync(async fixture =>
        {
            var assets = new AssetManagement();
            var other = new OtherPort();
            assets.InstallContentDirectory(other);
            ContentDirectorySession? next = null;
            try
            {
                foreach (var native in fixture.Natives.Values) native.FailUnregisterCount = 1;
                LogAssert.Expect(LogType.Error, new Regex("cleanup after unit install failure failed"));
                var calls = new SupplyCalls();
                var thrown = await CatchAsync<Exception>(async () => await Install(fixture, Settings(fixture), assets, calls));
                // 投げた時点で close が試みられている。この fixture では close が最初の await の前に同期に完了するので、close を
                // 待たずに投げる形とは区別できない（待つ事は code の構造で確かめる）。
                Assert.That(fixture.Log.Count(x => x.EndsWith(" unregister-failed")), Is.GreaterThanOrEqualTo(1), "close の解除が試みられた");
                // install の段の元の例外そのもの: AssetManagement が作る instance を test は受け取れないので、型・message・投げた場所で見る
                // （close の失敗は ContentDirectoryException で、置き換えや包み直しはどれかが変わる）。
                Assert.That(thrown.GetType(), Is.EqualTo(typeof(InvalidOperationException)), "close の失敗で置き換えない・包み直さない");
                Assert.That(thrown.Message, Is.EqualTo("A content directory session is already installed."));
                Assert.That(thrown.InnerException, Is.Null);
                Assert.That(thrown.StackTrace, Does.Contain("InstallContentDirectory"), "install の段で投げた例外");
                Assert.That(calls.Count, Is.Zero);

                // この session は誰にも渡っていないので、解除できなかった登録は次の登録の前の再試行へ預けられ、予約は gate に残る。
                Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.True, "解除できなかった登録の持ち主を巻き戻しの再試行へ引き渡す");
                Assert.That(fixture.NoReservation(), Is.False, "解除が通るまで予約を返さない（native の登録が残ったまま削除を許さない）");

                // 本来の復旧の経路: 解除が通るようになった後の次の登録は、保留の再試行で残りを解除してから通る。
                foreach (var native in fixture.Natives.Values) native.FailUnregisterCount = 0;
                next = fixture.Register("common");
                Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.False, "次の登録の前の再試行で解除が通った");
                Assert.That(fixture.Log, Does.Contain("common unregister").And.Contain("boot unregister"), "失敗した install が登録した 2 単位が解除された");
                await next.CloseAsync();
                Assert.That(fixture.NoReservation(), Is.True, "再試行と次の close の後に予約が残らない");
            }
            finally
            {
                if (next != null && !next.IsClosed) await next.CloseAsync();
                await assets.CloseContentDirectoryAsync();
            }
        }, new[] { "boot" });

        [Test]
        public Task SupplyFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose() => UnitRegistrationFixture.WithAsync(async fixture =>
        {
            var assets = new AssetManagement();
            var calls = new SupplyCalls { Throw = new InvalidOperationException("fixture supply failure") };
            ContentDirectorySession? next = null;
            foreach (var native in fixture.Natives.Values) native.FailUnregisterCount = 1;
            LogAssert.Expect(LogType.Error, new Regex("cleanup after unit supply failure failed"));
            try
            {
                var thrown = await CatchAsync<Exception>(async () => await Install(fixture, Settings(fixture), assets, calls));
                Assert.That(fixture.Log.Count(x => x.EndsWith(" unregister-failed")), Is.GreaterThanOrEqualTo(1), "close の解除が試みられた");
                Assert.That(thrown, Is.SameAs(calls.Throw), "供給の段の元の例外そのもの（close の失敗で置き換えない）");

                // onInstalled の前なので呼び手はこの session を持たず、呼び手の後始末は AssetManagement の directory を閉じない。
                // 解除できなかった登録は次の登録の前の再試行へ預けられ、AssetManagement からも外れ、予約は gate に残る。
                Assert.That(assets.IsInstalledContentDirectory(calls.Session!), Is.False, "持ち主を引き渡した session を AssetManagement が握り続けない");
                Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.True, "解除できなかった登録の持ち主を巻き戻しの再試行へ引き渡す");
                Assert.That(fixture.NoReservation(), Is.False, "解除が通るまで予約を返さない（native の登録が残ったまま削除を許さない）");

                // 本来の復旧の経路: 解除が通るようになった後の次の登録は、保留の再試行で残りを解除してから通る（手で close して補わない）。
                foreach (var native in fixture.Natives.Values) native.FailUnregisterCount = 0;
                next = fixture.Register("common");
                Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.False, "次の登録の前の再試行で解除が通った");
                Assert.That(fixture.Log, Does.Contain("common unregister").And.Contain("boot unregister"), "失敗した供給の段の 2 単位が解除された");
                await next.CloseAsync();
                Assert.That(fixture.NoReservation(), Is.True, "再試行と次の close の後に予約が残らない");
            }
            finally
            {
                // assert が途中で落ちた時だけ後続の test へ残さないための片付け（通った時は何もしない）。
                foreach (var native in fixture.Natives.Values) native.FailUnregisterCount = 0;
                if (next != null && !next.IsClosed) await next.CloseAsync();
                if (calls.Session != null && assets.IsInstalledContentDirectory(calls.Session)) await assets.CloseContentDirectoryAsync();
            }
        }, new[] { "boot" });
    }
}
