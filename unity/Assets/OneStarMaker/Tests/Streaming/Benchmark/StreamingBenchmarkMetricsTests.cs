#nullable enable

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    /// <summary>不良政策と不正な観測を、手書き列で別々に検証する。</summary>
    [TestFixture]
    public sealed class StreamingBenchmarkMetricsTests
    {
        private static StreamingBenchmarkRunner.Observation Initial(params string[] desired)
        {
            var o = new StreamingBenchmarkRunner.Observation { P = new StreamingBenchmarkRunner.Snapshot(), Q = new StreamingBenchmarkRunner.Snapshot(), Oracle = new StreamingBenchmarkOracle.Result() };
            foreach (var id in desired) { o.Oracle.Desired.Add(id); o.Oracle.Retain.Add(id); o.Oracle.DistanceSquared.Add(id, id == "A" ? 1 : 4); }
            return o;
        }
        private static StreamingBenchmarkMetrics.Result Measure(params StreamingBenchmarkRunner.Observation[] observations)
            => StreamingBenchmarkMetrics.Measure(observations, 0, 0, 2);

        [Test]
        public void F2_遠い候補の先行は有効な政策結果として1組を数える()
        {
            var o = Initial("A", "B"); o.Q.PendingAdd.Add("B"); o.Q.Adds = 1;
            var result = Measure(o);
            Assert.That(result.Valid, Is.True, result.Error); Assert.That(result.Ticks[0].IssuedAdd, Is.EquivalentTo(new[] { "B" }));
            Assert.That(result.Ticks[0].DistanceViolations, Is.EqualTo(1)); Assert.That(result.MaxUnissued, Is.EqualTo(1));
            Assert.That(result.Convergence, Is.Null); Assert.That(result.WindowComplete, Is.False);
            o.Oracle.DistanceSquared["B"] = 1;
            Assert.That(Measure(o).Ticks[0].DistanceViolations, Is.Zero, "同距離は順序違反ではない");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void AC5_duplicateの各種別は明示Failで後続を無効にする(int kind)
        {
            var first = Initial("A");
            var second = Initial("A"); second.P.Tick = second.Q.Tick = 1;
            if (kind == 0) second.Q.DuplicateAdd = 1;
            if (kind == 1) second.Q.DuplicatePendingRemove = 1;
            if (kind == 2) second.Q.DuplicateUnloadedRemove = 1;
            // 同時に別の不整合も入れ、duplicate の分類が優先されることを示す。
            second.Q.Loaded.Add("A");
            var result = Measure(first, second);
            Assert.That(result.Valid, Is.False); Assert.That(result.Duplicate, Is.True);
            Assert.That(result.InvalidTick, Is.EqualTo(1)); Assert.That(result.Ticks.Count, Is.EqualTo(1));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void AC6_不正入力は政策の失敗ではなく入力不正に分類する(int kind)
        {
            var first = Initial("A");
            if (kind == 0) first.P.Loaded.Add("A");
            if (kind == 1) first.Q.Loaded.Add("A");
            if (kind == 2) first.Q.Adds = 1;
            if (kind == 3) first.P.Tick = first.Q.Tick = 1;
            if (kind == 4) { first.P.PendingAdd.Add("A"); first.Q.PendingAdd.Clear(); }
            var result = Measure(first);
            Assert.That(result.Valid, Is.False); Assert.That(result.Duplicate, Is.False); Assert.That(result.InvalidTick, Is.Not.Null);
            Assert.That(result.Ticks, Is.Empty);
        }

        [Test]
        public void AC6_配送と次のPが食い違う列を拒む()
        {
            var first = Initial("A"); first.Q.Adds = 1; first.Q.PendingAdd.Add("A");
            var next = Initial("A"); next.P.Tick = next.Q.Tick = 1; next.P.Adds = next.Q.Adds = 1;
            next.P.Loaded.Add("A"); next.Q.Loaded.Add("A");
            var result = Measure(first, next);
            Assert.That(result.Valid, Is.False); Assert.That(result.Duplicate, Is.False); Assert.That(result.InvalidTick, Is.EqualTo(1));
        }
        private static StreamingBenchmarkRunner.Observation Next(StreamingBenchmarkRunner.Observation previous, params string[] desired)
        {
            var o = Initial(desired); var q = previous.Q; var p = o.P;
            p.Tick = o.Q.Tick = q.Tick + 1;
            p.Calls = o.Q.Calls = q.Calls; p.Adds = o.Q.Adds = q.Adds; p.Removes = o.Q.Removes = q.Removes;
            p.Loaded.UnionWith(q.Loaded); o.Q.Loaded.UnionWith(q.Loaded);
            p.PendingAdd.UnionWith(q.PendingAdd); o.Q.PendingAdd.UnionWith(q.PendingAdd);
            p.PendingRemove.UnionWith(q.PendingRemove); o.Q.PendingRemove.UnionWith(q.PendingRemove);
            return o;
        }
        private static void Deliver(StreamingBenchmarkRunner.Observation o, StreamingBenchmarkBackend.CompletionKind kind, string id)
        {
            o.Delivered.Add(new StreamingBenchmarkBackend.Completion(kind, id));
            if (kind == StreamingBenchmarkBackend.CompletionKind.Add)
            {
                o.P.PendingAdd.Remove(id); o.Q.PendingAdd.Remove(id); o.P.Loaded.Add(id); o.Q.Loaded.Add(id);
            }
            else
            {
                o.P.PendingRemove.Remove(id); o.Q.PendingRemove.Remove(id); o.P.Loaded.Remove(id); o.Q.Loaded.Remove(id);
            }
        }

        [Test]
        public void AC3_二Tick見送りと即発行を区別し発行後の観測中断も残す()
        {
            var a = Initial("A"); var b = Next(a, "A"); var c = Next(b, "A");
            c.Q.PendingAdd.Add("A"); c.Q.Adds++;
            var r = Measure(a, b, c);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.MaxUnissued, Is.EqualTo(2));
            Assert.That(r.MaxIssueWait, Is.EqualTo(2)); Assert.That(r.LoadInterrupted, Is.EqualTo(1));
            Assert.That(r.NoIssueContinuing, Is.Zero);
            var immediate = Initial("A"); immediate.Q.PendingAdd.Add("A"); immediate.Q.Adds++;
            var first = Measure(immediate);
            Assert.That(first.MaxUnissued, Is.Zero); Assert.That(first.MaxIssueWait, Is.Zero);
            Assert.That(first.LoadInterrupted, Is.EqualTo(1));
        }

        [Test]
        public void F3_未収束の窓も残留と要求を独立に合計する()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); Deliver(b, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            var c = Next(b);
            var r = StreamingBenchmarkMetrics.Measure(new[] { a, b, c }, 1, 1, 2);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.Convergence, Is.Null); Assert.That(r.WindowComplete, Is.True);
            Assert.That(r.WindowOutside, Is.EqualTo(2)); Assert.That(r.WindowPendingAdd, Is.Zero); Assert.That(r.WindowPendingRemove, Is.Zero);
            Assert.That(r.WindowAdds, Is.Zero); Assert.That(r.WindowRemoves, Is.Zero);
            Assert.That(r.HasClearWindow, Is.False);
            var issueInsideWindow = StreamingBenchmarkMetrics.Measure(new[] { a, b }, 1, 0, 1);
            Assert.That(issueInsideWindow.Valid && issueInsideWindow.WindowComplete, Is.True, issueInsideWindow.Error);
            Assert.That(issueInsideWindow.WindowPendingAdd, Is.EqualTo(1));
            Assert.That(issueInsideWindow.WindowAdds, Is.EqualTo(1));
            Assert.That(issueInsideWindow.HasClearWindow, Is.False, "pending Add and its request inside the window are failures");
            Assert.That(StreamingBenchmarkMetrics.Measure(new[] { a, b }, 1, 1, 2).WindowComplete, Is.False);
        }

        [Test]
        public void AC4_同期限のAddとRemoveはstale残留0で再入は別に記録する()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); b.Q.PendingRemove.Add("A"); b.Q.Removes++;
            var c = Next(b); Deliver(c, StreamingBenchmarkBackend.CompletionKind.Add, "A"); Deliver(c, StreamingBenchmarkBackend.CompletionKind.Remove, "A");
            var r = Measure(a, b, c);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.StaleCompleted, Is.EqualTo(1)); Assert.That(r.MaxStaleTicks, Is.Zero);
            var d = Next(b); Deliver(d, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            var e = Next(d, "A");
            var incomplete = Measure(a, b, d, e);
            Assert.That(incomplete.Valid, Is.True, incomplete.Error); Assert.That(incomplete.StaleIncomplete, Is.EqualTo(1));
            Assert.That(incomplete.StaleReentered, Is.EqualTo(1));
        }

        [Test]
        public void AC3_発行なし未達の離脱と観測中断を区別する()
        {
            var a = Initial("A"); var b = Next(a);
            var exited = Measure(a, b);
            Assert.That(exited.Valid, Is.True, exited.Error); Assert.That(exited.NoIssueExited, Is.EqualTo(1));
            Assert.That(exited.LoadUnmetExited, Is.EqualTo(1)); Assert.That(exited.LoadInterrupted, Is.Zero);
            Assert.That(exited.ContinuingIntervals, Is.Zero);
            var continuing = Measure(a);
            Assert.That(continuing.NoIssueContinuing, Is.EqualTo(1)); Assert.That(continuing.LoadInterrupted, Is.EqualTo(1));
            Assert.That(continuing.ContinuingIntervals, Is.EqualTo(1));
        }
        [Test]
        public void AC3_区間中の複数発行と開始時ロード済みの値を保持する()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); Deliver(b, StreamingBenchmarkBackend.CompletionKind.Add, "A"); b.Q.PendingRemove.Add("A"); b.Q.Removes++;
            var c = Next(b, "A");
            var d = Next(c, "A"); Deliver(d, StreamingBenchmarkBackend.CompletionKind.Remove, "A"); d.Q.PendingAdd.Add("A"); d.Q.Adds++;
            var e = Next(d, "A"); Deliver(e, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            e.Q.PendingRemove.Add("A"); e.Q.Removes++;
            var f = Next(e, "A"); Deliver(f, StreamingBenchmarkBackend.CompletionKind.Remove, "A"); f.Q.PendingAdd.Add("A"); f.Q.Adds++;
            var r = Measure(a, b, c, d, e, f);
            Assert.That(r.Valid, Is.True, r.Error);
            Assert.That(r.MaxIssueWait, Is.EqualTo(3), "再入区間の二回目の Add は開始から 3 Tick");
            Assert.That(r.MaxLoadWait, Is.Zero, "再入時 P が loaded なので初回ロード待ちは 0");
            Assert.That(r.Ticks[3].IssuedAdd, Is.EquivalentTo(new[] { "A" }));
            Assert.That(r.Ticks[5].IssuedAdd, Is.EquivalentTo(new[] { "A" }));
            Assert.That(r.NoIssueContinuing, Is.Zero);
        }

        [Test]
        public void AC3_ロード済みで再入し発行せず離脱すれば発行不要となる()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); Deliver(b, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            var c = Next(b, "A"); var d = Next(c);
            var r = Measure(a, b, c, d);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.NoIssueNeeded, Is.EqualTo(1));
            Assert.That(r.LoadUnmetExited, Is.EqualTo(1)); Assert.That(r.LoadInterrupted, Is.Zero);
            Assert.That(r.ContinuingIntervals, Is.Zero);
            // 離脱前で切ると、発行なし・ロード達成のまま継続する区間になり、発行不要とは確定しない。
            var open = Measure(a, b, c);
            Assert.That(open.Valid, Is.True, open.Error); Assert.That(open.ContinuingIntervals, Is.EqualTo(1));
            Assert.That(open.NoIssueContinuing, Is.EqualTo(1)); Assert.That(open.NoIssueNeeded, Is.Zero);
            Assert.That(open.LoadInterrupted, Is.Zero);
        }

        [Test]
        public void AC6_保留消失と配送の順序不整合を拒む()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a, "A"); b.Q.PendingAdd.Clear();
            Assert.That(Measure(a, b).Valid, Is.False);
            var wrong = Next(a, "A");
            wrong.Delivered.Add(new StreamingBenchmarkBackend.Completion(StreamingBenchmarkBackend.CompletionKind.Remove, "A"));
            Assert.That(Measure(a, wrong).Valid, Is.False);
        }
        [Test]
        public void AC6_同期限の配送順が逆の列は次のPが最終集合と一致しても拒む()
        {
            // Tick 0 内で Add、1 外で Remove を出し、3 で両方が届く。模型の順は Add→Remove。
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); b.Q.PendingRemove.Add("A"); b.Q.Removes++;
            var c = Next(b, "A");
            // 逆順で適用すると最後は loaded={A}・保留なしになる。その状態に合わせた次の P を手で作り、
            // 末尾の集合と累計の比較だけでは区別できない列にする。
            var reversed = Next(c, "A");
            reversed.Delivered.Add(new StreamingBenchmarkBackend.Completion(StreamingBenchmarkBackend.CompletionKind.Remove, "A"));
            reversed.Delivered.Add(new StreamingBenchmarkBackend.Completion(StreamingBenchmarkBackend.CompletionKind.Add, "A"));
            foreach (var s in new[] { reversed.P, reversed.Q })
            {
                s.PendingAdd.Clear(); s.PendingRemove.Clear(); s.Loaded.Add("A");
            }
            var rejected = StreamingBenchmarkMetrics.Measure(new[] { a, b, c, reversed }, 3, 0, 3);
            Assert.That(rejected.Valid, Is.False); Assert.That(rejected.Duplicate, Is.False);
            Assert.That(rejected.InvalidTick, Is.EqualTo(3)); Assert.That(rejected.Error, Is.EqualTo("未ロードへの Remove 配送"));
            Assert.That(rejected.Ticks.Count, Is.EqualTo(3));
            Assert.That(rejected.Convergence, Is.Null); Assert.That(rejected.WindowComplete, Is.False);
            // 同じ前半に模型の順で配送し、同 Tick に再 Add する列は合法。
            var ordered = Next(c, "A");
            Deliver(ordered, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            Deliver(ordered, StreamingBenchmarkBackend.CompletionKind.Remove, "A");
            ordered.Q.PendingAdd.Add("A"); ordered.Q.Adds++;
            var accepted = StreamingBenchmarkMetrics.Measure(new[] { a, b, c, ordered }, 3, 0, 3);
            Assert.That(accepted.Valid, Is.True, accepted.Error); Assert.That(accepted.Ticks.Count, Is.EqualTo(4));
        }

        [Test]
        public void AC6_ロード済みのidへのAdd配送を拒む()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            // ロード済みの id に新しい Add 保留がある列は模型では起きない。その配送は集合を変えないので、
            // 末尾の比較は通る。
            var b = Next(a, "A"); Deliver(b, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            b.Q.PendingAdd.Add("A"); b.Q.Adds++;
            var c = Next(b, "A"); Deliver(c, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            var r = Measure(a, b, c);
            Assert.That(r.Valid, Is.False); Assert.That(r.Duplicate, Is.False);
            Assert.That(r.InvalidTick, Is.EqualTo(1)); Assert.That(r.Error, Is.EqualTo("ロード済みへの Add 発行"));
            Assert.That(r.Ticks.Count, Is.EqualTo(1));
        }

        [Test]
        public void AC3_ロード済みRemove保留で再入した後のAdd待ちを数える()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); Deliver(b, StreamingBenchmarkBackend.CompletionKind.Add, "A"); b.Q.PendingRemove.Add("A"); b.Q.Removes++;
            var c = Next(b, "A");
            var d = Next(c, "A"); Deliver(d, StreamingBenchmarkBackend.CompletionKind.Remove, "A"); d.Q.PendingAdd.Add("A"); d.Q.Adds++;
            var r = Measure(a, b, c, d);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.MaxLoadWait, Is.Zero);
            Assert.That(r.MaxIssueWait, Is.EqualTo(1)); Assert.That(r.Ticks[3].IssuedAdd, Is.EquivalentTo(new[] { "A" }));
            Assert.That(r.LoadInterrupted, Is.Zero, "再入時のロード達成は後の Remove で消えない");
        }

        [Test]
        public void AC6_同数でも別IDの配送と重複Tickを拒む()
        {
            var a = Initial("A", "B"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var wrong = Next(a, "A", "B");
            wrong.Delivered.Add(new StreamingBenchmarkBackend.Completion(StreamingBenchmarkBackend.CompletionKind.Add, "B"));
            wrong.P.PendingAdd.Clear(); wrong.Q.PendingAdd.Clear(); wrong.P.Loaded.Add("B"); wrong.Q.Loaded.Add("B");
            var r = Measure(a, wrong);
            Assert.That(r.Valid, Is.False); Assert.That(r.InvalidTick, Is.EqualTo(1));
            var repeated = Next(a, "A", "B"); repeated.P.Tick = repeated.Q.Tick = 0;
            Assert.That(Measure(a, repeated).Valid, Is.False);
        }

        [Test]
        public void AC4_再入とRemove配送が同じTickでも再入を記録する()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); Deliver(b, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            b.Q.PendingRemove.Add("A"); b.Q.Removes++;
            var c = Next(b, "A"); Deliver(c, StreamingBenchmarkBackend.CompletionKind.Remove, "A");
            var r = Measure(a, b, c);
            Assert.That(r.Valid, Is.True, r.Error);
            Assert.That(r.StaleReentered, Is.EqualTo(1));
            Assert.That(r.StaleCompleted, Is.EqualTo(1));
            Assert.That(r.MaxStaleTicks, Is.EqualTo(1));
        }

        [Test]
        public void AC5_先行する入力不正があっても後のduplicateを優先する()
        {
            var a = Initial("A"); a.Q.Loaded.Add("A");
            var b = Next(a, "A"); b.Q.DuplicateAdd = 1;
            var r = Measure(a, b);
            Assert.That(r.Valid, Is.False); Assert.That(r.Duplicate, Is.True);
            Assert.That(r.InvalidTick, Is.EqualTo(1)); Assert.That(r.Ticks, Is.Empty);
            Assert.That(r.Error, Does.Contain("入力不正"));
        }

        [Test]
        public void AC3_見かけ上安定したPでも同Tickに要求があれば収束しない()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a, "A"); Deliver(b, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            b.Q.PendingRemove.Add("A"); b.Q.Removes++;
            var r = StreamingBenchmarkMetrics.Measure(new[] { a, b }, 1, 1, 1);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.Convergence, Is.Null);
            Assert.That(r.WindowRemoves, Is.EqualTo(1)); Assert.That(r.WindowPendingRemove, Is.EqualTo(1));
        }

        [Test]
        public void Pending検証_同Tickの同じIDは合法で別IDのRemoveは発行時に拒む()
        {
            var valid = Initial("A", "B");
            valid.Q.PendingAdd.Add("A"); valid.Q.PendingRemove.Add("A"); valid.Q.Adds++; valid.Q.Removes++;
            var accepted = StreamingBenchmarkMetrics.Measure(new[] { valid }, 0, 0, 0);
            Assert.That(accepted.Valid, Is.True, accepted.Error);
            Assert.That(accepted.WindowAdds, Is.EqualTo(1)); Assert.That(accepted.WindowRemoves, Is.EqualTo(1));
            var invalid = Initial("A", "B");
            invalid.Q.PendingAdd.Add("A"); invalid.Q.PendingRemove.Add("B"); invalid.Q.Adds++; invalid.Q.Removes++;
            var r = StreamingBenchmarkMetrics.Measure(new[] { invalid }, 0, 0, 0);
            Assert.That(r.Valid, Is.False); Assert.That(r.Duplicate, Is.False); Assert.That(r.InvalidTick, Is.EqualTo(0));
            Assert.That(r.Ticks, Is.Empty); Assert.That(r.WindowAdds, Is.Zero); Assert.That(r.WindowRemoves, Is.Zero);
            Assert.That(r.WindowComplete, Is.False);
        }

        [Test]
        public void Pending検証_既存Add保留へのRemoveと配送後の再Addは合法()
        {
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a); b.Q.PendingRemove.Add("A"); b.Q.Removes++;
            var c = Next(b); Deliver(c, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            Deliver(c, StreamingBenchmarkBackend.CompletionKind.Remove, "A"); c.Q.PendingAdd.Add("A"); c.Q.Adds++;
            var r = Measure(a, b, c);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.Ticks.Count, Is.EqualTo(3));
        }

        [Test]
        public void Pending検証_Remove先配送で旧配送検査を回避する再Addも発行時に拒む()
        {
            // 両遅延 2: 0 Add、2 Add配送とRemove、3 不正Add、4 Remove配送、5 Add配送。
            var a = Initial("A"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a);
            var c = Next(b); Deliver(c, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            c.Q.PendingRemove.Add("A"); c.Q.Removes++;
            var d = Next(c); d.Q.PendingAdd.Add("A"); d.Q.Adds++;
            var e = Next(d); Deliver(e, StreamingBenchmarkBackend.CompletionKind.Remove, "A");
            var f = Next(e); Deliver(f, StreamingBenchmarkBackend.CompletionKind.Add, "A");
            foreach (var observations in new[] { new[] { a, b, c, d }, new[] { a, b, c, d, e, f } })
            {
                var r = StreamingBenchmarkMetrics.Measure(observations, 0, 0, 5);
                Assert.That(r.Valid, Is.False); Assert.That(r.Duplicate, Is.False); Assert.That(r.InvalidTick, Is.EqualTo(3));
                Assert.That(r.Error, Is.EqualTo("ロード済みへの Add 発行")); Assert.That(r.Ticks.Count, Is.EqualTo(3));
                Assert.That(r.WindowAdds, Is.EqualTo(1)); Assert.That(r.WindowRemoves, Is.EqualTo(1));
                Assert.That(r.WindowComplete, Is.False);
            }
        }

        [Test]
        public void Pending検証_同Tickと後続のduplicateが優先し診断は不正前まで()
        {
            var a = Initial("A", "B"); a.Q.PendingAdd.Add("A"); a.Q.Adds++;
            var b = Next(a, "A", "B"); b.Q.PendingRemove.Add("B"); b.Q.Removes++;
            b.Q.DuplicateAdd = 1;
            var same = Measure(a, b);
            Assert.That(same.Duplicate, Is.True); Assert.That(same.InvalidTick, Is.EqualTo(1));
            Assert.That(same.Error, Is.EqualTo("duplicate")); Assert.That(same.Ticks.Count, Is.EqualTo(1));
            Assert.That(same.WindowAdds, Is.EqualTo(1)); Assert.That(same.WindowComplete, Is.False);
            b.Q.DuplicateAdd = 0;
            var c = Next(b); c.Q.DuplicateAdd = 1;
            var later = Measure(a, b, c);
            Assert.That(later.Valid, Is.False); Assert.That(later.Duplicate, Is.True); Assert.That(later.InvalidTick, Is.EqualTo(2));
            Assert.That(later.Error, Does.Contain("Tick 1")); Assert.That(later.Ticks.Count, Is.EqualTo(1));
            Assert.That(later.WindowAdds, Is.EqualTo(1)); Assert.That(later.WindowRemoves, Is.Zero);
            Assert.That(later.WindowComplete, Is.False);
        }

    }
}
