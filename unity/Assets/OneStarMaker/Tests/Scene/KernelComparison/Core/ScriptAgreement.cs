#nullable enable

using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>
    /// 配線した Director と、中核だけの駆動が、同じ台本で同じ観測を出すかの判定。観測の種類を比べから外す設定を持たない。
    /// 最後の歩まで出せない台本は、名指しの一覧と過不足なく一致しなければ不合格にする（検査しなかった台本を、一致と数えない）。
    /// </summary>
    internal static class ScriptAgreement
    {
        /// <summary>手で書いた台本（写した 36 本と、足した 35 本）の数。</summary>
        internal const int HandWrittenCount = 71;

        /// <summary>生成した台本の数。作り直して変わったら、ここも直す（黙って減るのを防ぐ）。</summary>
        internal const int GeneratedCount = 330;

        /// <summary>最後の歩まで出せない台本の id と、止まる所の印（script の観測に出る文字列）。</summary>
        internal static readonly IReadOnlyDictionary<string, string> Unfinished = new Dictionary<string, string>
        {
            // 需要で作る子 D は、親 P が Active になるまで PreLoad を始めない。P が Active になる前に D の PreLoad を終える歩は出せない。
            ["remove_deferred_closes_staged_child"] = "Unissuable(3:Complete(D#0, PreLoad, Succeeded): その段が始まっていない)",
        };

        /// <summary>1 本の判定。一致すれば null、違えば最初の違いを種類ごとに並べた物。</summary>
        internal static string? Check(ComparisonScript script, ComparisonTrace kernel, ComparisonTrace director)
            => Check(script, kernel, director, Unfinished);

        internal static string? Check(ComparisonScript script, ComparisonTrace kernel, ComparisonTrace director,
            IReadOnlyDictionary<string, string> unfinished)
        {
            var errors = new List<string>();
            foreach (KindAnswer a in TraceComparer.Compare(kernel, director, 0))
            {
                if (a.Verdict != ComparisonVerdict.Match) errors.Add(TraceComparer.Line(script.Id, "kernel-director", a));
            }

            if (CheckFinished(script.Id, kernel, unfinished) is { } k) errors.Add("kernel: " + k);
            if (CheckFinished(script.Id, director, unfinished) is { } d) errors.Add("director: " + d);
            return errors.Count == 0 ? null : string.Join("\n", errors);
        }

        /// <summary>最後の歩まで出せたか、出せなかった所が一覧のとおりか。</summary>
        private static string? CheckFinished(string id, ComparisonTrace trace, IReadOnlyDictionary<string, string> unfinished)
        {
            string? stopped = trace.Truncated ? trace.Cell(TraceKind.Script, trace.StepCount - 1).Last() : null;
            unfinished.TryGetValue(id, out string? expected);
            return stopped == expected ? null
                : "最後の歩まで出せない台本の一覧と違う: 一覧 " + (expected ?? "(無し)") + " / 実際 " + (stopped ?? "最後まで出せた");
        }

        /// <summary>中核だけで流して、台本の数と、最後の歩まで出せない台本の一覧を確かめる。</summary>
        internal static List<string> CheckKernelAlone()
        {
            var errors = new List<string>();
            List<ComparisonScript> all = ComparisonCases.All();
            int generated = GeneratedCases.All().Length;
            if (generated != GeneratedCount) errors.Add("生成した台本の数: " + generated + "（期待 " + GeneratedCount + "）");
            if (all.Count - generated != HandWrittenCount)
            {
                errors.Add("手で書いた台本の数: " + (all.Count - generated) + "（期待 " + HandWrittenCount + "）");
            }

            foreach (string id in Unfinished.Keys.Where(id => all.All(s => s.Id != id))) errors.Add("一覧の台本が無い: " + id);
            foreach (ComparisonScript s in all)
            {
                if (CheckFinished(s.Id, KernelDriver.Run(s), Unfinished) is { } e) errors.Add(s.Id + ": " + e);
            }

            return errors;
        }
    }
}
