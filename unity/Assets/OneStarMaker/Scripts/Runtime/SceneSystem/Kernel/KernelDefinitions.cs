#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>定義の木の子の種類。</summary>
    internal enum KernelChildKind
    {
        Root = 0,
        /// <summary>必須（NecessaryAlways）。親の Ready を止め、失敗は Ready の前の親を失敗させる。</summary>
        Required,
        /// <summary>逐次（IncrementalAlways）。定義の持ち物だが、親の Ready を止めない。</summary>
        Incremental,
        /// <summary>要求（OnDemand）。要求の持ち物で、親の Active で始まる。</summary>
        OnDemand,
    }

    internal readonly struct KernelDefinition
    {
        internal readonly string Name;
        internal readonly string? ParentName;
        internal readonly KernelChildKind Kind;

        internal KernelDefinition(string name, string? parentName, KernelChildKind kind)
        {
            Name = name;
            ParentName = parentName;
            Kind = kind;
        }
    }

    /// <summary>
    /// 定義の木。SceneResourceMap に依らない値で受け取り、生成の後は変わらない。
    /// 子の種類による違いは、ここの行（表）としてだけ読む。pump と閉じる規則は種類を見ない。
    /// </summary>
    internal sealed class KernelDefinitions
    {
        private readonly string[] _names;
        private readonly int[] _parents;
        private readonly KernelChildKind[] _kinds;
        private readonly int[][] _ownedChildren;
        private readonly int[][] _requiredChildren;
        /// <summary>親の持ち物の中の位置（持ち物でなければ -1）。</summary>
        private readonly int[] _ownedIndex;

        internal KernelDefinitions(IReadOnlyList<KernelDefinition> definitions)
        {
            int count = definitions.Count;
            _names = new string[count];
            _parents = new int[count];
            _kinds = new KernelChildKind[count];
            _ownedIndex = new int[count];
            for (int i = 0; i < count; i++)
            {
                KernelDefinition d = definitions[i];
                _ownedIndex[i] = -1;
                if (IndexOf(d.Name, i) >= 0)
                {
                    throw new ArgumentException("定義の名前が重複している: " + d.Name);
                }

                _names[i] = d.Name;
                _kinds[i] = d.Kind;
                if (d.ParentName == null)
                {
                    if (d.Kind != KernelChildKind.Root)
                    {
                        throw new ArgumentException("親の無い定義は Root でなければならない: " + d.Name);
                    }

                    _parents[i] = -1;
                }
                else
                {
                    // 親は先に定義する（祖先の鎖を上から作るため）。
                    int parent = IndexOf(d.ParentName, i);
                    if (parent < 0 || d.Kind == KernelChildKind.Root)
                    {
                        throw new ArgumentException("親の定義が先に無いか、子が Root になっている: " + d.Name);
                    }

                    _parents[i] = parent;
                }
            }

            _ownedChildren = new int[count][];
            _requiredChildren = new int[count][];
            var owned = new List<int>();
            var required = new List<int>();
            for (int i = 0; i < count; i++)
            {
                owned.Clear();
                required.Clear();
                for (int c = 0; c < count; c++)
                {
                    if (_parents[c] != i)
                    {
                        continue;
                    }

                    if (_kinds[c] == KernelChildKind.Required || _kinds[c] == KernelChildKind.Incremental)
                    {
                        _ownedIndex[c] = owned.Count;
                        owned.Add(c);
                    }

                    if (_kinds[c] == KernelChildKind.Required)
                    {
                        required.Add(c);
                    }
                }

                _ownedChildren[i] = owned.ToArray();
                _requiredChildren[i] = required.ToArray();
            }
        }

        internal int Count => _names.Length;

        internal string NameOf(int name) => _names[name];

        internal int ParentOf(int name) => _parents[name];

        internal KernelChildKind KindOf(int name) => _kinds[name];

        internal int IndexOf(string name) => IndexOf(name, _names.Length);

        private int IndexOf(string name, int limit)
        {
            for (int i = 0; i < limit; i++)
            {
                KernelScanProbe.Look(1);
                if (_names[i] == name)
                {
                    return i;
                }
            }

            return -1;
        }

        // ── 表の行: 子の種類が決める性質 ─────────────────────────────

        /// <summary>定義の持ち物（必須・逐次）か。持ち物は需要で閉じず、親が 1 歩で作る。</summary>
        internal bool IsOwnedByDefinition(int name)
            => _kinds[name] == KernelChildKind.Required || _kinds[name] == KernelChildKind.Incremental;

        /// <summary>この子の失敗が、Ready の前の親を失敗で閉じるか（必須）。</summary>
        internal bool FailureFailsUnreadyParent(int name) => _kinds[name] == KernelChildKind.Required;

        /// <summary>この子への Remove を、Ready の前の親が居る間は遅らせるか（必須）。</summary>
        internal bool RemoveWaitsForParentReady(int name) => _kinds[name] == KernelChildKind.Required;

        /// <summary>枠を取る前に、親が Active に居る事を要るか（要求）。そうでなければ親の PreLoad の後。</summary>
        internal bool StartsAtParentActive(int name) => _kinds[name] == KernelChildKind.OnDemand;

        /// <summary>定義の持ち物の子（定義の順）。</summary>
        internal int[] OwnedChildren(int name) => _ownedChildren[name];

        /// <summary>定義の持ち物の子 name の、親の OwnedChildren の中の位置。持ち物でなければ -1。</summary>
        internal int OwnedIndexOf(int name) => _ownedIndex[name];

        /// <summary>必須の子（定義の順）。</summary>
        internal int[] RequiredChildren(int name) => _requiredChildren[name];
    }
}
