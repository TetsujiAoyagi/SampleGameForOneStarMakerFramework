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
    /// 台本ごとに、今の SceneDirector と中核（既定と変種）を同じ台本で流し、比べる組と観測の種類ごとの答えの行
    /// （K1B &lt;台本&gt; &lt;組&gt; &lt;種類&gt; MATCH / MISMATCH / UNVERIFIED）と所要の行（K1B-COST）を出す。
    /// 答えは assert にしない（このスライスの問いの答えで、受け入れ条件ではない）。失敗にするのは道具の不成立
    /// （静まらない、Instance が null の通知、adapter の例外）だけ。
    /// </summary>
    public sealed class KernelComparisonTests
    {
        private bool _ignoredBefore;

        internal static IEnumerable<string> ScriptIds() => ComparisonCases.All().Select(s => s.Id);

        private bool _changed;

        /// <summary>
        /// Director は hook の例外を error log に出す。台本は失敗を入れるので、想定外の log で test を落とさない（log は観測に入れない）。
        /// test の中で真にする（test の開始で元に戻されるので SetUp では立てない）。片付けの後に遅れて出る log も拾うため、
        /// 本体の最後に数 frame 待ってから TearDown で戻す。
        /// </summary>
        internal static void IgnoreLogs(ref bool changed, ref bool before)
        {
            if (!changed)
            {
                before = LogAssert.ignoreFailingMessages;
                changed = true;
            }

            LogAssert.ignoreFailingMessages = true;
        }

        internal static async UniTask DrainLogs()
        {
            for (int i = 0; i < 5; i++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (_changed)
            {
                LogAssert.ignoreFailingMessages = _ignoredBefore;
                _changed = false;
            }
        }

        [UnityTest]
        public IEnumerator Script([ValueSource(nameof(ScriptIds))] string id) => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            ComparisonScript script = ComparisonCases.ById(id);
            (ComparisonTrace director, int frames, long ms) = await DirectorDriver.Run(script);
            var lines = new List<string>();
            foreach (ComparisonPair pair in ComparisonPairs.For(script))
            {
                ComparisonTrace left = pair.Left(director);
                ComparisonTrace right = pair.Right(director);
                foreach (KindAnswer a in TraceComparer.Compare(left, right, script.Reach))
                {
                    lines.Add(TraceComparer.Line(script.Id, pair.Name, a));
                }
            }

            lines.Add("K1B-COST " + script.Id + " frames=" + frames + " ms=" + ms);
            // 判定 C が MISMATCH を分類する時の入力（比べた写しの全部。答えの行ではない）。
            lines.Add("K1B-DUMP " + script.Id + " director\n" + director.Dump());
            foreach (ComparisonPair pair in ComparisonPairs.For(script).Where(p => !p.Name.StartsWith("delta-")))
            {
                lines.Add("K1B-DUMP " + script.Id + " " + pair.Name + "-left\n" + pair.Left(director).Dump());
            }
            foreach (string line in lines)
            {
                TestContext.Out.WriteLine(line);
            }
            await KernelComparisonTests.DrainLogs();
        });

        /// <summary>
        /// 変種の表の行ごとの集計（AC-3 の K1B-ROW と AC-5 の (2)）。today の変種がその行の規則を使い、today と Director の
        /// 両方が到達点に届いた台本の数（scripts=）。その中で、today とその行の Δ だけを入れた変種の両方が届き、delta-&lt;Δ&gt; の組が
        /// どれかの種類で MISMATCH になった台本（EFFECTIVE）。答えの行で、assert にしない。
        /// </summary>
        [UnityTest]
        public IEnumerator RowSummary() => UniTask.ToCoroutine(async () =>
        {
            IgnoreLogs(ref _changed, ref _ignoredBefore);
            var counted = new Dictionary<string, List<string>>();
            var effective = new Dictionary<string, List<string>>();
            foreach (string row in Variants.Rows)
            {
                counted[row] = new List<string>();
                effective[row] = new List<string>();
            }

            foreach (ComparisonScript script in ComparisonCases.All())
            {
                SortedSet<string> used = ComparisonPairs.RowsUsed(script);
                if (used.Count == 0) continue;
                ComparisonTrace director = (await DirectorDriver.Run(script)).Trace;
                ComparisonTrace today = KernelDriver.Run(script, Variants.Today());
                bool bothReached = today.Reached > script.Reach && director.Reached > script.Reach;
                foreach (string row in used)
                {
                    if (!counted.ContainsKey(row) || !bothReached) continue;
                    counted[row].Add(script.Id);
                    string delta = Variants.DeltaOfRow(row);
                    if (System.Array.IndexOf(Variants.Kept, delta) >= 0) continue;
                    ComparisonTrace with = KernelDriver.Run(script, Variants.Today(delta));
                    if (with.Reached > script.Reach
                        && TraceComparer.Compare(with, today, script.Reach).Any(a => a.Verdict == ComparisonVerdict.Mismatch))
                    {
                        effective[row].Add(script.Id);
                    }
                }
            }

            foreach (string row in Variants.Rows)
            {
                TestContext.Out.WriteLine("K1B-ROW " + row + " scripts=" + counted[row].Count
                                          + (counted[row].Count > 0 ? " " + string.Join(",", counted[row]) : ""));
                foreach (string id in effective[row])
                {
                    TestContext.Out.WriteLine("K1B-ROW " + row + " EFFECTIVE " + id);
                }
            }

            await DrainLogs();
        });
    }
}
