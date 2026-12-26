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

    /// <summary>名前だけの Add で、要求の子がどう祖先に結んだか（契約の変更 Δ7 を外した変種だけが書く事実）。</summary>
    internal enum KernelAncestorJoin
    {
        None = 0,
        /// <summary>同じ Add が作った祖先の子（Δ7 の (i)）。祖先の PreLoad の後に枠を取り、祖先の実体のロードはこの子の PreLoad を待つ。</summary>
        CreatedWithAncestor,
        /// <summary>既に在るロード中（Active の前）の祖先に合流した（Δ7 の (iii)）。祖先の PreLoad の後に枠を取り、祖先の実体のロードは待たない。</summary>
        JoinedLoadingAncestor,
    }

    /// <summary>親から見た、定義の持ち物の子の事実。作り直さない事と、PreLoad を待たない事を、終わった子の object を持たずに答える。</summary>
    internal enum KernelOwnedChild
    {
        NotCreated = 0,
        Created,
        /// <summary>終わった事が在る。同じ名前の次の世代を作っても、戻さない。</summary>
        HasEnded,
    }

    /// <summary>中核 1 つにつき 1 つ作る印。中身は無く、同じ object かどうかだけを見る。</summary>
    internal sealed class KernelIdentity
    {
    }

    /// <summary>
    /// 個体 = 1 回の生成の単位（同じ名前の世代ごとに 1 つ）。自分の位置と事実を持つだけで、判断しない。
    /// 欄は全部 SceneKernel だけが書く。中核が持つのは終わるまでで、終わった個体の結果は、この object を参照する呼び手だけが読む:
    /// 名前・親・閉じた理由・終わり・部分木の解放の失敗と、まだ戻っていない OnStabled・切り離した ViewIn の印だけを残す（Canonicalize）。
    /// 終わった後の欄が残ると、同じ状態が違う値に見えて探索の重複を除けない。
    /// </summary>
    internal sealed class KernelInstance
    {
        /// <summary>作った順の通し番号（記録と、同じ名前の世代の前後の比較に使う。個体を引く鍵ではない）。</summary>
        internal readonly int Id;
        /// <summary>作った中核の印（SceneKernel ごとに 1 つ）。別の中核へ渡された個体を、API の入口で断るためだけに使う。</summary>
        internal readonly KernelIdentity Owner;
        internal readonly int Name;
        internal readonly int Generation;
        internal readonly KernelInstance? Parent;
        internal readonly bool OwnedByDefinition;
        /// <summary>終わっていない子（作った順）。</summary>
        internal readonly List<KernelInstance> Children = new List<KernelInstance>();
        /// <summary>定義の持ち物の子ごとの事実（KernelDefinitions.OwnedChildren と同じ並び。長さは変わらない）。</summary>
        internal KernelOwnedChild[] OwnedChildren;

        /// <summary>入った段の数（段の表の深さ）。片付けは、この深さから逆順に出る。</summary>
        internal int Depth;
        internal bool Descending;
        /// <summary>走っている段（OnStabled を除く）。閉じても完了を待つ（始めた段は捨てない）。</summary>
        internal KernelStage Running;
        internal bool CancelRequested;
        /// <summary>退場を始めるために切り離した ViewIn が、まだ戻っていない。戻りを待たず、失敗だけを 1 回記録する（終わった後でも）。</summary>
        internal bool ViewInDetached;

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
        /// <summary>
        /// 見限られた（待ち手を終わりの前に決着させ、名前を塞ぐ）。片付けはこの印を読まない。読むと、走っている hook を
        /// 待たずに片付ける道ができる。
        /// </summary>
        internal bool Abandoned;

        internal readonly List<KernelRequest> PendingRequests = new List<KernelRequest>();
        /// <summary>Ready で決着した要求が在る（Ready の後の需要）。</summary>
        internal bool HoldsReadyRequest;
        internal readonly List<KernelRemoval> PendingRemovals = new List<KernelRemoval>();

        /// <summary>この個体について最後に出した SceneState（書き手は port の向こう。中核は写しを出すだけ）。</summary>
        internal SceneState EmittedState;

        // ── 契約の変更を外した変種（K1b の検査）だけが書く事実。既定の中核では既定値のまま（KernelContractVariant）。──
        /// <summary>受理の時に書く: 親の Ready の後に枠を取る（Δ6 の (b)(d)）。</summary>
        internal bool WaitsForParentReady;
        /// <summary>受理の時に書く: 祖先への結び方（Δ7 の (i)(iii)）。</summary>
        internal KernelAncestorJoin AncestorJoin;
        /// <summary>実体のロードを始めた（群の根なら、群の全部が締切を越えた）。Δ1・Δ4・Δ5 の締切の判定に使う。</summary>
        internal bool PhysicalStarted;
        /// <summary>遅らせた Remove を、自分の Ready の後に効かせる（Δ1 の (ii)）。</summary>
        internal bool RemoveUntilReady;
        /// <summary>閉じた部分木の drain を待つ遅らせた閉じ（Δ5）。DrainRoot はその部分木の閉じた個体。</summary>
        internal bool DrainDeferred;
        internal KernelInstance? DrainRoot;

        // ── 1 回の pump の間だけの欄。書くのは KernelRecheck だけで、pump の外では既定値（探索の鍵と、出入りの費用の検査がこれに依る）。──
        /// <summary>閉じる側の見直しの候補に入っている。</summary>
        internal bool RecheckClosing;
        /// <summary>進める側の見直しの候補に入っている。</summary>
        internal bool RecheckAdvance;
        /// <summary>進めない理由の個体（同時に 1 つだけ）。この個体が変わると、候補へ戻る。</summary>
        internal KernelInstance? RecheckWaitsFor;
        /// <summary>この個体を待つ個体の list の先頭。前後は、待つ側の欄で繋ぐ（確保をしない）。</summary>
        internal KernelInstance? RecheckFirstWaiter;
        internal KernelInstance? RecheckPrevWaiter;
        internal KernelInstance? RecheckNextWaiter;

        internal KernelInstance(KernelIdentity owner, int id, int name, int generation, KernelInstance? parent, bool ownedByDefinition,
            int ownedChildCount)
        {
            Owner = owner;
            Id = id;
            Name = name;
            Generation = generation;
            Parent = parent;
            OwnedByDefinition = ownedByDefinition;
            OwnedChildren = NewOwnedChildren(ownedChildCount);
        }

        private static KernelOwnedChild[] NewOwnedChildren(int count)
            => count == 0 ? System.Array.Empty<KernelOwnedChild>() : new KernelOwnedChild[count];

        internal bool IsEnded => Ended != KernelEndReason.None;

        internal bool IsClosed => Closed != KernelCloseReason.None;

        /// <summary>終わった個体の、もう意味を持たない欄を既定値へ戻す（ViewInDetached は残す。理由は下の Stabled と同じ）。</summary>
        internal void Canonicalize()
        {
            OwnedChildren = NewOwnedChildren(0);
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
            Abandoned = false; // 名前を塞ぐのは個体が終わるまで
            PendingRequests.Clear();
            HoldsReadyRequest = false;
            PendingRemovals.Clear();
            EmittedState = SceneState.None;
            WaitsForParentReady = false;
            AncestorJoin = KernelAncestorJoin.None;
            PhysicalStarted = false;
            RemoveUntilReady = false;
            DrainDeferred = false;
            DrainRoot = null;
        }
    }
}
