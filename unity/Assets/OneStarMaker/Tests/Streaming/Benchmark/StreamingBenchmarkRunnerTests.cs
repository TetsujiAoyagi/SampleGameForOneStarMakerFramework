#nullable enable

using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    /// <summary>期待値は模型や Oracle から生成せず、手表の定数と照合する。</summary>
    [TestFixture]
    public sealed class StreamingBenchmarkRunnerTests
    {
        private static StreamingCandidateSet Candidates(params (string id, float x, float z)[] entries)
        {
            var list = new List<StreamingCandidate>();
            foreach (var entry in entries)
                list.Add(new StreamingCandidate(entry.id, new Bounds(new Vector3(entry.x, 0, entry.z), Vector3.one)));
            return new StreamingCandidateSet(list);
        }
        private static readonly Vector3[] Inside = { Vector3.zero };
        private static readonly Vector3[] Outside = { new Vector3(20, 0, 0) };
        private static void State(StreamingBenchmarkRunner.Snapshot s, string[] loaded, string[] add, string[] remove, long adds, long removes)
        {
            Assert.That(s.Loaded, Is.EquivalentTo(loaded), $"Tick {s.Tick}: loaded の ID");
            Assert.That(s.PendingAdd, Is.EquivalentTo(add), $"Tick {s.Tick}: Add pending の ID");
            Assert.That(s.PendingRemove, Is.EquivalentTo(remove), $"Tick {s.Tick}: Remove pending の ID");
            Assert.That(s.Adds, Is.EqualTo(adds), $"Tick {s.Tick}: Add 累計");
            Assert.That(s.Removes, Is.EqualTo(removes), $"Tick {s.Tick}: Remove 累計");
            Assert.That(s.DuplicateAdd + s.DuplicatePendingRemove + s.DuplicateUnloadedRemove, Is.Zero, $"Tick {s.Tick}: duplicate");
        }
        // P/Q の照合は模型の状態を見るだけで、差分から復元した発行 ID の種別や向きの誤りは通る。
        // Metrics の復元結果を、手表の要求列と Tick ごとに別に照合する。
        private static void Requests(StreamingBenchmarkMetrics.TickResult t, string[] issuedAdd, string[] issuedRemove, long adds, long removes)
        {
            Assert.That(t.IssuedAdd, Is.EquivalentTo(issuedAdd), $"Tick {t.Tick}: 発行した Add の ID");
            Assert.That(t.IssuedRemove, Is.EquivalentTo(issuedRemove), $"Tick {t.Tick}: 発行した Remove の ID");
            Assert.That(t.Adds, Is.EqualTo(adds), $"Tick {t.Tick}: Add 要求数");
            Assert.That(t.Removes, Is.EqualTo(removes), $"Tick {t.Tick}: Remove 要求数");
        }
        // 手表の配送列と集合は 1 Tick に 1 要素ずつ書き、行数が観測の Tick 数と違えば失敗させる。
        // 別の id が同じ Tick に届く順は Controller の契約ではないので問わない。
        // 同じ id の Add→Remove の順は各 test で別に照合する。
        private static void Deliveries(IReadOnlyList<StreamingBenchmarkRunner.Observation> o, params string[][] expected)
        {
            Assert.That(o.Count, Is.EqualTo(expected.Length), "配送の手表の行数");
            for (var i = 0; i < expected.Length; i++)
                Assert.That(Delivered(o[i]), Is.EquivalentTo(expected[i]), $"Tick {i}: 配送");
        }
        private static string[] Delivered(StreamingBenchmarkRunner.Observation o)
            => o.Delivered.ConvertAll(x => x.ToString()).ToArray();
        // 使う列はどれも候補が load と unload の間に入らないので、desired と retain は同じ集合になる。
        private static void Sets(IReadOnlyList<StreamingBenchmarkRunner.Observation> o, params string[][] expected)
        {
            Assert.That(o.Count, Is.EqualTo(expected.Length), "集合の手表の行数");
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.That(o[i].Oracle.Desired, Is.EquivalentTo(expected[i]), $"Tick {i}: desired");
                Assert.That(o[i].Oracle.Retain, Is.EquivalentTo(expected[i]), $"Tick {i}: retain");
            }
        }
        private static void Counts(StreamingBenchmarkMetrics.TickResult t, int backlog, int pendingAdd, int pendingRemove)
        {
            Assert.That(t.Calls, Is.EqualTo(2), $"Tick {t.Tick}: IsLoaded の回数");
            Assert.That(t.Backlog, Is.EqualTo(backlog), $"Tick {t.Tick}: backlog");
            Assert.That(t.PendingAdd, Is.EqualTo(pendingAdd), $"Tick {t.Tick}: Add pending 数");
            Assert.That(t.PendingRemove, Is.EqualTo(pendingRemove), $"Tick {t.Tick}: Remove pending 数");
            Assert.That(t.DistanceViolations, Is.Zero, $"Tick {t.Tick}: 距離順違反");
        }
        private static readonly string[] Empty = Array.Empty<string>();
        private static readonly string[] A = { "A" };
        private static readonly string[] B = { "B" };
        private static readonly string[] AB = { "A", "B" };
        private static readonly string[] AddA = { "Add:A" };
        private static readonly string[] AddB = { "Add:B" };
        private static readonly string[] RemoveA = { "Remove:A" };
        private static readonly string[] AddThenRemoveA = { "Add:A", "Remove:A" };

        [Test]
        public void AC1_配送後の状態と要求を実Controllerで観測する()
        {
            var runner = new StreamingBenchmarkRunner(Candidates(("A", 0, 0)), new StreamingPolicySettings(2, 3, 1), 3, 1);
            var observations = new List<StreamingBenchmarkRunner.Observation>();
            for (var i = 0; i <= 4; i++) observations.Add(runner.Tick(i < 3 ? Inside : Outside));
            State(observations[0].P, Empty, Empty, Empty, 0, 0); State(observations[0].Q, Empty, A, Empty, 1, 0);
            for (var i = 1; i <= 2; i++) { State(observations[i].P, Empty, A, Empty, 1, 0); State(observations[i].Q, Empty, A, Empty, 1, 0); }
            State(observations[3].P, A, Empty, Empty, 1, 0); State(observations[3].Q, A, Empty, A, 1, 1);
            State(observations[4].P, Empty, Empty, Empty, 1, 1); State(observations[4].Q, Empty, Empty, Empty, 1, 1);
            Deliveries(observations, Empty, Empty, Empty, AddA, RemoveA);
            Sets(observations, A, A, A, Empty, Empty);
            var result = StreamingBenchmarkMetrics.Measure(observations, 3, 3, 4);
            Assert.That(result.Valid, Is.True, result.Error);
            Assert.That(result.Ticks.Count, Is.EqualTo(5));
            Requests(result.Ticks[0], A, Empty, 1, 0);
            for (var i = 1; i <= 2; i++) Requests(result.Ticks[i], Empty, Empty, 0, 0);
            Requests(result.Ticks[3], Empty, A, 0, 1);
            Requests(result.Ticks[4], Empty, Empty, 0, 0);
            Assert.That(result.StaleCompleted, Is.EqualTo(1)); Assert.That(result.MaxStaleTicks, Is.EqualTo(1));
            Assert.That(result.Convergence, Is.EqualTo(1));
        }

        [Test]
        public void AC1_F3_同期限配送後の枠解放と再Addを観測する()
        {
            var runner = new StreamingBenchmarkRunner(Candidates(("A", 0, 0)), new StreamingPolicySettings(2, 3, 1), 3, 1);
            var observations = new List<StreamingBenchmarkRunner.Observation>();
            for (var i = 0; i <= 6; i++) observations.Add(runner.Tick(i == 1 ? Outside : Inside));
            State(observations[0].P, Empty, Empty, Empty, 0, 0); State(observations[0].Q, Empty, A, Empty, 1, 0);
            State(observations[1].P, Empty, A, Empty, 1, 0); State(observations[1].Q, Empty, A, A, 1, 1);
            State(observations[2].P, Empty, A, A, 1, 1); State(observations[2].Q, Empty, A, A, 1, 1);
            State(observations[3].P, Empty, Empty, Empty, 1, 1); State(observations[3].Q, Empty, A, Empty, 2, 1);
            State(observations[4].P, Empty, A, Empty, 2, 1); State(observations[4].Q, Empty, A, Empty, 2, 1);
            State(observations[5].P, Empty, A, Empty, 2, 1); State(observations[5].Q, Empty, A, Empty, 2, 1);
            State(observations[6].P, A, Empty, Empty, 2, 1); State(observations[6].Q, A, Empty, Empty, 2, 1);
            Deliveries(observations, Empty, Empty, Empty, AddThenRemoveA, Empty, Empty, AddA);
            Assert.That(Delivered(observations[3]), Is.EqualTo(AddThenRemoveA), "同期限は Add→Remove の順");
            Sets(observations, A, Empty, A, A, A, A, A);
            var result = StreamingBenchmarkMetrics.Measure(observations, 2, 2, 6);
            Assert.That(result.Valid, Is.True, result.Error); Assert.That(result.MaxIssueWait, Is.EqualTo(1));
            Assert.That(result.MaxLoadWait, Is.EqualTo(4)); Assert.That(result.Convergence, Is.EqualTo(4));
            Assert.That(result.Ticks.Count, Is.EqualTo(7));
            Requests(result.Ticks[0], A, Empty, 1, 0);
            Requests(result.Ticks[1], Empty, A, 0, 1);
            Requests(result.Ticks[2], Empty, Empty, 0, 0);
            Requests(result.Ticks[3], A, Empty, 1, 0);
            for (var i = 4; i <= 6; i++) Requests(result.Ticks[i], Empty, Empty, 0, 0);
            // Tick 2 からの区間は発行もロードも達成して継続するので、未達・未発行の件数には現れない。
            Assert.That(result.ContinuingIntervals, Is.EqualTo(1));
            Assert.That(result.NoIssueContinuing, Is.Zero); Assert.That(result.LoadInterrupted, Is.Zero);
            Assert.That(result.LoadUnmetExited, Is.EqualTo(1));
        }

        [Test]
        public void AC2_非対称座標と複数注視点の境界を独立に計算する()
        {
            // 最後の 3 件は二乗距離 29 / 36 / 37。load 5 の外で unload 6 の内、unload の境界上
            // (2 つ目の注視点からのみ)、unload の外を分け、retain の半径と比較の取り違えを検出する。
            var candidates = Candidates(("inside", 1, 1), ("edge", 3, 4), ("other", 12, 0), ("outside", 30, 0), ("tie", -3, -4),
                ("retainOnly", -5, 2), ("retainEdge", 10, 6), ("beyondRetain", -6, 1));
            var result = StreamingBenchmarkOracle.Calculate(candidates, new[] { new Vector3(0, 100, 0), new Vector3(10, -50, 0) }, 5, 6);
            Assert.That(result.Desired, Is.EquivalentTo(new[] { "inside", "edge", "other", "tie" }));
            Assert.That(result.Retain, Is.EquivalentTo(new[] { "inside", "edge", "other", "tie", "retainOnly", "retainEdge" }));
            Assert.That(result.DistanceSquared["edge"], Is.EqualTo(25)); Assert.That(result.DistanceSquared["tie"], Is.EqualTo(25));
            Assert.That(result.DistanceSquared["other"], Is.EqualTo(4));
            Assert.That(result.DistanceSquared["retainOnly"], Is.EqualTo(29));
            Assert.That(result.DistanceSquared["retainEdge"], Is.EqualTo(36));
            Assert.That(result.DistanceSquared["beyondRetain"], Is.EqualTo(37));
            var flat = StreamingBenchmarkOracle.Calculate(candidates, new[] { Vector3.zero, new Vector3(10, 0, 0) }, 5, 6);
            Assert.That(flat.Desired, Is.EquivalentTo(result.Desired), "Y を変えても集合は変わらない");
            Assert.That(flat.Retain, Is.EquivalentTo(result.Retain), "Y を変えても retain は変わらない");
            Assert.That(flat.DistanceSquared["other"], Is.EqualTo(result.DistanceSquared["other"]));
            var empty = StreamingBenchmarkOracle.Calculate(candidates, new[] { new Vector3(100, 0, 100) }, 5, 6);
            Assert.That(empty.Desired, Is.Empty); Assert.That(empty.Retain, Is.Empty);
            // 境界を除く実装と、最初の focus だけを見る実装の両方がこの固定期待を満たせない。
            Assert.That(result.Desired, Is.Not.EquivalentTo(new[] { "inside", "other" }), "境界を除外する誤りを検出する");
            Assert.That(result.Desired, Is.Not.EquivalentTo(new[] { "inside", "edge", "tie" }), "最初の focus のみを使う誤りを検出する");
        }

        [Test]
        public void F1_各時点の集合と件数と収束を照合する()
        {
            var runner = new StreamingBenchmarkRunner(Candidates(("A", 0, 0), ("B", 1, 0)), new StreamingPolicySettings(2, 3, 1), 1, 1);
            var o = new[] { runner.Tick(Inside), runner.Tick(Inside), runner.Tick(Inside) };
            State(o[0].P, Empty, Empty, Empty, 0, 0); State(o[0].Q, Empty, A, Empty, 1, 0);
            State(o[1].P, A, Empty, Empty, 1, 0); State(o[1].Q, A, B, Empty, 2, 0);
            State(o[2].P, AB, Empty, Empty, 2, 0); State(o[2].Q, AB, Empty, Empty, 2, 0);
            Deliveries(o, Empty, AddA, AddB);
            Sets(o, AB, AB, AB);
            var result = StreamingBenchmarkMetrics.Measure(o, 0, 0, 2);
            Assert.That(result.Valid, Is.True, result.Error);
            Assert.That(result.Ticks[0].IssuedAdd, Is.EquivalentTo(A)); Assert.That(result.Ticks[1].IssuedAdd, Is.EquivalentTo(B));
            Assert.That(result.Ticks[2].IssuedAdd, Is.Empty);
            Assert.That(result.Ticks.ConvertAll(x => x.Calls), Is.EqualTo(new long[] { 2, 2, 2 }));
            Assert.That(result.Ticks.ConvertAll(x => x.Backlog), Is.EqualTo(new[] { 1, 0, 0 }));
            Assert.That(result.MaxPendingAdd, Is.EqualTo(1)); Assert.That(result.MaxIssueWait, Is.EqualTo(1));
            Assert.That(result.MaxLoadWait, Is.EqualTo(2)); Assert.That(result.Convergence, Is.EqualTo(2));
            // 同じ列を途中で切り、A の即時発行 0 / 初回ロード 1 と
            // B の発行 1 / 初回ロード 2 を、集計器の自己比較ではなく定数で確かめる。
            var atZero = StreamingBenchmarkMetrics.Measure(new[] { o[0] }, 0, 0, 0);
            var atOne = StreamingBenchmarkMetrics.Measure(new[] { o[0], o[1] }, 0, 0, 1);
            Assert.That(atZero.MaxIssueWait, Is.Zero); Assert.That(atZero.LoadInterrupted, Is.EqualTo(2));
            Assert.That(atOne.MaxIssueWait, Is.EqualTo(1)); Assert.That(atOne.MaxLoadWait, Is.EqualTo(1));
            Assert.That(atOne.LoadInterrupted, Is.EqualTo(1));
            // A/B の区間はどの切り口でも継続中。発行・ロードの達成が進んでも件数は変わらない。
            Assert.That(atZero.ContinuingIntervals, Is.EqualTo(2)); Assert.That(atOne.ContinuingIntervals, Is.EqualTo(2));
            Assert.That(result.ContinuingIntervals, Is.EqualTo(2));
            Assert.That(result.WindowComplete, Is.True); Assert.That(result.WindowAdds, Is.EqualTo(2));
            Assert.That(result.WindowPendingAdd, Is.EqualTo(2)); Assert.That(result.WindowOutside, Is.Zero);
            var again = StreamingBenchmarkMetrics.Measure(o, 0, 0, 2);
            Assert.That(again.MaxIssueWait, Is.EqualTo(1)); Assert.That(again.Ticks[1].IssuedAdd, Is.EquivalentTo(B));
        }
        [Test]
        public void B4_Remove保留中の再入から上界以内に収束する()
        {
            var runner = new StreamingBenchmarkRunner(Candidates(("A", 0, 0), ("B", 1, 0)), new StreamingPolicySettings(2, 3, 1), 2, 2);
            var o = new List<StreamingBenchmarkRunner.Observation>();
            for (var i = 0; i <= 11; i++) o.Add(runner.Tick(i == 5 ? Outside : Inside));
            State(o[0].P, Empty, Empty, Empty, 0, 0); State(o[0].Q, Empty, A, Empty, 1, 0);
            State(o[1].P, Empty, A, Empty, 1, 0); State(o[1].Q, Empty, A, Empty, 1, 0);
            State(o[2].P, A, Empty, Empty, 1, 0); State(o[2].Q, A, B, Empty, 2, 0);
            State(o[3].P, A, B, Empty, 2, 0); State(o[3].Q, A, B, Empty, 2, 0);
            State(o[4].P, AB, Empty, Empty, 2, 0); State(o[4].Q, AB, Empty, Empty, 2, 0);
            State(o[5].P, AB, Empty, Empty, 2, 0); State(o[5].Q, AB, Empty, AB, 2, 2);
            State(o[6].P, AB, Empty, AB, 2, 2); State(o[6].Q, AB, Empty, AB, 2, 2);
            State(o[7].P, Empty, Empty, Empty, 2, 2); State(o[7].Q, Empty, A, Empty, 3, 2);
            State(o[8].P, Empty, A, Empty, 3, 2); State(o[8].Q, Empty, A, Empty, 3, 2);
            State(o[9].P, A, Empty, Empty, 3, 2); State(o[9].Q, A, B, Empty, 4, 2);
            State(o[10].P, A, B, Empty, 4, 2); State(o[10].Q, A, B, Empty, 4, 2);
            State(o[11].P, AB, Empty, Empty, 4, 2); State(o[11].Q, AB, Empty, Empty, 4, 2);
            Deliveries(o, Empty, Empty, AddA, Empty, AddB, Empty, Empty,
                new[] { "Remove:A", "Remove:B" }, Empty, AddA, Empty, AddB);
            Sets(o, AB, AB, AB, AB, AB, Empty, AB, AB, AB, AB, AB, AB);
            // s=6 の P は desired の A/B がともに Remove 保留なので need=2。
            // M=1、A=R=2 より D=2、上界は D + ceil(2/1)*A = 6。
            var r = StreamingBenchmarkMetrics.Measure(o, 6, 6, 11);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.Convergence, Is.EqualTo(5));
            Assert.That(r.Convergence, Is.LessThanOrEqualTo(6));
            Assert.That(r.Ticks.Count, Is.EqualTo(12));
            Requests(r.Ticks[0], A, Empty, 1, 0); Counts(r.Ticks[0], 1, 1, 0);
            Requests(r.Ticks[1], Empty, Empty, 0, 0); Counts(r.Ticks[1], 1, 1, 0);
            Requests(r.Ticks[2], B, Empty, 1, 0); Counts(r.Ticks[2], 0, 1, 0);
            Requests(r.Ticks[3], Empty, Empty, 0, 0); Counts(r.Ticks[3], 0, 1, 0);
            Requests(r.Ticks[4], Empty, Empty, 0, 0); Counts(r.Ticks[4], 0, 0, 0);
            Requests(r.Ticks[5], Empty, AB, 0, 2); Counts(r.Ticks[5], 0, 0, 2);
            Requests(r.Ticks[6], Empty, Empty, 0, 0); Counts(r.Ticks[6], 0, 0, 2);
            Requests(r.Ticks[7], A, Empty, 1, 0); Counts(r.Ticks[7], 1, 1, 0);
            Requests(r.Ticks[8], Empty, Empty, 0, 0); Counts(r.Ticks[8], 1, 1, 0);
            Requests(r.Ticks[9], B, Empty, 1, 0); Counts(r.Ticks[9], 0, 1, 0);
            Requests(r.Ticks[10], Empty, Empty, 0, 0); Counts(r.Ticks[10], 0, 1, 0);
            Requests(r.Ticks[11], Empty, Empty, 0, 0); Counts(r.Ticks[11], 0, 0, 0);
            // 発行待ちの最大は 2 回目の区間の B（Tick 6 開始、9 発行）、
            // ロード待ちの最大は 1 回目の区間の B（Tick 0 開始、4 達成）。
            Assert.That(r.MaxPendingAdd, Is.EqualTo(1)); Assert.That(r.MaxUnissued, Is.EqualTo(2));
            Assert.That(r.MaxIssueWait, Is.EqualTo(3)); Assert.That(r.MaxLoadWait, Is.EqualTo(4));
            Assert.That(r.ContinuingIntervals, Is.EqualTo(2));
            Assert.That(r.NoIssueNeeded + r.NoIssueExited + r.NoIssueContinuing, Is.Zero);
            Assert.That(r.LoadUnmetExited + r.LoadInterrupted, Is.Zero);
            Assert.That(r.StaleCompleted + r.StaleIncomplete + r.StaleReentered, Is.Zero);
            Assert.That(r.MaxStaleTicks, Is.Zero);
            Assert.That(r.WindowComplete, Is.True); Assert.That(r.WindowOutside, Is.Zero);
            Assert.That(r.WindowPendingAdd, Is.EqualTo(4)); Assert.That(r.WindowPendingRemove, Is.EqualTo(2));
            Assert.That(r.WindowAdds, Is.EqualTo(2)); Assert.That(r.WindowRemoves, Is.Zero);
            // Tick 11 を停止点にすると need=0・保留なしで実収束 0。上界 D + 0 = 2 は過大評価を許す。
            var stable = StreamingBenchmarkMetrics.Measure(o, 11, 11, 11);
            Assert.That(stable.Valid, Is.True, stable.Error); Assert.That(stable.Convergence, Is.Zero);
            Assert.That(stable.Convergence, Is.LessThanOrEqualTo(2));
        }

        [Test]
        public void AC3_保留中に再入して未発行未達のまま離脱する()
        {
            var runner = new StreamingBenchmarkRunner(Candidates(("A", 0, 0)), new StreamingPolicySettings(2, 3, 1), 3, 1);
            var o = new[] { runner.Tick(Inside), runner.Tick(Outside), runner.Tick(Inside), runner.Tick(Outside) };
            State(o[0].P, Empty, Empty, Empty, 0, 0); State(o[0].Q, Empty, A, Empty, 1, 0);
            State(o[1].P, Empty, A, Empty, 1, 0); State(o[1].Q, Empty, A, A, 1, 1);
            State(o[2].P, Empty, A, A, 1, 1); State(o[2].Q, Empty, A, A, 1, 1);
            State(o[3].P, Empty, Empty, Empty, 1, 1); State(o[3].Q, Empty, Empty, Empty, 1, 1);
            Deliveries(o, Empty, Empty, Empty, AddThenRemoveA);
            Assert.That(Delivered(o[3]), Is.EqualTo(AddThenRemoveA), "同期限は Add→Remove の順");
            Sets(o, A, Empty, A, Empty);
            var r = StreamingBenchmarkMetrics.Measure(o, 3, 0, 3);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.NoIssueExited, Is.EqualTo(1));
            Assert.That(r.LoadUnmetExited, Is.EqualTo(2)); Assert.That(r.ContinuingIntervals, Is.Zero);
            Assert.That(r.StaleCompleted, Is.EqualTo(1)); Assert.That(r.MaxStaleTicks, Is.Zero);
        }
        [Test]
        public void B4_停止時に外側のAddとRemoveが同時保留でも枠の回復後に収束する()
        {
            var runner = new StreamingBenchmarkRunner(Candidates(("A", 0, 0), ("B", 10, 0)), new StreamingPolicySettings(2, 3, 1), 3, 1);
            var nearB = new[] { new Vector3(10, 0, 0) };
            var o = new List<StreamingBenchmarkRunner.Observation> { runner.Tick(Inside), runner.Tick(nearB) };
            for (var i = 2; i <= 6; i++) o.Add(runner.Tick(nearB));
            State(o[0].P, Empty, Empty, Empty, 0, 0); State(o[0].Q, Empty, A, Empty, 1, 0);
            State(o[1].P, Empty, A, Empty, 1, 0); State(o[1].Q, Empty, A, A, 1, 1);
            State(o[2].P, Empty, A, A, 1, 1); State(o[2].Q, Empty, A, A, 1, 1);
            State(o[3].P, Empty, Empty, Empty, 1, 1); State(o[3].Q, Empty, B, Empty, 2, 1);
            State(o[4].P, Empty, B, Empty, 2, 1); State(o[4].Q, Empty, B, Empty, 2, 1);
            State(o[5].P, Empty, B, Empty, 2, 1); State(o[5].Q, Empty, B, Empty, 2, 1);
            State(o[6].P, B, Empty, Empty, 2, 1); State(o[6].Q, B, Empty, Empty, 2, 1);
            Deliveries(o, Empty, Empty, Empty, AddThenRemoveA, Empty, Empty, AddB);
            Assert.That(Delivered(o[3]), Is.EqualTo(AddThenRemoveA), "同期限は Add→Remove の順");
            Sets(o, A, B, B, B, B, B, B);
            // 停止時 need=1、M=1、A=3、R=1。提案上界は 3 + 3 = 6、実測は 6-1 = 5。
            var r = StreamingBenchmarkMetrics.Measure(o, 1, 1, 6);
            Assert.That(r.Valid, Is.True, r.Error); Assert.That(r.Convergence, Is.EqualTo(5));
            Assert.That(r.Convergence, Is.LessThanOrEqualTo(6));
            Assert.That(r.Ticks.Count, Is.EqualTo(7));
            Requests(r.Ticks[0], A, Empty, 1, 0); Counts(r.Ticks[0], 0, 1, 0);
            Requests(r.Ticks[1], Empty, A, 0, 1); Counts(r.Ticks[1], 1, 1, 1);
            Requests(r.Ticks[2], Empty, Empty, 0, 0); Counts(r.Ticks[2], 1, 1, 1);
            Requests(r.Ticks[3], B, Empty, 1, 0); Counts(r.Ticks[3], 0, 1, 0);
            Requests(r.Ticks[4], Empty, Empty, 0, 0); Counts(r.Ticks[4], 0, 1, 0);
            Requests(r.Ticks[5], Empty, Empty, 0, 0); Counts(r.Ticks[5], 0, 1, 0);
            Requests(r.Ticks[6], Empty, Empty, 0, 0); Counts(r.Ticks[6], 0, 0, 0);
            // A の区間は Tick 1 の離脱で発行済み・未達。B の区間は Tick 1 開始、3 発行、6 達成。
            Assert.That(r.MaxPendingAdd, Is.EqualTo(1)); Assert.That(r.MaxUnissued, Is.EqualTo(2));
            Assert.That(r.MaxIssueWait, Is.EqualTo(2)); Assert.That(r.MaxLoadWait, Is.EqualTo(5));
            Assert.That(r.ContinuingIntervals, Is.EqualTo(1)); Assert.That(r.LoadUnmetExited, Is.EqualTo(1));
            Assert.That(r.NoIssueNeeded + r.NoIssueExited + r.NoIssueContinuing, Is.Zero);
            Assert.That(r.LoadInterrupted, Is.Zero);
            Assert.That(r.StaleCompleted, Is.EqualTo(1)); Assert.That(r.MaxStaleTicks, Is.Zero);
            Assert.That(r.StaleIncomplete + r.StaleReentered, Is.Zero);
            Assert.That(r.WindowComplete, Is.True); Assert.That(r.WindowOutside, Is.Zero);
            Assert.That(r.WindowPendingAdd, Is.EqualTo(5)); Assert.That(r.WindowPendingRemove, Is.EqualTo(2));
            Assert.That(r.WindowAdds, Is.EqualTo(1)); Assert.That(r.WindowRemoves, Is.EqualTo(1));
        }

    }
}
