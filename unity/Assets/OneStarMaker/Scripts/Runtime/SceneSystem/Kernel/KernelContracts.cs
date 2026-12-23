#nullable enable

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    // 中核と外（port）の境目の語彙。中核は製品から呼ばれない（K1a では検査だけが使う）。
    // 値は全部、中核が決まった事実の時点で 1 回だけ出す。port はこれを受けて段を実際に行い、
    // 段の完了を SceneKernel.Complete で返す。

    /// <summary>port が行う段。入口（前進）と出口（片付け）と、切り離した OnStabled。</summary>
    internal enum KernelStage
    {
        None = 0,
        /// <summary>OnPreLoaded(ct)。取消できる。出口（OnAfterUnLoaded）は始めた時から要る。</summary>
        PreLoad,
        /// <summary>実体のロード。止められない。失敗しうる。</summary>
        PhysicalLoad,
        /// <summary>Initialize → (IsClosed を問う) → OnLoaded(ct)。閉じていれば port は Interrupted で返す。</summary>
        Logic,
        /// <summary>ViewIn。閉じた個体が退場してよくなれば、撤去は戻りを待たずに切り離す。</summary>
        ViewIn,
        /// <summary>OnStabled。切り離して始め、撤去はこの戻りを待たない。戻れば Ready。</summary>
        Stabled,
        /// <summary>ViewOut。</summary>
        ViewOut,
        /// <summary>OnPreUnLoaded。</summary>
        LogicExit,
        /// <summary>実体の unload。失敗は解放の失敗（名前の隔離）。</summary>
        PhysicalUnload,
        /// <summary>OnAfterUnLoaded。</summary>
        PreLoadExit,
        /// <summary>Scene 所有の asset の解放 → Dispose。失敗は解放の失敗（名前の隔離）。</summary>
        ScopeRelease,
    }

    /// <summary>段の結果。</summary>
    internal enum KernelStageResult
    {
        Succeeded = 0,
        Failed,
        /// <summary>取消を頼まれた PreLoad が取消で戻った。</summary>
        Canceled,
        /// <summary>論理の入口で、Initialize の後に個体が閉じていたので OnLoaded を始めなかった。成功ではないが、出口（OnPreUnLoaded）は要る。Initialize が例外を投げた時は、閉じていても Failed で返す。</summary>
        Interrupted,
        /// <summary>解放（実体の unload・Scene 所有の asset の解放）の失敗。</summary>
        ReleaseFailed,
    }

    /// <summary>個体が閉じた理由（取り消されない事実）。</summary>
    internal enum KernelCloseReason
    {
        None = 0,
        Removed,
        ParentClosed,
        Withdrawn,
        Failed,
    }

    /// <summary>個体の終わりの理由。</summary>
    internal enum KernelEndReason
    {
        None = 0,
        Removed,
        ParentClosed,
        Withdrawn,
        Failed,
        ReleaseFailed,
        Disposed,
    }

    internal enum KernelRequestOutcomeKind
    {
        Pending = 0,
        Ready,
        NotReady,
        Withdrawn,
        Disposed,
    }

    /// <summary>要求（Add / AddChild）の結果。NotReady の理由は個体が閉じた原因で、渡すのは個体の終わり。</summary>
    internal readonly struct KernelRequestOutcome
    {
        internal readonly KernelRequestOutcomeKind Kind;
        internal readonly KernelCloseReason Reason;
        /// <summary>解放の失敗で終わった個体の要求には、元の理由と一緒に解放の失敗を載せる。</summary>
        internal readonly bool ReleaseFailed;
        /// <summary>見限りの決着。個体はまだ終わっておらず、ReleaseFailed の偽は「まだ分からない」を表す。</summary>
        internal readonly bool Abandoned;

        internal KernelRequestOutcome(KernelRequestOutcomeKind kind, KernelCloseReason reason, bool releaseFailed, bool abandoned = false)
        {
            Kind = kind;
            Reason = reason;
            ReleaseFailed = releaseFailed;
            Abandoned = abandoned;
        }
    }

    /// <summary>Remove の結果。個体の終わり（部分木と解放まで）。</summary>
    internal readonly struct KernelRemovalOutcome
    {
        internal readonly KernelEndReason End;
        internal readonly bool SubtreeReleaseFailed;
        /// <summary>
        /// 見限りの決着。撤去の成功ではない: End は None（終わりは未定）で、実体と資源はまだ残りうる。
        /// SubtreeReleaseFailed の偽は「まだ分からない」を表す。
        /// </summary>
        internal readonly bool Abandoned;

        internal KernelRemovalOutcome(KernelEndReason end, bool subtreeReleaseFailed, bool abandoned = false)
        {
            End = end;
            SubtreeReleaseFailed = subtreeReleaseFailed;
            Abandoned = abandoned;
        }
    }

    /// <summary>要求の待ち手。中核が 1 回だけ決着させる。</summary>
    internal sealed class KernelRequest
    {
        internal readonly KernelInstance Instance;
        internal KernelRequestOutcome Outcome;

        internal KernelRequest(KernelInstance instance)
        {
            Instance = instance;
        }

        /// <summary>個体の通し番号（記録用）。</summary>
        internal int InstanceId => Instance.Id;
        internal bool IsSettled => Outcome.Kind != KernelRequestOutcomeKind.Pending;
    }

    /// <summary>Remove の待ち手。</summary>
    internal sealed class KernelRemoval
    {
        internal readonly KernelInstance Instance;
        internal bool IsSettled;
        internal KernelRemovalOutcome Outcome;

        internal KernelRemoval(KernelInstance instance)
        {
            Instance = instance;
        }

        /// <summary>個体の通し番号（記録用）。</summary>
        internal int InstanceId => Instance.Id;
    }

    internal enum KernelEffectKind
    {
        /// <summary>port.StartStage へ渡す。</summary>
        StageStarted,
        /// <summary>port.RequestCancel へ渡す。</summary>
        CancelRequested,
        InstanceCreated,
        SlotTaken,
        ScopeCreated,
        StateChanged,
        /// <summary>service の公開と Added（Active の入口）。</summary>
        Added,
        InstanceReady,
        InstanceClosed,
        NameQuarantined,
        SlotReleased,
        InstanceEnded,
        /// <summary>要求を受理した（受理は同期。決着は後の RequestSettled）。</summary>
        RequestAccepted,
        RequestSettled,
        /// <summary>Remove を受理した（決着は個体の終わりの RemovalSettled）。</summary>
        RemovalAccepted,
        RemovalSettled,
        /// <summary>閉じた後に戻った前進の hook の失敗（個体が終わった後の OnStabled・切り離した ViewIn を含む）。記録だけで、要求には返さない（契約の変更 Δ1）。</summary>
        LateFailureRecorded,
        /// <summary>片付けの hook の失敗。記録して片付けを続ける。</summary>
        CleanupFailureRecorded,
        /// <summary>
        /// 個体に見限りの印が付いた（SceneKernel.Abandon か、その伝播）。その個体の決着の効果より先に出る記録で、
        /// 終わりではない。片付けが終われば InstanceEnded が普通に出る。
        /// </summary>
        InstanceAbandoned,
    }

    /// <summary>中核が出す効果。状態を書き終えた後に、出た順で port へ渡す。</summary>
    internal readonly struct KernelEffect
    {
        internal readonly KernelEffectKind Kind;
        internal readonly KernelInstance Instance;
        internal readonly KernelStage Stage;
        internal readonly SceneState State;
        internal readonly KernelCloseReason CloseReason;
        internal readonly KernelEndReason EndReason;
        /// <summary>閉鎖の根（InstanceClosed だけが持つ）。</summary>
        internal readonly KernelInstance? ClosureRoot;
        internal readonly KernelRequest? Request;
        internal readonly KernelRemoval? Removal;

        internal KernelEffect(KernelEffectKind kind, KernelInstance instance, KernelStage stage = KernelStage.None,
            SceneState state = SceneState.None, KernelCloseReason closeReason = KernelCloseReason.None,
            KernelEndReason endReason = KernelEndReason.None, KernelInstance? closureRoot = null,
            KernelRequest? request = null, KernelRemoval? removal = null)
        {
            Kind = kind;
            Instance = instance;
            Stage = stage;
            State = state;
            CloseReason = closeReason;
            EndReason = endReason;
            ClosureRoot = closureRoot;
            Request = request;
            Removal = removal;
        }

        // 通し番号（記録用）。無い相手は -1。
        internal int InstanceId => Instance.Id;
        internal int NameIndex => Instance.Name;
        internal int ParentId => Instance.Parent == null ? -1 : Instance.Parent.Id;
        internal int ClosureRootId => ClosureRoot == null ? -1 : ClosureRoot.Id;
    }

    /// <summary>Add / AddChild の受理。受理は同期で、拒否なら要求は作られない。</summary>
    internal readonly struct KernelAddResult
    {
        internal readonly KernelRequest? Request;

        internal KernelAddResult(KernelRequest? request)
        {
            Request = request;
        }

        internal bool Accepted => Request != null;
    }

    /// <summary>
    /// 段を実際に行う外の code。中核は状態を書き終えてから呼ぶ。port はこの中から中核の API を
    /// 同期に呼んでよい（中核は再入せず、事実を書いて印を立てて戻る）。個体は参照で渡す: 中核は終わった個体を持たないので、
    /// 番号からは引けない。段の完了は、受けた個体の参照で返す。
    /// </summary>
    internal interface IKernelPort
    {
        void StartStage(KernelInstance instance, KernelStage stage);
        void RequestCancel(KernelInstance instance, KernelStage stage);
        void Receive(in KernelEffect effect);
    }
}
