#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using H = OneStarMaker.Tests.Editor.Build.Units.UnitDemandHarness;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// Editor の Play の複製の単位を揃える段（<see cref="ContentUnitStartup.EnsureSnapshotUnitsAsync"/>）: 複製の Scene の identity から索引の単位を引き、
    /// 登録済みでない物を索引の順に重複なく供給で登録する。木は common → boot → {group → u1, u2}（索引の順は深さ → 名前で common, boot, group, u2, u1）。
    /// u1 に別の Scene（SceneU1b）、u2 に Low の表現だけを持つ Scene（SceneU2Low）を足す。native は fake、供給と取得元は製品の物。
    /// </summary>
    public sealed class ContentUnitStartupSnapshotUnitsTests
    {
        private static readonly string[] Bootstrap = { "common", "boot" };

        private static readonly F.ExtraRoot[] Extra =
        {
            new("u1", "SceneU1b", BuildContentKind.Scene, "Full", "a1" + new string('0', 27) + "c01"),
            new("u2", "SceneU2Low", BuildContentKind.Scene, "Low", "a1" + new string('0', 27) + "c02"),
        };

        // UnitDemandHarness.WithAsync は root の追加を受けないので、同じ後始末で fixture に Extra を足して組む。
        private static Task WithAsync(Func<H, Task> body, IReadOnlyList<string>? acquire = null) => F.WithAsync(async fixture =>
        {
            var h = H.For(fixture);
            try { await body(h); }
            finally
            {
                h.Origin.ReleaseAll();
                h.Boot.Release();
                try { await h.CloseAsync(); }
                catch (Exception) { /* 失敗の経路の test も後続へ登録を残さない。 */ }
                if (h.Session != null && !h.Session.IsClosed) h.Session.CompletePlayStop();
                h.DestroyTextures();
            }
        }, acquire, Extra);

        private static string[] RegistersAfter(H h, int mark) => h.Log.Skip(mark).Where(x => x.EndsWith(" register", StringComparison.Ordinal)).ToArray();

        // NUnit の非同期の例外の assert は task を同期で待つので、main thread へ戻る継続を待つ task では死鎖する。await で受ける。
        private static async Task<T> CatchAsync<T>(Func<UniTask> run) where T : Exception
        {
            try { await run(); }
            catch (T expected) { return expected; }
            catch (Exception other) { Assert.Fail("Expected " + typeof(T).Name + " but got " + other); }
            Assert.Fail("Expected " + typeof(T).Name + " but the call succeeded.");
            return null!;
        }

        // ─── AC-U1 (a)(b): 索引の単位を、索引の順に重複なく揃える ───
        // (b) の並びは u1 の Scene を先に置き、索引の順（u2 → u1）と違える（並びの順に揃える実装を殺す）。boot の Scene は登録済みで足さない。

        [TestCase("SceneU1", "group register,u1 register", "u1", "group,u1")]
        [TestCase("SceneU1,SceneU1b,SceneU2,Boot", "u2 register,group register,u1 register", "u2,u1", "u2|group,u1")]
        public Task EnsuresTheUnitsOfTheCopiedScenesInIndexOrder(string identities, string registers, string ensured, string batches) => WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var mark = h.Log.Count;

            var result = await ContentUnitStartup.EnsureSnapshotUnitsAsync(h.Session, identities.Split(','), "Full", CancellationToken.None);

            Assert.That(RegistersAfter(h, mark), Is.EqualTo(registers.Split(',')), "native の登録の列（祖先は供給が先に足す）");
            Assert.That(result, Is.EqualTo(ensured.Split(',')), "揃えた単位を索引の順に重複なく返す（登録済みの単位と祖先を含めない）");
            Assert.That(h.Supply.Records.Select(x => string.Join(",", x.Units)), Is.EqualTo(batches.Split('|')), "供給の組は単位ごとに 1 つ");
            Assert.That(h.Supply.Records.SelectMany(x => x.Units).GroupBy(x => x).Where(x => x.Count() > 1), Is.Empty, "同じ単位を 2 回取らない");
            if (!identities.Contains("SceneU2")) Assert.That(h.Session.HasUnit("u2"), Is.False, "要求しない単位は揃えない");
            Assert.That(ContentUnitStartup.FormatSnapshotUnits(h.Session, identities.Split(','), "Full", result),
                Is.EqualTo("[AppInit] Editor play snapshot units: ensured=" + ensured + " skipped=0"));
        });

        // ─── AC-U1 (c): 索引に無い identity は飛ばす ───

        [Test]
        public Task SkipsIdentitiesTheIndexDoesNotHave() => WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var mark = h.Log.Count;
            var identities = new[] { "SceneNotInTheBase" };

            var result = await ContentUnitStartup.EnsureSnapshotUnitsAsync(h.Session, identities, "Full", CancellationToken.None);

            Assert.That(result, Is.Empty);
            Assert.That(h.Log.Skip(mark), Is.Empty, "登録の列は変わらない");
            Assert.That(h.Supply.Records, Is.Empty, "供給の組を作らない");
            Assert.That(ContentUnitStartup.FormatSnapshotUnits(h.Session, identities, "Full", result),
                Is.EqualTo("[AppInit] Editor play snapshot units: ensured=- skipped=1"));
        });

        // ─── AC-U1 (d): 供給の失敗を握らない ───

        [Test]
        public Task SupplyFailure_Throws() => WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            // u1 は cache に無く、取得元の公開物も無い（取得の失敗）。
            var published = Path.Combine(h.Fixture.Origin, F.Identity("u1"));
            Directory.Move(published, published + ".aside");

            var error = await CatchAsync<ContentUnitSupplyException>(async () =>
                await ContentUnitStartup.EnsureSnapshotUnitsAsync(h.Session, new[] { "SceneU1" }, "Full", CancellationToken.None));
            await H.FlushMainAsync();

            Assert.That(error.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), "供給の今の失敗の型のまま");
            Assert.That(h.Session.HasUnit("u1"), Is.False, "u1 は登録されない");
            Assert.That(h.Log, Has.None.EqualTo("u1 register"));
        }, new[] { "boot" });

        // ─── AC-U1 (e): 単位の session でなければ何もしない ───

        [Test]
        public Task DoesNothingWithoutAUnitSession() => F.WithAsync(async fixture =>
        {
            var path = Path.Combine(fixture.Root, "plain");
            Directory.CreateDirectory(path);
            var native = new OverlayRegistrationFixture.LayerNative("plain", fixture.Log)
            {
                Root = fixture.NewRoot("build", new[] { F.Entry("SceneU1", BuildContentKind.Scene, "a1000000000000000000000000000004") }),
            };
            var session = ContentDirectorySession.Register(path, "build", F.Target, native);
            try
            {
                Assert.That(session.VerifiedUnits, Is.Null, "目的 build と同じ単位でない session");
                var mark = fixture.Log.Count;

                var result = await ContentUnitStartup.EnsureSnapshotUnitsAsync(session, new[] { "SceneU1" }, "Full", CancellationToken.None);

                Assert.That(result, Is.Empty);
                Assert.That(fixture.Log.Skip(mark), Is.Empty);
            }
            finally { await session.CloseAsync(); }
        });

        // ─── AC-U1 (f): 起動の設定の表現で引く（その表現の entry だけを持つ Scene） ───

        [Test]
        public Task UsesTheConfiguredRepresentation() => WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var mark = h.Log.Count;
            Assert.That(h.Session.VerifiedUnits!.Index.FindUnitOf(BuildContentKind.Scene, "SceneU2Low", "Full"), Is.Null,
                "前提: Full では索引に無い（Full だけで引く実装はここで飛ばす）");

            var result = await ContentUnitStartup.EnsureSnapshotUnitsAsync(h.Session, new[] { "SceneU2Low" }, "Low", CancellationToken.None);

            Assert.That(RegistersAfter(h, mark), Is.EqualTo(new[] { "u2 register" }));
            Assert.That(result, Is.EqualTo(new[] { "u2" }));
        });

        // ─── AC-U1 (g): 単位の session で供給が無い ───

        [Test]
        public Task UnitSessionWithoutSupply_Throws() => WithAsync(async h =>
        {
            h.Start(Bootstrap, attachSupply: false);
            var mark = h.Log.Count;

            await CatchAsync<InvalidOperationException>(async () =>
                await ContentUnitStartup.EnsureSnapshotUnitsAsync(h.Session, new[] { "SceneU1" }, "Full", CancellationToken.None));

            Assert.That(h.Log.Skip(mark), Is.Empty);
        });
    }
}
