#nullable enable

using System.Diagnostics;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// 中核が調べた個体・候補の数を、検査の build（OSM_KERNEL_SCAN_PROBE を定義する SceneKernelOfflineTests）の中だけで数える。
    /// 持つ数が増えなくても、終わった物を空振りで回せば出入りの費用は増えるので、それを見るために在る。
    /// 中核の繰り返しは本体の先頭で Look(1) を、list・配列を端から探すか詰める呼び出しは前で Look(要素の数) を呼ぶ。
    /// 除くのは定義の組み立てと KernelSnapshot だけ。製品の build では呼び出しも数の欄も残らない。
    /// </summary>
    internal static class KernelScanProbe
    {
#if OSM_KERNEL_SCAN_PROBE
        [System.ThreadStatic]
        internal static long Count;
#endif

        [Conditional("OSM_KERNEL_SCAN_PROBE")]
        internal static void Look(int count)
        {
#if OSM_KERNEL_SCAN_PROBE
            Count += count;
#endif
        }
    }
}
