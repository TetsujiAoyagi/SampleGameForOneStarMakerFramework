#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>
    /// 比べる道具の自己検査（HANDOFF §2.2 の AC-4）。各 test は K1B-SELF &lt;id&gt; PASS / FAIL の行を出し、FAIL なら test も落とす
    /// （自己検査の不成立は道具の不成立）。
    /// </summary>
    public sealed class KernelComparisonSelfTests
    {
        private bool _ignoredBefore;

        internal static IEnumerable<string> ScriptIds() => KernelComparisonTests.ScriptIds();

        internal static IEnumerable<string> GoldenIds() => ComparisonCases.Golden().Select(g => g.Id);

        private bool _changed;

        /// <summary>test の中で立てた log の無視を戻す（KernelComparisonTests.IgnoreLogs）。</summary>
        [TearDown]
        public void TearDown()
        {
            if (_changed)
            {
                LogAssert.ignoreFailingMessages = _ignoredBefore;
                _changed = false;
            }
        }

        private static void Report(string id, string? failure)
        {
            TestContext.Out.WriteLine("K1B-SELF " + id + (failure == null ? " PASS" : " FAIL " + failure));
            Assert.That(failure, Is.Null, id);
        }

        /// <summary>(1) 決定性と (2) frame の待ち: 2 回流して同じ、静まりの Q を 12 にして同じ。(4) の Director どうしの自己比較も見る。</summary>
        [UnityTest]
        public IEnumerator Determinism([ValueSource(nameof(ScriptIds))] string id) => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            ComparisonScript script = ComparisonCases.ById(id);
            (ComparisonTrace first, _, _) = await DirectorDriver.Run(script);
            (ComparisonTrace second, _, _) = await DirectorDriver.Run(script);
            (ComparisonTrace slow, _, _) = await DirectorDriver.Run(script, 12);
            Report("deterministic:" + id, first.SameAs(second) ? null : "2 回の観測が違う\n" + first.Dump() + "---\n" + second.Dump());
            Report("frames_q12:" + id, first.SameAs(slow) ? null : "Q=12 の観測が違う\n" + first.Dump() + "---\n" + slow.Dump());
            // Q5 の名指しを決める観測（合否に使わない）: 静まりの Q を 1 にした時に観測が変わる台本か。
            (ComparisonTrace fast, _, _) = await DirectorDriver.Run(script, 1);
            TestContext.Out.WriteLine("K1B-Q1 " + id + (first.SameAs(fast) ? " SAME" : " DIFF"));
            Report("self_compare_director:" + id, SelfCompare(first, second, script.Reach));
            ComparisonTrace k1 = KernelDriver.Run(script);
            ComparisonTrace k2 = KernelDriver.Run(script);
            Report("self_compare_kernel:" + id, k1.SameAs(k2) ? SelfCompare(k1, k2, script.Reach) : "既定の中核の 2 回の観測が違う");
            await KernelComparisonTests.DrainLogs();
        });

        /// <summary>(4) 違いを作らない: 届いた自己比較は全部の種類で MATCH、両方が届かなければ UNVERIFIED。</summary>
        private static string? SelfCompare(ComparisonTrace a, ComparisonTrace b, int reach)
        {
            bool reached = a.Reached > reach;
            foreach (KindAnswer x in TraceComparer.Compare(a, b, reach))
            {
                ComparisonVerdict want = reached ? ComparisonVerdict.Match : ComparisonVerdict.Unverified;
                if (x.Verdict != want) return TraceComparer.Line("self", "self", x);
            }

            return null;
        }

        /// <summary>(3) 見逃さない: Director の写しに種類ごとに 1 つ違いを入れ、比べる関数がその種類・その歩で MISMATCH を出す。</summary>
        [UnityTest]
        public IEnumerator Detects() => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            var traces = new Dictionary<string, ComparisonTrace>();
            foreach (string id in new[] { "single_lifecycle", "load_failure_then_release_failure", "required_stabled_awaits_own_removal",
                         "preload_cancel_runs_cleanup" })
            {
                traces[id] = (await DirectorDriver.Run(ComparisonCases.ById(id))).Trace;
            }

            var failures = new List<string>();
            foreach (DiffInjection d in DiffInjection.All())
            {
                ComparisonTrace original = traces[d.ScriptId];
                string? why = d.Check(original);
                TestContext.Out.WriteLine("K1B-SELF " + d.Id + (why == null ? " PASS" : " FAIL " + why));
                if (why != null) failures.Add(d.Id + ": " + why);
            }

            Assert.That(failures, Is.Empty);
            await KernelComparisonTests.DrainLogs();
        });

        /// <summary>(6) 未到達: 両方の系が到達点の前で出せなくなった組は MATCH でなく UNVERIFIED。</summary>
        [UnityTest]
        public IEnumerator Unverified() => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            var script = new ComparisonScript("self_unverified", ScriptText.Defs("A"),
                ScriptText.Steps(ScriptStep.Add("A"), ScriptStep.Complete("A#0", Runtime.SceneSystem.Kernel.KernelStage.LogicExit),
                    ScriptStep.Flow), 2, false, "");
            ComparisonTrace director = (await DirectorDriver.Run(script)).Trace;
            ComparisonTrace kernel = KernelDriver.Run(script);
            string? why = director.Truncated && kernel.Truncated
                ? TraceComparer.Compare(kernel, director, script.Reach).Where(a => a.Verdict != ComparisonVerdict.Unverified)
                    .Select(a => TraceComparer.Line(script.Id, "self", a)).FirstOrDefault()
                : "両方の系が打ち切られていない";
            Report("unverified", why);
            await KernelComparisonTests.DrainLogs();
        });

        /// <summary>(7) 名付け: scope を作らずに終わる世代の後の同じ名前の世代。A#0 は scope なし、A#1 は scope あり。</summary>
        [UnityTest]
        public IEnumerator Naming() => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            ComparisonTrace t = (await DirectorDriver.Run(ComparisonCases.ById("scopeless_generation_then_next"))).Trace;
            List<string> life = t.Flatten(TraceKind.Lifecycle);
            string? why = life.Contains("A#0:scope") ? "A#0 に scope が在る: " + string.Join(", ", life)
                : !life.Contains("A#1:scope") ? "A#1 に scope が無い: " + string.Join(", ", life)
                : !life.Contains("A#1:ready") ? "A#1 が Ready に届かない: " + string.Join(", ", life)
                : null;
            Report("naming", why);
            await KernelComparisonTests.DrainLogs();
        });

        /// <summary>
        /// Q5 の名指し（HANDOFF §6）: 静まりの Q を 1 にすると観測が変わる台本 single_lifecycle を、既定の Q と Q=12 で流して同じ。
        /// 既定の Q が 1 に縮むと、この台本の既定の観測が Q=12 と違い FAIL になる。
        /// </summary>
        [UnityTest]
        public IEnumerator FramesDefaultVs12() => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            ComparisonScript script = ComparisonCases.ById("single_lifecycle");
            (ComparisonTrace byDefault, _, _) = await DirectorDriver.Run(script);
            (ComparisonTrace slow, _, _) = await DirectorDriver.Run(script, 12);
            Report("frames_default_vs_12", byDefault.SameAs(slow) ? null : "既定の Q と Q=12 の観測が違う\n" + byDefault.Dump() + "---\n" + slow.Dump());
            await KernelComparisonTests.DrainLogs();
        });

        /// <summary>(8) drain の待つ相手（today の変種の中核だけで流す。KernelSelfChecks.DrainWaitsForSubtree）。</summary>
        [Test]
        public void DrainWaitsForSubtree() => Report("drain_waits_for_subtree", KernelSelfChecks.DrainWaitsForSubtree());

        /// <summary>行の記号 Δ1.c を、必須の子が親を待った時だけ記録する（KernelSelfChecks.RowDelta1cOnlyForParentWait）。</summary>
        [Test]
        public void RowDelta1cOnlyForParentWait() => Report("row_delta1c_only_for_parent_wait", KernelSelfChecks.RowDelta1cOnlyForParentWait());

        /// <summary>(5) 写しの正しさ（golden）。</summary>
        [UnityTest]
        public IEnumerator Golden([ValueSource(nameof(GoldenIds))] string id) => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            GoldenCase g = ComparisonCases.Golden().First(x => x.Id == id);
            (ComparisonTrace trace, _, _) = await DirectorDriver.Run(ComparisonCases.ById(g.ScriptId));
            string? why = g.Check(trace);
            Report(g.Id, why == null ? null : why + "\n" + trace.Dump());
            await KernelComparisonTests.DrainLogs();
        });
    }
}
