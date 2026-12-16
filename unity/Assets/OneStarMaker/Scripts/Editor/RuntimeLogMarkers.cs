#nullable enable

namespace OneStarMaker.Editor
{
    /// <summary>
    /// Runtime の起動が出す log の接頭辞を、Runtime の internal を見られない Editor の利用者へ転送する一時の定数（正本は Runtime の 2 定数）。
    /// 利用は SampleGame の Play 入口の record の 2 定数に限る。Play 入口を Framework へ移す時に、この型と AssemblyInfo の
    /// SampleGame.DependOnAll.Editor への InternalsVisibleTo を消し、移設先から Runtime の定数を直接使う。
    /// </summary>
    internal static class RuntimeLogMarkers
    {
        internal const string SnapshotIntakeLogPrefix = OneStarMaker.Runtime.EditorPlaySnapshotIntake.LogPrefix;
        internal const string ContentResolutionLogPrefix = OneStarMaker.Runtime.AbstractApplicationInitializer.ContentResolutionLogPrefix;
    }
}
