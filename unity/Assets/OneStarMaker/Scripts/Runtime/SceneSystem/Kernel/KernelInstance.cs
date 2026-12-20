#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>OnStabled（切り離した hook）の位置。</summary>
    internal enum KernelStabled
    {
        NotPublished = 0,
        /// <summary>Stable と Added を出した（Active）。OnStabled はまだ始めていない。</summary>
        Published,
        Running,
        Returned,
    }

    /// <summary>
    /// 個体 = 1 回の生成の単位（同じ名前の世代ごとに 1 つ）。自分の位置と事実を持つだけで、判断しない。
    /// 欄は全部 SceneKernel だけが書く。終わった個体は、名前・親・閉じた理由・終わり・部分木の解放の失敗と、
    /// まだ戻っていない OnStabled の印だけを残す（Canonicalize）。終わった後の欄が残ると、同じ状態が違う値に見えて探索の重複を除けない。
    /// </summary>
    internal sealed class KernelInstance
    {
        internal readonly int Id;
        internal readonly int Name;
        internal readonly int Generation;
        internal readonly KernelInstance? Parent;
        internal readonly bool OwnedByDefinition;
        internal readonly List<KernelInstance> Children = new List<KernelInstance>();

        /// <summary>入った段の数（段の表の深さ）。片付けは、この深さから逆順に出る。</summary>
        internal int Depth;
        internal bool Descending;
        /// <summary>走っている段（OnStabled を除く）。閉じても完了を待つ（始めた段は捨てない）。</summary>
        internal KernelStage Running;
        internal bool CancelRequested;

        internal KernelCloseReason Closed;
        /// <summary>最初に閉じた時の閉鎖の根。同じ根を持つ個体が「同じ撤去の仲間」。</summary>
        internal KernelInstance? ClosureRoot;
        internal KernelStabled Stabled;
        internal bool Ready;
        internal KernelEndReason Ended;
        internal bool SubtreeReleaseFailed;

        /// <summary>撤去の仲間の退場の関門を通った（実体の側の片付けへ進んでよい）。</summary>
        internal bool PhysicalGatePassed;
        /// <summary>受理したが、必須の鎖の上の親の Ready の後に効かせる Remove。</summary>
        internal bool RemoveDeferred;
        /// <summary>解放に失敗した。残りの出口を走らせず、子の終わりの後に ReleaseFailed で終わる。</summary>
        internal bool ReleaseFailed;

        internal readonly List<KernelRequest> PendingRequests = new List<KernelRequest>();
        /// <summary>Ready で決着した要求が在る（Ready の後の需要）。</summary>
        internal bool HoldsReadyRequest;
        internal readonly List<KernelRemoval> PendingRemovals = new List<KernelRemoval>();

        /// <summary>この個体について最後に出した SceneState（書き手は port の向こう。中核は写しを出すだけ）。</summary>
        internal SceneState EmittedState;

        internal KernelInstance(int id, int name, int generation, KernelInstance? parent, bool ownedByDefinition)
        {
            Id = id;
            Name = name;
            Generation = generation;
            Parent = parent;
            OwnedByDefinition = ownedByDefinition;
        }

        internal bool IsEnded => Ended != KernelEndReason.None;

        internal bool IsClosed => Closed != KernelCloseReason.None;

        /// <summary>終わった個体の、もう意味を持たない欄を既定値へ戻す。</summary>
        internal void Canonicalize()
        {
            Depth = 0;
            Descending = false;
            Running = KernelStage.None;
            CancelRequested = false;
            ClosureRoot = null;
            // 撤去は OnStabled の戻りを待たない。終わった後に戻った失敗も 1 回記録するため、戻るまで印を残す。
            if (Stabled != KernelStabled.Running)
            {
                Stabled = KernelStabled.NotPublished;
            }

            Ready = false;
            PhysicalGatePassed = false;
            RemoveDeferred = false;
            ReleaseFailed = false;
            PendingRequests.Clear();
            HoldsReadyRequest = false;
            PendingRemovals.Clear();
            EmittedState = SceneState.None;
        }
    }
}
