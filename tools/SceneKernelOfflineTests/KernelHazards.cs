#nullable enable

using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    internal sealed class HazardCase
    {
        internal readonly ScenarioSpec Spec;
        /// <summary>true = 止まる（L1 の違反が出る。利用者に禁じる待ち）。false = 止まらない（L1 を満たす）。</summary>
        internal readonly bool ExpectStuck;

        internal HazardCase(ScenarioSpec spec, bool expectStuck)
        {
            Spec = spec;
            ExpectStuck = expectStuck;
        }
    }

    /// <summary>
    /// HANDOFF §5 の hook の中の await の地図 15 件。hook がある Remove を出し、その完了を hook の中で待つ。
    /// 予算は (2,1,0,1,0,0)、世代の上限は各 2。到達の目標は「hook が待ちを出した」と、止まらない物では
    /// 「待った hook が戻った」（中核の無い状態の探索が、何もせずに止まらないと言わないため）。
    /// </summary>
    internal static class KernelHazards
    {
        private static HazardCase H(string id, KernelDefinitions defs, string hookName, KernelStage hook,
            HazardTarget target, string? named, bool stuck, string addable)
        {
            ScenarioSpec b = KernelScenarios.Make(id, defs, (2, 1, 0, 1, 0, 0), "", addable, null, "");
            var hz = new HazardSpec(defs.IndexOf(hookName), hook, target, named == null ? -1 : defs.IndexOf(named));
            Goal goals = Goal.HookAwaitIssued | (stuck ? Goal.None : Goal.AwaitedHookReturned);
            var spec = new ScenarioSpec(id, defs, b.Budget, b.MaxGeneration, b.Addable, b.Removable, b.AddChildPairs,
                false, hz, goals, "");
            return new HazardCase(spec, stuck);
        }

        internal static List<HazardCase> All()
        {
            KernelDefinitions dem = KernelScenarios.Dem;
            KernelDefinitions req = KernelScenarios.Req;
            KernelDefinitions nest = Defs.Of("P", "N:P:req", "M:N:req");
            KernelDefinitions sib = Defs.Of("P", "X:P:dem", "Y:P:dem");
            return new List<HazardCase>
            {
                H("stabled_awaits_parent_removal", dem, "D", KernelStage.Stabled, HazardTarget.Parent, null, false, "D"),
                H("stabled_awaits_self_removal", dem, "D", KernelStage.Stabled, HazardTarget.Self, null, false, "D"),
                H("required_stabled_awaits_root_removal", req, "C", KernelStage.Stabled, HazardTarget.Parent, null, false, "P"),
                H("nested_required_awaits_root_removal", nest, "M", KernelStage.Stabled, HazardTarget.Root, null, false, "P"),
                H("incremental_stabled_awaits_parent_removal", Defs.Of("P", "N:P:req", "I:P:inc"), "I", KernelStage.Stabled,
                    HazardTarget.Parent, null, false, "P"),
                H("ondemand_under_required_awaits_parent_removal", Defs.Of("P", "N:P:req", "D:N:dem"), "D", KernelStage.Stabled,
                    HazardTarget.Parent, null, false, "D"),
                H("stabled_awaits_sibling_removal", sib, "X", KernelStage.Stabled, HazardTarget.Named, "Y", false, "X Y"),
                H("required_stabled_awaits_own_removal", req, "C", KernelStage.Stabled, HazardTarget.Self, null, true, "P"),
                H("nested_required_awaits_direct_parent_removal", nest, "M", KernelStage.Stabled, HazardTarget.Parent, null, true, "P"),
                H("loaded_awaits_self_removal", dem, "D", KernelStage.Logic, HazardTarget.Self, null, true, "D"),
                H("loaded_awaits_parent_removal", dem, "D", KernelStage.Logic, HazardTarget.Parent, null, true, "D"),
                H("preloaded_awaits_self_removal", dem, "D", KernelStage.PreLoad, HazardTarget.Self, null, true, "D"),
                H("preunload_awaits_parent_removal", dem, "D", KernelStage.LogicExit, HazardTarget.Parent, null, true, "D"),
                H("afterunload_awaits_self_removal", dem, "D", KernelStage.PreLoadExit, HazardTarget.Self, null, true, "D"),
                H("preunload_awaits_sibling_removal", sib, "X", KernelStage.LogicExit, HazardTarget.Named, "Y", true, "X Y"),
            };
        }
    }
}
