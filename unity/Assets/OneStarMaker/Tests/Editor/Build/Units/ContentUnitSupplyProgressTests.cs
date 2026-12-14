#nullable enable

using System;
using System.Collections.Generic;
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
    /// 待っている事が分かる行（HANDOFF S4-3b-4 の AC3・AC4）: 要求の組の始まりの行、先読みの後ろに並んだ要求の待ちの行、取得の進みの行
    /// （届いた bytes が直前の報告より増え、前の行から 5 秒以上の時だけ）、停止の後に行を書かないこと。時計は注入して進め、時間で待たない。
    /// 期待の行は HANDOFF §5.3 の書式から書く（製品の書式の method を使わない）。
    /// </summary>
    public sealed class ContentUnitSupplyProgressTests
    {
        private const int TimeoutMs = 60000;
        private static readonly string[] Bootstrap = { "common", "boot" };
        private static readonly string[] BootOnly = { "boot" };
        private const string StartPrefix = SupplyLogCapture.Prefix + "start ";
        private const string WaitPrefix = SupplyLogCapture.Prefix + "wait ";
        private const string ProgressPrefix = SupplyLogCapture.Prefix + "progress ";
        private const string StartNote = " — 取得元が応答しない時は、要求ごとに応答 30 秒・無通信 30 秒の期限で失敗の行が出る。待てない時は Play を止めてよい。";
        private const string WaitNote = " — 要求は走っている先読みの取得の終わりを待ってから始まる。";

        [Test, Timeout(TimeoutMs)]
        public Task RequestBatch_WritesOneStartLinePerBatch() => H.WithAsync(async h =>
        {
            using var logs = new SupplyLogCapture(StartPrefix);
            h.Start(Bootstrap);

            await h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None);
            await h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None);
            await FlushAsync();

            Assert.That(h.Supply.Records.Select(x => x.Kind + ":" + string.Join(",", x.Units)), Is.EqualTo(new[] { "Request:u2", "Request:group,u1" }));
            Assert.That(logs.Lines.Select(x => x.Line), Is.EqualTo(new[]
            {
                "[ContentUnits] supply start batch=1 kind=Request units=u2 origins=o" + StartNote,
                "[ContentUnits] supply start batch=2 kind=Request units=group,u1 origins=o" + StartNote,
            }), "組ごとに 1 行");
            Assert.That(logs.Lines.Select(x => x.OnMain), Is.All.True);
        }, BootOnly);

        // 走っている先読みの仕事の後ろに 2 つの要求が並ぶ。並んだ時点で要求ごとに待ちの行が出る（P8）。まとまる（同じ単位）と分かれる（独立の単位）の
        // どちらでも、始まりの行は組ごとに 1 行。先読みの仕事の進みの行も出る。
        [TestCase(true)]
        [TestCase(false)]
        [Timeout(TimeoutMs)]
        public Task QueuedBehindPrefetch_WritesWaitLinePerRequest(bool merged) => H.WithAsync(async h =>
        {
            var clock = new ManualClock();
            using var logs = new SupplyLogCapture(StartPrefix, WaitPrefix, ProgressPrefix);
            h.Start(Bootstrap, clock: () => clock.Now);
            var gate = h.Origin.Gate(ContentOf("group"));
            ContentUnitStartup.StartPrefetch(h.Session);
            await gate.Blocked;
            clock.Advance(5000);
            var second = merged ? "u1" : "u2";
            var requests = new[]
            {
                h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask(),
                h.Supply.EnsureRegisteredAsync(second, CancellationToken.None).AsTask(),
            };
            await FlushAsync();

            Assert.That(logs.Lines.Select(x => x.Line), Is.EqualTo(new[]
            {
                "[ContentUnits] supply wait units=u1 behindPrefetch=group" + WaitNote,
                "[ContentUnits] supply wait units=" + second + " behindPrefetch=group" + WaitNote,
            }), "先読みが止まっている間に、要求ごとに待ちの行（組の番号なし）");

            gate.Release();
            await Task.WhenAll(requests);
            await h.Supply.WhenWorkerDoneAsync();
            await FlushAsync();

            var lines = logs.Lines.Select(x => x.Line).ToArray();
            Assert.That(lines.Where(x => x.StartsWith(ProgressPrefix, StringComparison.Ordinal)), Is.EqualTo(new[]
            {
                "[ContentUnits] supply progress batch=1 kind=Prefetch elapsedMs=5000 deliveredBytes=" + F.PayloadBytes("group")
                + " totalBytes=" + F.PayloadBytes("group") + " unit=1/1",
            }), "先読みの仕事の進みの行");
            var requestRecords = h.Supply.Records.Where(x => x.Kind == ContentUnitSupplyBatchKind.Request).ToArray();
            Assert.That(requestRecords.Select(x => string.Join(",", x.Units)),
                Is.EqualTo(merged ? new[] { "group,u1" } : new[] { "group,u1", "u2" }), "前提: まとまる・分かれる");
            Assert.That(lines.Where(x => x.StartsWith(StartPrefix, StringComparison.Ordinal)),
                Is.EqualTo(requestRecords.Select(x => "[ContentUnits] supply start batch=" + x.Number + " kind=Request units=" + string.Join(",", x.Units)
                                                       + " origins=o" + StartNote)), "始まりの行は組ごとに 1 行");
        }, BootOnly);

        // u2（10 bytes）を 3 bytes ずつ渡す。o1 は 4 回目の読みで切れ、o2 へ切り替わって 0 から数え直す。
        // 進みの行は直前の報告より増えた報告で、前の行（初めは取得の始まり）から 5 秒以上の時だけ（P5）。
        [Test, Timeout(TimeoutMs)]
        public Task ProgressLine_OnlyOnIncreaseAfterFiveSeconds() => H.WithAsync(async h =>
        {
            var clock = new ManualClock();
            using var logs = new SupplyLogCapture(ProgressPrefix);
            var a = new StagedPayload(3, failAtRead: 4);
            var b = new StagedPayload(3);
            var o1 = new ScriptedUnitOrigin(ContentOrigins.Directory("o1", h.Fixture.Origin));
            var o2 = new ScriptedUnitOrigin(ContentOrigins.Directory("o2", h.Fixture.Origin));
            o1.Staged[F.Identity("u2")] = a;
            o2.Staged[F.Identity("u2")] = b;
            Assert.That(F.PayloadBytes("u2"), Is.EqualTo(10), "前提: 3 bytes ずつ 3・6・9・10");
            h.Start(Bootstrap, clock: () => clock.Now, origins: new IContentOrigin[] { o1, o2 });
            try
            {
                var request = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();

                await a.Entered(0);
                clock.Advance(6000);
                a.Allow(0);
                await a.Entered(1);
                await FlushAsync();
                Assert.That(logs.Lines, Is.Empty, "file を開いた時の 0 byte の報告は 5 秒以上たっても出ない");

                a.Allow(1);
                await a.Entered(2);
                await FlushAsync();
                Assert.That(Lines(logs), Is.EqualTo(new[] { Progress(6000, 3) }), "増えた報告で 5 秒以上");

                clock.Advance(4900);
                a.Allow(2);
                await a.Entered(3);
                await FlushAsync();
                Assert.That(Lines(logs), Has.Length.EqualTo(1), "4.9 秒の増えた報告では出ない");

                clock.Advance(100);
                a.Allow(3);
                await a.Entered(4);
                await FlushAsync();
                Assert.That(Lines(logs).Last(), Is.EqualTo(Progress(11000, 9)), "前の行から 5 秒で出る");

                // o1 が切れて o2 へ切り替わる。数は 0 から数え直し、切り替えた後に増えた報告から数える。
                a.Allow(4);
                await b.Entered(0);
                b.Allow(0);
                await b.Entered(1);
                await FlushAsync();
                Assert.That(Lines(logs), Has.Length.EqualTo(2), "切り替えの 0 の報告では出ない");
                clock.Advance(5000);
                b.Allow(1);
                await b.Entered(2);
                await FlushAsync();
                Assert.That(Lines(logs).Last(), Is.EqualTo(Progress(16000, 3)), "切り替えの後の増えた報告で出る（前の最大の 9 を超えるまで待たない）");

                // 残りの読みは時計を進めずに渡し、EOF の読みの前に 5 秒以上進める。単位の終わりの報告は同じ値なので出ない。
                b.Allow(2);
                await b.Entered(3);
                b.Allow(3);
                await b.Entered(4);
                b.Allow(4);
                await b.Entered(5);
                clock.Advance(6000);
                b.AllowAll();
                await request;
                await FlushAsync();

                Assert.That(Lines(logs), Has.Length.EqualTo(3), "同じ値の報告では出ない");
                var record = h.Supply.Records.Single();
                Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded));
                Assert.That(logs.Lines.Select(x => x.OnMain), Is.All.True);
            }
            finally
            {
                a.AllowAll();
                b.AllowAll();
            }
        }, BootOnly);

        // 長い転送（時計で 150 秒進める）は失敗にならない（I2。供給は時計で期限を作らない）。進みの行は増えるたびに 30 秒の間隔で出る。
        [Test, Timeout(TimeoutMs)]
        public Task LongTransfer_DoesNotFail() => H.WithAsync(async h =>
        {
            var clock = new ManualClock();
            using var logs = new SupplyLogCapture(ProgressPrefix);
            var staged = new StagedPayload(2);
            var origin = new ScriptedUnitOrigin(h.Origin);
            origin.Staged[F.Identity("u2")] = staged;
            h.Start(Bootstrap, clock: () => clock.Now, origins: new IContentOrigin[] { origin });
            try
            {
                var request = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
                staged.Allow(0);
                for (var step = 1; step <= 5; step++)
                {
                    await staged.Entered(step);
                    clock.Advance(30000);
                    staged.Allow(step);
                }
                staged.AllowAll();
                await request;
                await FlushAsync();

                var record = h.Supply.Records.Single();
                Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Succeeded));
                Assert.That(record.AcquireMs, Is.GreaterThanOrEqualTo(120000L), "前提: 取得の段が 120 秒より長い");
                Assert.That(Lines(logs), Is.EqualTo(Enumerable.Range(1, 5).Select(i => Progress(30000L * i, 2 * i)).ToArray()));
            }
            finally { staged.AllowAll(); }
        }, BootOnly);

        // 始まりの行と進みの行を main thread へ渡した後に供給を止め、渡した継続を停止の後に走らせても行を書かない（P6、I3）。
        [Test, Timeout(TimeoutMs)]
        public Task AfterStop_WritesNoLines() => H.WithAsync(async h =>
        {
            var clock = new ManualClock();
            using var logs = new SupplyLogCapture(StartPrefix, WaitPrefix, ProgressPrefix, ContentUnitSupplyFailureReportTests.HumanPrefix,
                SupplyLogCapture.EndPrefix);
            var saved = new List<Action>();
            var staged = new StagedPayload(3);
            var origin = new ScriptedUnitOrigin(h.Origin);
            origin.Staged[F.Identity("u2")] = staged;
            h.Start(Bootstrap, action => { lock (saved) saved.Add(action); }, clock: () => clock.Now, origins: new IContentOrigin[] { origin });
            try
            {
                var request = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
                await staged.Entered(0);
                clock.Advance(6000);
                staged.Allow(0);
                await staged.Entered(1);
                staged.Allow(1);
                await staged.Entered(2);
                lock (saved) Assert.That(saved, Has.Count.EqualTo(2), "前提: 始まりの行と進みの行を渡した");

                h.Assets.CompleteContentDirectoryPlayStop();
                await ContentUnitSupplyFailureReportTests.CatchAsync<OperationCanceledException>(request);
                staged.AllowAll();
                await h.Supply.WhenWorkerDoneAsync();
                Action[] late;
                lock (saved) late = saved.ToArray();
                foreach (var action in late) action();

                Assert.That(logs.Lines, Is.Empty, "停止の後に走った継続は書かない");
                Assert.That(h.Supply.Records.Single().State, Is.EqualTo(ContentUnitSupplyBatchState.Stopped));
            }
            finally { staged.AllowAll(); }
        }, BootOnly);

        private static string Progress(long elapsedMs, long delivered)
            => "[ContentUnits] supply progress batch=1 kind=Request elapsedMs=" + elapsedMs + " deliveredBytes=" + delivered + " totalBytes=" + F.PayloadBytes("u2")
               + " unit=1/1";

        private static string[] Lines(SupplyLogCapture logs) => logs.Lines.Select(x => x.Line).ToArray();

        private static Func<string, bool> ContentOf(string unit) => path => path == F.Identity(unit) + "/content/payload.bin";

        // main thread の context に印を渡して待つ。先に渡した行の継続（同じ context へ先に渡した物）は、印より前に走る。
        private static Task FlushAsync()
        {
            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            SynchronizationContext.Current!.Post(_ => done.TrySetResult(true), null);
            return done.Task;
        }
    }
}
