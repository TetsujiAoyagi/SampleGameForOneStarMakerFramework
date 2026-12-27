#nullable enable

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    // 中核と外（port）の境目の語彙。
    // 値は全部、中核が決まった事実の時点で 1 回だけ出す。port はこれを受けて段を実際に行い、
    // 段の完了を SceneKernel.Complete で返す。

    /// <summary>port が行う段。入口（前進）と出口（片付け）と、切り離した OnStabled。</summary>
    internal enum KernelStage
    {
        None = 0,
        /// <summary>
        /// SceneBase の生成と注入。StartStage の中で終える（利用者の factory なので失敗しうる）。出口（ScopeRelease）は始めた時から
        /// 要る: 失敗しても、途中まで作った物と Scene 所有の asset を ScopeRelease が返す。
        /// </summary>
        ScopeCreate,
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
        /// <summary>実体のロードが、実体を確保した後に失敗した。失敗だが、出口（実体の unload）は要る。段の中では unload しない。</summary>
        FailedAfterAcquire,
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
        /// <summary>呼び手が Add に渡した値（KernelAddInput.Tag）。中核は読まない。</summary>
        internal readonly object? Tag;
        /// <summary>呼び手の物を付ける欄。中核は読みも書きもしない。</summary>
        internal object? External { get; set; }
        internal KernelRequestOutcome Outcome;

        internal KernelRequest(KernelInstance instance, object? tag)
        {
            Instance = instance;
            Tag = tag;
        }

        /// <summary>個体の通し番号（記録用）。</summary>
        internal int InstanceId => Instance.Id;
        internal bool IsSettled => Outcome.Kind != KernelRequestOutcomeKind.Pending;
    }

    /// <summary>Remove の待ち手。</summary>
    internal sealed class KernelRemoval
    {
        internal readonly KernelInstance Instance;
        /// <summary>呼び手の物を付ける欄。中核は読みも書きもしない。</summary>
        internal object? External { get; set; }
        internal bool IsSettled;
        internal KernelRemovalOutcome Outcome;

        internal KernelRemoval(KernelInstance instance)
        {
            Instance = instance;
        }

        /// <summary>個体の通し番号（記録用）。</summary>
        internal int InstanceId => Instance.Id;
    }

    /// <summary>1 回の Remove が、その場で何をしたか。</summary>
    internal enum KernelRemoveHandling
    {
        None = 0,
        /// <summary>この呼び出しが閉じた。</summary>
        Closed,
        /// <summary>この呼び出しが、PreLoad の間に閉じた（PreLoad へ取消を頼む）。</summary>
        ClosedDuringPreLoad,
        /// <summary>必須の鎖の上の親が Ready になるまで遅らせた。</summary>
        Deferred,
        /// <summary>遅らせた Remove が既に在る。</summary>
        AlreadyDeferred,
        AlreadyClosed,
        AlreadyEnded,
    }

    /// <summary>Add / AddChild を受理しなかった理由。重なる時の順は KernelRequests.Resolve が決める。</summary>
    internal enum KernelRejectReason
    {
        None = 0,
        /// <summary>中核が閉鎖されている。</summary>
        Disposed,
        /// <summary>定義に無い名前。</summary>
        NotDefined,
        /// <summary>指した親の定義の子ではない。</summary>
        NotChildOfParent,
        /// <summary>名前か祖先が、解放に失敗して隔離されている。</summary>
        ReleaseFailed,
        /// <summary>指した親が終わっている。</summary>
        ParentEnded,
        /// <summary>指した親か祖先が、閉じたか、Remove を遅らせている。</summary>
        ParentLeaving,
        /// <summary>名前か祖先が、終わっていない見限られた個体を持つ。</summary>
        Abandoned,
    }

    internal enum KernelEffectKind
    {
        /// <summary>port.StartStage へ渡す。</summary>
        StageStarted,
        /// <summary>port.RequestCancel へ渡す。</summary>
        CancelRequested,
        InstanceCreated,
        SlotTaken,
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
        /// <summary>Remove を受理した（決着は個体の終わりの RemovalSettled）。この呼び出しが何をしたかを RemoveHandling に持つ。</summary>
        RemovalAccepted,
        RemovalSettled,
        /// <summary>閉じた後に戻った前進の hook の失敗（個体が終わった後の OnStabled・切り離した ViewIn を含む）。戻った段を Stage に持つ。記録だけで、要求には返さない。</summary>
        LateFailureRecorded,
        /// <summary>片付けの hook の失敗。記録して片付けを続ける。</summary>
        CleanupFailureRecorded,
        /// <summary>
        /// 個体に見限りの印が付いた（SceneKernel.Abandon か、その伝播）。その個体の決着の効果より先に出る記録で、
        /// 終わりではない。片付けが終われば InstanceEnded が普通に出る。
        /// </summary>
        InstanceAbandoned,
        /// <summary>
        /// scope に入った個体が、scope の解放を通らずに終わる（解放の失敗か閉鎖）。中核は片付けないので、scope の中身は port が返す。
        /// 個体の終わりの効果より先に、1 回だけ出す。
        /// </summary>
        ScopeLeftBehind,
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
        /// <summary>閉じる元になった、最初に失敗した個体（InstanceClosed が Failed の時だけ）。その段は Stage（段でなければ None）。</summary>
        internal readonly KernelInstance? FailureOrigin;
        internal readonly KernelRequest? Request;
        internal readonly KernelRemoval? Removal;
        internal readonly KernelRemoveHandling RemoveHandling;

        internal KernelEffect(KernelEffectKind kind, KernelInstance instance, KernelStage stage = KernelStage.None,
            SceneState state = SceneState.None, KernelCloseReason closeReason = KernelCloseReason.None,
            KernelEndReason endReason = KernelEndReason.None, KernelInstance? closureRoot = null,
            KernelRequest? request = null, KernelRemoval? removal = null, KernelInstance? failureOrigin = null,
            KernelRemoveHandling removeHandling = KernelRemoveHandling.None)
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
            FailureOrigin = failureOrigin;
            RemoveHandling = removeHandling;
        }

        // 通し番号（記録用）。無い相手は -1。
        internal int InstanceId => Instance.Id;
        internal int NameIndex => Instance.Name;
        internal int ParentId => Instance.Parent == null ? -1 : Instance.Parent.Id;
        internal int ClosureRootId => ClosureRoot == null ? -1 : ClosureRoot.Id;
    }

    /// <summary>Add / AddChild に添える値。既定値は、何も添えない要求。</summary>
    internal readonly struct KernelAddInput
    {
        /// <summary>この Add の要求と、この Add が作った個体の全部（祖先を含む）に付く値。中核は読まない。</summary>
        internal readonly object? Tag;
        /// <summary>受理の時点で、もう取り下げられている（受理して、その場で取り下げで決着させる）。</summary>
        internal readonly bool Withdrawn;

        internal KernelAddInput(object? tag, bool withdrawn = false)
        {
            Tag = tag;
            Withdrawn = withdrawn;
        }
    }

    /// <summary>Add / AddChild の受理。受理は同期で、拒否なら要求は作られず、理由と相手の名前を持つ。</summary>
    internal readonly struct KernelAddResult
    {
        internal readonly KernelRequest? Request;
        internal readonly KernelRejectReason Rejection;
        /// <summary>拒否の理由になった名前（定義の番号。無ければ -1）。受理なら -1。</summary>
        internal readonly int RejectedBy;

        internal KernelAddResult(KernelRequest request)
        {
            Request = request;
            Rejection = KernelRejectReason.None;
            RejectedBy = -1;
        }

        internal KernelAddResult(KernelRejectReason rejection, int rejectedBy)
        {
            Request = null;
            Rejection = rejection;
            RejectedBy = rejectedBy;
        }

        internal bool Accepted => Request != null;
    }

    /// <summary>
    /// 段を実際に行う外の code。中核は状態を書き終えてから呼ぶ。port はこの中から中核の API を
    /// 同期に呼んでよい（中核は再入せず、事実を書いて印を立てて戻る）。個体は参照で渡す: 中核は終わった個体を持たないので、
    /// 番号からは引けない。段の完了は、受けた個体の参照で返す。
    /// 利用者の code の例外は段の結果に直し、中核へ投げない。投げても、渡した効果がもう一度渡る事は無い。
    /// </summary>
    internal interface IKernelPort
    {
        void StartStage(KernelInstance instance, KernelStage stage);
        void RequestCancel(KernelInstance instance, KernelStage stage);
        void Receive(in KernelEffect effect);

        /// <summary>
        /// 1 回の呼び出しで進める量の上限に達したので、中核は仕事を残して戻る。後で（この呼び出しの外で）SceneKernel.Continue を呼ぶ。
        /// 続きの前に別の API が呼ばれれば、そこでも進む。上限の度に呼ぶので、予約が既に在れば足さなくてよい。
        /// </summary>
        void ContinueLater();
    }
}
