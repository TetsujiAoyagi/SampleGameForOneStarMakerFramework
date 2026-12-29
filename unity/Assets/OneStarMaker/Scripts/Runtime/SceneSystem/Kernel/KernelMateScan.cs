#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// 同じ閉鎖の仲間（根を除く）についての 2 つの問い「全部退場したか」「全部の実体が外れたか」の控え。判定の式は KernelGuards に在り、
    /// ここは持たない。控えは 2 通り在り、互いに何も共有しない（共有すると、同じ誤りが両方に出て、2 つの向きの突き合わせが通ってしまう）。
    /// - Of: 規則の 1 周の間だけの答え（毎周、全部の個体を見直す向きが使う）。閉鎖の根ごとに 1 回だけ、根の部分木を見る。1 周の間は、
    ///   答えの元になる状態（深さ・走っている段・終わり・解放の失敗）が変わらない。1 歩でも進んだ後に使うと古い答えになるので、
    ///   SceneKernel が周の始めに必ず空にする。
    /// - RetireBlocker・ReleaseBlocker: pump の間だけの控え（変わった個体だけを見直す向きが使う）。SceneKernel が pump の終わりに空にする。
    /// </summary>
    internal sealed class KernelMateScan
    {
        /// <summary>1 つの閉鎖の、仲間の全部についての答え。</summary>
        internal readonly struct Mates
        {
            internal readonly KernelInstance? Root;
            /// <summary>全部が「静か」（KernelGuards.IsQuiet）。</summary>
            internal readonly bool Retired;
            /// <summary>全部の実体が外れた（KernelGuards.IsReleased）。</summary>
            internal readonly bool Released;

            internal Mates(KernelInstance? root, bool retired, bool released)
            {
                Root = root;
                Retired = retired;
                Released = released;
            }
        }

        /// <summary>
        /// 1 つの閉鎖の、問いごとの控え（pump の間だけ持つ。変わった個体だけを見直す向きが使う）。問いごとに、「妨げている仲間」を 1 つか、
        /// 「全員満たした」を持つ。妨げている仲間は、読むたびに式で確かめる。「全員満たした」は、仲間が変わって満たさなくなった時に
        /// Changed が取り消す（一度満たした仲間が戻らない、とは仮定しない）。
        /// </summary>
        private struct Memo
        {
            internal KernelInstance Root;
            internal bool RetiredAll;
            internal KernelInstance? RetiredBlocker;
            internal bool ReleasedAll;
            internal KernelInstance? ReleasedBlocker;
        }

        private readonly List<Mates> _known = new List<Mates>();
        private readonly List<Memo> _memos = new List<Memo>();
        private readonly bool _backward;

        internal KernelMateScan(bool backward)
        {
            _backward = backward;
        }

        internal void Clear()
        {
            _known.Clear();
            _memos.Clear();
        }

        /// <summary>m の退場を待たせている、同じ閉鎖の仲間（根を除く）。全員が「静か」なら null。閉鎖の根は仲間を待たない。</summary>
        internal KernelInstance? RetireBlocker(KernelInstance m) => Blocker(m, false);

        /// <summary>m の後始末を待たせている、同じ閉鎖の仲間（根を除く）。全員の実体が外れていれば null。</summary>
        internal KernelInstance? ReleaseBlocker(KernelInstance m) => Blocker(m, true);

        /// <summary>個体が変わった。その閉鎖の「全員満たした」を、この個体が満たさなくなっていれば取り消す。</summary>
        internal void Changed(KernelInstance x)
        {
            KernelInstance? root = x.ClosureRoot;
            if (root == null || root == x)
            {
                return;
            }

            for (int i = 0; i < _memos.Count; i++)
            {
                KernelScanProbe.Look(1);
                Memo memo = _memos[i];
                if (memo.Root != root)
                {
                    continue;
                }

                if (memo.RetiredAll && !KernelGuards.IsQuiet(x))
                {
                    memo.RetiredAll = false;
                    memo.RetiredBlocker = x;
                }

                if (memo.ReleasedAll && !KernelGuards.IsReleased(x))
                {
                    memo.ReleasedAll = false;
                    memo.ReleasedBlocker = x;
                }

                _memos[i] = memo;
                return;
            }
        }

        private KernelInstance? Blocker(KernelInstance m, bool released)
        {
            KernelInstance? root = m.ClosureRoot;
            if (root == null || root == m)
            {
                return null;
            }

            int at = -1;
            for (int i = 0; i < _memos.Count; i++)
            {
                KernelScanProbe.Look(1);
                if (_memos[i].Root == root)
                {
                    at = i;
                    break;
                }
            }

            if (at < 0)
            {
                at = _memos.Count;
                _memos.Add(new Memo { Root = root });
            }

            Memo memo = _memos[at];
            if (released ? memo.ReleasedAll : memo.RetiredAll)
            {
                return null;
            }

            KernelInstance? blocker = released ? memo.ReleasedBlocker : memo.RetiredBlocker;
            if (blocker == null || blocker.ClosureRoot != root || Satisfies(blocker, released))
            {
                // 覚えた仲間が満たした（か、まだ探していない）。次を探す。
                blocker = null;
                int depth = 0;
                Search(root, root, released, 1, ref blocker, ref depth);
                if (released)
                {
                    memo.ReleasedBlocker = blocker;
                    memo.ReleasedAll = blocker == null;
                }
                else
                {
                    memo.RetiredBlocker = blocker;
                    memo.RetiredAll = blocker == null;
                }

                _memos[at] = memo;
            }

            return blocker;
        }

        private static bool Satisfies(KernelInstance x, bool released)
            => released ? KernelGuards.IsReleased(x) : KernelGuards.IsQuiet(x);

        /// <summary>
        /// 満たしていない仲間のうち、最後に満たしそうな 1 つを選ぶ。どれを選んでも答えは同じで、変わるのは所要だけである:
        /// 待つ個体は、選んだ仲間が変わるたびに見直されるので、先に満たす仲間を選ぶと、仲間が 1 つ満たすたびに全員が見直される。
        /// 退場は子孫が先なので木の浅い方を、同じ深さと後始末は、見る順の後ろの方を選ぶ。
        /// </summary>
        private void Search(KernelInstance m, KernelInstance root, bool released, int depth, ref KernelInstance? best, ref int bestDepth)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (x.ClosureRoot == root && !Satisfies(x, released)
                    && (best == null || (!released && depth < bestDepth)
                        || ((released || depth == bestDepth) && (_backward ? x.Id < best.Id : x.Id > best.Id))))
                {
                    best = x;
                    bestDepth = depth;
                }

                Search(x, root, released, depth + 1, ref best, ref bestDepth);
            }
        }

        /// <summary>m と同じ閉鎖の仲間の答え。閉鎖の根は仲間を待たない（子の終わりを待つ）ので、部分木を見ずに答える。</summary>
        internal Mates Of(KernelInstance m)
        {
            KernelInstance? root = m.ClosureRoot;
            if (root == null || root == m)
            {
                return new Mates(root, true, true);
            }

            foreach (Mates k in _known)
            {
                KernelScanProbe.Look(1);
                if (k.Root == root)
                {
                    return k;
                }
            }

            bool retired = true;
            bool released = true;
            Visit(root, root, ref retired, ref released);
            var mates = new Mates(root, retired, released);
            _known.Add(mates);
            return mates;
        }

        /// <summary>仲間は、閉鎖の根が同じ個体だけ。先に自分で閉じていた枝は別の閉鎖の仲間なので、数えずに下へ進む。</summary>
        private static void Visit(KernelInstance m, KernelInstance root, ref bool retired, ref bool released)
        {
            foreach (KernelInstance x in m.Children)
            {
                KernelScanProbe.Look(1);
                if (x.ClosureRoot == root)
                {
                    retired &= KernelGuards.IsQuiet(x);
                    released &= KernelGuards.IsReleased(x);
                }

                Visit(x, root, ref retired, ref released);
            }
        }
    }
}
