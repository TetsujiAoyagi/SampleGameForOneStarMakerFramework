#nullable enable

using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem.Kernel;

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
        /// 読む getter（<c>SceneBase.Lifecycle</c>、<c>SceneLifecycleManager.State</c>）は field を返すだけで、
        /// <c>SceneInstance.IsClosing</c> は中核の field を祖先へ辿って読むだけである。
        /// </para>
        /// <para>
        /// main thread から呼ぶ。await を挟まずに一続きで読むので、返す値は一つの時点の値になる。状態の変更は全て main thread で起きるので、操作の途中（PreLoading、LoadCanceled など）の状態はそのまま写る。
        /// Dispose 済みの SceneDirector は扱わない（initializer の ReleaseAll が参照を null にすることに依存する）。
        /// </para>
        /// </remarks>
        internal SceneDirectorDebugSnapshot CaptureDebugSnapshot()
        {
            var scopes = _projection.Scopes;
            var scenes = new SceneDirectorDebugSnapshot.SceneEntry[scopes.Count];
            var pendingList = new List<string>();
            var i = 0;
            foreach (var entry in scopes)
            {
                var node = entry.Value;
                scenes[i++] = new SceneDirectorDebugSnapshot.SceneEntry(
                    entry.Key,
                    node.Lifecycle!.State,
                    node.Instance.Sequence,
                    node.OpenRequests,
                    parentReclaim: false, // 予約という状態は無い。項目は消さない（足すだけの約束）
                    node.Instance.IsClosing,
                    node.Facts.IsClosed ? CountLive(node.Facts) : 0,
                    reserved: false,
                    node.Instance.ReleaseFailure != null);

                // 必須の子への Remove は、親が Ready になるまで効かない。
                if (node.Facts.RemoveDeferred && !node.Facts.IsClosed && !node.Facts.IsEnded)
                {
                    pendingList.Add(entry.Key);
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

        /// <summary>部分木（自分を含む）の、終わっていない個体の数（field を読むだけ）。</summary>
        private static int CountLive(KernelInstance instance)
        {
            var count = instance.IsEnded ? 0 : 1;
            foreach (var child in instance.Children)
            {
                count += CountLive(child);
            }

            return count;
        }
    }
}
