#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>比べる道具の自己検査。落ちたら、台本の一致の答えを信じない。</summary>
    public sealed class KernelComparisonSelfTests
    {
        private bool _ignoredBefore;

        internal static IEnumerable<string> HandWrittenIds()
            => ComparisonCases.All().Where(s => s.GeneratedTarget == null).Select(s => s.Id);

        internal static IEnumerable<string> GoldenIds() => ComparisonCases.Golden().Select(g => g.Id);

        [SetUp]
        public void SetUp() => _ignoredBefore = LogAssert.ignoreFailingMessages;

        [TearDown]
        public void TearDown() => LogAssert.ignoreFailingMessages = _ignoredBefore;

        /// <summary>台本の数と、最後の歩まで出せない台本の一覧。</summary>
        [Test]
        public void ScriptsAreAllAccountedFor() => Assert.That(ScriptAgreement.CheckKernelAlone(), Is.Empty);

        /// <summary>決定性と frame の待ち: 2 回流して同じ、静まりの Q を 12 にして同じ。</summary>
        [UnityTest]
        public IEnumerator Determinism([ValueSource(nameof(HandWrittenIds))] string id) => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs();
            ComparisonScript script = ComparisonCases.ById(id);
            ComparisonTrace first = (await DirectorDriver.Run(script)).Trace;
            ComparisonTrace second = (await DirectorDriver.Run(script)).Trace;
            ComparisonTrace slow = (await DirectorDriver.Run(script, 12)).Trace;
            Assert.That(first.SameAs(second), Is.True, () => "2 回の観測が違う\n" + first.Dump() + "---\n" + second.Dump());
            Assert.That(first.SameAs(slow), Is.True, () => "Q=12 の観測が違う\n" + first.Dump() + "---\n" + slow.Dump());
        });

        /// <summary>見逃さない: Director の写しに種類ごとに 1 つ違いを入れると、比べる関数がその種類・その歩で違いを出す。</summary>
        [UnityTest]
        public IEnumerator Detects() => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs();
            var traces = new Dictionary<string, ComparisonTrace>();
            var failures = new List<string>();
            foreach (DiffInjection d in DiffInjection.All())
            {
                if (!traces.TryGetValue(d.ScriptId, out ComparisonTrace? original))
                {
                    original = (await DirectorDriver.Run(ComparisonCases.ById(d.ScriptId))).Trace;
                    traces[d.ScriptId] = original;
                }

                string? why = d.Check(original);
                if (why != null) failures.Add(d.Id + ": " + why);
            }

            Assert.That(failures, Is.Empty);
            foreach (TraceKind kind in TraceKinds.All)
            {
                Assert.That(DiffInjection.All().Any(d => d.Kind == kind), Is.True, "違いを入れていない種類: " + kind);
            }
        });

        /// <summary>両方の系が同じ歩で止まった台本は、名指しの一覧に無ければ一致と数えない。止まる所が一覧と違っても同じ。</summary>
        [UnityTest]
        public IEnumerator UnfinishedScriptIsNotAnAgreement() => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs();
            var script = new ComparisonScript("self_unfinished", ScriptText.Defs("A"),
                ScriptText.Steps(ScriptStep.Add("A"), ScriptStep.Complete("A#0", KernelStage.LogicExit), ScriptStep.Flow), 2, false, "");
            ComparisonTrace director = (await DirectorDriver.Run(script)).Trace;
            ComparisonTrace kernel = KernelDriver.Run(script);
            Assert.That(director.Truncated && kernel.Truncated, Is.True);
            string mark = kernel.Cell(TraceKind.Script, kernel.StepCount - 1).Last();
            Assert.That(ScriptAgreement.Check(script, kernel, director), Is.Not.Null);
            Assert.That(ScriptAgreement.Check(script, kernel, director, new Dictionary<string, string> { [script.Id] = mark + "?" }), Is.Not.Null);
            Assert.That(ScriptAgreement.Check(script, kernel, director, new Dictionary<string, string> { [script.Id] = mark }), Is.Null);
        });

        /// <summary>一覧に在るのに最後の歩まで出せた台本も、一致と数えない（一覧が古い）。</summary>
        [Test]
        public void FinishedScriptMustNotStayListed()
        {
            ComparisonScript script = ComparisonCases.ById("single_lifecycle");
            ComparisonTrace trace = KernelDriver.Run(script);
            Assert.That(ScriptAgreement.Check(script, trace, trace), Is.Null);
            Assert.That(ScriptAgreement.Check(script, trace, trace, new Dictionary<string, string> { [script.Id] = "Unissuable" }), Is.Not.Null);
        }

        /// <summary>名付け: scope を作らずに終わる世代の後の、同じ名前の世代。A#0 は scope なし、A#1 は scope あり。</summary>
        [UnityTest]
        public IEnumerator Naming() => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs();
            ComparisonTrace t = (await DirectorDriver.Run(ComparisonCases.ById("scopeless_generation_then_next"))).Trace;
            List<string> life = t.Flatten(TraceKind.Lifecycle);
            Assert.That(life, Does.Not.Contain("A#0:scope"));
            Assert.That(life, Does.Contain("A#1:scope"));
            Assert.That(life, Does.Contain("A#1:ready"));
        });

        /// <summary>写しの正しさ（golden）。中核を通さず、Director の観測を契約の行から書いた期待と照らす。</summary>
        [UnityTest]
        public IEnumerator Golden([ValueSource(nameof(GoldenIds))] string id) => UniTask.ToCoroutine(async () =>
        {
            KernelComparisonTests.IgnoreLogs();
            GoldenCase g = ComparisonCases.Golden().First(x => x.Id == id);
            ComparisonTrace trace = (await DirectorDriver.Run(ComparisonCases.ById(g.ScriptId))).Trace;
            string? why = g.Check(trace);
            Assert.That(why, Is.Null, () => why + "\n" + trace.Dump());
        });
    }
}
