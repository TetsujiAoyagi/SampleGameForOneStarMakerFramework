#nullable enable

using System;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// K2b の仮配線の切替。環境変数 OSM_SPIKE_KERNEL を SceneDirector の構築の時に 1 回だけ読む。
    /// 無し = 今のまま、default = 既定の中核。他の文字列は構築で例外にする（綴り違いを「今のまま」に落とさない）。
    /// </summary>
    internal static class KernelWiringSwitch
    {
        internal const string Variable = "OSM_SPIKE_KERNEL";
        internal const string Default = "default";

        /// <summary>1 なら、今の側の寿命の行（SceneLoad・SceneUnload の span と、撤去を始めなかった Remove の行）を書かない。</summary>
        internal const string NoLifetimeSpansVariable = "OSM_SPIKE_NO_LIFETIME_SPANS";

        internal static bool WritesLifetimeSpans()
        {
            string? value = Environment.GetEnvironmentVariable(NoLifetimeSpansVariable);
            if (string.IsNullOrEmpty(value))
            {
                return true;
            }

            return value == "1"
                ? false
                : throw new InvalidOperationException(NoLifetimeSpansVariable + " の値が分からない: '" + value + "'（無しか '1'）");
        }

        internal static bool UseKernel()
        {
            string? value = Environment.GetEnvironmentVariable(Variable);
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return value == Default
                ? true
                : throw new InvalidOperationException(Variable + " の値が分からない: '" + value + "'（無しか '" + Default + "'）");
        }
    }
}
