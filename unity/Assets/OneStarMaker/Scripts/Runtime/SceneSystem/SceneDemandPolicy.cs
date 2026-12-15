#nullable enable

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 生成の需要・締切・回収の予約から、NecessaryAlways の群に何をするかを決める純粋な判定（状態を持たない）。
    /// 状態の持ち主（世代の台帳）は SceneDirector で、判定を適用するのも SceneDirector である。
    /// </summary>
    /// <remarks>
    /// 行の順は SS-1 の HANDOFF §4.4 の表（正本）と同じで、上の行が優先する。表を変える時は、この型と表の test を一緒に変える。
    /// 入力: 群の需要は根の需要（閉包で数えた未決着の要求と、成功した要求が保つ需要、IncrementalAlways の子の規則を含む）。
    /// 撤去の印は群の根への物（根でない NecessaryAlways の子の印は、群の Ready の後にその子だけに当てる）。
    /// </remarks>
    internal static class SceneDemandPolicy
    {
        internal enum Action
        {
            /// <summary>1: 閉鎖で終える（固定済みの Ready は残す）。</summary>
            EndClosed,

            /// <summary>2: 失敗した世代と、需要 0 になった世代を回収する。</summary>
            Reclaim,

            /// <summary>3・4: 今すぐ取り消す（IsClosing）。</summary>
            CancelNow,

            /// <summary>5・8・11: 続行する（印と予約を変えない）。</summary>
            Continue,

            /// <summary>6: 続行し、予約を立てる（IsClosing はまだ立てない）。</summary>
            Reserve,

            /// <summary>7: 予約を解いて続行する。</summary>
            Unreserve,

            /// <summary>9: Ready の後の撤去を決める（IsClosing）。</summary>
            RemoveAfterReady,

            /// <summary>10: 載ったまま（以後、需要は意味を持たない）。</summary>
            StayLoaded,
        }

        internal readonly struct Input
        {
            public Input(bool closed, bool failed, bool deadlinePassed, bool rootReady, int demand, bool removalMarked, bool reserved)
            {
                Closed = closed;
                Failed = failed;
                DeadlinePassed = deadlinePassed;
                RootReady = rootReady;
                Demand = demand;
                RemovalMarked = removalMarked;
                Reserved = reserved;
            }

            public bool Closed { get; }

            /// <summary>群が Ready の前に失敗した。</summary>
            public bool Failed { get; }

            public bool DeadlinePassed { get; }

            public bool RootReady { get; }

            public int Demand { get; }

            public bool RemovalMarked { get; }

            public bool Reserved { get; }

            public override string ToString()
                => $"closed={Closed} failed={Failed} deadline={DeadlinePassed} ready={RootReady} demand={Demand} marked={RemovalMarked} reserved={Reserved}";
        }

        internal static Action Decide(Input input)
        {
            if (input.Closed)
            {
                return Action.EndClosed;
            }

            if (input.Failed && !input.RootReady)
            {
                return Action.Reclaim;
            }

            if (!input.DeadlinePassed && !input.RootReady)
            {
                if (input.RemovalMarked)
                {
                    return Action.CancelNow;
                }

                return input.Demand == 0 ? Action.CancelNow : Action.Continue;
            }

            if (input.DeadlinePassed && !input.RootReady)
            {
                if (input.RemovalMarked)
                {
                    return Action.Continue;
                }

                if (input.Demand == 0 && !input.Reserved)
                {
                    return Action.Reserve;
                }

                if (input.Demand >= 1 && input.Reserved)
                {
                    return Action.Unreserve;
                }

                return Action.Continue;
            }

            if (input.DeadlinePassed && input.RootReady)
            {
                return input.RemovalMarked || input.Reserved ? Action.RemoveAfterReady : Action.StayLoaded;
            }

            return Action.Continue;
        }
    }
}
