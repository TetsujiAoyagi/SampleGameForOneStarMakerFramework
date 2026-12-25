#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>
    /// 1 回の pump の間だけの、見直しの候補（閉じる側・進める側）と待ち手。規則を知らず、「次に見る個体」と「この個体が変わった」
    /// だけを答える。pump は始めに全部の個体を候補にし（Begin）、進めなかった個体を候補から外して、進めない理由の個体を
    /// 待たせる（Park）。個体が変わると、その個体と、その個体の待ち手が候補へ戻る（Changed）。
    ///
    /// 守る事は 1 つ: 候補でない個体は、見ても進まず、状態も書かない。だから、候補のうち番号の一番小さい個体を見れば、全部の
    /// 個体を作った順に見直した時と同じ個体が選ばれる。
    ///
    /// 中身は pump の外へ持ち越さない（End）。持ち越すと、終わった個体を捨てる仕組みと、例外の後の再開を別に持つ事になる。
    /// 個体の欄（KernelInstance の Recheck*）を書くのはこの型だけで、pump の外では既定値に戻っている。
    /// </summary>
    internal sealed class KernelRecheck
    {
        private readonly bool _backward;
        /// <summary>
        /// 進める側の候補のうち、pump の始めに入れた分。見る順に並んでいるので、前から順に取る（_firstAt より前は取った後）。
        /// 印は RecheckAdvance。終わった個体は、印を外して取る時に捨てる。
        /// </summary>
        private readonly List<KernelInstance> _first = new List<KernelInstance>();
        private int _firstAt;
        /// <summary>進める側の候補のうち、pump の途中で戻った分。番号の小さい順（backward なら大きい順）に取る二分 heap。印は同じ。</summary>
        private readonly List<KernelInstance> _advance = new List<KernelInstance>();
        /// <summary>NextAdvance が最後に返した個体が、_first の側か。</summary>
        private bool _nextIsFirst;
        /// <summary>閉じる側の候補（順は持たない。並べるのは呼び手）。印は RecheckClosing。</summary>
        private readonly List<KernelInstance> _closing = new List<KernelInstance>();
        /// <summary>進めなかったが、待つ相手を 1 つに絞れない個体。今の見直しが終わるまで脇に置き、候補へ戻す。</summary>
        private readonly List<KernelInstance> _held = new List<KernelInstance>();
        /// <summary>
        /// 待つ相手を登録した事の在る個体（同じ個体が何度も入る）。pump を抜ける時に、個体の一覧でなくここから欄を戻す。
        /// pump の途中で Dispose されると、個体は一覧から先に消えるためである。
        /// </summary>
        private readonly List<KernelInstance> _parked = new List<KernelInstance>();
        private bool _active;

        internal KernelRecheck(bool backward)
        {
            _backward = backward;
        }

        /// <summary>pump の中か。外では Changed・Ended は何もしない（pump の始めに全部の個体を見るため）。</summary>
        internal bool IsActive => _active;

        /// <summary>pump の始め。全部の個体（作った順）を、両方の候補にする。</summary>
        internal void Begin(List<KernelInstance> instances)
        {
            _active = true;
            KernelScanProbe.Look(instances.Count);
            _firstAt = 0;
            for (int i = 0; i < instances.Count; i++)
            {
                KernelInstance m = instances[_backward ? instances.Count - 1 - i : i];
                m.RecheckAdvance = true;
                m.RecheckClosing = true;
                _first.Add(m);
                _closing.Add(m);
            }
        }

        /// <summary>pump の終わり（例外で抜ける時を含む）。候補と待ち手を空にし、個体の欄を既定値へ戻す。</summary>
        internal void End()
        {
            for (int i = _firstAt; i < _first.Count; i++)
            {
                KernelScanProbe.Look(1);
                _first[i].RecheckAdvance = false;
            }

            foreach (KernelInstance m in _advance)
            {
                KernelScanProbe.Look(1);
                m.RecheckAdvance = false;
            }

            foreach (KernelInstance m in _closing)
            {
                KernelScanProbe.Look(1);
                m.RecheckClosing = false;
            }

            foreach (KernelInstance m in _held)
            {
                KernelScanProbe.Look(1);
                m.RecheckAdvance = false;
            }

            foreach (KernelInstance m in _parked)
            {
                KernelScanProbe.Look(1);
                Unlink(m);
            }

            _first.Clear();
            _firstAt = 0;
            _nextIsFirst = false;
            _advance.Clear();
            _closing.Clear();
            _held.Clear();
            _parked.Clear();
            _active = false;
        }

        /// <summary>
        /// 個体が変わった。その個体を両方の候補へ、その個体の待ち手を進める側の候補へ戻す。終わった個体には何もしない
        ///（候補にしない。待ち手は、終わった時に Ended が戻している）。
        /// </summary>
        internal void Changed(KernelInstance m)
        {
            if (!_active || m.IsEnded)
            {
                return;
            }

            Touch(m);
            WakeWaiters(m);
        }

        /// <summary>個体そのものだけを両方の候補へ戻す（待ち手は戻さない）。終わった個体は候補にしない。</summary>
        internal void Touch(KernelInstance m)
        {
            if (!_active || m.IsEnded)
            {
                return;
            }

            RecheckClosingAgain(m);
            Push(m);
        }

        /// <summary>閉じる側の候補へ戻す（閉じる規則を当てるたびに見直す個体を、呼び手が戻すのにも使う）。</summary>
        internal void RecheckClosingAgain(KernelInstance m)
        {
            if (!m.RecheckClosing)
            {
                m.RecheckClosing = true;
                _closing.Add(m);
                KernelDecisionProbe.Woke(true);
            }
        }

        /// <summary>個体が終わった。候補の印と待つ相手を外し、待ち手を候補へ戻す（終わった個体に、pump の間だけの欄を残さない）。</summary>
        internal void Ended(KernelInstance m)
        {
            if (!_active)
            {
                return;
            }

            m.RecheckAdvance = false;
            m.RecheckClosing = false;
            Unlink(m);
            WakeWaiters(m);
        }

        private void WakeWaiters(KernelInstance m)
        {
            KernelDecisionProbe.Waiters(true);
            KernelInstance? w = m.RecheckFirstWaiter;
            m.RecheckFirstWaiter = null;
            while (w != null)
            {
                KernelScanProbe.Look(1);
                KernelInstance? next = w.RecheckNextWaiter;
                w.RecheckWaitsFor = null;
                w.RecheckPrevWaiter = null;
                w.RecheckNextWaiter = null;
                Push(w);
                w = next;
            }

            KernelDecisionProbe.Waiters(false);
        }

        /// <summary>閉じる側の候補を全部取り出す（候補は空になる）。</summary>
        internal int TakeClosing(List<KernelInstance> into)
        {
            foreach (KernelInstance m in _closing)
            {
                KernelScanProbe.Look(1);
                if (m.RecheckClosing)
                {
                    m.RecheckClosing = false;
                    into.Add(m);
                }
            }

            _closing.Clear();
            return into.Count;
        }

        /// <summary>進める側の候補のうち、次に見る個体（番号が一番小さい。backward なら一番大きい）。候補が無ければ null。取り出さない。</summary>
        internal KernelInstance? NextAdvance()
        {
            // 終わった個体を、両方の先頭から捨てる。
            while (_firstAt < _first.Count && !_first[_firstAt].RecheckAdvance)
            {
                KernelScanProbe.Look(1);
                _firstAt++;
            }

            while (_advance.Count > 0 && !_advance[0].RecheckAdvance)
            {
                KernelScanProbe.Look(1);
                Pop();
            }

            KernelScanProbe.Look(1);
            KernelInstance? first = _firstAt < _first.Count ? _first[_firstAt] : null;
            KernelInstance? again = _advance.Count > 0 ? _advance[0] : null;
            _nextIsFirst = first != null && (again == null || Before(first, again));
            return _nextIsFirst ? first : again;
        }

        /// <summary>NextAdvance が返した個体を、候補の並びから取り出す。</summary>
        private void Take()
        {
            if (_nextIsFirst)
            {
                _firstAt++;
            }
            else
            {
                Pop();
            }
        }

        /// <summary>
        /// 今見た個体（NextAdvance が返した個体）は進めなかった。候補から外し、waitFor が変わったら候補へ戻す。
        /// waitFor が null・自分・終わった個体なら、自分が変わった時だけ戻る。
        /// </summary>
        internal void Park(KernelInstance m, KernelInstance? waitFor)
        {
            Take();
            m.RecheckAdvance = false;
            Unlink(m);
            if (waitFor == null || waitFor == m || waitFor.IsEnded)
            {
                return;
            }

            m.RecheckWaitsFor = waitFor;
            m.RecheckNextWaiter = waitFor.RecheckFirstWaiter;
            if (waitFor.RecheckFirstWaiter != null)
            {
                waitFor.RecheckFirstWaiter.RecheckPrevWaiter = m;
            }

            waitFor.RecheckFirstWaiter = m;
            _parked.Add(m);
        }

        /// <summary>今見た個体は進めなかったが、待つ相手を 1 つに絞れない。候補のまま、今の見直しの間だけ脇に置く。</summary>
        internal void Hold(KernelInstance m)
        {
            Take();
            _held.Add(m);
        }

        /// <summary>脇に置いた個体を候補へ戻す（進める規則を 1 回当て終えるたびに呼ぶ）。</summary>
        internal void ReleaseHeld()
        {
            foreach (KernelInstance m in _held)
            {
                KernelScanProbe.Look(1);
                if (m.RecheckAdvance)
                {
                    _advance.Add(m);
                    SiftUp(_advance.Count - 1);
                }
            }

            _held.Clear();
        }

        private void Unlink(KernelInstance m)
        {
            KernelInstance? target = m.RecheckWaitsFor;
            if (target == null)
            {
                return;
            }

            if (m.RecheckPrevWaiter != null)
            {
                m.RecheckPrevWaiter.RecheckNextWaiter = m.RecheckNextWaiter;
            }
            else
            {
                target.RecheckFirstWaiter = m.RecheckNextWaiter;
            }

            if (m.RecheckNextWaiter != null)
            {
                m.RecheckNextWaiter.RecheckPrevWaiter = m.RecheckPrevWaiter;
            }

            m.RecheckWaitsFor = null;
            m.RecheckPrevWaiter = null;
            m.RecheckNextWaiter = null;
        }

        // ── 二分 heap（Unity の C# に PriorityQueue が無い） ─────────────

        private bool Before(KernelInstance a, KernelInstance b) => _backward ? a.Id > b.Id : a.Id < b.Id;

        private void Push(KernelInstance m)
        {
            if (m.RecheckAdvance)
            {
                return;
            }

            m.RecheckAdvance = true;
            KernelDecisionProbe.Woke(false);
            _advance.Add(m);
            SiftUp(_advance.Count - 1);
        }

        private void Pop()
        {
            int last = _advance.Count - 1;
            _advance[0] = _advance[last];
            _advance.RemoveAt(last);
            SiftDown(0);
        }

        private void SiftUp(int i)
        {
            KernelInstance m = _advance[i];
            while (i > 0)
            {
                KernelScanProbe.Look(1);
                int parent = (i - 1) / 2;
                if (!Before(m, _advance[parent]))
                {
                    break;
                }

                _advance[i] = _advance[parent];
                i = parent;
            }

            _advance[i] = m;
        }

        private void SiftDown(int i)
        {
            int count = _advance.Count;
            if (i >= count)
            {
                return;
            }

            KernelInstance m = _advance[i];
            while (true)
            {
                KernelScanProbe.Look(1);
                int child = 2 * i + 1;
                if (child >= count)
                {
                    break;
                }

                if (child + 1 < count && Before(_advance[child + 1], _advance[child]))
                {
                    child++;
                }

                if (!Before(_advance[child], m))
                {
                    break;
                }

                _advance[i] = _advance[child];
                i = child;
            }

            _advance[i] = m;
        }
    }
}
