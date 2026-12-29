#nullable enable

using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// 隔離された名前を空ける入力（SceneKernel.Reopen）の総当たり。問いは、どの順序に当たっても持ち主が 2 人にならないか。
    /// 空ける呼び出しを、入力と入力の間の全部と、効果を渡している途中（再入の版）に入れる。
    /// 持ち主と実体の重なりは S3・S9・S12、空いた後に進めない個体は L1、呼び出しの結果は R1・R2 が見る。
    /// </summary>
    internal static class KernelReopenCases
    {
        private const Goal Always = Goal.Reopened | Goal.ReadyAfterReopen;

        internal static List<ScenarioSpec> Explorations()
        {
            var list = new List<ScenarioSpec>();
            foreach (bool reentry in new[] { true, false })
            {
                string suffix = reentry ? "" : "_plain";
                Goal goals = reentry ? Always | Goal.ReopenedInsideNotice | Goal.ReopenRefusedWhileHeld : Always;
                list.Add(KernelScenarios.Make("single" + suffix, KernelScenarios.One, (3, 2, 0, 0, 2, 1), "A=3", null, null,
                    "1 個体。次の世代が枠を待つ形と、2 回目の失敗を含む", reentry).WithReopen(2, goals));
                list.Add(KernelScenarios.Make("required" + suffix, KernelScenarios.Req, (2, 1, 0, 0, 1, 1), "", null, null,
                    "親と必須の子", reentry).WithReopen(1, goals));
                list.Add(KernelScenarios.Make("ondemand" + suffix, KernelScenarios.Dem, (2, 1, 0, 0, 1, 1), "", null, null,
                    "親と必要時の子", reentry).WithReopen(1, goals));
                list.Add(KernelScenarios.Make("waiting" + suffix, KernelScenarios.Req, (3, 1, 0, 0, 1, 0), "P=3 C=3", "P", "P",
                    "親と子の次の世代が、外れる途中の枠を待つ", reentry).WithReopen(1, goals));
            }

            return list;
        }
    }
}
