#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using H = OneStarMaker.Tests.Editor.Build.Units.UnitDemandHarness;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 起動の後の先読み: 未登録の単位を要求の前に cache へ取る（登録はしない）。要求の優先、失敗と停止、予算の対照、記録の段の所要と終わりの log。
    /// fixture は bootstrap の組だけを cache に取った形で作り、先読みの前に残りの単位が installed でないことを前提として確かめる。
    /// 期待は fixture の固定値（索引の file の単位の並び、payload の大きさ、cache の file の大きさ）と本文の規則から書く。
    /// </summary>
    public sealed class ContentUnitPrefetchTests
    {
        private const int TimeoutMs = 60000;
        private static readonly string[] Bootstrap = { "common", "boot" };
        private static readonly string[] BootOnly = { "boot" };

        // ─── AC-P1: 起動の後に、未登録の各単位を索引の順に 1 つずつ取り、登録も追加の待ちもしない ───

        [Test, Timeout(TimeoutMs)]
        public Task Prefetch_AcquiresEachUnregisteredUnitInIndexOrder_WithoutRegisteringOrWaitingForLoads() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var expected = PrefetchOrder(h);
            Assert.That(expected, Is.EqualTo(new[] { "group", "u2", "u1" }), "索引の順（親 → 子、同じ深さは名前の順）");
            Assert.That(expected, Is.Not.EqualTo(expected.OrderBy(x => x, StringComparer.Ordinal)), "索引の順は名前の順と違う（名前の順で選ぶ誤りを殺す）");
            AssertNotInstalled(h, expected);
            var mark = h.Log.Count;
            // boot の native の load を発行中のまま止める。先読みが追加の待ちに入れば、この load が終わるまで仕事が終わらない。
            h.Boot.Hold();
            var pending = h.Session.LoadSceneAsync("Boot", "Full", default, CancellationToken.None).AsTask();

            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();

            var records = h.Supply.Records;
            Assert.That(records.Select(x => string.Join(",", x.Units)), Is.EqualTo(expected), "(a) 1 単位ずつ、索引の順、他の記録なし");
            Assert.That(records.Select(x => x.Kind), Is.All.EqualTo(ContentUnitSupplyBatchKind.Prefetch), "(a)");
            Assert.That(records.Select(x => x.State), Is.All.EqualTo(ContentUnitSupplyBatchState.Succeeded), "(a)(g) load を止めたままで全て終わる");
            foreach (var record in records)
            {
                Assert.That(record.DeliveredBytes, Is.EqualTo(F.PayloadBytes(record.Units[0])).And.GreaterThan(0L), "(b) " + record.Units[0]);
                Assert.That(record.AlreadyInstalled, Is.Zero, "(b)");
                Assert.That(record.SectionEntries + record.RegisterCalls, Is.Zero, "(c)");
            }
            Assert.That(h.Log.Skip(mark).Where(x => x.EndsWith(" register", StringComparison.Ordinal)), Is.Empty, "(c) native の登録なし");
            AssertInstalled(h, expected, "(d)");
            Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(Bootstrap), "(e) 登録した単位は増えない");
            Assert.That(h.Session.AppendWaitEntries, Is.Zero, "(f) 追加の待ちに入らない");
            foreach (var unit in expected) Assert.That(h.CanDelete(unit), Is.True, "(h) lease を返した: " + unit);
            var opened = h.Origin.OpenedSnapshot();
            foreach (var unit in expected)
                Assert.That(opened.Count(x => x == F.Identity(unit) + "/content/payload.bin"), Is.EqualTo(1), "(i) " + unit);

            h.Boot.Release();
            await h.Session.UnloadSceneAsync(await pending);
        }, BootOnly);

        // ─── AC-P2: 先読みの済んだ単位の要求は新しく取らず、答えは全ての単位を登録した時と同じ ───

        [Test, Timeout(TimeoutMs)]
        public Task AfterPrefetch_RequestsDeliverNoBytes_AndAnswerLikeTheFullRegistration() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            AssertNotInstalled(h, PrefetchOrder(h));
            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();
            var prefetched = h.Supply.Records.Count;

            await h.Loader.LoadSceneAsync(H.Scene("SceneU1"));
            var texU1 = await h.Loader.LoadAssetAsync<Texture2D>(H.Asset("TexU1"), AssetOwner.Manual);
            h.Assets.Release(texU1.Handle);
            await h.Loader.LoadSceneAsync(H.Scene("SceneU2"));
            var texU2 = await h.Loader.LoadAssetAsync<Texture2D>(H.Asset("TexU2"), AssetOwner.Manual);
            h.Assets.Release(texU2.Handle);

            var requests = h.Supply.Records.Skip(prefetched).ToArray();
            Assert.That(requests.Select(x => x.Kind), Is.All.EqualTo(ContentUnitSupplyBatchKind.Request));
            Assert.That(requests.Select(x => string.Join(",", x.Units)), Is.EqualTo(new[] { "group,u1", "u2" }));
            foreach (var record in requests)
            {
                Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded));
                Assert.That(record.DeliveredBytes, Is.Zero, "(a) " + string.Join(",", record.Units));
                Assert.That(record.AlreadyInstalled, Is.EqualTo(record.Units.Count), "(a)");
            }
            var added = Answers(h.Session);
            await h.CloseAsync();

            // (b) 同じ cache で全ての単位を最初から登録した session の答え（既存の答えの同値の test と同じ期待）。
            var full = h.Fixture.Register("common", "boot", "group", "u1", "u2");
            try { Assert.That(added, Is.EqualTo(Answers(full)), "(b)"); }
            finally { await full.CloseAsync(); }
        }, BootOnly);

        [Test, Timeout(TimeoutMs)]
        public Task WithoutPrefetch_TheSameRequestDeliversTheBytesOfTheMissingUnits() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            AssertNotInstalled(h, PrefetchOrder(h));

            await h.Loader.LoadSceneAsync(H.Scene("SceneU1"));

            var record = h.Supply.Records.Single();
            Assert.That(record.Kind, Is.EqualTo(ContentUnitSupplyBatchKind.Request));
            Assert.That(record.Units, Is.EqualTo(new[] { "group", "u1" }));
            Assert.That(record.DeliveredBytes, Is.EqualTo(F.PayloadBytes("group") + F.PayloadBytes("u1")), "(c) 対照");
            Assert.That(record.AlreadyInstalled, Is.Zero);
        }, BootOnly);

        // ─── AC-P3: 要求は始まっていない先読みより先に走り、要求が登録した単位は先読みしない ───

        [Test, Timeout(TimeoutMs)]
        public Task ARequestDuringTheFirstPrefetch_RunsNext_AndTheRemainingPrefetchSkipsTheRegisteredUnits() => H.WithAsync(async h =>
        {
            using var logs = new SupplyLogCapture();
            h.Start(Bootstrap);
            AssertNotInstalled(h, PrefetchOrder(h));
            var groupGate = h.Origin.Gate(ContentOf("group"));
            var u2Gate = h.Origin.Gate(ContentOf("u2"));
            ContentUnitStartup.StartPrefetch(h.Session);
            await groupGate.Blocked;

            // SceneU1 の単位 u1 を要求する（loader の準備が呼ぶ口。列に入るのは呼び出しの中で同期）。
            var request = h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask();
            groupGate.Release();
            await request;

            Assert.That(u2Gate.ReleaseTask.IsCompleted, Is.False, "(e) u2 の先読みの open を止めたまま要求が終わった");
            Assert.That(h.Session.HasUnit("u1"), Is.True, "(b)");
            var atRequest = h.Supply.Records;
            Assert.That(atRequest[1].Number, Is.EqualTo(2), "(a)");
            Assert.That(atRequest[1].Kind, Is.EqualTo(ContentUnitSupplyBatchKind.Request), "(a) 次に始まったのは要求の組");
            Assert.That(atRequest[1].Units, Is.EqualTo(new[] { "group", "u1" }), "(a) group は先読みが取り終えて未登録なので組に入る");
            Assert.That(atRequest.Where(x => x.Units.Contains("u2")).Select(x => x.State),
                Has.None.EqualTo(ContentUnitSupplyBatchState.Succeeded), "(e) 要求の完了は u2 の先読みの終わりより前");

            await u2Gate.Blocked;
            u2Gate.Release();
            await h.Supply.WhenWorkerDoneAsync();
            await logs.WaitForAsync(3);

            var records = h.Supply.Records;
            Assert.That(records.Select(x => x.Kind + ":" + string.Join(",", x.Units) + ":" + x.State), Is.EqualTo(new[]
            {
                "Prefetch:group:Succeeded", "Request:group,u1:Succeeded", "Prefetch:u2:Succeeded",
            }), "(c) 要求が登録した単位の先読みは無く、残りの u2 が走る");
            Assert.That(records.Count(x => x.State == ContentUnitSupplyBatchState.Failed), Is.Zero, "(d)");
            Assert.That(logs.Lines.Count(x => x.Type == LogType.Warning), Is.Zero, "(d) Warning の log なし");
        }, BootOnly);

        // ─── AC-P4: 走っている先読みの単位を要求すると、その仕事の終わりを待ち、次の組で取らずに足す ───

        [Test, Timeout(TimeoutMs)]
        public Task ARequestForTheRunningPrefetchUnit_WaitsForIt_AndAddsItInTheNextBatchWithoutBytes() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            AssertNotInstalled(h, PrefetchOrder(h));
            var gate = h.Origin.Gate(ContentOf("u2"));
            ContentUnitStartup.StartPrefetch(h.Session);
            await gate.Blocked;

            var request = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            Assert.That(request.IsCompleted, Is.False, "包みを放すまで終わらない");
            gate.Release();
            await request;

            Assert.That(h.Session.HasUnit("u2"), Is.True, "合流して登録なしに終わらない");
            var records = h.Supply.Records;
            var prefetch = records.Single(x => x.Kind == ContentUnitSupplyBatchKind.Prefetch && x.Units.SequenceEqual(new[] { "u2" }));
            Assert.That(prefetch.State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded));
            Assert.That(prefetch.SectionEntries, Is.Zero);
            var added = records.Single(x => x.Kind == ContentUnitSupplyBatchKind.Request);
            Assert.That(added.Number, Is.GreaterThan(prefetch.Number), "要求の組は先読みの仕事の後");
            Assert.That(added.Units, Is.EqualTo(new[] { "u2" }));
            Assert.That(added.DeliveredBytes, Is.Zero);
            Assert.That(added.AlreadyInstalled, Is.EqualTo(1));
            Assert.That(added.State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded));
            Assert.That(h.Count("u2 register"), Is.EqualTo(1));
        }, BootOnly);

        // ─── S4-3c-2 の AC9: 先読みは壊れた単位を直さず（installed を変えない）、続く要求の取得が直す ───

        [Test, Timeout(TimeoutMs)]
        public Task Prefetch_DoesNotRepairAndTheRequestDoes() => H.WithAsync(async h =>
        {
            var content = Path.Combine(h.Fixture.UnitRoot("group"), "content");
            var file = Directory.GetFiles(content, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal).First();
            var bytes = File.ReadAllBytes(file);
            bytes[0] ^= 0x5a;
            File.WriteAllBytes(file, bytes);
            var installed = Path.Combine(h.Fixture.CacheRoot, "installed", F.Set);
            string[] Names() => Directory.GetDirectories(installed).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray()!;
            var before = Names();
            h.Start(Bootstrap);

            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();

            var prefetch = h.Supply.Records.Single(x => x.Kind == ContentUnitSupplyBatchKind.Prefetch && x.Units.SequenceEqual(new[] { "group" }));
            Assert.That(prefetch.State, Is.EqualTo(ContentUnitSupplyBatchState.Failed), "先読みは壊れた対象に当たれば諦める");
            Assert.That(prefetch.Repaired, Is.Zero);
            Assert.That(Names(), Is.EqualTo(before), "先読みは installed を 1 つも消さない");
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(bytes), "壊れた単位も隔離しない");

            await h.Supply.EnsureRegisteredAsync("group", CancellationToken.None);

            var request = h.Supply.Records.Single(x => x.Kind == ContentUnitSupplyBatchKind.Request);
            Assert.That(request.State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded), request.Failure);
            Assert.That(request.Repaired, Is.EqualTo(1));
            Assert.That(request.DeliveredBytes, Is.EqualTo(F.PayloadBytes("group")));
            Assert.That(request.FormatLog(), Does.Contain(" repaired=1 "));
            Assert.That(h.Session.HasUnit("group"), Is.True);
        }, new[] { "common", "boot", "group" });

        // ─── AC-F1: 先読みの失敗は要求と session を失敗させず、以後の先読みを始めない ───

        [TestCase("acquire")]
        [TestCase("verify")]
        [Timeout(TimeoutMs)]
        public Task PrefetchFailure_StopsFurtherPrefetch_ButNotTheSupplyOrTheRequests(string failure) => H.WithAsync(async h =>
        {
            using var logs = new SupplyLogCapture();
            h.Start(Bootstrap);
            AssertNotInstalled(h, PrefetchOrder(h));
            var content = Path.Combine(h.Fixture.Origin, F.Identity("group"), "content");
            var aside = content + ".aside";
            var receipt = Path.Combine(h.Fixture.UnitRoot("group"), "receipt.json");
            string? original = null;
            if (failure == "acquire") Directory.Move(content, aside);
            else
                h.Supply.AfterAcquiredForTest = units =>
                {
                    if (units[0] != "group" || original != null) return;
                    original = File.ReadAllText(receipt);
                    var value = JsonUtility.FromJson<ContentInstallReceipt>(original);
                    value.manifestSha256 = new string('0', 64);
                    File.WriteAllText(receipt, JsonUtility.ToJson(value));
                };

            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();
            await logs.WaitForAsync(1);

            var record = h.Supply.Records.Single();
            Assert.That(record.Units, Is.EqualTo(new[] { "group" }));
            Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Failed), "(a)");
            Assert.That(h.Supply.Records.Count, Is.EqualTo(1), "(b) 以後の先読みの記録なし");
            Assert.That(h.Supply.IsStopped, Is.False, "(c) 供給は止まらない");
            Assert.That(logs.Lines.Count(x => x.Type == LogType.Warning), Is.EqualTo(1), "(e)");
            Assert.That(logs.Lines.Single().Line, Does.Contain(" kind=Prefetch ").And.Contain(" state=Failed "), "(e)");
            if (failure == "acquire")
            {
                Assert.That(record.AcquireMs, Is.Not.Null, "取得で終わった仕事は取得の段を持つ");
                Assert.That(record.VerifyMs, Is.Null);
                Assert.That(record.AcquireMs, Is.EqualTo(record.TotalMs));
            }

            if (failure == "acquire") Directory.Move(aside, content);
            else
            {
                h.Supply.AfterAcquiredForTest = null;
                File.WriteAllText(receipt, original!);
            }
            await h.Loader.LoadSceneAsync(H.Scene("SceneU1"));
            await h.Loader.LoadSceneAsync(H.Scene("SceneU2"));
            Assert.That(h.Session.HasUnit("u1") && h.Session.HasUnit("u2"), Is.True, "(d) 戻した後の要求は成功する");
        }, BootOnly);

        // ─── AC-F2: 止めたら、走っている先読みを取り消し、以後を始めず、成功の記録を書き換えず、停止の後に log を書かない ───

        [TestCase(1, false)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        [TestCase(3, true)]
        [Timeout(TimeoutMs)]
        public Task Stop_CancelsTheRunningPrefetch_StartsNoMore_AndWritesNoLateLog(int stopAt, bool close) => H.WithAsync(async h =>
        {
            using var logs = new SupplyLogCapture();
            var saved = new List<Action>();
            // (iii) は log の継続を保存して走らせない渡し口。(i)(ii) は製品の既定（main thread の context）。
            h.Start(Bootstrap, stopAt == 3 ? action => { lock (saved) saved.Add(action); } : null, clock: H.FrozenClock);
            var order = PrefetchOrder(h);
            AssertNotInstalled(h, order);
            // 1: 1 つ目の仕事の取得の途中、2: 1 つ目が成功し 2 つ目の取得の途中、3: 最後の仕事まで成功した後。
            var blocked = stopAt switch { 1 => order[0], 2 => order[1], _ => null };
            var gate = blocked == null ? null : h.Origin.Gate(ContentOf(blocked));
            ContentUnitStartup.StartPrefetch(h.Session);
            if (gate != null) await gate.Blocked;
            else await h.Supply.WhenWorkerDoneAsync();
            var linesBefore = logs.Lines.Count;

            if (close) await h.Assets.CloseContentDirectoryAsync();
            else h.Assets.CompleteContentDirectoryPlayStop();
            await h.Supply.WhenWorkerDoneAsync();

            var records = h.Supply.Records;
            var expected = stopAt switch
            {
                1 => new[] { order[0] + ":Stopped" },
                2 => new[] { order[0] + ":Succeeded", order[1] + ":Stopped" },
                _ => order.Select(x => x + ":Succeeded").ToArray(),
            };
            Assert.That(records.Select(x => x.Units[0] + ":" + x.State), Is.EqualTo(expected), "停止の後に新しい記録が無く、成功の記録は書き換わらない");
            if (blocked != null)
            {
                Assert.That(ContentUnitAcquisition.Inspect(h.Fixture.Store, h.Fixture.Verify("common").Index).IsInstalled(blocked), Is.False);
                Assert.That(Directory.Exists(h.Fixture.UnitRoot(blocked)), Is.False, "半端な staging を公開しない");
            }
            Assert.That(h.Fixture.NoReservation(), Is.True, "全ての単位の削除の lease が取れる");
            if (stopAt == 3)
            {
                Assert.That(saved.Count, Is.EqualTo(3), "3 つの仕事の log の継続を保存した");
                foreach (var action in saved) action();
                Assert.That(logs.Lines.Count, Is.EqualTo(linesBefore), "停止の前に渡した継続は停止の後に書かない");
            }
        }, BootOnly);

        // ─── AC-F3: 先読みを始めなければ今の振る舞い ───

        [Test, Timeout(TimeoutMs)]
        public Task Install_WithoutStartPrefetch_RecordsNothing() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var values = new Dictionary<string, string>
            {
                ["content:runtimeMode"] = "directory",
                ["content:buildIdentity"] = F.Revision,
                ["content:representation"] = "Full",
                ["content:unitCacheRoot"] = f.CacheRoot,
                ["content:unitContentSet"] = F.Set,
                ["content:unitRevisionIndexSha256"] = f.IndexSha,
                ["content:unitDiskBudgetBytes"] = (1024 * 1024).ToString(CultureInfo.InvariantCulture),
                ["content:unitOriginDirectory"] = f.Origin,
            };
            var decision = ContentUnitStartup.DecideFromValues(values, true, false);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            var assets = new AssetManagement();
            var session = await ContentUnitStartup.Install(decision.Settings!, F.Target, assets, name => f.Natives[name],
                (s, origins, store, digest, budget) => new ContentUnitSupply(s, origins, store, digest, budget));
            try
            {
                await session.Supply!.WhenWorkerDoneAsync();
                Assert.That(session.Supply.Records, Is.Empty);
                Assert.That(session.Supply.IsWorkerRunning, Is.False);
            }
            finally { await assets.CloseContentDirectoryAsync(); }
        }, BootOnly);

        // ─── AC-F4: StartPrefetch は投げず、供給が無い・止まった・2 回目では何もしない ───

        [Test, Timeout(TimeoutMs)]
        public Task StartPrefetch_DoesNothingWithoutASupply_AfterTheStop_OrTheSecondTime() => UnitRegistrationFixture.WithAsync(async f =>
        {
            // (a) 単位でない session（供給が無い）と、null。
            var path = Path.Combine(Path.GetTempPath(), "osm-s44b6-" + Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(path);
            var native = new OverlayRegistrationFixture.LayerNative("plain", f.Log) { Root = f.NewRoot("plain", new[] { F.Entry("Plain", BuildContentKind.Object, "b1000000000000000000000000000001") }) };
            var plain = ContentDirectorySession.Register(path, "plain", F.Target, native);
            try
            {
                Assert.DoesNotThrow(() => ContentUnitStartup.StartPrefetch(plain), "(a)");
                Assert.DoesNotThrow(() => ContentUnitStartup.StartPrefetch(null), "(a)");
                Assert.That(plain.Supply, Is.Null);
            }
            finally { await plain.CloseAsync(); Directory.Delete(path, true); }

            // (b) 止めた供給。
            var stopped = H.For(f);
            try
            {
                stopped.Start(Bootstrap);
                stopped.Supply.Stop();
                Assert.DoesNotThrow(() => ContentUnitStartup.StartPrefetch(stopped.Session), "(b)");
                Assert.That(stopped.Supply.StartPrefetch(), Is.False, "(b) 供給の口も投げずに何もしない");
                await stopped.Supply.WhenWorkerDoneAsync();
                Assert.That(stopped.Supply.Records, Is.Empty, "(b)");
                Assert.That(stopped.Supply.IsWorkerRunning, Is.False, "(b)");
            }
            finally { await stopped.CloseAsync(); stopped.DestroyTextures(); }

            // (c) 2 回続けて呼ぶ。
            var twice = H.For(f);
            try
            {
                twice.Start(Bootstrap);
                ContentUnitStartup.StartPrefetch(twice.Session);
                ContentUnitStartup.StartPrefetch(twice.Session);
                await twice.Supply.WhenWorkerDoneAsync();
                Assert.That(twice.Supply.Records.Select(x => x.Kind + ":" + string.Join(",", x.Units) + ":" + x.State),
                    Is.EqualTo(PrefetchOrder(twice).Select(x => "Prefetch:" + x + ":Succeeded")), "(c) AC-P1 (a) と同じ 3 つ");
            }
            finally { await twice.CloseAsync(); twice.DestroyTextures(); }
        }, BootOnly);

        // ─── AC-F5: 先読みは cache の installed の content を消さない（予算つきの対照） ───

        [TestCase("control")]
        [TestCase("budget")]
        [TestCase("origin")]
        [Timeout(TimeoutMs)]
        public async Task PrefetchUnderABudget_RemovesNoInstalledContent(string variant)
        {
            var sizes = await InstalledSizesAsync(withU3: false);
            await H.WithAsync(async h =>
            {
                // u2 は前からあった単位で、その取得元は使えない（先読みが u2 を消せば、u2 の要求は取り直せずに失敗する）。
                Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("u2")), Path.Combine(h.Fixture.Origin, F.Identity("u2")) + ".aside");
                if (variant == "origin")
                    Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("group")), Path.Combine(h.Fixture.Origin, F.Identity("group")) + ".aside");
                var used = CacheBytes(h.Fixture);
                // group を入れるには 1 byte 足りない余り（group の install の予約は、install した単位の directory の大きさと同じ）。
                var budget = used + sizes["group"] - 1;
                h.Start(Bootstrap, budget: budget);
                AssertNotInstalled(h, new[] { "group", "u1" });
                AssertInstalled(h, new[] { "u2" }, "前提");
                var before = InstalledListing(h.Fixture);

                if (variant != "control")
                {
                    ContentUnitStartup.StartPrefetch(h.Session);
                    await h.Supply.WhenWorkerDoneAsync();
                    var record = h.Supply.Records.Single();
                    Assert.That(record.Units, Is.EqualTo(new[] { "group" }));
                    Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Failed), "(b)(c)");
                    if (variant == "budget") Assert.That(record.Failure, Does.Contain("BudgetUnsatisfied"), "(b) 予算");
                    else Assert.That(record.Failure, Does.Not.Contain("BudgetUnsatisfied"), "(c) 予算以外");
                    Assert.That(InstalledListing(h.Fixture), Is.EqualTo(before), "何も消していない");
                    AssertInstalled(h, new[] { "u2" }, "u2 は残る");
                    Assert.That(File.Exists(Path.Combine(h.Fixture.UnitRoot("u2"), "receipt.json")), Is.True);
                }

                await h.Loader.LoadSceneAsync(H.Scene("SceneU2"));
                var added = h.Supply.Records.Last();
                Assert.That(added.Kind, Is.EqualTo(ContentUnitSupplyBatchKind.Request));
                Assert.That(added.State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded), "(a)(b) SceneU2 の要求が成功する");
                Assert.That(added.AlreadyInstalled, Is.EqualTo(1));
            }, new[] { "u2" });
        }

        // ─── AC-F6: 先読みが空きを使った後も、要求の確保は前からあった単位より先に先読みの単位を回収する ───

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public async Task RequestCapacity_ReclaimsTheUnitsThePrefetchInstalled_BeforeOlderCache(bool prefetch)
        {
            var sizes = await InstalledSizesAsync(withU3: true);
            await H.WithAsync(async h =>
            {
                Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("u2")), Path.Combine(h.Fixture.Origin, F.Identity("u2")) + ".aside");
                var used = CacheBytes(h.Fixture);
                var budget = used + Math.Max(sizes["u3"], sizes["group"]);
                // 予算の両側の前提（install の予約は install した単位の directory の大きさと同じ）。
                Assert.That(used + sizes["u3"], Is.LessThanOrEqualTo(budget), "先読みなしでは u3 が回収なしに収まる");
                Assert.That(used + sizes["group"], Is.LessThanOrEqualTo(budget), "先読みは group を入れられる");
                Assert.That(used + sizes["group"] + sizes["u1"], Is.GreaterThan(budget), "group の後に u1 は収まらない");
                Assert.That(used + sizes["group"] + sizes["u3"], Is.GreaterThan(budget), "先読みありでは u3 に group の回収が要る（group の後に u3 も収まらない）");
                h.Start(Bootstrap, budget: budget);
                // 索引の順は group・u2・u3（深さ 2、名前の順）→ u1（深さ 3）。group の後に新しく bytes を足す最初の仕事は u3。
                Assert.That(PrefetchOrder(h), Is.EqualTo(new[] { "group", "u2", "u3", "u1" }));
                AssertNotInstalled(h, new[] { "group", "u1", "u3" });
                AssertInstalled(h, new[] { "u2" }, "前提: u2 は前からあった");

                if (prefetch)
                {
                    ContentUnitStartup.StartPrefetch(h.Session);
                    await h.Supply.WhenWorkerDoneAsync();
                    var records = h.Supply.Records;
                    Assert.That(records.Select(x => x.Units[0] + ":" + x.State), Is.EqualTo(new[] { "group:Succeeded", "u2:Succeeded", "u3:Failed" }),
                        "(b) group が空きを使い、前からあった u2 は AlreadyInstalled、次に bytes を足す u3 は予算で失敗して以後を始めない");
                    Assert.That(records[1].AlreadyInstalled, Is.EqualTo(1), "u2 は AlreadyInstalled（先に回収する列に入れない）");
                    Assert.That(records[1].DeliveredBytes, Is.Zero);
                    Assert.That(records[2].Failure, Does.Contain("BudgetUnsatisfied"), "(b) 予算で、何も消さない");
                    AssertInstalled(h, new[] { "group", "u2" }, "(b)");
                    AssertNotInstalled(h, new[] { "u3", "u1" }, "(b)");
                }

                await h.Loader.LoadSceneAsync(H.Scene("SceneU3"));
                AssertInstalled(h, new[] { "common", "boot", "u2", "u3" }, "u2 は installed のまま");
                if (prefetch) AssertNotInstalled(h, new[] { "group" }, "要求の確保が消したのは group だけ");
                await h.Loader.LoadSceneAsync(H.Scene("SceneU2"));
                Assert.That(h.Session.HasUnit("u2") && h.Session.HasUnit("u3"), Is.True, "その後の SceneU2 の要求が成功する");
            }, new[] { "u2" }, withU3: true);
        }

        // ─── AC-O1: 段の所要・欄・log ───

        [Test, Timeout(TimeoutMs)]
        public Task StageDurations_FollowTheClock_AndAddUpToTheTotal() => H.WithAsync(async h =>
        {
            var clock = new ManualClock();
            var context = SynchronizationContext.Current!;
            var appendWaiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            h.Start(Bootstrap, action => context.Post(_ =>
            {
                action();
                if (h.Session.AppendWaitEntries > 0) appendWaiting.TrySetResult(true);
            }, null), clock: () => clock.Now);
            AssertNotInstalled(h, PrefetchOrder(h));
            h.Boot.Hold();
            var pending = h.Session.LoadSceneAsync("Boot", "Full", default, CancellationToken.None).AsTask();
            var groupGate = h.Origin.Gate(ContentOf("group"));
            var u2Gate = h.Origin.Gate(ContentOf("u2"));
            h.Supply.AfterAcquiredForTest = units =>
            {
                if (units[0] == "group") clock.Advance(3);
                else if (units[0] == "u2") clock.Advance(13);
            };
            var hold = h.Supply.InstallHoldForTest();

            ContentUnitStartup.StartPrefetch(h.Session);
            await groupGate.Blocked;
            clock.Advance(5);
            var request = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            clock.Advance(7);
            groupGate.Release();
            await u2Gate.Blocked;
            clock.Advance(11);
            u2Gate.Release();
            await hold.Reached;
            clock.Advance(17);
            hold.Release();
            await appendWaiting.Task;
            clock.Advance(19);
            h.OnRegister = name => { if (name == "u2") clock.Advance(23); };
            h.Boot.Release();
            await request;
            await h.Supply.WhenWorkerDoneAsync();

            var prefetch = h.Supply.Records[0];
            Assert.That(prefetch.Kind, Is.EqualTo(ContentUnitSupplyBatchKind.Prefetch));
            Assert.That(new[] { prefetch.AcquireMs, prefetch.VerifyMs, prefetch.TotalMs }, Is.EqualTo(new long?[] { 5 + 7, 3, 5 + 7 + 3 }), "(a) 先読みの仕事");
            Assert.That(new[] { prefetch.QueueMs, prefetch.HandoffMs, prefetch.AppendWaitMs, prefetch.SectionMs }, Is.All.Null, "(b) 先読みは要求の段を持たない");
            var added = h.Supply.Records[1];
            Assert.That(added.Kind, Is.EqualTo(ContentUnitSupplyBatchKind.Request));
            var stages = new[] { added.QueueMs, added.AcquireMs, added.VerifyMs, added.HandoffMs, added.AppendWaitMs, added.SectionMs };
            Assert.That(stages, Is.EqualTo(new long?[] { 7 + 3, 11, 13, 17, 19, 23 }), "(a) 要求の組（列の待ちは要求を受けた後の 7 と先読みの検証の 3）");
            Assert.That(added.TotalMs, Is.EqualTo(stages.Sum()), "(a) 届いた段の和が全体");
            Assert.That(prefetch.TotalMs, Is.EqualTo(prefetch.AcquireMs + prefetch.VerifyMs), "(a)");

            await h.Session.UnloadSceneAsync(await pending);
        }, BootOnly);

        [Test, Timeout(TimeoutMs)]
        public Task EndLogs_AreWrittenOnTheMainThread_InTheRecordedForm() => H.WithAsync(async h =>
        {
            using var logs = new SupplyLogCapture();
            h.Start(Bootstrap);
            AssertNotInstalled(h, PrefetchOrder(h));
            Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("u2")), Path.Combine(h.Fixture.Origin, F.Identity("u2")) + ".aside");

            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();
            await h.Loader.LoadSceneAsync(H.Scene("SceneU1"));
            await logs.WaitForAsync(3);

            // 索引の順は group・u2・u1。u2 の先読みが失敗して以後を始めないので、u1 は要求の組が取る。
            var records = h.Supply.Records;
            Assert.That(records.Select(x => x.Kind + ":" + string.Join(",", x.Units) + ":" + x.State), Is.EqualTo(new[]
            {
                "Prefetch:group:Succeeded", "Prefetch:u2:Failed", "Request:group,u1:Succeeded",
            }));
            var lines = logs.Lines;
            Assert.That(lines.Count, Is.EqualTo(records.Count), "(c) 組・仕事ごとに 1 行");
            Assert.That(lines.Select(x => x.OnMain), Is.All.True, "(c) main thread で書く");
            Assert.That(lines.Select(x => x.Line), Is.EquivalentTo(records.Select(ExpectedLine)), "(c) D-5 の形で欄が記録と一致");
            foreach (var record in records)
            {
                var line = lines.Single(x => x.Line.StartsWith(SupplyLogCapture.Prefix + "batch=" + record.Number + " ", StringComparison.Ordinal));
                Assert.That(line.Type, Is.EqualTo(record.State == ContentUnitSupplyBatchState.Failed ? LogType.Warning : LogType.Log), "(c) Failed は Warning");
            }
            var failed = records.Single(x => x.State == ContentUnitSupplyBatchState.Failed);
            Assert.That(failed.AcquireMs, Is.Not.Null, "(f)");
            Assert.That(new[] { failed.VerifyMs, failed.HandoffMs, failed.AppendWaitMs, failed.SectionMs }, Is.All.Null, "(f)");
            Assert.That(failed.AcquireMs, Is.EqualTo(failed.TotalMs), "(f)");
        }, BootOnly);

        // HANDOFF S4-3b-4 の AC2: 先読みの失敗の人が読む行（warning）に、分類・影響の文・取得元ごとの理由が出る。
        [Test, Timeout(TimeoutMs)]
        public Task PrefetchFailure_WritesHumanWarningLineWithImpact() => H.WithAsync(async h =>
        {
            using var logs = new SupplyLogCapture(ContentUnitSupplyFailureReportTests.HumanPrefix);
            var origin = new ScriptedUnitOrigin(h.Origin);
            origin.Answers[F.Identity("u2")] = "Unavailable";
            h.Start(Bootstrap, origins: new IContentOrigin[] { origin });
            AssertNotInstalled(h, PrefetchOrder(h));

            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();
            await logs.WaitForAsync(1);

            Assert.That(h.Supply.Records.Select(x => x.Units[0] + ":" + x.State), Is.EqualTo(new[] { "group:Succeeded", "u2:Failed" }), "前提");
            var line = logs.Lines.Single();
            Assert.That(line.Type, Is.EqualTo(LogType.Warning), "先読みは Play が続くので warning");
            Assert.That(line.Line, Is.EqualTo("[ContentUnits] Unit prefetch failed (batch 2: u2): unreachable — "
                                              + "この Play の間は先読みを止める。残りの単位は要求の時に取る。 | origins: o:Fetch:Unavailable:connection refused"));
        }, BootOnly);

        [Test, Timeout(TimeoutMs)]
        public Task RollbackFailure_StillWritesTheFailedRequestLine() => H.WithAsync(async h =>
        {
            H.ExpectRequestFailureLine();
            using var logs = new SupplyLogCapture();
            h.Start(Bootstrap);
            h.Fixture.Natives["u1"].Root = h.Fixture.NewRoot(F.Identity("u1"), new[]
            {
                F.Entry("SceneU1", BuildContentKind.Scene, "a1000000000000000000000000000004"),
                F.Entry("TexU1", BuildContentKind.Object, "a1000000000000000000000000000001"),
            });
            h.Fixture.Natives["u1"].FailUnregisterCount = 1;

            await CatchAsync<AggregateException>(h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask());

            Assert.That(h.Supply.IsStopped, Is.True, "巻き戻しの失敗で供給が止まった");
            var line = logs.Lines.Single();
            Assert.That(line.Type, Is.EqualTo(LogType.Warning), "(d)");
            Assert.That(line.Line, Does.Contain(" kind=Request ").And.Contain(" state=Failed "), "(d)");
            h.Assets.CompleteContentDirectoryPlayStop();
        });

        [Test, Timeout(TimeoutMs)]
        public Task ALogDispatchThatThrows_StillEndsTheWaitersAndTheWorker() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap, _ => throw new InvalidOperationException("log dispatch failed"));
            AssertNotInstalled(h, PrefetchOrder(h));
            Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("u2")), Path.Combine(h.Fixture.Origin, F.Identity("u2")) + ".aside");

            // 取得で失敗する要求の組は worker で終わり、log を渡す口が投げる。待ち手は組の失敗で終わる。
            var error = await CatchAsync<ContentUnitSupplyException>(h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask());
            Assert.That(error.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), "(e) 待ち手が終わる");
            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();

            Assert.That(h.Supply.IsWorkerRunning, Is.False, "(e) worker は終わる");
            Assert.That(h.Supply.Records.Select(x => x.Kind + ":" + string.Join(",", x.Units) + ":" + x.State), Is.EqualTo(new[]
            {
                "Request:u2:Failed", "Prefetch:group:Succeeded", "Prefetch:u2:Failed",
            }), "索引の順は group・u2・u1。u2 の失敗で以後を始めない");
        }, BootOnly);

        // ─── I2 の対照（Phase D の外部レビューの P1）: 要求の取得が進んだ単位は、組が失敗しても先読みの物として先に回収しない ───
        // 順: group を先読み → u1 を要求（組は group・u1。u1 の取得元の失敗で組が失敗し、group は installed のまま）→ 独立の u3 を要求（空きが要る）
        // → 取得元の無い group を要求。先読みが無い時に成功する要求は、先読みがあっても成功し、回収される単位も同じ。

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public async Task AUnitAFailedRequestAcquired_IsNotReclaimedAsPrefetched(bool prefetch)
        {
            var sizes = await InstalledSizesAsync(withU3: true);
            await H.WithAsync(async h =>
            {
                Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("u1")), Path.Combine(h.Fixture.Origin, F.Identity("u1")) + ".aside");
                var used = CacheBytes(h.Fixture);
                // group を入れた後に u3 が 1 byte だけ収まらない予算（install の予約は install した単位の directory の大きさと同じ）。
                var budget = used + sizes["group"] + sizes["u3"] - 1;
                Assert.That(used + sizes["group"], Is.LessThanOrEqualTo(budget), "前提: group は回収なしに入る");
                Assert.That(used + sizes["group"] + sizes["u3"], Is.GreaterThan(budget), "前提: group の後の u3 には回収が要る");
                Assert.That(used - sizes["u2"] + sizes["group"] + sizes["u3"], Is.LessThanOrEqualTo(budget), "前提: u2 の回収で u3 が収まる");
                h.Start(Bootstrap, budget: budget);
                H.ExpectRequestFailureLine();
                Assert.That(PrefetchOrder(h), Is.EqualTo(new[] { "group", "u2", "u3", "u1" }));
                AssertNotInstalled(h, new[] { "group", "u1", "u3" });
                AssertInstalled(h, new[] { "u2" }, "前提: u2 は前からあった");

                if (prefetch)
                {
                    ContentUnitStartup.StartPrefetch(h.Session);
                    await h.Supply.WhenWorkerDoneAsync();
                    var records = h.Supply.Records;
                    Assert.That(records.Select(x => x.Units[0] + ":" + x.State), Is.EqualTo(new[] { "group:Succeeded", "u2:Succeeded", "u3:Failed" }),
                        "group を先読みで新しく入れ、u3 の先読みは予算で失敗して以後を始めない");
                    Assert.That(records[0].DeliveredBytes, Is.Positive, "group は先読みが新しく入れた");
                    AssertInstalled(h, new[] { "group" }, "先読みの後");
                }

                // u1 を要求する。組は group・u1 で、group の取得の後に u1 の取得元の失敗で組が失敗する。group は installed で未登録のまま残る。
                var error = await CatchAsync<ContentUnitSupplyException>(h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask());
                Assert.That(error.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed));
                var failed = h.Supply.Records.Last();
                Assert.That(failed.Kind + ":" + string.Join(",", failed.Units) + ":" + failed.State, Is.EqualTo("Request:group,u1:Failed"));
                Assert.That(failed.AlreadyInstalled, Is.EqualTo(prefetch ? 1 : 0), "先読みありでは group は AlreadyInstalled、なしでは要求が取った");
                Assert.That(h.Session.HasUnit("group"), Is.False);
                AssertInstalled(h, new[] { "group", "u2" }, "組の失敗の後");

                // 独立の u3 を要求する（空きが要る）。先読みの有無に関わらず、install の時刻が古い u2 を回収し、group は残る。
                await h.Loader.LoadSceneAsync(H.Scene("SceneU3"));
                Assert.That(h.Session.HasUnit("u3"), Is.True);
                AssertInstalled(h, new[] { "group", "u3" }, "group を先読みの物として先に回収しない");
                AssertNotInstalled(h, new[] { "u2" }, "回収したのは先読みが無い時と同じ u2");

                // 取得元の無い group を要求すると、先読みが無い時と同じく AlreadyInstalled で成功する。
                Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("group")), Path.Combine(h.Fixture.Origin, F.Identity("group")) + ".aside");
                await h.Supply.EnsureRegisteredAsync("group", CancellationToken.None);
                var added = h.Supply.Records.Last();
                Assert.That(added.Kind + ":" + string.Join(",", added.Units) + ":" + added.State, Is.EqualTo("Request:group:Succeeded"));
                Assert.That(added.AlreadyInstalled, Is.EqualTo(1));
                Assert.That(added.DeliveredBytes, Is.Zero);
                Assert.That(h.Session.HasUnit("group"), Is.True);
            }, new[] { "u2" }, withU3: true);
        }

        // ─── 終わりの log の失敗の文が改行を含んでも、log は 1 行のまま ───

        [Test, Timeout(TimeoutMs)]
        public Task AFailureTextWithLineBreaks_IsLoggedOnOneLine() => H.WithAsync(async h =>
        {
            using var logs = new SupplyLogCapture();
            h.Start(Bootstrap);
            AssertNotInstalled(h, PrefetchOrder(h));
            const string text = "first\nsecond\r\nthird";
            h.Supply.AfterAcquiredForTest = _ => throw new InvalidOperationException(text);

            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();
            await logs.WaitForAsync(1);

            var record = h.Supply.Records.Single();
            Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Failed));
            Assert.That(record.Failure, Is.EqualTo(text), "記録の失敗の文は元のまま");
            var line = logs.Lines.Single();
            Assert.That(line.Type, Is.EqualTo(LogType.Warning));
            Assert.That(line.Line, Does.Not.Contain("\n").And.Not.Contain("\r"), "log は 1 行");
            Assert.That(line.Line, Does.EndWith(" failure=first\\nsecond\\r\\nthird"), "CR・LF は 2 文字の \\r・\\n で書く");
        }, BootOnly);

        // ─── 組み立て ───

        private static Func<string, bool> ContentOf(string unit) => path => path.StartsWith(F.Identity(unit) + "/content/", StringComparison.Ordinal);

        // fixture の索引の file（revision.json）の単位と親から、索引の順（登録の順: 単位の木の親 → 子、同じ深さは名前の ordinal 順）で、
        // bootstrap の組の外の単位を並べる。製品の索引の型で算出しない（file の値と順の規則から test が数える）。
        private static string[] PrefetchOrder(H h)
        {
            var file = JsonUtility.FromJson<ContentRevisionIndexFile>(File.ReadAllText(Path.Combine(h.Fixture.Origin, F.Revision, ContentRevisionIndex.FileName)));
            var parents = file.units.ToDictionary(x => x.name, x => x.parent);
            int Depth(string name) => string.IsNullOrEmpty(parents[name]) ? 0 : 1 + Depth(parents[name]);
            return file.units.Select(x => x.name).Where(x => !Bootstrap.Contains(x))
                .OrderBy(Depth).ThenBy(x => x, StringComparer.Ordinal).ToArray();
        }

        // ─── S4-3c-3 の AC11 (a): 先読みの取得が利用済みの単位に着いても（AlreadyInstalled）、分類と利用の順を変えない ───

        [Test, Timeout(TimeoutMs)]
        public async Task PrefetchArrivingAtAUsedUnit_DoesNotDemoteIt()
        {
            await H.WithAsync(async h =>
            {
                h.Start(Bootstrap);
                await h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None);
                Assert.That(string.Join(",", h.Supply.Records.Last().Units), Is.EqualTo("group,u1"), "前提: 要求の組が group と u1 を取った");
                await h.CloseAsync();
                var before = UsageOf(h.Fixture, "group", "u1");
                Assert.That(before.Values.Select(x => x.Class).Distinct(), Is.EqualTo(new[] { ContentRetentionClass.Used }), "前提: 利用済み");
                Assert.That(before.Values.All(x => x.UseOrder > 0), Is.True, "前提: 利用の順を持つ");

                var next = H.For(h.Fixture);
                try
                {
                    next.Start(Bootstrap);
                    ContentUnitStartup.StartPrefetch(next.Session);
                    await next.Supply.WhenWorkerDoneAsync();
                    var arrived = next.Supply.Records.Where(x => x.Kind == ContentUnitSupplyBatchKind.Prefetch && (x.Units[0] == "group" || x.Units[0] == "u1")).ToArray();
                    Assert.That(arrived.Select(x => x.Units[0] + ":" + x.State + ":" + x.AlreadyInstalled),
                        Is.EquivalentTo(new[] { "group:Succeeded:1", "u1:Succeeded:1" }), "先読みが利用済みの単位に着いた");
                }
                finally
                {
                    await next.CloseAsync();
                    next.DestroyTextures();
                }
                Assert.That(UsageOf(h.Fixture, "group", "u1"), Is.EqualTo(before), "分類・利用の順・最後の利用の時刻は同じ");
            });
        }

        private static Dictionary<string, (ContentRetentionClass Class, long UseOrder, DateTime? LastUsedUtc)> UsageOf(F f, params string[] units)
        {
            var entries = f.Store.Inspect().Entries;
            return units.ToDictionary(x => x, x =>
            {
                var entry = entries.Single(e => e.Revision == F.Identity(x));
                return (entry.Class, entry.UseOrder, entry.LastUsedUtc);
            });
        }

        private static void AssertNotInstalled(H h, IEnumerable<string> units, string message = "前提: 先読みの前は installed でない")
        {
            var cache = ContentUnitAcquisition.Inspect(h.Fixture.Store, h.Fixture.Verify("common").Index);
            foreach (var unit in units) Assert.That(cache.IsInstalled(unit), Is.False, message + ": " + unit);
        }

        private static void AssertInstalled(H h, IEnumerable<string> units, string message)
        {
            var cache = ContentUnitAcquisition.Inspect(h.Fixture.Store, h.Fixture.Verify("common").Index);
            foreach (var unit in units) Assert.That(cache.IsInstalled(unit), Is.True, message + ": " + unit);
        }

        private static string[] InstalledListing(F f)
            => Directory.GetFiles(Path.Combine(f.CacheRoot, "installed"), "*", SearchOption.AllDirectories)
                .Select(x => x.Substring(f.CacheRoot.Length)).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        // 容量の確保が数える cache の使用量（installed・staging・tombstone・indexes の file の和）を、cache の file の大きさから数える。
        private static long CacheBytes(F f)
            => new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x => DirectoryBytes(Path.Combine(f.CacheRoot, x)));

        private static long DirectoryBytes(string root)
            => Directory.Exists(root) ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;

        // 全ての単位を取った別の fixture で、単位ごとの installed の directory の大きさを測る（cache の root の path の長さは fixture ごとに同じ）。
        // install の予約（content・transport.json・receipt・staging の所有の印）は、公開した directory の中身と同じ bytes。
        private static async Task<Dictionary<string, long>> InstalledSizesAsync(bool withU3)
        {
            var fixture = await F.CreateAsync(withU3 ? new[] { "u1", "u2", "u3" } : new[] { "u1", "u2" }, null, withU3);
            try { return fixture.Units.ToDictionary(x => x.Name, x => DirectoryBytes(fixture.UnitRoot(x.Name))); }
            finally { await fixture.CleanupAsync(); }
        }

        // D-5 の log の 1 行の形を、この test が記録の欄から組み立てる（製品の書式の method を使わない）。
        private static string ExpectedLine(ContentUnitSupplyBatchRecord r)
        {
            static string V(long? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "-";
            var line = "[ContentUnits] supply batch=" + r.Number + " kind=" + r.Kind + " units=" + string.Join(",", r.Units) + " state=" + r.State
                       + " deliveredBytes=" + r.DeliveredBytes + " alreadyInstalled=" + r.AlreadyInstalled + " repaired=" + r.Repaired
                       + " queueMs=" + V(r.QueueMs) + " acquireMs=" + V(r.AcquireMs) + " verifyMs=" + V(r.VerifyMs) + " handoffMs=" + V(r.HandoffMs)
                       + " appendWaitMs=" + V(r.AppendWaitMs) + " sectionMs=" + V(r.SectionMs) + " totalMs=" + V(r.TotalMs)
                       + " registerCalls=" + r.RegisterCalls
                       + " usageRecord=" + (r.UsageRecord == ContentUsageRecordOutcome.Recorded ? "ok" : r.UsageRecord == ContentUsageRecordOutcome.Failed ? "failed" : "-");
            // 失敗の文の CR・LF は 2 文字の \r・\n で書く（log を 1 行に保つ）。
            return r.State == ContentUnitSupplyBatchState.Failed ? line + " failure=" + r.Failure?.Replace("\r", "\\r").Replace("\n", "\\n") : line;
        }

        private static List<string> Answers(ContentDirectorySession session)
        {
            var answers = new List<string>();
            foreach (var (_, _, roots) in F.Tree)
                foreach (var (key, kind, _) in roots)
                    foreach (var representation in new[] { "Full", "Whitebox", "" })
                    {
                        var resolution = session.ResolveEntry(key, kind, representation);
                        answers.Add(key + "|" + representation + "|" + resolution.Layer?.UnitName + "|" + resolution.Entry?.LogicalKey + "|"
                                    + resolution.Entry?.Representation + "|" + resolution.Entry?.FileGuid);
                    }
            return answers;
        }

        private static async Task<T> CatchAsync<T>(Task task) where T : Exception
        {
            try { await task; }
            catch (T expected) { return expected; }
            catch (Exception other) { Assert.Fail("Expected " + typeof(T).Name + " but got " + other); }
            Assert.Fail("Expected " + typeof(T).Name + " but the task succeeded.");
            return null!;
        }
    }
}
