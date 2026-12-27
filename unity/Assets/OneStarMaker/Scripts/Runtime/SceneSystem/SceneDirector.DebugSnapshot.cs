#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── DebugSnapshot ───
    // CaptureDebugSnapshot（観測用の写し）

    public partial class SceneDirector
    {
        /// <summary>
        /// 今の管理集合・各 Scene の <see cref="SceneState"/>・unload の待ち・遷移の履歴を、一つの時点の不変の値に写す。
        /// </summary>
        /// <remarks>
        /// <para>
        /// 観測は SceneDirector の挙動を変えてはならない（05-scene.md §5.12）。そのためここでは field を読むだけにする:
        /// field に書かない、event を出さない、SceneBase の method・<see cref="GetLoadedScene"/>・SceneResource を呼ばない、
        /// 履歴の stack は列挙するだけにする（stack を変える method を呼ぶ箇所を作らない）。
        /// 読む getter（<c>SceneBase.Lifecycle</c>、<c>SceneLifecycleManager.State</c>）は field を返すだけである。
        /// </para>
        /// <para>
        /// main thread から呼ぶ。await を挟まずに一続きで読むので、返す値は一つの時点の値になる。状態の変更は全て main thread の
        /// async method の中で起きるので、操作の途中（PreLoading、LoadCanceled など）の状態はそのまま写る。
        /// Dispose 済みの SceneDirector は扱わない（initializer の ReleaseAll が参照を null にすることに依存する）。
        /// </para>
        /// </remarks>
        internal SceneDirectorDebugSnapshot CaptureDebugSnapshot()
        {
            if (_kernelWiring != null)
            {
                return _kernelWiring.CaptureDebugSnapshot();
            }

            var scenes = new SceneDirectorDebugSnapshot.SceneEntry[_currentScenes.Count];
            var i = 0;
            foreach (var kvp in _currentScenes)
            {
                var pair = kvp.Value;
                scenes[i++] = new SceneDirectorDebugSnapshot.SceneEntry(
                    kvp.Key,
                    pair.SceneBase.Lifecycle.State,
                    pair.Lifetime.Sequence,
                    CountAdmittedRequests(pair.Lifetime),
                    pair.ParentReclaim,
                    pair.Lifetime.IsClosing,
                    pair.Lifetime.Drain?.Live ?? 0,
                    pair.Lifetime.Reserved,
                    pair.Lifetime.ReleaseFailure != null);
            }

            // 保留は組ごとに持つ（同じ名前の次の個体の保留と混ざらないため）。写しは名前で出す。
            var pendingList = new List<string>();
            foreach (var kvp in _currentScenes)
            {
                if (IsRemovalPending(kvp.Value))
                {
                    pendingList.Add(kvp.Key);
                }
            }

            var pendingUnloads = pendingList.ToArray();

            // 遷移の層の履歴は新しい順。
            var transitionHistory = _transitions.History;
            var history = new SceneDirectorDebugSnapshot.HistoryEntry[transitionHistory.Count];
            for (i = 0; i < transitionHistory.Count; i++)
            {
                history[i] = new SceneDirectorDebugSnapshot.HistoryEntry(transitionHistory[i].From, transitionHistory[i].To);
            }

            return new SceneDirectorDebugSnapshot(scenes, pendingUnloads, history, _transitions.CanGoBack);
        }

        /// <summary>
        /// 撤去が決まっていて、まだ始まっていないか。Ready の前の Remove は RemovalMarked、Ready の通知の中と、群の根の Ready を待つ
        /// NecessaryAlways の子の Remove は RemoveAfterReady を立てる。後者は祖先の撤去に引き取られても下りないので、始まった撤去を除く。
        /// </summary>
        private static bool IsRemovalPending(ScenePair pair)
            => (pair.Lifetime.RemovalMarked || pair.Lifetime.RemoveAfterReady) && !IsLeaving(pair);

        /// <summary>この個体を対象か祖先の列に持つ、受理済みで決着していない要求の数（field を読むだけ）。</summary>
        private int CountAdmittedRequests(SceneInstance instance)
        {
            var count = 0;
            for (var r = 0; r < _requests.Count; r++)
            {
                var request = _requests[r];
                if (!request.IsSettled && request.InstanceCore is { } target && IsInClosure(target, instance))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
