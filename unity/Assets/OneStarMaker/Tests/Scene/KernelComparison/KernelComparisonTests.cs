#nullable enable

using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>台本の id の一覧と、台本を Director に流す test が共に使う log の扱い。</summary>
    internal static class KernelComparisonTests
    {
        internal static IEnumerable<string> ScriptIds() => ComparisonCases.All().Select(s => s.Id);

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
    }
}
