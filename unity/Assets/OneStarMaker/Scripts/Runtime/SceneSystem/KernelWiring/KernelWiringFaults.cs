#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 段の例外の控え（中核の完了は例外を運ばない）。key は個体と段で、引き方は 3 つだけ:
    /// (a) 個体の失敗 = 自分、無ければ失敗で閉じた必須の子孫で最初に失敗した物、(b) 個体の解放の失敗（部分木の一覧は Director の
    /// _quarantined に隔離の順で入れる）、(c) 隔離した名前の例外。控えの有無で段を始めたり止めたりしない。
    /// </summary>
    internal sealed class KernelWiringFaults
    {
        private readonly struct Entry
        {
            internal readonly KernelInstance Instance;
            internal readonly KernelStage Stage;
            internal readonly Exception Exception;

            internal Entry(KernelInstance instance, KernelStage stage, Exception exception)
            {
                Instance = instance;
                Stage = stage;
                Exception = exception;
            }
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Dictionary<int, Exception> _quarantinedNames = new Dictionary<int, Exception>();

        internal void Store(KernelInstance instance, KernelStage stage, Exception exception)
            => _entries.Add(new Entry(instance, stage, exception));

        internal int EntryCount => _entries.Count;

        internal int QuarantinedNameCount => _quarantinedNames.Count;

        /// <summary>控えを外した個体の例外を捨てる（解放の失敗は SceneInstance と、隔離した名前の控えが持つ）。</summary>
        internal void Forget(KernelInstance instance)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Instance == instance)
                {
                    _entries.RemoveAt(i);
                }
            }
        }

        /// <summary>(a) 失敗で閉じた個体の元の例外。</summary>
        internal Exception? FailureOf(KernelInstance m)
        {
            foreach (Entry e in _entries)
            {
                if (e.Instance == m && IsForward(e.Stage))
                {
                    return e.Exception;
                }
            }

            foreach (Entry e in _entries)
            {
                if (IsForward(e.Stage) && IsFailedChainTo(e.Instance, m))
                {
                    return e.Exception;
                }
            }

            return QuarantineBehind(m);
        }

        /// <summary>(a) と (c): 段を始めずに失敗した個体（隔離した名前の後の世代）の、名前の隔離の例外。自分、無ければ失敗で閉じた子孫。</summary>
        private Exception? QuarantineBehind(KernelInstance m)
        {
            if (QuarantineOf(m.Name) is { } own)
            {
                return own;
            }

            // 失敗で閉じた子は、閉じた効果を配る時にはまだ終わっていない（終わりは、その後の歩でしか書かれない）。
            foreach (KernelInstance child in m.Children)
            {
                if (child.Closed == KernelCloseReason.Failed && QuarantineBehind(child) is { } below)
                {
                    return below;
                }
            }

            return null;
        }

        /// <summary>(b) 解放（実体の unload か ReleaseScene）に失敗した個体の例外。</summary>
        internal Exception? ReleaseFailureOf(KernelInstance m)
            => Find(m, KernelStage.PhysicalUnload) ?? Find(m, KernelStage.ScopeRelease);

        /// <summary>(c) 隔離した名前の例外。</summary>
        internal Exception? QuarantineOf(int name) => _quarantinedNames.TryGetValue(name, out Exception? ex) ? ex : null;

        internal void Quarantine(int name, Exception exception) => _quarantinedNames.TryAdd(name, exception);

        /// <summary>片付けの段の例外（記録の文に使う）。</summary>
        internal Exception? Find(KernelInstance m, KernelStage stage)
        {
            foreach (Entry e in _entries)
            {
                if (e.Instance == m && e.Stage == stage)
                {
                    return e.Exception;
                }
            }

            return null;
        }

        /// <summary>個体の最後の例外（閉じた後に戻った失敗の記録に使う。効果は段を運ばない）。</summary>
        internal Exception? LastOf(KernelInstance m)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Instance == m)
                {
                    return _entries[i].Exception;
                }
            }

            return null;
        }

        private static bool IsForward(KernelStage stage)
            => stage == KernelStage.PreLoad || stage == KernelStage.PhysicalLoad || stage == KernelStage.Logic
               || stage == KernelStage.ViewIn || stage == KernelStage.Stabled;

        /// <summary>x から m まで、失敗で閉じた個体だけで繋がるか（失敗は必須の子からしか上がらない）。</summary>
        private static bool IsFailedChainTo(KernelInstance x, KernelInstance m)
        {
            for (KernelInstance? node = x; node != null; node = node.Parent)
            {
                if (node.Closed != KernelCloseReason.Failed)
                {
                    return false;
                }

                if (node == m)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
