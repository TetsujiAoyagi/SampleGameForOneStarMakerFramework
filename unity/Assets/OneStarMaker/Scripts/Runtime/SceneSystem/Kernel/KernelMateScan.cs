#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// 同じ閉鎖の仲間（根を除く）についての 2 つの問い「全部退場したか」「全部の実体が外れたか」の、規則の 1 周の間だけの控え。
    /// 仲間は待っている個体の数だけ同じ答えを要るので、閉鎖の根ごとに 1 回だけ、根の部分木を見る。
    /// 1 周の間は、答えの元になる状態（深さ・走っている段・終わり・解放の失敗）が変わらない。1 歩でも進んだ後に使うと古い答えに
    /// なるので、SceneKernel が周の始めと pump の終わりに必ず空にする。判定の式は KernelGuards に在り、ここは持たない。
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

        private readonly List<Mates> _known = new List<Mates>();

        internal void Clear() => _known.Clear();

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
