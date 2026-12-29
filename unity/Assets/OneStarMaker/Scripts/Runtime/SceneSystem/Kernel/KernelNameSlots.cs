#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    internal enum KernelSlotState
    {
        Free = 0,
        Held,
        /// <summary>解放に失敗した名前。この名前への Add は拒否し、枠を待つ個体は失敗する。実体が消えたら Reopen で空きに戻る。</summary>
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
                KernelScanProbe.Look(1);
                _generations[i] = new List<KernelInstance>();
            }
        }

        internal KernelSlotState StateOf(int name) => _states[name];

        internal KernelInstance? HolderOf(int name) => _holders[name];

        internal IReadOnlyList<KernelInstance> Generations(int name) => _generations[name];

        /// <summary>その名前の、終わっていない個体のうち一番後に作った物（無ければ null）。列は 1 つの名前の個体だけを持つので短い。</summary>
        internal KernelInstance? LatestOf(int name)
        {
            KernelInstance? latest = null;
            foreach (KernelInstance x in _generations[name])
            {
                KernelScanProbe.Look(1);
                if (latest == null || x.Id > latest.Id)
                {
                    latest = x;
                }
            }

            return latest;
        }

        internal bool IsFree(int name) => _states[name] == KernelSlotState.Free;

        internal bool IsQuarantined(int name) => _states[name] == KernelSlotState.Quarantined;

        /// <summary>
        /// 受理が読む問い: この名前は今は使えないか。隔離か、終わっていない見限られた個体を持つ（いつ空くか分からない
        /// 名前で、新しい要求を待たせない）。後の方は、その個体が終われば空く。
        /// </summary>
        internal bool IsUnavailable(int name)
        {
            if (IsQuarantined(name))
            {
                return true;
            }

            foreach (KernelInstance x in _generations[name])
            {
                KernelScanProbe.Look(1);
                if (x.Abandoned)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 閉じる規則が読む問い: まだ枠を取っていないこの個体は、待っても枠を取れないか。隔離か、列で自分より前に見限られた
        /// 個体が居る。後ろの個体は待つ相手ではないので、名前だけで答えると関係の無い前の世代まで失敗する。
        /// </summary>
        internal bool IsBlockedInLine(KernelInstance instance)
        {
            if (IsQuarantined(instance.Name))
            {
                return true;
            }

            foreach (KernelInstance x in _generations[instance.Name])
            {
                KernelScanProbe.Look(1);
                if (x == instance)
                {
                    return false;
                }

                if (x.Abandoned)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>列の前の個体が全部終わっていて、この個体が次に枠を取る番か。</summary>
        internal bool IsFirstInLine(KernelInstance instance)
        {
            List<KernelInstance> line = _generations[instance.Name];
            return line.Count > 0 && line[0] == instance;
        }

        /// <summary>列の先頭の個体（列が空なら null）。枠を待つ個体が、待つ相手として読む。</summary>
        internal KernelInstance? FirstInLine(int name)
        {
            List<KernelInstance> line = _generations[name];
            return line.Count > 0 ? line[0] : null;
        }

        internal void Enqueue(KernelInstance instance)
        {
            List<KernelInstance> line = _generations[instance.Name];
            int at = line.Count;
            while (at > 0 && IsAhead(instance, line[at - 1]))
            {
                KernelScanProbe.Look(1);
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
                KernelScanProbe.Look(1);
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

        /// <summary>隔離を解いて空きに戻す。隔離でないか、解放に失敗した個体がまだ枠を持っていれば、何もせず偽。</summary>
        internal bool Reopen(int name)
        {
            if (!IsQuarantined(name) || _holders[name] != null)
            {
                return false;
            }

            _states[name] = KernelSlotState.Free;
            return true;
        }

        /// <summary>個体が終わった。待ちの列から外し、まだ持っていれば持ち主を外す（隔離はそのまま）。</summary>
        internal void Leave(KernelInstance instance)
        {
            List<KernelInstance> line = _generations[instance.Name];
            KernelScanProbe.Look(line.Count);
            line.Remove(instance);
            Release(instance);
        }
    }
}
