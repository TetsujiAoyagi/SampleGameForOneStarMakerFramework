#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Runtime
{
    /// <summary>
    /// 起動処理が出す Scene の要求の結果を、起動の成否と元の失敗へ写す。状態を持たず、Unity の API を呼ばない。
    /// <para>
    /// <see cref="IScenes"/> の要求は個体の終わりで決着し、祖先と群の片付けはその後に続く。起動処理は失敗の直後に content directory を
    /// 閉じるので、ここで片付けの終わりまで待つ。失敗は包まず、元の例外の object をそのまま投げる（起動の失敗の log と receipt が読む）。
    /// </para>
    /// <para>
    /// 起動の token は要求に渡さない。token を取消すのは起動処理の解放だけで、同じ同期の処理の中で Director も閉じる。
    /// 閉鎖はほかのどの結果にも勝つ: 戻る直前に閉鎖を見て、token が取消済みなら <see cref="OperationCanceledException"/>、
    /// でなければ <see cref="ObjectDisposedException"/> を投げる。
    /// </para>
    /// </summary>
    internal static class StartupSceneRequests
    {
        /// <summary>
        /// Scene を出し、祖先も含めて Ready になるまで待つ。
        /// 途中で外された時と、hook が自分で取消の例外を投げた時は、失敗にせず正常に戻る。
        /// </summary>
        /// <returns>この要求の個体。正常に戻った時でも、もう終わっている事がある。</returns>
        /// <exception cref="ArgumentException">名前が定義に無い。</exception>
        /// <exception cref="InvalidOperationException">祖先が外されて出せなかった（失敗した祖先は無い）。</exception>
        internal static async UniTask<ISceneInstance> Add(SceneDirector director, string identity, CancellationToken startupToken)
        {
            var request = director.Add(identity);
            var outcome = await request.Outcome;
            ThrowIfClosed(director, startupToken);

            if (request.InstanceCore is not { } instance)
            {
                throw Rethrow(outcome.CleanupFailure
                    ?? new InvalidOperationException("The startup scene request '" + identity + "' was rejected: " + outcome.Rejection));
            }

            if (outcome.Status == SceneRequestStatus.Ready && await WaitAncestorsReady(instance))
            {
                // Ready の前に Remove の印が付いた個体は、Ready の後に外れる。外れ終わるまで待つ。
                if (instance.IsClosing)
                {
                    await Remove(director, instance, startupToken);
                }

                ThrowIfClosed(director, startupToken);
                return instance;
            }

            await director.WhenGenerationSettled(instance);
            if (outcome.End is { Reason: SceneEndReason.Removed })
            {
                ThrowIfClosed(director, startupToken);
                return instance;
            }

            var failure = FindOriginalFailure(instance, out var owner);
            if (!ReferenceEquals(owner, instance))
            {
                // 別の要求が出した祖先は群が違い、自分の側の待ちだけでは祖先の解放が続いている。
                await director.WhenGenerationSettled(owner);
            }

            ThrowIfClosed(director, startupToken);
            if (failure is OperationCanceledException)
            {
                return instance;
            }

            if (failure == null && outcome.End is { Reason: SceneEndReason.Failed })
            {
                failure = outcome.CleanupFailure;
            }

            throw Rethrow(failure
                ?? new InvalidOperationException(
                    "The startup scene '" + identity + "' did not reach Ready because an ancestor left: " + outcome.End?.Reason));
        }

        /// <summary>
        /// 個体を外し、部分木の撤去の結果が決まるまで待つ。既に外され始めた個体・終わった個体でも同じ。
        /// 実体の解放の失敗は、包まれた元の例外を投げる。
        /// </summary>
        internal static async UniTask Remove(SceneDirector director, ISceneInstance scene, CancellationToken startupToken)
        {
            try
            {
                await director.Remove(scene);
            }
            catch (SceneReleaseFailedException releaseFailure)
            {
                ThrowIfClosed(director, startupToken);
                throw Rethrow(releaseFailure.InnerException ?? releaseFailure);
            }
            catch (ObjectDisposedException) when (director.Closed.IsCancellationRequested)
            {
                // 閉鎖で打ち切られた。型は下で決める。
            }

            ThrowIfClosed(director, startupToken);
        }

        /// <summary>祖先の Ready を根に近い方から待つ。Ready に達せずに終わった祖先が在れば false。</summary>
        private static async UniTask<bool> WaitAncestorsReady(SceneInstance instance)
        {
            var ancestors = new List<SceneInstance>(4);
            for (var ancestor = instance.ParentCore; ancestor != null; ancestor = ancestor.ParentCore)
            {
                ancestors.Add(ancestor);
            }

            for (var i = ancestors.Count - 1; i >= 0; i--)
            {
                if (!ancestors[i].HasReachedReady && !await ancestors[i].WhenReady)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 元の失敗を、自分 → 自分の群 → 祖先（近い方から）の順に探す。必須の子が親や兄弟の失敗で閉じた時、自分の
        /// <see cref="SceneInstance.Failure"/> は空である。群の根の Failure も、先に撤去が決まっていると空なので、群を先に見る。
        /// </summary>
        /// <param name="owner">失敗を持っていた個体（群なら根）。見つからなければ <paramref name="instance"/>。</param>
        private static Exception? FindOriginalFailure(SceneInstance instance, out SceneInstance owner)
        {
            owner = instance;
            if (instance.Failure != null)
            {
                return instance.Failure;
            }

            if (instance.Group is { Failure: { } groupFailure } group)
            {
                owner = group.Root;
                return groupFailure;
            }

            for (var ancestor = instance.ParentCore; ancestor != null; ancestor = ancestor.ParentCore)
            {
                if (ancestor.Failure != null)
                {
                    owner = ancestor;
                    return ancestor.Failure;
                }
            }

            // 親が結ばれる前に閉じた個体は、生成の手順が選んだ祖先（根から順）だけを持つ。
            for (var i = (instance.Lineage?.Count ?? 0) - 1; i >= 0; i--)
            {
                if (instance.Lineage![i].Failure is { } lineageFailure)
                {
                    owner = instance.Lineage[i];
                    return lineageFailure;
                }
            }

            return null;
        }

        /// <summary>元の stack を保って投げる。戻らない（戻り値は、呼び手が throw と書くための物）。</summary>
        private static Exception Rethrow(Exception failure)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
            return failure;
        }

        private static void ThrowIfClosed(SceneDirector director, CancellationToken startupToken)
        {
            if (!director.Closed.IsCancellationRequested)
            {
                return;
            }

            startupToken.ThrowIfCancellationRequested();
            throw new ObjectDisposedException(nameof(SceneDirector));
        }
    }
}
