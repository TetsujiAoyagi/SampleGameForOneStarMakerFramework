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
    /// 台本ごとに、配線した SceneDirector と、中核だけの駆動を同じ台本で流し、全部の観測が一致する事を見る。
    /// 中核を正解にするので、中核の規則の誤りはここでは見えない（契約の例と探索、公開の結果を見る test が見る）。
    /// </summary>
    public sealed class KernelComparisonTests
    {
        private bool _ignoredBefore;

        internal static IEnumerable<string> ScriptIds() => ComparisonCases.All().Select(s => s.Id);

        /// <summary>
        /// 台本は段を失敗させるので、その Error で test を落とさない。ログは DirectorDriver が集めて照らす。
        /// ignoreFailingMessages は test の開始で元に戻されるので、SetUp でなく test の本体から呼ぶ。
        /// </summary>
        internal static void IgnoreLogs() => LogAssert.ignoreFailingMessages = true;

        [SetUp]
        public void SetUp() => _ignoredBefore = LogAssert.ignoreFailingMessages;

        [TearDown]
        public void TearDown() => LogAssert.ignoreFailingMessages = _ignoredBefore;

        [UnityTest]
        public IEnumerator Script([ValueSource(nameof(ScriptIds))] string id) => UniTask.ToCoroutine(async () =>
        {
            IgnoreLogs();
            ComparisonScript script = ComparisonCases.ById(id);
            ComparisonTrace kernel = KernelDriver.Run(script);
            (ComparisonTrace director, string? logs) = await DirectorDriver.Run(script);
            string? why = ScriptAgreement.Check(script, kernel, director);
            Assert.That(why, Is.Null, () => why + "\nkernel\n" + kernel.Dump() + "director\n" + director.Dump());
            Assert.That(logs, Is.Null, () => logs + "\ndirector\n" + director.Dump());
        });
    }
}
