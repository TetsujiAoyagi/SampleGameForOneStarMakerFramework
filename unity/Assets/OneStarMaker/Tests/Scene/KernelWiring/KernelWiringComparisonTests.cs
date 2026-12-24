#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.KernelComparison;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>
    /// K2b の W1: 台本ごとに、既定の中核だけの駆動（左）と、中核へ配線した SceneDirector（右）を比べ、観測の種類ごとの答えの行
    /// （K2B &lt;台本&gt; wired &lt;種類&gt; MATCH / MISMATCH / UNVERIFIED）を出す。MISMATCH が在れば落ちる。
    /// OSM_SPIKE_KERNEL=default の run だけで意味を持つ（切替が無ければ、比べずに Ignore にする）。
    /// </summary>
    public sealed class KernelWiringComparisonTests
    {
        private static readonly Dictionary<string, ComparisonScript> s_scripts = ComparisonCases.All()
            .Where(s => s.GeneratedTarget == null)
            .Concat(KernelWiringGeneratedCases.All())
            .ToDictionary(s => s.Id);

        private bool _ignoredBefore;
        private bool _changed;

        internal static IEnumerable<string> ScriptIds() => s_scripts.Keys;

        [TearDown]
        public void TearDown()
        {
            if (_changed)
            {
                LogAssert.ignoreFailingMessages = _ignoredBefore;
                _changed = false;
            }
        }

        [Test]
        public void ScriptCount() => Assert.That(s_scripts.Count, Is.EqualTo(67 + 430));

        [UnityTest]
        public IEnumerator KernelWiringComparison([ValueSource(nameof(ScriptIds))] string id) => UniTask.ToCoroutine(async () =>
        {
            if (!KernelWiringSwitch.UseKernel())
            {
                Assert.Ignore("OSM_SPIKE_KERNEL=default の run だけで比べる");
            }

            KernelComparisonTests.IgnoreLogs(ref _changed, ref _ignoredBefore);
            ComparisonScript script = s_scripts[id];
            ComparisonTrace kernel = KernelDriver.Run(script);
            (ComparisonTrace director, int frames, long ms) = await DirectorDriver.Run(script);
            List<KindAnswer> answers = TraceComparer.Compare(kernel, director, script.Reach);
            var bad = new List<string>();
            foreach (KindAnswer answer in answers)
            {
                string line = TraceComparer.Line(script.Id, "wired", answer).Replace("K1B ", "K2B ");
                TestContext.Out.WriteLine(line);
                KernelWiringRecord.Write("ANSWER", script.Id, answer.Kind, answer.Verdict, kernel.Reached, director.Reached);
                if (answer.Verdict == ComparisonVerdict.Mismatch) bad.Add(line);
            }

            TestContext.Out.WriteLine("K2B-COST " + script.Id + " frames=" + frames + " ms=" + ms);
            if (bad.Count > 0)
            {
                TestContext.Out.WriteLine("K2B-DUMP " + script.Id + " kernel\n" + kernel.Dump());
                TestContext.Out.WriteLine("K2B-DUMP " + script.Id + " wired\n" + director.Dump());
            }

            await KernelComparisonTests.DrainLogs();
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        });
    }
}
