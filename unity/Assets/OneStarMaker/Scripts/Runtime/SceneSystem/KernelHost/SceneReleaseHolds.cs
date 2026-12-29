#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 解放に失敗した個体の、唯一の持ち主。残った実体・SceneBase・最後の例外を、やり直しが成功するか Director が閉じるまで持つ。
    /// やり直しは、普通の撤去と同じ段（unload → asset の返却と SceneBase の破棄）を、失敗した所から行う。
    /// </summary>
    /// <remarks>
    /// 中核が持つのは「この名前は隔離中」という印だけで、何が残っているかはここだけが知る。いつやり直すかは呼び手が決め、ここは
    /// 回数も時刻も持たない。main thread だけで使う。
    /// </remarks>
    internal sealed class SceneReleaseHolds
    {
        private sealed class Hold
        {
            internal readonly SceneNode Node;

            /// <summary>次に行う段。済んだ段へは戻らない。</summary>
            internal KernelStage Next;

            /// <summary>最後に失敗した段と、その例外。</summary>
            internal KernelStage FailedAt;

            internal Exception Failure;

            /// <summary>個体が SceneBase を残して終わった。</summary>
            internal bool KeepsScope;

            /// <summary>頼まれて、まだ終わっていないやり直し。1 件に 1 つだけで、後から頼んだ者も同じ結果を受ける。</summary>
            internal UniTaskCompletionSource<bool>? Running;

            internal Hold(SceneNode node, KernelStage next, Exception failure)
            {
                Node = node;
                Next = next;
                FailedAt = next;
                Failure = failure;
            }
        }

        /// <summary>隔離した名前（中核の番号）ごとに 1 件。</summary>
        private readonly Dictionary<int, Hold> _holds = new();

        private readonly Func<SceneNode, KernelStage, UniTask<KernelStageResult>> _runStage;
        private readonly Action<SceneNode> _disposeScene;
        private readonly Action<SceneNode> _openName;
        private bool _closed;

        /// <param name="runStage">段を 1 つ行い、main thread へ戻って結果を返す。例外を投げない。</param>
        /// <param name="disposeScene">残った SceneBase を破棄する。例外を投げない。</param>
        /// <param name="openName">全部片付いた個体の記録を消し、名前を空ける。</param>
        internal SceneReleaseHolds(Func<SceneNode, KernelStage, UniTask<KernelStageResult>> runStage,
            Action<SceneNode> disposeScene, Action<SceneNode> openName)
        {
            _runStage = runStage;
            _disposeScene = disposeScene;
            _openName = openName;
        }

        /// <summary>隔離した名前の、最後の解放の例外。隔離でなければ null。</summary>
        internal Exception? FailureOf(int name) => _holds.TryGetValue(name, out Hold? hold) ? hold.Failure : null;

        /// <summary>個体の解放が失敗した。</summary>
        internal void Add(SceneNode node, KernelStage failedStage, Exception failure)
        {
            _holds[node.Facts.Name] = new Hold(node, failedStage, failure);
            if (!_closed)
            {
                Debug.LogException(failure);
            }
        }

        /// <summary>解放に失敗した個体が、SceneBase を残して終わった。</summary>
        internal void KeepScope(SceneNode node)
        {
            if (_holds.TryGetValue(node.Facts.Name, out Hold? hold) && ReferenceEquals(hold.Node, node))
            {
                hold.KeepsScope = true;
            }
        }

        // ── やり直し ──

        /// <summary>
        /// 渡した個体とその子孫のうち、今残っている全部をやり直す。約束は <see cref="IScenes.RetryRelease"/>。
        /// </summary>
        internal UniTask<bool> Retry(SceneInstance scene, CancellationToken ct)
        {
            if (_closed)
            {
                return UniTask.FromResult(false);
            }

            List<Hold>? targets = null;
            foreach (Hold hold in _holds.Values)
            {
                if (IsWithin(hold.Node.Instance, scene))
                {
                    (targets ??= new List<Hold>()).Add(hold);
                }
            }

            if (targets == null)
            {
                return UniTask.FromResult(true);
            }

            targets.Sort(static (a, b) => DepthOf(b.Node.Instance).CompareTo(DepthOf(a.Node.Instance)));
            var results = new UniTask<bool>[targets.Count];
            List<Hold>? started = null;
            for (int i = 0; i < targets.Count; i++)
            {
                Hold hold = targets[i];
                if (hold.Running == null)
                {
                    hold.Running = new UniTaskCompletionSource<bool>();
                    (started ??= new List<Hold>()).Add(hold);
                }

                results[i] = hold.Running.Task;
            }

            if (started != null)
            {
                RunInOrder(started).Forget();
            }

            return AllReleased(results).AttachExternalCancellation(ct);
        }

        private static async UniTask<bool> AllReleased(UniTask<bool>[] results)
        {
            bool all = true;
            foreach (UniTask<bool> result in results)
            {
                all &= await result;
            }

            return all;
        }

        private async UniTaskVoid RunInOrder(List<Hold> holds)
        {
            await UniTask.DelayFrame(1);
            foreach (Hold hold in holds)
            {
                bool released = await Release(hold);
                if (_closed)
                {
                    return; // 待ち手は Close が決着させた。
                }

                UniTaskCompletionSource<bool> running = hold.Running!;
                hold.Running = null;
                running.TrySetResult(released);
            }
        }

        private async UniTask<bool> Release(Hold hold)
        {
            SceneNode node = hold.Node;
            if (!node.Instance.IsEnded)
            {
                // 子の終わりを待っている。終わりの知らせは中核が効果を渡している途中に来るので、その外へ出てから始める。
                await node.Instance.WhenEnded;
                await UniTask.DelayFrame(1);
            }

            while (!_closed)
            {
                KernelStage stage = hold.Next;
                KernelStageResult result = await _runStage(node, stage);
                if (_closed)
                {
                    break;
                }

                if (result != KernelStageResult.Succeeded)
                {
                    Refresh(hold, stage, node.LastFailure!);
                    return false;
                }

                if (stage == KernelStage.ScopeRelease)
                {
                    _holds.Remove(node.Facts.Name);
                    for (SceneInstance? above = node.Instance.ParentCore; above != null; above = above.ParentCore)
                    {
                        above.ForgetReleaseFailure(node.Instance);
                    }

                    _openName(node);
                    return true;
                }

                hold.Next = KernelStage.ScopeRelease;
            }

            return false;
        }

        /// <summary>もう一度失敗した。最後の例外に替え、同じ失敗の繰り返しならログしない（呼び手は 1 秒に何度も試しうる）。</summary>
        private static void Refresh(Hold hold, KernelStage stage, Exception failure)
        {
            bool repeated = hold.FailedAt == stage && hold.Failure.GetType() == failure.GetType()
                && string.Equals(hold.Failure.Message, failure.Message, StringComparison.Ordinal);
            hold.FailedAt = stage;
            hold.Failure = failure;
            if (!repeated)
            {
                Debug.LogException(failure);
            }
        }

        private static bool IsWithin(SceneInstance instance, SceneInstance root)
        {
            for (SceneInstance? at = instance; at != null; at = at.ParentCore)
            {
                if (ReferenceEquals(at, root))
                {
                    return true;
                }
            }

            return false;
        }

        private static int DepthOf(SceneInstance instance)
        {
            int depth = 0;
            for (SceneInstance? above = instance.ParentCore; above != null; above = above.ParentCore)
            {
                depth++;
            }

            return depth;
        }

        // ── 閉鎖 ──

        /// <summary>
        /// 以後、新しい段を始めない。閉鎖の token を取り消す前に呼ぶ（取消の中で unload が同期に戻ると、やり直しがその場で次の段へ進む）。
        /// </summary>
        internal void BeginClose() => _closed = true;

        /// <summary>残った SceneBase を破棄する。実体と asset は返さない（AssetManagement.ReleaseAll が返す）。</summary>
        internal void DisposeScopes()
        {
            foreach (Hold hold in _holds.Values)
            {
                if (hold.KeepsScope)
                {
                    _disposeScene(hold.Node);
                }
            }
        }

        /// <summary>待ち手を偽で決着させる。走っている unload の戻りは待たない。</summary>
        internal void SettleClosed()
        {
            var running = new List<UniTaskCompletionSource<bool>>();
            foreach (Hold hold in _holds.Values)
            {
                if (hold.Running != null)
                {
                    running.Add(hold.Running);
                }
            }

            _holds.Clear();
            foreach (UniTaskCompletionSource<bool> waiting in running)
            {
                waiting.TrySetResult(false);
            }
        }
    }
}
