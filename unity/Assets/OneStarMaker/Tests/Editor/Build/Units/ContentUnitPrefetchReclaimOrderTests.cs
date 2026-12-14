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
using UnityEngine;
using H = OneStarMaker.Tests.Editor.Build.Units.UnitDemandHarness;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 要求の組の容量の確保の回収の順。S4-3c-3 から、順は cache root の利用の記録（投機 → 利用済み、それぞれ利用の順。時計を読まない）で決まる。
    /// 要求の取得が着いた単位（新しい取得、先読みからの昇格、既に在った単位の再利用）は新しい利用の順を持ち、着いていない単位より後に回収する。各場合を先読みなし（対照）と先読みありで同じ構成・同じ要求の順で流し、
    /// 要求の確保が消した単位（installed の前後の差）が両方の run で同じ、場合ごとの期待の単位であることを確かめる。
    /// 木は u3 に pair・u4・u5 を足した物（索引の順 common, boot, group, pair, u2, u3, u1, u4, u5）。予算は cache の file の大きさから数え、
    /// 空きの要る要求の両側の前提（何も消さなければ収まらず、その時の候補を指定の数だけ消せば収まる）を assert してから本題を確かめる。
    /// </summary>
    public sealed class ContentUnitPrefetchReclaimOrderTests
    {
        private const int TimeoutMs = 60000;
        private static readonly string[] Bootstrap = { "common", "boot" };
        private static readonly string[] BootOnly = { "boot" };

        // ─── (i) 要求が先読みの単位を AlreadyInstalled で使っても、回収の順は要求の取得の順 ───
        // 先読みは group → pair の順に install する。要求は pair（SceneU4 の組）→ group（SceneU1 の組）の順に取得に着く。先読みが無ければ pair が古い。

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public async Task PromotedUnits_AreReclaimedInTheRequestOrder_NotThePrefetchInstallOrder(bool prefetch)
        {
            var sizes = await InstalledSizesAsync();
            await H.WithAsync(async h =>
            {
                Aside(h, "u2", "u1", "u4");
                var used = CacheBytes(h.Fixture);
                var budget = used + sizes["group"] + sizes["pair"];
                Assert.That(used + sizes["group"] + sizes["pair"] + sizes["u3"], Is.GreaterThan(budget), "前提: SceneU3 は何も消さなければ収まらない");
                Assert.That(used + Math.Max(sizes["group"], sizes["pair"]) + sizes["u3"], Is.LessThanOrEqualTo(budget), "前提: 候補のどれか 1 つを消せば収まる");
                StartAndAssertPrefetchPrecondition(h, budget, Array.Empty<string>());

                Dictionary<string, string>? times = null;
                if (prefetch)
                {
                    Assert.That(await PrefetchAsync(h), Is.EqualTo(new[] { "group:Succeeded", "pair:Succeeded", "u2:Failed" }));
                    Assert.That(h.Supply.Records[0].DeliveredBytes > 0 && h.Supply.Records[1].DeliveredBytes > 0, Is.True, "group・pair は先読みが新しく install した");
                    times = ReceiptTimes(h, "group", "pair");
                }

                await FailAsync(h, "u4", "pair,u4", alreadyInstalled: prefetch ? 1 : 0);
                await FailAsync(h, "u1", "group,u1", alreadyInstalled: prefetch ? 1 : 0);
                if (prefetch) Assert.That(ReceiptTimes(h, "group", "pair"), Is.EqualTo(times), "(d) receipt の installedUtc は先読みの時のまま（順は file に書かない）");

                Assert.That(await SucceedAsync(h, "u3"), Is.EqualTo(new[] { "pair" }), "(a)(c) SceneU3 の確保が消したのは pair だけ");
                AssertInstalled(h, "group");
                Aside(h, "group");
                await SucceedAsync(h, "group", alreadyInstalled: 1);
                if (prefetch) Assert.That(ReceiptTimes(h, "group")["group"], Is.EqualTo(times!["group"]), "(d)");
            }, BootOnly, withPair: true);
        }

        // ─── (ii) 組の中の順: 普通の新しい取得にも論理の取得順を付ける ───

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public async Task OrdinaryAcquisitionsInTheBatch_AreOrderedAfterThePromotedUnit(bool prefetch)
        {
            var sizes = await InstalledSizesAsync();
            await H.WithAsync(async h =>
            {
                Aside(h, "pair", "u5");
                var used = CacheBytes(h.Fixture);
                var budget = used + sizes["group"] + sizes["u1"];
                Assert.That(used + sizes["group"] + sizes["u1"] + sizes["u3"], Is.GreaterThan(budget), "前提: SceneU3 は何も消さなければ収まらない");
                Assert.That(used + Math.Max(sizes["group"], sizes["u1"]) + sizes["u3"], Is.LessThanOrEqualTo(budget), "前提: 候補のどれか 1 つを消せば収まる");
                StartAndAssertPrefetchPrecondition(h, budget, Array.Empty<string>());

                if (prefetch) Assert.That(await PrefetchAsync(h), Is.EqualTo(new[] { "group:Succeeded", "pair:Failed" }));

                var failed = await FailAsync(h, "u5", "group,u1,u5", alreadyInstalled: prefetch ? 1 : 0);
                Assert.That(failed.DeliveredBytes, Is.EqualTo(F.PayloadBytes("u1") + (prefetch ? 0 : F.PayloadBytes("group"))), "u1 は新しく install した");

                Assert.That(await SucceedAsync(h, "u3"), Is.EqualTo(new[] { "group" }), "(a)(b) 確保が消したのは group だけ");
                AssertInstalled(h, "u1");
            }, BootOnly, withPair: true);
        }

        // ─── (iii) 前からあった単位も、利用の順で並ぶ（S4-3c-3 で cache の利用の記録に移した）───
        // pair は session の前からあるが、この session の要求（u4 の組）が group の後に着くので、利用の順は group より後ろになり、group が先に回収される。

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public async Task PreexistingUnits_AreNotPromoted_AndGoBeforeTheSessionEntries(bool prefetch)
        {
            var sizes = await InstalledSizesAsync();
            await H.WithAsync(async h =>
            {
                Aside(h, "u2", "u1", "u4");
                var used = CacheBytes(h.Fixture);
                var budget = used + sizes["group"];
                Assert.That(used + sizes["group"] + sizes["u3"], Is.GreaterThan(budget), "前提: SceneU3 は何も消さなければ収まらない");
                Assert.That(used - Math.Min(sizes["group"], sizes["pair"]) + sizes["group"] + sizes["u3"], Is.LessThanOrEqualTo(budget),
                    "前提: 候補のどれか 1 つを消せば収まる");
                StartAndAssertPrefetchPrecondition(h, budget, new[] { "pair" });

                if (prefetch)
                {
                    Assert.That(await PrefetchAsync(h), Is.EqualTo(new[] { "group:Succeeded", "pair:Succeeded", "u2:Failed" }));
                    Assert.That(h.Supply.Records[1].AlreadyInstalled, Is.EqualTo(1), "pair は前からあった（AlreadyInstalled）");
                }

                await FailAsync(h, "u1", "group,u1", alreadyInstalled: prefetch ? 1 : 0);
                await FailAsync(h, "u4", "pair,u4", alreadyInstalled: 1);

                Assert.That(await SucceedAsync(h, "u3"), Is.EqualTo(new[] { "group" }), "(a)(c) 確保が消したのは利用の順の古い group だけ");
                AssertInstalled(h, "pair");
                Aside(h, "pair");
                await SucceedAsync(h, "pair", alreadyInstalled: 1);
            }, new[] { "pair" }, withPair: true);
        }

        // ─── (iv) 後の要求が既に在る単位に着くと（AlreadyInstalled）、利用の順が進む（S4-3c-3 の AC4 (a)。前は付け直さなかった）───

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public async Task ALaterReuse_RenewsTheOrder(bool prefetch)
        {
            var sizes = await InstalledSizesAsync();
            await H.WithAsync(async h =>
            {
                Aside(h, "pair", "u1", "u4");
                var used = CacheBytes(h.Fixture);
                var budget = used + sizes["group"] + sizes["pair"];
                Assert.That(used + sizes["group"] + sizes["pair"] + sizes["u3"], Is.GreaterThan(budget), "前提: SceneU3 は何も消さなければ収まらない");
                Assert.That(used + Math.Max(sizes["group"], sizes["pair"]) + sizes["u3"], Is.LessThanOrEqualTo(budget), "前提: 候補のどれか 1 つを消せば収まる");
                StartAndAssertPrefetchPrecondition(h, budget, Array.Empty<string>());

                if (prefetch) Assert.That(await PrefetchAsync(h), Is.EqualTo(new[] { "group:Succeeded", "pair:Failed" }));

                await FailAsync(h, "u1", "group,u1", alreadyInstalled: prefetch ? 1 : 0);
                Restore(h, "pair");
                var pairBatch = await FailAsync(h, "u4", "pair,u4", alreadyInstalled: 0);
                Assert.That(pairBatch.DeliveredBytes, Is.EqualTo(F.PayloadBytes("pair")), "pair は新しく install した");
                await FailAsync(h, "u1", "group,u1", alreadyInstalled: 1);

                Assert.That(await SucceedAsync(h, "u3"), Is.EqualTo(new[] { "pair" }), "(a)(c) group の順は後の要求で進んだので、確保が消したのは pair だけ");
                AssertInstalled(h, "group");
                Aside(h, "group");
                await SucceedAsync(h, "group", alreadyInstalled: 1);
            }, BootOnly, withPair: true);
        }

        // ─── (v) 回収の後に取り直した単位は、前の順を残さず新しい順を持つ ───
        // group（順 1）を回収させ、間に u4（順 2）を置いてから group を取り直す。取り直した group が前の順のままなら、最後の確保は u4 より先に group を消す。
        // u4 の組（pair・u4）は登録の前の検証で落として u4 を未登録の installed に残し、pair は前からあった entry にして、取り直しの確保の空きに使う
        // （登録した単位は以後ずっと保護されるので、回収の後の取り直しに空きを作るには、回収した要求の単位を未登録に残す必要がある）。

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(TimeoutMs)]
        public async Task AUnitAcquiredAgainAfterItsReclaim_TakesANewOrder(bool prefetch)
        {
            var sizes = await InstalledSizesAsync();
            await H.WithAsync(async h =>
            {
                Aside(h, "u2", "u1");
                long g = sizes["group"], p = sizes["pair"], u4 = sizes["u4"], u3 = sizes["u3"];
                var used = CacheBytes(h.Fixture);
                var budget = used - p + u4 + g;
                Assert.That(used + g, Is.LessThanOrEqualTo(budget), "前提: group は回収なしに入る");
                Assert.That(used + g + u4, Is.GreaterThan(budget), "前提: u4 は何も消さなければ収まらない");
                Assert.That(used + u4, Is.LessThanOrEqualTo(budget), "前提: u4 は group を消せば収まる（候補は group だけ）");
                Assert.That(used - p + u4 + g, Is.LessThanOrEqualTo(budget), "前提: 取り直しの group は pair を消せば収まる");
                Assert.That(used - p + u4 + g + u3, Is.GreaterThan(budget), "前提: SceneU3 は何も消さなければ収まらない");
                Assert.That(used - p + Math.Max(u4, g) + u3, Is.LessThanOrEqualTo(budget), "前提: SceneU3 は候補のどれか 1 つを消せば収まる");
                StartAndAssertPrefetchPrecondition(h, budget, new[] { "pair" });

                if (prefetch) Assert.That(await PrefetchAsync(h), Is.EqualTo(new[] { "group:Succeeded", "pair:Succeeded", "u2:Failed" }));

                await FailAsync(h, "u1", "group,u1", alreadyInstalled: prefetch ? 1 : 0);

                h.Supply.AfterAcquiredForTest = units => { if (units.Contains("u4")) throw new InvalidOperationException("test: fail before registering u4"); };
                var before = Installed(h);
                var u4Batch = await FailAsync(h, "u4", "pair,u4", alreadyInstalled: 1, anyException: true);
                h.Supply.AfterAcquiredForTest = null;
                Assert.That(u4Batch.DeliveredBytes, Is.EqualTo(F.PayloadBytes("u4")), "u4 は新しく install した");
                Assert.That(before.Except(Installed(h)), Is.EqualTo(new[] { "group" }), "u4 の確保が group を回収した");

                before = Installed(h);
                var again = await FailAsync(h, "u1", "group,u1", alreadyInstalled: 0);
                Assert.That(again.DeliveredBytes, Is.EqualTo(F.PayloadBytes("group")), "group を取得元から取り直した");
                Assert.That(before.Except(Installed(h)), Is.EqualTo(new[] { "pair" }), "取り直しの確保は前からあった pair を回収した");

                Assert.That(await SucceedAsync(h, "u3"), Is.EqualTo(new[] { "u4" }), "(a)(c) SceneU3 の確保が消したのは u4 だけ");
                AssertInstalled(h, "group");
                Aside(h, "group");
                await SucceedAsync(h, "group", alreadyInstalled: 1);
            }, new[] { "pair" }, withPair: true);
        }

        // ─── AC-F8: 取得に着いていない単位、着いて失敗した単位は先読みの記録に残る ───

        [Test, Timeout(TimeoutMs)]
        public async Task UnitsTheRequestDidNotReach_StayPrefetched_AndAreReclaimedFirst()
        {
            var sizes = await InstalledSizesAsync();
            await H.WithAsync(async h =>
            {
                Aside(h, "u4", "u5");
                long g = sizes["group"], u1 = sizes["u1"], u2 = sizes["u2"], u4 = sizes["u4"];
                var used = CacheBytes(h.Fixture);
                var budget = used + g + sizes["pair"] + sizes["u3"] + u1;
                var single = new[] { g, u1, u2 };
                var pairs = new[] { g + u1, g + u2, u1 + u2 };
                Assert.That(used + g + sizes["pair"] + sizes["u3"] + u1, Is.LessThanOrEqualTo(budget), "前提: 先読みが全て入る");
                Assert.That(budget + u4 - single.Max(), Is.GreaterThan(budget), "前提: 候補の最も大きい 1 つを消しても u4 は収まらない");
                Assert.That(budget + u4 - pairs.Min(), Is.LessThanOrEqualTo(budget), "前提: 候補の最も小さい 2 つを消せば u4 は収まる");
                StartAndAssertPrefetchPrecondition(h, budget, new[] { "u2" });
                H.ExpectRequestFailureLine();

                Assert.That(await PrefetchAsync(h), Is.EqualTo(new[]
                    { "group:Succeeded", "pair:Succeeded", "u2:Succeeded", "u3:Succeeded", "u1:Succeeded", "u4:Failed" }));
                Assert.That(h.Supply.Records[2].AlreadyInstalled, Is.EqualTo(1), "u2 は前からあった（AlreadyInstalled）");

                // 1. pair・u3 は AlreadyInstalled で登録する（保護の列に入る）。
                await SucceedAsync(h, "pair", alreadyInstalled: 1);
                await SucceedAsync(h, "u3", alreadyInstalled: 1);

                // 2. group の cache の content を排他で開いたまま要求する。組 {group, u1} は group の到着点の検証が判定できずに失敗し、
                // u1 の取得は始まらない（壊れた content は S4-3c-2 から要求の取得が取り直して成功するので、一時的な読みの失敗で失敗させる）。
                var payload = Path.Combine(h.Fixture.UnitRoot("group"), "content", "payload.bin");
                ContentUnitSupplyException error;
                using (new FileStream(payload, FileMode.Open, FileAccess.Read, FileShare.None))
                    error = await CatchAsync<ContentUnitSupplyException>(h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask());
                await H.FlushMainAsync();
                Assert.That(error.Message, Does.Contain("Unit group was not acquired (ArrivalFailure)"), "group は取得に着いて失敗した");
                var failed = h.Supply.Records.Last();
                Assert.That(failed.Kind + ":" + string.Join(",", failed.Units) + ":" + failed.State, Is.EqualTo("Request:group,u1:Failed"));
                Assert.That(failed.AlreadyInstalled + ":" + failed.DeliveredBytes, Is.EqualTo("0:0"), "どの単位も Acquired・AlreadyInstalled でない（u1 は始まっていない）");
                AssertInstalled(h, "group", "u1", "u2");

                // 3. u4 を要求する（空きが要る）。先読みの記録に残った group・u1 を先に回収し、前からあった u2 を残す。
                var now = CacheBytes(h.Fixture);
                Assert.That(now + u4 - single.Max(), Is.GreaterThan(budget), "前提: 要求の時点で、候補のどの 1 つを消しても u4 は収まらない");
                Assert.That(now + u4 - pairs.Min(), Is.LessThanOrEqualTo(budget), "前提: 要求の時点で、候補のどの 2 つを消せば u4 は収まる");
                Restore(h, "u4");
                Assert.That(await SucceedAsync(h, "u4"), Is.EquivalentTo(new[] { "group", "u1" }), "(a) 確保が消したのは group・u1");
                AssertInstalled(h, "u2");
                Aside(h, "u2");
                await SucceedAsync(h, "u2", alreadyInstalled: 1);
            }, new[] { "u2" }, withPair: true);
        }

        // ─── S4-3c-3 の AC3 (a)(b): 前の session の先読みが入れた単位（投機）は、利用済みより先に回収する。根は投機を守らない ───

        [Test, Timeout(TimeoutMs)]
        public Task SpeculativeUnitOfAnEarlierSession_IsReclaimedBeforeUsedUnits() => EarlierSessionAsync(rooted: false);

        [Test, Timeout(TimeoutMs)]
        public Task RootDoesNotProtectSpeculativeUnits() => EarlierSessionAsync(rooted: true);

        // session 1: u2 を要求で取り（利用済み）、その後に先読みが group を入れる（投機）。session 1 を止める。
        // session 2（新しい store と供給）: 要求の組 {pair, u4} の確保が予算を超え、候補（u2・group）のどれか 1 つを消せば入る → group が消え、u2 が残る
        // （install の時刻の古い順なら u2 が消える）。rooted では revision を根にしても同じ（根は投機を守らない。守れば候補が無く失敗する）。
        private static async Task EarlierSessionAsync(bool rooted)
        {
            var sizes = await InstalledSizesAsync();
            await H.WithAsync(async h =>
            {
                Aside(h, "pair", "u3", "u1", "u4", "u5");
                h.Start(Bootstrap, budget: 1024 * 1024);
                await SucceedAsync(h, "u2");
                ContentUnitStartup.StartPrefetch(h.Session);
                await h.Supply.WhenWorkerDoneAsync();
                var group = h.Supply.Records.Single(x => x.Kind == ContentUnitSupplyBatchKind.Prefetch && x.Units[0] == "group");
                Assert.That(group.State + ":" + (group.DeliveredBytes > 0), Is.EqualTo("Succeeded:True"), "前提: 先読みが group を新しく入れた");
                await h.CloseAsync();

                var entries = h.Fixture.Store.Inspect().Entries;
                Assert.That(entries.Single(x => x.Revision == F.Identity("group")).Class, Is.EqualTo(ContentRetentionClass.Speculative), "前提: group は投機");
                Assert.That(entries.Single(x => x.Revision == F.Identity("u2")).Class, Is.EqualTo(ContentRetentionClass.Used), "前提: u2 は利用済み");
                Assert.That(entries.Single(x => x.Revision == F.Identity("u2")).InstalledUtc,
                    Is.LessThanOrEqualTo(entries.Single(x => x.Revision == F.Identity("group")).InstalledUtc), "前提: install の時刻は u2 が古い");
                if (rooted)
                    Assert.That(h.Fixture.Store.DeclareSelection("owner", F.Set, new ContentRetentionRoot(F.Set, F.Revision, h.Fixture.IndexSha)),
                        Is.EqualTo(ContentRootWriteStatus.Written));

                Restore(h, "pair");
                Restore(h, "u4");
                long g = sizes["group"], u2 = sizes["u2"], need = sizes["pair"] + sizes["u4"];
                var used = CacheBytes(h.Fixture);
                var budget = used + need - Math.Min(g, u2);
                Assert.That(used + need, Is.GreaterThan(budget), "前提: {pair, u4} は何も消さなければ収まらない");
                Assert.That(used + need - Math.Min(g, u2), Is.LessThanOrEqualTo(budget), "前提: 候補のどれか 1 つを消せば収まる");
                var next = H.For(h.Fixture);
                try
                {
                    next.Start(Bootstrap, budget: budget);
                    Assert.That(await SucceedAsync(next, "u4"), Is.EqualTo(new[] { "group" }), "(a) session 2 の確保が消したのは前の session の投機の group だけ");
                    AssertInstalled(next, "u2");
                }
                finally
                {
                    await next.CloseAsync();
                    next.DestroyTextures();
                }
            }, BootOnly, withPair: true);
        }

        // ─── 組み立て ───

        private static void StartAndAssertPrefetchPrecondition(H h, long budget, IReadOnlyList<string> preexisting)
        {
            h.Start(Bootstrap, budget: budget);
            Assert.That(PrefetchOrder(h), Is.EqualTo(new[] { "group", "pair", "u2", "u3", "u1", "u4", "u5" }), "索引の順（親 → 子、同じ深さは名前の順）");
            var installed = Installed(h);
            Assert.That(installed, Is.EquivalentTo(Bootstrap.Concat(preexisting)), "前提: cache の初めの中身");
        }

        private static async Task<string[]> PrefetchAsync(H h)
        {
            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();
            return h.Supply.Records.Select(x => x.Units[0] + ":" + x.State).ToArray();
        }

        // 要求して失敗させ、その組の記録を返す（組の単位、状態、AlreadyInstalled の数を確かめる）。
        private static async Task<ContentUnitSupplyBatchRecord> FailAsync(H h, string unit, string batchUnits, int alreadyInstalled, bool anyException = false)
        {
            H.ExpectRequestFailureLine();
            var task = h.Supply.EnsureRegisteredAsync(unit, CancellationToken.None).AsTask();
            if (anyException) await CatchAsync<Exception>(task);
            else await CatchAsync<ContentUnitSupplyException>(task);
            // 人が読む失敗の行は main thread へ渡した継続が書く。予期した行を test の中で書かせる。
            await H.FlushMainAsync();
            var record = h.Supply.Records.Last();
            Assert.That(record.Kind + ":" + string.Join(",", record.Units) + ":" + record.State, Is.EqualTo("Request:" + batchUnits + ":Failed"));
            Assert.That(record.AlreadyInstalled, Is.EqualTo(alreadyInstalled), "AlreadyInstalled の数: " + batchUnits);
            Assert.That(h.Session.HasUnit(unit), Is.False);
            return record;
        }

        // 要求して成功させ、その要求の確保が消した単位（要求の前後の installed の差）を返す。
        private static async Task<string[]> SucceedAsync(H h, string unit, int? alreadyInstalled = null)
        {
            var before = Installed(h);
            await h.Supply.EnsureRegisteredAsync(unit, CancellationToken.None);
            var record = h.Supply.Records.Last();
            Assert.That(record.Kind + ":" + record.State, Is.EqualTo("Request:Succeeded"), "要求 " + unit);
            if (alreadyInstalled != null) Assert.That(record.AlreadyInstalled, Is.EqualTo(alreadyInstalled.Value), "AlreadyInstalled の数: " + unit);
            Assert.That(h.Session.HasUnit(unit), Is.True);
            return before.Except(Installed(h)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        private static void Aside(H h, params string[] units)
        {
            foreach (var unit in units)
                Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity(unit)), Path.Combine(h.Fixture.Origin, F.Identity(unit)) + ".aside");
        }

        private static void Restore(H h, string unit)
            => Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity(unit)) + ".aside", Path.Combine(h.Fixture.Origin, F.Identity(unit)));

        // fixture の木の単位のうち installed の物（製品の検査で読む。消した単位の数え方を installed の前後の差に揃える）。
        private static string[] Installed(H h)
        {
            var cache = ContentUnitAcquisition.Inspect(h.Fixture.Store, h.Fixture.Verify("common").Index);
            return h.Fixture.Units.Select(x => x.Name).Where(cache.IsInstalled).ToArray();
        }

        private static void AssertInstalled(H h, params string[] units)
        {
            var installed = Installed(h);
            foreach (var unit in units) Assert.That(installed, Does.Contain(unit), "installed のまま: " + unit);
        }

        private static Dictionary<string, string> ReceiptTimes(H h, params string[] units)
            => units.ToDictionary(x => x, x => JsonUtility.FromJson<ContentInstallReceipt>(
                File.ReadAllText(Path.Combine(h.Fixture.UnitRoot(x), "receipt.json"))).installedUtc);

        // fixture の索引の file の単位と親から、索引の順（親 → 子、同じ深さは名前の ordinal 順）で bootstrap の外の単位を並べる（製品の型で算出しない）。
        private static string[] PrefetchOrder(H h)
        {
            var file = JsonUtility.FromJson<ContentRevisionIndexFile>(File.ReadAllText(Path.Combine(h.Fixture.Origin, F.Revision, ContentRevisionIndex.FileName)));
            var parents = file.units.ToDictionary(x => x.name, x => x.parent);
            int Depth(string name) => string.IsNullOrEmpty(parents[name]) ? 0 : 1 + Depth(parents[name]);
            return file.units.Select(x => x.name).Where(x => !Bootstrap.Contains(x))
                .OrderBy(Depth).ThenBy(x => x, StringComparer.Ordinal).ToArray();
        }

        // 容量の確保が数える cache の使用量（installed・staging・tombstone・indexes の file の和）。
        private static long CacheBytes(F f)
            => new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x => DirectoryBytes(Path.Combine(f.CacheRoot, x)));

        private static long DirectoryBytes(string root)
            => Directory.Exists(root) ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;

        // 全ての単位を取った別の fixture で、単位ごとの installed の directory の大きさを測る（install の予約と同じ bytes）。
        private static async Task<Dictionary<string, long>> InstalledSizesAsync()
        {
            var fixture = await F.CreateAsync(new[] { "u2", "u3", "u4", "u5" }, null, withPair: true);
            try { return fixture.Units.ToDictionary(x => x.Name, x => DirectoryBytes(fixture.UnitRoot(x.Name))); }
            finally { await fixture.CleanupAsync(); }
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
