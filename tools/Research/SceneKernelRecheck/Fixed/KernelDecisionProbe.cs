#nullable enable

using System.Diagnostics;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// 段 1 の写しだけに在る記録の口（製品の Kernel には入れない）。周ごとの決定（当てた段の完了、閉じる規則の 1 回ごとの組、
    /// 進めた個体、関門を通した個体、port へ渡した効果）を、出た順に 1 つの hash へ積む。OSM_KERNEL_DECISION_PROBE を定義した
    /// build の中だけで働く。中核の欄にも static な入れ物にも置かない（探索の鍵と費用の検査を変えないため。KernelScanProbe と同じ形）。
    /// 写しの中でこの型を呼ぶ行は、1 行に収め、行に KernelDecisionProbe の名前を含める（その行を除くと製品の source になる）。
    /// </summary>
    internal static class KernelDecisionProbe
    {
        internal const int Completion = 1;
        internal const int ClosingRound = 2;
        internal const int Closing = 3;
        internal const int Advanced = 4;
        internal const int Gate = 5;
        internal const int Effect = 6;

        // 「変わった」を伝える所（§4.2 の表の行）。直した版だけが使う。
        internal const int RowNone = 0;
        internal const int RowCreatedSelf = 1;
        internal const int RowCreatedParent = 2;
        internal const int RowClosed = 3;
        internal const int RowAbandonedSelf = 4;
        internal const int RowAbandonedLine = 5;
        internal const int RowEnded = 6;
        internal const int RowEndedParent = 7;
        internal const int RowReady = 8;
        internal const int RowStepped = 9;
        internal const int RowCompleted = 10;
        internal const int RowQuarantinedLine = 11;
        internal const int RowRemoveDeferred = 12;
        internal const int RowCount = 13;

#if OSM_KERNEL_DECISION_PROBE
        [System.ThreadStatic]
        internal static ulong Hash;
        /// <summary>候補でなかった個体が、pump の中で候補へ戻った回数。[行 * 2] は相手そのもの、[行 * 2 + 1] は相手の待ち手。</summary>
        [System.ThreadStatic]
        internal static long[]? Wakes;
        [System.ThreadStatic]
        private static int _stashed;
        [System.ThreadStatic]
        private static int _row;
        [System.ThreadStatic]
        private static bool _waiter;
#endif

        [Conditional("OSM_KERNEL_DECISION_PROBE")]
        internal static void Write(int kind, int a = 0, int b = 0, int c = 0, int d = 0, int e = 0)
        {
#if OSM_KERNEL_DECISION_PROBE
            unchecked
            {
                ulong h = Hash;
                h = (h ^ (uint)kind) * 1099511628211UL;
                h = (h ^ (uint)a) * 1099511628211UL;
                h = (h ^ (uint)b) * 1099511628211UL;
                h = (h ^ (uint)c) * 1099511628211UL;
                h = (h ^ (uint)d) * 1099511628211UL;
                h = (h ^ (uint)e) * 1099511628211UL;
                Hash = h;
            }
#endif
        }

        /// <summary>進める規則を当てる前に、相手の番号を控える（進んだ個体は、その歩で一覧から消える事が在る）。</summary>
        [Conditional("OSM_KERNEL_DECISION_PROBE")]
        internal static void Stash(int id)
        {
#if OSM_KERNEL_DECISION_PROBE
            _stashed = id;
#endif
        }

        [Conditional("OSM_KERNEL_DECISION_PROBE")]
        internal static void WriteStashed(int kind)
        {
#if OSM_KERNEL_DECISION_PROBE
            Write(kind, _stashed);
#endif
        }

        /// <summary>この後の「変わった」が、表のどの行か。</summary>
        [Conditional("OSM_KERNEL_DECISION_PROBE")]
        internal static void Row(int row)
        {
#if OSM_KERNEL_DECISION_PROBE
            _row = row;
            _waiter = false;
#endif
        }

        [Conditional("OSM_KERNEL_DECISION_PROBE")]
        internal static void Waiters(bool waiter)
        {
#if OSM_KERNEL_DECISION_PROBE
            _waiter = waiter;
#endif
        }

        /// <summary>
        /// 候補でなかった個体が候補へ戻った。列へ伝える行（見限り・隔離）は閉じる側の候補で数え、ほかの行は進める側の候補で数える
        ///（閉じる側の候補は周ごとに空になるので、ほかの行で数えると必ず 1 回以上になり、何も示さない）。
        /// </summary>
        [Conditional("OSM_KERNEL_DECISION_PROBE")]
        internal static void Woke(bool closingSide)
        {
#if OSM_KERNEL_DECISION_PROBE
            bool lineRow = _row == RowAbandonedLine || _row == RowQuarantinedLine;
            if (_row == RowNone || lineRow != closingSide) return;
            Wakes ??= new long[RowCount * 2];
            Wakes[_row * 2 + (_waiter ? 1 : 0)]++;
#endif
        }
    }
}
