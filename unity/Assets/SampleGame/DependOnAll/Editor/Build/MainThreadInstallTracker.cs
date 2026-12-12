#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 同じ Editor の中で、main thread の同期 context の上で await する install の操作（Delivery の窓の Prepare と From published directory、
    /// 検証 Play の列）の数。遊べる Player の入口は、install が要る時にこの数が 0 でなければ install せずに止まる。
    /// <para>
    /// 理由: installer は同じ revision の生きた予約に上限なしで合流して待つ。予約の持ち主が main thread に戻って続きを走らせる操作だと、
    /// main thread を塞いで install を待つ入口と互いに待ち、永久に止まる。thread pool で走る取得（<c>ContentAcquireLauncher</c>）と
    /// 別の process の予約は main thread に依らずに終わるので数えない。
    /// </para>
    /// <para>
    /// 数は操作の寿命（受け取った Task が終わるまで）に結び付け、UI の所有権や取消には結び付けない。窓を閉じて token を取り消しても、
    /// 取り消された installer の継続が予約を返すまで操作の Task は終わらないので、その間は数に残る。domain reload は static を 0 に戻すが、
    /// reload は走っている async の継続も捨てるので、数と実際が食い違わない。
    /// </para>
    /// </summary>
    internal static class MainThreadInstallTracker
    {
        private static int _count;

        /// <summary>今数えている操作の数。</summary>
        internal static int Count => Volatile.Read(ref _count);

        /// <summary>数えている操作が 1 つでもあれば真（遊べる Player の入口の製品の印）。</summary>
        internal static bool IsBusy() => Count != 0;

        /// <summary>
        /// 数を 1 増やしてから <paramref name="operation"/> を起動し、返った Task が終わった時（成功・失敗・取消のどれでも）に 1 回だけ減らす。
        /// 起動の同期の部分で例外が出たら、その場で減らしてから投げ直す。増やすのを起動の前にするのは、同期の部分（modal な dialog など）の
        /// 間の再入でも、数えていない操作を残さないため。返り値は <paramref name="operation"/> の Task そのもの。
        /// </summary>
        internal static Task Track(Func<Task> operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            return Counted(operation);
        }

        /// <inheritdoc cref="Track(Func{Task})"/>
        internal static Task<T> Track<T>(Func<Task<T>> operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            return Counted(operation);
        }

        private static TTask Counted<TTask>(Func<TTask> operation) where TTask : Task
        {
            Interlocked.Increment(ref _count);
            TTask task;
            try
            {
                task = operation() ?? throw new InvalidOperationException("The tracked operation returned no task.");
            }
            catch
            {
                Release();
                throw;
            }
            // 継続は同期で走らせる（終わった直後に読み手が 0 を見られるように）。ContinueWith は 1 回だけ走る。
            task.ContinueWith(_ => Release(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            return task;
        }

        private static void Release() => Interlocked.Decrement(ref _count);
    }
}
