#nullable enable

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>段の表の 1 行。深さ d の段は、深さ d → d+1 で入り、d+1 → d で出る。</summary>
    internal readonly struct KernelStageRow
    {
        internal readonly string Name;
        /// <summary>入口で port が行う段。None なら入口は中核の中で終わる（枠・scope・必須の子の待ち）。</summary>
        internal readonly KernelStage Enter;
        /// <summary>出口で port が行う段。None なら出口は中核の中で終わる。</summary>
        internal readonly KernelStage Exit;
        internal readonly bool Cancelable;
        /// <summary>出口が要るのは、始めた時から（true）か、成功した時から（false）か。</summary>
        internal readonly bool ExitRequiredFromStart;
        internal readonly SceneState EnterStartState;
        internal readonly SceneState EnterSuccessState;
        internal readonly SceneState ExitStartState;
        internal readonly SceneState ExitDoneState;
        /// <summary>出口の SceneState を、論理の段へ入った個体だけが書くか（実体の unload）。</summary>
        internal readonly bool ExitStatesOnlyAfterLogic;

        internal KernelStageRow(string name, KernelStage enter, KernelStage exit, bool cancelable, bool exitRequiredFromStart,
            SceneState enterStartState, SceneState enterSuccessState, SceneState exitStartState, SceneState exitDoneState,
            bool exitStatesOnlyAfterLogic)
        {
            Name = name;
            Enter = enter;
            Exit = exit;
            Cancelable = cancelable;
            ExitRequiredFromStart = exitRequiredFromStart;
            EnterStartState = enterStartState;
            EnterSuccessState = enterSuccessState;
            ExitStartState = exitStartState;
            ExitDoneState = exitDoneState;
            ExitStatesOnlyAfterLogic = exitStatesOnlyAfterLogic;
        }
    }

    /// <summary>
    /// 段の表（製品の hook の対と同じ形）。片付けの順は、今の取消の掃除と同じ OnAfterUnLoaded → Scene 所有の
    /// asset の解放 → Dispose。SceneState は位置の写しで、None は「書かない」を表す（None へ戻す遷移は無い）。
    /// 論理の段（5）と表示の段（6）の出口は「退場」で、最初に始める方が PreUnloading を書く。
    /// </summary>
    internal static class KernelStageTable
    {
        internal const int Slot = 0;
        internal const int Scope = 1;
        internal const int PreLoad = 2;
        internal const int Physical = 3;
        internal const int RequiredChildren = 4;
        internal const int Logic = 5;
        internal const int View = 6;
        /// <summary>全部の段に入った深さ。ここで Active（Stable と Added、OnStabled を切り離して始める）。</summary>
        internal const int Active = 7;

        internal static readonly KernelStageRow[] Rows =
        {
            new KernelStageRow("名前の枠", KernelStage.None, KernelStage.None, false, false,
                SceneState.None, SceneState.None, SceneState.None, SceneState.None, false),
            new KernelStageRow("scope", KernelStage.None, KernelStage.ScopeRelease, false, false,
                SceneState.None, SceneState.None, SceneState.None, SceneState.None, false),
            new KernelStageRow("PreLoad", KernelStage.PreLoad, KernelStage.PreLoadExit, true, true,
                SceneState.PreLoading, SceneState.PreLoaded, SceneState.AfterUnloading, SceneState.None, false),
            new KernelStageRow("実体", KernelStage.PhysicalLoad, KernelStage.PhysicalUnload, false, false,
                SceneState.Loading, SceneState.Loaded, SceneState.Unloading, SceneState.Unloaded, true),
            // 必須の子の待ちは port を呼ばない。実体のロードの成功で、待ちの状態（WaitLoadChildScene）へ入る。
            new KernelStageRow("必須の子", KernelStage.None, KernelStage.None, false, false,
                SceneState.WaitLoadChildScene, SceneState.None, SceneState.None, SceneState.None, false),
            new KernelStageRow("論理", KernelStage.Logic, KernelStage.LogicExit, false, false,
                SceneState.None, SceneState.Initializing, SceneState.PreUnloading, SceneState.PreUnloaded, false),
            new KernelStageRow("表示", KernelStage.ViewIn, KernelStage.ViewOut, false, false,
                SceneState.None, SceneState.None, SceneState.PreUnloading, SceneState.None, false),
        };

        /// <summary>port の段が属する深さ（入口か出口かを問わない）。</summary>
        internal static int DepthOf(KernelStage stage)
        {
            for (int d = 0; d < Rows.Length; d++)
            {
                KernelScanProbe.Look(1);
                if (Rows[d].Enter == stage || Rows[d].Exit == stage)
                {
                    return d;
                }
            }

            return -1;
        }

        /// <summary>利用者の論理の hook か（親の退場が、子孫のこれの終わりを待つ）。</summary>
        internal static bool IsUserLogicalHook(KernelStage stage)
            => stage == KernelStage.PreLoad || stage == KernelStage.Logic || stage == KernelStage.ViewIn
               || stage == KernelStage.ViewOut || stage == KernelStage.LogicExit;

        /// <summary>実体の出し入れか。</summary>
        internal static bool IsPhysicalTransfer(KernelStage stage)
            => stage == KernelStage.PhysicalLoad || stage == KernelStage.PhysicalUnload;
    }
}
