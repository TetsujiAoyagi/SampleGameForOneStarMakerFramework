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
    /// 名前ごとの枠。同じ名前の排他、世代の順、隔離を持つ。枠は世代の順に渡す: 同じ名前の前の世代が
    /// 全部終わるまで、次の世代は枠を取れない（待つ世代が 2 つ在っても順が決まる）。
    /// </summary>
    internal sealed class KernelNameSlots
    {
        private readonly KernelSlotState[] _states;
        private readonly KernelInstance?[] _holders;
        /// <summary>名前ごとの、まだ終わっていない世代（作った順）。</summary>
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

        /// <summary>前の世代が全部終わっていて、この個体が次に枠を取る番か。</summary>
        internal bool IsFirstInLine(KernelInstance instance)
        {
            List<KernelInstance> line = _generations[instance.Name];
            return line.Count > 0 && line[0] == instance;
        }

        internal void Enqueue(KernelInstance instance) => _generations[instance.Name].Add(instance);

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

        /// <summary>個体が終わった。世代の列から外し、まだ持っていれば持ち主を外す（隔離はそのまま）。</summary>
        internal void Leave(KernelInstance instance)
        {
            _generations[instance.Name].Remove(instance);
            Release(instance);
        }
    }
}
