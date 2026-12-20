#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    internal enum KernelSlotState
    {
        Free = 0,
        Held,
        /// <summary>解放に失敗した名前。この名前への Add は拒否し、枠を待つ個体は失敗する。</summary>
        Quarantined,
    }

    /// <summary>
    /// 名前ごとの枠。同じ名前の排他、待ちの列、隔離を持つ。枠は列の順に渡す: 列の前の個体が全部終わるまで、
    /// 次の個体は枠を取れない。列の順は作った順ではなく、祖先から見た順である。作った順にすると、外れる親の子が
    /// 次の世代の親の子より後に作られた時に、後の子は前の子を、前の子の親は外れる親を、外れる親は後の子を待って
    /// 循環する。
    /// </summary>
    internal sealed class KernelNameSlots
    {
        private readonly KernelSlotState[] _states;
        private readonly KernelInstance?[] _holders;
        /// <summary>名前ごとの、まだ終わっていない個体（祖先から見た順）。先頭が、枠を持つか次に取る。</summary>
        private readonly List<KernelInstance>[] _generations;

        internal KernelNameSlots(int nameCount)
        {
            _states = new KernelSlotState[nameCount];
            _holders = new KernelInstance?[nameCount];
            _generations = new List<KernelInstance>[nameCount];
            for (int i = 0; i < nameCount; i++)
            {
                _generations[i] = new List<KernelInstance>();
            }
        }

        internal KernelSlotState StateOf(int name) => _states[name];

        internal KernelInstance? HolderOf(int name) => _holders[name];

        internal IReadOnlyList<KernelInstance> Generations(int name) => _generations[name];

        internal bool IsFree(int name) => _states[name] == KernelSlotState.Free;

        internal bool IsQuarantined(int name) => _states[name] == KernelSlotState.Quarantined;

        /// <summary>列の前の個体が全部終わっていて、この個体が次に枠を取る番か。</summary>
        internal bool IsFirstInLine(KernelInstance instance)
        {
            List<KernelInstance> line = _generations[instance.Name];
            return line.Count > 0 && line[0] == instance;
        }

        internal void Enqueue(KernelInstance instance)
        {
            List<KernelInstance> line = _generations[instance.Name];
            int at = line.Count;
            while (at > 0 && IsAhead(instance, line[at - 1]))
            {
                at--;
            }

            line.Insert(at, instance);
        }

        /// <summary>
        /// 同じ名前の a が b より列の前か。根の側から祖先を比べて最初に違う所の 2 つ（親が同じ所まで上がった 2 つ）を、
        /// 作った順で並べる。同じ名前の個体は定義の同じ深さに居るので、揃えて上がれる。
        /// </summary>
        private static bool IsAhead(KernelInstance a, KernelInstance b)
        {
            while (a.Parent != null && b.Parent != null && a.Parent != b.Parent)
            {
                a = a.Parent;
                b = b.Parent;
            }

            return a.Id < b.Id;
        }

        internal void Take(KernelInstance instance)
        {
            _states[instance.Name] = KernelSlotState.Held;
            _holders[instance.Name] = instance;
        }

        /// <summary>枠を返す。隔離された枠は空きに戻さない。</summary>
        internal void Release(KernelInstance instance)
        {
            if (_holders[instance.Name] == instance)
            {
                _holders[instance.Name] = null;
                if (_states[instance.Name] == KernelSlotState.Held)
                {
                    _states[instance.Name] = KernelSlotState.Free;
                }
            }
        }

        internal void Quarantine(int name) => _states[name] = KernelSlotState.Quarantined;

        /// <summary>個体が終わった。待ちの列から外し、まだ持っていれば持ち主を外す（隔離はそのまま）。</summary>
        internal void Leave(KernelInstance instance)
        {
            _generations[instance.Name].Remove(instance);
            Release(instance);
        }
    }
}
